# Retail Dalaran Heist (Normal and Heroic) on the client's own screens (step 5) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. The owner's lean rules apply: one agent per
> chunk (six chunks below), narrow checks while working, no per-task review; full suites, one review and one fix batch at
> the end (Task 17). Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The owner opens The Dalaran Heist (AdventureDbId 438, DALARAN) from the client's Solo Adventures screen in
Normal (mode 5) or Heroic (mode 7) and plays it as retail: hero first, then one of five chapters, a deck and a Hero Power
from the client's own loadout with retail unlock counters, an optional anomaly, eight real local matches per chapter
(twelve in Chapter V, ending on Norroa, Vargoth, Kalecgos and Khadgar) against bosses drawn from the chapter's level
pools with per-level retail decks (Heroic: the Heroic lists and px Hero Powers), Bob's tavern as a real Friendly
Encounter after rounds 3 and 5, Commander Bolan's quests in Chapter V, bundles, passives and treasures on the retail
cadence, a tie retried, crowns per chapter, owed packs and the two card backs. Run and progress survive a restart; the
Dungeon Run, Monster Hunt and Rumble Run do not change, and the combined mode moves to another borrowed adventure
unchanged otherwise.

**Architecture:**
- The retail layer (`plugin/DungeonRun/Retail/*`, `RetailAdventureRuntime`, `NativeAdventureDriver`,
  `NativeAdventureChooser`, `LocalProfile.GrantAdventureCardBack`) is generalised only where the Heist needs it: a
  chapter block (level pools, twist, scenarios), a Heroic mode in the same data file with its own keys, record and card
  back, per-level boss decks, a deck and Hero Power ladder, anomaly, tavern and Bolan blocks. Every new data key and
  every new saved member is optional and defaults to today's behaviour: `loot-v1.json`, `gil-v1.json` and `trl-v1.json`
  parse to the same rules, `c-retail-loot` / `-gil` / `-trl` print byte-identical output, their saves the same XML bytes.
- `data/retail-adventures/dal-v1.json` carries both modes. Boss decks are derived per run seed, round and mode by a pure
  builder (same seed, round and mode, same list); offers, the tavern visit's roll and the anomaly are drawn once and
  stored.
- Engine work (all new content, nothing changes for existing cards): the 47 Heroic px powers, BRMA01_3, the 14 tavern
  spells and a tavern match mode, Bolan's quest engine, and a stat-counter harvest for the Hero Power unlocks. Retail-only
  admission goes through `dal-v1.json` lifts; `DungeonRunAdmission` and the combined data stay unchanged.
- The combined mode's picker stops borrowing DALARAN (ruling Q14) and borrows the next free dungeon-crawl adventure;
  nothing else in it changes.

**Tech Stack:** C# (net48 plugin, LangVersion latest; net10 verify suites and tests), Harmony patches by reflection,
SabberStoneCore engine, XmlSerializer sidecar saves, JSON data.

