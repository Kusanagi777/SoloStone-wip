using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Costs;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.src.Loader;
using static SabberStoneCore.CardSets.Standard.Wave2ClassicACardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 2, batch B4 (CardSets.Client.AddedCards.Wave2), part 2: Darkmoon Faire and its mini-set. Each card is written from a
    /// template the engine already plays, with only the card's own numbers, targets and enchantment rows changed; a card whose script
    /// is exactly another card's takes that card's definition through <see cref="Wave2ClassicACardsGen.Legacy"/>. Discover and random
    /// generation use the legacy tasks, which need no offline pool declaration and apply the run generation filter. The enchantments
    /// and the token are rows of the wave (AddedCards.Wave2Support). The hidden Core copies of this part's cards (CORE_DMF_057,
    /// CORE_DMF_060, CORE_DMF_522) are reprint rows: Reprints.ApplyAdded gives each its original's behaviour, so none has a definition
    /// here.
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2DarkmoonCardsGen
    {
        // TLC_467 (WhisperingStone)'s Health payment, on two cards drawn as GVG_017 (Call Pet) draws: each drawn card gets the
        // enchantment row, which holds the override.
        private static ISimpleTask DrawTwoCostingHealth(string enchantmentId) => new CustomTask((g, c, s, t, stack) =>
        {
            for (int i = 0; i < 2; i++)
            {
                if (!(Generic.Draw(c) is Playable drawn) || drawn.Zone != c.HandZone) continue;
                var actor = Enchantment.GetInstance(c, (IPlayable)s, drawn, Cards.FromId(enchantmentId));
                CostRules.AddPaymentOverride(drawn, CostPaymentKind.Health, enchantmentId: actor.Id);
            }
        });

        // EDR_950 (SharpEyedLookout)'s cost modifier for this turn, held by the enchantment row, with SET in place of SUB: the target
        // EX1_144's ReturnHandTask put back in hand.
        private static ISimpleTask CostsThisTurn(int cost, string enchantmentId) => new CustomTask((g, c, s, t, stack) =>
        {
            if (!(t is Playable returned) || returned.Zone != c.HandZone) return;
            var actor = Enchantment.GetInstance(c, (IPlayable)s, returned, Cards.FromId(enchantmentId));
            CostRules.AddModifier(returned, EffectOperator.SET, cost, g.Turn, actor.Id);
        });

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // DMF_056 MINION 8/8/8: DrawTwoCostingHealth with DMF_056e
            cards.Add("DMF_056", new CardDef(new Power
            {
                PowerTask = DrawTwoCostingHealth("DMF_056e")
            }));
            // DMF_056e ENCHANTMENT: TLC_467e (holds the override)
            cards.Add("DMF_056e", new CardDef() { Configure = card => card.Power = new Power() });
            // DMF_057 SPELL 2: CS2_012's spell DamageTask with 3 on a minion, then EX1_145 with DMF_057o
            cards.Add("DMF_057", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new AddEnchantmentTask("DMF_057o", EntityType.CONTROLLER))
            }));
            // DMF_057o ENCHANTMENT: EX1_145o with 2; the row's TAG_ONE_TURN_EFFECT ends it with the turn
            cards.Add("DMF_057o", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
                {
                    Condition = SelfCondition.IsSpell,
                    RemoveTrigger = (TriggerType.CAST_SPELL, null)
                }
            }));
            // DMF_060 MINION 7/4/4: legacy KAR_711 (costs (1) less per spell cast this game); Rush from the row
            cards.Add("DMF_060", Legacy(cards, "KAR_711"));
            // DMF_062 MINION 3/3/2: UNG_847 with 3
            cards.Add("DMF_062", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_NONSELF_TARGET, 0 }, { PlayReq.REQ_TARGET_IF_AVAILABE_AND_ELEMENTAL_PLAYED_LAST_TURN, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.ElementalPlayedLastTurn),
                    new FlagTask(true, new DamageTask(3, EntityType.TARGET)))
            }));
            // DMF_066 MINION 4/3/4: GVG_009 with 4
            cards.Add("DMF_066", new CardDef(new Power
            {
                PowerTask = new DamageTask(4, EntityType.HEROES)
            }));
            // DMF_070 MINION 10/1/1: CORE_SCH_605 (LakeThresher) and GVG_113, the engine's cleave rule; Rush and Poisonous from the row
            cards.Add("DMF_070", new CardDef() { Configure = card => card.Tags[CombatRules.Cleave] = 1 });
            // DMF_071 MINION 2/3/2: EX1_144's ReturnHandTask, then CostsThisTurn(1) with DMF_071e
            cards.Add("DMF_071", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new ReturnHandTask(EntityType.TARGET),
                    CostsThisTurn(1, "DMF_071e"))
            }));
            // DMF_071e ENCHANTMENT: EDR_950e (holds the modifier)
            cards.Add("DMF_071e", new CardDef() { Configure = card => card.Power = new Power() });
            // DMF_091 MINION 2/2/1: EX1_093 with DMF_091e2
            cards.Add("DMF_091", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeAdjacentTask(EntityType.SOURCE),
                    new AddEnchantmentTask("DMF_091e2", EntityType.STACK))
            }));
            // DMF_091e2 ENCHANTMENT: auto enchant from its text
            cards.Add("DMF_091e2", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("DMF_091e2")
            }));
            // DMF_103 SPELL 7: EX1_384 with 10
            cards.Add("DMF_103", new CardDef(new Power
            {
                PowerTask = new EnqueueTask(10, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1), true)
            }));
            // DMF_110 MINION 4/4/3: BRM_005 as a Battlecry (no spell damage)
            cards.Add("DMF_110", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.ALLMINIONS),
                    new FilterStackTask(SelfCondition.IsNotRace(Race.DEMON)),
                    new DamageTask(2, EntityType.STACK))
            }));
            // DMF_119 SPELL 1: TRL_245's DiscardLowestCostCard, then CFM_614 with DMF_119e
            cards.Add("DMF_119", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    ComplexTask.DiscardLowestCostCard,
                    new AddEnchantmentTask("DMF_119e", EntityType.MINIONS))
            }));
            // DMF_119e ENCHANTMENT: auto enchant from its text
            cards.Add("DMF_119e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("DMF_119e")
            }));
            // DMF_122 MINION 1/1/1: legacy BOT_402 (Discover a Secret)
            cards.Add("DMF_122", Legacy(cards, "BOT_402"));
            // DMF_189 MINION 2/1/2: CFM_853 with DMF_189e
            cards.Add("DMF_189", new CardDef(new Power
            {
                PowerTask = ComplexTask.BuffRandomMinion(EntityType.HAND, "DMF_189e")
            }));
            // DMF_189e ENCHANTMENT: auto enchant from its text
            cards.Add("DMF_189e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("DMF_189e")
            }));
            // DMF_191 MINION 2/3/2: EX1_626's SilenceTask on ALLMINIONS, as a Deathrattle, without the draw
            cards.Add("DMF_191", new CardDef(new Power
            {
                DeathrattleTask = new SilenceTask(EntityType.ALLMINIONS)
            }));
            // DMF_195 SPELL 2: legacy KAR_057 (Discover a spell, heal the hero by its Cost)
            cards.Add("DMF_195", Legacy(cards, "KAR_057"));
            // DMF_227 WEAPON 3/3/2: BT_814's Outcast gate (OutcastRules.PlayedFromEdge) then CS2_012's ENEMIES damage with 1, not spell
            // damage
            cards.Add("DMF_227", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, new SelfCondition(p => OutcastRules.PlayedFromEdge(p))),
                    new FlagTask(true, new DamageTask(1, EntityType.ENEMIES)))
            }));
            // DMF_519 MINION 1/2/1: ICC_910 on a minion
            cards.Add("DMF_519", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_FOR_COMBO, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                ComboTask = ComplexTask.Create(
                    new GetGameTagControllerTask(GameTag.NUM_CARDS_PLAYED_THIS_TURN),
                    new MathSubstractionTask(1),
                    new DamageNumberTask(EntityType.TARGET))
            }));
            // DMF_522 SPELL 2: UNG_025 with 5 on ALLMINIONS
            cards.Add("DMF_522", new CardDef(new Power
            {
                PowerTask = SplitHits.Inline(5, ComplexTask.DamageRandomTargets(1, EntityType.ALLMINIONS, 1), deathProcessing: false, spellDmg: true)
            }));
            // DMF_530 SPELL 3: CFM_752 with DMF_530e
            cards.Add("DMF_530", new CardDef(new Power
            {
                PowerTask = ComplexTask.BuffRandomMinion(EntityType.HAND, "DMF_530e", SelfCondition.HasTaunt)
            }));
            // DMF_530e ENCHANTMENT: auto enchant from its text
            cards.Add("DMF_530e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("DMF_530e")
            }));
            // DMF_531 MINION 2/3/2: CFM_853 with DMF_531e
            cards.Add("DMF_531", new CardDef(new Power
            {
                PowerTask = ComplexTask.BuffRandomMinion(EntityType.HAND, "DMF_531e")
            }));
            // DMF_531e ENCHANTMENT: auto enchant from its text
            cards.Add("DMF_531e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("DMF_531e")
            }));
            // DMF_532 MINION 4/4/5: ICC_088 (no power); Taunt and every minion type from the row
            cards.Add("DMF_532", new CardDef());
            // DMF_702 SPELL 3: TIME_218 (StaticShock) with 3 and DMF_702e
            cards.Add("DMF_702", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new AddEnchantmentTask("DMF_702e", EntityType.HERO))
            }));
            // DMF_702e ENCHANTMENT: TIME_218e (StaticShock.ConfigureBuff) with 3
            cards.Add("DMF_702e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true }
            }));
            // DMF_704 MINION 2/2/2: legacy LOOT_033 (draw a weapon)
            cards.Add("DMF_704", Legacy(cards, "LOOT_033"));
            // DMF_732 SPELL 8: CORE_WON_337 (IronforgePortal) with 8, as legacy tasks: ArmorTask, then GVG_096's RandomMinionTask(COST) and
            // SummonTask
            cards.Add("DMF_732", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ArmorTask(8),
                    new RandomMinionTask(GameTag.COST, 8),
                    new SummonTask())
            }));
            // YOP_002 MINION 4/5/6: legacy OG_034 (attacks only after the hero attacked this turn)
            cards.Add("YOP_002", Legacy(cards, "OG_034"));
            // YOP_022 MINION 5/4/4: ICC_705 with YOP_022e; Overload from the row
            cards.Add("YOP_022", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("YOP_022e", EntityType.TARGET)
            }));
            // YOP_022e ENCHANTMENT: auto enchant from its text
            cards.Add("YOP_022e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("YOP_022e")
            }));
            // YOP_026 SPELL 5: BOT_420 with DMF_061t2, then CFM_614 with YOP_026e
            cards.Add("YOP_026", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_NUM_MINION_SLOTS, 1 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new SummonTask("DMF_061t2", 2),
                    new AddEnchantmentTask("YOP_026e", EntityType.MINIONS))
            }));
            // YOP_026e ENCHANTMENT: auto enchant from its text
            cards.Add("YOP_026e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("YOP_026e")
            }));
            // DMF_061t2 MINION 1/2/2: no text (EX1_158t)
            cards.Add("DMF_061t2", new CardDef());
            // YOP_027 SPELL 2: EX1_537 with 1 and 2
            cards.Add("YOP_027", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(1, EntityType.TARGET, true),
                    new IncludeAdjacentTask(EntityType.TARGET),
                    new DamageTask(2, EntityType.STACK, true))
            }));
            // YOP_030 MINION 2/2/3: AT_085 with ReduceCost(1)
            cards.Add("YOP_030", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HEROPOWER, Effects.ReduceCost(1))
            }));
            // YOP_033 SPELL 3: CS2_077's DrawTask with 3, then LOOT_014's DamageTask on the own HERO with 3, spell damage
            cards.Add("YOP_033", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DrawTask(count: 3),
                    new DamageTask(3, EntityType.HERO, true))
            }));
        }
    }
}
