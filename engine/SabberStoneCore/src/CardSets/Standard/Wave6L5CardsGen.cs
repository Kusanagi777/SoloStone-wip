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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 6, batch L5: Murder at Castle Nathria (Wave6L5ACardsGen) and March of the Lich King (Wave6L5BCardsGen) cards that wave 4
    /// left out, and the hidden Core copies that wait on them (reprints). Shared pieces: Imps, choices among hand cards, the guess of a
    /// Suspicious card, Locations.
    /// </summary>
    public static class Wave6L5CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave6L5ACardsGen.AddAll(cards);
            Wave6L5BCardsGen.AddAll(cards);
            Wave6L5CCardsGen.AddAll(cards);
        }

        /// <summary>The tag that marks an Imp (Flustered Librarian, Vile Library, Impending Catastrophe, Imp-oster).</summary>
        internal const GameTag ImpTag = (GameTag)1965;
        internal static bool IsImp(Card card) => card != null && card[ImpTag] == 1;
        internal static int ImpCount(Controller controller) => controller.BoardZone.Count(m => IsImp(m.Card));

        /// <summary>A Location whose use runs the body (a friendly minion target, or none).</summary>
        internal static CardDef Loc(Action<Game, Controller, IEntity, IPlayable> body, LocationTargetKind kind = LocationTargetKind.None,
            Func<Controller, IPlayable, bool> when = null) =>
            new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = kind,
                    TargetCondition = when,
                    RequiresFreeSlot = false,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        body(game, controller, source, target);
                    })
                }
            }) { Configure = card => card.Implemented = true };

        /// <summary>Up to three different entities of the list, picked at random (the cards a "look at 3" choice shows).</summary>
        internal static List<int> RandomIds(Game game, IEnumerable<IPlayable> from, int count = 3)
        {
            var picks = new List<IPlayable>(from);
            var ids = new List<int>();
            while (picks.Count > 0 && ids.Count < count)
            {
                var pick = PickOne(game, picks);
                ids.Add(pick.Id);
                picks.Remove(pick);
            }
            return ids;
        }

        /// <summary>A choice of the entities for the controller; the follow-up gets the one chosen. False when there is nothing to choose.</summary>
        internal static bool ChooseAmong(Controller controller, IEntity source, List<int> ids, Action<Game, Controller, IEntity, IPlayable, int[]> follow, int[] data = null)
        {
            if (ids.Count == 0) return false;
            // A choice made while another one resolves joins the chain behind it (as CreateChoiceCards does for cards).
            var choice = new Choice(controller)
            {
                ChoiceType = ChoiceType.GENERAL,
                ChoiceAction = ChoiceAction.STACK,
                Choices = ids,
                SourceId = source.Id,
                AfterChooseTask = FollowUp(follow, data ?? new int[0])
            };
            if (controller.Choice != null)
            {
                var next = controller.Choice;
                while (next.NextChoice != null) next = next.NextChoice;
                next.NextChoice = choice;
            }
            else controller.Choice = choice;
            return true;
        }

        /// <summary>The entity goes from its zone to the other controller's deck (shuffled); a fresh copy of the card for a played entity.</summary>
        internal static void ShuffleIntoDeckOf(Controller owner, IEntity source, IPlayable card)
        {
            if (card == null) return;
            var from = card.Controller;
            if (card.Zone == from.HandZone) from.HandZone.Remove(card);
            else if (card.Zone == from.DeckZone) from.DeckZone.Remove(card);
            else return;
            from.SetasideZone.Add(card);
            owner.DeckZone.AddGenerated(card.Card, source, shuffle: true);
        }
    }
}
