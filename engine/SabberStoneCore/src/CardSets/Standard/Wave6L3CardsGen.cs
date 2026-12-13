using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M17CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 6, batch L3 (CardSets.Client.AddedCards.Wave6): The Great Dark Beyond and Caverns of Time cards that wave 4's batch M17 left out
    /// (Wave6L3ACardsGen: Great Dark Beyond, Wave6L3BCardsGen: StarCraft, Wave6L3CCardsGen: Caverns of Time). Shared pieces: cards that change
    /// form each turn in the hand (the Imposters, the Larva), "an adjacent card was played" (hand adjacency), timed controller enchantments.
    /// </summary>
    public static class Wave6L3CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave6L3ACardsGen.AddAll(cards);
            Wave6L3BCardsGen.AddAll(cards);
            Wave6L3CCardsGen.AddAll(cards);
        }

        /// <summary>
        /// A card of the hand that hears every card its owner plays: runs the effect when the played card was next to it in the hand (the played
        /// card's old slot is the hand position the play history kept, so its neighbours are now at that slot and the one before).
        /// </summary>
        internal static Trigger AdjacentPlay(Action<Game, Controller, IPlayable> onAdjacent) => new Trigger(TriggerType.AFTER_PLAY_CARD)
        {
            TriggerActivation = TriggerActivation.HAND,
            TriggerSource = TriggerSource.FRIENDLY,
            SingleTask = Cust((game, controller, source, target) =>
            {
                var card = source as IPlayable;
                if (card == null || target == null || target.Id == card.Id || card.Zone != controller.HandZone) return;
                if (controller.PlayHistory.Count == 0) return;
                var entry = controller.PlayHistory[controller.PlayHistory.Count - 1];
                if (entry.SourceId != target.Id || entry.HandPosition < 0) return;
                int pos = card.ZonePosition;
                if (pos == entry.HandPosition - 1 || pos == entry.HandPosition) onAdjacent(game, controller, card);
            })
        };

        /// <summary>The turn an adjacent card was last played (kept in the card's script data); true while that is the current turn.</summary>
        internal static void MarkAdjacent(IPlayable card) => card[GameTag.TAG_SCRIPT_DATA_NUM_1] = card.Game.Turn;
        internal static bool AdjacentThisTurn(IEntity card) => card[GameTag.TAG_SCRIPT_DATA_NUM_1] == card.Game.Turn && card.Game.Turn > 0;

        /// <summary>The recurring form of a card that changes each turn in the hand (the TIME_876 template): the enchantment is retained through each change.</summary>
        private static Trigger Shift(string baseId, string recId, TriggerActivation activation, Func<IEntity, Card[]> pool, string gainId) => new Trigger(TriggerType.TURN_START)
        {
            TriggerActivation = activation,
            Condition = new SelfCondition(e => e is Enchantment || e.AppliedEnchantments?.Any(a => a.Card.Id == recId) != true),
            SingleTask = new CustomTask((g, c, s, t, stack) =>
            {
                var actor = s as Enchantment; var held = actor == null ? (IPlayable)s : (IPlayable)actor.Target;
                if (held.Zone != c.HandZone) return;
                var cards = pool(held);
                if (cards.Length == 0) return;
                var definition = PickOne(g, cards);
                var result = HandProgressRules.TransformHeld(held, definition, actor);
                if (result == null) return;
                if (definition.Id == baseId) result.ActivatedTrigger?.Remove();
                if (actor == null) HandProgressRules.EnrollHeldForm(result, recId);
                if (gainId != null) Enchant(g, gainId, result, result);
            })
        };

        /// <summary>A card (and its recurring enchantment row) that becomes a random card of the pool at the start of each of its owner's turns in the hand.</summary>
        internal static void Shifter(Dictionary<string, CardDef> cards, string id, string recId, string gainId, Func<IEntity, Card[]> pool, Power gain = null, Action<Card> configure = null)
        {
            cards.Add(id, new CardDef(new Power { Trigger = Shift(id, recId, TriggerActivation.HAND, pool, gainId) }) { Configure = configure });
            cards.Add(recId, new CardDef(new Power
            {
                RetainInHeldForm = true,
                Enchant = new Enchant(),
                Trigger = Shift(id, recId, TriggerActivation.PLAY, pool, gainId)
            })
            { Configure = card => { card.Implemented = true; card.CopyHandTrigger = true; card.ExpiresOnHandExit = true; } });
            if (gainId != null) cards.Add(gainId, new CardDef(gain));
        }

        /// <summary>A controller enchantment that lasts N of its owner's turns (the count goes down at each of their turn ends; script data holds the turns left).</summary>
        internal static Trigger LastsTurns() => new Trigger(TriggerType.TURN_END)
        {
            SingleTask = Cust((game, controller, source, target) =>
            {
                if (!(source is Enchantment e)) return;
                int left = e[GameTag.TAG_SCRIPT_DATA_NUM_1] - 1;
                if (left <= 0) e.Remove(); else e[GameTag.TAG_SCRIPT_DATA_NUM_1] = left;
            })
        };

        /// <summary>The Demons the controller played this game that did not start in their deck, in the order played (one entry per play).</summary>
        internal static IEnumerable<PlayHistoryEntry> NonDeckDemonPlays(Controller controller) => controller.PlayHistory.ToList()
            .Where(e => e.SourceCard != null && e.SourceCard.Type == CardType.MINION && e.SourceCard.IsRace(Race.DEMON)
                && !controller.Game.HistoryFacts.Query.StartedInDeck(e.SourceId, controller.Id));
    }
}
