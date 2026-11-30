// A stacking OngoingEnchant raised (Count++) but not yet applied by the next aura update must survive every game copy.
// Frothing Berserker (EX1_604) gets its second +1 from Runed Orb's damage while the Orb is suspended on its Discover;
// CloneExact, CloneForSimulation and a snapshot reload taken at that decision must all end at 4 Attack, like the original.
using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Decisions;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

static class P
{
    static int _fail;

    static void Check(string what, bool ok, string detail = "")
    {
        Console.WriteLine((ok ? "  PASS " : "  FAIL ") + what + (detail.Length > 0 ? " (" + detail + ")" : ""));
        if (!ok) _fail++;
    }

    static Minion Summon(Controller c, string id)
    {
        var m = (Minion)Entity.FromCard(c, Cards.FromId(id));
        Generic.SummonBlock(c.Game, m, -1, c.Hero);
        return m;
    }

    static void Play(Game g, string id, IPlayable target)
    {
        var c = g.Player1;
        var e = Entity.FromCard(c, Cards.FromId(id));
        Generic.AddHandPhase(c, e);
        c.BaseMana = 10; c.UsedMana = 0; c.OverloadLocked = 0;
        Check("play " + id, g.Process(PlayCardTask.Any(c, e, target)));
    }

    static void AnswerFirst(string name, Game g)
    {
        var ds = g.GetPendingDecisions();
        if (ds.Count == 0) { Check(name + " has a pending decision", false); return; }
        var d = ds[0];
        bool ok = g.TryAnswer(new DecisionAnswer(d.Id, d.ControllerId, new List<int> { d.Options[0].OptionId }), out var err);
        Check(name + " answers the first option", ok, ok ? "" : err?.ToString() ?? "");
    }

    static int Main()
    {
        var cfg = new GameConfig
        {
            StartPlayer = 1, Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.WARRIOR,
            FillDecks = true, FillDecksPredictably = true, Shuffle = false, SkipMulligan = true,
            RandomSeed = 3, Logging = false, History = false,
        };
        var g = new Game(cfg);
        g.StartGame();
        foreach (var c in new[] { g.Player1, g.Player2 }) while (c.HandZone.Count > 0) c.HandZone.Remove(c.HandZone[0]);

        var frothing = Summon(g.Player1, "EX1_604");
        for (int i = 0; i < 3; i++) Summon(g.Player1, "CS2_231");
        Summon(g.Player2, "CS2_182");
        var crocolisk = Summon(g.Player2, "CS2_120");
        var snapjaw = Summon(g.Player2, "CS2_119");

        Play(g, "CS2_008", snapjaw);
        Check("Moonfire resolved: Frothing at 3 Attack", frothing.AttackDamage == 3, "attack=" + frothing.AttackDamage);

        Play(g, "CORE_BAR_541", crocolisk);
        Check("Runed Orb suspended on its Discover", g.GetPendingDecisions().Count == 1);
        Check("Frothing's second +1 is still pending", frothing.AttackDamage == 3, "attack=" + frothing.AttackDamage);

        var games = new List<(string, Game)>
        {
            ("original", g),
            ("CloneExact", g.CloneExact()),
            ("CloneForSimulation", g.CloneForSimulation(7)),
            ("LoadSnapshot", Game.LoadSnapshot(g.SaveSnapshot())),
        };
        foreach (var (name, game) in games)
        {
            AnswerFirst(name, game);
            int attack = game.Player1.BoardZone[0].AttackDamage;
            Check(name + ": Frothing ends at 4 Attack", game.Player1.BoardZone[0].Card.Id == "EX1_604" && attack == 4, "attack=" + attack);
        }

        Console.WriteLine(_fail == 0 ? "ongoing-clone: ALL PASS" : "ongoing-clone: " + _fail + " FAIL");
        return _fail == 0 ? 0 : 1;
    }
}
