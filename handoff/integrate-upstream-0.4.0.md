# Integrating upstream SoloStone 0.4.0 (and cards waves 1 and 2)

What landed on `wip/land040`, why, what every verify run moved and why, what was re-recorded, and what is left for the
owner. Branch `wip/land040` (worktree `/home/user/wt/land`), first parent chain from `7a081f0` (our tree before the merge,
the tip of `claude/hopeful-cannon-e5so77`). Nothing was pushed.

Short version:
- Upstream 0.4.0 is merged (`e004e3e`) with its follow-ups; the owner decisions below say how the two sides were joined.
- Cards wave 1 (666 cards) and cards wave 2 (461 cards) are in; both stay out of every pool, Dungeon Run list and snapshot
  key that existed before them.
- Exotic Mountseller (DAL_774), which is Dungeon Run loot, now summons a 3-Cost Beast.
- BASE (`7a081f0`) and LAND (`774c43e`, the tree before wave 2) each ran the whole verification once (every `final.sh`
  stage). **Every one of the 68,077 lines that differ has a cause** (section 4); none is unattributed.
- Seven checks failed only because the merged card data or pools changed: their suites now pin the new values (section 6).
- The verify baselines are re-recorded from the final tree, except the results listed in section 7.3 (open regressions
  and the hall, which waits for three owner confirmations).
- Open for the owner: section 5 (regressions found, with a recommendation each), section 5.1 (old Dungeon Run saves),
  section 13 (steps that need the PC and the client).

## 1. What was integrated and why

Upstream SoloStone 0.4.0 is one snapshot commit (`wip/upstream-0.4.0`, `00be401`) on the 0.1.0 base (`19526e3`) that our
Dungeon Run line also started from. It was merged with a real merge (`git merge --no-ff`), so the next upstream snapshot
merges with only its own delta and every hash cited in `handoff/` stays valid. 34 files conflicted; each keeps both
sides' behaviour (the merge commit's message lists them).

