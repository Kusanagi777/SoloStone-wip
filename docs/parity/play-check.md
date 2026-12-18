# Card play check

An automated check of every collectible card the engine implements, 7,538 cards (the 39 collectible hero skins, the
`HERO_` cards, left out): each card is
played on the real engine and the result says whether it crashed, faulted, could not be played, or visibly did nothing its
text says. It is the automated tier of the card-parity audit; it does not replace a card-by-card review. The results per
card are in [play-check.tsv](play-check.tsv) (id, set, name, result, detail); the Wild cards that look like real card
problems are in [wild-flagged.tsv](wild-flagged.tsv), and the sorting of every Wild card that was not OK in
[wild-triage.tsv](wild-triage.tsv).

## How to run it

```
dotnet build tests/card-play-check/CardPlayCheck.csproj -c Release
dotnet tests/card-play-check/bin/Release/net10.0/CardPlayCheck.dll            # writes docs/parity/play-check.tsv and .md
python3 -I tests/card-play-check/triage.py                                     # writes wild-triage.tsv, wild-flagged.tsv and the triage section below
```

`--only ID,ID` checks some cards (written to `play-check.partial.*`), `--one ID` prints one card's result, `--debug ID` its
state digests, `--timeout S` sets the per-card watchdog (30 s). The run is single-threaded and deterministic (a fixed seed
per card id) and takes about two minutes. It is not a `tests/run.py` suite: its output is a report, not a pass or fail.
`CARD_PLAY_CHECK_FAULT=crash:ID` or `hang:ID` makes that card kill or stall its process, a self-test of the watchdog
(the card is then `CRASH` or `TIMEOUT` and the run goes on with the next card).

## What it does

- **Setup.** A fresh Wild game with corpses enabled: the player has the card's class (Mage for a neutral card), 8 mana
  crystals (temporary mana pays for a dearer card), 10 corpses, 26 Health; the opponent is a Warrior (Mage when the card is
  a Warrior card) with a Fiery War Axe and 26 Health. Friendly board: Chillwind Yeti and a damaged River Crocolisk; enemy
  board: a damaged Yeti, a Wisp and a War Golem. The hand holds the opening draw, Fireball, Bloodfen Raptor, Circle of
  Healing and the card, right-most (Outcast). Decks are 30 plain cards of every type, the opponent's in reverse order.
  The text adds what it names: a plain minion of each minion type it names (both boards and hand), a Divine Shield,
  Deathrattle, Stealth or Taunt minion, a Silver Hand Recruit, a Wisp, an enemy Legendary, a friendly location, a weapon
  for the player, Armor for a card that spends Armor, a Frozen enemy, the Coin played first for Combo. A card with no
  legal play in that setup is tried again after a friendly Deathrattle minion, a friendly Beast and an enemy minion died
  and a minion on each side was Frozen (`primed setup` in the detail).
- **Play.** One fresh game for each legal option the engine offers for the card: every target and every Choose One
  branch (the right-most board position). Every choice after that (Discover, Adapt, choose a card) takes its first option.
- **Scripted turns,** the same in a control game where the card stays in hand: the turn ends; the opponent ends its turn;
  the player casts Circle of Healing, plays the Raptor, casts Fireball at the enemy Yeti and uses the Hero Power; the
  opponent plays a Yeti, casts Fireball at the River Crocolisk, uses its Hero Power and attacks with its strongest minion;
  the turn passes back. So start and end of turn, Dormant timers, summons, spells, heals, deaths and attacks happen.
- **Follow-up.** A minion attacks (the enemy hero, a minion it kills, a minion that survives), takes 1 damage and is
  destroyed, each step compared with a copy of the game where the minion was silenced first, so the difference is the
  minion's own text. A weapon attacks the enemy hero, a location is activated once per offered target, a hero card uses
  its new Hero Power. Then one more turn ends.

## Results

- `OK`: no exception, and the card changed the game (or its text, minus keywords that are just tags such as Taunt,
  Rush, Divine Shield or Spell Damage, has no effect to check).
- `EXCEPTION`: the engine threw (type, first frame, message, and the stage: setup, play, scripted turns, follow-up).
- `NO_LEGAL_PLAY`: the engine offers no way to play the card, also in the primed setup.
- `NO_EFFECT`: the card's text says it does something but nothing changed: a digest of both heroes (Health, Armor,
  Attack, Frozen, Immune), mana crystals and Overload, corpses, Hero Powers and their cost, weapons, every minion (stats,
  keywords, enchantment count), locations, hands and decks (card, cost, stats), secrets and graveyards, and where the card
  itself is, matched against the state before the play, against the control game at each scripted checkpoint, and against
  the silenced copy in the follow-up. When a Choose One branch changed nothing on all its targets, the detail names it.
