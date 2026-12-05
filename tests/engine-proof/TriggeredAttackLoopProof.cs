using System.Diagnostics;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using static Core2026Proof;

// A triggered attack (AttackTask) resolves inside the damage event that triggered it, so a trigger that feeds its own attack
// recurses on the C# stack. Barricade Basher (DINO_400: "Whenever you gain Armor, gain +2/+2 and attack a random enemy
// minion") with Armorsmith (EX1_402: "Whenever a friendly minion takes damage, gain 1 Armor") against a defender that cannot
// die (Commanding Shout, NEW1_036) never ends: each loop the Basher nets +1 Health, and the bosspilot's lethal search overflowed
// the stack on it (w6 enc22-seeds-a, ulda_65_thrud against warrior_plated, turn 16; the line Shout, Witchy Lackey, Vendetta).
// Retail has no stop for a loop inside one action either; the engine ends it in a draw after Game.MaxTriggeredAttackDepth
// nested triggered attacks, the same engine choice as the cleanup cycle budget (CleanupCycleBudgetProof). The cap is a stack
// guard, so it also cuts a FINITE chain that would nest deeper than 32: that game now ends in a draw where it resolved before
// (and in retail). F4 pins that reach and its boundary; finite chains of up to 32 nested attacks are unchanged.
// A triggered attack whose attacker or defender cannot fight (out of play, mortally wounded, pending destroy) is skipped before
// the depth limit is checked, as retail skips it (CombatRules.CanFight; TriggeredAttackMortalProof): F1, F2 and F4 pin that.
internal static class TriggeredAttackLoopProof
{
    private const int Cap = 32;               // the pinned value of Game.MaxTriggeredAttackDepth (F4's boundary depends on it)
    private const int Runaway = 200;          // declarations past which a chain counts as unbounded (the cap is far below)
    private const long AllocationLimit = 64L << 20;
    private static readonly List<string> Failures = new();

