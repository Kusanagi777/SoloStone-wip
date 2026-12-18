using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Subscene = Assets.AdventureData.Adventuresubscene;

// The shared native dungeon-crawl driver (plan Task 11; client map docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md
// §A-§H): a retail solo adventure (the retail Dungeon Run first, LOOT 414 / DUNGEON_CRAWL 5) on the client's own playmat, class
// tray and run-end screens, generalising the proven spike (branch spike/native-loot). A session answers the adventure's two
// save keys in the client's memory cache only (SaveSubkeyToLocalCache, map §A), from RetailAdventureRuntime's run and progress
// (RetailKeys), clears them when it ends, and keeps only the client writes map §F names (the picks, the run-end dismissal, the
// client key's seen flags). Every other write is denied; the client's retail save data is never written.
// Monster Hunt (GIL 423; client map docs/superpowers/specs/2026-12-05-monster-hunt-retail-client-map.md, "GIL map"): with no run
// the playmat's Play opens the client's adventurer picker (GIL map §B), whose Choose (GuestHeroPickerTrayDisplay.PlayGame) starts
// the hunter's run; inside a GIL session the adventure's wings read owned with their event on (OwnsWing, GetWingEventTiming,
// GIL map §B.3) and the Final Challenge's scenario reads playable / defeated from its gate and win (CanPlayScenario,
// HasDefeatedScenario: wing 1650 progress, GIL map §F.5). The Final Challenge (mode 6) is a session of its own on the same keys:
// its BONUS_CHALLENGE screen's Play (AdventureBonusChallengeDisplay.OnPlayButton) starts the attempt's fight, and its card back
// is shown on the visit after the win.
// Rumble Run (TRL 432; client map docs/superpowers/specs/2026-12-05-rumble-run-retail-client-map.md, "TRL map"): row 1168 skips
// hero select and must pick a shrine. With no run the playmat shows the profile's shrine offer (SHRINE_OPTIONS, drawn before the
// keys are written); the shrine pick (OptionType SHRINE_TREASURE) is taken in OnRewardOptionSelected as the other picks, and
// Play (which the client would turn into a server game, TRL map §C) starts the picked shrine's run and its round 1.
//   - Entry: from the HUB (Open: keys, ResetSubScene(DUNGEON_CRAWL), navigate to ADVENTURE) or from the Solo Adventures chooser
//     already in ADVENTURE (OpenInScene: keys, ChangeSubScene(DUNGEON_CRAWL), as retail's ChangeSubSceneToSelectedAdventure).
//   - The playmat's Play (OnPlayButtonPress) with a run: the round's match starts directly from the playmat (LocalLadder
//     .StartRetailRun), as retail queues its game there; with no run the client opens its class tray (map §B.3), whose Choose
//     (DeckPickerTrayDisplay.PlayGame, map §B.5) starts the run and its first match the same way. No server game is queued.
//   - Picks: OnRewardOptionSelected takes the pick (RetailAdventureRuntime.Pick) and the client runs on by itself (map §E).
//   - After a fight: the result routes to the HUB, and there the playmat is entered again on the next state (a run end: the
//     client's own graveyard; its dismissal clears the run, then the reward card back is shown).
//   - Back on the playmat, a refused request, a failed load or any fault on the path: to the HUB, the run kept (RetailDriverRules).
// The Dalaran Heist (DALARAN 438, Normal 5 and Heroic 7; client map docs/superpowers/specs/2026-12-06-dalaran-heist-retail-client-map.md,
// "DAL map"): rows 1169 / 1247 select a chapter and pick the hero first. With no run and no locked-in loadout the session opens the
// chapter book (LOCATION_SELECT, §C, its anomaly button §E), whose Play goes to the adventurer picker (§B: its Choose saves the hero
// class and goes on to the playmat, the client's own path); the playmat's power and deck options and their lock-in (§D) are the
// client's, their writes (236-239, 246) kept on the mode's record (RetailAdventureRuntime.KeepSelection); the next Play starts the
// loadout's run and its round 1. The Heroic mode has its own keys (344 / 345) and record; its chapters open per chapter won in Normal
// (CanPlayScenario / HasDefeatedScenario answered from RetailDriverRules.ChapterWingProgress). Commander Bolan's reward is the
// treasure pick while it is open (§H); a tavern visit (§G) is the next fight after rounds 3 and 5 (the playmat is entered again
// when the round's last pick draws it).
// Tombs of Terror (ULDUM 513, Normal 5 and Heroic 7; client map docs/superpowers/specs/2026-12-06-tombs-of-terror-retail-client-map.md,
// "ULD map"): the Heist's path with explorers. The chapter book (§C), the explorer tray (§B, ADVENTURE_GUEST_HEROES 24-27 on the
// adventure's wings), the playmat's loadout with the signature treasure (§D: 443 kept on the mode's record with the other
// lock-in writes, the Jr / Sr notices 474 / 475 kept in the client key) and the anomaly button (§E) are the client's own. The keys
// add the signature unlock and upgrade subkeys 486-493 and FINAL_BOSS_HEALTH per Plague Lord wing (§F.2, from the Plague Lord
// store). Chapter V needs no player deck, so the book's Play goes straight to GameMgr.FindGame (§C.4): that prefix starts the
// finale (its first explorer picked in the match, §H) instead of a server game; Chapter V reads playable only once its gate holds.
// A tavern visit reports 3438 / 3439 (§G, the client's ULDA_Tavern). A Play an open owner question stops is refused and logged as
// "blocked: owner question Qn".
// Every hook acts only inside its own session and never throws into Harmony. Log lines: LogWarning, prefix RETAIL_ADVENTURE.
internal static class NativeAdventureDriver
{
    private const float RequestWindow = 15, SceneWindow = 90, ReopenDelay = 1;
    private enum Phase { Idle, Requesting, Entering, InAdventure, Leaving }

    private static ManualLogSource log;
    private static bool patched;
    private static Phase phase;
    private static float phaseSince, lastNavigate, reopenAt = -1;
    private static bool left, leaveRequested, reopen, inScene, fightStarted, finalChallenge, rewardsDue, wingAnswers;
    private static int recoveries;
    // The session's adventure: its id (the AdventureDbId member name), mode, client enums, keys and profile.
    private static string adventureId;
    private static int modeId;
    private static AdventureDbId adventure;
    private static AdventureModeDbId mode;
    private static GameSaveKeyId serverKey, clientKey;
    private static string sessionDirectory;
    private static HashSet<Navigation.NavigateBackHandler> navAtEntry;
    private static string lastTrace = "", lastMatState = "";
    private static MethodInfo saveToCache, setSelectedAdventure, setSelectedMode, setAdventureProperties;
    private static MethodInfo classTrayPlayGame, guestTrayPlayGame, setPlayButtonEnabled, setHeroButtonsEnabled;
    private static FieldInfo instanceField, playMatField, historyField, selectedHeroField, heroChosenField;

    // ------------------------------------------------------------------ setup

