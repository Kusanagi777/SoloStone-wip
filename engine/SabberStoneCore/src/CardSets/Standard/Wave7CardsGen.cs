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
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L4CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 7 (CardSets.Client.AddedCards.Wave7): the cards wave 6 left out whose data a web lookup then found in full.
    /// Zayle's decks and Harth Stonebrew's hands are data in <see cref="Wave7Rules"/>; Cho'gall's nineteen anomalies are rules on the two
    /// players (enchantments with triggers and auras on the controllers, one-time effects at the Start of Game).
    /// </summary>
    public static class Wave7CardsGen
    {
        private static Action<Game, Controller, IEntity, IPlayable, int[]> ChampionsPick, DungarPick;

        /// <summary>The five Alliance and five Horde Legendary Champions of Champions of Azeroth (original ids).</summary>
        private static readonly string[] Alliance = { "LOE_077", "EX1_559", "EX1_350", "EX1_383", "AT_072" };
        private static readonly string[] Horde = { "BAR_080", "EX1_110", "EX1_016", "RLK_593", "EX1_414" };

        /// <summary>The eight Adventurers (2/2 with a random bonus effect) of the Party Up! family, which Westfall's text names.</summary>
        private static readonly string[] Adventurers = { "WC_034t", "WC_034t2", "WC_034t3", "WC_034t4", "WC_034t5", "WC_034t6", "WC_034t7", "WC_034t8" };

        /// <summary>Dungar's three flightpaths: the choice card, the turns of the Dormant minion and its condition enchantment.</summary>
        private static readonly (string Path, int Turns, string Condition)[] Flightpaths =
        {
            ("SW_079t", 1, "SW_079e4"), ("SW_079t2", 3, "SW_079e5"), ("SW_079t3", 5, "SW_079e6")
        };

        /// <summary>The nineteen anomalies of Cho'gall, Twilight Chieftain (the active pool of the lookup).</summary>
        internal static readonly string[] Anomalies =
        {
            "TTN_002t1", "TTN_002t5", "TTN_002t9", "TTN_002t11", "TTN_002t14", "TTN_002t15", "TTN_002t20", "TTN_002t21", "TTN_002t22", "TTN_002t24",
            "TTN_002t30", "TTN_002t32", "TTN_002t35", "TTN_002t36", "TTN_002t41", "TTN_002t43", "TTN_002t44", "TTN_002t45", "TTN_002t50"
        };

        private static IPlayable Give(Controller controller, IEntity source, string cardId)
        {
            if (controller.HandZone.IsFull) return null;
            var entity = Entity.FromCard(controller, Cards.FromId(cardId), new EntityData
            {
                [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
            });
            Generic.AddHandPhase.Invoke(controller, entity);
            return entity;
        }

        // ------------------------------------------------------------------------------------------------ Harth Stonebrew
        /// <summary>Replaces the hand by one of the thirteen iconic hands, once per game (a second Harth only has his body).</summary>
        private static void Harth(Game game, Controller controller, IEntity source)
        {
            if (controller[Wave7Rules.HarthUsed] != 0) return;
            controller[Wave7Rules.HarthUsed] = 1;
            int pick = game.Random.Next(Wave7Rules.HarthHands.Length);
            game.OnRandomHappened(true);
            foreach (var card in controller.HandZone.ToArray())
            {
                controller.HandZone.Remove(card);
                controller.SetasideZone.Add(card);
            }
            // The hand-size limit does not apply: eight cards always fit an emptied hand.
            foreach (string id in Wave7Rules.HarthHands[pick]) Give(controller, source, id);
        }

        // ------------------------------------------------------------------------------------------------ Cho'gall's anomalies
        /// <summary>Start of Game: 50% to corrupt the game with a random anomaly (one anomaly in a game; with a Cho'gall in both decks it always happens).</summary>
        private static void Chogall(IPlayable source)
        {
            var game = source.Game;
            int state = game.Player1[Wave7Rules.AnomalyState];
            if (state == 2) return;
            bool another = game.IdEntityDic.Values.Any(e => e != source && e.Card != null && e.Card.Id == "YOG_530" && e.Controller != source.Controller
                && e[StartOfGameRules.Pending] == 1);
            bool corrupt = state == 1;
            if (!corrupt)
            {
                corrupt = game.Random.Next(100) < Math.Max(1, source.Card[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                game.OnRandomHappened(true);
            }
            if (!corrupt)
            {
                if (another) game.Player1[Wave7Rules.AnomalyState] = 1;
                return;
            }
            string anomaly = Anomalies[game.Random.Next(Anomalies.Length)];
            game.OnRandomHappened(true);
            Corrupt(game, source, anomaly);
        }

        private static IEnumerable<Controller> BothPlayers(Game game) => new[] { game.FirstPlayer, game.FirstPlayer.Opponent };

        /// <summary>An effect that stays on the player (an enchantment of the controller; its trigger or aura is the anomaly).</summary>
        private static void OnPlayers(Game game, string rowId)
        {
            foreach (var player in BothPlayers(game)) Enchant(game, rowId, player.Hero, player);
        }

        internal static void Corrupt(Game game, IPlayable source, string anomaly)
        {
            game.Player1[Wave7Rules.AnomalyState] = 2;
            game.Player1[Wave7Rules.AnomalyCard] = Cards.FromId(anomaly).AssetId;
            switch (anomaly)
            {
                case "TTN_002t1": // Surging Inspiration: both start with upgraded Hero Powers
                    foreach (var player in BothPlayers(game))
                        if (SabberStoneCore.CardSets.DungeonRun.DungeonRunContent.HeroPowerUpgrades.TryGetValue(player.Hero.HeroPower.Card.Id, out string upgraded))
                            Run(new ReplaceHeroPower(Cards.FromId(upgraded)), game, player, player.Hero);
                    break;
                case "TTN_002t5": // Gift of Gluttony: both start with two more drawn cards
                    foreach (var player in BothPlayers(game))
                        for (int i = 0; i < 2; i++) Generic.Draw(player);
                    break;
                case "TTN_002t9": OnPlayers(game, "TTN_002t9e"); break;   // Light in the Dark: Hero Powers cost (1) less
                case "TTN_002t11": // Uncontrollable Growth: both start with an extra Mana Crystal
                    foreach (var player in BothPlayers(game)) Generic.ChangeManaCrystal.Invoke(player, 1, true);
                    break;
                case "TTN_002t14": // Approaching Nightmare: both start with Yogg-Saron, Hope's End in the hand
                    foreach (var player in BothPlayers(game)) Give(player, source, "OG_134");
                    break;
                case "TTN_002t15": OnPlayers(game, "TTN_002t15e"); break; // Driven to Excess
                case "TTN_002t20": OnPlayers(game, "TTN_002t20e"); break; // Driven to Greed
                case "TTN_002t21": OnPlayers(game, "TTN_002t21e"); break; // Twist Reality
                case "TTN_002t22": // Seeing Double: both start with 2 cards copied from the other player's hand (the hands as they were)
                    var copies = BothPlayers(game).Select(player => (player, picks: RandomIds(game, player.Opponent.HandZone, 2)
                        .Select(id => game.IdEntityDic[id].Card).ToList())).ToList();
                    foreach (var (player, picks) in copies)
                        foreach (var card in picks) Give(player, source, card.Id);
                    break;
                case "TTN_002t24": // Severed Souls: both heroes start with +5 Health
                    foreach (var player in BothPlayers(game)) player.Hero.BaseHealth += 5;
                    break;
                case "TTN_002t30": OnPlayers(game, "TTN_002t30e"); break; // Fortifications
                case "TTN_002t32": // Fast Track: the Cost of every card in both starting hands is reduced by (1)
                    foreach (var player in BothPlayers(game))
                        foreach (var card in player.HandZone.ToArray()) if (card.Cost > 0) Effects.ReduceCost(1).ApplyTo(card);
                    break;
                case "TTN_002t35": break; // Your Eyes Betray You: Golden cards (no Golden cards in the engine; the only effect is the look)
                case "TTN_002t36": // Shifting Futures: both start with 2 copies of Shifter Zerus
                    foreach (var player in BothPlayers(game)) { Give(player, source, "OG_123"); Give(player, source, "OG_123"); }
                    break;
                case "TTN_002t41": OnPlayers(game, "TTN_002t41e"); break; // Control the Makers
                case "TTN_002t43": OnPlayers(game, "TTN_002t43e"); break; // Army of the Corrupted
                case "TTN_002t44": OnPlayers(game, "TTN_002t44e"); break; // Opportunity Knocks (the draw rule reads the enchantment)
                case "TTN_002t45": OnPlayers(game, "TTN_002t45e1"); break; // Spread of Corruption
                case "TTN_002t50": // Shifting Fate: both start with Gear Shift in the hand
                    foreach (var player in BothPlayers(game)) Give(player, source, "TTN_922");
                    break;
            }
        }

        /// <summary>Entity ids of up to <paramref name="count"/> different cards of the zone, at random.</summary>
        private static List<int> RandomIds(Game game, IEnumerable<IPlayable> from, int count)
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

        private static ISimpleTask AtTurnStart(Action<Game, Controller, IEntity> body) => Cust((game, controller, source, target) => body(game, controller, source));

        // ------------------------------------------------------------------------------------------------ the scripts
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // DAL_800 MINION 2 3/2 (Priest-class Legendary, Zayle, Shadow Cloak): You start the game with one of Zayle's EVIL Decks (Wave7Rules.PrepareStartingDecks)
            cards.Add("DAL_800", new CardDef());

            // GIFT_01 MINION 6 5/5 (Neutral, Legendary): Battlecry: replace your hand with an iconic one from Hearthstone's past (once per game)
            cards.Add("GIFT_01", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Harth(game, controller, source)) }));

            // The Demon Hunter hand's cards: Ci'Cigi's first-edition (unnerfed) versions
            // TOY_400t3 SPELL 0 Twin Slice: your hero has +1 Attack this turn; add Second Slice (TOY_400t3t) to your hand
            cards.Add("TOY_400t3", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new AddEnchantmentTask("TOY_400t3e", EntityType.HERO), new AddCardTo("TOY_400t3t", EntityType.HAND))
            }));
            cards.Add("TOY_400t3e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) { IsOneTurnEffect = true } }));
            cards.Add("TOY_400t3t", new CardDef(new Power { PowerTask = new AddEnchantmentTask("TOY_400t3e", EntityType.HERO) }));
            // TOY_401t SPELL 5 Skull of Gul'dan: draw 3 cards; Outcast: they cost (3) less
            cards.Add("TOY_401t", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DrawTask(true, 3),
                    new ConditionTask(EntityType.SOURCE, new SelfCondition(p => OutcastRules.PlayedFromEdge(p))),
                    new FlagTask(true, new AddEnchantmentTask("BT_601e", EntityType.STACK)))
            }));
            // TOY_400t7 WEAPON 5 3/4 Warglaives of Azzinoth: after your hero attacks a minion, it may attack again (as BT_430)
            cards.Add("TOY_400t7", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = new SetGameTagTask(GameTag.EXHAUSTED, 0, EntityType.HERO)
                }
            }));
            // TOY_401t2 MINION 3 3/2 Altruis the Outcast: after you play the left- or right-most card in your hand, 1 damage to all enemies (as BT_937)
            cards.Add("TOY_401t2", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me =>
                    {
                        var history = me.Controller.PlayHistory;
                        if (history.Count == 0) return false;
                        var entry = history[history.Count - 1];
                        return entry.HandPosition >= 0 && (entry.HandPosition == 0 || entry.HandPosition == entry.HandCount - 1);
                    }),
                    SingleTask = new DamageTask(1, EntityType.ENEMIES)
                }
            }));
            // TOY_400t6 SPELL 5 Metamorphosis: your Hero Power becomes "Deal 5 damage" for two uses (TOY_400t6p, TOY_400t6p2 for the last)
            cards.Add("TOY_400t6", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Metamorphosis.Swap(game, controller, "TOY_400t6p", null))
            }));
            var blastTarget = new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } };
            cards.Add("TOY_400t6p", new CardDef(blastTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(5, EntityType.TARGET),
                    Cust((game, controller, source, target) => Metamorphosis.Swap(game, controller, "TOY_400t6p2", Metamorphosis.Original(source))))
            }));
            cards.Add("TOY_400t6p2", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(5, EntityType.TARGET),
                    Cust((game, controller, source, target) => Metamorphosis.Swap(game, controller, null, Metamorphosis.Original(source))))
            }));
            // TOY_400t4 MINION 5 10/6 (Demon) Imprisoned Antaen: Dormant for 2 turns; awakening: 10 damage randomly split among all enemies (as BT_934)
            cards.Add("TOY_400t4", new CardDef
            {
                Configure = card => card.Dormant = new DormantDefinition(2, "BT_737e",
                    onAwaken: new EnqueueTask(10, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)))
            });
            // TOY_400t5 MINION 7 6/7 (Demon) Priestess of Fury: at the end of your turn, 6 damage randomly split among all enemies (as BT_493)
            cards.Add("TOY_400t5", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.Repeat(ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1), 6)
                }
            }));
            // TOY_400t8 SPELL 3 Eye Beam: Lifesteal, 3 damage to a minion; Outcast: costs (0) (BT_801 costs (1))
            cards.Add("TOY_400t8", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                Aura = new AdaptiveCostEffect(p => 0, EffectOperator.SET, new SelfCondition(p =>
                    p.Zone == p.Controller.HandZone && (p.ZonePosition == 0 || p.ZonePosition == CostRules.HandCountForCost(p) - 1))),
                PowerTask = new DamageTask(3, EntityType.TARGET, true)
            }));

            // YOG_530 MINION 6 6/7 (Neutral, Taunt, Lifesteal): Start of Game: 50% chance to corrupt the game with a random anomaly
            cards.Add("YOG_530", new CardDef(new Power())
            {
                Configure = card =>
                {
                    card.Implemented = true;
                    if (!StartOfGameRules.HasEffect(card)) StartOfGameRules.Declare(card, Chogall);
                }
            });
            foreach (string anomaly in Anomalies) cards.Add(anomaly, new CardDef());
            // TTN_002t9e: the Hero Powers of the player cost (1) less
            cards.Add("TTN_002t9e", new CardDef(new Power { Aura = new Aura(AuraType.HEROPOWER, Effects.ReduceCost(1)) }));
            // TTN_002t15e / t20e: at the end of your turn with unspent Mana, draw a card / get a Coin
            cards.Add("TTN_002t15e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = AtTurnStart((game, controller, source) => { if (controller.RemainingMana > 0) Generic.Draw(controller); })
                }
            }));
            cards.Add("TTN_002t20e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = AtTurnStart((game, controller, source) => { if (controller.RemainingMana > 0) AddCardToHand(controller, Cards.FromId("GAME_005")); })
                }
            }));
            // TTN_002t21e: the first time you play a card on your turn, shuffle a copy of it into your deck
            cards.Add("TTN_002t21e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var played = (target ?? EventSource(game)) as IPlayable;
                        if (played == null || controller.NumCardsPlayedThisTurn != 1 || game.CurrentPlayer != controller) return;
                        controller.DeckZone.AddGenerated(played.Card, source, shuffle: true);
                    })
                }
            }));
            // TTN_002t30e: at the end of your turn, give a random one of your minions +1 Health
            cards.Add("TTN_002t30e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = AtTurnStart((game, controller, source) =>
                    {
                        var pick = PickOne(game, controller.BoardZone.Where(m => !m.ToBeDestroyed && !m.IsDormant).ToList());
                        if (pick != null) Enchant(game, "WON_065e", controller.Hero, pick);
                    })
                }
            }));
            // TTN_002t41e: your hero has +1 Attack on your turns (TTN_002t41e1 lasts the turn)
            cards.Add("TTN_002t41e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = AtTurnStart((game, controller, source) => Enchant(game, "TTN_002t41e1", controller.Hero, controller.Hero))
                }
            }));
            cards.Add("TTN_002t41e1", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) { IsOneTurnEffect = true } }));
            // TTN_002t43e / t45e1: at the start of your turn, your next minion / spell this turn costs (1) less (TTN_002t43e1 ends with the turn)
            cards.Add("TTN_002t43e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = AtTurnStart((game, controller, source) => NextCostsMuchLess(game, controller, controller.Hero, "TTN_002t43e1", 1, CardType.MINION, null, true))
                }
            }));
            cards.Add("TTN_002t45e1", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = AtTurnStart((game, controller, source) => NextCostsMuchLess(game, controller, controller.Hero, "TTN_002t43e1", 1, CardType.SPELL, null, true))
                }
            }));
            cards.Add("TTN_002t43e1", RuleRow(true));
            // TTN_002t44e: the first card you draw each turn is always playable (Wave7Rules.OpportunityPick reads it)
            cards.Add("TTN_002t44e", new CardDef(new Power { Enchant = new Enchant() }));

            // WON_113 SPELL 4 (Epic): Choose Alliance or Horde; get 2 of their Legendary Champions and reduce their Costs by (2)
            ChampionsPick = Follow("WON_113", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                var pool = (chosen.Card.Id == "WON_113a" ? Alliance : Horde).ToList();
                for (int i = 0; i < 2 && pool.Count > 0; i++)
                {
                    string id = PickOne(game, pool);
                    pool.Remove(id);
                    var champion = Give(controller, source, id);
                    if (champion != null) Effects.ReduceCost(2).ApplyTo(champion);
                }
            });
            cards.Add("WON_113", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
                        new[] { Cards.FromId("WON_113a"), Cards.FromId("WON_113b") }, FollowUp(ChampionsPick)))
            }));
            cards.Add("WON_113a", new CardDef());
            cards.Add("WON_113b", new CardDef());

            // DEEP_013 SPELL 4 (Demon Hunter, Fel, Rare): 2 damage to all minions; at the start of your next turn, 2 more (the Sigil DEEP_013t)
            cards.Add("DEEP_013", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(2, EntityType.ALLMINIONS, true),
                    Cust((game, controller, source, target) =>
                    {
                        if (!(Entity.FromCard(controller, Cards.FromId("DEEP_013t")) is Spell sigil)) return;
                        sigil.Power.Trigger?.Activate(sigil);
                        controller.SecretZone.Add(sigil);
                    }))
            }));
            cards.Add("DEEP_013t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START) { RemoveAfterTriggered = true, SingleTask = new DamageTask(2, EntityType.ALLMINIONS, true) }
            }));

            // SW_079 MINION 3 3/3 (Neutral, Legendary): Battlecry: choose a flightpath and go Dormant; awaken with a bonus when you complete it
            DungarPick = Follow("SW_079", (game, controller, source, chosen, data) =>
            {
                if (chosen == null || !(source is Minion minion) || minion.Zone != controller.BoardZone || minion.Health <= 0) return;
                int path = Array.FindIndex(Flightpaths, f => f.Path == chosen.Card.Id);
                if (path < 0) return;
                minion[GameTag.TAG_SCRIPT_DATA_NUM_2] = path + 1;
                DormantRules.Make(minion, Flightpaths[path].Turns, Flightpaths[path].Condition, minion);
            });
            cards.Add("SW_079", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
                        Flightpaths.Select(f => Cards.FromId(f.Path)).ToArray(), FollowUp(DungarPick)))
            })
            {
                Configure = card => card.Dormant = new DormantDefinition(0, "SW_079e4", onAwaken: Cust((game, controller, source, target) =>
                {
                    switch (source[GameTag.TAG_SCRIPT_DATA_NUM_2])
                    {
                        case 1: // Westfall: a 2/2 Adventurer with a random bonus effect
                            Summon(game, controller, source, PickOne(game, Adventurers), SummonSide.RIGHT);
                            break;
                        case 2: // Ironforge: restore 10 Health to your hero
                            Run(new HealTask(10, EntityType.HERO), game, controller, source);
                            break;
                        case 3: // Eastern Plaguelands: 12 damage randomly split among the enemies
                            for (int i = 0; i < 12; i++) DamageRandomEnemy(game, controller, source, 1);
                            break;
                    }
                }))
            });
            foreach (var f in Flightpaths) cards.Add(f.Path, new CardDef());
            foreach (var f in Flightpaths) cards.Add(f.Condition, DormantRow());
        }
    }
}
