# Retail Rumble Run (Rastakhan's Rumble) on the client's own screens (step 4) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. The owner's lean rules apply: one agent per
> chunk (four chunks below), narrow checks while working, no per-task review; full suites, one review and one fix batch
> at the end (Task 12). Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The owner opens Rumble Run (AdventureDbId 432, TRL, mode DUNGEON_CRAWL 5) from the client's Solo Adventures
screen and plays it as retail: one of three shrines picked on the native playmat, Rikkar in the shrine's class with its
10-card starter and the shrine on the board, eight real local matches against the other eight classes' champions in a
random order, each with the round's tiered shrine and the retail deck for that round (semi-random in rounds 1-3), Rikkar
at 20 +5 and the bosses at 10 x round, bundles after rounds 1-7, companions after 2 and 4, the neutral shrine passive
after 6, a tie retried, a loss ending the run and shaping the next shrine offer, crowns per shrine class and the Rumble
Runner card back once. Run and progress survive a restart; the Dungeon Run, Monster Hunt and the combined mode are
unchanged.

**Architecture:**
- The retail layer built for the Dungeon Run and Monster Hunt (`plugin/DungeonRun/Retail/*`, `RetailAdventureRuntime`,
  `NativeAdventureDriver`, `NativeAdventureChooser`, `LocalProfile.GrantAdventureCardBack`) is generalised only where
  Rumble Run needs it: a shrine block, a class -> champion map, tiered champion decks and a shrine offer. Every new data
  key is optional and defaults to today's behaviour, so `loot-v1.json` and `gil-v1.json` parse to the same rules and
  `c-retail-loot` / `c-retail-gil` print byte-identical output.
- Rumble Run's run definition is a third data file, `data/retail-adventures/trl-v1.json`. Champion decks are drawn per
  round from the retail lists by a pure, seeded builder (no stored deck: the same run seed and round give the same deck,
  so a tie retry and a restart see the same boss deck).
- The engine already runs shrines on both sides (`ShrineRules`, `DungeonRunShrines*`, `RunMatchPlan.PlayerShrine`,
  `PlayerShrineCopies`, `PlayerShrineUpgrades`, `BossShrine`, `BossStartManaBonus`, `NoCoin`). Engine work is boss-side
  admission of the retail lists' cards (retail-only lifts, `DungeonRunAdmission` unchanged) and any boss-seat script fix
  that proves necessary.

**Tech Stack:** C# (net48 plugin, LangVersion latest; net10 verify suites and tests), Harmony patches by reflection,
SabberStoneCore engine, XmlSerializer sidecar saves, JSON data.

**Spec:** `docs/superpowers/specs/2026-12-04-retail-solo-adventures-design.md` (sections 2, 3, 5.1-5.4, the "Rumble Run"
row and the content rules of 6, 7, order-of-work step 4). Binding inputs, in this order: the owner's rulings
`$S/trl/trl-owner-rulings.md` (2026-12-05; Q1-Q7 and the carried-over rules), then the spec, then the research
`$S/trl/trl-research.md` (values, sources, engine work E1-E5 and E7; E6 is out of scope; "research §N" below). Model and
reused work: `docs/superpowers/plans/2026-12-05-monster-hunt-retail.md` ("MH plan"), HANDOFF.md 3.7 and 3.9. The LOOT map
`docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md` and the GIL map
`docs/superpowers/specs/2026-12-05-monster-hunt-retail-client-map.md` stay binding; Task 9 writes the TRL addendum
`docs/superpowers/specs/2026-12-05-rumble-run-retail-client-map.md` ("TRL map §X").

## Global Constraints

