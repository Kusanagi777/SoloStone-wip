# Retail Dungeon Run (Kobolds & Catacombs) on the client's own screens: shared driver + Dungeon Run (steps 0-1) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The owner opens Dungeon Run (AdventureDbId 414, LOOT, mode DUNGEON_CRAWL 5) from the client's Solo Adventures
screen and plays it as retail: class select (9 classes), the class starter and Hero Power, real local matches against
each round's boss with the fair AI, the 15 +5 Health curve, passive, treasure and loot picks on the native playmat, loss
and run end, crowns, the Candle King card back. Run and progress survive a restart, an owner switch unlocks everything,
and the combined mode is unchanged.

**Architecture:**
- Pure rules, data and saves live in `plugin/DungeonRun/Retail/` (no client, Unity or `LocalProfile` types): the
  adventure's data file and loader, the run rules (`RetailRun`, which builds a `RunMatchPlan`), progress, the sidecar
  save, and the projection of run and progress onto the client's save keys. A new verify suite tests them headlessly.
- One shared client driver, `plugin/NativeAdventureDriver.cs`, generalises the proven spike: it answers the active
  adventure's two save keys in the client's memory cache only, hooks the playmat's picks and Play, and re-enters the
  playmat after each match. `plugin/NativeAdventureChooser.cs` opens the client's Solo Adventures chooser from the HUB.
- Fights reuse the combined mode's staging (`LocalLadder` -> `ClientBridge.PrepareRunMatch` -> `NativeMatch`). Boss
  encounter fields come from one shared helper extracted from `DungeonRun.ApplyEncounter`, so retail and combined fights
  read the same encounter code.

**Tech Stack:** C# (net48 plugin, LangVersion latest; net10 verify suites and tests), Harmony patches by reflection,
SabberStoneCore engine, XmlSerializer sidecar saves, JSON data.

**Spec:** `docs/superpowers/specs/2026-12-04-retail-solo-adventures-design.md`: sections 2, 3, 5.1-5.4, the "Dungeon Run"
row of 6, the content rules of 6, 7, and order-of-work steps 0-1. Combined mode's move onto the driver (step 2) is not in
this plan. Task 1 writes a client-map addendum, `docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md`
(below "map §X"). It is binding for every client member the later tasks name. Research input:
`$S/adv/dr-research.md` (step 0) and `$S/adv/retail-structure.md`.
The spike `/home/user/wt/spike/plugin/SpikeNativeLoot.cs` is the proven pattern (save keys, hooks, playmat states; its
header lists the settled facts). It stays a throwaway: nothing of branch `spike/native-loot` is merged.

## Global Constraints

- Shorthand used below: `S=/tmp/claude-0/-home-user-SoloStone-wip/17cd0c92-5ca0-5f23-99aa-03b6556206e0/scratchpad`,
  `W=` the execution worktree (branch `feat/retail-dungeon-run` from `wip/dev-update` at 144fb9b, made with
  superpowers:using-git-worktrees). `hrun <cmd>` means `HRUN_WAIT=86400 bash $S/hrun.sh <cmd>`. **Every** build and test
  runs through it.
- Owner's rule: copy retail's **final patched** state. Never invent a rule, pool, deck, value or reward. A value no source
  settles is an owner question, answered by the owner's ruling. Every data value names its source (wiki page, Blizzard
  article, client row or owner ruling).
- Never write the client's retail save data. The adventure's keys (LOOT: server `ADVENTURE_DATA_SERVER_LOOT` 24, client
  `ADVENTURE_DATA_CLIENT_LOOT` 42) are answered only in the client's memory cache (`GameSaveDataManager.SaveSubkeyToLocalCache`),
  only while a driver session is on its path. They are cleared when the session ends and mirrored into SoloStone's own
  sidecar. Every other key request is refused exactly as today.
- Combined mode unchanged: its rules, saves (`dungeon-run.xml`), data files (`data/dungeon-run/*.json`), verify baselines and
  `tests/goldens` stay byte-identical. Goldens and baselines are never re-recorded to hide a change. Fan-made modes keeps
  opening `NativeDungeonRunPicker`.
- `plugin/DungeonRun/**` (including `Retail/`) references no client, Unity, `LocalProfile` or `LocalCardCatalog` type,
  because verify suites compile it alone. Client facts come in as data or delegates.
