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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M4: the Barrens mini-set (WC_003 to WC_806, Wailing Caverns) and the Treasure Fiend event card (see <see cref="Wave4M4CardsGen"/>).</summary>
    public static class Wave4M4DungeoneerCardsGen
    {
        // The eight Adventurers (2/2 with a random bonus effect): Deadly, Burly, Devout, Relentless, Arcane, Sneaky, Vital, Swift
        private static readonly string[] Adventurers = { "WC_034t", "WC_034t2", "WC_034t3", "WC_034t4", "WC_034t5", "WC_034t6", "WC_034t7", "WC_034t8" };

        private static string RandomAdventurer(Game game)
        {
            game.OnRandomHappened(true);
            return Adventurers[game.Random.Next(Adventurers.Length)];
        }

        private static readonly string[] Dreams = { "DREAM_01", "DREAM_02", "DREAM_03", "DREAM_04", "DREAM_05" };

        // A Dungeoneer: draw a spell of the deck; with the school the effect applies to the drawn card
        private static ISimpleTask DrawSpell(Func<IPlayable, bool> school, Action<Game, Controller, IEntity, IPlayable> effect) => new CustomTask((game, controller, source, target, stack) =>
        {
            var drawn = DrawWhere(game, controller, p => p is Spell);
            if (drawn != null && school(drawn)) effect(game, controller, source, drawn);
        });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // BE_EVENT_103 MINION 2/2/2 (Warlock, Demon): draw two cards; after you play one, the other is discarded (BE_EVENT_103e on both holds the other's id)
            cards.Add("BE_EVENT_103", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var first = Generic.Draw(controller);
                    var second = Generic.Draw(controller);
                    if (first == null || second == null || first.Zone != controller.HandZone || second.Zone != controller.HandZone) return;
                    Enchant(game, "BE_EVENT_103e", source, controller, first.Id, second.Id);
                })
            }));
            cards.Add("BE_EVENT_103e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (!(source is Enchantment e) || target == null) return;
                        int a = e[GameTag.TAG_SCRIPT_DATA_NUM_1], b = e[GameTag.TAG_SCRIPT_DATA_NUM_2];
                        int otherId = target.Id == a ? b : target.Id == b ? a : 0;
                        if (otherId == 0) return;
                        if (game.IdEntityDic.TryGetValue(otherId, out var other) && other.Zone == controller.HandZone)
                            Generic.DiscardBlock.Invoke(controller, other);
                        e.Remove();
                    })
                }
            }));
            // WC_003 SPELL 2 (Demon Hunter, Fel Sigil): at the start of your next turn, two 2/2 Demons with Taunt
            cards.Add("WC_003", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START) { RemoveAfterTriggered = true, SingleTask = new SummonTask("WC_003t", 2, SummonSide.SPELL) }
            }));
            cards.Add("WC_003t", new CardDef());
            // WC_005 MINION 3/2/3 (Shaman): draw a spell; a Nature spell also draws an Elemental
            cards.Add("WC_005", new CardDef(new Power
            {
                PowerTask = DrawSpell(IsNature, (game, controller, source, drawn) => DrawWhere(game, controller, p => p is Minion m && m.IsRace(Race.ELEMENTAL)))
            }));
            // WC_006 MINION 6/3/6 (Druid, Legendary): your Nature spells cost (2) less
            cards.Add("WC_006", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) { Condition = new SelfCondition(IsNature) }
            }));
            cards.Add("WC_006e", CostsLess(2));
            // WC_007 SPELL 0 (Hunter): a friendly Beast gets Poisonous (WC_007e)
            cards.Add("WC_007", new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.BEAST }
            }, new Power { PowerTask = new AddEnchantmentTask("WC_007e", EntityType.TARGET) }));
            cards.Add("WC_007e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.POISONOUS, EffectOperator.SET, 1)) }));
            // WC_013 MINION 3/2/3 (Priest): draw a spell; a Holy spell costs (2) less (WC_013e)
            cards.Add("WC_013", new CardDef(new Power
            {
                PowerTask = DrawSpell(IsHoly, (game, controller, source, drawn) => Enchant(game, "WC_013e", source, drawn))
            }));
            cards.Add("WC_013e", CostsLess(2));
            // WC_014 SPELL 5 (Priest, Shadow): destroy all minions with odd Attack
            cards.Add("WC_014", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    foreach (var minion in controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => m.AttackDamage % 2 != 0).ToArray()) minion.Destroy();
                })
            }));
            // WC_015 MINION 3/2/3 (Rogue, Beast): Stealth; Poisonous while you have no other minions (an AdaptiveEffect, as DRG_007's)
            cards.Add("WC_015", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(new SelfCondition(me => me.Controller.BoardZone.Count(m => m != me) == 0), GameTag.POISONOUS)
            }));
            // WC_016 SPELL 3 (Rogue): draw 2 minions; any played this turn gain Stealth for 1 turn (WC_016e on them, WC_016e2 when played)
            cards.Add("WC_016", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var drawn = DrawWhere(game, controller, p => p is Minion);
                        if (drawn != null) Enchant(game, "WC_016e", source, controller, drawn.Id);
                    }
                })
            }));
            cards.Add("WC_016e", new CardDef(new Power
            {
                Enchant = new Enchant() { IsOneTurnEffect = true },
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (!(source is Enchantment e) || target == null || e[GameTag.TAG_SCRIPT_DATA_NUM_1] != target.Id) return;
                        Enchant(game, "WC_016e2", e, target);
                        e.Remove();
                    })
                }
            }));
            cards.Add("WC_016e2", new CardDef(Power.OneTurnStealthEnchantmentPower));
            // WC_017 SPELL 1 (Rogue): a minion of each hand becomes a random Pirate or Stealth minion
            cards.Add("WC_017", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    foreach (var side in new[] { controller, controller.Opponent })
                    {
                        var held = PickOne(game, side.HandZone.Where(p => p is Minion).ToList());
                        if (held == null) continue;
                        var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.PIRATE) || c.Stealth);
                        if (pool.Length == 0) return;
                        Generic.ChangeEntityBlock.Invoke(side, held, PickOne(game, pool), true);
                    }
                })
            }));
            // WC_020 SPELL 2 (Shaman, Nature): 3 damage to a random enemy minion; if it dies, recast this; Overload (1) from the row
            cards.Add("WC_020", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    for (int guard = 0; guard < 20; guard++)
                    {
                        var victim = PickOne(game, controller.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && m.Health > 0 && !m.Untouchable).ToList());
                        if (victim == null) return;
                        Generic.DamageCharFunc((IPlayable)source, victim, 3, true);
                        if (victim.Health > 0 && !victim.ToBeDestroyed) return;
                    }
                })
            }));
            // WC_021 SPELL 2 (Warlock, Shadow): 6 damage to a minion, not raised by Spell Damage; the excess hits your hero
            cards.Add("WC_021", new CardDef(MinionTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (!(target is Minion minion)) return;
                    int health = minion.Health;
                    int dealt = Generic.DamageCharFunc((IPlayable)source, minion, 6, false);
                    int excess = Math.Max(0, Math.Min(dealt, 6) - health);
                    if (excess > 0) Generic.DamageCharFunc((IPlayable)source, controller.Hero, excess, false);
                })
            }));
            // WC_022 SPELL 1 (Warlock, Shadow): 1 damage to a minion; if it dies, a 2/2 Adventurer with a random bonus effect
            cards.Add("WC_022", new CardDef(MinionTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (!(target is Minion minion)) return;
                    Generic.DamageCharFunc((IPlayable)source, minion, 1, true);
                    if (minion.Health <= 0 || minion.ToBeDestroyed) Summon(game, controller, source, RandomAdventurer(game), SummonSide.SPELL);
                })
            }));
            // WC_023 MINION 4/2/4 (Warlock, Demon): the first card you draw each turn costs Health instead of Mana (WC_023e)
            cards.Add("WC_023", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (target != null && controller.NumCardsDrawnThisTurn <= 1 && target.Zone == controller.HandZone) Enchant(game, "WC_023e", source, target);
                    })
                }
            }));
            cards.Add("WC_023e", new CardDef(new Power { Aura = new Aura(AuraType.ATTACHED, new Effect(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1)) }));
            // WC_024 MINION 2/2/2 (Warrior): with a weapon equipped, +1/+1 (WC_024e)
            cards.Add("WC_024", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.Hero.Weapon != null), new AddEnchantmentTask("WC_024e", EntityType.SOURCE))
            }));
            cards.Add("WC_024e", PlusPlus(1));
            // WC_025 WEAPON 1/1/? (Warrior): after your hero attacks, a minion of your hand gets +1 Attack (WC_025e)
            cards.Add("WC_025", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = ComplexTask.Create(
                        new IncludeTask(EntityType.HAND), new FilterStackTask(SelfCondition.IsMinion), new RandomTask(1, EntityType.STACK),
                        new AddEnchantmentTask("WC_025e", EntityType.STACK))
                }
            }));
            cards.Add("WC_025e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // WC_027 MINION 3/3/2 (Neutral): Deathrattle: a 2/2 Adventurer with a random bonus effect
            cards.Add("WC_027", new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) => Summon(game, controller, source, RandomAdventurer(game), SummonSide.DEATHRATTLE))
            }));
            // WC_028 MINION 1/0/4 (Neutral): at the end of your turn, a 2/2 Adventurer with a random bonus effect to your hand
            cards.Add("WC_028", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (controller.HandZone.IsFull) return;
                        Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, Cards.FromId(RandomAdventurer(game))));
                    })
                }
            }));
            // WC_029 MINION 6/6/7 (Neutral): equip a random weapon from your deck
            cards.Add("WC_029", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var weapon = PickOne(game, controller.DeckZone.Where(p => p is Weapon).ToList());
                    if (weapon == null) return;
                    Generic.RemoveFromZone.Invoke(controller, weapon);
                    new WeaponTask().Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable> { weapon } });
                })
            }));
            // WC_030 MINION 4/4/4 (Neutral, Murloc, Legendary): eat a minion of your opponent's hand and gain its stats (WC_030e, script data)
            cards.Add("WC_030", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var food = PickOne(game, controller.Opponent.HandZone.Where(p => p is Minion).ToList()) as Minion;
                    if (food == null) return;
                    int attack = food.AttackDamage, health = food.Health;
                    Generic.RemoveFromZone.Invoke(controller.Opponent, food);
                    controller.Opponent.GraveyardZone.Add(food);
                    Enchant(game, "WC_030e", source, source, attack, health);
                })
            }));
            cards.Add("WC_030e", new CardDef(new Power { Enchant = Enchants.Enchants.AddAttackHealthScriptTag }));
            // WC_033 SPELL 1 (Paladin, Holy): Secret, when an enemy minion attacks, its Attack and Health are set to 1 (WC_033e)
            cards.Add("WC_033", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    Condition = SelfCondition.IsMinion,
                    SingleTask = ComplexTask.Secret(new AddEnchantmentTask("WC_033e", EntityType.EVENT_SOURCE))
                }
            }));
            cards.Add("WC_033e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1)) }));
            // WC_034 SPELL 7 (Paladin, Holy): five 2/2 Adventurers with random bonus effects
            cards.Add("WC_034", new CardDef(SlotReq, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    for (int i = 0; i < 5 && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, RandomAdventurer(game), SummonSide.SPELL);
                })
            }));
            cards.Add("WC_034t", new CardDef());
            cards.Add("WC_034t2", new CardDef());
            cards.Add("WC_034t3", new CardDef());
            cards.Add("WC_034t4", new CardDef());
            cards.Add("WC_034t5", new CardDef());
            cards.Add("WC_034t6", new CardDef());
            cards.Add("WC_034t7", new CardDef());
            cards.Add("WC_034t8", new CardDef());
            // WC_035 MINION 3/3/3 (Neutral, Legendary): Dormant for 2 turns; while Dormant, a Dream card to your hand at the end of your turn (WC_035e)
            cards.Add("WC_035", new CardDef { Configure = card => card.Dormant = new DormantDefinition(2, "WC_035e2", "WC_035e") });
            cards.Add("WC_035e2", new CardDef { Configure = card => card.Power = new Power() });
            cards.Add("WC_035e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (controller.HandZone.IsFull) return;
                        game.OnRandomHappened(true);
                        Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, Cards.FromId(Dreams[game.Random.Next(Dreams.Length)])));
                    })
                }
            }));
            // WC_036 MINION 4/8/6 (Druid, Beast): Rush; after you cast a Nature spell, a 4/2 Viper with Rush
            cards.Add("WC_036", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsNature),
                    SingleTask = new SummonTask("WC_036t1", SummonSide.RIGHT)
                }
            }));
            cards.Add("WC_036t1", new CardDef());
            // WC_041 SPELL 3 (Mage, Frost): destroy all Frozen minions
            cards.Add("WC_041", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new IncludeTask(EntityType.ALLMINIONS), new FilterStackTask(SelfCondition.IsFrozen), new DestroyTask(EntityType.STACK))
            }));
            // WC_803 MINION 1/1/1 (Priest): with Health restored this turn, Discover a spell of your deck (it is drawn)
            cards.Add("WC_803", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => HealingRules.RestoredHealthThisTurn(me.Controller)),
                    DiscoverFromDeck(p => p is Spell, (game, controller, source, chosen) => Generic.Draw(controller, chosen)))
            }));
            // WC_805 MINION 3/2/3 (Mage): draw a spell; a Frost spell summons two 1/1 Elementals that Freeze
            cards.Add("WC_805", new CardDef(new Power
            {
                PowerTask = DrawSpell(p => IsFrostSpell(p), (game, controller, source, drawn) =>
                {
                    Summon(game, controller, source, "BAR_888t");
                    Summon(game, controller, source, "BAR_888t");
                })
            }));
            // WC_806 MINION 6/5/5 (Mage): costs (2) less for each Frozen enemy (an AdaptiveCostEffect)
            cards.Add("WC_806", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => 2 * (p.Controller.Opponent.BoardZone.Count(m => m.IsFrozen) + (p.Controller.Opponent.Hero.IsFrozen ? 1 : 0)))
            }));
        }
    }
}
