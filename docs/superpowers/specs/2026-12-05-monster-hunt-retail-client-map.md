# Retail Monster Hunt: client map (addendum to the Dungeon Run client map)

Binding for every client member plan `docs/superpowers/plans/2026-12-05-monster-hunt-retail.md` Tasks 11 and 12 name. It
adds to `docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md` ("LOOT map"); a fact the LOOT map states and
this file does not repeat holds for GIL unchanged. Read against the owner's 37.0 reference `Assembly-CSharp.dll`, decompiled
with ilspycmd 11.2 on 2026-12-05; the decompiled sources stay in the scratchpad (`dr/dec/`, `dr/dec/full/`, IL in
`dr/dec/il/` and `mh/dec/il/`) and are never committed. Each fact names the member and the IL offsets it rests on. Client
data rows are from `data/dungeon-run/reference/client-tables.json` (build 254477).

Facts that hold everywhere below:
- ADVENTURE 423 (`AdventureDbId.GIL`, standardEvent 10000142). AdventureData **1159** (mode DUNGEON_CRAWL 5, "Monster
  Hunt"): `startingSubscene` 5, server key 31 (`GameSaveKeyId.ADVENTURE_DATA_SERVER_GIL`), client key 43
  (`ADVENTURE_DATA_CLIENT_GIL`), `dungeonCrawlSaveHeroUsingHeroDbId` 0, `dungeonCrawlPickHeroFirst` 0,
  `dungeonCrawlSkipHeroSelect` 0, `dungeonCrawlSelectChapter` 0, `dungeonCrawlDisplayHeroWinsPerChapter` 0,
  `dungeonCrawlShowBossKillCount` 1, `ignoreHeroUnlockRequirement` 0, `bossCardBackId` 131, `dungeonCrawlBossCardPrefab`
  `Card_DungeonCrawl_Boss_Gil`, `prefabShownOnComplete` `WoodenSign_Parchment_GIL_Hagatha`, banner "Monster hunt
  cleared\nwith {0}!". AdventureData **1162** (mode `AdventureModeDbId.BONUS_CHALLENGE` 6, "Final Challenge"):
  `startingSubscene` 7, the **same keys 31/43**, `dungeonCrawlDisplayHeroWinsPerChapter` 1, `bossCardBackId` 0,
  `hasSeenNewModePopupOption` `HAS_SEEN_GIL_BONUS_CHALLENGE`, requirements "Unlock by completing the Monster Hunt.".
- GUEST_HERO 1-4 (all `unlockEvent` 164): 1 Cannoneer `GILA_600h` (dbId 47787), 2 Houndmaster `GILA_400h` (48420),
  3 Tracker `GILA_500h3` (48486), 4 Time-Tinker `GILA_900h` (48554). ADVENTURE_GUEST_HEROES 1-4 (adventure 423) give them
  wings 1646, 1647, 1648, 1649 and sort orders 2, 3, 1, 4 (picker order Tracker, Cannoneer, Houndmaster, Time-Tinker); no
  `customScenarioId`. WING 1646-1650 all `requiredEvent` 10000947, `unlocksAutomatically` 1, 8 bosses.
- SCENARIO 2706 `GILA_Dungeon` (wing 1646, mode 5, ruleType 1 CHOOSE_HERO, placeholder boss `GILA_BOSS_65h`, no player-1
  deck) and 2821 "Battle of the Witchwood" (wing 1650, mode 6, player-1 hero `GILA_400h`, deck 1748, boss `GILA_BOSS_61h`).
  ADVENTURE_MISSION 348 (2706: requires wing 1646 flags 1) and 349 (2821: requires wing 1650 progress 1 flags 1, grants
  wing 1650 progress 2).
- `Assets.AdventureData.Adventuresubscene`: CHOOSER 0, PRACTICE 1, MISSION_DECK_PICKER 2, MISSION_DISPLAY 3,
  CLASS_CHALLENGE 4, DUNGEON_CRAWL 5, ADVENTURER_PICKER 6, BONUS_CHALLENGE 7, LOCATION_SELECT 8. (Correction to LOOT map
  §B.3: `GoToHeroSelectSubscene` IL_001e `ldc.i4.2` is MISSION_DECK_PICKER, taken with no guest heroes; IL_0021 `ldc.i4.6`
  is ADVENTURER_PICKER, taken when `GuestHeroesExistForCurrentAdventure` IL_0006 is true. The LOOT conclusion stands.)

## §A The chooser's Witchwood entry and its two modes

1. One chooser button per displayed `AdventureDef` (LOOT map §A.3). Its mode sub-buttons come from the AdventureDef
   prefab's sorted sub-defs (`AdventureChooserTray.CreateAdventureChooserModeSubButtons`: `advDef.GetSortedSubDefs()`,
   `CreateSubButton(adventureId, subDef.GetAdventureModeId(), ...)`); for GIL these are the two AdventureData rows 1159
   (mode 5) and 1162 (mode 6). The prefab's sub-def list is asset data, not code: **[LIVE]** that both sub-buttons show.
