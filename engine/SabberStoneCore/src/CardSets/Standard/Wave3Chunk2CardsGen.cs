using System.Collections.Generic;
using System.Linq;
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
using static SabberStoneCore.CardSets.Standard.Wave2ClassicACardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 3, chunk 2 (CardSets.Client.AddedCards.Wave3): the reprints whose retail text differs from what the engine's
    /// original plays, each with a definition of its own, written from the original's as the template with only the text's
    /// difference changed (a reprint link would play the older text). Where the retail text needs another number in an enchantment
    /// and 254477 has no row for it, the card borrows the enchantment of another card with the same effect (the borrowed condition
    /// enchantments of wave 2 are the precedent). Comments: id, type, cost/attack/health, the template.
    /// </summary>
    public static class Wave3Chunk2CardsGen
    {
        // The summoned-minion trigger of Warsong Commander (CORE_EX1_084 and VAN_EX1_084 share the retail text).
        private static CardDef Warsong() => new CardDef(new Power
        {
            Trigger = TriggerBuilder.Type(TriggerType.SUMMON)
                .SetTask(ComplexTask.Charge(EntityType.TARGET))
                .SetSource(TriggerSource.FRIENDLY)
                .SetCondition(SelfCondition.IsTagValue(GameTag.ATK, 3, RelaSign.LEQ))
                .GetTrigger()
        });

        // A friendly spell-cast dealing damage restores Health: not used; the random card of a spell school, as RandomCardTask picks
        // from the match's pool, for the cards that name a spell school (Fire is 2, Shadow is 6).
        private static ISimpleTask RandomSpellOfSchool(int school) => new CustomTask((game, controller, source, target, stack) =>
        {
            var pool = RandomCardTask.GetCardList(source, CardType.SPELL).Where(c => c[GameTag.SPELL_SCHOOL] == school).ToArray();
            if (pool.Length == 0) { stack.Playables = new List<IPlayable>(); return; }
            stack.Playables = new List<IPlayable> { Entity.FromCard(controller, pool.Choose(game.Random)) };
            game.OnRandomHappened(true);
        });

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // CORE_AT_021 MINION 2/3/2: AT_021's discard trigger with its +2/+1 (WON_099e, the same enchantment)
            cards.Add("CORE_AT_021", Wave3Chunk2CardsGenDiscard("WON_099e"));
            // CORE_AT_075 MINION 3/3/4: AT_075's Silver Hand Recruit aura with +2 Attack and Taunt (an aura of effects, no enchantment row)
            cards.Add("CORE_AT_075", new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, Effects.Attack_N(2), Effects.TauntEff)
                {
                    Condition = SelfCondition.IsSilverHandRecruit
                }
            }));
            // CORE_CS2_089 SPELL 2: CS2_089's heal, 8 to the caster's hero and no target
            cards.Add("CORE_CS2_089", new CardDef(new Power
            {
                PowerTask = new HealTask(8, EntityType.HERO)
            }));
            // CORE_CS2_097 WEAPON 4/4/2: CS2_097's hero-attack trigger healing 3
            cards.Add("CORE_CS2_097", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new HealTask(3, EntityType.HERO)
                }
            }));
            // CORE_DAL_721 MINION 7/6/8: DAL_721's end-of-turn summon of a minion that died, among the Undead ones
            cards.Add("CORE_DAL_721", new CardDef(new Power
            {
                Trigger = TriggerBuilder.Type(TriggerType.TURN_END)
                    .SetTask(ComplexTask.SummonRandomMinionThatDied(SelfCondition.IsRace(Race.UNDEAD)))
                    .GetTrigger()
            }));
            // CORE_EX1_084 MINION 3/2/3: a summoned minion with 3 or less Attack gets Charge
            cards.Add("CORE_EX1_084", Warsong());
            // VAN_EX1_084 MINION 3/2/3: the same retail text
            cards.Add("VAN_EX1_084", Warsong());
            // CORE_EX1_258 MINION 3/3/4: EX1_258's trigger after the card is played (AFTER_PLAY_CARD)
            cards.Add("CORE_EX1_258", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.IsOverloadCard,
                    SingleTask = new AddEnchantmentTask("EX1_258e", EntityType.SOURCE)
                }
            }));
            // CORE_EX1_625 SPELL 2: EX1_625's Shadowform with only the first hero power (Mind Spike, 2 damage)
            cards.Add("CORE_EX1_625", new CardDef(new Power
            {
                PowerTask = new ReplaceHeroPower(Cards.FromId("EX1_625t"))
            }));
            // CORE_GIL_653 WEAPON 2/2/2: GIL_653's Deathrattle over any random friendly minion
            cards.Add("CORE_GIL_653", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS),
                    new RandomTask(1, EntityType.STACK),
                    new AddEnchantmentTask("GIL_653e", EntityType.STACK))
            }));
            // CORE_GIL_663 SPELL 1: GIL_663's Treants, two
            cards.Add("CORE_GIL_663", new CardDef(new Power
            {
                PowerTask = new AddCardTo("GIL_663t", EntityType.HAND, 2)
            }));
            // CORE_GIL_667 MINION 5/4/6: GIL_667's Deathrattle healing 6
            cards.Add("CORE_GIL_667", new CardDef(new Power
            {
                DeathrattleTask = new HealTask(6, EntityType.HERO)
            }));
            // CORE_KAR_036 MINION 1/2/1: KAR_036's trigger after the spell is cast
            cards.Add("CORE_KAR_036", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new AddEnchantmentTask("KAR_036e", EntityType.SOURCE)
                }
            }));
            // CORE_KAR_076 SPELL 7: KAR_076 with 6 damage and a 6-Cost minion
            cards.Add("CORE_KAR_076", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(6, EntityType.TARGET, true),
                    ComplexTask.SummonRandomMinion(GameTag.COST, 6))
            }));
            // CORE_UNG_833 MINION 4/3/8: UNG_833's discard of the two lowest-Cost cards
            cards.Add("CORE_UNG_833", new CardDef(new Power
            {
                PowerTask = ComplexTask.Repeat(ComplexTask.DiscardLowestCostCard, 2)
            }));
            // CORE_VAN_EX1_572 MINION 9/4/12: VAN_EX1_572's one-card branch twice (a row the file already had: AddedCards.PriorRows)
            cards.Add("CORE_VAN_EX1_572", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.Create(
                        DreamCard(), new AddStackTo(EntityType.HAND),
                        DreamCard(), new AddStackTo(EntityType.HAND))
                }
            }));
            // CORE_AT_011 MINION 2/1/4: Overheal (the heal exceeds the Health it was missing, none when at full Health): gain +2 Attack
            // through AT_011e; the trigger reads the heal at its intent (HEAL_INTENT), before the Health is restored
            cards.Add("CORE_AT_011", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.HEAL_INTENT)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = Overheal,
                    SingleTask = new AddEnchantmentTask("AT_011e", EntityType.SOURCE)
                }
            }));
            // CORE_CFM_606 MINION 2/2/3: Overheal: summon a 2/2 Crystal, as CFM_606 summons it when healed
            cards.Add("CORE_CFM_606", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.HEAL_INTENT)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = Overheal,
                    SingleTask = new SummonTask("CFM_606t", SummonSide.RIGHT)
                }
            }));
            // SW_033 MINION 4/6/4: RUSH, LIFESTEAL, Overload (1) from the row
            cards.Add("SW_033", new CardDef());
            // SW_061 MINION 4/3/4: TRADEABLE, Spell Damage +2 from the row
            cards.Add("SW_061", new CardDef());
            // WON_003 MINION 7/6/6: AV_291's history-counting cost, over the controller's Beast summons
            cards.Add("WON_003", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.Summons()
                    .Count(f => f.ControllerId == p.Controller.Id && f.Definition.ReadDefinition().IsRace(Race.BEAST)))
            }) { Configure = card => card.ConsumesHistory = true });
            // WON_009 MINION 2/2/3: OG_313's trigger over the Beasts only, with WON_009e (+1/+1)
            cards.Add("WON_009", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    Condition = SelfCondition.IsRace(Race.BEAST),
                    SingleTask = new AddEnchantmentTask("WON_009e", EntityType.TARGET)
                }
            }));
            // WON_018 SPELL 2: EX1_609 with 6 damage
            cards.Add("WON_018", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    SingleTask = ComplexTask.Create(
                        new ConditionTask(EntityType.EVENT_SOURCE, SelfCondition.IsNotDead, SelfCondition.IsNotUntouchable),
                        new FlagTask(true, ComplexTask.Secret(
                            new DamageTask(6, EntityType.TARGET, true))))
                }
            }));
            // WON_024 MINION 3/4/2: AT_063's trigger over enemy minions only
            cards.Add("WON_024", new CardDef(new Power
            {
                Trigger = TriggerBuilder
                    .Type(TriggerType.TAKE_DAMAGE)
                    .SetTask(new DestroyTask(EntityType.TARGET))
                    .SetSource(TriggerSource.OP_MINIONS)
                    .GetTrigger()
            }));
            // WON_025 MINION 3/4/2: AT_063t's end-of-turn damage to all enemies
            cards.Add("WON_025", new CardDef(new Power
            {
                Trigger = TriggerBuilder
                    .Type(TriggerType.TURN_END)
                    .SetTask(new DamageTask(1, EntityType.ENEMIES))
                    .GetTrigger()
            }));
            // WON_033 MINION 3/3/4: Spell Damage +1 from the row; GVG_123's text and the Battlecry of a random Fire spell with another Mech
            cards.Add("WON_033", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, new SelfCondition(me => me.Controller.BoardZone.Any(p => p != me && p.Card.IsRace(Race.MECHANICAL)))),
                    new FlagTask(true, ComplexTask.Create(RandomSpellOfSchool(2), new AddStackTo(EntityType.HAND))))
            }));
            // WON_035 MINION 4/5/4: GVG_004 with 6 damage
            cards.Add("WON_035", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsControllingRace(Race.MECHANICAL)),
                    new FlagTask(true, ComplexTask.DamageRandomTargets(6, EntityType.ENEMIES, 1)))
            }));
            // WON_036 MINION 5/5/4: OG_087 casting a spell that costs (5) or more
            cards.Add("WON_036", new CardDef(new Power
            {
                PowerTask = new CastRandomSpellTask(c => c.Cost >= 5)
            }));
            // WON_038 MINION 7/7/7: GVG_007's Topdeck damage, 2 to every character except Mechs; Rush from the row
            cards.Add("WON_038", new CardDef(new Power
            {
                TopdeckTask = ComplexTask.Create(
                    new IncludeTask(EntityType.ALL),
                    new FilterStackTask(SelfCondition.IsNotRace(Race.MECHANICAL)),
                    new DamageTask(2, EntityType.STACK))
            }));
            // WON_056 MINION 2/1/2: LOE_006's Discover with WON_056e (costs (1) less)
            cards.Add("WON_056", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(DiscoverType.DEATHRATTLE, new AddEnchantmentTask("WON_056e", EntityType.TARGET))
            }));
            // WON_058 MINION 5/5/5: AT_012's Inspire as a Battlecry too
            cards.Add("WON_058", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(4, EntityType.OP_HERO),
                    new DamageTask(4, EntityType.HERO)),
                Trigger = TriggerBuilder
                    .Type(TriggerType.INSPIRE)
                    .SetTask(ComplexTask.Create(
                        new DamageTask(4, EntityType.OP_HERO),
                        new DamageTask(4, EntityType.HERO)))
                    .GetTrigger()
            }));
            // WON_063 MINION 7/5/4: AT_018's Inspire as a Battlecry too
            cards.Add("WON_063", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new RandomCardTask(CardType.MINION, CardClass.INVALID, rarity: Rarity.LEGENDARY),
                    new SummonTask()),
                Trigger = TriggerBuilder
                    .Type(TriggerType.INSPIRE)
                    .SetTask(ComplexTask.Create(
                        new RandomCardTask(CardType.MINION, CardClass.INVALID, rarity: Rarity.LEGENDARY),
                        new SummonTask()))
                    .GetTrigger()
            }));
            // WON_070 SPELL 2: CFM_690 with 3 damage
            cards.Add("WON_070", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = new DamageTask(3, EntityType.TARGET, true),
                ComboTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    ComplexTask.SummonJadeGolem(SummonSide.SPELL))
            }));
            // WON_071 SPELL 3: AT_033 with 3 cards
            cards.Add("WON_071", new CardDef(new Power
            {
                PowerTask = ComplexTask.Repeat(ComplexTask.AddRandomOpClassCardToHand, 3)
            }));
            // WON_076 MINION 8/8/4: AT_036's Deathrattle summoning a Nerubian (WON_076t) that summons Anub'arak again
            cards.Add("WON_076", new CardDef(new Power
            {
                DeathrattleTask = new SummonTask("WON_076t")
            }));
            // WON_076t MINION 4/4/4: Deathrattle: Summon Anub'arak
            cards.Add("WON_076t", new CardDef(new Power
            {
                DeathrattleTask = new SummonTask("WON_076")
            }));
            // WON_082 SPELL 3: CFM_707 with 3 damage
            cards.Add("WON_082", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    ComplexTask.SummonJadeGolem(SummonSide.SPELL))
            }));
            // WON_085 MINION 5/3/6: AT_049's Inspire as a Battlecry too
            cards.Add("WON_085", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS),
                    new FilterStackTask(SelfCondition.IsRace(Race.TOTEM)),
                    new AddEnchantmentTask("AT_049e", EntityType.STACK)),
                Trigger = TriggerBuilder
                    .Type(TriggerType.INSPIRE)
                    .SetTask(ComplexTask.Create(
                        new IncludeTask(EntityType.MINIONS),
                        new FilterStackTask(SelfCondition.IsRace(Race.TOTEM)),
                        new AddEnchantmentTask("AT_049e", EntityType.STACK)))
                    .GetTrigger()
            }));
            // WON_093 SPELL 2: AT_024's Demon target with WON_093e (+3/+3) and no Mana Crystal for the opponent
            cards.Add("WON_093", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, 15 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("WON_093e", EntityType.TARGET)
            }));
            // WON_095 SPELL 2: GVG_015's 3 damage, then drawing a Shadow spell (spell school 6) if the target died (EX1_320's check)
            cards.Add("WON_095", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new ConditionTask(EntityType.TARGET, SelfCondition.IsDead),
                    new FlagTask(true, ComplexTask.DrawFromDeck(1, SelfCondition.IsSpell,
                        new SelfCondition(p => p.Card[GameTag.SPELL_SCHOOL] == 6))))
            }));
            // WON_097 SPELL 3: OG_116 with 13 damage
            cards.Add("WON_097", new CardDef(new Power
            {
                PowerTask = new EnqueueTask(13, ComplexTask.DamageRandomTargets(1, EntityType.ALL, 1), true)
            }));
            // WON_099 MINION 2/3/2: AT_021's discard trigger with WON_099e (+2/+1)
            cards.Add("WON_099", Wave3Chunk2CardsGenDiscard("WON_099e"));
            // WON_099e ENCHANTMENT: +2/+1, growing with each discard
            cards.Add("WON_099e", new CardDef(new Power
            {
                Enchant = new OngoingEnchant(Effects.Attack_N(2), Effects.Health_N(1))
            }));
            // WON_105 MINION 8/8/8: OG_121's cost in Health, on every card discarded this game that returns to the hand
            cards.Add("WON_105", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new CustomTask((g, c, s, t, stack) =>
                    {
                        // a copy of every card the controller discarded, while the hand has room (CopyTask over a stack does not hand the copies on)
                        var copies = new List<IPlayable>();
                        foreach (int id in c.DiscardedEntities.ToArray())
                        {
                            if (c.HandZone.IsFull) break;
                            copies.Add(Actions.Generic.Copy(in c, in s, g.IdEntityDic[id], Zone.HAND));
                        }
                        stack.Playables = copies;
                    }),
                    new AddEnchantmentTask("WON_105e", EntityType.STACK))
            }));
            // WON_105e ENCHANTMENT: costs Health instead of Mana
            cards.Add("WON_105e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.ATTACHED, new Effect(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1))
            }));
            // WON_110 SPELL 2: draw a Taunt minion and give it +2/+2 (WON_110e)
            cards.Add("WON_110", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion, SelfCondition.HasTaunt),
                    new AddEnchantmentTask("WON_110e", EntityType.STACK))
            }));
            // WON_110e ENCHANTMENT: +2/+2
            cards.Add("WON_110e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("WON_110e")
            }));
            // WON_114 MINION 6/6/5: GVG_056's Battlecry as a Deathrattle too
            cards.Add("WON_114", new CardDef(new Power
            {
                PowerTask = new AddCardTo("GVG_056t", EntityType.OP_DECK),
                DeathrattleTask = new AddCardTo("GVG_056t", EntityType.OP_DECK)
            }));
            // WON_117 MINION 4/2/2: CFM_643's enchantment on the minions in hand and deck, with a weapon equipped
            cards.Add("WON_117", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsWeaponEquiped),
                    new FlagTask(true, ComplexTask.Create(
                        new IncludeTask(EntityType.HAND),
                        new IncludeTask(EntityType.DECK, null, true),
                        new FilterStackTask(SelfCondition.IsMinion),
                        new AddEnchantmentTask("WON_117e", EntityType.STACK))))
            }));
            // WON_117e ENCHANTMENT: +2/+2
            cards.Add("WON_117e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("WON_117e")
            }));
            // WON_124 MINION 2/1/4: OG_284's Taunt for C'Thun with +1/+1
            cards.Add("WON_124", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new RitualTask(1), new RitualTask(RitualTask.RitualType.Taunt))
            }));
            // WON_125 MINION 4/4/2: OG_283 with +3/+3
            cards.Add("WON_125", new CardDef(new Power
            {
                PowerTask = new RitualTask(3)
            }));
            // WON_135 MINION 8/6/6: the Battlecry, damage equal to its Attack split among all enemies, one point at a time
            cards.Add("WON_135", new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, stack) =>
                    SplitHits.Inline(g, c, s, ((IPlayable)s)[GameTag.ATK],
                        ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1), deathProcessing: false))
            }));
            // WON_162 MINION 3/1/5: +1 Attack for each other Beast you control (GVG_046's count as an aura); Taunt from the row
            cards.Add("WON_162", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD,
                    p => p.Controller.BoardZone.Count(m => m != p && m.Card.IsRace(Race.BEAST)))
            }));
            // WON_300 MINION 4/4/4: CFM_816 with +3/+3 (WON_093e, the same enchantment)
            cards.Add("WON_300", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, 20 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("WON_093e", EntityType.TARGET)
            }));
            // WON_304 MINION 6/5/7: OG_293 with +4/+4
            cards.Add("WON_304", new CardDef(new Power
            {
                PowerTask = new RitualTask(4)
            }));
            // WON_314 MINION 2/3/2: GVG_011 with -3 Attack this turn (CFM_661e, the same enchantment)
            cards.Add("WON_314", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("CFM_661e", EntityType.TARGET)
            }));
            // WON_320 SPELL 3: AT_048 with 8 and 16
            cards.Add("WON_320", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = new RevealTask(
                    new HealTask(16, EntityType.TARGET),
                    new HealTask(8, EntityType.TARGET))
            }));
            // WON_322 MINION 4/3/5: OG_302 on every minion that dies
            cards.Add("WON_322", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.ALL_MINIONS,
                    SingleTask = new RitualTask(1)
                }
            }));
            // WON_323 SPELL 5: EX1_320 with 3 damage
            cards.Add("WON_323", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new ConditionTask(EntityType.TARGET, SelfCondition.IsDead),
                    new FlagTask(true, ComplexTask.SummonRandomMinion(GameTag.CARDRACE, (int)Race.DEMON)))
            }));
            // VAN_EX1_320 SPELL 5 (Classic-format copy of Bane of Doom, no spell school): EX1_320 with 3 damage
            cards.Add("VAN_EX1_320", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new ConditionTask(EntityType.TARGET, SelfCondition.IsDead),
                    new FlagTask(true, ComplexTask.SummonRandomMinion(GameTag.CARDRACE, (int)Race.DEMON)))
            }));
            // WON_329 MINION 5/5/4: BRM_034 with 5 damage
            cards.Add("WON_329", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE_AND_DRAGON_IN_HAND, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsDragonInHand),
                    new FlagTask(true, new DamageTask(5, EntityType.TARGET)))
            }));
            // WON_333 SPELL 2: OG_311's Discover of a Paladin minion with +2/+2 (WON_117e, the same enchantment)
            cards.Add("WON_333", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(CardType.MINION, CardClass.PALADIN,
                    afterDiscoverTask: new AddEnchantmentTask("WON_117e", EntityType.TARGET))
            }));
            // WON_341 SPELL 5: AT_001 with 25 damage
            cards.Add("WON_341", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new DamageTask(25, EntityType.TARGET, true)
            }));
            // WON_342 SPELL 3: AT_015's copy costing (1) (DAL_726e, the same enchantment)
            cards.Add("WON_342", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new CopyTask(EntityType.TARGET, Zone.HAND, 1, true),
                    new AddEnchantmentTask("DAL_726e", EntityType.STACK))
            }));
            // WON_344 MINION 3/3/4: AT_007 with WON_344e (costs (2) less) on the spell for its controller
            cards.Add("WON_344", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new RandomCardTask(CardType.SPELL, CardClass.INVALID),
                    new AddStackTo(EntityType.HAND),
                    new AddEnchantmentTask("WON_344e", EntityType.STACK),
                    new RandomCardTask(CardType.SPELL, CardClass.INVALID, opposite: true),
                    new AddStackTo(EntityType.OP_HAND))
            }));
            // WON_344e ENCHANTMENT: costs (2) less
            cards.Add("WON_344e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(2))
            }));
            // WON_056e ENCHANTMENT: costs (1) less
            cards.Add("WON_056e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(1))
            }));
            // WON_009e ENCHANTMENT: +1/+1
            cards.Add("WON_009e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("WON_009e")
            }));
            // WON_093e ENCHANTMENT: +3/+3
            cards.Add("WON_093e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("WON_093e")
            }));
            // VAN_CS2_103 SPELL 3: CS2_103's friendly minion target, with VAN_CS2_103e2 (+2 Attack and Charge)
            cards.Add("VAN_CS2_103", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("VAN_CS2_103e2", EntityType.TARGET)
            }));
            // VAN_CS2_103e2 ENCHANTMENT: +2 Attack and Charge
            cards.Add("VAN_CS2_103e2", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Charge)
            }));
        }

        // Overheal: the heal now being applied to this character exceeds the Health it is missing (any heal, at full Health).
        private static readonly SelfCondition Overheal = new SelfCondition(me => me is ICharacter character
            && me.Game.CurrentEventData != null && me.Game.CurrentEventData.EventNumber > character.Damage);

        // A random card of EX1_572's frozen entourage on the stack.
        private static ISimpleTask DreamCard() => new CustomTask((game, controller, source, target, stack) =>
        {
            string[] dreams = LegacyGenerationV1.Entourage(Cards.FromId("EX1_572"));
            stack.Playables = new List<IPlayable> { Entity.FromCard(controller, Cards.FromId(dreams.Choose(game.Random))) };
            game.OnRandomHappened(true);
        });

        private static CardDef Wave3Chunk2CardsGenDiscard(string enchantmentId) => new CardDef(new Power
        {
            Trigger = TriggerBuilder.Type(TriggerType.DISCARD)
                .SetTask(new AddEnchantmentTask(enchantmentId, EntityType.SOURCE))
                .SetSource(TriggerSource.FRIENDLY)
                .GetTrigger()
        });
    }
}
