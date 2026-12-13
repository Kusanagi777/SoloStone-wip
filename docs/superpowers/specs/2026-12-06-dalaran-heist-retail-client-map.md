# Retail Dalaran Heist: client map (addendum to the Dungeon Run, Monster Hunt and Rumble Run client maps)

Binding for every client member plan `docs/superpowers/plans/2026-12-06-dalaran-heist-retail.md` Tasks 14-16 name. It adds
to `docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md` ("LOOT map"),
`docs/superpowers/specs/2026-12-05-monster-hunt-retail-client-map.md` ("GIL map") and
`docs/superpowers/specs/2026-12-05-rumble-run-retail-client-map.md` ("TRL map"); a fact those maps state and this file does
not repeat holds for DAL unchanged. Read against the owner's 37.0 reference `Assembly-CSharp.dll`, decompiled with
ilspycmd 11.2; the decompiled sources stay in the scratchpad (`dr/dec/full/`, IL in `dr/dec/il/` and `dal/dec/il/`) and are
never committed. Each fact names the member and the IL offsets it rests on (all in `AdventureDungeonCrawlDisplay` unless
named). Client data rows are from `data/dungeon-run/reference/client-tables.json` (build 254477). **[LIVE]** marks what
only the live client can confirm; **provisional** marks a plan reading (Open items) this map does not settle.

Facts that hold everywhere below:
- ADVENTURE 438 (`AdventureDbId.DALARAN`). Two AdventureData rows, both `startingSubscene` 5, `dungeonCrawlPickHeroFirst`
  1, `dungeonCrawlSelectChapter` 1, `dungeonCrawlDisplayHeroWinsPerChapter` 1, `ignoreHeroUnlockRequirement` 1,
  `anomalyModeDefaultCardId` 55878 (DALA_850):
  - **1169** mode DUNGEON_CRAWL 5, "The Dalaran Heist", keys 55 / 56 (`ADVENTURE_DATA_SERVER_DALARAN` /
    `_CLIENT_DALARAN`), `bossCardBackId` 168, `dungeonCrawlBossCardPrefab` `Card_DungeonCrawl_Boss_DAL`, sub-def
    `AdventureSubDef_DALDungeonCrawl`, no requirements text;
  - **1247** mode 7 (Heroic), "The Dalaran Heist (Heroic)", keys 344 / 345 (`..._DALARAN_HEROIC`), `bossCardBackId` 169,
    prefab `Card_DungeonCrawl_Boss`, sub-def `AdventureSubDef_DALHeroic`, requirements "Unlock by completing a Chapter in
    Normal mode.".
- WING 1664 "Chapter I: Dalaran Bank" (`requiredEvent` 10000305), 2213-2216 (Chapters II-V, events 10000950-10000953, each
  `ownershipPrereqWingId` the chapter before); every wing `allowsAnomaly` 1, `displayRaidBossHealth` 0; bosses 8, Chapter V 12.
- SCENARIO: chapters 3005, 3188-3191 (mode 5, wings 1664, 2213-2216) and 3328-3332 (mode 7); the taverns 3236 (mode 5) and
  3359 (mode 7) have wing 0. ADVENTURE_MISSION: Normal 389, 391-394 (`reqProgress` 1, flags 1, grants 2); Heroic 400-404
  (`reqProgress` 2, grants 3).
- ADVENTURE_GUEST_HEROES 15-23 (adventure 438) give GUEST_HERO 27-35, all `unlockEvent` 164, each on a wing (e.g. 15:
  wing 2215 "Requires unlocking of Chapter IV").

## §A The chooser's Dalaran Heist entry

1. One chooser button per displayed `AdventureDef` (LOOT map §A.3); the DAL def carries the two sub-defs of rows 1169 and
   1247, so **two mode buttons** (5, 7). **[LIVE]**
2. Lock of mode 7: `AdventureConfig.CanPlayMode(DALARAN, 7)`: mode 7 is neither LINEAR nor DUNGEON_CRAWL, so it walks the
   SCENARIO rows of 438 / mode 7 with `wingId` > 0 and asks `AdventureProgressMgr.CanPlayScenario` (IL_0074), which reads
   `m_wingProgress` (`MeetsProgressAndFlagsRequirements`). Heroic chapter N opens when wing N's progress is at least 2
   (ADVENTURE_MISSION 400-404 `reqProgress` 2); the plan's ChapterWingProgress 1 / 2 / 3 matches.
