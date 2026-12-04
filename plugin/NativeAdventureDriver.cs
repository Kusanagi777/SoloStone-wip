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
//   - Entry: from the HUB (Open: keys, ResetSubScene(DUNGEON_CRAWL), navigate to ADVENTURE) or from the Solo Adventures chooser
//     already in ADVENTURE (OpenInScene: keys, ChangeSubScene(DUNGEON_CRAWL), as retail's ChangeSubSceneToSelectedAdventure).
//   - The playmat's Play (OnPlayButtonPress) with a run: the round's match starts directly from the playmat (LocalLadder
//     .StartRetailRun), as retail queues its game there; with no run the client opens its class tray (map §B.3), whose Choose
//     (DeckPickerTrayDisplay.PlayGame, map §B.5) starts the run and its first match the same way. No server game is queued.
//   - Picks: OnRewardOptionSelected takes the pick (RetailAdventureRuntime.Pick) and the client runs on by itself (map §E).
//   - After a fight: the result routes to the HUB, and there the playmat is entered again on the next state (a run end: the
//     client's own graveyard; its dismissal clears the run, then the reward card back is shown).
//   - Back on the playmat, a refused request, a failed load or any fault on the path: to the HUB, the run kept (RetailDriverRules).
// Every hook acts only inside its own session and never throws into Harmony. Log lines: LogWarning, prefix RETAIL_ADVENTURE.
internal static class NativeAdventureDriver
{
    private const float RequestWindow = 15, SceneWindow = 90, ReopenDelay = 1;
    private enum Phase { Idle, Requesting, Entering, InAdventure, Leaving }

    private static ManualLogSource log;
    private static bool patched;
    private static Phase phase;
    private static float phaseSince, lastNavigate, reopenAt = -1;
    private static bool left, leaveRequested, reopen, inScene, fightStarted;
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
    private static FieldInfo instanceField, playMatField, historyField, selectedHeroField;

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

