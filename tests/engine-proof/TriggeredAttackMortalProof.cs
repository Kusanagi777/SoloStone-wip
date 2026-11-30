using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using static Core2026Proof;

// A triggered (forced) attack needs both combatants able to fight: in play, not mortally wounded (0 or less Health) and not
// pending destroy. Otherwise retail skips it: nothing is proposed and no attack trigger fires.
//   Advanced rulebook Rule 6 (https://hearthstone.wiki.gg/wiki/Advanced_rulebook): "Subsequent Phases of a Sequence will not
//   run if a subject is required but is no longer in play." "The subjects of combat are the attacker and defender."
//   Mass Hysteria (https://hearthstone.wiki.gg/wiki/Mass_Hysteria): "When a minion that is next in queue to attack has 0 or
//   less Health, its attack gets skipped."
//   Swamp King Dred (https://hearthstone.wiki.gg/wiki/Swamp_King_Dred): "Swamp King Dred's triggered effect only causes an
//   attack if, after previous effects are resolved, the triggering minion is still a minion and has not received lethal
//   damage." Its example: "An enemy minion is played, and the first Dred to attack kills it. The others do not attack."
// The retail rescue stays: until it is removed from play "the Entity can be brought back from 0 or less Health by healing or
// Health buffs" (Advanced rulebook), so a mortally wounded minion lifted above 0 Health before the attack still attacks.
// The engine used to declare such an attack (proposal, attack triggers) and cancel it afterwards, running an early death step.
internal static class TriggeredAttackMortalProof
{
    private static readonly List<string> Failures = new();

