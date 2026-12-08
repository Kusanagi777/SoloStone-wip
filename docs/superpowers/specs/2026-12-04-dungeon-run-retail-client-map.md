# Retail Dungeon Run: client map (addendum to the retail solo adventures design)

Binding for every client member the plan's Tasks 7, 10, 11 and 12 name. Read against the owner's 37.0 reference
`Assembly-CSharp.dll` (the build `dev-update` targets), decompiled with ilspycmd 11.2 on 2026-12-04; the decompiled
sources stay in the scratchpad (`dr/dec/`, `dr/dec/full/`, IL in `dr/dec/il/`) and are never committed. Each fact names the
member and the IL offsets it rests on (`IL_xxxx` inside that member's body). Client data rows are from
`data/dungeon-run/reference/client-tables.json` (build 254477; the owner's 37.0 rows are read at run time, Task 11 checks
row 1158 again).

Plugin check baseline (Task 1, branch `wip/retail-dr` at 74acb99, `plugin-check.sh`): Installer build **0 errors,
76 warnings**; default build 0 errors, 15 warnings; Mono guard PASS (0 new references, 23 assumed). Later tasks keep the
Installer warning count at 76.

Facts that hold everywhere below:
- AdventureData 1158 (LOOT 414, mode DUNGEON_CRAWL 5): `startingSubscene` 5 (DUNGEON_CRAWL), server key 24
  (`ADVENTURE_DATA_SERVER_LOOT`), client key 42, `dungeonCrawlSaveHeroUsingHeroDbId` 0, `dungeonCrawlPickHeroFirst` 0,
  `dungeonCrawlSkipHeroSelect` 0, `dungeonCrawlMustPickShrine` 0, `dungeonCrawlSelectChapter` 0,
  `dungeonCrawlDisplayHeroWinsPerChapter` 0, `dungeonCrawlIsRetireSupported` 0, `dungeonCrawlShowBossKillCount` 1,
  `ignoreHeroUnlockRequirement` 0, `bossCardBackId` 119, `prefabShownOnComplete` empty. WING 1644 `dungeonCrawlBosses` 8.
  SCENARIO 2663 (the only LOOT scenario, wing 1644, ruleType 1 = `Scenario.RuleType.CHOOSE_HERO`, no player-1 deck).
- The client reads both keys through `GameSaveDataManager.GetSubkeyValue`; `SaveSubkeyToLocalCache(SubkeySaveRequest)`
  (private; IL_0001-IL_0054: `m_gameSaveDataMapByKey[request.Key][request.Subkey]` set through
  `SetGameSaveDataValueFromRequest`) writes the memory cache only. It is the only writer the driver uses.

## §A Entry: HUB Modes to the Solo Adventures chooser to Dungeon Run

1. `Box.OnModesButtonPressed(UIEvent)` fires `FireButtonPressEvent(ButtonType.GAME_MODES)` (IL_0031) when logged in and no
   dialog shows. `Hub.OnBoxButtonPressed` routes it to `Hub.HandleGameModesButtonPressed()` (IL_002e), which is
   `SceneMgr.SetNextMode(Mode.GAME_MODE)` (IL_0005 `ldc.i4.s 16`... IL_000b; mode 16 is GAME_MODE in this build's
   SceneMgr.Mode, the value both `HandleGameModesButtonPressed` and `AdventureChooserTray.BackToGameModes` load).
2. GAME_MODE scene: `GameModeDisplay.NavigateToSelectedMode()` checks `CanEnterMode` (IL_002e), parses the selected
   `GameModeDbfRecord.LinkedScene` (IL_00cd) and calls `SceneMgr.SetNextMode(mode, CURRENT_SCENE, ...)` (IL_01b4). The
   Solo Adventures row links scene ADVENTURE (13). The ADVENTURE scene loads `AdventureConfig.CurrentSubScene` first
   (`AdventureScene` start: `LoadSubScene(adventureConfig.CurrentSubScene, ...)`), which is CHOOSER after
   `AdventureConfig.ResetSubScene()` (`AdventureScene.s_StartMode` is CHOOSER). This is why the spike's
   `ResetSubScene(DUNGEON_CRAWL)` before navigating lands on the playmat directly.
3. The chooser is `AdventureChooserTray`. `InitTrayWhenReady` (coroutine `<InitTrayWhenReady>d__13.MoveNext`) builds one
   button per sorted `AdventureDef` for which `AdventureConfig.ShouldDisplayAdventure(id)` (IL_017a) is true and that is not
   nested, through `CreateAdventureChooserButton` (IL_01b2). Mode sub-buttons come from `CreateAdventureChooserModeSubButtons`
   (desaturated when `CanPlayMode` is false).
4. `AdventureConfig.ShouldDisplayAdventure(AdventureDbId)` returns false when the adventure is rotated and no wing is owned
   (IL_0001, IL_000e), or when `!GameModeUtils.HasUnlockedAllDefaultHeroes()` (IL_001b) and no wing is owned (IL_0028) and
   `AdventureUtils.DoesAdventureRequireAllHeroesUnlocked(id)` (IL_0030, which is `!AdventureDataDbfRecord.IgnoreHeroUnlockRequirement`,
   `DoesAdventureRequireAllHeroesUnlocked(id, mode)` IL_0014); true when coming soon (IL_003a); else
   `IsAdventureEventActive(id)` (IL_0044).
5. The Dungeon Run lock: `AdventureConfig.CanPlayMode(LOOT, DUNGEON_CRAWL)` is false when
   `!GameModeUtils.HasUnlockedAllDefaultHeroes()` (IL_001b) and `DoesAdventureRequireAllHeroesUnlocked(LOOT, 5)` (IL_0046;
   true for row 1158), else true for mode DUNGEON_CRAWL. `HasUnlockedAllDefaultHeroes()` is
   `GetTotalDefaultHeroesUnlocked() == GameUtils.DEFAULT_HERO_CLASSES.Length` (IL_0000, IL_0005): every one of the 11
   default classes (Demon Hunter and Death Knight included; `DEFAULT_HERO_CLASSES` is an 11-entry array initialised from the
   same blob as `ORDERED_HERO_CLASSES`) has `NetCache.HeroLevel.CurrentLevel.Level > 0`. When locked,
   `AdventureChooserTray.UpdateChooseButton` (IL_000b `CanPlayMode`, IL_0013 `IsAdventureEventActive`) shows
   `GLUE_QUEST_LOG_CLASS_LOCKED` (IL_004e) on a disabled Choose button, and `ShowDisabledAdventureModeRequirementsWarning`
   (IL_0056 `CanPlayMode(.., false)`, IL_0066 `RequirementsDescription`, IL_0079 `GLUE_ADVENTURE_LOCKED`) shows the row's
   "Requires unlocking every class." as an `Error.AddWarning`.
6. Choosing Dungeon Run: the mode sub-button calls `AdventureChooserTray.ButtonModeSelected`, which calls
   `AdventureConfig.SetSelectedAdventureMode(LOOT, DUNGEON_CRAWL)` (IL_006c). The Choose button (`Awake` IL_002d,
   `<Awake>b__10_1` -> `ChangeSubScene()`) starts `WaitThenChangeSubScene`, which calls
   `AdventureConfig.ChangeSubSceneToSelectedAdventure()` (`<WaitThenChangeSubScene>d__41.MoveNext` IL_0033). That requests
   the client and server keys of the selected AdventureData row (`RequestGameSaveDataKeysForSelectedAdventure`
   IL_0011-IL_0031, `GameSaveDataManager.Request(list, cb)` IL_0086), then in its callback (`<ChangeSubSceneToSelectedAdventure>b__129_0`,
   `ldftn` IL_0002) runs `DungeonCrawlUtil.MigrateDungeonCrawlSubkeys(client, server)`, `GetSubSceneFromMode(adventure, mode)`
   and `ChangeSubScene(subscene)`.
7. Back on the chooser: `AdventureChooserTray.OnNavigateBack` -> `BackToGameModes()` = `SetNextMode(GAME_MODE,
   NEXT_SCENE)` (IL_0005-IL_000b).

Driver consequence: the driver enters the way the spike does (keys in the cache, `ResetSubScene(EntrySubscene)`,
navigate to ADVENTURE), so it does not need the chooser. Task 12's chooser hooks `ShouldDisplayAdventure`, `CanPlayMode`
(through its own gate) and the Choose path at `ChangeSubSceneToSelectedAdventure`.

## §B The no-run flow

1. `AdventureConfig.GetSubSceneFromMode(LOOT, DUNGEON_CRAWL)`: the row's `StartingSubscene` is DUNGEON_CRAWL (IL_0034), so
   it returns `GetCorrectSubSceneWhenLoadingDungeonCrawlMode()` (IL_0041). That returns DUNGEON_CRAWL unless
   (no run in progress, IL_000c `DungeonCrawlUtil.IsDungeonRunInProgress`, and no locked-in loadout, IL_0014) and the row
   selects a chapter (IL_0021) or picks the hero first (IL_002e). Row 1158 does neither, so **the playmat (DUNGEON_CRAWL)
   always comes first**, with `IS_RUN_ACTIVE` 0 too.
2. On the playmat, `AdventureDungeonCrawlDisplay.InitializeFromGameSaveData()` sets `m_isRunActive` from
   `DungeonCrawlUtil.IsDungeonRunActive(server)` (IL_03a3: `IS_RUN_ACTIVE` 81 > 0 and `IS_RUN_RETIRED` 662 <= 0,
   `IsDungeonRunActive` IL_0006, IL_0016). With no run and no run-end screen due (`ShouldShowRunCompletedScreen`, IL_0774,
   IL_0788) and no selectable loadout rows (LOOT has no ADVENTURE_HERO_POWER, ADVENTURE_DECK or loadout-treasure rows), it
   shows the next-boss card with the Play button text `GLUE_CHOOSE` (IL_0a91, `ShowNextBoss` IL_0abd). With
   `NEXT_BOSS_FIGHT` empty the card is `GameUtils.GetMissionHeroCardId(2663)` (IL_06e6), the scenario's placeholder hero
   LOOTA_BOSS_18h.
3. Pressing Choose: `OnPlayButtonPress(UIEvent)` sees `DoesSelectedMissionRequireDeck()` (IL_002e; scenario 2663 has no
   player-1 deck) and not `HeroIsSelectedBeforeDungeonCrawlScreen` (IL_003b) and (`m_numBossesDefeated == 0 ||
   !m_isRunActive`), and calls `GoToHeroSelectSubscene()` (IL_005b). That disables the Play button (IL_0017) and calls
   `ChangeSubScene(MISSION_DECK_PICKER)` (IL_001e `ldc.i4.2` ADVENTURER_PICKER vs IL_0021 `ldc.i4.6` MISSION_DECK_PICKER on
   `GuestHeroesExistForCurrentAdventure` IL_0006; LOOT has no guest heroes, so MISSION_DECK_PICKER; IL_0033).
   **So the order is: playmat, then the class tray, then a match.**
4. The class tray is `DeckPickerTrayDisplay` (subscene MISSION_DECK_PICKER). Its classes are `GameUtils.ORDERED_HERO_CLASSES`
   (`AbsDeckPickerTrayDisplay.UpdateValidHeroClasses` IL_002b) minus `GetClassExclusions(ADVENTURE)` (IL_0051, `Remove`
   IL_006d): the `ClassExclusions` of the scenario `AdventureConfig.GetMission()` (`GetClassExclusions` IL_001a, IL_0082).
   CLASS_EXCLUSIONS for scenario 2663 are class 14 (Demon Hunter) and 1 (Death Knight), so nine classes show.
   `ORDERED_HERO_CLASSES` (static array, `<PrivateImplementationDetails>` field `270F3A33...` at I_0081B822) is
   [1, 14, 2, 3, 4, 5, 6, 7, 8, 9, 10], so the tray's order is Druid 2, Hunter 3, Mage 4, Paladin 5, Priest 6, Rogue 7,
   Shaman 8, Warlock 9, Warrior 10 (`DEFAULT_HERO_CLASSES` is the same 11-entry blob).
5. The tray's Choose is `DeckPickerTrayDisplay.PlayGame()` (`protected override`), branch `SceneMgr.Mode.ADVENTURE` /
   subscene `MISSION_DECK_PICKER`: `OnPlayButtonPressed_SaveHeroAndAdvanceToDungeonRunIfNecessary()` (IL_023c) does nothing
   for LOOT (it only acts when `DungeonCrawlPickHeroFirst`, its IL_001f; then it would save `PLAYER_SELECTED_HERO_CLASS`
   IL_0065 and `ChangeSubScene(DUNGEON_CRAWL)` IL_006e). PlayGame then reads `m_selectedHeroButton.m_heroClass`
   (`HeroPickerButton.m_heroClass`, IL_025d/IL_026a), takes `GameUtils.GetFavoriteHeroCardDBIdFromClass(class)` (IL_026f)
   and, the scenario being CHOOSE_HERO (IL_028b), **queues a server game**:
   `GameMgr.FindGameWithHero(GT_VS_AI, FT_WILD, 2663, 0, heroDbId, 0)` (IL_02a1).
   **No subkey is written for the class choice.** Retail's server created the run on that game start. The driver's
   class-choice hook is a prefix on `DeckPickerTrayDisplay.PlayGame` gated on its session (ADVENTURE mode, LOOT/5,
   subscene MISSION_DECK_PICKER) that reads `m_selectedHeroButton.m_heroClass` and never lets `FindGameWithHero` run.
   The spike never covered this screen: live check item.
6. The in-run Play: `OnPlayButtonPress` falls through to `QueueForGame()` (IL_0090) when the hero is already chosen
   (run active and a boss beaten) or the deck option path does not apply; `QueueForGame` calls
   `GameMgr.FindGameWithHero(GameType, FT_WILD, GetMissionToPlay(), 0, hero, 0)` (IL_001e, IL_0027). Note: with a run
   active and `m_numBossesDefeated == 0` the first branch still sends the player to the class tray (IL_005b); the driver
   therefore takes Play from `OnPlayButtonPress` (prefix) whenever its run exists, and only lets the tray open for a new
   run.
7. `HERO_CARD_DB_ID` (817) is read (IL_031d) but used only when the row saves heroes by id; row 1158 does not, so the
   hero portrait comes from `DECK_CLASS` (15, IL_02f2: `UpdateHeroDataFromClass`). `PLAYER_SELECTED_HERO_CLASS` (239,
   IL_0306) gives the selected hero card for a new run.

No-run key set (server key 24): no `IS_RUN_ACTIVE` (or 0), no `BOSSES_DEFEATED`, no `BOSS_LOST_TO`, the §D progress
counters, and `HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE` 1 when a finished run's end screen was already seen.

## §C Run end

1. `ShouldShowRunCompletedScreen()` is true when (`m_defeatedBossIds != null` or `m_bossWhoDefeatedMeId != 0`) and
   `!m_isRunActive && !m_isRunRetired` and `!m_hasSeenLatestDungeonRunComplete` (IL_0001-IL_0023). The fields come from
   `BOSSES_DEFEATED` 13 (IL_004c), `BOSS_LOST_TO` 100 (IL_0090) and `HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE` 168 (IL_02db) in
   `InitializeFromGameSaveData`. **What ends a run is the server key: `IS_RUN_ACTIVE` 0** (the client never writes 81).
2. Then `InitializeFromGameSaveData` calls `ShowRunEnd(defeated, lostTo)` (IL_079c), which passes
   `HasCompletedAdventureWithAllClasses()` (IL_0036), first-time-as-class (`GetRunWinsForClass(class) == 1`, IL_004d) and
   `GetNumberOfClassesThatHaveCompletedAdventure()` (IL_0057) to `AdventureDungeonCrawlPlayMat.ShowRunEnd` (IL_0083), which
   hands them to `AdventureDungeonCrawlBossGraveyard.ShowRunEnd`.
3. Loss vs win: `BossGraveyard.ShowRunEnd` compares the defeated count with WING 1644's 8 bosses. Fewer: loss, the arch
   after the defeated ones shows `BOSS_LOST_TO`'s card, `PlayDefeatSequence` (IL_02bc). All 8: `PlayVictorySequence`
   (IL_02d5), which shows the banner `AdventureSubDef.GetCompleteBannerText()` formatted with the class name
   ("Dungeon cleared\nwith {0}!" for 1158; the AdventureSubDef prefab's text, not a save key) and the all-classes VO.
4. Dismissal: `BossGraveyard.MarkRunCompleteSequenceAsSeen(serverKey, cb)` saves
   `DUNGEON_CRAWL_HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE` (168) = 1 **on the server key** (IL_000d, `SaveSubkey` IL_0023).
   On a loss it runs straight away when there are no newly unlocked GSD rewards (`ShowRunEnd` IL_029d, IL_02a9); on a win
   after the reward popups (`ShowAdditionalPopupsAfterOutstandingPopups` IL_006b; `PrefabShownOnComplete` IL_0028 is empty
   for 1158, so no bonus-challenge popup). Its callback is `AdventureDungeonCrawlDisplay.RunEndCompleted`, which clears
   `SelectedHeroCardDbId` (IL_0017) and re-enables Back (IL_0024, IL_0031). That 168 write is the driver's signal to clear
   the run record.
5. Run-end key set (server key): `IS_RUN_ACTIVE` 0, `BOSSES_DEFEATED` = the beaten bosses' hero dbIds, `BOSS_LOST_TO` =
   the boss hero dbId (loss only), `DECK_CLASS`, `DECK_CARD_LIST`, `HERO_POWER`, `HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE` 0,
   and the §D counters already counting this run.
6. `IsDungeonRunInProgress` (DungeonCrawlUtil; IL_0034 662, IL_004e 81, IL_0070 100, IL_0080 13, IL_0090 168) is also
   true for an unseen run end, so `GetCorrectSubSceneWhenLoadingDungeonCrawlMode` keeps DUNGEON_CRAWL for it.
7. Retire is off for 1158 (`dungeonCrawlIsRetireSupported` 0); `IS_RUN_RETIRED` (662) is never written on this path.

## §D Crowns and counters

- Per class, `GameSaveDataManager.AdventureDungeonCrawlClassToSubkeyMapping` (static `Map<TAG_CLASS,
  AdventureDungeonCrawlClassProgressSubkeys>`; `GetProgressSubkeyForDungeonCrawlClass`) maps PALADIN 82/83, WARRIOR 84/85,
  DRUID 86/87, ROGUE 88/89, SHAMAN 90/91, PRIEST 92/93, WARLOCK 94/95, HUNTER 96/97, MAGE 98/99 (`_BOSS_WINS`/`_RUN_WINS`),
  plus DEMON_HUNTER 668/669.
- Crowns on the class tray: `AbsDeckPickerTrayDisplay.SetUpHeroCrowns()` (row 1158 has no per-chapter wins, IL_0041) reads
  each class's `runWins` from the **server key** (IL_0118) and crowns classes with a value > 0 (`ActivateCrownsForClasses`
  IL_0151). So the server key must be in the cache while the class tray shows.
- Playmat: `GetRunWinsForClass` (IL_0018 `runWins`) and `GetBossWinsForClass` (IL_0018 `bossWins`) read the server key;
  `SetUpBossKillCounter` shows them (IL_0070, IL_007a, IL_0082). `HasCompletedAdventureWithAllClasses` (all mapped classes
  with run wins > 0; no guest heroes for LOOT) and `GetNumberOfClassesThatHaveCompletedAdventure` use the same reads.
  Because the map also holds DEMON_HUNTER, `HasCompletedAdventureWithAllClasses` is never true unless 669 > 0: it only
  drives the all-classes VO and the first-time all-classes popup, not the card-back grant (ours, Task 10).
- `DUNGEON_CRAWL_ALL_CLASSES_TOTAL_BOSS_WINS` 248 and `_RUN_WINS` 249 exist in the enum but no client member reads them in
  this build (grep of the full decompile). The driver may still answer them as totals; nothing displays them.

## §E Held passives and active treasures on the playmat

- `DECK_CARD_LIST` (14, IL_007c) is the run deck as card dbIds (`CardWithPremiumStatus.ConvertList`). While the run is
  active and a pick is pending-but-chosen, `InitializeFromGameSaveData` appends the chosen loot bundle's cards (entries 1..n
  of `LOOT_OPTION_A/B/C` 23/24/25 by `PLAYER_CHOSEN_LOOT` 101, IL_0127) and the chosen `TREASURE_OPTION` 26 entry (by
  `PLAYER_CHOSEN_TREASURE` 102, IL_013b) to the displayed deck. `OnRewardOptionSelected` likewise adds every option card
  (from index 1 for loot, index 0 for treasure) to the deck tray (`AddCard` IL_0172). So retail shows **passives as cards
  in the deck list**, and the spike's layout (passives and treasures appended to `DECK_CARD_LIST`) is the proven one.