2. Lock per sub-button: `SetDesaturate(!CanPlayMode(adventureId, modeId))` (IL_0105 `CanPlayMode`). `AdventureConfig.CanPlayMode`
   returns false without all default heroes when the row requires them (IL_001b `HasUnlockedAllDefaultHeroes`, IL_0046
   `DoesAdventureRequireAllHeroesUnlocked`; both rows have `ignoreHeroUnlockRequirement` 0), true for mode 1 or 5
   (IL_005e `ldc.i4.5`), else a scenario of (adventure, mode) with a wing whose `AdventureProgressMgr.CanPlayScenario` is
   true (IL_0069, the predicate). For 1162 that is scenario 2821: `CanPlayScenario` (IL_001e `m_missions.ContainsKey`,
   IL_0035 `HasRequiredProgress`, IL_004a `GetProgress(1650)`, IL_005c `MeetsProgressAndFlagsRequirements`, IL_0073
   `IsWingEventActive`) needs wing 1650 at progress >= 1 with flag 1 and its event active. Offline no wing progress
   exists (`AdventureProgressMgr.m_wingProgress` is filled only by the server's `AdventureProgressResponse`), so the
   client's own answer for mode 6 is always "locked".
3. The locked text is the row's `requirementsDescription` ("Unlock by completing the Monster Hunt.") through
   `ShowDisabledAdventureModeRequirementsWarning` (LOOT map §A.5). `ShouldShowNewModePopup` reads the local option
   `HAS_SEEN_GIL_BONUS_CHALLENGE` (Options, not a save key).
4. Choose: the same `ChangeSubSceneToSelectedAdventure` path as LOOT map §A.6 for either mode;
   `GetSubSceneFromMode(GIL, mode)` returns `GetCorrectSubSceneWhenLoadingDungeonCrawlMode()` when the row starts at
   DUNGEON_CRAWL (IL_0034, IL_0039 `ldc.i4.5`, IL_0041), else the row's `StartingSubscene` (IL_0048): DUNGEON_CRAWL for
   1159, **BONUS_CHALLENGE (7) for 1162**.

Driver consequence: the chooser's `CanPlayMode` postfix decides mode 6 itself (plan: `EntryOpen(fc.GateMet(runProgress),
UnlockEverything)`), as it decides mode 5's lock today; the driver hands either mode to its session.

## §B The no-run flow of 1159: the adventurer picker

1. As LOOT map §B.1-§B.3: the playmat first (row 1159 neither picks the hero first nor selects a chapter), Choose on the
   playmat calls `GoToHeroSelectSubscene` (`OnPlayButtonPress` IL_005b), and because GIL has guest heroes
   (`GuestHeroesExistForCurrentAdventure` IL_0006) the subscene is **ADVENTURER_PICKER (6)** (IL_0021, `ChangeSubScene`
   IL_0033), not the class tray.
2. The picker is `GuestHeroPickerTrayDisplay : AbsDeckPickerTrayDisplay` inside `GuestHeroPickerDisplay`. Its buttons are
   `GuestHeroPickerButton` with the `GuestHeroDbfRecord` (`SetGuestHero` in `InitHeroPickerButtons` IL_0183); the button's
   `m_heroClass` is the class of the guest hero's card (`UpdateDisplay`: `GetTagClassFromCardDbId(m_guestHero.CardId)`).
3. A hunter is playable only when `HandleAdventureGuestHeroUnlockData` finds its wing's event active (IL_0025
   `AdventureProgressMgr.IsWingEventActive(wing)`, IL_006f `set_IsTimelocked(!active)`) and the wing owned (IL_00ad
   `OwnsWing(wing)`, IL_00b5 `set_IsUnowned(!owned)`); `IsHeroPlayable` (IL_0008 `IsLocked`, IL_0013 `get_IsUnowned`)
   refuses an unowned one. **Offline no wing is owned and the wing event 10000947 is not known to be active**, so the four
   hunters show locked unless the driver answers `OwnsWing` and the wing event for GIL's wings while its session is on the
   path. `IsWingEventActive` is a two-call body (IL_0001 `GetWingEventTiming`, IL_000d `IsEventActive`) that Mono may
   inline; `GetWingEventTiming(int)` (a record lookup with a warning path, IL_0027 `get_RequiredEvent`) is not, so the
   driver answers there (`EventTimingType.SPECIAL_EVENT_ALWAYS` for a GIL wing). **[LIVE]**
4. Selecting a hunter writes client key 43 subkey `DUNGEON_CRAWL_HAS_SEEN_UNLOCKED_HEROES` (385; `SelectHero` IL_00af,
   IL_00f9 `ldc.i4 385`, IL_010a `SaveSubkey`): a seen flag, kept by the client marks (`_HAS_SEEN_`).
5. The picker's Choose is `GuestHeroPickerTrayDisplay.PlayGame()` (`protected override`), branch ADVENTURE: base
   `AbsDeckPickerTrayDisplay.PlayGame()` (IL_00ba), `GetSelectedHeroID()` (IL_00c0), then
   `OnPlayButtonPressed_SaveHeroAndAdvanceToDungeonRunIfNecessary()` (IL_00d3) which does nothing for 1159
   (`dungeonCrawlPickHeroFirst` 0, LOOT map §B.5), so the else branch runs: `AdventureConfig.SubSceneGoBack(false)`
   (IL_0134), `GetMissionToPlay()` (IL_013f) and **a server game** `GameMgr.FindGameWithHero(GT_VS_AI, FT_WILD, mission,
   0, heroDbId, 0)` (IL_0154). The chosen hunter is `m_selectedHeroButton.GetGuestHero()` (its `ID` is the GUEST_HERO id,
   1-4, the data's `guestHero`; `CardId` its hero dbId) and `m_heroClass`. The driver's hunter-choice hook is a prefix on
   `GuestHeroPickerTrayDisplay.PlayGame` gated on its session (ADVENTURE, GIL/5, subscene ADVENTURER_PICKER) that never
   lets the base run. A virtual override reached through the play button: not an inlining risk. **[LIVE]**
6. **No subkey carries the hunter**: `HERO_CARD_DB_ID` (817) is read (`InitializeFromGameSaveData` IL_031d) but used only
   when the row saves heroes by id (IL_0369); row 1159 does not, so the hero comes from `DECK_CLASS` (15, IL_02f2;
   `UpdateHeroDataFromClass` IL_0379). With guest heroes, `UpdateHeroDataFromClass` resolves the class through
   `AdventureUtils.GetHeroCardIdFromClassForDungeonCrawl` (IL_0024 there; in it IL_0007 `GetGuestHeroesForCurrentAdventure`,
   IL_0073-IL_0087 the guest hero whose card class matches), so `DECK_CLASS` = the hunter's class shows that hunter's
   portrait; `PLAYER_SELECTED_HERO_CLASS` (239, IL_0306; IL_0422) the same. The four hunters have four distinct classes
   (Rogue 7, Warrior 10, Hunter 3, Mage 4), so the class names the hunter uniquely.
7. Back on the picker: `GuestHeroPickerTrayDisplay.OnNavigateBackImplementation` calls `AdventureConfig.SubSceneGoBack()`
   and hides the tray: back to the playmat, as the class tray's Back in LOOT.

GIL key set: as LOOT map §B-§E (`DECK_CLASS` and `PLAYER_SELECTED_HERO_CLASS` the hunter's class, `HERO_POWER` the
hunter's power). Nothing is added for the hunter; `HERO_CARD_DB_ID` stays unwritten.

## §C Run end and the 1159 banner

1. As LOOT map §C, with `BOSSES_DEFEATED` compared with wing 1646's 8 bosses (`GetAdventureBossesInRun(wing of the mission)`,
   `InitializeFromGameSaveData` IL_067e; mission 2706, wing 1646).
2. The win banner is the AdventureSubDef's `GetCompleteBannerText()` ("Monster hunt cleared\nwith {0}!") formatted with
   `AdventureDungeonCrawlBossGraveyard.GetClassNameFromTagClass(class of the hero)`, which with guest heroes is the
   GUEST_HERO name of the hunter of that class (IL_0006 `GetGuestHeroesForCurrentAdventure`, IL_004a, IL_005f
   `GuestHeroDbfRecord.get_Name`; else IL_0087 `GameStrings.GetClassName`): "Tracker", "Cannoneer", "Houndmaster",
   "Time-Tinker". Nothing to answer.
3. The 168 write that dismisses the run end is as LOOT map §C.4, except the all-hunters case in §D.

## §D Crowns per hunter and the Hagatha sign

1. Counters: the same `AdventureDungeonCrawlClassToSubkeyMapping` subkeys inside key 31, for the hunters' classes:
   ROGUE 88/89, WARRIOR 84/85, HUNTER 96/97, MAGE 98/99 (`_BOSS_WINS`/`_RUN_WINS`). No GUEST_HERO 1-4 entry exists in
   `AdventureDungeonCrawlGuestHeroToBossWinSubkeyMapping` (it maps PVPDR guest heroes only), and row 1159 does not save
   heroes by id, so `SetUpBossKillCounter` reads the class counters.
2. Crowns on the picker: `InitHeroPickerButtons` calls `SetUpHeroCrowns()` when choosing a dungeon-crawl hero (IL_0212,
   IL_021a); row 1159 has no per-chapter wins, so `AbsDeckPickerTrayDisplay.SetUpHeroCrowns` crowns each class whose
   `runWins` subkey in the server key is > 0 (LOOT map §D) and the guest buttons carry those classes (§B.2). A crown per
   hunter is `<CLASS>_RUN_WINS` > 0. The hero-card crown map (`AdventureDungeonCrawlHeroToSubkeyMapping`) holds one BOH
   entry only.
3. `AdventureDungeonCrawlDisplay.HasCompletedAdventureWithAllClasses()` with guest heroes (IL_0006) walks the guest heroes'
   card classes (IL_002a) and requires `runWins` > 0 for each class in the progress map (IL_0030, IL_003f): **true exactly
   when all four hunters have a won run** (no Demon Hunter trap as in LOOT map §H.6).
4. On a won run's end with that true and the client key's `DUNGEON_CRAWL_HAS_SEEN_COMPLETE_ALL_CLASSES_VO` not 1,
   `AdventureDungeonCrawlBossGraveyard.ShowAdditionalPopupsAfterOutstandingPopups` loads `PrefabShownOnComplete`
   (IL_0028; the Hagatha sign) as `BonusChallengeUnlockData` (IL_0042); on its hide it calls
   `MarkRunCompleteSequenceAsSeen` (the 168 write, IL_0017 of the hide lambda), then `Navigation.GoBack()` (IL_001c) and
   `SetSelectedAdventureMode(GIL, BONUS_CHALLENGE)` (IL_0039). Otherwise `MarkRunCompleteSequenceAsSeen` straight away
   (IL_006b). Driver consequence: the 168 write clears the run as in LOOT; the following `GoBack` reaches the driver's
   `SubSceneGoBack` hook on the playmat and returns to the HUB (retail would show the chooser on Final Challenge; known
   deviation, Back to the HUB). **[LIVE]**

## §E A one-card loot offer (a boss drop)

1. `LOOT_OPTION_A/B/C` (23/24/25, `InitializeFromGameSaveData` IL_00a8, IL_00bc, IL_00d0) go to
   `AdventureDungeonCrawlPlayMat.ShowLootOptions(a, b, c)`, one `OptionData(LOOT, list, i)` per crate.
2. `AdventureDungeonCrawlRewardOption.SetLootCrateContents`: entry 0 is the crate's **title card**; a 0 there shows an empty
   name (IL_0045, IL_0048, IL_0055 `set_Text("")`), a dbId shows that card's name (IL_0064 `GetEntityDef`, IL_0076). Entries
   1..n are the crate's cards (IL_0080 `TranslateDbIdToCardId`, IL_00b6 `InsertSlotWithCard`). The chosen crate's entries
   1..n are what the deck gains (LOOT map §E).
3. So a drop bundle with no title must be written as `[0, dropDbId]`. Written as `[dropDbId]` (the title slot dropped, as
   the projection did before Task 11) the playmat would show the drop card's name over an **empty crate** and the deck
   would gain nothing on the client's side. Task 11 writes the 0. What retail's crate looked like (art, label) is not in
   the client: **[LIVE]** item 4.

## §F Mode 6 on keys 31/43: the BONUS_CHALLENGE subscene

1. Subscene 7 is `AdventureBonusChallengeDisplay` (the only display class of that name; which prefab the scene loads for
   BONUS_CHALLENGE is scene asset data: **[LIVE]**). `Awake` finds the scenario of the selected (adventure, mode) and
   calls `AdventureConfig.SetMission(2821)` (IL_007c), header from its name (IL_0083), wing from its `WingId` (IL_00cb),
   and listens on Play and Back (IL_0024, IL_003d).
2. **It reads no save key.** `OnPlayButton` queues a server game `GameMgr.FindGame(GT_VS_AI, FT_WILD, GetMission(), ...)`
   (IL_000c, IL_002d). `OnNavigateBack` is `AdventureConfig.SubSceneGoBack()` (IL_0006), reached from Back
   (`Navigation.GoBack`) and Escape.
3. Reward chest: `InitializeRewardDisplay` returns at once when `GetFirstRewardFromScenario(2821)` (IL_000d; the
   ADVENTURE_CHEST rewards from `AdventureProgressMgr.GetRewardsForDefeatingScenario`) is null, else opens the chest when
   `HasDefeatedScenario(2821)` (IL_005e: wing 1650 progress meets the granted progress 2, `HasDefeatedScenario` IL_0035,
   IL_006b) and shows `RewardsDescription` (IL_00ba). Offline the reward list is not known to exist: the chest is
   cosmetic. **[LIVE]**
4. `DisplayHeroWinsPerChapter` (1162) is read only by `AbsDeckPickerTrayDisplay.SetUpHeroCrowns` (a deck/hero picker); mode
   6 never opens one (the hero is the scenario's), so nothing reads it on this path. No per-chapter subkey is needed.
5. Mission 349's lock reads wing 1650 progress through `AdventureProgressMgr.GetProgress(1650)` (§A.2), not a save key.
   The driver answers it while a GIL session is on its path: `GetProgress(wing of the final challenge)` = a
   `WingProgress(1650, p, 1)` with p from `RetailDriverRules.WingProgress(gateMet, fcWon)` (0, 1 or 2), and `OwnsWing` true
   for every GIL wing. The chooser's own lock for mode 6 is its `CanPlayMode` postfix (§A). **[LIVE]**
6. Keys 31/43 for a mode-6 session: nothing on this path reads them, but `ChangeSubSceneToSelectedAdventure` (and the
   driver's own request) loads both keys, and the client keeps them in its cache afterwards. The mode-6 projection writes
   only the shared progress counters (§D.1, from the mode-5 record) so the cache never shows a run, deck or offer that
   belongs to the other mode; the mode-5 session rewrites the keys from its own record on entry.

## §G Boss card frame and card backs

1. `Card_DungeonCrawl_Boss_Gil` is the row's `DungeonCrawlBossCardPrefab`; the playmat and graveyard load it themselves (and
   `BonusChallengeUnlockData` takes it as its second argument, §D.4). Nothing to answer.
2. Card back 131 is row 1159's `bossCardBackId`, read by `AdventureDungeonCrawlDisplay.StartRun` for the playmat's
   face-down boss cards (LOOT map §G). In a run fight the opponent's card back is the wire value the plugin sends
   (`StagedFight.BossCardBack` = the data's `bossCardBack` 131). Row 1162 has `bossCardBackId` 0: a Final Challenge fight
   sends no boss card-back override (the profile default). **[LIVE]**
3. The Monster Hunter card back 131 is the reward on Hagatha's defeat (1162 `rewardsDescription`); SoloStone grants it
   through the profile's receipt (`GrantAdventureCardBack("GIL", "monster-hunter", 131)`) and shows it with
   `RewardUtils.LoadAndDisplayRewards` on the next visit to mode 6. **[LIVE]**

## §H A `GAME_RESET` whose source is a hero power

`PowerProcessor.DoTaskListWithSpellController`, case `GAME_RESET`: when the block's `RESET_GAME` power says
`IsSourceRewind()` (`IsResetSourceRewind` IL_0030; called at IL_03bf) the client plays `RewindGameSpellController`
(IL_03c8), else a game-state swap or `ResetGameSpellController`. The block's source entity may be null
(`StartCurrentTaskList` exempts GAME_RESET from the null-source warning). The client looks at the power's flag only, never
at what kind of card started the block, so Temporal Loop's reset (written with Rewind's payload, `SourceIsRewind` true,
chunk 2) takes the Rewind path. No driver code. **[LIVE]** item 6.

## §I Needs no save key answers (owner flags, not code)

1. **Hunter choice starts a server game** (§B.5): taken from `GuestHeroPickerTrayDisplay.PlayGame`. Live check.
2. **The hunters are unlocked by wing ownership and a wing event** (§B.3), not by a key. Answered only inside a GIL driver
   session (`OwnsWing`, `GetWingEventTiming`). Outside it the client's own answers stand.
3. **Mode 6's lock is wing 1650 progress** (§A.2, §F.5), not a key; offline the client always reads it locked. The
   chooser decides it (`CanPlayMode` postfix), the driver answers `GetProgress(1650)` inside its session.
4. **Entry gate of 1159** reads hero levels as LOOT map §H.2 ("Requires unlocking every class."; owner Q7 keeps it).
5. **`IsAdventureEventActive(GIL)`** (standard event 10000142) as LOOT map §H.3: the chooser answers it for a listed retail
   adventure.
6. **No-run next-boss card** shows scenario 2706's placeholder `GILA_BOSS_65h` (Gobbles) until a run exists (LOOT map §H.4).
7. **The all-hunters sign** (§D.4) depends on the client key's `HAS_SEEN_COMPLETE_ALL_CLASSES_VO`, kept as a seen flag;
   it shows once per profile, as retail.
8. **After the sign** the client would select Final Challenge in the chooser; SoloStone returns to the HUB instead.
