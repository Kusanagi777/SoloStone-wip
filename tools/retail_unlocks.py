#!/usr/bin/env python3
"""Generate data/dungeon-run/retail-unlocks-v1.json: which retail adventure progress opens which combined Dungeon Run unlock key.

    retail_unlocks.py            write the file
    retail_unlocks.py --check    compare instead of writing; exit 1 on any difference
    retail_unlocks.py --out F    write to F instead

Python 3 standard library only, offline and deterministic: the same inputs give the same bytes.

One-way sharing (combined Wild run spec D8): what a retail adventure unlocked shows as unlocked in the combined mode, and nothing
in the combined mode writes retail state. The table has one row per retail predicate and combined key; the plugin projects a
retail save through it (plugin/DungeonRun/Retail/RetailUnlocks.cs) and never stores the result. The mapping mirrors retail
meaning:

- LOOT (Dungeon Run) and TRL (Rumble Run): a class crown is a won run with that class, so it opens what a combined won run with
  that row opens: the row's floor3, floor4, floor5 and win keys (a won run ends past floor 5). GIL (Monster Hunt): a hunter's run
  win, the same keys of the hunter's row. Four crowned classes of one adventure open the challenge boss (classesWon 4).
- DALARAN (the Heist) and ULDUM (Tombs of Terror), each mode: a deck, hero power or signature treasure the retail picker offers
  opens the same deck, power or treasure's key in the combined mode (matched by the client deck id in the combined deck's
  source, the power id, the treasure id); a Jr signature's Sr upgrade opens the combined upgrade key.
- What has no combined counterpart is listed with "key": null and the reason: card backs, owed packs, chapters and the Heroic
  mode, the LOOT and TRL upgraded powers, the Rumble shrine offer, the Monster Hunt final challenge, and what is open from the
  start on both sides.

Inputs: data/retail-adventures/{loot,gil,trl,dal,uld}-v1.json, data/dungeon-run/run-v1.json and pool-v1.json. The generator
stops on anything it cannot map (a gated retail item whose combined counterpart is missing or open), so a data change that breaks
the mapping is seen here first.
"""
import argparse
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / 'data' / 'dungeon-run' / 'retail-unlocks-v1.json'
ADVENTURES = ['loot', 'gil', 'trl', 'dal', 'uld']
STEPS = ['floor3', 'floor4', 'floor5', 'win']

NO_CARD_BACK = 'a card back is a profile cosmetic the retail adventure pays itself; the combined mode unlocks no card back'
NO_OWED = 'an owed reward is recorded by the retail adventure; the combined mode pays its own run-end rewards (spec D5)'
NO_CHAPTER = 'chapters, crowns per chapter and the Heroic mode have no combined counterpart (spec non-goals)'
NO_UPGRADED_POWER = 'the upgraded basic power (AT_132) is a retail treasure of this adventure; no combined row offers it as a power'
FREE = 'open from the start in the retail mode and in the combined mode'
NO_RUN_WIN = ('a run win opens nothing of its own here: the decks and hero powers open on boss wins and counters, '
              'mapped by the deckOpen and powerOpen rows')


class MappingError(Exception):
    pass


def load(path):
    with open(path, encoding='utf-8') as f:
        return json.load(f)


def combined_tables():
    run = load(ROOT / 'data' / 'dungeon-run' / 'run-v1.json')
    pool = load(ROOT / 'data' / 'dungeon-run' / 'pool-v1.json')
    rows = {}
    for section in ('classes', 'catalogClasses', 'heroRows'):
        for row in run.get(section, []):
            rows[row['id']] = row
    decks = {d['id']: d for d in pool.get('starterDecks', []) + run.get('catalogStarterDecks', [])}
    treasures = {t['id']: t for t in run.get('treasures', [])}
    # The keys DungeonRunData expands (classUnlocks for every row, <row lower>_<step>) and the explicit unlocks.
    keys = set(run.get('unlocks', {}).keys())
    for row_id in rows:
        for step in run.get('classUnlocks', {}):
            keys.add(row_id.lower() + '_' + step)
    return rows, decks, treasures, keys


