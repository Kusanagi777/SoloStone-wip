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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 3, chunk 4 (CardSets.Client.AddedCards.Wave3): cards that needed a rule the engine did not have, each written from
    /// the template named in its comment. The rules: an objective with an ongoing aura (ObjectiveRules.Declare's aura), a Discover of
    /// a minion from the deck (DiscoverEntitySource.DeckMinions), school-specific Spell Damage (SpellDamageRules.SchoolBonus), a cost
    /// reduction that stops at (1) (CostRules.FloorsAtOne), "Your spells have Lifesteal" (HealingRules.SpellsHaveLifesteal) and a
    /// Dormant minion that awakens after friendly Beasts die (Malorne's WON_011e). Imprisoned minions use the Dormant definition of
    /// the engine's later Dormant cards with 254477's Imprisoned condition row (BT_737e, 2 turns). Comments: id, type,
    /// cost/attack/health, the template.
    /// </summary>
    public static class Wave3Chunk4CardsGen
    {
        // Wave2FestivalCardsGen's Harmonic swap: OG_123's TURN_START trigger in hand, as LOOT_080's ChangeEntityTask into the other form.
        private static Trigger SwapsTo(string otherId) => new Trigger(TriggerType.TURN_START)
        {
            TriggerActivation = TriggerActivation.HAND,
            SingleTask = new ChangeEntityTask(otherId)
        };

        private static Dictionary<PlayReq, int> TargetToPlay() => new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } };

        // Malorne's slumber: the Dormant condition row counts friendly Beast deaths on its display (TAG_SCRIPT_DATA_NUM_1 and 451,
        // which DormantRules.Make publishes as 2) and awakens its minion at 0.
        private const string MalorneSlumber = "WON_011e";
        private const GameTag SlumberCount = (GameTag)451;

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // AV_400 SPELL 5: an objective for 3 of your turns (ObjectiveRules, the clock of DINO_405's) with the "Deathrattles trigger
            // twice" controller aura (EncounterRules.DeathrattlesTwice: EXTRA_DEATHRATTLES_BASE, twice however many sources)
            cards.Add("AV_400", new CardDef
            {
                Configure = card => ObjectiveRules.Declare(card, 3, null, ownerEnd: true,
                    aura: new Aura(AuraType.CONTROLLER, new Effect(GameTag.EXTRA_DEATHRATTLES_BASE, EffectOperator.ADD, 1)))
            });
            // AV_661 SPELL 2: the same objective with TTN_854's board aura of AV_661e2 (+1 Attack)
            cards.Add("AV_661", new CardDef
            {
                Configure = card => ObjectiveRules.Declare(card, 3, null, ownerEnd: true, aura: new Aura(AuraType.BOARD, "AV_661e2"))
            });
            // AV_661e2 ENCHANTMENT: +1 Attack
            cards.Add("AV_661e2", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1))
            }));
            // BAR_048 MINION 4/5/4: Nature Spell Damage +3 from the row (SPELLPOWER_NATURE, SpellDamageRules.SchoolBonus)
            cards.Add("BAR_048", new CardDef());
            // BT_258 MINION 1/2/5: TIME_046 (CyborgPatriarch)'s Dormant definition with 2 turns and BT_737e; Taunt from the row
            cards.Add("BT_258", new CardDef { Configure = card => card.Dormant = new DormantDefinition(2, "BT_737e") });
            // BT_737e ENCHANTMENT: TIME_046e (the Dormant condition row "Imprisoned", 451 = 2, an empty power)
            cards.Add("BT_737e", new CardDef { Configure = card => card.Power = new Power() });
            // CORE_UNG_034 MINION 2/2/3: UNG_034's hand aura on spells, a reduction that stops at (1) (CostRules.FloorsAtOne)
            cards.Add("CORE_UNG_034", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, new Effect(GameTag.COST, EffectOperator.SUB, 1))
                {
                    Condition = SelfCondition.IsSpell
                }
            }));
            // DEEP_026 SPELL 3: TIME_701 (Waveshaping)'s Discover of a card from the deck, drawn, limited to minions; then CS2_089's
            // HealTask on the hero for the drawn minion's Cost
            cards.Add("DEEP_026", new CardDef(new Power
            {
                PowerTask = new DecisionSpellTask("wave3/DEEP_026/v1",
                    new DiscoverThenContinueTask(DiscoverEntitySource.DeckMinions, DiscoverEntityAction.Draw),
                    new CustomTask((g, c, s, t, stack) =>
                    {
                        var chosen = stack.Playables?.LastOrDefault();
                        if (chosen == null) return;
                        new HealTask(chosen.Cost, EntityType.HERO).Process(g, c, s, t, stack);
                    }))
            }));
            // ETC_717 SPELL 2: CS2_008's spell damage with 1, then BAR_061's weapon enchantment ETC_717e; swaps to ETC_717t
            cards.Add("ETC_717", new CardDef(TargetToPlay(), new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(1, EntityType.TARGET, true),
                    new AddEnchantmentTask("ETC_717e", EntityType.WEAPON)),
                Trigger = SwapsTo("ETC_717t")
            }));
            // ETC_717t SPELL 2: the same with 3 damage and ETC_717te; swaps to ETC_717
            cards.Add("ETC_717t", new CardDef(TargetToPlay(), new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new AddEnchantmentTask("ETC_717te", EntityType.WEAPON)),
                Trigger = SwapsTo("ETC_717")
            }));
            // ETC_717e ENCHANTMENT: +3 Attack
            cards.Add("ETC_717e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) }));
            // ETC_717te ENCHANTMENT: +1 Attack
            cards.Add("ETC_717te", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // JAM_020 MINION 3/2/1: CS3_022 (FogsailFreebooter)'s conditional target (a minion, only while the card is at an edge of
            // the hand: OutcastRules.AtEdge), BT_814's Outcast gate, then EX1_049's ReturnHandTask
            cards.Add("JAM_020", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
                new Power
                {
                    PowerTask = ComplexTask.Create(
                        new ConditionTask(EntityType.SOURCE, new SelfCondition(p => OutcastRules.PlayedFromEdge(p))),
                        new FlagTask(true, new ReturnHandTask(EntityType.TARGET)))
                })
            {
                Configure = card => card.SourceTargetingPredicate = (source, _) => OutcastRules.AtEdge(source)
            });
            // WON_011 MINION 7/9/7: Deathrattle: SummonTask of itself, then DormantRules.Make with MalorneSlumber (awakened by its trigger)
            cards.Add("WON_011", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new SummonTask("WON_011", SummonSide.DEATHRATTLE, addToStack: true),
                    new CustomTask((g, c, s, t, stack) =>
                    {
                        foreach (var minion in stack.Playables.OfType<Minion>().ToArray())
                        {
                            if (minion.Zone != c.BoardZone || !DormantRules.Make(minion, null, MalorneSlumber, minion)) continue;
                            var slumber = minion.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == MalorneSlumber);
                            if (slumber != null && slumber.ActivatedTrigger == null) slumber.Card.Power.Trigger.Activate(slumber);
                        }
                    }))
            }));
            // WON_011e ENCHANTMENT: EX1_531's friendly Beast death trigger, counting down the slumber
            cards.Add(MalorneSlumber, new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.IsRace(Race.BEAST),
                    SingleTask = new CustomTask((g, c, s, t, stack) =>
                    {
                        if (!(s is Enchantment slumber) || !(slumber.Target is Minion malorne) || !malorne.IsDormant
                            || malorne.Zone != malorne.Controller.BoardZone) return;
                        int left = Math.Max(0, slumber[GameTag.TAG_SCRIPT_DATA_NUM_1] - 1);
                        slumber[GameTag.TAG_SCRIPT_DATA_NUM_1] = left;
                        slumber[SlumberCount] = left;
                        if (left == 0) DormantRules.Awaken(malorne);
                    })
                }
            }));
            // WON_316 MINION 5/3/7: AT_028's Combo with +4 Attack (CS2_073e2, the same effect: AT_028e still gives the engine's +3)
            cards.Add("WON_316", new CardDef(new Power
            {
                ComboTask = new AddEnchantmentTask("CS2_073e2", EntityType.SOURCE)
            }));
            // WON_336 MINION 5/4/6: Spell Damage +1 from the row; "Your spells have Lifesteal" (HealingRules.SpellsHaveLifesteal)
            cards.Add("WON_336", new CardDef());
            // YOG_082 SPELL 3: CS2_008's spell damage with 3, then BOT_531's CONTROLLER enchantment YOG_082e
            cards.Add("YOG_082", new CardDef(TargetToPlay(), new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new AddEnchantmentTask("YOG_082e", EntityType.CONTROLLER))
            }));
            // YOG_082e ENCHANTMENT: BOT_531e (Spell Damage +2) until the owner's next spell (not this turn only): removed after a
            // friendly spell other than the one that gave it is cast
            cards.Add("YOG_082e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 2)),
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, stack) =>
                    {
                        if (s is Enchantment embrace && t != null && embrace.Creator?.Id != t.Id) embrace.Remove();
                    })
                }
            }));
            // YOP_021 MINION 2/2/3: BT_258's Dormant definition; Spell Damage +2 from the row
            cards.Add("YOP_021", new CardDef { Configure = card => card.Dormant = new DormantDefinition(2, "BT_737e") });
        }
    }
}
