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
using static SabberStoneCore.CardSets.Standard.Wave4M8CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M9: Voyage to the Sunken City (Wave4M9ACardsGen: the TID_ cards; Wave4M9BCardsGen, Wave4M9CCardsGen: the TSC_ cards;
    /// this file holds their shared pieces). Comments: id, type, the template. Naga is Race.NAGA; "while holding" reads the history.
    /// </summary>
    public static class Wave4M9CardsGen
    {
        internal static Card FactCard(HistoryCardFact f) => f.DefinitionKnown ? f.Definition.ReadDefinition() : null;

        /// <summary>The sequence number at which the card last entered its controller's hand (0: unknown).</summary>
        internal static long HeldSince(IPlayable card)
        {
            var entered = card.Game.HistoryFacts.Query.HandEntries().LastOrDefault(f => f.EntityId == card.Id);
            return entered?.Sequence ?? 0;
        }

        /// <summary>The spells the controller cast since the card entered the hand (the card itself excluded), as cards.</summary>
        internal static List<Card> HeldCasts(IPlayable card)
        {
            long since = HeldSince(card);
            return card.Game.HistoryFacts.Query.Casts().Where(f => f.ControllerId == card.Controller.Id && f.Sequence > since && f.EntityId != card.Id
                && f.CasterKind == HistoryCastKind.Player && f.Outcome == HistoryCastOutcome.Completed).Select(FactCard).Where(c => c != null).ToList();
        }

        internal static bool CastWhileHolding(IPlayable card, Func<Card, bool> kind) => HeldCasts(card).Any(kind);

        /// <summary>Nagas the controller played since the card entered the hand.</summary>
        internal static int NagasHeld(IPlayable card)
        {
            long since = HeldSince(card);
            return card.Game.HistoryFacts.Query.Plays().Count(f => f.ControllerId == card.Controller.Id && f.Sequence > since && f.EntityId != card.Id
                && f.CardType == CardType.MINION && f.Races.Contains(Race.NAGA));
        }

        internal static bool IsFelCard9(Card c) => SabberStoneCore.CardSets.Client.Sets.FelfireBlaze.IsFelCard(c);
        internal static bool IsHolyCard9(Card c) => SabberStoneCore.CardSets.Client.Sets.VeteranWarmedic.IsHolyCard(c);
        internal static bool NatureHeld(IPlayable p) => CastWhileHolding(p, IsNatureCard);
        internal static bool HolyHeld(IPlayable p) => CastWhileHolding(p, IsHolyCard9);
        internal static bool FelHeld(IPlayable p) => CastWhileHolding(p, IsFelCard9);
        internal static bool ShadowHeld(IPlayable p) => CastWhileHolding(p, IsShadowCard9);
        internal static bool IsShadowCard9(Card c) => c.Type == CardType.SPELL && c[GameTag.SPELL_SCHOOL] == 6;
        internal static bool SevenPirates(IPlayable p) => p.Game.HistoryFacts.Query.Summons().Count(f => f.ControllerId == p.Controller.Id
            && f.EntityId != p.Id && f.Races.Contains(Race.PIRATE)) >= 7;
        internal static bool NagaWhileHolding(IPlayable card) => NagasHeld(card) > 0;
        internal static bool ThreeCasts(IPlayable card) => HeldCasts(card).Count >= 3;
        internal static bool AnyCast(IPlayable card) => HeldCasts(card).Count >= 1;

        /// <summary>Configure of a card whose text asks for a history condition while the card is in the hand: the glow, and (when the
        /// effect takes a target only then) the targeting.</summary>
        internal static Action<Card> HeldRule(Func<IPlayable, bool> condition, bool targets = false) => card =>
        {
            card.ConsumesHistory = true;
            card.PoweredUpWhen(condition);
            if (targets) card.TargetingAvailabilityPredicate = (controller, c) => controller.HandZone.Any(h => h.Card.Id == c.Id && condition(h));
        };

        internal static Dictionary<PlayReq, int> EnemyTarget9 => Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_ENEMY_TARGET);
        internal static Dictionary<PlayReq, int> OptionalEnemyMinion => Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET);

        internal static CardDef Stats(int attack, int health) => new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(attack), Effects.Health_N(health)) });

        /// <summary>The Mana (cost paid) the controller spent on cards of the filter this game.</summary>
        internal static int ManaSpentOn(Controller controller, Func<Card, bool> filter) =>
            controller.Game.HistoryFacts.Query.Plays().Where(f => f.ControllerId == controller.Id && f.CardType == CardType.SPELL)
                .Where(f => { var c = FactCard(f); return c != null && filter(c); }).Sum(f => f.PaidCost);

        /// <summary>The pool a Discover draws from: cards of the controller's class and Neutral ones.</summary>
        internal static Card[] HeroPool(IEntity source, Controller controller, CardType type, Func<Card, bool> where) =>
            PoolOf(source, type, CardClass.INVALID, c => (c.Class == controller.HeroClass || c.Class == CardClass.NEUTRAL) && where(c));

        /// <summary>Puts the card of the controller's deck at the bottom.</summary>
        internal static void ToBottom(Controller controller, IPlayable card)
        {
            if (card.Zone != controller.DeckZone) return;
            controller.DeckZone.Remove(card);
            controller.DeckZone.Add(card, 0);
        }

        /// <summary>A new card at the bottom of the controller's deck ("Put a 'Sunken ...' on the bottom").</summary>
        internal static void AddToBottom(Game game, Controller controller, IEntity source, string cardId) =>
            controller.DeckZone.AddGenerated(Cards.FromId(cardId), source, 0);

        internal static ISimpleTask BottomTask(string cardId) => Cust((game, controller, source, target) => AddToBottom(game, controller, source, cardId));

        /// <summary>The Colossal minions (the generated pools leave them out): collectible bodies that are not Herald Colossals.</summary>
        internal static Card[] ColossalPool(IEntity source) => Cards.All.Where(c => c.Type == CardType.MINION && c.Collectible && c.Implemented
            && c.ColossalAppendageIds != null && c[(GameTag)2247] > 0 && c[(GameTag)4538] == 0
            && Cards.IsFormatLegal(c, source.Game.FormatType) && SabberStoneCore.CardSets.Client.WaveGate.Implemented(c) && !source.Game.BlocksGenerated(c))
            .GroupBy(c => c.Identity).Select(g => g.First()).ToArray();

        internal static List<ICharacter> FriendlyCharacters(Controller controller) =>
            controller.BoardZone.Cast<ICharacter>().Concat(new ICharacter[] { controller.Hero }).ToList();

        /// <summary>Damage split at random among the living enemies, one point at a time.</summary>
        internal static void SplitDamage(Game game, Controller controller, IEntity source, int amount, bool spell = false)
        {
            for (int i = 0; i < amount; i++)
            {
                var pick = PickOne(game, LivingEnemies(controller));
                if (pick == null) return;
                Generic.DamageCharFunc((IPlayable)source, pick, 1, spell);
            }
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M9ACardsGen.AddAll(cards);
            Wave4M9BCardsGen.AddAll(cards);
            Wave4M9CCardsGen.AddAll(cards);
        }
    }
}
