# Recon: combined Dungeon Run upgrade (repo head 00ec3fb, read-only)

Scope: what exists today for the combined ("Dungeon Run", fan-made) mode, and where each of the five design
targets lands (run-end rewards, one-way retail unlock sharing, every-card pool, 3 more starters per class,
new treasures/tavern/twists/bosses/powers). Every claim carries `path:line`. Counts marked (measured) come from
a scratch build of `engine/` at HEAD outside the repo (scratchpad/combo/eng + count/), not from the repo tree.

---------------------------------------------------------------------------------------------------------------
## 1. Entry and run lifecycle

### 1.1 Entry points
- Home screen: "Fan-made modes" label `plugin/NativeHomeUI.cs:216-218`; Dungeon Run takes over the Battlegrounds
  button (`Box.m_BattleGroundsButton`) `plugin/NativeHomeUI.cs:230-240`; Solo Adventures (retail) take the game
  modes button and open `NativeAdventureChooser` `plugin/NativeHomeUI.cs:245`.
- Native picker: borrows the retail dungeon-crawl flow (adventure BLACKROCK_CRASH 574, mode DUNGEON_CRAWL, keys
  389/390, art from DALARAN), ADVENTURER_PICKER portrait tray paged by 12, playmat deck pouch then power pouch
  `plugin/NativeDungeonRunPicker.cs:10-29`. Fed deck ids start at `0x5D520000` `plugin/NativeDungeonRunPicker.cs:73`.
- `EnsureFeed` builds the pouch feed from `DungeonRunRuntime.DecksFor/PowersFor`; a FIXED number of pouches
  (`deckSlots`) exists; placeholders fill gaps, Build Deck goes last on the Random pouch art, and a warning is
  logged when `deckSlots != feed.Count` `plugin/NativeDungeonRunPicker.cs:1015-1068`. Retail playmat has about 4
  pouches, so 6+ decks per hero do not fit today (see 5.4).
- Plank fallback UI: step enum `Class, Hero, Deck, Build, Power, Signature, Confirm`
  `plugin/NativeDungeonRunUI.cs:10-22`; locked deck/power rows show a hint line and `LockedChoiceLabel`
  `plugin/NativeDungeonRunUI.cs:615-644`; Victory/Defeat go to Summary `plugin/NativeDungeonRunUI.cs:547-548`;
  Summary lists `UnlockedThisRun` through `DungeonRunCatalog.UnlockName` `plugin/NativeDungeonRunUI.cs:934-946`.

### 1.2 Runtime (plugin side)
- `DungeonRunRuntime.EnsureLoaded` parses the embedded run/pool/npc/catalog/schedule/tavern/encounters JSON via
  `DungeonRunData.Parse`, drops client-unknown ids, runs `Validate`; failures become disabled reasons
  `plugin/DungeonRun/DungeonRunRuntime.cs:53-94`.
- `Save` getter: `DungeonRunStore.Load` -> `DungeonRunMigration.Upgrade` -> `RefreshUnlocks` -> resume
  `plugin/DungeonRun/DungeonRunRuntime.cs:111-140`; `Commit` `:143`; `Mutate` clones and restores on throw
  (rollback) `:156-169`; `RefreshUnlocks` `:172`.
- Choice feeds: `Classes/HeroesFor/SignaturesFor/DecksFor/PowersFor` `plugin/DungeonRun/DungeonRunRuntime.cs:186-229`;
  `BuildCandidates` = owned collectible engine cards with `DungeonRunBuild.CardReason == null` `:237-267`.
- `NewRun` refuses while an unfinished run is active, checks `BuiltListRefusal`, logs `DUNGEON_RUN new run`
  `plugin/DungeonRun/DungeonRunRuntime.cs:293-319`; `RecordFightOutcome` `:384-409`.
- Fights: `LocalLadder.StartRunFight` -> `StageRunFight(RetailDriverRules.OwnerCombined, ...)`
  `plugin/LocalLadder.cs:177-215`; `profile.ArmDungeonRun()` `plugin/LocalLadder.cs:264`; `FinishDungeonRun`
  `plugin/LocalLadder.cs:115-117`.

### 1.3 Run layer (pure C#, `plugin/DungeonRun/`)
- Phases `PreMatch, InMatch, TreasureDraft, BundleDraft, Victory, Defeat, Tavern, Modifier`; outcomes
  `Win, Loss, Tie, Concede, TurnLimit, Fault` `plugin/DungeonRun/DungeonRunState.cs:25-27`.
- `NewRun/NewRunCore`: deck/power unlock checks, Build Deck rules (`DungeonRunBuild.DeckReasons`), default
  schedule roll, `PowerChoices`, `BossSequence`, starter cards written as `DungeonRunDeck` records, `RollTwists`,
  `EnterNode` `plugin/DungeonRun/DungeonRun.cs:137-213`; `DefaultSchedule` `:229-239`.
- `RecordOutcome` `plugin/DungeonRun/DungeonRun.cs:1017-1049`; match-end planning (turn caps, escape, restart)
  `plugin/DungeonRun/DungeonRun.Outcomes.cs:32,55,68`.
