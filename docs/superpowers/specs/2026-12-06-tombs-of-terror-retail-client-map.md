# Retail Tombs of Terror: client map (addendum to the Dalaran Heist client map)

Binding for every client member plan `docs/superpowers/plans/2026-12-06-tombs-of-terror-retail.md` Tasks 14-15 name. It adds
to `docs/superpowers/specs/2026-12-06-dalaran-heist-retail-client-map.md` ("DAL map") and, through it, the LOOT, GIL and TRL
maps; a fact those maps state and this file does not repeat holds for ULD unchanged. Read against the owner's 37.0
reference `Assembly-CSharp.dll`, decompiled with ilspycmd 11.2; the decompiled sources stay in the scratchpad
(`dr/dec/full/`, IL in `dr/dec/il/`, `dal/dec/il/` and `uld/dec/il/`) and are never committed. Each fact names the member
and the IL offsets it rests on (all in `AdventureDungeonCrawlDisplay` unless named). Client data rows are from
`data/dungeon-run/reference/client-tables.json` (build 254477). **[LIVE]** marks what only the live client can confirm;
**provisional** marks a plan reading (Open items, readings R1-R11) this map does not settle.

Facts that hold everywhere below:
- ADVENTURE 513 (`AdventureDbId.ULDUM`, "Tombs of Terror", `adventureDefPrefab` `AdventureDef_ULD`). Two AdventureData
  rows, both `startingSubscene` 5, `dungeonCrawlPickHeroFirst` 1, `dungeonCrawlSelectChapter` 1,
  `dungeonCrawlDisplayHeroWinsPerChapter` 1, `dungeonCrawlShowBossKillCount` 1, `ignoreHeroUnlockRequirement` 1,
  `anomalyModeDefaultCardId` 58856 (ULDA_713):
  - **1197** mode DUNGEON_CRAWL 5, "Tombs of Terror", keys 318 / 90 (`ADVENTURE_DATA_SERVER_ULDUM` / `_CLIENT_ULDUM`),
    `bossCardBackId` 178, `dungeonCrawlBossCardPrefab` `Card_DungeonCrawl_Boss_ULD`, sub-def
    `AdventureSubDef_ULDDungeonCrawl`, no requirements text;
  - **1248** mode 7 (Heroic), "Tombs of Terror (Heroic)", keys 380 / 379, `bossCardBackId` 179, prefab
    `Card_DungeonCrawl_Boss`, sub-def `AdventureSubDef_ULDHeroic`, requirements "Unlock by completing a Chapter in Normal
    mode.", `completeBannerText` "Tombs of Terror\nclearedwith {0}!".
- WING 1992 "Chapter I: The Lost City" (`requiredEvent` 10000954), 2246 "Chapter II: Scorching Dunes", 2247 "Chapter III:
  Khartut's Tomb", 2248 "Chapter IV: Halls of Origination" and 2249 "Chapter V: Do Not Play" (events 10000955-10000958,
  each `ownershipPrereqWingId` the chapter before, all `unlocksAutomatically` 1, `dungeonCrawlBosses` 8). Wings 1992 and
  2246-2248 have `allowsAnomaly` 1, `displayRaidBossHealth` 1 and `raidBossCardId` ULDA_BOSS_39h, _38h, _37h, _40h (the
  four Plague Lords); wing 2249 has neither.
- SCENARIO: Normal 3428-3432 (mode 5, wings 1992, 2246-2249), Heroic 3433-3437 (mode 7); chapters I-IV `ruleType` 1 with
  a placeholder boss (ULDA_BOSS_15h / 55h / 41h / 32h); Chapter V (3432 / 3437) player1 `ULDA_Explorers`, player1 deck
  2572, boss ULDA_BOSS_67h, no `ruleType`. Taverns 3438 (mode 5) and 3439 (mode 7), wing 0, boss ULDA_BOSS_99h. 3745
  `PVPDR_Tavern` (Duels) is not ULD's.
- ADVENTURE_MISSION: Normal 395, 405-408 (`reqProgress` 1, flags 1, grants 2); Heroic 409-413 (`reqProgress` 2, grants 3).
- ADVENTURE_GUEST_HEROES 24-27 (adventure 513, wings 1992 / 2246 / 2247 / 2248) give GUEST_HERO 81 ULDA_Reno (Mage /
  Rogue), 82 ULDA_Finley (Paladin / Shaman), 83 ULDA_Elise (Druid / Priest), 84 ULDA_Brann (Hunter / Warrior), all
  `unlockEvent` 164. The explorer's class rows (ADVENTURE_DECK / HERO_POWER / LOADOUT_TREASURES `classId`): Reno MAGE 4,
  Finley PALADIN 5, Elise DRUID 2, Brann HUNTER 3.