    internal static void Initialize(Harmony harmony, ManualLogSource logger)
    {
        log = logger;
        try
        {
            saveToCache = Req(typeof(GameSaveDataManager), "SaveSubkeyToLocalCache", null);
            setSelectedAdventure = Req(typeof(AdventureConfig), "set_SelectedAdventure", new[] { typeof(AdventureDbId) });
            setSelectedMode = Req(typeof(AdventureConfig), "set_SelectedMode", new[] { typeof(AdventureModeDbId) });
            setAdventureProperties = Req(typeof(AdventureConfig), "SetPropertiesForAdventureAndMode", Type.EmptyTypes);
            instanceField = ReqField(typeof(AdventureDungeonCrawlDisplay), "m_instance");
            playMatField = ReqField(typeof(AdventureDungeonCrawlDisplay), "m_playMat");
            historyField = ReqField(typeof(Navigation), "m_history");
            selectedHeroField = ReqField(typeof(AbsDeckPickerTrayDisplay), "m_selectedHeroButton");
            heroChosenField = ReqField(typeof(DeckPickerTrayDisplay), "m_heroChosen");
            classTrayPlayGame = Req(typeof(DeckPickerTrayDisplay), "PlayGame", Type.EmptyTypes);
            guestTrayPlayGame = Req(typeof(GuestHeroPickerTrayDisplay), "PlayGame", Type.EmptyTypes);
            setPlayButtonEnabled = Req(typeof(AbsDeckPickerTrayDisplay), "SetPlayButtonEnabled", new[] { typeof(bool) });
            setHeroButtonsEnabled = Req(typeof(AbsDeckPickerTrayDisplay), "SetHeroButtonsEnabled", new[] { typeof(bool) });

            Pre(harmony, typeof(AdventureConfig), "ShouldDisplayAdventure", new[] { typeof(AdventureDbId) }, nameof(DisplayOurs));
            Pre(harmony, typeof(AdventureConfig), "IsChapterSelectedBeforeDungeonCrawlScreenForSelectedAdventure", Type.EmptyTypes, nameof(NoChapter));
            Pre(harmony, typeof(AdventureConfig), "SubSceneGoBack", new[] { typeof(bool) }, nameof(GoBack));
            harmony.Patch(Req(typeof(AdventureConfig), "OnAdventureSceneAwake", Type.EmptyTypes), postfix: new HarmonyMethod(typeof(NativeAdventureDriver), nameof(KeepSelection)));
            Pre(harmony, typeof(AdventureDungeonCrawlDisplay), "OnPlayButtonPress", new[] { typeof(UIEvent) }, nameof(PlayPressed));
            Pre(harmony, typeof(DeckPickerTrayDisplay), "PlayGame", Type.EmptyTypes, nameof(ClassChosen));
            // The trays' Choose handler checks Network.IsLoggedIn before it calls PlayGame (offline: the reconnect dialog, and the
            // run never starts); inside a session the handler goes straight to PlayGame, as NativeDungeonRunPicker's Choose does.
            Pre(harmony, typeof(DeckPickerTrayDisplay), "OnPlayGameButtonReleased", new[] { typeof(UIEvent) }, nameof(ClassTrayChoose));
            Pre(harmony, typeof(AbsDeckPickerTrayDisplay), "OnPlayGameButtonReleased", new[] { typeof(UIEvent) }, nameof(GuestTrayChoose));
            // GIL map §B.5, §F.2: the adventurer picker's Choose and the Final Challenge screen's Play (both reached through a
            // delegate or a virtual call, so Mono cannot inline them into a caller).
            Pre(harmony, typeof(GuestHeroPickerTrayDisplay), "PlayGame", Type.EmptyTypes, nameof(HunterChosen));
            Pre(harmony, typeof(AdventureBonusChallengeDisplay), "OnPlayButton", new[] { typeof(UIEvent) }, nameof(FinalChallengePlay));
            // The trays' own Choose handlers start with Network.IsLoggedIn and, offline, show the reconnect dialog without ever
            // reaching PlayGame (the picker's ChooseClass/ChooseHero note the same); so Choose is also taken here, before that check.
            Pre(harmony, typeof(DeckPickerTrayDisplay), "OnPlayGameButtonReleased", new[] { typeof(UIEvent) }, nameof(ClassChosen));
            Pre(harmony, typeof(AbsDeckPickerTrayDisplay), "OnPlayGameButtonReleased", new[] { typeof(UIEvent) }, nameof(HunterChosenTray));
            // GIL map §B.3, §F.5: wing ownership, wing events and the Final Challenge scenario, answered inside a session only.
            harmony.Patch(Req(typeof(AdventureProgressMgr), "OwnsWing", new[] { typeof(int) }), postfix: new HarmonyMethod(typeof(NativeAdventureDriver), nameof(WingOwned)));
            Pre(harmony, typeof(AdventureProgressMgr), "GetWingEventTiming", new[] { typeof(int) }, nameof(WingEvent));
            harmony.Patch(Req(typeof(AdventureProgressMgr), "CanPlayScenario", new[] { typeof(int), typeof(bool) }),
                postfix: new HarmonyMethod(typeof(NativeAdventureDriver), nameof(ScenarioPlayable)));
            harmony.Patch(Req(typeof(AdventureProgressMgr), "HasDefeatedScenario", new[] { typeof(int), typeof(bool).MakeByRefType() }),
                postfix: new HarmonyMethod(typeof(NativeAdventureDriver), nameof(ScenarioDefeated)));
            harmony.Patch(Req(typeof(AdventureDungeonCrawlDisplay), "OnRewardOptionSelected", null),
                prefix: new HarmonyMethod(typeof(NativeAdventureDriver), nameof(RewardPicked)), postfix: new HarmonyMethod(typeof(NativeAdventureDriver), nameof(RewardPickedAfter)));
            harmony.Patch(Req(typeof(AdventureDungeonCrawlDisplay), "SetPlayMatStateFromGameSaveData", Type.EmptyTypes),
                prefix: new HarmonyMethod(typeof(NativeAdventureDriver), nameof(StateBefore)), postfix: new HarmonyMethod(typeof(NativeAdventureDriver), nameof(StateAfter)));
            Pre(harmony, typeof(GameMgr), "FindGame", null, nameof(BlockServerGame));
            Pre(harmony, typeof(GameMgr), "FindGameWithHero", null, nameof(BlockServerGame));
            Pre(harmony, typeof(GameMgr), "FindGameInternal", null, nameof(BlockServerGame));
            Pre(harmony, typeof(GameMgr), "RestartGame", Type.EmptyTypes, nameof(BlockServerGame));
            patched = true;
        }
        catch (Exception error) { patched = false; log?.LogError("RETAIL_ADVENTURE driver hooks not installed, retail adventures disabled: " + error); }
    }

    private static MethodInfo Req(Type type, string name, Type[] args) => AccessTools.Method(type, name, args) ?? throw new MissingMethodException(type.FullName, name);
    private static FieldInfo ReqField(Type type, string name) => AccessTools.Field(type, name) ?? throw new MissingFieldException(type.FullName, name);
    private static void Pre(Harmony harmony, Type type, string name, Type[] args, string prefix) =>
        harmony.Patch(Req(type, name, args), prefix: new HarmonyMethod(typeof(NativeAdventureDriver), prefix));
    private static void Log(string message) => log?.LogWarning("RETAIL_ADVENTURE " + message);
    private static void Set(Phase next) { if (phase != next) Log("phase " + phase + " -> " + next); phase = next; phaseSince = Time.realtimeSinceStartup; }
    private static float Elapsed => Time.realtimeSinceStartup - phaseSince;
    private static void Safe(string what, Action action) { try { action(); } catch (Exception error) { Log(what + " failed: " + error.GetType().Name + ": " + error.Message); } }

    /// <summary>The driver's hooks are installed (the chooser hands its choice to a driver that can take it).</summary>
    internal static bool Available => patched;
    /// <summary>A session is open: the hooks below act, and only then.</summary>
    internal static bool Active => phase != Phase.Idle;
    /// <summary>NativeUIProbe.Navigate admits ADVENTURE for the navigation this class starts.</summary>
    internal static bool Entering => phase == Phase.Entering;
    private static bool AtStableHub => SceneMgr.IsInitialized() && SceneMgr.Get().GetMode() == SceneMgr.Mode.HUB && !SceneMgr.Get().IsTransitioning();
    /// <summary>The driver's own path: entering, on the adventure's screens, or on the way back to the HUB.</summary>
    internal static bool OnPath => phase == Phase.Entering || phase == Phase.InAdventure || phase == Phase.Requesting && inScene
        || phase == Phase.Leaving && left && !AtStableHub;
    private static bool InAdventure => Active && SceneMgr.IsInitialized() && SceneMgr.Get().GetMode() == SceneMgr.Mode.ADVENTURE;

    // ------------------------------------------------------------------ entry

    /// <summary>
    /// Enters (<paramref name="adventureName"/>, <paramref name="modeValue"/>) from the HUB. True when the driver took it (a
    /// refusal is logged and shown); false when the adventure cannot be entered.
    /// </summary>
    internal static bool Open(string adventureName, int modeValue) => Begin(adventureName, modeValue, false, null);

    /// <summary>The Solo Adventures chooser's Choose (already in ADVENTURE): the playmat follows in the same scene.</summary>
    internal static bool OpenInScene(string adventureName, int modeValue, HashSet<Navigation.NavigateBackHandler> navBaseline) =>
        Begin(adventureName, modeValue, true, navBaseline);

