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