- `DUNGEON_CRAWL_LOOT_HISTORY` 80 is not read by any client member in this build (only a cheat writes it).
- `DUNGEON_CRAWL_CARDS_ADDED_TO_DECK_MAP` 135 (IL_017e) is a flat list of pairs [card dbId, creator dbId]
  (`SetUpCardsCreatedByTreasures`, `CardIdToCreatorMap` IL_0069): the deck tray marks cards a treasure created. Optional.
- `SetPlayMatStateFromGameSaveData()`: treasure first (`TREASURE_OPTION` 26 IL_0056 non-empty and
  `PLAYER_CHOSEN_TREASURE` 102 IL_007e = 0 -> `ShowTreasureOptions` IL_00db), then loot (101 IL_006a = 0 ->
  `ShowLootOptions` IL_0116), else `ShowNextBoss` (IL_0163). `OnRewardOptionSelected` writes `PLAYER_CHOSEN_TREASURE` (102,
  IL_0075) or `_LOOT` (101, IL_007a) = index + 1 with `SaveSubkeys` (IL_01d2) and re-runs
  `SetPlayMatStateFromGameSaveDataWhenReady` (IL_01e6).
- Next boss: `NEXT_BOSS_FIGHT` (19, IL_0113) is indexed by `GameUtils.GetSortedWingUnlockIndex(wing 1644)` (IL_068f; 0
  for the one wing); `NEXT_BOSS_HEALTH` (123, IL_014f) overrides the boss card's HEALTH tag on the reveal;
  `HERO_HEALTH` (130, IL_0167) and `HERO_POWER` (376, IL_0223) apply while the run is active.

