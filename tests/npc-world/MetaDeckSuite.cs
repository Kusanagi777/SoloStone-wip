using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;

// Meta-deck AI opponents (HANDOFF 3.19): data/npc/meta-decks-v1.json loads and builds, its era block matches the engine's
// RewindFormat, picks at rewind points and Off are legal there and seeded, the plan mapping, the runtime swap (deck, plan and
// rematch resolution), and one engine game per plan type piloted by the shipping bot. Run: NpcWorldTests --meta-decks
// (--meta-decks-games adds the games).
internal static class MetaDeckSuite
{
    private const long Profile = 777001;

    internal static void Run(bool games)
    {
        var meta = MetaDeckLibrary.Parse(Program.Data("meta-decks-v1.json"));
        Load(meta);
        Picks(meta);
        Plans(meta);
        Runtime(meta);
        if (games) Games(meta);
        Console.WriteLine("PASS meta decks: " + meta.Decks.Count + " decks" + (games ? ", 5 games" : ""));
    }

    private static void Load(MetaDeckLibrary meta)
    {
        Program.Require(meta.Decks.Count >= 250, "meta decks loaded: " + meta.Decks.Count);
        Program.Require(meta.Library.Validate().Count == 0, "meta library validates");
        // Beside the existing files, never in them: no id collides with another library, and the ranked library is unchanged.
        var others = new[] { "decks-v1.json", "casual-decks-v1.json", "wild-decks-v1.json" }
            .SelectMany(f => NpcDeckLibrary.Parse(Program.Data(f)).Decks.Select(d => d.Id)).ToList();
        Program.Require(meta.Decks.All(d => !others.Contains(d.Id)), "meta deck ids are their own");
        Program.Require(meta.Decks.All(d => !d.Admitted) && meta.Library.Population().Count == 0, "meta decks are never admitted ladder decks");
        foreach (var deck in meta.Decks)
        {
            var local = NpcDeckLibrary.ToLocalDeck(deck, "Probe");
            Program.Require(local.Build().Count == LocalDecks.DeckSize(deck.ExpandedCardIds()), "meta deck builds " + deck.Id);
            Program.Require(deck.ExpandedCardIds().All(id => Cards.FromId(id).Implemented), "meta deck implemented " + deck.Id);
            Program.Require(deck.Source?.Url != null && deck.Source.DeckCode != null && meta.Era(deck.Id).SnapshotDate == deck.Source.Accessed,
                "meta deck keeps its source " + deck.Id);
            // The era block is RewindFormat's answer for every point.
            var cards = deck.ExpandedCardIds().Select(Cards.FromId).ToList();
            var legalAt = RewindFormat.Points.Where(p => cards.All(c => RewindFormat.IsLegal(c, p))).Select(p => p.Id);
            Program.Require(legalAt.SequenceEqual(RewindFormat.Points.Select(p => p.Id).Where(meta.Era(deck.Id).LegalAt.Contains)),
                "meta deck legalAt matches RewindFormat " + deck.Id);
        }
        bool rejected = false;
        try { MetaDeckLibrary.Parse(Program.Data("casual-decks-v1.json")); } catch (System.IO.InvalidDataException) { rejected = true; }
        Program.Require(rejected, "a library without meta admission and era blocks is refused");
    }

    private static MetaDeckRequest Request(string point, bool wild, string cls, int seed) =>
        new MetaDeckRequest(point, wild, cls, seed, d => MetaDeckLibrary.LegalNow(d, wild));