3. The locked text: `AdventureChooserTray` (IL_0410, IL_0644) uses the row's `requirementsDescription` ("Unlock by
   completing a Chapter in Normal mode.") with the sub-def's locked short name / description (asset data). **[LIVE]**
4. Mode 5: `CanPlayMode(DALARAN, 5)` as LOOT map §A.5, except that row 1169 has `ignoreHeroUnlockRequirement` 1 (IL_001b,
   IL_0046), so the default-heroes gate does not apply.

## §B Hero first (PickHeroFirst 1)

1. `GetCorrectSubSceneWhenLoadingDungeonCrawlMode`: IL_0021 `IsChapterSelected` -> LOCATION_SELECT (IL_0028 `ldc.i4.8`);
   IL_002e `IsHeroSelected` -> `SubSceneForPicking` (IL_0036); else DUNGEON_CRAWL (IL_003c `ldc.i4.5`). The flag is read by
   `AdventureConfig.IsHeroSelectedBefore...` (IL_000b), `AbsDeckPickerTrayDisplay` (`InitForMode` IL_001f, the GLUE_CHOOSE
   label), the playmat's welcome banner and lock-in through the adapter, and `AdventureLocationSelectBook.PlayButtonRelease`
   IL_007f.
2. **Departure from the plan's wording: the client order is chapter first, then hero.** With no run and no locked-in
   loadout the adventure opens LOCATION_SELECT (8, §C); its `PlayButtonRelease` (IL_0062 `DoesMissionRequireDeck`, IL_007f
   `IsHeroSelected`, IL_008f `SubSceneForPicking`, IL_009c `ChangeSubScene`) goes to ADVENTURER_PICKER (6) because DAL has
   guest heroes, and the tray's Choose goes to DUNGEON_CRAWL. `ValidLoadoutIsLockedIn` (238 IL_002e, 236 IL_0041, 237
   IL_0054, 443 IL_0067, 239 IL_00b1) skips straight to the playmat.
3. The tray is `GuestHeroPickerTrayDisplay` with rows 15-23 (GIL map §B.2). A hero is playable when
   `HandleAdventureGuestHeroUnlockData` finds its wing's event active and the wing owned (GIL map §B.3: `IsWingEventActive`,
   `OwnsWing`); `unlockEvent` 164 is only loaded (TRL map facts). Offline the driver answers `OwnsWing` and the wing event
   timing for DAL wings while its session is on the path. **[LIVE]**
4. Choose: `AbsDeckPickerTrayDisplay.OnPlayButtonPressed_SaveHeroAndAdvanceToDungeonRunIfNecessary` reads the row's
   `get_DungeonCrawlPickHeroFirst` (IL_001f), saves `DUNGEON_CRAWL_PLAYER_SELECTED_HERO_CLASS` 239 (IL_003e `ldc.i4 239`)
   and changes to DUNGEON_CRAWL (IL_006c `ldc.i4.5`); with the flag 0 it saves nothing and returns false.

## §C Chapter select (SelectChapter 1)

1. The book is `AdventureLocationSelectBook`. Chapters are the mode's SCENARIO rows with `wingId` != 0, sorted by
   `bookSection` / `sortOrder`; the taverns (3236 / 3359, wing 0) are never chapters.
2. Play is enabled (`PlayButtonShouldBeEnabled`) when `ShouldSeeFirstTimeFlow` is false, the mission is not INVALID and
   `CanPlayScenario` holds (IL_0025). Normal chapters need wing progress 1 (ADVENTURE_MISSION 389, 391-394); the event of
   each wing (10000305, 10000950-10000953) and ownership answer as §B.3.
3. The pick is `PLAYER_SELECTED_SCENARIO_ID` 238; with no run the mission is 238, in a run 375 (§F).
4. A won chapter shows from the wing progress the server reports (grant 2 Normal, 3 Heroic); the locked chapters show the
   wing's own lock (asset data). **[LIVE]**
