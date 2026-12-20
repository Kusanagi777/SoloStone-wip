using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Subscene = Assets.AdventureData.Adventuresubscene;

// Solo Adventures from the HUB (plan Task 12; client map §A): the Modes face opens the client's own Solo Adventures chooser
// (AdventureChooserTray, subscene CHOOSER of the ADVENTURE scene; retail reaches it through the GAME_MODE scene, which SoloStone
// does not serve, so the chooser is entered directly as the driver enters its playmat: ResetSubScene(CHOOSER), navigate to
// ADVENTURE). While a chooser session is open:
//   - ShouldDisplayAdventure lists exactly the adventures RetailAdventureRuntime makes available (the retail Dungeon Run,
//     Monster Hunt, The Witchwood, with its Final Challenge as a second mode: GIL client map §A, and Rastakhan's Rumble with its
//     one mode, Rumble Run: TRL client map §A; The Dalaran Heist with its Normal and Heroic modes: DAL client map §A; Tombs of
//     Terror with its Normal and Heroic modes: ULD client map §A; an adventure whose data fails validation is not listed);
//   - their event check reads active (offline event timings), and their lock is the client's own (CanPlayMode: "Requires
//     unlocking every class.") unless [Adventures] UnlockEverything is on (RetailProgressRules.EntryOpen);
//   - Choose (AdventureConfig.ChangeSubSceneToSelectedAdventure) hands the adventure to NativeAdventureDriver in the same scene;
//   - Back (AdventureChooserTray.BackToGameModes) returns to the HUB.
// Every hook acts only inside the session; any fault on the path falls back to the HUB. Log lines: RETAIL_ADVENTURE chooser.
internal static class NativeAdventureChooser
{
    private const float SceneWindow = 90;
    private enum Phase { Idle, Entering, InChooser, Leaving }

    private static ManualLogSource log;
    private static bool patched, left, leaveRequested, handedOff, sawChooser;
    private static Phase phase;
    private static float phaseSince, lastNavigate;
    private static int recoveries;
    private static HashSet<Navigation.NavigateBackHandler> navAtEntry;
    private static FieldInfo historyField;

    internal static void Initialize(Harmony harmony, ManualLogSource logger)
    {
        log = logger;
        try
        {
            historyField = AccessTools.Field(typeof(Navigation), "m_history") ?? throw new MissingFieldException("Navigation", "m_history");
            Pre(harmony, typeof(AdventureConfig), "ShouldDisplayAdventure", new[] { typeof(AdventureDbId) }, nameof(DisplayRetail));
            Pre(harmony, typeof(AdventureConfig), "IsAdventureEventActive", new[] { typeof(AdventureDbId) }, nameof(EventActive));
            harmony.Patch(Req(typeof(AdventureConfig), "CanPlayMode", new[] { typeof(AdventureDbId), typeof(AdventureModeDbId), typeof(bool) }),
                postfix: new HarmonyMethod(typeof(NativeAdventureChooser), nameof(EntryGate)));
            // Choose and Back are hooked where Mono cannot inline them (the tray's Choose handler; the back handler the tray pushes
            // as a delegate); ChangeSubSceneToSelectedAdventure and BackToGameModes are small enough to be inlined into a caller
            // compiled after patching, so they are backstops only.
            Pre(harmony, typeof(AdventureChooserTray), "ChangeSubScene", Type.EmptyTypes, nameof(TrayChosen));
            Pre(harmony, typeof(AdventureConfig), "ChangeSubSceneToSelectedAdventure", Type.EmptyTypes, nameof(Chosen));
            Pre(harmony, typeof(AdventureChooserTray), "OnNavigateBack", Type.EmptyTypes, nameof(NavigateBack));
            Pre(harmony, typeof(AdventureChooserTray), "BackToGameModes", Type.EmptyTypes, nameof(Back));
            patched = true;
        }
        catch (Exception error) { patched = false; log?.LogError("RETAIL_ADVENTURE chooser hooks not installed, Solo Adventures disabled: " + error); }
    }

    private static MethodInfo Req(Type type, string name, Type[] args) => AccessTools.Method(type, name, args) ?? throw new MissingMethodException(type.FullName, name);
    private static void Pre(Harmony harmony, Type type, string name, Type[] args, string prefix) =>
        harmony.Patch(Req(type, name, args), prefix: new HarmonyMethod(typeof(NativeAdventureChooser), prefix));
    private static void Log(string message) => log?.LogWarning("RETAIL_ADVENTURE chooser " + message);
    private static void Set(Phase next) { if (phase != next) Log("phase " + phase + " -> " + next); phase = next; phaseSince = Time.realtimeSinceStartup; }
    private static float Elapsed => Time.realtimeSinceStartup - phaseSince;