- Client-facing code compiles here against the owner's references, `-p:GameReferences=$S/refs/game
  -p:BepInExReferences=$S/refs/bepinex`. Never copy those DLLs into the repository (not even into the gitignored
  `references/`). It must pass the Mono guard (`$S/dr/plugin-check.sh`, Task 1). The warning count stays at Task 1's
  baseline count.
- Every client hook acts only inside its own session:
  - first line `if (!<session on path>) return true;`;
  - the body is in try/catch, and the catch calls the session's `Abort(reason)`, which falls back to the HUB;
  - nothing throws into Harmony.
- Retail randomness comes from the run seed through `StableSeed` (`plugin/StableSeed.cs`), never from `System.Random`
  or a clock. Offers are drawn once and stored in the run, so a restart shows the same offer.
- Design-pinned Dungeon Run values:
  - 9 classes: no Demon Hunter, no Death Knight;
  - one fixed 10-card starter per class and the class Hero Power;
  - 8 rounds drawn from the 48 LOOT bosses;
  - hero Health 15, +5 per win;
  - passives after rounds 1 and 5, treasures after rounds 3 and 7;
  - the final boss starts with 2 extra Mana;
  - a loss ends the run;
  - a crown per class, and the Candle King card back for winning with all nine classes.

  The client sides of these values are AdventureData 1158 and boss card back 119.
- The owner tests live through `SoloStone.exe dev-update <folder>` with exactly `SoloStone.Plugin.dll` and
  `SabberStoneCore.dll` from the Installer build (docs/BUILDING.md "Faster testing: dev-update").
- Commits: Conventional Commits. Each message ends with exactly these two lines:

  ```text
  Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_01A6qc8SzXiLmfi7XzK8BxBs
  ```

  No model names anywhere else. Files are LF with no BOM. `git add` takes explicit pathspecs only. Never commit client
  dumps, decompiled client code or DLLs.
- Lean execution (owner's working style):
  - one implementer per task;
  - only the narrow check named in the task while working;
  - full suites, one review and one fix batch at the end (Task 13);
  - logs go to `$S/dr/*.log` and are read only on failure.
- Driver log lines are `LogWarning` prefixed `RETAIL_ADVENTURE`.

## Review Focus

1. A restart or crash at any point (mid-match, on the HUB hop, with an offer open):
   - the run resumes at the same round's pre-match with the same boss, deck and Health;
   - an open offer shows the same three options, not re-rolled;
   - nothing is granted twice.

   Tests: Task 6 RL4 store round trip with pending offers and InMatch resume; Task 10 restage on a pending flagged fight.
2. Back, Escape, a profile switch or a failed scene load while the driver is on its path:
   - the player lands at the HUB with the run intact;
   - the LOOT keys are cleared from the client cache;
   - no back-navigation handler leaks;
   - the next entry works.

   Tests: Task 7 RL5 `RetailDriverRules.OnAbort`/`OnProfileChanged` table; Task 11 build check plus the live script items.
3. A boss, card, treasure or bucket the owner's newer client does not know: the adventure is refused with the reason
   logged and shown as unavailable on the chooser, never a broken match or an empty playmat (Task 2 RL1 validator
   errors; Task 10 availability check).
4. A combined run and a retail run in progress at the same time:
   - each fight returns to its own screens (a retail fight never opens the combined run hub, and the reverse);
   - Fan-made modes still opens the combined picker;
   - `dungeon-run.xml` is untouched by retail play.

   Tests: Task 10 RL6 routing table and a byte check of `dungeon-run.xml`.
5. The Candle King is granted exactly once:
   - it is granted on the ninth distinct class's run win, never by the unlock switch, never again on a later win;
   - the profile with it still validates after a reload.

   Tests: Task 6 RL4 and Task 9 progression checks.

---

## File structure

| File | Responsibility | Task |
|---|---|---|
| `docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md` | client members and key facts the driver relies on (addendum) | 1 |
| `data/retail-adventures/loot-v1.json` | Dungeon Run run definition with sources | 2, 3 |
| `plugin/DungeonRun/Retail/RetailAdventureData.cs` | data model + parser (+ `buckets.json` Dungeon Run block) | 2 |
| `plugin/DungeonRun/Retail/RetailAdventureValidator.cs` | load-time checks against encounters and the client | 2 |
| `plugin/DungeonRun/DungeonRun.BossFields.cs` | encounter fields shared by combined and retail plans | 4 |
| `plugin/DungeonRun/Retail/RetailRun.cs` | run state + rules + `BuildPlan` | 5 |
| `plugin/DungeonRun/Retail/RetailProgress.cs` | crowns, counters, rewards, owed, gates | 6 |
| `plugin/DungeonRun/Retail/RetailAdventureStore.cs` | `retail-adventures.xml` sidecar per profile | 6 |
| `plugin/DungeonRun/Retail/RetailKeys.cs` | run/progress -> save-key values; client writes -> picks; driver decisions | 7 |
| `verify/suites/adv/c-retail-loot/` | pure checks RL1-RL6 | 2, 5, 6, 7, 10 |
| `verify/suites/adv/c-retail-loot-run/` | whole runs with the fair AI on both sides | 8 |
| `plugin/LocalProfile.cs`, `plugin/LocalShop.cs` | adventure card-back grant receipt | 9 |
| `plugin/RetailAdventureRuntime.cs` | data load, save, run API, fight staging and routing | 10 |
| `plugin/LocalLadder.cs`, `plugin/ClientBridge.cs`, `plugin/NativeMatch.cs` | retail fight staging, boss card back | 10 |
| `plugin/NativeAdventureDriver.cs` | shared native dungeon-crawl driver | 11 |
| `plugin/NativeAdventureChooser.cs` | Solo Adventures entry from the HUB | 12 |
| `plugin/NativeUIProbe.cs`, `plugin/NativeHomeUI.cs`, `plugin/NativeHiddenEntries.cs`, `plugin/OfflineProbe.cs` | wiring, Modes face, switch | 11, 12 |

---

### Task 1: Client map and the plugin check script

**Files:**
- Create: `docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md`
- Create (not committed): `$S/dr/plugin-check.sh`; decompiled sources in `$S/dr/dec/`

**Interfaces:**
- Produces: map §A-§H (below), cited by Tasks 7, 10, 11 and 12; `bash $S/dr/plugin-check.sh <worktree>` prints
  `PLUGIN 0 errors <n> warnings` and the guard's pass line, or exits non-zero.

- [ ] **Step 1: Write `$S/dr/plugin-check.sh`.** It runs four commands from `$1` and writes logs to `$S/dr/build/*.log`:
  - the Installer build: `dotnet build plugin/OfflineProbe.csproj -c Debug -p:EngineSource=true -p:Installer=true
    -p:NuGetAudit=false -p:GameReferences=$S/refs/game -p:BepInExReferences=$S/refs/bepinex --artifacts-path
    $S/dr/build/inst`;
  - the default build: the same command without `-p:Installer=true`, with `--artifacts-path $S/dr/build/default`;
  - once only: `dotnet build installer/SoloStone.Launcher.Tests -c Release --artifacts-path $S/dr/build/launcher`;
  - the guard: `dotnet <launcher>/SoloStone.Launcher.Tests.dll tool mono-guard <inst>/SoloStone.Plugin.dll
    <default>/HSNativeUIProbe.dll installer/mono-assumed.txt $S/refs`, which is the `installer/stage.py:183` call.
- [ ] **Step 2: Run** `hrun bash $S/dr/plugin-check.sh $W` on the untouched branch. Expect 0 errors and the guard passing.
  Record the warning count as the baseline in the map's header.
- [ ] **Step 3: Decompile.** Run `$S/spike/tools/ilspycmd` on `$S/refs/game/Assembly-CSharp.dll` into `$S/dr/dec/`. Start
  from the spike's `$S/spike/dec/` and cover these types: Box and Hub (the Modes button route), the Solo Adventures
  chooser types (whatever `AdventureConfig.SubSceneGoBack`/`GetSubSceneFromMode` name for the CHOOSER subscene), AdventureConfig,
  AdventureDungeonCrawlDisplay, AdventureDungeonCrawlPlayMat, DeckPickerTrayDisplay, GameModeUtils, DungeonCrawlUtil,
  AdventureUtils and the full `GameSaveKeySubkeyId` enum.
- [ ] **Step 4: Write the map.** Each fact is a member signature plus the IL offsets it rests on.
  - §A Entry: how the HUB's Modes press (`Box.m_GameModesButton`, `Box.OnModesButtonPressed`,
    `Hub.HandleGameModesButtonPressed`) reaches the Solo Adventures chooser. Then:
    - where the chooser lists adventures and what `ShouldDisplayAdventure` gates;
    - the Dungeon Run lock: the `GameModeUtils.HasUnlockedAllDefaultHeroes` check and its "Requires unlocking every
      class" text;
    - the calls the chooser makes when Dungeon Run is chosen (adventure, mode, subscene).
  - §B The no-run flow: `GetSubSceneFromMode(LOOT, DUNGEON_CRAWL)` with `IS_RUN_ACTIVE` 0. Also:
    - whether the playmat or the class tray comes first;
    - the class tray's Choose member and the subkey it writes;
    - how `CLASS_EXCLUSIONS` hides Demon Hunter and Death Knight;
    - where `OnPlayButtonPress` would queue a server game.
  - §C Run end: the keys and members behind a loss (`DUNGEON_CRAWL_BOSS_LOST_TO` 100) and a cleared run (the banner
    "Dungeon cleared with {0}!"). Also what ends `IS_RUN_ACTIVE`, and the flag the client writes when the end screen is
    dismissed (`DUNGEON_CRAWL_HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE` 168?).
  - §D Crowns and counters: which of `DUNGEON_CRAWL_<CLASS>_RUN_WINS`/`_BOSS_WINS` (82-99) and
    `DUNGEON_CRAWL_ALL_CLASSES_TOTAL_*` (248, 249) the class tray and playmat read, from which key.
  - §E Held passives and active treasures on the playmat: `DECK_CARD_LIST` 14, `LOOT_HISTORY` 80 and
    `CARDS_ADDED_TO_DECK_MAP` 135.
  - §F Every subkey the client writes during a visit, on both keys, sorted into kept and denied.
  - §G Where `AdventureData.BossCardBack` is read, and how a run fight's opponent card back is set
    (`plugin/NativeMatch.cs:6216`).
  - §H Anything a screen needs that no save key answers, such as a server message. Each such item is listed as an owner
    flag, not as code.
- [ ] **Step 5: Commit** `docs(adventures): client map for the retail Dungeon Run driver`.

### Task 2: The Dungeon Run data file and its loader

Starts when `$S/adv/dr-research.md` exists. Its "Owner questions" go to the owner in one batch now; rulings that arrive
later are folded in by editing the file (RL1 pins the count of open questions).

**Files:**
- Create: `data/retail-adventures/loot-v1.json`
- Create: `plugin/DungeonRun/Retail/RetailAdventureData.cs`, `plugin/DungeonRun/Retail/RetailAdventureValidator.cs`
- Create: `verify/suites/adv/c-retail-loot/RetailLoot.csproj`, which is Sched9.csproj's item list plus
  `plugin/DungeonRun/Retail/*.cs`; `AssemblyName` is `RetailLoot`.
- Create: `verify/suites/adv/c-retail-loot/Program.cs`
- Modify: `verify/lib/suites.sh` (add `adv/c-retail-loot` to `BUILD_LIST` and `RUN_LIST`)
- Modify: `plugin/OfflineProbe.csproj`:
  - embed `../data/retail-adventures/loot-v1.json` as `SoloStone.Retail.loot-v1.json`;
  - embed `../data/dungeon-run/reference/buckets.json` as `SoloStone.Retail.buckets.json`.

**Data file (`schemaVersion` 1).** It has these keys. Every value object carries `"source": "<key into sources>"`.
- Identity: `adventure` ("LOOT"), `adventureDbId` 414, `modeId` 5, `adventureDataId` 1158, `bossCardBack` 119.
- `classes`: the nine rows in the client's order. Each has:
  - `class` (engine CardClass name) and `tagClass` (the client TAG_CLASS number);
  - `hero` (card id) and `power` (card id);
  - `starter` (the 10 card ids, research §3).
- `health`: `{ "start": 15, "perWin": 5 }`.
- `rounds`: eight entries `{ round, pool: [encounter ids from encounters-v1.json], weights?, bossManaBonus }`. Research
  §1 gives the pools and the rare-boss weights; `bossManaBonus` is 2 on round 8 and 0 elsewhere.
- `bossHealth`: `"printed"` (the encounter's level Health) or a per-round list, from research §6.
- `picks`: `[{ afterRound: 1, kind: "passive", pool: "passives" }, { 3, "treasure", "treasures" }, { 5, "passive", ... },
  { 7, "treasure", ... }]`.
- `treasurePools`: `{ passives: [...], treasures: [...] }`, with optional per-id `classes` and `rounds` (research §5).
- `loot`: `{ offers: 3, cardsPerBundle: 3, duplicates: true|false, bucketSource: "buckets.json#Dungeon Run",
  weighting: ..., neutralBuckets: ... }` (research §4).
- `tie`: `"loss"` or `"retry"` (research §6).
- `rewards`:
  - `{ crownPerClass: true, cardBack: { id: <Candle King>, condition: "all-classes-won" } }`;
  - `owed: [{ id, kind: "pack", set, count, condition }]` for research §7 rewards the profile cannot open, excluding
    time-limited ones.
- `bossDecks`: empty until Task 3.
- `provisional`: `[{ path, question }]`. This is only for a gap the research gives a recommended answer for, used until
  the owner rules. A gap with no defensible answer stays out, and the owner's ruling is awaited before this task commits.
- `sources`: a map from key to a URL, `client <table> <row>`, or `owner <date>`.

**Interfaces (all `internal`):**
- `sealed class RetailAdventureData` with these members:
  - fields: `Id`, `AdventureDbId`, `ModeId`, `AdventureDataId`, `BossCardBack`;
  - lists: `List<RetailClass> Classes`, `List<RetailRound> Rounds`, `List<RetailPick> Picks`;
  - `RetailHealth Health`, `string BossHealthRule`;
  - `Dictionary<string, List<RetailTreasureEntry>> TreasurePools`, `RetailLoot Loot`;
  - `List<RetailBucket> Buckets` (`Title`, `Class`, `Members`);
  - `string Tie`, `RetailRewards Rewards`;
  - `Dictionary<string, RetailBossDeck> BossDecks` (`Cards`, `Source`);
  - `List<RetailProvisional> Provisional`, `Dictionary<string, string> Sources`;
  - `static RetailAdventureData Parse(string json, string bucketsJson)`, which throws `InvalidDataException` naming the
    key;
  - `RetailClass FindClass(string cls)`.
- `static class RetailAdventureValidator`: `List<string> Validate(RetailAdventureData d, DungeonRunData shared,
  Func<string, bool> clientKnows)`, one line per error. It checks:
  - every pool id is a LOOT encounter of `shared.Bosses`;
  - the encounter has no flag the retail plan does not carry (`persistentDamage`, a shrine variant or a relay);
  - every card, hero, power and treasure is known to the engine (`Cards.FromId`) and to the client (`clientKnows`);
  - every treasure is in `shared.Treasures` and has `DungeonRunContent`;
  - the buckets resolve;
  - every source key resolves.

- [ ] **Step 1: Write the failing checks** in `Program.cs`, guard `RL1` in c-sched-9's `Check(name, ok, detail)` style.
  The suite loads the shipped data through `VerifyPaths.Data`, and the shared `DungeonRunData` the way
  `verify/suites/p9/c-sched-9/Dump9.cs` (`Sched9.Load`) does.
  - It parses. There are exactly 9 classes, no DEMONHUNTER or DEATHKNIGHT, and every starter has 10 ids.
  - Health is 15 and +5. The picks are exactly [(1,passive),(3,treasure),(5,passive),(7,treasure)]. There are 8 rounds;
    round 8's `bossManaBonus` is 2 and rounds 1-7 are 0.
  - Every pool id is a LOOT encounter. The union of the pools holds exactly the LOOT encounters research §1 places, at
    most the 48.
  - `tie` is "loss" or "retry". Every `source` resolves.
  - `Provisional.Count` equals the number of open questions this file still carries; the count is pinned in the check
    and lowered as rulings land.
  - The buckets are 108: 12 per class, from buckets.json's "Dungeon Run" block.
  - `Validate` with `clientKnows = _ => true` returns no errors.
  - The negative cases, on in-memory copies: a pool naming `loot_99_none` gives an error containing "loot_99_none"; a
    9-card starter gives an error naming the class; an encounter with flag persistentDamage gives an error.
- [ ] **Step 2: Run** `hrun bash verify/bin/builds.sh only adv/c-retail-loot`. Expect a compile failure (no
  `RetailAdventureData`).
- [ ] **Step 3: Write `loot-v1.json`** from dr-research.md sections 1, 3, 4, 5, 6 and 7, with sources. Then implement the
  loader and the validator. Parse with `NpcWorldJson.Parse` and its `Integer`/`Text` helpers, as
  `DungeonRunData.Parse` does (`DungeonRunData.cs:582`). The suite sets `NpcWorldJson.Parser` as `c-sched-9/Dump9.cs:39`
  does.
- [ ] **Step 4: Run** `hrun bash verify/bin/builds.sh only adv/c-retail-loot && hrun bash verify/bin/runs.sh 1 only
  adv/c-retail-loot`. Expect RL1 all passed and 0 failed.
- [ ] **Step 5: Commit** `feat(adventures): Dungeon Run run definition with sources and its loader`. Pathspecs: the data
  file, the two `.cs` files, the suite folder, `suites.sh` and `OfflineProbe.csproj`.

### Task 3: Authentic boss decks and missing cards

Inputs: dr-research.md section 2 (each LOOTA deck as of the final patch, and its diff against encounters-v1.json) and
its "Engine work found". Non-authentic LOOT decks in encounters-v1.json today:
- substituted: `loot_06_blackseed`, `loot_10_graves`, `loot_18_giant_rat`, `loot_29_blackseed`, `loot_44_wee_whelp`,
  `loot_45_bink`, `loot_36_ixlid`, `loot_41_whompwhisker`;
- extended or curated: `loot_42_jari`, `loot_43_jeeru`, `loot_52_vault`, `loot_54_kay`.

Any authentic deck the research finds different is restored too.

**Files:**
- Modify: `data/retail-adventures/loot-v1.json` (`bossDecks`, one entry per restored deck with its source)
- Modify, for each collectible card the engine lacks: follow the procedure in tools/README.md, "Adding cards to a shipped
  meta":
  - wave 11 in `engine/SabberStoneCore/src/CardSets/Client/AddedCards.cs` (`Wave11`, behind `WaveGate`);
  - `facts/generator/violet-hold-2026-09.json` `waves`;
  - the script in a new `Wave11*CardsGen.cs`, following the Wave4/Wave10 layout.
- Modify, for each boss-only LOOTA card: its family file `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunEncounters.F07.cs`,
  `.F08.cs`, `.F09.cs` or `.F01.cs` (the encounter's `family`).
- Test: `tests/engine-proof/CardsWave11Proof.cs` (registered like CardsWave10Proof); c-retail-loot guard `RL2`.

**Interfaces:**
- Produces: `RetailAdventureData.BossDecks[encounterId].Cards`, which `RetailRun.BuildPlan` (Task 5) prefers over the
  encounter's own deck.

- [ ] **Step 1: Write the failing checks.**
  - RL2: every `bossDecks` entry:
    - has a source;
    - names only cards `Cards.FromId` knows and that are `Implemented`;
    - is admitted for a boss (`DungeonRunAdmission.Classify(card, id, AdmitScope.Boss, null, true).Admitted`);
    - passes `FabledRules.DeckErrors` and is 10 to 60 cards (NativeMatch's encounter bound).
  - RL2 also checks that `data/dungeon-run/encounters-v1.json` keeps its SHA-256 from before this task. Pin the value
    from `sha256sum` at the branch base.
  - CardsWave11Proof, one scenario per card, as CardsWave10Proof does:
    - the card plays its retail text;
    - the gate holds it out of every frozen list;
    - no earlier identity key moves.
- [ ] **Step 2: Run** `hrun bash verify/bin/runs.sh 1 only adv/c-retail-loot` (after a build). Expect RL2 to fail on the
  missing decks.
- [ ] **Step 3: Restore the decks and script the cards.** A deck that no source lists goes to the owner as a question.
  Until the ruling, that encounter keeps its encounters-v1 deck and gets a `provisional` entry.
- [ ] **Step 4: Run** `hrun python3 tests/run.py --suite engine-proof` and the c-retail-loot build and run. Expect both
  to pass. Also run `hrun bash verify/bin/runs.sh 1 only p9/c-sched-9 p8f01/c-enc-model && bash verify/bin/same.sh only
  p9/c-sched-9 p8f01/c-enc-model`. Expect "vs baseline: 0 differing lines" (the gate kept combined draws unchanged).
- [ ] **Step 5: Commit** `feat(adventures): retail Dungeon Run boss decks and the cards they need (wave 11)`.

### Task 4: Shared boss encounter fields

**Files:**
- Create: `plugin/DungeonRun/DungeonRun.BossFields.cs`
- Modify: `plugin/DungeonRun/DungeonRun.cs:2128-2216` (`ApplyEncounter` calls the helper; behaviour identical)

**Interfaces:**
- Produces: `internal void ApplyBossFields(DungeonRunBoss boss, RunMatchPlan plan, IReadOnlyList<string> deckCards, string
  shrine, bool catalogAdmission, string ownHeroCard)`. It sets these plan fields:
  - `EncounterId`, `EncounterDeck`, `BossGeneratedSecrets`;
  - `BossDeck` (from `deckCards`), `BossSideboards` (by `boss.Deck`), `BossShrine`;
  - the mirror deck, `Start`, `BossOpeningHandBonus` and `BossForms`;
  - `PlayerHeroCards` (skipping `SkipFor.Contains(ownHeroCard)`).

  These are today's lines 2139-2186 and 2207-2210, in the same order. Persistent damage, variants, relay and global rules
  stay in `ApplyEncounter`.

- [ ] **Step 1: Extract** the helper. `ApplyEncounter` passes `Data.BossDecks[variant?.Deck ?? boss.Deck]`,
  `variant?.Shrine`, `state.IsCatalogRun` and `RunClass(state).HeroCard`.
- [ ] **Step 2: Run** `hrun bash verify/bin/builds.sh only p8f01/c-enc-model p8f01/c-enc-engine p9/c-sched-9
  audit-verify/c-runlayer`, then `runs.sh 1 only` with the same list, then `same.sh only` with the same list. Expect
  "0 differing lines" for each against the baseline.
- [ ] **Step 3: Commit** `refactor(dungeon-run): boss encounter fields as one helper (no behaviour change)`.

### Task 5: Retail run rules

**Files:**
- Create: `plugin/DungeonRun/Retail/RetailRun.cs`
- Test: c-retail-loot guard `RL3`

**Interfaces:**
- `public enum RetailPhase { PreMatch, InMatch, Picks, Won, Lost }`. Members are appended only, because the enum is
  serialized.
- `public sealed class RetailRunState`, XmlSerializer-ready:
  - strings: `Adventure`, `Class`, `Hero`, `Power`, `LostTo`;
  - `long Seed`, `int Wins`, `int Attempt`, `RetailPhase Phase`;
  - `List<string> Deck`, `Passives`, `Treasures`, `Bosses` (8 encounter ids, round order);
  - `RetailOffer PendingTreasure`: `Kind` "passive" or "treasure", and `List<string> Offered`;
  - `List<RetailBundle> PendingLoot`: `Title` (card id) and `List<string> Cards`.
- `internal sealed class RetailRun`, built by `RetailRun(RetailAdventureData data, DungeonRun shared)`:
  - `RetailRunState NewRun(string cls, long seed)`. It throws `ArgumentException` for a class the data lacks.
  - `int HeroHealth(RetailRunState s)` is `Health.Start + Health.PerWin * s.Wins`.
  - `string CurrentBoss(RetailRunState s)` is `s.Bosses[s.Wins]`.
  - `int BossHealth(RetailRunState s)` and `int BossManaBonus(RetailRunState s)`.
  - `RunMatchPlan BuildPlan(RetailRunState s)` (PreMatch only), `void BeginMatch(RetailRunState s)` (PreMatch to InMatch,
    `Attempt++`) and `void Resume(RetailRunState s)` (InMatch to PreMatch).
  - `void RecordOutcome(RetailRunState s, DungeonRunOutcome outcome, RunMatchResult result)`.
  - `void PickTreasure(RetailRunState s, int index)` and `void PickLoot(RetailRunState s, int index)`. Out-of-order picks
    throw `InvalidOperationException`; a bad index throws `ArgumentOutOfRangeException`.
- Seeds come from `StableSeed` with these stream ids: boss draw 1 (component: round), treasure offer 2 (component: wins),
  loot offer 3 (component: wins * 16 + slot).

- [ ] **Step 1: Write the failing checks** (RL3).
  - `NewRun("MAGE", 7)`:
    - Deck equals the data's MAGE starter in order; Power and Hero are the data's;
    - there are 8 bosses, `Bosses[r-1]` is in round r's pool, and all are distinct;
    - the same seed gives the same sequence, and at least one of seeds 1-20 differs.
  - `NewRun("DEMONHUNTER", 7)` throws `ArgumentException`.
  - `HeroHealth` for Wins 0..7 is 15, 20, 25, 30, 35, 40, 45, 50. `BossManaBonus` is 2 at Wins 7 and 0 before.
    `BossHealth` follows the data's `bossHealth` rule for every pool boss.
  - Picks:
    - a win at round 1 gives Phase Picks with `PendingTreasure.Kind == "passive"`: 3 distinct ids from `passives`;
    - the same win gives 3 bundles with distinct titles, each title a bucket label of the run's class (or a neutral
      bucket if the data allows), and the cards are members of that bucket;
    - `PickTreasure(1)` adds `Offered[1]` to Passives;
    - `PickLoot(0)` adds the 3 cards to Deck, and the phase is PreMatch;
    - round 2 offers loot only;
    - round 3 offers kind "treasure": an `Active` treasure (`shared.Data.FindTreasure(id).Active`) adds
      `DungeonRunContent.Get(id).ShellId` to Deck and the id to Treasures;
    - a win at round 8 gives Phase Won with no offers.
  - `PickLoot` before `PickTreasure` throws `InvalidOperationException`; index 3 throws `ArgumentOutOfRangeException`.
  - Outcomes other than a win:
    - a Loss at round 4 gives Phase Lost with `LostTo == Bosses[3]`, and then `BeginMatch` throws;
    - Concede and TurnLimit act as Loss;
    - Tie follows `data.Tie`;
    - Fault gives PreMatch with the same boss.
  - A `RunMatchResult` deck add is applied on a win and ignored on a loss.
  - `BuildPlan`:
    - `PlayerHeroHealth == HeroHealth`, `BossStartManaBonus == BossManaBonus`, `BossHealth == BossHealth(s)`;
    - PlayerDeck ids equal Deck; PlayerTreasures equals Passives;
    - `PlayerHeroPowerId == DungeonRunSetup.PlanPower(Power, Passives)`;
    - BossDeck is the `bossDecks` override when one exists, else the encounter's deck;
    - `EncounterId` is the boss id;
    - `ExcludedGenerated == DungeonRunAdmission.GeneratedRejects(true)` and `PlayerGeneratedSecrets` is true;
    - RunContext holds BossesDefeated == Wins, RunDeckIds == Deck and PlayerClasses == [the class].
- [ ] **Step 2: Run** the c-retail-loot build. Expect a compile failure.
- [ ] **Step 3: Implement.** `BuildPlan` builds the base plan itself, then calls `shared.ApplyBossFields(boss, plan,
  deck, null, true, hero)` (Task 4). Each pick draws without replacement and without ids the run already holds. Treasure
  `classes`/`rounds` restrictions apply.
- [ ] **Step 4: Run** the build and the run. Expect RL1-RL3 to pass.
- [ ] **Step 5: Commit** `feat(adventures): retail Dungeon Run rules (rounds, Health, picks, outcomes, plan)`.

### Task 6: Progress, rewards and the sidecar save

**Files:**
- Create: `plugin/DungeonRun/Retail/RetailProgress.cs`, `plugin/DungeonRun/Retail/RetailAdventureStore.cs`
- Test: c-retail-loot guard `RL4`

**Interfaces:**
- `public sealed class RetailProgress`:
  - `List<string> Crowns`;
  - `List<RetailCount> RunWins` and `List<RetailCount> BossWins`, each `RetailCount` being `Class` and `Count`;
  - `bool CardBackGranted`;
  - `List<RetailOwed> Owed` (`Id`, `Kind`, `Set`, `Count`, `Utc`);
  - `List<RetailKey> ClientKeys` (`Subkey` int, `List<long> Values`), the client's kept writes.
- `internal static class RetailProgressRules`:
  - `void RecordBossWin(RetailProgress p, string cls)`;
  - `IReadOnlyList<RetailGrant> RecordRunEnd(RetailAdventureData d, RetailProgress p, RetailRunState s)`, where
    `RetailGrant` is `Kind` "cardback" or "owed", plus `CardBackId` and `OwedId`;
  - `bool EntryOpen(bool clientGateMet, bool unlockEverything)`.
- `public sealed class RetailAdventureSave`:
  - `const int CurrentVersion = 1`, `int Version`;
  - `List<RetailAdventureRecord> Adventures`, each record being `Adventure`, `int Mode`, `RetailRunState Run` (null when
    there is none) and `RetailProgress Progress`;
  - `RetailAdventureRecord For(string adventure, int mode)`, which creates the record if missing.
- `internal static class RetailAdventureStore`:
  - `const string FileName = "retail-adventures.xml"`;
  - `RetailAdventureSave Load(string profileDirectory)`: a missing file gives an empty save; a newer Version throws
    `InvalidDataException` and leaves the file untouched;
  - `void Save(string dir, RetailAdventureSave s)`: write `.tmp`, then replace, as `DungeonRunStore`;
  - `RetailAdventureSave Clone(RetailAdventureSave s)` and `void Restore(RetailAdventureSave target, RetailAdventureSave
    snapshot)`.

- [ ] **Step 1: Write the failing checks** (RL4).
  - A won MAGE run gives Crowns [MAGE] and RunWins MAGE = 1. A second won MAGE run still gives one crown, with RunWins 2.
    `RecordBossWin` counts per class.
  - Won runs by the nine classes in turn: the ninth `RecordRunEnd` returns exactly one cardback grant with the data's
    id, and `CardBackGranted` is set. A tenth win returns none.
  - `EntryOpen(false, true)` is true; `EntryOpen(false, false)` is false. The switch changes no progress field.
  - A data copy with one owed reward: the qualifying run end records it once, and a repeat does not.
  - Store round trip in a temp directory, with a run in Picks carrying a pending treasure and loot plus ClientKeys:
    `Load(Save(x))` is field-equal to x. Also:
    - a missing file gives an empty save;
    - Version 2 on disk throws, and the bytes are unchanged;
    - a run saved InMatch and then `RetailRun.Resume` gives PreMatch with the same boss and the same Health;
    - two profile directories are independent.
- [ ] **Step 2: Run.** Expect a compile failure.
- [ ] **Step 3: Implement.** List fields are omitted at their defaults (`ShouldSerialize*`).
- [ ] **Step 4: Run.** Expect RL1-RL4 to pass.
- [ ] **Step 5: Commit** `feat(adventures): retail progress, rewards and the retail-adventures.xml save`.

### Task 7: Save-key projection and driver decisions

**Files:**
- Create: `plugin/DungeonRun/Retail/RetailKeys.cs`
- Test: c-retail-loot guard `RL5`

**Interfaces:** Subkeys are named by their `GameSaveKeySubkeyId` member name (string), because this layer has no client
types. The driver parses them with `Enum.Parse`, and a name the client lacks aborts the session.
- `internal sealed class RetailKeyValue`: `string Subkey`, `long[] Values`.
- `internal static class RetailKeys`:
  - `IReadOnlyList<RetailKeyValue> Server(RetailAdventureData d, RetailRunState run, RetailProgress p, Func<string, long>
    dbId)`.
  - `IReadOnlyList<RetailKeyValue> Client(RetailProgress p)`, which replays `ClientKeys`.
  - `(string Kind, int Index)? PickFromWrite(string subkey, long[] values)`: `PLAYER_CHOSEN_TREASURE`/`_LOOT` with
    value n > 0 gives (kind, n - 1), else null.
- `internal static class RetailDriverRules`:
  - `bool KeepServerWrite(string subkey)`: true for the map §F kept list, which at least includes `PLAYER_CHOSEN_TREASURE`,
    `PLAYER_CHOSEN_LOOT` and `PLAYER_SELECTED_HERO_CLASS`;
  - `bool KeepClientWrite(string subkey)`: true when the name contains `_HAS_SEEN_`, `NEWLY_UNLOCKED` or `TUTORIAL`, the
    same marks as `NativeDungeonRunPicker.ClientSaveMarks`;
  - `string EntrySubscene(RetailRunState run)`, per map §B;
  - `enum AfterFight { ReopenPlaymat, ReopenRunEnd }` and `AfterFight AfterOutcome(RetailPhase phase)`;
  - `enum AbortAction { HubKeepRun }` and `AbortAction OnAbort(string phase)`, which keeps the run for every phase;
  - `bool OnProfileChanged(bool active)`, which ends the session.

- [ ] **Step 1: Write the failing checks** (RL5). They use `dbId = id => 1000 + index in a fixed list`.
  - An active run at Wins 2 with loot pending, checking the server values:
    - `DUNGEON_CRAWL_IS_RUN_ACTIVE` [1], `DECK_CLASS` [tagClass], `PLAYER_SELECTED_HERO_CLASS` [tagClass];
    - `HERO_CARD_DB_ID` only when map §B says the row saves heroes by id;
    - `HERO_POWER` [power];
    - `DECK_CARD_LIST` = Deck dbIds, which include active treasure shells, with map §E entries for passives;
    - `BOSSES_DEFEATED` and `BOSSES_FOUGHT_LIST` = the first 2 boss hero dbIds;
    - `NEXT_BOSS_FIGHT` = 8 × the next boss hero dbId; `NEXT_BOSS_HEALTH` [BossHealth]; `HERO_HEALTH` [25];
    - `LOOT_OPTION_A/B/C` = [title, c1, c2, c3]; no `TREASURE_OPTION`; no `PLAYER_CHOSEN_*`.
  - A run with no pending offer writes no option keys.
  - Progress keys per map §D: `DUNGEON_CRAWL_MAGE_RUN_WINS`, `_BOSS_WINS` and the `ALL_CLASSES_TOTAL_*` totals equal the
    progress counts.
  - A lost run writes the map §C loss set, `BOSS_LOST_TO` [boss hero dbId] included.
  - No run writes the map §B no-run set.
  - `PickFromWrite("DUNGEON_CRAWL_PLAYER_CHOSEN_TREASURE", [2])` is ("treasure", 1); with [0] it is null.
  - The `KeepServerWrite` and `KeepClientWrite` tables: `DECK_CARD_LIST` is false, and
    `DUNGEON_CRAWL_HAS_SEEN_WELCOME_BANNER_VO` is true for the client key.
  - `AfterOutcome`: Picks and PreMatch give ReopenPlaymat; Won and Lost give ReopenRunEnd. `OnAbort` is HubKeepRun for
    every phase.
- [ ] **Step 2: Run.** Expect a compile failure.
- [ ] **Step 3: Implement.** The spike's `WriteRunKeys` (SpikeNativeLoot.cs:222-259) is the proven layout.
- [ ] **Step 4: Run.** Expect RL1-RL5 to pass. Record the new suite's log as its baseline:
  `cp verify/.out/runs/c-retail-loot-1.txt verify/baseline/runs/c-retail-loot.txt`. It is new, not a re-record.
- [ ] **Step 5: Commit** `feat(adventures): retail save-key projection and driver decisions`.

### Task 8: Whole retail runs with the fair AI

**Files:**
- Create: `verify/suites/adv/c-retail-loot-run/RetailLootRun.csproj`. Its items are BossPilotRun.csproj's plus
  `plugin/DungeonRun/Retail/*.cs`, and it links `../../p9/c-bosspilot-run/PlayGame.cs` and `RunPilot.cs` (not copies).
- Create: `verify/suites/adv/c-retail-loot-run/Program.cs`
- Modify: `verify/lib/suites.sh` (`BUILD_LIST` only: bosspilot output depends on wall-clock budgets)

**Interfaces:**
- Consumes: `RetailRun` (Task 5); `RetailProgressRules` (Task 6); `DungeonRunBossPilot.Build(boss, plan, shared.Data,
  runClasses: [class])`; `RunPilot.Build`; `PlayGame.Loop`.
- The fight setup copies `verify/suites/p9/c-bosspilot-run/Program.cs:176-338` (`Fight`): `DungeonRunSetup.Configure`,
  `ApplyAfterStart`, `Harvest`, the same G-line fields.

- [ ] **Step 1: Write the harness.**
  - `MODE=runs`, `N` runs per class: each run walks `RetailRun` end to end. It plays every fight, and the run player
    takes offer 0, then the next offer in turn. It prints a G line per fight and an R line per run (class, wins, end
    phase, deck size).
  - `MODE=decks`: every `bossDecks` boss against every class starter, one game each.
  - The program's final line is `RETAIL_RUN faults=<n> fallbacks=<n> failed=<n>`.
- [ ] **Step 2: Run** `hrun bash verify/bin/builds.sh only adv/c-retail-loot-run`, then from its folder `MODE=runs N=1
  dotnet out/AiHarness.dll` and `MODE=decks dotnet out/AiHarness.dll`. Expect `faults=0 fallbacks=0 failed=0`, at least
  one run past round 3, and Health per fight following 15 +5 on the G lines.
- [ ] **Step 3: Commit** `test(adventures): whole retail Dungeon Run runs with the fair AI on both sides`.

### Task 9: Adventure card-back grant on the profile

**Files:**
- Modify: `plugin/LocalProfile.cs`:
  - `LocalProfileData`: add `public List<LocalAdventureGrant> AdventureGrants` with `ShouldSerializeAdventureGrants() =>
    AdventureGrants.Count > 0`, so profile Version 17 is unchanged and a save without grants writes the same bytes;
  - copy the list in the snapshot (`LocalProfile.cs:1980` region);
  - `public bool GrantAdventureCardBack(string adventure, string reward, int cardBackId)` through `CommitChange`.
- Modify: `plugin/LocalShop.cs:1400`: add `backs.UnionWith(p.AdventureGrants.Select(g => g.CardBackId))` before the
  ownership comparison.
- Test: `tests/progression/AdventureRewardChecks.cs`, wired in `tests/progression/Program.cs`

**Interfaces:**
- `public sealed class LocalAdventureGrant`: `string Adventure`, `string Reward`, `int CardBackId`, `string Utc`.
- `GrantAdventureCardBack` returns true when it granted. It returns false when that adventure's reward was already
  granted, and then commits nothing.

- [ ] **Step 1: Write the failing checks.**
  - A fresh save granting ("LOOT", "candle-king", id) returns true, and OwnsCardBack(id) holds.
  - A second call returns false, and the file bytes are unchanged.
  - Reload validates.
  - A save with id in OwnedCardBacks but no grant row still throws "Ownership differs from purchase receipts."
  - A save with no grants serializes without an `AdventureGrants` element.
- [ ] **Step 2: Run** `hrun python3 tests/run.py --suite progression`. Expect FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the same command. Expect PASS.
- [ ] **Step 5: Commit** `feat(profile): adventure card-back grants with their own receipt`.

### Task 10: Runtime and fight staging

**Files:**
- Create: `plugin/RetailAdventureRuntime.cs`
- Modify: `plugin/LocalLadder.cs:178-320`:
  - add `internal static string StartRetailRun()`, which shares `StartRun`'s staging through an extracted private
    `StageRunFight(RunMatchPlan plan, DungeonRunBossPilot boss, int seed, int deckMax, int? bossCardBack, Action onStaged)`;
  - `FinishDungeonRun` routes the outcome by a `runFightOwner` field ("combined" or "retail"); combined calls are
    unchanged.
- Modify: `plugin/ClientBridge.cs:456`: add an optional last parameter `int? bossCardBack = null` to `PrepareRunMatch`,
  and make `NativeCardBackKnown` internal.
- Modify: `plugin/NativeMatch.cs:578,6216`: the run boss uses `bossCardBack` when set, otherwise the current choice.
- Modify: `plugin/NativeUIProbe.cs:486`: the post-match route goes to HUB when `RetailAdventureRuntime.TakeReturnToAdventure()`
  is true.
- Modify: `plugin/DungeonRun/Retail/RetailKeys.cs` (add `RetailDriverRules.FightRoute`)
- Test: c-retail-loot guard `RL6`

**Interfaces:**
- `internal static class RetailAdventureRuntime`:
  - `RetailRun Rules(string adventure)`, null when unavailable; `IReadOnlyList<string> DisabledReasons(string adventure)`.
    Retail is unavailable when `DungeonRunRuntime.Rules` is null, when the validator (with `ClientBridge.ClientKnowsCard`)
    fails, or when card back `BossCardBack`/`Rewards.CardBack.Id` is unknown to the client.
  - `RetailAdventureRecord Record(string adventure, int mode)` reads the active profile's sidecar
    (`LocalLadder.Profile.DirectoryPath`). It is reloaded on a profile change, and on first load InMatch is resumed.
  - `void Mutate(Action<RetailAdventureSave> change)` commits, or restores the snapshot on a throw (as
    `DungeonRunRuntime.Mutate`).
  - `string NewRun(string adventure, int mode, string cls)` returns null or a refusal.
  - `void Pick(string adventure, int mode, string kind, int index)` and `void KeepClientWrite(string adventure, int
    mode, int subkey, long[] values)`.
  - `string StartFight(string adventure, int mode)` calls `LocalLadder.StartRetailRun()`.
  - `void RecordFightOutcome(DungeonRunOutcome o, RunMatchResult r, RunMatchEnd e)`. On a run win it grants the card
    back through `Profile.GrantAdventureCardBack`, records owed rewards, and queues the presentation for the driver
    (`TakePendingRewards()`).
  - `bool TakeReturnToAdventure()` and `bool InRetailMatch`.
  - `static ConfigEntry<bool> UnlockEverything`, bound in `plugin/OfflineProbe.cs` next to `IdleThinkEmotes` as
    `Config.Bind("Adventures", "UnlockEverything", false, "...")`.
- `RetailDriverRules.FightRoute(string owner)` returns "run-hub" for combined and "adventure" for retail.

- [ ] **Step 1: Write the failing checks.**
  - RL6: `FightRoute("retail") == "adventure"` and `FightRoute("combined") == "run-hub"`.
  - A retail outcome mutates only `retail-adventures.xml`. The check runs `RetailRun.RecordOutcome` plus
    `RetailAdventureStore.Save` in a temp profile directory that also holds a `dungeon-run.xml`, and that file's bytes
    stay unchanged.
- [ ] **Step 2: Run** the c-retail-loot build. Expect a compile failure.
- [ ] **Step 3: Implement.** A retail fight sets these, as `StartRun` does:
  - `profile.ArmDungeonRun()`, so the Pending is flagged and dropped by recovery;
  - `DungeonRunRuntime.BeginMatch`-style names through a retail name map;
  - `opponentLabel`.

  It never raises `DungeonRunRuntime.FightClosed` or `RequestReturnToRunHub`.
- [ ] **Step 4: Run** the c-retail-loot build and run (RL1-RL6 pass), then `hrun bash $S/dr/plugin-check.sh $W`. Expect 0
  errors, the baseline warning count, and the guard passing.
- [ ] **Step 5: Commit** `feat(adventures): retail runtime and fight staging on the shared match path`.

### Task 11: The shared native dungeon-crawl driver

**Files:**
- Create: `plugin/NativeAdventureDriver.cs`
- Modify: `plugin/NativeUIProbe.cs`:
  - `:171` add `NativeAdventureDriver.Initialize(harmony, logger)`;
  - `:376` `Recover`; `:381` `Blocked`; `:406` `Update`;
  - `:1245/:1258` `RefuseCache`;
  - `:1669` admit ADVENTURE for `NativeAdventureDriver.Entering`;
  - `:2185-2198` `AllowsKey`, `ClaimRequest`, `AllowsSave`, `NoteSave`.

  This follows the spike's wiring diff (`git -C /home/user/wt/spike diff 803348f HEAD -- plugin/NativeUIProbe.cs`).

**Interfaces:**
- `internal static class NativeAdventureDriver`. Its public surface mirrors `NativeDungeonRunPicker`:
  - `Initialize(Harmony, ManualLogSource)`, `bool Open(string adventure, int mode)`, `Update()`;
  - properties `Active`, `Entering`, `OnPath`;
  - `AllowsKey(GameSaveKeyId)`, `AllowsSave(GameSaveKeyId, GameSaveKeySubkeyId)`, `ClaimRequest(ICollection<GameSaveKeyId>,
    bool)`, `NoteSave(SubkeySaveRequest, bool)`;
  - `RefuseCache(Type)`, `Recover(Exception)`, `Blocked()`, `Abort(string)`.
- Consumes: `RetailAdventureRuntime` (Task 10), `RetailKeys` and `RetailDriverRules` (Task 7), and map §A-§H.

- [ ] **Step 1: Implement the session.** It uses the spike's phases Idle, Requesting, Entering, InAdventure and Leaving,
  with its windows (15 s, 90 s), navigation cleanup and fallback. In `Open`:
  - read the AdventureData row by (adventureDbId, modeId) and check that it is row 1158 with keys 24 and 42;
  - clear and request the keys;
  - write `RetailKeys.Server` and `RetailKeys.Client` through `SaveSubkeyToLocalCache`;
  - `ResetSubScene(EntrySubscene)`, then navigate to ADVENTURE.
- [ ] **Step 2: Implement the hooks.** Each is gated by `Ours(config)`, meaning the session's adventure and mode:
  - `IsChapterSelectedBeforeDungeonCrawlScreenForSelectedAdventure` returns false.
  - `OnAdventureSceneAwake` keeps the selection.
  - `SubSceneGoBack` goes to the HUB, keeping the run.
  - The class tray's Choose (map §B) calls `RetailAdventureRuntime.NewRun`; a refusal aborts with its reason. Otherwise
    the flow follows map §B to the playmat or straight to Play.
  - `OnPlayButtonPress` with no unpicked offer: the session leaves for the HUB, and at stable HUB
    `RetailAdventureRuntime.StartFight`. A refusal re-enters the playmat and logs it.
  - `OnRewardOptionSelected`, in the prefix, calls `RetailAdventureRuntime.Pick`. The postfix rewrites
    `DUNGEON_CRAWL_DECK_CARD_LIST` only. The option keys and the client's own `PLAYER_CHOSEN_*` write stay as they are,
    because that is the spike's proven order.
  - `FindGame`, `FindGameWithHero`, `FindGameInternal` and `RestartGame` are blocked.
  - `SetPlayMatStateFromGameSaveData` gets a trace prefix and postfix.
  - `NoteSave`: kept writes go through `RetailAdventureRuntime.KeepClientWrite`; all other writes are denied.
- [ ] **Step 3: Implement the return.** When `TakeReturnToAdventure` is true and the HUB is stable, call `Open` again
  (the spike's `reopenAt`).
  - Won or Lost: `ReopenRunEnd` writes the map §C key set. When the client's dismissal write arrives, the run record is
    cleared.
  - A pending card-back reward is then shown through the client's `CardBackRewardData` presentation, as
    `NativeTierRewards.cs:140-145` builds it.
  - Owed rewards are listed in an `AlertPopup`, as `NativeCosmetics.cs:310` shows one.
- [ ] **Step 4: Run** `hrun bash $S/dr/plugin-check.sh $W`. Expect 0 errors, the baseline warning count, and the guard
  passing.
- [ ] **Step 5: Commit** `feat(adventures): shared native dungeon-crawl driver (retail Dungeon Run)`.

### Task 12: Solo Adventures entry from the HUB

**Files:**
- Create: `plugin/NativeAdventureChooser.cs`
- Modify: `plugin/NativeUIProbe.cs:1526-1560`: `HomeButtonGate`/`HomeScrollRelease` route a Modes-face press to
  `NativeAdventureChooser.Open()`, as the Fan-made modes face is routed today.
- Modify: `plugin/NativeHomeUI.cs`:
  - add `EnableSoloAdventures(Box)`, mirroring `EnableDungeonRun` (`NativeHomeUI.cs:232`), and call it after
    `NativeHiddenEntries.Apply`;
  - while the face is enabled, no backlog tooltip is shown for it.
- Modify: `plugin/NativeHiddenEntries.cs:23`: the `home.modes` row's reason text says Solo Adventures opens from it.
  Every retail handler stays blocked.

**Interfaces:**
- `internal static class NativeAdventureChooser`:
  - `Initialize(Harmony, ManualLogSource)`, `void Open()`, `bool Active`;
  - `ShouldDisplayAdventure` answers true only for adventures with `RetailAdventureRuntime.Rules(id) != null` (LOOT in
    this plan) and false for every other;
  - the chooser lock follows `RetailProgressRules.EntryOpen(clientGate, UnlockEverything.Value)`, with the client's own
    lock text when closed;
  - choosing LOOT calls `NativeAdventureDriver.Open("LOOT", 5)` per map §A;
  - Back returns to the HUB.

- [ ] **Step 1: Implement** the chooser per map §A, with its own session and fallback to the HUB, using the pattern of
  Task 11.
- [ ] **Step 2: Run** `hrun bash $S/dr/plugin-check.sh $W`. Expect 0 errors, the baseline warning count, and the guard
  passing.
- [ ] **Step 3: Commit** `feat(adventures): Solo Adventures opens retail Dungeon Run from the HUB`.

### Task 13: Full suites, one review, push, owner live test

- [ ] **Step 1: Full suites, once.** Run each through `hrun`, with logs to `$S/dr/final-*.log`:
  - `python3 tests/run.py --ci`;
  - `bash verify/bin/build-all.sh`;
  - `bash verify/bin/runs.sh 1 all` and `bash verify/bin/same.sh`: expect every pre-existing entry at "vs baseline: 0
    differing lines";
  - `bash verify/bin/bp.sh` for the LOOT encounter modes (families 07, 08 and 09, plus `enc01`);
  - Task 8's harness with `N=3`;
  - `bash $S/dr/plugin-check.sh $W`.

  The full `final.sh` wave-3 set takes hours, so ask the owner before starting it.
- [ ] **Step 2: One review** of the whole branch diff with superpowers:requesting-code-review on the most capable model,
  against the spec, the Global Constraints and the Review Focus.
- [ ] **Step 3: Fix everything in one batch.** Rerun only the checks the fixes touch, then commit
  `fix(adventures): review findings`.
- [ ] **Step 4: Handoff.** Add a "Retail Dungeon Run" section to `HANDOFF.md` with:
  - the open owner questions;
  - every `provisional` entry;
  - owed rewards;
  - the client-tier suites not run here (native-bindings, engine-proof-client), for the owner's PC;
  - known deviations from retail (for example the HUB hop between the playmat and a match).
- [ ] **Step 5: Push** `feat/retail-dungeon-run` to the private repository.
- [ ] **Step 6: Package the live test.** Copy the two DLLs into `$S/dr/live/`, then write `$S/dr/how-to-test.md`. It
  covers:
  - the `dev-update` command and `UnlockEverything` (start with it off);
  - the click path: Modes, Dungeon Run, class, Play, the picks after rounds 1, 3, 5 and 7;
  - a lost run, and a restart mid-run;
  - the `RETAIL_ADVENTURE` lines to send back.
