# Retail Rumble Run: client map (addendum to the Dungeon Run and Monster Hunt client maps)

Binding for every client member plan `docs/superpowers/plans/2026-12-05-rumble-run-retail.md` Tasks 10 and 11 name. It adds
to `docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md` ("LOOT map") and
`docs/superpowers/specs/2026-12-05-monster-hunt-retail-client-map.md` ("GIL map"); a fact those maps state and this file
does not repeat holds for TRL unchanged. Read against the owner's 37.0 reference `Assembly-CSharp.dll`, decompiled with
ilspycmd 11.2; the decompiled sources stay in the scratchpad (`dr/dec/full/`, IL in `dr/dec/il/`) and are never committed.
Each fact names the member and the IL offsets it rests on (all in `AdventureDungeonCrawlDisplay` unless named). Client data
rows are from `data/dungeon-run/reference/client-tables.json` (build 254477).

Facts that hold everywhere below:
- ADVENTURE 432 (`AdventureDbId.TRL`, `productStringKey` TRL, standardEvent 10000142). AdventureData **1168** (mode
  DUNGEON_CRAWL 5, "Rastakhan's Rumble" / "Rumble Run"): `startingSubscene` 5, server key 51
  (`ADVENTURE_DATA_SERVER_TRL`), client key 52 (`ADVENTURE_DATA_CLIENT_TRL`), `dungeonCrawlSaveHeroUsingHeroDbId` 0,
  `dungeonCrawlPickHeroFirst` 0, **`dungeonCrawlSkipHeroSelect` 1, `dungeonCrawlMustPickShrine` 1**,
  `dungeonCrawlSelectChapter` 0, `dungeonCrawlDisplayHeroWinsPerChapter` 0, `dungeonCrawlIsRetireSupported` 0,
  `dungeonCrawlShowBossKillCount` 1, `ignoreHeroUnlockRequirement` 0, `bossCardBackId` 153, `dungeonCrawlBossCardPrefab`
  `Card_DungeonCrawl_Boss_Trl`, `prefabShownOnComplete` empty, banner "Rastakhan's Rumble Cleared!" (no `{0}`),
  requirements "Requires unlocking every class.". No other AdventureData row for 432: one mode.
- WING 1662 (`requiredEvent` 10000949, `unlocksAutomatically` 1, `dungeonCrawlBosses` 8). SCENARIO 2890 `TRLA_Dungeon`
  (wing 1662, mode 5, ruleType 1, placeholder boss `TRLA_207h`, no player-1 deck). ADVENTURE_MISSION 390 (2890, requires
  wing 1662 progress 1 flags 1).
- ADVENTURE_GUEST_HEROES 5-14 (wing 1662) give GUEST_HERO 14-23, all `unlockEvent` 164: 14 neutral `TRLA_209h` (sort 2), 15
  Mage, 16 Druid, 17 Hunter, 18 Paladin, 19 Priest, 20 Rogue, 21 Warrior, 22 Shaman, 23 Warlock (`TRLA_209h_<Class>`, sort
  1). Nothing in the client reads `GuestHeroDbfRecord.UnlockEvent` beyond loading it (`DbfUtils` only).
- Subkeys new to this map (`GameSaveKeySubkeyId`): `DUNGEON_CRAWL_SHRINE_OPTIONS` 247, `DUNGEON_CRAWL_PLAYER_CHOSEN_SHRINE`
  241, `DUNGEON_CRAWL_ALL_CLASSES_TOTAL_BOSS_WINS` 248, `_RUN_WINS` 249, `TRL_DUNGEON_HAS_SEEN_*_VO` 253-261.

## §A The chooser's Rastakhan's Rumble entry

1. One chooser button per displayed `AdventureDef` (LOOT map §A.3); the TRL prefab `AdventureDef_TRL` carries one sub-def,
   row 1168 (asset data: **[LIVE]** that one mode button shows).
2. Lock: `AdventureConfig.CanPlayMode(TRL, 5)` as LOOT map §A.5: false without all default heroes (row 1168 has
   `ignoreHeroUnlockRequirement` 0), else true for mode 5; no wing or scenario is read for mode 5. The locked text is the
   row's "Requires unlocking every class." (owner Q7 keeps the client's own gate; `UnlockEverything` opens it).
3. Event: `ShouldDisplayAdventure` / `IsAdventureEventActive(TRL)` (standard event 10000142) as LOOT map §A.4 and §H.3: the
   chooser answers both for a listed retail adventure.
