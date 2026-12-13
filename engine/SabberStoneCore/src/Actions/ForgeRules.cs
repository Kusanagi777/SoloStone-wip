using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Forge (cards wave 5; TITANS): a card in the hand with the keyword can be Forged for 2 Mana (the row's DECK_ACTION_COST), a
    /// player action (ForgeCardTask, PlayerTaskType.FORGE_CARD, offered next to Trade and Prepare). The card stays in the same hand
    /// position and becomes its Forged form, a separate card row, for good; it keeps its enchantments. Forging is not playing a card.
    /// A card can be Forged endlessly only where its Forged form still has Forge (Storm Giant: Forged into itself, one more Cost
    /// reduction each time). "After you Forge a card" (Melted Maker) is a card-keyed hook run once the card is Forged.
    /// </summary>
    public static class ForgeRules
    {
        public const GameTag ForgeTag = (GameTag)2785, ForgedTag = (GameTag)3011;
        private static readonly Dictionary<string, string> Forms = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> Endless = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Declares the Forged form of a card (a card row).</summary>
        public static void Declare(string id, string forged) => Forms[id] = forged;

        /// <summary>The Forged form of this card is itself again: each Forge adds the enchantment (Storm Giant's Costs (2) less).</summary>
        public static void DeclareEndless(string id, string enchantment) => Endless[id] = enchantment;

        public static string FormOf(Card card) => card != null && Forms.TryGetValue(card.Id, out var form) ? form : null;

        public static bool HasForge(Card card) => FormOf(card) != null;

        public static int Cost(IPlayable source) =>
            source.Card.Tags.TryGetValue(GameTag.DECK_ACTION_COST, out int cost) ? cost : 2;

        /// <summary>Melted Maker's id: "After you Forge a card, get a copy of it."</summary>
        public const string MeltedMaker = "TTN_729";

        /// <summary>Forges the card in the hand now (no payment): it becomes its Forged form. Returns the new card.</summary>
        public static IPlayable Forge(IPlayable card)
        {
            var form = FormOf(card?.Card);
            if (form == null || card.Zone != card.Controller.HandZone) return card;
            var controller = card.Controller;
            var target = Cards.FromId(form);
            if (target == null) return card;
            bool self = form == card.Card.Id;
            var result = HandProgressRules.UpgradeTo(card, target, keepCost: true);
            if (self && Endless.TryGetValue(form, out var enchantment))
                Generic.AddEnchantmentBlock(result.Game, Cards.FromId(enchantment), result, result, 0, 0);
            foreach (var maker in controller.BoardZone.Where(m => m.Card.Id == MeltedMaker && !m.IsDormant).ToArray())
            {
                if (controller.HandZone.IsFull) break;
                var copy = Entity.FromCard(controller, result.Card);
                Generic.AddHandPhase.Invoke(controller, copy);
            }
            return result;
        }
    }
}