    private static bool Begin(string adventureName, int modeValue, bool fromChooser, HashSet<Navigation.NavigateBackHandler> navBaseline)
    {
        if (!patched) { Log("open refused: the driver's hooks are not installed"); return false; }
        if (Active) { Log("open ignored: session already " + phase); return true; }
        try
        {
            string refusal = Refusal(adventureName, modeValue, out var record);
            if (refusal != null)
            {
                Log("open refused (" + adventureName + "/" + modeValue + "): " + refusal);
                Popup(refusal);
                return false;
            }
            adventureId = adventureName; modeId = modeValue;
            adventure = (AdventureDbId)Enum.Parse(typeof(AdventureDbId), adventureName);
            mode = (AdventureModeDbId)modeValue;
            serverKey = (GameSaveKeyId)record.GameSaveDataServerKey; clientKey = (GameSaveKeyId)record.GameSaveDataClientKey;
            sessionDirectory = LocalLadder.Profile?.DirectoryPath;
            inScene = fromChooser;
            navAtEntry = navBaseline;
            leaveRequested = reopen = fightStarted = false; recoveries = 0; lastTrace = ""; lastMatState = "";
            finalChallenge = RetailAdventureRuntime.FinalChallenge(adventureName, modeValue) != null;
            // A Final Challenge win's card back is shown on the visit after the fight (GIL map §G.3): no run end screen to wait for.
            rewardsDue = finalChallenge;
            // Only an adventure with guest heroes or a Final Challenge (GIL) gets the wing answers: the Dungeon Run reads its
            // client's own wing answers, as before.
            var data = RetailAdventureRuntime.Rules(adventureName).Data;
            // The Heist's guest heroes and chapter wings (DAL map §B.3, §C.2) get the same answers.
            wingAnswers = data.FinalChallenge != null || data.Classes.Any(c => c.GuestHero > 0) || data.HasChapters;
            left = fromChooser; // from the chooser the session is already in ADVENTURE: a fallback goes to the HUB
            Log("open " + adventureName + "/" + modeValue + (fromChooser ? " from the chooser" : " from the HUB") + ": adventure-data id=" + record.ID
                + " serverKey=" + serverKey + "(" + (int)serverKey + ") clientKey=" + clientKey + "(" + (int)clientKey + ")");
            RetailAdventureRuntime.RestageStale(adventureId, modeId);
            // A chapter adventure shows on this visit what was owed on entry (golden Zayle, Open O10); the others as before.
            if (RetailAdventureRuntime.EnsureGranted(adventureId, modeId) && data.HasChapters) rewardsDue = true;
            // DAL map §E.3: the chapter book's anomaly preview exists before the no-run keys are written.
            RetailAdventureRuntime.EnsureAnomalyPreview(adventureId, modeId);
            // TRL map §B.1: the shrine offer exists before the no-run keys are written (else the client's fallback shows).
            RetailAdventureRuntime.EnsureShrineOffer(adventureId, modeId);
            ClearKeys();
            Set(Phase.Requesting);
            var config = AdventureConfig.Get();
            config.SetSelectedAdventureMode(adventure, mode);
            config.RequestGameSaveDataKeysForSelectedAdventure(OnKeysReady);
            return true;
        }
        catch (Exception error) { log?.LogError("RETAIL_ADVENTURE open failed: " + error); End("open failed"); return false; }
    }

    // Why (adventureName, modeValue) cannot be entered now, or null with its AdventureData row (map: row 1158 for LOOT, keys
    // ADVENTURE_DATA_SERVER_LOOT 24 / ADVENTURE_DATA_CLIENT_LOOT 42).
    private static string Refusal(string adventureName, int modeValue, out AdventureDataDbfRecord record)
    {
        record = null;
        var rules = RetailAdventureRuntime.Rules(adventureName);
        if (rules == null) return "This adventure is unavailable: " + string.Join("; ", RetailAdventureRuntime.DisabledReasons(adventureName).Take(3));
        var fc = rules.Data.FinalChallenge != null && rules.Data.FinalChallenge.ModeId == modeValue ? rules.Data.FinalChallenge : null;
        // The Heist's Heroic mode (DAL map facts: row 1247, keys ADVENTURE_DATA_SERVER/CLIENT_DALARAN_HEROIC).
        bool heroic = rules.Data.IsHeroicMode(modeValue);
        if (rules.Data.ModeId != modeValue && fc == null && !heroic) return "This adventure has no mode " + modeValue + ".";
        int rowId = fc != null ? fc.AdventureDataId : heroic ? rules.Data.Heroic.AdventureDataId : rules.Data.AdventureDataId;
        if (LocalLadder.Screen == "Starting" || LocalLadder.Screen == "Playing" || LocalLadder.Profile?.HasPendingMatch != false)
            return "Finish the current match first.";
        // The combined mode's picker borrows the same adventure screens and hooks: one session at a time.
        if (NativeDungeonRunPicker.Active) return "Fan-made modes is open.";
        if (AdventureConfig.Get() == null) return "The adventure screens are not loaded.";
        // An unreadable retail-adventures.xml is never overwritten; the player is told instead of a silent fallback.
        try { RetailAdventureRuntime.Record(adventureName, modeValue); }
        catch (Exception error)
        {
            return "The Solo Adventures save (" + RetailAdventureStore.FileName + ") could not be read and is kept unchanged: "
                + error.GetType().Name + ": " + error.Message;
        }
        if (!Enum.IsDefined(typeof(AdventureDbId), adventureName)) return "The client has no adventure " + adventureName + ".";
        var db = (AdventureDbId)Enum.Parse(typeof(AdventureDbId), adventureName);
        if ((int)db != rules.Data.AdventureDbId) return "The client's adventure " + adventureName + " is " + (int)db + ", not " + rules.Data.AdventureDbId + ".";
        record = GameUtils.GetAdventureDataRecord((int)db, modeValue);
        if (record == null) return "The client has no AdventureData row for " + adventureName + "/" + modeValue + ".";
        if (record.ID != rowId) return "The client's AdventureData row is " + record.ID + ", not " + rowId + ".";
        string server = ((GameSaveKeyId)record.GameSaveDataServerKey).ToString(), client = ((GameSaveKeyId)record.GameSaveDataClientKey).ToString();
        if (server != rules.Data.ServerKeyName(modeValue) || client != rules.Data.ClientKeyName(modeValue))
            return "The client's save keys for " + adventureName + "/" + modeValue + " are " + server + "/" + client + ".";
        if (fc != null && !RetailAdventureRuntime.FinalChallengeOpen(adventureName)) return "The Final Challenge is locked: win a run with each hunter first.";
        if (heroic && !RetailAdventureRuntime.HeroicOpen(adventureName)) return "Heroic is locked: complete a Chapter in Normal mode first.";
        return null;
    }

    private static void OnKeysReady(bool success)
    {
        try
        {
            if (phase != Phase.Requesting) { Log("late save-key answer ignored in " + phase); return; }
            if (!success) { Abort("save keys refused"); return; }
            var manager = GameSaveDataManager.Get();
            if (!manager.IsDataReady(serverKey) || !manager.IsDataReady(clientKey)) { Abort("save keys answered but not ready"); return; }
            WriteKeys();
            var config = AdventureConfig.Get();
            var entry = (Subscene)Enum.Parse(typeof(Subscene), RetailDriverRules.EntrySubscene(RetailAdventureRuntime.Rules(adventureId)?.Data, modeId, Record()?.Run,
                RetailAdventureRuntime.LoadoutReady(adventureId, modeId)));
            if (inScene)
            {
                // From the chooser, as retail's ChangeSubSceneToSelectedAdventure callback: the playmat in the same scene.
                Set(Phase.InAdventure);
                left = true;
                config.ChangeSubScene(entry);
                return;
            }
            config.ResetSubScene(entry); // an empty back stack: Back on the playmat is ours (GoBack)
            navAtEntry = new HashSet<Navigation.NavigateBackHandler>(NavigationStack()?.ToArray() ?? new Navigation.NavigateBackHandler[0]);
            Set(Phase.Entering);
            NativeUIProbe.Navigate(SceneMgr.Mode.ADVENTURE);
            if (!NativeUIProbe.IsLoading(SceneMgr.Mode.ADVENTURE)) { Abort("navigation to ADVENTURE did not start"); return; }
            left = true;
        }
        catch (Exception error) { Abort("keys ready: " + error.GetType().Name + ": " + error.Message); }
    }

    // ------------------------------------------------------------------ the adventure's save keys (memory cache only)

    private static RetailAdventureRecord Record() => RetailAdventureRuntime.Record(adventureId, modeId);

    private static void ClearKeys()
    {
        var manager = GameSaveDataManager.Get();
        if (manager == null || serverKey == 0) return;
        manager.ClearLocalData(serverKey);
        manager.ClearLocalData(clientKey);
    }

