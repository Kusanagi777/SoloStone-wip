using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Corrupt (cards wave 5): "Corrupt: after you play a card that costs more than this while it is in your hand, it is upgraded". The
    /// upgrade is a separate card row (the Corrupted form) that replaces the card in the hand and keeps its enchantments. Both Costs are
    /// the current ones (the played card's Cost at the time it was played, however it was paid). A Corrupted form may Corrupt again
    /// (Cascading Disaster) or into itself (Horrendous Growth: "endlessly"). Called from PlayCard once the played card has left the hand.
    /// </summary>
    public static class CorruptRules
    {
        private static readonly Dictionary<string, string> Forms = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>The Corrupted form of the card (null for a card that does not Corrupt).</summary>
        public static string FormOf(Card card) => card != null && Forms.TryGetValue(card.Id, out var form) ? form : null;

        public static void Declare(string id, string corrupted) => Forms[id] = corrupted;

        /// <summary>A card with "Corrupt" or "Corrupted" in its text (the row's CORRUPTED_CARD tag marks the Corrupted forms).</summary>
        public static bool IsCorruptRelated(Card card) => FormOf(card) != null || card[(GameTag)1551] == 1;

        internal static void OnPlay(Controller controller, IPlayable played, int playedCost)
        {
            if (Forms.Count == 0) return;
            foreach (var card in controller.HandZone.ToArray())
            {
                if (card == played || card.Zone != controller.HandZone || !Forms.TryGetValue(card.Card.Id, out var form)) continue;
                if (card.Cost >= playedCost) continue;
                Corrupt(card, form);
            }
        }

        /// <summary>Upgrade the card in the hand to its Corrupted form now (Y'Shaarj's token and the like).</summary>
        public static IPlayable Corrupt(IPlayable card, string form)
        {
            var target = Cards.FromId(form);
            if (target == null) return card;
            // "Can be Corrupted endlessly": the form that Corrupts into itself gains +1/+1 more each time (ETC_332e is +1/+1).
            if (form == card.Card.Id)
                Generic.AddEnchantmentBlock(card.Game, Cards.FromId("ETC_332e"), card, card, 0, 0);
            return HandProgressRules.UpgradeTo(card, target);
        }
    }
}