- Shorthand: `S=/tmp/claude-0/-home-user-SoloStone-wip/17cd0c92-5ca0-5f23-99aa-03b6556206e0/scratchpad`; `W=` the execution
  worktree, branch `feat/retail-rumble-run` from `wip/retail-trl` (this plan's commit). `hrun <cmd>` means
  `HRUN_WAIT=86400 bash $S/hrun.sh <cmd>`; every build and test runs through it. Logs go to `$S/trl/*.log` and are read
  only on failure. Never push from a chunk; Task 12 pushes.
- Owner's rule: copy retail's final patched state. Never invent a rule, pool, deck, value or reward. Every data value names
  its source (wiki page, Blizzard article, client row or `owner 2026-12-05 Qn`). A value no source or ruling settles goes
  to the "Open" list at the end of this plan; a task that needs it stops and asks, it never fills one in.
- The Dungeon Run and Monster Hunt do not change: `loot-v1.json` and `gil-v1.json` are untouched; `bash verify/bin/same.sh
  only adv/c-retail-loot adv/c-retail-gil` gives 0 differing lines against a base run; a LOOT or GIL run saves the same XML
  bytes (every new `RetailRunState` / `RetailProgress` member has `ShouldSerialize*` false at its default).
- The combined mode does not change: `data/dungeon-run/*.json` (including `reference/*` and `encounters-v1.json` with its
  nine three-variant Rumble rows), `DungeonRunAdmission*`, `dungeon-run.xml`, `tests/goldens` and the combined output in
  `verify/baseline` stay as they are. A boss-seat script fix (Task 3) that moves a combined line is listed for the owner
  (Open O4), never re-recorded silently.
- Rumble Run values pinned by the rulings and research (each is a data value with its source):
  - no hero select: the player picks 1 of 3 shrines (27 = 3 per class, tiers low / med / high, research §1 table); the run
    class is the shrine's; hero Rikkar `TRLA_209h_<Class>` (GUEST_HERO 15 Mage, 16 Druid, 17 Hunter, 18 Paladin,
    19 Priest, 20 Rogue, 21 Warrior, 22 Shaman, 23 Warlock); the class's basic Hero Power with the Dungeon Run's upgraded
    forms (Q7; the `power` / `upgradedPower` of `loot-v1.json`'s class rows); starter = the client DECK row of the shrine
    (`TRLA_<id>_<Class>_Player`, DECK 2041-2069, `$S/trl/client-starters.json`; Druid on EX1_154 / EX1_160, not the CORE
    copies) and the shrine on the board from the start;
  - Rikkar Health 20, +5 per win (55 for round 8); boss Health 10 x round (10..80); boss Mana +1 in round 7, +2 in round 8
    (2 resp. 3 on its first turn, Q7); the player always goes first and nobody gets The Coin;
  - eight rounds, one champion per class other than the shrine's, a uniform random order with no constraint on the final
    boss (Q2); the boss's shrine is its class's low shrine in rounds 1-2, med in 3-5, high in 6-8;
  - champion decks (Q3, research §2): rounds 1-2 draw 10 / 13 (Hooktusk 15 in round 2) uniformly from the low pool, at most
    2 copies of a non-Legendary and 1 of a Legendary; round 3 draws 17 (Voone, Zul'jin 16) from the med list without its
    "challenge 5 only" cards and Jeklik's Lakkari Sacrifice (UNG_829), at most the listed quantity, Voone and Malacrass no
    duplicates; round 4 = med list without the challenge-5-only cards (28 Voone, Zul'jin; 29 the others); round 5 = the
    full med list (30); rounds 6-8 = the high list (30, Zul'jin 31); run deck cap max(40, deck size);
  - bundles after rounds 1-7: three distinct buckets of the run class's 10 (Shaman: the wiki's 10, not Jade Lotus /
    Mechanized), three cards each drawn with replacement, weighted by the DR Q8 synergy reading (Q5);
  - companions after rounds 2 and 4: three distinct of the run class's 6, each offer drawn independently (a companion
    taken after round 2 may be offered again after round 4) (Q6); the neutral passive after round 6: three distinct of the
    nine TRLA_801-809, uniform (Q6);
  - tie: retry the same boss, round, deck and Health, unlimited, nothing recorded (Q1, Rumble Run only); a loss or a
    concede ends the run; one form per boss and no boss repeats (automatic: eight distinct classes);
  - shrine offer (Q4): first run, after a won run, and after a trashed or missing run: three random shrines of three
    different classes, uniform over the 27; after a lost run: the shrine played, one random shrine of a third class and
    the shrine lost to, in that order ([HP] comment, research §1);
  - progress: crowns and run / boss wins per shrine class; the Rumble Runner card back 153 once on the first won run, no
    packs owed, also when the profile already owns 153 (Q7); the client's own entry gate (Q7); a stored run that no
    longer builds is trashed (M5, Q7).
- Never write the client's retail save data. TRL keys (server `ADVENTURE_DATA_SERVER_TRL` 51, client
  `ADVENTURE_DATA_CLIENT_TRL` 52, row 1168) are answered only in the client's memory cache, only while a driver session
  for TRL is on its path, cleared when it ends and mirrored into `retail-adventures.xml`.
- `plugin/DungeonRun/**` references no client, Unity, `LocalProfile` or `LocalCardCatalog` type. Client-facing code compiles
  against the owner's references and passes `bash $S/dr/plugin-check.sh $W`: 0 errors, Installer warnings at the branch
  base's count (76 at the MH close-out), Mono guard PASS.
- Every client hook: first line `if (!<session on path>) return true;`, body in try/catch calling the session's
  `Abort(reason)`; nothing throws into Harmony. Log lines are `LogWarning` prefixed `RETAIL_ADVENTURE`.
- Randomness comes from the run seed through `StableSeed`; offers are drawn once and stored; champion decks are derived,
  not stored (same seed and round, same deck).
- **[LIVE]** marks a client hook or display whose behaviour only the owner's live test can prove. Each one is in the
  live-test list at the end.
- Commits: Conventional Commits, LF, no BOM, `git add` with explicit pathspecs. Each message ends with exactly:

  ```text
  Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_01A6qc8SzXiLmfi7XzK8BxBs
  ```

  No model names anywhere else. No client dumps, decompiled code or DLLs.
- Model use: chunk 1 and the deck transcription of Task 3 can run on a cheaper model; Task 3's boss-seat proofs, Task 5
  and the final review use the most capable one.

## Review Focus

1. A lost run, then a restart before the next run starts: the playmat offers exactly [shrine played, random third class,
   shrine lost to], the same three after the restart, never two shrines of one class; after a won run or a trashed run,
   three random shrines of three classes. Tests: Task 7 RT6.1-RT6.6.
2. A tie in round 3 (semi-random deck), then a restart, then a second tie: the same boss, round, boss deck (card for card),
   boss shrine and Health each time; Wins, crowns and counts unchanged; no loss recorded. Tests: Task 6 RT5.10-RT5.13.
3. The round-6 passive Everlasting Devotion (TRLA_804) or the revive passive TRLA_805: it reaches
   `PlayerShrineUpgrades` (two shrines on the board, revive in 2 turns), never `PlayerTreasures`, survives a restart, and a
   companion taken twice puts two copies in the deck. Tests: Task 5 RT4.9-RT4.11, Task 6 RT5.6; engine-proof RR-S3/RR-S4.
4. A profile that already owns card back 153 from the SoloStone ladder wins a Rumble Run: the grant writes its receipt
   once, the profile reloads without "Ownership differs from purchase receipts.", 153 is owned once, nothing is owed.
   Tests: Task 7 RT6.9; `tests/progression/AdventureRewardChecks.cs` TRL case.
5. A boss companion that reads "your Shrine" while the boss's shrine is dormant, and the Start of Game cards (Weaponized
   Zombie, Prince Keleseth) on the boss side: they act for the boss, the fair AI plays them without a fault, and nothing
   leaks the player's hidden cards. Tests: Task 3 engine-proof RR-B1-RR-B5; Task 8 `MODE=decks`.

---

## File structure

| File | Responsibility | Task |
|---|---|---|
| `plugin/DungeonRun/Retail/RetailAdventureData.cs` | optional keys: shrines, champions, champion decks, round shrine tier and deck rule, shrine offer | 1 |
| `plugin/DungeonRun/Retail/RetailAdventureValidator.cs` | checks for the new keys; shrine rows allowed when the data has shrines | 1, 2 |
| `data/retail-adventures/trl-v1.json` | Rumble Run run definition with sources | 2, 3 |
| `verify/suites/adv/c-retail-trl/` | pure checks RT1-RT7 | 2-7, 10 |
| `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunShrines*.cs` (only where a proof fails) | boss-seat fixes | 3 |
| `tests/engine-proof/RumbleRetailProof.cs` | boss-card and shrine proofs RR-B, RR-S | 3, 5 |
| `plugin/DungeonRun/Retail/RetailRun.cs` | shrine runs, champion order, tiered boss shrine, deck builder, routing of shrine passives | 4, 5, 6 |
| `plugin/DungeonRun/Retail/RetailProgress.cs` | shrine offer, chosen shrine, card back on the first won run | 7 |
| `tests/progression/AdventureRewardChecks.cs` | card back 153 already owned | 7 |
| `verify/suites/adv/c-retail-trl-run/` | whole runs with the fair AI | 8 |
| `docs/superpowers/specs/2026-12-05-rumble-run-retail-client-map.md` | TRL client members (addendum) | 9 |
| `plugin/DungeonRun/Retail/RetailKeys.cs` | TRL key projection, shrine pick, driver decisions | 10 |
| `plugin/RetailAdventureRuntime.cs`, `plugin/NativeAdventureDriver.cs`, `plugin/NativeAdventureChooser.cs`, `plugin/OfflineProbe.csproj` | TRL data, shrine pick, Play without a run, chooser entry | 11 |

