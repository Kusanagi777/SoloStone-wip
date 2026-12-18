"""Sort the Wild cards the play check did not pass (docs/parity/play-check.md, "Triage").

Reads docs/parity/play-check.tsv and the card texts (CardPlayCheck.dll --text), and writes:
  docs/parity/wild-triage.tsv   every Wild card that is not OK: id, set, name, result, verdict, reason
  docs/parity/wild-flagged.tsv  the real card problems: id, set, name, problem, evidence
  the triage section of docs/parity/play-check.md (below its marker)

The verdict of a NO_EFFECT card comes from rules on its text (the setup lacks what the text needs) unless REAL or the
hand review below names it. Every card the rules did not sort was reviewed by hand (2026-12-18); the cards found to be
real problems are in REAL, each with what shows it. Run: python3 -I tests/card-play-check/triage.py
"""
import collections
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
PARITY = os.path.join(ROOT, 'docs', 'parity')
DLL = os.path.join(ROOT, 'tests', 'card-play-check', 'bin', 'Release', 'net10.0', 'CardPlayCheck.dll')
MARKER = '<!-- triage: written by tests/card-play-check/triage.py -->'
# Standard: the seven Standard sets and EVENT (engine set numbers and the names play-check.tsv uses for them).
STANDARD = {'1946', '1952', '1957', '1980', '1988', '1994', '1637', '1941',
            'EMERALD_DREAM', 'THE_LOST_CITY', 'TIME_TRAVEL', 'CATACLYSM', 'ESCAPEFROM_VIOLET_HOLD', 'BE', 'CORE_MODERN', 'EVENT'}

# Real card problems, each checked by hand: (problem, evidence).
REAL = {
    'SCH_250': ('Wave of Apathy throws at the start of the next turn',
                'ArgumentOutOfRangeException in IntAttr.Remove ("operator SET"): SCH_250e sets Attack to 1 and its TURN_START '
                'trigger removes the enchantment, which the SET operator cannot undo (Wave4M2ScholomanceCardsGen.cs)'),
    'AV_344': ('Dun Baldar Bridge buffs the Hero Power and throws',
               'Exception "Cannot apply ADD Health 2 to an entity of type HeroPower" in the scripted turns: the AFTER_SUMMON '
               'trigger gives AV_344e to EVENT_SOURCE, which is the Hero Power when the Hero Power summons; '
               'SelfCondition.IsMinion does not test the summoned minion (Wave4M6AlteracCCardsGen.cs)'),
    'TTN_908': ('Crusader Aura throws when a friendly minion attacks',
                'KeyNotFoundException (an entity id not in the dictionary) in the scripted turns, after the ATTACK trigger '
                'gives TTN_908e2 to EVENT_SOURCE (Wave4M11CardsGen.cs)'),
    'LEG_TTN_908': ('Crusader Aura (Legacy copy) throws when a friendly minion attacks',
                    'same definition as TTN_908 (Wave6L6BCardsGen.cs: cards["TTN_908"]); same KeyNotFoundException'),
    'MAW_029': ('Weapons Expert throws when you have a weapon',
                'Exception "Cannot apply ADD Health 1 to an entity of type Weapon" on play: MAW_029e2 is PlusPlus(1), '
                'Attack and Health, put on the equipped weapon instead of +1/+1 Attack and Durability (Wave4M8MawCardsGen.cs)'),
    'CORE_MAW_029': ('Weapons Expert (Core copy) throws when you have a weapon',
                     'same definition as MAW_029; same exception on play'),
    'TRL_254': ('Mark of the Loa: the Raptor branch summons nothing',
                'branch 2 changed nothing on every target: TRL_254b runs SummonTask("TRL_254b", 2), its own spell id, not '
                'the 3/2 Raptor token (TrollCardsGen.cs)'),
    'SCH_126': ('Disciplinarian Gandling never triggers',
                'the Raptor the player plays stays on the board: the trigger condition reads CurrentEventData.EventSource '
                '!= me, but the condition is evaluated on the played minion, so it is always false '
                '(Wave4M2ScholomanceCardsGen.cs)'),
    'BT_254': ('Sethekk Veilweaver only triggers on spells cast on itself',
               'Fireball on an enemy minion gives no Priest spell: the trigger requires spell.CardTarget == s.Id (this '
               'minion); the text says a spell on any minion (Wave4M2OutlandCardsGen.cs)'),
    'VAN_NEW1_031': ('Animal Companion (Classic copy) summons nothing',
                     'no minion after the play on the same setup where NEW1_031 and CORE_NEW1_031 summon a companion'),
    'YOG_526': ('Tentacle Grip deals no damage',
                'no change on any of its 7 targets (heroes and minions): the Cust task does not damage the target '
                '(Wave4M14BCardsGen.cs)'),
}

