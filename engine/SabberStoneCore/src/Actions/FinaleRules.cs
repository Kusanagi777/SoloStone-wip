using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Finale (cards wave 5; Festival of Legends): a bonus effect when the card is played with exactly all of the player's remaining
    /// Mana (nothing left after paying its current cost). Decided in the play, right after the payment: the card carries
    /// <see cref="State"/> 1 (Finale) or 2 (no Finale). A spell cast by another card (never played from the hand) has Finale only when
    /// the caster has 0 Mana left at that moment.
    /// </summary>
    public static class FinaleRules
    {
        public const GameTag State = (GameTag)31480;
        /// <summary>On the player: the asset id of the last Riff he played, and 1 while a Riff is being replayed by a Finale (no loops).</summary>
        public const GameTag LastRiff = (GameTag)31485, Riffing = (GameTag)31486;
        public static bool IsInternalTag(GameTag tag) => tag == State || tag == LastRiff || tag == Riffing;

        public static bool HasFinale(Card card) => card[(GameTag)2820] == 1;

        /// <summary>PlayCard, after the payment, for a card played from the hand.</summary>
        internal static void OnPlay(Controller controller, IPlayable source)
        {
            if (HasFinale(source.Card)) source[State] = controller.RemainingMana == 0 ? 1 : 2;
        }

        /// <summary>True when the played card's Finale is on (to be asked while its effect resolves).</summary>
        public static bool Active(IEntity source)
        {
            int state = source[State];
            if (state != 0) return state == 1;
            return source is IPlayable p && p.Controller.RemainingMana == 0;
        }
    }
}