---

## Chunk 1: Data (one agent; Tasks 1-2)

### Task 1: Optional keys for a shrine adventure

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailAdventureData.cs`, `plugin/DungeonRun/Retail/RetailAdventureValidator.cs`

**Interfaces (all `internal`, every new key optional in JSON, absent = today's behaviour):**
- `RetailShrine` (JSON `shrines[]`): `string Id` (TRLA_ shrine card), `string Class`, `string Tier` ("low"|"med"|"high"),
  `string Name`, `int StarterDeckId` (client DECK row), `List<string> Starter` (10 ids), `string Source`.
  `RetailAdventureData.Shrines`, `ShrineOf(string id)`, `ShrinesOf(string cls)`, `ShrineAt(string cls, string tier)`.
- `Dictionary<string, string> Champions` (JSON `champions`: class -> encounter id); `ChampionClassOf(string encounter)`.
- `RetailRound`: `string ShrineTier`, `string DeckRule` (constants `DeckLowDraw = "low-draw"`, `DeckMedDraw = "med-draw"`,
  `DeckMedNoRound5 = "med-no-round5"`, `DeckMed = "med"`, `DeckHigh = "high"`).
- `RetailDeckCard` { `string Id`; `int Count` }. `RetailChampionDeck` (JSON `championDecks`: encounter id -> object):
  `List<string> LowPool`, `Dictionary<int, int> LowSizes` (round -> size), `List<RetailDeckCard> Med`,
  `List<string> Round5Only`, `List<string> Round3Excluded`, `int Round3Size`, `bool Round3Singles`,
  `List<RetailDeckCard> High`, `string Source`.
- `RetailShrineOffer ShrineOffer` (JSON `shrineOffer`: `{ options, distinctClasses, afterLoss: ["played","random","lost-to"],
  source }`), null when absent.
- `RetailClass.Starter` may be empty when `Shrines` is non-empty (the shrine carries the starter).
- Validator: `UnsupportedFlags(DungeonRunBoss boss, bool shrineAdventure = false)` no longer yields "a shrine variant" when
  `shrineAdventure` (LOOT/GIL callers pass false: same errors). New checks: shrine consistency (every shrine's class is a
  data class, three tiers per class present once, starter 10 implemented ids, shrine `ShrineRules.IsScripted`); every
  champion is a pool encounter whose row flags "shrine"; every round of a shrine adventure has a tier and a deck rule;
  every champion has a `championDecks` entry whose cards are implemented and boss-admitted or lifted (as `bossDecks`); low
  sizes <= what the copy limits allow; `Round3Size` <= the eligible copies; `shrineOffer.options` 3.

- [ ] **Step 1: Implement the keys, the parser and the validator lines.** Nothing reads them yet.
- [ ] **Step 2: Run** `hrun bash verify/bin/builds.sh only adv/c-retail-loot adv/c-retail-gil && hrun bash verify/bin/runs.sh 1
  only adv/c-retail-loot adv/c-retail-gil && bash verify/bin/same.sh only adv/c-retail-loot adv/c-retail-gil`. Expect both
  pass and 0 differing lines.
- [ ] **Step 3: Commit** `refactor(adventures): optional retail data keys for a shrine adventure (LOOT and GIL unchanged)`.

### Task 2: The Rumble Run data file and its suite

**Files:**
- Create: `data/retail-adventures/trl-v1.json`
- Create: `verify/suites/adv/c-retail-trl/RetailTrl.csproj` (RetailGil.csproj's items; `AssemblyName` `RetailTrl`),
  `verify/suites/adv/c-retail-trl/Program.cs`
- Modify: `verify/lib/suites.sh` (`adv/c-retail-trl` in `BUILD_LIST` and `RUN_LIST`), `plugin/OfflineProbe.csproj` (embed
  `trl-v1.json` as `SoloStone.Retail.trl-v1.json`)

**Data file (`schemaVersion` 1, layout of `gil-v1.json`, every value object with `source`):**
- Identity: `adventure` "TRL", `adventureDbId` 432, `modeId` 5, `adventureDataId` 1168, `bossCardBack` 153 (client 1168).
- `classes`, client sort order (as `loot-v1.json`): the nine with `hero` `TRLA_209h_<Class>`, `guestHero` (above), `power` /
  `upgradedPower` copied from `loot-v1.json` (source owner Q7), `starter` [].
- `shrines`: the 27 of research §1 (ids, names, tiers), `starter` from `$S/trl/client-starters.json`, `starterDeckId`
  2041-2069 (source client DECK rows).
- `champions`: WARRIOR trl_200_voone, SHAMAN trl_201_zentimo, ROGUE trl_202_hooktusk, PALADIN trl_203_thekal, HUNTER
  trl_204_zuljin, DRUID trl_205_loti, WARLOCK trl_206_jeklik, MAGE trl_207_malacrass, PRIEST trl_208_talanji.
- `health` `{ start: 20, perWin: 5 }`; `bossHealth` "per-round"; `bossDraw` uniform, no repeats (Q2).
- `rounds` 1-8: `pool` the nine champions; `bossHealth` 10 x round; `bossManaBonus` 0 x6, 1, 2 (Q7); `shrineTier` low, low,
  med, med, med, high, high, high; `deckRule` low-draw, low-draw, med-draw, med-no-round5, med, high, high, high (Q3).
- `picks`: (2, treasure, pool `companions`), (4, treasure, `companions`), (6, passive, `shrineUpgrades`) (Q6, research §4).
- `treasureOffer` `{ options: 3, distinct: true, excludeOwned: false }` (Q6).
- `treasurePools`: `companions` 54 `"card": true` entries, each with its one class (research §4 ids); `shrineUpgrades`
  TRLA_801-809.
- `loot`: `bucketSource` "buckets.json#Rumble Run", offers 3, cards 3, distinct buckets, duplicates (with replacement),
  weighting synergy (Q5), no titles needed (`labelCardId` TRLA_<Class>_NN); buckets with no members are not loaded
  (Shaman's Jade Lotus, Mechanized).
- `tie` "retry" (Q1); `entryGate` client (Q7); `runRules` `{ coin: "none", unbuildableRun: "trash" }`.
- `rewards`: crowns per class; `cardBack` `{ id: 153, name: "Rumble Runner", condition: "run-won" }` (research §7, Q7);
  `owed` [].
- `shrineOffer` `{ options: 3, distinctClasses: true, afterLoss: ["played", "random", "lost-to"] }` (Q4, [HP] comment).
- `championDecks`, `admissionLifts`: empty until Task 3.
- `provisional`: `loot.weighting` (DR Q8 reading, Open O3), `championDecks.draw` (Open O1).

- [ ] **Step 1: Write the failing checks (RT1)** in c-retail-gil's style, loading the shipped file through
  `VerifyPaths.Data`:
  - parses; 9 classes, hero `TRLA_209h_<Class>`, guest heroes 15-23 as above, powers equal to `loot-v1.json`'s;
  - 27 shrines, 3 per class, one per tier, the research §1 names and ids; every starter 10 ids equal to
    `client-starters.json`'s row; the three Druid starters hold EX1_154 / EX1_160 where the client row does, no CORE_ id;
  - 9 champions, one per class; 8 rounds, each pool the nine; Health 20 / +5; boss Health 10..80; mana bonus [0,0,0,0,0,0,1,2];
    tiers and deck rules as above;
  - picks exactly [(2,treasure),(4,treasure),(6,passive)]; companions 54 (6 per class); shrineUpgrades 9; buckets 90, 10 per
    class (Shaman without Jade Lotus and Mechanized); `treasureOffer.excludeOwned` false;
  - `tie` retry, card back 153 run-won, `owed` empty; `shrineOffer` as above;
  - `Provisional.Count` == 2 (pinned; lowered as rulings land);
  - `Validate(clientKnows: _ => true)` returns exactly the "no championDecks entry" errors of the nine champions (pinned;
    Task 3 drops the list to empty);
  - negative copies: a shrine with tier "top" errors; a champion naming `trl_299_none` errors with that id; LOOT and GIL
    data validate as before (no new error).
- [ ] **Step 2: Run** `hrun bash verify/bin/builds.sh only adv/c-retail-trl`. Expect a failure (no file).
- [ ] **Step 3: Write `trl-v1.json`** from research §1, §3-§7 and the rulings, with sources.
- [ ] **Step 4: Run** the build and `hrun bash verify/bin/runs.sh 1 only adv/c-retail-trl`. Expect RT1 all passed.
- [ ] **Step 5: Commit** `feat(adventures): Rumble Run run definition with sources`.

## Chunk 2: Engine cards and champion decks (one agent, most capable model; Tasks 3-4)

### Task 3: Champion deck lists and boss admission of their cards (E1, E2)

**Files:**
- Modify: `data/retail-adventures/trl-v1.json` (`championDecks`, `admissionLifts`)
- Modify, only where a proof below fails: the card's family file (`DungeonRunShrines.T1.cs`, `.T2.cs`, `.D.cs`, `.U.cs`,
  `DungeonRunShrines.cs`) or the start-of-game rule it uses
- Test: `tests/engine-proof/RumbleRetailProof.cs` (registered as MonsterHuntRetailProof is; group `rumble-boss-cards`);
  c-retail-trl guard `RT2`

**Interfaces:**
- Produces: `championDecks` (Task 4's builder reads them); `admissionLifts` scope boss (the retail validator and retail
  plans only; `DungeonRunAdmission` unchanged).

Lists (research §2; transcriptions `data/dungeon-run/reference/encounters/F13.json` and `F01.json` (Voone), identical to
today's raw wiki pages): per champion the low pool (each card once), the med list with counts, the high list with counts,
restoring every wiki-only card of the research §2 table (Magnataur Alpha AT_067 and Mosh'Ogg Announcer TRL_532 for Voone,
Krag'wa TRL_345 for Zentimo, TRL_532 for Malacrass, the teammates, Gral TRL_409, Prince Keleseth ICC_851, Weaponized
Zombie TRLA_148, Secret Plan BOT_402 x2) and dropping every project-only filler. `Round5Only`: Voone TRLA_173, TRLA_176;
Zul'jin TRLA_165, TRLA_169; Zentimo TRLA_159; Hooktusk TRLA_193; Thekal TRLA_143; Loti TRLA_122; Jeklik TRLA_181;
Malacrass TRLA_134; Talanji TRLA_150. `Round3Excluded`: Jeklik UNG_829. `Round3Size` 17 (Voone, Zul'jin 16);
`Round3Singles` Voone, Malacrass. `LowSizes` {1: 10, 2: 13} (Hooktusk {1: 10, 2: 15}). Lifts (scope boss, source "owner
2026-12-04: boss decks restored to the retail lists"): the 29 teammates TRLA_122, 123, 125, 131-134, 142-144, 149, 150,
157, 159, 165-167, 169, 173-177, 181-183, 189, 192, 193, and TRLA_148, ICC_851, TRL_409, BOT_402 (E1).

- [ ] **Step 1: Write the failing checks.**
  - RT2: every champion has an entry with a source; med lists sum to 30; med minus `Round5Only` is 28 for Voone and
    Zul'jin, 29 for the others; high lists 30, Zul'jin 31; low pool sizes Voone 17, Zentimo 17, Hooktusk 16, Thekal 18,
    Zul'jin 20, Loti 17, Jeklik 23, Malacrass 19, Talanji 18; every card implemented and admitted for a boss
    (`DungeonRunAdmission.Classify(card, id, AdmitScope.Boss, null, true).Admitted`) or lifted; no lift is unused; AT_067,
    TRL_532, TRL_345, EX1_154, EX1_160 implemented (E2); `Validate` now returns no error; the SHA-256 of
    `encounters-v1.json`, `buckets.json`, `loot-v1.json` and `gil-v1.json` equal the branch base's.
  - Engine-proof `rumble-boss-cards`: RR-B1 each lifted teammate played by the boss in a scripted game (boss shrine armed,
    then dormant) resolves its client text for the boss's side without a fault; RR-B2 Weaponized Zombie in the boss's
    deck: its Start of Game draw happens for the boss; RR-B3 Prince Keleseth: the boss's Start of Game buff applies only
    when the boss deck qualifies; RR-B4 Gral eats from the boss's own hand and returns it, and the boss's own-deck ledger
    (`OwnDeckLedger`) stays consistent; RR-B5 Secret Plan in Zul'jin's round-6 plan (`BossGeneratedSecrets` true from the
    row) Discovers a Secret for the boss; the fair AI's view never holds a player card id it should not see (as the
    admission reasons' tests check).
- [ ] **Step 2: Run** `hrun python3 tests/run.py --suite engine-proof` and the c-retail-trl build and run. Expect the new
  checks to fail.
- [ ] **Step 3: Write the lists and the lifts; fix any boss-seat script a proof shows wrong** (a script reading `Player1`
  or the run state instead of its controller). A card the engine lacks follows tools/README.md "Adding cards to a shipped
  meta"; research expects none.
- [ ] **Step 4: Run** engine-proof, the c-retail-trl build and run, `hrun python3 tests/run.py --suite goldens`, and, if
  Step 3 changed an engine file, `hrun bash verify/bin/runs.sh 1 only p8f13/c-enc-13 p7t1/c-teammates-T1 p7t2/c-teammates-T2
  p7s1/c-shrines-S1 p7s2/c-shrines-S2 p7s3/c-shrines-S3 p7u/c-shrine-upgrades` (keep only the changed family's entries) compared with a base run;
  any new line goes to Open O4.
- [ ] **Step 5: Commit** `feat(adventures): Rumble Run champion decks as the retail lists, boss admission of their cards`.

[LIVE] Boss teammates and the boss shrine on the board render as cards the client knows (live item 5).

### Task 4: The champion deck builder (E3)

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs`
- Test: c-retail-trl guard `RT3`

