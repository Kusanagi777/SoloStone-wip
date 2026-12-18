using System.Collections.Generic;
using System.Runtime.CompilerServices;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Client.Sets
{
    internal static class SeekerofPrey
    {
        internal const int DbfId = 131433;
        internal static void Configure(Card card)
        {
            card.Implemented = true;
            card.ExcludeFromLegacyRandomPools = true;
            // Advanced rulebook: an effect deals all its damage before the "after this takes damage" events resolve, and a
            // destroying trigger ignores mortally wounded characters. The engine resolves a damage trigger right after each hit,
            // so this one only notes the hit; the destroy resolves at the next cleanup, before its deaths (ResolvePending),
            // when every minion the same effect hits is already mortally wounded and so skipped by the harmful pick.
            card.Power = new Power { Trigger = new Trigger(TriggerType.TAKE_DAMAGE) {
                TriggerSource = TriggerSource.SELF,
                SingleTask = new CustomTask((g, c, s, t, stack) => PendingHits.GetOrCreateValue(g).Add(s.Id))
            } };
        }

        private static readonly ISimpleTask Destroy =
            ComplexTask.Create(new RandomTask(1, EntityType.OP_MINIONS), new DestroyTask(EntityType.STACK));

        // Transient: a hit is noted and resolved within one cleanup, and a game is copied only between cleanups.
        private static readonly ConditionalWeakTable<Game, List<int>> PendingHits = new ConditionalWeakTable<Game, List<int>>();

        internal static bool HasPending(Game game) => PendingHits.TryGetValue(game, out var hits) && hits.Count != 0;

        /// <summary>Resolves the noted hits in order (Game.DeathProcessingSteps, before each Death Creation Step).</summary>
        internal static void ResolvePending(Game game)
        {
            if (!PendingHits.TryGetValue(game, out var hits)) return;
            while (hits.Count != 0)
            {
                int id = hits[0];
                hits.RemoveAt(0);
                if (game.IdEntityDic.TryGetValue(id, out var entity) && entity is Minion seeker)
                {
                    game.TaskQueue.Execute(Destroy, seeker.Controller, seeker, seeker, historyTrigger: true);
                    game.ProcessTasks();
                }
            }
        }
    }
}
