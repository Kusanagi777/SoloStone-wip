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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M2: Scholomance Academy (see <see cref="Wave4M2CardsGen"/>): the Dual Class cards, the Soul Fragment and
    /// Outcast cards among them.
    /// </summary>
    public static class Wave4M2ScholomanceCardsGen
    {
        private static ISimpleTask Outcast(ISimpleTask task) => ComplexTask.Create(
            new ConditionTask(EntityType.SOURCE, new SelfCondition(p => OutcastRules.PlayedFromEdge(p))),
            new FlagTask(true, task));

        private static ISimpleTask DeathrattleAddToHand(string id) => new AddCardTo(id, EntityType.HAND);

        // Fragments in the deck, counted as a number on the stack
        private static readonly ISimpleTask CountFragments = new FuncNumberTask(p => p.Controller.DeckZone.Count(c => c.Card.IsSameCardAs(Cards.FromId(SoulFragment))));

        // A card that destroys a Soul Fragment of the deck for its effect asks for its target only while there is one
        private static readonly Action<Card> NeedsFragment = card => card.TargetingAvailabilityPredicate =
            (controller, _) => controller.DeckZone.Any(c => c.Card.IsSameCardAs(Cards.FromId(SoulFragment)));

        // SCH_354 Ancient Void Hound's steal of one point (SCH_354ea/eb, SCH_354e2a/b), per enemy minion
        private static ISimpleTask Steal() => new CustomTask((game, controller, source, target, stack) =>
        {
            foreach (var enemy in controller.Opponent.BoardZone.ToArray())
            {
                if (enemy.AttackDamage > 0)
                {
                    Generic.AddEnchantmentBlock(game, Cards.FromId("SCH_354ea"), (IPlayable)source, enemy);
                    Generic.AddEnchantmentBlock(game, Cards.FromId("SCH_354e2a"), (IPlayable)source, source);
                }
                Generic.AddEnchantmentBlock(game, Cards.FromId("SCH_354eb"), (IPlayable)source, enemy);
                Generic.AddEnchantmentBlock(game, Cards.FromId("SCH_354e2b"), (IPlayable)source, source);
            }
        });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            SoulFragments(cards);
            Priest(cards);
            Mage(cards);
            Paladin(cards);
            RogueShaman(cards);
            DruidHunter(cards);
            WarriorWarlockNeutral(cards);
        }

        private static void SoulFragments(Dictionary<string, CardDef> cards)
        {
            // SCH_307t SPELL 0: Casts When Drawn, restores 2 Health to your hero (DRG_036t's Topdeck layout)
            cards.Add("SCH_307t", new CardDef(new Power
            {
                TopdeckTask = new HealTask(2, EntityType.HERO),
                PowerTask = new HealTask(2, EntityType.HERO)
            }));
            // SCH_307 SPELL 3: 2 damage to all minions, two Soul Fragments into the deck
            cards.Add("SCH_307", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new DamageTask(2, EntityType.ALLMINIONS, true), ShuffleFragments(2))
            }));
            // SCH_252 WEAPON 4/4/3: two Soul Fragments into the deck
            cards.Add("SCH_252", new CardDef(new Power { PowerTask = ShuffleFragments(2) }));
            // SCH_700 MINION 1/1/1 (Demon): two Soul Fragments into the deck
            cards.Add("SCH_700", new CardDef(new Power { PowerTask = ShuffleFragments(2) }));
            // SCH_701 SPELL 2: 3 damage to a minion, two Soul Fragments into the deck
            cards.Add("SCH_701", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(new DamageTask(3, EntityType.TARGET, true), ShuffleFragments(2))
            }));
            // SCH_343 MINION 4/5/5 (Demon): Taunt; destroy a Soul Fragment of the deck to gain +3/+3 (SCH_343e)
            cards.Add("SCH_343", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(DestroyFragment, new FlagTask(true, new AddEnchantmentTask("SCH_343e", EntityType.SOURCE)))
            }));
            cards.Add("SCH_343e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) }));
            // SCH_355 MINION 3/3/3: destroy a Soul Fragment of the deck to deal 3 damage to all other minions
            cards.Add("SCH_355", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(DestroyFragment, new FlagTask(true, new DamageTask(3, EntityType.ALLMINIONS_NOSOURCE)))
            }));
            // SCH_517 MINION 3/3/3: destroy a Soul Fragment of the deck to deal 3 damage (a target is asked for only with one in the deck)
            cards.Add("SCH_517", new CardDef(OptionalTarget, new Power
            {
                PowerTask = ComplexTask.Create(DestroyFragment, new FlagTask(true, new DamageTask(3, EntityType.TARGET)))
            }) { Configure = NeedsFragment });
            // SCH_703 MINION 7/5/5: a 3/3 Soul with Rush (SCH_703t) for each Soul Fragment in the deck
            cards.Add("SCH_703", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(CountFragments, new EnqueueNumberTask(new SummonTask("SCH_703t", SummonSide.RIGHT)))
            }));
            cards.Add("SCH_703t", new CardDef());
            // SCH_704 MINION 5/5/5: destroy a Soul Fragment of the deck to give your hero +5 Attack this turn (SCH_704e)
            cards.Add("SCH_704", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(DestroyFragment, new FlagTask(true, new AddEnchantmentTask("SCH_704e", EntityType.HERO)))
            }));
            cards.Add("SCH_704e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(5)) { IsOneTurnEffect = true } }));
        }

        private static void Priest(Dictionary<string, CardDef> cards)
        {
            // SCH_126 MINION 4/3/3: after you play a minion, destroy it and summon a 4/4 Failed Student (SCH_126t)
            cards.Add("SCH_126", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    // The trigger's target is the played minion (a Condition is evaluated on it, not on Gandling).
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        var played = target as Minion ?? game.CurrentEventData?.EventSource as Minion;
                        if (played == null || played == source) return;
                        played.Destroy();
                        game.DeathProcessingAndAuraUpdate();
                        Summon(game, controller, source, "SCH_126t");
                    })
                }
            }));
            cards.Add("SCH_126t", new CardDef());
            // SCH_136 SPELL 2: +2/+2 (SCH_136e) and full Health restored at the end of this turn (SCH_136e2)
            cards.Add("SCH_136", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("SCH_136e", EntityType.TARGET),
                    new AddEnchantmentTask("SCH_136e2", EntityType.TARGET))
            }));
            cards.Add("SCH_136e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) }));
            cards.Add("SCH_136e2", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.Create(new HealFullTask(EntityType.TARGET), RemoveEnchantmentTask.Task)
                }
            }));
            // SCH_139 MINION 4/6/6: Divine Shield, Taunt; costs (1) less for each spell you cast on friendly characters this game
            cards.Add("SCH_139", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.PlayHistory.Count(e => e.SourceCard != null && e.SourceCard.Type == CardType.SPELL
                    && e.SourceController == p.Controller.PlayerId && e.TargetCard != null && e.TargetController == p.Controller.PlayerId))
            }));
            // SCH_142 MINION 1/3/3: at the end of your turn, draw until you have 3 cards
            cards.Add("SCH_142", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.Create(
                        new FuncNumberTask(p => Math.Max(0, 3 - p.Controller.HandZone.Count)),
                        new EnqueueNumberTask(new DrawTask()))
                }
            }));
            // SCH_146 MINION 2/3/3: your minions have Elusive (an aura of the effect Elusive gives)
            cards.Add("SCH_146", new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.CantBeTargetedBySpellsAndHeroPowers)
            }));
            // SCH_159: not scripted (a replaced hand returns at the end of the turn)
            // SCH_160 MINION 2/2/2: a random 1-Cost spell of your class (DRG_075's)
            cards.Add("SCH_160", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(RandomClassCardWhere(CardType.SPELL, c => c.Cost == 1), new AddStackTo(EntityType.HAND))
            }));
            // SCH_149 MINION 2/1/1: its Attack and Health become the highest on the battlefield (the stats are set on the minion)
            cards.Add("SCH_149", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var self = source as Minion;
                    if (self == null) return;
                    var all = controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => m != self).ToArray();
                    if (all.Length == 0) return;
                    int attack = Math.Max(self.AttackDamage, all.Max(m => m.AttackDamage));
                    int health = Math.Max(self.Health, all.Max(m => m.Health));
                    self[GameTag.ATK] = attack;
                    self[GameTag.HEALTH] = health;
                })
            }));
            // SCH_513 MINION 4/3/3: with your hero's Health changed this turn, destroy a minion (a target is asked for only then)
            cards.Add("SCH_513", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.Hero.DamageTakenThisTurn > 0 || me.Controller.AmountHeroHealedThisTurn > 0),
                    new DestroyTask(EntityType.TARGET))
            }) { Configure = card => card.TargetingAvailabilityPredicate = (controller, _) => controller.Hero.DamageTakenThisTurn > 0 || controller.AmountHeroHealedThisTurn > 0 });
            // SCH_514 SPELL 0: 3 damage to your hero, two friendly minions that died this game return to your hand
            cards.Add("SCH_514", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.HERO, true),
                    new IncludeTask(EntityType.GRAVEYARD),
                    new FilterStackTask(SelfCondition.IsDead),
                    new RandomTask(2, EntityType.STACK),
                    new CopyTask(EntityType.STACK, Zone.HAND))
            }));
            // SCH_710 MINION 5/3/3: whenever your opponent casts a spell, a 2/2 Skeleton with Taunt (SCH_710t)
            cards.Add("SCH_710", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.CAST_SPELL)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = new SummonTask("SCH_710t", SummonSide.RIGHT)
                }
            }));
            cards.Add("SCH_710t", new CardDef());
            // SCH_707 MINION 4/4/4 (Murloc): Rush; the Deathrattle adds a 4/3 Spectral Flyer (SCH_707t) to your hand
            cards.Add("SCH_707", new CardDef(new Power { DeathrattleTask = DeathrattleAddToHand("SCH_707t") }));
            cards.Add("SCH_707t", new CardDef());
            // SCH_708 MINION 3/2/2: Stealth; the Deathrattle adds a 3/1 Spectral Delinquent (SCH_708t) to your hand
            cards.Add("SCH_708", new CardDef(new Power { DeathrattleTask = DeathrattleAddToHand("SCH_708t") }));
            cards.Add("SCH_708t", new CardDef());
            // SCH_709 MINION 5/6/6: Taunt; the Deathrattle adds a 5/7 Spectral Senior (SCH_709t) to your hand
            cards.Add("SCH_709", new CardDef(new Power { DeathrattleTask = DeathrattleAddToHand("SCH_709t") }));
            cards.Add("SCH_709t", new CardDef());
            // SCH_714 MINION 3/3/3 (Beast): whenever a spell is played it remembers it (SCH_714e keeps the spell's card); the Deathrattle
            // shuffles the remembered spells into your deck
            cards.Add("SCH_714", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.CAST_SPELL)
                {
                    TriggerSource = TriggerSource.ALL,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        var spell = game.CurrentEventData?.EventSource;
                        if (spell == null) return;
                        Generic.AddEnchantmentBlock(game, Cards.FromId("SCH_714e"), (IPlayable)source, source, spell.Card.AssetId);
                    })
                },
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var remembered = source.AppliedEnchantments?.Where(e => e.Card.Id == "SCH_714e").Select(e => e.ScriptTag1).ToArray()
                        ?? Array.Empty<int>();
                    foreach (int dbf in remembered)
                    {
                        var card = Cards.FromAssetId(dbf);
                        if (card == null || controller.DeckZone.IsFull) continue;
                        Generic.ShuffleIntoDeck(controller, source, Entity.FromCard(controller, card));
                    }
                })
            }));
            cards.Add("SCH_714e", new CardDef(new Power { DeathrattleTask = new CustomTask((g, c, s, t, stack) => { }) }));
            // SCH_352 SPELL 4: 1/1 copies of your minions (SCH_352e) that cost (1) (SCH_352e2) go to your hand
            cards.Add("SCH_352", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS),
                    new CopyTask(EntityType.STACK, Zone.HAND, 1, true),
                    new AddEnchantmentTask("SCH_352e", EntityType.STACK),
                    new AddEnchantmentTask("SCH_352e2", EntityType.STACK))
            }));
            cards.Add("SCH_352e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1)) }));
            cards.Add("SCH_352e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) }));
        }

        private static void Mage(Dictionary<string, CardDef> cards)
        {
            // SCH_235 SPELL 1: three missiles at random enemy minions, each turns its minion into one that costs (1) less
            cards.Add("SCH_235", new CardDef(new Power
            {
                PowerTask = ComplexTask.Repeat(ComplexTask.Create(
                    new IncludeTask(EntityType.OP_MINIONS),
                    new RandomTask(1, EntityType.STACK),
                    new TransformMinionTask(EntityType.STACK, -1)), 3)
            }));
            // SCH_247 SPELL 1: two random 1-Cost minions to your hand
            cards.Add("SCH_247", new CardDef(new Power
            {
                PowerTask = ComplexTask.Repeat(ComplexTask.Create(new RandomMinionTask(GameTag.COST, 1), new AddStackTo(EntityType.HAND)), 2)
            }));
            // SCH_250 SPELL 1: the enemy minions' Attack is 1 until your next turn (SCH_250e). A SET cannot be undone by
            // RemoveEnchantmentTask, so the enchantment keeps the Attack it replaced (script data 2, not shown) and its removal
            // gives that back, keeping any change made on top of the 1 meanwhile.
            cards.Add("SCH_250", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.OP_MINIONS),
                    new CustomTask((game, controller, source, target, stack) =>
                    {
                        foreach (var minion in stack.Playables.OfType<Minion>().ToArray())
                        {
                            int before = minion._modifiedATK ?? minion.Card.ATK;
                            Generic.AddEnchantmentBlock(game, Cards.FromId("SCH_250e"), (IPlayable)source, minion);
                            var apathy = minion.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "SCH_250e");
                            if (apathy != null) apathy.NativeTags[GameTag.TAG_SCRIPT_DATA_NUM_2] = before;
                        }
                    }))
            }));
            cards.Add("SCH_250e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.SetAttack(1)),
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (!(source is Enchantment apathy)) return;
                        if (apathy.Target is Character character && character._modifiedATK.HasValue)
                        {
                            apathy.NativeTags.TryGetValue(GameTag.TAG_SCRIPT_DATA_NUM_2, out int before);
                            character._modifiedATK = AttributeArithmetic.Apply(character._modifiedATK.Value, EffectOperator.ADD, before - 1);
                            if (game.History)
                                game.PowerHistory.Add(Kettle.PowerHistoryBuilder.TagChange(character.Id, GameTag.ATK, character[GameTag.ATK]));
                        }
                        apathy.Remove();
                    })
                }
            }));
            // SCH_253 SPELL 7: 3 damage to all minions, a 3/3 Spirit (SCH_253t) for each minion killed
            cards.Add("SCH_253", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var before = controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray();
                    new DamageTask(3, EntityType.ALLMINIONS, true).Process(game, controller, source, target, stack);
                    int killed = before.Count(m => m.IsDead);
                    game.DeathProcessingAndAuraUpdate();
                    for (int i = 0; i < killed; i++) Summon(game, controller, source, "SCH_253t");
                })
            }));
            cards.Add("SCH_253t", new CardDef());
            // SCH_271 SPELL 3: 2 damage, that many 1/1 Elementals (SCH_271t); Spell Damage raises both
            cards.Add("SCH_271", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int amount = SpellDamageRules.Amount((IPlayable)source, 2);
                    if (target is ICharacter victim) Generic.DamageCharFunc(source as IPlayable, victim, 2, true);
                    for (int i = 0; i < amount; i++) if (Summon(game, controller, source, "SCH_271t") == null) break;
                })
            }));
            cards.Add("SCH_271t", new CardDef());
            // SCH_273 MINION 3/5/3: Spell Damage from the row; at the end of your turn, 1 damage to all enemies (improved by Spell Damage)
            cards.Add("SCH_273", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new DamageTask(1, EntityType.ENEMIES, true) }
            }));
            // SCH_348 SPELL 3: 4 damage to a minion; the excess damages both neighbours
            cards.Add("SCH_348", new CardDef(MinionTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var minion = target as Minion;
                    if (minion == null) return;
                    int health = minion.Health;
                    var neighbours = minion.Controller.BoardZone.Where(m => m != minion && Math.Abs(m.ZonePosition - minion.ZonePosition) == 1).ToArray();
                    int dealt = Generic.DamageCharFunc(source as IPlayable, minion, 4, true);
                    int excess = dealt - health;
                    if (excess > 0) foreach (var neighbour in neighbours) Generic.DamageCharFunc(source as IPlayable, neighbour, excess, false);
                })
            }));
            // SCH_353 SPELL 2: draw cards equal to the damage a 1-damage spell would deal (Spell Damage improves it)
            cards.Add("SCH_353", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new FuncNumberTask(p => SpellDamageRules.Amount(p, 1)),
                    new EnqueueNumberTask(new DrawTask()))
            }));
            // SCH_400 MINION 3/5/5: after you cast a spell, gain Spell Damage +1 (SCH_400e2)
            cards.Add("SCH_400", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new AddEnchantmentTask("SCH_400e2", EntityType.SOURCE)
                }
            }));
            cards.Add("SCH_400e2", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)) }));
            // SCH_507 MINION 3/3/3: Discover a spell that costs (1) or more; playing it this turn repeats the Discover (SCH_507e)
            cards.Add("SCH_507", new CardDef(new Power
            {
                PowerTask = FireheartDiscover()
            }));
            cards.Add("SCH_507e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.CAST_SPELL)
                {
                    TriggerSource = TriggerSource.ENCHANTMENT_TARGET,
                    Condition = new SelfCondition(me => me is Enchantment e && e.ScriptTag1 == me.Game.Turn),
                    SingleTask = ComplexTask.Create(FireheartDiscover(), RemoveEnchantmentTask.Task)
                }
            }));
            // SCH_509 SPELL 1: Freeze a minion; Combo: also 3 damage to it
            cards.Add("SCH_509", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Freeze(EntityType.TARGET),
                ComboTask = ComplexTask.Create(ComplexTask.Freeze(EntityType.TARGET), new DamageTask(3, EntityType.TARGET, true))
            }));
            // SCH_521 SPELL 3: destroy a damaged minion; Combo: any minion
            cards.Add("SCH_521", new CardDef(MinionTarget, new Power
            {
                PowerTask = new DestroyTask(EntityType.TARGET),
                ComboTask = new DestroyTask(EntityType.TARGET)
            }) { Configure = card => card.SourceTargetingPredicate = (source, target) => source.Controller.IsComboActive || target.Damage > 0 });
            // SCH_537 MINION 2/2/2 (Totem): at the end of your turn, cast a random spell that costs (3) or less
            cards.Add("SCH_537", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new CastRandomSpellTask(c => c.Cost <= 3 && !c.IsUngeneratedQuest) }
            }));
            // SCH_539 MINION 3/3/3: Poisonous from the row; your spells are Poisonous (the controller aura PoisonousDamageSource reads)
            cards.Add("SCH_539", new CardDef(new Power
            {
                Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.POISONOUS, EffectOperator.SET, 1))
            }));
        }

        // The Discover of Instructor Fireheart: a spell that costs (1) or more; the chosen card keeps SCH_507e this turn
        private static ISimpleTask FireheartDiscover() => new DiscoverTask(CardType.SPELL, CardClass.INVALID, (GameTag.COST, RelaSign.GEQ, 1),
            afterDiscoverTask: ComplexTask.Create(
                new FuncNumberTask(p => p.Game.Turn),
                new AddEnchantmentTask("SCH_507e", EntityType.TARGET, true)));

        private static void Paladin(Dictionary<string, CardDef> cards)
        {
            // SCH_279 WEAPON 1/1/2: after your hero attacks a minion, your minions attack it too
            cards.Add("SCH_279", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        var defender = game.CurrentEventData?.EventTarget as Minion;
                        if (defender == null) return;
                        foreach (var minion in controller.BoardZone.ToArray())
                        {
                            if (defender.IsDead || defender.Zone != defender.Controller.BoardZone) break;
                            if (minion.IsDead || minion.Zone != controller.BoardZone) continue;
                            game.TaskQueue.StartEvent();
                            new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, minion, defender, stack);
                            game.ProcessTasks();
                            game.TaskQueue.EndEvent();
                            game.DeathProcessingAndAuraUpdate();
                        }
                    })
                }
            }));
            // SCH_302 SPELL 3: Divine Shield, then a 1/1 copy of the minion (SCH_302e)
            cards.Add("SCH_302", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    ComplexTask.DivineShield(EntityType.TARGET),
                    new SummonCopyTask(EntityType.TARGET, false, true, SummonSide.SPELL),
                    new AddEnchantmentTask("SCH_302e", EntityType.STACK))
            }));
            cards.Add("SCH_302e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1)) }));
            // SCH_317 MINION 4/3/3: after you play a Rush minion, a copy of it with 1 Health remaining
            cards.Add("SCH_317", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventSource is Minion played && played.IsRush),
                    SingleTask = ComplexTask.Create(
                        new SummonCopyTask(EntityType.EVENT_SOURCE, false, true, SummonSide.RIGHT),
                        new CustomTask((game, controller, source, target, stack) =>
                        {
                            foreach (var copy in stack.Playables.OfType<Minion>()) copy.Damage = Math.Max(0, copy.BaseHealth - 1);
                        }))
                }
            }));
            // SCH_311 MINION 1/1/1: Rush; your other minions have Rush
            cards.Add("SCH_311", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS_NOSOURCE),
                    new SetGameTagTask(GameTag.RUSH, 1, EntityType.STACK))
            }));
            // SCH_524 SPELL 1: a damaged minion gets +3 Attack (SCH_524e) and Divine Shield
            cards.Add("SCH_524", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_DAMAGED_TARGET), new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("SCH_524e", EntityType.TARGET),
                    ComplexTask.DivineShield(EntityType.TARGET))
            }));
            cards.Add("SCH_524e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) }));
            // SCH_533 SPELL 7: summon a minion from your deck with Taunt and Divine Shield (SCH_533e)
            cards.Add("SCH_533", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new RecruitTask(1, true),
                    ComplexTask.Taunt(EntityType.STACK),
                    ComplexTask.DivineShield(EntityType.STACK))
            }));
            // SCH_538 MINION 2/3/3: your other characters are Immune while attacking (SCH_538e, removed after the attack)
            cards.Add("SCH_538", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventSource != null && me.Game.CurrentEventData.EventSource.Id != me.Id),
                    SingleTask = new AddEnchantmentTask("SCH_538e", EntityType.EVENT_SOURCE)
                }
            }));
            cards.Add("SCH_538e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Immune),
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.ENCHANTMENT_TARGET,
                    SingleTask = RemoveEnchantmentTask.Task
                }
            }));
        }

        private static void RogueShaman(Dictionary<string, CardDef> cards)
        {
            // SCH_276 MINION 2/3/3: Rush; whenever this attacks a minion, Silence it
            cards.Add("SCH_276", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = new SilenceTask(EntityType.EVENT_TARGET)
                }
            }));
            // SCH_283 MINION 2/2/2 (Beast): if you used your Hero Power this turn, draw a card
            cards.Add("SCH_283", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.HeroPowerActivationsThisTurn > 0), new DrawTask())
            }));
            // SCH_356 SPELL 4: shuffle your hand into your deck, draw 4; Outcast: your opponent does the same
            cards.Add("SCH_356", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new MoveToDeck(EntityType.HAND),
                    new DrawTask(4),
                    Outcast(ComplexTask.Create(
                        new MoveToDeck(EntityType.OP_HAND, true),
                        ComplexTask.Repeat(new DrawOpTask(), 4))))
            }));
            // SCH_357 SPELL 7: three 1/2 Taunt Demons (SCH_357t); costs (1) less whenever a friendly minion dies (SCH_357e, in the hand)
            cards.Add("SCH_357", new CardDef(new Power
            {
                PowerTask = new SummonTask("SCH_357t", 3, SummonSide.SPELL),
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.IsMinion,
                    SingleTask = new AddEnchantmentTask("SCH_357e", EntityType.SOURCE)
                }
            }));
            cards.Add("SCH_357e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) }));
            cards.Add("SCH_357t", new CardDef());
            // SCH_422 SPELL 1: draw an Outcast card from your deck
            cards.Add("SCH_422", new CardDef(new Power
            {
                PowerTask = ComplexTask.DrawFromDeck(1, new SelfCondition(p => p.Card[GameTag.OUTCAST] == 1))
            }));
            // SCH_425 MINION 5/4/4: Rush; whenever this attacks, your weapon gets +1/+1 (SCH_425e)
            cards.Add("SCH_425", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new AddEnchantmentTask("SCH_425e", EntityType.WEAPON)
                }
            }));
            cards.Add("SCH_425e", new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(GameTag.ATK, EffectOperator.ADD, 1), new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1))
            }));
            // SCH_426 MINION 4/4/4: Stealth; the Deathrattle summons a 4/2 Forsaken Lilian (SCH_426t) that attacks a random enemy
            cards.Add("SCH_426", new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                    AttackRandomEnemy(game, controller, Summon(game, controller, source, "SCH_426t", SummonSide.DEATHRATTLE), stack))
            }));
            cards.Add("SCH_426t", new CardDef());
            // SCH_428 MINION 4/4/4: your deck is reordered from the highest Cost (top) to the lowest
            cards.Add("SCH_428", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) => controller.DeckZone.ReorderByCostDescending())
            }));
            // SCH_522 MINION 4/4/4: a random minion that costs as much as your weapon's Attack
            cards.Add("SCH_522", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var weapon = controller.Hero.Weapon;
                    if (weapon == null) return;
                    ComplexTask.SummonRandomMinion(GameTag.COST, weapon.AttackDamage).Process(game, controller, source, target, stack);
                })
            }));
            // SCH_519 MINION 3/3/3: your weapon has +2 Attack (SCH_519e)
            cards.Add("SCH_519", new CardDef(new Power { Aura = new Aura(AuraType.WEAPON, "SCH_519e") }));
            cards.Add("SCH_519e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // SCH_622 WEAPON 1/3/2: after your hero attacks, this gains +1 Attack (SCH_622e)
            cards.Add("SCH_622", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new AddEnchantmentTask("SCH_622e", EntityType.SOURCE)
                }
            }));
            cards.Add("SCH_622e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // SCH_706 SPELL 2: Secret, at the end of your opponent's turn add copies of the cards they played to your hand
            cards.Add("SCH_706", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    Condition = SelfCondition.IsOpTurn,
                    SingleTask = ComplexTask.Secret(new CustomTask((game, controller, source, target, stack) =>
                    {
                        foreach (var card in controller.Opponent.CardsPlayedThisTurn.ToArray())
                        {
                            if (controller.HandZone.IsFull) return;
                            Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, card));
                        }
                    }))
                }
            }));
        }

        private static void DruidHunter(Dictionary<string, CardDef> cards)
        {
            // SCH_600 SPELL 1: a random Demon Companion (Reffuh, Shima or Kolek)
            cards.Add("SCH_600", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    string[] companions = { "SCH_600t1", "SCH_600t2", "SCH_600t3" };
                    game.OnRandomHappened(true);
                    Summon(game, controller, source, companions[game.Random.Next(companions.Length)], SummonSide.SPELL);
                })
            }));
            cards.Add("SCH_600t1", new CardDef());
            cards.Add("SCH_600t2", new CardDef());
            // SCH_600t3 MINION 1/1/1: your other minions have +1 Attack (SCH_600t3e)
            cards.Add("SCH_600t3", new CardDef(new Power { Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, "SCH_600t3e") }));
            cards.Add("SCH_600t3e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // SCH_604 SPELL 1: 2 damage to a minion, 1 more for each Beast you control
            cards.Add("SCH_604", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new FuncNumberTask(p => 2 + p.Controller.BoardZone.Count(m => m.IsRace(Race.BEAST))),
                    new DamageNumberTask(EntityType.TARGET, true))
            }));
            // SCH_606 SPELL 1: a random 2-Cost and a random 3-Cost Beast to your hand
            cards.Add("SCH_606", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    RandomCardWhere(CardType.MINION, CardClass.INVALID, c => c.Cost == 2 && c.IsRace(Race.BEAST)),
                    new AddStackTo(EntityType.HAND),
                    RandomCardWhere(CardType.MINION, CardClass.INVALID, c => c.Cost == 3 && c.IsRace(Race.BEAST)),
                    new AddStackTo(EntityType.HAND))
            }));
            // SCH_607 MINION 3/3/3: Choose One, Beasts of your deck get +1/+1 (SCH_607b, SCH_607e) or this becomes a copy of a friendly Beast
            cards.Add("SCH_607", new CardDef());
            cards.Add("SCH_607a", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET,
                PlayReq.REQ_NONSELF_TARGET, PlayReq.REQ_TARGET_WITH_RACE).WithRaceReq(Race.BEAST), new Power
            {
                PowerTask = new TransformCopyTask()
            }));
            cards.Add("SCH_607b", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.DECK),
                    new FilterStackTask(SelfCondition.IsRace(Race.BEAST)),
                    new AddEnchantmentTask("SCH_607e", EntityType.STACK))
            }));
            cards.Add("SCH_607e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) }));
            // SCH_610 SPELL 7: two Beasts that cost (5) or less from your deck are summoned with Rush
            cards.Add("SCH_610", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    for (int i = 0; i < 2 && !controller.BoardZone.IsFull; i++)
                    {
                        var candidates = controller.DeckZone.Where(p => p is Minion m && m.IsRace(Race.BEAST) && m.Cost <= 5).ToArray();
                        if (candidates.Length == 0) return;
                        var chosen = candidates.Length == 1 ? candidates[0] : candidates.Choose(game.Random);
                        if (candidates.Length > 1) game.OnRandomHappened(true);
                        Generic.RemoveFromZone(controller, chosen);
                        var local = new TaskStack { Playables = new List<IPlayable> { chosen } };
                        new SummonTask(SummonSide.SPELL, null, true).Process(game, controller, source, null, local);
                        if (chosen is Minion minion && minion.Zone == controller.BoardZone) minion[GameTag.RUSH] = 1;
                    }
                })
            }));
            // SCH_612 SPELL 6: Choose One, four 2/2 Treant Totems (SCH_612a) or with Rush and Overload (2) (SCH_612b)
            cards.Add("SCH_612", new CardDef());
            cards.Add("SCH_612a", new CardDef(new Power { PowerTask = new SummonTask("SCH_612t", 4, SummonSide.SPELL) }));
            cards.Add("SCH_612b", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    for (int i = 0; i < 4; i++)
                    {
                        var totem = Summon(game, controller, source, "SCH_612t", SummonSide.SPELL);
                        if (totem == null) break;
                        totem[GameTag.RUSH] = 1;
                    }
                })
            }));
            cards.Add("SCH_612t", new CardDef());
            // SCH_613 MINION 4/4/4: Taunt; with a spell that costs (5) or more in your hand, restore 5 Health (a target is asked for only then)
            cards.Add("SCH_613", new CardDef(OptionalTarget, new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.Has5PlusCostSpellInHand, new HealTask(5, EntityType.TARGET))
            }) { Configure = card => card.TargetingAvailabilityPredicate = (controller, _) => controller.HandZone.Any(p => p is Spell && p.Cost >= 5) });
            // SCH_615 MINION 5/5/5 (Totem): the Deathrattle summons all four basic Totems; Overload from the row
            cards.Add("SCH_615", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new SummonTask("CS2_050", SummonSide.DEATHRATTLE),
                    new SummonTask("CS2_051", SummonSide.DEATHRATTLE),
                    new SummonTask("CS2_052", SummonSide.DEATHRATTLE),
                    new SummonTask("NEW1_009", SummonSide.DEATHRATTLE))
            }));
            // SCH_616 MINION 5/5/5 (Beast): Stealth; whenever this attacks, draw 2 cards
            cards.Add("SCH_616", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK) { TriggerSource = TriggerSource.SELF, SingleTask = new DrawTask(2) }
            }));
            // SCH_617 SPELL 1: +1/+1 (SCH_617e), a 1/1 Cub (SCH_617t) summoned and another added to your hand
            cards.Add("SCH_617", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("SCH_617e", EntityType.TARGET),
                    new SummonTask("SCH_617t", SummonSide.SPELL),
                    new AddCardTo("SCH_617t", EntityType.HAND))
            }));
            cards.Add("SCH_617e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) }));
            cards.Add("SCH_617t", new CardDef());
            // SCH_618 MINION 1/5/5: whenever a friendly minion dies while this is in your hand, +1/+1 (SCH_618e)
            cards.Add("SCH_618", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.IsMinion,
                    SingleTask = new AddEnchantmentTask("SCH_618e", EntityType.SOURCE)
                }
            }));
            cards.Add("SCH_618e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) }));
        }

        private static void WarriorWarlockNeutral(Dictionary<string, CardDef> cards)
        {
            // SCH_135 MINION 3/8/8: Rush; whenever this attacks a minion, the defender's Attack and Health become 3 (SCH_135e)
            cards.Add("SCH_135", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = new AddEnchantmentTask("SCH_135e", EntityType.EVENT_TARGET)
                }
            }));
            cards.Add("SCH_135e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(3)) }));
            // SCH_147 MINION 2 (Egg): the Deathrattle summons two 2/1 Spiders (SCH_147t); discarded, it triggers too
            cards.Add("SCH_147", new CardDef(new Power
            {
                DeathrattleTask = new SummonTask("SCH_147t", 2, SummonSide.DEATHRATTLE),
                Trigger = new Trigger(TriggerType.DISCARD)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new SummonTask("SCH_147t", 2, SummonSide.DEFAULT)
                }
            }));
            cards.Add("SCH_147t", new CardDef());
            // SCH_162 MINION 5/4/4: two 1/1 Plagued Hatchlings (SCH_162t), each with the Deathrattle of one of your dead minions (SCH_162e)
            cards.Add("SCH_162", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var whelp = Summon(game, controller, source, "SCH_162t");
                        if (whelp == null) break;
                        var donors = controller.GraveyardZone.Where(p => p is Minion && p.Card.Deathrattle && SelfCondition.IsDead.Eval(p)).ToArray();
                        if (donors.Length == 0) continue;
                        var donor = donors.Length == 1 ? donors[0] : donors.Choose(game.Random);
                        if (donors.Length > 1) game.OnRandomHappened(true);
                        Generic.AddEnchantmentBlock(game, Cards.FromId("SCH_162e"), (IPlayable)source, whelp, donor.Card.AssetId);
                    }
                })
            }));
            cards.Add("SCH_162t", new CardDef());
            cards.Add("SCH_162e", new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var card = target is Enchantment e ? Cards.FromAssetId(e.ScriptTag1) : null;
                    var task = card?.Power?.DeathrattleTask;
                    if (task != null) game.TaskQueue.Enqueue(task, controller, source, null);
                })
            }));
            // SCH_140 MINION 8/10/10: not scripted (counts the changes of the hero's Health on your turns)
            // SCH_337 MINION 6/8/8: at the end of your turn, two 3/3 Ruffians (SCH_337t) that attack random enemies
            cards.Add("SCH_337", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            var ruffian = Summon(game, controller, source, "SCH_337t");
                            if (ruffian == null) break;
                            AttackRandomEnemy(game, controller, ruffian, stack);
                        }
                    })
                }
            }));
            cards.Add("SCH_337t", new CardDef());
            // SCH_340 MINION 3/1/1 (Beast): the Deathrattle summons a 4/4 Hapless Handler (SCH_340t)
            cards.Add("SCH_340", new CardDef(new Power { DeathrattleTask = new SummonTask("SCH_340t", SummonSide.DEATHRATTLE) }));
            cards.Add("SCH_340t", new CardDef());
            // SCH_354 MINION 9/10/10 (Demon): at the end of your turn, steal 1 Attack and Health from all enemy minions
            cards.Add("SCH_354", new CardDef(new Power { Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = Steal() } }));
            cards.Add("SCH_354ea", new CardDef(new Power { Enchant = new Enchant(ATK.Effect(EffectOperator.SUB, 1)) }));
            cards.Add("SCH_354eb", new CardDef(new Power { Enchant = new Enchant(Health.Effect(EffectOperator.SUB, 1)) }));
            cards.Add("SCH_354e2a", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            cards.Add("SCH_354e2b", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(1)) }));
            // SCH_530 MINION 6/6/6: Spell Damage from the row; with Spell Damage, a copy of this
            cards.Add("SCH_530", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsSpellDmgOnHero, new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT))
            }));
            // SCH_621 MINION 9/9/9: the Deathrattle resummons this with -1/-1
            cards.Add("SCH_621", new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var dead = source as Minion;
                    if (dead == null) return;
                    int attack = dead.AttackDamage - 1, health = dead.BaseHealth - 1;
                    if (attack < 0 || health < 1) return;
                    var again = Summon(game, controller, source, "SCH_621", SummonSide.DEATHRATTLE);
                    if (again == null) return;
                    again[GameTag.ATK] = attack;
                    again[GameTag.HEALTH] = health;
                })
            }));
            // SCH_702 SPELL 1: a copy of the lowest-Cost Demon in your hand; Outcast: both get +1/+1 (SCH_702e)
            cards.Add("SCH_702", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var demons = controller.HandZone.Where(p => p is Minion m && m.IsRace(Race.DEMON)).ToArray();
                    if (demons.Length == 0) return;
                    int lowest = demons.Min(p => p.Cost);
                    var low = demons.Where(p => p.Cost == lowest).ToArray();
                    var chosen = low.Length == 1 ? low[0] : low.Choose(game.Random);
                    if (low.Length > 1) game.OnRandomHappened(true);
                    var local = new TaskStack { Playables = new List<IPlayable> { chosen } };
                    new CopyTask(EntityType.STACK, Zone.HAND, 1, true).Process(game, controller, source, null, local);
                    if (OutcastRules.PlayedFromEdge((IPlayable)source))
                    {
                        Generic.AddEnchantmentBlock(game, Cards.FromId("SCH_702e"), (IPlayable)source, chosen);
                        foreach (var copy in local.Playables) Generic.AddEnchantmentBlock(game, Cards.FromId("SCH_702e"), (IPlayable)source, copy);
                    }
                })
            }));
            cards.Add("SCH_702e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) }));
        }

        private static Dictionary<PlayReq, int> WithRaceReq(this Dictionary<PlayReq, int> reqs, Race race)
        {
            reqs[PlayReq.REQ_TARGET_WITH_RACE] = (int)race;
            return reqs;
        }
    }
}