## §F Every subkey the client writes during a visit

Server key 24:

| Subkey | Writer | Decision |
|---|---|---|
| `DUNGEON_CRAWL_PLAYER_CHOSEN_TREASURE` 102 | `OnRewardOptionSelected` IL_0075 | kept (the pick; `RetailKeys.PickFromWrite`) |
| `DUNGEON_CRAWL_PLAYER_CHOSEN_LOOT` 101 | `OnRewardOptionSelected` IL_007a | kept (the pick) |
| `DUNGEON_CRAWL_HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE` 168 | `BossGraveyard.MarkRunCompleteSequenceAsSeen` IL_000d | kept (run-end dismissal; clears the run record) |
| `DUNGEON_CRAWL_PLAYER_SELECTED_HERO_CLASS` 239 | `MigrateDungeonCrawlSubkeys` (client to server, only when the client key holds it); `OnPlayButtonPressed_SaveHero...` (pick-hero-first rows only) | kept (harmless; not written for LOOT in practice) |
| `DUNGEON_CRAWL_PLAYER_SELECTED_HERO_POWER` 236, `_DECK` 237, `_SCENARIO_ID` 238, `_LOADOUT_TREASURE_ID` 443, `_ANOMALY_MODE` 246, `_HERO_CARD_DB_ID` 818 | `LockInNewRunSelectionsAndTransition` / `LockInDuelsLoadoutSelections` (deck-option and Duels paths, not reached by LOOT) | denied |
| `DUNGEON_CRAWL_IS_RUN_RETIRED` 662 | retire confirm (not supported for 1158) | denied |

