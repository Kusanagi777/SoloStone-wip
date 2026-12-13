using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using static Core2026Proof;

// Retail lets a Hero Power be used whenever its own text allows: Light's Will (LOOTA_BOSS_10p, 0 Mana, "Restore 2 Health to all
// minions.", https://hearthstone.wiki.gg/wiki/Light%27s_Will) lists no requirement, and Coldarra Drake (AT_008, "You can use
// your Hero Power any number of times.", https://hearthstone.wiki.gg/wiki/Coldarra_Drake) puts no bound on the uses. So the
// engine offers a free power again after every use, also a use that changes nothing (E1-E3). Stopping a pilot from pressing
// such a power without end is the pilot's job, not a game rule: GoldenPilot's hero power loop guard (G1-G4) ends the boss's turn
// on the two loops the bosspilot met, Light's Will on full-Health minions and Evolvomancy rerolling a 12-Cost minion (w2
// seeds07-19000 game 6), while the real game still offers the power. Evolvomancy aims at a friendly minion only (its 36393 play
// requirements), so the 12-Cost Mountain Giant it rerolls is the boss's own.
internal static class HeroPowerRepeatProof
{
    private const int Runaway = 60;           // decisions in one turn past which the pilot counts as looping
    private const string Ogre = "CS2_200", Coldarra = "AT_008", MountainGiant = "EX1_105";
    private static readonly List<string> Failures = new();

