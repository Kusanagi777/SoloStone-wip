using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using UnityEngine;

// Duels' screens over the HUB (HANDOFF 3.18): an entry of the Modes screen (NativeModesMenu) that opens the Dungeon Run menu board
// (NativeDungeonRunMenu, as NativeDungeonRunUI draws it) with the pages of DuelsScreens; the deck step opens the Build Deck editor
// (NativeDungeonRunEditor.BeginDuels); a game starts on the retail fight's path (DuelsRuntime.StartFight) and the menu opens again
// at the HUB after it. Every row is guarded: a refusal or failure shows as the caption, never in the client.
internal static class NativeDuelsUI
{
    private static ManualLogSource log;
    private static NativeDungeonRunMenu popup;
    private static readonly DuelsView view = new DuelsView();
    // A pending open once the HUB is idle: its mode (0: the mode choice), its caption, the editor's Done list, and whether it may
    // lapse (only the Modes screen's open lapses; the editor's and a game's hand-offs wait however long it takes, as the run menu's).
    private static bool reopenPending, reopenLapses;
    private static float reopenSince;
    private const float ReopenWindow = 180;
    private static int pendingMode;
    private static string pendingNotice;
    private static List<string> pendingBuilt;

    internal const string EditorFailedText = "The deck editor could not open. Use a suggested deck instead.";
    internal const string EditorUnavailableText = "The deck editor cannot open now. Use a suggested deck instead.";

    internal static bool IsOpen => popup != null && popup.IsShown();

    internal static void Install(ManualLogSource logger)
    {
        log = logger;
        // The client keeps the retail Duels row's art under its own button state; where 37.0 has none, the entry borrows another.
        NativeModesMenu.Add(new NativeModesMenu.Entry("DUELS", "Duels",
            "Pick a hero, build a 15-card deck from your collection, and win 12 games before you lose 3, against AI opponents.",
            () => DuelsRuntime.Available, OpenFromModes, "PVPDR", "TAVERN_BRAWL", "ARENA"));
    }

    private static void Guard(Action action)
    {
        try { action(); } catch (Exception failure) { log?.LogWarning("DUELS_UI " + failure.GetType().Name + ": " + failure.Message); }
    }

    private static void OpenFromModes()
    {
        log?.LogInfo("DUELS_UI open from the Modes screen");
        NativeUIProbe.Navigate(SceneMgr.Mode.HUB);
        Pend(0, null, null, true);
    }

    /// <summary>Opens the menu on <paramref name="mode"/> once the HUB is idle (after a game, the editor's Back, or a failure).</summary>
    internal static void OpenWhenHome(int mode, string notice = null) => Pend(mode, notice, null, false);

    // The editor's Done: the list is checked and kept once the HUB is idle, then the menu opens on the next game.
    private static void BuiltWhenHome(int mode, IReadOnlyList<string> list) => Pend(mode, null, list.ToList(), false);

    private static void Pend(int mode, string notice, List<string> built, bool lapses)
    {
        pendingMode = mode; pendingNotice = notice; pendingBuilt = built;
        reopenPending = true; reopenLapses = lapses; reopenSince = Time.realtimeSinceStartup;
    }

    // Ticked by NativeUIProbe.Update after NativeDungeonRunUI.Update.
    internal static void Update() => Guard(() =>
    {
        popup?.ApplyRefresh();
        if (!reopenPending) return;
        if (reopenLapses && Time.realtimeSinceStartup - reopenSince > ReopenWindow) { reopenPending = false; return; }
        if (IsOpen || NativeDungeonRunUI.IsOpen || NativeDungeonRunEditor.Active || !NativeDungeonRunUI.ReopenReady()) return;
        reopenPending = false;
        string notice = pendingNotice;
        if (pendingBuilt != null)
        {
            var list = pendingBuilt; pendingBuilt = null;
            notice = KeepDeck(pendingMode, list);
        }
        Open(pendingMode, notice);
    });

    private static string KeepDeck(int mode, List<string> list)
    {
        try
        {
            var rules = DuelsRuntime.Rules ?? throw new InvalidOperationException("Duels is unavailable.");
            var owned = DuelsRuntime.OwnedNow();
            DuelsRuntime.Mutate(slot => rules.SetStartingDeck(slot(mode).Run ?? throw new InvalidOperationException("No Duels run in progress."), list, owned));
            log?.LogInfo("DUELS_UI starting deck kept: " + string.Join(",", list));
            return null;
        }
        catch (Exception failure) { return "That deck cannot start the run: " + failure.Message; }
    }

    private static void Open(int mode, string notice) => Guard(() =>
    {
        if (popup == null)
        {
            popup = new GameObject("SoloStoneDuelsDialog").AddComponent<NativeDungeonRunMenu>();
            popup.Composer = Compose;
            popup.Blocker = Close;
        }
        view.Mode = mode; view.Deck = view.ConfirmRetire = false; view.DeckPage = 0; view.Message = notice;
        popup.Open();
    });