Client key 42 (all kept by name, as `NativeDungeonRunPicker.ClientSaveMarks`: `_HAS_SEEN_`, `NEWLY_UNLOCKED`, `TUTORIAL`):
`DUNGEON_CRAWL_BOSS_HERO_POWER_TUTORIAL_PROGRESS` 161 (playmat), `DUNGEON_CRAWL_HAS_SEEN_DECK_SELECTION_TUTORIAL` 242,
`DUNGEON_CRAWL_HAS_SEEN_COMPLETE_ALL_CLASSES_VO` 162 and `_HAS_SEEN_WING_COMPLETE_VO` 461 (graveyard),
every `DUNGEON_CRAWL_HAS_SEEN_*_VO` subkey `DungeonCrawlSubDef_VOLines.PlayVOLine` marks, `ADVENTURE_HAS_SEEN_ADVENTURE`
(AdventureScene), `ADVENTURE_HAS_SEEN_FIRST_TIME_FLOW` (AdventureConfig), and the `NEWLY_UNLOCKED_*` removals
(`AdventureDungeonCrawlPlayMat`). The in-match writes of `LOOT_Dungeon` (`HAS_SEEN_IN_GAME_WIN_VO` 177, `_LOSE_VO` 178,
`_LOSE_2_VO` 179) happen only in a scenario-2663 game script, which SoloStone's local match does not run.