- `TIMEOUT` (no result within the watchdog time) and `CRASH` (the card killed its process, a stack overflow) are found by
  the parent process, which then resumes with the next card in a new child process.

## Limits

- `NO_EFFECT` is a heuristic. A card whose effect needs something the setup lacks (a condition, a Secret, a Quest's
  progress, a card type in deck, a trigger on an event the script does not make, a later turn, a random roll) shows as
  `NO_EFFECT` while it is right, and the digest does not see everything (temporary mana, maximum mana, controller tags,
  the targeting rules, a weapon's keywords, a C'Thun buff). The triage below sorts those out.
- An `OK` does not mean the card is right: only that it did something, without an exception. Numbers, targets and
  timing are not compared with the card text; that is the card-by-card review's job.
- Every choice takes its first option, every play the right-most position, and Shatter cards play their first half.
- A card that transforms in hand into a helper card of the setup (Chameleos, Shapeshifter, Disguised K'thir) is not found
  in hand and shows as `NO_LEGAL_PLAY`.

## Counts by set and result

Run on 7538 cards in 00:01:28 (one thread; the cards run in a child process, and a new one resumes after a crash or a timeout).
The rows of the 11 cards fixed since (wild-flagged.tsv) were rerun with `--only` and updated by hand: 9 are now OK, and the two
Crusader Aura copies are NO_EFFECT because no friendly minion attacks in the script while the objective is up.

| set | number | cards | OK | NO_EFFECT | NO_LEGAL_PLAY | EXCEPTION | TIMEOUT | CRASH |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| **All** | | 7538 | 6446 | 1086 | 6 | 0 | 0 | 0 |
| **Standard** | | 1323 | 1155 | 166 | 2 | 0 | 0 | 0 |
| **Wild only** | | 6215 | 5291 | 920 | 4 | 0 | 0 | 0 |
| CORE | 2 | 133 | 132 | 1 | 0 | 0 | 0 | 0 |
| EXPERT1 | 3 | 245 | 233 | 12 | 0 | 0 | 0 | 0 |
| HOF | 4 | 24 | 18 | 6 | 0 | 0 | 0 | 0 |
| NAXX | 12 | 30 | 24 | 6 | 0 | 0 | 0 | 0 |
| GVG | 13 | 123 | 107 | 16 | 0 | 0 | 0 | 0 |
| BRM | 14 | 31 | 28 | 3 | 0 | 0 | 0 | 0 |
| TGT | 15 | 132 | 115 | 17 | 0 | 0 | 0 | 0 |
| LOE | 20 | 45 | 36 | 9 | 0 | 0 | 0 | 0 |
| OG | 21 | 134 | 112 | 22 | 0 | 0 | 0 | 0 |
| KARA | 23 | 45 | 38 | 7 | 0 | 0 | 0 | 0 |
| GANGS | 25 | 132 | 117 | 15 | 0 | 0 | 0 | 0 |
| UNGORO | 27 | 135 | 107 | 28 | 0 | 0 | 0 | 0 |
| ICECROWN | 1001 | 135 | 110 | 25 | 0 | 0 | 0 | 0 |
| LOOTAPALOOZA | 1004 | 135 | 120 | 15 | 0 | 0 | 0 | 0 |
| GILNEAS | 1125 | 129 | 104 | 24 | 1 | 0 | 0 | 0 |
| BOOMSDAY | 1127 | 136 | 114 | 21 | 1 | 0 | 0 | 0 |
| TROLL | 1129 | 135 | 105 | 30 | 0 | 0 | 0 | 0 |
| DALARAN | 1130 | 136 | 114 | 22 | 0 | 0 | 0 | 0 |
| ULDUM | 1158 | 135 | 103 | 32 | 0 | 0 | 0 | 0 |
| DRAGONS | 1347 | 140 | 107 | 33 | 0 | 0 | 0 | 0 |
| 1403 | 1403 | 35 | 29 | 6 | 0 | 0 | 0 | 0 |
| 1414 | 1414 | 135 | 123 | 12 | 0 | 0 | 0 | 0 |
| 1443 | 1443 | 135 | 118 | 17 | 0 | 0 | 0 | 0 |
| 1463 | 1463 | 20 | 15 | 5 | 0 | 0 | 0 | 0 |
| 1466 | 1466 | 170 | 140 | 30 | 0 | 0 | 0 | 0 |
| 1525 | 1525 | 170 | 141 | 29 | 0 | 0 | 0 | 0 |
| 1578 | 1578 | 170 | 126 | 44 | 0 | 0 | 0 | 0 |
| 1626 | 1626 | 170 | 138 | 32 | 0 | 0 | 0 | 0 |
| LEGACY | 1635 | 79 | 73 | 6 | 0 | 0 | 0 | 0 |
| CORE_MODERN (Standard) | 1637 | 289 | 267 | 21 | 1 | 0 | 0 | 0 |
| VANILLA | 1646 | 382 | 369 | 13 | 0 | 0 | 0 | 0 |
| 1658 | 1658 | 170 | 141 | 29 | 0 | 0 | 0 | 0 |
| 1691 | 1691 | 170 | 135 | 35 | 0 | 0 | 0 | 0 |
| 1776 | 1776 | 183 | 155 | 27 | 1 | 0 | 0 | 0 |
| 1809 | 1809 | 183 | 150 | 33 | 0 | 0 | 0 | 0 |
| 1810 | 1810 | 654 | 562 | 92 | 0 | 0 | 0 | 0 |
| 1858 | 1858 | 183 | 144 | 38 | 1 | 0 | 0 | 0 |
| 1869 | 1869 | 26 | 23 | 3 | 0 | 0 | 0 | 0 |
| 1892 | 1892 | 183 | 148 | 35 | 0 | 0 | 0 | 0 |
| 1897 | 1897 | 183 | 155 | 28 | 0 | 0 | 0 | 0 |
| 1898 | 1898 | 147 | 135 | 12 | 0 | 0 | 0 | 0 |
| 1905 | 1905 | 183 | 157 | 26 | 0 | 0 | 0 | 0 |
| 1935 | 1935 | 194 | 170 | 24 | 0 | 0 | 0 | 0 |
| 1941 (Standard) | 1941 | 22 | 17 | 5 | 0 | 0 | 0 | 0 |
| 1946 (Standard) | 1946 | 183 | 159 | 24 | 0 | 0 | 0 | 0 |
| THE_LOST_CITY (Standard) | 1952 | 183 | 149 | 34 | 0 | 0 | 0 | 0 |
| TIME_TRAVEL (Standard) | 1957 | 183 | 159 | 23 | 1 | 0 | 0 | 0 |
| 1980 (Standard) | 1980 | 164 | 146 | 18 | 0 | 0 | 0 | 0 |
| 1988 (Standard) | 1988 | 164 | 140 | 24 | 0 | 0 | 0 | 0 |
| 1994 (Standard) | 1994 | 135 | 118 | 17 | 0 | 0 | 0 | 0 |

<!-- triage: written by tests/card-play-check/triage.py -->

## Triage of the Wild cards

Of 6215 Wild cards (every set but the seven Standard sets and EVENT), 933 were not OK. Each is sorted in [wild-triage.tsv](wild-triage.tsv): a harness limitation (the setup or the digest cannot show what the text does) or a real card problem. The NO_EFFECT cards are sorted by rules on their text (`tests/card-play-check/triage.py`). The texts were then read by hand (all of them, except the triggers on a named card type, which were skimmed), and every card that looked wrong was checked with `--debug` and in the engine source. A rule only says why the setup could miss the effect; it does not prove the card right, so the card-by-card review still owns them.

After triage: 11 real problems ([wild-flagged.tsv](wild-flagged.tsv)), 922 harness limitations, 5282 OK.
All 11 are fixed since, each with a regression scenario in `tests/engine-proof/ParityFixesProof.cs` (`--parity-fixes-only`); their rows say so. This section is as triage.py wrote it before the fixes.

| verdict | reason | cards |
|---|---|---:|
| real | a real card problem, in wild-flagged.tsv | 11 |
| harness | a condition the setup does not meet | 429 |
| harness | a trigger on an event the scripted turns do not make | 191 |
| harness | an effect on a card type the setup lacks | 123 |
| harness | reviewed by hand: needs what the setup lacks (a random roll, a tag effect, a rule the digest does not see) | 92 |
| harness | a Secret or Quest that needs an opponent action or progress | 57 |
| harness | a cost, mana or deck effect the digest does not see | 24 |
| harness | needs a full board, an empty hand or deck, or more turns | 2 |
| harness | Shadow of Demise is only played after it transforms into a spell you cast | 1 |
| harness | needs three friendly Mechs that died; the primed setup kills no Mech | 1 |
| harness | transforms in hand into a card of the opponent's deck, a helper of the setup | 1 |
| harness | transforms in hand into an opponent's card, a helper of the setup, so the check cannot find it | 1 |

Patterns in the real problems: an enchantment the engine cannot apply to its target (a SET operator removed at turn start, Health on a weapon or a Hero Power), a trigger condition or target that reads the wrong entity (the event source, the trigger owner), a summon of the card's own id instead of its token, and copies (Classic `VAN_`, Core, Legacy) that do not play like their original.
