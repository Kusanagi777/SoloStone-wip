using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Frenzy (cards wave 5; The Barrens): "the first time this minion survives damage" its <see cref="Enchants.Power.FrenzyTask"/>
    /// runs, once. Damage that a Divine Shield absorbs, 0 damage and damage that kills the minion do not count. A silenced
    /// minion has no Frenzy. The task runs in the damage's event with the damage as the event number (Gold Road Grunt).
    /// </summary>
    public static class FrenzyRules
    {
        /// <summary>On a minion whose Frenzy was spent (private).</summary>
        public const GameTag Spent = (GameTag)31471;
        public static bool IsInternalTag(GameTag tag) => tag == Spent;

        internal static void OnDamage(Game game, Minion minion, int amount)
        {
            var task = minion.Card.Power?.FrenzyTask;
            if (task == null || amount <= 0 || minion[Spent] != 0) return;
            if (minion.IsSilenced || minion.Zone?.Type != Zone.PLAY || minion.Health <= 0 || minion.ToBeDestroyed) return;
            minion[Spent] = 1;
            game.TaskQueue.Enqueue(task, minion.Controller, minion, null);
        }
    }
}
