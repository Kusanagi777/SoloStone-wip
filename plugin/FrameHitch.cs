using System.Diagnostics;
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
    internal static ManualLogSource Log;
    private const double StageMs = 15, FrameMs = 100;
    private const int MaxLines = 400;

    internal static void Start() => last = clock.Elapsed.TotalMilliseconds;

    internal static void Mark(string stage)
    {
        double now = clock.Elapsed.TotalMilliseconds;
        if (now - last >= StageMs && lines < MaxLines) { lines++; Log?.LogInfo("FRAME_STAGE " + stage + " " + (now - last).ToString("F1") + "ms frame=" + Time.frameCount); }
        last = clock.Elapsed.TotalMilliseconds;
    }

    internal static void Frame()
    {
        float ms = Time.unscaledDeltaTime * 1000f;
        if (ms < FrameMs || lines >= MaxLines || Time.frameCount < 600) return;
        lines++;
        string mode = SceneMgr.IsInitialized() ? SceneMgr.Get().GetMode().ToString() : "?";
        int gc = System.GC.CollectionCount(0);
        Log?.LogInfo("FRAME_HITCH " + ms.ToString("F0") + "ms frame=" + Time.frameCount + " scene=" + mode + " gc=" + gc + (gc != lastGc ? "(+" + (gc - lastGc) + ")" : "")
            + " heapMB=" + (System.GC.GetTotalMemory(false) / 1048576));
        lastGc = gc;
    }
}
