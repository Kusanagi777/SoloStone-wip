using System.Collections.Generic;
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
using static SabberStoneCore.CardSets.Standard.Wave2ClassicACardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 2, batch B6 (CardSets.Client.AddedCards.Wave2), part 2: Voyage to the Sunken City with its mini-set, and Galakrond's
    /// Awakening. Each card is written from a template the engine already plays, with only the card's own numbers, targets and
    /// enchantment rows changed; a card whose script is exactly another card's takes that card's definition through
    /// <see cref="Wave2ClassicACardsGen.Legacy"/>. Discover and random transformation use the legacy tasks (DiscoverTask,
    /// TransformMinionTask), which need no offline pool declaration and apply the run generation filter. The three Dormant divers
    /// get their Dormant definition from Client/Sets/Wave2Cards (EffectModules validates it there), with Pelican Diver's condition
    /// row TSC_647e, a row of the wave (AddedCards.Wave2Support) like the other enchantments.
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2SunkenCityCardsGen
    {
        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // TID_075 SPELL 3: CATA_491 (EldritchTentacles)'s waves of 1 less damage (SpellDamageRules.Amount per wave) from 3 until a
            // wave would deal 0, as CATA_491 (3, 2, 1; Spell Damage +1: 4, 3, 2, 1), each one hit (SplitHits.Inline, death processing
            // after it) of CS2_114's DamageRandomTargets on OP_MINIONS
            cards.Add("TID_075", new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, stack) =>
                {
                    for (int wave = 0; g.State != State.COMPLETE; wave++)
                    {
                        int damage = SpellDamageRules.Amount((IPlayable)s, 3 - wave);
                        if (damage <= 0) break;
                        SplitHits.Inline(g, c, s, 1, ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, damage), deathProcessing: true);
                    }
                })
            }));
            // TID_716 MINION 8/5/8: AT_064 as a Battlecry (CS2_042's REQ_TARGET_IF_AVAILABLE) with 5, no spell damage, and ArmorTask(8)
            cards.Add("TID_716", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(5, EntityType.TARGET),
                    new ArmorTask(8))
            }));
            // TSC_001 MINION 2/0/2: EX1_029 with 4
            cards.Add("TSC_001", new CardDef(new Power
            {
                DeathrattleTask = new DamageTask(4, EntityType.OP_HERO)
            }));
            // TSC_002 MINION 3/3/4: CFM_631's hero AFTER_ATTACK trigger with DamageTask(1, ENEMIES)
            cards.Add("TSC_002", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new DamageTask(1, EntityType.ENEMIES)
                }
            }));
            // TSC_007 MINION 5/6/4: empty; Dormant from Client/Sets/Wave2Cards; Rush and IMMUNE_WHILE_ATTACKING from the row
            cards.Add("TSC_007", new CardDef());
            // TSC_013 MINION 3/2/4: empty; Dormant from Client/Sets/Wave2Cards; Rush and Poisonous from the row
            cards.Add("TSC_013", new CardDef());
            // TSC_647 MINION 1/4/1: empty; Dormant from Client/Sets/Wave2Cards; Rush from the row
            cards.Add("TSC_647", new CardDef());
            // TSC_647e ENCHANTMENT: TIME_046e (the Dormant condition row, an empty power)
            cards.Add("TSC_647e", new CardDef() { Configure = card => card.Power = new Power() });
            // TSC_935 MINION 4/7/7: CAP_004 (DisguisedOperator)'s two opponent draws
            cards.Add("TSC_935", new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, stack) =>
                {
                    for (int i = 0; i < 2 && g.State != State.COMPLETE; i++) Generic.Draw(c.Opponent);
                })
            }));
            // TSC_938 MINION 3/1/5: legacy EX1_096 (Deathrattle: draw a card); Taunt from the row
            cards.Add("TSC_938", Legacy(cards, "EX1_096"));
            // TSC_952 SPELL 1: DAL_432 with HealTask(2), and its repeat (Wave2AlteracCardsGen.GhostlyRepeat)
            cards.Add("TSC_952", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new HealTask(2, EntityType.TARGET),
                    Wave2AlteracCardsGen.GhostlyRepeat())
            }));
            // TSC_960 MINION 3/2/1: legacy BOT_224 (summon a copy of itself); Rush from the row
            cards.Add("TSC_960", Legacy(cards, "BOT_224"));
            // TSC_963 MINION 1/3/1: legacy CS2_189 (1 damage); a Pirate
            cards.Add("TSC_963", Legacy(cards, "CS2_189"));
            // YOD_008 MINION 3/2/5: AT_003 with 2
            cards.Add("YOD_008", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HERO, new Effect(GameTag.HEROPOWER_DAMAGE, EffectOperator.ADD, 2))
            }));
            // YOD_016 MINION 2/1/3: legacy EX1_096 (Deathrattle: draw a card); Stealth from the row
            cards.Add("YOD_016", Legacy(cards, "EX1_096"));
            // YOD_018 SPELL 2: GIL_836's DiscoverTask(BATTLECRY) with UNG_941's after-choose enchantment, YOD_018e
            cards.Add("YOD_018", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(DiscoverType.BATTLECRY, new AddEnchantmentTask("YOD_018e", EntityType.TARGET))
            }));
            // YOD_018e ENCHANTMENT: UNG_941e
            cards.Add("YOD_018e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(2))
            }));
            // YOD_020 SPELL 2: DAL_071's TransformMinionTask with 3, on any minion
            cards.Add("YOD_020", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new TransformMinionTask(EntityType.TARGET, 3)
            }));
            // YOD_043 MINION 5/5/6: EX1_184's DivineShield on CFM_305's filtered stack (the controller's Murlocs)
            cards.Add("YOD_043", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS),
                    new FilterStackTask(SelfCondition.IsRace(Race.MURLOC)),
                    ComplexTask.DivineShield(EntityType.STACK))
            }));
        }
    }
}
