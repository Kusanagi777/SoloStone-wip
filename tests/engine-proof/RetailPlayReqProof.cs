using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using static Core2026Proof;

// Dungeon Run adventure powers and cards are legal exactly when retail allows them: their play requirements are the
// HearthstoneJSON build 36393 playRequirements, nothing more. An old "it would do nothing, so it is not offered" condition is
// the boss AI's policy (DungeonRunEncounters.BossWouldUse): only the encounter boss's move choice reads it (FairBotState's
// action lists), never the game, so the run player's legality and the authoritative game's options are unaffected.
// Q1-Q4: the four play requirements Card.SetPlayRequirements did not read (53, 89, 90, 73).
// M1-M3: the policy registry and who it applies to. D1-D4: the mechanism end to end on LOOTA_BOSS_35p Dampen Magic.
internal static class RetailPlayReqProof
{
    private const string DampenMagic = "LOOTA_BOSS_35p", Counterspell = "EX1_287", Yeti = "CS2_182", Mummy = "ULD_206";
    private static readonly string[] HunterSecrets = { "EX1_610", "EX1_611", "EX1_554", "EX1_609", "LOE_021" };
    private static readonly List<string> Failures = new();

    [GroupProof("retail-play-req")]
    internal static void Run()
    {
        Failures.Clear();
        Case("Q1 REQ_FRIENDLY_MINION_DIED_THIS_TURN (53): only a friendly minion that died this turn", FriendlyDiedThisTurn);
        Case("Q2 REQ_FRIENDLY_REBORN_MINION_DIED_THIS_GAME (89): a friendly minion with Reborn on its card died this game", FriendlyRebornDiedThisGame);
        Case("Q3 REQ_MINION_DIED_THIS_GAME (90): a minion of either player died this game", MinionDiedThisGame);
        Case("Q4 REQ_CANNOT_PLAY_THIS (73): never playable; Shifting Scroll (LOOT_104) is never offered", CannotPlayThis);
        Case("M1 the encounter boss is the run match's player 2 only (DungeonRunSetup.Configure)", EncounterBoss);
        if (!ForkRunScriptSkips.Skip("retail-play-req M2")) Case("M2 BossWouldUse: true for every non-hero-power task and for a power with no policy", BossWouldUseDefaults);
        if (!ForkRunScriptSkips.Skip("retail-play-req M3")) Case("M3 a policy never touches the card: Dampen Magic has retail's requirements (none) and no availability predicate", PolicyLeavesCard);
        if (!ForkRunScriptSkips.Skip("retail-play-req D1")) Case("D1 Dampen Magic is offered with Counterspell in play and with a full Secret zone (36393: no requirement); the use adds no second copy", DampenMagicLegality);
        if (!ForkRunScriptSkips.Skip("retail-play-req D2")) Case("D2 the run player holding Dampen Magic is offered it with Counterspell in play, also in its own fair view", PlayerKeepsDampenMagic);
        if (!ForkRunScriptSkips.Skip("retail-play-req D3")) Case("D3 the boss's fair view drops the no-op press (Counterspell in play, full zone) and keeps the useful one", BossViewDropsNoOp);
        if (!ForkRunScriptSkips.Skip("retail-play-req D4")) Case("D4 the boss pilot's turn with Counterspell in play never presses Dampen Magic; the engine still offers it", BossPilotDeclines);
        if (Failures.Count != 0)
            throw new Exception($"Retail play requirements: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS retail play requirements: REQs 53, 89, 90 and 73 are read; Dampen Magic is legal as retail has it, and only the encounter boss's AI declines its no-op press");
    }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.Message}"); }
    }

    private static void Verify(bool condition, string message) => Core2026Proof.Check(condition, message);

    // ------------------------------------------------------------------ Q1-Q4: Card.SetPlayRequirements

    // A plain two-player game, player 1 to act with 10 Mana and an empty hand.
    private static Game Plain(int seed = 7)
    {
        var g = new Game(new GameConfig { RandomSeed = seed, StartPlayer = 1, Shuffle = false, SkipMulligan = true, History = false,
            Logging = false, FormatType = FormatType.FT_WILD, Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.ROGUE,
            Player1Deck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList(), Player2Deck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList() });
        g.StartGame();
        foreach (var p in new[] { g.Player1, g.Player2 })
        {
            foreach (var c in p.HandZone.ToArray()) p.SetasideZone.Add(p.HandZone.Remove(c));
            p.BaseMana = 10;
        }
        return g;
    }

    // A fresh copy of a vanilla spell carrying only the given requirement (the card database is not touched).
    private static Card Probe(PlayReq req, int value = 0)
    {
        var card = Cards.FromId("CS2_023").Clone();
        card.PlayAvailabilityPredicate = null;
        card.SetPlayRequirements(new Dictionary<PlayReq, int> { { req, value } });
        return card;
    }

    private static void FriendlyDiedThisTurn()
    {
        var g = Plain();
        var probe = Probe(PlayReq.REQ_FRIENDLY_MINION_DIED_THIS_TURN);
        Verify(!probe.IsPlayableByCardReq(g.Player1), "playable before any minion died");
        Kill(g, Summon(g.Player2, Yeti));
        Verify(!probe.IsPlayableByCardReq(g.Player1), "an enemy minion's death counts");
        Verify(probe.IsPlayableByCardReq(g.Player2), "for player 2 its own minion's death this turn does not count");
        Kill(g, Summon(g.Player1, Yeti));
        Verify(probe.IsPlayableByCardReq(g.Player1), "not playable after a friendly minion died this turn");
        End(g);
        Verify(!probe.IsPlayableByCardReq(g.Player1) && !probe.IsPlayableByCardReq(g.Player2), "a death of the previous turn still counts");
    }

    private static void FriendlyRebornDiedThisGame()
    {
        Verify(Cards.FromId(Mummy)[GameTag.REBORN] == 1 && Cards.FromId(Yeti)[GameTag.REBORN] == 0, "fixture: Restless Mummy has Reborn, the Yeti has not");
        var g = Plain();
        var probe = Probe(PlayReq.REQ_FRIENDLY_REBORN_MINION_DIED_THIS_GAME);
        Kill(g, Summon(g.Player1, Yeti));
        Verify(!probe.IsPlayableByCardReq(g.Player1), "a friendly minion without Reborn counts");
        Kill(g, Summon(g.Player2, Mummy));
        Verify(!probe.IsPlayableByCardReq(g.Player1), "an enemy Reborn minion counts");
        Kill(g, Summon(g.Player1, Mummy));
        Verify(probe.IsPlayableByCardReq(g.Player1), "not playable after a friendly Reborn minion died");
        End(g); End(g);
        Verify(probe.IsPlayableByCardReq(g.Player1), "the death is forgotten after a turn (this game)");
    }

    private static void MinionDiedThisGame()
    {
        var g = Plain();
        var probe = Probe(PlayReq.REQ_MINION_DIED_THIS_GAME);
        Verify(!probe.IsPlayableByCardReq(g.Player1) && !probe.IsPlayableByCardReq(g.Player2), "playable before any minion died");
        Kill(g, Summon(g.Player2, Yeti));
        Verify(probe.IsPlayableByCardReq(g.Player1) && probe.IsPlayableByCardReq(g.Player2), "an enemy minion's death does not count for both players");
        End(g); End(g);
        Verify(probe.IsPlayableByCardReq(g.Player1), "the death is forgotten after a turn (this game)");
    }

    private static void CannotPlayThis()
    {
        var g = Plain();
        Verify(!Probe(PlayReq.REQ_CANNOT_PLAY_THIS).IsPlayableByCardReq(g.Player1), "a REQ_CANNOT_PLAY_THIS card is playable");
        var scroll = Add(g.Player1, "LOOT_104");
        Verify(Cards.FromId("LOOT_104").PlayRequirements.ContainsKey(PlayReq.REQ_CANNOT_PLAY_THIS), "fixture: Shifting Scroll lists REQ_CANNOT_PLAY_THIS");
        Verify(!g.Player1.Options().Any(t => t.Source == scroll), "Shifting Scroll is offered with 10 Mana");
    }

    // ------------------------------------------------------------------ M1-M3: the policy registry

    // A Dungeon Run fight through the run setup (DungeonRunSetup.Configure / ApplyAfterStart): the run player (player 1) goes
    // first, the boss is player 2 with Elder Brandlemar's Dampen Magic; both decks are Yetis.
    private static Game RunGame(string bossPower = DampenMagic, int seed = 7)
    {
        var yetis = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = yetis,
            BossHero = Cards.FromId("LOOTA_BOSS_35h"), BossHeroPowerId = bossPower, BossHealth = 30, BossDeck = yetis.ToList(),
            EncounterId = "proof", EncounterDeck = true,
        };
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        Verify(g.CurrentPlayer == g.Player1 && g.Player2.Hero.HeroPower.Card.Id == bossPower, "fixture: the run player acts first against " + bossPower);
        return g;
    }

    private static void ToBoss(Game g)
    {
        if (g.CurrentPlayer == g.Player1) End(g);
        g.Player2.BaseMana = 10; g.Player2.UsedMana = 0;
    }

    private static List<PlayerTask> Powers(Controller c) => c.Options().Where(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER).ToList();

    private static void EncounterBoss()
    {
        var run = RunGame();
        Verify(DungeonRunEncounters.IsEncounterBoss(run.Player2), "the boss (player 2) is not the encounter boss");
        Verify(!DungeonRunEncounters.IsEncounterBoss(run.Player1), "the run player is the encounter boss");
        var copy = run.CloneExact();
        Verify(DungeonRunEncounters.IsEncounterBoss(copy.Player2) && !DungeonRunEncounters.IsEncounterBoss(copy.Player1), "a clone loses the boss seat");
        var plain = Plain();
        Verify(!DungeonRunEncounters.IsEncounterBoss(plain.Player1) && !DungeonRunEncounters.IsEncounterBoss(plain.Player2), "a plain game has an encounter boss");
    }

    private static void BossWouldUseDefaults()
    {
        var g = RunGame();
        g.Player1.BaseMana = 10; g.Player1.UsedMana = 0;
        Verify(DungeonRunEncounters.BossWouldUse(EndTurnTask.Any(g.Player1)), "END_TURN declined");
        Verify(Powers(g.Player1).Count > 0 && Powers(g.Player1).All(DungeonRunEncounters.BossWouldUse), "a power with no policy (Fireblast) declined");
        ToBoss(g);
        var boss = g.Player2;
        Verify(Powers(boss).Count == 1 && DungeonRunEncounters.BossWouldUse(Powers(boss)[0]), "Dampen Magic declined with an empty Secret zone");
        Verify(boss.Options().Where(t => t.PlayerTaskType != PlayerTaskType.HERO_POWER).All(DungeonRunEncounters.BossWouldUse), "a non-hero-power task declined");
        DungeonRunEncounters.PutSecret(boss, Cards.FromId(Counterspell));
        Verify(Powers(boss).Count == 1 && !DungeonRunEncounters.BossWouldUse(Powers(boss)[0]), "Dampen Magic's policy keeps the press with Counterspell in play");
    }

    private static void PolicyLeavesCard()
    {
        var card = Cards.FromId(DampenMagic);
        Verify(card.PlayRequirements.Count == 0, "Dampen Magic has requirements: " + string.Join(",", card.PlayRequirements.Keys));
        Verify(card.PlayAvailabilityPredicate == null && card.SourceTargetingPredicate == null, "Dampen Magic carries a gate on its card");
        var entry = DungeonRunEncounters.Find(DampenMagic);
        Verify(entry.Worth != null && entry.WorthTarget == null, "Dampen Magic has no press policy");
    }

    // ------------------------------------------------------------------ D1-D4: Dampen Magic end to end

    private static List<string> Secrets(Controller c) => c.SecretZone.Select(s => s.Card.Id).ToList();

    private static void DampenMagicLegality()
    {
        var g = RunGame();
        ToBoss(g);
        var boss = g.Player2;
        Verify(g.Process(Powers(boss).Single()) && Secrets(boss).SequenceEqual(new[] { Counterspell }), "the first use did not put Counterspell");
        g.Player2.Hero.HeroPower.IsExhausted = false; boss.UsedMana = 0;
        Verify(Powers(boss).Count == 1, "not offered with Counterspell in play");
        Verify(g.Process(Powers(boss)[0]), "the use with Counterspell in play is refused");
        Verify(Secrets(boss).SequenceEqual(new[] { Counterspell }) && boss.Hero.HeroPower.IsExhausted && boss.UsedMana == 2,
            $"the second use: Secrets {string.Join(",", Secrets(boss))}, exhausted {boss.Hero.HeroPower.IsExhausted}, Mana used {boss.UsedMana}");

        var full = RunGame();
        ToBoss(full);
        foreach (string id in HunterSecrets) DungeonRunEncounters.PutSecret(full.Player2, Cards.FromId(id));
        Verify(full.Player2.SecretZone.IsFull, "fixture: the Secret zone is full");
        Verify(Powers(full.Player2).Count == 1, "not offered with a full Secret zone");
        Verify(full.Process(Powers(full.Player2)[0]) && Secrets(full.Player2).SequenceEqual(HunterSecrets), "the use with a full zone changed the zone");
    }

    private static void PlayerKeepsDampenMagic()
    {
        var g = RunGame();
        var player = g.Player1;
        new ReplaceHeroPower(Cards.FromId(DampenMagic)).Process(g, player, player.Hero, null);
        player.BaseMana = 10; player.UsedMana = 0;
        DungeonRunEncounters.PutSecret(player, Cards.FromId(Counterspell));
        Verify(Powers(player).Count == 1, "the run player is not offered Dampen Magic with Counterspell in play");
        // The pilot's own fair view (GoldenPilot's factory: the legacy view refuses a position with own Secrets).
        var view = new GoldenPilot(NpcCatalog.All[0]).Options.FairViewFactory(g, player.PlayerId, 71, DeckStyle.Tempo);
        Verify(view.Actions.Any(a => a.Type == PlayerTaskType.HERO_POWER), "the run player's fair view drops Dampen Magic (the policy is the boss's only)");
    }

    private static void BossViewDropsNoOp()
    {
        // The boss pilot's fair view (GoldenPilot's factory, which keeps the boss's own Secrets live; the legacy view, which
        // refuses a position with own Secrets, is checked where the boss has none).
        var pilot = new GoldenPilot(NpcCatalog.All[0]);
        IEnumerable<FairBotState> Views(Game game, bool legacy = false)
        {
            if (legacy) yield return FairBotState.Create(game, game.Player2.PlayerId, 71, DeckStyle.Tempo);
            yield return pilot.Options.FairViewFactory(game, game.Player2.PlayerId, 71, DeckStyle.Tempo);
        }
        bool Offers(FairBotState view, bool ordered) => (ordered ? view.OrderedActions : view.Actions).Any(a => a.Type == PlayerTaskType.HERO_POWER);

        var g = RunGame();
        ToBoss(g);
        foreach (var view in Views(g, legacy: true))
            Verify(Offers(view, false) && Offers(view, true), "the boss's fair view drops the press that puts Counterspell");
        DungeonRunEncounters.PutSecret(g.Player2, Cards.FromId(Counterspell));
        Verify(Powers(g.Player2).Count == 1, "the engine stopped offering the power with Counterspell in play");
        foreach (var view in Views(g))
        {
            Verify(!Offers(view, false) && !Offers(view, true), "the boss's fair view keeps the no-op press with Counterspell in play");
            Verify(view.Actions.Any(a => a.Type == PlayerTaskType.END_TURN), "the boss's fair view lost END_TURN");
        }

        var full = RunGame();
        ToBoss(full);
        foreach (string id in HunterSecrets) DungeonRunEncounters.PutSecret(full.Player2, Cards.FromId(id));
        foreach (var view in Views(full))
            Verify(!Offers(view, false), "the boss's fair view keeps the no-op press with a full Secret zone");

        // Outside a run match the same power on player 2 is not the encounter boss's: its fair view keeps every option.
        var plain = Plain();
        End(plain);
        new ReplaceHeroPower(Cards.FromId(DampenMagic)).Process(plain, plain.Player2, plain.Player2.Hero, null);
        plain.Player2.BaseMana = 10; plain.Player2.UsedMana = 0;
        DungeonRunEncounters.PutSecret(plain.Player2, Cards.FromId(Counterspell));
        Verify(Offers(pilot.Options.FairViewFactory(plain, plain.Player2.PlayerId, 71, DeckStyle.Tempo), false), "a plain game's player 2 lost the power in its fair view");
    }

    // The bosspilot's turn (GoldenPilot through BotDriver.Decide on the bosspilot budget, as hero-power-repeat G1-G3), every
    // decision played on the game, until the pilot ends its turn.
    private static void BossPilotDeclines()
    {
        var g = RunGame();
        ToBoss(g);
        var boss = g.Player2;
        DungeonRunEncounters.PutSecret(boss, Cards.FromId(Counterspell));
        var budget = new Budget(6000, 2000, 300, 6, 3, 100, 8, turnSearchSeconds: 6, turnWallSeconds: 8);
        var profile = NpcCatalog.All[0].WithBudget(budget);
        var pilot = new GoldenPilot(profile);
        int index = 0, decisions = 0;
        var line = new List<string>();
        while (g.CurrentPlayer == boss && g.State != State.COMPLETE)
        {
            Verify(++decisions <= 30, "no END_TURN after 30 decisions: " + string.Join(" ", line.TakeLast(6)));
            var (task, trace) = BotDriver.Decide(g, boss.PlayerId, DeckStyle.Tempo,
                st => pilot.DecidePilot(st, new GoldenContext(g.Turn, index, unchecked(997 * g.Turn + index * 31), profile)), ref index, pilot.Options);
            Verify(trace?.Kind != "fallback", "the search fell back: " + trace?.FallbackReason);
            Verify(!(task is HeroPowerTask), "the boss pressed Dampen Magic with Counterspell in play: " + string.Join(" ", line));
            line.Add(task.ToString());
            if (task.PlayerTaskType == PlayerTaskType.END_TURN)
                Verify(Powers(boss).Count == 1, "the engine stopped offering Dampen Magic before the boss's END_TURN");
            Verify(g.Process(task), "the engine refused " + task);
        }
        Verify(Secrets(boss).SequenceEqual(new[] { Counterspell }), "the boss's Secrets changed: " + string.Join(",", Secrets(boss)));
    }
}