## §A The chooser's Tombs of Terror entry

1. As DAL map §A.1: the ULD def carries the sub-defs of rows 1197 and 1248, so **two mode buttons** (5, 7). **[LIVE]**
2. Lock of mode 7: `AdventureConfig.CanPlayMode(ULDUM, 7)` as DAL map §A.2: the SCENARIO rows of 513 / mode 7 with
   `wingId` > 0, through `AdventureProgressMgr.CanPlayScenario` (IL_0074) on the wing progress. Heroic chapter N opens when
   wing N's progress is at least 2 (ADVENTURE_MISSION 409-413 `reqProgress` 2); the driver's ChapterWingProgress (1 / 2 / 3)
   is reused.
3. The locked text is row 1248's `requirementsDescription` through `AdventureChooserTray` (IL_0410, IL_0644). **[LIVE]**
4. Mode 5: row 1197 has `ignoreHeroUnlockRequirement` 1 (`CanPlayMode` IL_001b, IL_0046), as DAL.

## §B The explorer tray (PickHeroFirst 1)

1. The subscene order is DAL map §B.1-§B.2: `GetCorrectSubSceneWhenLoadingDungeonCrawlMode` IL_0021 / IL_002e / IL_003c,
   `AdventureLocationSelectBook.PlayButtonRelease` IL_0062 / IL_007f / IL_008f / IL_009c. **Departure from the plan's
   "explorer first": the client order is the chapter book (LOCATION_SELECT 8), then the explorer tray
   (ADVENTURER_PICKER 6), then the playmat**, as the DAL map found for the Heist.
2. The tray is `GuestHeroPickerTrayDisplay` with rows 24-27 (GIL map §B.2). An explorer is playable when its wing's
   event is active and the wing owned (`HandleAdventureGuestHeroUnlockData`, GIL map §B.3); the driver answers `OwnsWing`
   and the wing event for ULD wings while its session is on the path; `unlockEvent` 164 is only loaded. **[LIVE]**
3. Choose: `AbsDeckPickerTrayDisplay.OnPlayButtonPressed_SaveHeroAndAdvanceToDungeonRunIfNecessary` IL_001f
   (`get_DungeonCrawlPickHeroFirst`), saves 239 `PLAYER_SELECTED_HERO_CLASS` (IL_003e) and changes to DUNGEON_CRAWL (IL_006c).
   The class saved is the guest hero's class; the driver keys the explorer by its class row (MAGE, PALADIN, DRUID, HUNTER).
   **[LIVE]**

## §C Chapter select (SelectChapter 1)

1. The book is `AdventureLocationSelectBook`; chapters are the mode's SCENARIO rows with `wingId` != 0 (DAL map §C.1); the
   taverns (wing 0) are never chapters. The pick is 238 `PLAYER_SELECTED_SCENARIO_ID` with no run, 375 in a run.
2. Play is enabled (`PlayButtonShouldBeEnabled`) when `CanPlayScenario` holds (IL_0025) on the wing progress the driver
   reports; the driver's `CanPlayScenario` / `HasDefeatedScenario` answers for the ten chapter scenarios use
   ChapterWingProgress, and **Chapter V (3432 / 3437, missions 408 / 413) reports playable only when the plan's
   chapters-completed gate holds in that mode** (Q11, reading R3: chapters I-IV won on the mode's own record; Heroic also
   needs Normal Chapter V won). **provisional** (R3).
3. A won chapter shows from the wing progress (grant 2 Normal, 3 Heroic); locked chapters show the wing's own lock. **[LIVE]**
4. **Chapter V needs no player deck.** `AdventureConfig.DoesMissionRequireDeck` returns `Player1DeckId == 0` (IL_0012,
   IL_0018); 3432 / 3437 have deck 2572, so `PlayButtonRelease` (IL_0062) skips the tray and the playmat and calls
   `GameMgr.FindGame` directly (IL_00cf). The driver therefore starts the finale from its `FindGame` hook (the existing
   `BlockServerGame` prefix) when the session is in LOCATION_SELECT with a Chapter V mission and no fight staged; the first
   explorer and power are the in-match choice (§H).
5. A Play the driver refuses (an open owner question, `RetailRun.Blocked`): the driver's Play hook (playmat Start, or the
   book's `FindGame` for Chapter V) returns without a game, logs `RETAIL_ADVENTURE blocked: owner question Qn` and shows the
   driver's popup; the client shows no own message. **[LIVE]**

## §D The loadout

