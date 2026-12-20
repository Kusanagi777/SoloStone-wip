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
    /// Cards wave 6, batch L4 (CardSets.Client.AddedCards.Wave6): the Whizbang's Workshop and Showdown in the Badlands cards that waves 4 and 5 left out
    /// (Wave6L4ACardsGen: Whizbang's Workshop, Wave6L4BCardsGen: Showdown in the Badlands). Shared pieces: the starting deck of a player
    /// ("your deck started with ..."), Tradeable upgrades, Spellstones that upgrade on hero attacks or Corpses gained, dynamic "next card costs
    /// that much less" rules, Dormant condition rows.
    /// </summary>
    public static class Wave6L4CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave6L4ACardsGen.AddAll(cards);
            Wave6L4BCardsGen.AddAll(cards);
        }

        /// <summary>The cards of the controller's starting deck (the entities recorded at the start of the game).</summary>
        internal static List<Card> StartCards(Controller controller) => controller.Game.HistoryFacts.Query.InitialDeckEntities(controller.Id)
            .Select(id => controller.Game.IdEntityDic.TryGetValue(id, out var e) ? e.Card : null).Where(c => c != null).ToList();

        /// <summary>"If your deck started with no duplicates": no card id twice in the starting deck (a game that never recorded it reads the deck now).</summary>
        internal static bool StartedNoDuplicates(Controller controller)
        {
            // A fair view keeps its owner's answer (upstream 0.7.0's Controller.PrepareFairDeckView).
            if (controller.NativeTags.ContainsKey(Controller.SingletonOverride)) return true;
            var start = StartCards(controller);
            if (start.Count == 0) start = controller.DeckZone.Select(p => p.Card).ToList();
            return start.Count > 0 && start.GroupBy(c => c.Id).All(g => g.Count() == 1);
        }

        /// <summary>A condition row of a Dormant minion (it only has to exist as an enchantment).</summary>
        internal static CardDef DormantRow() => new CardDef { Configure = card => card.Power = new Power() };

        /// <summary>The effect-less enchantment of the controller's hero that a cost rule (next card costs less) hangs on; it ends with the rule.</summary>
        internal static CardDef RuleRow(bool oneTurn) => new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { IsOneTurnEffect = oneTurn } });

        /// <summary>The next card of a kind costs this much less (until played; a turn expiry when given).</summary>
        internal static void NextCostsMuchLess(Game game, Controller controller, IEntity source, string rowId, int amount, CardType? type, Race? race, bool thisTurn)
        {
            if (amount <= 0) return;
            Enchantment turn;
            if (thisTurn) turn = TurnEffect(game, source, controller.Hero, rowId);
            else { Enchant(game, rowId, source, controller.Hero); turn = controller.Hero.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == rowId); }
            CostRules.AddNextReductionRule(controller, amount, type, race, thisTurn ? game.Turn : (int?)null, turn?.Id ?? 0);
        }

        /// <summary>A Tradeable Wind-Up card: every Trade raises its number by one (script data 1 counts the Trades).</summary>
        internal static int TradeLevel(IEntity card) => Math.Max(1, card[GameTag.TAG_SCRIPT_DATA_NUM_1]);
        internal static void CountTrades(string id) => TradeRules.Declare(id, (controller, traded) => traded[GameTag.TAG_SCRIPT_DATA_NUM_1] += 1);

        /// <summary>A hand trigger of a Spellstone that counts hero attacks down (script data 1 starts at the row's number, the "@" of its text); at 0 the card becomes the next stage.</summary>
        internal static Trigger HeroAttackStone(string next, int count) => new Trigger(TriggerType.AFTER_ATTACK)
        {
            TriggerActivation = TriggerActivation.HAND,
            TriggerSource = TriggerSource.HERO,
            SingleTask = Cust((game, controller, source, target) =>
            {
                if (!(source is IPlayable card) || card.Zone != controller.HandZone) return;
                int left = card[GameTag.TAG_SCRIPT_DATA_NUM_1] - 1;
                card[GameTag.TAG_SCRIPT_DATA_NUM_1] = Math.Max(0, left);
                if (left <= 0) HandProgressRules.UpgradeTo(card, Cards.FromId(next));
            })
        };

        /// <summary>Corpses gained: the Spinel Spellstones of the hand count them down (script data 1) and upgrade at 0.</summary>
        internal static void CorpseStones(Dictionary<string, string> nextOf)
        {
            CorpseRules.AfterGain = (controller, amount) =>
            {
                foreach (var card in controller.HandZone.ToArray())
                {
                    if (!nextOf.TryGetValue(card.Card.Id, out var next) || card.Zone != controller.HandZone) continue;
                    int left = card[GameTag.TAG_SCRIPT_DATA_NUM_1] - amount;
                    card[GameTag.TAG_SCRIPT_DATA_NUM_1] = Math.Max(0, left);
                    if (left <= 0) HandProgressRules.UpgradeTo(card, Cards.FromId(next));
                }
            };
        }

        /// <summary>The Secrets of the match's pool for effects that cast.</summary>
        internal static Card[] SecretsOf(Game game, IEntity source, Func<Card, bool> where)
        {
            var pool = Cards.RandomPool(game, PoolDestination.Other, source);
            return pool.WithoutSource(pool.All.Where(c => c.Type == CardType.SPELL && c.IsSecret && where(c) && !c.IsUngeneratedQuest
                && !game.BlocksGenerated(c) && SabberStoneCore.CardSets.Client.WaveGate.Implemented(c) && !c.HideStat).ToArray(), source).ToArray();
        }
    }
}