    [GroupProof("triggered-attack-mortal")]
    internal static void Run()
    {
        Failures.Clear();
        Case("M1 a 0-Health Barricade Basher's triggered attack is skipped", ZeroHealthAttacker);
        Case("M2 a pending-destroy Basher (Health above 0) does not attack", PendingDestroyAttacker);
        Case("M3 a triggered attack on a mortally wounded defender is skipped", MortalDefender);
        Case("M4 a triggered attack on a defender out of play is skipped", DefenderOutOfPlay);
        Case("M5 a mortally wounded Basher rescued by a Health buff still attacks", RescuedByBuff);
        Case("M6 a mortally wounded Basher healed back above 0 still attacks", RescuedByHeal);
        Case("M7 Swamp King Dred: after the first Dred kills the played minion, the second does not attack", TwoDreds);
        Case("M8 a forced attack (PastColossalCombat.Force) by a mortally wounded minion is skipped", ForcedByMortal);
        if (Failures.Count != 0)
            throw new Exception($"Triggered attack mortal: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS triggered attack mortal: a triggered attack whose attacker or defender is out of play, mortally wounded or pending destroy is skipped; a rescued minion still attacks");
    }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.GetType().Name}: {e.Message}"); }
    }

    private static void Verify(bool condition, string message) => Core2026Proof.Check(condition, message);

    private sealed class Board
    {
        internal Game G;
        internal Minion Basher, Yeti;
        internal int Declared;
    }

    // P1's Barricade Basher (4/3) and P2's Chillwind Yeti (4/5), on P1's turn, with a counter on every attack declaration.
    private static Board Build()
    {
        var b = new Board { G = HistoryFactsProof.Fixture() };
        b.Basher = Summon(b.G.Player1, "DINO_400");
        b.Yeti = Summon(b.G.Player2, "CS2_182");
        b.G.TriggerManager.AttackTrigger += _ => b.Declared++;
        return b;
    }

    private static TaskState Attack(Board b, Minion attacker, Minion defender) =>
        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(b.G, attacker.Controller, attacker, defender);

    private static string Stats(Minion m) => $"{m.AttackDamage}/{m.Health} {m.Zone?.Type}{(m.ToBeDestroyed ? " doomed" : "")}";

    private static void ZeroHealthAttacker()
    {
        var b = Build();
        b.Basher.TakeDamage(b.Yeti, 3);
        Verify(b.Basher.Health == 0 && b.Basher.ToBeDestroyed && b.Basher.Zone?.Type == Zone.PLAY, $"the Basher is mortally wounded in play, got {Stats(b.Basher)}");
        int options = b.G.Player1.NumOptionsPlayedThisTurn;
        var result = Attack(b, b.Basher, b.Yeti);
        Verify(result == TaskState.STOP && b.Declared == 0, $"no attack is declared, got {result} with {b.Declared} declaration(s)");
        Verify(b.Basher.Zone?.Type == Zone.PLAY && b.Yeti.Zone?.Type == Zone.PLAY && b.Yeti.Damage == 0,
            $"no combat and no early death step: Basher {Stats(b.Basher)}, Yeti {Stats(b.Yeti)}");
        Verify(b.G.Player1.NumOptionsPlayedThisTurn == options, $"no option count is given back, got {b.G.Player1.NumOptionsPlayedThisTurn} from {options}");
    }

    private static void PendingDestroyAttacker()
    {
        var b = Build();
        b.Basher.ToBeDestroyed = true;
        Verify(b.Basher.Health == 3 && b.Basher.ToBeDestroyed, $"the Basher is pending destroy at full Health, got {Stats(b.Basher)}");
        var result = Attack(b, b.Basher, b.Yeti);
        Verify(result == TaskState.STOP && b.Declared == 0, $"no attack is declared, got {result} with {b.Declared} declaration(s)");
        Verify(b.Basher.Zone?.Type == Zone.PLAY && b.Yeti.Damage == 0, $"no combat: Basher {Stats(b.Basher)}, Yeti {Stats(b.Yeti)}");
    }

    private static void MortalDefender()
    {
        var b = Build();
        b.Yeti.TakeDamage(b.Basher, 5);
        Verify(b.Yeti.Health == 0 && b.Yeti.ToBeDestroyed && b.Yeti.Zone?.Type == Zone.PLAY, $"the Yeti is mortally wounded in play, got {Stats(b.Yeti)}");
        var result = Attack(b, b.Basher, b.Yeti);
        Verify(result == TaskState.STOP && b.Declared == 0, $"no attack is declared, got {result} with {b.Declared} declaration(s)");
        Verify(b.Basher.Damage == 0 && b.Basher.Zone?.Type == Zone.PLAY && b.Yeti.Zone?.Type == Zone.PLAY,
            $"no combat and no early death step: Basher {Stats(b.Basher)}, Yeti {Stats(b.Yeti)}");
    }

    private static void DefenderOutOfPlay()
    {
        var b = Build();
        Kill(b.G, b.Yeti);
        Verify(b.Yeti.Zone?.Type == Zone.GRAVEYARD, $"the Yeti is dead, got {Stats(b.Yeti)}");
        var result = Attack(b, b.Basher, b.Yeti);
        Verify(result == TaskState.STOP && b.Declared == 0, $"no attack is declared, got {result} with {b.Declared} declaration(s)");
        Verify(b.Basher.Damage == 0, $"no combat: Basher {Stats(b.Basher)}");
    }

    private static void RescuedByBuff()
    {
        var b = Build();
        b.Basher.TakeDamage(b.Yeti, 3);
        Generic.AddEnchantmentBlock(b.G, Cards.FromId("DINO_400e"), b.Basher, b.Basher);
        Verify(b.Basher.AttackDamage == 6 && b.Basher.Health == 2 && !b.Basher.ToBeDestroyed, $"the +2/+2 lifts the Basher to 6/2, got {Stats(b.Basher)}");
        var result = Attack(b, b.Basher, b.Yeti);
        Verify(result == TaskState.COMPLETE && b.Declared == 1, $"the rescued Basher attacks, got {result} with {b.Declared} declaration(s)");
        Verify(b.Yeti.Zone?.Type == Zone.GRAVEYARD && b.Basher.Zone?.Type == Zone.GRAVEYARD,
            $"the combat happens (6 into the 4/5 Yeti, 4 back into the 6/2 Basher): Basher {Stats(b.Basher)}, Yeti {Stats(b.Yeti)}");
    }

    private static void RescuedByHeal()
    {
        var b = Build();
        b.Basher.TakeDamage(b.Yeti, 3);
        b.Basher.TakeHeal(b.Basher, 1);
        Verify(b.Basher.Health == 1 && !b.Basher.ToBeDestroyed, $"the heal lifts the Basher to 4/1, got {Stats(b.Basher)}");
        var result = Attack(b, b.Basher, b.Yeti);
        Verify(result == TaskState.COMPLETE && b.Declared == 1 && b.Yeti.Damage == 4,
            $"the healed Basher attacks, got {result} with {b.Declared} declaration(s), Yeti {Stats(b.Yeti)}");
    }

    // The retail example of the Swamp King Dred note: two Dreds (9/9), the opponent plays Bloodfen Raptor (3/2).
    private static void TwoDreds()
    {
        var g = HistoryFactsProof.Fixture();
        var first = Summon(g.Player1, "UNG_919");
        var second = Summon(g.Player1, "UNG_919");
        End(g);
        var attackers = new List<int>();
        g.TriggerManager.AttackTrigger += sender => attackers.Add(sender.Id);
        var raptor = (Minion)Play(g, g.Player2, "CS2_172");
        Verify(raptor.Zone?.Type == Zone.GRAVEYARD, $"the raptor dies, got {Stats(raptor)}");
        Verify(attackers.Count == 1 && attackers[0] == first.Id, $"only the first Dred attacks, got {attackers.Count} declaration(s)");
        Verify(first.Damage == 3 && second.Damage == 0, $"the first Dred takes 3, the second none: {Stats(first)}, {Stats(second)}");
    }

    private static void ForcedByMortal()
    {
        var b = Build();
        b.Basher.TakeDamage(b.Yeti, 3);
        PastColossalCombat.Force(b.Basher, b.Yeti);
        Verify(b.Declared == 0 && b.Yeti.Damage == 0 && b.Basher.Zone?.Type == Zone.PLAY,
            $"no attack is declared, got {b.Declared}: Basher {Stats(b.Basher)}, Yeti {Stats(b.Yeti)}");
    }
}
