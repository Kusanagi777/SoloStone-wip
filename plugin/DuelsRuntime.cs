using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Plugin host for Duels (docs/design/duels.md, HANDOFF 3.18), as RetailAdventureRuntime is for the retail adventures: the
/// embedded data (data/duels/duels-v1.json), checked once the client has loaded (an unavailable mode lists its reasons); the
/// runs and records, kept in retail-adventures.xml through RetailAdventureRuntime (one file, one writer); the game, staged by
/// LocalLadder.StartDuelsRun on the retail fight's path; and its outcome. The screens are DuelsScreens (pure) drawn by
/// NativeDuelsUI. Log lines are LogWarning lines prefixed DUELS.
/// </summary>
internal static class DuelsRuntime
{
    internal const string Resource = "SoloStone.Duels.duels-v1.json";
    internal static Action<string> Log = message => Debug.LogWarning("DUELS " + message);

    private static readonly object Gate = new object();
    private static DuelsRun rules;
    private static List<string> disabled;

    /// <summary>The rules, or null while the client loads or when the data failed its checks (<see cref="DisabledReasons"/>).</summary>
    internal static DuelsRun Rules { get { EnsureLoaded(); lock (Gate) return rules; } }

    internal static bool Available => Rules != null;

    internal static IReadOnlyList<string> DisabledReasons
    {
        get { EnsureLoaded(); lock (Gate) return disabled ?? new List<string> { "the client has not finished loading" }; }
    }

    private static void EnsureLoaded()
    {
        lock (Gate)
        {
            if (disabled != null) return;
            if (!ClientBridge.Ready) return;
            var errors = new List<string>();
            DuelsRun loaded = null;
            try
            {
                NpcWorldJson.Parser = EmbeddedJson.Parse;
                var data = DuelsData.Parse(Read(Resource));
                errors.AddRange(data.Validate());
                // A game sends engine ids through NativeMatch.TransportCardId: every hero, power and treasure must be a client card.
                var ids = data.Heroes.SelectMany(h => new[] { h.Id }.Concat(h.Powers).Concat(h.Signatures))
                    .Concat(data.Passives.Values.SelectMany(x => x)).Concat(data.Actives.Values.SelectMany(x => x)).Distinct(StringComparer.Ordinal);
                foreach (string id in ids)
                    if (!ClientBridge.ClientKnowsCard(NativeMatch.TransportCardId(id))) errors.Add(id + " is unknown to the client");
                if (errors.Count == 0) loaded = new DuelsRun(data);
            }
            catch (Exception failure) { errors.Add("data failed to load: " + failure.GetType().Name + ": " + failure.Message); }
            foreach (string reason in errors.Take(20)) Log?.Invoke("disabled: " + reason);
            if (errors.Count > 20) Log?.Invoke("disabled: ...and " + (errors.Count - 20) + " more");
            if (loaded != null) Log?.Invoke("ready: " + loaded.Data.Heroes.Count + " heroes");
            rules = loaded;
            disabled = errors;
        }
    }