- `RecordActWin`: majors++, last node -> `Finish`, `GrantEncounterReward` `plugin/DungeonRun/DungeonRun.cs:1145-1162`.
- `Abandon` = defeat `plugin/DungeonRun/DungeonRun.cs:1165-1169`.
- `Finish` `plugin/DungeonRun/DungeonRun.cs:1182-1213`: sets Victory/Defeat; hero stats updated ONLY for random
  seed runs (Runs, Wins, BestFloor = max(Floor), MajorsCleared); adds archive entry; `UnlockedThisRun =
  RefreshUnlocks(...)`. **Nothing touches `LocalProfile`: no gold, dust, packs, cards.**
- Run fights never pay: `LocalMatchRecord.DungeonRun` -> `NeverSettles` `plugin/LocalProfile.cs:97-100`, dropped
  at settlement `plugin/LocalProfile.cs:960-971`. Design rules R12 isolation `docs/design/dungeon-run.md:150-156`
  and R13 "no currency and no cards" `docs/design/dungeon-run.md:158-176` (must be amended for the reward target).
  Pinned by `tests/progression/DungeonRunProfileChecks.cs` (run fight NeverSettles, no settle).

### 1.4 Save file
- File `dungeon-run.xml` in the profile directory (`LocalLadder.Profile.DirectoryPath`); backup
  `dungeon-run.v<N>.xml` before upgrade; newer version refused; temp file + `File.Replace`
  `plugin/DungeonRun/DungeonRunState.cs:593-663`.
- Root `DungeonRun`, `CurrentVersion = 6`, `OldestVersion = 1` `plugin/DungeonRun/DungeonRunState.cs:570-590`;
  version history comment `:7-22`; migration v1->6 idempotent `plugin/DungeonRun/DungeonRunMigration.cs:8-90`.
- `DungeonRunState` fields `plugin/DungeonRun/DungeonRunState.cs:315-501` (Seed, TypedSeed, BuiltDeck `:336`,
  Class, StarterDeck, Hero, Power, Shrine, Signature, Floor, Phase, Schedule, Node, MajorsCleared `:376`, Cards,
  ActiveRules, Tavern, Loadout, PowerChoices `:438`, BankedGold `:442` (in-run tavern gold, not profile gold),
  Restart* `:460`, Deck, Treasures, BossSequence, BucketTakes, BundleCooldowns, Drafts, Matches,
  UnlockedThisRun `:483`).
- `DungeonRunHeroStats {Class, Runs, Wins, BestFloor, MajorsCleared}` `:504-515`; `DungeonRunArchiveEntry`
  `:517-539`; `DungeonRunProfile {MajorsCleared, Heroes, Unlocked, Archive (cap 200), BossDamage}` `:542-568`.
- Safe-add rule: append-only attribute with `ShouldSerializeX()` returning false at default, no version bump
  (step-9 / BuiltDeck precedent) `docs/design/dungeon-run.md:441-464`; HANDOFF rule "New save fields are
  append-only with ShouldSerialize guards", never bump the save version outside close-out `HANDOFF.md:1376`.
  A reward receipt list or a "retail imported" set fits this pattern on `DungeonRunProfile`.

---------------------------------------------------------------------------------------------------------------
## 2. Between-run unlocks today

### 2.1 Mechanism
- Condition record `DungeonRunCondition` `plugin/DungeonRun/DungeonRunData.cs:440-449`; unlock table
  `Unlocks` `:472`.
- `IsUnlocked(profile, key)` `plugin/DungeonRun/DungeonRun.cs:60-61`; `Holds` evaluates `floorReached`
  (BestFloor), `runsWon`, `classesWon`, `majorsCleared`, optional class scope, `allOf/anyOf`
  `plugin/DungeonRun/DungeonRun.cs:89-99`; `RefreshUnlocks` adds newly held keys to `profile.Unlocked` and
  returns them `:102-107`; refusal texts `:112-117`.
- Unlocks are derived purely from `DungeonRunProfile` stats; seeded/typed runs do not count (`Finish`,
  `plugin/DungeonRun/DungeonRun.cs:1182-1213`). `profile.Unlocked` is monotone (add-only) - a natural place to
  union in retail-derived keys.

### 2.2 Data (`data/dungeon-run/run-v1.json`)
- `classUnlocks {floor3, floor4, floor5, win: anyOf[runsWon 1, majorsCleared 1]}` expanded to
  `<rowid lower>_<step>` for EVERY row of `data.Classes` (class rows + catalog rows + hero rows)
  `plugin/DungeonRun/DungeonRunData.cs:732-744` -> 33 rows x 4 = 132 generated keys + 17 explicit `unlocks`
  (`challenge` = classesWon 4; per dual row `bosses5` = floorReached 6, `majors2/3/4`). Legacy keys
  `plugin/DungeonRun/DungeonRunData.cs:745-761`.
