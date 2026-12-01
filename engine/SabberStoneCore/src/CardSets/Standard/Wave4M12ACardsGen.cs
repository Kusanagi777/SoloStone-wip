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
using static SabberStoneCore.CardSets.Standard.Wave4M8CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M12, part A: the minions of Festival of Legends (ETC_).</summary>
    public static class Wave4M12ACardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Soloists(cards);
            Neutral(cards);
            ClassMinions(cards);
            MoreMinions(cards);
            MoreMinions2(cards);
        }

        private static void Soloists(Dictionary<string, CardDef> cards)
        {
            // ETC_026 MINION 5/4/5 (Demon Hunter): with no other minions, draw a spell, a minion and a weapon
            cards.Add("ETC_026", new CardDef(new Power
            {
                PowerTask = WhenAlone((game, controller, source, target) =>
                {
                    DrawWhere(game, controller, p => p is Spell);
                    DrawWhere(game, controller, p => p is Minion);
                    DrawWhere(game, controller, p => p is Weapon);
                })
            }));
            // ETC_028 MINION 3/4/3 (Hunter): with no other minions, discover a Secret of your class and put it into play (Secrets already in play are not offered)
            var etc028 = Follow("ETC_028", (g, c, s, chosen, d) =>
            {
                Generic.RemoveFromZone(c, chosen);
                PutSecret(g, c, chosen.Card);
            });
            cards.Add("ETC_028", new CardDef(new Power
            {
                PowerTask = WhenAlone((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, controller.HeroClass, c => c.IsSecret && !controller.SecretZone.HasSameCard(c));
                    DiscoverToHand(game, controller, source, Offer(game, pool), etc028);
                })
            }));
            // ETC_029 MINION 4/2/4 (Mage): with no other minions, summon two 1/2 Amps with Spell Damage +1 (ETC_029t)
            cards.Add("ETC_029", new CardDef(new Power
            {
                PowerTask = WhenAlone((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "ETC_029t");
                    Summon(game, controller, source, "ETC_029t");
                })
            }));
            cards.Add("ETC_029t", new CardDef());
            // ETC_034 MINION 5/4/5 (Warlock): with no other minions, 3 damage to all enemy minions
            cards.Add("ETC_034", new CardDef(new Power
            {
                PowerTask = WhenAlone((game, controller, source, target) =>
                {
                    foreach (var m in controller.Opponent.BoardZone.ToArray()) Generic.DamageCharFunc((IPlayable)source, m, 3, false);
                })
            }));
            // ETC_035 MINION 5/5/5 (Warrior): with no other minions, +2/+2 (ETC_035e) and Rush; Taunt from the row
            cards.Add("ETC_035", new CardDef(new Power
            {
                PowerTask = WhenAlone((game, controller, source, target) =>
                {
                    Enchant(game, "ETC_035e", source, source);
                    source[GameTag.RUSH] = 1;
                })
            }));
            cards.Add("ETC_035e", PlusPlus(2));
            // ETC_101 MINION 3/4/3 (Rogue... Shaman neutral class 12): with no other minions, 2 damage
            cards.Add("ETC_101", new CardDef(OptionalTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (Alone(controller, source) && target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, 2, false);
                })
            }) { Configure = TargetsWhen(c => c.BoardZone.Count == 0) });
            // ETC_358 MINION 1/1/1 (Shaman, Murloc): with no other minions, add a Saxophone Soloist to your hand
            cards.Add("ETC_358", new CardDef(new Power
            {
                PowerTask = WhenAlone((game, controller, source, target) => AddCardToHand(controller, source.Card))
            }));
        }

        private static void Neutral(Dictionary<string, CardDef> cards)
        {
            // ETC_068 MINION 2/2/2 (Warlock): take Fatigue damage, gain that much Attack and Health (ETC_068e, script stats)
            cards.Add("ETC_068", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int damage = TakeFatigue(game, controller);
                    if (source.Zone?.Type == Zone.PLAY) Enchant(game, "ETC_068e", source, source, damage, damage);
                })
            }));
            cards.Add("ETC_068e", Stats);
            // ETC_070 MINION 3/4/4 (Warlock): take Fatigue damage, summon that many 3/3 Imps (ETC_070t)
            cards.Add("ETC_070", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int damage = TakeFatigue(game, controller);
                    for (int i = 0; i < damage && !controller.BoardZone.IsFull && game.State != State.COMPLETE; i++) Summon(game, controller, source, "ETC_070t");
                })
            }));
            cards.Add("ETC_070t", new CardDef());
            // ETC_071 MINION 3/5/5 (Warlock, Taunt): Deathrattle: both players draw 2 cards, discard 2 cards and destroy the top 2 cards of their deck
            cards.Add("ETC_071", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var player in new[] { controller, controller.Opponent })
                    {
                        for (int i = 0; i < 2; i++) Generic.Draw(player);
                        for (int i = 0; i < 2 && !player.HandZone.IsEmpty; i++)
                            Generic.DiscardBlock.Invoke(player, PickOne(game, player.HandZone.ToList()));
                        for (int i = 0; i < 2 && !player.DeckZone.IsEmpty; i++) Generic.RemoveFromZone(player, player.DeckZone.TopCard);
                    }
                })
            }));
            // ETC_077 MINION 2/4/2 (Rogue, Mech): Combo: add a random Combo card to your hand
            cards.Add("ETC_077", new CardDef(new Power
            {
                ComboTask = Cust((game, controller, source, target) =>
                {
                    var pool = new[] { CardType.MINION, CardType.SPELL, CardType.WEAPON }.SelectMany(t => PoolOf(source, t, CardClass.INVALID, c => c.Combo)).ToArray();
                    AddRandomToHand(game, controller, source, pool);
                })
            }));
            // ETC_073 MINION 3/1/3 (Rogue): Rush Combo: +1/+1 for each other Combo card you've played this game (ETC_073e, script stats)
            cards.Add("ETC_073", new CardDef(new Power
            {
                ComboTask = Cust((game, controller, source, target) =>
                {
                    int n = PlayedCards(controller, source.Id).Count(c => c.Combo);
                    if (n > 0) Enchant(game, "ETC_073e", source, source, n, n);
                })
            }));
            cards.Add("ETC_073e", Stats);
            // ETC_078 MINION 5/5/5 (Rogue, Mech, Legendary): both players equip 1/2 Microphones; the opponent's (ETC_078t) adds 1 to all damage its hero takes
            cards.Add("ETC_078", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new WeaponTask("ETC_078t2"), new WeaponTask("ETC_078t", true))
            }));
            cards.Add("ETC_078t2", new CardDef());
            cards.Add("ETC_078e2", new CardDef());
            cards.Add("ETC_078t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PREDAMAGE)
                {
                    TriggerSource = TriggerSource.HERO,
                    FastExecution = true,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData != null && me.Game.CurrentEventData.EventNumber > 0),
                    SingleTask = new CustomTask((g, c, s, t, stack) => g.CurrentEventData.EventNumber = DamageArithmetic.Add(g.CurrentEventData.EventNumber, 1))
                }
            }));
            // ETC_087 MINION 2/3/2 (Warlock... class 12, Mech): set your maximum Mana and hand size to 11
            cards.Add("ETC_087", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    controller[GameTag.MAXRESOURCES] = 11;
                    controller[GameTag.MAXHANDSIZE] = 11;
                })
            }));
            // ETC_089 MINION 3/5/3 (class 12, Elemental): at the start of EACH turn, lose 1 Attack or 1 Health at random (ETC_089e / ETC_089e2)
            cards.Add("ETC_089", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerSource = TriggerSource.ALL,
                    EitherTurn = true,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        game.OnRandomHappened(true);
                        Enchant(game, game.Random.Next(2) == 0 ? "ETC_089e" : "ETC_089e2", source, source);
                    })
                }
            }));
            cards.Add("ETC_089e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(-1)) }));
            cards.Add("ETC_089e2", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(-1)) }));
            // ETC_098 MINION 3/3/3 (class 12): summon a 0/3 Instrument Case (ETC_098t) for your opponent; its Deathrattle adds a random weapon to the hand of its controller's opponent
            cards.Add("ETC_098", new CardDef(new Power { PowerTask = new SummonOpTask("ETC_098t", 1) }));
            cards.Add("ETC_098t", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                    AddRandomToHand(game, controller.Opponent, source, PoolOf(source, CardType.WEAPON, CardClass.INVALID, c => true)))
            }));
            // ETC_102 MINION 1/1/1 (class 12): give your weapon +1 Durability (ETC_102e)
            cards.Add("ETC_102", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.Hero.Weapon != null) Enchant(game, "ETC_102e", source, controller.Hero.Weapon);
                })
            }));
            cards.Add("ETC_102e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1)) }));
            // ETC_103 MINION 2/1/2 (class 12): discover a spell from your opponent's class that isn't in their deck
            cards.Add("ETC_103", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var theirs = controller.Opponent.DeckZone.Select(p => p.Card.Id).ToHashSet();
                    var pool = PoolOf(source, CardType.SPELL, controller.Opponent.HeroClass, c => !theirs.Contains(c.Id));
                    DiscoverToHand(game, controller, source, Offer(game, pool));
                })
            }));
            // ETC_104 MINION 1/1/1 (Murloc): Deathrattle: give ANY other minion +1/+1 and this Deathrattle (ETC_104e)
            cards.Add("ETC_104", new CardDef(new Power { DeathrattleTask = CrowdSurf("ETC_104e") }));
            cards.Add("ETC_104e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(1)),
                DeathrattleTask = CrowdSurf("ETC_104e")
            }));
            // ETC_106 MINION 1/2/1 (Mech): the next Mech you play costs (1) less (ETC_106e)
            cards.Add("ETC_106", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "ETC_106e", source, controller, 1)) }));
            cards.Add("ETC_106e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Restless = true, Condition = new SelfCondition(IsMechMinion) },
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsMechMinion),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Enchantment e) e.Remove();
                    })
                }
            }));
            // ETC_110 MINION 3/3/4 (class 12): transform into a 3/3 copy of a minion (ETC_110e)
            cards.Add("ETC_110", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target == null) return;
                    new TransformCopyTask().Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });
                    Enchant(game, "ETC_110e", source, source);
                })
            }));
            cards.Add("ETC_110e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(3)) }));
            // ETC_121 MINION 4/3/3 (Draenei... Legendary): copy each minion of a different type in your hand
            cards.Add("ETC_121", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var minion in OnePerType(game, controller.HandZone.Where(p => p is Minion).ToList()))
                        AddCardToHand(controller, minion.Card);
                })
            }));
        }

        private static bool IsMechMinion(IPlayable me) => me is Minion && me.Card.IsRace(Race.MECHANICAL);

        // The Deathrattle of Crowd Surfer: a random other minion gets +1/+1 and the Deathrattle again
        private static ISimpleTask CrowdSurf(string enchantmentId) => Cust((game, controller, source, target) =>
        {
            var others = controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => m != source && !m.ToBeDestroyed && !m.Untouchable).Cast<IPlayable>().ToList();
            var pick = PickOne(game, others);
            if (pick != null) Enchant(game, enchantmentId, source, pick);
        });

        private static void MoreMinions(Dictionary<string, CardDef> cards)
        {
            // ETC_371 MINION 5/5/5 (Shaman, Legendary): for the rest of the game your Overload cards cost (1) less (ETC_371e1 on you; ETC_371e2 names the discount)
            cards.Add("ETC_371", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "ETC_371e1", source, controller)) }));
            cards.Add("ETC_371e1", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Restless = true, Condition = new SelfCondition(me => me.Card.HasOverload) }
            }));
            cards.Add("ETC_371e2", new CardDef());
            // ETC_375 MINION 1/1/1 (Druid): Choose One: draw a Beast (ETC_375a); or discover a Beast (ETC_375b)
            cards.Add("ETC_375", new CardDef());
            cards.Add("ETC_375a", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DrawWhere(game, controller, p => p is Minion && p.Card.IsRace(Race.BEAST)))
            }));
            cards.Add("ETC_375b", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.BEAST)))))
            }));
            // ETC_398 MINION 2/2/2 (Demon Hunter, Demon): your hero has Lifesteal
            cards.Add("ETC_398", new CardDef(new Power { Aura = new Aura(AuraType.HERO, Effects.Lifesteal) }));
            // ETC_399 MINION 3/4/4 (Demon Hunter, Legendary): Rush; after a friendly Rush minion attacks, give your minions +1 Attack (ETC_399e)
            cards.Add("ETC_399", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventSource is Minion m && m.IsRush),
                    SingleTask = Cust((game, controller, source, target) => EnchantAll(game, "ETC_399e", source, controller.BoardZone.Cast<IPlayable>()))
                }
            }));
            cards.Add("ETC_399e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // ETC_408 MINION 2/3/3 (Warrior): Rush; +1/+1 for each minion of a different type you've played this game (ETC_408e, script stats)
            cards.Add("ETC_408", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = PlayedCards(controller, source.Id).Where(c => c.Type == CardType.MINION && MainRace(c) != Race.INVALID)
                        .Select(c => c.IsRace(Race.ALL) ? Race.ALL : MainRace(c)).Distinct().Count();
                    if (n > 0) Enchant(game, "ETC_408e", source, source, n, n);
                })
            }));
            cards.Add("ETC_408e", Stats);
            // ETC_419 MINION 3/8/8 (class 12, Naga): Rush; after this attacks, gain +1 Attack (ETC_419e) and attack a random enemy minion
            cards.Add("ETC_419", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Minion me) || me.Zone?.Type != Zone.PLAY || me.ToBeDestroyed) return;
                        Enchant(game, "ETC_419e", source, source);
                        var foes = controller.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable && !m.HasStealth).Cast<ICharacter>().ToList();
                        var victim = PickOne(game, foes);
                        if (victim == null) return;
                        game.TaskQueue.StartEvent();
                        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, me, victim, new TaskStack { Playables = new List<IPlayable>() });
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                    })
                }
            }));
            cards.Add("ETC_419e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // ETC_420 MINION 2/3/3 (class 12): give a friendly minion Attack and Health equal to this minion's (ETC_420e, script stats)
            cards.Add("ETC_420", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m && source is Minion me) Enchant(game, "ETC_420e", source, m, me.AttackDamage, me.Health);
                })
            }));
            cards.Add("ETC_420e", Stats);
            // ETC_422 MINION 3/2/4 (class 12, Mech): after you play a {0}-Cost card, draw a {1}-Cost card, then both numbers rise by 1 (script data 1 and 2, starting 1 and 2)
            cards.Add("ETC_422", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target == null || target.Id == source.Id || target.Cost != Count(source)) return;
                        int draw = Math.Max(2, source[GameTag.TAG_SCRIPT_DATA_NUM_2]);
                        DrawWhere(game, controller, p => p.Card.Cost == draw);
                        Bump(source);
                        source[GameTag.TAG_SCRIPT_DATA_NUM_2] = draw + 1;
                    })
                }
            }));
            // ETC_425 MINION 5/4/4 (class 12, Legendary): add two 3/3 Bots (ETC_425t) to your opponent's hand; Deathrattle: summon two for yourself
            cards.Add("ETC_425", new CardDef(new Power
            {
                PowerTask = new AddCardTo("ETC_425t", EntityType.OP_HAND, 2),
                DeathrattleTask = new SummonTask("ETC_425t", 2, SummonSide.DEATHRATTLE)
            }));
            cards.Add("ETC_425t", new CardDef());
            // ETC_522 MINION 6/5/3 (Death Knight, Naga): Lifesteal; after your hero gains Health, summon a Die-Hard Fan (ETC_522t) with that much Attack and Health
            cards.Add("ETC_522", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.HEAL)
                {
                    TriggerSource = TriggerSource.HERO,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData != null && me.Game.CurrentEventData.EventNumber > 0),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        int amount = game.CurrentEventData.EventNumber;
                        var fan = Summon(game, controller, source, "ETC_522t");
                        if (fan != null) { fan[GameTag.ATK] = amount; fan[GameTag.HEALTH] = amount; }
                    })
                }
            }));
            cards.Add("ETC_522t", new CardDef());
            // ETC_526 MINION 5/8/8 (Death Knight, Naga, Legendary... Charge, Taunt from the row): Deathrattle: summon a 9/9 Blight Boar (ETC_526t)
            cards.Add("ETC_526", new CardDef(new Power { DeathrattleTask = new SummonTask("ETC_526t", SummonSide.DEATHRATTLE) }));
            cards.Add("ETC_526t", new CardDef());
            // ETC_534 MINION 3/3/4 (Mage): after ANY minion takes exactly 1 damage, destroy it
            cards.Add("ETC_534", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.ALL_MINIONS,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData != null && me.Game.CurrentEventData.EventNumber == 1),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (game.CurrentEventData.EventTarget is Minion victim && !victim.ToBeDestroyed) victim.Destroy();
                    })
                }
            }));
            // ETC_536 MINION 3/2/2 (Mage, Mech): Deathrattle: copy the highest Cost spell in your hand
            cards.Add("ETC_536", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var spells = controller.HandZone.Where(p => p is Spell).ToList();
                    if (spells.Count == 0) return;
                    int top = spells.Max(p => p.Cost);
                    AddCardToHand(controller, PickOne(game, spells.Where(p => p.Cost == top).ToList()).Card);
                })
            }));
            // ETC_540 MINION 2/4/5 (class 12): after you cast a spell, add a random Fire spell to your hand
            cards.Add("ETC_540", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                        AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, CardClass.INVALID, IsFireCard)))
                }
            }));
            // ETC_742 MINION 2/2/2 (class 12, Elemental): Rush; if the last card you played costs (1), gain +1/+1 (ETC_742e)
            cards.Add("ETC_742", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var last = controller.PlayHistory.Where(e => e.SourceCard != null && e.SourceId != source.Id).Select(e => e.SourceCard).LastOrDefault();
                    if (last != null && last.Cost == 1) Enchant(game, "ETC_742e", source, source);
                })
            }));
            cards.Add("ETC_742e", PlusPlus(1));
            // ETC_833 MINION 2/3/2 (Hunter, Undead): after you cast a spell, deal 1 damage to the lowest Health enemy
            cards.Add("ETC_833", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var foes = LivingEnemies(controller);
                        if (foes.Count == 0) return;
                        int low = foes.Min(f => f.Health);
                        var pick = PickOne(game, foes.Where(f => f.Health == low).ToList());
                        Generic.DamageCharFunc((IPlayable)source, pick, 1, false);
                    })
                }
            }));
            // ETC_836 MINION 6/10/6 (Hunter, Beast, Legendary): Rush; fill your opponent's hand with Bananas (EX1_014t)
            cards.Add("ETC_836", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    while (!controller.Opponent.HandZone.IsFull && game.State != State.COMPLETE) AddCardToHand(controller.Opponent, Cards.FromId("EX1_014t"));
                })
            }));
            // ETC_840 MINION 5/6/10 (Hunter, Beast): Rush; whenever this attacks, draw a Beast and gain its stats (ETC_840e, script stats)
            cards.Add("ETC_840", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var beast = DrawWhere(game, controller, p => p is Minion && p.Card.IsRace(Race.BEAST)) as Minion;
                        if (beast != null) Enchant(game, "ETC_840e", source, source, beast.AttackDamage, beast.Health);
                    })
                }
            }));
            cards.Add("ETC_840e", Stats);
        }

        private static void MoreMinions2(Dictionary<string, CardDef> cards)
        {
            // ETC_349 MINION 5/6/5 (class 12, Naga): Deathrattle: summon a random 5-Cost minion from the past (a minion of the Wild sets)
            cards.Add("ETC_349", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 5 && !Cards.IsFormatLegal(c, FormatType.FT_STANDARD)));
                    if (pick != null && !controller.BoardZone.IsFull) Summon(game, controller, source, pick.Id, SummonSide.DEATHRATTLE);
                })
            }));
            // ETC_395 MINION 8/9/9 (Mage, Legendary): set the Cost of the spells in your hand to (0) (ETC_395e); after you cast one of the discounted spells, the others cost (1) more (ETC_395e2)
            cards.Add("ETC_395", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var spell in controller.HandZone.Where(p => p is Spell).ToArray()) Enchant(game, "ETC_395e", source, spell);
                })
            }));
            cards.Add("ETC_395e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.SetCost(0)),
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(sender => sender is Spell && sender.AppliedEnchantments != null && sender.AppliedEnchantments.Any(e => e.Card.Id == "ETC_395e")),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Enchantment e && e.Target is IPlayable held && target != null && held.Id != target.Id && held.Zone == controller.HandZone)
                            Enchant(game, "ETC_395e2", source, held);
                    })
                }
            }));
            cards.Add("ETC_395e2", new CardDef(new Power { Enchant = new Enchant(Effects.AddCost(1)) }));
        }

        private static void ClassMinions(Dictionary<string, CardDef> cards)
        {
            // ETC_321 MINION 3/9/9 (Paladin... class 5, Mech): Taunt, Divine Shield; Deathrattle: three Annoy-o-Tron (GVG_085, 1/2 Taunt and Divine Shield)
            cards.Add("ETC_321", new CardDef(new Power { DeathrattleTask = new SummonTask("GVG_085", 3, SummonSide.DEATHRATTLE) }));
            // ETC_324 MINION 4/4/4 (Paladin, Beast): Divine Shield; after a friendly character loses Divine Shield, draw a card
            cards.Add("ETC_324", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.LOSE_DIVINE_SHIELD)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    SingleTask = new DrawTask()
                }
            }));
            // ETC_336 MINION 2/4/4 (class 12, Beast): Charge; +1/+1 for each other Freebird you've played this game (ETC_336e, script stats)
            cards.Add("ETC_336", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = PlayedCards(controller, source.Id).Count(c => c.Id == "ETC_336");
                    if (n > 0) Enchant(game, "ETC_336e", source, source, n, n);
                })
            }));
            cards.Add("ETC_336e", Stats);
            // ETC_337 MINION 2/3/3 (Paladin, Murloc): Divine Shield; your minions with Divine Shield have +2 Attack (ETC_337e)
            cards.Add("ETC_337", new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.Attack_N(2)) { Condition = new SelfCondition(me => me is Minion m && m.HasDivineShield) }
            }));
            cards.Add("ETC_337e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // ETC_350 MINION 3/2/2 (class 12, Beast): +1/+1 to each minion of a different type in your hand (ETC_350e)
            cards.Add("ETC_350", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var minion in OnePerType(game, controller.HandZone.Where(p => p is Minion).ToList())) Enchant(game, "ETC_350e", source, minion);
                })
            }));
            cards.Add("ETC_350e", PlusPlus(1));
            // ETC_355 MINION 3/1/1 (Warrior, Draenei): after you gain Armor, gain 2 more
            cards.Add("ETC_355", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ARMOR)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) => controller.Hero.Armor += 2)
                }
            }));
            // ETC_359 MINION 2/1/1 (Shaman, Undead): if you're Overloaded, discover a spell from your deck
            var etc359 = DiscoverFromDeck(p => p is Spell, (g, c, s, chosen) => Generic.Draw(c, chosen));
            cards.Add("ETC_359", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.OverloadLocked <= 0) return;
                    etc359.Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
        }
    }
}