    private static string Read(string resourceName)
    {
        using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new InvalidDataException("Missing embedded resource: " + resourceName))
        using (var reader = new StreamReader(stream))
            return reader.ReadToEnd();
    }

    // ------------------------------------------------------------------ the save (retail-adventures.xml)

    /// <summary>The mode's record (read only), or null with no profile open.</summary>
    internal static DuelsModeRecord Record(int mode) => RetailAdventureRuntime.DuelsRecord(mode);

    /// <summary>Changes the save's Duels records and commits (rolled back on a throw, the commit included).</summary>
    internal static void Mutate(Action<Func<int, DuelsModeRecord>> change) => RetailAdventureRuntime.Mutate(save => change(save.DuelsFor));

    // ------------------------------------------------------------------ the collection

    /// <summary>The owned check by engine id on the profile's collection as it is now (golden and normal together).</summary>
    internal static Func<string, bool> OwnedNow()
    {
        var owned = new HashSet<string>(StringComparer.Ordinal);
        foreach (var card in LocalLadder.Profile?.OwnedCards ?? new LocalCardCount[0])
            if (card.Id != null && card.Count > 0) owned.Add(card.Id);
        return id => id != null && owned.Contains(DungeonRunRuntime.ClientCardId(id));
    }

    internal static string CopyGroup(string engineId) => engineId == null ? null : LocalCardCatalog.CopyGroup(DungeonRunRuntime.ClientCardId(engineId));

    internal static string Name(string id)
    {
        try { return SabberStoneCore.Model.Cards.FromId(id)?.Name ?? id; } catch (Exception) { return id; }
    }

    internal static string Text(string id)
    {
        try { return NativeDungeonRunText.PowerText(SabberStoneCore.Model.Cards.FromId(id)?.Text); } catch (Exception) { return null; }
    }

    // ------------------------------------------------------------------ the game

    private static readonly object FightGate = new object();
    private static int fightMode;
    private static bool inMatch, returnToMenu;
    private static int reopenMode;

    /// <summary>Starts the mode's next game: null, or why not (nothing changed then).</summary>
    internal static string StartFight(int mode)
    {
        if (Rules == null) return "Duels is unavailable: " + string.Join("; ", DisabledReasons.Take(3));
        lock (FightGate) fightMode = mode;
        string refusal = LocalLadder.StartDuelsRun();
        if (refusal != null) Log?.Invoke("game refused: " + refusal);
        return refusal;
    }

    /// <summary>LocalLadder.StartDuelsRun: the game's plan, the opponent's pilot and what to do once staged. Throws a refusal.</summary>
    internal static RetailAdventureRuntime.StagedFight PrepareFight()
    {
        int mode;
        lock (FightGate) mode = fightMode;
        var run = Rules ?? throw new InvalidOperationException("Duels is unavailable.");
        var s = Record(mode)?.Run ?? throw new InvalidOperationException("No Duels run in progress.");
        if (s.Phase != DuelsPhase.PreMatch) throw new InvalidOperationException("The run is not ready for a game (" + s.Phase + ").");
        var plan = run.BuildPlan(s);
        var boss = run.OpponentBoss(s);
        // As c-duels' fair games: the fair AI with the opponent's deck plan; no Dungeon Run data (the opponent is no boss row).
        var pilot = DungeonRunBossPilot.Build(boss, plan, null, runClasses: run.Data.Hero(s.Hero).Classes.ToArray());
        int seed = DuelsRun.MatchSeed(s);
        var names = new Dictionary<string, string>(StringComparer.Ordinal) { [s.Hero] = Name(s.Hero) };
        names[s.Opponent.Hero] = boss.Name;
        return new RetailAdventureRuntime.StagedFight
        {
            Plan = plan, Boss = pilot, Seed = seed, DeckMax = Math.Max(DungeonRun.LegacyDeckMax, s.Deck.Count),
            OnStaged = () =>
            {
                lock (FightGate) inMatch = true;
                DungeonRunRuntime.BeginMatchNames(names);
                Log?.Invoke(DuelsScreens.ModeName(mode) + " game " + (s.Games + 1) + ": " + s.Hero + " (" + s.Power + ") vs " + s.Opponent.Hero + " ("
                    + s.Opponent.Power + ", " + s.Opponent.Archetype + ") seed=" + seed + " health=" + plan.PlayerHeroHealth + " deck=" + s.Deck.Count
                    + " passives=" + s.Passives.Count);
            },
        };
    }

    /// <summary>A game not staged, or whose record failed every attempt: the match names end; nothing is recorded.</summary>
    internal static void FightNotStarted()
    {
        lock (FightGate) inMatch = false;
        DungeonRunRuntime.EndMatch();
    }

    internal static bool InDuelsMatch { get { lock (FightGate) return inMatch; } }

    /// <summary>Records the staged game's outcome and commits (before the flagged Pending is dropped). A fault replays the game.</summary>
    internal static void RecordFightOutcome(DungeonRunOutcome outcome)
    {
        int mode;
        lock (FightGate) mode = fightMode;
        var run = Rules ?? throw new InvalidOperationException("Duels is unavailable.");
        DuelsRunState state = null;
        Mutate(slot =>
        {
            var record = slot(mode);
            state = record.Run ?? throw new InvalidOperationException("No Duels run in progress.");
            run.RecordOutcome(state, outcome, record.Record);
        });
        FightNotStarted();
        Log?.Invoke(DuelsScreens.ModeName(mode) + " game recorded: " + outcome + " -> " + state.Phase + " " + state.Wins + "-" + state.Losses
            + (state.OpenOffer != null ? " offer " + state.OpenOffer.Kind : ""));
    }

    /// <summary>LocalLadder.FinishDungeonRun, once the game is closed: route to the HUB and reopen the Duels menu there.</summary>
    internal static void FightClosed()
    {
        lock (FightGate) { returnToMenu = true; reopenMode = fightMode; }
        NativeDuelsUI.OpenWhenHome(reopenMode);
    }

    /// <summary>One-shot (NativeUIProbe's finished-match route): the next route goes to the HUB, not the deck picker.</summary>
    internal static bool TakeReturnToMenu() { lock (FightGate) { bool value = returnToMenu; returnToMenu = false; return value; } }
}