- What is gated (computed from run-v1/pool-v1):
  - decks: `<row>_floor3` (24 + 9 TRLA), `<row>_floor5` (24 + 9), `<row>_win` (13), ungated 61.
  - powers: `<row>_floor4` (24 + 3 `gila_*_floor4`), `<row>_win` (24) via class-row `powerUnlocks`.
  - treasures: 20 Tombs signatures gated by `<row>_bosses5/floor5/win/majors2/majors3`; signature upgrade by
    `<row>_majors4` (`upgradeUnlock`) `plugin/DungeonRun/DungeonRun.cs:253-270`.
  - bosses: `hollow_sovereign` unlock `challenge`; boss pools filter by `IsUnlocked`
    `plugin/DungeonRun/DungeonRun.cs:520-532`, `plugin/DungeonRun/DungeonRun.Economy.cs:175`.
  - NOT gated: class rows (always all, `AvailableClasses` `plugin/DungeonRun/DungeonRun.cs:67`), hero rows
    (`AvailableHeroes` `:74-79`), shrines, shrine upgrades, teammates, tavern options, catalog entries, normal
    treasures (treasure offers filter by scope/offered/admission only, `TreasurePool`
    `plugin/DungeonRun/DungeonRun.cs:804-818`, `TreasureOfferedOn` `plugin/DungeonRun/DungeonRun.Economy.cs:51-52`).
- `AvailableDecks/AvailablePowers` `plugin/DungeonRun/DungeonRun.cs:82-87`.
- Picker catalog (display, not the draft): counts `plugin/DungeonRun/DungeonRunCatalog.cs:146`, deck
  Unlocked/UnlockHint `:214-224`, powers `:239-244`, hint `:271-280`, `UnlockName` `:306-318`.
- Pinned: `verify/.../c-runlayer/Program.cs:66` "class ladder expands to 44 keys + challenge" (non-catalog data,
  45 unlocks); per-floor unlock checks `:176-254`. Adding rows or steps changes this pin.

---------------------------------------------------------------------------------------------------------------
## 3. Retail adventure progress and mapping to combined ids

### 3.1 Store
- `plugin/DungeonRun/Retail/RetailAdventureStore.cs:9-33`: `RetailAdventureRecord {Adventure, Mode, Run,
  Progress}`, root `RetailAdventures` Version 1, `For(adventure, mode)`; file `retail-adventures.xml` `:37`
  (same profile directory); Load/Save/Clone/Restore.
- Runtime: adventure keys LOOT, GIL, TRL, DALARAN, ULDUM `plugin/RetailAdventureRuntime.cs:24-34`;
  `[Adventures] UnlockEverything` opens content but grants nothing `:38-40`; load/save `:144`, `:179`;
  `Record(adventure, mode)` `:188`; `NormalProgress/HeroicProgress` `:361/368`; `ChapterOpen/HeroicOpen`
  `:387-429`; `FinalChallengeOpen` `:499`.

### 3.2 Progress record (`plugin/DungeonRun/Retail/RetailProgress.cs`)
- Types `RetailCount, RetailOwed {Id, Kind, Set, Count, Utc, Card}, RetailChapterCount, RetailHeistLoadout,
  RetailPlagueHealth, RetailPlagueWin, RetailKey` `:11-69`.
- `RetailProgress` fields: Crowns, RunWins, BossWins, CardBackGranted, Owed, ClientKeys, ShrineOffer,
  ShrineChosen, ChaptersWon, ChapterWins, Counters, AnomalyOn, AnomalyPreview, Loadout, PlagueHealth,
  PlagueWins, ChaptersFought `:71-139`.
- `RecordFight` `:177-220`; `RecordRunEnd` (crown, card back, owed) `:227-274`; `RecordFinalChallengeEnd` `:317`;
  `Met` conditions (all-classes-won, run-won, all-chapters-won) `:335-344`; `EnsureGranted` (owned-all-chapters,
  golden Zayle) `:370`; `HeroicChapterOpen` `:382`.
- Unlock predicates usable for mapping: `DeckOpen` (BossWinsOf(class) >= deck.BossWins), `PowerOpen`
  (CounterOf(counter) >= value) `:386-391`; `ChapterOpen` `:500-510`; `SignatureOffered` (free / boss-wins /
  plague-lord-damage counter / run-wins; Sr upgrade at PlagueWins count) `:516-524`. Sig condition parse
  `plugin/DungeonRun/Retail/RetailAdventureData.cs:630`.
- Grants: `GrantRewards` -> card back via `LocalProfile.GrantAdventureCardBack`, owed only logged
  `plugin/RetailAdventureRuntime.cs:815-845`; popup "Rewards owed (recorded on this profile; they cannot be
  opened here yet)" `plugin/NativeAdventureDriver.cs:591-600`.