def by_hero(rows, hero):
    found = [r for r in rows.values() if r.get('hero') == hero]
    if len(found) != 1:
        raise MappingError('no single combined row with hero %s (%d)' % (hero, len(found)))
    return found[0]


def client_deck_id(deck):
    m = re.search(r'client DECK (\d+)', deck.get('source', ''))
    return int(m.group(1)) if m else None


def run_win_keys(row_id, keys):
    out = [row_id.lower() + '_' + step for step in STEPS]
    for k in out:
        if k not in keys:
            raise MappingError('combined key %s does not exist' % k)
    return out


def generate():
    rows, decks, treasures, keys = combined_tables()
    if 'challenge' not in keys:
        raise MappingError('combined key challenge does not exist')
    out = []

    def row(adventure, mode, predicate, key, reason=None, **fields):
        r = {'adventure': adventure, 'mode': mode, 'predicate': predicate}
        r.update(fields)
        r['key'] = key
        if key is None:
            r['reason'] = reason
        elif key not in keys:
            raise MappingError('combined key %s does not exist' % key)
        out.append(r)

    for name in ADVENTURES:
        d = load(ROOT / 'data' / 'retail-adventures' / (name + '-v1.json'))
        adv, mode = d['adventure'], d['modeId']
        rewards = d.get('rewards', {})
        heroic = d.get('heroic')
        modes = [mode] + ([heroic['modeId']] if heroic else [])
        classes = d['classes']

        if name in ('loot', 'gil', 'trl'):
            for c in classes:
                # LOOT: the class row of the same class; GIL and TRL: the hero row of the retail hero.
                combined = rows.get(c['class']) if name == 'loot' else by_hero(rows, c['hero'])
                if combined is None:
                    raise MappingError('%s %s: no combined class row' % (adv, c['class']))
                predicate = {'loot': 'crown', 'gil': 'runWins', 'trl': 'crown'}[name]
                extra = {'value': 1} if predicate == 'runWins' else {}
                for k in run_win_keys(combined['id'], keys):
                    row(adv, mode, predicate, k, **{'class': c['class']}, **extra)
                if c.get('upgradedPower'):
                    if any(c['upgradedPower'] in r.get('powers', []) for r in rows.values()):
                        raise MappingError('%s: a combined row offers %s; map it' % (adv, c['upgradedPower']))
                    row(adv, mode, 'upgradedPower', None, NO_UPGRADED_POWER, **{'class': c['class']}, power=c['upgradedPower'])
            row(adv, mode, 'crownedClasses', 'challenge', value=4)
            if rewards.get('cardBack'):
                row(adv, mode, 'cardBack', None, NO_CARD_BACK, value=rewards['cardBack']['id'])
            if d.get('finalChallenge'):
                row(adv, d['finalChallenge']['modeId'], 'finalChallenge', None,
                    'the final challenge is a retail mode of its own; the combined mode has no counterpart')
            if d.get('shrineOffer'):
                row(adv, mode, 'shrineOffer', None,
                    'the shrine offer is drawn per retail run; combined shrines are offered by the run itself and never unlocked')
            continue

        # The Heist and Tombs of Terror: decks, powers and signatures per mode.
        for m in modes:
            for c in classes:
                combined = by_hero(rows, c['hero'])
                cls = {'class': c['class']}
                for deck in sorted(c.get('decks', []), key=lambda x: x['sort']):
                    if deck['bossWins'] <= 0:
                        row(adv, m, 'deckOpen', None, FREE, **cls, deck=deck['deckId'])
                        continue
                    match = [decks[i] for i in combined['decks'] if i in decks
                             and (client_deck_id(decks[i]) == deck['deckId'] or i == deck.get('generator'))]
                    if len(match) != 1 or not match[0].get('unlock'):
                        raise MappingError('%s %s deck %d: no single gated combined deck' % (adv, c['class'], deck['deckId']))
                    row(adv, m, 'deckOpen', match[0]['unlock'], **cls, deck=deck['deckId'])
                for power in c.get('powers', []):
                    if power.get('subkey', 0) == 0 or not power.get('counter'):
                        row(adv, m, 'powerOpen', None, FREE, **cls, power=power['power'])
                        continue
                    key = combined.get('powerUnlocks', {}).get(power['power'])
                    if key is None:
                        raise MappingError('%s %s power %s: no gated combined power' % (adv, c['class'], power['power']))
                    row(adv, m, 'powerOpen', key, **cls, power=power['power'])
                for sig in sorted(c.get('signatures', []), key=lambda x: x['sort']):
                    t = treasures.get(sig['card'])
                    if t is None or sig['card'] not in combined.get('signatures', []):
                        raise MappingError('%s %s signature %s: not a combined signature of the row' % (adv, c['class'], sig['card']))
                    if sig['condition'] == 'free':
                        if t.get('unlock'):
                            raise MappingError('%s signature %s is free in retail but gated in the combined mode' % (adv, sig['card']))
                        row(adv, m, 'signatureOffered', None, FREE, **cls, signature=sig['card'])
                    else:
                        if not t.get('unlock'):
                            raise MappingError('%s signature %s: the combined treasure has no unlock' % (adv, sig['card']))
                        row(adv, m, 'signatureOffered', t['unlock'], **cls, signature=sig['card'])
                    if sig.get('upgrade'):
                        if t.get('upgradesTo') != sig['upgrade'] or not t.get('upgradeUnlock'):
                            raise MappingError('%s signature %s: the combined treasure does not upgrade to %s' % (adv, sig['card'], sig['upgrade']))
                        row(adv, m, 'signatureUpgraded', t['upgradeUnlock'], **cls, signature=sig['card'])
                row(adv, m, 'runWins', None, NO_RUN_WIN, **cls, value=1)
            for ch in d.get('chapters', []):
                row(adv, m, 'chapterWon', None, NO_CHAPTER, chapter=ch['chapter'])
        if rewards.get('cardBack'):
            row(adv, mode, 'cardBack', None, NO_CARD_BACK, value=rewards['cardBack']['id'])
        if heroic and heroic.get('cardBack'):
            row(adv, heroic['modeId'], 'cardBack', None, NO_CARD_BACK, value=heroic['cardBack']['id'])
        for owed in rewards.get('owed', []):
            row(adv, owed.get('mode') or mode, 'owed', None, NO_OWED, id=owed['id'])

    return {
        'schemaVersion': 1,
        'generatedBy': 'tools/retail_unlocks.py; do not edit by hand',
        'about': ('One-way unlock sharing (combined Wild run spec D8): each row is a retail predicate on the record of (adventure, '
                  'mode) in retail-adventures.xml and the combined unlock key it opens, or null with the reason it opens none. '
                  'The plugin projects the retail save through the rows live (RetailUnlocks.Project) and never writes the result '
                  'or the retail file.'),
        'rows': out,
    }