**Interfaces:**
- `internal const long BossDeckStream = 5` (beside Boss/Treasure/Loot/MatchStream).
- `internal static List<string> DrawChampionDeck(RetailChampionDeck d, string rule, int round, int seed)`:
  - `low-draw`: `LowSizes[round]` picks; each pick uniform (`StableSeed.Index(StableSeed.Derive(seed, i), n)`) over the
    pool cards still under their limit (2; 1 when `Cards.FromId(id).Rarity == Rarity.LEGENDARY`);
  - `med-draw`: the eligible copies (med counts, `Round5Only` and `Round3Excluded` removed, each card once when
    `Round3Singles`) shuffled by `seed`, the first `Round3Size` (Open O1 reading);
  - `med-no-round5`: med without `Round5Only`; `med`: med; `high`: high (counts expanded, list order).
- `internal IReadOnlyList<string> BossDeckFor(RetailRunState s)`: the current boss's `championDecks` entry with the
  current round's `DeckRule` and `StableSeed.Derive(s.Seed, BossDeckStream, Round(s))`, else `BossDeckOf(CurrentBossRow(s))`
  (LOOT/GIL path unchanged). `BuildPlan`, `RestartsFor` and `Unplayable` use it in place of `BossDeckOf(CurrentBossRow(s))`.