    // RetailKeys.Server and RetailKeys.Client through SaveSubkeyToLocalCache; a subkey name the client lacks throws (the caller
    // aborts the session). only: when set, just those server subkeys.
    private static void WriteKeys(ICollection<string> only = null)
    {
        var rules = RetailAdventureRuntime.Rules(adventureId) ?? throw new InvalidOperationException("the adventure became unavailable");
        var record = Record() ?? throw new InvalidOperationException("no profile is open");
        var written = new List<string>();
        // The keys are the adventure's, shared by its modes: the run record's progress and client writes (GIL map §F.6).
        var shared = RetailAdventureRuntime.Record(adventureId, RetailAdventureRuntime.RunMode(adventureId, modeId)) ?? record;
        var fc = RetailAdventureRuntime.FinalChallenge(adventureId, modeId);
        foreach (var value in fc != null ? RetailKeys.FinalChallenge(fc, shared.Progress)
            : RetailKeys.Server(rules, record.Run, record.Progress, Db, modeId, RetailAdventureRuntime.UnlockEverythingOn,
                RetailAdventureRuntime.PlagueStore(adventureId, modeId)))
            if (only == null || only.Contains(value.Subkey ?? "#" + value.Id)) written.Add(Write(serverKey, value));
        if (only == null)
            foreach (var value in RetailKeys.Client(shared.Progress)) written.Add(Write(clientKey, value));
        var run = record.Run;
        Log("keys written " + serverKey + (only == null ? "" : " (" + string.Join(",", only) + ")") + ": run="
            + (run == null ? "none" + (record.Progress?.ShrineOffer?.Count > 0 ? " shrineOffer=" + string.Join(",", record.Progress.ShrineOffer)
                + " chosen=" + record.Progress.ShrineChosen : "") : run.Class + (run.Shrine == null ? "" : " shrine=" + run.Shrine) + " " + run.Phase + " wins=" + run.Wins + " next=" + (run.Wins < run.Bosses.Count ? run.Bosses[run.Wins] : "-")
                + " treasureOffer=" + (run.PendingTreasure == null ? "-" : string.Join(",", run.PendingTreasure.Offered))
                + " lootOffer=" + (run.PendingLoot.Count == 0 ? "-" : string.Join(" | ", run.PendingLoot.Select(b => b.Title + ":" + string.Join(",", b.Cards)))))
            + " :: " + string.Join("; ", written));
    }

    private static string Write(GameSaveKeyId key, RetailKeyValue value)
    {
        var subkey = value.Subkey != null ? (GameSaveKeySubkeyId)Enum.Parse(typeof(GameSaveKeySubkeyId), value.Subkey) : (GameSaveKeySubkeyId)value.Id;
        var values = value.Values ?? new long[0];
        saveToCache.Invoke(GameSaveDataManager.Get(), new object[] { new GameSaveDataManager.SubkeySaveRequest(key, subkey, values) });
        return subkey + "(" + (int)subkey + ")=" + string.Join(",", values.Select(v => v.ToString()));
    }

    // One server subkey written as given (a chapter adventure's pick follow-up: an emptied offer, a cleared pick).
    private static string WriteRaw(string subkey, params long[] values) => Write(serverKey, new RetailKeyValue { Subkey = subkey, Values = values });

    // A client dbId -> its card id (a kept Hero Power selection, RetailDriverRules.KeepSelection); null when unknown.
    private static string CardIdOf(long dbId)
    {
        try { return dbId > 0 && dbId <= int.MaxValue ? GameUtils.TranslateDbIdToCardId((int)dbId, false) : null; }
        catch (Exception) { return null; }
    }

    // An engine card id -> the client's dbId (through the id a match sends, NativeMatch.TransportCardId); 0 when unknown.
    private static long Db(string cardId)
    {
        if (string.IsNullOrEmpty(cardId)) return 0;
        try
        {
            int id = GameUtils.TranslateCardIdToDbId(NativeMatch.TransportCardId(cardId), false);
            return id > 0 && GameDbf.Card.GetRecord(id) != null ? id : 0;
        }
        catch (Exception) { return 0; }
    }

    // ------------------------------------------------------------------ per frame (NativeUIProbe.Update)

    internal static void Update()
    {
        if (!patched) return;
        try
        {
            if (phase == Phase.Idle)
            {
                ReopenWhenHome();
                return;
            }
            Tick();
        }
        catch (Exception error) { Abort("update: " + error.GetType().Name + ": " + error.Message); }
    }

    // After a fight (RetailAdventureRuntime.FightClosed) or a re-entry this class asked for: enter again once the HUB settled.
    private static void ReopenWhenHome()
    {
        bool fight = RetailAdventureRuntime.ReopenPending;
        if (!fight && reopenAt < 0) return;
        if (!AtStableHub || NativeUIProbe.SceneWaiting || NativeDungeonRunPicker.Active || NativeAdventureChooser.Active
            || LocalLadder.Screen != "Menu" || LocalLadder.Profile?.PendingRewardPresentation != null
            || LocalLadder.Profile?.HasPendingMatch != false || DialogManager.Get()?.ShowingDialog() == true) return;
        if (reopenAt < 0) { reopenAt = Time.realtimeSinceStartup + ReopenDelay; return; }
        if (Time.realtimeSinceStartup < reopenAt) return;
        reopenAt = -1;
        string next = adventureId; int nextMode = modeId;
        if (RetailAdventureRuntime.TakeReopen(out string after, out int afterMode)) { next = after; nextMode = afterMode; }
        if (next == null) return;
        Log("re-entering " + next + " with the next state");
        Open(next, nextMode);
    }

    private static void Tick()
    {
        if (!SceneMgr.IsInitialized()) return;
        var scene = SceneMgr.Get();
        SceneMgr.Mode now = scene.GetMode();
        bool busy = scene.IsTransitioning() || NativeUIProbe.SceneWaiting;
        Trace(now);
        // A profile switch ends the session; the run stays in the old profile's file (RetailDriverRules.OnProfileChanged).
        if (phase != Phase.Leaving && LocalLadder.Profile?.DirectoryPath != sessionDirectory && RetailDriverRules.OnProfileChanged(Active))
        {
            Abort("the profile changed");
            return;
        }
        switch (phase)
        {
            case Phase.Requesting:
                if (Elapsed > RequestWindow) Abort("save keys not answered in " + RequestWindow + "s");
                break;
            case Phase.Entering:
                if (now == SceneMgr.Mode.ADVENTURE && !busy) { Set(Phase.InAdventure); Log("in ADVENTURE subscene=" + AdventureConfig.Get()?.CurrentSubScene); }
                else if (Elapsed > SceneWindow) Abort("ADVENTURE did not load in " + SceneWindow + "s");
                break;
            case Phase.InAdventure:
                if (busy) break;
                if (now != SceneMgr.Mode.ADVENTURE) { End(fightStarted && now == SceneMgr.Mode.GAMEPLAY ? "the fight began" : "left ADVENTURE for " + now); break; }
                if (rewardsDue && (!finalChallenge || AdventureConfig.Get()?.CurrentSubScene == Subscene.BONUS_CHALLENGE) && DialogManager.Get()?.ShowingDialog() != true)
                {
                    rewardsDue = false;
                    PresentRewards();
                }
                // A staged fight that fell back to the menu while still here (its stage failed): to the HUB and in again.
                if (fightStarted && LocalLadder.Screen == "Menu" && !RetailAdventureRuntime.InRetailMatch)
                {
                    fightStarted = false;
                    Log("the fight did not leave the adventure; re-entering from the HUB");
                    reopen = true; leaveRequested = true;
                }
                if (leaveRequested && !fightStarted) { leaveRequested = false; Set(Phase.Leaving); GoHub(); }
                break;
            case Phase.Leaving:
                if (busy) break;
                if (LocalLadder.Screen == "Starting" || LocalLadder.Screen == "Playing") { End("a fight is staged"); break; }
                if (now == SceneMgr.Mode.HUB || !left)
                {
                    bool again = reopen;
                    End(again ? "at HUB, re-entering" : "back at HUB");
                    if (again) reopenAt = Time.realtimeSinceStartup + ReopenDelay;
                }
                else if (Elapsed <= SceneWindow) GoHub();
                else if (now == SceneMgr.Mode.ADVENTURE) { Log("HUB not reached: SceneMgr.SetNextMode(HUB)"); scene.SetNextMode(SceneMgr.Mode.HUB); phaseSince = Time.realtimeSinceStartup; }
                else End("gave up outside ADVENTURE in " + now);
                break;
        }
    }

    private static void GoHub()
    {
        if (Time.realtimeSinceStartup - lastNavigate < 2) return;
        lastNavigate = Time.realtimeSinceStartup;
        Log("navigating to HUB from " + SceneMgr.Get().GetMode());
        NativeUIProbe.Navigate(SceneMgr.Mode.HUB);
    }

    // The subscene and the playmat's state, logged on every change (the owner's live report reads these).
    private static void Trace(SceneMgr.Mode now)
    {
        var config = AdventureConfig.Get();
        string where = config == null ? "none" : now + "/" + config.CurrentSubScene;
        if (where != lastTrace) { Log("subscene " + (lastTrace.Length == 0 ? "start" : lastTrace) + " -> " + where); lastTrace = where; }
        string mat = MatState();
        if (mat != lastMatState) { Log("playmat state " + (lastMatState.Length == 0 ? "-" : lastMatState) + " -> " + mat); lastMatState = mat; }
    }

    private static AdventureDungeonCrawlDisplay Display => instanceField?.GetValue(null) as AdventureDungeonCrawlDisplay;
    private static AdventureDungeonCrawlPlayMat PlayMat
    {
        get { var display = Display; return display == null ? null : playMatField?.GetValue(display) as AdventureDungeonCrawlPlayMat; }
    }
    private static string MatState()
    {
        try { var mat = PlayMat; return mat == null ? "none" : mat.GetPlayMatState() + "/" + mat.GetPlayMatOptionType(); }
        catch (Exception error) { return "?" + error.GetType().Name; }
    }

