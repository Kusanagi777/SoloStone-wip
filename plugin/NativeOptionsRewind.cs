using System;
using BepInEx.Logging;
using UnityEngine;

// Options > SoloStone Options > plank "Standard Rewind: <point>" (NativeOptionsPanels builds the row and hands it to Attach). A click
// moves to the next point (Off, 2016 Whispers of the Old Gods, ..., 2026 Reign of the Black Empire, Off); with Shift held, to the
// previous one. Saved at once (StandardRewindSettings). Shown with a save and outside a match, like Pace. Fails closed: nothing
// throws into Options.
internal static class NativeOptionsRewind
{
    internal const string Id = "options.standardRewind", ObjectName = "SoloStoneStandardRewindOption";
    private static ManualLogSource log;
    private static UIBButton button;

    internal static UIBButton OptionsButton => NativeOptionsPanels.OnScreen(button) ? button : null;
    internal static bool Available => log != null && StandardRewindSettings.Available;
    internal static void Initialize(ManualLogSource logger) { log = logger; }
    internal static bool Wanted() => NativeOptionsPace.Wanted();

    internal static void Attach(UIBButton plank)
    {
        NativeButtonKit.Fit(plank, 1f);
        plank.AddEventListener(UIEventType.RELEASE, _ => Cycle());
        button = plank;
        Sync();
    }

    internal static void Sync()
    {
        try
        {
            if (button != null && Wanted())
                button.SetText(LocalUiText.Format(Id, StandardRewind.LabelPrefix + "{0}", StandardRewind.CurrentLabel));
        }
        catch (Exception error) { log?.LogWarning("OPTIONS_REWIND sync: " + error.Message); }
    }

    private static void Cycle()
    {
        try
        {
            if (!Wanted()) return;
            bool back = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            StandardRewindSettings.Set(StandardRewind.Next(StandardRewindSettings.Value, back));
            log?.LogInfo("OPTIONS_REWIND point=" + (StandardRewind.CurrentId ?? "off"));
            Sync();
        }
        catch (Exception error) { log?.LogWarning("OPTIONS_REWIND cycle: " + error.Message); }
    }
}