5. `m_mustSelectChapter` (row's `SelectChapter`) is read in `StartRun` IL_030a and in lock-in IL_007f only.

## §D Loadout

1. Decks: ADVENTURE_DECK rows of 438 per class (1947-1988, four per class), unlocked by `AdventureUtils.AdventureRewardIsUnlocked`:
   the server subkey's value against `unlockValue`; decks read `BOSS_WINS` 82-99 at 5 / 10 / 15, the Random deck free.
2. Powers: ADVENTURE_HERO_POWER rows on subkeys 314-331 (numeric, no `GameSaveKeySubkeyId` name; e.g. Druid HP1 314 >= 15,
   HP2 315 >= 25).
3. Notices: hero-power 297 / 339, deck 298 / 340 (client marks). Picks: `PLAYER_SELECTED_DECK` 237, `PLAYER_SELECTED_HERO_POWER`
   236 (`InitializeFromGameSaveData` IL_0268, IL_020c).
4. The Random deck shows as retail's "Random <Class> Deck" pouch, last in sort order. **[LIVE]**

## §E Anomaly mode

1. **Departure from the plan's wording: the button is on the chapter book** (`AdventureLocationSelectBook`), not above the
   playmat's Start. `AnomalyModeButtonRelease` (IL_0001 `IsAnomalyModeAvailable`, IL_001b `set_AnomalyModeActivated`).
2. Available when `IsAnomalyModeLocked` is false (every wing owned, IL_0046 `OwnsWing`) and the wing `AllowsAnomaly`
   (IL_0010).
3. Preview: server subkey 392 (`LoadAnomalyModeCard` IL_0031), else the row's `anomalyModeDefaultCardId` (IL_0044, DALA_850).
4. Keys: 246 `PLAYER_SELECTED_ANOMALY_MODE` saved at lock-in (IL_01d8); in a run 377 `IS_ANOMALY_MODE` and 243
   `CURRENT_ANOMALY_MODE_CARD` (`InitializeFromGameSaveData` IL_0251, IL_02ad); 392 with no run (IL_02c4).

## §F Active-run keys beyond TRL's

`InitializeFromGameSaveData` reads (IL offsets): 247 IL_00f8, 241 IL_0199, 238 IL_01b0, 375 `SCENARIO_ID` IL_01c7, 266
`SCENARIO_OVERRIDE` IL_01de, 443 IL_01f5, 236 IL_020c, 376 `HERO_POWER` IL_0223 (used in a run), 246 IL_023a, 377 IL_0251,
237 IL_0268, 368 `DECK_ENCHANTMENT_INDICES` IL_027f, 369 `DECK_ENCHANTMENTS` IL_0296, 243 IL_02ad, 392 IL_02c4, 15 IL_02f2,
239 IL_0306; then `SetMissionOverride` IL_047a, `SetMission` IL_04a4, and the wing, bosses and plot twist IL_066e /
IL_067e / IL_069e.
1. The mission is 375 in a run, 238 with no run. 266 becomes the mission override when `IsScenarioValidForAdventureAndMode`
   accepts it: writing 3236 / 3359 there makes the tavern the next fight (§G).
2. 439 `FINAL_BOSS_HEALTH` is read only by `AdventureBookPageDisplay` for raid-boss wings; DAL wings have
   `displayRaidBossHealth` 0, so DAL never shows it.
3. The NEXT_BOSS slots, Health and the Good Food bonus are LOOT map §F's keys; this map did not re-read them for Chapter
   V's 12 rounds (**provisional**: the driver, Task 15, confirms them live).

## §G The tavern

1. The playmat's next fight is the tavern when 266 names 3236 (Normal) or 3359 (Heroic) (§F.1); the boss shown is the
   scenario's (Bob or Bartendotron, as the driver writes the boss slots). **[LIVE]**
2. `GameMgr.CreateGameEntity`: DALA_TAVERN / DALA_TAVERN_HEROIC create `new DALA_Tavern()` (GameMgr IL_1b1f); DALA chapters
   use `DALA_Dungeon.InstantiateDALADungeonMissionEntityForBoss` (IL_1b14). So the local match must report mission 3236 /
   3359 for a tavern visit.
3. `DALA_Tavern`: `OnGameplaySceneLoaded` hides the enemy mana counter (`SetEnemyManaCounterActive(false)`, IL_0022);
   `DoAlternateMulliganIntro` runs `TavernMulliganIntro.Show` (IL_000a); `NotifyOfGameOver` calls
   `DisconnectFromGameServer` (IL_0011) and goes to the post-game scene: **no end screen**.

## §H Bolan

1. `DALA_Dungeon_Boss_75h` emits mission events 101-118 and 120 (the outro); the driver emits none (§K).
2. The reward choice is read as `TREASURE_OPTION` 26 on the playmat (**provisional**, **[LIVE]**). The boss has a 0-card
   deck; the quest enchantments DALA_BOSS_75e1-e5 have no text in the client data and show nothing. **[LIVE]**

## §I Crowns per chapter

1. `AbsDeckPickerTrayDisplay.SetUpHeroCrowns`: IL_0041 `DisplayHeroWinsPerChapter`, IL_0055 `GetWingRecordFromMissionId`,
   IL_0089 `GetProgressSubkeysForDungeonCrawlWing`, IL_00c2 `GetSubkeyValue`, IL_00d6 `ActivateCrownsForHeroCardDbIds`.
   The wing index (`GetSortedWingUnlockIndex`) picks subkeys 309+i (HERO_CARD_WING), 299+i (HERO_POWER_WING), 304+i
   (DECK_WING), 478+i (TREASURE_WING).
2. The playmat reads `HeroPowerWins`, `DeckWins` and `TreasureWinsForScenario` from the same subkeys.
3. 403 `COMPLETE_ALL_WINGS`, 404 `_HEROIC`, 401 `BOOK_REVEAL_HEROIC` and 400-405 (book, complete-all, anomaly VO) are
   client marks.

## §J Boss prefabs and card backs

1. Mode 5: `Card_DungeonCrawl_Boss_DAL`, card back 168; mode 7: `Card_DungeonCrawl_Boss`, card back 169 (row values; as TRL
   map §G, the playmat reads them, a fight sends the data's card back). **[LIVE]**

## §K Voice-line flags

332-338, 341-349, 417-425 and 405 are client "has seen" marks kept in the client key; the driver emits no mission event.

## §L The combined mode's new target (owner Q14: BLACKROCK_CRASH 574)

1. Candidates after the five retail adventures, in AdventureDbId order: BLACKROCK_CRASH 574 (row 1260, keys 389 / 390),
   LOE_REVIVAL 581 (398 / 399), TEMPLE_OUTRUN 598 (406 / 407), ROAD_TO_NORTHREND 600 (414 / 413, `startingSubscene` 0).
   **None carries `dungeonCrawlPickHeroFirst` 1** and none has an adventure def. The owner chose 574 (2026-12-06, binding).
2. Row 1260 (mode 5, "Blackrock Crash"): `startingSubscene` 5, `PickHeroFirst` 0, `SelectChapter` 0,
   `DisplayHeroWinsPerChapter` 0, `ignoreHeroUnlockRequirement` 0, `bossCardBackId` 19, prefab `Card_DungeonCrawl_Boss_Gil`,
   no sub-def, anomaly 0. ADVENTURE 574 has no `adventureDefPrefab`. One WING, 2305 (`requiredEvent` 0, `allowsAnomaly` 1,
   "TB", 8 bosses); no SCENARIO, ADVENTURE_MISSION, guest hero, deck or hero-power rows.
3. Keys 389 / 390 are not `GameSaveKeyId` members: `GameSaveDataManager` keys its cache by the enum's value and
   `IsGameSaveKeyValid` refuses only -1 and 0, so `(GameSaveKeyId)389` works; the picker compares by value.
4. What breaks and the fix: with `PickHeroFirst` 0, §B.1 returns DUNGEON_CRAWL (the picker's tray check aborts) and §B.4
   saves nothing and returns false. **The picker overlays row 1260's `DUNGEON_CRAWL_PICK_HERO_FIRST` to 1 while its session
   is active** (`DbfRecord.SetVar`, after the key check) and End restores the row's own value. `SelectChapter` needs no
   overlay (`m_mustSelectChapter` is not on the picker's path; lock-in is hooked), nor `DisplayHeroWinsPerChapter` (no
   crowns either way) nor `ignoreHeroUnlockRequirement` (`CanPlayMode` IL_001b / IL_0046 matter only with default heroes
   locked; `ShouldDisplayAdventure` is hooked).
5. The pouch art and the tray's class list keep reading DALARAN's ADVENTURE_DECK rows (read only).
6. Visible differences after the move (all **[LIVE]**): the playmat title is "Blackrock Crash" (`StartRun` IL_00bc-00cc);
   the visual style is `(DungeonRunVisualStyle)574` with no override, so the playmat, display, reward options and graveyard
   use their defaults (`SetDungeonCrawlDisplayVisualStyle` / `SetPlaymatVisualStyle` IL_0006); no scenario, so `StartRun`
   logs "No Scenarios found" (IL_01d7), the mission is INVALID, `GetAdventureBossesInRun(null)` logs an error and returns 0,
   the paper controller state is not set (`OnPaperControllerReady` IL_004f / IL_0071) and **no plot twist shows** (before
   the move DALARAN's mission 3005 / wing 1664 put DALA_829 in the deck list, `SetUpDeckList` IL_00e3); no AdventureDef, so
   no intro conversation, welcome or tutorial banner, the default quote, music not overridden; the boss card back and
   prefab are not shown on the picker's path. The plugin hooks no client error, so these log lines are harmless.
