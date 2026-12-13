using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.SimpleTasks;
using static Core2026Proof;

// Owner 2026-12-06 (the retail Dalaran Heist close-out answers): fatigue damage never triggers Lifesteal (all games), and a trigger
// chain that does not end on its own is cut (a SoloStone rule, not a rulebook one: Game.MaxTriggerChainDepth / MaxTriggerChainTasks).
// TC1 the review's repro: a hero with Lifesteal (its weapon's) and Soup Vendor (TRL_570, "Whenever you restore 3 or more Health to
//     your hero, draw a card") on an empty deck; each fatigue hit hurts and heals nothing, so Soup Vendor draws nothing and the chain
//     ends (before the fix, a stack overflow); the hero's Lifesteal still heals from any other damage it deals, and that heal's draw
//     takes fatigue that again heals nothing.
// TC2 a chain that recurses through nested drains (each task queues itself in a new event and drains it) resolves exactly
//     MaxTriggerChainDepth levels, is cut once, and the game goes on; a chain that loops in one drain (each task queues the next)
//     resolves exactly MaxTriggerChainTasks tasks; an ordinary chain is never marked.
internal static class TriggerChainGuardProof
{
    private const string Yeti = "CS2_182", SoupVendor = "TRL_570", Axe = "CS2_106";

    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, message);

    private static Game NewGame()
    {
        var g = new Game(new GameConfig
        {
            RandomSeed = 3, StartPlayer = 1, Shuffle = false, SkipMulligan = true, History = true, Logging = false,
            Player1HeroClass = CardClass.WARRIOR, Player2HeroClass = CardClass.WARRIOR,
            Player1Deck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList(), Player2Deck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList(),
            FormatType = FormatType.FT_WILD,
        });
        g.StartGame();
        Check(g.CurrentPlayer == g.Player1 && g.State == State.RUNNING, "fixture: player 1's turn");
        return g;
    }

    [GroupProof("trigger-chain-guard")]
    internal static void Run()
    {
        // TC1
        {
            var g = NewGame();
            var p = g.Player1;
            foreach (var card in p.DeckZone.ToArray()) p.SetasideZone.Add(p.DeckZone.Remove(card));
            var axe = (Weapon)Entity.FromCard(p, Cards.FromId(Axe));
            p.Hero.AddWeapon(axe);
            axe[GameTag.LIFESTEAL] = 1;
            Check(p.Hero.HasLifeSteal, "fixture: the hero has its weapon's Lifesteal");
            Summon(p, SoupVendor);
            p.Hero.Damage = 10;
            int hand = p.HandZone.Count;
            for (int k = 1; k <= 4; k++) Generic.Draw(p);
            Check(p.Hero.Fatigue == 4 && p.Hero.Damage == 10 + 1 + 2 + 3 + 4 && p.HandZone.Count == hand && g.State == State.RUNNING && !g.TriggerChainCut,
                "TC1 fatigue: fatigue " + p.Hero.Fatigue + ", damage " + p.Hero.Damage + ", hand " + hand + " -> " + p.HandZone.Count + ", cut " + g.TriggerChainCut);
            // Lifesteal from other damage still heals: 3 to the enemy hero heals 3, Soup Vendor draws, the draw takes fatigue 5.
            int damage = p.Hero.Damage, enemy = p.Opponent.Hero.Damage;
            Generic.DamageCharFunc(p.Hero, p.Opponent.Hero, 3, false);
            g.ProcessTasks();
            Check(p.Opponent.Hero.Damage == enemy + 3 && p.Hero.Fatigue == 5 && p.Hero.Damage == damage - 3 + 5 && g.State == State.RUNNING && !g.TriggerChainCut,
                "TC1 Lifesteal: enemy " + enemy + " -> " + p.Opponent.Hero.Damage + ", fatigue " + p.Hero.Fatigue + ", damage " + damage + " -> " + p.Hero.Damage);
            Console.WriteLine("PASS TC1 fatigue heals no Lifesteal hero (Soup Vendor draws nothing); other Lifesteal damage still heals");
        }
        // TC2 nested: each run queues itself in a new event and drains it.
        {
            var g = NewGame();
            int runs = 0;
            CustomTask recurse = null;
            recurse = new CustomTask((game, c, s, t, stack) =>
            {
                runs++;
                game.TaskQueue.StartEvent();
                game.TaskQueue.Enqueue(recurse, c, s, null);
                game.ProcessTasks();
                game.TaskQueue.EndEvent();
            });
            g.TaskQueue.Enqueue(recurse, g.Player1, g.Player1.Hero, null);
            g.ProcessTasks();
            Check(runs == Game.MaxTriggerChainDepth && g.TriggerChainCut && g.State == State.RUNNING && g.TaskQueue.IsEmpty,
                "TC2 nested: " + runs + " runs (limit " + Game.MaxTriggerChainDepth + "), cut " + g.TriggerChainCut + ", " + g.State);
            Check(g.Process(SabberStoneCore.Tasks.PlayerTasks.EndTurnTask.Any(g.Player1)) && g.CurrentPlayer == g.Player2, "TC2 nested: the game goes on");
            Console.WriteLine("PASS TC2 a chain recursing through nested drains is cut at depth " + Game.MaxTriggerChainDepth + " and the game goes on");
        }
        // TC2 flat: each run queues the next in the same drain.
        {
            var g = NewGame();
            int runs = 0;
            CustomTask loop = null;
            loop = new CustomTask((game, c, s, t, stack) => { runs++; game.TaskQueue.Enqueue(loop, c, s, null); });
            g.TaskQueue.Enqueue(loop, g.Player1, g.Player1.Hero, null);
            g.ProcessTasks();
            Check(runs == Game.MaxTriggerChainTasks && g.TriggerChainCut && g.State == State.RUNNING && g.TaskQueue.IsEmpty,
                "TC2 flat: " + runs + " runs (limit " + Game.MaxTriggerChainTasks + "), cut " + g.TriggerChainCut);
            Check(g.Process(SabberStoneCore.Tasks.PlayerTasks.EndTurnTask.Any(g.Player1)) && g.CurrentPlayer == g.Player2, "TC2 flat: the game goes on");
            Console.WriteLine("PASS TC2 a chain looping in one drain is cut at " + Game.MaxTriggerChainTasks + " tasks and the game goes on");
        }
        // An ordinary game's chains are never cut: a turn of plays and attacks.
        {
            var g = NewGame();
            Play(g, g.Player1, SoupVendor);
            End(g);
            End(g);
            Check(!g.TriggerChainCut && g.State == State.RUNNING, "TC2 ordinary: cut");
        }
        Console.WriteLine("PASS Trigger chains: fatigue never lifesteals; endless chains are cut (depth " + Game.MaxTriggerChainDepth + ", tasks " + Game.MaxTriggerChainTasks + ")");
    }
}