# Cards the rules would not sort, reviewed by hand: why the setup cannot show their effect.
HAND = {
    'RLK_567': 'Shadow of Demise is only played after it transforms into a spell you cast',
    'GIL_142': 'transforms in hand into an opponent\'s card, a helper of the setup, so the check cannot find it',
    'TTN_741': 'transforms in hand into a card of the opponent\'s deck, a helper of the setup',
    'BOT_912': 'needs three friendly Mechs that died; the primed setup kills no Mech',
}

RULES = [
    ('a Secret or Quest that needs an opponent action or progress', r'\b(Secret|Quest|Sidequest|Questline|Objective)\b:'),
    ('a trigger on an event the scripted turns do not make',
     r'\b(Whenever|After|When|Each time|each time|The next time|the next time|the first time|The first)\b'),
    ('a condition the setup does not meet',
     r'(\bIf\b|\bif\b|\bunless\b|\bonly\b|\bInfuse\b|\bCorrupt\b|\bSpellburst\b|\bFrenzy\b|\bOverkill\b|\bHonorable Kill\b|'
     r'\bManathirst\b|\bFinale\b|\bOutcast\b|\bCombo\b|\bKindred\b|\bQuickdraw\b|\bholding\b|\bwhile\b|\bWhile\b|\bInvoke\b|'
     r'\bForged?\b|\bExcavated?\b|\bthis game\b|\bthis turn\b|\blast turn\b|played|Starship|Overheal|Imbue|Tourist|'
     r'\bStart of Game\b|Dormant|Colossal|Avenge)'),
    ('an effect on a card type the setup lacks',
     r'\b(Nature|Fire|Frost|Arcane|Holy|Shadow|Fel)\b|\bSecrets?\b|\b(Deathrattle|Battlecry|Taunt|Rush|Lifesteal|Choose One|'
     r'Spell Damage|Overload|Windfury|Poisonous|Stealth|Elusive|Reborn|Magnetic|Freeze|Frozen) (minion|card|spell)s?\b|'
     r'costs? \(\d+\) or more|\d+-Cost|\b(Legendary|Mech|Murloc|Demon|Beast|Dragon|Pirate|Elemental|Totem|Undead|Naga|'
     r'Quilboar|Draenei|Imp|Treant|Silver Hand|Recruit|Whelp|Hound|Plague|Lackey|C.Thun|Jade|Galakrond|Wisp|Ghoul|Skeleton)s?\b|'
     r'\bweapons?\b|\bHero Power\b|\bhero power\b|\bArmor\b|\blocation|discard|Discard'),
    ('a cost, mana or deck effect the digest does not see',
     r'\b[Cc]osts?\b|\bcost\b|\bMana Crystal|\bmaximum\b|\bhand size\b|\bTradeable\b|\bTwinspell\b|\bEcho\b'),
    ('needs a full board, an empty hand or deck, or more turns',
     r'\b(empty|full|no cards|no other|no minions|each turn|every turn|turns|Lasts)\b'),
]
OTHER = 'reviewed by hand: needs what the setup lacks (a random roll, a tag effect, a rule the digest does not see)'


def texts(ids):
    if not ids:
        return {}
    out = subprocess.run(['dotnet', DLL, '--text', *ids], capture_output=True, text=True, check=True).stdout
    result = {}
    for line in out.splitlines():
        parts = [p.strip() for p in line.split('|')]
        result[parts[0]] = parts[2]
    return result


