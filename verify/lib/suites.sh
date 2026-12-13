# verify/lib/suites.sh: the suite registry, sourced by the runners. Paths are relative to verify/suites.
# The order is the wave-3 order (scratchpad p8w3/builds.sh and runs.sh), so entry numbers match the integration report.

# The build stage: 111 suite projects (67 through wave 3, + c-enc-11, c-enc-12, c-enc-13, c-w4fix in wave 4, + c-enc-14 ... c-enc-19, c-w5fix in wave 5, + c-enc-20 ... c-enc-24 in wave 6, + c-enc-25 in the close-out, + the step-9 tests: c-sched-9, c-econ-9, c-rules-9, c-ends-9, c-gen-9, c-longrun-9 and the bosspilot harnesses c-bosspilot-pairs9, c-bosspilot-ends9, c-bosspilot-run; + the retail Dungeon Run's c-retail-loot, entry 94, and its fair-AI run harness c-retail-loot-run, entry 95, built only: its output depends on wall-clock budgets; + the retail Monster Hunt's c-retail-gil, entry 96, and its fair-AI run harness c-retail-gil-run, entry 97, built only; + the retail Rumble Run's c-retail-trl, entry 98, and its fair-AI run harness c-retail-trl-run, entry 99, built only; + the retail Dalaran Heist's c-retail-dal, entry 100, and its fair-AI run harness c-retail-dal-run, entry 101, built only; + the retail Tombs of Terror's c-retail-uld, entry 102, and its fair-AI run harness c-retail-uld-run, entry 103, built only; + the Wild per-set exposure harness wild/c-wild-exposure, entry 104, built only: it runs through bp.sh wildset and wildcard; + the combined Wild run's c-wild-run, entry 105; + the combined run's run-end reward and unlock sharing wild/c-run-rewards, entry 106; + the Wild catalog's wild/c-wild-catalog, entry 107; + the combined Wild run's starter decks wild/c-wild-decks, entry 108; + the combined Wild run's own content wild/c-wild-content, entry 109; + the Wild admission rows and rune-aware drafts wild/c-wild-admit, entry 110; + the engine proof engine-proof/c-ongoing-clone, entry 111) (builds.sh <from> <to>); randplay and the catalog tool are built by their own names.
BUILD_LIST="audit-verify/c-runlayer audit-verify/c-catalog audit-verify/c-content audit-verify/c-admission
 audit-verify/c-secretscan audit-verify/c-secretsearch audit-verify/c-bosspilot audit-verify/c-acts audit-verify/c-deckops
 audit-verify/selfplay audit-verify/c-deferrals
 p6f15/c-dkdh-supply p6f15/c-heroes p6f15/c-heroes-F14 p6f15/c-heroes-F6 p6f15/c-heroes-F9 p6f15/c-runctx
 p6f15/c-starters-F10 p6f15/c-treasures-F1 p6f15/c-treasures-F11 p6f15/c-treasures-F12 p6f15/c-treasures-F13
 p6f15/c-treasures-F2 p6f15/c-treasures-F3 p6f15/c-treasures-F4 p6f15/c-treasures-F5 p6f15/c-treasures-F7
 p6f15/c-treasures-F8 p6f15/c-upgrades
 p6f16/c-dkdh-play p6f18/c-review-F18
 p7/c-shrine-core p7s1/c-shrines-S1 p7s2/c-shrines-S2 p7s3/c-shrines-S3 p7u/c-shrine-upgrades p7t1/c-teammates-T1
 p7t2/c-teammates-T2 p7d/c-companions-D p7f/c-p7fix
 p8f01/c-enc-model p8f01/c-enc-engine p8f01b/c-enc-secrets p8f01/c-bosspilot-encounter
 p7/c-bosspilot-shrine p7s2/c-bosspilot-shrine-S2 p7s3/c-bosspilot-shrine-S3 p7u/c-bosspilot-shrine-U
 p7t1/c-bosspilot-teammates-T1 p7t2/c-bosspilot-teammates-T2 p7d/c-bosspilot-companions-D
 p8f02/c-collectibles-A p8f02/c-bosspilot-collect p8f03/c-collectibles-B p8f04/c-collectibles-C p8f04/c-bosspilot-f04
 p8w1/c-w1fix
 p8f05/c-rules-05 p8f05/c-bosspilot-rules05 p8f07/c-enc-07 p8f08/c-enc-08
 p8f06/c-rules-06 p8f06/c-bosspilot-rules06 p8f09/c-enc-09 p8f09/c-bosspilot-enc09 p8f10/c-enc-10 p8w3/c-w3fix
 p8f11/c-enc-11 p8f12/c-enc-12 p8f13/c-enc-13 p8w4/c-w4fix
 p8f14/c-enc-14 p8f15/c-enc-15 p8f16/c-enc-16 p8f17/c-enc-17 p8f18/c-enc-18 p8f19/c-enc-19 p8w5/c-w5fix
 p8f20/c-enc-20 p8f21/c-enc-21 p8f22/c-enc-22 p8f23/c-enc-23 p8f24/c-enc-24 p8f25/c-enc-25
 p9/c-sched-9 p9/c-econ-9 p9/c-rules-9 p9/c-ends-9 p9/c-gen-9 p9/c-longrun-9 p9/c-bosspilot-pairs9 p9/c-bosspilot-ends9 p9/c-bosspilot-run
 adv/c-retail-loot adv/c-retail-loot-run adv/c-retail-gil adv/c-retail-gil-run adv/c-retail-trl adv/c-retail-trl-run adv/c-retail-dal adv/c-retail-dal-run adv/c-retail-uld adv/c-retail-uld-run
 wild/c-wild-exposure wild/c-wild-run wild/c-run-rewards wild/c-wild-catalog wild/c-wild-decks wild/c-wild-content wild/c-wild-admit
 engine-proof/c-ongoing-clone"

