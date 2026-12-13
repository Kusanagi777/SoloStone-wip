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
using static SabberStoneCore.CardSets.Standard.Wave4M16CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L2CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L2, part B: the Festival of Legends (ETC_, JAM_) cards waves 4 and 5 left out.</summary>
    public static class Wave6L2BCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Fans(cards);
            Others(cards);
            Remixed(cards);
        }

        private static void Fans(Dictionary<string, CardDef> cards)
        {
            // ETC_107 MINION 3 1/?(Draenei): Battlecry: choose a minion; it has +4 Attack while this is alive (ETC_107e)
            cards.Add("ETC_107", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is Minion m && m.Id != source.Id) Enchant(game, "ETC_107e", source, m); })
            }));
            cards.Add("ETC_107e", WhileAlive(new Enchant(Effects.Attack_N(4))));
            cards.Add("ETC_107e2", new CardDef());
            // ETC_108 MINION 4 2/?: Battlecry: choose a minion; it has Stealth while this is alive (ETC_108e)
            cards.Add("ETC_108", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is Minion m && m.Id != source.Id) Enchant(game, "ETC_108e", source, m); })
            }));
            cards.Add("ETC_108e", WhileAlive(new Enchant(Effects.StealthEff)));
            // ETC_109 MINION 1 1/?(Mech): Battlecry: choose a minion; it can't attack while this is alive (ETC_109e)
            cards.Add("ETC_109", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is Minion m && m.Id != source.Id) Enchant(game, "ETC_109e", source, m); })
            }));
            cards.Add("ETC_109e", WhileAlive(new Enchant(new Effect(GameTag.CANT_ATTACK, EffectOperator.SET, 1))));
        }

        private static string[] Movements = { "ETC_085t", "ETC_085t2", "ETC_085t3", "ETC_085t4", "ETC_085t6", "ETC_085t7", "ETC_085t8" };

        private static void Others(Dictionary<string, CardDef> cards)
        {
            // ETC_080 MINION 4 4/4 (Legendary): while building your deck, assemble a band of 3 cards (DeckbuildingRules.Band). Battlecry: discover one!
            var band = Follow("w6/l2/band", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                var slot = DeckbuildingRules.Remaining(controller, DeckbuildingRules.Band).FirstOrDefault(p => p.Card.AssetId == data[0]);
                if (slot != null) PayloadRules.Remove(slot);
            });
            cards.Add("ETC_080", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var left = DeckbuildingRules.Remaining(controller, DeckbuildingRules.Band).Select(p => p.Card).GroupBy(c => c.Id).Select(g => g.First()).ToArray();
                    if (left.Length == 0) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, left, new ChoiceFollowTask(band, new[] { 0 }, true));
                    if (controller.Choice != null) game.Facts.MarkDiscover(controller);
                })
            }));

            // ETC_085 SPELL 5 (Warlock, Legendary): discover and play a Movement; shuffle the other 6 into your deck
            var symphony = Follow("w6/l2/symphony", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                foreach (var id in Movements)
                    if (id != chosen.Card.Id) controller.DeckZone.AddGenerated(Cards.FromId(id), source, shuffle: true);
                Recast(game, controller, chosen.Card, 0);
            });
            cards.Add("ETC_085", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var offers = Offer(game, Movements.Select(Cards.FromId));
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers, FollowUp(symphony));
                })
            }));
            // Envy: remove the top 6 cards of your opponent's deck
            cards.Add("ETC_085t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var deck = controller.Opponent.DeckZone;
                    for (int i = 0; i < 6 && deck.Count > 0; i++)
                    {
                        var top = deck[deck.Count - 1];
                        controller.Opponent.SetasideZone.Add(deck.Remove(top));
                    }
                })
            }));
            // Pride: draw your highest Cost minion; reduce its Cost by (6) (ETC_085e)
            cards.Add("ETC_085t2", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var minions = controller.DeckZone.Where(p => p is Minion).ToList();
                    if (minions.Count == 0) return;
                    int top = minions.Max(p => p.Cost);
                    var pick = PickOne(game, minions.Where(p => p.Cost == top).ToList());
                    var drawn = DrawChosen(controller, pick);
                    if (drawn != null && drawn.Zone == controller.HandZone) Enchant(game, "ETC_085e", source, drawn);
                })
            }));
            cards.Add("ETC_085e", CostsLess(6));
            // Wrath: deal $6 damage to all characters
            cards.Add("ETC_085t3", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var c in controller.BoardZone.Cast<ICharacter>().Concat(controller.Opponent.BoardZone).Concat(new ICharacter[] { controller.Hero, controller.Opponent.Hero }).ToArray())
                        if (!Dead(c)) Generic.DamageCharFunc((IPlayable)source, c, 6, true);
                })
            }));
            // Gluttony: give a random minion in your hand, deck, and battlefield +6/+6 (ETC_085e2)
            cards.Add("ETC_085t4", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.Concat(controller.DeckZone).Concat(controller.BoardZone.Cast<IPlayable>()).Where(p => p is Minion).ToList());
                    if (pick != null) Enchant(game, "ETC_085e2", source, pick);
                })
            }));
            cards.Add("ETC_085e2", PlusPlus(6));
            // Desire: Lifesteal. Deal $6 damage to the enemy hero
            cards.Add("ETC_085t6", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Generic.DamageCharFunc((IPlayable)source, controller.Opponent.Hero, 6, true))
            }));
            // Greed: draw 6 cards
            cards.Add("ETC_085t7", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { for (int i = 0; i < 6; i++) Generic.Draw(controller); })
            }));
            // Sloth: summon a 6/6 Demon with Taunt and Reborn (ETC_t8t Bored Doomlord)
            cards.Add("ETC_085t8", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Summon(game, controller, source, "ETC_t8t", SummonSide.SPELL))
            }));
            cards.Add("ETC_t8t", new CardDef());

            // ETC_113 MINION 3 3/3 (Legendary): Battlecry: take a Snapshot of your current hand and shuffle it into your deck (once per game)
            cards.Add("ETC_113", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.AppliedEnchantments?.Any(e => e.Card.Id == "ETC_113e") == true) return;
                    Enchantment.GetInstance(controller, (IPlayable)source, controller, Cards.FromId("ETC_113e"));
                    var snapshot = controller.DeckZone.AddGenerated(Cards.FromId("ETC_113t"), source, shuffle: true);
                    if (snapshot == null) return;
                    int n = 0;
                    foreach (var card in controller.HandZone.Where(p => p.Id != source.Id).ToArray())
                    {
                        PayloadRules.StoreCard(controller, Cards.FromId("ETC_113t").AssetId, card.Card, 0);
                        n++;
                    }
                    snapshot[GameTag.TAG_SCRIPT_DATA_NUM_1] = n;
                })
            }));
            cards.Add("ETC_113e", new CardDef { Configure = card => { card.Implemented = true; card.Power = new Power(); } });
            // ETC_113t SPELL 2: add the snapshotted cards to your hand (once per game)
            cards.Add("ETC_113t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var entry in PayloadRules.Entries(controller, source.Card.AssetId).ToArray())
                    {
                        AddCardToHand(controller, entry.Card);
                        PayloadRules.Remove(entry);
                    }
                })
            }));

            // ETC_329 MINION 5 3/3 (Paladin, Legendary): Lifesteal, Deathrattle: swap this with a minion from your hand and give it Lifesteal
            cards.Add("ETC_329", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                    if (pick == null) return;
                    var summoned = SummonFromHand(game, controller, source, pick, SummonSide.DEATHRATTLE);
                    if (summoned == null) return;
                    summoned[GameTag.LIFESTEAL] = 1;
                    AddCardToHand(controller, source.Card);
                })
            }));

            // ETC_382 MINION 1 1/1 (Druid, Beast): Battlecry and Deathrattle: your Hero Power gains 1 more Armor this game
            var armor = Cust((game, controller, source, target) => { var p = controller.Hero.HeroPower; if (p != null) p[GameTag.SCORE_VALUE_1] = p[GameTag.SCORE_VALUE_1] + 1; });
            cards.Add("ETC_382", new CardDef(new Power { PowerTask = armor, DeathrattleTask = armor }));
            // ETC_385 MINION 2 2/2 (Druid, Beast): Battlecry and Deathrattle: your Hero Power gives your hero 1 more Attack this game
            var attack = Cust((game, controller, source, target) => { var p = controller.Hero.HeroPower; if (p != null) p[GameTag.SCORE_VALUE_2] = p[GameTag.SCORE_VALUE_2] + 1; });
            cards.Add("ETC_385", new CardDef(new Power { PowerTask = attack, DeathrattleTask = attack }));

            // ETC_400 MINION 4 3/3 (Demon Hunter, Epic): whenever your weapon is destroyed, equip a random Demon Hunter weapon
            cards.Add("ETC_400", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p is Weapon),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, PoolOf(source, CardType.WEAPON, CardClass.DEMONHUNTER, c => true));
                        if (pick != null) Run(new WeaponTask(pick.Id), game, controller, source);
                    })
                }
            }));

            // ETC_409 MINION 7 6/6 (All, Legendary): Battlecry: gain a random Bonus Effect for each minion of a different type you've played this game
            cards.Add("ETC_409", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion me)) return;
                    int types = PlayedCards(controller, source.Id).Where(c => c.Type == CardType.MINION && MainRace(c) != Race.INVALID)
                        .Select(c => c.IsRace(Race.ALL) ? Race.ALL : MainRace(c)).Distinct().Count();
                    if (types > 0) BonusEffects.GiveRandom(me, (IPlayable)source, types);
                })
            }));
            cards.Add("ETC_409e", PlusPlus(1));

            // ETC_424 SPELL 1 (Death Knight, Rare): choose a minion; spread its Deathrattle to adjacent minions (ETC_424e keeps the card)
            cards.Add("ETC_424", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m) || m.Card.Power?.DeathrattleTask == null) return;
                    var board = m.Controller.BoardZone;
                    int pos = m.ZonePosition;
                    var neighbours = new List<Minion>();
                    if (pos > 0) neighbours.Add(board[pos - 1]);
                    if (pos + 1 < board.Count) neighbours.Add(board[pos + 1]);
                    foreach (var n in neighbours) PayloadRules.GainDeathrattles(n, m, "ETC_424e");
                })
            }));
            cards.Add("ETC_424e", new CardDef { Configure = card => { card.Implemented = true; card.Power = new Power(); } });
            // ETC_428 MINION 5 5/5 (Death Knight, Epic, Naga): Battlecry: spend 5 Corpses to trigger and gain the Deathrattle of a random friendly minion that died this game
            cards.Add("ETC_428", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var died = game.HistoryFacts.Query.Deaths().Where(f => f.ControllerId == controller.Id && f.DefinitionKnown
                        && f.Definition.ReadDefinition().Power?.DeathrattleTask != null).ToList();
                    if (died.Count == 0 || !CorpseRules.TrySpend(controller, 5, source)) return;
                    var pick = PickOne(game, died);
                    var frozen = pick.Definition.Materialize();
                    frozen.Power.DeathrattleTask.Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                    PayloadRules.GainDeathrattleOfDead((IPlayable)source, frozen, pick.EntityId, "ETC_428e");
                })
            }));
            cards.Add("ETC_428e", new CardDef { Configure = card => { card.Implemented = true; card.Power = new Power(); } });

            // JAM_010 MINION 2 0/4 (Totem): at the end of your turn, summon a 1/1 Silver Hand Recruit
            cards.Add("JAM_010", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = Cust((game, controller, source, target) => Summon(game, controller, source, "CS2_101t")) }
            }));
        }

        // The Remixed cards: each turn in the hand they change into a different one of their forms (a random one when drawn)
        private static Trigger TurnChange(string[] forms, string self) => new Trigger(TriggerType.TURN_START)
        {
            TriggerActivation = TriggerActivation.HAND,
            SingleTask = Cust((game, controller, source, target) =>
            {
                var others = forms.Where(f => f != self).ToList();
                if (others.Count == 0) return;
                var id = PickOne(game, others);
                HandProgressRules.TransformHeld((IPlayable)source, Cards.FromId(id));
            })
        };

        private static CardDef Changing(string[] forms, string self, Power power, Action<Card> configure = null)
        {
            power.Trigger = TurnChange(forms, self);
            return new CardDef(power) { Configure = configure };
        }

        private static CardDef Remix(string[] forms, Power basePower, string self, Action<Card> configure = null)
        {
            basePower.Trigger = new MultiTrigger(
                new Trigger(TriggerType.DRAW)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var id = PickOne(game, forms.ToList());
                        if (id != null) HandProgressRules.TransformHeld((IPlayable)source, Cards.FromId(id));
                    })
                },
                TurnChange(forms, self));
            return new CardDef(basePower) { Configure = configure };
        }

        private static void Remixed(Dictionary<string, CardDef> cards)
        {
            // JAM_000 MINION 3 3/2 (Mage, Mech): gains an extra effect in your hand that changes each turn
            var dispense = new[] { "JAM_000t", "JAM_000t2", "JAM_000t3", "JAM_000t4" };
            cards.Add("JAM_000", Remix(dispense, new Power(), "JAM_000"));
            cards.Add("JAM_000t", Changing(dispense, "JAM_000t", new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, IsFrost);
                    for (int i = 0; i < 2; i++) AddRandomToHand(game, controller, source, pool);
                })
            }));
            cards.Add("JAM_000t2", Changing(dispense, "JAM_000t2", new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.MECHANICAL));
                    for (int i = 0; i < 2; i++) AddRandomToHand(game, controller, source, pool);
                })
            }));
            cards.Add("JAM_000t3", Changing(dispense, "JAM_000t3", new Power
            {
                PowerTask = Cust((game, controller, source, target) => { for (int i = 0; i < 2; i++) AddCardToHand(controller, Cards.FromId("GAME_005")); })
            }));
            cards.Add("JAM_000t4", Changing(dispense, "JAM_000t4", new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, CardClass.MAGE, c => c.IsSecret);
                    for (int i = 0; i < 2; i++) AddRandomToHand(game, controller, source, pool);
                })
            }));

            // JAM_012 MINION 3 3/3 (Shaman): gains an extra effect in your hand that changes each turn (Battlecry: summon a 0/3 totem)
            var totemcarver = new[] { "JAM_012t", "JAM_012t2", "JAM_012t3", "JAM_012t4" };
            cards.Add("JAM_012", Remix(totemcarver, new Power(), "JAM_012"));
            string[] totems = { "ETC_105", "EX1_575", "EX1_565", "JAM_010" };
            for (int i = 0; i < 4; i++)
            {
                string totem = totems[i];
                cards.Add(totemcarver[i], Changing(totemcarver, totemcarver[i], new Power
                {
                    PowerTask = Cust((game, controller, source, target) => Summon(game, controller, source, totem, SummonSide.RIGHT))
                }));
            }

            // JAM_015 WEAPON 2 2/2 (Warrior): gains an extra effect in your hand that changes each turn
            var forks = new[] { "JAM_015t", "JAM_015t2", "JAM_015t3", "JAM_015t4" };
            cards.Add("JAM_015", Remix(forks, new Power(), "JAM_015"));
            cards.Add("JAM_015t", Changing(forks, "JAM_015t", new Power
            {
                PowerTask = Cust((game, controller, source, target) => Enchant(game, "JAM_015e", source, source))
            }));
            cards.Add("JAM_015e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            cards.Add("JAM_015t2", Changing(forks, "JAM_015t2", new Power
            {
                PowerTask = Cust((game, controller, source, target) => Run(new ArmorTask(5), game, controller, source))
            }));
            cards.Add("JAM_015t3", Changing(forks, "JAM_015t3", new Power(), card => { card.Implemented = true; card.Tags[CombatRules.Cleave] = 1; }));
            cards.Add("JAM_015t4", Changing(forks, "JAM_015t4", new Power
            {
                PowerTask = Cust((game, controller, source, target) => DiscoverToHand(game, controller, source,
                    Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c[GameTag.TAUNT] == 1))))
            }));

            // JAM_018 SPELL 5 (Demon Hunter): deal $3 damage to all minions; gains an extra effect in your hand that changes each turn
            var rhapsody = new[] { "JAM_018t", "JAM_018t2", "JAM_018t3", "JAM_018t4" };
            Action<Game, Controller, IEntity> all3 = (game, controller, source) =>
            {
                foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray()) if (!Dead(m)) Generic.DamageCharFunc((IPlayable)source, m, 3, true);
            };
            cards.Add("JAM_018", Remix(rhapsody, new Power { PowerTask = Cust((game, controller, source, target) => all3(game, controller, source)) }, "JAM_018"));
            cards.Add("JAM_018t", Changing(rhapsody, "JAM_018t", new Power
            {
                PowerTask = Cust((game, controller, source, target) => { all3(game, controller, source); for (int i = 0; i < 3; i++) Generic.Draw(controller); })
            }));
            cards.Add("JAM_018t2", Changing(rhapsody, "JAM_018t2", new Power
            {
                PowerTask = Cust((game, controller, source, target) => { all3(game, controller, source); all3(game, controller, source); })
            }));
            cards.Add("JAM_018t3", Changing(rhapsody, "JAM_018t3", new Power
            {
                PowerTask = Cust((game, controller, source, target) => { all3(game, controller, source); Enchant(game, "JAM_018t3e", source, controller.Hero, 5); })
            }));
            cards.Add("JAM_018t3e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true, IsOneTurnEffect = true } }));
            cards.Add("JAM_018t4", Changing(rhapsody, "JAM_018t4", new Power
            {
                PowerTask = Cust((game, controller, source, target) => { all3(game, controller, source); Summon(game, controller, source, "JAM_018t5", SummonSide.SPELL); })
            }));
            cards.Add("JAM_018t5", new CardDef());

            // JAM_033 MINION 3 3/3 (Rush): gains an extra effect in your hand that changes each turn (a keyword)
            var musicians = new[] { "JAM_033t", "JAM_033t2", "JAM_033t3", "JAM_033t4" };
            cards.Add("JAM_033", Remix(musicians, new Power(), "JAM_033"));
            foreach (var id in musicians) cards.Add(id, Changing(musicians, id, new Power()));
        }
    }
}
