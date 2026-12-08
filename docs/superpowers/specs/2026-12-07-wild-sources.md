# Wild format: sources (W0)

The source list for the Wild plan's research items (`docs/superpowers/plans/2026-12-07-wild-format-and-old-expansions.md`).
Each wave's exclusions and exposure summaries go in `2026-12-07-wild-sources-w<N>.md`. Pages were read on 2026-12-07/08.

## C2: the deck copy limit across printings of one card

**Finding.** In Wild, every printing of one card counts toward one copy limit: two copies (one of a Legendary) across all of
its printings together.

**Sources.**
- hearthstone.wiki.gg, [Core set](https://hearthstone.wiki.gg/wiki/Core_set), "Notes": the original and Core versions "are
  associated; therefore you can only bring either 2 copies of either of them" (example: Annoy-o-Tron, two Core, two Goblins
  vs Gnomes, or one of each). Both versions are also one card for Highlander conditions.
- hearthstone.wiki.gg, [Caverns of Time](https://hearthstone.wiki.gg/wiki/Caverns_of_Time) (set `WONDERS`), "Notes": "Both
  the original and Caverns of Time versions are associated", "therefore you can only use a total of 2 copies of them in
  decks".
- hearthstone.wiki.gg, [Deck](https://hearthstone.wiki.gg/wiki/Deck), "Construction": "The deck can only include 2 of each
  card (including regular and premium quality versions), and only 1 of each Legendary card." It says nothing on printings.
- The client's tag 1413 (DECK_RULE_COUNT_AS_COPY_OF_CARD_ID) encodes the same rule for the Core reprints that carry it.
- hearthstone.wiki.gg, [Legacy](https://hearthstone.wiki.gg/wiki/Legacy): no sentence on copy limits. A LEGACY card and an
  EXPERT1 card of one name do not occur here: each card has one original id (sets 2, 3, 4 or 1635), and the Classic-format
  copies (`VAN_`, set `VANILLA` 1646) are in no format (D4).

**What the code did.** `LocalCardCatalog.CopyGroup` (tag 1413, then the Core progression's copy group) groups a Core reprint
with its original. It does not group a Caverns of Time reprint (`WON_*`, linked to its original by tag 858 only) with its
original, nor a Core reprint of a `WON_` card (`CORE_WON_351`, tag 1413 to `WON_351`) with the original that `WON_351`
reprints (`CFM_325`).

Measured with every planned set opened (a scratch run over the engine cards, `WildFormat.OverrideOpenedForHarness` with all
38 sets):
- At W0 (no set opened), 82 groups of Wild-legal cards share an engine identity (`Card.Identity`, #225); `CopyGroup` already
  groups all 82 alike.
- With every set opened, 362 such groups; 113 were split by `CopyGroup`, and every one of them holds a `WON_` card. No other
  pair is split.
- Over the Standard cards (1188), grouping by identity is the same partition as `CopyGroup`.
- Over all engine cards (not only legal ones), identity joins 1,062 more groups (for example `VAN_` Classic-format copies,
  older Core-year reprints and `WE1_` cards). None of them can be in a Wild deck, but adventure and NPC decks may hold such
  ids, so the join is limited to Wild-legal ids.

**Change.** `LocalCardCatalog.WithinCopyLimits` keeps its `CopyGroup` check and adds a second over the deck's Wild-legal ids,
keyed by the engine identity of the copy group's card (`WildCopyKey`). Before WONDERS opens it refuses nothing new: among
Standard cards and the Wild-legal cards of every other set it groups exactly as `CopyGroup`. Test:
`tests/shop/WildDeckRulesTests.cs` `CopyLimitAcrossPrintings`.

## Exposure harness self-check (W0.8 step 3)

`bp.sh wildset HOF 1`, `2`, then `bp.sh same wildset-HOF`, on 2026-12-08:

```
S set=HOF cards=23 unplayed=0 games=16 faults=0 fallbacks=0 swallowed=0 snapshots=0 snapfail=0 poolsha=-
```

Run 1 = run 2 (identical, 0 stderr bytes). HOF has no pack (`poolsha=-`) and no Discover or Choose card came up in its
games, so the snapshot path was checked once more on Discover cards outside the pass rule: `GAMES=2 bp.sh wildcard LOE
LOE_029,LOE_003,LOE_115 1` gave `snapshots=11 snapfail=0`, `unplayed=0 faults=0 fallbacks=0 swallowed=0`.
