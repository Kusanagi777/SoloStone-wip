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
using static SabberStoneCore.CardSets.Standard.Wave4M14CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M16: Perils in Paradise (VAC_ and WORK_ cards; Wave4M16ACardsGen: minions and weapons, Wave4M16BCardsGen: spells,
    /// Drinks and Locations; this file holds their shared pieces). Cards "from another class" are the non-Neutral cards of a class other than
    /// the hero's (Tourists: the deck rules of the engine are not touched). Left out: the cards that need a mechanic the engine lacks (see the report).
    /// </summary>
    public static class Wave4M16CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M16ACardsGen.AddAll(cards);
            Wave4M16BCardsGen.AddAll(cards);
        }

        /// <summary>A card of a class other than the hero's (a Neutral card is not).</summary>
        internal static bool OtherClassCard(Controller controller, Card card) =>
            card != null && card.Class != CardClass.NEUTRAL && card.Class != CardClass.INVALID && card.Class != controller.HeroClass;

        internal static bool OtherClass(IPlayable p) => OtherClassCard(p.Controller, p.Card);

        internal static bool AnyFrozen(Game game) =>
            new[] { game.Player1, game.Player2 }.Any(c => c.Hero.IsFrozen || c.BoardZone.Any(m => m.IsFrozen));

        /// <summary>The next stage of a Drink goes to the hand after the cast.</summary>
        internal static void NextDrink(Controller controller, string nextId)
        {
            if (nextId != null) AddCardToHand(controller, Cards.FromId(nextId));
        }

        /// <summary>Drink spells with their stage rows: a Drink returns to the hand in its next stage when cast.</summary>
        internal static void AddDrink(Dictionary<string, CardDef> cards, string[] chain, Dictionary<PlayReq, int> reqs, Action<Game, Controller, IEntity, IPlayable> body)
        {
            for (int i = 0; i < chain.Length; i++)
            {
                string next = i + 1 < chain.Length ? chain[i + 1] : null;
                var power = new Power
                {
                    PowerTask = Cust((game, controller, source, target) =>
                    {
                        body(game, controller, source, target);
                        NextDrink(controller, next);
                    })
                };
                cards.Add(chain[i], reqs == null ? new CardDef(power) : new CardDef(reqs, power));
            }
        }

        /// <summary>The Drinks a Drink Server can hand out (first stage).</summary>
        internal static readonly string[] DrinkIds = { "VAC_323", "VAC_404", "VAC_520", "VAC_951" };

        /// <summary>A Location that reopens after an event of the trigger type (the event's source is given to the filter).</summary>
        internal static CardDef ReopeningLocation(Action<Game, Controller, IEntity, IPlayable> body, TriggerType type, Func<Game, IEntity, IPlayable, bool> when, Dictionary<PlayReq, int> reqs = null)
        {
            var power = new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.None,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        body(game, controller, source, target);
                    })
                },
                Trigger = new Trigger(type)
                {
                    TriggerSource = type == TriggerType.AFTER_ATTACK || type == TriggerType.ARMOR ? TriggerSource.HERO : TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var ev = target ?? EventSource(game);
                        if (when(game, source, ev) && source is BoardObject loc && loc.Zone == controller.BoardZone) LocationRules.Reopen(loc);
                    })
                }
            };
            return new CardDef(power) { Configure = card => card.Implemented = true };
        }

        /// <summary>The Locations a card may create: collectible, implemented, legal in the match's format (the random pool leaves Locations out).</summary>
        internal static Card[] LocationPool(IEntity source) => Cards.All.Where(c => c.Type == CardType.LOCATION && c.Collectible && c.Implemented
            && Cards.IsFormatLegal(c, source.Game.FormatType) && SabberStoneCore.CardSets.Client.WaveGate.Implemented(c) && !source.Game.BlocksGenerated(c))
            .GroupBy(c => c.Identity).Select(g => g.First()).ToArray();

        internal static bool IsBattlecryMinion(IPlayable p) => p is Minion && p.Card[GameTag.BATTLECRY] == 1;

        internal static void FreezeOrHit(Game game, IEntity source, ICharacter c, int damage)
        {
            if (c.IsFrozen) Dmg(source, c, damage, false);
            else c.IsFrozen = true;
        }

        /// <summary>Draws the lowest (or highest) Cost card of the deck.</summary>
        internal static IPlayable DrawByCost(Game game, Controller controller, bool highest)
        {
            if (controller.DeckZone.Count == 0) return Generic.Draw(controller);
            int cost = highest ? controller.DeckZone.Max(p => p.Cost) : controller.DeckZone.Min(p => p.Cost);
            return DrawWhere(game, controller, p => p.Cost == cost);
        }
    }
}