    /// <summary>The HUB's Modes face opens Solo Adventures: the hooks are in and at least one retail adventure is available.</summary>
    internal static bool HomeReady
    {
        get
        {
            try { return LocalDecks.ForkModes && patched && NativeAdventureDriver.Available && ClientBridge.Ready && RetailAdventureRuntime.AnyAvailable; }
            catch (Exception) { return false; }
        }
    }

    internal static bool Active => phase != Phase.Idle;
    internal static bool Entering => phase == Phase.Entering;
    private static bool AtStableHub => SceneMgr.IsInitialized() && SceneMgr.Get().GetMode() == SceneMgr.Mode.HUB && !SceneMgr.Get().IsTransitioning();
    internal static bool OnPath => phase == Phase.Entering || phase == Phase.InChooser || phase == Phase.Leaving && left && !AtStableHub;

    // An adventure this build plays retail (its AdventureDbId member name is a RetailAdventureRuntime id with rules).
    private static bool Retail(AdventureDbId id) => RetailAdventureRuntime.Rules(id.ToString()) != null;

    // ------------------------------------------------------------------ entry

    /// <summary>The HUB's Modes face: the client's Solo Adventures chooser.</summary>
    internal static void Open()
    {
        if (!patched) return;
        if (Active || NativeAdventureDriver.Active) { Log("open ignored: a session is already open"); return; }
        try
        {
            string refusal = !HomeReady ? "Solo Adventures are unavailable: " + string.Join("; ", RetailAdventureRuntime.Adventures
                    .SelectMany(a => RetailAdventureRuntime.DisabledReasons(a).Take(2).Select(r => a + ": " + r)))
                : NativeDungeonRunPicker.Active ? "Fan-made modes is open."
                : LocalLadder.Screen != "Menu" || LocalLadder.Profile?.HasPendingMatch != false ? "Finish the current match first."
                : AdventureConfig.Get() == null ? "The adventure screens are not loaded." : null;
            if (refusal != null)
            {
                Log("open refused: " + refusal);
                DialogManager.Get()?.ShowPopup(new AlertPopup.PopupInfo { m_headerText = "Solo Adventures", m_text = refusal, m_responseDisplay = AlertPopup.ResponseDisplay.OK });
                return;
            }
            left = leaveRequested = handedOff = sawChooser = false; recoveries = 0;
            AdventureConfig.Get().ResetSubScene(Subscene.CHOOSER);
            navAtEntry = new HashSet<Navigation.NavigateBackHandler>(NavigationStack()?.ToArray() ?? new Navigation.NavigateBackHandler[0]);
            Set(Phase.Entering);
            Log("opening Solo Adventures (UnlockEverything " + (RetailAdventureRuntime.UnlockEverythingOn ? "on" : "off") + ")");
            NativeUIProbe.Navigate(SceneMgr.Mode.ADVENTURE);
            if (!NativeUIProbe.IsLoading(SceneMgr.Mode.ADVENTURE)) { Abort("navigation to ADVENTURE did not start"); return; }
            left = true;
        }
        catch (Exception error) { log?.LogError("RETAIL_ADVENTURE chooser open failed: " + error); End("open failed"); }
    }

    internal static void Update()
    {
        if (!patched || phase == Phase.Idle) return;
        try
        {
            if (!SceneMgr.IsInitialized()) return;
            var scene = SceneMgr.Get();
            var now = scene.GetMode();
            bool busy = scene.IsTransitioning() || NativeUIProbe.SceneWaiting;
            switch (phase)
            {
                case Phase.Entering:
                    if (now == SceneMgr.Mode.ADVENTURE && !busy) { Set(Phase.InChooser); Log("in ADVENTURE subscene=" + AdventureConfig.Get()?.CurrentSubScene); }
                    else if (Elapsed > SceneWindow) Abort("ADVENTURE did not load in " + SceneWindow + "s");
                    break;
                case Phase.InChooser:
                    // The driver took the chosen adventure: its session owns the scene (and the navigation cleanup) from here.
                    if (handedOff) { if (!NativeAdventureDriver.Active || AdventureConfig.Get()?.CurrentSubScene != Subscene.CHOOSER) End("handed to the adventure driver", clean: false); break; }
                    if (busy) break;
                    if (now != SceneMgr.Mode.ADVENTURE) { End("left ADVENTURE for " + now); break; }
                    // The client left the chooser without the hand-off (a Choose hook bypassed): no driver session owns the screen.
                    var sub = AdventureConfig.Get()?.CurrentSubScene;
                    if (sub == Subscene.CHOOSER) sawChooser = true;
                    else if (sawChooser && !leaveRequested && sub != null) { Abort("the client left the chooser for " + sub + " without the driver"); break; }
                    if (leaveRequested) { leaveRequested = false; Set(Phase.Leaving); GoHub(); }
                    break;
                case Phase.Leaving:
                    if (busy) break;
                    if (now == SceneMgr.Mode.HUB || !left) End("back at HUB");
                    else if (Elapsed <= SceneWindow) GoHub();
                    else if (now == SceneMgr.Mode.ADVENTURE) { scene.SetNextMode(SceneMgr.Mode.HUB); phaseSince = Time.realtimeSinceStartup; }
                    else End("gave up outside ADVENTURE in " + now);
                    break;
            }
        }
        catch (Exception error) { Abort("update: " + error.GetType().Name + ": " + error.Message); }
    }