def render(doc):
    # One row per line keeps the diff of a data change readable.
    lines = ['{']
    for k in ('schemaVersion', 'generatedBy', 'about'):
        lines.append('  %s: %s,' % (json.dumps(k), json.dumps(doc[k], ensure_ascii=False)))
    lines.append('  "rows": [')
    rows = doc['rows']
    for i, r in enumerate(rows):
        lines.append('    ' + json.dumps(r, ensure_ascii=False) + (',' if i < len(rows) - 1 else ''))
    lines.append('  ]')
    lines.append('}')
    return '\n'.join(lines) + '\n'


def main():
    parser = argparse.ArgumentParser(description=__doc__.split('\n')[0])
    parser.add_argument('--check', action='store_true', help='compare with the committed file instead of writing')
    parser.add_argument('--out', type=Path, default=OUT, help='where to write (default: the committed file)')
    args = parser.parse_args()
    try:
        text = render(generate())
    except MappingError as e:
        print('retail_unlocks: ' + str(e), file=sys.stderr)
        return 2
    if args.check:
        current = args.out.read_bytes().decode('utf-8') if args.out.exists() else None
        if current != text:
            print('retail_unlocks: %s is not the generator\'s output' % args.out, file=sys.stderr)
            return 1
        print('retail_unlocks: %s is current' % args.out)
        return 0
    with open(args.out, 'w', encoding='utf-8', newline='\n') as f:
        f.write(text)
    print('retail_unlocks: wrote %s (%d rows)' % (args.out, len(json.loads(text)['rows'])))
    return 0


if __name__ == '__main__':
    sys.exit(main())