            Pre(harmony, typeof(AdventureConfig), "ShouldDisplayAdventure", new[] { typeof(AdventureDbId) }, nameof(DisplayOurs));
            Pre(harmony, typeof(AdventureConfig), "IsChapterSelectedBeforeDungeonCrawlScreenForSelectedAdventure", Type.EmptyTypes, nameof(NoChapter));
            Pre(harmony, typeof(AdventureConfig), "SubSceneGoBack", new[] { typeof(bool) }, nameof(GoBack));
            harmony.Patch(Req(typeof(AdventureConfig), "OnAdventureSceneAwake", Type.EmptyTypes), postfix: new HarmonyMethod(typeof(NativeAdventureDriver), nameof(KeepSelection)));
            Pre(harmony, typeof(AdventureDungeonCrawlDisplay), "OnPlayButtonPress", new[] { typeof(UIEvent) }, nameof(PlayPressed));
            Pre(harmony, typeof(DeckPickerTrayDisplay), "PlayGame", Type.EmptyTypes, nameof(ClassChosen));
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
            left = fromChooser; // from the chooser the session is already in ADVENTURE: a fallback goes to the HUB
            Log("open " + adventureName + "/" + modeValue + (fromChooser ? " from the chooser" : " from the HUB") + ": adventure-data id=" + record.ID
                + " serverKey=" + serverKey + "(" + (int)serverKey + ") clientKey=" + clientKey + "(" + (int)clientKey + ")");
            RetailAdventureRuntime.RestageStale(adventureId, modeId);
            RetailAdventureRuntime.EnsureGranted(adventureId, modeId);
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
        if (rules.Data.ModeId != modeValue) return "This adventure has no mode " + modeValue + ".";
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
        if (record.ID != rules.Data.AdventureDataId) return "The client's AdventureData row is " + record.ID + ", not " + rules.Data.AdventureDataId + ".";
        string server = ((GameSaveKeyId)record.GameSaveDataServerKey).ToString(), client = ((GameSaveKeyId)record.GameSaveDataClientKey).ToString();
        if (server != "ADVENTURE_DATA_SERVER_" + adventureName || client != "ADVENTURE_DATA_CLIENT_" + adventureName)
            return "The client's save keys for " + adventureName + " are " + server + "/" + client + ".";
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
            var entry = (Subscene)Enum.Parse(typeof(Subscene), RetailDriverRules.EntrySubscene(Record()?.Run));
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
        foreach (var value in RetailKeys.Server(rules, record.Run, record.Progress, Db))
            if (only == null || only.Contains(value.Subkey)) written.Add(Write(serverKey, value));
        if (only == null)
            foreach (var value in RetailKeys.Client(record.Progress)) written.Add(Write(clientKey, value));
        var run = record.Run;
        Log("keys written " + serverKey + (only == null ? "" : " (" + string.Join(",", only) + ")") + ": run="
            + (run == null ? "none" : run.Class + " " + run.Phase + " wins=" + run.Wins + " next=" + (run.Wins < run.Bosses.Count ? run.Bosses[run.Wins] : "-")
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
        phase = Phase.Idle; leaveRequested = false; fightStarted = false;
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
        && (key == serverKey ? RetailDriverRules.KeepServerWrite(subkey.ToString()) : RetailDriverRules.KeepClientWrite(subkey.ToString()));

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
        if (!Active || !Ours(__instance)) return true;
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
            if (__instance.CurrentSubScene == Subscene.MISSION_DECK_PICKER && phase == Phase.InAdventure && !fightStarted)
            {
                Log("back from the class tray: to the playmat");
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
        Abort("the client tried to queue a server game");
        return false;
    }

    // AdventureDungeonCrawlDisplay.OnPlayButtonPress (map §B.3, §B.6): with an active run the round's match starts here (whatever
    // the bosses beaten, so the client's own first branch never sends a run to the class tray); with no run the client opens its
    // class tray; an ended run (its graveyard showing) or an unpicked offer ignores the press.
    private static bool PlayPressed()
    {
        if (!InAdventure || !Ours(AdventureConfig.Get())) return true;
        try
        {
            if (phase != Phase.InAdventure || leaveRequested || fightStarted) { Log("Play while " + phase + (fightStarted ? " (fight staged)" : "") + ": ignored"); return false; }
            var run = Record()?.Run;
            Log("PLAY pressed: playmat " + MatState() + " run=" + (run == null ? "none" : run.Phase + " wins=" + run.Wins));
            if (run == null) return true; // no run: the client's class tray (map §B.3)
            if (!run.Active) { Log("Play on an ended run: ignored"); return false; }
            if (run.Phase == RetailPhase.Picks) { Log("Play with an unpicked offer: ignored (pick first)"); return false; }
            Fight();
        }
        catch (Exception error) { Abort("Play: " + error.GetType().Name + ": " + error.Message); }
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

    // The round's match, started directly from the adventure's screen (as retail queues its game there). A refusal is shown;
    // from the class tray the playmat is entered again on the new run.
    private static void Fight(bool reenterOnRefusal = false)
    {
        string refusal = RetailAdventureRuntime.StartFight(adventureId, modeId);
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
    private static bool pickTaken;
    private static void RewardPicked(AdventureDungeonCrawlRewardOption.OptionData __0)
    {
        pickTaken = false;
        if (!InAdventure || phase != Phase.InAdventure || !Ours(AdventureConfig.Get())) return;
        try
        {
            var mat = PlayMat;
            // As the original: no pick unless the playmat shows its options (its own checks then return before saving).
            if (mat == null || mat.GetPlayMatState() != AdventureDungeonCrawlPlayMat.PlayMatState.SHOWING_OPTIONS) { Log("pick outside SHOWING_OPTIONS: left to the client"); return; }
            string kind = __0.optionType == AdventureDungeonCrawlPlayMat.OptionType.TREASURE ? RetailKeys.PickTreasure
                : __0.optionType == AdventureDungeonCrawlPlayMat.OptionType.LOOT ? RetailKeys.PickLoot : null;
            Log("REWARD PICKED type=" + __0.optionType + " index=" + __0.index + " options=" + string.Join(",", (__0.options ?? new List<long>()).Select(v => v.ToString())));
            if (kind == null) { Abort("unexpected option type " + __0.optionType); return; }
            RetailAdventureRuntime.Pick(adventureId, modeId, kind, __0.index);
            pickTaken = true;
        }
        catch (Exception error) { Abort("pick: " + error.GetType().Name + ": " + error.Message); }
    }

    // After the client ran its own pick: the deck list follows the run (the option keys and its PLAYER_CHOSEN_* write stay).
    private static void RewardPickedAfter()
    {
        if (!pickTaken) return;
        pickTaken = false;
        if (!InAdventure || phase != Phase.InAdventure) return;
        try { WriteKeys(new[] { RetailKeys.DeckCardList }); Log("after the pick: playmat " + MatState()); }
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