    private static void Picks(MetaDeckLibrary meta)
    {
        var saved = RewindFormat.Current;
        try
        {
            var classes = meta.Decks.Select(d => d.Class).Distinct().OrderBy(c => c, StringComparer.Ordinal).ToList();
            foreach (string point in new[] { "2017-12-07", "2020-01-21", "2024-01-18", null })
            {
                RewindFormat.Current = RewindFormat.Find(point);
                Program.Require((point == null) == (RewindFormat.Current == null), "rewind point " + point);
                var pool = meta.Pool(Request(point, false, null, 0));
                Program.Require(pool.Count >= 3, "meta pool at " + (point ?? "off") + ": " + pool.Count);
                Program.Require(point == null || pool.All(d => string.CompareOrdinal(meta.Era(d.Id).SnapshotDate, point) <= 0),
                    "pool snapshots on or before " + point);
                Program.Require(pool.Select(d => meta.Era(d.Id).Name).Distinct().Count() == 1, "pool is one era at " + (point ?? "off"));
                for (int seed = 0; seed < 60; seed++)
                {
                    string cls = classes[seed % classes.Count];
                    var deck = meta.Pick(Request(point, false, cls, seed * 7919));
                    Program.Require(deck != null && pool.Contains(deck), "pick from the pool at " + (point ?? "off"));
                    Program.Require(StandardRewind.DeckLegal(deck.ExpandedCardIds()), "pick legal at " + (point ?? "off") + ": " + deck.Id);
                    StandardRewind.RestrictDeck(deck.ExpandedCardIds().ToList(), LocalDecks.HeroClass(deck.Hero), seed, out int replaced);
                    Program.Require(replaced == 0, "a legal meta deck needs no rewind fix-up: " + deck.Id);
                    Program.Require(ReferenceEquals(deck, meta.Pick(Request(point, false, cls, seed * 7919))), "same seed, same pick");
                    Program.Require(deck.Class == cls || pool.All(d => d.Class != cls), "the NPC's class is kept when the pool has it");
                }
                Program.Require(Enumerable.Range(0, 60).Select(s => meta.Pick(Request(point, false, null, s)).Id).Distinct().Count() > 1,
                    "seeds spread over the pool at " + (point ?? "off"));
            }
            // A point with no legal meta deck: no pick, so the match keeps the matchmaker's deck (and RestrictDeck).
            RewindFormat.Current = RewindFormat.Find("2016-04-26");
            Program.Require(meta.Pick(Request("2016-04-26", false, null, 1)) == null, "no meta deck at 2016-04-26: fallback");
            RewindFormat.Current = null;
            // Wild: a seeded share of matches, each pick Wild-legal under both Wild rules.
            var wildPicks = Enumerable.Range(0, 200).Select(s => meta.Pick(Request(null, true, null, s))).ToList();
            int picked = wildPicks.Count(d => d != null);
            Program.Require(picked > 50 && picked < 150, "Wild share near half: " + picked);
            Program.Require(wildPicks.Where(d => d != null).All(d => meta.Era(d.Id).Wild && MetaDeckLibrary.LegalNow(d, true)), "Wild picks legal");
        }
        finally { RewindFormat.Current = saved; }
    }

    private static void Plans(MetaDeckLibrary meta)
    {
        foreach (DeckArchetype archetype in Enum.GetValues(typeof(DeckArchetype)))
        {
            var deck = meta.Decks.FirstOrDefault(d => d.Tags.Archetype == archetype);
            Program.Require(deck != null, "a meta deck of plan " + archetype);
            Program.Require(meta.Era(deck.Id).Plan == archetype.ToString().ToLowerInvariant(), "plan maps onto archetype " + deck.Id);
            var plan = AutoDeckPlan.Derive(deck);
            Program.Require(plan.Id == "auto:" + deck.Id && deck.EffectivePlanId == plan.Id, "auto plan id " + deck.Id);
            Program.Require(plan.AggressionCurve.Select(a => a.FromTurn + "," + a.OwnLifeAtMost + "," + a.OpponentLifeAtMost + "," + a.FaceWeight)
                .SequenceEqual(AutoDeckPlan.AggressionFor(archetype).Select(a => a.FromTurn + "," + a.OwnLifeAtMost + "," + a.OpponentLifeAtMost + "," + a.FaceWeight)), "aggression curve of " + archetype);
            Program.Require(plan.Weights.EnemyLife == AutoDeckPlan.WeightsFor(archetype).EnemyLife, "evaluator weights of " + archetype);
            Program.Require(plan.MulliganRules.Count > 0, "mulligan rules for " + deck.Id);
        }
        // Aggro pushes face harder than control at every shared point; control values the board and its life more.
        Program.Require(AutoDeckPlan.AggressionFor(DeckArchetype.Aggro)[0].FaceWeight > AutoDeckPlan.AggressionFor(DeckArchetype.Control)[0].FaceWeight
            && AutoDeckPlan.WeightsFor(DeckArchetype.Control).OwnLife > AutoDeckPlan.WeightsFor(DeckArchetype.Aggro).OwnLife, "aggro vs control priors");
        Program.Require(NpcDeckLibrary.StyleFor(DeckArchetype.Aggro) == DeckStyle.Tempo && NpcDeckLibrary.StyleFor(DeckArchetype.Control) == DeckStyle.Control
            && NpcDeckLibrary.StyleFor(DeckArchetype.Combo) == DeckStyle.Combo, "search style per plan");
    }

    private static NpcWorld World()
    {
        var decks = NpcDeckLibrary.Parse(Program.Data("decks-v1.json"));
        return NpcWorld.Generate(new NpcWorldCatalogs(decks, SkillCatalog.Parse(Program.Data("skills-v1.json")),
            PersonalityCatalog.Parse(Program.Data("personalities-v1.json")), NpcNotables.Parse(Program.Data("notables-v1.json")),
            NpcNameTables.Parse(Program.Data("names-v1.json")), NpcCosmeticPool.Parse(Program.Data("cosmetics-v1.json"))));
    }