4. Choose: `GetSubSceneFromMode(TRL, 5)` returns `GetCorrectSubSceneWhenLoadingDungeonCrawlMode()` (row starts at
   DUNGEON_CRAWL); row 1168 neither selects a chapter nor picks the hero first, so **the playmat (DUNGEON_CRAWL) always comes
   first**, with or without a run. ADVENTURER_PICKER is never reached for TRL (§C), although the adventure has guest heroes.

## §B The no-run flow: the shrine pick on the playmat

1. `InitializeFromGameSaveData()` reads `SHRINE_OPTIONS` 247 into `m_shrineOptions` (IL_00f8 `ldc.i4 247`) and
   `PLAYER_CHOSEN_SHRINE` 241 (IL_0199) into `m_selectedShrineIndex` (IL_0382). Both are read again **only** in the no-run,
   no-run-end branch (`!m_isRunActive` and not `ShouldShowRunCompletedScreen()`), under `m_mustPickShrine` (IL_07fc):
   - `m_shrineOptions == null` and the adventure is TRL: `GetDefaultStartingShrineOptions_TRL()` (IL_0822) =
     [52891 Krag'wa's Grace, 51920 Shirvallah's Vengeance, 53036 Pirate's Mark] (its IL_0006, IL_0012, IL_001e). A fallback
     for a missing key only; the driver always writes the key (owner Q4).
   - `m_selectedShrineIndex == 0` (IL_0838): the hero is reset to NEUTRAL (IL_0845 `ldc.i4.s 12`, IL_0847, the neutral
     Rikkar `TRLA_209h`) and `SetPlaymatStateForShrineSelection(m_shrineOptions)` (IL_0853) shows the offer; the next-boss
     card and Play button are not set up (`flag3` false).
   - otherwise (IL_0864): `m_shrineOptions[index - 1]` gives the class (`GetClassFromShrine` IL_0875: the shrine card's
     class), `UpdateHeroDataFromClass(class)` (IL_0884: Rikkar of that class, GIL map §B.6), `SetUpDeckListFromShrine`
     (IL_088d), `SelectedHeroCardDbId` from `GetHeroCardDbIdFromClassForDungeonCrawl` (IL_08ad); then the next-boss card
     and the Play button ("GLOBAL_PLAY", skip hero select) show as in LOOT map §B.2.
   - `SetUpBossKillCounter` (IL_08d1): the totals (§E).
2. `SetPlaymatStateForShrineSelection(List<long>)`: an empty list logs an error and returns (IL_0022, IL_0038; the playmat
   would stay empty: never write an empty offer); the deck button is disabled (IL_0040); with client key subkey 242
   `HAS_SEEN_DECK_SELECTION_TUTORIAL` 0 (IL_004f) a tutorial popup first, then `AdventureDungeonCrawlPlayMat.ShowShrineOptions`
   (IL_0090). `ShowShrineOptions` sets `OptionType.SHRINE_TREASURE` and SHOWING_OPTIONS, one `OptionData(SHRINE_TREASURE,
   [shrine dbId], i)` per shrine in the key's order; the header is `GLUE_ADVENTURE_DUNGEON_CRAWL_CHOOSE_SHRINE`.
3. `OnRewardOptionSelected(OptionData)` for SHRINE_TREASURE: the subkey is `PLAYER_CHOSEN_SHRINE` (IL_007f `ldc.i4 241`);
   `m_shrineOptions[index]` -> `UpdateHeroDataFromClass(GetClassFromShrine)` (IL_00ef, IL_00f4), the deck list emptied
   (IL_0105), and after the add animation `SetUpDeckListFromShrine` and the portrait change; then the client **saves
   `PLAYER_CHOSEN_SHRINE` = index + 1 on the server key** (`SaveSubkeys` IL_01d2) and re-runs
   `SetPlayMatStateFromGameSaveDataWhenReady` (IL_01e6). With no run active `SetPlayMatStateFromGameSaveData` shows the
   next-boss card (IL_012d `SetUpDefeatedBosses`, IL_0163 `ShowNextBoss`): the playmat leaves SHOWING_OPTIONS, so **no
   second pick is possible in that visit**, and on a later visit a non-zero `PLAYER_CHOSEN_SHRINE` shows the picked shrine's
   deck (§B.1), not the offer. The driver's `RewardPicked` prefix must accept SHRINE_TREASURE (today it aborts on any type
   but TREASURE and LOOT).
4. `SetUpDeckListFromShrine(shrineDbId, glow)`: the shrine card's tag 1099 (`PLAYER_BASE_SHRINE_DECK_ID`, IL_0025) names the
   DECK row; its DECK_CARD rows (IL_0041-IL_005e) then **the shrine card itself** (IL_0083) are the deck list. The client
   builds this from its own data, so the no-run deck list is the client's DECK row (2041-2069) + the shrine; the driver
   writes no deck for it.
