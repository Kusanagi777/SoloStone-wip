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
    /// Cards wave 4, batch M2: Ashes of Outland and Demon Hunter Initiate (see <see cref="Wave4M2CardsGen"/>). The Prime minions that
    /// the Legendary Outland minions shuffle into the deck are rows of the wave too.
    /// </summary>
    public static class Wave4M2OutlandCardsGen
    {
        private static ISimpleTask Outcast(ISimpleTask task) => ComplexTask.Create(
            new ConditionTask(EntityType.SOURCE, new SelfCondition(p => OutcastRules.PlayedFromEdge(p))),
            new FlagTask(true, task));

        private static DormantDefinition Dormant2(ISimpleTask onAwaken = null) => new DormantDefinition(2, "BT_737e", onAwaken: onAwaken);

        // A friendly Libram cost aura of the wave's Aldor minions, in the controller's hand (BT_131e's hand aura, spells only)
        private static CardDef LibramDiscount(int amount) => new CardDef(new Power
        {
            Aura = new Aura(AuraType.HAND, Effects.ReduceCost(amount)) { Condition = IsLibram }
        });

        // The Prime minions keep their Legendary original's Deathrattle shuffle
        private static ISimpleTask ShufflePrime(string id) => new AddCardTo(id, EntityType.DECK);

        // The summoned minions attack random enemies (a spell's or minion's own Rush-less attack: AttackTask with a random enemy)
        internal static ISimpleTask AttackRandomEnemyTask(EntityType attacker) => ComplexTask.Create(
            new IncludeTask(EntityType.ENEMIES),
            new RandomTask(1, EntityType.STACK),
            new AttackTask(attacker, EntityType.STACK));

        // Casts a random spell of the filter; targets enemies when the spell has any legal enemy target (Solarian Prime)
        private static ISimpleTask CastRandomSpellPreferEnemies(Func<Card, bool> filter) => new CustomTask((game, controller, source, target, stack) =>
        {
            var pool = Cards.RandomPool(game, PoolDestination.Other, source);
            var cards = pool.WithoutSource(pool.All.Where(card => card.Type == CardType.SPELL && filter(card) && !card.IsUngeneratedQuest
                && !game.BlocksGenerated(card) && SabberStoneCore.CardSets.Client.WaveGate.Implemented(card) && !card.HideStat).ToArray(), source);
            if (cards.Count == 0) return;
            var rnd = game.Random;
            var randCard = cards[rnd.Next(cards.Count)];
            game.OnRandomHappened(true);
            var spell = (Spell)Entity.FromCard(controller, randCard);
            int option = 0;
            ICharacter chosen;
            if (spell.ChooseOne)
            {
                option = rnd.Next(1, spell.ChooseOnePlayables.Length + 1);
                var profile = Generic.SpellTargetingProfile(spell, option);
                var legal = profile.ValidPlayTargets.Where(profile.IsValidPlayTarget).ToList();
                var enemies = legal.Where(t => t.Controller != controller).ToList();
                if (enemies.Count > 0) legal = enemies;
                chosen = legal.Count == 0 ? null : legal[rnd.Next(legal.Count)];
                if (chosen != null) spell.CardTarget = chosen.Id;
            }
            else
            {
                var legal = spell.ValidPlayTargets.ToList();
                var enemies = legal.Where(t => t.Controller != controller).ToList();
                if (enemies.Count > 0) legal = enemies;
                chosen = legal.Count == 0 ? null : legal[rnd.Next(legal.Count)];
                option = spell.IsSecret && controller.SecretZone.IsFull ? 0 : rnd.Next(1, 3);
            }
            Choice savedChoice = controller.Choice;
            controller.Choice = null;
            game.TaskQueue.StartEvent();
            Generic.CastSpell.Invoke(controller, game, spell, chosen, option);
            game.DeathProcessingAndAuraUpdate();
            game.TaskQueue.EndEvent();
            while (controller.Choice != null)
            {
                game.TaskQueue.StartEvent();
                Generic.ChoicePick.Invoke(controller, game, controller.Choice.Choices.Choose(game.Random));
                game.ProcessTasks();
                game.TaskQueue.EndEvent();
                game.DeathProcessingAndAuraUpdate();
            }
            controller.Choice = savedChoice;
        });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Mage(cards);
            Paladin(cards);
            ShamanDruid(cards);
            Hunter(cards);
            Warlock(cards);
            PriestRogue(cards);
            WarriorNeutral(cards);
            Initiate(cards);
        }

        private static void Mage(Dictionary<string, CardDef> cards)
        {
            // BT_002 SPELL 4: DRG_257's deck enchantment over the spells, with BT_002e (Cost 1 less)
            cards.Add("BT_002", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.DECK),
                    new FilterStackTask(SelfCondition.IsSpell),
                    new AddEnchantmentTask("BT_002e", EntityType.STACK))
            }));
            cards.Add("BT_002e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) }));
            // BT_003 SPELL 3: KAR_004's Secret after the opponent casts a spell, here a random 4-Cost minion
            cards.Add("BT_003", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Secret(ComplexTask.SummonRandomMinion(GameTag.COST, 4))
                }
            }));
            // BT_004 MINION 3/4/4: Dormant for 2 turns (BT_258's definition), the awakening deals 2 damage to the enemy minions
            cards.Add("BT_004", new CardDef { Configure = card => card.Dormant = Dormant2(new DamageTask(2, EntityType.OP_MINIONS)) });
            // BT_006 SPELL 1: the hand is filled with random Mage spells made Temporary (MIS_705's TemporaryRules.Make)
            cards.Add("BT_006", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    while (!controller.HandZone.IsFull)
                    {
                        var pool = RandomCardTask.GetCardList(source, CardType.SPELL, CardClass.MAGE).Where(c => !c.IsUngeneratedQuest).ToArray();
                        if (pool.Length == 0) return;
                        var spell = Entity.FromCard(controller, pool.Choose(game.Random));
                        game.OnRandomHappened(true);
                        TemporaryRules.Make(spell);
                        Generic.AddHandPhase.Invoke(controller, spell);
                    }
                })
            }));
            // BT_021 SPELL 1: a Discover of a Mage minion (DAL_...'s keep-all variant when the deck has no minions)
            cards.Add("BT_021", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.HasNoMinionInDeck,
                    new DiscoverTask(CardType.MINION, CardClass.MAGE, keepAllCondition: c => true),
                    new DiscoverTask(CardType.MINION, CardClass.MAGE))
            }));
            // BT_022 MINION 2/2/3: after you play a Secret, Discover a spell (DiscoverType.SPELL)
            cards.Add("BT_022", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.IsSecret,
                    SingleTask = new DiscoverTask(DiscoverType.SPELL)
                }
            }));
            // BT_028 MINION 2/3/2: the Deathrattle shuffles Solarian Prime (BT_028t) into the deck; Spell Damage from the row
            cards.Add("BT_028", new CardDef(new Power { DeathrattleTask = ShufflePrime("BT_028t") }));
            // BT_028t MINION 7/7/7: five random Mage spells are cast, at enemies when possible
            cards.Add("BT_028t", new CardDef(new Power
            {
                PowerTask = ComplexTask.Repeat(CastRandomSpellPreferEnemies(c => c.Class == CardClass.MAGE), 5)
            }));
            // BT_110 SPELL 4 (Shaman): 8 damage to a minion; costs (3) less after a spell last turn (DRG_033's adaptive cost)
            cards.Add("BT_110", new CardDef(MinionTarget, new Power
            {
                PowerTask = new DamageTask(8, EntityType.TARGET, true),
                Aura = new AdaptiveCostEffect(p => p.Controller.SpellCastLastTurn ? 3 : 0)
            }));
            // BT_255 MINION 4/6/4: every third spell you cast each turn costs (1): while the spells cast this turn are 2 mod 3, a spell
            // in hand costs (1) (an AdaptiveCostEffect would reduce by a number; the cost is set by a HAND aura of BT_255e)
            cards.Add("BT_255", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.SetCost(1))
                {
                    Restless = true,
                    Condition = new SelfCondition(me => me is Spell && me.Controller.CardsPlayedThisTurn.Count(c => c.Type == CardType.SPELL) % 3 == 2)
                }
            }));
        }

        private static void Paladin(Dictionary<string, CardDef> cards)
        {
            // BT_010 MINION 4/4/4 (Murloc): CS2_... Murloc Tidecaller shape, the other Murlocs get +1/+1 (BT_010e)
            cards.Add("BT_010", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS_NOSOURCE),
                    new FilterStackTask(SelfCondition.IsRace(Race.MURLOC)),
                    new AddEnchantmentTask("BT_010e", EntityType.STACK))
            }));
            cards.Add("BT_010e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) }));
            // BT_011 SPELL 5: a 1/4 weapon (BT_011t); the enemy minions' Health becomes 1 (DRG_095e's SetMaxHealth)
            cards.Add("BT_011", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new WeaponTask("BT_011t"),
                    new IncludeTask(EntityType.OP_MINIONS),
                    new AddEnchantmentTask("BT_011e", EntityType.STACK))
            }));
            cards.Add("BT_011e", new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(1)) }));
            cards.Add("BT_011t", new CardDef());
            // BT_018 WEAPON 3/3/3: after your hero attacks, a random Murloc to your hand (ULD_289's random Murloc)
            cards.Add("BT_018", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = ComplexTask.Create(
                        new RandomMinionTask(GameTag.CARDRACE, (int)Race.MURLOC),
                        new AddStackTo(EntityType.HAND))
                }
            }));
            // BT_019 MINION 2/2/2: Divine Shield; the Deathrattle shuffles Murgurgle Prime into the deck
            cards.Add("BT_019", new CardDef(new Power { DeathrattleTask = ShufflePrime("BT_019t") }));
            // BT_019t MINION 6/8/6: four random Murlocs, each given Divine Shield
            cards.Add("BT_019t", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    for (int i = 0; i < 4 && !controller.BoardZone.IsFull; i++)
                    {
                        var pool = RandomCardTask.GetCardList(source, CardType.MINION).Where(c => c.IsRace(Race.MURLOC)).ToArray();
                        if (pool.Length == 0) return;
                        var card = pool.Choose(game.Random);
                        game.OnRandomHappened(true);
                        var summoned = Summon(game, controller, source, card.Id);
                        if (summoned != null) summoned.HasDivineShield = true;
                    }
                })
            }));
            // BT_020 MINION 1/1/1: the Librams cost (1) less for the game (a controller enchantment with a HAND aura, BT_131e's shape)
            cards.Add("BT_020", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BT_020e", EntityType.CONTROLLER)
            }));
            cards.Add("BT_020e", LibramDiscount(1));
            // BT_024 SPELL 9: restore 8 Health to a character, a Taunt Divine Shield 8/8 Guardian (BT_024t)
            cards.Add("BT_024", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = ComplexTask.Create(
                    new HealTask(8, EntityType.TARGET),
                    new SummonTask("BT_024t", SummonSide.SPELL))
            }));
            cards.Add("BT_024t", new CardDef());
            // BT_025 SPELL 2: +1/+1 and a Deathrattle adding this Libram to the hand (BT_025e: DRG_235e's enchantment with Deathrattle)
            cards.Add("BT_025", new CardDef(MinionTarget, new Power
            {
                PowerTask = new AddEnchantmentTask("BT_025e", EntityType.TARGET)
            }));
            cards.Add("BT_025e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(1)),
                DeathrattleTask = new AddCardTo("BT_025", EntityType.HAND)
            }));
            // BT_026 MINION 5/4/5: the Librams cost (2) less for the game
            cards.Add("BT_026", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BT_026e", EntityType.CONTROLLER)
            }));
            cards.Add("BT_026e", LibramDiscount(2));
            // BT_188 MINION 2/1/2 (Priest-Paladin neutral Draenei): after you play a Secret, Discover a Secret of another class
            cards.Add("BT_188", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.IsSecret,
                    SingleTask = new DiscoverTask(DiscoverType.SECRET)
                }
            }));
            // BT_334 MINION 7/4/7: a copy of each spell you cast on friendly characters this game goes to the hand
            // (PlayHistory: the source card is a spell, the target belongs to the controller)
            cards.Add("BT_334", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    foreach (var entry in controller.PlayHistory.ToArray())
                    {
                        if (entry.SourceCard == null || entry.SourceCard.Type != CardType.SPELL || entry.TargetCard == null) continue;
                        if (entry.SourceController != controller.PlayerId || entry.TargetController != controller.PlayerId) continue;
                        if (controller.HandZone.IsFull) return;
                        Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, entry.SourceCard));
                    }
                })
            }));
        }

        private static void ShamanDruid(Dictionary<string, CardDef> cards)
        {
            // BT_113 SPELL 3: +2/+2 (BT_113e) and a Totem is copied
            cards.Add("BT_113", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("BT_113e", EntityType.TARGET),
                    new ConditionTask(EntityType.TARGET, SelfCondition.IsRace(Race.TOTEM)),
                    new FlagTask(true, new SummonCopyTask(EntityType.TARGET, side: SummonSide.SPELL)))
            }));
            cards.Add("BT_113e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) }));
            // BT_114 MINION 5/5/5: after a spell last turn, 2 damage to all other minions
            cards.Add("BT_114", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(HasSpellCastLastTurn, new DamageTask(2, EntityType.ALLMINIONS_NOSOURCE))
            }));
            // BT_115 MINION 3/3/3: after a spell last turn, Discover a spell
            cards.Add("BT_115", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(HasSpellCastLastTurn, new DiscoverTask(DiscoverType.SPELL))
            }));
            // BT_117 SPELL 2: 1 damage to all minions, repeated until one dies (the loop is capped well above any Health)
            cards.Add("BT_117", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var damage = new DamageTask(1, EntityType.ALLMINIONS, true);
                    for (int i = 0; i < 2000; i++)
                    {
                        if (!controller.BoardZone.Any() && !controller.Opponent.BoardZone.Any()) break;
                        damage.Process(game, controller, source, target, stack);
                        if (controller.BoardZone.Concat(controller.Opponent.BoardZone).Any(m => m.Health <= 0 || m.ToBeDestroyed)) break;
                    }
                })
            }));
            // BT_128 SPELL 3: draw 3, the minions drawn are discarded (DiscardTask on the drawn minions)
            cards.Add("BT_128", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DrawTask(true, 3),
                    new FilterStackTask(SelfCondition.IsMinion),
                    new DiscardTask(EntityType.STACK))
            }));
            // BT_129 SPELL 4: a copy of a friendly minion with Taunt (BT_129e)
            cards.Add("BT_129", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new SummonCopyTask(EntityType.TARGET, false, true, SummonSide.SPELL),
                    ComplexTask.Taunt(EntityType.STACK))
            }));
            // BT_130 SPELL 4: two empty Mana Crystals
            cards.Add("BT_130", new CardDef(new Power { PowerTask = new ManaCrystalEmptyTask(2) }));
            // BT_132 SPELL 2: +1/+3 and Taunt (BT_132e); costs (0) with 7 Mana Crystals (a hand cost aura)
            cards.Add("BT_132", new CardDef(MinionTarget, new Power
            {
                PowerTask = new AddEnchantmentTask("BT_132e", EntityType.TARGET),
                Aura = new AdaptiveCostEffect(p => p.Controller.BaseMana >= 7 ? p.Card.Cost : 0)
            }));
            cards.Add("BT_132e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(3), Effects.TauntEff) }));
            // BT_133 MINION 7/7/7: Rush; after it attacks a random 8-Cost minion goes to the hand
            cards.Add("BT_133", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = ComplexTask.Create(
                        new RandomMinionTask(GameTag.COST, 8),
                        new AddStackTo(EntityType.HAND))
                }
            }));
            // BT_134 SPELL 3: 3 damage to a minion; costs (0) with 7 Mana Crystals
            cards.Add("BT_134", new CardDef(MinionTarget, new Power
            {
                PowerTask = new DamageTask(3, EntityType.TARGET, true),
                Aura = new AdaptiveCostEffect(p => p.Controller.BaseMana >= 7 ? p.Card.Cost : 0)
            }));
            // BT_135 SPELL 5: a 2/2 Glowfly (BT_135t) for each spell in your hand
            cards.Add("BT_135", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(SelfCondition.IsSpell),
                    new CountTask(EntityType.STACK),
                    new EnqueueNumberTask(new SummonTask("BT_135t", SummonSide.SPELL)))
            }));
            cards.Add("BT_135t", new CardDef());
            // BT_136 MINION 3/3/3: Taunt; the Deathrattle shuffles Msshi'fn Prime into the deck
            cards.Add("BT_136", new CardDef(new Power { DeathrattleTask = ShufflePrime("BT_136t") }));
            // BT_136t MINION 9/10/9 (Choose One): Taunt; summon a 9/9 Fungal Giant (Taunt, BT_136tt), or a Rush one (BT_136tt2), or
            // both (BT_136tt3) when both options may be chosen (the options are BT_136ta and BT_136tb: ChooseOneOptions)
            cards.Add("BT_136t", new CardDef());
            cards.Add("BT_136ta", new CardDef(new Power { PowerTask = new SummonTask("BT_136tt", SummonSide.SPELL) }));
            cards.Add("BT_136tb", new CardDef(new Power { PowerTask = new SummonTask("BT_136tt2", SummonSide.SPELL) }));
            cards.Add("BT_136tt", new CardDef());
            cards.Add("BT_136tt2", new CardDef());
            cards.Add("BT_136tt3", new CardDef());
            // BT_127 MINION 3/3/3 Dormant: the awakening reduces a random minion in your hand by (5) (BT_127e)
            cards.Add("BT_127", new CardDef { Configure = card => card.Dormant = Dormant2(
                ComplexTask.BuffRandomMinion(EntityType.HAND, "BT_127e")) });
            cards.Add("BT_127e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(5)) }));
            // BT_009 MINION 1/2/1 Dormant: the awakening summons two 1/1 Murlocs (BT_009t)
            cards.Add("BT_009", new CardDef { Configure = card => card.Dormant = Dormant2(new SummonTask("BT_009t", 2, SummonSide.RIGHT)) });
            cards.Add("BT_009t", new CardDef());
        }

        private static void Hunter(Dictionary<string, CardDef> cards)
        {
            // BT_014 MINION 2/3/2: the Deathrattle draws a spell from the deck
            cards.Add("BT_014", new CardDef(new Power { DeathrattleTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsSpell) }));
            // BT_203 SPELL 2: Secret, when a friendly minion is attacked, a 3/3 copy of it (BT_203e sets 3/3)
            cards.Add("BT_203", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    Condition = SelfCondition.IsProposedDefender(CardType.MINION),
                    SingleTask = ComplexTask.Secret(
                        new SummonCopyTask(EntityType.EVENT_TARGET, false, true, SummonSide.SPELL),
                        new AddEnchantmentTask("BT_203e", EntityType.STACK))
                }
            }));
            cards.Add("BT_203e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(3)) }));
            // BT_210 MINION 3/2/2: Rush; the Deathrattle shuffles Zixor Prime into the deck
            cards.Add("BT_210", new CardDef(new Power { DeathrattleTask = ShufflePrime("BT_210t") }));
            // BT_210t MINION 8/4/4: Rush; three copies of this minion
            cards.Add("BT_210t", new CardDef(new Power { PowerTask = ComplexTask.Repeat(new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT), 3) }));
            // BT_214 MINION 8/5/5: three Beasts of the hand are summoned
            cards.Add("BT_214", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(SelfCondition.IsRace(Race.BEAST)),
                    new RandomTask(3, EntityType.STACK),
                    new RemoveFromHand(EntityType.STACK),
                    new SummonStackTask(false, false))
            }));
            // BT_133 above; BT_707 Ambush is the Rogue Secret below
            // BT_726 MINION 6/5/5 (Dragon): the Deathrattle summons a 3/4 Dragonrider (BT_726t)
            cards.Add("BT_726", new CardDef(new Power { DeathrattleTask = new SummonTask("BT_726t", SummonSide.DEATHRATTLE) }));
            cards.Add("BT_726t", new CardDef());
            // BT_728 MINION 4/3/3 (Demon): the Deathrattle summons a 9/1 Inquisitor (BT_728t)
            cards.Add("BT_728", new CardDef(new Power { DeathrattleTask = new SummonTask("BT_728t", SummonSide.DEATHRATTLE) }));
            cards.Add("BT_728t", new CardDef());
            // BT_163 SPELL 10: four 3/5 Clefthoofs (BT_163t) that attack random enemies
            cards.Add("BT_163", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    for (int i = 0; i < 4; i++)
                    {
                        var hoof = Summon(game, controller, source, "BT_163t", SummonSide.SPELL);
                        if (hoof == null) break;
                        AttackRandomEnemy(game, controller, hoof, stack);
                    }
                })
            }));
            cards.Add("BT_163t", new CardDef());
            // BT_199 SPELL 1: 3 damage to an enemy minion and to a random friendly one
            cards.Add("BT_199", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    ComplexTask.DamageRandomTargets(1, EntityType.MINIONS, 3, true))
            }));
        }

        private static void Warlock(Dictionary<string, CardDef> cards)
        {
            // BT_008 MINION 2/2/3: Deathrattle summons a 1/1 Impcaster (BT_008t, Spell Damage +1 from its row)
            cards.Add("BT_008", new CardDef(new Power { DeathrattleTask = new SummonTask("BT_008t", SummonSide.DEATHRATTLE) }));
            cards.Add("BT_008t", new CardDef());
            // BT_109 MINION 3/4/3: the Deathrattle shuffles Vashj Prime into the deck; Spell Damage from the row
            cards.Add("BT_109", new CardDef(new Power { DeathrattleTask = ShufflePrime("BT_109t") }));
            // BT_109t MINION 7/5/5: draw 3 spells and reduce their Cost by (3) (BT_109te)
            cards.Add("BT_109t", new CardDef(new Power
            {
                PowerTask = ComplexTask.Repeat(ComplexTask.Create(
                    new IncludeTask(EntityType.DECK),
                    new FilterStackTask(SelfCondition.IsSpell),
                    new RandomTask(1, EntityType.STACK),
                    new DrawStackTask(),
                    new AddEnchantmentTask("BT_109te", EntityType.STACK)), 3)
            }));
            cards.Add("BT_109te", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(3)) }));
            // BT_121 MINION 1/2/2 Dormant: the awakening equips a 3/2 Fiery War Axe
            cards.Add("BT_121", new CardDef { Configure = card => card.Dormant = Dormant2(new WeaponTask("CS2_106")) });
            // BT_123 MINION 4/4/3: Rush; Deathrattle shuffles Kargath Prime into the deck
            cards.Add("BT_123", new CardDef(new Power { DeathrattleTask = ShufflePrime("BT_123t") }));
            // BT_123t MINION 8/10/10: Rush; after it attacks and kills a minion, 10 Armor (OG_308's kill check)
            cards.Add("BT_123t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = SelfCondition.IsDefenderDead + SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = new ArmorTask(10)
                }
            }));
            // BT_126 MINION 3/3/3: destroy the other friendly minions, each leaving BT_126e (its card id in the script data); the
            // Deathrattle resummons those cards with +1/+1 (BT_126e2)
            cards.Add("BT_126", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    foreach (var minion in controller.BoardZone.Where(m => m != source).ToArray())
                    {
                        Generic.AddEnchantmentBlock(game, Cards.FromId("BT_126e"), (IPlayable)source, (IEntity)source, minion.Card.AssetId);
                        minion.Destroy();
                    }
                }),
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var fallen = source.AppliedEnchantments?.Where(e => e.Card.Id == "BT_126e").Select(e => e.ScriptTag1).ToArray()
                        ?? Array.Empty<int>();
                    foreach (int dbf in fallen)
                    {
                        var card = Cards.FromAssetId(dbf);
                        var minion = card == null ? null : Summon(game, controller, source, card.Id, SummonSide.DEATHRATTLE);
                        if (minion == null) continue;
                        Generic.AddEnchantmentBlock(game, Cards.FromId("BT_126e2"), (IPlayable)source, minion);
                    }
                })
            }));
            // BT_126e ENCHANTMENT: the destroyed minion's card (an enchantment instance exists because it carries a Deathrattle task)
            cards.Add("BT_126e", new CardDef(new Power { DeathrattleTask = new CustomTask((g, c, s, t, stack) => { }) }));
            cards.Add("BT_126e2", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) }));
            // BT_159 MINION 3/3/3 (Demon): three 1/1 Huntresses (BT_159t) for the opponent
            cards.Add("BT_159", new CardDef(new Power { PowerTask = new SummonOpTask("BT_159t", 3) }));
            cards.Add("BT_159t", new CardDef());
            // BT_304 MINION 8/5/5 (Demon): Taunt; the Deathrattle summons a 5/5 Lifesteal Dreadlord
            cards.Add("BT_304", new CardDef(new Power { DeathrattleTask = new SummonTask("BT_304t", SummonSide.DEATHRATTLE) }));
            cards.Add("BT_304t", new CardDef());
            // BT_305 MINION 2/3/2 Dormant: the awakening gives the minions in your hand +2/+2 (BT_305e)
            cards.Add("BT_305", new CardDef { Configure = card => card.Dormant = Dormant2(ComplexTask.Create(
                new IncludeTask(EntityType.HAND),
                new FilterStackTask(SelfCondition.IsMinion),
                new AddEnchantmentTask("BT_305e", EntityType.STACK))) });
            cards.Add("BT_305e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) }));
            // BT_306 SPELL 1: the hand is replaced with as many random Demons, each +2/+2 (BT_306e)
            cards.Add("BT_306", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int count = controller.HandZone.Count;
                    foreach (var card in controller.HandZone.ToArray()) Generic.RemoveFromZone(controller, card);
                    for (int i = 0; i < count; i++)
                    {
                        var pool = RandomCardTask.GetCardList(source, CardType.MINION).Where(c => c.IsRace(Race.DEMON)).ToArray();
                        if (pool.Length == 0) return;
                        var demon = Entity.FromCard(controller, pool.Choose(game.Random));
                        game.OnRandomHappened(true);
                        Generic.AddHandPhase.Invoke(controller, demon);
                        Generic.AddEnchantmentBlock(game, Cards.FromId("BT_306e"), (IPlayable)source, demon);
                    }
                })
            }));
            cards.Add("BT_306e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) }));
            // BT_307 MINION 3/3/3 (Demon): with the hero damaged this turn, three Mana Crystals are refreshed
            cards.Add("BT_307", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsMyHeroDamagedThisTurn, new ManaCrystalFullTask(3))
            }));
            // BT_309 MINION 3/2/2: your Demons cost (1) less (BT_309e, a HAND aura); Deathrattle shuffles Kanrethad Prime
            cards.Add("BT_309", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Condition = new SelfCondition(me => me is Minion m && m.IsRace(Race.DEMON)) },
                DeathrattleTask = ShufflePrime("BT_309t")
            }));
            // BT_309t MINION 8/7/7 (Demon): three friendly Demons that died this game (ComplexTask.SummonRandomMinionThatDied)
            cards.Add("BT_309t", new CardDef(new Power
            {
                PowerTask = ComplexTask.SummonRandomMinionThatDied(Race.DEMON, 3)
            }));
            // BT_486 MINION 9/7/7 (Demon): Taunt; at the end of your turn, summon a Demon from your deck
            cards.Add("BT_486", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.Create(
                        new IncludeTask(EntityType.DECK),
                        new FilterStackTask(SelfCondition.IsRace(Race.DEMON)),
                        new RandomTask(1, EntityType.STACK),
                        new RemoveFromDeck(EntityType.STACK),
                        new SummonTask(SummonSide.RIGHT, removeFromStack: true))
                }
            }));
            // BT_509 MINION 6/8/6: the Deathrattle summons a random Demon from your hand
            cards.Add("BT_509", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(SelfCondition.IsRace(Race.DEMON)),
                    new RandomTask(1, EntityType.STACK),
                    new RemoveFromHand(EntityType.STACK),
                    new SummonTask(SummonSide.DEATHRATTLE, removeFromStack: true))
            }));
            // BT_601 SPELL 6: draw 3; Outcast: they cost (3) less (BT_601e)
            cards.Add("BT_601", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DrawTask(true, 3),
                    new ConditionTask(EntityType.SOURCE, new SelfCondition(p => OutcastRules.PlayedFromEdge(p))),
                    new FlagTask(true, new AddEnchantmentTask("BT_601e", EntityType.STACK)))
            }));
            cards.Add("BT_601e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(3)) }));
            // BT_301 MINION 4/5/4 (Demon): Rush; discard your highest-Cost card
            cards.Add("BT_301", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (controller.HandZone.IsEmpty) return;
                    int top = controller.HandZone.Max(p => p.Cost);
                    var candidates = controller.HandZone.Where(p => p.Cost == top).ToArray();
                    var chosen = candidates.Length == 1 ? candidates[0] : candidates.Choose(game.Random);
                    if (candidates.Length > 1) game.OnRandomHappened(true);
                    Generic.DiscardBlock.Invoke(controller, chosen);
                })
            }));
            // BT_300 SPELL 6: when you play or discard this, draw 3 cards (KAR_... discard trigger in the hand)
            cards.Add("BT_300", new CardDef(new Power
            {
                PowerTask = new DrawTask(3),
                Trigger = new Trigger(TriggerType.DISCARD)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new DrawTask(3)
                }
            }));
            // BT_291 SPELL 5 (Warrior): 5 damage; with no minions in the deck, a random 5-Cost minion
            cards.Add("BT_291", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(5, EntityType.TARGET, true),
                    ComplexTask.Conditional(SelfCondition.HasNoMinionInDeck, ComplexTask.SummonRandomMinion(GameTag.COST, 5)))
            }));
        }

        private static void PriestRogue(Dictionary<string, CardDef> cards)
        {
            // BT_254 MINION 2/2/2: after you cast a spell on a minion, add a Priest spell to your hand
            cards.Add("BT_254", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    // On any minion: the cast spell's target is a minion (an untargeted spell has CardTarget 0).
                    SingleTask = ComplexTask.Create(
                        new CustomTask((g, c, s, t, stack) => stack.Flag = t is Spell spell && spell.CardTarget != 0
                            && g.IdEntityDic.TryGetValue(spell.CardTarget, out var aimed) && aimed is Minion),
                        new FlagTask(true, ComplexTask.Create(
                            new RandomCardTask(CardType.SPELL, CardClass.PRIEST),
                            new AddStackTo(EntityType.HAND))))
                }
            }));
            // BT_702 MINION 2/3/2: +3 Attack and Immune this turn for a Stealthed minion (BT_702e)
            cards.Add("BT_702", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_STEALTHED_TARGET), new Power
            {
                PowerTask = new AddEnchantmentTask("BT_702e", EntityType.TARGET)
            }));
            cards.Add("BT_702e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3), Effects.Immune) { IsOneTurnEffect = true } }));
            // BT_703 MINION 7/7/7: the Deathrattle summons a 7/5 Stealth Shadow (BT_703t)
            cards.Add("BT_703", new CardDef(new Power { DeathrattleTask = new SummonTask("BT_703t", SummonSide.DEATHRATTLE) }));
            cards.Add("BT_703t", new CardDef());
            // BT_707 SPELL 2: Secret, after your opponent plays a minion, a 2/3 Poisonous Ambusher (BT_707t)
            cards.Add("BT_707", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Secret(new SummonTask("BT_707t", SummonSide.SPELL))
                }
            }));
            cards.Add("BT_707t", new CardDef());
            // BT_709 SPELL 2: Secret, after your opponent casts a spell, draw 2 cards
            cards.Add("BT_709", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Secret(new DrawTask(2))
                }
            }));
            // BT_710 MINION 3/3/3: with a Stealthed minion, draw 2 cards
            cards.Add("BT_710", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.BoardZone.Any(m => m != me && m.HasStealth)), new DrawTask(2))
            }));
            // BT_711 MINION 1/1/1: with a Secret, a minion returns to its owner's hand and costs (2) more (BT_711e)
            cards.Add("BT_711", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsControllingSecret, ComplexTask.Create(
                    new ReturnHandTask(EntityType.TARGET),
                    new AddEnchantmentTask("BT_711e", EntityType.TARGET)))
            }) { Configure = card => card.TargetingAvailabilityPredicate = (controller, _) => controller.SecretZone.Count > 0 });
            cards.Add("BT_711e", new CardDef(new Power { Enchant = new Enchant(Effects.AddCost(2)) }));
            // BT_713 MINION 3/3/3: Stealth; the Deathrattle shuffles Akama Prime into the deck
            cards.Add("BT_713", new CardDef(new Power { DeathrattleTask = ShufflePrime("BT_713t") }));
            // BT_713t MINION 6/6/6: Stealth that nothing removes (the Stealth lasts through attacking)
            cards.Add("BT_713t", new CardDef(new Power { Aura = new AdaptiveEffect(new SelfCondition(me => true), GameTag.STEALTH) }));
            // BT_717 MINION 5/4/4 (Beast): 2 damage; Stealth if it kills
            cards.Add("BT_717", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE), new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(2, EntityType.TARGET),
                    new ConditionTask(EntityType.TARGET, SelfCondition.IsDead),
                    new FlagTask(true, ComplexTask.Stealth(EntityType.SOURCE)))
            }));
            // BT_724 MINION 2/1/1: 1 damage to a minion and Spell Damage +1 on it (BT_724e)
            cards.Add("BT_724", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(1, EntityType.TARGET),
                    new AddEnchantmentTask("BT_724e", EntityType.TARGET))
            }));
            cards.Add("BT_724e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)) }));
            // BT_737 MINION 4/4/4: a chosen minion goes Dormant for 2 turns (DormantRules.Make with BT_737e)
            cards.Add("BT_737", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (target is Minion minion) DormantRules.Make(minion, 2, "BT_737e", source);
                })
            }));
            // BT_850 MINION 4/12/12 (Demon), Dormant: three 1/3 Warders (BT_850t) for the enemy; when they have died it awakens and destroys
            // all other minions (BT_850e is its Dormant condition row)
            cards.Add("BT_850", new CardDef(new Power
            {
                PowerTask = new SummonOpTask("BT_850t", 3)
            }) { Configure = card => card.Dormant = new DormantDefinition(null, "BT_850e", onAwaken: ComplexTask.Create(
                new IncludeTask(EntityType.ALLMINIONS, new[] { EntityType.SOURCE }),
                new DestroyTask(EntityType.STACK))) });
            cards.Add("BT_850e", new CardDef { Configure = card => card.Power = new Power() });
            cards.Add("BT_850t", new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (!game.IdEntityDic.TryGetValue(source[GameTag.DISPLAYED_CREATOR], out var creator) || !(creator is Minion magtheridon)
                        || !magtheridon.IsDormant || magtheridon.Card.Id != "BT_850") return;
                    magtheridon[GameTag.TAG_SCRIPT_DATA_NUM_2]++;
                    if (magtheridon[GameTag.TAG_SCRIPT_DATA_NUM_2] >= 3) DormantRules.Awaken(magtheridon);
                })
            }));
            // BT_934 MINION 5/10/10 (Demon) Dormant: the awakening deals 10 damage randomly split among the enemies (ULD_238's enqueue)
            cards.Add("BT_934", new CardDef { Configure = card => card.Dormant = Dormant2(
                new EnqueueTask(10, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1))) });
            // BT_211 MINION 2/5/5 (Demon) Dormant: the awakening attacks a random enemy
            cards.Add("BT_211", new CardDef { Configure = card => card.Dormant = Dormant2(AttackRandomEnemyTask(EntityType.SOURCE)) });
        }

        private static void WarriorNeutral(Dictionary<string, CardDef> cards)
        {
            // BT_042 SPELL 2 (Rogue... Bamboozle): Secret, when your minion is attacked, it becomes a random minion costing (3) more
            cards.Add("BT_042", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    Condition = SelfCondition.IsProposedDefender(CardType.MINION),
                    SingleTask = ComplexTask.Secret(new TransformMinionTask(EntityType.EVENT_TARGET, 3))
                }
            }));
            // BT_102 WEAPON 5/4/2: after your hero attacks, your minions become random minions costing (1) more
            cards.Add("BT_102", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new TransformMinionTask(EntityType.MINIONS, 1)
                }
            }));
            // BT_106 MINION 3/3/3: the adjacent minions become random minions costing (1) more
            cards.Add("BT_106", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeAdjacentTask(EntityType.SOURCE),
                    new TransformMinionTask(EntityType.STACK, 1))
            }));
            // BT_138 MINION 6/7/7: Rush; costs (1) less for each damaged minion (DRG_314's adaptive cost)
            cards.Add("BT_138", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.BoardZone.Concat(p.Controller.Opponent.BoardZone).Count(m => m.Damage > 0))
            }));
            // BT_140 MINION 3/3/3: with a damaged minion, +1/+1 and Rush (BT_140e)
            cards.Add("BT_140", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.BoardZone.Concat(me.Controller.Opponent.BoardZone).Any(m => m.Damage > 0)),
                    new AddEnchantmentTask("BT_140e", EntityType.SOURCE))
            }));
            cards.Add("BT_140e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1), Effects.Rush) }));
            // BT_155 MINION 10/7/7 (Elemental): Taunt; the Deathrattle summons a 7/7 Felcracked Colossus (BT_155t)
            cards.Add("BT_155", new CardDef(new Power { DeathrattleTask = new SummonTask("BT_155t", SummonSide.DEATHRATTLE) }));
            cards.Add("BT_155t", new CardDef());
            // BT_190 MINION 4/3/3 (Mech): at the end of your turn, a neighbour becomes a copy of this
            cards.Add("BT_190", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.Create(
                        new IncludeAdjacentTask(EntityType.SOURCE),
                        new RandomTask(1, EntityType.STACK),
                        new CustomTask((game, controller, source, target, stack) =>
                        {
                            // The neighbour becomes a copy of this minion (TransformCopyTask turns its source into a copy of its target)
                            if (stack.Playables.Count == 1 && source is Minion replicat)
                                new TransformCopyTask().Process(game, controller, stack.Playables[0], replicat, stack);
                        }))
                }
            }));
            // BT_196 MINION 6/3/3: destroy a minion; drawn this turn (BT_196e), all other minions instead
            cards.Add("BT_196", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    bool drawn = source.AppliedEnchantments?.Any(e => e.Card.Id == "BT_196e") ?? false;
                    if (drawn)
                    {
                        foreach (var minion in controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => m != source).ToArray()) minion.Destroy();
                    }
                    else target?.Destroy();
                }),
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new AddEnchantmentTask("BT_196e", EntityType.SOURCE)
                }
            }));
            cards.Add("BT_196e", new CardDef(new Power
            {
                Enchant = new Enchant() { RemoveWhenPlayed = true },
                Trigger = new Trigger(TriggerType.TURN_END) { EitherTurn = true, SingleTask = RemoveEnchantmentTask.Task }
            }));
            // BT_197 MINION 1/1/1: Lifesteal; the Deathrattle shuffles Reliquary Prime into the deck
            cards.Add("BT_197", new CardDef(new Power { DeathrattleTask = ShufflePrime("BT_197t") }));
            // BT_197t MINION 6/7/6: Taunt, Lifesteal, Elusive on your opponent's turn
            cards.Add("BT_197t", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(SelfCondition.IsOpTurn, GameTag.CANT_BE_TARGETED_BY_SPELLS)
            }));
            // BT_198 SPELL 7: copies of the enemy minions are summoned and attack the minions they copy
            cards.Add("BT_198", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    foreach (var original in controller.Opponent.BoardZone.ToArray())
                    {
                        if (controller.BoardZone.IsFull) break;
                        var copy = Summon(game, controller, source, original.Card.Id);
                        if (copy == null) continue;
                        game.TaskQueue.StartEvent();
                        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, copy, original, stack);
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                    }
                })
            }));
            // BT_230 MINION 6/6/6 (Beast): 3 damage to an enemy minion; if it dies, repeat on one of its neighbours
            cards.Add("BT_230", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var current = target as Minion;
                    int guard = 0;
                    while (current != null && guard++ < 20)
                    {
                        var neighbours = current.Controller.BoardZone.Where(m => m != current && Math.Abs(m.ZonePosition - current.ZonePosition) == 1 && !m.ToBeDestroyed).ToList();
                        new DamageTask(3, EntityType.TARGET).Process(game, controller, source, current, stack);
                        if (!current.ToBeDestroyed && current.Health > 0) break;
                        if (neighbours.Count == 0) break;
                        game.OnRandomHappened(true);
                        current = neighbours[neighbours.Count == 1 ? 0 : game.Random.Next(neighbours.Count)];
                    }
                })
            }));
            // BT_249 MINION 5/4/4 (Mech): Taunt; the Deathrattle gains Armor equal to its Attack
            cards.Add("BT_249", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new GetGameTagTask(GameTag.ATK, EntityType.SOURCE),
                    new ArmorTask(false))
            }));
            // BT_256 MINION 3/2/2: at the end of your turn, another friendly minion gets +2/+2 (BT_256e)
            cards.Add("BT_256", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.BuffRandomMinion(EntityType.MINIONS_NOSOURCE, "BT_256e")
                }
            }));
            cards.Add("BT_256e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) }));
            // BT_302 SPELL 4: draw a minion; with at least 8 cards in hand it costs (5) less (BT_302e)
            cards.Add("BT_302", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.DECK),
                    new FilterStackTask(SelfCondition.IsMinion),
                    new RandomTask(1, EntityType.STACK),
                    new DrawStackTask(),
                    new ConditionTask(EntityType.SOURCE, new SelfCondition(p => p.Controller.HandZone.Count >= 8)),
                    new FlagTask(true, new AddEnchantmentTask("BT_302e", EntityType.STACK)))
            }));
            cards.Add("BT_302e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(5)) }));
            // BT_341 MINION 7/4/4 (Dragon): Taunt; at the end of your turn, a Dragon to your hand
            cards.Add("BT_341", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.Create(
                        new RandomMinionTask(GameTag.CARDRACE, (int)Race.DRAGON),
                        new AddStackTo(EntityType.HAND))
                }
            }));
            // BT_429 SPELL 4 (Demon Hunter): the Hero Power becomes "Deal 5 damage" (BT_429p), for two uses
            cards.Add("BT_429", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                    Metamorphosis.Swap(game, controller, "BT_429p", null))
            }));
            cards.Add("BT_429p", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(5, EntityType.TARGET),
                    new CustomTask((game, controller, source, target, stack) =>
                        Metamorphosis.Swap(game, controller, "BT_429p2", Metamorphosis.Original(source))))
            }));
            cards.Add("BT_429p2", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(5, EntityType.TARGET),
                    new CustomTask((game, controller, source, target, stack) =>
                        Metamorphosis.Swap(game, controller, null, Metamorphosis.Original(source))))
            }));
            // BT_430 WEAPON 5/3/2: after your hero attacks a minion, it may attack again (OG_308's exhaustion reset)
            cards.Add("BT_430", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = new SetGameTagTask(GameTag.EXHAUSTED, 0, EntityType.HERO)
                }
            }));
            // BT_496 MINION 2/3/3 (Murloc): Rush from the row; if your hero attacked this turn, +1 Attack and Rush (BT_496e)
            cards.Add("BT_496", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.HasMyHeroAttackedThisTurn, new AddEnchantmentTask("BT_496e", EntityType.SOURCE))
            }));
            cards.Add("BT_496e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Rush) }));
            // BT_721 MINION 3/1/1: at the end of your turn, a Rot (BT_721t) with stats equal to this minion's
            cards.Add("BT_721", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        var self = source as Minion;
                        if (self == null) return;
                        int attack = self.AttackDamage, health = self.Health;
                        var rot = Summon(game, controller, source, "BT_721t");
                        if (rot == null) return;
                        rot[GameTag.ATK] = attack;
                        rot[GameTag.HEALTH] = health;
                    })
                }
            }));
            cards.Add("BT_721t", new CardDef());
            // BT_730 MINION 3/1/3: Taunt; +2 Attack while at full Health (an AdaptiveEffect, as GVG_021's)
            cards.Add("BT_730", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => p is Minion m && m.Damage == 0 ? 2 : 0)
            }));
            // BT_731 MINION 1/1/1: after this damages a minion, it turns into an Infectious Sporeling
            cards.Add("BT_731", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEAL_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        var victim = game.CurrentEventData?.EventTarget as Minion;
                        if (victim == null || victim.ToBeDestroyed || victim.Health <= 0) return;
                        Generic.ChangeEntityBlock(victim.Controller, victim, Cards.FromId("BT_731"), true);
                    })
                }
            }));
            // BT_733 MINION 2/2/2 (Demon): all minions take double damage from spells
            cards.Add("BT_733", new CardDef());
            // BT_735 MINION 5/7/5 (Elemental): the Deathrattle summons Ashes of Al'ar (BT_735t) that becomes Al'ar at your next turn's start
            cards.Add("BT_735", new CardDef(new Power { DeathrattleTask = new SummonTask("BT_735t", SummonSide.DEATHRATTLE) }));
            cards.Add("BT_735t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = new TransformTask("BT_735", EntityType.SOURCE)
                }
            }));
            // BT_761 MINION 8/9/9 (Undead): Rush; the Deathrattle summons a 5/9 Taunt Warlord (BT_761t)
            cards.Add("BT_761", new CardDef(new Power { DeathrattleTask = new SummonTask("BT_761t", SummonSide.DEATHRATTLE) }));
            cards.Add("BT_761t", new CardDef());
        }

        private static void Initiate(Dictionary<string, CardDef> cards)
        {
            // BT_173 SPELL 5 (Demon Hunter): six 1/1 Illidari with Rush (BT_036t)
            cards.Add("BT_173", new CardDef(new Power { PowerTask = new SummonTask("BT_036t", 6, SummonSide.SPELL) }));
            cards.Add("BT_036t", new CardDef());
            // BT_175 SPELL 1: +2 Attack to your hero this turn (BT_175e), a Second Slice (BT_175t) to your hand
            cards.Add("BT_175", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("BT_175e", EntityType.HERO),
                    new AddCardTo("BT_175t", EntityType.HAND))
            }));
            cards.Add("BT_175e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } }));
            cards.Add("BT_175t", new CardDef(new Power { PowerTask = new AddEnchantmentTask("BT_175e", EntityType.HERO) }));
            // BT_354 SPELL 2: damage equal to your hero's Attack to three random enemy minions (Spell Damage applies)
            cards.Add("BT_354", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new GetGameTagTask(GameTag.ATK, EntityType.HERO),
                    new EnqueueNumberTask(ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 1, true)))
            }));
            // BT_355 MINION 3/3/3: after a friendly minion dies, 3 damage to a random enemy
            cards.Add("BT_355", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.IsMinion,
                    SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 3)
                }
            }));
            // BT_407 MINION 1/2/1 (Demon): the Deathrattle adds a 2/1 Lost Soul (BT_407t) to your hand
            cards.Add("BT_407", new CardDef(new Power { DeathrattleTask = new AddCardTo("BT_407t", EntityType.HAND) }));
            cards.Add("BT_407t", new CardDef());
            // BT_427 SPELL 1: draw a card for each friendly minion that died this turn
            cards.Add("BT_427", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new FuncNumberTask(p => p.Controller.NumFriendlyMinionsThatDiedThisTurn),
                    new EnqueueNumberTask(new DrawTask()))
            }));
            // BT_488 SPELL 4: a copy of a friendly Demon
            cards.Add("BT_488", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET, PlayReq.REQ_TARGET_WITH_RACE).WithRace(Race.DEMON), new Power
            {
                PowerTask = new SummonCopyTask(EntityType.TARGET, side: SummonSide.SPELL)
            }));
            // BT_490 SPELL 1: Silence an enemy minion; Outcast: draw a card
            cards.Add("BT_490", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new SilenceTask(EntityType.TARGET),
                    Outcast(new DrawTask()))
            }));
            // BT_752 SPELL 0: your hero is Immune this turn (BT_752e)
            cards.Add("BT_752", new CardDef(new Power { PowerTask = new AddEnchantmentTask("BT_752e", EntityType.HERO) }));
            cards.Add("BT_752e", new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } }));
            // BT_753 SPELL 1: your opponent has 2 fewer Mana Crystals next turn (BT_753e, a one-turn effect at their next turn start)
            cards.Add("BT_753", new CardDef(new Power { PowerTask = new AddEnchantmentTask("BT_753e", EntityType.OP_HERO) }));
            cards.Add("BT_753e", new CardDef(new Power
            {
                Enchant = new Enchant() { RemoveWhenPlayed = false },
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    EitherTurn = true,
                    Condition = SelfCondition.IsOpTurn,
                    SingleTask = ComplexTask.Create(
                        new ManaCrystalEmptyTask(2),
                        RemoveEnchantmentTask.Task)
                }
            }));
            // BT_922 WEAPON 2/1/2: two 1/1 Felwings (BT_922t)
            cards.Add("BT_922", new CardDef(new Power { PowerTask = new SummonTask("BT_922t", 2, SummonSide.DEFAULT) }));
            cards.Add("BT_922t", new CardDef());
            // BT_937 MINION 4/4/4: after you play the left- or right-most card in your hand, 1 damage to all enemies (the play history
            // keeps the card's hand position and the hand size at its play)
            cards.Add("BT_937", new CardDef(new Power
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
        }

        private static Dictionary<PlayReq, int> WithRace(this Dictionary<PlayReq, int> reqs, Race race)
        {
            reqs[PlayReq.REQ_TARGET_WITH_RACE] = (int)race;
            return reqs;
        }
    }
}
