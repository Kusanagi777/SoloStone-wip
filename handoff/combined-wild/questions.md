# Combined Wild run: questions for the owner

Each question has the decision taken so the work could go on. Answer any you disagree with.

Answers (2026-12-13, the owner asked for them to be answered): every decision stands as written unless its entry has an
**Answer** line below. Q28 and Q31 wait on the live client test.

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
- **Q5 Cards that fault.** Decision: the exposure sweep excludes them from the combined mode with a reason; fixing them
  is left to the Wild project's per-set waves.
- **Q6 Cards the wave gate still holds.** 208 collectible cards of the Wild sets (131 of the 135 Descent of Dragons
  cards, 48 of Uldum, and others) are stubs the engine does not script yet, so `WaveGate.Implemented` keeps them out
  of the universe (D1 names the gate). Decision: out until a wave scripts them; each comes in by itself then.
- **Q7 Legacy pool cards the engine rule leaves out.** Five legacy pool cards fail the engine's rule: CORE_FP1_011 (a
  hidden Core copy) and EX1_180, EX1_189, EX1_577, EX1_614 (never Wild). Decision: Wild runs may still draft and hold
  them (D1 keeps every legacy pool card), but random effects in Wild run matches never generate them: the engine pool
  knows no run data, and the never-Wild reasons are generation hazards.
- **Q8 Barrens Stablehand in Build Deck.** A legacy Build Deck offers EX1_188 (the active meta admits it); a Wild run's
  does not (never Wild: unbounded random Beast generation). Decision: out of Wild runs.
- **Q9 Odd deck cards.** Sideboard cards (E.T.C., Zilliax), Fabled bundles, deck-size cards, Aya, rune-cost drafts and
  cards the admission table refuses stay refused in Wild runs by the run checks that already refuse them; treasures
  that are not collectible (Excavate, Kazakusan, Whizbang) are not deck cards. Decision: keep all of these out; a
  10-card run deck cannot carry them.
- **Q10 The boss's Secret guess in Wild runs.** The fair AI guesses the player's Secrets from the cards the run could
  hold. A Wild run can hold any Secret of the universe, so the guess is left open (no prior), as for an open pool.
  Decision: open.
  **Answer:** Superseded by Q42: a Wild run's boss starts from the open class Secret pool, not from no prior.
- **Q11 Where the reward table lives.** Decision: `data/dungeon-run/rewards-v1.json`, its own file, not `run-v1.json`:
  an edit to `run-v1.json` would stale the generated catalog's source hash and the restoration ledger. The plugin
  refuses to start the mode if the table fails its checks (9 rows, 0-8 bosses, never decreasing).
