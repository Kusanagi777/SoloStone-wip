using System;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

// Frame rate persistence (owner 2026-10-28). Native GraphicsManager.UpdateFramerateSettings runs at every start: when
// ITouchScreenService.GetBatteryMode() is BatteryPower and the saved GFX_TARGET_FRAME_RATE is above 30 it clamps the rate
// to 30 AND writes the 30 back to the options file. UnityTouchScreenService derives that from SystemInfo.batteryStatus,
// which Proton reports as Discharging on a handheld running on battery. So the Steam Deck "forgot" High at every boot.
// A handheld has no business throttling itself on battery and overwriting the player's choice: report AC power (Deck host only).
// The first-run default (GFX_TARGET_FRAME_RATE absent -> 60) is untouched.
internal static class NativePowerSource
{
    private static ManualLogSource log;
    private static bool logged;

    // Deck host only: a Windows laptop keeps the native battery throttle (nobody asked to change it there).
    internal static void Initialize(Harmony harmony, ManualLogSource logger, bool deckHost)
    {
        log = logger;
        if (!deckHost) return;
        var method = AccessTools.Method(typeof(UnityTouchScreenService), "GetBatteryMode")
            ?? throw new MissingMethodException("UnityTouchScreenService", "GetBatteryMode");
        harmony.Patch(method, postfix: new HarmonyMethod(typeof(NativePowerSource), nameof(AlwaysMains)));
        // Belt and braces: whatever lowers the saved rate inside UpdateFramerateSettings, the player's higher choice is put back.
        harmony.Patch(AccessTools.Method(typeof(GraphicsManager), "UpdateFramerateSettings")
            ?? throw new MissingMethodException("GraphicsManager", "UpdateFramerateSettings"),
            prefix: new HarmonyMethod(typeof(NativePowerSource), nameof(RememberRate)),
            postfix: new HarmonyMethod(typeof(NativePowerSource), nameof(KeepRate)));
    }

    private static int savedRate;

    private static void RememberRate()
    {
        try { savedRate = Options.Get().HasOption(Option.GFX_TARGET_FRAME_RATE) ? Options.Get().GetInt(Option.GFX_TARGET_FRAME_RATE) : 0; }
        catch { savedRate = 0; }
    }

    private static void KeepRate()
    {
        try
        {
            int now = Options.Get().GetInt(Option.GFX_TARGET_FRAME_RATE), restore = HandheldPolicy.RateToRestore(savedRate, now);
            if (restore == 0) return;
            log?.LogWarning("FRAME_RATE native start-up lowered the saved " + restore + " to " + now + "; restoring it");
            Options.Get().SetInt(Option.GFX_TARGET_FRAME_RATE, restore);
            Application.targetFrameRate = restore;
        }
        catch (Exception error) { log?.LogWarning("FRAME_RATE restore: " + error.Message); }
    }

    // Live 2026-12-17 (Windows laptop): the client keeps lowering Application.targetFrameRate at run time (start-up battery
    // clamp, its idle/background throttle), and every screen then runs at ~2-3 fps: steady 400 ms frames with no script
    // time behind them. Forcing 60 made them stop. Keep a floor of 60 (or the player's higher saved rate) on every host.
    private static int guardFrame;
    private static bool guardLogged;

    internal static void GuardRate()
    {
        if (++guardFrame % 30 != 0) return;
        try
        {
            int saved = Options.Get().HasOption(Option.GFX_TARGET_FRAME_RATE) ? Options.Get().GetInt(Option.GFX_TARGET_FRAME_RATE) : 0;
            int floor = Math.Max(60, saved), now = Application.targetFrameRate;
            if (now <= 0 || now >= floor) return;
            Application.targetFrameRate = floor;
            if (guardLogged) return;
            guardLogged = true;
            log?.LogWarning("FRAME_RATE target lowered to " + now + " (focused=" + Application.isFocused + "); kept at " + floor);
        }
        catch (Exception error) { if (!guardLogged) { guardLogged = true; log?.LogWarning("FRAME_RATE guard: " + error.Message); } }
    }

    private static void AlwaysMains(ref PowerSource __result)
    {
        if (__result != PowerSource.BatteryPower) return;
        __result = PowerSource.ACPower;
        if (logged) return;
        logged = true;
        log?.LogInfo("FRAME_RATE battery power reported as AC: the saved frame rate is no longer clamped to 30");
    }
}