1. Lock-in order (`GoToNextLoadoutState`): treasure satchel first (IL_0040 / IL_0049), then Hero Power (IL_002e), then deck
   (IL_0020). `LockInNewRunSelectionsAndTransition` saves 238 (IL_008c), 239 (IL_0103), 236 (IL_0130), 237 (IL_0166), 443
   (IL_019c) and 246 (IL_01d8). `AdventureConfig.ValidLoadoutIsLockedInForSelectedAdventure` reads 238 (IL_002e), 236
   (IL_0041), 237 (IL_0054), 443 (IL_0067) and 239 (IL_00b1).
2. Decks: ADVENTURE_DECK 93-108, four per explorer (Elise 2564-2566 / 2614, Brann 2611-2613 / 2617, Reno 2605-2607 / 2615,
   Finley 2608-2610 / 2616), sort 0-3; sort 1-3 open on BOSS_WINS (PALADIN 82, DRUID 86, HUNTER 96, MAGE 98) at the row's
   `unlockValue` (8 / 16 / 24), through `AdventureUtils.AdventureRewardIsUnlocked` (DAL map §D.1). Sort 3 is the Random deck (Q6: its
   generator is open; **provisional**). Its display is the pouch with the row's texture, last in sort order. **[LIVE]**
3. Powers: ADVENTURE_HERO_POWER 28-39; HP1 free, HP2 / HP3 on subkeys 314-321 (numeric, no `GameSaveKeySubkeyId` name).
4. Signature treasures: ADVENTURE_LOADOUT_TREASURES 1-27 (adventure 513), six per explorer. Sort 0 free; sort 1 BOSS_WINS
   >= 5; sort 2 the explorer's plague-lord damage, subkeys 486 (HUNTER), 487 (MAGE), 488 (DRUID), 489 (PALADIN), >= 50;
   sort 3-5 RUN_WINS (83 / 87 / 97 / 99) >= 1 / 2 / 3. Sort 3 (ULDA_015-018) has `upgradeGameSaveSubkeyId` 490 (HUNTER), 491
   (MAGE), 492 (DRUID), 493 (PALADIN) at `upgradeValue` 4 and the Sr card (ULDA_020-023).
   - `AdventureUtils.AdventureTreasureIsUnlocked` reads `UnlockGameSaveSubkey` / `UnlockValue` (IL_0002, IL_0008) and
     `AdventureTreasureIsUpgraded` reads `UpgradeGameSaveSubkey` / `UpgradeValue` (IL_0002, IL_0008); both compare the
     server subkey's value with the threshold. Subkeys 486-493 have no enum name: the driver writes them by number.
   - 443 `DUNGEON_CRAWL_PLAYER_SELECTED_LOADOUT_TREASURE_ID` is the dbId of the card, or of the Sr card when upgraded
     (`OnTreasureSatchelOptionSelected` IL_0019, IL_0029); the playmat satchel shows the upgrade through
     `AdventureTreasureIsUpgraded` (IL_03c8) and `get_UpgradedCardId` (IL_03f1, `<...>d__127`).
   - Notices 474 `NEWLY_UNLOCKED_LOADOUT_TREASURES` and 475 `AWARDED_LOADOUT_TREASURES` sit in the client key (90 / 379):
     client marks, kept by the existing `KeepClientWrite` ("NEWLY_UNLOCKED", "_AWARDED_"). **[LIVE]**
5. The plan's driver reading: the loadout is ready with an explorer, a chapter, an open deck, an open power, an offered
   signature and the chapter open (Task 14).

## §E Anomaly mode

1. As DAL map §E (the button is on the chapter book: `AnomalyModeButtonRelease` IL_0001 / IL_001b; available when every
   wing is owned and the wing `AllowsAnomaly`, IL_0010 / IL_0046). Preview: 392, else 58856 ULDA_713 (`LoadAnomalyModeCard`
   IL_0031 / IL_0044). Keys 246, 377, 243, 392 as DAL.
2. Wing 2249 (Chapter V) has no `allowsAnomaly`: the button is off for it, and the run starts without an anomaly (the
   stored preview stays). **[LIVE]**

## §F Active-run keys

1. `InitializeFromGameSaveData` reads the keys DAL map §F names (247, 241, 238, 375, 266, 443, 236, 376, 246, 377, 237, 368,
   369, 243, 392, 15, 239). 266 `SCENARIO_OVERRIDE` makes the tavern the next fight (§G).