    private static void GoHub()
    {
        if (Time.realtimeSinceStartup - lastNavigate < 2) return;
        lastNavigate = Time.realtimeSinceStartup;
        Log("navigating to HUB from " + SceneMgr.Get().GetMode());
        NativeUIProbe.Navigate(SceneMgr.Mode.HUB);
    }

    private static void End(string why, bool clean = true)
    {
        if (phase != Phase.Idle) Log("session ended: " + why);
        phase = Phase.Idle; leaveRequested = false; handedOff = false;
        if (clean) try { CleanNavigation(); } catch (Exception error) { Log("navigation cleanup failed: " + error.Message); }
        if (clean) try { ClearAdventureKeys(); } catch (Exception error) { Log("save cleanup failed: " + error.Message); }
        navAtEntry = null;
    }

    // The listed adventures' keys the chooser answered (empty) leave the client's memory cache with the session, as the
    // driver's do; after a hand-off they are the driver's.
    private static void ClearAdventureKeys()
    {
        var manager = GameSaveDataManager.Get();
        if (manager == null || NativeAdventureDriver.Active) return;
        foreach (string a in RetailAdventureRuntime.Adventures)
            foreach (string name in RetailAdventureRuntime.KeyNames(a))
                if (Enum.IsDefined(typeof(GameSaveKeyId), name)) manager.ClearLocalData((GameSaveKeyId)Enum.Parse(typeof(GameSaveKeyId), name));
    }

    internal static void Abort(string why)
    {
        try
        {
            log?.LogError("RETAIL_ADVENTURE chooser fallback to HUB: " + why);
            if (phase == Phase.Idle || phase == Phase.Leaving) return;
            if (!left) { End("aborted before leaving the HUB"); return; }
            Set(Phase.Leaving);
        }
        catch (Exception) { }
    }

    internal static bool Recover(Exception error)
    {
        if (!OnPath || handedOff) return false;
        if (++recoveries <= 3) log?.LogError("RETAIL_ADVENTURE chooser NATIVE_UI_BLOCKED on its path, recovered (" + recoveries + "): " + error);
        Abort("native UI block: " + error.GetType().Name + ": " + error.Message);
        return true;
    }

    internal static void Blocked()
    {
        if (!Active) return;
        try { End("native UI blocked in " + phase); } catch (Exception) { }
    }

    internal static bool RefuseCache(Type type)
    {
        if (!OnPath || handedOff) return false;
        Abort("unknown/missing NetCache " + type.FullName);
        return true;
    }

    // The chooser may ask for a listed adventure's save keys (answered empty; the driver writes them when it is chosen).
    internal static bool AllowsKey(GameSaveKeyId key) => OnPath && !handedOff && RetailAdventureRuntime.Adventures.Any(a =>
        RetailAdventureRuntime.KeyNames(a).Contains(key.ToString()));

    internal static bool ClaimRequest(ICollection<GameSaveKeyId> keys, bool valid)
    {
        if (!OnPath || handedOff || keys == null) return false;
        Log("save-data request " + string.Join(",", keys.Select(k => k + "(" + (int)k + ")")) + (valid ? " answered" : " REFUSED"));
        if (!valid) Abort("unknown save-data key requested");
        return true;
    }

