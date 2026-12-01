using System.Collections.Generic;
using SabberStoneCore.Auras;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Honorable Kill (cards wave 5; Fractured in Alterac Valley, Onyxia's Lair): a minion, weapon, spell or hero power that deals
    /// exactly lethal damage to a minion (the damage equals the Health the minion had, no overkill) during its owner's turn. The
    /// effect is the card's <see cref="Enchants.Power.HonorableKillTask"/>; it runs at once, in the damage's own event, before deaths
    /// are resolved (so a weapon's holder or a minion that is dying in the same combat still gets it). A hero's attack counts for
    /// the weapon it holds. An aura may grant a minion the task (Wing Commander Mulverick), like Overkill. The minion that was
    /// Honorably Killed carries <see cref="Killed"/> (Korrak the Bloodrager reads it). The task runs with the victim as its target.
    /// </summary>
    public static class HonorableKillRules
    {
        /// <summary>On a minion honorably killed (private, never sent to a client).</summary>
        internal const GameTag Killed = (GameTag)31470;
        public static bool IsInternalTag(GameTag tag) => tag == Killed;

        public static bool WasHonorablyKilled(IEntity entity) => entity[Killed] == 1;

        private static readonly HashSet<string> Readers = new HashSet<string>(System.StringComparer.Ordinal);

        /// <summary>
        /// Declares a card that reads whether it was Honorably Killed (Korrak). Only such a minion gets <see cref="Killed"/>: a tag
        /// on every exactly-killed minion would change the final state of games with no wave-5 card (the goldens).
        /// </summary>
        public static void DeclareReader(string cardId) => Readers.Add(cardId);

        /// <summary>Character.TakeDamage, after the damage settled and before the queued tasks run.</summary>
        internal static void OnDamage(Game game, IPlayable source, Minion victim, int healthBefore, int amount, bool combat)
        {
            if (amount <= 0 || healthBefore != amount || victim.Health > 0) return;
            if (source.Controller != game.CurrentPlayer) return;
            if (Readers.Contains(victim.Card.Id)) victim[Killed] = 1;
            IPlayable holder = source is Hero hero ? (combat ? hero.Weapon : null) : source;
            // A silenced minion loses its own Honorable Kill (auras that grant one still apply).
            if (holder?.Card.Power?.HonorableKillTask != null && !(holder is Minion silenced && silenced.IsSilenced))
                game.TaskQueue.Enqueue(holder.Card.Power.HonorableKillTask, source.Controller, holder, victim);
            if (source is Minion m && m.Zone?.Type == Zone.PLAY)
                foreach (ISimpleTask granted in Granted(m))
                    game.TaskQueue.Enqueue(granted, source.Controller, m, victim);
        }

        /// <summary>The Honorable Kill tasks the auras of the game grant the minion in play.</summary>
        public static IReadOnlyList<ISimpleTask> Granted(Minion m)
        {
            List<ISimpleTask> tasks = null;
            foreach (IAura aura in m.Game.Auras)
                if (aura is Aura a && a.EnchantmentCard?.Power?.HonorableKillTask != null && a.AppliesTo(m.Id))
                    (tasks ?? (tasks = new List<ISimpleTask>())).Add(a.EnchantmentCard.Power.HonorableKillTask);
            return (IReadOnlyList<ISimpleTask>)tasks ?? System.Array.Empty<ISimpleTask>();
        }
    }
}
