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
using static SabberStoneCore.CardSets.Standard.Wave4M7PathCardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M14CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M17 (the last of the wave): The Great Dark Beyond (GDB_ and the StarCraft SC_ cards) and Caverns of Time (WON_).
    /// Wave4M17ACardsGen: GDB minions and weapons; Wave4M17BCardsGen: GDB spells; Wave4M17CCardsGen: SC_ and WON_ cards; this file holds the shared
    /// pieces. "Draenei" is the race; Zerg and Protoss are the cards' own tags (3457 and 3469, spells included). Left out: see the report.
    /// </summary>
    public static class Wave4M17CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M17ACardsGen.AddAll(cards);
            Wave4M17BCardsGen.AddAll(cards);
            Wave4M17CCardsGen.AddAll(cards);
        }

        internal const GameTag ZergTag = (GameTag)3457;
        internal const GameTag ProtossTag = (GameTag)3469;
        /// <summary>The Controller tag that keeps the hand position a Crewmate was played from.</summary>
        internal const GameTag CrewmatePosition = (GameTag)35172;

        /// <summary>The Cost a card was played for (plus one, so that unset reads as unknown): kept on the entity for the cards that read "if this costs (0)".</summary>
        internal const GameTag PlayedCostTag = (GameTag)35173;
        private static readonly string[] CostReaders = { "GDB_137", "GDB_138", "GDB_139", "SC_783" };

        internal static void CapturePlayedCost(IPlayable source, int cost)
        {
            if (CostReaders.Any(id => source.Card.IsSameCardAs(Cards.FromId(id)))) source[PlayedCostTag] = cost + 1;
        }

        /// <summary>True when the card was played for no Mana.</summary>
        internal static bool PlayedFree(IEntity source) => source[PlayedCostTag] == 1;

        internal static bool IsDraenei(IPlayable p) => p is Minion && p.Card.IsRace(Race.DRAENEI);
        internal static bool IsDraeneiCard(Card c) => c.Type == CardType.MINION && c.IsRace(Race.DRAENEI);
        internal static bool IsZergCard(Card c) => c != null && c[ZergTag] == 1;
        internal static bool IsProtossCard(Card c) => c != null && c[ProtossTag] == 1;
        internal static bool IsZerg(IPlayable p) => p != null && IsZergCard(p.Card);
        internal static bool IsProtoss(IPlayable p) => p != null && IsProtossCard(p.Card);
        internal static bool IsDemonMinion(IPlayable p) => p is Minion && p.Card.IsRace(Race.DEMON);

        /// <summary>The Cost enchantment rows reused for fixed amounts (the same rows earlier batches use).</summary>
        internal const string Less1 = "BAR_536e", Less2 = "TOY_355e2", Less3 = "AV_223e", Less4 = "RLK_217e2", Less5 = "BT_127e", Set1 = "JAM_019e";

        internal static readonly string[] CrewIds =
            { "GDB_471t", "GDB_471t2", "GDB_471t3", "GDB_471t4", "GDB_471t5", "GDB_471t6", "GDB_471t7", "GDB_471t8" };

        internal static bool IsCrewCard(Card c) => c != null && CrewIds.Any(id => c.IsSameCardAs(Cards.FromId(id)));
        internal static bool IsCrew(IPlayable p) => p != null && IsCrewCard(p.Card);

        /// <summary>The enchantment row on the controller that, for the next card(s) the controller plays that satisfy the filter, runs the effect on the card
        /// once it is played (the number of cards is the row's script data, 1 when unset). The card that created the row never counts.</summary>
        internal static CardDef AfterNext(Func<IPlayable, bool> filter, Action<Game, Controller, Enchantment, IPlayable> effect, Func<IPlayable, bool> cost = null, int reduce = 0, int overload = 0) =>
            new CardDef(new Power
            {
                Aura = cost == null ? null : new Aura(AuraType.HAND, Effects.ReduceCost(reduce)) { Restless = true, Condition = new SelfCondition(me => cost(me)) },
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => filter(me)),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || target == null) return;
                        if (e.Creator != null && e.Creator.Id == target.Id) return;
                        effect?.Invoke(game, controller, e, target);
                        if (overload > 0) controller.OverloadOwed += overload;
                        int left = e[GameTag.TAG_SCRIPT_DATA_NUM_1];
                        if (left > 1) e[GameTag.TAG_SCRIPT_DATA_NUM_1] = left - 1;
                        else e.Remove();
                    })
                }
            });

        /// <summary>Gives a hand card (new entity) of the pool, with a cost enchantment row when asked.</summary>
        internal static IPlayable GetRandom(Game game, Controller controller, IEntity source, CardType type, Func<Card, bool> where, string costRow = null)
        {
            var got = AddRandomToHand(game, controller, source, PoolOf(source, type, CardClass.INVALID, where));
            if (got != null && costRow != null) Enchant(game, costRow, source, got);
            return got;
        }

        /// <summary>Gives Rush to a minion that is summoned this turn (it may attack minions at once).</summary>
        internal static void GrantRush(Minion m)
        {
            m[GameTag.RUSH] = 1;
            if (m.NumAttacksThisTurn == 0) m.IsExhausted = false;
        }

        /// <summary>The cards of a StarCraft family a card may generate: collectible, implemented, legal in the format, wave gated (the match's random pool holds no card of this wave).</summary>
        internal static Card[] FamilyPool(IEntity source, CardType type, Func<Card, bool> where) => Cards.All.Where(c => c.Type == type && c.Collectible && c.Implemented
            && Cards.IsFormatLegal(c, source.Game.FormatType) && SabberStoneCore.CardSets.Client.WaveGate.Implemented(c) && !source.Game.BlocksGenerated(c) && where(c)
            && RetailGeneratable(source, c)).GroupBy(c => c.Identity).Select(g => g.First()).ToArray();

        /// <summary>The retail generation bans a Cards.All pool applies: no Titan; an Invoke card or Galakrond only for a player who started with one;
        /// a card of the C'Thun group only for a player who started with one (cards wave 10, the owner's rule).</summary>
        internal static bool RetailGeneratable(IEntity source, Card c) => TitanRules.Generatable(c) && InvokeRules.Generatable(c, InvokeRules.StartedWithInvoke(source.Controller))
            && Wave10Rules.CthunGeneratable(c, Wave10Rules.StartedWithCthun(source.Controller));

        /// <summary>The CARD_SET value of The Great Dark Beyond (the current expansion, never "from the past").</summary>
        internal const int GreatDarkBeyondSet = 1935;

        /// <summary>Cards "from the past" / "from an older timeline": collectible, implemented cards that are not legal in Standard (whatever the match's format), wave gated.</summary>
        internal static Card[] PastPool(IEntity source, CardType type, Func<Card, bool> where) => Cards.All.Where(c => c.Type == type && c.Collectible && c.Implemented
            && c[GameTag.CARD_SET] != GreatDarkBeyondSet && !Cards.IsFormatLegal(c, FormatType.FT_STANDARD) && SabberStoneCore.CardSets.Client.WaveGate.Implemented(c) && !source.Game.BlocksGenerated(c) && where(c)
            && RetailGeneratable(source, c))
            .GroupBy(c => c.Identity).Select(g => g.First()).ToArray();

        internal static IPlayable GetFromFamily(Game game, Controller controller, IEntity source, CardType type, Func<Card, bool> where)
            => AddRandomToHand(game, controller, source, FamilyPool(source, type, where));

        internal static IPlayable DrawZerg(Game game, Controller controller) => DrawWhere(game, controller, p => IsZerg(p));

        /// <summary>The lasting "this game" cost cut of the Zerg/Protoss and Libram cards: a hand aura on the controller.</summary>
        internal static CardDef CostsLessThisGame(Func<IPlayable, bool> filter, int n) => new CardDef(new Power
        {
            Aura = new Aura(AuraType.HAND, Effects.ReduceCost(n)) { Restless = true, Condition = new SelfCondition(me => filter(me)) }
        });

        internal static void Crewmate(Game game, Controller controller, IEntity source, int bonusIndex = -1)
        {
            int i = bonusIndex;
            if (i < 0) { game.OnRandomHappened(true); i = game.Random.Next(CrewIds.Length); }
            AddCardToHand(controller, Cards.FromId(CrewIds[i]));
        }

        /// <summary>The Crewmates adjoining the hand position a Crewmate was played from: the unbroken runs of Crewmates on both sides.</summary>
        internal static void SummonAdjoiningCrew(Game game, Controller controller, IEntity source)
        {
            int pos = controller[CrewmatePosition];
            var hand = controller.HandZone.ToList();
            var list = new List<IPlayable>();
            for (int i = pos - 1; i >= 0 && i < hand.Count && IsCrew(hand[i]); i--) list.Add(hand[i]);
            for (int i = pos; i < hand.Count && i >= 0 && IsCrew(hand[i]); i++) list.Add(hand[i]);
            foreach (var p in list) SummonFromHand(game, controller, source, p);
        }

    }
}
