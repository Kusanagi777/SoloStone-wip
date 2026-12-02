using System;
using System.Linq;
using SabberStoneCore.Auras;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Cards wave 8 (facts/README.md, tenth exception): the engine rules its cards need, each acting only when one of those cards is
    /// in the game. Razorscale's Cost floor (TTN_924), the recorded starting hand of Starlight Whelp (TTN_718) and Kologarn's
    /// stolen cards (TTN_330). The scripts are in <c>CardSets/Standard/Wave8X1CardsGen.cs</c>. No state of its own: what a rule
    /// needs is in entity tags.
    /// </summary>
    public static class Wave8Rules
    {
        /// <summary>Entity tag: the id of the Kologarn that put this card in its controller's hand (0: none). Kept through a return
        /// to the hand (Entity.Reset), dropped when the card dies.</summary>
        public const GameTag StolenBy = (GameTag)35993;

        /// <summary>The enchantment of Razorscale's aura on the cards in both hands ("Costs at least (2).").</summary>
        internal const string RazorsEdge = "TTN_924e";

        /// <summary>
        /// TTN_924 Razorscale: "Cards can't cost less than (2)." A card in a hand costs at least (2) while a Razorscale's aura is
        /// active. The floor applies after every other change of the Cost (hearthstone.wiki.gg: it takes priority over the usual
        /// order, so no card ever costs less than 2).
        /// </summary>
        internal static int CostFloor(Playable source, int amount)
        {
            if (amount >= 2 || source.Zone == null || source.Zone.Type != Zone.HAND) return amount;
            foreach (var aura in source.Game.Auras)
                if (aura is Aura a && a.EnchantmentCard != null && a.EnchantmentCard.Id == RazorsEdge && a.AppliesTo(source.Id)) return 2;
            return amount;
        }

        /// <summary>TTN_718 Starlight Whelp reads the starting hand (TurnQueueRules.StartingHand): it is recorded when a starting deck holds one.</summary>
        internal static bool CapturesOpening(Game game)
        {
            var whelp = Cards.FromId("TTN_718");
            return whelp != null && game.Player1.DeckCards.Concat(game.Player2.DeckCards).Any(card => card.IsSameCardAs(whelp));
        }

        /// <summary>Whether the entity keeps <see cref="StolenBy"/> through a reset: it was not a dead minion (a return to the hand).</summary>
        internal static bool KeepsStolenMark(Entity entity) =>
            entity[StolenBy] != 0 && !(entity is Minion m && (m.IsDead || m.ToBeDestroyed)) && (entity.Zone == null || entity.Zone.Type != Zone.GRAVEYARD);

        /// <summary>
        /// TTN_330 Kologarn: "Whenever this attacks a minion, put it in your hand." The attacked minion leaves the board for the hand of
        /// Kologarn's controller as a card of that player (reset, as a minion returned to the hand), marked as stolen by this Kologarn.
        /// A full hand burns it. The attack then ends, the defender being gone (Attack.OnAttackTrigger).
        /// </summary>
        internal static void KologarnSteal(Game game, Minion kologarn, IEntity attacked)
        {
            if (!(attacked is Minion minion) || minion.Zone == null || minion.Zone != minion.Controller.BoardZone || minion.Untouchable) return;
            if (ShrineRules.InterceptLeave(minion)) return;
            var receiver = kologarn.Controller;
            var from = minion.Controller;
            // A card leaving the board is a hand entry (as a return to the hand); a transfer fact names only hand and deck moves.
            using var entry = game.Facts.HandEntry(minion, HistoryHandEntryKind.Other, Zone.PLAY);
            DarkGifts.RemoveForBackwardMove(minion, Zone.PLAY, Zone.HAND);
            minion.Zone.Remove(minion);
            minion.Reset();
            if (from != receiver) Transfer(minion, receiver);
            minion[StolenBy] = kologarn.Id;
            Generic.AddHandPhase(receiver, minion);
        }

        /// <summary>
        /// Kologarn's Deathrattle: "Move any in your hand to your opponent's." The cards this Kologarn stole that are in its
        /// controller's hand go, left to right, to the opponent's hand, keeping what they carry (a full hand burns the rest).
        /// </summary>
        internal static void KologarnReturn(Game game, Controller controller, IEntity kologarn)
        {
            var receiver = controller.Opponent;
            foreach (var card in controller.HandZone.Where(c => c[StolenBy] == kologarn.Id).OrderBy(c => c.ZonePosition).ToArray())
            {
                using var transfer = game.Facts.CardTransfer(card, controller.Id, Zone.HAND, kologarn);
                using var temporary = TemporaryRules.PreserveHandTransfer(card);
                controller.HandZone.RemoveForTrade(card);
                card.OngoingEffect?.Remove();
                game.AuraUpdate();
                Transfer(card, receiver);
                card[StolenBy] = 0;
                Generic.AddHandPhase(receiver, card);
            }
        }

        /// <summary>The card becomes the receiver's: controller, its enchantments and its Choose One options (as DarkBribe).</summary>
        private static void Transfer(IPlayable card, Controller receiver)
        {
            card.Controller = receiver;
            card[GameTag.CONTROLLER] = receiver.PlayerId;
            if (card.AppliedEnchantments != null)
                foreach (var enchantment in card.AppliedEnchantments.ToArray())
                    enchantment.RebindController(receiver);
            if (card.ChooseOnePlayables != null)
                foreach (var option in card.ChooseOnePlayables)
                {
                    option.Zone?.Remove(option);
                    option.Controller = receiver;
                    option[GameTag.CONTROLLER] = receiver.PlayerId;
                    receiver.SetasideZone.Add(option);
                }
        }
    }
}
