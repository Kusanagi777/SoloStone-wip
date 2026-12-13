using System;
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Miniaturize (cards wave 5; Whizbang's Workshop): when the card is played from the hand, its Mini version (a separate card row,
    /// 1 Mana, 1/1, same name, text and types, no enchantments) is added to the hand at the position the played card held. It resolves
    /// when the card is played, before any Battlecry or other effect; a card put onto the board by an effect does not trigger it. A Mini
    /// does not Miniaturize again. A full hand burns the Mini. Called from PlayCard once the played card has left the hand.
    /// </summary>
    public static class MiniaturizeRules
    {
        private static readonly Dictionary<string, string> Minis = new Dictionary<string, string>(StringComparer.Ordinal);

        public static void Declare(string id, string mini) => Minis[id] = mini;

        public static string MiniOf(Card card) => card != null && Minis.TryGetValue(card.Id, out var mini) ? mini : null;

        internal static void OnPlay(Controller controller, IPlayable played, int handPosition)
        {
            if (Minis.TryGetValue(played.Card.Id, out var mini))
            {
                GiveAt(controller, Cards.FromId(mini), handPosition);
                if (GigantifyRules.GigantOf(played.Card) != null) GigantifyRules.OnPlay(controller, played, handPosition + 1);
            }
            else GigantifyRules.OnPlay(controller, played, handPosition);
        }

        /// <summary>A new card in the hand at the position (the end when the position is past it).</summary>
        internal static IPlayable GiveAt(Controller controller, Card card, int position)
        {
            if (card == null) return null;
            var entity = Entity.FromCard(controller, card);
            if (!Generic.AddHandPhase.Invoke(controller, entity)) return null;
            var hand = controller.HandZone;
            position = Math.Max(0, Math.Min(position, hand.Count - 1));
            while (entity.ZonePosition > position)
                hand.Swap(entity, hand[entity.ZonePosition - 1]);
            return entity;
        }
    }
}