    private static void Runtime(MetaDeckLibrary meta)
    {
        var world = World();
        var ladder = new LadderMatchmaker(world);
        var saved = RewindFormat.Current;
        try
        {
            NpcWorldRuntime.Install(world, ladder);
            var e = ladder.Choose(new MatchRequest(Profile, 3, 40, LadderRules.RatingForIndex(40), null, new PastEncounter[0])).Encounter;
            Program.Require(NpcWorldRuntime.WithMetaDeck(e, false) == e, "no meta library: the matchmaker's encounter");
            NpcWorldRuntime.InstallMeta(meta);
            RewindFormat.Current = RewindFormat.Find("2020-01-21");
            var swapped = NpcWorldRuntime.WithMetaDeck(e, false);
            Program.Require(meta.Find(swapped.Deck.Id) != null && meta.Era(swapped.Deck.Id).LegalAt.Contains("2020-01-21"), "swap at 2020-01-21");
            Program.Require(swapped.Npc == e.Npc && swapped.Skill == e.Skill && swapped.MatchSeed == e.MatchSeed && swapped.Rating == e.Rating
                && swapped.Profile.DeckId == swapped.Deck.Id && swapped.Profile.PlanId == "auto:" + swapped.Deck.Id, "swap keeps the NPC, rebuilds the profile");
            Program.Require(NpcWorldRuntime.WithMetaDeck(e, false).Deck.Id == swapped.Deck.Id, "swap is seeded");
            Program.Require(NpcWorldRuntime.DeckForId(swapped.Deck.Id) == null, "a meta deck is not served without an encounter");
            NpcWorldRuntime.Begin(swapped);
            Program.Require(NpcWorldRuntime.DeckForId(swapped.Deck.Id)?.Build().Count == LocalDecks.DeckSize(swapped.Deck.ExpandedCardIds()),
                "the active meta deck resolves and builds");
            Program.Require(NpcWorldRuntime.PlanForId(swapped.Profile.PlanId)?.DeckId == swapped.Deck.Id, "its auto plan resolves");
            NpcWorldRuntime.End();
            // Rematch of a meta-deck match offers the same meta deck.
            var past = new[] { new PastEncounter(swapped.Npc.Id, swapped.Deck.Id, swapped.Deck.Tags.Archetype, "Lost") };
            var again = ladder.Rematch(new MatchRequest(Profile, 4, 40, LadderRules.RatingForIndex(40), null, past), swapped.Npc.Id, swapped.Deck.Id, out string refusal);
            Program.Require(again != null && again.Deck == swapped.Deck, "rematch of a meta deck: " + refusal);
            // A Classic deck or a Core-step deck is never swapped.
            var core = world.Catalogs.Decks.Decks.FirstOrDefault(NpcDifficultyShaper.IsCoreDeck);
            if (core != null)
                Program.Require(NpcWorldRuntime.WithMetaDeck(new NpcEncounter(e.Npc, core, e.Skill, e.Personality, e.Profile, e.Rating, e.MatchSeed, e.Reason), false).Deck == core,
                    "Core-step deck kept");
            RewindFormat.Current = RewindFormat.Find("2016-04-26");
            Program.Require(NpcWorldRuntime.WithMetaDeck(e, false) == e, "no legal meta deck: the matchmaker's encounter");
        }
        finally { RewindFormat.Current = saved; NpcWorldRuntime.Uninstall(); }
    }

    // One engine game per plan type: a meta deck of that plan against another meta deck of its era, both piloted by the shipping
    // bot (SkilledPilot over GoldenPilot, BotDriver), at the rewind point both are legal at. No exception, no rejected task, no
    // fallback, and the game ends.
    private static void Games(MetaDeckLibrary meta)
    {
        var skill = SkillCatalog.Parse(Program.Data("skills-v1.json")).Tiers.First(t => t.Id == "regular");
        int game = 0;
        foreach (DeckArchetype archetype in Enum.GetValues(typeof(DeckArchetype)))
        {
            var deck = meta.Decks.Where(d => d.Tags.Archetype == archetype && meta.Era(d.Id).LegalAt.Count > 0)
                .OrderByDescending(d => meta.Era(d.Id).SnapshotDate, StringComparer.Ordinal).ThenBy(d => d.Id, StringComparer.Ordinal).First();
            string point = RewindFormat.Points.Select(p => p.Id).Last(meta.Era(deck.Id).LegalAt.Contains);
            var opponent = meta.Decks.Where(d => d != deck && d.Class != deck.Class && meta.Era(d.Id).LegalAt.Contains(point))
                .OrderBy(d => d.Id, StringComparer.Ordinal).First();
            var watch = Stopwatch.StartNew();
            string result = Play(new[] { deck, opponent }, skill, 4100 + game++, point, out int turns, out int moves);
            Console.WriteLine("  meta game " + archetype + ": " + deck.Id + " vs " + opponent.Id + " at " + point + ": " + result
                + " turn " + turns + ", " + moves + " moves, " + watch.Elapsed.TotalSeconds.ToString("F0") + " s");
        }
    }