    private static void End(string why)
    {
        if (phase != Phase.Idle) Log("session ended: " + why);
        phase = Phase.Idle; leaveRequested = false; fightStarted = false; rewardsDue = false;
        if (!reopen) reopenAt = -1;
        reopen = false;
        Safe("navigation cleanup", CleanNavigation);
        Safe("save cleanup", ClearKeys);
        navAtEntry = null;
    }

    /// <summary>Any fault on the driver's path: to the HUB, the run kept (RetailDriverRules.OnAbort).</summary>
    internal static void Abort(string why)
    {
        try
        {
            log?.LogError("RETAIL_ADVENTURE fallback to HUB (" + RetailDriverRules.OnAbort(phase.ToString()) + "): " + why);
            if (phase == Phase.Idle || phase == Phase.Leaving) { reopen = false; return; }
            reopen = false;
            // Still at the HUB (keys requested from it): nothing to leave. From the chooser the session is in ADVENTURE (left).
            if (!left) { End("aborted before leaving the HUB"); return; }
            Set(Phase.Leaving);
        }
        catch (Exception) { }
    }

    /// <summary>NativeUIProbe.Fail: a block on the driver's path becomes its fallback to the HUB.</summary>
    internal static bool Recover(Exception error)
    {
        if (!OnPath) return false;
        if (++recoveries <= 3) log?.LogError("RETAIL_ADVENTURE NATIVE_UI_BLOCKED on the driver's path, recovered (" + recoveries + "): " + error);
        Abort("native UI block: " + error.GetType().Name + ": " + error.Message);
        return true;
    }

    /// <summary>NativeUIProbe.Fail raised a real block (off the path): the native UI stops ticking, so the session stands down.</summary>
    internal static void Blocked()
    {
        if (!Active) return;
        try { End("native UI blocked in " + phase); } catch (Exception) { }
    }

    internal static bool RefuseCache(Type type)
    {
        if (!OnPath) return false;
        Abort("unknown/missing NetCache " + type.FullName);
        return true;
    }

    private static Stack<Navigation.NavigateBackHandler> NavigationStack() => historyField?.GetValue(null) as Stack<Navigation.NavigateBackHandler>;

    // As NativeDungeonRunPicker.CleanNavigation: drop the back handlers the adventure screens pushed during the session.
    private static void CleanNavigation()
    {
        var stack = NavigationStack();
        if (stack == null) return;
        var keep = new List<Navigation.NavigateBackHandler>();
        int removed = 0;
        foreach (var handler in stack.ToArray())
        {
            bool before = navAtEntry != null && navAtEntry.Contains(handler);
            Type type = handler?.Method.DeclaringType;
            while (type?.DeclaringType != null) type = type.DeclaringType;
            bool stale = handler != null && (handler.Target is UnityEngine.Object owner && owner == null
                || type != null && (type.Name.StartsWith("Adventure", StringComparison.Ordinal) || type.Name.StartsWith("DungeonCrawl", StringComparison.Ordinal)
                    || type.Name.EndsWith("DeckPickerTrayDisplay", StringComparison.Ordinal)));
            if (!before && stale) removed++; else keep.Add(handler);
        }
        if (removed == 0) return;
        keep.Reverse();
        historyField.SetValue(null, new Stack<Navigation.NavigateBackHandler>(keep));
        Log("navigation cleanup removed " + removed + " handler(s)");
    }

    private static void Popup(string text)
    {
        try
        {
            DialogManager.Get()?.ShowPopup(new AlertPopup.PopupInfo {
                m_headerText = "Solo Adventures", m_text = text, m_responseDisplay = AlertPopup.ResponseDisplay.OK });
        }
        catch (Exception error) { Log("popup failed: " + error.Message); }
    }

    // ------------------------------------------------------------------ save data (NativeUIProbe.Preferences / SavePreferences)

    private static bool OurKey(GameSaveKeyId key) => serverKey != 0 && (key == serverKey || key == clientKey);
    internal static bool AllowsKey(GameSaveKeyId key) => (phase == Phase.Requesting || OnPath) && OurKey(key);

    /// <summary>Map §F: the kept server writes (RetailDriverRules.KeepServerWrite) and client marks; every other is denied.</summary>
    internal static bool AllowsSave(GameSaveKeyId key, GameSaveKeySubkeyId subkey) => OnPath && OurKey(key)
        && (key == serverKey ? RetailDriverRules.KeepServerWrite(subkey.ToString(), SessionData) : RetailDriverRules.KeepClientWrite(subkey.ToString(), SessionData));

    // The session adventure's data (null when it became unavailable).
    private static RetailAdventureData SessionData => adventureId == null ? null : RetailAdventureRuntime.Rules(adventureId)?.Data;
    private static bool ChapterSession => SessionData?.HasChapters == true;

    internal static bool ClaimRequest(ICollection<GameSaveKeyId> keys, bool valid)
    {
        if (!Active || keys == null) return false;
        if (!OnPath && !(phase == Phase.Requesting && keys.Any(OurKey))) return false;
        Log("save-data request " + string.Join(",", keys.Select(k => k + "(" + (int)k + ")")) + (valid ? " answered from memory" : " REFUSED"));
        if (!valid) Abort("unknown save-data key requested");
        return true;
    }

    internal static void NoteSave(GameSaveDataManager.SubkeySaveRequest request, bool kept)
    {
        if (!OnPath || request == null || !OurKey(request.Key)) return;
        var values = request.Long_Values ?? new long[0];
        Log("save-data write " + request.Key + "/" + request.Subkey + "(" + (int)request.Subkey + ")=" + string.Join(",", values.Select(v => v.ToString()))
            + (kept ? " kept in memory" : " denied"));
        if (!kept) return;
        try
        {
            if (request.Key == clientKey) RetailAdventureRuntime.KeepClientWrite(adventureId, modeId, (int)request.Subkey, values);
            // Map §C.4: the run end was dismissed. The ended run's record goes; then its rewards are shown.
            else if (request.Subkey.ToString() == RetailKeys.SeenRunComplete && values.Any(v => v > 0))
            {
                if (RetailAdventureRuntime.ClearEndedRun(adventureId, modeId)) PresentRewards();
            }
            // DAL map §B.4, §C.3, §D.3, §E.4: a chapter adventure's lock-in writes (hero class, chapter, deck, power, anomaly toggle).
            else if (ChapterSession && Record()?.Run == null)
                RetailAdventureRuntime.KeepSelection(adventureId, modeId, request.Subkey.ToString(), values.Length > 0 ? values[0] : 0, CardIdOf);
            // PLAYER_CHOSEN_*: the pick was taken in OnRewardOptionSelected's prefix; the write only stays in memory.
        }
        catch (Exception error) { Abort("save write: " + error.GetType().Name + ": " + error.Message); }
    }

    // The rewards granted at the run end: the card back on the client's own reward presentation (CardBackRewardData, as
    // NativeTierRewards builds it), owed rewards listed in a popup.
    private static void PresentRewards()
    {
        var grants = RetailAdventureRuntime.TakePendingRewards();
        if (grants.Count == 0) return;
        var owed = grants.Where(g => g.Kind == RetailGrant.KindOwed).Select(g => g.OwedId).ToList();
        void ShowOwed()
        {
            if (owed.Count > 0) Popup("Rewards owed (recorded on this profile; they cannot be opened here yet): " + string.Join(", ", owed));
        }
        var backs = grants.Where(g => g.Kind == RetailGrant.KindCardBack).Select(g => (RewardData)new CardBackRewardData(g.CardBackId)).ToList();
        if (backs.Count == 0) { ShowOwed(); return; }
        try
        {
            Log("showing reward card back(s) " + string.Join(",", grants.Where(g => g.Kind == RetailGrant.KindCardBack).Select(g => g.CardBackId)));
            RewardUtils.LoadAndDisplayRewards(backs, () => { try { ShowOwed(); } catch (Exception) { } });
        }
        catch (Exception error)
        {
            Log("reward presentation failed (the card back is owned): " + error.Message);
            Popup("New card back unlocked: it is in your collection.");
            ShowOwed();
        }
    }

    // ------------------------------------------------------------------ hooks (each acts only inside its own session)

    private static bool Ours(AdventureConfig config) => config != null && config.GetSelectedAdventure() == adventure && config.GetSelectedMode() == mode;

    private static bool DisplayOurs(AdventureDbId __0, ref bool __result)
    {
        if (!Active || __0 != adventure) return true;
        __result = true; return false;
    }