Other keys written on the way (not the adventure's, refused or handled as today): `PLAYER_OPTIONS`
`LATEST_ADVENTURE_WING_SEEN` (chooser `InitTrayWhenReady`), `GAME_MODE_SCENE` `GAME_MODE_SCENE_LAST_SELECTED_GAME_MODE` /
`_SEEN_GAME_MODES` (GameModeDisplay).

## §G Boss card back

- `AdventureDataDbfRecord.BossCardBack` is read once, in `AdventureDungeonCrawlDisplay.StartRun(DungeonCrawlServices)`
  (IL_0189, into `m_bossCardBackId`), and passed to `AdventureDungeonCrawlPlayMat.SetCardBack` in `OnPlayMatReady`
  (IL_0031): the face-down boss cards on the playmat show card back 119. Nothing in the client applies it in a match.
- In a SoloStone run fight the opponent's card back is the wire `NativePlayer.CardBack` built in
  `plugin/NativeMatch.cs:6216` (`npcPresentation?.CardBack(...) ?? player.CardBack` for the bot side). Task 10's
  `bossCardBack` sets that value for a retail fight.

## §H Needs no save key answers (owner flags, not code)

1. **Class choice starts a server game** (§B.5): no key carries it; the driver must take it from
   `DeckPickerTrayDisplay.PlayGame`. Not proven by the spike; live check.
2. **Entry gate reads hero levels**, not a save key: `HasUnlockedAllDefaultHeroes` needs all 11 default classes (Demon
   Hunter and Death Knight too) at hero level > 0 in `NetCache.NetCacheHeroLevels`, which the plugin publishes from the
   profile (`NativeUIProbe.ProfileHeroLevels`). Owner flag: on a fresh offline profile the client's own gate may read
   closed until every class has a level; the owner's ruling Q5(a) keeps the client's check as is, and `UnlockEverything`
   opens our chooser gate (Task 12) without changing hero levels.
3. **`IsAdventureEventActive(LOOT)`** (standard event 10000141; WING 1644 required event 10000946) gates the chooser
   button and the Choose; offline event timings are served by the plugin today for the borrowed Heist. Live check that
   LOOT's events read active.
4. **No-run next-boss card** (§B.2): with `NEXT_BOSS_FIGHT` empty the client shows the scenario's placeholder hero
   (LOOTA_BOSS_18h, Giant Rat). Retail's server likely filled `NEXT_BOSS_FIGHT` before the first visit; no source says
   what retail showed. Owner flag; the driver answers the run's first drawn boss once a run exists.
5. **The "Dungeon cleared" banner** text comes from the AdventureSubDef prefab, not a key: nothing to answer.
6. **`HasCompletedAdventureWithAllClasses`** counts Demon Hunter (669), so the client's own all-classes VO/popup never
   fires for nine classes; our Candle King grant (Tasks 6, 10) does not depend on it.
