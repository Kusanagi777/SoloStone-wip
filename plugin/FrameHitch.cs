using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using BepInEx.Logging;
using UnityEngine;

// A light frame-cost probe (polish 2026-12-16, Fan-made screens feel laggy): Mark(stage) after each per-frame subsystem logs
// FRAME_STAGE when one took 15 ms or more, and Frame() logs FRAME_HITCH when a whole frame took 100 ms or more (the client's own
// work included), with the scene, so the log shows which step stalls. Off once 400 lines are written in a session.
internal static class FrameHitch
{
    private static readonly Stopwatch clock = Stopwatch.StartNew();
    private static double last;
    private static int lines, lastGc;
    private static double ours, oursPrev, began, lateEnd, renderMs;
    /// <summary>LateUpdate's end, from OfflineProbe.LateUpdate: the end-of-frame coroutine measures rendering from it.</summary>
    internal static void LateEnd() => lateEnd = clock.Elapsed.TotalMilliseconds;
    internal static void EndOfFrame() => renderMs = clock.Elapsed.TotalMilliseconds - lateEnd;
    internal static ManualLogSource Log;
    private const double StageMs = 15, FrameMs = 100;
    private const int MaxLines = 400;

    internal static void Start() { last = began = clock.Elapsed.TotalMilliseconds; }
    /// <summary>The end of a block of the plugin's own work (Update, OnGUI): its time counts toward the frame's "ours".</summary>
    internal static void End() => ours += clock.Elapsed.TotalMilliseconds - began;
    internal static void GuiStart() { began = last = clock.Elapsed.TotalMilliseconds; }

    internal static void Mark(string stage)
    {
        double now = clock.Elapsed.TotalMilliseconds;
        if (now - last >= StageMs && lines < MaxLines) { lines++; Log?.LogInfo("FRAME_STAGE " + stage + " " + (now - last).ToString("F1") + "ms frame=" + Time.frameCount); }
        last = clock.Elapsed.TotalMilliseconds;
    }

    internal static void Frame()
    {
        oursPrev = ours; ours = 0;
        float ms = Time.unscaledDeltaTime * 1000f;
        if (Time.frameCount == 400)
            Log?.LogInfo("FRAME_GFX vSync=" + QualitySettings.vSyncCount + " targetFps=" + Application.targetFrameRate + " mode=" + Screen.fullScreenMode
                + " res=" + Screen.width + "x" + Screen.height + " refresh=" + Screen.currentResolution.refreshRateRatio.value.ToString("F0")
                + " quality=" + QualitySettings.GetQualityLevel() + " device=" + SystemInfo.graphicsDeviceType + " threads=" + SystemInfo.renderingThreadingMode);
        // The experiment (polish 2026-12-16): half-way, turn vertical sync off and the frame cap to 60, to see whether the stalls
        // are the swap chain's wait rather than work.
        if (Time.frameCount == 1500)
        {
            Log?.LogInfo("FRAME_GFX experiment: vSync " + QualitySettings.vSyncCount + " -> 0, targetFps " + Application.targetFrameRate + " -> 60");
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60;
        }
        if (Time.frameCount == 500) { try { TimePatched(); } catch (Exception e) { Log?.LogInfo("FRAME_PATCH setup failed: " + e.Message); } }
        if (ms < FrameMs || lines >= MaxLines || Time.frameCount < 600) return;
        lines++;
        string mode = SceneMgr.IsInitialized() ? SceneMgr.Get().GetMode().ToString() : "?";
        int gc = System.GC.CollectionCount(0);
        Log?.LogInfo("FRAME_HITCH " + ms.ToString("F0") + "ms render=" + renderMs.ToString("F0") + " frame=" + Time.frameCount + " scene=" + mode + " gc=" + gc + (gc != lastGc ? "(+" + (gc - lastGc) + ")" : "")
            + " heapMB=" + (System.GC.GetTotalMemory(false) / 1048576) + " oursMs=" + oursPrev.ToString("F1"));
        lastGc = gc;
    }

    // Every method the plugin patched gets a timing prefix and postfix (once, a few seconds after the HUB): a call of 50 ms or
    // more logs FRAME_PATCH with the method, so a stall inside a patched client method shows whose it is.
    private static bool timed;
    internal static void TimePatched()
    {
        if (timed) return;
        timed = true;
        var harmony = new Harmony("solostone.diag.framehitch");
        var prefix = new HarmonyMethod(typeof(FrameHitch), nameof(Before)) { priority = Priority.First };
        var postfix = new HarmonyMethod(typeof(FrameHitch), nameof(After)) { priority = Priority.Last };
        int ok = 0, failed = 0;
        foreach (var method in Harmony.GetAllPatchedMethods().ToList())
        {
            try
            {
                if (method.IsGenericMethodDefinition || method.ContainsGenericParameters || method.DeclaringType?.ContainsGenericParameters == true) { failed++; continue; }
                harmony.Patch(method, prefix: prefix, postfix: postfix); ok++;
            }
            catch { failed++; }
        }
        Log?.LogInfo("FRAME_PATCH timing on " + ok + " patched methods (" + failed + " skipped)");
        // And the client's own per-frame entry points: every MonoBehaviour Update / LateUpdate / FixedUpdate / OnGUI in the game's
        // assembly, and the network and Battle.net pumps (Update / Process* on Network and BattleNet types).
        int client = 0;
        foreach (var asm in new[] { typeof(SceneMgr).Assembly, typeof(Blizzard.GameService.SDK.Client.Integration.BattleNet).Assembly }.Distinct())
        {
            Type[] types;
            try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
            foreach (var type in types)
            {
                if (type.ContainsGenericParameters) continue;
                bool behaviour = typeof(MonoBehaviour).IsAssignableFrom(type);
                bool pump = type.Name.Contains("Network") || type.Name.Contains("BattleNet") || type.Name.Contains("Bgs") || type.Name.Contains("BGS");
                if (!behaviour && !pump) continue;
                MethodInfo[] methods;
                try { methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly); } catch { continue; }
                foreach (var m in methods)
                {
                    bool frame = behaviour && (m.Name == "Update" || m.Name == "LateUpdate" || m.Name == "FixedUpdate" || m.Name == "OnGUI") && m.GetParameters().Length == 0;
                    bool net = pump && (m.Name == "Update" || m.Name.StartsWith("Process", StringComparison.Ordinal) || m.Name.StartsWith("Poll", StringComparison.Ordinal)) && m.GetParameters().Length == 0;
                    if (!(frame || net) || m.IsAbstract || m.ContainsGenericParameters || m.GetMethodBody() == null) continue;
                    try { harmony.Patch(m, prefix: prefix, postfix: postfix); client++; } catch { }
                }
            }
        }
        Log?.LogInfo("FRAME_PATCH timing on " + client + " client per-frame methods");
    }
    private static void Before(out long __state) => __state = Stopwatch.GetTimestamp();
    private static void After(long __state, MethodBase __originalMethod)
    {
        double ms = (Stopwatch.GetTimestamp() - __state) * 1000.0 / Stopwatch.Frequency;
        if (ms < 50 || lines >= MaxLines) return;
        lines++;
        Log?.LogInfo("FRAME_PATCH " + __originalMethod?.DeclaringType?.Name + "." + __originalMethod?.Name + " " + ms.ToString("F1") + "ms frame=" + Time.frameCount);
    }
}