    private static Stack<Navigation.NavigateBackHandler> NavigationStack() => historyField?.GetValue(null) as Stack<Navigation.NavigateBackHandler>;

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
                || type != null && (type.Name.StartsWith("Adventure", StringComparison.Ordinal) || type.Name.StartsWith("DungeonCrawl", StringComparison.Ordinal)));
            if (!before && stale) removed++; else keep.Add(handler);
        }
        if (removed == 0) return;
        keep.Reverse();
        historyField.SetValue(null, new Stack<Navigation.NavigateBackHandler>(keep));
        Log("navigation cleanup removed " + removed + " handler(s)");
    }

    // ------------------------------------------------------------------ hooks

    private static bool InChooser => phase == Phase.InChooser && !handedOff && SceneMgr.IsInitialized() && SceneMgr.Get().GetMode() == SceneMgr.Mode.ADVENTURE;

    // AdventureConfig.ShouldDisplayAdventure: the chooser lists the retail adventures this build plays, and only those.
    private static bool DisplayRetail(AdventureDbId __0, ref bool __result)
    {
        if (!Active || handedOff) return true;
        try { __result = Retail(__0); }
        catch (Exception error) { __result = false; Abort("display check: " + error.Message); }
        return false;
    }

    // AdventureConfig.IsAdventureEventActive: a listed retail adventure is always on (map §H.3: offline event timings).
    private static bool EventActive(AdventureDbId __0, ref bool __result)
    {
        if (!Active && !NativeAdventureDriver.Active) return true;
        try { if (!Retail(__0)) return true; }
        catch (Exception) { return true; }
        __result = true; return false;
    }

    // AdventureConfig.CanPlayMode: the run mode keeps the client's own gate (owner Q5a; Rumble Run owner Q7), opened by UnlockEverything
    // (RetailProgressRules.EntryOpen). The Final Challenge mode (GIL map §A.2: the client reads wing 1650 progress, which offline
    // never exists) opens on its own gate, a won run with every hunter (owner Q7), or UnlockEverything.
    private static void EntryGate(AdventureDbId adventureId, AdventureModeDbId modeId, ref bool __result)
    {
        if (!Active && !NativeAdventureDriver.Active) return;
        try
        {
            string id = adventureId.ToString();
            var rules = RetailAdventureRuntime.Rules(id);
            if (rules == null) return;
            if (rules.Data.ModeId == (int)modeId) __result = RetailProgressRules.EntryOpen(__result, RetailAdventureRuntime.UnlockEverythingOn);
            // The Heist's and the Tombs' Heroic mode (DAL map §A.2, ULD map §A.2: the client walks its chapters' CanPlayScenario, which offline never holds): open
            // once a chapter was won in Normal, or UnlockEverything; the locked text stays the client's own.
            else if (rules.Data.IsHeroicMode((int)modeId)) __result = RetailAdventureRuntime.HeroicOpen(id);
            else if (rules.Data.FinalChallenge != null && rules.Data.FinalChallenge.ModeId == (int)modeId) __result = RetailAdventureRuntime.FinalChallengeOpen(id);
        }
        catch (Exception) { }
    }

    // AdventureConfig.ChangeSubSceneToSelectedAdventure (the chooser's Choose): the driver takes the adventure in this scene.
    private static bool Chosen(AdventureConfig __instance)
    {
        if (!InChooser) return true;
        try
        {
            var chosen = __instance.GetSelectedAdventure();
            int chosenMode = (int)__instance.GetSelectedMode();
            Log("CHOOSE " + chosen + "/" + chosenMode);
            if (!Retail(chosen)) { Abort("chosen adventure " + chosen + " is not a retail adventure of this build"); return false; }
            if (!AdventureConfig.CanPlayMode(chosen, (AdventureModeDbId)chosenMode)) { Log("choose refused: the adventure is locked"); return false; }
            handedOff = true;
            if (!NativeAdventureDriver.OpenInScene(chosen.ToString(), chosenMode, navAtEntry))
            {
                handedOff = false;
                Abort("the adventure driver refused " + chosen);
            }
        }
        catch (Exception error) { handedOff = false; Abort("choose: " + error.GetType().Name + ": " + error.Message); }
        return false;
    }

    // AdventureChooserTray.ChangeSubScene (its Choose button): the same hand-off, before the tray's own coroutine.
    private static bool TrayChosen() => !InChooser || Chosen(AdventureConfig.Get());

    // AdventureChooserTray.OnNavigateBack (its Back and Escape): the HUB, not the GAME_MODE scene; the handler is consumed.
    private static bool NavigateBack(ref bool __result)
    {
        if (!InChooser) return true;
        Back();
        __result = true;
        return false;
    }

    // AdventureChooserTray.BackToGameModes (backstop): the HUB, not the GAME_MODE scene.
    private static bool Back()
    {
        if (!InChooser) return true;
        Log("back: returning to HUB");
        leaveRequested = true;
        return false;
    }
}