### 3.3 Retail data (data/retail-adventures/*.json) and combined counterparts
| Retail | Retail unlockables | Combined rows (run-v1/pool-v1) | Mapping |
|---|---|---|---|
| LOOT 414 (mode 5) | 9 heroes HERO_0x; basic power, `upgradedPower` AT_132_*; crowns per class; card back 119 (all-classes-won); no decks/powers/owed | 11 class rows ladder + 44 LOOTA treasures | crowns/run wins per class -> class-row `floor*`/`win` keys; AT_132 upgraded powers have no counterpart |
| GIL 423 | 4 hunters (ROGUE GILA_500h3, WARRIOR GILA_600h, HUNTER GILA_400h, MAGE GILA_900h); crowns; final challenge mode 6 `gila_61_hagatha` (gate all-classes-won); card back 131 | 4 GILA hero rows: decks `mh_*` + build; extra basic power `gila_*_floor4` (GILA_900h only CS2_034) | hunter run win -> `gila_<h>_floor3/floor5/floor4`; no final-challenge counterpart |
| TRL 432 | 9 Rikkar forms TRLA_209h_*; 27 shrines, 3 offered per run (no unlock); crowns; card back 153; 54 companions; 9 shrine upgrades | 9 TRLA hero rows: decks `rumble_<cls>_<shrine>` x3 + build (floor3/floor5), basic power only | crown per class -> `trla_209h_<cls>_floor3/floor5`; shrine offer not modelled |
| DAL 438 (modes 5/7) | 9 heroes (DALA_Squeamlish druid, ...); decks per class bossWins 0/5/10/15 (subkeys 82-98); powers via counters (DALA_Druid_HP1 choose-one-played 15, HP2 attack-gained 25, ...); 5 chapters; Heroic gate chapter-normal-won; crownPerChapter; card backs 168/169; owed dal-ch1..5-ros (3 RoS packs each), dal-golden-classic (1 Golden Classic pack), dal-golden-zayle (golden DAL_800) | 9 DALA hero rows: decks `heist_<cls>_1..3`, `heist_<cls>_random`; powers HP1 (`dala_<hero>_floor4`), HP2 (`_win`) | `DeckOpen` per deck -> heist deck key; `PowerOpen` -> HP key; one-to-one shape |
| ULD 513 | 4 explorers (MAGE[MAGE,ROGUE] ULDA_Reno, PALADIN[PALADIN,SHAMAN] Finley, DRUID[DRUID,PRIEST] Elise, HUNTER[HUNTER,WARRIOR] Brann); decks bossWins 0/8/16/24; HP2/HP3 via counters (Reno combos-activated 30, spell-damage-dealt 250); signatures (Reno ULDA_203 free, 201 boss-wins 5, 204 plague-lord-damage 50, 016 run-wins 1 -> upgrade 021 at 4 plague wins, 206 run-wins 2, 207 run-wins 3; Finley 502/501/505/015->020/507/010; Elise 303/305/003/017->022/302/304; Brann 401/402/404/018->023/002/405); Plague Lords; Heroic; card backs 178/179; owed uld-ch1..5-sou (3 SoU packs), uld-golden-classic | 4 catalog rows MAGE_ROGUE/PALADIN_SHAMAN/DRUID_PRIEST/HUNTER_WARRIOR: decks `tombs_*` (floor3/floor5/win random), HP2 floor4, HP3 win (Elise order HP1, HP3, HP2), 20 signatures gated `bosses5/floor5/win/majors2/majors3`, upgrade `majors4` | closest shape; each signature has a 1:1 combined key |

- No counterpart anywhere: crowns as such, card backs, owed packs, Heroic, chapters, retail counters, LOOT
  AT_132 upgraded powers, TRL shrine offer, GIL final challenge.
- One-way sharing has no code today: nothing reads `retail-adventures.xml` from the combined runtime. A pure
  projection `RetailProgress -> set<combined unlock key>` unioned into `profile.Unlocked` (never writing the
  retail store) needs a mapping table; `plugin/DungeonRun/Retail/RetailKeys.cs` is the existing projection
  helper (retail -> client keys) to mirror.

---------------------------------------------------------------------------------------------------------------
## 4. Draft catalog and buckets

### 4.1 Data
- `data/dungeon-run/catalog-v1.json`: `cards` index 1980; `catalogVersion 1`; 506 entries (52 fixed legacy +
  454 pool; 452 offerable, 2 withdrawn); `poolBundlesHash`; source hashes; summary (admittedDistinctIds 1798,
  admittedReferences 6508, excluded 1 validator:class, customBuckets 14 (104 cards), dualClassEntries 88,
  perAdventure DR 108 / MH 44 / RR 92 (90 offerable) / DH 108 / ToT 88 / SoloStone-curated 14).
- Entry schema: id, label, labelKey, classes, themes, draw fixed|pool, legacy, offerable, avgCost, weight,
  distinct, requires, provenance, members[{id, wikiId, grant, weight}], excluded.
- Also `data/dungeon-run/pool-v1.json` `bundles` 52 (legacy non-catalog runs).

### 4.2 Generator (never hand-edit output, `HANDOFF.md:1348-1350`)
- `tools/dungeon-run-catalog/README.md`, `Program.cs` (794 lines), `Encounters.cs`. Membership = curated
  original bucket lists `data/dungeon-run/reference/buckets.json` (440 labels, reprint alternates) - NOT tag or
  mechanic rules. Checks: engine:missing, engine:unscripted, admission, validator (`PoolCardReason`), rune-cost,
  curation exclusions; fewer than 3 members -> withdrawn. `curation.json` holds labelFixes, grantHeroes,
  distinct, themes (137), adaptations, customBuckets (14 DK/DH).
- New buckets for unsupported playstyles = new `customBuckets` in curation.json (provenance SoloStone-curated)
  or new reference lists; both re-run the tool and repin c-catalog.

