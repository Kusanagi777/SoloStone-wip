using System;
using SabberStoneCore.Actions;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Client.Sets
{
    internal static class PluckyPodling
    {
        internal const int DbfId = 115295;
        internal static OfflinePoolFilter Filter() => OfflinePoolFilter.Random(type: CardType.MINION);
        internal static PoolRequirement[] DeclarePools() => new[] { new PoolRequirement("podling-destination", Filter(),
            new[] { "SHAMAN" }, PoolCostBinding.StackNumber, 2, allowThinExactCost: true, destination: PoolDestination.Transform) };

        [StandardCard("EDR_529", DbfId)]
        internal static void Configure(Card card)
        {
            card.Implemented = true; card.ExcludeFromLegacyRandomPools = true;
            TransformRules.Register(card.Id, (source, intended) => {
                // Retail's evolve rule (CostTransformRules): the intended Cost + 2 capped at 10, 11 or more keeps its Cost, and an
                // empty Cost rerolls at the nearest Cost that has a minion.
                var stack = new TaskStack();
                var context = new EffectContext(source.Game, source.Controller.Id, source.Id, stack: stack);
                int cost = CostTransformRules.ResolveCost(intended.Cost, 2, n => {
                    stack.Number = n; return context.CanPickRandomCard(Filter(), PoolCostBinding.StackNumber, DbfId); });
                if (cost < 0) return null;
                stack.Number = cost;
                return context.PickRandomCard(Filter(), PoolCostBinding.StackNumber, DbfId);
            });
        }
    }
}

namespace SabberStoneCore.CardSets.Client
{
    internal static class B17PluckyPodlingPools
    {
        [OfflinePool("EDR_529", 115295)]
        internal static PoolRequirement[] DeclarePools() => Sets.PluckyPodling.DeclarePools();
    }
}
