# Standard rewind

> **Status**: Implemented on `claude/project-thread-ikm0vr-rewind` (2026-12-18); the owner's PC checks are open (HANDOFF 3.17).

## What it does

The setting **Standard rewind** (config `[Formats] StandardRewind`, and the Options > SoloStone Options plank
"Standard Rewind: ...") picks a past moment of Standard. Off, the default, is today's Standard and changes nothing.
At a point (the date of a Standard change, 2016-04-26 Whispers of the Old Gods to 2026-10-20, 58 points):

- **Deck building**: a Standard deck may hold only cards legal at the point. The deck builder greys out the rest, and a
  Standard match refuses a deck that holds them (the message names the point and says to set the rewind to Off).
- **Matches vs the AI** (ordinary Standard only: not Classic, Wild, an encounter, a run fight, an Arena draft or a debug
  scenario) pass the point to the engine game (`GameConfig.RewindPoint`).
- **Random generation** in those matches (Discover, random minions of a cost, and every other `OfflineCardPools` draw)
  uses only the cards legal at the point.
- **The AI's deck**: the library deck the matchmaker picked keeps its legal cards. Each other card becomes a legal card
  of the same class (or neutral), the same type and the nearest cost, within the copy rules, in a seeded order.
- **Era stats**: cost, attack, health and durability are the numbers of that date where the balance history is known.
- Packs, the shop, progression, arena, the collection and the active meta do not change.

**Card text and behaviour are never rewound.** A card whose effect was changed plays with today's effect at every
point. The setting's text says so.

## Data: `data/formats/rewind-v1.json`

Built by `python3 -I tools/rewind/make_rewind.py` (deterministic) from `tools/rewind/standard-history.json` (the
research file, with its sources) and `tools/rewind/core-lists.txt` (the yearly Core lists from the hearthstone.wiki.gg
Core/<Year> pages). It writes `tools/rewind/rewind-v1-report.txt` with every gap and dropped row. Embedded in the
engine as `SabberStoneCore.Resources.RewindFormatV1.json`. Nothing in it came from a client.

Each point lists its expansion sets, its opened mini-sets (tag 1824 cards need their parent set and the mini-set) and
its core:

| Years | Core |
|---|---|
| 2016-2020 | Basic (set 2) and Classic (3) original ids (never the VAN_ copies), minus the Hall of Fame cards (set 4) dated on or before the point; Vanish and Mind Blast leave 2019-07-01. Hall of Fame Genn and Baku count only with The Witchwood in the point. |
| 2021-2025 | That year's Core list (Gryphon, Hydra, Wolf, Pegasus, Raptor), with the in-year changes (2023-09-28 Gadgetzan Auctioneer out; 2024-06-17 Genn and Baku in; 2024-10-10 Prince Renathal in). Any printing of a listed card is legal (identity match). |
| 2026 | Today's Core (CORE_MODERN, set 1637). |

Also: Death Knight cards only from 2022-12-06; event cards (set 1941) by their home set; the wave cards of a set
follow WildFormat's rule (not in today's Standard and not lifted: not legal).

## Engine

`SabberStoneCore.Model.RewindFormat` (the pattern of `WildFormat`):