### 4.3 Load and draw
- `ParseCatalog` `plugin/DungeonRun/DungeonRunData.cs:825`; `StaleCatalog` `:868`; `PoolBundlesHash` `:895`;
  catalog-only content dropped without catalog `:796-814`.
- `OpenCatalogDraft`: eligible for loot classes, takes < `MaxTakes`, cooldown; weight = weight x affinity x
  BandMult x dualMatch; 3 slots (pity / weighted / coverage); `DrawCards`
  `plugin/DungeonRun/DungeonRun.cs:1540-1611`; `MaxTakes` `:1617`; `DrawCards` 3 weighted cards per pool offer
  `:1624-1642`. Draft knobs `draft {bucketMaxTakes 3, dualMatchWeight 2}` in run-v1.json.

### 4.4 Legality gates (where "every card legal" collides)
- `DungeonRunValidator.PoolCardFailures` `plugin/DungeonRun/DungeonRunValidator.cs:63-96`:
  `:73` `AddedCards.Contains(id)` -> WaveCardCode "a card a wave added, never offered";
  `:75` `WaveGate.Implemented`; `:76` `policy.AllowsCard` ("not-in-active-meta"); then tag 997, sideboard, Aya,
  admission, class. `PoolCardReason` `:102`.
- Waves: `engine/SabberStoneCore/src/CardSets/Client/AddedCards.cs:10-30` (waves 1-10 cards playable, never
  offered), `Contains` `:1126`, `WaveGate.Holds/Implemented` `:1198-1214`.
- Engine side: `DungeonRunSetup` sets `config.RunPoolsLegacy = true`
  `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunSetup.cs:630`; `GameConfig.cs:425`;
  `Model/MatchRandomPools.cs:112`; `Model/Game.cs:140-150` (random-card pools inside run games stay legacy).
- Wild spec explicitly parks this: non-goal "The combined adventure's progression (parked until this lands)",
  anti-goal "combined mode change behaviour (their frozen legacy pools stay; wave cards stay out of them)"
  `docs/superpowers/specs/2026-12-07-wild-format-and-old-expansions-design.md:43-53`. The upgrade must amend it.

### 4.5 Wild-legal API
- `WildFormat.IsWildLegal(Card)` `engine/SabberStoneCore/src/Model/WildFormat.cs:143-152`: DeckCard
  (collectible + Implemented), not ignored/neverWild, wave card only if its set is opened, set opened |
  alwaysWild | Standard. Doc `:17-24`; `IsOpened` `:135`; `Lifts` `:155`; `SetCards` `:161`; `DeckCard` `:245`.
- `data/formats/wild-v1.json`: 38 sets; opened 9 (NAXX, BRM, OG, KARA, GANGS, UNGORO, ICECROWN, LOOTAPALOOZA,
  GILNEAS); alwaysWild 4; ignored 2; neverWild 5.
- For a DR pool card, "legal and working" = `WildFormat.IsWildLegal` AND `WaveGate.Implemented` AND
  `DungeonRunAdmission.Classify(...).Admitted` (or simply `DungeonRunValidator.PoolCardReason == null` once
  `:73/:76` are relaxed for wild-legal cards).

### 4.6 Counts (measured, engine at HEAD)
- Cards.All 16983; collectible 7577; deck cards 7538; Implemented 7538 (every collectible deck card);
  WaveGate-implemented 7330; Standard 1188; `OfflinePoolPolicy.AllowsCard` 7403 (active meta violet-hold);
  AllowsCard and not AddedCards 3294; wave AddedCards (implemented collectible) 4110; Wild-legal 2489.
- Catalog distinct ids (members + fixed) 1859; of these Wild-legal 1199 (summary says 1798 admitted).
- Per class deck / implemented / wild-legal / allows-and-not-added:
  DK 268/268/93/94; DH 350/350/75/76; DRUID 533/533/170/233; HUNTER 529/529/170/230; MAGE 524/524/172/232;
  NEUTRAL 2108/2108/757/1033; PALADIN 534/534/174/238; PRIEST 545/545/172/232; ROGUE 527/527/173/230;
  SHAMAN 515/515/164/220; WARLOCK 534/534/173/222; WARRIOR 531/531/171/229; INVALID 40/40/25/25.
- Per set wild-legal: CORE 133; EXPERT1 238/245; HOF 23/24; NAXX 30; BRM 31; OG 134; KARA 45; GANGS 132;
  UNGORO 135; ICECROWN 135; LOOT 135; GILNEAS 129; CORE_MODERN 289; Standard sets 1946/1952/1957/1980/1988 all;
  GVG, TGT, LOE, BOOMSDAY, TROLL, DALARAN, ULDUM, DRAGONS ... 0 (not opened yet).
- Rarity implemented / wild-legal: COMMON 2762/913; RARE 2059/642; EPIC 1213/417; LEGENDARY 1229/384;
  FREE 275/133.
- Consequence: "every card legal (Wild-scale)" today means at most 2489 cards; the 7538 implemented set is
  larger only because wave AddedCards (4110) exist, which are deliberately never offered. Which of the three
  sets is the target needs a decision.

