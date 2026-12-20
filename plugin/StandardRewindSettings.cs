using System;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Logging;

// The "Standard rewind" setting (config [Formats] StandardRewind; Options > SoloStone Options plank, NativeOptionsRewind). Off is
// today's Standard; a point id (its date, yyyy-MM-dd) plays Standard as it was then (StandardRewind, docs/design/standard-rewind.md).
// A bad value reads as Off. A failed load of the rewind data leaves the setting Off and logs why; startup never fails on it.
internal static class StandardRewindSettings
{
    private static ConfigFile file;
    private static ConfigEntry<string> entry;
    private static ManualLogSource log;
    internal static bool Available => entry != null;
    internal static string Value => entry == null ? StandardRewind.Off : StandardRewind.Normalize(entry.Value) ?? StandardRewind.Off;

    internal const string Description = "Standard rewind: play Standard as it was at a past moment. Off (default) is today's Standard. "
        + "Otherwise the date of a Standard change (yyyy-MM-dd, e.g. 2019-04-09 for Rise of Shadows; the list is in data/formats/rewind-v1.json). "
        + "At a point, Standard decks may hold only the cards legal then, Standard matches vs the AI generate random cards only from them, "
        + "and the AI's deck is cut down to them. Cards use their cost, attack, health and durability of that date where the balance "
        + "history is known (mostly 2020 onward; earlier years have few entries); card text and effects are always today's, never rewound. "
        + "Packs, the shop, progression and your collection do not change. Also in Options > SoloStone Options (Standard Rewind).";

    internal static void Initialize(ManualLogSource logger, ConfigFile config)
    {
        log = logger; file = config;
        try
        {
            var values = new[] { StandardRewind.Off }.Concat(StandardRewind.PointIds).ToArray();
            entry = config.Bind("Formats", "StandardRewind", StandardRewind.Off,
                new ConfigDescription(Description, new AcceptableValueList<string>(values)));
            StandardRewind.Apply(entry.Value);
            entry.SettingChanged += (_, __) => StandardRewind.Apply(entry.Value);
            log?.LogInfo("STANDARD_REWIND point=" + (StandardRewind.CurrentId ?? "off") + " points=" + (values.Length - 1));
        }
        catch (Exception error)
        {
            entry = null;
            log?.LogWarning("STANDARD_REWIND unavailable, Standard stays today's: " + error.Message);
        }
    }

    // Saves at once; a failed save restores the previous value (MatchTrackerSettings.Save's pattern).
    internal static void Set(string value)
    {
        if (entry == null) return;
        string next = StandardRewind.Normalize(value) ?? StandardRewind.Off, previous = entry.Value;
        bool automatic = file.SaveOnConfigSet;
        try
        {
            file.SaveOnConfigSet = false;
            entry.Value = next;
            try { file.Save(); }
            catch { entry.Value = previous; throw; }
        }
        finally { file.SaveOnConfigSet = automatic; }
        StandardRewind.Apply(entry.Value);
    }
}
