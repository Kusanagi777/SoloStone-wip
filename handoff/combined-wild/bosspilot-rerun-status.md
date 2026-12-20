# Bosspilot rerun after the `Generic.cs` fix: status (stopped, 2026-12-14)

Not committed. Tree: `920732d` (PR #13 merged into `feat/dungeon-run-engine` as `b89e50f`).
Compared against `verify/baseline/bp` (recorded at the 0.4.0 landing, Linux, 2026-11-30).

## Result

- 11 of 14 `final.sh` stages completed: enc, rules06, cross06, released, released-all, w1, w2, rules05, cross05, w4, w5.
  Every mode exit 0, 0 faults, 0 fallbacks, 0 failed checks; run 1 = run 2 wherever a mode runs twice.
- Not completed: w6, c25, p9. Their logs were emptied when the session's disk allowance filled; the container was
  then replaced and all results were lost.
- No baseline was re-recorded.

## Modes that differ from the baseline (no mode differed in w1 or rules05)

| Stage | Mode: differing lines |
|---|---|
| enc | enc10-cards 2 |
| cross06 | w3-ULDA_803 4, w3-ULDA_804 2 |
| released | run 2, act 2 |
| released-all | shrineS3 8, shrineT2 6 |
| w2 | secret4 2, rules01-DALA_866 2, enc07a 6, enc07b 6, shrine07 8, seeds07-19000 60, enc08 2, enc08-seeds 2 |
| cross05 | cross-w2 DALA_831 4, 832 2, 833 6, 852 4, 853 2, 854 4, 855 2, 856 2, 859 4, 861 4, 862 2, 865 6 |
| w4 | enc12-seeds 4, enc12-hidden 2, enc13b 4, enc11a 2, enc11b 8, enc11-shrine 2 |
| w5 | enc14 4, enc14-seeds 2, enc15-seeds 2, enc19b 8, enc17 2, enc17-seeds 4, enc17-void 2, enc18-finale 2 |

Inspected in detail (first five): no outcome changed (winner, turns, health, mana identical). Only the AI's decision
count moved, and for Sazzmi (fix10_sazzmi / gila_29_sazzmi) also the hero power uses (3->1, 6->4, 5->3) and, in
cross06 ULDA_803, the rule's seen count (30->37). The other lines were not inspected.

## Cause: open

The baseline predates every engine change since the 0.4.0 landing, and bosspilot was never rerun after them: card
waves, the W0/W1 Spell Damage fixes (`e11fe22`, the LOOT_051 part of `36cd009`, `39fec88`), the Wild work, and the
`Generic.cs` fix (`c5dc2a5`). Search budgets are wall-clock (HANDOFF: "Bosspilot results can depend on the host's
speed"), so clock-stopped searches were not ruled out either.

Two A/B checks were set up but never produced results: the same five modes with only `c5dc2a5` reverted, and with
only the Spell Damage flags reverted (18 lines in 6 card files).

## To finish

1. Rebuild (`.NET SDK` per `global.json`), then on `920732d`: `verify/bin/final.sh` for all 14 stages (about 8-9 h),
   one harness at a time on a quiet host.
2. A/B: rerun enc10-cards, cross06 ULDA_803/804, run and act with `git revert -n c5dc2a5`, and separately with the
   Spell Damage flags reverted. A line that returns to the baseline under one revert is that change's.
3. Check differing lines for `SearchStop.Clock` stops before calling any a regression.
4. Re-record `verify/baseline/bp` only with the owner's yes; then replace HANDOFF's line "The bosspilot modes were not
   rerun after the engine fix in `Generic.cs`" with the result.