- **Q12 Bosses beaten on a long act run.** Decision: a won run counts 8. Any other run counts its won fights from its own
  fight record, scaled to the table: `wins x 8 / fights`, rounded down and capped at 7 (16 fights on acts-v4t, 19 on
  acts-v4h; a legacy run's 8 count as they are). An escape (ULDA_111) is no win; a script's no-loss ending is.
- **Q13 Runs that pay nothing.** Decision: a typed seed, and a run abandoned before its first fight. A run with one lost
  fight pays row 0 (10 gold). A finished run from before this build is paid once, on the first load.
- **Q14 Pack types.** Decision: drawn from the run seed among the pack types the profile can open now
  (`FairPackRules.IsOpenable`); if none can be opened the packs are dropped and gold and dust still pay (logged).
  The receipt (seed, amounts, packs) lives in the profile, as Arena's does.
- **Q15 Which retail progress opens which combined content.** Decision: the mapping in
  `data/dungeon-run/retail-unlocks-v1.json` (built by `tools/retail_unlocks.py`). A Dungeon Run or Rumble Run crown and
  a Monster Hunt run win open the class row's whole ladder (floor 3, 4, 5 and win); four crowned classes in one
  adventure open its challenge key; Heist and Tombs decks, powers and signature treasures open their combined
  counterparts, per mode (Normal and Heroic each). Card backs, owed packs, chapters, the shrine offer, the final
  challenge and the upgraded basic power have no combined counterpart and open nothing.
- **Q16 A key that gates several things.** Decision: a shared key opens everything it gates in the combined mode (e.g.
  a Heist hero's win key opens both the deck and the hero power the combined data gates on it). So a retail unlock
  always shows, and can open a little more than the retail mode did.
- **Q17 UnlockEverything.** Decision: the retail `[Adventures] UnlockEverything` switch is not progress and opens
  nothing in the combined mode.
- **Q18 "Unlocked this run".** Decision: lists only keys the combined run earned itself, even if a retail unlock had
  already opened the same content. Keys shared from retail are never saved in `dungeon-run.xml`.
- **Q19 Odd/Even, Galakrond and several Highlander payoffs have no bucket (C2).** Decision: no bucket, because the
  cards are not draftable: Baku and Genn (and most odd/even payoffs) are refused by the admission table
  (`unclassified`), Galakrond and Invoke cards are not in the universe (wave-gated), and Dragonqueen Alexstrasza, Reno
  the Relicologist, Elise the Enlightened, Sir Finley of the Sands and Dinotamer Brann are missing from it. The
  Highlander bucket keeps the payoffs that are admitted. A bucket appears by itself once the cards are admitted.
  **Answer:** Superseded by Q39 and Q40: Baku, Genn and the odd/even payoffs are admitted and have an "Odd & Even" bucket; the Galakrond and missing Highlander payoffs still wait on the wave gate.
- **Q20 Death Knight rune-cost cards (C2).** Decision: the existing rule stays, so the 155 Death Knight cards with a
  rune cost are never drafted. Death Knight gets 19 rule-built buckets from its cards with no rune cost and the neutral ones.
  **Answer:** Superseded by Q40: Death Knight rune-cost cards are drafted through rune buckets while the deck keeps 3 runes or fewer.
- **Q21 Wild catalog weights (C2).** Decision: `wild-buckets.json` weights: catalog-v1.json entries x3, neutral
  rule-built entries x1, and each class's own buckets one weight chosen so that v1 entries hold about 30% of offer
  weight. Measured over 2000 Wild first drafts: 30.2% of offer slots are v1 entries (28.0% to 33.0% per class).
- **Q22 Neutral-coloured multi-class cards (C2).** Decision: Gadgetzan tri-class, Scholomance and Darkmoon dual cards
  (32 cards) go in the class buckets of each class that may play them, not in neutral buckets.
- **Q23 Big buckets split by cost, then by release years (C2).** Decision: a bucket over 60 cards splits into Cheap
  (1-3), Mid (4-6) and Big (7+); a band still over 60 splits into consecutive release years, labelled like
  "Battlecry '22-23 (Cheap)". Such neutral labels drop the "Neutral" prefix to stay within 26 characters.
- **Q24 What stays on catalog-v1.json in a Wild run (C2).** Decision: the catalog draft, the tavern's catalog cards,
  generated starters (`DungeonRunValidator.GeneratorPool`, through `DungeonRunData.BundlesFor`) and the Secret-mechanic
  check (`MechanicHolds`, which for a Wild run is `WildSecretsHold`) read the Wild catalog, as Q41 says. Only the admission
  table's design-time deck sources (`CatalogDeckSourceCards`, the legacy-ruleset boss's Secret prior; a Wild run's boss
  keeps the open Secret pool) still read catalog-v1.json, and the legacy-bundle fallback reads pool-v1.json's fixed
  bundles as before. Rule-built entries never require the Secret mechanic. (Corrected in the C8 fix batch: the first
  wording said generated starters and `MechanicHolds` read catalog-v1.json.)
- **Q25 Where the Wild deck lists live.** Decision: each class row's Wild decks are a `wildDecks` map in
  `data/dungeon-run/decks-wild-v1.json`, not a field on the rows of `run-v1.json`: `run-v1.json` is a hashed input of the
  generated `catalog-v1.json` and the restoration ledger, which stay byte-identical (D3).
- **Q26 Quest Mage instead of Freeze Mage.** Decision: Mage's third starter is the Quest ("Exodia") Mage, Open the Waygate
  with spell generators; Freeze Mage stays in the recipe book with no seeded deck. Open the Waygate goes to the opening
  hand and completes in an engine game; Arcane Missiles would kill a 10-health act-1 boss before the quest finished.
- **Q27 Deck swaps for legality.** Decision: cards the Wild run cannot offer were swapped for the nearest legal card:
  Selective Breeder for Ramming Mount, Dinotamer Brann for Hydralodon (Reno Hunter), Totemic Surge for Draenei Totemcarver,
  Sightless Watcher for Eye Beam, one Innervate for Druid of the Swarm, and Power of the Wild as its Core print. The
  deck-dependent cards (Selective Breeder, Brann, Sightless Watcher) also have no admission class yet.
- **Q28 Display card.** Decision: each starter's display card is its signature card, listed first, because the picker
  pouch shows the deck's cards in list order. Not yet checked on a live client.
  **Answer:** Open until the live test shows the picker pouch.
- **Q29 Recipe book prints.** Decision: recipes name the print the Wild run can offer (for example the Core print of
  Power of the Wild); a recipe card the run cannot offer is marked with its reason. A broken recipe is set aside with a
  log note and never stops the run data from loading.
- **Q30 Starter shape rules in the validator.** Decision: a Wild starter with 3 copies, 2 of a Legendary, more than 2
  cards costing 6 or more, a hero card or no display card now fails run data validation, which turns the mode off like
  every other data error.
- **Q31 Ghost portraits for Death Knight and Demon Hunter.** Decision: these classes have no alternate basic hero card,
  so their ghosts show a collectible hero card (TOY_829 and AV_204) as the portrait. In the match the card carries the
  ghost's name. The plan checks 0 starting Armor.
  **Answer:** Open until the live test shows the ghost portraits.
- **Q32 Ghost archetypes that could not follow the rule.** Decision: Shaman plays Control Shaman, because the Evolve
  recipe has 29 cards and the Totem recipe has unscripted cards. Death Knight plays Frost, because the Blood recipe is a
  40-card deck.
- **Q33 Every-Card Grimoire's "once per turn".** Decision: the active treasure is a 2-Mana deck card that Discovers a card
  from any set and shuffles itself back into the deck, so it returns at most once per draw. A deck card has no "once per
  turn".
- **Q34 Era Swap's pick.** Decision: Bob shows 3 deck cards that have a target, never a treasure card, and the player
  picks one. This is the tavern's usual pick flow, not a pick from the whole deck.
- **Q35 New hero powers.** Decision: none. Every class row keeps its 3 powers, and the new ghost decks fit them.
  **Answer:** Stands: the 33 decks fit the existing powers, and a new power would add scripts and checks without filling a gap.
- **Q36 A Wild-only admission table.** Decision: the 232 cards the main admission table left unclassified or refused in
  Wild runs get Wild rows of their own (`DungeonRunAdmission.Wild.cs`, 16 mechanic families), read only by a Wild-ruleset
  run and by the Wild catalog tool. Legacy and catalog runs keep the main table's verdicts unchanged (c-admission pins them),
  so a card such as OG_254 Eater of Secrets is refused in a legacy run and admitted in a Wild run.
- **Q37 Hidden-choice cards stay refused.** Decision: Okani, Rhythm and Roots, Ancient Augur, Ghastly Gravedigger and the
  others of `wild-hidden-choice` (7 rows, 6 cards) stay out of Wild runs: their secret choice lives where the boss's fair
  view would see it. They come in once the fair view redacts those choices.
- **Q38 Cho'gall and Broxigar refused.** Decision: Cho'gall (YOG_530) would add a random anomaly on top of the run's own
  global rules, and Broxigar (TIME_020) is Fabled, whose extra cards join only by deckbuilding; both stay refused. The 4
  deck-size cards (Prince Renathal, Whizbang's Experimental Decks, Timethief Rafaam, Azalina Soulsever) and the 4
  deckbuilding cards (E.T.C., Zilliax Deluxe, King of the Underbelly, Beatrix) also stay refused: a run deck has no size
  rule and no sideboard.
- **Q39 Odd & Even buckets.** Decision: Baku the Mooneater, Genn Greymane and the "only odd/even-cost" payoffs share one
  "Odd & Even" bucket per class that has a payoff (Druid, Mage, Priest, Shaman: 3 cards each, the rule's own minimum is 3).
  Baku and Genn are also in the neutral buckets for every class. Start of Game reads the run deck after the mulligan, as in
  retail. Baku upgrades only a power the upgrade table knows (the basic powers, Death Knight and Demon Hunter): the custom run
  powers (Rootcall, Rimebite and the others) are not upgraded, as with Justicar's Ring.
- **Q40 Death Knight rune buckets hold rune cards only.** Decision: in the Wild catalog a rune-cost card is only in a rune
  bucket (Blood, Frost, Unholy, Blood & Unholy, Rune Mixes), and the draft offers a rune bucket's cards only while the deck
  keeps 3 runes or fewer (the starter's runes count). A deck that starts on 3 runes of one kind only ever sees its own
  rune's cards. Death Knight entries keep the low class weight the catalog gives them, so over 200 seeded runs about 0.8
  rune cards are drafted per run.
- **Q41 Generated starter decks stay rune-free.** Decision: a generated Wild starter (the Build Deck generator) reads the
  Wild catalog now, but still takes no rune-cost card, so it never has to pick a rune set before the draft.
- **Q42 The Wild boss's Secret prior.** Decision: in Wild runs the boss reasons over the open class Secret pool (Standard
  collectible class Secrets the policy allows), widened to every implemented Secret once the history shows Secret
  generation. Old-set Secrets a Wild run player drafts are not in the starting prior; the boss still sees them when played.
- **Q43 Nozdormu the Eternal admitted.** Decision: CS3_035 is admitted in Wild runs; its Start of Game (turns of 15
  seconds when both decks hold it) does nothing in a run, since boss decks never hold it, and it plays as a 7-mana minion.
- **Q44 Unplayable cards leave the universe.** Decision: a swept card no harness game played (after the wildset run and
  three wildcard rounds) is excluded as `unplayable`, because D6 lets a card into a run only once it has been played. That
  takes out 8 cards: three 12-Mana Protoss minions (SC_756, SC_758, SC_762); two Start of Game cards that never reach
  the hand (DMF_254 breaks into pieces, TOY_700 swaps the deck); ETC_320, which needs a friendly Divine Shield minion and
  was never cast; and the two sideboard cards the harness cannot build a deck for (ETC_080, TOY_330).
  **Answer:** Partly superseded by Q49: C'Thun, the Shattered and the four cards Q49 lifts are back in the universe; Splendiferous Whizbang and the two sideboard cards stay out.
- **Q45 A failed snapshot counts as a fault.** Decision: a Discover or Choose that does not survive a save and load
  (`snapfail`) puts its card on the list with reason `fault`. The list's schema has no `snapfail` reason, and a run saves
  and reloads its games.
- **Q46 Shared suspects.** Decision: when a fault or fallback cannot be pinned on one card after two wildcard rounds over
  the cards played in that game, every game in the set with the same exception is compared. The cards all of them played
  (the side that fell back, for a fallback) are excluded: SCH_147 and SCH_307 (a fallback), VAC_438 and VAC_947 (a
  snapfail). This may take out a card that is not at fault.
- **Q47 The harness's own crash on Old God activations.** Decision: the engine's `PlayerTask.ToString` throws for an
  `ActivateOldGodTask`. The exposure harness now prints that task itself and no longer faults on it, so no card is
  excluded for it. The engine bug is left to the Wild project; live play does not format tasks.
  **Answer:** Fixed: `PlayerTask.ToString` prints an Old God activation as `[ACTIVATE_OLD_GOD] <card>[P<n>]` (pinned in `tests/engine-proof` B16), and the exposure harness's workaround is gone.
- **Q48 Sweep by print, against the Wild format's pool.** Decision: the sweep plays every universe print that is not
  Standard, not in the legacy pool and not played in a `bp-wild*` record. It uses the Wild exposure harness as it is (the
  Wild pool, the set opened for that process), not the combined pool through the run setup that D6 describes; the
  `c-wild-run` game covers the Combined pool. Classic cards that the harness plays only as filler are swept as their
  own set.
- **Q49 Sweep exclusions that may be innocent (merge).** Decision: C'Thun, the Shattered (DMF_254) stays in the universe:
  its Start of Game breaks it into pieces before any draw, so no sweep game can draw it, and `c-wild-admit` S plays it
  through the run setup (`PROVEN_ELSEWHERE` in `tools/wild_sweep.py`). Carrier (SC_756, 12 Mana), Colossus (SC_758, 12)
  and Mothership (SC_762, 12) and Spotlight (ETC_320, needs a friendly Divine Shield minion) stay excluded as
  "unplayable": they were drawn 22-23 times and never played, most likely because the sweep's games never reach their
  cost or condition rather than because they fail, but nothing proves them. Splendiferous Whizbang (TOY_700) stays
  excluded: its Start of Game replaces the whole run deck. Lifting a card takes one proof game per card (as in
  `c-wild-admit` G) and an entry in `PROVEN_ELSEWHERE`. Do you want the four lifted after proofs?
  **Answer:** Yes. Carrier, Colossus and Mothership (12 Mana each in the engine) and Spotlight are lifted: `c-wild-admit` P plays each once through the run setup with its cost or condition met (P1-P4), each has a `PROVEN_ELSEWHERE` entry, and the exclusion list is 13 cards. Splendiferous Whizbang stays out.
- **Q50 A finished run whose reward is unpaid stays on the save (C8 fix I2).** Decision: the summary's New run
  row and a new run that would replace a finished one settle the reward first; if the run still owes it (a failed
  profile commit), the run is kept, the failure is logged and the player sees "This run's reward has not been paid yet.
  Try again in a moment." A reward that cannot be worked out at all (an exception in the rule itself) does not hold the
  run. The settlement also pays nothing short: with packs due and no pack type to open it waits for the next settle point
  (today the legacy pack type is always openable, so this never waits).
- **Q51 A stale Wild catalog disables only the Wild ruleset (C8 fix M2).** Decision: when catalog-wild-v1.json was built
  for another universe key (a Wild format or exclusion edit without regenerating it), the mode stays available, new runs
  start with the legacy ruleset whatever the setting says, and the reason is logged at load. A Wild run already in
  progress keeps going on the stale catalog (its cards are still real, scripted cards). Do you want such a run frozen too?
  **Answer:** No: a Wild run in progress keeps going; its cards are real, scripted cards, and freezing it would strand the run over a data file not rebuilt. New runs fall back to Legacy with the reason logged.
- **Q52 The Wild catalog is over the release scan's 2 MiB limit.** Decision: `data/dungeon-run/catalog-wild-v1.json`
  (3.3 MB, generated) is named in `large_allow` in `tools/release_scan.public.json`, next to
  `tests/goldens/classic-source.json`, as the scan requires for a file over 2 MiB. Alternative: write it compact to get
  under 2 MiB, in a format unlike `catalog-v1.json`. The private hooks pin this file's sha256 (`guard_rails.py repin`).
  **Answer:** Keep it in `large_allow`; a compact format would differ from `catalog-v1.json` and make diffs unreadable. The catalog now holds 15377 member references.