- [ ] **Step 1: Write the failing checks (RT3).** For every champion and seeds 1-200: round 1 has 10 cards, round 2 13
  (Hooktusk 15), all from the low pool, no non-Legendary over 2, no Legendary over 1; round 3 has 17 (Voone, Zul'jin 16),
  no `Round5Only` card, no UNG_829 for Jeklik, no card over its listed count, Voone and Malacrass no duplicate; round 4 28
  / 29 with no `Round5Only`; round 5 30; rounds 6-8 the high list (Zul'jin 31) in every round; the same seed and round
  give the same list; over seeds 1-200 every low-pool card of each champion appears at least once in round 1 or 2; a LOOT
  and a GIL plan's boss deck equal `BossDeckOf` (c-retail-loot / c-retail-gil unchanged).
- [ ] **Step 2-4: Run, implement, run** c-retail-trl, then c-retail-loot and c-retail-gil (`same.sh`: 0 lines).
- [ ] **Step 5: Commit** `feat(adventures): Rumble Run champion decks per round`.

## Chunk 3: Run logic with shrines (one agent; Tasks 5-8)

### Task 5: Shrine runs and the match plan (E4)

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs`
- Test: c-retail-trl guard `RT4`; engine-proof group `rumble-retail` (RR-S) in `tests/engine-proof/RumbleRetailProof.cs`

**Interfaces:**
- `RetailRunState` appends `[XmlAttribute] public string Shrine` (`ShouldSerializeShrine` false when null).
- `internal RetailRunState NewShrineRun(string shrine, long seed)`: the shrine's class row (`NewRun(cls, seed)`), then
  `Deck` = the shrine's starter, `Shrine` = shrine. `NewRun` excludes `Data.Champions[cls]` from every round's
  candidates when `Champions` is non-empty (with no repeats this is a uniform order of the other eight, Q2).
- `internal string BossShrine(RetailRunState s)`: `Data.ShrineAt(Data.ChampionClassOf(CurrentBoss(s)),
  RoundAt(Round(s)).ShrineTier)`; null when the data has no shrines.
- `BuildPlan`: `PlayerShrine = s.Shrine`; `PlayerShrineUpgrades` = the `s.Passives` in `treasurePools["shrineUpgrades"]`;
  `PlayerShrineCopies = DungeonRunShrines.Copies(upgrades)`; `PlayerTreasures` = the other passives;
  `Shared.ApplyBossFields(boss, plan, BossDeckFor(s), BossShrine(s), true, s.Hero ?? row.Hero)`. LOOT and GIL plans are
  unchanged (no shrine, no upgrades).
- `Unplayable` also fails a shrine run whose shrine is unknown or unscripted, and checks `BossShrine` resolves.

- [ ] **Step 1: Write the failing checks.** RT4.1 `NewShrineRun` per shrine (27): class, hero `TRLA_209h_<Class>`, power,
  starter in order, `Shrine`; RT4.2 eight distinct bosses, never the shrine class's champion (seeds 1-200); RT4.3 every
  champion of the other eight appears in round 8 for some seed and in round 1 for some seed; RT4.4 `HeroHealth` 20..55 for
  Wins 0..7; RT4.5 `BossHealth` 10 x round; RT4.6 `BossManaBonus` 1 in round 7, 2 in round 8, else 0; RT4.7 `BossShrine`
  low / med / high of the boss's class by round; RT4.8 plan fields: `PlayerShrine`, `BossShrine`, `NoCoin`, deck =
  `BossDeckFor`, `PlayerHeroHealth`; RT4.9 a run holding TRLA_804 has `PlayerShrineCopies` 2 and TRLA_804 only in
  `PlayerShrineUpgrades`; RT4.10 a run holding TRLA_805 has it in `PlayerShrineUpgrades`, `PlayerTreasures` empty; RT4.11
  store round trip of a shrine run; a LOOT and a GIL run's saved XML has no `Shrine` attribute. Engine-proof RR-S1 a
  retail plan's game has both shrines on the board after the mulligans (engine timing, Open O2); RR-S2 the boss's shrine
  destroyed goes dormant and returns after 3 turns; RR-S3 TRLA_805 makes the player's revive 2 turns; RR-S4 TRLA_804 starts
  two player shrines; RR-S5 the boss's first-turn Mana in rounds 7 and 8 is 2 and 3, and nobody holds The Coin.
- [ ] **Step 2-4: Run, implement, run** c-retail-trl, engine-proof, c-retail-loot and c-retail-gil (0 differing lines).
- [ ] **Step 5: Commit** `feat(adventures): Rumble Run shrine runs and match plans`.

[LIVE] Both shrines on the board in a run fight and the boss's shrine dormant / returning (live item 5); the shrine landing
after the mulligan (Open O2).

### Task 6: Bundles, companions, the shrine passive and the tie retry (E4)

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs` (only where a check fails: the existing `DrawTreasures`, `DrawLoot`,
  `PickTreasure`, `PickLoot` and the tie branch of `RecordOutcome` are expected to carry it)
- Test: c-retail-trl guard `RT5`

**Interfaces:**
- Consumes: Task 2's picks, pools and loot; Task 4's `BossDeckFor`; Task 5's `NewShrineRun`.
- No new member expected. A `"card": true` companion joins `Deck` (deck cap max(40, size)); a shrine upgrade joins
  `Passives`.

- [ ] **Step 1: Write the failing checks.** RT5.1 after wins 1-7 a loot pick opens, none after 8; RT5.2 three distinct
  buckets of the run class, never a Shaman empty bucket, three cards each, duplicates possible (some seed in 1-200);
  RT5.3 the synergy weighting is the DR reading (as RL3.32); RT5.4 after wins 2 and 4 a treasure offer of three distinct
  companions of the run class (never another class's, seeds 1-50); RT5.5 a companion taken after round 2 can be offered
  again after round 4 (some seed in 1-200); RT5.6 taking it twice puts two copies in the deck; RT5.7 after win 6 three
  distinct of TRLA_801-809, each of the nine offered for some seed; RT5.8 picking one adds it to `Passives` (Task 5 routes
  it); RT5.9 no other treasure or passive pick exists; RT5.10 a tie leaves Wins, Health, boss, `BossDeckFor` and
  `BossShrine` unchanged, phase PreMatch, no crown or count; RT5.11 a tie in round 3 then a restart (store round trip)
  then `BuildPlan` gives the same boss deck card for card; RT5.12 ten ties in a row are all retries; RT5.13 a concede and
  a loss end the run with `LostTo` the boss.
- [ ] **Step 2-4: Run, implement, run** c-retail-trl, c-retail-loot and c-retail-gil (0 differing lines).
- [ ] **Step 5: Commit** `feat(adventures): Rumble Run picks and the tie retry`.

### Task 7: Progress, shrine offers and the card back (E4)

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs` (the offer draw), `plugin/DungeonRun/Retail/RetailProgress.cs`
- Modify: `tests/progression/AdventureRewardChecks.cs`
- Test: c-retail-trl guard `RT6`

**Interfaces:**
- `internal const long ShrineStream = 6`.
- `internal static List<string> ShrineOfferFor(RetailAdventureData d, RetailRunState last, long seed)`: `last` lost (or
  conceded) -> [last.Shrine, a uniform shrine of a class that is neither, the shrine of `last.LostTo`'s class at the tier
  of the round it was lost in]; otherwise three shrines drawn one by one, each uniform over the shrines whose class is not
  yet in the offer. Empty when `d.ShrineOffer` is null.
- `RetailProgress` appends `public List<string> ShrineOffer` and `public int ShrineChosen` (0 none, else index + 1), with
  `ShouldSerialize*` false at their defaults.
- `RetailProgressRules.RecordRunEnd` (shrine adventure) sets `p.ShrineOffer = ShrineOfferFor(d, s, s.Seed)` (seed through
  `ShrineStream`) and `ShrineChosen = 0`.
- `RetailProgressRules.EnsureShrineOffer(RetailAdventureData d, RetailProgress p, long seed)`: draws the random offer when
  `p.ShrineOffer` is empty (first run, trashed run); `ChooseShrine(RetailProgress p, int index)` sets `ShrineChosen`;
  `ChosenShrine(RetailProgress p)` returns the id or null. `NewShrineRun` callers clear `ShrineOffer` and `ShrineChosen`.
- The card back: condition `run-won` grants 153 once (`CardBackGranted`); crowns and run / boss wins under the shrine class.

- [ ] **Step 1: Write the failing checks.** RT6.1 the first offer: three shrines of three classes; over seeds 1-500 every
  one of the 27 appears; RT6.2 after a loss in round 4 to a Rogue champion with a Druid shrine: [the Druid shrine, a third
  class's shrine, Treasure from Below TRLA_186]; RT6.3 after a round-7 loss: the lost-to shrine is the high one; RT6.4 the
  third shrine's class differs from both (seeds 1-200); RT6.5 after a won run: a random offer, not the loss shape; RT6.6 a
  store round trip keeps the offer and the chosen index; a trashed run (M5 path) leaves the offer empty and
  `EnsureShrineOffer` draws a random one; RT6.7 a won run gives the shrine class one crown and RunWins 1, the totals add
  up; RT6.8 the first won run grants 153 once, a second won run nothing, a lost run nothing; RT6.9 progression: a profile
  owning 153 from the ladder reward gets `GrantAdventureCardBack("TRL", "rumble-runner", 153)` -> receipt written once,
  reload succeeds, 153 owned once.
- [ ] **Step 2-4: Run, implement, run** c-retail-trl, c-retail-loot and c-retail-gil (0 lines), `hrun python3 tests/run.py
  --suite progression`.
- [ ] **Step 5: Commit** `feat(adventures): Rumble Run shrine offers, crowns and the Rumble Runner card back`.

### Task 8: Whole runs with the fair AI

**Files:**
- Create: `verify/suites/adv/c-retail-trl-run/RetailTrlRun.csproj` (RetailGilRun.csproj's items; links, not copies),
  `verify/suites/adv/c-retail-trl-run/Program.cs`
- Modify: `verify/lib/suites.sh` (`BUILD_LIST` only)

- [ ] **Step 1: Write the harness** as c-retail-gil-run: `MODE=runs N` per shrine (SHRINES=id,... narrows; offer 0, then
  the next offer in turn), `MODE=decks` (every champion's deck of every round rule against each class's first shrine
  starter once), `MODE=ties` (a fight forced to a tie is retried with the same boss deck). Final line
  `RETAIL_RUN faults=<n> fallbacks=<n> failed=<n>`; per fight it checks Health 20 +5, boss Health 10 x round, both
  shrines present at the first player turn, no Coin.
- [ ] **Step 2: Run** the build, then `MODE=runs N=1`, `MODE=decks`, `MODE=ties` from its folder. Expect
  `faults=0 fallbacks=0 failed=0` and at least one run past round 3.
- [ ] **Step 3: Commit** `test(adventures): whole retail Rumble Runs with the fair AI`.

## Chunk 4: The driver (one agent; Tasks 9-11)

### Task 9: TRL client map

**Files:**
- Create: `docs/superpowers/specs/2026-12-05-rumble-run-retail-client-map.md` (decompiled sources stay in `$S/trl/dec/`,
  from `$S/dr/dec/full` plus what is missing, with `$S/spike/tools/ilspycmd`)

- [ ] **Step 1: Write the map**, each fact a member signature with its IL offsets, as the LOOT and GIL maps:
  - §A the chooser's Rastakhan's Rumble entry (432, row 1168): its one mode, the lock text "Requires unlocking every
    class." and what it reads; wing 1662 `requiredEvent` 10000949 and the guest heroes' `unlockEvent` 164;
  - §B the no-run flow: `SetPlaymatStateForShrineSelection` (PlayMatState and OptionType SHRINE_TREASURE), what it reads
    from SHRINE_OPTIONS and PLAYER_CHOSEN_SHRINE, `GetDefaultStartingShrineOptions_TRL` (only without the key),
    `OnRewardOptionSelected` for a shrine (what it saves, whether a second pick is possible), `SetUpDeckListFromShrine`,
    `UpdateHeroDataFromClass`; whether SHRINE_OPTIONS / PLAYER_CHOSEN_SHRINE must stay set during a run for the deck list
    and portrait;
  - §C `OnPlayButtonPress` with `dungeonCrawlSkipHeroSelect` 1: the branch to `QueueForGame`, where `PlayPressed` sees it;
  - §D the active-run keys the TRL playmat reads beyond LOOT's (DECK_CLASS / PLAYER_SELECTED_HERO_CLASS for Rikkar's
    class, whether DECK_CARD_LIST holds the shrine card), BOSS_LOST_TO at run end;
  - §E crowns: `SetUpBossKillCounter` (ALL_CLASSES totals with skip-hero-select) and `HasCompletedAdventureWithAllClasses`
    over the nine Rikkar guest heroes;
  - §F companions and passives in TREASURE_OPTION (a card id vs a treasure), the order after rounds 2 and 4 (companion and
    bundle);
  - §G `Card_DungeonCrawl_Boss_Trl` and card back 153; §H TRL_DUNGEON_HAS_SEEN_* flags kept as client marks; mission
    events (E6) not emitted.
- [ ] **Step 2: Commit** `docs(adventures): client map for the retail Rumble Run driver`.

### Task 10: TRL save-key projection and driver decisions

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailKeys.cs`
- Test: c-retail-trl guard `RT7`

**Interfaces:**
- `RetailKeys.ShrineOptions = Prefix + "SHRINE_OPTIONS"`, `ChosenShrine = Prefix + "PLAYER_CHOSEN_SHRINE"`, `PickShrine =
  "shrine"`. `RetailKeys.Server(rules, run, progress, dbId)` unchanged in signature: for a shrine adventure with no
  active run it writes `ShrineOptions` (the offer's dbIds) and `ChosenShrine`; with a run, what TRL map §B/§D name (class,
  power, deck with or without the shrine card, Health, options); at run end BOSS_LOST_TO as today.
- `PickFromWrite` maps `ChosenShrine` to `PickShrine`. `RetailDriverRules.KeepServerWrite` keeps `ChosenShrine`.
- `RetailDriverRules.PlayWithoutRun(RetailAdventureData d, int shrineChosen)` -> "client" (no shrines: LOOT, GIL),
  "start" (shrines and a chosen shrine), "ignore" (shrines, none chosen).
- `RetailDriverRules.EntrySubscene(d, mode, run)`: TRL returns DUNGEON_CRAWL (never ADVENTURER_PICKER, although its
  classes have guest heroes).

- [ ] **Step 1: Write the failing checks.** RT7.1 no run: the three dbIds in offer order and chosen 0; RT7.2 after a pick
  chosen = index + 1; RT7.3 an active round-3 run with a bundle and a companion offer: the keys of TRL map §D with the
  data's values (HERO_HEALTH 30, NEXT_BOSS_HEALTH 30); RT7.4 an ended lost run: BOSS_LOST_TO, and the next offer's shape;
  RT7.5 `PlayWithoutRun` table; RT7.6 `EntrySubscene` for TRL; RT7.7 every LOOT and GIL case still passes (c-retail-loot,
  c-retail-gil: 0 differing lines).
- [ ] **Step 2-4: Run, implement, run.**
- [ ] **Step 5: Commit** `feat(adventures): Rumble Run save-key projection and driver decisions`.

### Task 11: Runtime, driver and chooser for TRL (E5)

**Files:**
- Modify: `plugin/RetailAdventureRuntime.cs` (`["TRL"] = "SoloStone.Retail.trl-v1.json"`; `Pick` with `PickShrine` and no
  active run calls `ChooseShrine`; `EnsureShrineOffer` before the no-run keys are written; `StartFight` with no run and a
  chosen shrine calls `NewShrineRun` then starts round 1; on the run-won grant, `Profile.GrantAdventureCardBack("TRL",
  RewardKey(run), 153)`; validator errors make TRL unavailable with reasons)
- Modify: `plugin/NativeAdventureDriver.cs`: `RewardPicked` accepts `OptionType.SHRINE_TREASURE` as `PickShrine` (TRL map
  §B) **[LIVE]**; `PlayPressed` with no run follows `PlayWithoutRun` ("start" -> `Fight(reenterOnRefusal: true)`, "ignore"
  -> logged, false) **[LIVE]**; `BlockServerGame` still refuses `QueueForGame` **[LIVE]**; wing 1662 ownership and event
  10000949 through the existing `wingAnswers` path (the classes' guest heroes) **[LIVE]**; the boss card frame and card back
  153 come from row 1168 **[LIVE]**; any member Task 9 adds is patched in its session gate
- Modify: `plugin/NativeAdventureChooser.cs` (Rastakhan's Rumble listed when `Rules("TRL") != null`; its lock is the
  client's own gate, Q7) **[LIVE]**
- Modify: `plugin/client-bindings.txt` for every newly patched member (interim, as 3.9)

- [ ] **Step 1: Implement** per TRL map §A-§H, each hook in its session gate with the try/catch rule.
- [ ] **Step 2: Run** `hrun bash $S/dr/plugin-check.sh $W`. Expect 0 errors, the base's warning count, Mono guard PASS. Run
  `hrun python3 tests/run.py --suite native-bindings-logic`. Expect pass.
- [ ] **Step 3: Commit** `feat(adventures): retail Rumble Run on the shared driver`.

## Task 12: Close-out (the orchestrator, after the four chunks)

- [ ] **Step 1: Full suites, once**, logs in `$S/trl/final-*.log`: `python3 tests/run.py --ci`; `bash
  verify/bin/build-all.sh`; `bash verify/bin/runs.sh 1 all` and `bash verify/bin/same.sh` (every entry equal to the base's
  output except lines listed for Open O4 and 3.8's open drift); `bash verify/bin/bp.sh` for the Rumble modes (enc01, enc13a, enc13b,
  enc13-seeds, shrine07); Task 8's harness with `N=3`; `bash $S/dr/plugin-check.sh $W`; the release scan of AGENTS.md. Ask the owner
  before the hours-long `final.sh` set.
- [ ] **Step 2: One review** of the branch diff with superpowers:requesting-code-review on the most capable model, against
  the spec, the rulings, the Global Constraints and the Review Focus.
- [ ] **Step 3: One fix batch**; rerun only the checks the fixes touch; commit `fix(adventures): review findings`.
- [ ] **Step 4: Handoff** section 3.10 "Retail Rumble Run" in HANDOFF.md: open items, provisional entries, Open O4 lines,
  baselines to record (c-retail-trl as a new entry), the client-tier suites not run here (native-match with R7,
  native-bindings, engine-proof-client), known deviations (HUB hop, shrine after the mulligan if O2 stands). E7: correct
  HANDOFF 3.1's table row 13: TRLA_065p Steady Throw is scripted (`DungeonRunEncounters.F13.cs`). Commit
  `docs(handoff): retail Rumble Run close-out (3.10)`.
- [ ] **Step 5: Push** `feat/retail-rumble-run` to the private repository; copy the two DLLs to `$S/trl/live/` and write
  `$S/trl/how-to-test.md` from the list below.

## Owner's live-test steps

`SoloStone.exe dev-update <folder>` with `SoloStone.Plugin.dll` and `SabberStoneCore.dll` from the Installer build; start
with `UnlockEverything` off; send back every `RETAIL_ADVENTURE` line. On a PC with the client also run `python
tests/run.py --client <Hearthstone folder>` (native-match R7, native-bindings, engine-proof-client).

1. Modes -> Solo Adventures lists Rastakhan's Rumble; on a fresh profile the client's gate ("Requires unlocking every
   class.") may read locked: note it, retry with `UnlockEverything` on. Back and Escape return to the HUB; Dungeon Run and
   Monster Hunt still work as before.
2. With no run: the playmat shows "Choose a shrine" with three shrines of three classes (never the client's fallback
   Krag'wa's Grace / Shirvallah's Vengeance / Pirate's Mark unless drawn); a pick switches the portrait to Rikkar of that
   class and the deck list to the 10 cards plus the shrine; a restart before Play shows the same three and the same pick.
3. Play after the pick: a local match against round 1's champion (10 Health, the Trl boss card frame, card back 153); no
   class tray, no guest-hero picker, no server game (`tried to queue a server game` is a failure). Play with no pick does
   nothing.
4. In the match: the player goes first, nobody holds The Coin, Rikkar at 20; both shrines on the board (they land after the
   mulligan here: Open O2); a destroyed shrine goes dormant and returns after 3 turns.
5. Boss companions (teammates), Weaponized Zombie, Prince Keleseth, Gral and Zul'jin's Secret Plan play on the boss side as
   cards the client shows correctly.
6. After each win: Health +5, the next champion at 10 x round with its tier's shrine; a bundle pick after rounds 1-7, a
   companion pick after 2 and 4, a passive pick after 6; each choice lands in the deck list once (twice for a companion
   taken twice); rounds 7 and 8 show the boss with 2 and 3 Mana on its first turn.
7. A tie: the playmat offers the same boss again with the same Health; Play replays the round.
8. A lost run: the run-end screen; the next visit offers the shrine you played, a third class's shrine and the shrine you
   lost to.
9. A won run: the shrine class's crown and the kill counter; the Rumble Runner card back popup once (also if you owned it
   from the ladder: no error, no duplicate); a second won run grants nothing; the next offer is random.
10. A restart mid-run (playmat, open offer, mid-match): same round, boss, boss deck, shrine, Health and offers.
11. Fan-made modes still opens the combined picker; `dungeon-run.xml` is untouched by retail play.

## Open

- O1 Draw readings of Q3 (provisional `championDecks.draw`): rounds 1-2 pick one card at a time uniformly among the pool
  cards still under their copy limit; round 3 takes 17 (16) copies uniformly without replacement from the eligible
  copies. Q3 fixes the eligible set and the limits, not the draw; confirm.
- O2 Shrine timing: the engine puts both shrines on the board after both mulligans (the combined mode's adaptation,
  `run-v1.json` starter notes); retail shows them during the mulligan. Accept as a known deviation, or ask for the
  mulligan-time shrine (engine and transport work, not in this plan).
- O3 Loot weighting: the DR Q8 reading (bucket weight 1 + distinct pool cards already in the deck) applied to Rumble Run
  (Q5 "as DR Q8"); still provisional for all three adventures.
- O4 Verify or golden lines that change only because Task 3 fixed a boss-seat script of a shared Rumble card: re-record
  their baselines? Owner's yes needed; Task 12 lists the lines (none expected).
- O5 Tie retry's deal: the plan keeps the round's match seed (today's restage), so the retried game deals the same
  opening; Q1 says "the same boss, round, decks and Health" and nothing about the shuffle. Confirm, or reshuffle.