- `Points`, `Find(id)`, `Current` (the plugin's setting; the API for a later meta-deck library), `IsLegal(card, point)`,
  `IsLegalNow(card)` (null when Off), `IsSetStandard`, `LegalCards(point)` (one printing per card), `Members`.
- Pools: `MatchRandomPool` and `OfflineCardPools` take the point only when the game's pool format is Standard and a
  point is set (`MatchRandomPool.Rewind(game)`), under the data key `rewind:<id>`. No point: every pool and pinned
  key is unchanged. The pool format stays `Standard`, so Standard-only rules (Build-A-Beast, Time Travel past pools)
  keep working.
- Era stats: dated entries (cost 48, attack 47, health 45, durability 187), from the research balance changes and
  `RetailBalance.Entries`. The value at point D is the `before` of the earliest change dated after D, else today's. A
  card's group is used only when its last `after` equals today's value (checked at load). When a set rotated with a
  nerf still on it and today's value is its pre-nerf one, an implicit revert at the rotation date is added.
  `RewindFormat.ForGame` swaps in a per-point clone of the card (the `RetailBalance` setters) in `Entity.FromCard`
  and `Generic.ChangeEntity`; clones and snapshots keep it.

Era entries per year (file): 2016 6, 2018 2, 2019 7, 2020 51, 2021 91, 2022 107, 2023 159, 2024 151, 2025 111,
2026 122 (807; 833 with `RetailBalance`).

## Plugin

`plugin/LocalCardCatalog.cs` `StandardRewind` (the setting's logic, deck legality, `MatchPoint`, `RestrictDeck`,
`DeckLegal`), `plugin/StandardRewindSettings.cs` (config), `plugin/NativeOptionsRewind.cs` (plank: click forward,
Shift-click back), `LocalProfile` (Standard deck refusal), `NativeUIProjection` (deck builder legality),
`NativeMatch` (point and AI deck), `ClientBridge` (`MATCH_RANDOM_POOL ... rewind=<id|off>`). `LocalCardCatalog.IsStandard`
is unchanged, so shop, progression and arena still use today's Standard.

## Limits

- Text and behaviour are today's. Era numbers are sparse before 2020 (15 entries for 2016-2019).
- Dropped from the balance history (listed in the report): 368 text or effect changes, 24 unresolved names, 43
  card/tag groups whose chain does not end at today's value.
- Core 2021 has 234 of the 235 cards the wiki page counts.
- The Time Travel past pools (`PoolScope.Past`) are unchanged; two direct pool paths (`PayloadRules`,
  The Fins Beyond Time) do not take the point.
- Legality by identity: an older or newer printing of a legal card is legal.
- The matchmaker still picks from the whole deck library; the AI deck is fixed up at match start (`BotTrace` logs the
  replaced count) unless a meta deck legal at the point stands in (below).
- `GameConfig.RewindPoint` is a new serialized field, so the engine snapshot fingerprint changes (not pinned).
- The plank's text has no zhCN string yet (English fallback).

## Tests

- `tests/engine-proof` `--rewind-only` (`RewindFormatProof.cs`): data, legality, pools, era stats through draw, hand,
  summon, clone and snapshot, and Off unchanged.
- `tests/native-match-logic` `--standard-rewind-only` (`StandardRewindTests.cs`): the setting cycle, deck legality,
  `MatchPoint`, `RestrictDeck`.

## Meta-deck AI opponents

HANDOFF [3.19](../HANDOFF.md#319-meta-deck-ai-opponents-claudeproject-thread-ikm0vr-meta-ai-on-the-standard-rewind-branch-2026-12-18-the-owners-pc-checks-are-open).
`data/npc/meta-decks-v1.json` (generated by `tools/meta-decks` from the researched deck codes) holds 296 meta decks with
their era block (`legalAt`: the points whose legality every main-deck card passes, computed with `RewindFormat`).
`plugin/Npc/World/MetaDeckLibrary.cs` loads it as a separate library (admission `meta`); at match start
`NpcWorldRuntime.WithMetaDeck` swaps the matchmaker's deck for one of them (`LocalLadder`, Standard and Wild ladder and
Casual).

- **Pool**: at a point, the decks legal there (era block and `StandardRewind.DeckLegal`) of the era whose snapshot is the
  closest on or before the point (the earliest after it when none is before); Off, today's Standard decks of the latest
  era; Wild, every deck legal under both Wild rules, in `WildSharePercent` (50) of the matches. The NPC's class when the
  pool has it; a seeded pick (`StableSeed`, the encounter's match seed). Empty pool: the matchmaker's deck and `RestrictDeck`.
- **Plan**: `tags.archetype` = the researched plan, so `AutoDeckPlan.Derive` gives the archetype's aggression curve (aggro
  values face from turn 1, control late or when the opponent is low), evaluator weights (own life, enemy life, board),
  mulligan keeps (aggro keeps every cheap card and 3-drops vs control; slower decks keep cheap removal vs aggro and a draw
  card vs control), AoE and removal holds, finisher holds (not aggro) and the search style (`StyleFor`). No knob was added.
- **What the AI cannot express**: a combo deck's assembly (holding pieces for an OTK, counting a combo's damage, playing
  around a win condition); per-deck hints (`PlanHints`, Discover preferences) that only hand-written plans have; tempo
  vs midrange beyond the curve and weights; a control deck's long-game plan (fatigue, card-advantage counting, saving
  specific removal for specific threats beyond the cost thresholds); Highlander, Quest and sideboard-choice strategy;
  matchup knowledge beyond the class prior.
- **Coverage**: no meta deck at 2016-04-26 to 2017-04-06 (no codes before Frozen Throne) and at 2026-03-17 and 2026-05-05
  (the researched Timeways decks rotated, no later codes until Violet Hold); today's Standard has the 9 Violet Hold decks;
  Wild has 16 (the offline Wild opens a few sets). 11 decks are legal at no point because of rewind data gaps: the Demon
  Hunter Initiate cards now carry the Legacy set (1635), and the 2024 class Gift cards (`GIFT_*`) are not in the Core 2024
  list. Tourist decks (Perils in Paradise) are dropped: deck building has no Tourist rule.