    private static bool NoChapter(AdventureConfig __instance, ref bool __result)
    {
        // A chapter adventure (the Heist, DAL map §B.1) keeps its row's own answer: the chapter is selected first.
        if (!Active || !Ours(__instance) || ChapterSession) return true;
        __result = false; return false;
    }

    private static void KeepSelection(AdventureConfig __instance)
    {
        if (!Active) return;
        try
        {
            if (Ours(__instance)) { Log("scene awake kept " + adventure + "/" + mode + " subscene=" + __instance.CurrentSubScene); return; }
            Log("scene awake read " + __instance.GetSelectedAdventure() + "/" + __instance.GetSelectedMode() + "; restoring " + adventure + "/" + mode);
            setSelectedAdventure.Invoke(__instance, new object[] { adventure });
            setSelectedMode.Invoke(__instance, new object[] { mode });
            setAdventureProperties.Invoke(__instance, null);
        }
        catch (Exception error) { Abort("scene awake: " + error.GetType().Name + ": " + error.Message); }
    }

    // Back / Escape: from the class tray the client's own way back to the playmat; from the playmat out to the HUB, the run kept.
    private static bool GoBack(AdventureConfig __instance)
    {
        if (!InAdventure || !Ours(__instance)) return true;
        try
        {
            if ((__instance.CurrentSubScene == Subscene.MISSION_DECK_PICKER || __instance.CurrentSubScene == Subscene.ADVENTURER_PICKER)
                && phase == Phase.InAdventure && !fightStarted)
            {
                Log("back from " + __instance.CurrentSubScene + ": to the playmat");
                return true;
            }
            Log("back from " + __instance.CurrentSubScene + (phase == Phase.InAdventure ? ": returning to HUB" : " while " + phase + ": ignored"));
            if (phase == Phase.InAdventure && !fightStarted) { leaveRequested = true; reopen = false; }
        }
        catch (Exception error) { Abort("back: " + error.GetType().Name + ": " + error.Message); }
        return false;
    }

    private static bool BlockServerGame()
    {
        if (!InAdventure) return true;
        try
        {
            // ULD map §C.4: the chapter book's Play on Chapter V (a mission with a player deck of its own) goes straight to FindGame;
            // in a Tombs session with no run that is the finale's start, not a server game.
            if (FinaleFromBook())
            {
                if (phase != Phase.InAdventure || leaveRequested || fightStarted) { Log("Chapter V Play while " + phase + ": ignored"); return false; }
                Log("PLAY on Chapter V from the chapter book: starting the finale");
                Fight(finale: true);
                return false;
            }
        }
        catch (Exception error) { Abort("Chapter V Play: " + error.GetType().Name + ": " + error.Message); return false; }
        Abort("the client tried to queue a server game");
        return false;
    }

    // Whether the client's FindGame is the chapter book's Play on an explorer adventure's finale chapter with no run (ULD map §C.4).
    private static bool FinaleFromBook()
    {
        var config = AdventureConfig.Get();
        var d = SessionData;
        if (!Ours(config) || !RetailKeys.Explorers(d) || d.Finale == null || config.CurrentSubScene != Subscene.LOCATION_SELECT || Record()?.Run != null) return false;
        int mission = (int)config.GetMission();
        var row = d.Chapters.FirstOrDefault(c => c.Scenario == mission || c.HeroicScenario == mission);
        return row != null && row.FinalBoss == d.Finale.Encounter && (d.IsHeroicMode(modeId) ? row.HeroicScenario : row.Scenario) == mission;
    }

    // AdventureDungeonCrawlDisplay.OnPlayButtonPress (map §B.3, §B.6): with an active run the round's match starts here (whatever
    // the bosses beaten, so the client's own first branch never sends a run to the class tray); with no run the client opens its
    // class tray (LOOT) or adventurer picker (GIL), and a shrine adventure (TRL map §C.3, which the client would send to a server
    // game) starts the picked shrine's run here, or ignores the press with no shrine picked; an ended run (its graveyard showing)
    // or an unpicked offer ignores the press.
    private static bool PlayPressed()
    {
        if (!InAdventure || !Ours(AdventureConfig.Get())) return true;
        try
        {
            if (phase != Phase.InAdventure || leaveRequested || fightStarted) { Log("Play while " + phase + (fightStarted ? " (fight staged)" : "") + ": ignored"); return false; }
            var run = Record()?.Run;
            Log("PLAY pressed: playmat " + MatState() + " run=" + (run == null ? "none" : run.Phase + " wins=" + run.Wins));
            if (run == null && ChapterSession)
            {
                // DAL map §D: the playmat's power / deck options are the client's; Play on the deck options is its lock-in.
                var mat = PlayMat;
                if (mat != null && mat.GetPlayMatState() == AdventureDungeonCrawlPlayMat.PlayMatState.SHOWING_OPTIONS)
                {
                    Log("Play on the loadout options: the client's lock-in");
                    return true;
                }
                bool ready = RetailAdventureRuntime.LoadoutReady(adventureId, modeId);
                string loadoutDecision = RetailDriverRules.PlayWithoutRun(SessionData, 0, ready);
                if (loadoutDecision == RetailDriverRules.PlayStart)
                {
                    Log("PLAY with the loadout locked in: starting its run");
                    Fight(reenterOnRefusal: true);
                    return false;
                }
                // Not ready: a locked Heroic chapter's Play is refused here, never sent to a server game.
                var loadout = Record()?.Progress?.Loadout;
                if (loadout != null && loadout.Chapter > 0 && RetailKeys.Explorers(SessionData) && !RetailAdventureRuntime.ChapterOpen(adventureId, modeId, loadout.Chapter))
                {
                    // ULD map §C.2: a Tombs chapter is also locked by Chapter V's gate (reading R3).
                    Log("Play on a locked chapter " + loadout.Chapter + ": refused");
                    Popup("This chapter is locked: win the chapters it needs first.");
                    return false;
                }
                if (loadout != null && loadout.Chapter > 0 && SessionData.IsHeroicMode(modeId)
                    && !RetailProgressRules.HeroicChapterOpen(RetailAdventureRuntime.NormalProgress(adventureId), loadout.Chapter, RetailAdventureRuntime.UnlockEverythingOn))
                {
                    Log("Play on a locked Heroic chapter " + loadout.Chapter + ": refused");
                    Popup("This Heroic chapter is locked: win it in Normal first.");
                    return false;
                }
                Log("Play with no loadout locked in: the client's own step");
                return true;
            }
            if (run == null)
            {
                var data = RetailAdventureRuntime.Rules(adventureId)?.Data;
                int chosen = Record()?.Progress?.ShrineChosen ?? 0;
                string decision = RetailDriverRules.PlayWithoutRun(data, chosen);
                if (decision == RetailDriverRules.PlayClient) return true; // no run: the client's class tray (map §B.3) or adventurer picker
                if (decision == RetailDriverRules.PlayIgnore) { Log("Play with no shrine picked: ignored (pick a shrine first)"); return false; }
                Log("PLAY with shrine " + chosen + " picked: starting its run");
                Fight(reenterOnRefusal: true);
                return false;
            }
            if (!run.Active) { Log("Play on an ended run: ignored"); return false; }
            if (run.Phase == RetailPhase.Picks)
            {
                // Plan Task 15: a run whose next step waits for an owner ruling (a bundle offer while the loot pools are open, Q9).
                string question = RetailDriverRules.BlockedPlay(RetailAdventureRuntime.Rules(adventureId), run);
                if (question != null)
                {
                    Log("blocked: owner question " + question + " (" + adventureId + "/" + modeId + " picks after round " + run.Wins + ")");
                    Popup("This run waits for an owner ruling (" + question + "); it is kept.");
                    return false;
                }
                Log("Play with an unpicked offer: ignored (pick first)");
                return false;
            }
            Fight();
        }
        catch (Exception error) { Abort("Play: " + error.GetType().Name + ": " + error.Message); }
        return false;
    }

    // DeckPickerTrayDisplay.OnPlayGameButtonReleased: the class tray's Choose button. Retail checks Network.IsLoggedIn first
    // (offline: "You are currently offline", and PlayGame never runs); inside a session PlayGame (ClassChosen) runs directly.
    private static bool ClassTrayChoose(DeckPickerTrayDisplay __instance)
    {
        var config = AdventureConfig.Get();
        if (!InAdventure || !Ours(config) || config.CurrentSubScene != Subscene.MISSION_DECK_PICKER) return true;
        return TrayChoose(__instance, classTrayPlayGame, "class", () => heroChosenField.SetValue(__instance, true));
    }

