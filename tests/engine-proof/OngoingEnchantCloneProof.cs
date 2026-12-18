using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

// A stacking OngoingEnchant (Frothing Berserker's EX1_604o) is raised by Count++ and applied by the next aura update
// (OngoingEnchant.Update). A game copied between the two must apply the same pending activations: OngoingEnchant.Clone used
// to rebuild the copy with _count = 1, _lastCount = 1 and _toBeUpdated = false, so CloneExact and CloneForSimulation taken
// while Runed Orb waits on its Discover lost Frothing's last +1s that a snapshot reload kept.
internal static class OngoingEnchantCloneProof
{
    [GroupProof("ongoing-enchant-clone")]
    internal static void Run()
    {
        foreach (bool history in new[] { false, true })
        {
            // O1: Moonfire resolves (Frothing 3), Runed Orb deals 2 and suspends with Frothing's second +1 pending.
            {
                var (g, p, e, _) = ZentimoPendingCopiesProof.Setup(history, null, "EX1_604");
                var frothing = (Minion)p.BoardZone[0];
                ZentimoPendingCopiesProof.Cast(g, p, "CS2_008", e[2]);
                Check(frothing.AttackDamage == 3, "O1 Moonfire resolved: Frothing at 3, got " + frothing.AttackDamage);
                ZentimoPendingCopiesProof.Cast(g, p, "BAR_541", e[1]);
                Check(ZentimoPendingCopiesProof.Pending(g) != null, "O1 Runed Orb waits on its Discover");
                Check(frothing.AttackDamage == 3, "O1 Frothing's second +1 is still pending, got " + frothing.AttackDamage);
                Copies(g, frothing.Id, 4, "O1" + (history ? " history" : ""));
            }
            // O2: Zentimo copies Runed Orb onto both neighbours; Frothing ends at 2 + 3 hits in every copy.
            {
                var (g, p, e, _) = ZentimoPendingCopiesProof.Setup(history, "TRL_085", "EX1_604");
                var frothing = (Minion)p.BoardZone[1];
                ZentimoPendingCopiesProof.Cast(g, p, "BAR_541", e[1]);
                Check(ZentimoPendingCopiesProof.Pending(g) != null, "O2 Runed Orb waits on its Discover");
                Copies(g, frothing.Id, 5, "O2" + (history ? " history" : ""));
            }
        }
        Console.WriteLine("PASS OngoingEnchant clone: pending stacks survive CloneExact, CloneForSimulation and a snapshot reload "
            + "(Frothing Berserker, Runed Orb, with and without Zentimo, History on/off)");
    }

    // Copies taken at the pending decision, then the first option answered in each: every game ends with the same Attack.
    private static void Copies(Game g, int frothing, int attack, string name)
    {
        var games = new (string, Game)[]
        {
            ("CloneExact", g.CloneExact(history: g.History)),
            ("CloneForSimulation", g.CloneForSimulation(7, history: g.History)),
            ("LoadSnapshot", Game.LoadSnapshotWithPools(g.SaveSnapshot(), g.OfflinePools)),
            ("original", g),
        };
        foreach (var (kind, game) in games)
        {
            ZentimoPendingCopiesProof.AnswerFirst(game);
            int actual = ((Minion)game.IdEntityDic[frothing]).AttackDamage;
            Check(actual == attack, $"{name} {kind}: Frothing ends at {attack} Attack, got {actual}");
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception("ongoing-enchant-clone: " + message);
    }
}