What upstream 0.4.0 brings: the 37.0 card data (1413 changed rows of `facts/violet-hold-2026-09.json`, the owner-approved
"second exception" of `facts/README.md`), the match random pool (`GameConfig.PoolFormat`, from the offline manifest),
card identity and reprint links (`CardIdentity`), summons resolving inside the death loop, upstream's location rules
(#193 cooldown), Hideous Husk's steal cap, taught-spell targeting, the snapshot schema with `ForkExtensions`, save schema
V17 (Arena, NPC difficulty), native strings for labels, the transport layer, Arena, `tests/run.py` and its suites, CI
workflows and agent files.

Our follow-ups on top of the merge (first-parent, in order):

| Commit | What |
|---|---|
| `60a2f27` | the run generation filter in `RandomCardTask.GetCardList`'s match-pool branch (it was silently lost by the merge) |
| `99e7f26` | the same filter on `OfflineCardPools.Pick(game, ..., exclude)` |
| `7aa9874` | Dungeon Run matches keep the frozen Wild legacy pools (`GameConfig.RunPoolsLegacy`, owner decision a) |
| `0dba32f` | drop our post-loop SUMMON pass, which upstream's in-loop `SummonResolutionStep` made unreachable |
| `e596de7` | c-gen-9 section M: the run's random pools under the merged engine |
| `d8db274`, `50104fe` | Arena post-game never claims a Dungeon Run or debug match; placement validation refuses `NeverSettles` matches |
| `6b17550`, `a0ff62b` | Dungeon Run fights ignore the NPC difficulty (owner decision); the V15 -> V17 save path is checked |
| `1abb45c` | verify compiles upstream's new `plugin/Npc/**` dependencies into every NPC suite (`verify/Directory.Build.targets`) |
| `c998770`, `6073154` | upstream's test projects build without the Dungeon Run client code |
| `e33c455`, `e4d8276` | Dungeon Run button words go through `NativeStrings`; they stay English and the label guard allows them |
| `5a93225` | `MATCH_RANDOM_POOL` logs whether a match reads the frozen legacy lists |
| `c7eeade`, `102707b` | upstream's reprint-identity and doomed-minion tests know the Dungeon Run's exact-id sites and enchantments |
| `5a4f50d` | fork snapshot types append after upstream's ids; the card control cache leaves definition bytes |
| `2235d4c`, `073d8f0` | the ai-table-gen tool and the regenerated NPC-AI death and trigger tables (owner-approved) |
| `67ab693` | the Dungeon Run catalog's average costs re-tuned to the 37.0 card data (owner-approved) |
| `b941d7a` | merge of cards wave 1 and the card-facts generator (section 8) |
| `826bc34` | Exotic Mountseller fix (section 10) |
| `a0cc06c`, `774c43e` | NPC-AI rows for the wave-1 ids; the catalog report's card-file hash |
| `a2aaa7d` | fast-forward to `wip/cards-w2`: cards wave 2, B1-B9 (section 9) |

Why: upstream fixes engine bugs we also hit, brings the 37.0 data the client ships, and every later upstream release
would cost more to take the longer we waited. The merge keeps Dungeon Run behaving as it was designed and tested where
the owner chose so (section 2).

## 2. Owner decisions

From the integration (2026-11-27) and the card waves:

| Decision | Where it lives |
|---|---|
| a. Dungeon Run run matches keep the frozen legacy Wild lists they were built and tested on (`Cards.AllWild` and friends, `LegacyGenerationV1`), not upstream's match pool. Non-run games take upstream's pool. | `GameConfig.RunPoolsLegacy`, set by `DungeonRunSetup.Configure` for every run match (`7aa9874`) |
| Accept upstream's 37.0 card rows (costs, stats, races, spell schools of about 286 cards the run uses) | `facts/README.md` (second exception) |
| Dungeon Run bosses ignore the NPC difficulty setting | `6b17550` |
| Underbelly Network (JAIL_877) takes upstream's cooldown (our "no refresh wait" fix is dropped) | merge `e004e3e`; the hall shows the move (section 4.9) |
| Our engine bug fixes are kept where upstream's code differed | the merge resolutions (`e004e3e`); upstream's goldens and ai-golden suites pass on the merged engine (section 7.4) |
| Regenerate the NPC-AI death and trigger tables on our engine | `073d8f0` |
| Re-tune the Dungeon Run premade deck average costs to the 37.0 data | `67ab693` |
| Re-record the verify baselines, goldens and digests only after every moved line is attributed and written here; then without asking again | this document; section 7 |
| Dungeon Run button text stays English in non-English clients | `e33c455`, `e4d8276` |
| Cards waves: every wave card is in `AddedCards`, outside every pool and list that existed before | `engine/SabberStoneCore/src/CardSets/Client/AddedCards.cs` |
| Wave 2: borrowing a condition enchantment is fine (TSC_007 and TSC_013 use TSC_647e, TOY_644 uses JAIL_997e3, WORK_009 uses DAL_568e: identical engine behaviour, and the 37.0 export 254477 has no row of their own) | wave-2 B5-B9 commits |
| Wave 2: fix DAL_774 Exotic Mountseller too | `826bc34` |
| Wave 2 rulings: B10 (33 frozen-list stubs) waits for the medium wave behind a wave gate, because filling them would change Dungeon Run generation; the 8 medium cards are not in wave 2; `Card.SetPrintedPoisonous` accepted (VAN_EX1_170, VAN_EX1_522); `1207d53` accepted (wave reprints copy their original's engine rule tags, so five wave-1 reprints play as their originals; not reachable from any pool); the TID_075 Shellshot fix `d858d0b` (keeps going until a wave would deal 0, like CATA_491); `MagneticTask(string enchantmentId)` (`13a9dff`; old uses unchanged, no key moved); MIS_100's explicit destroy step; the wave-1 CORE_BOT_* magnetize crash fixed (`1950a9e`, our own bug, unreachable but broken) | `wip/cards-w2` |
| This private repository: upstream's public release scan runs only by hand | `.github/workflows/scan.yml` (section 12) |

## 3. How the comparison was made

BASE (`/home/user/wt/base`, `7a081f0`) and LAND (`/home/user/wt/land`, `774c43e`) each ran every stage once:
`verify/bin/final.sh engine builds runs1 enc rules06 cross06 released runs2 same hall released-all w1 w2 rules05 cross05
w4 w5 w6 c25 p9`. Every BASE output file was diffed with its LAND file (CR ignored; a replaced line counts once per side,
as `diff | grep -c '^[<>]'` counts it). Each differing line got exactly one cause:

| Cause | Tree that first shows it | What it is |
|---|---|---|
| **M** | `5a4f50d` | the upstream 0.4.0 merge `e004e3e` and its follow-ups (engine, the 37.0 card data, snapshot schema, identity and reprints, native strings, transport) |
| **T** | `073d8f0` | the regenerated NPC-AI death and trigger tables |
| **C** | `67ab693` | the catalog average-cost re-tune (only `data/dungeon-run/catalog-v1.json` and a doc hash change) |
| **W** | `b941d7a` | cards wave 1 and the generator |
| **D** | `826bc34` | the DAL_774 fix |
| **W+** | `774c43e` | the tail (`a0cc06c`: NPC-AI rows for wave-1 ids; a doc) |
| **N** | none | timing columns (`(N.Ns)`, `TIME <n>s`, `Time Elapsed`), build-warning order, NuGet restore state, worktree paths, known-nondeterministic detail lines |

The bisect chain: scratch exports of each chain commit (`git archive`, each with its own engine build) ran the same modes,
once per point; the suites without a stage record were rebuilt in scratch against each export. A line is attributed to the
step after which it holds its LAND value (for a summary line, the cause of the field it reports last). The chain is
deterministic: every point that should equal an existing record did so byte for byte (for example the `67ab693` rerun of
every rules and cross mode equals LAND; the tail step changes 0 lines), and every mode's run 1 equals its run 2 in both
trees. `git diff 7a081f0 774c43e` is empty for `verify/bin`, `verify/lib`, `verify/baseline` and the bosspilot harnesses,
so every move comes from the product, not the harness.

The machine was shared with other runs during parts of the bisect (load 10-20); the outputs were still deterministic, so
the load only moved timing columns (N).

## 4. Results, stage by stage

| Stage | Lines moved | M | T | C | W | D | N | Unattributed | Checks PASS -> FAIL, faults |
|---|---|---|---|---|---|---|---|---|---|
| engine | 6 | 1 | | | | 1 | 4 | 0 | none (0 warnings, 0 errors both) |
| builds | 210 | | | | | | 210 | 0 | none (every build exit 0) |
| runs1 | 1287 | 1060 | 17 | 67 | 15 | 2 | 126 | 0 | 14 FAIL lines in 10 suites (4.2) |
| runs2 | 1273 | 1060 | 17 | 67 | 15 | 2 | 112 | 0 | as runs1 |
| same | 76 | 68 | | 4 | 4 | | | 0 | follows runs1 |
| released | 554 | 387 | | 91 | | | 76 | 0 | none |
| released-all | 2730 | 1484 | 122 | 808 | | | 316 | 0 | none |
| enc | 2596 | 888 | 126 | 1384 | | | 198 | 0 | none |
| hall | 1303 | 357 | | | | | 946 | 0 | 37 audit tests / 84 checks (4.9) |
| rules05 | 2280 | 1361 | 168 | 619 | | | 132 | 0 | none |
| cross05 | 2304 | 1180 | 178 | 768 | | | 178 | 0 | cross-w2-DALA_863 (5.4) |
| rules06 | 2680 | 1487 | 84 | 819 | | | 290 | 0 | rules06-ULDA_709 (5.5) |
| cross06 | 2292 | 1196 | 36 | 812 | | | 248 | 0 | none |
| w1 | 2046 | 749 | 146 | 997 | | | 154 | 0 | none (f04-boss FAIL -> PASS) |
| w2 | 2258 | 869 | 133 | 1000 | | | 256 | 0 | seeds07-19000 FAULT (5.3) |
| w4 | 2052 | 642 | 120 | 1068 | | | 222 | 0 | none |
| w5 | 3402 | 1080 | 178 | 1876 | | 32 | 236 | 0 | none |
| w6 | 25190 | 740 | 193 | 24113 | | | 144 | 0 | enc22-seeds-a crash (5.2; 22952 of the C lines are its stack trace) |
| c25 | 484 | 264 | 56 | 152 | | | 12 | 0 | none (sweep25-c's FAULT is in BASE too) |
| p9 | 13054 | 7624 | 1598 | 1850 | | 40 | 1942 | 0 | pairs9-7 FAULT (5.1b) |

W moves only randplay's `cards=` line, c-sched-9's new check BD32 and c-secretsearch's Widen reference (two FAILs); it
also adds c-deckops' three D9 checks, but that suite's pass-count line is counted under M, the cause of its remaining
FAIL (D12); D moves only the engine md5, the randplay fingerprint and the games that meet Flight Master
Belnaara, whose deck holds DAL_774 (w5 enc14-flight and enc14-seeds, nine p9 cases). The tail moves nothing. T moves the
known suite lines (c-companions-D X1, c-starters-F10 T5, c-treasures-F2 T33, F5 T29, F8 T21, F12 T30, F13 T20) and, beyond
the known list, the shrine and other bosspilot modes whose bosses read the tables. C moves much more than the cost review
measured: every mode that drafts from the catalog (the bosspilot walks take the first offered bundle, and 12 entries
changed cost band), c-econ-9, c-longrun-9, c-enc-25's details and c-secretsearch's catalog games. M is one block: the
merged engine and the 37.0 data (a scratch export with BASE's facts file, `x/Mfacts`, splits it: in enc, 375 positions
return to BASE with the old facts, 69 are engine and plugin code).

The tables below keep, per suite or mode, the lines moved and their causes; the full evidence column of each row is in the
compare write-ups (section 14).

### 4.1 engine, builds

| file | lines moved | cause | evidence |
|---|---|---|---|
| final-engine.log | 2 | M 1, D 1 | 'engine md5 b8159b68...' is gone at 5a4f50d (md5 2ff979d6..., the same at 073d8f0 and 67ab693); 'engine md5 7b6af042...' first appears at 826bc34 (cmp/x/826bc34 engine-out; b941d7a gives 7459b8c3..., so wave 1 changed it in between and the DAL_774 fix gave the land value). '0 Warning(s) 0 Error(s)' unchanged |
| builds/engine.txt | 4 | N 4 | 'Time Elapsed' and 'Restored ... (in 1.11 sec)' vs 'All projects are up-to-date for restore' (NuGet restore state of the fresh BASE worktree) |
| **total** | **6** | M 1, D 1, N 4 |  |

| files | lines moved | cause | evidence |
|---|---|---|---|
| all 95 build logs | 190 | N | 'Time Elapsed hh:mm:ss' |
| c-acts, c-dkdh-supply, c-heroes, c-runlayer, c-secretscan | 20 | N | the two CS0649 warnings (AdmissionRule.Requires, DungeonRun.ForbiddenPairLog) print in the other order; same set of warnings. Four identical --no-incremental rebuilds of a scratch copy of c-acts against LAND printed them in order A,B / B,A / A,B / B,A, so the order is not deterministic |
| **total** | **210** | N 210 |  |

### 4.2 runs1, runs2 (suite logs)

Run files (runs/<suite>-1.txt) below; final-runs1.log adds 134 lines (N 108 timing, M 22 and W 4 result lines). runs2 moves exactly as runs1 line for line (1149 run-file lines: M 1038, C 67, T 17, N 14, W 11, D 2; final-runs2.log 124: N 98, M 22, W 4); run 1 = run 2 in both trees except c-secretsearch's timing lines and c-longrun-9's TIME line. Suites whose run file is identical in BASE and LAND: c-catalog, c-content, c-dkdh-supply, c-enc-07, c-enc-08, c-enc-12 to c-enc-17, c-enc-20, c-enc-22 to c-enc-24, c-enc-engine, c-enc-model, c-enc-secrets, c-ends-9, c-heroes, c-rules-9, c-runctx, c-runlayer, c-secretscan, c-shrine-core, c-shrine-upgrades, c-shrines-S1 to S3, c-teammates-T1, c-upgrades, c-w1fix, c-w3fix, c-w4fix, c-w5fix.

| suite | lines moved | cause | evidence |
|---|---|---|---|
| c-acts | 2 | C 2 | A6 digest DDE3676B5A519BEE -> 29B8CE9D19CFD15C, the known C move (the cost review; int tag 5 equals land) |
| c-admission | 3 | M 3 | FAIL 'engine: a non-run game filters nothing' first at 5a4f50d: upstream 0.4.0 GameConfig.PoolFormat defaults to Standard ('Wild is Standard plus an empty extension hook'), so a plain FT_WILD game's GetCardList no longer yields BOT_257 (Wild-only); the check's last clause fails, not the filter (FiltersGenerated and BlocksGenerated are unchanged code) |
| c-collectibles-A | 2 | M 2 | GVG_108 transform sample ids: random-pool / RNG moves under the merged engine, present at 5a4f50d |
| c-collectibles-B | 8 | M 8 | B36/B37 Flunky ids (CFM_653 -> CFM_652) random moves; B63 FAIL '(False True True 7)': 37.0 facts give ULD_258 Armagedillo HEALTH (tag 45) 8, was 7, so 'played' (cost 6, 4/7) is false while the +2/+2 still works; RESULT 107/1 = that FAIL (C only removed the avgCost FAIL M had added) |
| c-collectibles-C | 4 | M 4 | G5/B3 random ids and OG_044 3/5 -> 3/6 (37.0 stats), present at 5a4f50d |
| c-companions-D | 8 | T 4, M 4 | T: X1 TRLA_188 (known, new death row TRLA_809e2; turns 18->20, decisions 30->38); M: X1 TRLA_172 line at 5a4f50d |
| c-deckops | 7 | M 5, C 2 | D12 FAIL '8 of 20' PowerHistory vs the pre-change engine, first at 5a4f50d (merged engine history differs; same on int and cards-w1 per the wave-1 compare); T1/L1 notes the known C move; 181/1 = W's 3 new D9 checks (f2c596e) + C's T6 fix, the remaining FAIL is M's D12 |
| c-deferrals | 8 | M 8 | T30 game lines (turns/decisions), at 5a4f50d |
| c-dkdh-play | 60 | M 60 | game lines of all 88 games at 5a4f50d; FAIL EDR_421 Omen never played (2 attempts, 15/14-turn games) identical at 5a4f50d, int and cards-w1 |
| c-econ-9 | 26 | C 22, M 4 | 4 lines at 5a4f50d; the other 22 (walk steps 81930->81916, A3/A5/A6/A9/G3 shares) appear between 073d8f0 and 67ab693: rebuilt in wt/int (scratch cmp/pb/int) = land exactly, r5/post differs on exactly these lines -> C (draft weights) |
| c-enc-09 | 6 | M 6 | B1/B5 FAIL: 37.0 facts UNG_919 Swamp King Dred COST 7 -> 6 (tag 48), breaking the wiki curve the check pins; present at 5a4f50d |
| c-enc-10 | 2 | M 2 | O2 random 1-Cost sample ids at 5a4f50d |
| c-enc-11 | 10 | M 10 | J2 random pick BOT_066 -> BOT_107 (Missile Launcher, 1 damage to all others at end of turn) at 5a4f50d; probe (scratch cmp/probe/enc11) shows at J4 the shrine is already a corpse and re-formed awake before the power is aimed (targetable False, board TRLA_154,BOT_107): the Launcher killed it, so J4 FAIL is a fixture artifact of the moved random pick; L2 'kings True -> False' detail (MoveToDeck now drops the CS2_092e enchantment) at 5a4f50d |
| c-enc-18 | 4 | M 4 | I3 pool 137 -> 136 and L2 random id, at 5a4f50d |
| c-enc-19 | 6 | M 6 | L1-L3 Elemental Discover ids/pool 62 -> 65, at 5a4f50d |
| c-enc-21 | 4 | M 4 | I1/I2 Demon pool 24 -> 25 and ids, at 5a4f50d |
| c-enc-25 | 22 | M 13, C 9 | L1/L4 FAILs present at 5a4f50d (old saves' step digests differ from line 20: a draft line identical except the state digest; 37.0 costs); C: the 9 detail lines (C4 ULDA_038 34 -> 35, L1 '165' -> '262 lines differ', L4 notes) move between 073d8f0 and 67ab693: rebuilt in wt/int = land, wt/dal774 (073d8f0+DAL) = r5/post |
| c-gen-9 | 53 | M 53 | +18 section M checks (e596de7, a merge follow-up) and W0 tag notes: 37.0 facts moved TOPDECK (377) to CASTSWHENDRAWN (1077) on the Casts When Drawn spells and on AT_130 Sea Reaver, so W0c FAILs (AT_130 cwd 1); G digests at 5a4f50d |
| c-heroes-F14 | 20 | M 20 | game lines at 5a4f50d |
| c-heroes-F6 | 6 | M 6 | game lines at 5a4f50d |
| c-heroes-F9 | 8 | M 8 | game lines at 5a4f50d |
| c-longrun-9 | 44 | C 26, M 16, N 2 | N: 'TIME <n>s' (left out by same.sh); M: 16 lines at 5a4f50d; C: the other 26 (W/D4 notes, D1 step and reload counts) move between r5/post and a rebuild in wt/int (= land exactly, TIME excepted) |
| c-p7fix | 4 | M 4 | K6/W2 decision counts at 5a4f50d |
| c-review-F18 | 6 | M 6 | game lines at 5a4f50d |
| c-rules-05 | 2 | M 2 | detail line at 5a4f50d |
| c-rules-06 | 4 | C 4 | V5 offers 30 -> 28, V7 picked cards: the known C move (the cost review) |
| c-sched-9 | 3 | W 3 | new check BD32 (wave cards refused by CardReason, f2c596e changed verify/suites/p9/c-sched-9/Program.cs) and RESULT 73/0 -> 74/0 |
| c-secretsearch | 42 | M 18, N 16, W 6, C 2 | N: '(N.Ns)' timing lines; M: 18 game lines equal at 5a4f50d; C: 'catalog HUNTER floor 6 -> player/boss' moves between r5/post and the wt/int rebuild; W: 2 FAIL + 2 FAILED + SUMMARY lines 'no-prior worlds identical to the old builder (53 vs 66)': wt/int rebuild passes 692/0, wt/cards rebuild (wave 1 on 5a4f50d) fails the same way; 0cd431a made FairBotState.AllImplementedSecrets skip AddedCards, the suite's OldWorlds reference still takes every implemented Secret of Cards.All (wave Secret reprints included) |
| c-starters-F10 | 26 | M 20, T 6 | T: the 5 known T5 lines (+1 split pair); M: game lines at 5a4f50d |
| c-teammates-T2 | 4 | M 4 | game lines at 5a4f50d |
| c-treasures-F1 | 14 | M 14 | game lines at 5a4f50d |
| c-treasures-F11 | 40 | M 40 | game lines at 5a4f50d |
| c-treasures-F12 | 20 | M 19, T 1 | T: T30 ULDA_110 (known); rest at 5a4f50d |
| c-treasures-F13 | 32 | M 31, T 1 | T: T20 ULDA_101 (known); rest at 5a4f50d |
| c-treasures-F2 | 32 | M 31, T 1 | T: T33 (known); rest at 5a4f50d |
| c-treasures-F3 | 14 | M 14 | game lines at 5a4f50d |
| c-treasures-F4 | 16 | M 16 | game lines at 5a4f50d |
| c-treasures-F5 | 36 | M 34, T 2 | T: T29 GILA_825 (known); rest at 5a4f50d |
| c-treasures-F7 | 32 | M 32 | game lines at 5a4f50d |
| c-treasures-F8 | 31 | M 29, T 2 | T: T21 DALA_743 (known); T1 FAIL: 37.0 facts moved LOOT_106t Scroll of Wonder from TOPDECK (377) to CASTSWHENDRAWN (1077), the check reads [TOPDECK]==1 (the engine reads Power.TopdeckTask, Draw.cs:112); rest at 5a4f50d |
| randplay | 8 | M 4, W 2, D 2 | cards=10713 -> 11378: W (wt/cards randplay-1); fingerprint: changed at 5a4f50d (B/Sa5...) and again by the DAL_774 card change, its land value EsiHRCR... first in wt/dal774 randplay-1; regkeys hash and digest: M (int tag 9, 11-26 21:16, already BDA5B49253AC50A6) |
| randplay-games | 400 | M 400 | M: identical to wt/int randplay-games-9 (11-26 21:16, between 60a2f27 and 7aa9874) and every later stage |
| selfplay | 2 | M 2 | M: digest B79E3FAF857F2844 already in wt/int selfplay-9 (11-26 21:16); unchanged through cards, dal774, int tag 5 |
| selfplay-games | 72 | M 72 | M: identical to wt/int selfplay-games-9 and every later stage |
| **total** | **1153** | M 1038, C 67, N 18, T 17, W 11, D 2 |  |

Pass/fail that moved (final-runs1.log; every other suite is unchanged):

| Suite | BASE | LAND | Final tree (after section 6) |
|---|---|---|---|
| c-admission | 4117/0 | 4116/1 | 4117/0 |
| c-deckops | 179/0 | 181/1 | 182/0 |
| c-treasures-F8 | 256/0 | 255/1 | 256/0 |
| c-dkdh-play | 5/0 | 4/1 | 4/1 |
| c-collectibles-B | 108/0 | 107/1 | 108/0 |
| c-enc-09 | 166/0 | 164/2 | 166/0 |
| c-secretsearch | 692/0 | 690/2 | 692/0 |
| c-enc-11 | 109/0 | 108/1 | 109/0 |
| c-enc-25 | 42/0 | 39/3 | 39/3 |
| c-sched-9 | 73/0 | 74/0 | 74/0 |
| c-gen-9 | 92/0 | 110/1 | 111/0 |
| selfplay digest | 2CE546A18F96DCBC | B79E3FAF857F2844 | B79E3FAF857F2844 |
| randplay digest | D636637696A3BCE4 | BDA5B49253AC50A6 | BDA5B49253AC50A6 |

### 4.3 same

`verify/baseline` is the same in both trees and every run-1-vs-2 verdict is unchanged, so each line re-reports its suite's run-1 move (2 lines per suite).

| suite | lines moved | cause |
|---|---|---|
| c-admission | 2 | M |
| c-acts | 2 | C |
| c-deferrals | 2 | M |
| c-deckops | 2 | M |
| c-heroes-F14 | 2 | M |
| c-heroes-F6 | 2 | M |
| c-heroes-F9 | 2 | M |
| c-starters-F10 | 2 | M |
| c-treasures-F1 | 2 | M |
| c-treasures-F11 | 2 | M |
| c-treasures-F13 | 2 | M |
| c-treasures-F2 | 2 | M |
| c-treasures-F3 | 2 | M |
| c-treasures-F4 | 2 | M |
| c-treasures-F5 | 2 | M |
| c-treasures-F7 | 2 | M |
| c-treasures-F8 | 2 | M |
| c-dkdh-play | 2 | M |
| c-review-F18 | 2 | M |
| c-teammates-T2 | 2 | M |
| c-p7fix | 2 | M |
| c-collectibles-A | 2 | M |
| c-collectibles-B | 2 | M |
| c-collectibles-C | 2 | M |
| c-rules-05 | 2 | M |
| c-rules-06 | 2 | C |
| c-enc-09 | 2 | M |
| c-enc-10 | 2 | M |
| c-secretsearch | 2 | W |
| selfplay | 2 | M |
| randplay | 2 | M |
| c-enc-11 | 2 | M |
| c-enc-18 | 2 | M |
| c-enc-19 | 2 | M |
| c-enc-21 | 2 | M |
| c-enc-25 | 2 | M |
| c-sched-9 | 2 | W |
| c-gen-9 | 2 | M |
| **total** | **76** | M 68, C 4, W 4 |

### 4.4 released, released-all

Both trees: faults 0, fallbacks 0, swallowed leaf exceptions 0, a and b runs identical. Result files (-b equals -a):

| mode (bp-<mode>-a.txt; -b.txt identical) | lines moved | cause | evidence |
|---|---|---|---|
| run | 50 | M 50 | every moved line is in the 5a4f50d rebuild (scratch cmp/pb/c5a4f50d), which equals land exactly; the wt/int bp-run-a.txt (073d8f0, 03:56) also equals land |
| act | 66 | M 45, C 21 | M lines in the 5a4f50d rebuild; 073d8f0 rebuild = 5a4f50d on the moved lines (T 0); C lines first in the 67ab693 rebuild, which equals land exactly (W and D 0). The act harness drafts from the catalog, so the avgCost bands move it |
| **total** | **116** | M 95, C 21 |  |

All files per mode:

| mode | lines moved | cause |
|---|---|---|
| run | 252 | M 200, N 52 |
| act | 292 | M 182, C 86, N 24 |
| final-released.log | 10 | M 5, C 5 |
| **total** | **554** | M 387, C 91, N 76 |

| mode (bp-<mode>-a.txt; -b.txt identical) | lines moved | cause | evidence |
|---|---|---|---|
| fixture | 48 | M 48 | all lines in the 5a4f50d rebuild; 073d8f0 and 67ab693 rebuilds equal land |
| catalog | 68 | M 39, C 29 | M lines in the 5a4f50d rebuild; C lines first in the 67ab693 rebuild (catalog draft weights), which equals land exactly |
| shrine | 66 | M 39, C 22, T 5 | M lines in the 5a4f50d rebuild; T lines first in the 073d8f0 rebuild; C lines first in the 67ab693 rebuild, which equals land exactly (W and D 0) |
| shrineS2 | 60 | M 34, C 16, T 10 | M lines in the 5a4f50d rebuild; T lines first in the 073d8f0 rebuild; C lines first in the 67ab693 rebuild, which equals land exactly (W and D 0) |
| shrineS3 | 64 | M 35, C 27, T 2 | M lines in the 5a4f50d rebuild; T lines first in the 073d8f0 rebuild; C lines first in the 67ab693 rebuild, which equals land exactly (W and D 0) |
| shrineU | 68 | M 47, C 20, T 1 | M lines in the 5a4f50d rebuild; T lines first in the 073d8f0 rebuild; C lines first in the 67ab693 rebuild, which equals land exactly (W and D 0) |
| shrineT1 | 62 | M 37, C 20, T 5 | M lines in the 5a4f50d rebuild; T lines first in the 073d8f0 rebuild; C lines first in the 67ab693 rebuild, which equals land exactly (W and D 0) |
| shrineT2 | 68 | M 34, C 27, T 7 | M lines in the 5a4f50d rebuild; T lines first in the 073d8f0 rebuild; C lines first in the 67ab693 rebuild, which equals land exactly (W and D 0) |
| shrineD | 76 | M 44, C 32 | M lines in the 5a4f50d rebuild; the 073d8f0 rebuild moves none (T 0); C lines first in the 67ab693 rebuild, which equals land exactly (W and D 0) |
| **total** | **580** | M 357, C 193, T 30 |  |

All files per mode:

| mode | lines moved | cause |
|---|---|---|
| fixture | 252 | M 196, N 56 |
| catalog | 304 | M 158, C 118, N 28 |
| shrine | 300 | M 160, C 88, N 32, T 20 |
| shrineS2 | 288 | M 140, C 64, N 44, T 40 |
| shrineS3 | 290 | M 142, C 110, N 30, T 8 |
| shrineU | 302 | M 192, C 80, N 26, T 4 |
| shrineT1 | 300 | M 152, C 80, N 48, T 20 |
| shrineT2 | 310 | M 138, C 110, N 34, T 28 |
| shrineD | 326 | M 178, C 130, N 18 |
| final-released-all.log | 58 | M 28, C 28, T 2 |
| **total** | **2730** | M 1484, C 808, N 316, T 122 |

### 4.5 enc

No faults, fallbacks, failed checks or stderr output in either tree; all 329 game rows read checks ok.

| suite (bosspilot mode) | lines moved | cause |
|---|---|---|
| enc09 | 168 | M 40, C 108, N 20 |
| enc09-seeds | 174 | M 40, C 118, N 16 |
| enc09-auto | 114 | M 26, C 76, N 12 |
| enc09-finals | 156 | M 42, T 8, C 92, N 14 |
| enc09-rooms | 114 | M 26, C 76, N 12 |
| enc09-cards | 172 | M 16, T 8, C 118, N 30 |
| enc10 | 238 | M 96, C 126, N 16 |
| enc10-nab | 92 | M 32, T 8, C 52 |
| enc10-seeds | 252 | M 88, T 24, C 134, N 6 |
| enc10-hagatha | 56 | M 16, C 36, N 4 |
| enc10a | 246 | M 98, T 20, C 104, N 24 |
| enc10b | 230 | M 96, T 16, C 110, N 8 |
| enc10-cards | 270 | M 48, T 18, C 172, N 32 |
| enc10-shrine | 314 | M 224, T 24, C 62, N 4 |
| **total** | **2596** | **M 888, T 126, C 1384, N 198** |

Boss wins at each chain point (base / M / T / C / W / D / LAND): enc09 15/15/15/14/14/14/14, enc09-seeds 15/14/..., enc09-auto 11 -> 10 (C), enc09-finals 20 -> 19 (M), enc09-rooms 7 -> 7, enc09-cards 23 -> 24 (M), enc10 23 -> 24 (T), enc10-nab 10 -> 9 (M), enc10-seeds 24 -> 23 (C), enc10-hagatha 6, enc10a 25, enc10b 22, enc10-cards 17 -> 16 (C), enc10-shrine 31 -> 30 (M). `power-unused` (a report column) moves in enc09, enc09-seeds, enc10-shrine (1 -> 0) and enc10-seeds (0 -> 1), all C.

### 4.6 rules05, cross05, rules06, cross06

Every mode was rerun at 5a4f50d, 073d8f0 and 67ab693; on all 78 the 67ab693 rerun equals LAND byte for byte, so W, D and the tail move nothing here. The last column: game lines with checks ok / FAIL, boss wins, failed checks, exit of runs 1/2.

#### rules05

| suite (mode) | lines moved | cause | base -> land (game lines ok/FAIL, boss wins, failed checks, exit runs 1/2) |
|---|---|---|---|
| rules05-DALA_829 | 130 | M 73, T 8, C 37, N 12 | 16/0, 11, 0, 0/0 -> 16/0, 11, 0, 0/0 |
| rules05-DALA_831 | 92 | M 64, C 22, N 6 | 12/0, 8, 0, 0/0 -> 12/0, 8, 0, 0/0 |
| rules05-DALA_832 | 124 | M 81, T 4, C 33, N 6 | 16/0, 10, 0, 0/0 -> 16/0, 11, 0, 0/0 |
| rules05-DALA_833 | 94 | M 64, C 22, N 8 | 12/0, 8, 0, 0/0 -> 12/0, 10, 0, 0/0 |
| rules05-DALA_851 | 132 | M 91, T 4, C 31, N 6 | 16/0, 13, 0, 0/0 -> 16/0, 12, 0, 0/0 |
| rules05-DALA_852 | 130 | M 75, T 4, C 39, N 12 | 16/0, 10, 0, 0/0 -> 16/0, 12, 0, 0/0 |
| rules05-DALA_853 | 128 | M 71, T 4, C 43, N 10 | 16/0, 9, 0, 0/0 -> 16/0, 11, 0, 0/0 |
| rules05-DALA_854 | 142 | M 59, T 54, C 29 | 16/0, 11, 0, 0/0 -> 16/0, 11, 0, 0/0 |
| rules05-DALA_855 | 128 | M 75, T 4, C 39, N 10 | 16/0, 12, 0, 0/0 -> 16/0, 13, 0, 0/0 |
| rules05-DALA_856 | 128 | M 71, T 4, C 43, N 10 | 16/0, 10, 0, 0/0 -> 16/0, 10, 0, 0/0 |
| rules05-DALA_858 | 126 | M 80, C 38, N 8 | 16/0, 9, 0, 0/0 -> 16/0, 10, 0, 0/0 |
| rules05-DALA_859 | 132 | M 89, T 8, C 29, N 6 | 16/0, 10, 0, 0/0 -> 16/0, 11, 0, 0/0 |
| rules05-DALA_860 | 130 | M 83, C 43, N 4 | 16/0, 10, 0, 0/0 -> 16/0, 12, 0, 0/0 |
| rules05-DALA_861 | 128 | M 76, T 8, C 34, N 10 | 16/0, 9, 0, 0/0 -> 16/0, 10, 0, 0/0 |
| rules05-DALA_862 | 138 | M 95, T 4, C 35, N 4 | 16/0, 11, 0, 0/0 -> 16/0, 11, 0, 0/0 |
| rules05-DALA_863 | 122 | M 76, T 10, C 24, N 12 | 16/0, 10, 0, 0/0 -> 16/0, 10, 0, 0/0 |
| rules05-DALA_865 | 142 | M 59, T 48, C 35 | 16/0, 13, 0, 0/0 -> 16/0, 14, 0, 0/0 |
| rules05-DALA_867 | 134 | M 79, T 4, C 43, N 8 | 16/0, 7, 0, 0/0 -> 16/0, 8, 0, 0/0 |

#### cross05

| suite (mode) | lines moved | cause | base -> land (game lines ok/FAIL, boss wins, failed checks, exit runs 1/2) |
|---|---|---|---|
| cross-w2-DALA_829 | 132 | M 70, T 8, C 46, N 8 | 14/0, 12, 0, 0/0 -> 14/0, 11, 0, 0/0 |
| cross-w2-DALA_831 | 128 | M 76, C 40, N 12 | 14/0, 11, 0, 0/0 -> 14/0, 11, 0, 0/0 |
| cross-w2-DALA_832 | 136 | M 74, T 14, C 36, N 12 | 14/0, 10, 0, 0/0 -> 14/0, 12, 0, 0/0 |
| cross-w2-DALA_833 | 122 | M 66, C 42, N 14 | 14/0, 14, 0, 0/0 -> 14/0, 13, 0, 0/0 |
| cross-w2-DALA_851 | 136 | M 88, T 8, C 36, N 4 | 14/0, 11, 0, 0/0 -> 14/0, 12, 0, 0/0 |
| cross-w2-DALA_852 | 120 | M 58, C 50, N 12 | 13/0, 13, 0, 0/0 -> 13/0, 10, 0, 0/0 |
| cross-w2-DALA_853 | 108 | M 46, C 46, N 16 | 13/0, 10, 0, 0/0 -> 13/0, 12, 0, 0/0 |
| cross-w2-DALA_854 | 136 | M 54, T 42, C 36, N 4 | 14/0, 10, 0, 0/0 -> 14/0, 11, 0, 0/0 |
| cross-w2-DALA_855 | 126 | M 62, T 4, C 50, N 10 | 14/0, 12, 0, 0/0 -> 14/0, 12, 0, 0/0 |
| cross-w2-DALA_856 | 126 | M 66, T 8, C 42, N 10 | 14/0, 12, 0, 0/0 -> 14/0, 10, 0, 0/0 |
| cross-w2-DALA_858 | 130 | M 66, T 8, C 50, N 6 | 14/0, 11, 0, 0/0 -> 14/0, 10, 0, 0/0 |
| cross-w2-DALA_859 | 104 | M 56, T 4, C 32, N 12 | 14/0, 9, 0, 0/0 -> 14/0, 9, 0, 0/0 |
| cross-w2-DALA_860 | 128 | M 70, C 46, N 12 | 14/0, 11, 0, 0/0 -> 14/0, 14, 0, 0/0 |
| cross-w2-DALA_861 | 132 | M 78, T 4, C 42, N 8 | 14/0, 10, 0, 0/0 -> 14/0, 11, 0, 0/0 |
| cross-w2-DALA_862 | 124 | M 62, C 46, N 16 | 14/0, 12, 0, 0/0 -> 14/0, 11, 0, 0/0 |
| cross-w2-DALA_863 | 146 | M 72, T 24, C 42, N 8 | 14/0, 10, 0, 0/0 -> 13/1, 11, 1, 1/1 |
| cross-w2-DALA_865 | 136 | M 54, T 42, C 36, N 4 | 14/0, 14, 0, 0/0 -> 14/0, 13, 0, 0/0 |
| cross-w2-DALA_867 | 134 | M 62, T 12, C 50, N 10 | 14/0, 9, 0, 0/0 -> 14/0, 9, 0, 0/0 |

#### rules06

| suite (mode) | lines moved | cause | base -> land (game lines ok/FAIL, boss wins, failed checks, exit runs 1/2) |
|---|---|---|---|
| rules06-ULDA_702 | 140 | M 96, T 4, C 34, N 6 | 16/0, 9, 0, 0/0 -> 16/0, 11, 0, 0/0 |
| rules06-ULDA_705 | 132 | M 75, C 43, N 14 | 16/0, 10, 0, 0/0 -> 16/0, 11, 0, 0/0 |
| rules06-ULDA_706 | 100 | M 64, C 22, N 14 | 12/0, 10, 0, 0/0 -> 12/0, 8, 0, 0/0 |
| rules06-ULDA_707 | 126 | M 67, C 43, N 16 | 16/0, 11, 0, 0/0 -> 16/0, 10, 0, 0/0 |
| rules06-ULDA_708 | 120 | M 51, T 12, C 39, N 18 | 16/0, 12, 0, 0/0 -> 16/0, 12, 0, 0/0 |
| rules06-ULDA_709 | 132 | M 84, C 38, N 10 | 16/0, 8, 0, 0/0 -> 15/1, 10, 1, 1/1 |
| rules06-ULDA_710 | 140 | M 91, T 4, C 39, N 6 | 16/0, 11, 0, 0/0 -> 16/0, 10, 0, 0/0 |
| rules06-ULDA_711 | 130 | M 71, T 4, C 43, N 12 | 16/0, 8, 0, 0/0 -> 16/0, 8, 0, 0/0 |
| rules06-ULDA_712 | 126 | M 80, T 4, C 34, N 8 | 16/0, 14, 0, 0/0 -> 16/0, 13, 0, 0/0 |
| rules06-ULDA_713 | 136 | M 84, T 4, C 38, N 10 | 16/0, 14, 0, 0/0 -> 16/0, 13, 0, 0/0 |
| rules06-ULDA_714 | 126 | M 71, T 4, C 35, N 16 | 16/0, 8, 0, 0/0 -> 16/0, 9, 0, 0/0 |
| rules06-ULDA_715 | 110 | M 66, T 8, C 16, N 20 | 16/0, 11, 0, 0/0 -> 16/0, 11, 0, 0/0 |
| rules06-ULDA_719 | 128 | M 81, T 4, C 25, N 18 | 16/0, 10, 0, 0/0 -> 16/0, 11, 0, 0/0 |
| rules06-ULDA_720 | 136 | M 94, T 4, C 28, N 10 | 16/0, 9, 0, 0/0 -> 16/0, 8, 0, 0/0 |
| rules06-ULDA_721 | 116 | M 45, T 8, C 41, N 22 | 16/0, 13, 0, 0/0 -> 16/0, 12, 0, 0/0 |
| rules06-ULDA_724 | 132 | M 75, C 43, N 14 | 16/0, 11, 0, 0/0 -> 16/0, 10, 0, 0/0 |
| rules06-ULDA_729 | 136 | M 45, C 81, N 10 | 16/0, 11, 0, 0/0 -> 16/0, 13, 0, 0/0 |
| rules06-ULDA_801 | 120 | M 46, C 48, N 26 | 16/0, 9, 0, 0/0 -> 16/0, 9, 0, 0/0 |
| rules06-ULDA_802 | 128 | M 55, T 8, C 47, N 18 | 16/0, 10, 0, 0/0 -> 16/0, 9, 0, 0/0 |
| rules06-ULDA_803 | 134 | M 79, T 8, C 39, N 8 | 16/0, 11, 0, 0/0 -> 16/0, 11, 0, 0/0 |
| rules06-ULDA_804 | 132 | M 67, T 8, C 43, N 14 | 16/0, 9, 0, 0/0 -> 16/0, 12, 0, 0/0 |

#### cross06

| suite (mode) | lines moved | cause | base -> land (game lines ok/FAIL, boss wins, failed checks, exit runs 1/2) |
|---|---|---|---|
| cross06-w3-ULDA_702 | 112 | M 56, T 4, C 40, N 12 | 12/0, 10, 0, 0/0 -> 12/0, 7, 0, 0/0 |
| cross06-w3-ULDA_705 | 112 | M 64, C 36, N 12 | 12/0, 9, 0, 0/0 -> 12/0, 10, 0, 0/0 |
| cross06-w3-ULDA_706 | 120 | M 76, C 36, N 8 | 12/0, 10, 0, 0/0 -> 12/0, 10, 0, 0/0 |
| cross06-w3-ULDA_707 | 110 | M 60, T 4, C 36, N 10 | 12/0, 10, 0, 0/0 -> 12/0, 10, 0, 0/0 |
| cross06-w3-ULDA_708 | 112 | M 68, C 32, N 12 | 12/0, 8, 0, 0/0 -> 12/0, 10, 0, 0/0 |
| cross06-w3-ULDA_709 | 116 | M 68, C 40, N 8 | 12/0, 9, 0, 0/0 -> 12/0, 9, 0, 0/0 |
| cross06-w3-ULDA_710 | 116 | M 64, C 44, N 8 | 12/0, 8, 0, 0/0 -> 12/0, 10, 0, 0/0 |
| cross06-w3-ULDA_711 | 120 | M 64, T 4, C 40, N 12 | 12/0, 7, 0, 0/0 -> 12/0, 8, 0, 0/0 |
| cross06-w3-ULDA_712 | 96 | M 48, C 32, N 16 | 12/0, 10, 0, 0/0 -> 12/0, 10, 0, 0/0 |
| cross06-w3-ULDA_713 | 114 | M 64, T 4, C 40, N 6 | 12/0, 11, 0, 0/0 -> 12/0, 9, 0, 0/0 |
| cross06-w3-ULDA_714 | 94 | M 48, C 24, N 22 | 12/0, 7, 0, 0/0 -> 12/0, 8, 0, 0/0 |
| cross06-w3-ULDA_715 | 108 | M 48, T 4, C 44, N 12 | 12/0, 8, 0, 0/0 -> 12/0, 10, 0, 0/0 |
| cross06-w3-ULDA_719 | 104 | M 64, C 28, N 12 | 11/0, 8, 0, 0/0 -> 11/0, 7, 0, 0/0 |
| cross06-w3-ULDA_720 | 114 | M 64, T 12, C 24, N 14 | 12/0, 10, 0, 0/0 -> 12/0, 8, 0, 0/0 |
| cross06-w3-ULDA_721 | 100 | M 36, C 44, N 20 | 12/0, 9, 0, 0/0 -> 12/0, 8, 0, 0/0 |
| cross06-w3-ULDA_724 | 96 | M 48, C 32, N 16 | 12/0, 9, 0, 0/0 -> 12/0, 10, 0, 0/0 |
| cross06-w3-ULDA_729 | 120 | M 32, C 84, N 4 | 12/0, 10, 0, 0/0 -> 12/0, 8, 0, 0/0 |
| cross06-w3-ULDA_801 | 98 | M 44, C 36, N 18 | 12/0, 8, 0, 0/0 -> 12/0, 9, 0, 0/0 |
| cross06-w3-ULDA_802 | 110 | M 60, C 40, N 10 | 12/0, 8, 0, 0/0 -> 12/0, 9, 0, 0/0 |
| cross06-w3-ULDA_803 | 116 | M 64, C 44, N 8 | 12/0, 7, 0, 0/0 -> 12/0, 9, 0, 0/0 |
| cross06-w3-ULDA_804 | 104 | M 56, T 4, C 36, N 8 | 11/0, 9, 0, 0/0 -> 11/0, 8, 0, 0/0 |

### 4.7 w1, w2, w4, w5, w6

#### w1

| suite (bosspilot mode) | lines moved | cause | base verdict | land verdict |
|---|---|---|---|---|
| old01 | 90 | M 40, C 48, N 2 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| secretfix | 52 | M 16, C 32, N 4 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| plague-95 | 16 | M 8, C 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| plague-110 | 32 | M 24, C 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| plague-195 | 16 | M 8, C 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| plague-199 | 16 | M 8, C 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| plague-210 | 24 | T 16, C 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| finale | 62 | M 16, T 8, C 32, N 6 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| relay | 16 | M 8, C 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| collectA | 246 | M 80, T 8, C 152, N 6 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| collectP1 | 48 | M 32, C 16 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| collectP2 | 52 | M 40, C 8, N 4 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| collectP3 | 56 | M 24, C 32 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| collectP4 | 28 | M 24, N 4 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc03a | 142 | M 40, T 8, C 64, N 30 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc03b | 184 | M 32, T 24, C 112, N 16 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc03c | 96 | T 16, C 48, N 32 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc01-f03 | 148 | M 48, T 8, C 80, N 12 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| icarax2 | 48 | M 24, C 24 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| f04-boss | 246 | M 80, T 32, C 104, N 30 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| f04-player | 196 | M 80, T 8, C 104, N 4 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| f04-icarax0 | 40 | M 16, C 24 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| f04-icarax110 | 48 | M 32, C 16 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| f04-icarax210 | 36 | T 8, C 24, N 4 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| final-w1.log | 108 | M 69, T 10, C 29 |  |  |

#### w2

| suite (bosspilot mode) | lines moved | cause | base verdict | land verdict |
|---|---|---|---|---|
| enc01 | 144 | M 48, T 8, C 80, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| secret4 | 174 | M 72, C 80, N 22 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| rules01-DALA_850 | 80 | M 32, C 40, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| rules01-DALA_864 | 84 | M 40, C 40, N 4 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| rules01-DALA_866 | 74 | M 40, C 32, N 2 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc07a | 226 | M 128, T 16, C 48, N 34 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc07b | 264 | M 88, T 32, C 128, N 16 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| shrine07 | 192 | M 88, T 8, C 24, N 72 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| seeds07-19000 | 248 | M 72, T 40, C 96, N 40 | exit 0, faults 0, failed 0, fallbacks 0 | exit 1, faults 1, failed 0, fallbacks 0 |
| enc08 | 250 | M 104, C 128, N 18 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc08-tag | 66 | M 24, C 40, N 2 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc08-cards | 88 | M 8, T 24, C 48, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc08-trapped | 48 | M 8, C 32, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc08-seeds | 254 | M 88, C 152, N 14 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| final-w2.log | 66 | M 29, T 5, C 32 |  |  |

#### w4

| suite (bosspilot mode) | lines moved | cause | base verdict | land verdict |
|---|---|---|---|---|
| enc11-pete | 64 | M 24, C 40 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc12 | 212 | M 56, T 32, C 120, N 4 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc12-seeds | 188 | M 32, T 24, C 112, N 20 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc12-hidden | 148 | M 48, C 96, N 4 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc13a | 208 | M 104, T 16, C 64, N 24 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc13b | 184 | M 40, T 8, C 120, N 16 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc13-seeds | 196 | M 80, T 16, C 88, N 12 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc11a | 212 | M 56, T 16, C 120, N 20 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc11b | 192 | M 72, C 112, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc11-cards | 176 | M 40, C 112, N 24 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc11-shrine | 218 | M 64, T 8, C 56, N 90 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| final-w4.log | 54 | M 26, C 28 |  |  |

#### w5

| suite (bosspilot mode) | lines moved | cause | base verdict | land verdict |
|---|---|---|---|---|
| enc14 | 226 | M 88, C 120, N 18 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc14-seeds | 224 | M 88, C 104, D 8, N 24 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc14-flight | 64 | M 24, T 8, C 8, D 24 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc14-cards | 90 | M 24, C 56, N 10 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc15 | 228 | M 80, T 8, C 128, N 12 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc15-seeds | 212 | M 64, T 8, C 112, N 28 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc15-rat | 64 | M 32, C 32 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc15-toys | 72 | M 32, C 40 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc16 | 210 | M 64, C 128, N 18 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc16-seeds | 212 | M 48, T 16, C 128, N 20 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc16-carousel | 54 | M 8, T 16, C 24, N 6 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc16-cards | 126 | M 24, C 88, N 14 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc19a | 152 | M 32, T 24, C 96 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc19b | 134 | M 40, C 80, N 14 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc19-seeds-a | 148 | M 16, T 32, C 96, N 4 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc19-seeds-b | 144 | M 56, C 80, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc17 | 228 | M 64, T 16, C 136, N 12 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc17-seeds | 220 | M 48, T 16, C 136, N 20 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc17-void | 56 | M 32, C 24 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc17-cards | 152 | M 48, T 8, C 80, N 16 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc18a | 96 | M 48, C 40, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc18b | 100 | M 40, C 56, N 4 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc18-finale | 80 | M 16, T 24, C 40 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| final-w5.log | 110 | M 64, T 2, C 44 |  |  |

#### w6

| suite (bosspilot mode) | lines moved | cause | base verdict | land verdict |
|---|---|---|---|---|
| enc20a | 138 | M 48, T 16, C 64, N 10 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc20b | 144 | M 56, T 8, C 72, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc20-seeds-a | 152 | M 48, T 24, C 72, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc20-seeds-b | 152 | M 56, T 8, C 80, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc21a | 126 | M 40, T 8, C 72, N 6 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc21b | 132 | M 32, C 80, N 20 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc21-seeds-a | 136 | M 16, T 32, C 80, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc21-seeds-b | 138 | M 48, C 80, N 10 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc22a | 128 | M 40, T 8, C 72, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc22b | 160 | M 48, T 24, C 80, N 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc22-seeds-a | 23044 | M 44, C 22988, N 12 | exit 0, faults 0, failed 0, fallbacks 0 | exit 134, no summary (crash) |
| enc22-seeds-b | 154 | M 32, T 32, C 80, N 10 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc23 | 78 | M 24, C 48, N 6 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc23-seeds | 84 | M 24, T 8, C 48, N 4 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc24 | 56 | M 24, T 8, C 24 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| plague24-95 | 24 | M 8, T 8, C 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| plague24-110 | 32 | M 24, C 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| plague24-195 | 32 | M 24, C 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| plague24-210 | 32 | M 24, C 8 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| tekahn24 | 24 | T 8, C 16 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| enc23-cards | 114 | M 16, C 80, N 18 | exit 0, faults 0, failed 0, fallbacks 0 | exit 0, faults 0, failed 0, fallbacks 0 |
| final-w6.log | 110 | M 64, T 1, C 45 |  |  |

### 4.8 c25, p9

#### c25

| suite (mode) | lines moved | cause | exit base -> land | summary moves base -> land (faults, failed checks, wins) |
|---|---|---|---|---|
| finale25 | 80 | M 44, T 12, C 24 | 0 -> 0 | power-unused 0->1; most boss Secrets 3->5 |
| tekahn25 | 24 | M 12, T 4, C 8 | 0 -> 0 | boss wins 0->1 |
| sweep25-a | 124 | M 56, T 20, C 44, N 4 | 0 -> 0 | summary = |
| sweep25-b | 128 | M 68, T 8, C 44, N 8 | 0 -> 0 | summary = |
| sweep25-c | 120 | M 80, T 12, C 28 | 1 -> 1 | summary = |
| final-c25.log | 8 | M 4, C 4 |  |  |
| **total** | **484** | M 264, T 56, C 152, N 12 |  |  |

#### p9

| suite (mode) | lines moved | cause | exit base -> land | summary moves base -> land (faults, failed checks, wins) |
|---|---|---|---|---|
| pairs9-1 | 518 | M 256, T 60, C 116, N 86 | 0 -> 0 | boss wins 59->62 |
| pairs9-2 | 540 | M 172, T 20, C 328, N 20 | 0 -> 0 | boss wins 54->56; turn caps 0->1 |
| pairs9-3 | 606 | M 228, T 12, C 340, D 4, N 22 | 0 -> 0 | boss wins 65->67 |
| pairs9-4 | 536 | M 280, T 40, C 192, N 24 | 0 -> 0 | boss wins 54->53; turn caps 1->0 |
| pairs9-5 | 480 | M 320, T 44, C 32, D 4, N 80 | 0 -> 0 | boss wins 61->59 |
| pairs9-6 | 526 | M 224, T 228, C 20, N 54 | 0 -> 0 | summary = |
| pairs9-7 | 418 | M 256, T 48, C 20, D 4, N 90 | 0 -> 1 | boss wins 51->49; faults 0->1 |
| pairs9-8 | 514 | M 348, T 44, C 48, N 74 | 0 -> 0 | boss wins 65->64 |
| pairs9-9 | 440 | M 292, T 60, C 8, N 80 | 0 -> 0 | boss wins 56->57 |
| pairs9-10 | 512 | M 332, T 76, C 32, D 8, N 64 | 0 -> 0 | boss wins 63->62 |
| pairs9-11 | 470 | M 300, T 52, C 16, N 102 | 0 -> 0 | boss wins 59->57 |
| pairs9-12 | 548 | M 220, T 240, C 36, N 52 | 0 -> 0 | boss wins 57->55 |
| pairs9-13 | 428 | M 268, T 40, C 12, N 108 | 0 -> 0 | boss wins 51->53 |
| pairs9-14 | 446 | M 296, T 44, C 16, D 4, N 86 | 0 -> 0 | boss wins 47->42 |
| pairs9-15 | 510 | M 364, T 28, C 36, D 4, N 78 | 0 -> 0 | boss wins 51->56 |
| pairs9-16 | 462 | M 312, T 36, C 28, N 86 | 0 -> 0 | boss wins 52->48; turn caps 0->1 |
| pairs9-17 | 458 | M 276, T 56, C 36, N 90 | 0 -> 0 | boss wins 67->65 |
| pairs9-18 | 398 | M 284, T 24, C 4, N 86 | 0 -> 0 | summary = |
| pairs9-19 | 434 | M 268, T 44, C 20, D 4, N 98 | 0 -> 0 | boss wins 53->52; turn caps 0->1 |
| pairs9-20 | 524 | M 408, T 20, C 24, D 4, N 68 | 0 -> 0 | boss wins 66->64; turn caps 0->1 |
| pairs9-21 | 376 | M 220, T 36, C 24, N 96 | 0 -> 0 | boss wins 53->54 |
| pairs9-22 | 478 | M 268, T 56, C 52, N 102 | 0 -> 0 | boss wins 58->60 |
| pairs9-23 | 516 | M 384, T 48, C 16, N 68 | 0 -> 0 | boss wins 51->46 |
| pairs9-24 | 496 | M 356, T 32, C 24, D 4, N 80 | 0 -> 0 | boss wins 59->60 |
| pairs9-25 | 276 | M 184, T 32, N 60 | 0 -> 0 | boss wins 35->34 |
| ends9-escape | 44 | M 16, T 4, C 20, N 4 | 0 -> 0 | summary = |
| ends9-refuse | 16 | M 12, C 4 | 0 -> 0 | summary = |
| ends9-rewind | 24 | M 8, T 4, C 4, N 8 | 0 -> 0 | summary = |
| ends9-toki | 32 | M 20, C 12 | 0 -> 0 | games 8->6; restarts 3 rewind / 2 timeline->3 rewind / 0 timeline; boss wins 5->6 |
| ends9-tekahn | 16 | M 8, T 8 | 0 -> 0 | summary = |
| treasure9-0-21 | 154 | M 84, T 20, C 40, N 10 | 0 -> 0 | player wins 17->21; boss wins 4->0 |
| treasure9-21-21 | 150 | M 68, T 20, C 56, N 6 | 0 -> 0 | player wins 18->17; ties 0->1 |
| treasure9-42-21 | 154 | M 64, T 28, C 44, N 18 | 0 -> 0 | player wins 21->20; boss wins 0->1 |
| treasure9-63-21 | 144 | M 64, T 8, C 56, N 16 | 0 -> 0 | player wins 19->21; boss wins 2->0 |
| treasure9-84-21 | 144 | M 52, T 28, C 48, N 16 | 0 -> 0 | player wins 21->20; boss wins 0->1 |
| treasure9-105-21 | 146 | M 60, T 28, C 48, N 10 | 0 -> 0 | player wins 19->18; ties 0->1 |
| final-p9.log | 120 | M 52, T 30, C 38 |  |  |
| **total** | **13054** | M 7624, T 1598, C 1850, D 40, N 1942 |  |  |

### 4.9 hall

hall/<name>.txt: 293 lines, all M (the `5a4f50d` export reproduces LAND's hall output byte for byte for all 39 harnesses, and `x/Mfacts` restores BASE for every data-caused line). final-hall.log: 104 (M 64, N 40). builds/hall-*.txt: 906, N (worktree path, Time Elapsed, warning order; the sorted, path-normalized line sets are equal, 0 errors).

| suite | lines moved | cause |
|---|---|---|
| audit-chunk-1 | 10 | M (data) |
| audit-chunk-11 | 42 | M (data) |
| audit-chunk-12 | 14 | M (data) |
| audit-chunk-13 | 10 | M (data) |
| audit-chunk-14 | 14 | M (data) |
| audit-chunk-15 | 6 | M (data) |
| audit-chunk-7 | 6 | M (data) |
| audit-chunk-9 | 6 | M (data) |
| audit-chunk-6 | 2 | M (data) |
| audit-chunk-17 | 22 | M: 14 location rule, 6 data, 2 summary |
| audit-chunk-18 | 10 | M (location rule) |
| audit-chunk-19 | 29 | M: 19 location rule, 8 taught spell, 2 summary |
| audit-fix-Amirdrassil_cs | 36 | M (location rule) |
| audit-fix-EruptingVolcano_cs | 16 | M (location rule) |
| audit-fix-LadyAzshara_cs | 38 | M (location rule) |
| audit-fix-UnderbellyNetwork_cs | 26 | M (location rule) |
| audit-fix-HideousHusk_cs | 6 | M (Husk rule) |
| the other 22 harnesses | 0 | — |

By sub-cause (M): 37.0 card rows 92 lines (18 tests, 28 checks); spell-school tag 1635 8 lines (notes only); location cooldown #193 149 lines (17 tests, 53 checks); Treant taught-spell target 8 lines (1 test, 2 checks); Hideous Husk steal cap 4 lines (1 test, 1 check); SUMMARY lines 32. Pass/fail: 16 harnesses go from 0 bad tests to 37 and from 0 failed checks to 84; the other 23 are unchanged; nothing crashed.

## 5. Regressions found by the comparison

Every check that went PASS -> FAIL, and every new fault or crash. Where the cause is an intended data change the suite was
updated (section 6). The others are below; none was hidden by a re-record (section 7.3 lists what was left out).

### 5.1 Old Dungeon Run saves replay differently (c-enc-25 L1 and L4; owner decision needed)

**What fails.** c-enc-25 L1 and L4 (two lines) replay Dungeon Run runs that were recorded and saved before the merge
(`verify/fixtures/p8f25/...`, written by `record_replay_v3.sh` on the pre-merge engine). They still load, and they still
replay to the end, but they no longer replay step for step: the first line that differs is a draft that reads the same
except for its state digest; L1 reports "165 lines differ" at `5a4f50d` and "262 lines differ" in LAND (C then moves
more steps, because the draft weights changed). c-enc-25 goes 42/0 -> 39/3 (the third FAIL is L4's second line).

**Cause.** M: the merge's 37.0 card data (costs and stats of cards the run drafts and plays) reaches the run state and the
draft weights, so a saved run's later steps come out differently on the merged engine. The owner decision took
upstream's facts rows; no decision covers what that does to saves made before it. T, W and D do not move it (`wt/dal774`,
`073d8f0` plus the DAL fix, equals the `073d8f0` record); C moves only its detail text.

**What was done.** Nothing: the fixtures are not re-recorded and the check is not weakened. c-enc-25 is left failing and
`verify/baseline/runs` holds no c-enc-25 log (it never had one).

**Options for the owner.**
1. Re-record the fixtures on the merged engine (`record_replay_v3.sh`), accepting that a run saved on an older build
   continues differently after the update. Smallest change; the check then proves replay determinism on the new engine
   again.
2. Accept the difference as it is and change L1/L4 to check what still holds (the save loads, the replay reaches the end,
   the run's own state is valid) instead of step-for-step equality.
3. A compatibility path: record the card-data version in the save and replay old saves against the facts they were made
   with. Most faithful, most work, and it keeps two card files alive in the engine.

### 5.1b pairs9-7: a NullReferenceException in a Dungeon Run game (engine bug, already in BASE)

**Fixed on `wip/fix3`** (`6423ace`, `499e19d`; not landed yet): see 5.3b.

`bp.sh pairs9 7`, case 488 (acts-v4h floor 13 ulda_35_ptah, MAGE, rules ULDA_804 and DALA_855) is now
`-> FAULT NullReferenceException` (BASE: `-> boss turns 34`); exit 0 -> 1, faults 0 -> 1. Single-case reruns show it at
`5a4f50d`, `073d8f0` and `67ab693` (cause M: the merged engine's trajectory reaches it). The bug itself is older: the run
player has Zentimo (TRL_085) on the board and casts Tribute Dance (DINO_414) on a minion with neighbours. Zentimo's
trigger queues the neighbour targets with `EnqueuePendingTask` inside an event whose `CurrentQueue` is null, and the
selector step's `Game.ProcessTasks` then reaches `TaskQueue.ResumePendingTasks` (`TaskProcessor.cs:232`) with a null
queue. A minimal repro throws the same exception on the BASE and the LAND engine. Tribute Dance came from Emberscarred
Whelp's (FIR_927) Discover, Emberscarred Whelp from Carrier Whelp (CATA_556, a run-deck card): both are offline-pool
client cards marked `ExcludeFromLegacyRandomPools`, generated in a run match through `OfflinePoolCatalog` membership,
which BASE has too. Spirit of the Dragonhawk (TRL_319) uses the same `EnqueuePendingTask` pattern and is likely affected.

Not fixed here: an engine change to the task queue reaches every game, and its own regression has to run after it. pairs9-7
keeps no baseline (section 7.3). Recommendation: resume pending tasks into a fresh queue when `CurrentQueue` is null (or
let the selector's drain respect the open event), with an engine-proof test built from the minimal repro; and an owner
look at whether offline-pool cards should be generated in run matches at all, given decision a.

### 5.2 w6 enc22-seeds-a: stack overflow in the boss's search (engine bug, exposed by C)

**Fixed on `wip/fix3`** (`467b439`, `039f9de`, `32d74c9`; not landed yet): see 5.3b.

`bp.sh enc22-seeds-a` dies with a stack overflow (exit 134 in both runs). BASE plays 16 games (13 boss wins); LAND stops
after game 8 with no summary line and 3,361,507 bytes on stderr (22,952 stack-trace lines, C). `bp.sh` still prints
"identical" for it: only `exit=134` and the Aborted lines show the crash. The chain: `5a4f50d` and `073d8f0` finish all 16
games; `67ab693`, `b941d7a` and LAND crash at the same point; BASE with only C's catalog file finishes (it plays a different
game there). Game 9 is ulda_65_thrud against the run player's Warrior, whose board holds Barricade Basher (DINO_400),
Armorsmith (EX1_402), Alley Armorsmith (CFM_756) and Axe Flinger (BRM_016); the boss holds Commanding Shout, two Ironfur
Grizzlies and Vendetta. The overflow is inside the boss's lethal search (`GoldenPilot -> LethalJob -> FairBotState.Apply`
-> a spell's DamageTask -> TakeDamage -> ProcessTasks -> AttackTask -> AttackPhase -> TakeDamage ...): damage gives Armor,
Armor makes the Basher attack, the attack deals damage, with no depth cap. A minimal probe ends on both engines, but the
merged engine runs the chain one attack further. Reading: a real engine bug (an unbounded trigger recursion) that C's
re-tuned decks now reach. Not fixed here (an engine change; same reason as 5.1b); enc22-seeds-a keeps its wave-6
baseline. Recommendation: cap or queue the Basher's "after you gain Armor" attack (the retail game queues it as a
trigger), with a test from the board above.

### 5.3 w2 seeds07-19000: the boss pilot loops on a no-op hero power (exposed by C)

**Fixed on `wip/fix3`** (not landed yet): by `01d3c02` (retail's evolve reroll) and `a9e83f4` (the boss pilot's hero power
loop guard), see "The current fix" below and 5.3b. The first fix, `d0e2ffe`'s `CanEvolve` gate, was reverted by `01d3c02`.

`bp.sh seeds07 19000` has a new FAULT: game 6, loot_06_blackseed against a Rogue, "stuck after 1500 actions" with
Evolvomancy repeated on Mountain Giant. `073d8f0` plays it out; `67ab693`, `b941d7a`, `826bc34` and LAND fault. The boss has
Coldarra Drake (AT_008: unlimited hero power uses) and its own Mountain Giant; Evolve finds no scripted 13-Cost minion and
does nothing (`DungeonRunEncounters.F07.cs`, `pool.Count == 0`), so the free power is a legal no-op and the pilot keeps
choosing it. On its own the power exhausts normally. Reading: a latent no-progress loop (a legal option that changes
nothing). Not fixed here; seeds07-19000 keeps its wave-6 baseline. Recommendation: do not offer (or score as worthless) a
power use whose target has no evolve candidate, and a check that the boss pilot never repeats an option that leaves the
state unchanged.

**The first fix (superseded).** Fixed after the landing on `wip/fix3` (`d0e2ffe`), then reverted by `01d3c02`:
Evolvomancy (LOOTA_BOSS_06p) and Greater Evolution (LOOTA_BOSS_29p) carried a target predicate, so a minion with no
scripted minion of its Cost + N was not a choice (A New Face's rule, GILA_BOSS_56p, removed by `01d3c02` too). The results
it moved, as measured on `d0e2ffe` (the current figures are under "The current fix"):
- seeds07-19000: game 6 `FAULT` -> `boss`, the summary's faults 1 -> 0; no other line.
- c-enc-07: A13b reworded, A13c, A13d and A14b new, RESULT 161 -> 164.
- randplay: the `regkeys(nonTB)` line, 2678 hash 400302520565D8B1 -> 2680 hash 08642A25A93A78D2. ContinuationRegistry
  registers every Card definition field, so the two predicates add the keys
  `card/LOOTA_BOSS_06p/v1/<SourceTargetingPredicate>k__BackingField` and the same for 29p (25 predicate keys, was 23).
  Snapshot bytes, the schema fingerprint, every existing key, the games and the digest do not move: a Card is written as
  its id, and delegates are not definition types. `HANDOFF.md`'s "regkeys 2678" is the landing's figure.

Measured unchanged on `d0e2ffe`: c-gen-9, which plays both Blackseeds (games 166 and 246), byte-identical to its baseline;
and the Blackseed modes the diagnosis reran (enc07a, enc07b, shrine07, sweep25-c, the 18 cross-w2-DALA modes). Two items
that were open at `d0e2ffe` are closed by later commits: Evolvomancy's and A New Face's adaptation notes (F07.json, F11.json
and `curation.json`) state retail's evolve rule since `39bc203`, with `make_f11.py` writing the F11 note (`d666057`) and the
encounter fixtures rebuilt for the new source hashes (`9b703b8`); and the engine models retail's reroll everywhere since
`01d3c02` (below).

**The current fix: retail's reroll (`01d3c02`) plus the boss pilot's loop guard (`a9e83f4`).** Retail does not refuse the
power. https://hearthstone.wiki.gg/wiki/Transform, Patch 16.0.0.37060: such cards "will now always re-roll the minion, even
if no minion exists in the target-cost minion pool. The minion will be re-rolled at the nearest possible cost."
https://hearthstone.wiki.gg/wiki/Coldarra_Drake: "You can use your Hero Power any number of times."
- `01d3c02` (engine): `Actions.CostTransformRules` holds the retail rule for every cost-relative random transform, and the
  `CanEvolve` predicates are removed. Evolvomancy may target any minion; on a 12-Cost Mountain Giant each use is a reroll
  into another 12-Cost minion (the same page, Patch 32.0.0.217964: "Minions that cost 11 or more mana can now only
  transform into minions that cost the same amount as them"). So under Coldarra Drake the power is a legal, never-ending
  choice, as in retail.
- `a9e83f4` (AI, not a game rule): `GoldenPilot.RestsHeroPower` (`plugin/Npc/GoldenPilot.cs`), called from the pilot's
  fair-view factory. From the second hero power use of a turn on, the pilot rests the power in its own fair view only
  (`FairBotState.RestOwnHeroPower`) when either (1) the controller's public `HEROPOWER_ACTIVATIONS_THIS_TURN` is at least
  `HeroPowerUsesPerTurn` = 10, or (2) no hero power use offered now changes the public state the pilot compares
  (`GoldenPublicKey`) in its simulated result (a simulation error counts as a change). The planner, the lethal searches
  and the fallbacks all read that view; the real game still offers the power. The first use of a turn is never guarded,
  and the guard is stateless. The unchanged-state rule cannot stop the Evolvomancy reroll (every reroll changes the
  board), so the cap of 10 is what ends the turn. The same factory serves live boss fights (`plugin/NativeMatch.cs`).
  How often a player should press a useless repeatable power is not documented by retail; the cap is the pilot's choice.
- Test: engine-proof group `hero-power-repeat` (`tests/engine-proof/HeroPowerRepeatProof.cs`). Without the guard, G3
  (Evolvomancy under Coldarra against an enemy Mountain Giant, the bosspilot budget) reached 60 decisions in one turn, 59
  of them the power; with it, the turn ends after 10 uses.
- Results on `a9e83f4` (`bp.sh`, twice each, identical, 0 stderr bytes):
  - seeds07-19000: exit 0, games 36, boss wins 32, faults 0. Against `d0e2ffe`'s run, game 6 is the only line that moves:
    `-> boss turns 16 decisions 69 ... power 39` -> `-> boss turns 18 decisions 57 ... power 26`. Without the guard (on
    `329d67b`) game 6 already ended as a boss win (`turns 16 decisions 102 ... power 75`): with the reroll the search
    stops pressing by chance, so the 1500-action FAULT of LAND is not reproduced in this mode; G3 reproduces the
    unbounded loop.
  - shrine07: one row moves against its record, `loot_29_blackseed ... TRLA_209h_Druid ... -> player`, turns 29 -> 27,
    decisions 62 -> 55, power 13 -> 12. The move is the same with and without the guard, so it comes from `01d3c02`'s
    evolve rule (the boss in that row is the second Blackseed, whose Greater Evolution follows it).
  - enc07a and enc07b: 0 lines against their records.
  - c-enc-07: RESULT 170 passed (A13b-d and A14b on the retail evolve rule; A16c-A16h from Light's Will, 5.3b).
  - randplay: games 97 and 196 move with `01d3c02`, so the digest moves too (5.3b, "Still to do").

A related latent fault: at `5a4f50d` and `073d8f0`, w2 enc08 faults with a NullReferenceException at turn 0 (loot_38_vex
against GILA_600h / mh_darius_militia). BASE and LAND do not reach that game, so it does not show in LAND, but the code
path is probably still there.

### 5.3b The fixes on wip/fix3: what retail does, and what the engine now copies

The fixes are on `wip/fix3` (`330a9c3..d3cf3fa`, then this record). They are not landed yet. The owner's rule for them:
the engine runs as Hearthstone does. Where the Hearthstone Wiki (hearthstone.wiki.gg: the Advanced rulebook, card notes
and patch histories) documents retail's behaviour, the engine copies it. Where it does not, the engine keeps its own
behaviour, and the list at the end of this section says so. Each fix had a failing engine-proof test first, built from the
minimal repro. The diagnoses, reports and reviews are in the fix3 scratchpad (`diag-*`, `impl-*`, `retail-*.md`,
`retail-verify.md`).

**Bug 1 (5.1b): Zentimo with a decision spell (`6423ace`, `499e19d`).**
- Retail: https://hearthstone.wiki.gg/wiki/Zentimo, card text: "Whenever you target a minion with a spell, cast it again
  on its neighbors." Notes: "Casting a spell with Overload with Zentimo on board will Overload once for each additional
  minion targeted." and "The additional spell casts created by Zentimo will not trigger effects such as those of Gadgetzan
  Auctioneer".
- The bug: Zentimo (TRL_085) parks its neighbour copies with `EnqueuePendingTask`. A `DecisionSpellTask` body (Tribute
  Dance and five other targeted decision spells) runs outside the task queue, so the first drain inside it called
  `TaskQueue.ResumePendingTasks` with a null `CurrentQueue` and threw.
- The engine now copies retail: each neighbour gets the spell again, Overload is paid once per extra target, and the
  copies are not casts (no Auctioneer-style after-cast triggers). `6423ace` enqueues each copy of a decision spell on the
  TARGET event's own queue. `499e19d` makes `ResumePendingTasks` wait for a drain that owns a queue (a second null-queue
  path: Spellbender, tt_010, in the same TARGET event). Plain spells, Choose One spells and hero powers, Spirit of the
  Dragonhawk (TRL_319) included, keep the pending path.
- Test: `tests/engine-proof/ZentimoPendingCopiesProof.cs`, group `zentimo-pending-copies` (Z1-Z9, C1, C2, D1, S1).
- Result: `bp.sh pairs9 7`, case 488: `FAULT NullReferenceException` -> `boss turns 32`; 50 boss wins and 0 faults
  (LAND: 49 and 1).

**Bug 2 (5.2): Barricade Basher's self-feeding attack (`467b439`, `039f9de`, `32d74c9`).**
- Retail skips a triggered attack whose attacker or defender can no longer fight:
  - https://hearthstone.wiki.gg/wiki/Advanced_rulebook, Rule 6: "Subsequent Phases of a Sequence will not run if a
    subject is required but is no longer in play." and "The subjects of combat are the attacker and defender."
  - https://hearthstone.wiki.gg/wiki/Mass_Hysteria, Notes: "When a minion that is next in queue to attack has 0 or less
    Health, its attack gets skipped."
  - https://hearthstone.wiki.gg/wiki/Swamp_King_Dred, Notes: "Swamp King Dred's triggered effect only causes an attack if,
    after previous effects are resolved, the triggering minion is still a minion and has not received lethal damage."
  - A mortally wounded minion can still be rescued: until it is removed, "the Entity can be brought back from 0 or less
    Health by healing or Health buffs" (the Advanced rulebook).
- The bug: `AttackTask` resolves a triggered attack inside the damage event that triggered it. Barricade Basher plus
  Armorsmith, against a defender that Commanding Shout keeps alive, recursed on the C# stack without bound, and the boss's
  lethal search overflowed the stack.
- The engine now copies retail. `32d74c9`: a triggered attack whose attacker or defender is out of play, mortally wounded
  (0 or less Health) or pending destroy is skipped. Nothing is declared and no attack trigger fires; the engine used to
  declare it, fire the triggers, then cancel it. The predicate is `CombatRules.CanFight` (the fork's forced-attack rule,
  moved from F06), applied by `AttackTask`, Swamp King Dred (UNG_919) and `PastColossalCombat.Force`. The rescue is kept:
  a minion healed or buffed above 0 Health before the check still attacks.
- Retail documents no stop for a loop inside one action. Its only stop for an unbounded game is the turn limit
  (https://hearthstone.wiki.gg/wiki/Last_turn: "Each game of Hearthstone has a limit of 89 turns." and "At the start of
  the 90th turn, both heroes will explode, and the game will end in a draw."). So the engine keeps its own stop:
  `467b439`'s `Game.MaxTriggeredAttackDepth` = 32 ends the game in a draw (diagnostic `Triggered attack depth limit=32`,
  shared `Game.EndUnsettled` with the cleanup budget), and `039f9de` states that it also cuts a finite chain deeper than
  32. Listed below as undocumented and kept.
- Tests: `tests/engine-proof/TriggeredAttackMortalProof.cs`, group `triggered-attack-mortal` (M1-M8: the skips, both
  rescues, Dred's retail example of two Dreds, `Force`); `tests/engine-proof/TriggeredAttackLoopProof.cs`, group
  `triggered-attack-loop` (L1-L4 the loops, F1-F4 the chains). With the retail skip, F1's doomed `16/0` declaration is
  gone; F2 (two Armorsmiths against the Grizzly) rescues the Basher every loop, so it is the unbounded retail loop and the
  cap ends it in a draw; F4's boundary moves up by one (29 and 30 Health resolve, 31 and 40 draw).
- Result: `bp.sh enc22-seeds-a`: exit 0 (LAND: 134), 16 games, 10 boss wins, 0 faults. Game 9 (ulda_65_thrud against
  warrior_plated) is `-> player`, and games 10-16 are new.

**Bug 3 (5.3): Blackseed's Evolve and Graves's Light's Will under Coldarra Drake (`01d3c02`, `329d67b`, `a9e83f4`).**
- Retail lets the boss use these powers freely, and an evolve always rerolls:
  - https://hearthstone.wiki.gg/wiki/Transform, Patch 16.0.0.37060: cost-affected transforms "will now always re-roll the
    minion, even if no minion exists in the target-cost minion pool. The minion will be re-rolled at the nearest possible
    cost."
  - The same page, Patch 32.0.0.217964: "Minions that cost 10 or less mana can no longer be evolved into minions that
    cost 11 or more mana. Instead, evolve effects for those minions are capped at 10 mana." and "Minions that cost 11 or
    more mana can now only transform into minions that cost the same amount as them through evolve, devolve, and revolve
    effects". Patch 32.2.0.219846: an 11+ minion that is devolved "will continue devolving until a result is found".
  - https://hearthstone.wiki.gg/wiki/Coldarra_Drake: "You can use your Hero Power any number of times."
  - https://hearthstone.wiki.gg/wiki/Light%27s_Will: "Restore 2 Health to all minions.", Cost 0; the page lists no play
    requirement.
- The bug: Evolve found no scripted minion of Cost + N and did nothing, so under Coldarra Drake the free power was a legal
  no-op and the boss pilot pressed it until the 1500-action guard (`FAULT stuck after 1500 actions`).
- The engine now copies retail:
  - `01d3c02`: `Actions.CostTransformRules` holds the rule for every cost-relative random transform (Evolve, Devolve,
    Master of Evolution, Evolvomancy, Greater Evolution, A New Face, Puzzle Box, the Heist Evolution power, Recombobulator,
    Ascendance, Blessing of the Wind, Plucky Podling, Desperate Bribe): the intended Cost, capped at 10 for a minion of
    10 or less; an 11+ minion keeps its Cost on an evolve or revolve and keeps devolving on a devolve; with no candidate
    at that Cost, the nearest Cost that has one. It also reverts `d0e2ffe`'s `CanEvolve` gate and A New Face's predicate:
    as in retail, every minion is a target.
  - `329d67b` reverts `94f46db`'s gate on Light's Will (LOOTA_BOSS_10p): it is offered whenever retail offers it, with
    nothing to heal too.
  - So the boss powers are usable as in retail, and under Coldarra Drake a use on a 12-Cost Mountain Giant is a reroll
    into another 12-Cost minion, any number of times.
- Retail documents no rule for how often a player should press a repeatable power, so the loop stop moved out of the game
  and into the boss pilot. `a9e83f4`: `GoldenPilot.RestsHeroPower` (`plugin/Npc/GoldenPilot.cs`) rests the power in the
  pilot's own fair view only, from the second use of a turn, when the public `HEROPOWER_ACTIVATIONS_THIS_TURN` reaches
  `HeroPowerUsesPerTurn` = 10 or when no offered use changes the public state (`GoldenPublicKey`). The real game still
  offers the power. Details in 5.3.
- Tests: engine-proof groups `cost-transform-retail` (R1-R7 the rule; E1-E5, E2b and D1-D6 the sites) and
  `hero-power-repeat` (E1-E3 the powers are offered as in retail; G1-G4 the pilot ends its turn); `c-enc-07` A13b-d,
  A14b and A16c-A16h (RESULT 170 passed).
- Result: `bp.sh seeds07 19000`: exit 0, 32 boss wins, 0 faults; game 6 is `-> boss turns 18 decisions 57 ... power 26`.

**The captured-Deathrattle crash (5.3's latent enc08 fault, `33141d4`).**
- The bug: `GetCapturedCardTask` read `c.Power.DeathrattleTask` on a captured vanilla minion whose Deathrattle was
  granted (loot_38_vex against GILA_600h: Unearthed Raptor, LOE_019, on such a minion), and threw a
  NullReferenceException at turn 0.
- `33141d4` is a crash guard: a captured card with no Power copies no Deathrattle, the way a card with no Deathrattle Task
  already did. Test: `tests/engine-proof/CapturedDeathrattleProof.cs`, group `captured-deathrattle-no-power` (17 cases).
  enc08 and enc08-seeds do not reach that board and do not move.
- It does not copy retail yet. https://hearthstone.wiki.gg/wiki/Unearthed_Raptor, Notes: "Ancestral Spirit will summon an
  Unearthed Raptor copy, not the minion Ancestral Spirit was originally attached to." So retail's Raptor copies a granted
  Deathrattle too; the engine copies only the printed one. That is an older gap, left open (still to do, below).

**Undocumented in retail, so the engine keeps its own behaviour.**
- Zentimo's copy order. The Zentimo page and its notes do not say whether the original target or its neighbours resolve
  first. The engine resolves a decision spell's copies before the original, inside the TARGET event, and a plain spell's
  copies after it.
- Zentimo's choices for the copies. No source covers Zentimo with a spell that makes a choice after targeting (Tribute
  Dance's second minion, Runed Orb's Discover, Flame Shock's second enemy). The copies use the engine's rule for casts it
  makes itself (`ResolutionScheduler.RunAutomaticEffect`): an ordered selector takes its first offer, any other choice is
  random.
- The 32-deep triggered-attack draw. Retail has no documented stop besides the turn-limit draw (above).
- Smaller choices in the evolve rule, listed in `retail-evolve.md`: the lower Cost on a tie for "nearest"; a minion of 10
  or less never falls back above 10; with no candidate at any Cost the minion stays; an 11+ evolve whose own Cost is empty
  rerolls at the nearest Cost.
- The boss pilot's cap of 10 uses a turn (a pilot choice, not a game rule).
- Boom-Zooka (BOT_429) and Barricade Basher's random target may still pick a mortally wounded minion; their pages do not
  say whether retail then skips or retargets. Such an attack is now skipped.

**Verification on `d3cf3fa`** (engine md5 `4524327cf46ecf7024cd8f107ac10aee`, 0 warnings, 0 errors).
- `verify/bin/engine.sh`: exit 0. `builds.sh only p8f01/c-bosspilot-encounter p9/c-bosspilot-pairs9`: exit 0, 0 errors.
- Each bp mode ran twice; the two runs were identical, with 0 stderr bytes, and no FAULT, fallback or failed check:

  | mode | exit | games | boss wins | faults | against its record |
  |---|---|---|---|---|---|
  | pairs9 7 (all 72 cases, k=1 and k=2, then `same`) | 0 / 0 | 72 | 50 | 0 | no record |
  | enc22-seeds-a | 0 | 16 | 10 | 0 | 34 lines (C, 5.2), as on `af08366` |
  | seeds07 19000 | 0 | 36 | 32 | 0 | 60 lines (C, 5.3), as on `af08366`; game 6 `-> boss turns 18 decisions 57 ... power 26` |
  | enc08 | 0 | 34 | 25 | 0 | 0 lines |
  | enc08-seeds | 0 | 34 | 26 | 0 | 0 lines |

- Against the earlier fix3 runs, enc22-seeds-a, seeds07-19000 (`a9e83f4`), enc08 and enc08-seeds are unchanged (timing
  stripped). pairs9-7 moves 2 of its 72 lines against `af08366`'s run, both still won by the same side: case 471
  (ulda_52_bazhial, `-> player`) turns 17 -> 15, decisions 25 -> 22; case 536 (gila_56_face_collector, A New Face,
  `-> boss`) turns 19 -> 15, decisions 33 -> 23. Both cases, run alone on an export of `9b703b8` (`01d3c02`'s evolve rule,
  before `329d67b` and `a9e83f4`), already give the new lines, and `32d74c9`'s run still had the old ones, so the moves
  are `01d3c02`'s retail evolve rule.
- `python3 tests/run.py` passed all 18 suites of 7.4, 0 skipped (`SOLOSTONE_HSDATA` set as in 7.4; engine-proof 802 s).
  The engine-proof log has the PASS lines of `zentimo-pending-copies`, `triggered-attack-loop`,
  `triggered-attack-mortal`, `captured-deathrattle-no-power`, `cost-transform-retail`, `hero-power-repeat` and the fork
  snapshot schema; facts-generator ran 21 tests, all OK.
- Earlier runs, not repeated here (twice each, identical): on `af08366`, enc07a, enc07b, shrine07, enc22-seeds-b,
  enc13-seeds and sweep25-c equal their records (sweep25-c's FAULT is BASE's, 7.3). On `a9e83f4` (the same engine md5 as
  now), enc07a and enc07b are 0 lines against their records; shrine07's `loot_29_blackseed ... TRLA_209h_Druid` row moves
  with `01d3c02` (turns 29 -> 27, decisions 62 -> 55, power 13 -> 12, still `-> player`); c-enc-07 gives RESULT 170
  passed.

**Still to do.**
- Landed in #13. 2026-12-16 on the default branch: `tests/run.py` all pass (client suites skipped); `final.sh builds
  runs1 runs2 same`, 0 failed; pairs9 7, enc22-seeds-a, seeds07 19000, shrine07, enc07a, enc07b, enc08 and enc08-seeds
  0 faults, twice identical. Their `baseline/bp` records, pairs9-7's new record, and the 15 `baseline/runs` logs whose
  counts moved (randplay included) are re-recorded at the owner's choice. The items below are what is still open.
- The full verification (`final.sh`, every stage and every bp mode) has not been rerun on the fixed tree.
- Baselines not re-recorded: pairs9-7 (it has no record), enc22-seeds-a, seeds07-19000 and shrine07 (their wave-6
  records), and c-enc-07 (the record's RESULT 161) and randplay (`regkeys(nonTB)=2677 hash=C5576D0361B55392`,
  `games=200 digest=4FF39C8913AE14B9`; games 97 and 196 move with `01d3c02`) in `verify/baseline/runs`.
  `HANDOFF.md`'s "regkeys 2678" and randplay digest are the landing's figures.
- Not rerun since `01d3c02`: the modes it should move (the enc11 modes, the 18 cross-w2-DALA modes, sweep25-c, c-gen-9's
  Blackseed games), and sweep25-a after `329d67b`.
- Known retail gaps, not fixed here: Unearthed Raptor and Mok'Nathal Lion do not copy granted Deathrattles (above);
  `AttackTask` still runs a death step after a triggered combat, where the Advanced rulebook says "A combat started by a
  card that triggers an attack, such as Swamp King Dred's effect, also has Combat Preparation Phase, but no Death Creation
  Step or check for win/loss/draw run after it"; Coldarra Drake refreshes the power after each use, where
  https://hearthstone.wiki.gg/wiki/Coldarra_Drake says "This card's ongoing effect refreshes its controller's Hero Power at
  Aura Update (Health/Attack) timing."

### 5.4 cross05 cross-w2-DALA_863: an over-strict check (fixed)

`CHECK loot_17_jinzo: rule DALA_863: each deck does not hold ten Hallucinations`, first at `67ab693` (C). The run deck
drafted its own Hallucination (UNG_856 is in catalog entry tot.reno-jackson.discover, whose avgCost the re-tune moved
4.3529 -> 4.2353), so the player held 11; the rule added its ten correctly. The probe in `p8f05/c-bosspilot-rules05` now
counts ten beside each deck's own copies (section 6); the mode was rerun on the final tree (section 7).

### 5.5 rules06-ULDA_709: Angelic Presence is stale while a Discover is pending (already in BASE; owner decision needed)

`CHECK dala_21_whirt: rule ULDA_709: GIL_545 has 6 Attack and 2 Health`. It first fails at `5a4f50d` (in another game:
gila_25_ivan, EX1_614 5/1); C moves it to LAND's game. Both are the probe's check right after Marked Shot (DAL_371) while
its Discover is still pending: the AttackEqualsHealth aura has not updated yet. A c-rules-06 probe on a 6/6 Ghostly Charger
under ULDA_709 gives the same on the BASE and the LAND engine: 6/2 while the Discover is pending, 2/2 after the pick. So
the engine behaviour is unchanged by the merge; the merged games now reach it. Angelic Presence says "always", and the
boss AI and the client can see the stale stats during the choice. Owner decision: move the check to after the choice
(the probe's view), or update auras before a choice is offered (the engine's view). rules06-ULDA_709 keeps its wave-6
baseline until then.

### 5.6 c-deckops D12: the no-op proof's golden was recorded on the old engine (re-recorded)

`D12 no slots, flags or bonuses: PowerHistory identical to the pre-change engine for 20 seeds (8 of 20)`, from
`5a4f50d` (M). The golden digests (`verify/fixtures/p5/d12golden/d12-golden.txt`) were recorded on the phase-5
pre-change engine; the merged engine prints a different history for 12 of the 20 plain games (its own changes to what a
game prints). The D12 digests computed on `5a4f50d`, `826bc34` and the final tree are identical, so T, C, W, D and wave 2
move none of them. Re-recorded on the final tree after two identical runs (section 7). What D12 now proves: a run match
without per-card records plays exactly as the recorded games of this engine; its companion check (empty slot records give
the same history as no records) still proves the no-op path inside one engine.

### 5.7 c-dkdh-play: Omen (EDR_421) is never played (explained; left failing)

`every curated card is played by the player in a real engine game through the run setup path (EDR_421)`, from `5a4f50d`
(M). One probe (a scratch copy of the suite printing, at every player decision of Omen's three attempts, its copies in hand
and deck, the mana and whether a play of it is among the options): Omen costs 10 (a 6/12; the same row in BASE and LAND),
the three games end on turns 15, 15 and 14 with the player at 8, 8 and 7 Mana Crystals, and a play of Omen is never among
the legal options (4 copies in hand at the end). So it is not an AI choice and not a fault: the merged engine's games end
before the player can pay 10. In BASE the second attempt ran to turn 17 and played it once. AI and data are unchanged; the
check stays failing and c-dkdh-play keeps its wave-6 baseline. A fix belongs in the suite (more attempts, or a later floor
for a 10-Cost card), for the owner to choose.

### 5.8 The hall: three upstream rules (owner confirmation needed before the hall is re-recorded)

16 of the 39 hall harnesses go from 0 bad tests to 37 bad tests (84 failed checks), all from M:
- 18 tests (28 checks): the 37.0 card rows (for example Assassin's Blade 3/4 -> 2/5, Worgen Greaser Health 3 -> 5): the
  approved data change; the audit expectations need the new numbers.
- 17 tests (53 checks), location cooldown #193: `LocationRules.Complete()` sets LOCATION_ACTION_COOLDOWN=1 on every
  non-final use, so a location used on turn N is usable again on turn N+4, not N+2 (CATA_492, CATA_584, JAIL_877, FIR_907,
  TIME_211t1, TIME_211t1t, TIME_211t2, TIME_211t2t, JAIL_987). Upstream pins it (`LocationCooldownProof`,
  `LocationReviewProof.CooldownSkipsOwnersNextTurn`). The owner decision covers Underbelly Network only; the other six
  locations need a confirmation.
- 1 test (1 check), Hideous Husk (EDR_810): a leech now steals at most the victim's current Health
  (`HealthLossRules.StealAmount`), so a second steal from a 1-Health victim gives 1, not 2 ("hero +4 expected 34, got 33").
- 1 test (2 checks), MEND_046t Treant seed 4: `BashanaRunetotem.ConfigureTreant` now gives the Treant
  REQ_TARGET_IF_AVAILABLE when its taught spell takes a target; the audit plays it with no target while one exists, so the
  play is refused. The audit test is the likely thing to update.

`verify/baseline/hall.txt` is unchanged (section 7.3).

## 6. Checks updated to the 37.0 data

Each of these failed only because the merged card data or the merged pools changed what the check pinned. Each suite now
pins the new value, or uses a setup that exercises the same thing; one commit per suite, made before the re-record. No
check was weakened to pass.

| Suite | Check | Was | Now | Commit |
|---|---|---|---|---|
| c-collectibles-B | B63 Armagedillo | pinned 4/7; 37.0 gives ULD_258 8 Health | pins 4/8; the end-of-turn +2/+2 checks are unchanged. 107/1 -> 108/0 | `0ad9ee7` |
| c-enc-09 | B1, B5 Tad's curve | 1-10 in order; 37.0 Swamp King Dred (UNG_919) costs 6 | B1 pins 1-6, 6, 8-10; B5 checks Catch and Release's own rule each turn (the minion of matching Cost if the deck has one, otherwise a random one), all ten pulled. 164/2 -> 166/0 | `891a0a8` |
| c-gen-9 | W0c draw-effect minions | "neither Casts When Drawn nor Summoned When Drawn"; 37.0 moved Sea Reaver (AT_130) from TOPDECK (377) to CASTSWHENDRAWN (1077) | pins the new tag (Reaver has it, Flame Leviathan does not), keeps the Summoned When Drawn split; W1b/W9 still show the Reaver staying in hand (the engine keys on the TopdeckTask). 110/1 -> 111/0 | `1dc0fc9` |
| c-treasures-F8 | T1 Scroll of Wonder | read `TOPDECK == 1`; 37.0 moved LOOT_106t to CASTSWHENDRAWN | reads CASTSWHENDRAWN next to the TopdeckTask. 255/1 -> 256/0 | `ae2f9cd` |
| c-admission | "a non-run game filters nothing" | looked for the Wild-only BOT_257 in a plain Wild game's Mage spells; upstream's PoolFormat (Standard by default) has none | looks for what a run filter takes out of that pool (a Secret) and checks ExcludeGeneratedSecrets is off; the flag and BlocksGenerated clauses stay. 4116/1 -> 4117/0 | `2e6afb1` |
| c-enc-11 | J4 A New Face on a board shrine | J2's random 6-Cost pick is now BOT_107 Missile Launcher, which kills the shrine during J3's rounds | J4 fights its own Face Collector match and aims at its shrine. 108/1 -> 109/0 | `7366259` |
| c-secretsearch | Widen x2 "no-prior worlds identical to the old builder" (W) | the reference builder took every implemented Secret of `Cards.All`, wave Secret reprints included (53 vs 66) | leaves `AddedCards` out, as `FairBotState` does on purpose since `0cd431a`. 690/2 -> 692/0 | `e453d26` |
| c-bosspilot-rules05 | DALA_863 start probe (cross-w2-DALA_863) | wanted exactly ten Hallucinations per deck; a drafted UNG_856 made eleven | wants ten beside each deck's own copies (from the match plan's decks); cross-w2-DALA_863 rerun: failed checks 1 -> 0 | `01da8a4` |

## 7. Re-recorded baselines

Approved by the owner once every moved line was explained here (section 2); recorded from the **final tree**
(`wip/land040`: LAND, wave 2 and the section 6 updates), on Linux, 2026-11-30.

### 7.1 What was rerun on the final tree

| Run | Result |
|---|---|
| `engine.sh`, `builds.sh tool`, `builds.sh all`, `builds.sh randplay` | engine 0 warnings, 0 errors (md5 `62df7d2c6b6f838ddb8c306a9da49ef2`); the catalog tool, 93 suite projects and randplay exit 0, 0 errors |
| `runs.sh 1 all`, `runs.sh 2 all` (77 entries) | run 1 = run 2 except c-secretsearch's timing lines and c-longrun-9's `TIME` line |
| D12's digests (a scratch build of `D12.cs` against each engine) | final tree twice identical; equal to `5a4f50d`'s and `826bc34`'s |
| `bp.sh cross DALA_863 w2 <14 bosses>` (cross05's call), `bp.sh rules05 DALA_863`, `bp.sh enc09`, `bp.sh run`, `bp.sh act` | each twice identical, stderr as before; equal to LAND byte for byte, except cross-w2-DALA_863's fixed check (one game line's `checks FAIL 1` -> `checks ok`, the summary's failed checks 1 -> 0) |

### 7.2 What wave 2 and the section 6 updates changed against LAND

Every final-tree run-1 log equals LAND's except: the seven updated suites (only their fixed check lines and RESULT
lines), c-deckops (D12 passes: 181/1 -> 182/0), c-sched-9 (BD32's wording now names both waves), randplay (`cards=`
11378 -> 11976, the fingerprint, `regkeys(nonTB)` 2582 -> 2678 and its hash; the games and the digest are unchanged),
and the timing lines of c-secretsearch and c-longrun-9. selfplay's and randplay's game files are byte-identical to LAND's.
So wave 2 moves no game, digest, Dungeon Run walk or check beyond the randplay card and key counts, as it claims; the
five bosspilot reruns above (a released walk, a catalog act walk, an encounter mode, a rules mode and a cross mode) show
the same for the bosspilot harnesses, and the remaining bosspilot results were recorded from LAND's run.

### 7.3 Recorded, and left out

| Baseline | Recorded | Left out (keeps its old record, or none) |
|---|---|---|
| `verify/baseline/runs` | 75 of 77 entries, from the final tree's run 2 (`6cffa2d`): 51 files move, 6 new (the step-9 suites) | c-enc-25 (5.1, on purpose), c-dkdh-play (5.7) |
| `verify/baseline/bp` | 233 results (`708d1fa`): 193 records move, 40 new (the c25 and p9 modes); from LAND's second runs, and the five final-tree reruns of 7.1 | rules06-ULDA_709 (5.5), enc22-seeds-a (5.2), seeds07-19000 (5.3), pairs9-7 (5.1b, no record) |
| `verify/baseline/hall.txt` | nothing | the whole hall (5.8): it waits for the owner to confirm the three upstream rules, then the 18 data-only audit tests take the 37.0 numbers and the hall is re-recorded |
| `verify/fixtures/p5/d12golden/d12-golden.txt` | 12 of 20 digests (`05bde56`) | |
| c-enc-25's replay fixtures | nothing | on purpose (5.1) |

The rule used: a result is recorded unless this landing introduced a failure or fault into it, or the controller ruled
it out. Failures that BASE already had, unchanged, are recorded as they are: c-enc-18 R2, c-rules-9 T2 and K1, and
sweep25-c's "Local draft must fit its 30-card limit" FAULT. Of the lines the records move, those between the wave-6
records and BASE predate this landing (the close-out, step 9 and Build Deck changes, which `verify/README.md` listed as
"not a baseline yet"): 473 suite-log lines and 4694 bosspilot lines. Those between BASE and the final tree are this
landing's: 654 suite-log lines and 8602 bosspilot result lines, every one in section 4 (plus section 6's check updates and
wave 2's randplay lines).

After the record, `same.sh` on the final tree prints "1 vs 2 identical; vs baseline: 0 differing lines" for 72 entries;
the other five are as expected: c-secretsearch (only its 16 timing lines differ), c-longrun-9 ("identical (TIME
excepted)", 0 lines), selfplay ("games identical to the baseline; summary equal"), c-dkdh-play (62 lines against its
wave-6 record) and c-enc-25 (no baseline).

### 7.4 The tests/run.py suites on the final tree

`python3 tests/run.py --suite engine-proof cards facts-generator facts-drift goldens ai-golden ai ai-audit ai-golden-audit
npc-world shop recipes recipe-picker projection native-match-logic native-bindings-logic standard-native launcher`
(`SOLOSTONE_HSDATA` set to the wave-1 hsdata inputs, so facts-generator also ran its `--check` of every committed file,
no test skipped): **18 of 18 suites passed, 0 skipped** (engine-proof 649 s, ai-golden 262 s, launcher 181 s; the rest
under 75 s each).

`tests.yml` (CI) is left alone: it runs `tests/run.py --ci` on GitHub, which installs Mono itself (here `fx-harmony`
would skip for want of `mono`, which is this container's lack, not CI's). The full `--ci` set was not run in this task;
nothing in it is known to fail on GitHub for an environment reason.

## 8. Cards wave 1 (666 cards)

Merged at `b941d7a` from `wip/cards-w1` with the card-facts generator (`tools/gen_card_facts.py`, which rebuilds the card
file and its 13 locale files byte for byte, and records card waves and reprints). Wave 1 adds 665 overlay rows of
collectible 37.0 cards the file did not have (634 reprints of cards the engine already plays: hidden Core copies,
Classic-format `VAN_` copies, Caverns of Time and other set reprints; 31 cards with keyword text only) and makes one
existing overlay row playable (CORE_CS2_231): 666 cards. No existing row changed. Every wave card is in
`AddedCards`; the engine keeps every frozen pool, Dungeon Run list, deck-add path, sideboard and premium collection, and
snapshot key as it was (`0cd431a`, `0c6bdb8`, `e31c9fe`, `f2c596e`; `CardsWave1Proof`).

216 candidates were excluded, each with its reason in the wave's list (`facts/generator` overrides, `waves` entry 1):

| Reason | Cards |
|---|---|
| the original plays from an older text than the reprint (for example AT_021 "+1/+1" vs the reprint's "+2/+1", KAR_076 5 damage vs 6) | 74 |
| a Classic-format copy without the spell school its original has | 65 |
| a rule keyed on the card id (Choose One options, frozen entourage lists, `Playable.cs`, `ShrineRules.cs`) | 25 |
| in the frozen legacy lists (`LegacyGenerationV1`): implementing it would change Dungeon Run draws | 22 |
| a Classic-format copy without the race its original has | 21 |
| keyword encoding or text/tag mismatches (OVERLOAD, SPELLPOWER, DORMANT) and three stat or tag differences | 9 |

## 9. Cards wave 2 (461 cards)

Fast-forwarded from `wip/cards-w2` (`a2aaa7d`) after this comparison: nine batches, B1-B9, each implemented, verified and
reviewed: Classic-format copies (B1, B2), Ashes of Outland, Demon Hunter Initiate and Legacy (B3), Scholomance Academy and
Darkmoon Faire (B4), Forged in the Barrens and United in Stormwind (B5), Alterac Valley, Sunken City and Galakrond's
Awakening (B6), March of the Lich King and Path of Arthas (B7), Castle Nathria, Festival of Legends and TITANS (B8), the
Badlands, Whizbang's Workshop, Perils in Paradise, the Great Dark Beyond and Caverns of Time (B9). Their tokens, Choose One
options and enchantments are `AddedCards.Wave2Support`. Also in the branch: the wave-1 Magnetic fix (a Magnetic reprint
magnetizes with its original's enchantment row, `1950a9e`; the CORE_BOT_* reprints used to crash) and `CardsWave2KeysPin`
(`a2aaa7d`), which pins every wave-2 snapshot continuation key with its owner.

Left for later:
- **8 medium cards** (AV_400, AV_661, BT_258, DEEP_026, ETC_717, JAM_020, YOG_082, YOP_021): need new mechanics; a later wave.
- **B10, 33 gated cards**: stubs already in the frozen lists; filling them would change Dungeon Run generation (decision a),
  so they wait for the medium wave behind a wave gate on the `Implemented` filters.
- **CORE_LOOT_204**: dropped; its row is named "[CORE 2024] Cheat Death", and a reprint link would join two names. The owner
  may decide a name patch.

What wave 2 changes in the verify outputs (rerun on the final tree, section 7): the engine md5 and randplay's `cards=`,
fingerprint and `regkeys` lines; no game, digest or Dungeon Run walk (section 7.2 shows the reruns).

## 9b. Cards wave 3 (257 cards)

Branch `wip/cards-w3` (base `61921a8`), four chunks: the remaining trivial and easy cards, wave 2's medium cards and its
B10 gated stubs (owner approval 2026-11-30; `waves` entry 3, the fifth exception of `facts/README.md`). 201 new overlay rows
and 56 rows the file already had (`AddedCards.Wave3PriorRows`), 121 of the cards reprint rows through `reprintOf`, plus 21
support rows (`Wave3Support`: Choose One options, tokens, enchantments, Dormant conditions). Chunk 1 (`f4b659f`, `eb5556b`):
67 cards, among them the 52 stubs in the frozen legacy lists. Chunk 2 (`bf65b1c`): 93 Core, Classic-format, Caverns of Time
and Wild copies whose originals play an older text (own scripts), or that play as their originals. Chunk 3 (`507bceb`): the
83 Classic-format copies wave 1 left out for their spell school or race; each keeps its own row's tags (a reprint takes the
original's behaviour, never its tags). Chunk 4 (`1d686a1`): the 8 medium cards and chunk 2's 6 left-outs.

Mechanics added: the wave gate (`WaveGate.Implemented`: every `Implemented` filter of random generation and the Dungeon Run
reads the 55 wave cards a frozen list holds as the stubs they were, so no draw moves; the catalog, encounters and
restoration-ledger tools read it too since the end-of-wave pass); objectives with an aura; Discover a minion from your deck;
Nature Spell Damage (`SpellDamageRules.SchoolBonus`); a cost reduction that stops at (1) (`CostRules.FloorsAtOne`); "your
spells have Lifesteal"; Malorne's Dormant revive (a condition counting friendly Beast deaths); Overheal (a `HEAL_INTENT`
trigger); Harmonic spells.

Left out: nothing (257 of 257). End of wave: NPC-AI tables regenerated (15 death rows and 7 trigger rows added, all wave-3
ids; no row moved); the catalog report's card-file hash line; the ledger's two Evolvomancy texts (`61921a8`'s text change).
Fixed in the end-of-wave run: the floored cost reduction had widened the cost manager's aura tuple to four fields, which the
snapshot schema refuses (every snapshot save threw; the floor is now the negated source id); Blowtorch Saboteur (DRG_403)
plays retail's text, so it joins `retailText` (its translations are hsdata's); three exact-id sites of chunk 4 are on the
reprint-identity allow list. c-sched-9 P8 attributes Thrud's Heroic fill (UNG_856 in, DAL_716 out, moved at `60c24d5`) to
the 37.0 card data: UNG_856 is named "Spore Hallucination" now, the name the wiki's Heroic list uses, so the row resolves.

Open notes:
- **Harmonic swap timing**: the card swaps form at the start of its owner's turns (wave 2's precedent); the wiki does not say
  exactly when retail swaps.
- **Malorne with doubled Deathrattles**: under Snowfall Graveyard or Baron Rivendare its Deathrattle runs twice and summons
  two Dormant copies; retail's behaviour is unknown.
- **VAN_CS2_231 is not counted by Divination**: Divination's Wisp list holds CS2_231 only ("lookalikes do not qualify").
- The client-tier `CardFactsProof` count needs the private `ClientOverlay.xml` regenerated (owner step, as for waves 1-2).

## 9c. Cards wave 4 (1,875 cards)

Branch `wip/cards-w4` (base `b7588ac`), seventeen batches (M1 to M17) of the medium tier: cards whose mechanics the engine has,
under new effect wording (owner approval 2026-11-30; `waves` entry 4, the sixth exception of `facts/README.md`). Of 2,298
medium cards, 1,874 are playable, plus Arcane Bolt (`RLK_843`, added by M7 for the cards that generate it): 1,783 new overlay
rows (194 of them reprint rows through `reprintOf`: hidden Core copies, Caverns of Time and other copies that play as their
originals) and 92 rows the file already had (`AddedCards.Wave4PriorRows`, 90 of them in the frozen legacy lists and behind the
wave gate), plus 1,066 support rows (`Wave4Support`: Twinspell copies, tokens, enchantments, Choose One options, Harmonic and
Dissonant forms, Drink stages, Crewmates, Dormant conditions). By batch: M1 115 (Galakrond's Awakening, Descent of Dragons,
Saviors of Uldum and older), M2 185 (Ashes of Outland, Demon Hunter Initiate, Scholomance Academy), M3 141 (Darkmoon Faire,
Legacy), M4 118 (Forged in the Barrens), M5 123 (United in Stormwind), M6 106 (Alterac Valley, Onyxia's Lair), M7 121 (March of
the Lich King, Path of Arthas), M8 101 (Castle Nathria), M9 111 (Sunken City), M10 and M11 196 (hidden Core copies), M12 108
(Festival of Legends), M13 78 (Badlands), M14 78 (TITANS), M15 96 (Whizbang's Workshop), M16 93 (Perils in Paradise), M17 104
(The Great Dark Beyond, Caverns of Time). Scripts are in `CardSets/Standard/Wave4*CardsGen.cs`; the proof is `CardsWave4Proof`.

Mechanics added (small, keyed on the cards): Rank spells (`RankRules`: a Rank 1 spell in the hand becomes Rank 2 at 5 Mana
Crystals and Rank 3 at 10); Tradeable "after you Trade this" and Jaxon's draw replacement (`TradeRules`); "after your hero gains
Attack" (`HeroAttackRules`); Alterac Valley objectives and Honorable Kill read in the hero power's script; Manathirst; Arcane
spells cast twice (Vexallus); "while holding this" counts from the history facts (Heralds, Nagas, three-spell cards); Sunken
cards at the bottom of the deck; Fire Spell Damage (`SpellDamageRules.SchoolBonus`); Relics, Wildseeds, Accusations and Witness
(Secrets that do nothing); "while equipped" weapon counters; Elemental streaks; bottles; Freeze and Cleave on Magnetic
enchantments; Earthen; Bombs; Drinks; reopening Locations; "another class"; "next Draenei you play"; Crewmates (the hand
position a card was played from, Controller tag 35172); the played cost kept on the entity (tag 35173); Zerg and Protoss tags;
pools read from `Cards.All` behind the wave gate where the match's random pool holds no such card (Colossal bodies, Magnetic
Mechs, Locations, Protoss, "from the past" = not Standard-legal).

Left out: 424 medium cards, by reason (each batch report, `w4/m1-report.md` .. `w4/m17-report.md` in the wave's scratchpad, lists
them with a one-line reason; they go to the hard tier):
- A mechanic the engine lacks and that is not small: the Galakrond family and Invoke, Quests that reward a Hero Power, Titans'
  three abilities, Plagues, Concoctions, the Abyssal Curse, Kazakus' Golem builder, Remixed and flipping cards, Choose Thrice,
  Spellstones and Tradeable upgrades, hero cards with swapping hero powers, Dormant on a fixed card id, merges (Archon, C'Thun).
- Hand position, adjacency and hand-held state: Orbital cards, Xor'toth, Red Giant, Bartend-O-Bot, hand-card damage or targeting,
  cards in the hand that transform each turn, a hand of 12.
- Game-long or per-turn counters the history does not keep: cards that did not start in the deck, the starting deck or hand,
  hero Health changes, cards drawn or Discovered this game, Secrets triggered, Magnetize and Discover events.
- Opponent interaction without a UI or a rule: guessing and clue cards, looking at or stealing from the opponent's hand, "copied
  from your opponent", play locks, two or three targets picked in a row.
- Damage rules: double damage, damage caps and floors, excess damage to the hero, "can't go below 1 Health".
- Rows or numbers missing from 37.0's data or unspecified by the text: tokens without a row (Monkey, Frail Ghoul, Unholy
  Plague's Undead, Immovable Object, Westfall Adventurers), the Champion and iconic-card lists, base numbers and tie rules.
- Copies of those (M10 and M11's hidden Core copies left out for their originals' reasons).

Open reading notes (retail details the batches could not confirm, followed literally or by the wiki):
- **Discover pools**: "Discover a spell" uses the hero's class pool (M17); Teacher and the other Sunken City Discovers use class
  and Neutral (M9); Pack Kodo the hero's class (M4); SW_065 and SW_049 any class (M5); "from the past" = not Standard-legal, only
  reachable through `Cards.All` in games whose pool allows it.
- **Repeats with random targets**: Brilliant Macaw, Bolner, Grey Sage Parrot and Jace repeat with a random legal target
  (Shudderwock's way); Snowball Fight's repeat picks a random other minion on either side.
- **Relics**: base values (Extinction 2 twice, Phantasms two 2/2, Dimensions 1) improve by 1 per Relic played before; Kidnap
  returns a fresh copy; TSC_641 offers all four Ancient Relics.
- **Numbers read from the rows**: Balinda swaps Cost with Attack then Health; Naz'jar's three forms; the Bottomfeeder's +2/+2 is
  not cumulative; Asteroids deal 2; Ramming Speed hits a random neighbour; Goboglide Tech is not a Mech in this data.
- **Event gaps**: Jitterbug's Divine Shield loss is not raised by combat damage (an engine-wide gap, ICC_858 the same); Barrel of
  Sludge and Furnace Fuel trigger on "destroyed" only for this wave's own destruction effects.
- **Cosmetic**: Maestra of the Masquerade's disguise is not modelled (a vanilla 3/2).
- The client-tier `CardFactsProof` count needs the private `ClientOverlay.xml` regenerated (owner step, as for waves 1-3).

End of wave: 15 raw card comparisons of the batches use the identity helper (8) or are on the reprint-identity allow list with
a reason (7); NPC-AI tables regenerated (256 death rows and 132 trigger rows added, all wave-4 cards and their support rows; no
row moved); the catalog report's card-file hash line. `catalog-v1.json`, `encounters-v1.json` and the restoration ledger come out
byte-identical, and the facts and locale files regenerate unchanged. The full run (first pass 14 of 18; c-gen-9 and c-admission
failing among the verify suites) found these, fixed in the end-of-wave commits:
- Sayge's counter was a Controller tag every Secret trigger raised, which moved the final state of every game with a Secret
  (goldens: 9 games); Sayge counts the revealed Secrets in its owner's graveyard now.
- Trampling Rhino had changed the shared excess-damage rule, so Briarspawn Drake (EDR_453) stopped spilling through a Divine
  Shield (engine-proof); the kill condition is keyed on the Rhino (`ExcessCombat` 2).
- The Sparkbots redefined `TTN_719e`..`e7`, the engine's Bonus Effect enchantments (the module overwrote the wave's power, so
  the Sparkbot's +1/+1 was lost); they keep their rows and leave `Wave4Support` (1,066 support rows, not 1,074; CardFactsProof's
  text-hash count), and a Sparkbot's +1/+1 goes on the host as a script-stats row.
- Sethekk Veilweaver's condition threw on every untargeted spell (the trigger table's probe Error); Habeas Corpses' destroy
  was invisible to doomed-minion detection; YOD_038 read private play facts in a fair view; NX2_008 and TOY_822 held their
  Discover follow-up as a runtime closure (no snapshot while pending; now decision recipes); Metamorphosis threw for a Demonic
  Blast it did not place.
- Pins explained by the wave: MagneticTask cards 18 -> 23, targeted decision spells + 2, doomed enchantments 10 -> 11, c-gen-9
  W0's 'When you draw this' minions + Roach and Time-Lost Protodrake, ruRU placeholder mismatches + 4, c-admission's Generated
  pool leaves out support rows as the builder does, Bayfin Bodybuilder skips the summon sweep's death modes on its own turn,
  SnapshotProof's continuation fixture for an enchantment source.
- The launcher's first failure was the machine's free disk (0.5 GB), not the code.

Open: the other wave-4 Discover follow-ups (`DiscoverToHand` with a callback, about 45 sites) are runtime closures too: a
snapshot taken while one is pending is refused, and a closure that captured an entity would act on the original game from a
clone. Nothing reaches them in play today (the wave's cards are in no player pool, deck list or generation pool); convert them
to decision recipes, as NX2_008 and TOY_822, before the cards enter pools.

## 9d. Cards wave 5 (440 cards)

Branch `wip/cards-w5` (base `cc2be1e`), seven batches (H1 to H7) of the hard tier: cards that need a mechanic the engine lacked,
each batch building one family of mechanics generically (its own `Actions/<Name>Rules.cs`, hooked at the narrowest point) and then
the cards (owner approval 2026-12-01; `waves` entry 5, the seventh exception of `facts/README.md`). The batches took the 427 cards
of their lists and 18 cards wave 4 had left for these mechanics (Kronx, the five Galakrond heroes, the 12 Titans) and made 440
playable: 405 new overlay rows (28 of them reprint rows through `reprintOf`, the hidden Core copies of the Castle Nathria cards and
of Crimson Clergy) and 35 rows the file already had (`AddedCards.Wave5PriorRows`: 31 Descent of Dragons, 3 Goblins vs Gnomes,
1 The Grand Tournament, all in the frozen legacy lists and behind the wave gate), plus 436 support rows (`Wave5Support`: Infused,
Corrupted, Forged, Mini and Gigantic forms, Starship forms and Protocols, Treasures, Questline stages, Titan abilities, tokens and
enchantments). By batch: H1 85, H2 74, H3 38, H4 63, H5 63, H6 65, H7 52. Scripts are in `CardSets/Standard/Wave5*CardsGen.cs`;
the proof is `CardsWave5Proof` (`--cards-wave5-only`, one mechanics check per batch).

Mechanics added (one line each):
- Infuse (`InfuseRules`): friendly minion deaths count on the hand card (the row's number), race-bound and endless variants; the
  card upgrades in place (buffs kept); Afterlife Attendant counts deck cards.
- Counter of a minion (`CounterRules`): the minion played is set aside after its "when played" triggers (Objection!, Okani).
- Cast When Drawn given by an effect (`CastWhenDrawnRules`): controller grants (one use, three uses) and the effect-given tag.
- Spellburst (`SpellburstRules`): a one-time AFTER_CAST trigger armed when the card is played; the excepted-school variant stays armed.
- Corrupt (`CorruptRules`): after a play, every hand card with a lower current Cost becomes its Corrupted row (buffs kept); Corrupt
  again and endless forms.
- Starships (`StarshipRules`): a dying Piece builds a Dormant-like Starship that gains each Piece's stats and effects; launch is
  the Old Gods' action (5 Mana, discounts pooled per player).
- Honorable Kill (`HonorableKillRules`): exactly lethal damage to a minion on the source owner's turn runs the holder's task in the
  damage's own event.
- Frenzy (`FrenzyRules`): the first time the minion survives damage, once.
- Forgetful (`ForgetfulRules`): 50% to attack another random enemy (Ogre-Gang Rider and Ace reuse the coin).
- Tourist (`TouristRules`): only Aranna's redirect; the deck rule is the owner's (below).
- Finale (`FinaleRules`): played with exactly all the remaining Mana (state set at payment; a cast by another card reads 0 Mana).
- Quickdraw (`QuickdrawRules`): played the turn it entered the hand (only Quickdraw cards remember the turn; no tag on other cards).
- Excavate (`ExcavateRules`): a per-player counter picks the Treasure tier (Common, Rare, Epic, the class Legendary; mod 3 for the
  four classes without one).
- Forge (`ForgeRules`, `ForgeCardTask`): a new player action (`PlayerTaskType.FORGE_CARD`, PowerOption keyword 2785): 2 Mana, the
  card becomes its Forged row in place; not a card play.
- Dredge (`DredgeRules.Dredge`): the bottom three cards as a real-entity choice (a registered `ChoiceFollowTask`), the chosen one on top.
- Miniaturize and Gigantify (`MiniaturizeRules`, `GigantifyRules`): playing the card from the hand adds its Mini / Gigantic row at
  its hand position, before Battlecries (per the wiki Gigantify is no hand action).
- Invoke (`InvokeRules`): the controller's INVOKE_COUNTER; the Galakrond card in the hand and deck upgrades at the second and fourth
  Invoke; the effect is the main Galakrond's Hero Power.
- Sidequests and Questlines (`QuestlineRules` on the modern quest zone): a completed stage puts the next stage into play; the last
  gives its reward card.
- Titans (`TitanRules` on the Old Gods' ability action): three abilities, each once and each the Titan's action of the turn; the
  Titan attacks normally once all three are used.
- Random generation (end of wave): Titans are never randomly summoned, transformed into, Discovered or generated (match pool and
  the wave pools; the Azerite Hawk names one), and Invoke cards and Galakronds are generated only for a player who started with one
  (hearthstone.wiki.gg, patch 31.0). Neither rule moves an existing result: no pool held such a card.

Left out (5): Elite Tauren Champion `JAM_037` (Rock Duel, the hidden-cost Molten Pick passed with all Mana, is not specified
well enough to script exactly); Ignis, the Eternal Flame `TTN_751` (crafting a custom weapon: no rows in the data); Shudderblock
`TOY_501` (a one-use battlecry multiplier with a damage block during the battlecry; so Botface's Mini pool lacks its Mini); Defend
the Dwarven District `SW_322` (stage 1's "your Hero Power can target minions" needs hero-power retargeting the engine lacks);
Treasure Hunter Eudora `VAC_464` (its reward is 27 uncollectible loot cards, each a script of its own).

Open reading notes (retail details the batches could not confirm, followed literally or by the wiki):
- **Infuse and Counter**: Death Beetle's row says Manathirst (11), which a 10-crystal cap never reaches (never powers up); partial
  Infuse progress made in the deck is kept on draw, not for a card bounced from the board; Okani's secret choice is an ordinary
  choice its owner sees; heal Overheal fires at the heal's intent.
- **Spellburst and Corrupt**: Ring Toss and Keywarden Ivory's discovers mark no "Discovered this turn" fact; Kel'Thuzad summons
  the destroyed minions, enemy ones included, on his owner's side; Ring Toss pool = Mage Secrets; Y'Shaarj adds one copy per
  Corrupted play.
- **Starships**: a Piece adds its Attack and base Health at death and its enchantment row's keywords (GDB_100e also gives Taunt);
  a Piece dying with a full board adds nothing; "another class" excludes Neutral Pieces; Hellion, Siege Tank and Thor transform at
  launch and when entering the hand later, not when shuffled in later.
- **Honorable Kill and Tourists**: any minion victim (friendly too), hero kills not modelled; Direwolf Commander's 2/2 Stealth Wolf
  has no row (LOOT_077t set to 2/2 with Stealth); Spring the Trap casts 2 Secrets; Vol'jin's first minion is the battlecry target,
  the second a choice; Maestra offers Hero cards from the past of another class.
- **Finale, Quickdraw, Excavate**: a Finale or Quickdraw effect with a target always offers it and uses it only when active (the
  paid Cost is unknown when targets are offered); mulligan replacements never count for Quickdraw; Misfire picks three chained
  targets with repeats; Azerite Scorpion sets Cost max(1, cost - times).
- **Forge, Dredge, Whizbang**: Scalding Geyser and Molten Rune hit any character; Tyr's Tears' base row is `TTN_855t`; Disciple of
  Sargeras' 3/2 Imp is `BAR_914t3` (no row of its own); Mini cost reductions reuse TTN_076e, TTN_865e and WW_358e (no rows);
  Weight of the World Forged draws to the opponent's hand size, then 2.
- **Invoke, Quests, Titans**: stage rewards are the effects each stage's text names (Final Showdown stage 2 reduces by 2; "Upgrade
  your Hero Power" = costs (1) less); Sanctuary checks no damage on the opponent's last turn; Norgannon x1, x2, x4; Golganneth's
  discount follows the printed text; Titan ability damage is the Titan's own (no Spell Damage); Leper Gnome `DRG_255t2` (a stub
  row until this wave) is the data's 1/1.
- A cost enchantment row that also carries a Trigger applies its cost twice (H7 uses an OP_HAND aura per point instead); a later
  wave should know it.

Owner steps:
- **Tourist deck rule**: one Tourist per deck and a card of the Tourist's other class; the engine validates no deck contents against
  a class (DeckbuildingRules is sideboards only), so the deck builder or the launcher has to enforce it.
- **Forge anvil**: the plugin maps PowerOption keyword 2785 to `ForgeCardTask` (NativeMatch, like Prepare), but the native tag
  list it publishes to the client does not carry tag 2785, so the client shows no anvil on a Forge card; add it after checking the
  client's presentation.
- **Titans in the client**: a Titan's abilities and a Starship launch are the Old Gods' ability action, so the native client shows
  them as Old God abilities (no Titan tooltips); a presentation change if wanted.
- The client-tier `CardFactsProof` count needs the private `ClientOverlay.xml` regenerated (as for waves 1 to 4).

End of wave: NPC-AI tables regenerated (23 death rows and 66 trigger rows added, Galakrond's Hero Power `DRG_238p` on the
Attack-arming list; all wave-5 cards, their support rows and `DRG_255t2`; no row moved); the catalog report's card-file hash line.
`catalog-v1.json`, `encounters-v1.json` and the restoration ledger come out byte-identical, and the facts and locale files
regenerate unchanged. The full run (first pass 15 of 18: engine-proof, goldens and launcher failing; the six verify suites and
the plugin build passed) found these, fixed in the end-of-wave commits:
- Card.IsQuest had been widened to Sidequests and Questlines for the quest zone, and every generation filter read it, so draws
  from the frozen lists (which hold the Descent of Dragons Sidequests) moved; pool filters read `Card.IsUngeneratedQuest`
  (Quests and Questlines; "Sidequests can be generated or Discovered"), the old reading for every listed card.
- Honorable Kill marked every exactly-killed minion with a private tag (367 of the 371 golden games that moved); only a
  declared reader (Korrak) is marked.
- Power's Honorable Kill and Frenzy tasks and SelectorSpec's filter moved the bytes of every encoded history definition (the
  other goldens): they are definition version 8, written only when set, as versions 4 to 7 were.
- `ForgeCardTask` shifted the snapshot type ids after it (a published batch-13 definition no longer decoded): appended to
  `ForkExtensions`.
- Three wave-5 classes registered their Discover follow-ups in static fields that initialised at first use in play, after the
  continuation registry was built (no save while Keywarden Ivory, Ring Toss or a Schematic was pending): explicit static
  constructors.
- `REV_336t2` and `REV_350t` had been dropped from `Wave4Support` by H1 (CardFactsProof's text-hash count): restored.
- Pins explained by the wave: MagneticTask cards 23 -> 24 (TTN_730t), nine exact-printing sites on the reprint-identity allow
  list, the pool oracles of PoolCacheIsolationProof and ClassHeroesProof read the gate and `IsUngeneratedQuest`, ruRU
  placeholder mismatches + ONY_010 and ONY_014 (launcher).
- Random generation's Titan and Invoke exclusion of H7 moved no result (no pool held such a card) and now follows retail exactly
  (above).
After the fixes all 18 suites pass, `progression` passes except its one root-only check (the container runs as root; run with
that check skipped locally, all else passes), the six verify suites pass (c-gen-9 111, c-sched-9 74, c-admission 4,118,
c-deckops 182, c-enc-08 113, c-heroes-F14 316) and the NPC-AI tables match the card set.

## 9e. Cards wave 6 (352 cards)

Branch `wip/cards-w6` (base `0a8ef12`), six batches (L1 to L6) of the cards that waves 3 to 5 had left out, each card's earlier
reason re-decided from its hearthstone.wiki.gg page (owner approval 2026-12-01; `waves` entry 6, the eighth exception of
`facts/README.md`). The batches took the 411 cards of their lists and made 352 playable: 729 new overlay rows (325 card rows, 23 of
them reprint rows through `reprintOf`, the hidden Core copies of the Castle Nathria cards, and 404 support rows in `Wave6Support`:
tokens, forms, options, Amulets, Concoctions, Secrets and enchantments) and 27 rows the file already had (`AddedCards.Wave6PriorRows`:
18 Descent of Dragons, 5 Saviors of Uldum, 2 Goblins vs Gnomes, 1 The Grand Tournament, all in the frozen legacy lists and behind the
wave gate, and Baroness Vashj `REV_925`, already an overlay row). Base rows the batches scripted (stub tokens such as `DRG_068e`,
Malygos' spell tokens `DRG_270t*`, `ULD_140p`) are not listed as support rows, as wave 4 did for `DRG_096e2`; their old unscripted
stubs left the set files (`DragonsCardsGen`, `UldumCardsGen`, `GvgCardsGen`, `TgtCardsGen`: the dictionary refuses a second key).
By batch: L1 57 (Perils in Paradise), L2 62 (TITANS, Festival of Legends), L3 49 (The Great Dark Beyond, StarCraft, Caverns of
Time), L4 54 (Whizbang's Workshop, Showdown in the Badlands), L5 71 (Castle Nathria and March of the Lich King with their Core
copies), L6 59 (Alterac Valley, Descent of Dragons, Uldum, Scholomance, Darkmoon Faire, Sunken City and single cards). Wave 5's
Shudderblock `TOY_501` and Defend the Dwarven District `SW_322` are among them. Scripts are in `CardSets/Standard/Wave6*CardsGen.cs`
and `Actions/Wave6Rules.cs`, `Actions/AutoPlayRules.cs`; the proof is `CardsWave6Proof` (`--cards-wave6-only`, one mechanics check
per batch, the cards that end on a pending choice saved, loaded and cloned).

Mechanics added (one line each; flags on the Card set in Configure, so no existing card or game gains a tag):
- Replays of played cards (`AutoPlayRules.Play` with a fresh copy, history facts): Conman, Sasquawk, Pet Parrot, Murozond, Velen.
- Upgradeable cards, cards that flip or change form each turn in the hand (Brochures, Imposters, Remixed cards, Mirage), Blossom.
- Choose Thrice and chained choices among entities (`ChooseAmong`); guess and clue screens as an ordinary choice of the guesser.
- `Wave6Rules` flag rules: damage capped at 1, octuple and double damage to minions, double damage to undamaged minions, after you
  use a Location, after you Magnetize, after a Discover, after a Reborn, hero power bonuses for the game, spells that cannot target
  heroes, a Health floor, Deathrattles given twice, a hand lock, a Hero Power that rotates each turn, a Hero Power that swaps back.
- A Battlecry that targets a friendly Location; Locations with a Deathrattle; Magnetic to a second race (the row's tag 2859).
- Enchantments that last while their source minion lives; healing turned to damage; Fel spells with Lifesteal.
- Hand adjacency (the played card's old hand slot against the holder's); a hand-size trigger (Howdyfin); discard in hand.
- Discovers are recorded in the history by the shared `DiscoverToHand` (Alien Encounters counts them, Rangari Scout reacts);
  Queen Azshara's relic choice ("choose", no DISCOVER tag) passes `discover: false`.
- A Cleave that reaches the enemy hero (Mutalisk); a Hero Power that buffs the equipped weapon (Poisoned Blade).
- Next-card discounts known at run time (`CostRules.AddNextReductionRule`); one-use cost rules narrowed by their row (`RuleFits`).
- Dormant with a history awakening condition; Dormant revival on a Fire spell (Thori'belore); time travel (Anachronos).
- Tradeable Wind-Up counters; hero-attack and Corpse Spellstones; "your deck started with" checks (`InitialDeckEntities`).
- Shudderblock's battlecry multiplier with its damage block; Aura spells (`AuraSpellRules`).
- Copies tracked to their original (`PayloadRules.CopyOriginal`); Start of Game with priority (Souleater's Scythe); Concoctions.
- Hero cards with a Battlecry and a Hero Power of their own (Tavish, Rokara, Kurtrus, Guff, Cariel, Bru'kan); Hunter shots at
  minions (`HeroPower.IsValidPlayTarget`, `Wave6Rules.ShootAt`); immunity to Freeze; a hero that attacks twice (Multi-Strike);
  the Abyssal Curses; the Uldum quests and the Stormwind Questline on the existing quest rules; a weapon that reacts after the
  turn-start draw (Sphere of Sapience).

Left out (59, with the batch reports' reasons):
- Deck construction or starting decks: Zilliax Deluxe 3000 `TOY_330`, Splendiferous Whizbang `TOY_700`, Whizbang the Wonderful
  `BOT_914`, Zayle `DAL_800` (deck lists not in the data); Kazakusan `ONY_005` (the Treasure deck is unspecified); Harth
  Stonebrew `GIFT_01` and `CORE_GIFT_01` (13 fixed hands whose card versions the data does not fix).
- Rows the data lacks: the six Plague cards `TTN_450`, `TTN_454`, `TTN_455`, `TTN_459`, `TTN_736`, `TTN_850` (no Unholy Plague
  token), Barrel of Monkeys `ETC_207`, Mimiron `TTN_920`, Ignis `TTN_751` (custom weapon), Rhythm and Roots `ETC_387`, Climactic
  Necrotic Explosion `ETC_210`, Lifesaving Aura `VAC_922`, Fel Fissure `DEEP_013`, Barrelbrim `WW_359`, Flightmaster Dungar
  `SW_079`, Champions of Azeroth `WON_113`, Cho'gall `YOG_530` (the 19 anomalies are not described).
- Behaviour unspecified (the wiki is silent): Resort Valet `VAC_432`, Dreamplanner Zephrys `WORK_027`, Elite Tauren Champion
  `JAM_037`, Zok Fogsnout `ETC_386`, The Ceaseless Expanse `GDB_142`, Farseer Nobundo `GDB_447`, Time-Lost Raptor `WON_027`,
  Puzzlemaster Khadgar `TOY_373`, Nemsy `TOY_524`, Pipsi `TOY_812`, Headless Horseman `TOY_829`, Dr. Stitchensew `TOY_830`,
  Summoning Ward `DEEP_000`, Holli'dae `WW_010`, Skarr `WW_026`, Reno `WW_0700`.
- A mechanic too large for one batch: Narain Soothfancy `VAC_420` (re-transform when the deck's top card changes), Treasure Hunter
  Eudora `VAC_464` (27 loot cards), Mixologist `VAC_523` and Kazakus, Golem Shaper `BAR_079` (custom crafting), Sanc'Azel
  `VAC_923` (minion to Location and back), two chosen targets (Fight Over Me `ETC_316`, Chaotic Consumption `TTN_932`), Kologarn
  `TTN_330`, Starlight Whelp `TTN_718` (the post-mulligan hand is not recorded), Razorscale `TTN_924` (a global cost floor), Celestial
  Aura `GDB_140` (a SET aura's removal), Kil'jaeden `GDB_145` (a growing portal deck), Uluu `GDB_854` (dynamic Choose One options),
  Grunty `SC_013` (multi-step targeting), Eyestalk of C'Thun `WON_144`, Repackage `TOY_879`, Pro Gamer `MIS_916` (a hidden choice
  and a guess), Fool's Gold `DEEP_022` (no Golden cards), Transfer Student `SCH_199` (38 board variants).

Unverified readings (wiki silent; the simplest reading consistent with the text, listed in full in the batch reports):
- Replays play a fresh copy with random targets and the Battlecry; Macaw prefers enemies; Parrot uses the cost paid.
- Brochures flip, Delicious Cheese upgrades and Robocaller dials at each own turn start; Burndown counts its owner's turn ends.
- Sif / Inquisitive Creation count 1 + spell schools; Symphony of Sins Discovers 3 of the 7 Movements; the E.T.C. band takes any
  collectible card; Algalon's Vision offers its two option rows as a choice.
- Adjacent card = played from the neighbouring hand slot; Pocket Dimension offers hero-class spells; Disco casts Secrets of any
  class from the past (never a reprint of an active Secret); Totally Totems' five totems.
- Wind-Up cards add 1 per Trade; Opal Spellstone 2 hero attacks per stage, Spinel 5 Corpses per stage; Luekk Spell Damage +2 and
  Owlonius +1 from the text (the rows differ).
- Concoctions mix by their texts (a cast adds a Mixed Concoction of its kind and a random kind); Thaddius' polarity by own turns
  taken; Anachronos returns the same entities at the caster's next turn start; Murloc Holmes' starting hand.
- Rokara's smash, Kurtrus' Demons, Bru'kan's rotation, Rune of the Archmage, Contraband Stash, Dragon's Hoard, Tavish's second offer,
  Cariel's weapon `AV_146`, Malygos' 9 upgraded spells, Envoy of Lazul, Za'qul, Sphere of Sapience (the engine draws before the
  choice), Secret Passage, Silas Darkmoon's "This Way" (the second rotation under Brann is not modelled), SW_322 progress once per cast.

Owner steps:
- **Renathal's 40-card deck**: Prince Renathal's 40 Health is done (Start of Game); the deck size 40 is read from tag 997 by
  `FabledRules.DeckSize` (as for Azalina and Rafaam) and the plugin's vendor fallback lists REV_018 and CORE_REV_018; check the
  client's deck builder accepts 40 cards.
- **Guess and clue screens** (Suspicious cards, Peddler, Murloc Holmes, Envoy of Lazul, Stelina, Coilfang Constrictor, Jandice):
  the engine offers an ordinary choice (the real card and decoys); the client presentation is the owner's.
- **Algalon's Vision**: the two option rows are an ordinary choice; the client does not show the top card.
- **Tourist deck rule** (from wave 5, still open): one Tourist per deck and a card of its other class; no deck validation by class.
- **Deck-construction cards** (left out above: Zilliax Deluxe 3000, Splendiferous Whizbang, Whizbang the Wonderful, Zayle, Kazakusan,
  Harth Stonebrew): they need the deck builder (modules, starting-deck lists, Treasure decks), not the engine.
- C'Thun the Shattered's pieces count in controller tag 35972 (no "@/4" display on the pieces); the client-tier `CardFactsProof`
  count needs the private `ClientOverlay.xml` regenerated (as for waves 1 to 5).

End of wave: the first full run (13 of 18: engine-proof, goldens, ai-golden, recipe-picker and launcher failing) found these,
fixed in the end-of-wave commits:
- An extra `ProcessTasks` after every Hero Power (L6's Wave6Rules hook) opened an empty resolution frame and moved the history's
  resolution ids of every game that used a Hero Power: the second pass runs only when a wave-6 Hero Power rule acted.
- The 17 new Card flags and hooks moved the bytes of every encoded history definition: definition version 9, written only when set.
- L5's copy tracking tagged every copy (tag 35951) in matches with a JAIL_43x copy reader (two pinned private-return replays):
  tracking bit 4, set only when The Harvester of Envy (REV_011, CORE_REV_011) is reachable.
- `VAC_926t` had been dropped from `Wave4Support` (CardFactsProof's text-hash count): restored. A span `Reverse` did not build for
  netstandard2.1 (recipe-picker). WW_053 (copies of the opponent's plays last turn) skips plays a fair view cannot see. RLK_527e2 without
  an expiry turn no longer lapses at once (summon-timing sweep).
- Pins explained by the wave: MagneticTask cards 24 -> 27, twenty exact-printing sites on the reprint-identity allow list, two
  wave-6 enchantments that move but do not destroy their minion (DoomedMinionTests), ruRU placeholder mismatch + AV_258t2,
  Renathal in the vendor deck-size fallback.
- Checked, no change needed: Discover recording in `DiscoverToHand` moved no golden (kept: those choices are Discovers);
  the "spells can't target heroes" filter acts only while RLK_218e3 is on the controller; the 46 stubs moved out of the
  DRG/ULD/GVG/TGT set files each have their wave-6 script, and every non-token one is in the wave-6 lists behind the gate.
After the fixes all 18 suites pass, `progression` passes except its one root-only check (run with that check skipped locally),
the six verify suites pass (c-gen-9 111, c-sched-9 74, c-admission 4,118, c-deckops 182, c-enc-08 113, c-heroes-F14 316) and the
NPC-AI tables match the card set.

## 9f. Cards wave 7 (7 cards)

Branch `wip/cards-w7` (base `51e6dab`), one batch of the wave-6 left-out cards whose missing data a web lookup then found in full (owner
approval 2026-12-02; `waves` entry 7, the ninth exception of `facts/README.md`). Eight cards were taken, seven made playable: 57 new
overlay rows (6 card rows, one of them the reprint row `CORE_GIFT_01` through `reprintOf`, and 51 support rows in `Wave7Support`: the
two Champion options, three flightpaths with their three condition rows, Fel Fissure's Sigil, Ci'Cigi's twelve rows, the nineteen
anomaly cards and eleven enchantments)
and one row the file already had (Zayle `DAL_800`: `AddedCards.Wave7PriorRows`, in the frozen legacy lists and behind the wave gate).
The scripts are `CardSets/Standard/Wave7CardsGen.cs` and `Actions/Wave7Rules.cs`; the proof is `CardsWave7Proof`
(`--cards-wave7-only`, a mechanics check per card, Zayle and Harth over many seeds, all nineteen anomalies one by one, the two choice
cards saved, loaded and cloned while pending). No new Card field and no new snapshot type: definition version 9 is unchanged.

Cards and what they do:
- Zayle, Shadow Cloak `DAL_800`: a player whose deck holds him starts with one of his five EVIL Decks (30 cards each, Zayle is not in
  it) and the standard hero of the deck's class (the player's `BaseClass`, which "your class" pools read, becomes that class too).
  `Wave7Rules.PrepareStartingDecks` runs in `Game.StartGame` before the starting decks are recorded (so "your deck started with"
  reads the EVIL deck), at the place the deckbuilding cards are prepared.
- Harth Stonebrew `GIFT_01` and `CORE_GIFT_01`: the Battlecry replaces the hand with one of the 13 hands of 8 cards (`Wave7Rules.HarthHands`,
  104 exact ids), once per game for every copy (controller tag 35992). The Demon Hunter hand holds Ci'Cigi's first-edition cards
  `TOY_400t3`, `TOY_400t3t`, `TOY_400t4` to `TOY_400t8`, `TOY_401t`, `TOY_401t2`, scripted like their current originals (BT_175, BT_601,
  BT_430, BT_937, BT_429, BT_493, BT_801, BT_934) with the numbers of their own rows (Metamorphosis' Hero Power uses `TOY_400t6p` and
  `TOY_400t6p2`: `Metamorphosis.IsBlastId`).
- Cho'gall, Twilight Chieftain `YOG_530`: Start of Game (`StartOfGameRules.Declare`), 50% to corrupt the game with one of the 19 anomalies
  (`Wave7CardsGen.Anomalies`); with a Cho'gall in both decks it always happens (the wiki's note). The anomaly is recorded on player 1
  (tags 35990 state, 35991 the anomaly's dbf). One-time anomalies act at once; the others are enchantments on both players (their rows are
  the data's own "Chaotic" rows): Light in the Dark an aura on the Hero Powers, Driven to Excess / Greed and Fortifications turn-end
  triggers, Twist Reality an after-play trigger, Control the Makers, Army of the Corrupted and Spread of Corruption turn-start triggers
  (the next minion / spell costs 1 less: `NextCostsMuchLess`), Opportunity Knocks a marker `Generic.DrawBlock` reads
  (`Wave7Rules.OpportunityPick`, only for a controller that has it).
- Champions of Azeroth `WON_113`: a choice of `WON_113a` (Alliance) or `WON_113b` (Horde), then two different random Champions of the
  five of the faction, each 2 Mana cheaper.
- Flightmaster Dungar `SW_079`: the Battlecry offers the three flightpaths (`SW_079t`, `t2`, `t3`), Dormant for 1, 3 or 5 turns with its
  `SW_079e4/5/6` condition row; on awakening (his card's `Dormant.OnAwaken`, the path in his script data 2) a 2/2 Adventurer, 10 Health
  restored to the hero, or 12 damage randomly split among the enemies.
- Fel Fissure `DEEP_013`: 2 damage to all minions and a Sigil (`DEEP_013t`) that waits in the Secret zone (no Secret slot, as the other
  Sigils) and deals 2 more at the start of the next turn.

Left out (1):
- Ignis, the Eternal Flame `TTN_751`: the rows are found (three weapons of Cost 1 / 5 / 10, five first effects, five second effects in
  three tiers) but neither the card text nor the rows pair a weapon Cost with a tier of the second effect (no Cost on the effect rows).
  It stays out until the pairing is known.

Unverified readings (the wiki or the rows are silent; the simplest reading that fits):
- Zayle's lists are the ones of patch 17.0.0.44222 (2020) with the original ids (the page does not mark Core copies); a deck is picked
  uniformly; the hero is the standard hero of the class. Champions of Azeroth likewise use the original ids of the ten legends the
  page links.
- Harth: the hand is one of the 13 uniformly (the wiki also says "one of 11 classes, a Death Knight then one of three rune hands" with a
  citation needed); the ids are the page's current ones (which hand "launch versions" of patch 29.0.0 concerns is not stated);
  a second Harth, of either printing, is a plain 5/5; the replaced hand leaves the game (nothing is discarded).
- Cho'gall: Surging Inspiration is the upgraded Hero Power of Justicar Trueheart's table (`DungeonRunContent.HeroPowerUpgrades`; a
  hero with another power keeps it); Gift of Gluttony draws 2 cards each at Start of Game (after the mulligan); Uncontrollable Growth a
  filled Mana Crystal; Approaching Nightmare is `OG_134`, Shifting Futures `OG_123`, Shifting Fate `TTN_922`; Seeing Double copies two
  random cards of the other hand as it was at that moment; Severed Souls +5 maximum Health; Fast Track reduces cards that cost
  something; Opportunity Knocks takes the top card when it is affordable, else a random affordable card (none: the top card); Army of
  the Corrupted and Spread of Corruption discount the next card of the kind (shown on every such card in hand until one is played);
  Your Eyes Betray You has no effect (the engine has no Golden cards; Fool's Gold stays out).
- Dungar: the Westfall Adventurer pool is the eight `WC_034t*` rows (identical text; the wiki never says Dungar uses it); the twelve
  damage of Eastern Plaguelands are twelve separate random hits.
- Ci'Cigi's cards play like their current originals with the numbers their own rows give (Twin Slice and Second Slice +1 Attack, Eye
  Beam's Outcast Cost 0, Skull of Gul'dan reduces by 3 with the original's enchantment `BT_601e`).

Owner steps:
- **Zayle's deck size**: his row carries deck-size modifier 1 (tag 997), so `FabledRules.DeckSize` gives 1; check the client's deck builder
  accepts a deck of Zayle alone (the plugin's vendor fallback lists only the modifiers above 1, as its proof requires).
- **Anomaly presentation**: no anomaly card is shown; the corrupted game is recorded on player 1 (tags 35990 and 35991) and the
  enchantments sit on both players. The client presentation is the owner's.
- The client-tier `CardFactsProof` count needs the private `ClientOverlay.xml` regenerated (as for waves 1 to 6).

End of wave: the NPC-AI tables gain one trigger row (Altruis the Outcast `TOY_401t2`); `catalog-v1.json`, `encounters-v1.json` and the
restoration ledger come out byte-identical (only the catalog report's card-file hash line moves), and the facts and locale files
regenerate unchanged. The first full run found nothing to fix: all 18 suites pass (engine-proof 622 s), `progression` passes except its
one root-only check ("an unreadable profiles folder drops nothing"), the six verify suites pass (c-gen-9 111, c-sched-9 74, c-admission
4,118, c-deckops 182, c-enc-08 113, c-heroes-F14 316) and the plugin build (c-bosspilot-encounter) exits 0. Pins explained by the wave:
the card-file and reprint counts, the wave gate's prior-row lists and three exact-id sites on the reprint-identity allow list.

## 9g. Cards wave 8 (19 cards)

Branch `wip/cards-w8` (base `22a2c64`), the 52 cards waves 6 and 7 left out (owner approval 2026-12-02; `waves` entry 8, the tenth
exception of `facts/README.md`), in three batches: X1 the first ten cards whose mechanic was too large for one batch, X2 the other nine,
X3 the cards a second web lookup settled. Nineteen cards are playable: 72 new overlay rows (19 card rows, no reprint rows, and 53
support rows in `Wave8Support`: Golems, keywords and effects of Kazakus, Golem Shaper, Mixologist's Special, the box of Repackage, the
Horseman's Head and Pumpkins, Mimiron's Gadgets, the Badlands Jail and enchantments); no prior row (`Wave8PriorRows` is empty). The
scripts are `CardSets/Standard/Wave8X1CardsGen.cs`, `Wave8X2CardsGen.cs`, `Wave8X3CardsGen.cs` and `Actions/Wave8Rules.cs`; the proof is
`CardsWave8Proof` (`--cards-wave8-only`, a mechanics check per card with clone and snapshot round trips, and the pending choices of
Stitchensew and Switch saved and loaded). No new Card field and no new snapshot type: definition version 9 is unchanged. Private
controller/entity tags 35993 to 35999 (`Wave8Rules`: StolenBy, CelestialTarget, BoxedIn, BoxedOrder, PortalBonus, PortalDemon,
StitchLast) and the review's 36000 and 36001 (FloorShown on a hand card, FloorWatch on the game); `NativeMatch`'s wire allow list
drops them.

Engine hooks outside the card files (each acts only when a wave-8 card or tag is present): `CostRules.AdjustCost` (Razorscale's floor,
`Wave8Rules.CostFloor`), `TurnQueueRules.CaptureOpening` (also for a starting deck that holds Starlight Whelp), `Entity.Reset` (keeps
StolenBy unless the minion died), `Game.AuraUpdate` (`CelestialRefresh`; `PublishCostFloor`, which sends the client a COST tag
change when Razorscale's floor starts, ends or meets a card new to a hand: the floor lives in the engine's Cost getter, which the
client never reads), the outermost `DeathProcessingAndAuraUpdate`
(`RefillPortals`), King Togwaggle's deck swap (`SwapPortals`), and `GeneratedDefinitionRules` (Mixologist's potion on its own template,
`Golem`, the composed ids `ComposedWave8`).

Cards and what they do:
- Razorscale `TTN_924`: an aura on both hands (`TTN_924e`); a card with it costs at least (2), the last step of `CostRules.AdjustCost`.
- Chaotic Consumption `TTN_932`, Fight Over Me `ETC_316`: two chosen board targets of one spell (`DecisionSpellTask`, Earthen Roar's
  pattern).
- Starlight Whelp `TTN_718`: reads the engine's recorded starting hand (`TurnQueueRules.StartingHand`).
- Kologarn `TTN_330`: on attack, the defender goes to Kologarn's controller's hand (marked StolenBy); his Deathrattle gives the marked
  hand cards back to the opponent (Dark Bribe's pattern).
- Mixologist `VAC_523`: two picks among the nine audited 1-Cost Kazakus ingredients, made into `VAC_523t`.
- Kazakus, Golem Shaper `BAR_079`: Golem (1, 5 or 10 Cost), then a keyword (3 of 6), then an effect (3 of 6 of the Golem's tier),
  composed by `GeneratedDefinitionRules.Golem`; one effect row is `bar_079t10c`, written in lower case in the data.
- Celestial Aura `GDB_140`: a 3-turn Aura spell (`AuraSpellRules`); a lone friendly minion becomes 10/10 once (`GDB_140e`), a second
  minion reverts the stats (later buffs kept), alone again sets them again.
- Kil'jaeden `GDB_145`: the deck leaves the game hidden and becomes a portal of 30 random Demons, refilled to 30 after each outermost
  cleanup; `GDB_145e` on the player gives the portal Demons +2/+2 at each end of the player's turn (`GDB_145e2`).
- Grunty `SC_013`: 4 random Murlocs, each in turn (left to right) attacks an enemy minion the player picks (`EncounterRules.ForcedAttack`,
  Goliath's rockets pattern).
- Repackage `TOY_879`: all minions leave the game into a box `TOY_879t` shuffled into the opponent's deck; casting the box adds them to
  its player's hand in order.
- Pro Gamer `MIS_916`: your Rock-Paper-Scissors pick (a Battlecry choice kept on `MIS_916e`); the opponent picks at the start of their
  turn; the winner draws 2, a tie does nothing.
- Fool's Gold `DEEP_022`: a random Pirate and a random Elemental from other classes, Golden (`PREMIUM` 1).
- Resort Valet `VAC_432`: a Discover from the match's newest set (`Game.OfflinePools.NewestSetId`, as Timelord Nozdormu), class and
  Neutral.
- The Headless Horseman `TOY_829`: the Battlecry destroys the enemy minion with the most Attack and shuffles the Head `TOY_829t` into the
  deck; his starting Hero Power is `TOY_829hp3` (3 damage); the Head casts when drawn and replaces it with `TOY_829hp` (3 damage, then
  Discover an Undead).
- Dr. Stitchensew `TOY_830`: three Discovers (5, 3 and 1 Cost) stitched into `TOY_830e` on the Doctor; each death in the chain summons
  the next minion.
- Mimiron `TTN_920`: after you play another Mech, one of the six Gadgets with a card row (Coolant, Blades, Cloakfield, Horn, Rewinder,
  Switch); `TTN_920t4` has no row, so there is no seventh.
- Lifesaving Aura `VAC_922`: an Aura spell, a Sunscreen `VAC_917t` at the end of each of the owner's 3 turns.
- Sheriff Barrelbrim `WW_359`: at 20 Health or less the Badlands Jail `WW_359t` is put into play to his right (not played); the Jail
  makes a minion Dormant for 3 turns with `JAIL_997e3`, as Red Card `TOY_644` does.

Left out (33):
- Mechanic too large: Narain Soothfancy `VAC_420` (the Fortunes must re-transform on every change of the deck top: no deck-top
  observer over the deck mutators, and the fair view masks the deck order a Fortune would reveal; the empty-deck form is undocumented);
  Sanc'Azel `VAC_923` (a minion <-> Location change in the same slot outside a summon; edges undocumented); Treasure Hunter Eudora
  `VAC_464` (a Sidequest, 29 loot scripts and the Quel'Delar assembly; "Discover two pieces of loot" is undocumented); Uluu `GDB_854`
  (the choice pool exists only as a wiki query; the exclusions and the play before any choice are undocumented); Eyestalk of C'Thun
  `WON_144` (whether a plain buff on a C'Thun in play counts is undocumented); Transfer Student `SCH_199` (the effect depends on the game
  board, which the engine does not have).
- Behaviour undocumented: Zok Fogsnout `ETC_386` (whether weapon Attack is "hero Attack gained"), The Ceaseless Expanse `GDB_142`
  (whether both players' cards and combat deaths count), Dreamplanner Zephrys `WORK_027` (the selection rule and card versions), Elite
  Tauren Champion `JAM_037` (the wiki contradicts itself on when the Pick passes), Farseer Nobundo `GDB_447` (how the stored spell
  targets when the Location casts it), Time-Lost Raptor `WON_027`, Nemsy `TOY_524`, Pipsi `TOY_812`, Summoning Ward `DEEP_000` (rule not
  found), Puzzlemaster Khadgar `TOY_373` (the "helpful spell" criteria), Doctor Holli'dae `WW_010` (the Frog sizes), Skarr `WW_026` (the
  per-turn increment), Reno, Lone Ranger `WW_0700` (the bullet order), Rhythm and Roots `ETC_387` (the delay timing, the full-board rule
  and the secret choice), Climactic Necrotic Explosion `ETC_210` (the damage target and the Soul token).
- Deck construction: Zilliax Deluxe 3000 `TOY_330` (cost formula and duplicate-module rule not found), Splendiferous Whizbang `TOY_700`
  (class inferred for 7 decks, the list disagrees with patch 32.2.0, versions unpinned), Whizbang the Wonderful `BOT_914` (the current
  second Warlock recipe not found), Kazakusan `ONY_005` (the build comes only from fan comments).
- Rows the data lacks: `TTN_450`, `TTN_454`, `TTN_455`, `TTN_459`, `TTN_736`, the Plague `TTN_850` and Barrel of Monkeys `ETC_207` (no
  token row; an engine-made entity whose card id the client lacks makes `ClientBridge.Send` throw "Native client missing card
  definition", enchantments included), Ignis `TTN_751` (the pairing of weapon Cost and tier is still unknown).

Unverified readings (the wiki is silent; the simplest reading that fits):
- Razorscale: both hands only (not decks, not Hero Powers). Chaotic Consumption needs an enemy minion, Fight Over Me two; in Fight Over
  Me the first chosen attacks the second; the copies are fresh cards.
- Starlight Whelp: the recorded starting hand is after the mulligan and Start of Game, The Coin included. Known limit (review): the
  hand is recorded only when a starting deck holds a Whelp, so a Whelp generated in another game gets nothing; recording it in every
  game would put hidden-hand tags in every game (as the `TIME_706` gate, which follows only declared generators).
- Kologarn: the steal happens on the attack declaration (no combat); a full hand burns the minion; the memory is per Kologarn.
- Mixologist: the two effects run in the ingredients' script data order (as Aya's potion). Golem: its Battlecry runs with the Golem as
  source (Firebloom is not Spell Damage; Gromsblood summons the copy to its right); the deck check reads current Cost.
- Celestial Aura: dormant or dead minions do not count; leaving 10/10 keeps later changes; it ends when the Aura expires; two copies share
  one mark. Known limit (review): a one-turn buff given before the 10/10 still expires against it (Rockbiter, then the Aura: 7/10 after
  the turn, where retail's set would keep 10/10); the engine's stat model writes buffs into the stats, as for every set-stat card.
- Kil'jaeden: the Demons are the format's collectible pool, Amalgams included; more than 30 portal cards are not trimmed; after a
  Togwaggle swap the portal moves but its growth stays with the holder of `GDB_145e`.
- Grunty: each pick is followed by its attack; the same enemy minion may be picked again; a lone enemy minion is attacked without a
  choice; the Murlocs are the format's collectible Murlocs.
- Repackage: Interactable minions only, the caster's board left to right then the opponent's; the minions come back reset; a copy of the
  box is empty; a full deck loses the box.
- Pro Gamer: a Battlecry copied by another card resolves both picks at once; Brann gives two games.
- Fool's Gold: Neutral cards excluded; nothing with a full hand.
- Resort Valet: mini-set cards of the newest set included.
- Horseman: ties for the most Attack are random; the Head upgrades only `TOY_829hp3` (another Hero Power: nothing); the portrait change
  to `TOY_829t2` is not made (the wiki calls it cosmetic).
- Stitchensew: the chain holds only while the Doctor is in play when the Discovers end; a Discover with no offer skips its link.
- Mimiron: the Gadget is uniform among the six; a Mech that left the board after its play still counts; Switch swaps current Attack and
  Health (`VAC_957`'s reading).
- Lifesaving Aura: the turn it is cast counts (3 Sunscreens).
- Barrelbrim: "open" means put into play to his right; nothing with a full board; Health without Armor; the Jail's turns count at the
  start of the Dormant minion's controller's turns (`DormantRules`, as Red Card).

Owner steps (client-facing, for the live check):
- **Kil'jaeden**: the deck is removed hidden (`HIDE_ENTITY` to `REMOVEDFROMGAME`) and refilled with portal Demons; check the deck
  counter and the removal show sanely.
- **Pro Gamer**: the opponent's choice is offered to the non-casting player at the start of their turn; check the client shows it.
- **Fool's Gold**: generated cards are Golden (`PREMIUM` 1); check they render Golden.
- **Barrelbrim's Jail**: put into play without being played; check the Location appears to his right and can be used.
- **The Headless Horseman**: his Hero Power is replaced when the Head is drawn; check the new power shows.
- **Dr. Stitchensew**: `TOY_830e`'s `{0}` text reads script data 1; check the enchantment text.
- **Kazakus, Golem Shaper** and **Mixologist**: composed cards on the `MODULAR_ENTITY` tags (`bar_079t10c` in lower case); check the
  Golem and the Special show their parts.
- The client-tier `CardFactsProof` count needs the private `ClientOverlay.xml` regenerated (as for waves 1 to 7).

End of wave: the NPC-AI tables gain two death rows (`TOY_830e`, Kologarn `TTN_330`) and two trigger rows (Kologarn, Mimiron
`TTN_920`); `catalog-v1.json` and `encounters-v1.json` regenerate byte-identical (only the catalog report's card-file hash line moves).
The first full run found one failure: engine-proof's Zentimo definition pin (`ZentimoPendingCopiesProof` D1) lists the targeted
decision spells, and wave 8 adds three (`ETC_316`, `TTN_920t7`, `TTN_932`); its sweep already plays them with Zentimo on both sides
and passed, so the pin gains them as wave 4's did. After that all 18 suites pass (engine-proof 768 s, goldens unchanged),
`progression` passes except its one root-only check ("an unreadable profiles folder drops nothing", skipped locally for the rerun and
never committed), the six verify suites pass (c-gen-9 111, c-sched-9 74, c-admission 4,118, c-deckops 182, c-enc-08 113, c-heroes-F14
316) and the plugin build (c-bosspilot-encounter) exits 0.

Review (one pass after the wave): no Critical finding. Fixed: Razorscale's floor was only in the engine's Cost getter, so the client
kept showing (0) for a card that cost (2) (`Wave8Rules.PublishCostFloor`, `ecc78aa`); Dr. Stitchensew's three picks were not recorded
as Discovers (`DiscoverRealRules.PrepareDiscover`, `1f69147`); the proof pins both (`f71e42e`). Kept and flagged above: Celestial
Aura over an earlier one-turn buff, and a generated Starlight Whelp. After the fixes engine-proof, cards, goldens (unchanged) and
ai-golden pass, and the engine and plugin (c-bosspilot-encounter) builds exit 0.

## 9h. Cards wave 9 (25 cards)

Branch `wip/cards-w9` (base `c18f30d`), the cards waves 6 to 8 left out whose behaviour the owner supplied (owner approval
2026-12-02; `waves` entry 9, the eleventh exception of `facts/README.md`). The owner's notes and rulings are the spec; where they leave a
detail open the wave takes the simplest reading consistent with them and the card text (listed below). The owner added Barrel of
Monkeys, the six Plague cards, Zilliax Deluxe 3000, Game Master Nemsy and both Whizbangs during the wave. Twenty-five cards are
playable: 96 new overlay rows (24 card rows, no reprint rows, 71 support rows in `Wave9Support`, and Treasure Hunter Eudora's row,
`AddedCards.Wave9UnscriptedRows`) and one prior row, Whizbang the Wonderful `BOT_914` (`Wave9PriorRows`, a base row in the frozen
legacy lists, behind the wave gate). Support rows: Ignis' weapon parts, Zok's Quilboar, the
Tours, the Molten Pick, the Galaxy's Lens, the Wisdomball, the Staff and its Frog, Reno's Handcannon and bullets, Rhythm and Roots'
objective and options, the Barrel's stages, the Plagues, Zilliax's Modules and art pieces, enchantments). The scripts are
`CardSets/Standard/Wave9CardsGen.cs`, `CardSets/Standard/Wave9Whizbang.cs` (the recipes) and `Actions/Wave9Rules.cs`; the proof is
`CardsWave9Proof` (`--cards-wave9-only`, a mechanics check per card, most with clone and snapshot round trips). No new Card field and
no new snapshot type: definition version 9 is unchanged. Private tags 36010 to 36015 (`Wave9Rules`: HeroAttackTurn,
HeroAttackThisTurn, CardsDestroyed, RootsGiants, PlaguesShuffled, NemsyLink); `Wave9Rules.IsInternalTag` keeps them off the wire
(NativeMatch's internal-tag filter), and the bot's fair view drops the opponent's RootsGiants and NemsyLink (`Wave9Rules.RedactForViewer`).

Engine hooks outside the card files (each acts only when a wave-9 card is in the game, or reads nothing otherwise):
`HeroAttackRules.Enchanted` (the hero's Attack gained this turn, counted while a Zok exists: `HistoryFacts.HasConsumer`),
`CorpseRules.TrySpend` (Climactic Necrotic Explosion's numbers), `Wave4M13CardsGen.DestroyCard` (hand and deck cards destroyed, counted
while a Ceaseless Expanse exists), `Wave6Rules.RotateHeroPower` (Reno's bullets as a second rotating family), `ChooseOneOptions`
(Rhythm and Roots' options `ETC_387b`/`ETC_387c`, offered privately), `GeneratedDefinitionRules` (`IgnisWeapon`, `Zilliax`, the composed
ids `ComposedWave9` and `ZilliaxArt`), `DeckbuildingRules` (Zilliax's sideboard; Zilliax off E.T.C.'s band) and the `Game` constructor
(a deck's Zilliax is made the combined card of its sideboard: `DeckbuildingRules.DeckCard`, identity for every other card), and
`Game.StartGame` (`Wave9Whizbang.PrepareStartingDecks` after Zayle's; `Game.SoloAdventure`: a run context or encounter is set).
`BoomsdayCardsGen` no longer holds BOT_914's empty stub.
`Wave8Rules.Transfer` became internal (the Pick's pass reuses it).

Cards and what they do:
- Ignis, the Eternal Flame `TTN_751`: if the player Forged a card this game (a ForgeCard player action in the history), three choices
  as Kazakus: the Runic weapon (`TTN_060t` 1 Cost 2/2, `t1` 5 Cost 3/4, `t2` 10 Cost 5/6), a trait (3 of the 5: Poisonous, Lifesteal,
  Windfury, Flame of Odyn = Cleave, Spark of Ra-den = Immune while attacking) and a special ability (3 of the 5 of the weapon's tier:
  the owner's 1/5/10 values pair with the rows' base, `t` and `t1`); the composed weapon goes to the hand.
- Zok Fogsnout `ETC_386`: two `ETC_386t` Quilboar with Taunt, 1/1 plus the hero's Attack gained this turn / Armor gained this turn;
  the hand card shows {0}/{1} (script data 1 and 2, `HistoryDisplay`).
- The Ceaseless Expanse `GDB_142`: an adaptive Cost, 100 less the cards drawn, played and destroyed since the game started (both
  players); Battlecry destroys all other minions.
- Dreamplanner Zephrys `WORK_027`: a choice of the three Tours (`WORK_027t2` Extravagant, `t3` Hectic, `t1` Modest), then two
  different random cards of the Tour's fixed pool (19, 19 and 21 cards); no game state is read.
- Elite Tauren Champion `JAM_037`: Finale gives the opponent the Molten Pick of ROCK `JAM_037t` (unplayable, 8 damage in script data 1).
- Farseer Nobundo `GDB_447`: Deathrattle opens the Galaxy's Lens `GDB_136t` in its place; its Spellburst stores the next spell's asset
  id in script data 1 ("Cast {0}."); each use casts that spell with random legal targets.
- Time-Lost Raptor `WON_027`: one Adapt applied to every Time-Lost Raptor on the board, in the hand and in the deck (owner's ruling).
- Pipsi Painthoof `TOY_812`: Deathrattle summons from the deck a random Divine Shield minion, then a Rush one, then a Taunt one.
- Summoning Ward `DEEP_000`: Secret; at the start of its owner's turn, a copy of the highest Cost friendly minion (ties random: owner's
  ruling); not with an empty or a full board.
- Puzzlemaster Khadgar `TOY_373`: equips the 0/6 Magic Wisdomball `TOY_373t`; at the end of the owner's turn it casts a random one of
  the ten spells that has a valid target (owner's ruling) and loses 1 Durability.
- Doctor Holli'dae `WW_010`: with a deck that started with no duplicates, the Staff of the Nine Frogs `WW_010t`; after each hero attack
  a `WW_010hexfrog` Frog with Taunt, 0/1 first, each one +1/+1 (owner's notes); the Staff's {0}/{1} are script data 1 and 2.
- Skarr, the Catastrophe `WW_026`: 1 damage to all enemies, +1 for each turn in a row an Elemental was played (owner's ruling); the hand
  card shows the number.
- Reno, Lone Ranger `WW_0700`: with a deck of no duplicates the enemy minions leave the game (`Generic.RemoveMinionFromGame`); Hero
  Power Reno's Handcannon `WW_0700p` (shoots a random bullet); at the start of each of the owner's turns it swaps to a random bullet
  (`WW_0700p1`..`p7`, owner's ruling).
- Rhythm and Roots `ETC_387`: Choose One (offered privately): the objective `ETC_387t` summons three 5/5 Ancients (`ETC_387bt`) at the
  start of the owner's second turn after, or three 8/8 Giants (`ETC_387ct`) at the start of the fourth (`ObjectiveRules`, as GDB_124).
- Climactic Necrotic Explosion `ETC_210`: a targeted spell; Lifesteal, script data 1 damage, script data 2 Souls (up to 7) of script
  data 3/4 stats; each Corpse its owner spends raises one of the four numbers by 1 at random, in the hand and the deck.
- Barrel of Monkeys `ETC_207`: summons a 1/4 Taunt Monkey and comes back to the hand as `ETC_207t`, then `ETC_207t2` (the Drink
  pattern).
- The Plague cards: Distressed Kvaldir `TTN_450` (Deathrattle: two random Plagues), Down with the Ship `TTN_454` (3 damage, two random
  Plagues), Tomb Traitor `TTN_455` (destroys a Plague of the enemy deck for 3 damage to the enemy minions), Chained Guardian `TTN_459`
  (Costs (1) less per Plague its owner's cards shuffled into the enemy deck), Staff of the Primus `TTN_736` (a random Plague after each
  hero attack), Helya `TTN_850` (all three Plagues; `TTN_850e1` on the opponent makes the Plagues they draw unending). The Plagues
  `TTN_450t` Blood (take 2, restore 2 to the enemy hero), `TTN_450t2` Unholy (take 2, a 2/2 Undead for the opponent), `TTN_450t3`
  Frost (take 2, the next card costs (1) more: `TTN_450e`, up to 10) cast when drawn.
- Zilliax Deluxe 3000 `TOY_330`: a deck's Zilliax has a sideboard of two different Modules (`TOY_330t92`..`t99`) and one art piece
  (`TOY_330`, `TOY_330t5`..`t12`); the game makes it the combined card (the art's id; Cost, Attack and Health summed; both Modules'
  keywords, texts and effects; the Modules are MODULAR_ENTITY_PART_1/2). A deck with an uncustomized or wrongly customized Zilliax is
  refused (`DeckbuildingRules.Validate`).
- Game Master Nemsy `TOY_524`: the Battlecry draws a random Demon and connects Nemsy to it (`NemsyLink`, the card's entity id, kept
  when the card is changed in the hand); on her death the connected card, if it is a minion still in the hand, leaves the hand and
  takes her place on the board (put into play, not played: the owner's corrected rule).
- Whizbang the Wonderful `BOT_914`: a starting deck that holds him becomes a random recipe of the deck's class (the owner's 32: three
  per class, two for Warlock), with the class's standard hero; a golden Whizbang makes the hero and every card golden (`PREMIUM`); he
  is not in the new deck, and generated he is a plain 4/5. A recipe's Zilliax Deluxe 3000 gets two random different Modules (the
  owner's ruling; the collectible art). Tricks with Treats keeps Treasure Hunter Eudora `VAC_464` (the owner's ruling): the engine
  does not script it, so it is an overlay row of no wave, in the deck and the hand as its card, and played it is a 4-Cost 4/5 Pirate
  whose Battlecry does nothing (no Sidequest). Card versions: a recipe named "Core ..." uses the `CORE_` row where one exists, every
  other card its original row (the exact ids are in `Wave9Whizbang.Wonderful`; the proof checks each is playable).

Owner-approved stand-ins (not retail ids; the retail tokens have no row): Barrel of Monkeys' Monkey is `TU5_CS2_127` (tutorial
Silverback Patriarch, 1/4 Taunt Beast, non-collectible); the Unholy Plague's 2/2 Undead is `ICC_900t` (Ghoul).

Zephrys' card versions (the owner's set marks; "Classic" = the `VAN_` row; unmarked cards, owner-approved choice, the original row):
Extravagant `CORE_EX1_144`, `EX1_295`*, `VAN_EX1_250`, `CORE_EX1_164`, `CS2_077`*, `CORE_EX1_110`, `EX1_354`*, `CORE_EX1_016`,
`CORE_NEW1_008`, `VAN_EX1_559`, `VAN_EX1_411`, `CORE_EX1_573`, `CORE_EX1_323`, `CORE_EX1_198`, `CORE_EX1_298`, `CORE_EX1_383`,
`CS1_113`*, `CORE_VAN_EX1_572`, `CORE_EX1_105`; Hectic `CORE_EX1_238`, `EX1_308`*, `CORE_EX1_124`, `CORE_CS2_024`, `DS1_233`*,
`VAN_CS2_045`, `CORE_CS2_039`, `EX1_241`*, `VAN_CS2_011`, `CORE_CS2_029`, `VAN_EX1_408`, `CORE_CS2_046`, `CORE_EX1_567`,
`CORE_EX1_116`, `EX1_384`*, `CORE_NEW1_010`, `CORE_EX1_414`, `CORE_EX1_543`, `CORE_EX1_279`; Modest `VAN_EX1_066`, `CORE_EX1_619`,
`CORE_EX1_622`, `CORE_CS2_093`, `CS2_026`*, `CORE_EX1_246`, `CORE_CS1_112`, `CORE_EX1_259`, `EX1_334`*, `CORE_CS2_012`, `EX1_626`*,
`CS2_022`*, `CORE_EX1_197`, `EX1_303`*, `CORE_EX1_309`, `CORE_EX1_407`, `NEW1_007`*, `CORE_CS2_028`, `VAN_NEW1_004`, `CORE_CS2_032`,
`CORE_EX1_312` (* unmarked). The data has one `CORE_` row per name, so Core Set 2021, 2023 and 2024 all name that row. The Wisdomball's
ten spells (unmarked, the original rows): `EX1_277`, `CS2_027`, `CS2_024`, `CS2_023`, `EX1_287`, `EX1_289`, `CS2_029`, `CS2_022`,
`CS2_028`, `CS2_032`. The owner's list named "Frostbite"; the owner's correction (2026-12-02): it is Frostbolt, the original `CS2_024`.

Left out (1): Splendiferous Whizbang `TOY_700` (added by the owner during the wave; his rules, decks and answers are in hand):
- Quest Accepted! (`TOY_700t14`) begins Unite the Murlocs `UNG_942`, Corrupt the Waters `ULD_291` and Command the Elements `SW_031`
  together; the first two are legacy Quests and the engine has a single legacy Quest slot (`SecretZone.Quest`, which
  `QuestProgressTask` and `UldumRules.Advance` require). Holding two needs a redesign of that slot (zone, clone and snapshot).
- The Rogue Deck of Treasures' 8 Treasures are 8 different random cards of Kazakusan's pool less three (the owner's answer); none of
  the 26 Kazakusan treasure rows (`ONY_005t*`) is in the card file or scripted (the Dungeon Run versions are templates).
  Ready for a later batch: every other named card resolves to an engine card, and the rows Wish, Moment of Discovery, Morphing Card,
  Quest Accepted! and the eleven Deck cards exist; `Wave9Whizbang` already holds the deck replacement.

Unverified readings (the owner's notes leave the detail open):
- Ignis: each of the second and third choices offers 3 of its 5 options (the wiki's "three options from a pool of five"); Pain of
  Jotun's Battlecry has an optional target (its row has a targeting arrow text); Spark of Ra-den reuses Gladiator's Longbow's
  `DS1_188e` (as the Uldum weapon does); Flame of Odyn is the engine's weapon Cleave.
- Zok: "hero Attack gained" counts the Attack the hero's enchantments add this turn (Shapeshift, Savage Roar), not a weapon's Attack;
  Armor is the history's Armor gains this turn.
- The Ceaseless Expanse: both players' cards; "destroyed" counts minion deaths (any cause), weapons and Locations in a graveyard, cards
  burned by a full hand and hand or deck cards destroyed through the engine's shared helper (`DestroyCard`); "played" counts cards
  played from the hand.
- Zephrys: the two cards are different cards.
- Elite Tauren Champion: the Pick passes or explodes at the end of its holder's turn ("At the end of turn"); "spent all your Mana" is 0
  Mana left; passed to a full hand it is gone with no damage (wiki).
- Galaxy's Lens: the stored spell is cast with random legal targets; an empty Lens cannot be used (the check is per player: with two
  Lenses, one empty, both read as usable).
- Pipsi: three different minions, one per keyword in the text's order; a keyword with no minion summons nothing.
- Summoning Ward: "your highest Cost minion" means a minion on the board.
- Wisdomball: "valid target" per spell: targeted spells need an enemy target (they never hit a friendly character); Blizzard and
  Flamestrike need an enemy minion; Mirror Image a free board slot; a Secret one not already active and room for it; Arcane Missiles
  and Arcane Intellect always.
- Holli'dae: a Frog not summoned (full board) does not raise the next Frog's size.
- Skarr: as VAC_442, Skarr's own play does not count toward the streak.
- Reno: the Handcannon (the first turn's Hero Power) fires a random bullet when used; the turn-start swap picks a bullet other than the
  current one (Bru'kan's rotation); `WW_0700e1` ("Your board size is 1 for a turn") is not in the card text and is not used.
- Rhythm and Roots: "in 2 turns" is the start of the owner's second turn after the cast (as GDB_124); a full board summons fewer.
- Climactic Necrotic Explosion: the spell takes a target (a "Deal X damage" text with no other target, as Fireball; the wiki tags it
  Targeted); the Soul is `ETC_522t`, the row the card's related-card tag (1452) names.
- Barrel of Monkeys: the next stage returns to the hand (the Drink pattern).
- Plagues: "two random Plagues" are two independent picks; Chained Guardian counts the Plagues its owner's cards shuffled (an unending
  Plague's return is not counted); an unending Plague returns as a new copy shuffled into the drawer's deck.
- Nemsy: "draw a Demon" draws a random Demon card of the deck; with a full board nothing happens; a connected card that is no longer a
  minion (changed into a non-minion) or no longer in the hand does nothing.
- Whizbang the Wonderful: "the deck's class" is the submitted hero's class; a class with no recipe keeps its deck; the Solo Adventure
  rule (not stated for this card) is applied as for Splendiferous Whizbang; the recipe is chosen at random among the class's recipes.
- Zilliax: the same Module twice is refused (the legendary copy limit); the art pieces are `TOY_330` and the data's eight uncollectible
  `TOY_330t5`..`t12`; Recursive Module shuffles the combined Zilliax.

For the owner's live check (client-facing):
- Zok's and Skarr's hand numbers, the Staff's {0}/{1}, Climactic Necrotic Explosion's {0}..{3} (script data 1 to 4), the Lens' "Cast
  {0}." from script data 1 (and its switch from the Spellburst text), the Molten Pick's damage (@, script data 1).
- Ignis' weapon and the combined Zilliax: their text "{0} {1}" from MODULAR_ENTITY_PART_1/2 (as the wave-8 Golems).
- Rhythm and Roots "Secretly": the option offer is private; for the bot's card NativeMatch sends no SubOption (-1) on its PLAY and
  option blocks, and its objective `ETC_387t` keeps the installed countdown (0 of 2, script data 1 = 2) on the wire whichever option it
  holds (the 2/4 countdown would name the option); the human's own objective counts down normally. The bot's fair view shows the
  human's undecided objective as the Ancients' countdown.
- Whizbang the Wonderful: the deck replaced before the opening hand (no Whizbang in the deck list the client shows), the standard
  hero, a golden deck; the collection-side renaming ("Whizbang is Wonderful"), the card back and the win dialogues are client
  cosmetics (owner step). The native collection has no wave card, so a Whizbang deck is built only through a deck the plugin passes.
- Nemsy's Demon moved from the hand to the board on her death.
- Reno's Hero Power swap at the turn start; the Plagues cast when drawn in the opponent's deck; Helya's `TTN_850e1` on the player.
- Zilliax: the native collection has no wave card (no Zilliax to add), and the client's Zilliax customize menu is not wired to the
  plugin's sideboards; the engine and deck validation take a sideboard `TOY_330: [two Modules, one art piece]` (owner step: wire the
  client's customize menu, or add it in a later wave).

- The client-tier `CardFactsProof` count needs the private `ClientOverlay.xml` regenerated (as for waves 1 to 8).

End of wave: the NPC-AI tables gain death or resummon rows for Farseer Nobundo, Recursive Module, Game Master Nemsy, Pipsi Painthoof,
Distressed Kvaldir and Chained Guardian; `catalog-v1.json` and `encounters-v1.json` regenerate byte-identical (only the catalog
report's card-file hash line moves). The full run found one failure: engine-proof's `Core2026Proof.FormatLegalityBoundaries` took
its example of an unimplemented collectible card from a Standard set, and Whizbang the Wonderful was the last one; the example now
falls back to any unimplemented collectible card (Treasure Hunter Eudora). After that engine-proof passes in full (866 s), the
other 17 suites pass (goldens and ai-golden unchanged), `progression` fails only its root-only check ("an unreadable profiles folder
drops nothing", expected as root; one first run also tripped `ArenaChecks.StoredHistory`'s edited-run reload, which passed on the
rerun with no change: the check edits a randomly drafted run), the six verify suites pass (c-gen-9 111, c-sched-9 74, c-admission
4,118, c-deckops 182, c-enc-08 113, c-heroes-F14 316) and the plugin build (c-bosspilot-encounter) exits 0.

## 9i. Cards wave 10 (8 cards)

Branch `wip/cards-w10` (base `03cfd2c`), the last cards earlier waves left out, whose behaviour the owner supplied in his notes of
2026-12-02 (owner approval 2026-12-02; `waves` entry 10, the twelfth exception of `facts/README.md`). The notes are the spec; where they
leave a detail open the wave takes the simplest reading consistent with them and the card text (listed below). One rule is the owner's
own, not retail's: Transfer Student's rotation. Eight cards are playable: 141 new overlay rows (7 card rows, no reprint rows, 134 support
rows in `Wave10Support`) and one prior row, Treasure Hunter Eudora `VAC_464` (`Wave10PriorRows`: the overlay row wave 9 added
unscripted, `Wave9UnscriptedRows` keeps listing it as wave 9's addition). The scripts are `CardSets/Standard/Wave10CardsGen.cs`,
`Wave10Treasures.cs` (one script per treasure for both Kazakusan's and Eudora's rows), `Wave10Whizbang.cs` (the Experimental Decks)
and `Actions/Wave10Rules.cs`; the proof is `CardsWave10Proof` (`--cards-wave10-only`, a mechanics check per card with clone and
snapshot round trips). No new Card field, so definition version 9 is unchanged; one new zone field, `SecretZone._extraQuests` (the
snapshot schema's field fingerprint moves with it: a snapshot saved by an earlier build is refused, by design). Private tags 36020 to
36025 (`Wave10Rules`: Fortune, FortuneGame, SancUsedTurn, TransferSeenLo/Hi, TransferGame); the engine drops 36020-36039 from the wire.

Engine hooks outside the card files (each acts only when a wave-10 card is in the game, or reads nothing otherwise):
`Game.AuraUpdate` (`Wave10Rules.AuraRefresh`: Narain's Fortunes and Transfer Student's first form, each behind a game tag),
`LocationRules.Complete` (Sanc'Azel's Location turns back after its use, by card id), `Playable.ChooseOne` (a Uluu holding its two
choices), `Generic.AddEnchantmentBlock` and `RitualTask` (Eyestalk of C'Thun follows a C'Thun's gains), `RandomCardTask` and
`Wave4M17CardsGen.RetailGeneratable` (the C'Thun generation rule, beside the Invoke rule), `SecretZone`, its enumerator,
`QuestProgressTask`, `UldumRules.Advance`, the Dungeon Run quest step, `QuestRules.CanInstall`/`Install` and `QuestlineRules.Completed`
(several legacy Quests), `Game.StartGame` (`Wave10Whizbang.PrepareStartingDecks` after Whizbang the Wonderful's).

Cards and what they do:
- Narain Soothfancy `VAC_420`: two Fortunes, copies of the deck's top card (the card itself, marked by the private Fortune tag); at each
  aura update (`Game.AuraUpdate`) a held Fortune becomes the current top card (a draw, a shuffle, a card put on top), a Wisp `CS2_231`
  for an empty deck; a Fortune that leaves the hand is an ordinary card. The refresh runs only in a game that had a Fortune (a game
  tag) and never in a fair view (a projected history): the bot's own Fortune keeps the card the real game showed it, and its masked
  deck order never turns into a Fortune; the human's Fortunes are hidden hand cards in the bot's view.
- Sanc'Azel `VAC_923`: after it attacks (and survives) it is removed and its Location `VAC_923t` takes its place: Durability = its
  Health, "+@ Attack" (script data 1) = its Attack. The Location gives a friendly minion +@ Attack and Rush (`VAC_923e2`) and, its
  charge spent, turns back into the minion (Attack = the buff, Health = the Durability left). A Location form made again the same turn
  after a use is closed (exhausted) until the owner's next turn. The owner's Blessing of Kings example is the proof's case.
- Uluu, the Everdrifter `GDB_854`: at the start of its owner's turn in the hand, two random different choices replace the last ones,
  from the options of the collectible Choose One cards legal in the game's format (not Druid of the Claw, of the Saber, of the Flame,
  of the Swarm, of the Reef, of the Scythe, Shellshifter, Shan'do Wildclaw, Wardruid Loti or Fatespinner), never two that both need
  a target; the card shows them (MODULAR_ENTITY_PART_1/2 = the choices' dbfs) and plays as a Choose One card (Fandral: both).
- Eyestalk of C'Thun `WON_144`: a ritual's "Give your C'Thun ... (wherever it is)" (+X/+X, Blade of C'Thun's stats) and a plain buff
  that raises a C'Thun in play (`OG_280`, `WON_135`) give each Eyestalk in the hand, the deck and play as much (`OG_282e`, once per
  gain). The C'Thun generation rule did not exist: it is added as the Invoke rule is (`Wave10Rules.CthunGeneratable`): a card of the
  C'Thun group (tag 3633, which the data puts on Eyestalk too, and C'Thun `OG_280`, whose base row predates the tag) is generated in
  constructed only for a player whose deck started with one. The frozen legacy lists (Dungeon Run, replays) are not filtered.
- Transfer Student `SCH_199` (the owner's rule): entering a hand it becomes its first form `SCH_199t`; at the start of each of its
  owner's turns in the hand it turns into a random form of its 38 variant rows not yet seen in its own cycle (two entity tags; the
  game's seeded random); a new cycle starts once all were seen. Outside the hand it keeps its form. Each form plays its row's text
  (Battlecry damage or buffs, Deathrattles, Recruit, Adapt, Dormant, Corrupt `SCH_199t26` -> `t26t`, Overkill, Honorable Kill, Inspire,
  Echo, Tradeable, Discovers of a set or a Year).
- Treasure Hunter Eudora `VAC_464`: her Battlecry starts the Sidequest Eudora's Treasure Hunt `VAC_464t` (play 3 cards from other
  classes); the reward is two Discovers of her 28 treasures (`VAC_464t2`..`t30` less `t13`, which has no row), the second without the
  first pick. Blade and Hilt of Quel'Delar in the hand make Quel'Delar `VAC_464t31` (QuestRules' hand pairs).
- Kazakusan `ONY_005`: with 4 other Dragons played this game (the hand card counts them in script data 1 for the client's "(X left!)"),
  the deck is removed, then five Discovers of its 29 treasures, never one already picked, each shuffling two copies in (10 cards).
  Its Blade and Hilt make Quel'Delar `ONY_005tc7`.
- The treasures (Kazakusan's `ONY_005ta*`/`tb*`/`tc*` and Eudora's `VAC_464t*`, `Wave10Treasures`) each play their row's text; the
  Dungeon Run versions were templates only (its Crusty gains double, its Spyglass has Echo: ours follow our rows). Eudora's rows have no
  enchantment or token rows: both sets use Kazakusan's (`ONY_005ta2e`, `ta5t` Bloodhound, `ta7e`, `tb1e`, `tb2e`, `tb5t` Snake, `tb7e`,
  `tb8e`, `tb9e`, `tc6e`); Spyglass's discount is `GILA_503e` and Holy Book's 10/10 `GILA_804e` (rows the file had); Eudora's Beastly
  Beauty becomes her own `VAC_464t27t`. Dr. Boom's Boombox summons 7 Boom Bots `GVG_110t`; Annoy-o Horn fills the board with Annoying
  Fan `ETC_109`, Annoy-o-Tron `GVG_085`, Annoy-o-Module `BOT_911`, Psych-o-Tron `OG_145` or Annoy-o-Troupe `ETC_321` (each at random).
- Several legacy Quests (Quest Accepted!): `SecretZone` keeps legacy Quests begun beside its Quest slot (`ExtraQuests`); every progress
  path advances and retires the Quest it belongs to; `Wave10Rules.BeginQuest` begins a legacy Quest or a Questline ignoring the one-Quest
  rule, and a Questline so begun goes on to its next stage; every Quest played still meets the one-Quest rule (CanInstall counts the
  Quests beside the slot). With no Quest begun that way every path is as before.
- Splendiferous Whizbang `TOY_700`: a starting deck holding him (not in a Solo Adventure) becomes one of the 11 Experimental Decks at
  random (the owner's lists; `Wave10Whizbang.Decks`), with the standard hero of the deck's class; the Questing Deck's 40 Health comes
  from its Prince Renathal; the Rogue deck adds 8 different random Kazakusan treasures, not Mutating Injection, Pure Cold or Clockwork
  Assistant (26); a golden Whizbang makes the hero and every card golden; the deck's Deck card (`TOY_700t1`..`t12`, not the scrapped
  Copycat `t5`) is put in the set-aside zone, revealed; the Deck of Villains puts `TOY_700t12e` on the player (Lackeys cost (0)).
  Quest Accepted! `TOY_700t14` starts in the hand (a Start of Game draw, as the Dungeon Run's "Start of Game: Draw this.") and begins
  Unite the Murlocs, Corrupt the Waters and Command the Elements, then draws a Murloc and an Overload card. Wish `TOY_700t9t2` wishes as
  Zephrys the Great (no duplicate condition). Moment of Discovery `TOY_700t` offers an affordable Druid spell, Druid minion and Neutral
  minion. The Morphing Card `TOY_700t13` turns at the start of its owner's turn in the hand into a random Mage or Neutral card that costs
  (1) less (`TOY_700t13e`, as Shifting Scroll). Card versions: the wiki's Core marks use the Core rows, its Legacy marks and every
  unmarked card the original row (Darkbomb `GVG_015`, Emperor Thaurissan `BRM_028`, Call in the Finishers `CFM_310`, Prince Renathal
  `REV_018`, Madame Lazul `DAL_729`, Arch-Villain Rafaam `DAL_422`, Gunslinger Kurtrus `WW_401` and the rest: `Wave10Whizbang.Decks`).

Unverified readings (the owner's notes leave the detail open):
- Narain: a Fortune copies the top card's card, not its enchantments; a Fortune's own enchantments are cleared when it changes (the
  shifting rule); it changes at the next aura update after the top card changes.
- Sanc'Azel: the Location's last charge destroys it (no 0-Health minion comes back); a minion that dies attacking does not change; the
  closed Location is only exhausted (it opens at the owner's next turn, as "this turn" says).
- Uluu: the two choices are different option rows, from the format's Choose One cards' options (deduplicated); "needs a target" is any
  targeting requirement of the option row; before its first choices it plays with no Choose One effect; each turn's pair replaces the
  last (the owner's simplest reading).
- Eyestalk: "C'Thun gains" counts the ritual buffs (once, through the proxy, even with C'Thun in play) and a plain enchantment that
  raises the Attack or Health of a C'Thun in play; auras and Silence are not gains; the gain is given as `OG_282e` (+Attack/+Health).
- Transfer Student: the starting form is the first variant row in id order (`SCH_199t`, Divine Shield) once the card is in a hand; a
  Transfer Student summoned without ever being in a hand plays as its printed row (no board effect); a new cycle starts from the current
  form (the next pick is another); a form change keeps the card's enchantments. "Ranked spell" is a Rank 1 spell of the engine's rank
  families; the Year of the Raptor is the sets 1946, 1952 and 1957, the Year of the Scarab the data's three sets after them (1980, 1988,
  1994; the data names no year: owner to confirm); "Discover a <set> card" offers cards of the player's class or Neutral; "Dual Class"
  is a card with exactly two classes in MULTIPLE_CLASSES.
- Eudora: "cards from other classes" are class cards of a class other than the hero's (Neutral and the hero's class do not count); the
  second Discover leaves out the first pick; Quel'Delar is assembled whenever the Blade and the Hilt are both in the hand.
- Kazakusan: its Discover pool is the lookup's 29 rows (Quel'Delar included, as the owner's pointer to that table reads); "other
  Dragons" counts Dragon cards its owner played (any Kazakusan played before counts).
- Several Quests: a Quest whose card is already active is not begun again; Quests begun beside the slot do not take secret slots
  (as the legacy Quest slot does not), unless a Sidequest is active (the existing rule).
- Splendiferous Whizbang: the Deck card has no gameplay effect and is only revealed in the set-aside zone; "playable" (the Morphing Card)
  is a card whose Cost less 1 is within the player's Mana at the turn start; Moment of Discovery's "you can afford" applies to all three
  options; Wish has no duplicate condition.

For the owner's live check (client-facing):
- Narain: the Fortune in the hand changing card when the deck's top card changes (CHANGE_ENTITY), the Wisp for an empty deck; the
  retail "Fortune" enchantment `VAC_420e1` is not attached (a type change would orphan it).
- Sanc'Azel: the minion leaving and the Location `VAC_923t` appearing in its slot, its "+@ Attack" (script data 1) and Durability, the
  way back; the closed Location.
- Uluu: the card text "Choose One - {0}; or {1}." from MODULAR_ENTITY_PART_1/2 (the choices' dbfs, as the wave-8 Golems), and the Choose
  One offer of the two option entities.
- Eyestalk: the `OG_282e` enchantment ("Devotion of the Blade") on Eyestalk.
- Transfer Student: the hand card changing form each turn (CHANGE_ENTITY; the base row's text never shows once in a hand).
- Eudora: the Sidequest in the secret area (progress 0 of 3), the two Discovers, Quel'Delar's assembly in the hand.
- Kazakusan: the "(X left!)" / "(Ready!)" text from script data 1 and the threshold tags; the deck removed and rebuilt.
- Splendiferous Whizbang: the deck replaced before the opening hand; the Deck card shown (set-aside, revealed: whether the client shows it
  to both players at the start is unchecked); the collection-side rules (the hero replaced, the other cards removed, "Experimental Deck",
  the card back) are client steps (owner step), and the native collection has no wave card.
- Several Quests: three Quests in the secret area at once (two legacy, one Questline), each with its progress.

End of wave: the NPC-AI tables gain death or resummon rows for Wax Rager (both sets), Staff of Scales' Snake, Canopic Jars' enchantment and
four Transfer Student forms, and attack-trigger rows for Sanc'Azel and both Beastly Beauties; `catalog-v1.json` and `encounters-v1.json`
regenerate byte-identical (only the catalog report's card-file hash line moves). The full run found one failure: engine-proof's
`ReprintIdentitySourceCheck` flagged the wave's twelve exact-id sites (Sanc'Azel's Location, Eyestalk, Transfer Student's rows, Eudora's
treasures, Splendiferous Whizbang and the class hero, Uluu's dbf; none has a reprint); they are on its allow list with reasons, and
engine-proof then passes in full (770 s). The other 17 suites pass (goldens and ai-golden unchanged), `progression` fails only its
root-only check ("an unreadable profiles folder drops nothing", expected as root), the six verify suites pass (c-gen-9 111, c-sched-9
74, c-admission 4,118, c-deckops 182, c-enc-08 113, c-heroes-F14 316) and the plugin build (c-bosspilot-encounter) exits 0.
- The client-tier `CardFactsProof` count needs the private `ClientOverlay.xml` regenerated (as for waves 1 to 9).

## 10. The DAL_774 fix

`826bc34`: Exotic Mountseller ("Whenever you cast a spell, summon a random 3-Cost Beast") summoned any random 3-Cost minion.
It is Dungeon Run loot and in Flight Master Belnaara's deck. The fix moves the engine md5, the randplay fingerprint (2 lines),
w5 enc14-flight and enc14-seeds (32 lines) and nine p9 cases (40 lines); nothing else.

## 11. Pre-existing bugs found, not fixed

Found while implementing the card waves; each is older than this work, none is in a Dungeon Run pool path the waves touch.
The owner decides whether and when:
- EX1_158e Soul of the Forest: the Treant is summoned at the right end, not in the dead minion's slot.
- EX1_625 Shadowform: the third cast gives Mind Spike (2), not 3 damage (pinned by `PoweredUpGlowTests.LegacyCore`).
- UNG_061 counts neutral and played cards.
- LOOTA_826: its FREEZE line is a no-op (harmless).
- LOOT_051 Jasper Spellstone ignores Spell Damage.
- A minion that goes dormant while exhausted wakes exhausted (JAIL_997).
- RLK_821, the legacy Zombeast, is Beast only.
- Retail behaviour that cannot be proven offline, built as described in the batch reports: DMF_519 (one hit of N, or N hits),
  SCH_270 (dual-class Discover offers its own class only), BAR_032 (excess with Spell Damage), YOP_026 (cast with a full
  board), ETC_379 (swaps on its owner's turns only), TTN_835 (counts locked plus owed Overload), JAM_002 (Spell Damage on
  every wave).
- From the comparison: the three engine and pilot bugs of 5.1b, 5.2 and 5.3, the Angelic Presence gap of 5.5, sweep25-c's
  "Local draft must fit its 30-card limit" FAULT (hollow_regent, floor 5; identical in BASE and LAND, exit 1), and the w2
  enc08 NullReferenceException seen only at `5a4f50d`/`073d8f0`.

## 12. Pre-existing failing checks, and the private repository's CI

| Check | State |
|---|---|
| c-admission "a non-run game filters nothing" | explained by the merge (upstream's Standard default pool); the check now looks for Secrets in the match pool and passes (section 6) |
| c-gen-9 W0c | explained by the 37.0 data; pins the new tag and passes |
| c-dkdh-play EDR_421 | explained (Omen costs 10; no game reaches 10 Mana); still failing; baseline not re-recorded (5.7) |
| c-deckops D12 (8 of 20) | explained by the merge (the golden was the pre-merge engine's); re-recorded on the final tree after two identical runs (`05bde56`); passes (5.6) |
| c-enc-25 L1, L4 x2 | explained by the merge; left failing on purpose for the owner (5.1) |
| c-enc-18 R2, c-rules-9 T2 and K1 | failing in BASE and LAND alike (R2: the close-out's fixture check; T2/K1: calibration, by design until step 9's calibration); unchanged |

`.github/workflows/scan.yml` (upstream's public release scan) now runs only by hand here (`workflow_dispatch`), with its
upstream triggers in a comment for a public tree. `tests.yml` is unchanged (section 7.4 has the local run of its suites).
Upstream's `AGENTS.md`, `CLAUDE.md`, `.github/CONTRIBUTING.md` and `.github/CODEOWNERS` came in with the merge;
`HANDOFF.md` says that its rules win where they conflict (no pull requests to the public repository, no release scan,
the re-record rules of this repository).

## 13. Owner steps on the PC

Only the PC has the Hearthstone client libraries (`references/`) and the client itself:
1. Build the plugin: `dotnet build plugin/OfflineProbe.csproj -c Debug -p:EngineSource=true -p:Installer=true
   -p:NuGetAudit=false` (keep the warning set of the last known build).
2. Regenerate the native bindings (`client-bindings.txt` / `.extra.txt` are an interim union of both sides since the merge
   and must be regenerated before any release), then run the bindings gate.
3. Regenerate the private `ClientOverlay.xml` / `CardDefs.xml` for the client-tier `CardFactsProof`: its card count now
   includes waves 1 and 2; and the client-export patches: `python3 tools/gen_card_facts.py --check --client-export`.
4. Run the client-tier suites: `python3 tests/run.py --client <Hearthstone folder> --suite engine-proof-client native-match
   transport-invariants progression-standard-batches`.
5. Live checks in the client:
   - Arena, then a Dungeon Run: the post-game routes back to the run, not to the Arena draft (`d8db274`).
   - Load a real V15 save (Dungeon Run in progress): it upgrades to V17 and the run continues.
   - English labels on the Dungeon Run screens in a non-English client.
   - Exotic Mountseller in a run: it summons Beasts.
6. Decide 5.1 (old saves), 5.5 (Angelic Presence), 5.8 (#193 for the six other locations, Hideous Husk, the Treant), then
   re-record the hall and the excluded results of section 7.3; and decide on the bugs of section 11.

## 14. Where the evidence is

The compare write-ups are in the integrating session's scratchpad, not in the repository
(`/tmp/claude-0/-home-user-SoloStone-wip/17cd0c92-5ca0-5f23-99aa-03b6556206e0/scratchpad/`; a reboot can clear it, and
everything this document needs from them is copied above). They hold every row's evidence column:
`cmp/g1.md` (engine, builds, runs1, runs2, same, released, released-all), `cmp/g2.md` (enc, hall), `cmp/g3.md` (rules05,
cross05, rules06, cross06), `cmp/g4.md` (w1, w2, w4, w5, w6), `cmp/g5.md` (c25, p9), with their scripts and raw results in
`cmp/g2w`, `cmp/g3`, `cmp/g4w`, `cmp/g5w`, and the chain exports in `cmp/x/<sha>`. The BASE and LAND outputs are in
`/home/user/wt/base/verify/.out` and (for LAND before the re-record runs) a scratch copy of `/home/user/wt/land/verify/.out`.

## 15. Commits of this landing

After the fast-forward to `wip/cards-w2` (`a2aaa7d`), on `wip/land040`:

| Commit | Subject |
|---|---|
| `910e776` | ci: upstream's release scan runs only by hand in this private repository |
| `0ad9ee7` | verify: c-collectibles-B B63 pins Armagedillo's 37.0 Health (4/8) |
| `891a0a8` | verify: c-enc-09 B1/B5 follow Swamp King Dred's 37.0 cost (6) |
| `1dc0fc9` | verify: c-gen-9 W0c pins Sea Reaver's 37.0 Casts When Drawn tag |
| `ae2f9cd` | verify: c-treasures-F8 T1 reads Scroll of Wonder's 37.0 Casts When Drawn tag |
| `2e6afb1` | verify: c-admission's non-run check looks for Secrets in the match pool |
| `7366259` | verify: c-enc-11 J4 fights its own Face Collector match |
| `e453d26` | verify: c-secretsearch's old-builder reference leaves the card waves out |
| `05bde56` | verify: re-record c-deckops D12's golden digests on the merged engine |
| `01da8a4` | verify: the DALA_863 start probe counts ten Hallucinations beside a deck's own |
| `6cffa2d` | verify: record the 0.4.0 landing's suite logs as the runs baseline |
| `708d1fa` | verify: record the 0.4.0 landing's bosspilot results as the bp baseline |
| `946de80` | docs: the upstream 0.4.0 landing's record, HANDOFF.md and verify/README.md |
| (this commit) | docs: the landing record's review corrections (same.sh exceptions, the W summary, shrineD's T column) |

