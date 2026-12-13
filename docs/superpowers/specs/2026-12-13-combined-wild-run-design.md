# The combined Dungeon Run goes Wild: rewards, shared unlocks, every card legal

Status: owner goal set 2026-12-13 (see "Owner goal"); decisions below were taken without the owner, who reviews the
question list (`handoff/combined-wild/questions.md`) afterwards. Recon of the current code:
`handoff/combined-wild/recon.md` (a copy of the session's recon, with `path:line` for every claim).

## Owner goal (verbatim)

> begin implementing the combined dungeon run with gold, dust, and pack rewards that improve the farther the player
> gets. anything unlocked in a retail adventure also shows as unlocked in the combined mode. Combined runs can unlock
> more, but they never change the retail adventures. Don't worry about balance in the combined run mode. This mode
> should lean into the ridiculousness of having every card be legal at the same time. Each class should have 3 brand
> new decks made for this mode as well as the option to create your own deck. The decks should only start with the same
> amount of cards as retail dungeon runs. But these decks should take advantage of the wild card selection. (Use the
> classes historical meta deck recipes as your base for these decks). You'll have to create new buckets or expand
> current ones to include all the new valid cards. Feel free to add new treasures, tavern options, twists, bosses, or
> hero powers, as long as it encourages a certain playstyle that isn't supported enough or fills in any design gaps
> with the larger card roster. If you are unsure, make note of the question, make a decision and keep working.

Earlier owner answers that still bind: the combined mode is the one place that holds every adventure's heroes, powers
and treasures; unlock sharing is one-way (retail -> combined). Standing rules (HANDOFF section 6, AGENTS.md): no money,
no servers, no client files; Standard, the five retail adventures and the Wild format's own pools do not change.

## Goals

- G1 **Every card legal.** A new run uses the *Wild ruleset*: its draft, its starter decks, Build Deck and the random
  card pools inside its matches draw from the *combined universe* (D1), several thousand cards across every era.
- G2 **New buckets.** Every universe card a class can play is offered by at least one draft bucket for that class.
- G3 **33 new starter decks.** Each of the 11 class rows gets 3 brand-new 10-card decks based on that class's
  historical meta recipes, built to exploit cross-era Wild synergies. Build Deck stays, with the universe as its pool.
- G4 **Run-end rewards.** Gold, dust and packs, paid once per run, growing with how far the run got.
- G5 **One-way unlock sharing.** What a retail adventure unlocked shows as unlocked in the combined mode; combined
  runs unlock more; nothing in the combined mode ever writes retail state.
- G6 **New content for the bigger roster.** Treasures, tavern options, twists, bosses and hero powers that support
  playstyles the old roster could not (Highlander, Quests, Jade, C'Thun, Odd/Even, Corpses, Outcast, Galakrond ...).

## Non-goals and anti-goals

- Non-goals: balance (owner); new client art or assets (impossible: no client files); Heroic modes, chapters, crowns
  or retail counters inside the combined mode.
- Anti-goals (a failure even if it works): any change to retail adventure saves or behaviour; any change to Standard
  or to the Wild format's own pools and packs; a card offered in a run that faults in play (the exposure sweep keeps
  these out, D6); a legacy run already in progress changing under the player; existing verify baselines drifting
  because legacy behaviour changed (legacy stays byte-identical; only new suites and declared pins move).

## Decisions

- **D1 The combined universe.** A card is in the universe when it is a collectible deck card the engine implements and
  the wave gate admits (`WaveGate.Implemented`), its set belongs to the Wild format's set list
  (`data/formats/wild-v1.json`, any state: opened or not) or to Standard, it is not in an ignored set (hidden Core
  copies, Classic-format copies) or a never-Wild set, and it is not on the exclusion list (D6). The legacy combined
  pool's cards are also in it. So the universe is far wider than today's Wild format (2489 cards): unopened sets such
  as GvG, TGT, LoE, Boomsday or Uldum are in, because the owner asked for every card at once and the run layer
  admits each card for the fair AI anyway. One engine API answers membership: `CombinedUniverse.Allows(Card)`.
  [Question Q1]
- **D2 Rulesets, not a new mode.** `DungeonRunState.Ruleset` (append-only, absent = `legacy`). New runs started from
  the game use `wild`. A legacy run in progress finishes as legacy. `DungeonRun.NewRun` keeps `legacy` as its
  default so every verify suite and baseline that builds runs directly stays byte-identical; the plugin passes
  `wild`. A BepInEx switch `[DungeonRun] Ruleset = wild|legacy` (default wild) is the escape hatch. [Q2]
- **D3 Wild catalog.** A second generated catalog, `catalog-wild-v1.json`, from the same tool: all v1 entries
  unchanged plus rule-built entries (class x theme: keyword, race, spell school, mechanic family, cost shape) and
  curated archetype entries (Highlander, Jade, C'Thun, Quests, Odd, Even, Galakrond, Discard, Big Spells, Corpses ...).
  Rules live in a new reference file; the output is never hand-edited. `catalog-v1.json` stays byte-identical.
- **D4 Class-row decks per ruleset.** In the Wild ruleset a class row offers its 3 new decks plus Build Deck instead of
  its 3 legacy decks plus Build Deck, so `deckOptions` stays 3 and the native playmat's pouches fit unchanged. Unlock
  keys stay the class ladder's (`<cls>_floor3` deck 2, `<cls>_floor5` deck 3), so retail-shared keys open them too.
  Hero rows and dual-class catalog rows keep their retail-derived decks and draft from the Wild catalog. [Q3]
- **D5 Rewards.** Paid by the plugin when a random-seed run ends (win, loss, concede or abandon), once per run seed,
  with a receipt on the profile (the Arena precedent). Typed-seed runs pay nothing (the stats rule). R13 is amended.
  Table by bosses beaten `b` (0-8; a win is 8):

  | b | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 (win) |
  |---|---|---|---|---|---|---|---|---|---|
  | gold | 10 | 25 | 40 | 60 | 80 | 105 | 130 | 160 | 250 |
  | dust | 0 | 10 | 25 | 40 | 60 | 85 | 110 | 140 | 200 |
  | packs | 0 | 0 | 1 | 1 | 2 | 2 | 3 | 3 | 5 |

  Each major cleared (the Heist finale, a Plague Lord, a nemesis) adds 25 gold and 25 dust. Pack types are drawn
  from the run seed among the types the player can open now (`FairPackRules.IsOpenable`: Standard sets, Legacy,
  opened Wild sets with a resolved booster), so the packs open in the same client. [Q4]
- **D6 The exposure sweep and the exclusion list.** Before a card reaches a run it must have been played: a sweep
  plays every universe card that the Wild format's own exposure tests have not covered, in real engine games with the
  fair AI on both sides through the run setup path. A card that faults, falls back or swallows a leaf exception goes on
  `data/dungeon-run/wild-exclusions-v1.json` with its reason (generated; never hand-edited). Fixing those cards is the
  Wild project's per-set work, not this one's. [Q5]
- **D7 Random pools inside run matches.** Wild-ruleset matches set `RunPoolsLegacy = false` and use the universe as
  the random-card pool (Discover, "random minion" and the like), so a Discover can find any era.
- **D8 One-way sharing.** A pure projection `RetailUnlocks.Project(retail progress) -> set of combined unlock keys`
  from a generated-and-validated mapping table (`data/dungeon-run/retail-unlocks-v1.json`, one row per retail
  predicate: LOOT crowns per class, MH hunter run wins, Rumble crowns per shrine class, Heist `DeckOpen` /
  `PowerOpen`, Tombs decks, powers and `SignatureOffered`). `IsUnlocked` answers `profile.Unlocked` OR the
  projection, evaluated live; the projection is never written into `dungeon-run.xml` and the retail store is opened
  read-only. Retail things with no combined counterpart are listed in the table as `none` with a reason.
- **D9 New content.** Each item states the playstyle it supports and passes the HANDOFF completion bar (script, a
  regression playing it through run setup with the fair AI, admission). Planned set, refined in its chunk:
  - Bosses "Ghosts of the Meta": historical meta decks played at full 30 cards by bosses (one per class), drawn into
    acts 2-3 of the Wild ruleset.
  - Tavern: a Wild pack stall (open a 5-card random universe pack, keep one) and a meta shipment (two cards from the
    class's meta recipes).
  - Treasures for Highlander, Quests, Odd/Even, Jade, C'Thun, Corpses and Outcast decks.
  - Twists that use every-card-legal randomness (a random Legendary from any era each turn, era-locked acts).
  - Hero powers only where a class lacks a fitting option for one of its new decks.

## Order of work

1. Foundation: ruleset field, `CombinedUniverse`, validator and Build Deck pool per ruleset, Wild random pools.
2. Wild catalog (buckets) and 33 starter decks.
3. Rewards and one-way sharing (independent of 1-2).
4. Exposure sweep and exclusion list.
5. New content (D9).
6. Docs (design record, HANDOFF section), full suites once, one whole-branch review, one fix batch, test package.

## Acceptance

- A new run from the game is Wild: its first draft can offer a card from a set the legacy pool never had, its class
  rows show the 3 new decks, a Discover in its match can find any era.
- Every universe card is a member of an offerable Wild bucket for each class that can play it (generator check).
- Run end pays exactly the table's amounts once; a replayed end pays nothing more; typed seeds pay nothing.
- With a retail save that unlocked a Heist deck, that deck is unlocked in the combined picker; the retail file's bytes
  are unchanged after any number of combined runs.
- Legacy: every existing verify baseline and public suite gives the same result as before this branch (except the
  pins this spec declares, each listed in the HANDOFF section with its reason).
</content>
</invoke>
<invoke name="Bash">
<parameter name="command">S=/tmp/claude-0/-home-user-SoloStone-wip/17cd0c92-5ca0-5f23-99aa-03b6556206e0/scratchpad; mkdir -p /home/user/wt/combo/handoff/combined-wild && cp $S/combo/recon.md /home/user/wt/combo/handoff/combined-wild/recon.md && cat > /home/user/wt/combo/handoff/combined-wild/questions.md <<'EOF'
# Combined Wild run: questions for the owner

Each question has the decision taken so the work could go on. Answer any you disagree with.

- **Q1 Which cards count as "every card"?** Decision: every collectible card the engine implements from every Wild
  set, opened or not, plus Standard, minus the hidden Core copies and Classic-format copies and minus cards the exposure
  sweep catches faulting (D1, D6). So GvG, TGT, LoE, Boomsday, Uldum and the rest are in the combined mode even though
  their packs are not open in the Wild format yet.
- **Q2 Legacy runs.** Decision: the old combined pool stays as a `legacy` ruleset only for runs already in progress and
  for the old tests; every new run is Wild. A config switch can bring legacy back. No picker toggle.
- **Q3 What happens to the old 3 decks per class?** Decision: in Wild runs the 3 new decks replace them in the picker
  (the playmat has room for 3 + Build Deck). The old decks remain in the data for legacy runs. Hero rows (hunters,
  Rikkar, Heist heroes, Tombs explorers) keep their own retail decks but draft from the Wild buckets.
- **Q4 Reward amounts and pack types.** Decision: the table in the design (10-250 gold, 0-200 dust, 0-5 packs; +25/+25
  per major), pack types random among the packs you can open now, paid on every run end including a loss.
EOF
echo ok