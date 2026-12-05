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
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M13: Showdown in the Badlands (DEEP_ and WW_ cards; Wave4M13ACardsGen: the DEEP_ cards, Wave4M13BCardsGen: the WW_
    /// minions, Wave4M13CCardsGen: the WW_ spells and weapons; this file holds their shared pieces). Excavate and Quickdraw do not occur in the
    /// rows of this batch. Bonus Effects are the engine's (BonusEffects.Pool). "Turns in a row you've played an Elemental" counts the turns of
    /// the play history, the current turn included once an Elemental was played in it.
    /// </summary>
    public static class Wave4M13CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M13ACardsGen.AddAll(cards);
            Wave4M13BCardsGen.AddAll(cards);
            Wave4M13CCardsGen.AddAll(cards);
        }

        internal static Action<Card> UsesHistory => card => card.ConsumesHistory = true;

        /// <summary>True when the playable is the card of the id (the engine's identity rule: reprints count as the same card).</summary>
        internal static bool IsCard(IPlayable p, string id) => p != null && p.Card.IsSameCardAs(Cards.FromId(id));

        /// <summary>The number of own turns in a row (the current one counts once an Elemental was played in it) in which the controller played an Elemental.</summary>
        internal static int ElementalStreak(IPlayable p, bool countsCurrent = false)
        {
            var game = p.Game;
            var turns = game.HistoryFacts.Query.Plays()
                .Where(f => f.ControllerId == p.Controller.Id && f.CardType == CardType.MINION && f.Races.Any(r => r == Race.ELEMENTAL || r == Race.ALL))
                .Select(f => f.Turn).ToHashSet();
            if (countsCurrent) turns.Add(game.Turn);
            int turn = game.Turn, n = 0;
            if (!turns.Contains(turn)) turn -= 2;
            while (turn > 0 && turns.Contains(turn)) { n++; turn -= 2; }
            return n;
        }

        /// <summary>Deal 4 damage to the lowest Health enemy (Barrel of Sludge).</summary>
        internal static void BarrelBlast(Game game, Controller controller, IEntity source, bool spell = false)
        {
            var targets = LivingEnemies(controller);
            if (targets.Count == 0) return;
            int low = targets.Min(t => t.Health);
            var pick = PickOne(game, targets.Where(t => t.Health == low).ToList());
            if (pick != null) Generic.DamageCharFunc((IPlayable)source, pick, 4, spell);
        }

        internal static void FuelDraw(Controller controller)
        {
            Generic.Draw(controller);
            Generic.Draw(controller);
        }

        /// <summary>A card of a hand or deck is destroyed: the cards that act "when destroyed" (Barrel of Sludge, Furnace Fuel) do.</summary>
        internal static void DestroyCard(Game game, IPlayable card)
        {
            if (card == null) return;
            var owner = card.Controller;
            Generic.RemoveFromZone(owner, card);
            Wave9Rules.CardDestroyed(game);
            if (IsCard(card, "WW_044t")) BarrelBlast(game, owner, card);
            else if (IsCard(card, "WW_441")) FuelDraw(owner);
        }

        /// <summary>The bottom cards of the deck (the deck zone lists the bottom first).</summary>
        internal static List<IPlayable> BottomCards(Controller controller, int n) => controller.DeckZone.Take(n).ToList();

        internal static void GiveBarrel(Controller controller, IEntity source) => AddCardToHand(controller, Cards.FromId("WW_044t"));


        /// <summary>The Bonus Effect keyword of the index of the chameleon / bandit tokens (1..8: Divine Shield, Taunt, Rush, Windfury, Elusive, Poisonous, Lifesteal, Reborn).</summary>
        internal static GameTag BonusTag(int index)
        {
            switch (index)
            {
                case 1: return GameTag.DIVINE_SHIELD;
                case 2: return GameTag.TAUNT;
                case 3: return GameTag.RUSH;
                case 4: return GameTag.WINDFURY;
                case 5: return BonusEffects.Elusive;
                case 6: return GameTag.POISONOUS;
                case 7: return GameTag.LIFESTEAL;
                default: return GameTag.REBORN;
            }
        }

        /// <summary>The enchantment row that makes the next card of the filter cost (n) less, then ends (an Aura of the hand and a trigger that removes the row).</summary>
        internal static CardDef NextCostsLess(int n, Func<IPlayable, bool> filter) => new CardDef(new Power
        {
            Aura = new Aura(AuraType.HAND, Effects.ReduceCost(n)) { Restless = true, Condition = new SelfCondition(me => filter(me)) },
            Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
            {
                TriggerSource = TriggerSource.FRIENDLY,
                Condition = new SelfCondition(me => filter(me)),
                SingleTask = Cust((game, controller, source, target) => { if (source is Enchantment e) e.Remove(); })
            }
        });

        internal static IPlayable AddWithScript(Controller controller, string cardId, int value)
        {
            var entity = AddCardToHand(controller, Cards.FromId(cardId));
            if (entity != null) entity[GameTag.TAG_SCRIPT_DATA_NUM_1] = value;
            return entity;
        }

        internal static bool IsDragon(IPlayable p) => p is Minion && p.Card.IsRace(Race.DRAGON);
        internal static bool IsElementalCard(Card c) => c.IsRace(Race.ELEMENTAL);
        internal static bool IsNagaMinion(IPlayable p) => p is Minion m && m.IsRace(Race.NAGA);

        /// <summary>A random minion of a given Cost summoned (for the effects "summon a random n-Cost minion").</summary>
        internal static Minion SummonRandomCost(Game game, Controller controller, IEntity source, Func<Card, bool> where, SummonSide side)
        {
            var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, where));
            return pick != null && !controller.BoardZone.IsFull ? Summon(game, controller, source, pick.Id, side) : null;
        }

        internal static ICharacter LowestEnemy(Game game, Controller controller)
        {
            var targets = LivingEnemies(controller);
            if (targets.Count == 0) return null;
            int low = targets.Min(t => t.Health);
            return PickOne(game, targets.Where(t => t.Health == low).ToList());
        }
    }
}