---------------------------------------------------------------------------------------------------------------
## 5. Starter decks and Build Deck

### 5.1 Data
- `data/dungeon-run/pool-v1.json`: `starterDecks` 44 = 11 classes x (3 fixed + 1 `<cls>_build`); bundles 52;
  bossDecks 18. Deck schema {id, class, name, description, unlock, treasureTags, cards[10] | generator |
  build + displayCard DALA_800, shrine}. Across all rows: 103 fixed decks of 10 cards, 24 build, 9 random-class,
  4 random-dual (catalog starter decks: `catalogStarterDecks` 96 in run-v1.json).
- Deck row parse `plugin/DungeonRun/DungeonRunData.cs:765-793`; class row parse (classes, catalogClasses,
  heroRows) `:606-653`. Class row example DRUID {id, name, hero HERO_06, powers[3], powerUnlocks, decks[4]}.
- `rules {floors 8, starterSize 10, deckOptions 3, powerOptions 3, ...}` in run-v1.json.

### 5.2 Validator constraints (block "3 more starters per class")
- Deck checks `plugin/DungeonRun/DungeonRunValidator.cs:300-359`: build deck rules, generated pool size, fixed
  deck exactly `StarterSize`, `PoolCard` on each card, rune <= 3.
- Class checks `plugin/DungeonRun/DungeonRunValidator.cs:411-505`: class rows need powers == PowerOptions;
  **class row must have exactly DeckOptions (3) fixed decks** `:483-489`; hero rows 1..3; exactly one build-able
  deck, and it is last `:491-493`; signatures checks.
- So 6 fixed decks per class means changing `DeckOptions` semantics (or adding a second count), the validator
  rule, the picker pouch count, and every suite that reads DeckOptions/StarterSize (section 8).
- Starter cards pass `PoolCard` -> same wave/meta gates as 4.4; historical meta recipes that use non-opened
  Wild sets (GVG, TGT, LOE...) or wave cards will be refused until those gates move.

### 5.3 Build Deck
- `DungeonRunBuild.CardReason` (missing, wave card, not collectible, hero, fabled/companion, rune-class, then
  `PoolCardReason` with catalogRun) `plugin/DungeonRun/DungeonRunBuild.cs:18-31`; `DeckReasons` (size, 2 copies,
  1 legendary, owned, runes <= 3) `:40+`. Build pool = owned collectible non-wave cards passing
  policy/WaveGate/admission/class (`BuildCandidates` `plugin/DungeonRun/DungeonRunRuntime.cs:237-267`).
- Plank Build Deck `HANDOFF.md:344-387`; collection-manager editor `plugin/NativeDungeonRunEditor.cs`
  (deck ids 900000300..399; switches EnableCountLabelHook / EnablePageFilterHook / EnableHeroClassesHook;
  `DungeonRunEditor.DualAndDkInEditor` true) `HANDOFF.md:389-508`.
- Build Deck already exists per class row (`<cls>_build`), per TRLA/GILA hero row; "build-your-own" target is
  largely present, only its pool widens with section 4.

### 5.4 UI capacity
- Native playmat pouch count is fixed; mismatch only warns `plugin/NativeDungeonRunPicker.cs:1055-1068`. Plank
  UI lists rows without a hard cap (`plugin/NativeDungeonRunUI.cs:615-644`). 6 fixed + build = 7 per hero needs
  paging or a second pouch page in the native picker.

---------------------------------------------------------------------------------------------------------------
## 6. Profile economy

- Balances: `GoldBalance` `plugin/LocalProfile.cs:286`; `UnopenedPacks` (List<LocalPackCount>{PackType, Count})
  `:287`; `DustBalance` `:315`; accessors `:638-645`. Mutations go through `CommitChange(next => ...)`.
- Match settlement: gold `plugin/LocalProfile.cs:1009`; pack reward `AddPacks(next, packType, 1)` `:1011-1015`;
  dust `:1111`; `BuyPack` `:1124`; `OpenPack/BeginNativePack(s)` `:1132-1154`; `MatchReward` (RewardV4..V7,
  GrindTier scaling) `:2604-2617`, V3 comment `:2596-2603`.
- `plugin/LocalEconomy.cs:56-57` MatchDust 0, PackPrice 100; V2 reward 50 win / 25 loss + bonus <= 40, pack on
  great win `:115-129`. `plugin/GrindTiers.cs:11-31` gold/dust scaling.
- Precedents for a one-shot grant with receipt:
  - Adventure card back: `GrantAdventureCardBack(adventure, reward, cardBackId)` with `LocalAdventureGrant`
    receipt `plugin/LocalProfile.cs:3031-3044`.
  - Achievements: `ApplyAchievementGrant` (gold, dust, `AddPacks` Standard, card back, receipt)
    `plugin/LocalProfileAchievements.cs:133-146`.
  - **Best fit - Arena run end**: `SettleArenaMatch/PayArenaReward` pays gold + dust + PackTypes with an
    `ArenaReceipt` (cap 20) `plugin/arena/ArenaService.cs:139-160`; reward table
    `plugin/arena/DraftRules.cs:173-180`; `ArenaReward` contract `plugin/arena/ArenaContract.cs:16-22`.
