using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

// The Dungeon Run cards outside the encounter families (the run player's Heist and Monster Hunt powers, the active treasures of
// the Heist, the Monster Hunt and Tombs of Terror, and ULDA_111 Hearthstone) are legal exactly when retail allows them: their
// play requirements are the HearthstoneJSON build 36393 playRequirements that act (an untargeted power's REQ_MINION_TARGET is
// inert and is not carried), and nothing else gates them.
// T1: each card's requirements and the absence of any other gate. P1-U4: the states where the old definition and retail
// differ (offered where retail allows it, not offered where retail refuses it, the target sets retail names). V1: Archmage
// Vargoth's recast checks the card's requirements, so a treasure's requirement also decides whether Vargoth recasts it.
internal static class RetailPlayReqOtherProof
{
    private const string Yeti = "CS2_182", Vargoth = "DAL_558";
    private static readonly List<string> Failures = new();

    private const PlayReq TTP = PlayReq.REQ_TARGET_TO_PLAY, MINION = PlayReq.REQ_MINION_TARGET, ENEMY = PlayReq.REQ_ENEMY_TARGET,
        SLOTS = PlayReq.REQ_NUM_MINION_SLOTS, HNF = PlayReq.REQ_HAND_NOT_FULL, DIED = PlayReq.REQ_FRIENDLY_MINION_DIED_THIS_GAME;

    private static Dictionary<PlayReq, int> R(params PlayReq[] reqs) => reqs.ToDictionary(r => r, r => 0);
    private static Dictionary<PlayReq, int> V(PlayReq valued, int value, params PlayReq[] more)
    {
        var d = R(more);
        d[valued] = value;
        return d;
    }
    private static Dictionary<PlayReq, int> MinEnemy() => V(PlayReq.REQ_MINIMUM_ENEMY_MINIONS, 1);

    // The live 36393 requirements (value-less ones at 0: the engine ignores their value).
    private static readonly (string Id, Dictionary<PlayReq, int> Reqs)[] Retail =
    {
        // the run player's powers (REQ_MINION_TARGET inert on the three Heist powers)
        ("DALA_Hunter_HP2", R(HNF)), ("DALA_Rogue_HP1", R(HNF)), ("DALA_Paladin_HP1", R(HNF)), ("GILA_500p2", R(HNF)),
        // Hearthstone and the Heist treasures
        (RunMatchEnds.Hearthstone, R()), ("DALA_701", R(PlayReq.REQ_CANNOT_PLAY_THIS)), ("DALA_711", R()), ("DALA_722", R()),
        // the Monster Hunt treasures
        ("GILA_812", R(SLOTS)), ("GILA_816a", R(SLOTS)), ("GILA_816b", R(SLOTS)), ("GILA_816c", R(SLOTS)),
        ("GILA_821a", MinEnemy()), ("GILA_821b", MinEnemy()), ("GILA_821c", MinEnemy()),
        ("GILA_904", V(PlayReq.REQ_MINIMUM_TOTAL_MINIONS, 1)),
        // the Tombs of Terror treasures
        ("ULDA_008", R(SLOTS)), ("ULDA_036", R(TTP, ENEMY, SLOTS)), ("ULDA_036ts", R(TTP, ENEMY, SLOTS)),
        ("ULDA_112", V(PlayReq.REQ_MINIMUM_TOTAL_MINIONS, 2, TTP, MINION)), ("ULDA_307", R(DIED, SLOTS)), ("ULDA_307ts", R(DIED, SLOTS)),
        ("ULDA_304", R(DIED, SLOTS)), ("ULDA_404", MinEnemy()),
    };
    private static readonly HashSet<PlayReq> Valued = new() { PlayReq.REQ_MINIMUM_ENEMY_MINIONS, PlayReq.REQ_MINIMUM_TOTAL_MINIONS };