    [GroupProof("hero-power-repeat")]
    internal static void Run()
    {
        Failures.Clear();
        Case("E1 Light's Will is offered with no minion in play and with only undamaged minions (retail: no requirement)", OfferedWithNothingToHeal);
        Case("E2 under Coldarra Drake the engine offers Light's Will again after each use, also when it heals nothing", ColdarraRepeatsLightsWill);
        Case("E3 under Coldarra Drake the engine offers Evolvomancy again after each reroll of a 12-Cost minion", ColdarraRepeatsEvolvomancy);
        Case("G1 the pilot's turn ends under Coldarra with Light's Will and nothing to heal; the power stays offered", () => PilotTurn("LOOTA_BOSS_10p", damaged: 0, legacy: false));
        Case("G2 the pilot's turn ends under Coldarra with Light's Will and a 5-damage minion, healed; the power stays offered", () => PilotTurn("LOOTA_BOSS_10p", damaged: 5, legacy: false));
        Case("G3 the pilot's turn ends under Coldarra with Evolvomancy and its own Mountain Giant; the power stays offered while Coldarra stays", () => PilotTurn("LOOTA_BOSS_06p", damaged: 0, legacy: true));
        Case("G4 the guard's rule: no repeat whose simulated result changes nothing, at most the cap per turn, never the first use", GuardRule);
        if (Failures.Count != 0)
            throw new Exception($"Hero power repeat: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine($"PASS hero power repeat: the engine offers Light's Will and Evolvomancy whenever retail does, also repeated under Coldarra Drake; the pilot does not repeat a use that changes nothing and stops after {GoldenPilot.HeroPowerUsesPerTurn} uses in a turn");
    }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.Message}"); }
    }

    private static void Verify(bool condition, string message) => Core2026Proof.Check(condition, message);

    // P1 is the boss, to act on turn 1 with 10 Mana and an empty hand, its power replaced by the boss power. legacy: the frozen
    // Wild lists every Dungeon Run match plays with (GameConfig.RunPoolsLegacy), which hold 12-Cost minions.
    private static Game Fixture(string power, bool legacy, int seed = 7)
    {
        var g = new Game(new GameConfig { RandomSeed = seed, StartPlayer = 1, Shuffle = false, SkipMulligan = true, History = false, RunPoolsLegacy = legacy,
            Logging = false, FormatType = FormatType.FT_WILD, Player1HeroClass = CardClass.PRIEST, Player2HeroClass = CardClass.ROGUE,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList() });
        g.StartGame();
        foreach (var p in new[] { g.Player1, g.Player2 })
        {
            foreach (var c in p.HandZone.ToArray()) p.SetasideZone.Add(p.HandZone.Remove(c));
            p.BaseMana = 10;
        }
        new ReplaceHeroPower(Cards.FromId(power)).Process(g, g.Player1, g.Player1.Hero, null);
        Verify(g.CurrentPlayer == g.Player1 && g.Player1.Hero.HeroPower.Card.Id == power && !g.Player1.Hero.HeroPower.IsExhausted, "the boss holds a ready " + power);
        return g;
    }

    private static List<PlayerTask> Powers(Controller p) => p.Options().Where(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER).ToList();

    private static void OfferedWithNothingToHeal()
    {
        var empty = Fixture("LOOTA_BOSS_10p", false);
        Verify(Powers(empty.Player1).Count == 1, "not offered with no minion in play");
        var whole = Fixture("LOOTA_BOSS_10p", false);
        Summon(whole.Player1, Ogre); Summon(whole.Player2, Ogre);
        Verify(Powers(whole.Player1).Count == 1, "not offered with two undamaged minions");
        Verify(whole.Process(Powers(whole.Player1)[0]), "the use is refused");
        Verify(whole.Player1.Hero.HeroPower.IsExhausted && whole.Player1.BoardZone[0].Damage == 0, "the use did not spend the power");
    }

    private static void ColdarraRepeatsLightsWill()
    {
        var g = Fixture("LOOTA_BOSS_10p", false);
        Summon(g.Player1, Coldarra);
        var hurt = Summon(g.Player2, Ogre); hurt.Damage = 5;
        for (int i = 1; i <= 20; i++)
        {
            var power = Powers(g.Player1);
            Verify(power.Count == 1, $"use {i}: not offered (Ogre damage {hurt.Damage})");
            Verify(g.Process(power[0]), $"use {i}: refused");
        }
        Verify(hurt.Damage == 0 && !g.Player1.Hero.HeroPower.IsExhausted && g.Player1.HeroPowerActivationsThisTurn == 20,
            $"20 uses: Ogre damage {hurt.Damage}, exhausted {g.Player1.Hero.HeroPower.IsExhausted}, activations {g.Player1.HeroPowerActivationsThisTurn}");
    }

    private static void ColdarraRepeatsEvolvomancy()
    {
        var g = Fixture("LOOTA_BOSS_06p", true);
        var drake = Summon(g.Player1, Coldarra);
        Summon(g.Player1, MountainGiant);
        for (int i = 1; i <= 10; i++)
        {
            var target = g.Player1.BoardZone.Single(m => m != drake);
            var power = Powers(g.Player1).FirstOrDefault(t => t.Target?.Id == target.Id);
            Verify(power != null, $"use {i}: not offered on its own {target.Card.Id}");
            Verify(g.Process(power), $"use {i}: refused");
            var after = g.Player1.BoardZone.Single(m => m != drake);
            Verify(after.Card.Cost == 12, $"use {i}: became {after.Card.Id} ({after.Card.Cost}), not a 12-Cost minion");
        }
        Verify(!g.Player1.Hero.HeroPower.IsExhausted, "the power is spent after 10 uses");
    }

    // The bosspilot's turn: GoldenPilot through BotDriver.Decide on the bosspilot budget (c-bosspilot-encounter's testBudget),
    // every decision played on the game, until the pilot ends its turn.
    private static void PilotTurn(string power, int damaged, bool legacy)
    {
        var g = Fixture(power, legacy);
        var boss = g.Player1;
        Summon(boss, Coldarra);
        var own = Summon(boss, Ogre); own.Damage = damaged;
        // Evolvomancy (legacy) rerolls the boss's own Mountain Giant; Light's Will faces an enemy Ogre.
        Summon(legacy ? boss : g.Player2, legacy ? MountainGiant : Ogre);
        var budget = new Budget(6000, 2000, 300, 6, 3, 100, 8, turnSearchSeconds: 6, turnWallSeconds: 8);
        var profile = NpcCatalog.All[0].WithBudget(budget);
        var pilot = new GoldenPilot(profile);
        int index = 0, decisions = 0, uses = 0;
        var line = new List<string>();
        while (g.CurrentPlayer == boss && g.State != State.COMPLETE)
        {
            Verify(++decisions <= Runaway, $"no END_TURN after {Runaway} decisions ({uses} power uses): " + string.Join(" ", line.TakeLast(6)));
            var (task, trace) = BotDriver.Decide(g, boss.PlayerId, DeckStyle.Tempo,
                st => pilot.DecidePilot(st, new GoldenContext(g.Turn, index, unchecked(997 * g.Turn + index * 31), profile)), ref index, pilot.Options);
            Verify(trace?.Kind != "fallback", "the search fell back: " + trace?.FallbackReason);
            if (task is HeroPowerTask) uses++;
            line.Add(task.ToString());
            // Before the pilot's END_TURN the real game still offers the power: the guard is the pilot's, not the engine's. (An
            // Evolvomancy the pilot spent on its own Coldarra Drake ends the repeats by the engine's rule: once per turn again.)
            if (task.PlayerTaskType == PlayerTaskType.END_TURN && boss.BoardZone.Any(m => m.Card.Id == Coldarra))
                Verify(Powers(boss).Count > 0 && !boss.Hero.HeroPower.IsExhausted, "the engine stopped offering the power after " + uses + " uses");
            Verify(g.Process(task), "the engine refused " + task);
        }
        Verify(uses <= GoldenPilot.HeroPowerUsesPerTurn, $"{uses} power uses in one turn (cap {GoldenPilot.HeroPowerUsesPerTurn})");
        if (damaged > 0) Verify(uses > 0 && own.Damage == 0, $"the damaged Ogre was not healed: {uses} uses, damage {own.Damage}");
    }

    // The guard reads the real game and rests the power in the pilot's own fair view only: never before the first use of a turn,
    // after a use when no use now changes the public state, and after HeroPowerUsesPerTurn uses; a new turn starts over.
    private static void GuardRule()
    {
        var pilot = new GoldenPilot(NpcCatalog.All[0]);
        FairBotState View(Game game) => pilot.Options.FairViewFactory(game, game.Player1.PlayerId, 71, DeckStyle.Tempo);
        bool Offers(FairBotState view) => view.Actions.Any(a => a.Type == PlayerTaskType.HERO_POWER);

        var idle = Fixture("LOOTA_BOSS_10p", false);
        Summon(idle.Player1, Coldarra); Summon(idle.Player2, Ogre);
        Verify(Offers(View(idle)), "the first use of a turn is guarded (nothing to heal, no use yet)");
        Verify(idle.Process(Powers(idle.Player1)[0]), "first use refused");
        Verify(Powers(idle.Player1).Count == 1, "the engine stopped offering the power after a use that healed nothing");
        Verify(!Offers(View(idle)), "a repeat that heals nothing is in the pilot's view");

        var hurt = Fixture("LOOTA_BOSS_10p", false);
        Summon(hurt.Player1, Coldarra); var ogre = Summon(hurt.Player2, Ogre); ogre.Damage = 5;
        Verify(hurt.Process(Powers(hurt.Player1)[0]), "heal refused");
        Verify(Offers(View(hurt)), "a repeat that still heals (3 damage left) is not in the pilot's view");

        var cap = Fixture("LOOTA_BOSS_06p", true);
        var capDrake = Summon(cap.Player1, Coldarra); Summon(cap.Player1, MountainGiant);
        for (int i = 1; i <= GoldenPilot.HeroPowerUsesPerTurn; i++)
        {
            Verify(Offers(View(cap)), $"before use {i} the reroll is not in the pilot's view");
            var target = cap.Player1.BoardZone.Single(m => m != capDrake);
            Verify(cap.Process(Powers(cap.Player1).First(t => t.Target?.Id == target.Id)), $"use {i} refused");
        }
        Verify(Powers(cap.Player1).Count > 0, $"the engine stopped offering the power after {GoldenPilot.HeroPowerUsesPerTurn} uses");
        Verify(!Offers(View(cap)), $"after {GoldenPilot.HeroPowerUsesPerTurn} uses the power is still in the pilot's view");
        End(cap); End(cap);
        Verify(Offers(View(cap)), "the cap outlived the turn");
    }
}