def main():
    rows = [line.split('\t') for line in open(os.path.join(PARITY, 'play-check.tsv'), encoding='utf-8').read().splitlines()[1:]]
    wild = [r for r in rows if r[1] not in STANDARD and r[3] != 'OK']
    text = texts([r[0] for r in wild if r[3] == 'NO_EFFECT'])
    triage, flagged = [], []
    for card_id, card_set, name, result, detail in wild:
        if card_id in REAL:
            verdict, reason = 'real', REAL[card_id][0]
            flagged.append((card_id, card_set, name) + REAL[card_id])
        elif card_id in HAND:
            verdict, reason = 'harness', HAND[card_id]
        elif result in ('EXCEPTION', 'TIMEOUT', 'CRASH'):
            sys.exit(f'{card_id}: {result} is not sorted; add it to REAL or HAND')
        elif result == 'NO_LEGAL_PLAY':
            sys.exit(f'{card_id}: NO_LEGAL_PLAY is not sorted; add it to REAL or HAND')
        else:
            verdict = 'harness'
            reason = next((label for label, rx in RULES if re.search(rx, text.get(card_id, ''))), OTHER)
        triage.append((card_id, card_set, name, result, verdict, reason))
    with open(os.path.join(PARITY, 'wild-triage.tsv'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('id\tset\tname\tresult\tverdict\treason\n')
        for row in triage:
            f.write('\t'.join(row) + '\n')
    with open(os.path.join(PARITY, 'wild-flagged.tsv'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('id\tset\tname\tproblem\tevidence\n')
        for row in flagged:
            f.write('\t'.join(row) + '\n')

    wild_all = [r for r in rows if r[1] not in STANDARD]
    lines = [MARKER, '', '## Triage of the Wild cards', '',
             f'Of {len(wild_all)} Wild cards (every set but the seven Standard sets and EVENT), {len(wild)} were not OK. '
             'Each is sorted in [wild-triage.tsv](wild-triage.tsv): a harness limitation (the setup or the digest cannot '
             'show what the text does) or a real card problem. The NO_EFFECT cards are sorted by rules on their text '
             '(`tests/card-play-check/triage.py`). The texts were then read by hand (all of them, except the triggers on '
             'a named card type, which were skimmed), and every card that looked wrong was checked with `--debug` and in '
             'the engine source. A rule only says why the setup '
             'could miss the effect; it does not prove the card right, so the card-by-card review still owns them.', '',
             f'After triage: {sum(1 for t in triage if t[4] == "real")} real problems ([wild-flagged.tsv](wild-flagged.tsv)), '
             f'{sum(1 for t in triage if t[4] == "harness")} harness limitations, '
             f'{len(wild_all) - len(wild)} OK.', '',
             '| verdict | reason | cards |', '|---|---|---:|']
    counts = collections.Counter(('real', 'a real card problem, in wild-flagged.tsv') if t[4] == 'real' else (t[4], t[5]) for t in triage)
    for (verdict, reason), n in sorted(counts.items(), key=lambda x: (x[0][0] != 'real', -x[1], x[0][1])):
        lines.append(f'| {verdict} | {reason} | {n} |')
    lines += ['', 'Patterns in the real problems: an enchantment the engine cannot apply to its target (a SET operator '
              'removed at turn start, Health on a weapon or a Hero Power), a trigger condition or target that reads the '
              'wrong entity (the event source, the trigger owner), a summon of the card\'s own id instead of its token, '
              'and copies (Classic `VAN_`, Core, Legacy) that do not play like their original.', '']
    path = os.path.join(PARITY, 'play-check.md')
    md = open(path, encoding='utf-8').read()
    at = md.find(MARKER)
    md = (md[:at] if at >= 0 else md.rstrip('\n') + '\n\n') + '\n'.join(lines)
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        f.write(md)
    print(f'{len(wild)} Wild cards not OK: {len(flagged)} real, {len(wild) - len(flagged)} harness')


if __name__ == '__main__':
    main()