    // AbsDeckPickerTrayDisplay.OnPlayGameButtonReleased: the adventurer picker's Choose button (GuestHeroPickerTrayDisplay does not
    // override it); the same login check, then GuestHeroPickerTrayDisplay.PlayGame (HunterChosen, or the Heist's own hero pick).
    private static bool GuestTrayChoose(AbsDeckPickerTrayDisplay __instance)
    {
        var config = AdventureConfig.Get();
        if (!(__instance is GuestHeroPickerTrayDisplay) || !InAdventure || !Ours(config) || config.CurrentSubScene != Subscene.ADVENTURER_PICKER) return true;
        return TrayChoose(__instance, guestTrayPlayGame, "hero", null);
    }

    private static bool TrayChoose(AbsDeckPickerTrayDisplay tray, MethodInfo playGame, string what, Action mark)
    {
        try
        {
            if (phase != Phase.InAdventure || leaveRequested || fightStarted) { Log(what + " Choose while " + phase + ": ignored"); return false; }
            if (selectedHeroField.GetValue(tray) == null) { Log(what + " Choose with nothing selected: ignored"); return false; }
            mark?.Invoke();
            setPlayButtonEnabled.Invoke(tray, new object[] { false });
            setHeroButtonsEnabled.Invoke(tray, new object[] { false });
            Log(what + " Choose: past the client's login check to PlayGame");
            playGame.Invoke(tray, null); // the patched PlayGame: ClassChosen / HunterChosen
        }
        catch (Exception error)
        {
            var cause = error is TargetInvocationException && error.InnerException != null ? error.InnerException : error;
            Abort(what + " Choose: " + cause.GetType().Name + ": " + cause.Message);
        }
        return false;
    }

    // DeckPickerTrayDisplay.PlayGame (map §B.5): the class tray's Choose starts the run and its first match; no server game.
    private static bool ClassChosen(DeckPickerTrayDisplay __instance)
    {
        var config = AdventureConfig.Get();
        if (!InAdventure || !Ours(config) || config.CurrentSubScene != Subscene.MISSION_DECK_PICKER) return true;
        try
        {
            if (phase != Phase.InAdventure || leaveRequested || fightStarted) { Log("class Choose while " + phase + ": ignored"); return false; }
            var button = selectedHeroField.GetValue(__instance) as HeroPickerButton;
            if (button == null) { Abort("class Choose with no class selected"); return false; }
            var rules = RetailAdventureRuntime.Rules(adventureId);
            var cls = rules?.Data.Classes.FirstOrDefault(c => c.TagClass == (int)button.m_heroClass);
            if (cls == null) { Abort("class " + button.m_heroClass + " is not a class of " + adventureId); return false; }
            string refusal = RetailAdventureRuntime.NewRun(adventureId, modeId, cls.Class);
            Log("CLASS chosen " + button.m_heroClass + " -> " + cls.Class + (refusal == null ? ": run started" : ": refused: " + refusal));
            if (refusal != null) { Popup(refusal); Abort("new run refused: " + refusal); return false; }
            Fight(reenterOnRefusal: true);
        }
        catch (Exception error) { Abort("class Choose: " + error.GetType().Name + ": " + error.Message); }
        return false;
    }

    // GuestHeroPickerTrayDisplay.PlayGame (GIL map §B.5): the adventurer picker's Choose starts the hunter's run and its first match;
    // the chosen GUEST_HERO id names the data's class (its guestHero), checked against the button's class. No server game.
    // AbsDeckPickerTrayDisplay.OnPlayGameButtonReleased: the adventurer picker's Choose (GuestHeroPickerTrayDisplay does not
    // override it), taken before its Network.IsLoggedIn check; any other tray goes on as before.
    private static bool HunterChosenTray(AbsDeckPickerTrayDisplay __instance) =>
        !(__instance is GuestHeroPickerTrayDisplay guest) || HunterChosen(guest);

    private static bool HunterChosen(GuestHeroPickerTrayDisplay __instance)
    {
        var config = AdventureConfig.Get();
        if (!InAdventure || !Ours(config) || config.CurrentSubScene != Subscene.ADVENTURER_PICKER) return true;
        try
        {
            if (phase != Phase.InAdventure || leaveRequested || fightStarted) { Log("hunter Choose while " + phase + ": ignored"); return false; }
            var button = selectedHeroField.GetValue(__instance) as HeroPickerButton;
            // DAL map §B.4: the Heist's hero pick is the client's own (it saves the hero class and goes on to the playmat).
            if (ChapterSession)
            {
                Log("HERO chosen " + (button == null ? "(none)" : button.m_heroClass.ToString()) + ": the client's own path to the playmat");
                return true;
            }
            var guest = button?.GetGuestHero();
            if (guest == null) { Abort("hunter Choose with no hunter selected"); return false; }
            var rules = RetailAdventureRuntime.Rules(adventureId);
            var cls = rules?.Data.Classes.FirstOrDefault(c => c.GuestHero == guest.ID);
            if (cls == null || cls.TagClass != (int)button.m_heroClass)
            {
                Abort("guest hero " + guest.ID + " (" + button.m_heroClass + ") is not a hunter of " + adventureId);
                return false;
            }
            string refusal = RetailAdventureRuntime.NewRun(adventureId, modeId, cls.Class);
            Log("HUNTER chosen guest=" + guest.ID + " card=" + guest.CardId + " -> " + cls.Class + (refusal == null ? ": run started" : ": refused: " + refusal));
            if (refusal != null) { Popup(refusal); Abort("new run refused: " + refusal); return false; }
            Fight(reenterOnRefusal: true);
        }
        catch (Exception error) { Abort("hunter Choose: " + error.GetType().Name + ": " + error.Message); }
        return false;
    }

    // AdventureBonusChallengeDisplay.OnPlayButton (GIL map §F.2): the Final Challenge's attempt starts here; no server game.
    private static bool FinalChallengePlay()
    {
        var config = AdventureConfig.Get();
        if (!InAdventure || !finalChallenge || !Ours(config) || config.CurrentSubScene != Subscene.BONUS_CHALLENGE) return true;
        try
        {
            if (phase != Phase.InAdventure || leaveRequested || fightStarted) { Log("Final Challenge Play while " + phase + ": ignored"); return false; }
            var attempt = Record()?.Run;
            Log("FINAL CHALLENGE Play: attempt=" + (attempt == null ? "none" : attempt.Phase.ToString()));
            Fight();
        }
        catch (Exception error) { Abort("Final Challenge Play: " + error.GetType().Name + ": " + error.Message); }
        return false;
    }

    // GIL map §B.3 / §F.5: the wings and scenarios of the session's adventure, while the session is on its path (GIL only).
    private static bool OurWing(int wing)
    {
        if (!wingAnswers || !OnPath || adventure == 0) return false;
        try { return GameDbf.Wing.GetRecord(wing)?.AdventureId == (int)adventure; }
        catch (Exception) { return false; }
    }

    // The mode of one of the session adventure's scenarios, or 0 when the scenario is not the adventure's.
    private static int OurScenarioMode(int scenario)
    {
        if (!wingAnswers || !OnPath || adventure == 0) return 0;
        try { var row = GameDbf.Scenario.GetRecord(scenario); return row != null && row.AdventureId == (int)adventure ? row.ModeId : 0; }
        catch (Exception) { return 0; }
    }

    // AdventureProgressMgr.OwnsWing: offline no wing is owned; the adventure's own wings (the hunters' 1646-1649, Hagatha's 1650)
    // read owned in its session, so the adventurer picker does not lock the hunters (GIL map §B.3). Retail owned them for free.
    private static void WingOwned(int __0, ref bool __result)
    {
        try { if (!__result && OurWing(__0)) __result = true; }
        catch (Exception error) { Abort("wing ownership: " + error.Message); }
    }

    // AdventureProgressMgr.GetWingEventTiming: the adventure's wings' event (10000947) reads always on in its session, as the
    // chooser's IsAdventureEventActive does for the adventure (offline event timings; GIL map §B.3).
    private static bool WingEvent(int __0, ref EventTimingType __result)
    {
        try
        {
            if (!OurWing(__0)) return true;
            __result = EventTimingType.SPECIAL_EVENT_ALWAYS;
            return false;
        }
        catch (Exception error) { Abort("wing event: " + error.Message); return true; }
    }

    // AdventureProgressMgr.CanPlayScenario: the Final Challenge's scenario (mission 349: wing 1650 progress 1) is playable once its
    // gate is open; the adventure's other scenarios are playable (retail owned every wing). GIL map §F.5.
    private static void ScenarioPlayable(int __0, ref bool __result)
    {
        try
        {
            int mode = OurScenarioMode(__0);
            if (mode == 0) return;
            if (ChapterScenario(__0, out int chapter, out bool heroicMission))
            {
                __result = ChapterProgress(chapter) >= RetailDriverRules.ChapterRequires(heroicMission) && ChapterGateOpen(chapter, heroicMission);
                return;
            }
            var fc = RetailAdventureRuntime.Rules(adventureId)?.Data.FinalChallenge;
            __result = fc == null || mode != fc.ModeId || RetailDriverRules.WingProgress(RetailAdventureRuntime.FinalChallengeOpen(adventureId),
                RetailAdventureRuntime.FinalChallengeWon(adventureId)) >= 1;
        }
        catch (Exception error) { Abort("scenario playable: " + error.Message); }
    }

