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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M6: Fractured in Alterac Valley, the neutral and class cards from AV_100 to AV_295 (see <see cref="Wave4M6CardsGen"/>).</summary>
    public static class Wave4M6AlteracACardsGen
    {
        private static CardDef Plain() => new CardDef();

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // AV_100 MINION 4/4/4 (Neutral, Legendary): if this costs more than every minion in your deck, summon one of those minions
            cards.Add("AV_100", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var minions = DeckMinions(controller);
                    if (minions.Count == 0 || !minions.All(m => ((IPlayable)source).Cost > m.Cost)) return;
                    SummonFromDeck(game, controller, source, PickOne(game, minions));
                })
            }));
            // AV_101 MINION 3/4/? (Neutral): Battlecry: draw a Frost spell
            cards.Add("AV_101", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DrawWhere(game, controller, p => IsFrostSpell(p)))
            }));
            // AV_108 SPELL 10 (Warrior): 5 damage to all minions; costs (1) less for each Armor you have
            cards.Add("AV_108", new CardDef(new Power
            {
                PowerTask = new DamageTask(5, EntityType.ALLMINIONS, true),
                Aura = new AdaptiveCostEffect(p => p.Controller.Hero.Armor)
            }));
            // AV_109 SPELL 2 (Warrior): gain 10 Armor; at the start of your next turn lose 5 Armor (AV_109e on the controller)
            cards.Add("AV_109", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ArmorTask(10),
                    new AddEnchantmentTask("AV_109e", EntityType.CONTROLLER))
            }));
            cards.Add("AV_109e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = ComplexTask.Create(
                        Cust((game, controller, source, target) => controller.Hero.Armor = Math.Max(0, controller.Hero.Armor - 5)),
                        RemoveEnchantmentTask.Task)
                }
            }));
            // AV_112 MINION 3/3/? (Neutral): Battlecry: if you're holding a Frost spell, gain 5 Armor
            cards.Add("AV_112", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.HandZone.Any(p => IsFrostSpell(p))), new ArmorTask(5))
            }));
            // AV_114 MINION 2/2/1 (Mage): Battlecry: reduce the Cost of the highest Cost spell in your hand by (1) (AV_114e)
            cards.Add("AV_114", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var spells = controller.HandZone.Where(p => p is Spell).ToList();
                    if (spells.Count == 0) return;
                    int top = spells.Max(p => p.Cost);
                    var pick = PickOne(game, spells.Where(p => p.Cost == top).ToList());
                    Enchant(game, "AV_114e", source, pick);
                })
            }));
            cards.Add("AV_114e", CostsLess(1));
            // AV_116 SPELL 4 (Mage): add a copy of a 7, 8, 9, and 10-Cost spell in your deck to your hand
            cards.Add("AV_116", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (int cost in new[] { 7, 8, 9, 10 })
                    {
                        var pick = PickOne(game, controller.DeckZone.Where(p => p is Spell && p.Card.Cost == cost).ToList());
                        if (pick != null) AddCopyToHand(game, controller, pick.Card);
                    }
                })
            }));
            // AV_118 MINION 2/2/2 (Demon Hunter): after your hero attacks, summon two 1/1 Felwings
            cards.Add("AV_118", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = ComplexTask.Create(new SummonTask(Felwing, SummonSide.RIGHT), new SummonTask(Felwing, SummonSide.RIGHT))
                }
            }));
            // AV_119 SPELL 2 (Warrior): your minions cost (2) less this turn, but not less than (1) (AV_119e's hand auras)
            cards.Add("AV_119", new CardDef(new Power { PowerTask = new AddEnchantmentTask("AV_119e", EntityType.CONTROLLER) }));
            cards.Add("AV_119e", new CardDef(new Power
            {
                Aura = new MultiAura(
                    new Aura(AuraType.HAND, Effects.ReduceCost(2)) { Restless = true, Condition = new SelfCondition(me => me is Minion && me.Card.Cost >= 3) },
                    new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Restless = true, Condition = new SelfCondition(me => me is Minion && me.Card.Cost == 2) }),
                Trigger = new Trigger(TriggerType.TURN_END) { EitherTurn = true, SingleTask = RemoveEnchantmentTask.Task }
            }));
            // AV_125 MINION 4/4/4 (Neutral, Naga): Battlecry: with at least 2 other minions, gain +2/+2 (AV_125e)
            cards.Add("AV_125", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.BoardZone.Count(m => m.Id != me.Id) >= 2),
                    new AddEnchantmentTask("AV_125e", EntityType.SOURCE))
            }));
            cards.Add("AV_125e", PlusPlus(2));
            // AV_126 MINION 2/3/? (Neutral): Battlecry: if your opponent has 2 or more minions, 1 damage to all enemy minions
            cards.Add("AV_126", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.Opponent.BoardZone.Count >= 2),
                    new DamageTask(1, EntityType.OP_MINIONS, true))
            }));
            // AV_127 MINION 4/4/? (Neutral, Elemental): whenever you cast a Frost spell, gain +2/+2 (AV_127e)
            cards.Add("AV_127", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventSource != null && IsFrost(me.Game.CurrentEventData.EventSource.Card)),
                    SingleTask = new AddEnchantmentTask("AV_127e", EntityType.SOURCE)
                }
            }));
            cards.Add("AV_127e", PlusPlus(2));
            // AV_129 MINION 4/?/5 (Neutral): whenever this minion takes damage, give your minions +1 Attack (AV_129e)
            cards.Add("AV_129", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = ComplexTask.Create(
                        new IncludeTask(EntityType.MINIONS),
                        new AddEnchantmentTask("AV_129e", EntityType.STACK))
                }
            }));
            cards.Add("AV_129e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // AV_135 MINION 2/?/4 (Neutral, Taunt): costs (1) if you took 5 or more damage on your opponent's turn (the latest turn of the opponent)
            cards.Add("AV_135", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p =>
                {
                    var game = p.Game;
                    int turn = p.Controller.Opponent.Id == game.CurrentPlayer.Id ? game.Turn : game.Turn - 1;
                    int taken = game.HistoryFacts.Query.Damage().Where(f => f.VictimType == CardType.HERO && f.VictimControllerId == p.Controller.Id
                        && f.Turn == turn && f.ActiveControllerId != p.Controller.Id).Sum(f => f.Amount);
                    return taken >= 5 ? Math.Max(0, p.Card.Cost - 1) : 0;
                })
            }) { Configure = card => card.ConsumesHistory = true });
            // AV_136 MINION 2/?/3 (Neutral): Battlecry: add 2 Armor Scraps (AV_136t: give a minion +2 Health, AV_136e) to your hand
            cards.Add("AV_136", new CardDef(new Power { PowerTask = new AddCardTo("AV_136t", EntityType.HAND, 2) }));
            cards.Add("AV_136t", new CardDef(MinionTarget, new Power { PowerTask = new AddEnchantmentTask("AV_136e", EntityType.TARGET) }));
            cards.Add("AV_136e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) }));
            // AV_137 MINION 1/?/1 (Neutral): after your opponent casts a spell, summon another Irondeep Trogg
            cards.Add("AV_137", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = new SummonTask("AV_137", SummonSide.RIGHT)
                }
            }));
            // AV_138 MINION 4/?/3 (Neutral): Battlecry: destroy an enemy Legendary minion
            cards.Add("AV_138", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET, PlayReq.REQ_LEGENDARY_TARGET), new Power
            {
                PowerTask = new DestroyTask(EntityType.TARGET)
            }));
            // AV_139 MINION 3/?/8 (Neutral, Naga): at the end of your turn, eat a random enemy minion and gain its stats (AV_139e)
            cards.Add("AV_139", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable).ToList());
                        if (pick == null) return;
                        int attack = pick.AttackDamage, health = pick.Health;
                        pick.Destroy();
                        Enchant(game, "AV_139e", source, source, attack, health);
                    })
                }
            }));
            cards.Add("AV_139e", ScriptStats);
            // AV_141t MINION 8/?/10 (Neutral, Elemental, Legendary): Rush, Windfury; costs (5) less if you have 15 Health or less
            cards.Add("AV_141t", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.Hero.Health <= 15 ? 5 : 0)
            }));
            // AV_142t MINION 1/?/1 (Neutral, Legendary): Battlecry: spend the rest of your Mana; for each, +2/+2, Rush, Divine Shield or Taunt at random
            cards.Add("AV_142t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int spent = controller.RemainingMana;
                    if (spent <= 0 || !(source is Minion me)) return;
                    controller.UsedMana = controller.BaseMana + controller.TemporaryMana - controller.OverloadLocked;
                    for (int i = 0; i < spent; i++)
                    {
                        game.OnRandomHappened(true);
                        switch (game.Random.Next(4))
                        {
                            case 0: Enchant(game, "AV_127e", source, source); break;
                            case 1: me.IsRush = true; break;
                            case 2: me.HasDivineShield = true; break;
                            default: me.HasTaunt = true; break;
                        }
                    }
                })
            }));
            // AV_145 MINION 6/6/6 (Warrior, Legendary): Battlecry: if you've gained 15 or more Armor this game, gain +3/+3 and Charge (AV_145e)
            cards.Add("AV_145", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int gained = game.HistoryFacts.Query.ArmorGains().Where(f => f.ControllerId == controller.Id).Sum(f => f.Amount);
                    if (gained >= 15) Enchant(game, "AV_145e", source, source);
                })
            }) { Configure = card => card.ConsumesHistory = true });
            cards.Add("AV_145e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3).Concat(new IEffect[] { Effects.Charge }).ToArray()) }));
            // AV_211 MINION 4/?/4 (Druid, Beast): Stealth; Deathrattle: summon a 2/2 Wolf with Stealth (AV_211t)
            cards.Add("AV_211", new CardDef(new Power { DeathrattleTask = new SummonTask("AV_211t", SummonSide.DEATHRATTLE) }));
            cards.Add("AV_211t", Plain());
            // AV_219 MINION 2/?/2 (Neutral): Battlecry: add two 1/1 Rams with Rush (AV_219t) to your hand
            cards.Add("AV_219", new CardDef(new Power { PowerTask = new AddCardTo("AV_219t", EntityType.HAND, 2) }));
            cards.Add("AV_219t", Plain());
            // AV_222 MINION 3/?/5 (Neutral): Battlecry: 1 damage to all other minions; if any die, repeat this
            cards.Add("AV_222", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int guard = 0; guard < 60; guard++)
                    {
                        var victims = game.Minions.Where(m => m.Id != source.Id && !m.ToBeDestroyed && m.Health > 0).ToList();
                        if (victims.Count == 0) break;
                        bool any = false;
                        foreach (var m in victims)
                        {
                            Generic.DamageCharFunc((IPlayable)source, m, 1, false);
                        }
                        game.DeathProcessingAndAuraUpdate();
                        any = victims.Any(m => m.Zone?.Type != Zone.PLAY || m.IsDead);
                        if (!any) break;
                    }
                })
            }));
            // AV_223 MINION 4/?/4 (Neutral, Legendary): Battlecry: if this costs less than every minion in your deck, reduce their Cost by (3) (AV_223e)
            cards.Add("AV_223", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var minions = DeckMinions(controller);
                    if (minions.Count == 0 || !minions.All(m => ((IPlayable)source).Cost < m.Cost)) return;
                    EnchantAll(game, "AV_223e", source, minions);
                })
            }));
            cards.Add("AV_223e", CostsLess(3));
            // AV_255 MINION 5/?/6 (Shaman, Elemental): Battlecry: Freeze all other minions
            cards.Add("AV_255", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) =>
            {
                foreach (var m in game.Minions.Where(x => x.Id != source.Id).ToList()) m.IsFrozen = true;
            }) }));
            // AV_256 MINION 2/?/3 (Neutral): Battlecry: swap the Attack and Health of all minions in both players' hands (AV_256e)
            cards.Add("AV_256", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.HandZone.Concat(controller.Opponent.HandZone).OfType<Minion>().ToList())
                    {
                        int attack = m.AttackDamage, health = m.BaseHealth;
                        Enchant(game, "AV_256e", source, m, health, attack);
                    }
                })
            }));
            cards.Add("AV_256e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0), Effects.SetMaxHealth(0)) { UseScriptTag = true } }));
            // AV_260 MINION 3/?/2 (Shaman, Elemental): Battlecry: add a Windchill (AV_266) to your hand
            cards.Add("AV_260", new CardDef(new Power { PowerTask = new AddCardTo("AV_266", EntityType.HAND) }));
            // AV_262 MINION 2/?/4 (Demon Hunter, Taunt): Battlecry: if you're holding a Demon that costs (5) or more, gain +1/+2 (AV_262e2)
            cards.Add("AV_262", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.HandZone.Any(p => p is Minion m && m.IsRace(Race.DEMON) && p.Cost >= 5)),
                    new AddEnchantmentTask("AV_262e2", EntityType.SOURCE))
            }));
            cards.Add("AV_262e2", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) }));
            // AV_264 SPELL 5 (Demon Hunter, Fel Sigil): at the start of your next turn, summon a random Demon from your hand
            cards.Add("AV_264", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    RemoveAfterTriggered = true,
                    SingleTask = ComplexTask.Create(
                        new IncludeTask(EntityType.HAND),
                        new FilterStackTask(SelfCondition.IsRace(Race.DEMON)),
                        new FilterStackTask(SelfCondition.IsMinion),
                        new RandomTask(1, EntityType.STACK),
                        new RemoveFromHand(EntityType.STACK),
                        new SummonTask(SummonSide.SPELL, removeFromStack: true))
                }
            }));
            // AV_265 MINION 8/?/13 (Demon Hunter, Demon): costs (1) less for each friendly minion that died this game
            cards.Add("AV_265", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.Deaths().Count(f => f.ControllerId == p.Controller.Id))
            }) { Configure = card => card.ConsumesHistory = true });
            // AV_267 MINION 6/6/6 (Demon Hunter, Legendary): Battlecry: transform into a 6/6 copy of a Demon in your deck (AV_267e2)
            cards.Add("AV_267", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.DeckZone.Where(p => p is Minion m && m.IsRace(Race.DEMON)).ToList());
                    if (pick == null || !(source is Minion me)) return;
                    if (!Generic.TransformBlock.Invoke(controller, pick.Card, me)) return;
                    var now = controller.BoardZone.LastOrDefault(m => m.Card.Id == pick.Card.Id && m.Id != me.Id) ?? null;
                    if (now != null) Enchant(game, "AV_267e2", source, now);
                })
            }));
            cards.Add("AV_267e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(6)) }));
            // AV_269 SPELL 4 (Demon Hunter): summon a 4/2 Demon with Rush; if it dies this turn, summon another (AV_269e)
            cards.Add("AV_269", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var satyr = Summon(game, controller, source, "AV_269t", SummonSide.SPELL);
                    if (satyr != null) TurnEffect(game, source, satyr, "AV_269e");
                })
            }));
            cards.Add("AV_269t", Plain());
            cards.Add("AV_269e", new CardDef(new Power { DeathrattleTask = new SummonTask("AV_269t", SummonSide.DEATHRATTLE) }));
            // AV_277 SPELL 2 (Warlock): shuffle four Rifts into your deck (they summon a 3/3 Dread Imp when drawn)
            cards.Add("AV_277", new CardDef(new Power { PowerTask = new AddCardTo(FelRift, EntityType.DECK, 4) }));
            // AV_281 SPELL 5 (Warlock): draw a spell and deal 2 damage to all enemies; if it's a Fel spell, 1 more
            cards.Add("AV_281", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Spell);
                    int amount = 2 + (drawn != null && IsFel(drawn) ? 1 : 0);
                    foreach (var enemy in LivingEnemies(controller)) Generic.DamageCharFunc((IPlayable)source, enemy, amount, true);
                })
            }));
            // AV_282 SPELL 3 (Mage): summon a 3/3 Snowman that Freezes; add Build a Snowbrute to your hand
            cards.Add("AV_282", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new SummonTask("AV_282t", SummonSide.SPELL), new AddCardTo("AV_282t2", EntityType.HAND))
            }));
            cards.Add("AV_282t", Plain());
            cards.Add("AV_282t2", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new SummonTask("AV_282t3", SummonSide.SPELL), new AddCardTo("AV_282t4", EntityType.HAND))
            }));
            cards.Add("AV_282t3", Plain());
            cards.Add("AV_282t4", new CardDef(new Power { PowerTask = new SummonTask("AV_282t5", SummonSide.SPELL) }));
            cards.Add("AV_282t5", Plain());
            // AV_286 MINION 3/?/6 (Warlock, Demon, Taunt): Battlecry: cast the highest Cost Fel spell from your hand
            cards.Add("AV_286", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var spells = controller.HandZone.Where(p => IsFel(p)).ToList();
                    if (spells.Count == 0) return;
                    int top = spells.Max(p => p.Cost);
                    var pick = PickOne(game, spells.Where(p => p.Cost == top).ToList());
                    var card = pick.Card;
                    Generic.RemoveFromZone.Invoke(controller, pick);
                    Recast(game, controller, card, 0, null, true);
                })
            }));
        }
    }
}
