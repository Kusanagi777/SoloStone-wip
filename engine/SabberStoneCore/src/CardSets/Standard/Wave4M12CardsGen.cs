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
    /// Cards wave 4, batch M12: Festival of Legends (ETC_ and JAM_ cards; Wave4M12ACardsGen: minions, Wave4M12BCardsGen: spells, weapons and
    /// Locations, Wave4M12CCardsGen: the JAM_ cards; this file holds their shared pieces). Comments: id, type, the template. The weapons that
    /// improve "while equipped" count in their own script data (TAG_SCRIPT_DATA_NUM_1, which starts at the row's value). Finale does not occur
    /// in this set; Harmonic / Dissonant cards swap in hand as Wave 2's Harmonic Mood does.
    /// </summary>
    public static class Wave4M12CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M12ACardsGen.AddAll(cards);
            Wave4M12BCardsGen.AddAll(cards);
            Wave4M12CCardsGen.AddAll(cards);
        }

        /// <summary>True when the minion is the only one of its controller's board (a battlecry "if you control no other minions").</summary>
        internal static bool Alone(Controller controller, IEntity source) => controller.BoardZone.All(m => m == source);

        /// <summary>The task runs only when the source's controller has no other minions.</summary>
        internal static ISimpleTask WhenAlone(Action<Game, Controller, IEntity, IPlayable> body) =>
            Cust((game, controller, source, target) => { if (Alone(controller, source)) body(game, controller, source, target); });

        /// <summary>Fatigue damage as when drawing from an empty deck (the counter advances); the damage taken.</summary>
        internal static int TakeFatigue(Game game, Controller controller)
        {
            int damage = controller.Hero.Fatigue == 0 ? 1 : controller.Hero.Fatigue + 1;
            controller.Hero.Fatigue = damage;
            using (game.Facts.Fatigue())
                Generic.DamageCharFunc(controller.Hero, controller.Hero, damage, false);
            return damage;
        }

        /// <summary>The stat enchantment row that adds the numbers of its script data (num1 Attack, num2 Health).</summary>
        internal static CardDef Stats => ScriptStats;

        /// <summary>One minion of each different type among the items, picked at random in each type (a minion of every type counts
        /// for itself: an All-type minion stands alone).</summary>
        internal static List<T> OnePerType<T>(Game game, IEnumerable<T> items) where T : IPlayable
        {
            var picks = new List<T>();
            var list = items.ToList();
            foreach (var group in list.Where(x => MainRace(x.Card) != Race.INVALID && !x.Card.IsRace(Race.ALL)).GroupBy(x => MainRace(x.Card)))
                picks.Add(PickOneStruct(game, group.ToList()));
            picks.AddRange(list.Where(x => x.Card.IsRace(Race.ALL)));
            return picks;
        }

        internal static Race MainRace(Card c) => c.Races.Count > 0 ? c.Races[0] : Race.INVALID;

        private static T PickOneStruct<T>(Game game, List<T> items)
        {
            if (items.Count == 1) return items[0];
            game.OnRandomHappened(true);
            return items[game.Random.Next(items.Count)];
        }

        /// <summary>The number of different minion types among the cards of the controller's board (an All-type minion counts as one).</summary>
        internal static int DifferentTypes(IEnumerable<IPlayable> minions) =>
            minions.Where(m => MainRace(m.Card) != Race.INVALID).Select(m => m.Card.IsRace(Race.ALL) ? Race.ALL : MainRace(m.Card)).Distinct().Count();

        /// <summary>The cards the controller played this game, other than the entity itself (the play history).</summary>
        internal static IEnumerable<Card> PlayedCards(Controller controller, int exceptId) =>
            controller.PlayHistory.Where(e => e.SourceCard != null && e.SourceId != exceptId).Select(e => e.SourceCard);

        /// <summary>The count a weapon keeps in its script data (starts at the row's value).</summary>
        internal static int Count(IEntity weapon) => Math.Max(1, weapon[GameTag.TAG_SCRIPT_DATA_NUM_1]);

        internal static void Bump(IEntity weapon, int by = 1) => weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] = Count(weapon) + by;

        /// <summary>A trigger of a weapon that improves its count (a friendly event of the weapon's controller while equipped). The condition
        /// reads the entity of the event (the card played, the hero hit...); the weapon's own play never counts.</summary>
        internal static Trigger Improves(TriggerType type, Func<IPlayable, Game, bool> when = null, TriggerSource from = TriggerSource.FRIENDLY) =>
            new Trigger(type)
            {
                TriggerSource = from,
                Condition = when == null ? null : new SelfCondition(sender => when(sender, sender.Game)),
                SingleTask = Cust((game, controller, source, target) => { if (target == null || target.Id != source.Id) Bump(source); })
            };

        /// <summary>The event source of the running event when it is not the entity itself.</summary>
        internal static IPlayable EventSource(Game game) => game.CurrentEventData?.EventSource;

        /// <summary>A Location whose activation takes no target.</summary>
        internal static CardDef LocationNoTarget(Action<Game, Controller, IEntity, IPlayable> body) =>
            new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.None,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        body(game, controller, source, target);
                    })
                }
            }) { Configure = card => card.Implemented = true };

        /// <summary>Moves a card of the opponent... a copy of each card of the list to the hand.</summary>
        internal static IPlayable AddCardToHand(Controller controller, Card card)
        {
            if (controller.HandZone.IsFull) return null;
            var entity = Entity.FromCard(controller, card);
            Generic.AddHandPhase.Invoke(controller, entity);
            return entity;
        }
    }
}
