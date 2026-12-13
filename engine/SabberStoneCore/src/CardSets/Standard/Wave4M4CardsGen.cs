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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M4 (CardSets.Client.AddedCards.Wave4): Forged in the Barrens, its mini-set and the Treasure Fiend event card
    /// (Wave4M4BarrensCardsGen, Wave4M4ClassCardsGen, Wave4M4DungeoneerCardsGen; this file holds their shared pieces). The Rank-up spells
    /// (Rank 1 to 3) change their card in the hand by RankRules. Each card is written from the engine's existing card or task named in
    /// its comment. Comments: id, type, cost/attack/health, the template.
    /// </summary>
    public static class Wave4M4CardsGen
    {
        /// <summary>The tag every Poison spell carries (Deadly Poison and the other Rogue Poisons).</summary>
        internal const GameTag PoisonTag = (GameTag)1623;

        internal static Dictionary<PlayReq, int> SlotReq => new Dictionary<PlayReq, int> { { PlayReq.REQ_NUM_MINION_SLOTS, 1 } };
        internal static Dictionary<PlayReq, int> AnyTarget => Req(PlayReq.REQ_TARGET_TO_PLAY);

        internal static bool IsPoison(Card card) => card.Type == CardType.SPELL && card[PoisonTag] != 0;
        internal static bool IsNature(IPlayable p) => p is Spell && SabberStoneCore.CardSets.Client.Sets.PrimordialOverseer.IsNatureSpell(p.Card);
        internal static bool IsNatureCard(Card c) => SabberStoneCore.CardSets.Client.Sets.PrimordialOverseer.IsNatureSpell(c);
        internal static bool IsHoly(IPlayable p) => SabberStoneCore.CardSets.Client.Sets.VeteranWarmedic.IsHoly(p);
        internal static bool IsFrost(Card c) => SabberStoneCore.CardSets.Client.Sets.HarbingerOfWinter.IsFrost(c);
        internal static bool IsFrostSpell(IPlayable p) => p is Spell && IsFrost(p.Card);
        internal static bool IsShadow(IPlayable p) => p is Spell && p.Card[GameTag.SPELL_SCHOOL] == 6;

        /// <summary>The play requirements of a card that targets "a minion" only when the condition holds (the target is asked for only then).</summary>
        internal static Action<Card> TargetsWhen(Func<Controller, bool> available) => card => card.TargetingAvailabilityPredicate = (controller, _) => available(controller);

        internal static ISimpleTask Outcast(ISimpleTask task) => ComplexTask.Create(
            new ConditionTask(EntityType.SOURCE, new SelfCondition(p => OutcastRules.PlayedFromEdge(p))),
            new FlagTask(true, task));

        /// <summary>A random element of the list; the match is told only when there was a real choice.</summary>
        internal static T PickOne<T>(Game game, IReadOnlyList<T> items) where T : class
        {
            if (items == null || items.Count == 0) return null;
            if (items.Count == 1) return items[0];
            game.OnRandomHappened(true);
            return items[game.Random.Next(items.Count)];
        }

        /// <summary>Draws a random card of the deck that satisfies the filter and returns it (null when nothing was drawn).</summary>
        internal static IPlayable DrawWhere(Game game, Controller controller, Func<IPlayable, bool> filter)
        {
            var pick = PickOne(game, controller.DeckZone.Where(filter).ToList());
            if (pick == null) return null;
            var drawn = Generic.Draw(controller, pick);
            return drawn != null && drawn.Zone == controller.HandZone ? drawn : null;
        }

        /// <summary>The first few different cards of the list, picked at random (a Discover's offer).</summary>
        internal static Card[] Offer(Game game, IEnumerable<Card> pool, int count = 3)
        {
            var remaining = pool.GroupBy(c => c.Identity).Select(g => g.First()).ToList();
            var offers = new List<Card>();
            while (remaining.Count > 0 && offers.Count < count)
            {
                var pick = remaining.Choose(game.Random);
                offers.Add(pick);
                remaining.Remove(pick);
            }
            if (offers.Count > 0) game.OnRandomHappened(true);
            return offers.ToArray();
        }

        /// <summary>A Discover of the cards: the one chosen goes to the hand and then through <paramref name="after"/>.
        /// <paramref name="discover"/> false: a choice the card's text does not call a Discover (TSC_641 Queen Azshara "choose an Ancient Relic").</summary>
        internal static void DiscoverToHand(Game game, Controller controller, IEntity source, Card[] offers, Action<Game, Controller, IEntity, IPlayable, int[]> after = null, int[] data = null, bool discover = true)
        {
            if (offers.Length == 0) return;
            Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, FollowUp(after, data));
            // Cards wave 6: a Discover is recorded in the history (cards that count or react to Discovers: Alien Encounters, Rangari Scout)
            if (discover && controller.Choice != null) game.Facts.MarkDiscover(controller);
        }

        /// <summary>
        /// The follow-up of a choice, registered under its key while the definitions are built (call it from AddAll, never from a
        /// running script): the snapshot names it, so a game can be saved while the choice is pending. What the follow-up needs of the
        /// moment (entity ids, asset ids, counters) travels as numbers in <c>data</c>, never as a captured entity.
        /// </summary>
        internal static Action<Game, Controller, IEntity, IPlayable, int[]> Follow(string key, Action<Game, Controller, IEntity, IPlayable, int[]> after) => ChoiceFollows.Register(key, after);

        /// <summary>The task that runs the registered follow-up with the numbers (null without a follow-up).</summary>
        internal static ISimpleTask FollowUp(Action<Game, Controller, IEntity, IPlayable, int[]> after, int[] data = null, bool requireChosen = true) =>
            after == null ? null : new ChoiceFollowTask(after, data, requireChosen);

        /// <summary>The asset ids of the cards (they go through <see cref="FollowUp"/> as numbers).</summary>
        internal static int[] AssetIds(IEnumerable<Card> cards) => cards.Select(c => c.AssetId).ToArray();

        /// <summary>The cards of the asset ids.</summary>
        internal static IEnumerable<Card> CardsOf(IEnumerable<int> assetIds) => assetIds.Select(Cards.FromAssetId);

        /// <summary>A random card of the match's pool of the class (INVALID: any) and type.</summary>
        internal static Card[] PoolOf(IEntity source, CardType type, CardClass cardClass, Func<Card, bool> where) =>
            RandomCardTask.GetCardList(source, type, cardClass).Where(where).ToArray();

        /// <summary>Gives the card of the pool to the hand, a new entity (null when the hand is full or the pool empty).</summary>
        internal static IPlayable AddRandomToHand(Game game, Controller controller, IEntity source, Card[] pool)
        {
            if (pool.Length == 0 || controller.HandZone.IsFull) return null;
            var entity = Entity.FromCard(controller, PickOne(game, pool));
            Generic.AddHandPhase.Invoke(controller, entity);
            return entity;
        }

        internal static IEnumerable<ICharacter> EnemyCharacters(Controller controller) =>
            controller.Opponent.BoardZone.Cast<ICharacter>().Concat(new ICharacter[] { controller.Opponent.Hero });

        /// <summary>The Enchant helper of batch M3 on a list of targets.</summary>
        internal static void EnchantAll(Game game, string enchantmentId, IEntity creator, IEnumerable<IPlayable> targets)
        {
            foreach (var target in targets.ToArray()) Enchant(game, enchantmentId, creator, target);
        }

        /// <summary>The enchantment row that gives +n/+n.</summary>
        internal static CardDef PlusPlus(int n) => new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(n)) });

        /// <summary>The enchantment row that makes the card cost n less.</summary>
        internal static CardDef CostsLess(int n) => new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(n)) });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M4BarrensCardsGen.AddAll(cards);
            Wave4M4ClassCardsGen.AddAll(cards);
            Wave4M4DungeoneerCardsGen.AddAll(cards);
        }
    }
}
