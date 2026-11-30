using System;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Retail's rule for a cost-affected random transform: a minion transformed "into a random one that costs (N) more" (an
    /// evolve effect), "(N) less" (a devolve effect) or "with the same Cost" (a revolve effect). Source: the Transform article,
    /// https://hearthstone.wiki.gg/wiki/Transform (Notes, "Cost-affected transforms", and its patch history):
    /// <list type="bullet">
    /// <item>Patch 16.0.0.37060: such cards "will now always re-roll the minion, even if no minion exists in the target-cost
    /// minion pool. The minion will be re-rolled at the nearest possible cost."</item>
    /// <item>"The bottom floor for cost-affected transformation effects is 0 mana." "0-cost minions that are transformed into
    /// ones that cost less will always transform them into a random 0-cost minion."</item>
    /// <item>Patch 32.0.0.217964: "Minions that cost 10 or less mana can no longer be evolved into minions that cost 11 or more
    /// mana. Instead, evolve effects for those minions are capped at 10 mana." Notes: "minions that cost 11 or more mana can only
    /// transform into minions that cost the same amount as them through evolve and revolve effects, no matter what the
    /// transformation card specifies."</item>
    /// <item>Patch 32.2.0.219846: "If a minion costs more than 10, when devolving, if a result is not available then the minion
    /// will continue devolving until a result is found".</item>
    /// </list>
    /// The cost is the base (printed) Cost of the minion's card (https://hearthstone.wiki.gg/wiki/Evolve: "The base mana cost of
    /// the affected minion is used to determine the selection"); each caller passes the Cost it reads. Which minions a Cost
    /// offers stays each caller's own pool. Not documented, and the engine's choices: when two Costs are equally near the lower
    /// one is taken; a minion of 10 or less never falls back to a Cost above 10 (the evolve cap); with no candidate at any Cost
    /// the minion stays as it is.
    /// </summary>
    public static class CostTransformRules
    {
        /// <summary>Patch 32.0: the highest Cost an evolve effect gives a minion of 10 or less.</summary>
        public const int EvolveCap = 10;

        /// <summary>The highest Cost the nearest-cost search looks at (no Hearthstone minion costs that much).</summary>
        public const int MaxCost = 99;

        /// <summary>
        /// The Cost a cost-affected transform asks for, before the empty-pool fallback: <paramref name="cost"/> plus
        /// <paramref name="change"/>, never below 0; an evolve (<paramref name="change"/> above 0) of a minion of 10 or less is
        /// capped at 10; an evolve or revolve of a minion of 11 or more keeps its Cost.
        /// </summary>
        public static int IntendedCost(int cost, int change)
        {
            if (change > 0) return cost > EvolveCap ? cost : Math.Min(cost + change, EvolveCap);
            if (change == 0) return Math.Max(0, cost);
            return Math.Max(0, cost + change);
        }

        /// <summary>
        /// The Cost whose minions the transform draws from: <see cref="IntendedCost"/> when <paramref name="hasCandidate"/> holds
        /// for it; for a devolve of a minion of 11 or more, the first lower Cost with a candidate (Patch 32.2); otherwise the
        /// nearest Cost with a candidate (Patch 16.0; the lower on a tie; at most 10 for a minion of 10 or less). -1 when no
        /// Cost has a candidate: the minion stays as it is.
        /// </summary>
        public static int ResolveCost(int cost, int change, Func<int, bool> hasCandidate)
        {
            if (hasCandidate == null) throw new ArgumentNullException(nameof(hasCandidate));
            int wanted = IntendedCost(cost, change);
            if (hasCandidate(wanted)) return wanted;
            if (change < 0 && cost > EvolveCap)
                for (int lower = wanted - 1; lower >= 0; lower--)
                    if (hasCandidate(lower)) return lower;
            int top = cost > EvolveCap ? MaxCost : EvolveCap;
            for (int d = 1; wanted - d >= 0 || wanted + d <= top; d++)
            {
                if (wanted - d >= 0 && hasCandidate(wanted - d)) return wanted - d;
                if (wanted + d <= top && hasCandidate(wanted + d)) return wanted + d;
            }
            return -1;
        }
    }
}
