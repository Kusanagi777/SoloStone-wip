using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Model;

// A retail adventure's single bonus fight (plan docs/superpowers/plans/2026-12-05-monster-hunt-retail.md Task 8, research section
// 7): the Monster Hunt's Final Challenge (mode 6) against Hagatha. The player starts as Shaw with 20 Health (owner Q6) and his
// 12 cards, holds the three other hunters' hero cards from the start (each a passive Discover, an AoE, +5 Armor, a new power and
// 12 cards), and picks one of Shaw's passives at the start of the first turn, after the draw (owner O6). The gate is a won run with every
// hunter (owner Q7); the card back is granted once on a win (RetailProgressRules.RecordFinalChallengeEnd). An attempt is a
// RetailRunState with one boss (the record of (GIL, 6)); a loss ends it and the next Play starts a fresh one (owner 2026-12-05
// O3: unlimited retries). Pure: no client, Unity or profile type.
internal sealed class RetailFinalChallenge
{
    internal RetailRun Run { get; }
    internal RetailFinalChallengeData Data { get; }

    internal RetailFinalChallenge(RetailRun run)
    {
        Run = run ?? throw new ArgumentNullException(nameof(run));
        Data = run.Data.FinalChallenge ?? throw new InvalidDataException("The adventure " + run.Data.Id + " has no final challenge.");
    }

    /// <summary>
    /// Whether the run progress (the mode-5 record) opens the fight: "all-classes-won", a won run with every class of the data
    /// (owner Q7; the client's own adventure gate is the caller's, RetailProgressRules.EntryOpen). An unknown gate never opens.
    /// </summary>
    internal bool GateMet(RetailProgress runProgress) =>
        runProgress != null && Data.Gate == RetailAdventureData.GateAllClassesWon && Run.Data.Classes.All(c => runProgress.RunWinsOf(c.Class) > 0);

    /// <summary>The class of the fight's starting hero: the data class that plays it (Shaw: HUNTER), else the card's own class.</summary>
    internal string ClassOf() => Run.Data.Classes.FirstOrDefault(c => c.Hero == Data.Hero)?.Class ?? Cards.FromId(Data.Hero).Class.ToString();

    /// <summary>A fresh attempt on <paramref name="seed"/>: the starting hero, power and deck, the one boss, pre-match.</summary>
    internal RetailRunState NewAttempt(long seed) => new RetailRunState
    {
        Adventure = Run.Data.Id, Class = ClassOf(), Hero = Data.Hero, Power = Data.Power, Seed = seed, Phase = RetailPhase.PreMatch,
        Deck = new List<string>(Data.Deck), Bosses = new List<string> { Data.Encounter },
    };