**Spec:** `docs/superpowers/specs/2026-12-04-retail-solo-adventures-design.md` (sections 2, 3, 5.1-5.5, the "Dalaran
Heist" row and the content rules of 6, 7, order-of-work step 5). Binding inputs, in this order: the owner's rulings
`$S/dal/dal-owner-rulings.md` (2026-12-05 Q1-Q14, the Q6 tavern and Q12 Bolan screenshots, the follow-up answers of
2026-12-06; cited "Qn" and "F-n" for follow-up answer n), then the spec, then the research `$S/dal/dal-research.md`
("research §N", engine work E1-E12) and `$S/dal/dal-addendum.md` ("addendum", T1-T5, L1-L4; L5 voice lines out of
scope). Model and reused work: `docs/superpowers/plans/2026-12-05-rumble-run-retail.md` ("TRL plan"), HANDOFF.md 3.7,
3.9, 3.10. The LOOT, GIL and TRL client maps stay binding; Task 13 writes the DAL map
`docs/superpowers/specs/2026-12-06-dalaran-heist-retail-client-map.md` ("DAL map §X").

## Global Constraints

- Shorthand: `S=/tmp/claude-0/-home-user-SoloStone-wip/17cd0c92-5ca0-5f23-99aa-03b6556206e0/scratchpad`; `W=` the execution
  worktree, branch `feat/retail-dalaran-heist` from `wip/retail-dal` (this plan's commit). `hrun <cmd>` means
  `HRUN_WAIT=86400 bash $S/hrun.sh <cmd>`; every build and test runs through it. Logs go to `$S/dal/*.log` and are read
  only on failure. Never push from a chunk; Task 17 pushes.
- Owner's rule: copy retail's final patched state; never invent a rule, pool, deck, value or reward. Every data value
  names its source (wiki page, Blizzard article, client row, or `owner 2026-12-05 Qn` / `owner 2026-12-06 F-n`). A value no
  source or ruling settles is on the "Open" list at the end; a task that needs one stops and asks, it never fills one in.
  Values the rulings call SoloStone rules carry `"flag": "soloStone"` in the data: the tavern deal (F-1), Bartendotron's
  1 in 10 (F-4), Bolan's June-2019 design and summons table (F-9, F-11), card backs 168/169 (Q10 convention).
- Dungeon Run, Monster Hunt and Rumble Run do not change: `loot-v1.json`, `gil-v1.json`, `trl-v1.json` untouched;
  `bash verify/bin/same.sh only adv/c-retail-loot adv/c-retail-gil adv/c-retail-trl` gives 0 differing lines against a
  base run; their saves write the same XML bytes (every new `RetailRunState` / `RetailProgress` member has
  `ShouldSerialize*` false at its default).
- The combined mode does not change except the borrowed adventure and keys (Task 14): `data/dungeon-run/*.json`
  (`tavern-v1.json` kept as is, F-8; `encounters-v1.json` keeps Bolan rejected and its 74 DALA rows; `run-v1.json` keeps
  its `heist_*` decks), `DungeonRunAdmission*`, `dungeon-run.xml`, `tests/goldens` and the combined output in
  `verify/baseline` stay as they are. A verify or golden line that moves only because this branch scripted a new card is
  listed for the owner (Open O4), never re-recorded silently.
- Heist values pinned by the rulings and research (each a data value with its source):
  - identity: Normal AdventureData 1169, mode 5, keys `ADVENTURE_DATA_SERVER_DALARAN` 55 / `_CLIENT_DALARAN` 56, boss card
    back 168; Heroic 1247, mode 7, keys `ADVENTURE_DATA_SERVER_DALARAN_HEROIC` 344 / `_CLIENT_DALARAN_HEROIC` 345, boss
    card back 169 (research §7);
  - heroes (research §1): GUEST_HERO 34 DALA_Rakanishu Mage, 28 DALA_Vessina Shaman, 31 DALA_Barkeye Hunter, 35
    DALA_Kriziki Priest, 29 DALA_Eudora Rogue, 27 DALA_Chu Warrior, 32 DALA_Squeamlish Druid, 33 DALA_Tekahn Warlock, 30
    DALA_George Paladin; all chapters owned from the start (spec 7), so all nine are open;
  - decks (research §3): four per class, client DECK rows 1947-1988 (Deck 1 free, Deck 2 at 5, Deck 3 at 10, Random at 15
    boss wins on the class BOSS_WINS subkey 82-99, per mode); deck contents = the client rows, with EX1_160 and LOE_023
    (not CORE_EX1_160 / CORE_WON_096; E11); the Random deck = the project generator at starter size 10 (Q7, E7);
  - Hero Powers (research §3): the basic power free; DALA_<Class>_HP1/HP2 unlocked by counters 314-331 at the values of
    the research table, per mode (E9);
  - chapters (research §1, §4, §7): I Dalaran Bank wing 1664 twist DALA_829 scenarios 3005/3328; II Violet Hold 2213
    DALA_832 3188/3329; III Streets 2214 DALA_833 3189/3330; IV Underbelly 2215 DALA_831 3190/3331; V Kirin Tor Citadel
    2216 DALA_830 3191/3332; chapters I-IV 8 rounds, chapter V 12 (rounds 9-12 fixed: dala_43_norroa, dala_67_vargoth,
    dala_69_kalec, dala_60_khadgar); level pools from `$S/dal/levels.json` (W-T; Bolan in Ch V levels 5 and 6);
  - player Health 10, +5 per win (Q13), up to 65 in Ch V round 12 (Q4); boss Health = the printed hero card, every round,
    both modes (Q1); boss Mana +1 / +2 / +3 in rounds 6 / 7 / 8, +3 in rounds 9-12 (Q4); Heroic Health and Mana as Normal
    (Q9); the player always goes first and nobody gets The Coin;
  - boss draw: uniform from the chapter's level pool, one form per boss, no repeats in a run; "gold" is cosmetic (Q5);
  - boss decks: quantity lists cut by uniform removal to L1 10 / L2 15 / L3 20 / L4-5 25 (Q2b); pool bosses draw their
    level's "Total cards" uniformly without replacement, up to a listed quantity (Q2a); Heroic uses the Heroic list and the
    px power where one exists (Q9); run deck cap max(40, deck size) as the other retail adventures;
  - picks (research §1, Q4): bundles after every round but the last; passives after 1 and 5; treasures after 3 and 7, in
    Ch V also after 8, 9, 10, 11; tavern after rounds 3 and 5 (before rounds 4 and 6); offers as the other adventures
    (Q11: three distinct buckets, cards with replacement, synergy-weighted; treasures and passives three distinct unowned,
    uniform);
  - tie: retry, same boss, round, deck list and Health, unlimited, reshuffled (Q3: `tieDeal` "reshuffle"); a loss or a
    concede ends the run; a stored run that no longer builds is trashed (M5);
  - anomaly: uniform over the 17 admitted (DALA_850-867 without DALA_857 Glittering), rolled at chapter select when the
    toggle is on, kept for the run, both modes (Q8); the chapter's twist always applies;
  - tavern (Q6, F-1..F-8): host Bartender Bob DALA_BOSS_99h, or Bartendotron DALA_BOSS_98h with chance 1 in 10 per visit
    rolled on its own (flag); 40 Health, no deck, no Hero Power; 2 Gold; Bob's 4 = 4 distinct draftable class minions (no
    cost cap; Bartendotron: 4 distinct Mechs of any class); the player's 4 = uniform without replacement from the deck's
    minion slots (treasures excluded), fewer -> all; the hand = 4 distinct tavern cards, uniform over the 14 after dropping
    the cards with nothing to act on at the visit's start, fewer -> all (flag); costs 0: DALA_902, 909, 911, 912; 1: the
    other ten; End Turn or a concede ends the visit as a no-loss game win, purchases kept, unspent Gold lost, no end
    screen; Bob never takes a turn, nobody attacks, the player draws nothing and cannot lose; Brood redraws only Bob's 4
    (never Mech-only), at most one per visit; buffs change base stats, The Gang's All Here! adds plain copies (B14);
  - Bolan (Q12, F-9..F-15): `DALA_BOSS_75h`, 30 Health, Immune all game, empty deck, no fatigue; on his first turn A Quest!
    gives one of five quests drawn uniformly; the addendum Q11 summons table in data (flag); completion ends the fight as
    a boss win; a dead Oasis Snapjaw is a defeat that ends the run; rewards: 3 distinct of the 11 the run does not own,
    then the round's normal picks; card ids EX1_534t, NEW1_040t, UNG_942t, CS2_125, TRL_550, CS2_119, UNG_086, UNG_843;
  - progress and rewards (Q10, research §6): Heroic chapter N opens after chapter N is won in Normal; crowns per hero per
    chapter, per mode; packs owed (never opened): 3 Rise of Shadows per chapter on the first Normal win over boss 5, 1
    Golden Classic when all five chapters are won in Normal; card back 168 when all five are won in Normal, 169 in Heroic
    (convention, flag); anomaly mode open from the start.
- Never write the client's retail save data. DAL keys 55/56 and 344/345 are answered only in the client's memory cache,
  only while a driver session for that mode is on its path, cleared when it ends and mirrored into `retail-adventures.xml`.
- `plugin/DungeonRun/**` references no client, Unity, `LocalProfile` or `LocalCardCatalog` type. Client-facing code compiles
  against the owner's references and passes `bash $S/dr/plugin-check.sh $W`: 0 errors, Installer warnings at the branch
  base's count (76), Mono guard PASS.
- Every client hook: first line `if (!<session on path>) return true;`, body in try/catch calling the session's
  `Abort(reason)`; nothing throws into Harmony. Log lines are `LogWarning` prefixed `RETAIL_ADVENTURE`.
- Randomness: run-layer draws come from the run seed through `StableSeed` streams; in-match draws (Bolan's quest, Brood's
  refill, Kindle's four) come from the match's seeded game RNG.
- **[LIVE]** marks a client hook or display whose behaviour only the owner's live test can prove. Each is in the
  live-test list at the end.
- Commits: Conventional Commits, LF, no BOM, `git add` with explicit pathspecs. Each message ends with exactly:

  ```text
  Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_01A6qc8SzXiLmfi7XzK8BxBs
  ```

  No model names anywhere else. No client dumps, decompiled code, DLLs or wiki page copies.
- Model use: chunk 1 (transcription) and the px scripts that only change numbers can run on a cheaper model; Tasks 5-7,
  13, 16 and the final review use the most capable one.

## Review Focus

1. A tavern visit that buffs one of two copies of a card (Tell a Story), Dismisses another buffed card and Recruits two
   minions, then a restart, then the next boss fight: the buff sits on the chosen copy only, the dismissed card and its
   mods are gone, the later slots' mods moved with their cards, the Recruits are plain; a restart before the visit's Play
   shows the same host, boards and hand. Tests: Task 10 RD6.4-RD6.9; engine-proof HT6.
2. Heroic separation: Heroic chapter 2 stays locked until chapter 2 is won in Normal (with UnlockEverything off); a Heroic
   run fights the Heroic lists and px powers; its boss wins, counters, deck and power unlocks, crowns and card back 169
   live on the Heroic record and never move the Normal ones. Tests: Task 8 RD4.6-RD4.8, Task 11 RD7.1-RD7.6.
3. Bolan: Megafin dies to the player's spell in the player's turn -> the fight ends at once as a boss win, then the
   3-of-11 reward offer, then the round's passive and bundle; the Snapjaw dies -> the run is lost; a restart during the
   reward pick shows the same three. Tests: engine-proof HB3-HB6, Task 9 RD5.7-RD5.10.
4. Chapter V round 12 (Khadgar's 40-card list) at 65 Health and boss Mana +3, a tie, a restart, a second tie: the same
   boss, Health and deck list each time with a fresh deal; treasures were offered after rounds 8-11; nothing recorded for
   the ties. Tests: Task 8 RD4.3-RD4.5, Task 9 RD5.4, RD5.11-RD5.12.
5. Anomaly mode turned on at chapter select, a restart, then Play: the run's anomaly is the one the preview showed, it
   applies in every boss fight with the chapter's twist (never in the tavern), survives ties and restarts; turned off
   before Play, the run has none. Tests: Task 11 RD7.8-RD7.10, Task 8 RD4.9.

---

## File structure

| File | Responsibility | Task |
|---|---|---|
| `plugin/DungeonRun/Retail/RetailAdventureData.cs` | optional keys: chapters, heroic, level decks, class decks and powers, anomaly, tavern, Bolan, counters, extra encounters, per-mode keys | 1 |
| `plugin/DungeonRun/Retail/RetailAdventureValidator.cs` | checks for the new keys | 1, 2, 3 |
| `data/retail-adventures/dal-v1.json` | the Heist run definition, both modes, with sources | 2, 3 |
| `verify/suites/adv/c-retail-dal/` | pure checks RD1-RD8 | 2-4, 8-11, 15 |
| `engine/.../DungeonRun/DungeonRunEncounters.F14-F18.cs` | the 47 px powers beside their Normal powers; Bolan's power and quests (F18) | 3, 7 |
| `engine/.../DungeonRun/DungeonRunTavern.cs` (new), `engine/.../Actions/EncounterRules.Tavern.cs` (new) | the 14 tavern spells, the tavern match | 6 |
| `engine/.../Actions/EncounterRules.F18.cs` | Bolan's quest engine | 7 |
| `engine/.../DungeonRun/RunCounters.cs` (new) | stat counters from history facts | 5 |
| `engine/.../DungeonRun/DungeonRunSetup.cs`, `DungeonRunContext.cs` | plan and result fields (tavern, quests, counters, enchant/opening edits) | 5-7 |
| `tests/engine-proof/HeistRetailProof.cs` | groups heist-heroic-powers, heist-counters, heist-tavern, heist-bolan | 3, 5-7 |
| `plugin/DungeonRun/Retail/RetailRun.cs` | chapter and Heroic runs, level decks, tavern visits, Bolan reward, tie | 4, 8-10 |
| `plugin/DungeonRun/Retail/RetailProgress.cs` | chapters, Heroic gate, crowns, unlocks, anomaly, rewards | 11 |
| `tests/progression/AdventureRewardChecks.cs` | card backs 168/169 receipts | 11 |
| `verify/suites/adv/c-retail-dal-run/` | whole runs with the fair AI | 12 |
| `docs/superpowers/specs/2026-12-06-dalaran-heist-retail-client-map.md` | DAL client members; the combined mode's new target | 13 |
| `plugin/NativeDungeonRunPicker.cs` | the borrowed adventure and keys moved | 14 |
| `plugin/DungeonRun/Retail/RetailKeys.cs` | DAL key projection, loadout and chapter answers, driver decisions | 15 |
| `plugin/RetailAdventureRuntime.cs`, `plugin/NativeAdventureDriver.cs`, `plugin/NativeAdventureChooser.cs`, `plugin/OfflineProbe.csproj`, `plugin/client-bindings.txt` | DALARAN in both modes on the driver | 16 |

---

## Chunk 1: Data (one agent, cheaper model; Tasks 1-2)

### Task 1: Optional keys for a chapter adventure with a Heroic mode

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailAdventureData.cs`, `plugin/DungeonRun/Retail/RetailAdventureValidator.cs`

**Interfaces (all `internal`, every key optional in JSON, absent = today's behaviour):**
- `RetailAdventureData.SaveKeys` (JSON `saveKeys` `{ server, client }`), default `ADVENTURE_DATA_SERVER_<Id>` /
  `_CLIENT_<Id>`; `ServerKeyName(int mode)`, `ClientKeyName(int mode)` (the Heroic block's for its mode).
- `RetailHeroic Heroic` (JSON `heroic`): `int ModeId, AdventureDataId, BossCardBack`; `RetailSaveKeys SaveKeys`;
  `Dictionary<string, string> BossPowers` (encounter id -> px power); `RetailCardBackReward CardBack`; `string Gate`
  (constant `GateChapterNormalWon = "chapter-normal-won"`); `string Source`. `IsHeroicMode(int mode)`.
- `RetailChapter` (JSON `chapters[]`): `int Chapter, Wing, Scenario, HeroicScenario, Rounds`; `string Name, Twist`;
  `Dictionary<int, List<string>> Levels` (round -> encounter ids); `string Source`. `ChapterAt(int n)`; `HasChapters`.
- `RetailLevelDeck` (JSON `levelDecks`: encounter id -> object): `string Kind` (`DeckList = "list"`, `DeckPool = "pool"`);
  `List<RetailDeckCard> Normal, Heroic`; `Dictionary<int, int> PoolSizes` (round -> "Total cards"); `Dictionary<int, int>
  SizeOverrides` (round -> size, e.g. Awilo); `string Source`. `Dictionary<int, int> LevelSizes` (JSON `levelSizes`).
- `RetailClassDeck` (JSON `classes[].decks[]`): `int DeckId, Sort, BossWins`; `string Name, Generator` (the shared
  `heist_<class>_random` id, else null); `List<string> Cards`; `string Source`. `RetailClassPower` (JSON
  `classes[].powers[]`): `string Power, Counter`; `int Subkey, Value`; `string Source`.
- `RetailAnomaly Anomaly` (JSON `anomaly`): `List<string> Pool`; `string Default, Roll`; `List<int> Modes`; `string Source`.
- `RetailTavern Tavern` (JSON `tavern`): `List<int> AfterRounds`; `int Gold, Hand, PlayerBoard, HostBoard`;
  `RetailTavernHost Bob, Bartendotron` (`Hero`, `Health`, `Chance` (numerator, denominator), `Tribe`, `List<string>
  Names`); `List<RetailTavernCard> Cards` (`Id`, `Cost`, `Needs`: `NeedsHostMinion = "host-minion"`,
  `NeedsFriendlyMinion = "friendly-minion"`, `NeedsDeckSpell = "deck-spell"`, or null); `int Scenario, HeroicScenario`;
  `string Flag, Source`.
- `RetailBolan Bolan` (JSON `bolan`): `string Encounter`; `bool Immune`; `List<RetailQuest> Quests` (`Enchantment`,
  `Kind`, `List<RetailQuestStep> Schedule` (`Turn`, `Card` or `Pool` "random-murloc", `Count`, `Side` "boss"|"player"),
  `List<string> KillAll`, `string Escort`, `int SurviveUntilPlayerTurn`); `List<string> Rewards`; `int RewardOptions`;
  `string Flag, Source`.
- `List<DungeonRunBoss> ExtraEncounters` (JSON `extraEncounters`, rows in `encounters-v1.json`'s row format, read by the
  shared row reader): retail-only rows (Bolan `dala_75_bolan`). `RetailAdventureData.Encounter(string id, DungeonRunData
  shared)` looks here first.
- `RetailRewards.CrownPerChapter`; `RetailOwedReward` gains `int Chapter, Round, Mode` (0 = any) and the conditions
  `BossWon = "boss-won"`, `AllChaptersWon = "all-chapters-won"`, `OwnedAllChapters = "owned-all-chapters"`.
- `RetailPick.Chapter` (0 = every chapter) is not needed: picks after rounds 8-11 only exist where 12 rounds do.
- Validator: per-mode key names consistent with the mode; every chapter has 1..`Rounds` levels, every level's ids are
  pool encounters (shared or extra), rounds 9-12 one id each; every `levelDecks` entry's cards implemented and
  boss-admitted or lifted (both lists), pool sizes <= the pool's copies, override rounds within the boss's levels; every
  boss of every level has a `levelDecks` entry (Bolan excepted: `bolan.encounter`); `heroic.bossPowers` keys are pool
  encounters, values implemented and boss-admitted or lifted; class decks 10 implemented ids or a generator; powers'
  subkeys distinct; anomaly pool ids scripted global rules; tavern cards 14 distinct with a cost in {0, 1}; Bolan's
  quest cards implemented, rewards in the treasure pool. LOOT, GIL and TRL produce exactly today's errors.

- [ ] **Step 1: Implement the keys, the parser and the validator lines.** Nothing reads them yet.
- [ ] **Step 2: Run** `hrun bash verify/bin/builds.sh only adv/c-retail-loot adv/c-retail-gil adv/c-retail-trl && hrun bash
  verify/bin/runs.sh 1 only adv/c-retail-loot adv/c-retail-gil adv/c-retail-trl && bash verify/bin/same.sh only
  adv/c-retail-loot adv/c-retail-gil adv/c-retail-trl`. Expect all pass and 0 differing lines.
- [ ] **Step 3: Commit** `refactor(adventures): optional retail data keys for chapters and a Heroic mode (LOOT, GIL, TRL unchanged)`.

### Task 2: The Heist data file and its suite

**Files:**
- Create: `data/retail-adventures/dal-v1.json`
- Create: `verify/suites/adv/c-retail-dal/RetailDal.csproj` (RetailTrl.csproj's items; `AssemblyName` `RetailDal`),
  `verify/suites/adv/c-retail-dal/Program.cs`
- Modify: `verify/lib/suites.sh` (`adv/c-retail-dal` in `BUILD_LIST` and `RUN_LIST`, entry 81), `plugin/OfflineProbe.csproj`
  (embed as `SoloStone.Retail.dal-v1.json`)

**Data file (`schemaVersion` 1, layout of `trl-v1.json`, every value object with `source`):**
- Identity: `adventure` "DALARAN" (the client's AdventureDbId member name, as `RetailAdventureRuntime.Resources` keys
  it), `adventureDbId` 438, `modeId` 5, `adventureDataId` 1169, `bossCardBack` 168; `heroic` 7 / 1247 / 169 with
  `saveKeys` `_HEROIC`, `gate` chapter-normal-won (client 1247 requirementsDescription), `cardBack` `{ id: 169, name: "Got
  Away with It!", condition: "all-chapters-won", flag: "soloStone" }`, `bossPowers`: the 47 `DALA_BOSS_NNpx` of
  `$S/dal/cards.json` on their bosses (research §2b).
- `classes`, client sort order: hero, guest hero (Global Constraints), `power` the basic power, `starter` = deck 1's
  cards, `decks` the four (research §3 table; cards from the client DECK rows via `data/dungeon-run/reference/client-tables.json`
  DECK_CARD; Druid deck 2 EX1_160, Warlock deck 2 LOE_023; Random `generator` `heist_<class>_random`, `cards` []),
  `powers` [basic (subkey 0), HP1, HP2] with `counter` names: druid choose-one-played / attack-gained, hunter
  secrets-played / beasts-summoned, mage elementals-summoned / minions-frozen, paladin weapons-equipped /
  divine-shields-lost, priest health-restored / spells-cast, rogue pirates-summoned / cards-drawn, shaman
  totems-summoned / mana-overloaded, warlock hero-power-used / demons-summoned, warrior minions-damaged / armor-gained
  (client ADVENTURE_HERO_POWER unlockCriteriaText).
- `chapters`: the five (Global Constraints), `levels` from `$S/dal/levels.json` by encounter row `name` (Bolan ->
  `dala_75_bolan`; `Tavern` entries are not levels), Ch V rounds 9-12 fixed.
- `health` `{ start: 10, perWin: 5 }` (Q13); `bossHealth` "printed" (Q1); `bossDraw` uniform, no repeats (Q5).
- `rounds` 1-12: `pool` [] (chapters carry them), `bossManaBonus` 0 x5, 1, 2, 3, 3, 3, 3, 3 (research §1, Q4).
- `picks`: (1, passive, `passives`), (3, treasure, `treasures`), (5, passive), (7, treasure), (8..11, treasure) (Q4).
- `treasureOffer` `{ options: 3, distinct: true, excludeOwned: true }` (Q11).
- `treasurePools`: `treasures` DALA_700-727, 729, 730 (29, `card` true); `passives` DALA_728, 731, 733, 735-739, 741,
  743-748 and LOOTA_800, 801, 803, 804, 825, 828, 831, 832, 833, 845, 846, GILA_506, GILA_813 (28: DALA_740 out, Open O5).
- `loot`: `bucketSource` "buckets.json#The Dalaran Heist" (108, 12 per hero), offers 3, cards 3, distinct buckets,
  duplicates, weighting synergy (Q11).
- `tie` "retry", `tieDeal` "reshuffle" (Q3); `entryGate` client; `runRules` `{ coin: "none", unbuildableRun: "trash" }`.
- `levelSizes` {1: 10, 2: 15, 3: 20, 4: 25, 5: 25} (Q2b); `levelDecks` for the 74 bosses from `$S/dal/retail-decks.json`
  (`N`/`H` -> `normal`/`heroic` with counts; `pool` -> kind; `sizes` "a; b" -> `poolSizes` on the boss's first and second
  level of `levels.json`, "a" -> every level; Awilo `sizeOverrides` {4: 20}); source the boss's wiki page (`$S/dal/urls.txt`).
  Restore every retail card of the research §2b table (KAR_037, GVG_088 x2, GVG_112, GVG_122, ICC_086, GVG_016, GVG_065 x2,
  GVG_077, PRO_001, KAR_096, GIL_130, DAL_742, EX1_160, EX1_614, BRMA01_3); no project filler.
- `extraEncounters`: `dala_75_bolan` (hero DALA_BOSS_75h, power DALA_BOSS_75p, no deck, rule "bolan-quests").
- `anomaly` `{ pool: DALA_850-856, 858-867 (17), default: "DALA_850", roll: "chapter-select", modes: [5, 7] }` (Q8, client 1169).
- `tavern`: after rounds [3, 5], gold 2, hand 4, boards 4 / 4, hosts as Global Constraints (Bob's 16 and Bartendotron's 3
  names, cosmetic; Bartendotron tribe MECH, chance [1, 10] flag), the 14 cards with costs and `needs` (F-1), scenarios
  3236 / 3359 (Q6, F-1..F-8, client).
- `bolan`: Immune, the five quests (DALA_BOSS_75e2 murloc: turns 1-5 two random-murloc on boss side, turn 6 UNG_942t,
  killAll [UNG_942t]; 75e5 gnoll: turn 1 two NEW1_040t, turn 2 NEW1_040, killAll [NEW1_040]; 75e1 bear: turn 1 CS2_125,
  turn 3 TRL_550, killAll [CS2_125, TRL_550]; 75e3 turtle: turn 1 CS2_119 player side, turn 2 EX1_534t, turn 3 UNG_086,
  escort CS2_119, killAll [EX1_534t, UNG_086], surviveUntilPlayerTurn 6; 75e4 plants: turns 1-4 one UNG_843, killAll
  [UNG_843] after turn 4), rewards DALA_715, 701, 725, 729, 718, 721, 709, 703, 719, 727, 722, options 3 (addendum C9,
  F-11..F-15, flag).
- `counters`: per counter name its reading (Open O2) and provisional entry.
- `rewards`: `crownPerChapter` true; `cardBack` `{ id: 168, name: "Prize of Shadows", condition: "all-chapters-won",
  flag }`; `owed`: per chapter c `dal-ch<c>-ros` kind pack, set "Rise of Shadows", count 3, condition boss-won, chapter c,
  round 5, mode 5; `dal-golden-classic` pack "Golden Classic" 1, all-chapters-won, mode 5; `dal-golden-zayle` kind
  golden-card DAL_800 1, owned-all-chapters (spec 5.4; Open O10).
- `admissionLifts`: empty until Task 3.
- `provisional`: `loot.weighting` (Open O1), `counters.reading` (Open O2), `bolan.missingRoom` (Open O6).

- [ ] **Step 1: Write the failing checks (RD1)** in c-retail-trl's style, loading the shipped file through `VerifyPaths.Data`:
  - RD1.1 identity of both modes and their key names; RD1.2 nine classes, heroes and guest heroes as above; RD1.3 every
    class has four decks 1947-1988 in the research §3 order with BossWins 0/5/10/15, decks 1-3 equal to the client DECK
    rows except the two pinned ids, no CORE_ id, the Random deck's generator exists in `run-v1.json`; RD1.4 powers: basic
    free, HP1/HP2 subkeys and values of the research table;
  - RD1.5 five chapters (wings, twists, scenarios, rounds 8 x4 and 12); every level pool's size equals research §1's
    table (I: 4,10,10,16,15,13,11,2; II: 3,8,9,14,12,13,12,5; III: 3,10,11,14,15,14,11,2; IV: 4,10,10,19,16,12,11,2; V:
    5,10,9,14,15,19,13,8,1,1,1,1); Bolan only in V/5 and V/6; all 74 DALA encounters appear somewhere;
  - RD1.6 Health 10 / +5; mana bonus as above; picks exactly the seven; pools 29 treasures and 28 passives, no DALA_740;
    108 buckets, 12 per hero; tie retry, reshuffle;
  - RD1.7 `levelDecks`: 74 entries; 48 lists and 26 pools (retail-decks.json; Open O13); Whirt and Wendy Normal ==
    Heroic, every other boss differs; Khadgar 40/40, Kalecgos 40, Norroa 35, Vargoth 35, Timothy 25; Heroic Fountain
    Golem 29, Sael'orn 27, Anarii 31, Kazamon 31; every research §2b retail card present on its boss, BRMA01_3 on Tierra;
  - RD1.8 47 px powers, each on a boss whose Normal power is `DALA_BOSS_NNp`; RD1.9 anomaly pool 17, no DALA_857; tavern
    14 cards with the Q6 costs, the `needs` of F-1; Bolan's five quests as above; rewards 11 distinct, all in `treasures`;
  - RD1.10 rewards: card backs 168 / 169, 5 + 1 + 1 owed entries; RD1.11 `Provisional.Count` == 3 (pinned);
  - RD1.12 `Validate(clientKnows: _ => true)` returns exactly the "not boss-admitted" / "not implemented" errors of the px
    powers, BRMA01_3 and the Heroic-only cards Task 3 lifts or scripts (pinned list; Task 3 empties it);
  - RD1.13 negatives: a chapter level naming `dala_99_none` errors with that id; a tavern card at cost 2 errors; LOOT,
    GIL and TRL data validate as before.
- [ ] **Step 2: Run** `hrun bash verify/bin/builds.sh only adv/c-retail-dal`. Expect a failure (no file).
- [ ] **Step 3: Write `dal-v1.json`** from the rulings, research §1-§7, the addendum, `levels.json`, `retail-decks.json`
  and the client tables. A pool name that maps to no encounter row stops the task (ask).
- [ ] **Step 4: Run** the build and `hrun bash verify/bin/runs.sh 1 only adv/c-retail-dal`. Expect RD1 all passed.
- [ ] **Step 5: Commit** `feat(adventures): Dalaran Heist run definition, Normal and Heroic, with sources`.

## Chunk 2: Engine, boss content (one agent, most capable model; Tasks 3-5)

### Task 3: Heroic px powers, BRMA01_3 and boss admission (E1-E3)

**Files:**
- Modify: `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunEncounters.F14.cs` ... `F18.cs` (each px beside its
  Normal power), the family file tools/README.md names for BRMA01_3
- Modify: `data/retail-adventures/dal-v1.json` (`admissionLifts`)
- Modify: the c-catalog stale-catalog check's id (it uses BRMA01_3 as "still unscripted", HANDOFF 3.8): the next id the
  catalog still lists as unscripted
- Test: `tests/engine-proof/HeistRetailProof.cs` (registered as RumbleRetailProof is; group `heist-heroic-powers`);
  c-retail-dal guard `RD2`

**Interfaces:**
- Produces: the 47 px cards scripted from their CardDefs text (cost and text are the final state, research §1); BRMA01_3
  "Always wins Brawls." (Brawl's survivor rule picks it); `admissionLifts` scope boss (source "owner 2026-12-04: boss
  decks restored to the retail lists") for every px power and every list card `DungeonRunAdmission` refuses for a boss.

- [ ] **Step 1: Write the failing checks.** RD2: `Validate` returns no error; every lift used; the SHA-256 of
  `data/dungeon-run/*.json`, `loot-v1.json`, `gil-v1.json`, `trl-v1.json` equal the branch base's. Engine-proof
  `heist-heroic-powers`: HP1 each px power, held by a boss hero in a scripted game, is usable (or auto-casts, as its
  Normal power does) and resolves its text for the boss's side without a fault, its cost the CardDefs cost; HP2 a px that
  differs from its Normal power only in numbers shows the px numbers (e.g. DALA_BOSS_01px deals 2, Lifesteal);
  HP3 BRMA01_3 survives Brawl (EX1_407) with three other minions on the board; HP4 the fair AI's view of a px power that
  reveals or steals cards holds no hidden player card id.
- [ ] **Step 2: Run** `hrun python3 tests/run.py --suite engine-proof` and the c-retail-dal build and run. Expect the new
  checks to fail.
- [ ] **Step 3: Script the powers, BRMA01_3 and the lifts.** A px whose text needs a rule the engine lacks follows the
  family's existing helpers (`AutoCast`, `Passive`, `SummonRandom`); none is expected to need a new engine rule.
- [ ] **Step 4: Run** engine-proof, c-retail-dal, `hrun python3 tests/run.py --suite goldens --suite cards`, `hrun bash
  verify/bin/runs.sh 1 only p8f14/c-enc-14 p8f15/c-enc-15 p8f16/c-enc-16 p8f17/c-enc-17 p8f18/c-enc-18 verify/c-catalog
  verify/c-admission` compared with a base run; every changed line goes
  to Open O4.
- [ ] **Step 5: Commit** `feat(adventures): Heroic Heist boss powers, Dark Iron Bouncer, boss admission of the retail lists`.

[LIVE] The px powers render as the client's cards with their costs (live item 6).

### Task 4: Boss decks per level and mode (E2)

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs`
- Test: c-retail-dal guard `RD3`

**Interfaces:**
- `internal static List<string> DrawLevelDeck(RetailLevelDeck d, IReadOnlyDictionary<int, int> levelSizes, bool heroic,
  int round, int seed)`: the mode's list; `list`: expanded copies, then, when `levelSizes` has `round` and the list is
  longer, uniform removal (`StableSeed`) down to that size; rounds without a size keep the whole list (Open O11);
  `pool`: `SizeOverrides[round]` else `PoolSizes[round]` cards drawn one at a time uniformly among the pool cards still
  under their listed count (1 unless listed). Order: the list order of the survivors.
- `internal IReadOnlyList<string> BossDeckFor(RetailRunState s)` gains, before its champion branch, the Heist branch:
  the current boss's `levelDecks` entry with `s.Heroic`, `Round(s)` and `StableSeed.Derive(s.Seed, BossDeckStream,
  Round(s))`; Bolan -> empty. LOOT, GIL, TRL paths unchanged.

- [ ] **Step 1: Write the failing checks (RD3).** For every boss, both modes, every level it appears in, seeds 1-200: the
  size is the level size for a list longer than it (Normal Whirt at L4 25, L6 30), the whole list at L6+ (Heroic Anarii
  31); a pool boss's size is its `poolSizes` entry (Wendy 10 at L1, 15 at L2; Kaye 25), Awilo 20 at L4; no card above its
  count; every card from the mode's list; the same seed, round and mode give the same list; over seeds 1-200 every card of
  each pool appears; a Heroic deck never holds a Normal-only card and vice versa; a LOOT, GIL and TRL plan's boss deck
  unchanged (same.sh 0 lines).
- [ ] **Step 2-4: Run, implement, run** c-retail-dal, then c-retail-loot, -gil, -trl (`same.sh`: 0 lines).
- [ ] **Step 5: Commit** `feat(adventures): Heist boss decks per level and mode`.

### Task 5: Stat counters for the Hero Power unlocks (E9)

**Files:**
- Create: `engine/SabberStoneCore/src/CardSets/DungeonRun/RunCounters.cs`
- Modify: `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunSetup.cs` (`RunMatchPlan.Counters`),
  `DungeonRunContext.cs` (`RunMatchResult.CounterValues`), the harvest point that fills `RunMatchResult`
- Test: engine-proof group `heist-counters`

**Interfaces:**
- `RunMatchPlan.Counters` (`IList<string>`, default empty: nothing counted, every existing plan unchanged).
- `RunMatchResult.CounterValues` (`IReadOnlyDictionary<string, int>`, empty by default; `IsEmpty` unchanged for it).
- `public static class RunCounters { public static IReadOnlyDictionary<string, int> Count(Game game, int controllerId,
  IEnumerable<string> names); }` over `HistoryFacts` for the run player, the 18 counter names of Task 2 with the readings
  of the data's `counters` (Open O2). A counter no fact supports gets the smallest new fact the reading needs.

- [ ] **Step 1: Write the failing checks.** HC1-HC18, one scripted game each: the counted action done three times by the
  run player and twice by the opponent gives 3 (e.g. HC1 three Choose One cards played -> choose-one-played 3; HC8 three
  Divine Shields of the player's minions popped -> divine-shields-lost 3; HC14 Overload 2 + 1 -> mana-overloaded 3); HC19
  a plan with no `Counters` yields an empty `CounterValues`; HC20 a clone's (AI simulation) counts never reach the real
  game's result.
- [ ] **Step 2-4: Run, implement, run** `hrun python3 tests/run.py --suite engine-proof` and `--suite goldens`.
- [ ] **Step 5: Commit** `feat(engine): run stat counters for the Heist Hero Power unlocks`.

## Chunk 3: Engine, tavern and Bolan (one agent, most capable model; Tasks 6-7)

### Task 6: Bob's tavern as a match and the 14 tavern cards (T1-T3 engine side)

**Files:**
- Create: `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunTavern.cs`, `engine/SabberStoneCore/src/Actions/EncounterRules.Tavern.cs`
- Modify: `DungeonRunSetup.cs` (`RunMatchPlan.Tavern`), `DungeonRunContext.cs` (`RunEdit` ops, `RunMatchResult.HealthBonus`)
- Test: engine-proof group `heist-tavern` in `tests/engine-proof/HeistRetailProof.cs`

**Interfaces:**
- `public sealed class RunTavern { Card Host; IList<Card> HostMinions; IList<int> PlayerSlots; IList<Card> Hand; int Gold
  = 2; IList<string> HostPool; IList<string> LegendaryPool; }`; `RunMatchPlan.Tavern` (null on every other plan).
- `RunEdit.OpEnchant = "enchant"` (slot, enchantment card id) and `RunEdit.OpOpening = "opening"` (slot, no card): the
  constructor accepts both; `OpAdd` keeps meaning a plain card. `RunMatchResult.HealthBonus` (int, internal set).
- A tavern plan's game: the player's board holds `PlayerSlots`' cards with their slot mods (each entity tagged with its
  slot, `RunHelpers.TavernSlot(IPlayable)` -> int or -1), the host's board `HostMinions`, the player's hand `Hand`, no
  mulligan for either side, both decks empty for drawing (the player's deck zone holds the run deck slots for Kindle /
  The Upper Hand / Take a Chance, `RunHelpers.TavernDeck`), 2 Mana crystals that never grow; `EncounterRules`:
  `RoomNoDraw` both sides, `RoomNoPlay` host, a new `RoomNoAttack` both sides; the player's End Turn calls
  `EndWithNoLoss(host)` (the game is a player win).
- Cards (CardDefs text; effects as run edits): DALA_901 Recruit (an enemy minion -> add its card id); 902 Dismiss (a
  friendly minion -> remove its slot; the minion leaves play); 903 Take a Chance (a random deck slot -> enchant
  DALA_903e; Open O7); 904 Good Food (HealthBonus += 5); 905 Right Hand Man (friendly -> opening); 906 Round of Drinks
  (each enemy minion -> add with DALA_906e: an `OpAdd` then an `OpEnchant` whose slot is the deck size plus the add's
  index among this match's adds); 907 Recruit a Veteran (Discover from `LegendaryPool`, add); 908 Tell a Story (friendly ->
  enchant 908e); 909 You're All Fired! (every friendly minion's slot -> remove); 910 The Gang's All Here! (friendly -> add
  three of the slot's base card id, no mods); 911 Kindle (four distinct deck spell slots, choose one -> remove); 912
  Brood (host board replaced by 4 distinct from `HostPool`); 913 Tall Tales (friendly -> enchant 913e); 914 The Upper
  Hand (four distinct deck spell slots, choose one -> enchant 914e). Buffs also land on the board entity at once.

- [ ] **Step 1: Write the failing checks** (`heist-tavern`): HT1 the game starts with the player first, 2 Mana, the hand
  as given, 4 + 4 minions, no card drawn, no mulligan; HT2 no minion can attack, the host plays nothing and has no power;
  HT3 End Turn ends the game as a player win with the edits made; a concede ends it with the edits kept in the result;
  HT4 each of the 14 cards gives its exact edit list (Dismiss on slot 7 -> remove@7; Tell a Story -> enchant@s:DALA_908e;
  Gang's All Here -> three add:<base id>; Round of Drinks -> add + enchant pairs); HT5 Brood replaces exactly the host's
  board, once, the player's 4 stay; HT6 two Tell a Story targets of two copies of one card give two different slots;
  HT7 Kindle / The Upper Hand with three spells in the deck show three; HT8 Gold 2 allows two 1-cost cards and any number
  of 0-cost ones, never a third 1-cost; HT9 the fair AI (harness seat) can play the visit without a fault.
- [ ] **Step 2-4: Run, implement, run** engine-proof and goldens.
- [ ] **Step 5: Commit** `feat(engine): Bob's tavern as a match with the 14 tavern cards`.

[LIVE] The client accepts a game with no mulligan and the TavernMulliganIntro, the hidden enemy mana counter, the
board and hand, and an End Turn that ends the game without a victory screen (DAL map §G; live item 8).

### Task 7: Commander Bolan's quests (L1-L3)

**Files:**
- Modify: `engine/.../DungeonRun/DungeonRunEncounters.F18.cs` (DALA_BOSS_75p, 75e1-e5), `engine/.../Actions/EncounterRules.F18.cs`,
  `DungeonRunSetup.cs` (`RunMatchPlan.BossQuests`, `BossImmune`)
- Test: engine-proof group `heist-bolan`

**Interfaces:**
- `public sealed class RunQuest { string Enchantment; string Kind; IList<RunQuestStep> Schedule; IList<string> KillAll;
  string Escort; int SurviveUntilPlayerTurn; }`, `RunQuestStep { int Turn; string Card; string Pool; int Count; bool
  PlayerSide; }`; `RunMatchPlan.BossQuests` (empty by default) and `BossImmune` (false by default).
- With `BossQuests`: on the boss's first turn A Quest! is cast by rule and gives one quest drawn uniformly (game RNG) as
  its enchantment on the player; at the start of each boss turn every active quest's steps for that turn summon
  (random-murloc: collectible Murloc minions, the plan's boss exclusions applied); a summon with no room follows Open O6's
  reading. After every death and at the start of every player turn: a quest whose `KillAll` cards were all summoned and
  none is alive, or whose escort is alive at the start of player turn `SurviveUntilPlayerTurn`, completes ->
  `EndWithNoLoss(boss)`; the escort's death -> the player loses (`EncounterRules.EndWithLoss(Controller)`, new). Several
  active quests are allowed; only the first completion ends the game. `BossImmune` makes the hero Immune all game;
  `RoomNoDraw` on the boss (empty deck, no fatigue); the native match accepts a 0-card boss deck for this plan (DAL map §H).

- [ ] **Step 1: Write the failing checks** (`heist-bolan`): HB1 the quest is cast on the boss's first turn, one of five,
  each of the five drawn over seeds 1-100; HB2 each quest's summons appear on the turns and sides of the data (forced
  quest); HB3 Megafin killed by the player's spell in the player's turn ends the game at once as a player win; HB4 Bear
  completes only after both bears are dead; HB5 Plants completes only after the fourth Voraxx is summoned and none is
  alive; HB6 Turtle: the Snapjaw alive at the start of player turn 6 wins, both predators dead earlier wins, the Snapjaw
  dead loses; HB7 Bolan takes no damage and no fatigue, never draws; HB8 two quests forced active: the first completion
  ends the game, once; HB9 the fair AI plays a whole Bolan game without a fault.
- [ ] **Step 2-4: Run, implement, run** engine-proof and goldens.
- [ ] **Step 5: Commit** `feat(engine): Commander Bolan's quests`.

[LIVE] The quest enchantment, the summons and the at-once ending show correctly in the client (live item 9).

## Chunk 4: Run logic (one agent; Tasks 8-12)

### Task 8: Chapter and Heroic runs and their match plans (E8)

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs`
- Test: c-retail-dal guard `RD4`

**Interfaces:**
- `RetailRunState` appends `[XmlAttribute] int Chapter`, `[XmlAttribute] bool Heroic`, `[XmlAttribute] string Anomaly`,
  `[XmlAttribute] int DeckId`, `List<RetailDeckMod> DeckMods` (`[XmlAttribute] int Slot`, `[XmlAttribute] string
  Enchantment`), `List<int> Opening`, `[XmlAttribute] int HealthBonus`, each with `ShouldSerialize*` false at its default.
- `internal RetailRunState NewHeistRun(string cls, int chapter, int deckId, string power, bool heroic, string anomaly, long
  seed)`: the class row, the deck's cards (`Generator` -> `Shared.GenerateStarter` with the shared row and deck), bosses
  drawn round by round from `ChapterAt(chapter).Levels[round]` (uniform, no boss repeated by `BossOf`); throws
  `ArgumentException` for a deck or power the data lacks.
- `HeroHealth(s)` adds `s.HealthBonus`; `BossManaBonus` unchanged (rounds carry it); `BossHealth` printed (Q1).
- `BuildPlan`: `GlobalRules` = [chapter twist] + [anomaly when set]; `BossHeroPowerId` = `Heroic.BossPowers[boss]` when
  `s.Heroic` and present; `PlayerDeckSlots` from `DeckMods` / `Opening` (as `DungeonRunDeck.PlanSlots` builds them);
  `Counters` = the run class's counter names; `BossQuests` / `BossImmune` for Bolan from `Data.Bolan`.
- `Unplayable` also fails an unknown chapter, a heroic run of data without `heroic`, a mod on a slot outside the deck.

- [ ] **Step 1: Write the failing checks (RD4).** RD4.1 `NewHeistRun` per class, chapter and deck: hero, power, cards in
  order, chapter; RD4.2 8 distinct bosses (12 in Ch V), each from its round's level pool, no boss twice, rounds 9-12
  the four finals (seeds 1-500); every pool boss drawn in its level for some seed; RD4.3 `HeroHealth` 10..45 (Ch V ..65);
  RD4.4 mana bonus by round; RD4.5 boss Health the printed card (Kazamon 40, Rat King 10) both modes; RD4.6 a Heroic run's
  plan has the px power and `DrawLevelDeck(..., heroic: true, ...)`; RD4.7 a Normal run never; RD4.8 a Heroic boss without
  px keeps its Normal power; RD4.9 `GlobalRules` [twist] or [twist, anomaly]; RD4.10 `NoCoin`; RD4.11 Bolan's plan: empty
  deck, quests, Immune; RD4.12 store round trip of a run with mods, opening and Health bonus; a LOOT, GIL and TRL run's
  saved XML has none of the new attributes.
- [ ] **Step 2-4: Run, implement, run** c-retail-dal, c-retail-loot, -gil, -trl (0 lines).
- [ ] **Step 5: Commit** `feat(adventures): Heist chapter and Heroic runs and match plans`.

### Task 9: Picks, Bolan's reward and the tie retry

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs` (`OpenOffers`, `RecordOutcome`, the existing draws only where a check fails)
- Test: c-retail-dal guard `RD5`

**Interfaces:**
- `RetailRunState.PendingReward` (`RetailOffer`, Kind "reward"; null by default, not serialized when null): after a won
  Bolan fight, 3 distinct of `Bolan.Rewards` the run does not own (`RewardOptions`), drawn on `TreasureStream`; offered
  before the round's normal picks. `internal void PickReward(RetailRunState s, int index)`; `RetailKeys.PickReward =
  "reward"` (Task 15 maps it).
- Tie: `Data.Tie` retry with `TieDeal` reshuffle (existing TRL path).

- [ ] **Step 1: Write the failing checks (RD5).** RD5.1 a loot pick after wins 1-7 (Ch V 1-11), none after the last; RD5.2
  three distinct buckets of the run class, three cards each, duplicates possible; RD5.3 passives after 1 and 5, treasures
  after 3 and 7, and in Ch V after 8-11, never in chapters I-IV after 8; RD5.4 three distinct unowned options each; RD5.5
  a passive never holds DALA_740; RD5.6 a treasure taken joins the deck once; RD5.7 a Bolan win opens `PendingReward`
  with 3 of the 11, none owned (a run owning 9 of the 11 is offered the 2); RD5.8 the reward's pick then the round's passive
  (round 5) and bundle; RD5.9 a store round trip during the reward shows the same three; RD5.10 a Turtle-failed Bolan fight
  (outcome Loss) ends the run with `LostTo` Bolan; RD5.11 a tie in round 12 keeps Wins, Health, boss, `BossDeckFor`, phase
  PreMatch, records nothing; RD5.12 ten ties in a row are retries, each with a new `TieIndex` (reshuffle).
- [ ] **Step 2-4: Run, implement, run** c-retail-dal, c-retail-loot, -gil, -trl (0 lines).
- [ ] **Step 5: Commit** `feat(adventures): Heist picks, Bolan's reward and the tie retry`.

### Task 10: Tavern visits in the run (T3-T5 run side)

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs`
- Test: c-retail-dal guard `RD6`

**Interfaces:**
- `internal const long TavernStream = 7`.
- `public sealed class RetailTavernVisit { [XmlAttribute] int AfterRound; [XmlAttribute] string Host; [XmlAttribute] string
  Name; List<string> HostMinions; List<int> PlayerSlots; List<string> Hand; }`; `RetailRunState.Tavern` (null by default)
  and `List<int> TavernsDone`.
- After the picks of a won round in `Tavern.AfterRounds`, `s.Tavern = DrawTavernVisit(s)`: host (Bartendotron on
  `StableSeed.Index(.., Chance.Denominator) < Numerator`), name, host minions (`TavernHostPool(s)`: the shared catalog's
  draftable minions for the run class, the predicate `DungeonRunTavernNode.DiscoverPool` "minion" uses, no cost cap, player
  admission; Bartendotron: every admitted collectible MECH minion), player slots (uniform without replacement over minion
  slots whose card is not a treasure), hand (F-1's applicability, then 4 distinct uniform). Phase PreMatch; `Round(s)`
  unchanged.
- `internal RunMatchPlan BuildTavernPlan(RetailRunState s)`: `Tavern` from the visit, `HostPool` as above (Brood: never
  Mech-only), `LegendaryPool` the pool's Legendary minions, player deck and slots as `BuildPlan`, no `GlobalRules` (Open
  O8), no counters, the tavern hero's Health. `BuildPlan` returns it while `s.Tavern != null`.
- `RecordOutcome` for a tavern fight: Win, Concede or TurnLimit -> `ApplyTavernResult(s, result)`: adds, removes (mods and
  opening flags move with their cards, a removed slot drops its own), enchants, opening flags, `HealthBonus`; then
  `TavernsDone.Add`, `Tavern = null`, PreMatch for the next boss. A Fault restages the same visit. Wins never change and
  nothing is recorded as a boss win.

- [ ] **Step 1: Write the failing checks (RD6).** RD6.1 after wins 3 and 5 a visit opens (after the picks), never after
  other rounds, never twice; RD6.2 Bartendotron's rate over seeds 1-5000 within 10% +- 1.5%, independent per visit, both
  visits Bartendotron for some seed; RD6.3 Bob's 4 distinct from the class pool, Bartendotron's 4 Mechs; RD6.4 the
  player's 4 distinct minion slots, never a treasure, fewer -> all, none -> no minion-target card in the hand; RD6.5 the
  hand 4 distinct, applicability as F-1 (a deck with no spell never gets Kindle or The Upper Hand); RD6.6 a store round
  trip keeps the visit; RD6.7 `ApplyTavernResult` with [enchant@3:DALA_908e, remove@1, add:X, add:Y] -> the buffed card
  is at slot 2 with its mod, X and Y plain at the end; RD6.8 Good Food -> `HeroHealth` +5 for the rest of the run; RD6.9
  a following boss plan's `PlayerDeckSlots` carry the mods and opening flags; RD6.10 a concede keeps the purchases; a
  fault keeps the visit; RD6.11 the visit records no boss win, no crown, no counter.
- [ ] **Step 2-4: Run, implement, run** c-retail-dal, c-retail-loot, -gil, -trl (0 lines).
- [ ] **Step 5: Commit** `feat(adventures): Bob's tavern visits in the Heist run`.

### Task 11: Progress, unlocks, anomaly and rewards

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailProgress.cs`, `plugin/DungeonRun/Retail/RetailRun.cs` (the anomaly draw)
- Modify: `tests/progression/AdventureRewardChecks.cs`
- Test: c-retail-dal guard `RD7`

**Interfaces:**
- `RetailProgress` appends `List<int> ChaptersWon`, `List<RetailChapterCount> ChapterWins` (`[XmlAttribute] int Chapter;
  [XmlAttribute] string Class; [XmlAttribute] int Count`), `List<RetailCount> Counters` (Class = counter name),
  `bool AnomalyOn`, `string AnomalyPreview`, `RetailHeistLoadout Loadout` (`Class`, `Chapter`,
  `DeckId`, `Power`: the client's pre-Play selections, Task 15), all `ShouldSerialize*` false at their defaults.
- `RetailProgressRules`: `RecordFight` also adds the result's `CounterValues` to `Counters` (any outcome of a boss
  fight, never a tavern; Open O2) and, on a won round, the owed entries with condition boss-won for the run's chapter and
  round on a Normal record; `RecordRunEnd` on a won run adds the chapter to `ChaptersWon` and bumps `ChapterWins`; the
  card back and Golden Classic on all-chapters-won; `internal static bool HeroicChapterOpen(RetailProgress normal, int
  chapter, bool unlockEverything)`; `internal static bool DeckOpen(RetailClassDeck d, RetailProgress p, string cls, bool
  unlockEverything)` (BossWins of the class >= d.BossWins); `internal static bool PowerOpen(RetailClassPower w,
  RetailProgress p, bool unlockEverything)` (counter >= value; subkey 0 always); `internal static void
  EnsureAnomaly(RetailAdventureData d, RetailProgress p, long seed)` (AnomalyOn and no preview -> uniform over the pool,
  on `AnomalyStream = 8`; Open O9); `internal static RetailRunState StartHeistRun(RetailRun rules, RetailProgress p, bool
  heroic, long seed)` (the loadout, the preview when AnomalyOn, then clears the preview); `EnsureGranted` grants
  owned-all-chapters entries once (Zayle, Open O10).
- Card backs through `Profile.GrantAdventureCardBack("DALARAN", <reward key>, 168 | 169)` (Task 16).

- [ ] **Step 1: Write the failing checks (RD7).** RD7.1 a won Normal chapter-2 run: `ChaptersWon` [2], `ChapterWins`
  (2, class) 1, crown; RD7.2 `HeroicChapterOpen` false for 2 before, true after, true for all with UnlockEverything;
  RD7.3 Normal and Heroic records separate: a Heroic win changes no Normal member; RD7.4 decks open at 5 / 10 / 15 boss
  wins of the class on the mode's record; RD7.5 powers open at their counter values, counted only for their class;
  RD7.6 the first Normal win over round 5 of chapter c owes `dal-ch<c>-ros` once, a second does not, a Heroic one never;
  RD7.7 the fifth distinct Normal chapter won grants 168 and owes the Golden Classic once; the fifth Heroic grants 169;
  RD7.8 `EnsureAnomaly` draws each of the 17 over seeds 1-2000, never DALA_857, keeps a stored preview; RD7.9
  `StartHeistRun` with AnomalyOn puts the preview in the run and clears it, with AnomalyOn false none; RD7.10 a restart
  between preview and Play keeps it; RD7.11 progression: `GrantAdventureCardBack("DALARAN", "prize-of-shadows", 168)`
  and `("DALARAN", "got-away-with-it", 169)` write their receipts once, reload succeeds.
- [ ] **Step 2-4: Run, implement, run** c-retail-dal, c-retail-loot, -gil, -trl (0 lines), `hrun python3 tests/run.py
  --suite progression`.
- [ ] **Step 5: Commit** `feat(adventures): Heist progress, unlock ladders, anomaly, crowns and rewards`.

### Task 12: Whole runs with the fair AI

**Files:**
- Create: `verify/suites/adv/c-retail-dal-run/RetailDalRun.csproj` (RetailTrlRun.csproj's items; links, not copies),
  `verify/suites/adv/c-retail-dal-run/Program.cs`
- Modify: `verify/lib/suites.sh` (`BUILD_LIST` only)

- [ ] **Step 1: Write the harness** as c-retail-trl-run: `MODE=runs N` per class and chapter (CHAPTERS=, CLASSES= narrow;
  HEROIC=1), the tavern visits played by the fair AI with the hand; `MODE=decks` (every boss's deck of every level and
  mode against one starter once); `MODE=bolan` (each quest forced once); `MODE=ties`. Final line `RETAIL_RUN faults=<n>
  fallbacks=<n> failed=<n>`; per fight it checks Health 10 +5 (+ Good Food), printed boss Health, mana bonus, no Coin,
  the twist (and anomaly) present.
- [ ] **Step 2: Run** the build, then `MODE=runs N=1`, `MODE=runs N=1 HEROIC=1 CHAPTERS=5`, `MODE=decks`, `MODE=bolan`,
  `MODE=ties`. Expect `faults=0 fallbacks=0 failed=0` and at least one run past both tavern visits.
- [ ] **Step 3: Commit** `test(adventures): whole retail Heist runs with the fair AI`.

## Chunk 5: Client map and the combined mode's move (one agent, most capable model; Tasks 13-14)

### Task 13: DAL client map

**Files:**
- Create: `docs/superpowers/specs/2026-12-06-dalaran-heist-retail-client-map.md` (decompiled sources stay in `$S/dal/dec/`,
  from `$S/dr/dec/full` plus what is missing, with `$S/spike/tools/ilspycmd`)

- [ ] **Step 1: Write the map**, each fact a member signature with its IL offsets, as the LOOT, GIL and TRL maps:
  - §A the chooser's Dalaran Heist entry: two mode buttons (5, 7), the Heroic lock text and what it reads;
  - §B hero first (PickHeroFirst 1): the guest-hero tray for rows 15-23, unlockEvent 164 and wing ownership answers, the
    pick's writes (PLAYER_SELECTED_HERO_CLASS 239);
  - §C chapter select (SelectChapter 1): wings 1664 / 2213-2216, events 10000305 / 950-953, mission progress (Normal
    389, 391-394 reqProgress 1 grant 2; Heroic 400-404 reqProgress 2 grant 3), PLAYER_SELECTED_SCENARIO_ID 238, what
    shows a chapter won or locked per mode;
  - §D loadout: decks (ADVENTURE_DECK, BOSS_WINS 82-99), powers (subkeys 314-331), the notices 297 / 298 / 339 / 340,
    PLAYER_SELECTED_DECK 237 / HERO_POWER 236, the Random deck's display;
  - §E anomaly mode: keys 243 / 246 / 377 / 392, the button above Start, the preview, `anomalyModeDefaultCardId`;
  - §F the active-run keys beyond TRL's: SCENARIO_ID 375, HERO_POWER 376, SCENARIO_OVERRIDE 266, FINAL_BOSS_HEALTH 439,
    DECK_ENCHANTMENT_INDICES 368 / DECK_ENCHANTMENTS 369, NEXT_BOSS slots for 12 rounds, Health with a Good Food bonus;
  - §G the tavern: how the playmat shows the next fight as the tavern (scenario 3236 / 3359, Bob or Bartendotron), the
    DALA_Tavern mission script (hidden enemy mana, TavernMulliganIntro), the game end with no end screen and what the
    local match must send for it;
  - §H Bolan: the reward choice as TREASURE_OPTION (or what the client uses), the boss with a 0-card deck, the quest
    enchantment's display;
  - §I crowns per chapter (DisplayHeroWinsPerChapter, HERO_CARD_WING / DECK_WING / HERO_POWER_WING / TREASURE_WING
    subkeys 299-313, 478-482), COMPLETE_ALL_WINGS 403 / _HEROIC 404, BOOK_REVEAL_HEROIC 401;
  - §J boss prefabs and card backs 168 / 169 per mode; §K voice-line flags (332-338, 341-349, 417-425, 405) kept as
    client marks, mission events not emitted;
  - §L the combined mode's new target (ruling Q14): the free dungeon-crawl rows in AdventureDbId order after the five
    retail adventures (BLACKROCK_CRASH 574 row 1260 keys 389/390, LOE_REVIVAL 581 398/399, TEMPLE_OUTRUN 598 406/407,
    ROAD_TO_NORTHREND 600 414/413), keys that are not `GameSaveKeyId` members and how `GameSaveDataManager` handles them,
    the subscene and guest-hero tray the picker forces, its playmat art; the first candidate that carries every member
    `NativeDungeonRunPicker` uses is the target (Open O3); none -> stop and ask.
- [ ] **Step 2: Commit** `docs(adventures): client map for the retail Dalaran Heist driver`.

### Task 14: The combined mode on its new borrowed adventure (Q14)

**Files:**
- Modify: `plugin/NativeDungeonRunPicker.cs`, `plugin/client-bindings.txt` (only if a member changes)
- Test: `hrun python3 tests/run.py --suite native-bindings-logic`

**Interfaces:**
- `NativeDungeonRunPicker.Adventure`, `Mode`, `ServerKey`, `ClientKey` become the DAL map §L target (keys as
  `(GameSaveKeyId)<n>` when not enum members, verified against the row at run time as today). The pouch art keeps reading
  DALARAN's ADVENTURE_DECK rows (`ArtAdventure = AdventureDbId.DALARAN`, read-only). Nothing else changes: hooks, feeds,
  pages, menus and saves as before. The retail driver's "Fan-made modes is open" refusal and the picker's own refusal of a
  retail session stay.

- [ ] **Step 1: Implement** per DAL map §L; grep the plugin for any other DALARAN / 55 / 56 use by the combined mode.
- [ ] **Step 2: Run** `hrun bash $S/dr/plugin-check.sh $W` (0 errors, base warnings, Mono guard PASS) and
  native-bindings-logic.
- [ ] **Step 3: Commit** `refactor(dungeon-run): the combined picker borrows <target> instead of the Dalaran Heist (owner Q14)`.

[LIVE] Fan-made modes opens the combined picker on the new adventure with the same tray, pages, decks, powers and Play
(live item 1); its playmat art follows the new row (Open O3).

## Chunk 6: The driver (one agent, most capable model; Tasks 15-16)

### Task 15: DAL save-key projection and driver decisions

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailKeys.cs`
- Test: c-retail-dal guard `RD8`

**Interfaces:**
- `RetailKeys.Server(rules, run, progress, dbId)` keeps its signature; for a chapter adventure it also writes what DAL map
  §B-§F and §I name: no run -> the selections and unlock counters (BOSS_WINS, 314-331 as numeric subkeys, notices), the
  anomaly keys; a run -> SCENARIO_ID / chapter, HERO_POWER, deck with 368/369, Health with the bonus, the 12-slot boss
  list, the tavern as the next fight (§G), the reward or treasure option (§H), FINAL_BOSS_HEALTH; crowns per chapter and
  completion flags. LOOT, GIL, TRL output unchanged.
- `PickFromWrite` maps the reward pick (§H) to `PickReward`. `RetailDriverRules.KeepServerWrite` keeps the selection keys
  236-239 and 246 (into `RetailProgress.Loadout` / `AnomalyOn` through the runtime).
- `RetailDriverRules.PlayWithoutRun(RetailAdventureData d, int shrineChosen, bool loadoutReady = false)`: for a chapter
  adventure "start" when `loadoutReady` (the runtime's check: `Loadout` has class, chapter, a deck with `DeckOpen` and a
  power with `PowerOpen`, and for Heroic `HeroicChapterOpen`), else "client"; LOOT, GIL, TRL answers unchanged. `EntrySubscene(d, mode, run)`: DAL with no run -> the hero-first subscene of §B;
  with a run -> DUNGEON_CRAWL. `RetailDriverRules.ChapterWingProgress(int chapter, RetailProgress normal, RetailProgress
  heroic, int mode, bool unlockEverything)` -> 1 owned, 2 Normal won, 3 Heroic won (§C).

- [ ] **Step 1: Write the failing checks (RD8).** RD8.1 no run, Normal: the unlock counters of a profile with 7 Mage boss
  wins (deck 2 open, deck 3 locked) and the counters; RD8.2 Heroic: the same keys from the Heroic record only; RD8.3 an
  active Ch V round-10 run: §F keys with the data's values (HERO_HEALTH 55, 12 boss slots); RD8.4 a run with mods: 368/369
  as §F; RD8.5 a pending tavern visit: §G keys; RD8.6 a pending Bolan reward: §H; RD8.7 `PlayWithoutRun` and
  `EntrySubscene` tables; RD8.8 `ChapterWingProgress` table; RD8.9 LOOT, GIL, TRL cases unchanged (0 lines).
- [ ] **Step 2-4: Run, implement, run.**
- [ ] **Step 5: Commit** `feat(adventures): Heist save-key projection and driver decisions`.

### Task 16: Runtime, driver and chooser for DALARAN Normal and Heroic (E10)

**Files:**
- Modify: `plugin/RetailAdventureRuntime.cs`: `["DALARAN"] = "SoloStone.Retail.dal-v1.json"`; `Record` / `RunMode` per
  mode (Heroic: its own record and client key; GIL's Final Challenge unchanged); `StartFight` with no run and a complete
  loadout -> `StartHeistRun`; a tavern visit's Play stages `BuildTavernPlan`; `Pick` with `PickReward`;
  `KeepServerWrite` of the selections; `EnsureAnomaly` before the no-run keys; card-back grants 168 / 169 by mode;
  owed rewards as today
- Modify: `plugin/NativeAdventureDriver.cs`: `Refusal` accepts the Heroic mode with its row and key names from the data,
  and refuses a locked Heroic chapter's Play **[LIVE]**; the hero-first tray pick (§B) **[LIVE]**; chapter select and its
  wing / mission answers (§C) **[LIVE]**; deck and power loadout locks (§D) **[LIVE]**; the anomaly button (§E)
  **[LIVE]**; the tavern fight and its no-end-screen return (§G) **[LIVE]**; Bolan's reward pick (§H) **[LIVE]**; crowns,
  completion flags, prefabs and card backs per mode (§I, §J) **[LIVE]**; `BlockServerGame` still refuses `QueueForGame`
  **[LIVE]**; every newly patched member in its session gate
- Modify: `plugin/NativeAdventureChooser.cs` (The Dalaran Heist listed with its two modes when `Rules("DALARAN") != null`;
  Heroic's lock is the client's own text, opened per chapter by our answers) **[LIVE]**
- Modify: `plugin/OfflineProbe.csproj` (embed), `plugin/client-bindings.txt` for every newly patched member

- [ ] **Step 1: Implement** per DAL map §A-§K, each hook in its session gate with the try/catch rule.
- [ ] **Step 2: Run** `hrun bash $S/dr/plugin-check.sh $W` (0 errors, base warnings, Mono guard PASS) and `hrun python3
  tests/run.py --suite native-bindings-logic`.
- [ ] **Step 3: Commit** `feat(adventures): retail Dalaran Heist, Normal and Heroic, on the shared driver`.

## Task 17: Close-out (the orchestrator, after the six chunks)

- [ ] **Step 1: Full suites, once**, logs in `$S/dal/final-*.log`: `python3 tests/run.py --ci`; `bash
  verify/bin/build-all.sh`; `bash verify/bin/runs.sh 1 all` and `bash verify/bin/same.sh` (every entry equal to the
  base's except lines listed for Open O4 and 3.8's open drift); `bash verify/bin/bp.sh` for the Heist modes (enc14, enc15,
  enc16, enc17, enc18a, enc18b, enc18-finale); Task 12's harness with `N=3` and `HEROIC=1 N=1`; `bash $S/dr/plugin-check.sh $W`; the release
  scan of AGENTS.md. Ask the owner before the hours-long `final.sh` set.
- [ ] **Step 2: One review** of the branch diff with superpowers:requesting-code-review on the most capable model, against
  the spec, the rulings, the Global Constraints and the Review Focus.
- [ ] **Step 3: One fix batch**; rerun only the checks the fixes touch; commit `fix(adventures): review findings`.
- [ ] **Step 4: Handoff** section 3.11 "Retail Dalaran Heist" in HANDOFF.md: the SoloStone-rule flags, provisional
  entries, Open items, Open O4 lines, baselines to record (c-retail-dal as entry 81), the client-tier suites not run here
  (native-match with R7 and a live drag of a tavern card and a boss-turn Bolan summon, native-bindings,
  engine-proof-client), known deviations (HUB hop, the combined mode's new playmat art). Commit
  `docs(handoff): retail Dalaran Heist close-out (3.11)`.
- [ ] **Step 5: Push** `feat/retail-dalaran-heist` to the private repository; copy the two DLLs to `$S/dal/live/` and
  write `$S/dal/how-to-test.md` from the list below.

## Owner's live-test steps

`SoloStone.exe dev-update <folder>` with `SoloStone.Plugin.dll` and `SabberStoneCore.dll` from the Installer build; start
with `UnlockEverything` off; send back every `RETAIL_ADVENTURE` and `DUNGEON_RUN_PICKER` line. On a PC with the client
also run `python tests/run.py --client <Hearthstone folder>` (native-match R7, native-bindings, engine-proof-client).

1. Fan-made modes opens the combined picker on its new borrowed adventure: same tray, pages, decks, powers and Play as
   before; only the playmat art may differ (note it). Dungeon Run, Monster Hunt and Rumble Run behave as in 3.7, 3.9, 3.10.
2. Modes -> Solo Adventures lists The Dalaran Heist with Normal and Heroic; Heroic shows its client lock text until a
   chapter is won in Normal. Back and Escape return to the HUB.
3. Normal with no run: the hero tray first (nine heroes, none locked), then chapter select (five chapters, none locked),
   then the playmat with four decks (2-4 locked with their "Defeat Bosses" counters on a fresh profile) and three powers
   (HP1/HP2 locked with their counters); the anomaly button above Start shows a preview when turned on.
4. Play: a local match against round 1's boss (its printed Health, the DAL boss frame, card back 168), the chapter's twist
   (and the anomaly) on the board; no server game (`tried to queue a server game` is a failure).
5. After each win: Health +5, bundles, passives after 1 and 5, treasures after 3 and 7; the boss with 1 / 2 / 3 extra Mana
   in rounds 6 / 7 / 8.
6. Heroic (after winning that chapter in Normal, or with `UnlockEverything`): the Heroic boss decks, the px powers with
   their costs, card back 169; Normal progress unchanged by Heroic play.
7. A tie: the same boss and Health, Play replays with a new deal.
8. The tavern after rounds 3 and 5: the playmat shows the tavern as the next fight; Play opens Bob's (or Bartendotron's)
   table: the intro popup instead of a mulligan, 4 of your minions and 4 of his, 4 tavern cards, 2 Gold, no enemy mana
   counter, no attacks; each card's targeting works with a real mouse drag; End Turn leaves without a victory screen; the
   deck list then shows the changes (buffs on the chosen copy, removed cards gone, recruits added); Good Food raises the
   next Health. A restart before the visit shows the same table.
9. Chapter V: Commander Bolan (when drawn in round 5 or 6) gives a quest on his first turn, summons its minions, the
   completion ends the fight at once, then the 3-of-11 treasure choice, then the round's picks; a dead Snapjaw ends the run.
   Rounds 9-12: Norroa, Vargoth, Kalecgos, Khadgar, Health up to 65, treasures after 8-11.
10. A won chapter: the hero's crown on that chapter; packs owed after round 5 of each chapter's first Normal win (shown as
    owed); the fifth Normal chapter grants Prize of Shadows (168) once and owes the Golden Classic; the fifth Heroic
    chapter grants 169 once.
11. A lost run: the run-end screen; the next visit starts at hero select.
12. A restart mid-run (playmat, open offer, mid-match, before a tavern visit): same round, boss, deck, mods, Health, offers.

## Open

- O1 Loot weighting: the DR Q8 reading (bucket weight 1 + distinct pool cards already in the deck), Q11 "as the other
  adventures"; provisional `loot.weighting` for all four adventures.
- O2 Counter readings (provisional `counters.reading`): which events count for each of the 18 counters (e.g. "Gain
  Attack" = the player hero's Attack gains; "Freeze Minions" = minions the run player's effects freeze; "Damage Minions" =
  damage events on any minion from the run player's sources), counted in every boss fight whatever its outcome, never in
  the tavern, per mode. Confirm or correct per counter.
- O3 Ruling Q14's "next free" target: the plan reads it as the first dungeon-crawl adventure after the five retail ones
  in AdventureDbId order (BLACKROCK_CRASH 574, keys 389/390) that DAL map §L finds usable; ULDUM would collide with Tombs
  of Terror. The borrowed screens' art changes with the row. Confirm the target.
- O4 Verify or golden lines that move only because this branch scripted new cards (47 px powers, BRMA01_3, DALA_901-914,
  DALA_BOSS_75p and 75e1-e5) or moved c-catalog's stale-check id: re-record? Owner's yes needed; Task 17 lists them.
- O5 DALA_740 Wondrous Wisdomball: spec 6 says build it in this batch, research E5 finds no source for its hidden triggers
  and chances; kept out of the passive pool until the owner rules (the pool is then 29).
- O6 Bolan summons with no room: the plan reads a boss-side summon with a full board as skipped, and the Snapjaw (player
  side) as waiting for the next Bolan turn with room, its 5 turns counted from when it lands. Confirm.
- O7 Take a Chance's "random card in your Adventure Deck": the plan reads every deck slot, treasures included. Confirm.
- O8 The tavern match carries no twist and no anomaly (scenario 3236 is its own scenario). Confirm.
- O9 Anomaly preview: switching the toggle off and on before Play keeps the preview (no reroll); a run started with the
  toggle off has none and the preview stays for the next run. Confirm.
- O10 Golden Zayle (DAL_800) for owning all five chapters (spec 5.4, met from the start): recorded as owed on the first
  Heist entry unless the profile can hold a golden card. Confirm the trigger.
- O11 Deck sizes beyond Q2b: lists longer than 30 at levels 6-8 (Heroic Anarii 31, Kazamon 31) and the finales (35 / 35 /
  40 / 40) are played whole; quantity lists at levels 1-3 are cut by the same uniform removal to 10 / 15 / 20. Confirm.
- O12 The Heist bundle buckets (`buckets.json#The Dalaran Heist`) were not re-checked against the wiki's current lists
  (research §4); used as they are.
- O13 Research §2a counts 47 quantity and 27 pool bosses, but its own pool lists and `retail-decks.json` give 48 and 26;
  the plan pins 48 / 26 (no boss missing: 74 in all). Note only.
- O14 Bob's pool: "draftable class minions" read as the shared catalog's draftable minions for the run's class (the
  combined tavern's "minion" pool without its act cost cap). Confirm.