# The run stage: 89 entries (54 through wave 3, + the four wave-4 suites, + the seven wave-5 suites, + the five wave-6 suites, + c-enc-25 of the close-out, + the six step-9 suites, entries 72-77; c-longrun-9, entry 77, takes about 4 minutes; + the retail Dungeon Run's c-retail-loot, entry 78; + the retail Monster Hunt's c-retail-gil, entry 79; + the retail Rumble Run's c-retail-trl, entry 80; + the retail Dalaran Heist's c-retail-dal, entry 81; + the retail Tombs of Terror's c-retail-uld, entry 82; + the combined Wild run's c-wild-run, entry 83; + the combined run's wild/c-run-rewards, entry 84; + the Wild catalog's wild/c-wild-catalog, entry 85, which runs the catalog tool that `builds.sh tool` builds; + the combined Wild run's wild/c-wild-decks, entry 86; + the combined Wild run's own content wild/c-wild-content, entry 87; + the Wild admission rows' wild/c-wild-admit, entry 88; + the engine proof engine-proof/c-ongoing-clone, entry 89) (runs.sh <k> <from> <to>). How each one is run is in runs.sh; most are plain. The step-9 bosspilot harnesses run through bp.sh (pairs9, ends9, the run harness's modes).
RUN_LIST="audit-verify/c-runlayer audit-verify/c-catalog audit-verify/c-content audit-verify/c-admission
 audit-verify/c-acts audit-verify/c-deferrals audit-verify/c-deckops
 p6f15/c-dkdh-supply p6f15/c-heroes p6f15/c-heroes-F14 p6f15/c-heroes-F6 p6f15/c-heroes-F9 p6f15/c-runctx
 p6f15/c-starters-F10 p6f15/c-treasures-F1 p6f15/c-treasures-F11 p6f15/c-treasures-F12 p6f15/c-treasures-F13
 p6f15/c-treasures-F2 p6f15/c-treasures-F3 p6f15/c-treasures-F4 p6f15/c-treasures-F5 p6f15/c-treasures-F7
 p6f15/c-treasures-F8 p6f15/c-upgrades
 p6f16/c-dkdh-play p6f18/c-review-F18
 p7/c-shrine-core p7s1/c-shrines-S1 p7s2/c-shrines-S2 p7s3/c-shrines-S3 p7u/c-shrine-upgrades p7t1/c-teammates-T1
 p7t2/c-teammates-T2 p7d/c-companions-D p7f/c-p7fix
 p8f01/c-enc-model p8f01/c-enc-engine p8f01b/c-enc-secrets
 p8f02/c-collectibles-A p8f03/c-collectibles-B p8f04/c-collectibles-C p8w1/c-w1fix
 p8f05/c-rules-05 p8f07/c-enc-07 p8f08/c-enc-08 p8f06/c-rules-06 p8f09/c-enc-09 p8f10/c-enc-10 p8w3/c-w3fix
 audit-verify/c-secretscan audit-verify/c-secretsearch audit-verify/selfplay audit-verify/randplay
 p8f11/c-enc-11 p8f12/c-enc-12 p8f13/c-enc-13 p8w4/c-w4fix
 p8f14/c-enc-14 p8f15/c-enc-15 p8f16/c-enc-16 p8f17/c-enc-17 p8f18/c-enc-18 p8f19/c-enc-19 p8w5/c-w5fix
 p8f20/c-enc-20 p8f21/c-enc-21 p8f22/c-enc-22 p8f23/c-enc-23 p8f24/c-enc-24 p8f25/c-enc-25
 p9/c-sched-9 p9/c-econ-9 p9/c-rules-9 p9/c-ends-9 p9/c-gen-9 p9/c-longrun-9
 adv/c-retail-loot adv/c-retail-gil adv/c-retail-trl adv/c-retail-dal adv/c-retail-uld
 wild/c-wild-run wild/c-run-rewards wild/c-wild-catalog wild/c-wild-decks wild/c-wild-content wild/c-wild-admit
 engine-proof/c-ongoing-clone"