    /// <summary>
    /// The attempt's match plan (PreMatch only): the starting hero at the data's Health with its deck and no treasures; the boss
    /// with its printed Health and deck and its row's start Mana plus the data's bonus (Hagatha: her own 2, owner Q10); the boss
    /// fields as a run fight has them, then the data's hero cards in place of the row's, and the opening passives. No Coin.
    /// </summary>
    internal RunMatchPlan BuildPlan(RetailRunState s)
    {
        if (s.Phase != RetailPhase.PreMatch) throw new InvalidOperationException("A match starts only from pre-match (the attempt is " + s.Phase + ").");
        var boss = Run.Shared.Data.Boss(Data.Encounter);
        var classes = new List<SabberStoneCore.Enums.CardClass>();
        if (Enum.TryParse(s.Class, out SabberStoneCore.Enums.CardClass cls) && cls != SabberStoneCore.Enums.CardClass.INVALID) classes.Add(cls);
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId(Data.Hero),
            PlayerHeroPowerId = Data.Power,
            PlayerTreasures = new List<string>(),
            PlayerDeck = s.Deck.Select(Cards.FromId).ToList(),
            PlayerHeroHealth = Data.Health,
            BossHero = Cards.FromId(boss.HeroCard),
            BossHeroPowerId = boss.Power,
            BossHealth = RetailRun.PrintedHealth(boss),
            // The row's start Mana (Hagatha's "bossMana": 2, research section 7) is her 2 extra (owner Q10); the data adds none.
            BossStartManaBonus = (boss.Start?.BossMana ?? 0) + Data.BossManaBonus,
            ExcludedGenerated = DungeonRunAdmission.GeneratedRejects(true),
            ExcludedGeneratedBoss = DungeonRunAdmission.GeneratedRejectsBoss(true),
            PlayerGeneratedSecrets = true,
            RunContext = new RunContext(0, null, new List<string>(), null, s.Deck, null, null, classes),
            NoCoin = Run.Data.RunRules.Coin == RetailAdventureData.CoinNone,
        };
        Run.Shared.ApplyBossFields(boss, plan, Run.BossDeckOf(boss), null, true, Data.Hero);
        // The data's hero cards replace the row's (the combined mode's two, less the run hero's own).
        plan.PlayerHeroCards.Clear();
        foreach (var h in Data.HeroCards)
            plan.PlayerHeroCards.Add(new RunFightHero
            {
                Hero = Cards.FromId(h.Hero), Deck = h.Deck.Select(Cards.FromId).ToList(), Passives = h.Passives.ToList(), Cannons = h.Cannons,
            });
        plan.PlayerOpeningPassives = new List<string>(Data.OpeningPassives);
        return plan;
    }

    /// <summary>
    /// Records the attempt's match: a win (or a script's no-loss end) wins it; a fault that is not a restart restages it
    /// (pre-match); anything else (a loss, a tie, a concession, a restart) loses it, and the next Play starts a fresh attempt
    /// (owner 2026-12-05 O3: unlimited retries).
    /// </summary>
    internal void RecordOutcome(RetailRunState s, DungeonRunOutcome outcome, RunMatchResult result, RunMatchEnd end = null)
    {
        if (s.Phase != RetailPhase.InMatch) throw new InvalidOperationException("No match in progress (the attempt is " + s.Phase + ").");
        // A restart arrives as a fault (LocalLadder.FinishDungeonRun): decide it first, or the fault branch would restage it.
        bool restarted = end?.Restarted ?? false;
        if (outcome == DungeonRunOutcome.Fault && !restarted) { s.Phase = RetailPhase.PreMatch; return; }
        if (end != null && end.NoLoss && !restarted) outcome = DungeonRunOutcome.Win;
        if (outcome == DungeonRunOutcome.Win && !restarted)
        {
            s.Wins = 1;
            s.Phase = RetailPhase.Won;
            return;
        }
        s.LostTo = Data.Encounter;
        s.Phase = RetailPhase.Lost;
    }

    /// <summary>
    /// Why the stored active attempt <paramref name="s"/> can no longer be played (null when it can, and for an ended one): its
    /// adventure, its one boss, its deck, and the plan built as the fight would build it.
    /// </summary>
    internal string Unplayable(RetailRunState s)
    {
        if (s == null || !s.Active) return null;
        try
        {
            if (s.Adventure != Run.Data.Id) return "it is an attempt of " + (s.Adventure ?? "(no adventure)") + ", not " + Run.Data.Id;
            if (s.Bosses == null || s.Bosses.Count != 1 || s.Bosses[0] != Data.Encounter)
                return "its boss " + string.Join(",", s.Bosses ?? new List<string>()) + " is not the final challenge's " + Data.Encounter;
            foreach (string id in s.Deck ?? new List<string>())
            {
                bool known;
                try { known = id != null && Cards.FromId(id) != null; } catch { known = false; }
                if (!known) return "its deck card " + (id ?? "(none)") + " is not an engine card";
            }
            var probe = s.ShallowCopy();
            probe.Phase = RetailPhase.PreMatch;
            var plan = BuildPlan(probe);
            DungeonRunSetup.Configure(new SabberStoneCore.Config.GameConfig(), plan);
            DungeonRunBossPilot.Build(Run.Shared.Data.Boss(Data.Encounter), plan, Run.Shared.Data, runClasses: new[] { probe.Class });
            return null;
        }
        catch (Exception failure) { return failure.GetType().Name + ": " + failure.Message; }
    }
}
