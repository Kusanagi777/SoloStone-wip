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
- **Q6 Where the reward table lives.** Decision: `data/dungeon-run/rewards-v1.json`, its own file, not `run-v1.json`:
  an edit to `run-v1.json` would stale the generated catalog's source hash and the restoration ledger. The plugin
  refuses to start the mode if the table fails its checks (9 rows, 0-8 bosses, never decreasing).
- **Q7 Bosses beaten on a long act run.** Decision: a won run counts 8. Any other run counts its won fights from its own
  fight record, scaled to the table: `wins x 8 / fights`, rounded down and capped at 7 (16 fights on acts-v4t, 19 on
  acts-v4h; a legacy run's 8 count as they are). An escape (ULDA_111) is no win; a script's no-loss ending is.
- **Q8 Runs that pay nothing.** Decision: a typed seed, and a run abandoned before its first fight. A run with one lost
  fight pays row 0 (10 gold). A finished run from before this build is paid once, on the first load.
- **Q9 Pack types.** Decision: drawn from the run seed among the pack types the profile can open now
  (`FairPackRules.IsOpenable`); if none can be opened the packs are dropped and gold and dust still pay (logged).
  The receipt (seed, amounts, packs) lives in the profile, as Arena's does.
- **Q10 Which retail progress opens which combined content.** Decision: the mapping in
  `data/dungeon-run/retail-unlocks-v1.json` (built by `tools/retail_unlocks.py`). A Dungeon Run or Rumble Run crown and
  a Monster Hunt run win open the class row's whole ladder (floor 3, 4, 5 and win); four crowned classes in one
  adventure open its challenge key; Heist and Tombs decks, powers and signature treasures open their combined
  counterparts, per mode (Normal and Heroic each). Card backs, owed packs, chapters, the shrine offer, the final
  challenge and the upgraded basic power have no combined counterpart and open nothing.
- **Q11 A key that gates several things.** Decision: a shared key opens everything it gates in the combined mode (e.g.
  a Heist hero's win key opens both the deck and the hero power the combined data gates on it). So a retail unlock
  always shows, and can open a little more than the retail mode did.
- **Q12 UnlockEverything.** Decision: the retail `[Adventures] UnlockEverything` switch is not progress and opens
  nothing in the combined mode.
- **Q13 "Unlocked this run".** Decision: lists only keys the combined run earned itself, even if a retail unlock had
  already opened the same content. Keys shared from retail are never saved in `dungeon-run.xml`.
