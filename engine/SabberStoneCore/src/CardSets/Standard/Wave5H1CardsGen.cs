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
using static SabberStoneCore.CardSets.Standard.Wave4M7PathCardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H1 (CardSets.Client.AddedCards.Wave5): the cards of Infuse (Actions/InfuseRules; Murder at Castle Nathria and
    /// the Lich King's Infuse cards), Overheal, Manathirst (from wave 4's M7), Counter of a minion (Actions/CounterRules) and "Cast When
    /// Drawn" given by an effect (Actions/CastWhenDrawnRules). Comments: id, type, cost/attack/health, the effect. A Core copy
    /// (CORE_*) is a reprint row of the card here. An Infused form is its own card row (the "t" rows) with its own script.
    /// </summary>
    public static class Wave5H1CardsGen
    {
        private const GameTag ManathirstTag = (GameTag)2498;
        private const GameTag ImpTag = (GameTag)1965;

        /// <summary>Manathirst (N): the card is empowered when its owner has at least N Mana Crystals (N is the row's tag).</summary>
        internal static bool Thirsty(IPlayable p) => p.Controller.BaseMana >= p.Card[ManathirstTag];
        internal static bool Thirsty(IEntity e) => e is IPlayable p && Thirsty(p);
        internal static Action<Card> ManaPowered => card => card.PoweredUpWhen(Thirsty);

        internal static CardDef Plain() => new CardDef(new Power { Enchant = new Enchant() });

        internal static void Do(ISimpleTask task, Game game, Controller controller, IEntity source, IPlayable target = null) =>
            task.Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });

        /// <summary>Infuse: the card's Infused form and the Infuse number (the card's own TAG_SCRIPT_DATA_NUM_1).</summary>
        internal static CardDef Inf(CardDef def, string infused, int count)
        {
            var before = def.Configure;
            def.Configure = card => { before?.Invoke(card); InfuseRules.Declare(infused, count)(card); };
            return def;
        }

        internal static CardDef With(CardDef def, Action<Card> configure)
        {
            var before = def.Configure;
            def.Configure = card => { before?.Invoke(card); configure(card); };
            return def;
        }

        internal static IEnumerable<Minion> Neighbours(Minion m)
        {
            var board = m.Controller.BoardZone;
            int i = m.ZonePosition;
            if (i > 0) yield return board[i - 1];
            if (i + 1 < board.Count) yield return board[i + 1];
        }

        internal static void Heal(IEntity source, ICharacter target, int amount) =>
            HealingRules.Heal((IPlayable)source, new[] { target }, amount);

        /// <summary>How much of the heal now applied to the character is Overhealed (the Health it was not missing).</summary>
        private static int Overhealed(Game game, ICharacter target) =>
            game.CurrentEventData == null ? 0 : Math.Max(0, game.CurrentEventData.EventNumber - target.Damage);

        private static readonly SelfCondition OverhealedSelf = new SelfCondition(me => me is ICharacter character
            && me.Game.CurrentEventData != null && me.Game.CurrentEventData.EventNumber > character.Damage);

        private static readonly SelfCondition OverhealedOther = new SelfCondition(me => me.Game.CurrentEventData?.EventTarget is Minion healed
            && me.Game.CurrentEventData.EventNumber > healed.Damage);

        internal static Trigger OverhealTrigger(Action<Game, Controller, IEntity, IPlayable> body) => new Trigger(TriggerType.HEAL_INTENT)
        {
            TriggerSource = TriggerSource.SELF,
            Condition = OverhealedSelf,
            SingleTask = Cust(body)
        };

        // Restore Health to the characters and count those that were Overhealed (by the scaled amount the heal will really have).
        internal static int HealCounting(IEntity source, IEnumerable<ICharacter> targets, int amount)
        {
            int scaled = HealingRules.Amount((IPlayable)source, amount);
            int over = 0;
            foreach (var t in targets.Where(t => t != null).ToArray())
            {
                if (scaled > t.Damage) over++;
                Heal(source, t, amount);
            }
            return over;
        }

        internal static Minion[] Imps(Controller controller) => controller.BoardZone.Where(m => m.Card[ImpTag] == 1).ToArray();

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ---------------------------------------------------------------------------------------------------- Overheal
            // ETC_332 MINION 2/1/2 (Priest, Undead): Battlecry: restore 3 Health to all other friendly minions; gain +1/+1 for each Overhealed
            cards.Add("ETC_332", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int over = HealCounting(source, controller.BoardZone.Where(m => m != source).Cast<ICharacter>(), 3);
                    for (int i = 0; i < over; i++) Enchant(game, "ETC_332e", source, source);
                })
            }));
            cards.Add("ETC_332e", PlusPlus(1));
            // ETC_334 MINION 4/4/8 (Priest, Legendary): Battlecry: deal 4 damage to this minion. Overheal: 5 damage to a random enemy
            cards.Add("ETC_334", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Dmg(source, source as ICharacter, 4, false)),
                Trigger = OverhealTrigger((game, controller, source, target) =>
                {
                    var victim = PickOne(game, LivingEnemies(controller));
                    if (victim != null) Dmg(source, victim, 5, false);
                })
            }));
            // ETC_339 MINION 3/2/5 (Priest, Naga): Overheal: summon a random minion with Cost equal to the amount Overhealed
            cards.Add("ETC_339", new CardDef(new Power
            {
                Trigger = OverhealTrigger((game, controller, source, target) =>
                {
                    int cost = Overhealed(game, (ICharacter)source);
                    var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost));
                    if (pick != null) Summon(game, controller, source, pick.Id);
                })
            }));
            // JAM_025 SPELL 2 (Priest): restore 3 Health to a minion and its neighbors; for each one Overhealed, refresh a Mana Crystal
            cards.Add("JAM_025", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion minion)) return;
                    var group = new List<ICharacter> { minion };
                    group.AddRange(Neighbours(minion));
                    int over = HealCounting(source, group, 3);
                    controller.UsedMana = Math.Max(0, controller.UsedMana - over);
                })
            }));
            // CS3_014 MINION 1/1/3 (Priest): Overheal: draw a card
            cards.Add("CS3_014", new CardDef(new Power { Trigger = OverhealTrigger((game, controller, source, target) => Generic.Draw(controller)) }));
            // GDB_441 MINION 2/2/? (Priest): whenever another minion is Overhealed, give it that much extra Health (GDB_441e)
            cards.Add("GDB_441", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.HEAL_INTENT)
                {
                    TriggerSource = TriggerSource.ALL_MINIONS_EXCEPT_SELF,
                    Condition = OverhealedOther,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var healed = game.CurrentEventData?.EventTarget as Minion;
                        if (healed != null) Enchant(game, "GDB_441e", source, healed, Overhealed(game, healed));
                    })
                }
            }));
            cards.Add("GDB_441e", ScriptHealth);
            // TTN_745 SPELL 3 (Priest): restore 8 Health; Discover a card that costs the amount Overhealed
            var ttn745 = Follow("TTN_745", (g, c, s, chosen, d) => { });
            cards.Add("TTN_745", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter healed)) return;
                    int over = Math.Max(0, HealingRules.Amount((IPlayable)source, 8) - healed.Damage);
                    Heal(source, healed, 8);
                    var pool = PoolOf(source, CardType.INVALID, controller.HeroClass, c => c.Cost == over && c.Type != CardType.HERO && c.Type != CardType.HERO_POWER);
                    DiscoverToHand(game, controller, source, Offer(game, pool));
                })
            }));
            // WW_381 MINION 3/3/? (Priest): Battlecry: deal 4 damage to this minion. Overheal: 2 damage to all enemy minions
            cards.Add("WW_381", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Dmg(source, source as ICharacter, 4, false)),
                Trigger = OverhealTrigger((game, controller, source, target) =>
                {
                    foreach (var m in controller.Opponent.BoardZone.ToArray()) Dmg(source, m, 2, false);
                })
            }));

            // ---------------------------------------------------------------------------------------------------- Manathirst
            // NX2_010 MINION 6/6/6 (Druid, Naga): Taunt. Manathirst: gain +4/+4 and Charge
            cards.Add("NX2_010", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!Thirsty(source)) return;
                    Enchant(game, "NX2_010e", source, source);
                    Do(ComplexTask.Charge(EntityType.SOURCE), game, controller, source);
                })
            }) { Configure = ManaPowered });
            cards.Add("NX2_010e", PlusPlus(4));
            // NX2_015 SPELL 7 (Hunter): Discover a Beast from your deck and summon it. Manathirst: also summon a copy of it
            cards.Add("NX2_015", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Minion m && m.Card.IsRace(Race.BEAST), (game, controller, source, chosen) =>
                {
                    var minion = chosen as Minion;
                    if (minion == null || minion.Zone != controller.DeckZone || controller.BoardZone.IsFull) return;
                    var card = minion.Card;
                    controller.DeckZone.Remove(minion);
                    Generic.SummonBlock.Invoke(game, minion, -1, source);
                    if (Thirsty(source)) Summon(game, controller, source, card.Id);
                })
            }) { Configure = ManaPowered });
            // NX2_021 MINION 5/3/5 (Rogue... Naga): Battlecry: deal 5 damage to your hero. Manathirst: restore 5 Health to it instead
            cards.Add("NX2_021", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (Thirsty(source)) Heal(source, controller.Hero, 5);
                    else Dmg(source, controller.Hero, 5, false);
                })
            }) { Configure = ManaPowered });
            // NX2_051 MINION 3/3/3 (Demon Hunter... Naga): Rush. Manathirst: gain Reborn
            cards.Add("NX2_051", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (Thirsty(source)) source[GameTag.REBORN] = 1; })
            }) { Configure = ManaPowered });
            // RLK_209 SPELL 1 (Demon Hunter): deal $1 damage to all enemies. Manathirst: with Lifesteal
            cards.Add("RLK_209", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (Thirsty(source)) source[GameTag.LIFESTEAL] = 1;
                    Do(new DamageTask(1, EntityType.ENEMIES, true), game, controller, source);
                })
            }) { Configure = ManaPowered });
            // RLK_219 MINION 3/2/3 (Neutral): Battlecry: restore 3 Health to all friendly characters. Manathirst: restore 6 instead
            cards.Add("RLK_219", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int amount = Thirsty(source) ? 6 : 3;
                    var friends = FriendlyCharacters(controller);
                    HealingRules.Heal((IPlayable)source, friends, amount);
                })
            }) { Configure = ManaPowered });
            // RLK_221 MINION 3/3/2 (Neutral): Manathirst (5): summon a random 3-Cost minion. Manathirst (10): an 8-Cost minion instead
            cards.Add("RLK_221", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int cost = controller.BaseMana >= 10 ? 8 : Thirsty(source) ? 3 : -1;
                    if (cost < 0) return;
                    var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost));
                    if (pick != null) Summon(game, controller, source, pick.Id);
                })
            }) { Configure = ManaPowered });
            // RLK_222 MINION 2/2/2 (Neutral, Legendary): Battlecry: add Astalor, the Protector to your hand. Manathirst: deal 2 damage (targets then)
            cards.Add("RLK_222", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    AddCardToHand(controller, Cards.FromId("RLK_222t1"));
                    if (Thirsty(source) && target is ICharacter victim) Dmg(source, victim, 2, false);
                })
            }) { Configure = card => { card.PoweredUpWhen(Thirsty); TargetsWhen(c => c.BaseMana >= card[ManathirstTag])(card); } });
            // RLK_222t1 MINION 5/5/5 (Neutral, Legendary): Battlecry: add Astalor, the Flamebringer to your hand. Manathirst: gain 5 Armor
            cards.Add("RLK_222t1", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    AddCardToHand(controller, Cards.FromId("RLK_222t2"));
                    if (Thirsty(source)) Do(new ArmorTask(5), game, controller, source);
                })
            }) { Configure = ManaPowered });
            // RLK_222t2 MINION 8/8/8 (Neutral, Legendary): Battlecry: deal 7 damage randomly split between all enemies. Manathirst: 14 instead
            cards.Add("RLK_222t2", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => SplitDamage(game, controller, source, Thirsty(source) ? 14 : 7))
            }) { Configure = ManaPowered });
            // RLK_518 MINION 2/3/5 (Neutral): Taunt. Manathirst: gain +2/+2 and Divine Shield
            cards.Add("RLK_518", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!Thirsty(source)) return;
                    Enchant(game, "RLK_518e", source, source);
                    source[GameTag.DIVINE_SHIELD] = 1;
                })
            }) { Configure = ManaPowered });
            cards.Add("RLK_518e", PlusPlus(2));
            // RLK_601 SPELL 1 (Warrior): draw a Taunt minion. Manathirst: double its stats (RLK_601e)
            cards.Add("RLK_601", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion m && m.HasTaunt) as Minion;
                    if (drawn != null && Thirsty(source)) Enchant(game, "RLK_601e", source, drawn, drawn.AttackDamage, drawn.Health);
                })
            }) { Configure = ManaPowered });
            cards.Add("RLK_601e", ScriptStats);
            // RLK_804 SPELL 2 (Hunter): deal $2 damage to a minion. Manathirst: draw that many cards
            cards.Add("RLK_804", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter victim) || Dead(victim)) return;
                    int dealt = Generic.DamageCharFunc((IPlayable)source, victim, 2, true);
                    if (!Thirsty(source)) return;
                    for (int i = 0; i < dealt; i++) Generic.Draw(controller);
                })
            }) { Configure = ManaPowered });
            // RLK_917 SPELL 1 (Paladin): Discover a Dragon. Manathirst: summon a 5/5 Drake with Taunt (RLK_917t)
            cards.Add("RLK_917", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (Thirsty(source)) Summon(game, controller, source, "RLK_917t");
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.DRAGON))));
                })
            }) { Configure = ManaPowered });
            cards.Add("RLK_917t", new CardDef());
            // RLK_923 SPELL 1 (Paladin): give your hero +3 Attack this turn. Manathirst: and Lifesteal
            cards.Add("RLK_923", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    TurnEffect(game, source, controller.Hero, "RLK_923e1");
                    if (Thirsty(source)) TurnEffect(game, source, controller.Hero, "RLK_923e3");
                })
            }) { Configure = ManaPowered });
            cards.Add("RLK_923e1", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) }));
            cards.Add("RLK_923e3", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.LIFESTEAL, EffectOperator.SET, 1)) }));
            // RLK_951 MINION 2/2/2 (Neutral): Battlecry: freeze an enemy minion. Manathirst: silence it first
            cards.Add("RLK_951", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim)) return;
                    if (Thirsty(source)) victim.Silence();
                    victim[GameTag.FROZEN] = 1;
                })
            }) { Configure = ManaPowered });
            // RLK_955 MINION 4/4/4 (Neutral): Rush. Manathirst: gain +2/+2
            cards.Add("RLK_955", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (Thirsty(source)) Enchant(game, "RLK_955e", source, source); })
            }) { Configure = ManaPowered });
            cards.Add("RLK_955e", PlusPlus(2));
            // RLK_960 SPELL 2 (Warrior): summon two 1/2 Guards with Taunt (RLK_960t). Manathirst: give them +1/+2 (RLK_960e)
            cards.Add("RLK_960", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var guard = Summon(game, controller, source, "RLK_960t");
                        if (guard != null && Thirsty(source)) Enchant(game, "RLK_960e", source, guard);
                    }
                })
            }) { Configure = ManaPowered });
            cards.Add("RLK_960e", Stats(1, 2));
            cards.Add("RLK_960t", new CardDef());

            // ---------------------------------------------------------------------------------------------------- Cast When Drawn
            // VAC_443 MINION 5/4/4 (Hunter, Beast): Battlecry: the next spell you draw is Cast When Drawn (VAC_443e on you)
            cards.Add("VAC_443", new CardDef(new Power { PowerTask = new AddEnchantmentTask("VAC_443e", EntityType.CONTROLLER) }));
            cards.Add("VAC_443e", Plain());
            // SW_447 MINION 8/5/5 (Druid, Legendary): Battlecry: the next 3 spells you draw are Cast When Drawn (SW_447e, one each)
            cards.Add("SW_447", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++) Enchant(game, "SW_447e", source, controller);
                })
            }));
            cards.Add("SW_447e", Plain());
            // TTN_845 SPELL 2 (Demon Hunter): Discover a spell that costs (3) or less. Shuffle 2 copies into your deck that Cast When Drawn (TTN_845e)
            var ttn845 = Follow("TTN_845", (g, c, s, chosen, d) =>
            {
                if (chosen == null) return;
                for (int i = 0; i < 2; i++)
                {
                    var copy = Entity.FromCard(c, chosen.Card);
                    if (Generic.ShuffleIntoDeck(c, s, copy)) Enchant(g, "TTN_845e", s, copy);
                }
            });
            cards.Add("TTN_845", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var offers = Offer(game, PoolOf(source, CardType.SPELL, controller.HeroClass, c => c.Cost <= 3));
                    if (offers.Length == 0) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers, FollowUp(ttn845));
                })
            }));
            cards.Add("TTN_845e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.CASTSWHENDRAWN, EffectOperator.SET, 1)) }));

            // ---------------------------------------------------------------------------------------------------- Counter
            // MAW_006 SPELL 3 (Mage): Secret: when your opponent plays a minion, Counter it
            cards.Add("MAW_006", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_MINION)
                {
                    SingleTask = ComplexTask.Secret(Cust((game, controller, source, target) =>
                        CounterRules.CounterMinion(game.CurrentEventData?.EventSource as Minion))),
                    FastExecution = true
                }
            }));
            // TSC_032 MINION 4/2/6? (Neutral, Legendary): Battlecry: secretly choose to Counter the next minion or spell your opponent plays while this is alive
            var okani = Follow("TSC_032", (g, c, s, chosen, d) =>
            {
                if (chosen == null || !(s is Minion okaniMinion) || okaniMinion.Zone != c.BoardZone) return;
                Enchant(g, "TSC_032e3", s, okaniMinion, chosen.Card.Id == "TSC_032t" ? 1 : 2);
            });
            cards.Add("TSC_032", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var offers = new[] { Cards.FromId("TSC_032t"), Cards.FromId("TSC_032t2") };
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers, FollowUp(okani));
                }),
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var played = game.CurrentEventData?.EventSource;
                        int mode = CounterRules.OkaniMode(source);
                        bool countered = mode == 1 && played is Minion minion && CounterRules.CounterMinion(minion)
                            || mode == 2 && played is Spell spell && CounterRules.CounterSpell(spell);
                        if (countered) CounterRules.OkaniDone(source);
                    })
                }
            }));
            cards.Add("TSC_032e3", Plain());
            cards.Add("TSC_032t", new CardDef());
            cards.Add("TSC_032t2", new CardDef());

            Wave5H1InfuseCardsGen.AddAll(cards);
        }
    }
}