5. Whether `SHRINE_OPTIONS` / `PLAYER_CHOSEN_SHRINE` must stay set during a run (chunk 3's open point): **no.** With a run
   active (`IS_RUN_ACTIVE` 81 > 0) or a run end due, `InitializeFromGameSaveData` takes the other branches, which read the
   hero from `DECK_CLASS` 15 (IL_02f2, `UpdateHeroDataFromClass` IL_0379) and the deck from `DECK_CARD_LIST` 14 (IL_007c);
   neither key is read there, and the only other reader is `OnRewardOptionSelected`'s SHRINE_TREASURE case (§B.3), which
   needs SHOWING_OPTIONS of type SHRINE_TREASURE. So the run's own `Shrine` (RetailRunState) holds the pick, and a started run
   clears the offer and the pick (as chunk 3 implemented). At a run's end the next offer (owner Q4) is written with
   `PLAYER_CHOSEN_SHRINE` 0 already: harmless while the graveyard shows, and the playmat a later visit shows (§B.1).

## §C Play: skip hero select

1. `OnPlayButtonPress(UIEvent)`: the first branch (hero select) needs `!m_shouldSkipHeroSelect` (IL_0043), so for TRL it is
   never taken: no class tray and no adventurer picker (`GoToHeroSelectSubscene` IL_005b is not reached). The second branch
   is the deck option (IL_0067 SHOWING_OPTIONS, IL_0075 `OptionType.DECK`), which TRL never shows. So **every Play on the
   TRL playmat goes to `QueueForGame()`** (IL_0090): with no run (a shrine picked), at a new run's round 1, and mid-run.
2. `QueueForGame()`: `GetHeroCardIdToUse()` (IL_0001; with guest heroes and `m_mustPickShrine` IL_001c it is
   `m_playerHeroData.HeroCardDbId`, IL_004c: Rikkar of the shrine's class) and **a server game**
   `GameMgr.FindGameWithHero(GameType, FT_WILD, GetMissionToPlay(), 0, hero, 0)` (IL_0027). Retail's server created the
   run on that game start.
3. Driver consequence: the `OnPlayButtonPress` prefix decides every TRL Play itself and never lets `QueueForGame` run: an
   active run plays its round (as LOOT); no run and a picked shrine (`PLAYER_CHOSEN_SHRINE` > 0, the profile's
   `ShrineChosen`) starts the shrine's run and its round 1 (`RetailDriverRules.PlayWithoutRun` "start"); no run and no pick
   is ignored ("ignore"; the playmat shows the offer and no Play button then). `BlockServerGame` stays the backstop
   (`FindGameWithHero` with a session in ADVENTURE aborts to the HUB). **[LIVE]**

## §D The active run and the run end

1. Active-run key set: as LOOT map §B-§E. `DECK_CLASS` 15 and `PLAYER_SELECTED_HERO_CLASS` 239 = the shrine's class: with
   guest heroes `UpdateHeroDataFromClass` resolves the class to the GUEST_HERO of that class
   (`AdventureUtils.GetHeroCardIdFromClassForDungeonCrawl`: the first guest hero whose card class matches; the neutral one
   only for NEUTRAL or INVALID), so the class shows Rikkar of that class; `HERO_CARD_DB_ID` stays unwritten (row 1168 does
   not save heroes by id). `HERO_POWER` 376 the class's basic power (Dungeon Run upgraded forms, owner Q7).
2. `DECK_CARD_LIST` 14: no client member says whether retail's server put the shrine card in it (the client only reads the
   list). The client's own no-run deck list is the DECK row **plus the shrine** (§B.4), so the active-run list is written
   the same way, the run deck then the shrine, then the held passives (the shrine upgrades TRLA_801-809, shown as cards as
   LOOT map §E shows passives): the list does not lose the shrine at the moment the run starts. Display only; the match
   puts the shrine on the board from the plan (`PlayerShrine`), never from this list. **[LIVE]**
3. `NEXT_BOSS_FIGHT` 19 (8 slots, the next champion's hero card, LOOT map §E), `NEXT_BOSS_HEALTH` 123 = 10 x round,
   `HERO_HEALTH` 130 = 20 + 5 x wins, `BOSSES_DEFEATED` 13 the beaten champions' hero cards.
4. Run end: as LOOT map §C. `BOSS_LOST_TO` 100 on a loss; `IS_RUN_ACTIVE` 0; `HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE` 168 = 0
   until the client's dismissal write (kept; clears the run record). The graveyard compares the defeated count with wing
   1662's 8 bosses. The banner has no class placeholder.

## §E Crowns and counters

1. `SetUpBossKillCounter(int)`: with `m_shouldSkipHeroSelect` (IL_0001) the per-class branch is skipped and the counter shows
   **`ALL_CLASSES_TOTAL_BOSS_WINS` 248 and `ALL_CLASSES_TOTAL_RUN_WINS` 249** from the server key (IL_0097, IL_00ae;
   `SetBossWins` IL_00c2, `SetRunWins` IL_00d3 when > 0). Correction to LOOT map §D: those two subkeys are read in this build,
   by this skip-hero-select branch; the Dungeon Run and Monster Hunt never take it. The driver already writes both totals.
2. `HasCompletedAdventureWithAllClasses()` with guest heroes (IL_0006) walks the guest heroes' card classes (IL_002a) and
   requires run wins > 0 for each class in the progress map (IL_0030, IL_003f): the neutral Rikkar's class is not in the map,
   so it is **true when all nine shrine classes have a won run**, read from `<CLASS>_RUN_WINS` (LOOT map §D numbers). Row
   1168 has no `prefabShownOnComplete`, so only the client's all-classes VO depends on it; no reward does (owner Q7).
3. Crowns per class: there is no class tray or picker for TRL (§C), so no crown display reads the per-class counters beyond
   §E.2 and the run end's first-time-as-class check (`GetRunWinsForClass(class) == 1`, LOOT map §C.2). The driver writes the
   per-class counters for the shrine class (owner Q7: crowns per shrine class) and the totals.

## §F Companions and passives

1. A companion offer (after wins 2 and 4) and the neutral passive offer (after win 6) are `TREASURE_OPTION` 26: one card
   dbId per option (a companion's card, a TRLA_801-809 passive's card), exactly as a Dungeon Run treasure offer;
   `OnRewardOptionSelected` adds `options[0]` to the deck tray (LOOT map §E) and saves `PLAYER_CHOSEN_TREASURE` 102. Nothing
   distinguishes a card from a treasure on the client's side.
2. Order: `SetPlayMatStateFromGameSaveData()` shows the treasure offer first (IL_00db `ShowTreasureOptions`, when
   `PLAYER_CHOSEN_TREASURE` 102 is 0, IL_007e), then the loot offer (IL_0116, `PLAYER_CHOSEN_LOOT` 101 = 0, IL_006a). So after
   rounds 2 and 4 the client offers the companion first, then the bundle, and the run's rules take the treasure pick first
   (`RetailRun.PickLoot` refuses while a treasure is open): the same order.

## §G Boss card frame and card back

1. `Card_DungeonCrawl_Boss_Trl` is the row's `DungeonCrawlBossCardPrefab`; the playmat and graveyard load it themselves.
2. Card back 153 is row 1168's `bossCardBackId` (LOOT map §G: `StartRun` reads it for the playmat's face-down boss cards);
   in a run fight the opponent's card back is the wire value (`StagedFight.BossCardBack` = the data's `bossCardBack` 153).
   **[LIVE]**
