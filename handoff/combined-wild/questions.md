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
- **Q20 Death Knight rune-cost cards (C2).** Decision: the existing rule stays, so the 155 Death Knight cards with a
  rune cost are never drafted. Death Knight gets 19 rule-built buckets from its rune-free cards and the neutral ones.
- **Q21 Wild catalog weights (C2).** Decision: `wild-buckets.json` weights: catalog-v1.json entries x3, neutral
  rule-built entries x1, and each class's own buckets one weight chosen so that v1 entries hold about 30% of offer
  weight. Measured over 2000 Wild first drafts: 30.2% of offer slots are v1 entries (28.0% to 33.0% per class).
- **Q22 Neutral-coloured multi-class cards (C2).** Decision: Gadgetzan tri-class, Scholomance and Darkmoon dual cards
  (32 cards) go in the class buckets of each class that may play them, not in neutral buckets.
- **Q23 Big buckets split by cost, then by release years (C2).** Decision: a bucket over 60 cards splits into Cheap
  (1-3), Mid (4-6) and Big (7+); a band still over 60 splits into consecutive release years, labelled like
  "Battlecry '22-23 (Cheap)". Such neutral labels drop the "Neutral" prefix to stay within 26 characters.
- **Q24 What stays on catalog-v1.json in a Wild run (C2).** Decision: only the catalog draft and the tavern's catalog
  cards read the Wild catalog. Generated starters (`DungeonRunValidator.GeneratorPool`), the admission table's
  design-time deck sources and the Secret-mechanic check (`MechanicHolds`), and the native UI's legacy-bundle fallback
  still read catalog-v1.json. Rule-built entries never require the Secret mechanic.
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
- **Q29 Recipe book prints.** Decision: recipes name the print the Wild run can offer (for example the Core print of
  Power of the Wild); a recipe card the run cannot offer is marked with its reason. A broken recipe is set aside with a
  log note and never stops the run data from loading.
- **Q30 Starter shape rules in the validator.** Decision: a Wild starter with 3 copies, 2 of a Legendary, more than 2
  cards costing 6 or more, a hero card or no display card now fails run data validation, which turns the mode off like
  every other data error.
- **Q31 Ghost portraits for Death Knight and Demon Hunter.** Decision: these classes have no alternate basic hero card,
  so their ghosts show a collectible hero card (TOY_829 and AV_204) as the portrait. In the match the card carries the
  ghost's name. The plan checks 0 starting Armor.
- **Q32 Ghost archetypes that could not follow the rule.** Decision: Shaman plays Control Shaman, because the Evolve
  recipe has 29 cards and the Totem recipe has unscripted cards. Death Knight plays Frost, because the Blood recipe is a
  40-card deck.
- **Q33 Every-Card Grimoire's "once per turn".** Decision: the active treasure is a 2-Mana deck card that Discovers a card
  from any set and shuffles itself back into the deck, so it returns at most once per draw. A deck card has no "once per
  turn".
- **Q34 Era Swap's pick.** Decision: Bob shows 3 deck cards that have a target, never a treasure card, and the player
  picks one. This is the tavern's usual pick flow, not a pick from the whole deck.
- **Q35 New hero powers.** Decision: none. Every class row keeps its 3 powers, and the new ghost decks fit them.
