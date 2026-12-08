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
using static SabberStoneCore.CardSets.Standard.Wave4M6CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M16CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 6, batch L1 (CardSets.Client.AddedCards.Wave6): the Perils in Paradise cards wave 4's batch M16 left out (Wave6L1ACardsGen,
    /// Wave6L1BCardsGen, Wave6L1CCardsGen). Shared pieces: replaying a played card (Conman, Macaw, Sasquawk, Pet Parrot), upgradeable cards
    /// (Eruption, Cheese), cards that flip each turn in the hand (the Brochures), "Choose Thrice".
    /// </summary>
    public static class Wave6L1CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave6L1ACardsGen.AddAll(cards);
            Wave6L1BCardsGen.AddAll(cards);
            Wave6L1CCardsGen.AddAll(cards);
            Wave6L1DCardsGen.AddAll(cards);
            Wave6L1ECardsGen.AddAll(cards);
        }

        internal static void Run(ISimpleTask task, Game game, Controller controller, IEntity source, IPlayable target = null) =>
            task.Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });

        /// <summary>Plays a fresh copy of the card as an effect (targets and modes chosen at random, a minion's Battlecry included).</summary>
        internal static void Replay(Game game, Controller controller, IEntity source, Card card, bool preferEnemies = false)
        {
            if (card == null || game.State == State.COMPLETE) return;
            var copy = Entity.FromCard(controller, card, new EntityData { [GameTag.DISPLAYED_CREATOR] = source.Id }, controller.SetasideZone);
            AutoPlayRules.Play(copy, source, preferEnemies, battlecry: true);
        }

        internal static bool Playable(Card c) => c != null && (c.Type == CardType.MINION || c.Type == CardType.SPELL || c.Type == CardType.WEAPON
            || c.Type == CardType.LOCATION || c.Type == CardType.HERO);

        /// <summary>Adds the card to the top of the deck (generated, the controller's deck order: last is the top).</summary>
        internal static IPlayable AddOnTop(Controller controller, IEntity source, Card card) =>
            controller.DeckZone.AddGenerated(card, source, controller.DeckZone.Count);

        /// <summary>Moves a card of the deck or hand to the top of the deck.</summary>
        internal static void MoveToTop(Controller controller, IPlayable card)
        {
            if (card.Zone == controller.HandZone) { Generic.RemoveFromZone(controller, card); controller.DeckZone.Add(card); }
            else if (card.Zone == controller.DeckZone) { controller.DeckZone.Remove(card); controller.DeckZone.Add(card); }
        }

        /// <summary>Upgradeable cards count in their TAG_SCRIPT_DATA_NUM_1 (the "@" of their text).</summary>
        internal static void Upgrade(IPlayable card, int by = 1) => card[GameTag.TAG_SCRIPT_DATA_NUM_1] = card[GameTag.TAG_SCRIPT_DATA_NUM_1] + by;

        /// <summary>Damage the hero took on its owner's turns (health and armor), per damage event.</summary>
        internal static IEnumerable<DamageResolvedHistoryFact> OwnTurnHeroDamage(Controller controller) =>
            controller.Game.HistoryFacts.Query.Damage().Where(f => f.VictimType == CardType.HERO && f.VictimControllerId == controller.Id
                && f.ActiveControllerId == controller.Id && f.Amount > 0);

        internal static int LocationsUsed(Controller controller) =>
            controller.Game.HistoryFacts.Query.PlayerActions().Count(f => f.ControllerId == controller.Id && f.Kind == HistoryPlayerActionKind.ActivateLocation);

        /// <summary>Spell schools in the order the spells were cast while holding the card (distinct).</summary>
        internal static List<int> HeldSchools(IPlayable card) =>
            HeldCasts(card).Select(c => c[GameTag.SPELL_SCHOOL]).Where(s => s > 0).Distinct().ToList();

        /// <summary>Choose Thrice: three choices in a row from the same options, each applying its effect; the options' rows are never given out.</summary>
        internal static Action<Game, Controller, IEntity, IPlayable, int[]> ChooseThrice(string key, string[] optionIds,
            Action<Game, Controller, IEntity, string> apply)
        {
            Action<Game, Controller, IEntity, IPlayable, int[]> follow = null;
            follow = Follow(key, (game, controller, source, chosen, data) =>
            {
                if (chosen != null) apply(game, controller, source, chosen.Card.Id);
                int left = data[0] - 1;
                if (left <= 0 || game.State == State.COMPLETE) return;
                OfferThrice(game, controller, source, optionIds, left, follow, key);
            });
            return follow;
        }

        internal static void OfferThrice(Game game, Controller controller, IEntity source, string[] optionIds, int left,
            Action<Game, Controller, IEntity, IPlayable, int[]> follow, string key)
        {
            var offers = optionIds.Select(Cards.FromId).ToArray();
            Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers, FollowUp(follow, new[] { left }));
        }
    }
}