3. The Rumble Runner card back (153) on a won run: `GrantAdventureCardBack("TRL", "rumble-runner", 153)` through the
   profile's receipt (owner Q7: also when the profile owns it from the ladder: the receipt is written once, no duplicate),
   shown after the run-end dismissal as LOOT's. **[LIVE]**

## §H Client marks and mission events

1. `TRL_DUNGEON_HAS_SEEN_*_VO` 253-261 are VO "seen" flags of `TRL_MissionEntity` (its `VOPool`s), a game script of
   scenario 2890 that SoloStone's local match does not run; if any is written on the client key it is kept by the client
   marks (`_HAS_SEEN_`), as `HAS_SEEN_DECK_SELECTION_TUTORIAL` 242 (§B.2) is.
2. Mission events (TRL_MissionEntity 100-110, 300, 402-410, 500, 600, 700-709; research E6) are not emitted: out of scope.

## §I Needs no save key answers (owner flags, not code)

1. **Every Play queues a server game** (§C): taken from `OnPlayButtonPress`; live check.
2. **Wing 1662 and its event 10000949**: the TRL path reads no wing ownership or wing event (no picker; `CanPlayMode` mode 5
   reads none). The driver's wing answers (`OwnsWing`, `GetWingEventTiming`, `CanPlayScenario` for scenario 2890) act for a
   session whose classes have guest heroes, so they are on for TRL too: harmless, and the answer any other reader would want.
   **[LIVE]**
3. **Entry gate** as LOOT map §H.2 (owner Q7).
4. **No-run next-boss card**: after a pick and before the run starts, the next-boss card is scenario 2890's placeholder
   `TRLA_207h` (Hex Lord Malacrass) until a run exists (LOOT map §H.4).
5. **The client's fallback offer** (§B.1) shows only if the key is missing; the driver writes the profile's offer first.