# The audit hall (hall.sh): the base harness, then the 38 audit harnesses in this order (hall.sh <from> <to>).
HALL_BASE="hall/audit-harness"
HALL_LIST="audit-chunk-1 audit-chunk-10 audit-chunk-11 audit-chunk-12 audit-chunk-13 audit-chunk-14 audit-chunk-15
 audit-chunk-16 audit-chunk-17 audit-chunk-18 audit-chunk-19 audit-chunk-2 audit-chunk-3 audit-chunk-4 audit-chunk-5
 audit-chunk-6 audit-chunk-7 audit-chunk-8 audit-chunk-9
 audit-fix-Amirdrassil_cs audit-fix-BoomsdayCardsGen_cs audit-fix-DalaranCardsGen_cs audit-fix-EruptingVolcano_cs
 audit-fix-Expert1CardsGen_cs audit-fix-Generic_cs audit-fix-GvgCardsGen_cs audit-fix-HideousHusk_cs
 audit-fix-IcecrownCardsGen_cs audit-fix-LadyAzshara_cs audit-fix-LoeCardsGen_cs audit-fix-LootapaloozaCardsGen_cs
 audit-fix-NaxxCardsGen_cs audit-fix-TgtCardsGen_cs audit-fix-TrollCardsGen_cs audit-fix-UnderbellyNetwork_cs
 audit-fix-UngoroCardsGen_cs audit-fix-_Game_DeathProcessingAndAuraUpdate__ audit-fix-run_v1_json"

# The pilot set (ported and proved first; see README.md).
PILOT_LIST="audit-verify/c-runlayer audit-verify/c-catalog audit-verify/c-content audit-verify/c-admission
 audit-verify/c-acts audit-verify/c-deckops p7/c-shrine-core p8f01/c-enc-model p8f01/c-enc-engine
 p8f01/c-bosspilot-encounter audit-verify/selfplay audit-verify/randplay"