    private static string Play(NpcDeckEntry[] pair, SkillProfile skill, int seed, string point, out int turn, out int moves)
    {
        turn = 0; moves = 0;
        var locals = pair.Select(d => NpcDeckLibrary.ToLocalDeck(d, d.Name)).ToArray();
        var lists = locals.Select(l => l.Build()).ToArray();
        var game = new Game(new GameConfig { FormatType = FormatType.FT_WILD, PoolFormat = GenerationFormat.Standard,
            Player1HeroClass = LocalDecks.HeroClass(pair[0].Hero), Player2HeroClass = LocalDecks.HeroClass(pair[1].Hero),
            Player1Deck = lists[0], Player2Deck = lists[1], Player1Sideboards = locals[0].Sideboards, Player2Sideboards = locals[1].Sideboards,
            StartPlayer = 1, Shuffle = true, RandomSeed = seed, SkipMulligan = false, History = true, Logging = false,
            EnableCorpses = true, RewindPoint = point });
        var plans = pair.Select(AutoDeckPlan.Derive).ToArray();
        var profiles = pair.Select(d => new NpcProfile(d.Id, 1, d.Name, d.Id, null, 0,
            NpcCatalog.All[0].Personality, skill.Budget, d.EffectivePlanId, fixes: new AiFixes().ForSoftmax(skill.Temperature))).ToArray();
        var pilots = profiles.Select((p, i) => SkilledPilot.Wrap(p, skill, seed, plans[i])).ToArray();
        var indices = new int[2];
        game.StartGame();
        var seats = new[] { game.Player1, game.Player2 };
        for (int i = 0; i < seats.Length; i++)
        {
            var seat = seats[i];
            var view = new MulliganView(seat.Choice.Choices.Select(id => new MulliganCard(id,
                game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)), seat != game.FirstPlayer,
                pair[i].ExpandedCardIds(), seat.Opponent.Hero.Card.Class);
            var policy = new SkilledMulligan(plans[i], skill, StableSeed.Derive(seed, SkilledPilot.StableHash(profiles[i].Id), 0x4D554C));
            Program.Require(game.Process(ChooseTask.Mulligan(seat, BotDriver.Mulligan(view, policy).ToList())), "mulligan accepted " + pair[i].Id);
        }
        if (game.Step == Step.BEGIN_MULLIGAN) game.MainBegin();
        while (game.State != State.COMPLETE && game.Turn <= 80 && moves < 1500)
        {
            var seat = game.CurrentPlayer;
            int i = seat == seats[0] ? 0 : 1;
            int t = turn = game.Turn;
            var pilot = pilots[i];
            var decision = BotDriver.Decide(game, seat.PlayerId, NpcDeckLibrary.StyleFor(pair[i].Tags.Archetype),
                v => pilot.DecidePilot(v, new GoldenContext(t, indices[i], unchecked(997 * t + indices[i] * 31), profiles[i])),
                ref indices[i], pilot.Options);
            Program.Require(decision.Trace.FallbackReason == null, "no pilot fallback: " + pair[i].Id + " turn " + t + ": " + decision.Trace.FallbackReason);
            // Choices go through the engine's decision API, as the live match answers them (NativeMatch.Process -> AnswerDecision).
            bool accepted; string error = null;
            if (decision.Task is ChooseTask choose)
            {
                var pending = game.GetPendingDecisions().Single(d => d.ControllerId == choose.Controller.Id);
                accepted = game.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(pending.Id, pending.ControllerId, choose.Choices), out error);
            }
            else accepted = game.Process(decision.Task);
            Program.Require(accepted, "task accepted: " + decision.Task + " by " + pair[i].Id + " turn " + t + " " + error);
            moves++;
        }
        Program.Require(game.State == State.COMPLETE, "game ended: " + pair[0].Id + " vs " + pair[1].Id);
        return seats[0].PlayState == PlayState.WON ? "P1 won" : seats[1].PlayState == PlayState.WON ? "P2 won" : "tie";
    }
}