2. 439 `DUNGEON_CRAWL_FINAL_BOSS_HEALTH` is a list indexed by `GetSortedWingUnlockIndex`, read only for a wing with
   `DisplayRaidBossHealth`: `AdventureBookPageDisplay.UpdateChapterDataModelWithChapterData` IL_025f (the flag),
   `RaidBossCardId` IL_027c, `GetTag` (Health) IL_02ed, `ldc 439` IL_032a, the list read IL_0338, `Mathf.Clamp` to the raid
   boss's printed Health IL_0360. So the book shows each Plague Lord's stored Health on its chapter page; a missing entry
   shows the printed Health. The driver writes the list for chapters I-IV, index chapter - 1, from the Plague Lord store
   (the run's staged Health for its chapter first), **provisional** (the index is the wing's sort, as DAL's book reading).
3. The phase display is the boss's own (ULDA_BOSS_37h-40h phase cards); no save key carries it. **[LIVE]**
4. NEXT_BOSS slots, Health and the bonuses are LOOT map §F's keys; the finale's Health is `ULDA_Explorers`' 200 shown as
   each explorer's 50 (Finale.ExplorerHealth). **[LIVE]**

## §G The tavern

1. 266 names 3438 (Normal) or 3439 (Heroic); the boss shown is Bazaar Bob (ULDA_BOSS_99h). **[LIVE]**
2. `GameMgr.CreateGameEntity`: ULDA_CITY 3428 ... ULDA_SANCTUM_HEROIC 3437 use
   `ULDA_Dungeon.InstantiateULDADungeonMissionEntityForBoss` (IL_1b2c); ULDA_TAVERN 3438 / ULDA_TAVERN_HEROIC 3439 create
   `new ULDA_Tavern()` (IL_1b37). The local match reports 3438 / 3439 for a visit.
3. `ULDA_Tavern`: `ShouldDoAlternateMulliganIntro` returns true and `DoAlternateMulliganIntro` runs
   `TavernMulliganIntro.Show` (IL_000a); `OnGameplaySceneLoaded` hides the enemy mana counter (IL_0022);
   `NotifyOfGameOver` calls `DisconnectFromGameServer` (IL_0011) and `SetNextMode` (IL_0036): **no end screen**.
4. VIP's seven-a-side board is an engine rule; the client shows what the match sends. **[LIVE]** (R7 mouse drag)
5. The Hearthstone escape: `ULDA_Dungeon.<HandleMissionEventWithTiming>d__154` handles mission event 58023 (IL_02ad), then
   `DisconnectFromGameServer` (IL_0b81-IL_0b87) and the post-game scene. **[LIVE]**

## §H The finale

1. 3432 / 3437: player1 `ULDA_Explorers` (200 Health), deck 2572, boss ULDA_BOSS_67h (Tekahn). The client builds the game
   from the server's match; it never reads deck 2572 itself (§C.4).
2. The first explorer and power are **an in-match choice** (the engine's relay, RelayChooseFirst), not a loadout: the book
   sends no 239 / 236 / 237 / 443 for Chapter V. **[LIVE]**
3. The relay choice and the explorer swap show as the match sends them (a choice, the hero replaced). **[LIVE]**
4. `ULDA_Dungeon_Boss_67h` reacts to ULDA_015-018 and mission events 101-113 (VO and visuals only); the driver emits none.

## §I Crowns per chapter

1. As DAL map §I (`AbsDeckPickerTrayDisplay.SetUpHeroCrowns` IL_0041 / IL_0055 / IL_0089 / IL_00c2 / IL_00d6): subkeys
   309-313 (HERO_CARD_WING), 299-303 (HERO_POWER_WING), 304-308 (DECK_WING), 478-482 (TREASURE_WING), by wing index.
2. Chapter V records no class crown (reading R6: no single explorer plays it). **provisional**
3. 403 / 404 (complete all wings), 400 / 401 (book reveal), 405, 460-464, 471, 483 are client marks.

## §J Boss prefabs and card backs

1. Mode 5: `Card_DungeonCrawl_Boss_ULD`, card back 178; mode 7: `Card_DungeonCrawl_Boss`, card back 179 (row values; a
   fight sends the data's card back). **[LIVE]**

## §K Voice-line flags

396-405, 460-464, 471 and 483 (`DUNGEON_CRAWL_HAS_SEEN_*`) are client "has seen" marks kept in the client key (90 / 379);
the driver emits no mission event.

## §L Blackrock Crash 574

Rows 1260 (574) and 1266 (582) use keys 389 / 390, card back 19, wing 2305 and no scenario. ULD uses 318 / 90, 380 / 379,
card backs 178 / 179, wings 1992 and 2246-2249 and scenarios 3428-3439: **no member or key is shared**, so the combined
mode's overlay (DAL map §L.4) and the ULD driver do not touch each other.