    [GroupProof("triggered-attack-loop")]
    internal static void Run()
    {
        Failures.Clear();
        Case("L1 Basher + Armorsmith vs Lackey under Shout", () => Loop(TwoBoards.Minimal, defender: "DAL_615", smiths: 1));
        Case("L2 the enc22 turn-16 board (Alley Armorsmith, Axe Flinger) vs Lackey under Shout", () => Loop(TwoBoards.Enc22, defender: "DAL_615", smiths: 1));
        Case("L3 Basher + Armorsmith vs River Crocolisk under Shout", () => Loop(TwoBoards.Minimal, defender: "CS2_120", smiths: 1));
        Case("L4 two Armorsmiths vs Lackey under Shout (two queued tasks per level)", () => Loop(TwoBoards.Minimal, defender: "DAL_615", smiths: 2));
        Case("F1 finite chain: one Armorsmith vs Ironfur Grizzly under Shout", FiniteOneSmith);
        Case("F2 two Armorsmiths vs Ironfur Grizzly under Shout: a rescue each loop, so it ends in the draw", TwoSmithsLoop);
        Case("F3 single triggered attack on a Yeti", SingleAttack);
        Case("F4 a deep finite chain: a Basher with 29 or 30 Health resolves, with 31 or 40 Health it ends in a draw", DeepFiniteChain);
        if (Failures.Count != 0)
            throw new Exception($"Triggered attack loop: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine($"PASS triggered attack loop: Barricade Basher/Armorsmith loops end in a draw after {Cap} nested triggered attacks on a 1 MB stack, in bounded memory; finite chains of up to {Cap} unchanged, deeper ones end in the draw; a doomed Basher's attack is skipped");
    }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.GetType().Name}: {e.Message}"); }
    }

    private static void Verify(bool condition, string message) => Core2026Proof.Check(condition, message);

    private enum TwoBoards { Minimal, Enc22 }

    private sealed class RunawayChain : Exception { internal RunawayChain() : base("triggered attacks nest without bound") { } }

    private sealed class Setup
    {
        internal Game G;
        internal Minion Basher, Hit, Defender;
        internal readonly List<string> Declared = new();
        internal readonly List<string> Diagnostics = new();
        internal long Allocated;
        internal Exception Error;
    }

    private static int Depth(Game g) => g.TriggeredAttackDepth;

    // P1 (the warrior) holds the Basher and its Armor sources; P2 (the boss) summons the defender, casts Commanding Shout and
    // then Vendetta (DAL_716) on the hit minion, all on P2's turn as in the boss's search.
    private static Setup Build(TwoBoards board, string defender, int smiths, bool hitSmith)
    {
        var s = new Setup { G = HistoryFactsProof.Fixture() };
        var g = s.G; var p1 = g.Player1; var p2 = g.Player2;
        End(g);
        Verify(g.CurrentPlayer == p2, "the boss is to act");
        Minion smith = null;
        if (board == TwoBoards.Enc22)
        {
            // ulda_65_thrud vs warrior_plated, turn 16: the player's board, left to right.
            s.Hit = Summon(p1, "UNG_809t1");
            s.Basher = Summon(p1, "DINO_400");
            Summon(p1, "CFM_643"); Summon(p1, "CFM_756"); Summon(p1, "BRM_016"); Summon(p1, "OG_218");
            smith = Summon(p1, "EX1_402");
            p1.Hero.Damage = 1; p1.Hero.Armor = 24;
        }
        else
        {
            s.Basher = Summon(p1, "DINO_400");
            for (int i = 0; i < smiths; i++) smith = Summon(p1, "EX1_402");
            s.Hit = hitSmith ? smith : Summon(p1, "UNG_809t1");
        }
        s.Defender = Summon(p2, defender);
        Play(g, p2, "NEW1_036");
        g.CycleBudgetExhaustedDiagnostic = s.Diagnostics.Add;
        g.TriggerManager.AttackTrigger += sender =>
        {
            if (sender is Minion m && m.Card.Id == "DINO_400")
                s.Declared.Add($"{m.AttackDamage}/{m.Health}{(m.ToBeDestroyed ? " doomed" : "")}{(m.Zone?.Type == Zone.PLAY ? "" : " " + m.Zone?.Type)}");
            if (s.Declared.Count > Runaway) throw new RunawayChain();
        };
        return s;
    }

    // Vendetta on the hit minion, on a thread with the given stack, so that an unbounded chain fails this proof instead of
    // overflowing the process (the marker exception stops it long before a 16 MB stack runs out).
    private static void Vendetta(Setup s, int stack)
    {
        var p2 = s.G.Player2;
        var thread = new Thread(() =>
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            try { Play(s.G, p2, "DAL_716", s.Hit); }
            catch (Exception e) { s.Error = e; }
            s.Allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        }, stack);
        thread.Start();
        thread.Join();
    }

    private static void Loop(TwoBoards board, string defender, int smiths)
    {
        var s = Build(board, defender, smiths, hitSmith: false);
        Vendetta(s, 16 << 20);
        Verify(s.Error == null, $"the play resolves, got {s.Error?.GetType().Name}: {s.Error?.Message} after {s.Declared.Count} Basher attacks");
        var g = s.G;
        Verify(Game.MaxTriggeredAttackDepth == Cap, $"Game.MaxTriggeredAttackDepth is {Cap}, got {Game.MaxTriggeredAttackDepth}");
        Verify(g.State == State.COMPLETE && g.Player1.PlayState == PlayState.TIED && g.Player2.PlayState == PlayState.TIED,
            $"the loop ends the game in a draw, got state={g.State} p1={g.Player1.PlayState} p2={g.Player2.PlayState}");
        Verify(g.CycleBudgetExhausted && s.Diagnostics.Count == 1 && s.Diagnostics[0] == $"Triggered attack depth limit={Cap}",
            $"one depth-limit diagnostic, got [{string.Join("|", s.Diagnostics)}]");
        Verify(s.Declared.Count == Cap, $"{Cap} nested Basher attacks before the stop, got {s.Declared.Count}");
        Verify(s.Declared.All(d => !d.Contains(' ')), $"every Basher attack is made in play and alive: {string.Join(", ", s.Declared)}");
        Verify(s.Defender.Zone?.Type == Zone.PLAY && s.Defender.Health == 1, $"the defender is held at 1 Health, got {s.Defender.Health} in {s.Defender.Zone?.Type}");
        Verify(s.Basher.Zone?.Type == Zone.PLAY, $"the Basher is in play, got {s.Basher.Zone?.Type}");
        Verify(Depth(g) == 0, $"the nesting count is back to 0, got {Depth(g)}");
        Verify(s.Allocated < AllocationLimit, $"the stopped loop allocates under {AllocationLimit >> 20} MB, got {s.Allocated >> 20} MB");
        int buffs = s.Basher.AttackDamage;
        // One Armor per Armorsmith per hit: the Vendetta hit, then the defender's 1 damage back for each of the Cap attacks.
        if (smiths == 1 && board == TwoBoards.Minimal && defender == "DAL_615")
            Verify(s.Basher.AttackDamage == 4 + 2 * (Cap + 1) && s.Basher.Health == 3 + 2 * (Cap + 1) - Cap && g.Player1.Hero.Armor == Cap + 1,
                $"Basher {4 + 2 * (Cap + 1)}/{3 + 2 * (Cap + 1) - Cap} with {Cap + 1} Armor, got {s.Basher.AttackDamage}/{s.Basher.Health} with {g.Player1.Hero.Armor}");

        // The same loop on a 1 MB stack (Windows, mono and ThreadPool threads) also ends in the draw.
        var small = Build(board, defender, smiths, hitSmith: false);
        Vendetta(small, 1 << 20);
        Verify(small.Error == null && small.G.State == State.COMPLETE && small.Declared.Count == Cap
            && small.Basher.AttackDamage == buffs && small.Basher.Health == s.Basher.Health,
            $"on a 1 MB stack: the same draw, got error={small.Error?.Message} state={small.G.State} attacks={small.Declared.Count}");
    }

    // One Armorsmith hit by Vendetta, Ironfur Grizzly (3/3) under Shout: the Basher nets -1 Health per attack and the chain is
    // finite. Its +2/+2 lifts it from 0 Health before the death check (10/0 then 12/2) and the rescued Basher attacks again
    // (retail: "brought back from 0 or less Health by healing or Health buffs"). Its last trigger finds it at 16/0, mortally
    // wounded, and that attack is skipped (the Mass Hysteria note: "When a minion that is next in queue to attack has 0 or less
    // Health, its attack gets skipped"); the engine used to declare it and cancel it ("16/0 doomed").
    private static void FiniteOneSmith()
    {
        var s = Build(TwoBoards.Minimal, "CS2_125", smiths: 1, hitSmith: true);
        Vendetta(s, 16 << 20);
        var g = s.G;
        Verify(s.Error == null, $"the play resolves, got {s.Error?.Message}");
        Verify(string.Join(", ", s.Declared) == "6/5, 8/4, 10/3, 12/2, 14/1",
            $"Basher attacks, got {string.Join(", ", s.Declared)}");
        Verify(g.State == State.RUNNING && !g.CycleBudgetExhausted && s.Diagnostics.Count == 0, $"the game goes on, got {g.State}");
        Verify(s.Basher.Zone?.Type == Zone.GRAVEYARD && g.Player1.Hero.Armor == 6 && s.Defender.Health == 1,
            $"the Basher dies, 6 Armor, the Grizzly at 1: got {s.Basher.Zone?.Type} {g.Player1.Hero.Armor} {s.Defender.Health}");
        Verify(s.Basher.AttackDamage == 16 && s.Basher.Health == 0, $"the Basher dies at 16/0, got {s.Basher.AttackDamage}/{s.Basher.Health}");
        Verify(Depth(g) == 0, $"the nesting count is back to 0, got {Depth(g)}");
    }

    // Two Armorsmiths, one hit: two Basher tasks (+2/+2 and an attack) per hit, each hit 3 damage for +4/+4. The first task
    // of a level attacks; when its chain leaves the Basher mortally wounded, the second task's +2/+2 rescues it and it attacks
    // again (retail Rule 1c: "Death is not checked during standard resolution of Events"; a mortally wounded minion "can be
    // brought back from 0 or less Health by healing or Health buffs"). So the chain never ends, as under retail rules, and the
    // depth limit ends it in a draw. The engine used to declare the doomed Basher's attack and cancel it, whose early death
    // step killed it before the rescue: 12 declarations, the Basher dead, the game going on.
    private static void TwoSmithsLoop()
    {
        var s = Build(TwoBoards.Minimal, "CS2_125", smiths: 2, hitSmith: true);
        Vendetta(s, 1 << 20);
        var g = s.G;
        Verify(s.Error == null, $"the play resolves, got {s.Error?.Message}");
        Verify(s.Declared.Count == Cap && s.Declared.All(d => !d.Contains(' ')),
            $"{Cap} Basher attacks, all alive, got {s.Declared.Count}: {string.Join(", ", s.Declared)}");
        Verify(g.State == State.COMPLETE && g.Player1.PlayState == PlayState.TIED && g.Player2.PlayState == PlayState.TIED,
            $"the loop ends the game in a draw, got state={g.State} p1={g.Player1.PlayState} p2={g.Player2.PlayState}");
        Verify(s.Diagnostics.Count == 1 && s.Diagnostics[0] == $"Triggered attack depth limit={Cap}",
            $"one depth-limit diagnostic, got [{string.Join("|", s.Diagnostics)}]");
        Verify(s.Defender.Zone?.Type == Zone.PLAY && s.Defender.Health == 1, $"the Grizzly is held at 1, got {s.Defender.Health}");
        Verify(Depth(g) == 0, $"the nesting count is back to 0, got {Depth(g)}");
        Verify(s.Allocated < AllocationLimit, $"the stopped loop allocates under {AllocationLimit >> 20} MB, got {s.Allocated >> 20} MB");
    }

    // The reach of the cap on a FINITE chain: F1's chain with a Basher of more base Health lasts one nested attack per extra
    // Health, and its last trigger (the Basher mortally wounded) is skipped before the depth limit is checked. With 29 Health it
    // makes 31 attacks and dies at 68/0 with 32 Armor; with 30 it makes 32 attacks, the deepest the limit allows, and dies at
    // 70/0 with 33 Armor: both resolve as in retail. With 31 or more the 33rd nested attack is made by a living Basher, so it
    // is cut and the game ends in a draw where retail (whose chain is finite) goes on: with 40 the engine before the cap made 43
    // attacks and the Basher died (probe rev-basher-scope/deep, also on a 1 MB stack). A Basher grows +2/+2 per Armor gain for
    // the whole game, so this is reachable, e.g. by a search line with Commanding Shout.
    private static void DeepFiniteChain()
    {
        foreach (int health in new[] { 29, 30 })
        {
            var edge = Build(TwoBoards.Minimal, "CS2_125", smiths: 1, hitSmith: true);
            edge.Basher.BaseHealth = health;
            Vendetta(edge, 1 << 20);
            int attacks = health + 2, last = 4 + 2 * attacks;
            Verify(edge.Error == null, $"{health} Health: the play resolves, got {edge.Error?.Message}");
            Verify(edge.Declared.Count == attacks && edge.Declared[^1] == $"{last}/1" && edge.Declared.All(d => !d.Contains(' ')),
                $"{health} Health: {attacks} attacks, all alive, the last at {last}/1, got {edge.Declared.Count}: {string.Join(", ", edge.Declared)}");
            Verify(edge.G.State == State.RUNNING && !edge.G.CycleBudgetExhausted && edge.Diagnostics.Count == 0,
                $"{health} Health: the game goes on, got {edge.G.State} [{string.Join("|", edge.Diagnostics)}]");
            Verify(edge.Basher.Zone?.Type == Zone.GRAVEYARD && edge.Basher.AttackDamage == last + 2 && edge.Basher.Health == 0
                && edge.G.Player1.Hero.Armor == attacks + 1 && edge.Defender.Health == 1,
                $"{health} Health: the Basher dies at {last + 2}/0, {attacks + 1} Armor, the Grizzly at 1: got {edge.Basher.Zone?.Type} {edge.Basher.AttackDamage}/{edge.Basher.Health} {edge.G.Player1.Hero.Armor} {edge.Defender.Health}");
            Verify(Depth(edge.G) == 0, $"{health} Health: the nesting count is back to 0, got {Depth(edge.G)}");
        }

        foreach (int health in new[] { 31, 40 })
        {
            var s = Build(TwoBoards.Minimal, "CS2_125", smiths: 1, hitSmith: true);
            s.Basher.BaseHealth = health;
            Vendetta(s, 1 << 20);
            var g = s.G;
            Verify(s.Error == null, $"{health} Health: the play resolves, got {s.Error?.Message}");
            Verify(s.Declared.Count == Cap && s.Declared.All(d => !d.Contains(' ')),
                $"{health} Health: {Cap} attacks, all alive, got {s.Declared.Count}: {string.Join(", ", s.Declared)}");
            Verify(g.State == State.COMPLETE && g.Player1.PlayState == PlayState.TIED && g.Player2.PlayState == PlayState.TIED,
                $"{health} Health: the cap ends the finite chain in a draw, got state={g.State} p1={g.Player1.PlayState} p2={g.Player2.PlayState}");
            Verify(s.Diagnostics.Count == 1 && s.Diagnostics[0] == $"Triggered attack depth limit={Cap}",
                $"{health} Health: one depth-limit diagnostic, got [{string.Join("|", s.Diagnostics)}]");
            Verify(s.Basher.Zone?.Type == Zone.PLAY && s.Basher.AttackDamage == 70 && s.Basher.Health == health - 30 && g.Player1.Hero.Armor == 33,
                $"{health} Health: the Basher stays at 70/{health - 30} with 33 Armor, got {s.Basher.AttackDamage}/{s.Basher.Health} {s.Basher.Zone?.Type} with {g.Player1.Hero.Armor}");
            Verify(Depth(g) == 0, $"{health} Health: the nesting count is back to 0, got {Depth(g)}");
        }
    }

    // The plain card: one Armor gain (Shield Block, EX1_606), one +2/+2 and one attack on a Chillwind Yeti, no Shout.
    private static void SingleAttack()
    {
        var g = HistoryFactsProof.Fixture(); var p1 = g.Player1;
        var basher = Summon(p1, "DINO_400");
        var yeti = Summon(p1.Opponent, "CS2_182");
        int declared = 0;
        g.TriggerManager.AttackTrigger += _ => declared++;
        Play(g, p1, "EX1_606");
        Verify(declared == 1 && basher.Zone?.Type == Zone.PLAY && basher.AttackDamage == 6 && basher.Health == 1
            && yeti.Zone?.Type == Zone.GRAVEYARD && p1.Hero.Armor == 5,
            $"one attack: Basher 6/1, Yeti dead, 5 Armor; got {declared} attack(s), Basher {basher.AttackDamage}/{basher.Health} {basher.Zone?.Type}, Yeti {yeti.Zone?.Type}, Armor {p1.Hero.Armor}");
        Verify(Depth(g) == 0 && !g.CycleBudgetExhausted && g.State == State.RUNNING, "the game goes on with the count at 0");
    }
}