    [GroupProof("retail-play-req-other")]
    internal static void Run()
    {
        if (ForkRunScriptSkips.Skip("retail-play-req-other")) return;
        Failures.Clear();
        Case("T1 each card carries exactly its live 36393 requirements and no other gate (no availability or target predicate)", Requirements);
        Case("P1 Pet Training, Yoink!, Backup and Scavenge need hand room", PlayerPowers);
        Case("E1 Hearthstone is playable where the match allows no escape (its cast does nothing there) and escapes where it does", Hearthstone);
        Case("H1 The Box is never playable; Dreamgrove Ring and Annoy-o Horn are playable on a full board", Heist);
        Case("M1 Bestiary and the Coin Pouch chain need a board slot", SlotTreasures);
        Case("M2 the Mob chain needs an enemy minion (Crazed Mob too); Stroke of Midnight needs a minion on either board", MinionCounts);
        Case("U1 Staff of Scales and both LOCUUUUSTS!!! need a board slot; LOCUUUUSTS!!! aims at any enemy", ScalesAndLocusts);
        Case("U2 Bob's Bouncer needs two minions on the boards and aims at any minion", BobsBouncer);
        Case("U3 Bauble of Beetles (both) and Staff of Renewal need a friendly minion that died this game and a board slot", Resurrections);
        Case("U4 Titan-Forged Grapnel needs an enemy minion", Grapnel);
        Case("V1 Archmage Vargoth recasts a treasure only while its requirements hold (Titan-Forged Grapnel with no enemy minion left: no recast)", VargothRecast);
        if (Failures.Count != 0)
            throw new Exception($"Retail play requirements (run player cards and treasures): {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS retail play requirements: the run player's adventure powers and treasures are legal as retail has them");
    }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.Message}"); }
    }

    private static void Verify(bool condition, string message) => Core2026Proof.Check(condition, message);

    // ------------------------------------------------------------------ fixtures

    // A Dungeon Run fight through the run setup: the run player (player 1, holding `power`) acts first with 10 Mana and an
    // empty hand; the boss (player 2) is Elder Brandlemar; both decks are Yetis. `escape`: the match allows ULDA_111's escape.
    private static Game Fight(string power = "CS2_034", bool escape = false, int seed = 7)
    {
        var yetis = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = power, PlayerDeck = yetis,
            BossHero = Cards.FromId("LOOTA_BOSS_35h"), BossHeroPowerId = "LOOTA_BOSS_35p", BossHealth = 30, BossDeck = yetis.ToList(),
            EncounterId = "proof", EncounterDeck = true, EscapeAllowed = escape,
        };
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        Verify(g.CurrentPlayer == g.Player1 && g.Player1.Hero.HeroPower.Card.Id == power, "fixture: the run player acts with " + power);
        foreach (var p in g.Player1.HandZone.ToArray()) g.Player1.SetasideZone.Add(g.Player1.HandZone.Remove(p));
        Mana(g.Player1);
        return g;
    }

    private static void Mana(Controller c) { c.BaseMana = 10; c.UsedMana = 0; }
    private static IPlayable Hand(Controller c, string id)
    {
        var e = Entity.FromCard(c, Cards.FromId(id));
        Generic.AddHandPhase.Invoke(c, e);
        c.Game.DeathProcessingAndAuraUpdate();
        return e;
    }
    private static void FillHand(Controller c) { while (!c.HandZone.IsFull) Hand(c, Yeti); }
    private static void FillBoard(Controller c) { while (!c.BoardZone.IsFull) Summon(c, Yeti); }

    private static List<PlayerTask> Powers(Controller c) => c.Options().Where(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER).ToList();
    private static List<PlayerTask> PlaysOf(Controller c, IPlayable card) =>
        c.Options().Where(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source == card).ToList();
    private static bool Plays(Controller c, IPlayable card) => PlaysOf(c, card).Count > 0;
    private static HashSet<IPlayable> TargetsOf(Controller c, IPlayable card) =>
        PlaysOf(c, card).Select(t => t.ActionTarget).Where(t => t != null).ToHashSet();

    // ------------------------------------------------------------------ T1

    private static void Requirements()
    {
        var wrong = new List<string>();
        foreach (var (id, reqs) in Retail)
        {
            var card = Cards.FromId(id);
            if (card == null) { wrong.Add(id + " missing"); continue; }
            var have = card.PlayRequirements ?? new Dictionary<PlayReq, int>();
            bool same = have.Count == reqs.Count && reqs.All(r => have.TryGetValue(r.Key, out int v) && (!Valued.Contains(r.Key) || v == r.Value));
            if (!same) wrong.Add($"{id} has {{{string.Join(",", have.Select(r => r.Key + "=" + r.Value))}}}");
            if (card.SourceTargetingPredicate != null) wrong.Add(id + " has a target predicate");
            if (reqs.Count == 0 && card.PlayAvailabilityPredicate != null) wrong.Add(id + " has an availability predicate and no requirement");
        }
        Verify(wrong.Count == 0, string.Join("; ", wrong));
    }

    // ------------------------------------------------------------------ the run player's powers

    private static void PlayerPowers()
    {
        foreach (string power in new[] { "DALA_Hunter_HP2", "DALA_Rogue_HP1", "DALA_Paladin_HP1", "GILA_500p2" })
        {
            var g = Fight(power);
            Verify(Powers(g.Player1).Count > 0, power + " is not offered with hand room");
            FillHand(g.Player1);
            Verify(Powers(g.Player1).Count == 0, power + " is offered with a full hand (36393: REQ_HAND_NOT_FULL)");
        }
    }

    // ------------------------------------------------------------------ Hearthstone

    private static void Hearthstone()
    {
        var closed = Fight();
        var stone = Hand(closed.Player1, RunMatchEnds.Hearthstone);
        var plays = PlaysOf(closed.Player1, stone);
        Verify(plays.Count > 0, "Hearthstone is not playable where the match allows no escape (36393: no requirement)");
        Verify(closed.Process(plays[0]), "Hearthstone's cast was refused");
        Verify(closed.State != State.COMPLETE && closed[EncounterRules.Escape] == 0 && !closed.Player1.HandZone.Contains(stone),
            "Hearthstone's cast escaped from a match that allows no escape, or stayed in hand");

        var open = Fight(escape: true);
        var stone2 = Hand(open.Player1, RunMatchEnds.Hearthstone);
        var plays2 = PlaysOf(open.Player1, stone2);
        Verify(plays2.Count > 0 && open.Process(plays2[0]), "Hearthstone is not playable where the match allows the escape");
        Verify(open.State == State.COMPLETE && open[EncounterRules.Escape] == 1, "Hearthstone's cast did not escape where the match allows it");
    }

    // ------------------------------------------------------------------ the Heist treasures

    private static void Heist()
    {
        var g = Fight();
        var box = Hand(g.Player1, "DALA_701");
        Verify(!Plays(g.Player1, box), "The Box is playable (36393: REQ_CANNOT_PLAY_THIS)");

        var full = Fight();
        FillBoard(full.Player1);
        var ring = Hand(full.Player1, "DALA_711");
        var horn = Hand(full.Player1, "DALA_722");
        Verify(Plays(full.Player1, ring), "Dreamgrove Ring is not playable on a full board (36393: no requirement)");
        var hornPlays = PlaysOf(full.Player1, horn);
        Verify(hornPlays.Count > 0, "Annoy-o Horn is not playable on a full board (36393: no requirement)");
        Verify(full.Process(hornPlays[0]) && full.Player1.BoardZone.Count == 7 && full.Player1.BoardZone.All(m => m.Card.Id == Yeti),
            "Annoy-o Horn on a full board changed the board");
    }

    // ------------------------------------------------------------------ the Monster Hunt treasures

    private static void SlotTreasures()
    {
        foreach (string id in new[] { "GILA_812", "GILA_816a", "GILA_816b", "GILA_816c" })
        {
            var g = Fight();
            var card = Hand(g.Player1, id);
            Verify(Plays(g.Player1, card), id + " is not playable with room");
            FillBoard(g.Player1);
            Verify(!Plays(g.Player1, card), id + " is playable on a full board (36393: REQ_NUM_MINION_SLOTS)");
        }
    }

    private static void MinionCounts()
    {
        foreach (string id in new[] { "GILA_821a", "GILA_821b", "GILA_821c" })
        {
            var g = Fight();
            var mob = Hand(g.Player1, id);
            Verify(!Plays(g.Player1, mob), id + " is playable on empty boards");
            Summon(g.Player1, Yeti);
            Verify(!Plays(g.Player1, mob), id + " is playable with only a friendly minion (36393: REQ_MINIMUM_ENEMY_MINIONS 1)");
            Summon(g.Player2, Yeti);
            Verify(Plays(g.Player1, mob), id + " is not playable with an enemy minion");
        }

        var s = Fight();
        var stroke = Hand(s.Player1, "GILA_904");
        Verify(!Plays(s.Player1, stroke), "Stroke of Midnight is playable on empty boards");
        var mine = Summon(s.Player1, Yeti);
        var plays = PlaysOf(s.Player1, stroke);
        Verify(plays.Count > 0, "Stroke of Midnight is not playable with only a friendly minion (36393: REQ_MINIMUM_TOTAL_MINIONS 1)");
        Verify(s.Process(plays[0]) && !mine.IsDead && mine.Zone == s.Player1.BoardZone, "Stroke of Midnight with no enemy minion destroyed the friendly one");
        var echo = s.Player1.HandZone.FirstOrDefault(p => p.Card.Id == "GILA_904");
        Summon(s.Player2, Yeti);
        Verify(echo != null && Plays(s.Player1, echo), "Stroke of Midnight's Echo copy is not playable with an enemy minion");
    }

    // ------------------------------------------------------------------ the Tombs of Terror treasures

    private static void ScalesAndLocusts()
    {
        var g = Fight();
        var staff = Hand(g.Player1, "ULDA_008");
        Verify(Plays(g.Player1, staff), "Staff of Scales is not playable with room");
        FillBoard(g.Player1);
        Verify(!Plays(g.Player1, staff), "Staff of Scales is playable on a full board (36393: REQ_NUM_MINION_SLOTS)");

        foreach (string id in new[] { "ULDA_036", "ULDA_036ts" })
        {
            var l = Fight();
            var mine = Summon(l.Player1, Yeti);
            var theirs = Summon(l.Player2, Yeti);
            var locusts = Hand(l.Player1, id);
            var targets = TargetsOf(l.Player1, locusts);
            Verify(targets.SetEquals(new IPlayable[] { l.Player2.Hero, theirs }), id + " aims at " + string.Join(",", targets.Select(t => t.Card.Id)));
            FillBoard(l.Player1);
            Verify(!Plays(l.Player1, locusts), id + " is playable on a full board (36393: REQ_NUM_MINION_SLOTS)");
        }
    }

    private static void BobsBouncer()
    {
        var g = Fight();
        var bouncer = Hand(g.Player1, "ULDA_112");
        var mine = Summon(g.Player1, Yeti);
        Verify(!Plays(g.Player1, bouncer), "Bob's Bouncer is playable with one minion on the boards (36393: REQ_MINIMUM_TOTAL_MINIONS 2)");
        var theirs = Summon(g.Player2, Yeti);
        Verify(TargetsOf(g.Player1, bouncer).SetEquals(new IPlayable[] { mine, theirs }), "Bob's Bouncer with two minions does not aim at both");
    }

    private static void Resurrections()
    {
        foreach (string id in new[] { "ULDA_307", "ULDA_307ts", "ULDA_304" })
        {
            var g = Fight();
            var card = Hand(g.Player1, id);
            Verify(!Plays(g.Player1, card), id + " is playable before any minion died");
            Kill(g, Summon(g.Player2, Yeti));
            Verify(!Plays(g.Player1, card), id + " is playable after only an enemy minion died (36393: REQ_FRIENDLY_MINION_DIED_THIS_GAME)");
            Kill(g, Summon(g.Player1, Yeti));
            Verify(Plays(g.Player1, card), id + " is not playable after a friendly minion died");
            FillBoard(g.Player1);
            Verify(!Plays(g.Player1, card), id + " is playable on a full board (36393: REQ_NUM_MINION_SLOTS)");
        }
    }

    private static void Grapnel()
    {
        var g = Fight();
        var grapnel = Hand(g.Player1, "ULDA_404");
        Summon(g.Player1, Yeti);
        Verify(!Plays(g.Player1, grapnel), "Titan-Forged Grapnel is playable with no enemy minion (36393: REQ_MINIMUM_ENEMY_MINIONS 1)");
        Summon(g.Player2, Yeti);
        Verify(Plays(g.Player1, grapnel), "Titan-Forged Grapnel is not playable with an enemy minion");
    }

    // ------------------------------------------------------------------ Archmage Vargoth

    // Vargoth on the run player's board, `enemies` Yetis on the boss's; the player casts Titan-Forged Grapnel (two of them
    // destroyed) and ends the turn. Returns the Grapnels Vargoth cast at the end of the turn (his recast makes a new entity of
    // the card): 1 when he recast it, 0 when he did not.
    private static int RecastAfterGrapnel(int enemies)
    {
        var g = Fight();
        Verify(Cards.FromId("ULDA_404").Type == CardType.SPELL, "fixture: Titan-Forged Grapnel is a spell");
        Summon(g.Player1, Vargoth);
        for (int i = 0; i < enemies; i++) Summon(g.Player2, Yeti);
        var grapnel = Hand(g.Player1, "ULDA_404");
        var plays = PlaysOf(g.Player1, grapnel);
        Verify(plays.Count > 0 && g.Process(plays[0]), "fixture: the run player casts Titan-Forged Grapnel");
        Verify(g.Player2.BoardZone.Count == enemies - 2, "fixture: the Grapnel destroyed two enemy minions");
        int Grapnels() => g.IdEntityDic.Values.Count(e => e.Card.Id == "ULDA_404");
        int before = Grapnels();
        End(g);
        return Grapnels() - before;
    }

    private static void VargothRecast()
    {
        Verify(RecastAfterGrapnel(3) == 1, "Vargoth did not recast Titan-Forged Grapnel with an enemy minion left");
        Verify(RecastAfterGrapnel(2) == 0, "Vargoth recast Titan-Forged Grapnel with no enemy minion left (its REQ_MINIMUM_ENEMY_MINIONS 1)");
    }
}