- Ledger checks: `AddPacks` `plugin/LocalShop.cs:1153`; `ValidateV10` typed pack ledger (known pack types only,
  <= 1,000,000) `:1193-1202`; ownership vs receipts (card backs must match receipts, "Ownership differs from
  purchase receipts.") `:1490-1499`. Gold/dust balances are not reconciled against receipts, packs must use a
  known type.
- Pack types: `FairPackRules.Standard "STANDARD"`, `Legacy "LEGACY"` `plugin/FairPackRules.cs:31-32`;
  `PackTypes`, `NewestSet` `:54-55`; `PlannedWildPackTypes/WildPackTypes/AllPackTypes/IsWildType` `:83-87`.
  Retail owed packs (RoS, SoU, Golden Classic) have no matching known type -> they can be delivered only as a
  substitute type or after adding types.
- Test cheat `GrantGoldForTest` `plugin/LocalProfileCheats.cs:96`. No daily earn caps exist (only daily backup
  retention `plugin/LocalProfile.cs:3287`).
- Hook point for run-end rewards: `DungeonRun.Finish` (`plugin/DungeonRun/DungeonRun.cs:1182-1213`) is pure and
  has no profile; the grant belongs in the plugin caller (`LocalLadder.FinishDungeonRun`
  `plugin/LocalLadder.cs:115-117` / `DungeonRunRuntime.RecordFightOutcome`
  `plugin/DungeonRun/DungeonRunRuntime.cs:384-409`), keyed by run seed for idempotency, only for random-seed runs
  (same rule as stats).

---------------------------------------------------------------------------------------------------------------
## 7. Adding content

### 7.1 Engine content registry
- `RunContentKind {HeroPower, PassivePower, Effect, PassiveTreasure, ActiveTreasure, Hero}`
  `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunContent.cs:17-34`; `RunContent` fields (Key,
  ShellId = borrowed unscripted client entity, Name, Text, Cost, HeroHealthBonus, OpeningHandBonus, EffectKey,
  OnMatchStart ...) `:40-78`; `Add` (unique key and shell) `:104-112`; `Power` builder `:124-133`.
- Per-adventure files: `DungeonRunActives.cs` (Active builder `:43`), `DungeonRunHeist*`,
  `DungeonRunMonsterHunt*`, `DungeonRunTombs*`, `DungeonRunShrines.*`, `DungeonRunEncounters.F01-F25`,
  `DungeonRunTavern.cs`, `DungeonRunCardsGen.cs` (all under engine/SabberStoneCore/src/CardSets/DungeonRun/).
- New content needs a shell id (an unscripted client entity) - no new client assets possible (No Blizzard
  files rule, AGENTS.md).

### 7.2 Data rows
- Treasure: `treasures` row in run-v1.json (fields unlock, upgradeUnlock, scope, pool, runs, shared, reward,
  signature, offered `plugin/DungeonRun/DungeonRunData.cs:655-676`) + a `RunContent` entry.
- Tavern: `data/dungeon-run/tavern-v1.json` options {id, op, target, cost, weight, weightByAct, runs,
  maxPerRun} (24 options); `plugin/DungeonRun/DungeonRunTavern.cs`; engine `EncounterRules.Tavern.cs`.
- Twists/anomalies: `data/dungeon-run/schedule-v1.json` rules [{id, kind anomaly|twist, provenance, scope,
  effect, weight, status}] (44) + per-act twist pools; engine `Actions/EncounterRules*.cs`. Schedule v4,
  defaults acts-v4h / acts-v4t, poolSets mix-1..6, major-1..3, modifiers 4.
- Bosses: retail-derived `data/dungeon-run/reference/encounters/F<NN>.json` -> tool -> `encounters-v1.json`
  (255 encounters, 296 decks, 4 rejected; fields id, name, provenance, family, hero, power, tier, health, flags,
  incompatibleModifiers ...). Custom bosses: run-v1.json `bosses` (20) + pool-v1 `bossDecks` (18).
- Hero powers: class-row `powers[]` + `powerUnlocks`, content `Power` builder.
- Admission: `AdmitScope {Player, Boss, Generated, Rule}` `plugin/DungeonRun/DungeonRunAdmission.cs:10-27`;
  `AdmissionRule` `:30-66`; `ById` `:1001`; `Classify` `:1046`; per-family `DungeonRunAdmission.F<NN>.cs`.
  New content must be admitted or it is filtered from offers (`TreasureOfferedOn`
  `plugin/DungeonRun/DungeonRun.Economy.cs:51-52`).

### 7.3 Bars and rules
- Completion bar: script + a regression that plays it in a real engine game through run setup, fair AI
  piloting, 0 faults / fallbacks / swallowed; admitted or rejected with a reason `HANDOFF.md:35-40`.
- Per-family file rules, tag reservations, never-do list `HANDOFF.md:1360-1377`; never hand-edit generated
  files (encounters-v1, catalog-v1, ledger, dungeon-run-catalog.md, tool-owned curation lists)
  `HANDOFF.md:1348-1350`.
- HANDOFF adventure sections for reference: 3.9 Monster Hunt `HANDOFF.md:670`, 3.10 Rumble `:784`, 3.11 Heist
  `:860`, 3.12 Tombs `:996`, 3.13 Wild W0 `:1165`, W1 `:1241`.

---------------------------------------------------------------------------------------------------------------
## 8. Tests that pin the combined mode

### 8.1 verify/ suites (HANDOFF section 4: build-all.sh, gen.sh, final.sh; baselines verify/baseline/runs, bp)
- audit-verify: c-acts (golden sequences, ReleasedShapes), c-admission (4117), c-catalog (127 checks; pins
  506 / 452 / 2 / 52, 6508 refs, byte-identical tool output, legacy runs identical `Program.cs:74`, `:205-218`,
  `:508`), c-content, c-deckops, c-runlayer (244; unlock keys `Program.cs:66`, `:176-254`), randplay, selfplay.
- p6f15: c-heroes, c-heroes-F6/F9/F14, c-starters-F10, c-treasures-F*, c-dkdh-supply, c-upgrades.
- p7*, p8f01-25 (encounter families).
- p9: c-sched-9 (BD1-31 build deck), c-econ-9 (W1 "116 loadouts"), c-longrun-9, c-gen-9, c-rules-9, c-ends-9,
  c-bosspilot-run.
- adv: c-retail-* (retail adventures). wild: c-wild-exposure.
- Read DeckOptions/StarterSize: c-catalog, c-sched-9, c-runlayer, c-enc-23, c-bosspilot-encounter, c-enc-model,
  c-enc-08.
- Read unlocks: c-econ-9, c-sched-9, c-starters-F10, c-treasures-F11, c-heroes-F14/F9/F6, c-runlayer, c-enc-25.
- c-econ-9 "116 loadouts" counts class/hero x deck x power combos -> moves with every new starter or power.

### 8.2 tests/ (python3 tests/run.py, suites listed `tests/run.py:114-208`)
- `tests/progression/DungeonRunProfileChecks.cs` - run fights NeverSettle, nothing settles (must change for
  rewards).
- `tests/engine-proof` retail proofs (HeistRetailProof, MonsterHuntRetailProof, RumbleRetailProof,
  TombsRetailProof, RetailPlayReq*).
- `tests/native-bindings-logic/DungeonRunStandIns.cs`; native-match; standard-native csproj links;
  transport-invariants.
- AGENTS.md: do not re-record goldens to pass; R7 + live drag for changes to what a played card sends.

---------------------------------------------------------------------------------------------------------------
## 9. Card data

- `facts/violet-hold-2026-09.json`: schemaVersion 1, meta, 8333 card rows {id, dbf, name, tags [[tag, value]]},
  overlay {sourceBuild, exportSha256, cards}. Generated by `tools/gen_card_facts.py` (`--check`);
  `facts/README.md` documents waves 1-10 exceptions; wave lists `facts/generator/violet-hold-2026-09.json`;
  drift reports `facts/drift`. Embedded into the engine via the engine csproj (line 51).
- Engine exposes `Card.Set/Class/Rarity/Collectible/Implemented`; `WildFormat` (4.5); `OfflinePoolPolicy.Load()
  .IsStandard/AllowsCard` (active meta violet-hold).
- Data rules: one facts file per meta, nothing from a client (AGENTS.md "Card data lives in facts/").
- Historical meta recipes for new starters: no recipe store exists in the repo; deck lists would be new data
  under `data/dungeon-run/` (pool-v1.json `starterDecks`), validated by section 5.2 rules.

---------------------------------------------------------------------------------------------------------------
## 10. Change map (where each target lands)

1. Run-end rewards: plugin caller of `Finish` + new `LocalProfile` grant with receipt (Arena pattern
   `plugin/arena/ArenaService.cs:139-160`); amend R13 `docs/design/dungeon-run.md:158-176`; update
   `tests/progression/DungeonRunProfileChecks.cs`; pack type must be known to `ValidateV10`
   `plugin/LocalShop.cs:1193-1202`.
2. Retail unlock sharing: read-only load of `RetailAdventureStore` (`plugin/DungeonRun/Retail/RetailAdventureStore.cs:37`),
   mapping table (section 3.3), union into `RefreshUnlocks` (`plugin/DungeonRun/DungeonRun.cs:102-107`) without
   writing retail; seeded-run rule irrelevant (source is retail).
3. Every card legal: relax `PoolCardFailures` `:73/:76` for the chosen set, `RunPoolsLegacy`
   (`DungeonRunSetup.cs:630`), amend Wild spec `:43-53`; new buckets via curation.json customBuckets + tool
   rerun; repin c-catalog, c-admission, c-wild-exposure.
4. 3 more starters per class: pool-v1 `starterDecks` (33 new x 10 cards), validator `:483-489`, `DeckOptions`
   semantics, picker pouch paging `plugin/NativeDungeonRunPicker.cs:1015-1068`, unlock keys for new decks
   (new `classUnlocks` steps -> c-runlayer 44 pin), c-econ-9 loadout count.
5. New treasures / tavern / twists / bosses / powers: section 7 per kind, each needing admission + a playing
   regression (`HANDOFF.md:35-40`).