    internal static void Close() => Guard(() => popup?.Hide());

    /// <summary>Escape over the menu: one step back, or close on the mode choice.</summary>
    internal static void Escape() => Press(DuelsScreens.EscapeRow(view));

    private static DuelsHost Host() => new DuelsHost
    {
        Name = DuelsRuntime.Name, Text = DuelsRuntime.Text, Owned = DuelsRuntime.OwnedNow(), CopyGroup = DuelsRuntime.CopyGroup,
        EditorAvailable = NativeDungeonRunEditor.Available, NewSeed = DungeonRunRuntime.RandomSeed,
        Close = CloseWord, Back = NativeStrings.Get("GLOBAL_BACK", DuelsHost.BackLabel),
        Next = NativeStrings.Get("GLOBAL_BUTTON_NEXT", DuelsHost.NextLabel), Done = NativeStrings.Get("GLOBAL_DONE", DuelsHost.DoneLabel),
    };

    private static string CloseWord => NativeStrings.Get("GLOBAL_BUTTON_CLOSE", DuelsHost.CloseLabel);

    private static NativeDungeonRunUI.RunPage Compose()
    {
        var page = new NativeDungeonRunUI.RunPage { Header = "Duels" };
        var rules = DuelsRuntime.Rules;
        if (rules == null)
        {
            page.Lines.Add("Duels is unavailable: " + string.Join("; ", DuelsRuntime.DisabledReasons.Take(3)));
            page.Row("duels.close", CloseWord, Close);
            return page;
        }
        DuelsPage duels;
        try { duels = DuelsScreens.Compose(rules, mode => DuelsRuntime.Record(mode), view, Host()); }
        catch (Exception failure)
        {
            log?.LogWarning("DUELS_UI page failed: " + failure);
            view.Mode = 0; view.Deck = view.ConfirmRetire = false;
            page.Lines.Add("This page could not be shown: " + failure.Message);
            page.Row("duels.close", CloseWord, Close);
            return page;
        }
        page.Header = duels.Header;
        page.Lines.AddRange(duels.Lines);
        foreach (var row in duels.Rows)
        {
            var pressed = row;
            page.Row(row.Id, row.Label, () => Press(pressed), row.Enabled);
        }
        return page;
    }

    private static void Press(DuelsRow row) => Guard(() =>
    {
        var rules = DuelsRuntime.Rules;
        if (rules == null) { Close(); return; }
        var host = Host();
        var effect = DuelsEffect.Refresh;
        try
        {
            if (DuelsScreens.Saves(row.Command)) DuelsRuntime.Mutate(slot => effect = DuelsScreens.Apply(rules, slot, view, row, host));
            else effect = DuelsScreens.Apply(rules, mode => DuelsRuntime.Record(mode), view, row, host);
        }
        catch (Exception failure) when (failure is ArgumentException || failure is InvalidOperationException)
        {
            view.Message = failure.Message; effect = DuelsEffect.Refresh;
        }
        catch (Exception failure)
        {
            view.Message = "That did not work: " + failure.Message; effect = DuelsEffect.Refresh;
            log?.LogWarning("DUELS_UI " + row.Command + " failed: " + failure);
        }
        switch (effect)
        {
            case DuelsEffect.Close: Close(); return;
            case DuelsEffect.OpenEditor: BeginEditor(rules); return;
            case DuelsEffect.Fight:
            {
                string refusal = DuelsRuntime.StartFight(view.Mode);
                if (refusal == null) { Close(); return; }
                view.Message = refusal;
                break;
            }
        }
        popup?.Refresh();
    });

    // The deck step's "Build the deck": the Build Deck editor on the owned Duels pool cards (one copy each); Done keeps the list
    // (KeepDeck), Back and a failure open the menu again on the deck step.
    private static void BeginEditor(DuelsRun rules)
    {
        int mode = view.Mode;
        var s = DuelsRuntime.Record(mode)?.Run;
        if (s == null || s.Phase != DuelsPhase.BuildDeck) { view.Message = "No deck is due."; popup?.Refresh(); return; }
        var candidates = rules.EditorCandidates(s, DuelsRuntime.OwnedNow(), DungeonRunRuntime.ClientCardId, DuelsRuntime.CopyGroup);
        bool began = NativeDungeonRunEditor.BeginDuels(rules.Data.Hero(s.Hero).Classes, candidates, rules.Data.DeckSize, null,
            list => BuiltWhenHome(mode, list), failed => OpenWhenHome(mode, failed ? EditorFailedText : null));
        log?.LogInfo("DUELS_UI editor " + (began ? "opened" : "not used") + " for " + s.Hero + " (" + candidates.Count + " candidates)");
        if (began) { Close(); return; }
        view.Message = EditorUnavailableText;
        popup?.Refresh();
    }
}