    // AdventureProgressMgr.HasDefeatedScenario: the Final Challenge's scenario (mission 349 grants wing 1650 progress 2) reads
    // defeated once it was won; the reward chest then shows open (GIL map §F.3).
    private static void ScenarioDefeated(int __0, ref bool __result)
    {
        try
        {
            int mode = OurScenarioMode(__0);
            if (mode != 0 && ChapterScenario(__0, out int chapter, out bool heroicMission))
            {
                __result = ChapterProgress(chapter) >= RetailDriverRules.ChapterGrants(heroicMission);
                return;
            }
            var fc = RetailAdventureRuntime.Rules(adventureId)?.Data.FinalChallenge;
            if (mode == 0 || fc == null || mode != fc.ModeId) return;
            __result = RetailDriverRules.WingProgress(RetailAdventureRuntime.FinalChallengeOpen(adventureId), RetailAdventureRuntime.FinalChallengeWon(adventureId)) >= 2;
        }
        catch (Exception error) { Abort("scenario defeated: " + error.Message); }
    }

    // ULD map §C.2: a chapter with a gate of its own (Tombs Chapter V, chapters-completed; Q11, reading R3) reads playable only once
    // its gate holds in the mission's mode (RetailProgressRules.ChapterOpen); every other chapter (the Heist's all) has no gate.
    private static bool ChapterGateOpen(int chapter, bool heroicMission)
    {
        var d = SessionData;
        var row = d?.ChapterAt(chapter);
        if (row?.Gate == null) return true;
        int mode = heroicMission && d.Heroic != null ? d.Heroic.ModeId : d.ModeId;
        return RetailAdventureRuntime.ChapterOpen(adventureId, mode, chapter);
    }

    // A chapter adventure's chapter scenario (DAL map facts: Normal 3005, 3188-3191; Heroic 3328-3332; ULD map facts: Normal
    // 3428-3432, Heroic 3433-3437); false for any other scenario (the taverns, 3236 / 3359 and 3438 / 3439, have no wing and stay
    // playable).
    private static bool ChapterScenario(int scenario, out int chapter, out bool heroicMission)
    {
        chapter = 0; heroicMission = false;
        var d = SessionData;
        if (d == null || !d.HasChapters) return false;
        var row = d.Chapters.FirstOrDefault(c => c.Scenario == scenario || c.HeroicScenario == scenario);
        if (row == null) return false;
        chapter = row.Chapter; heroicMission = row.HeroicScenario == scenario;
        return true;
    }

    // The chapter wing's progress the session answers (RetailDriverRules.ChapterWingProgress, from both modes' records).
    private static int ChapterProgress(int chapter) => RetailDriverRules.ChapterWingProgress(chapter, RetailAdventureRuntime.NormalProgress(adventureId),
        RetailAdventureRuntime.HeroicProgress(adventureId), modeId, RetailAdventureRuntime.UnlockEverythingOn);

    // The round's match, started directly from the adventure's screen (as retail queues its game there). A refusal is shown;
    // from the class tray the playmat is entered again on the new run.
    private static void Fight(bool reenterOnRefusal = false, bool finale = false)
    {
        string refusal = RetailAdventureRuntime.StartFight(adventureId, modeId, finale);
        if (refusal == null)
        {
            fightStarted = true;
            Log("FIGHT staged from " + AdventureConfig.Get()?.CurrentSubScene + "; waiting for GAMEPLAY");
            return;
        }
        Popup(refusal);
        if (reenterOnRefusal) { reopen = true; leaveRequested = true; }
    }

    // AdventureDungeonCrawlDisplay.OnRewardOptionSelected(OptionData) (map §E): the pick reaches the run before the client saves
    // PLAYER_CHOSEN_* = index + 1 and shows the next state by itself.
    private static bool pickTaken, rewardTaken;
    private static void RewardPicked(AdventureDungeonCrawlRewardOption.OptionData __0)
    {
        pickTaken = false;
        if (!InAdventure || phase != Phase.InAdventure || !Ours(AdventureConfig.Get())) return;
        try
        {
            var mat = PlayMat;
            // As the original: no pick unless the playmat shows its options (its own checks then return before saving).
            if (mat == null || mat.GetPlayMatState() != AdventureDungeonCrawlPlayMat.PlayMatState.SHOWING_OPTIONS) { Log("pick outside SHOWING_OPTIONS: left to the client"); return; }
            // DAL map §D: the Heist's Hero Power and deck options are the client's own loadout steps (kept at lock-in).
            if (ChapterSession && (__0.optionType == AdventureDungeonCrawlPlayMat.OptionType.HERO_POWER || __0.optionType == AdventureDungeonCrawlPlayMat.OptionType.DECK
                || __0.optionType == AdventureDungeonCrawlPlayMat.OptionType.TREASURE_SATCHEL))
            {
                Log("loadout option " + __0.optionType + " index=" + __0.index + ": left to the client");
                return;
            }
            // DAL map §H: Commander Bolan's reward is the treasure pick while it is open (provisional).
            string kind = __0.optionType == AdventureDungeonCrawlPlayMat.OptionType.TREASURE ? RetailKeys.TreasurePickKind(Record()?.Run)
                : __0.optionType == AdventureDungeonCrawlPlayMat.OptionType.LOOT ? RetailKeys.PickLoot
                // TRL map §B.3: the shrine offer with no run (the client then saves PLAYER_CHOSEN_SHRINE and shows the shrine's deck).
                : __0.optionType == AdventureDungeonCrawlPlayMat.OptionType.SHRINE_TREASURE && RetailAdventureRuntime.Rules(adventureId)?.Data.HasShrines == true
                    ? RetailKeys.PickShrine : null;
            Log("REWARD PICKED type=" + __0.optionType + " index=" + __0.index + " options=" + string.Join(",", (__0.options ?? new List<long>()).Select(v => v.ToString())));
            if (kind == null) { Abort("unexpected option type " + __0.optionType); return; }
            RetailAdventureRuntime.Pick(adventureId, modeId, kind, __0.index);
            // A run pick changes the run deck the client lists; the shrine pick's deck list is the client's own (TRL map §B.4).
            pickTaken = kind != RetailKeys.PickShrine;
            rewardTaken = kind == RetailKeys.PickReward;
        }
        catch (Exception error) { Abort("pick: " + error.GetType().Name + ": " + error.Message); }
    }

    // After the client ran its own pick: the deck list follows the run (the option keys and its PLAYER_CHOSEN_* write stay).
    private static void RewardPickedAfter()
    {
        if (!pickTaken) return;
        pickTaken = false;
        bool reward = rewardTaken;
        rewardTaken = false;
        if (!InAdventure || phase != Phase.InAdventure) return;
        try
        {
            if (!ChapterSession) { WriteKeys(new[] { RetailKeys.DeckCardList }); Log("after the pick: playmat " + MatState()); return; }
            // The Heist: the deck list and its mods follow the run (DAL map §F).
            WriteKeys(new[] { RetailKeys.DeckCardList, RetailKeys.DeckEnchantmentIndices, RetailKeys.DeckEnchantments });
            var run = Record()?.Run;
            if (reward)
            {
                // DAL map §H (provisional): after Bolan's reward the round's passive / treasure offer is the next treasure pick; the
                // client re-reads TREASURE_OPTION with its pick cleared.
                if (run?.PendingTreasure != null && run.PendingTreasure.Offered.Count > 0) WriteKeys(new[] { RetailKeys.TreasureOption });
                else WriteRaw(RetailKeys.TreasureOption);
                WriteRaw(RetailKeys.ChosenTreasure, 0);
            }
            Log("after the pick: playmat " + MatState() + (reward ? " (Bolan's reward taken)" : ""));
            // DAL map §G.1: the round's last pick drew a tavern visit; the playmat reads its next fight only when it is entered.
            if (run != null && run.Tavern != null && run.Phase == RetailPhase.PreMatch)
            {
                Log("a tavern visit is the next fight: re-entering the playmat");
                reopen = true; leaveRequested = true;
            }
        }
        catch (Exception error) { Abort("after pick: " + error.GetType().Name + ": " + error.Message); }
    }

    private static void StateBefore()
    {
        if (!InAdventure) return;
        Log("SetPlayMatStateFromGameSaveData begins: playmat " + MatState());
    }
    private static void StateAfter()
    {
        if (!InAdventure) return;
        Log("SetPlayMatStateFromGameSaveData done: playmat " + MatState());
    }
}
