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
// engine offers a free power again after every use, also a use that changes nothing (E1-E3).
internal static class HeroPowerRepeatProof
{
    private const string Ogre = "CS2_200", Coldarra = "AT_008", MountainGiant = "EX1_105";
    private static readonly List<string> Failures = new();

    [GroupProof("hero-power-repeat")]
    internal static void Run()
    {
        Failures.Clear();
        Case("E1 Light's Will is offered with no minion in play and with only undamaged minions (retail: no requirement)", OfferedWithNothingToHeal);
        Case("E2 under Coldarra Drake the engine offers Light's Will again after each use, also when it heals nothing", ColdarraRepeatsLightsWill);
        Case("E3 under Coldarra Drake the engine offers Evolvomancy again after each reroll of a 12-Cost minion", ColdarraRepeatsEvolvomancy);
        if (Failures.Count != 0)
            throw new Exception($"Hero power repeat: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS hero power repeat: the engine offers Light's Will and Evolvomancy whenever retail does, also repeated under Coldarra Drake");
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
        Summon(g.Player1, Coldarra);
        Summon(g.Player2, MountainGiant);
        for (int i = 1; i <= 10; i++)
        {
            var target = g.Player2.BoardZone.Single();
            var power = Powers(g.Player1).FirstOrDefault(t => t.Target?.Id == target.Id);
            Verify(power != null, $"use {i}: not offered on the enemy {target.Card.Id}");
            Verify(g.Process(power), $"use {i}: refused");
            var after = g.Player2.BoardZone.Single();
            Verify(after.Card.Cost == 12, $"use {i}: became {after.Card.Id} ({after.Card.Cost}), not a 12-Cost minion");
        }
        Verify(!g.Player1.Hero.HeroPower.IsExhausted, "the power is spent after 10 uses");
    }
}
