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
    /// Cards wave 2, batch B8 (CardSets.Client.AddedCards.Wave2), part 2: Festival of Legends with its mini-set. Each card is written
    /// from a template the engine already plays, with only the card's own numbers, targets and enchantment rows changed; a card whose
    /// script is exactly another card's takes that card's definition through <see cref="Wave2ClassicACardsGen.Legacy"/>. Discover uses
    /// the legacy DiscoverTask, which needs no offline pool declaration and applies the run generation filter. Harmonic Mood swaps
    /// with its other form at the start of each of its owner's turns in hand, as LOOT_080's spellstone changes (ChangeEntityTask).
    /// The Choose One options, the other form and the enchantments are rows of the wave (AddedCards.Wave2Support).
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2FestivalCardsGen
    {
        private static readonly Dictionary<PlayReq, int> FriendlyMinionIfAvailable = new Dictionary<PlayReq, int>()
        {
            { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
        };

        // DeathMetalKnight's HealthCostCondition, always met.
        private static bool Always(IPlayable source) => true;

        // OG_123's TURN_START trigger in hand, as LOOT_080's ChangeEntityTask into the other form.
        private static Trigger SwapsTo(string otherId) => new Trigger(TriggerType.TURN_START)
        {
            TriggerActivation = TriggerActivation.HAND,
            SingleTask = new ChangeEntityTask(otherId)
        };

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ETC_072 MINION 3/4/3: LOOT_347's split damage with 4, as EX1_134's ComboTask
            cards.Add("ETC_072", new CardDef(new Power
            {
                ComboTask = new EnqueueTask(4, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1))
            }));
            // ETC_081 MINION 1/1/3: legacy KAR_712 (your hero Immune during your turn)
            cards.Add("ETC_081", Legacy(cards, "KAR_712"));
            // ETC_086 MINION 10/6/12: ICC_021 with 3; Taunt from the row
            cards.Add("ETC_086", new CardDef(new Power
            {
                DeathrattleTask = new DamageTask(3, EntityType.OP_MINIONS)
            }));
            // ETC_105 MINION 2/0/3: CFM_754 with ETC_105e
            cards.Add("ETC_105", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.BuffRandomMinion(EntityType.HAND, "ETC_105e")
                }
            }));
            // ETC_105e ENCHANTMENT: CFM_754e (auto enchant from its text)
            cards.Add("ETC_105e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("ETC_105e")
            }));
            // ETC_326 MINION 3/3/4: SCH_237's criteria DiscoverTask (minions with RARITY Legendary), as a Battlecry
            cards.Add("ETC_326", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(CardType.MINION, tagValueCriteria: (GameTag.RARITY, RelaSign.EQ, (int)Rarity.LEGENDARY))
            }));
            // ETC_328 MINION 6/4/2: legacy ICC_812 (Deathrattle: a minion from your deck with less Attack)
            cards.Add("ETC_328", Legacy(cards, "ICC_812"));
            // ETC_379 SPELL 2: CS2_005 with ETC_379e and 4 Armor; swaps to ETC_379t
            cards.Add("ETC_379", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("ETC_379e", EntityType.HERO),
                    new ArmorTask(4)),
                Trigger = SwapsTo("ETC_379t")
            }));
            // ETC_379t SPELL 2: CS2_005 with ETC_379e2 and 2 Armor; swaps to ETC_379
            cards.Add("ETC_379t", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("ETC_379e2", EntityType.HERO),
                    new ArmorTask(2)),
                Trigger = SwapsTo("ETC_379")
            }));
            // ETC_379e ENCHANTMENT: CS2_005o with 2 (auto enchant from its text)
            cards.Add("ETC_379e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("ETC_379e")
            }));
            // ETC_379e2 ENCHANTMENT: CS2_005o with 4 (auto enchant from its text)
            cards.Add("ETC_379e2", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("ETC_379e2")
            }));
            // ETC_410 MINION 2/1/1: CS2_226's number-scaled self enchantment with ETC_410e, counting BRM_009's minions of both sides
            // that died this turn; Rush from the row
            cards.Add("ETC_410", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new FuncNumberTask(p => p.Controller.NumFriendlyMinionsThatDiedThisTurn + p.Controller.Opponent.NumFriendlyMinionsThatDiedThisTurn),
                    new AddEnchantmentTask("ETC_410e", EntityType.SOURCE, true))
            }));
            // ETC_410e ENCHANTMENT: CS2_226e (AddAttackHealthScriptTag)
            cards.Add("ETC_410e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.AddAttackHealthScriptTag
            }));
            // ETC_418 MINION 2/1/2: legacy LOOT_033 (draw a weapon)
            cards.Add("ETC_418", Legacy(cards, "LOOT_033"));
            // JAM_002 SPELL 5: TID_075's waves of 1 less damage (SpellDamageRules.Amount per wave) from 5 until a wave would deal 0, each
            // one hit (SplitHits.Inline, death processing after it) of CS2_114's DamageRandomTargets on OP_MINIONS
            cards.Add("JAM_002", new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, stack) =>
                {
                    for (int wave = 0; g.State != State.COMPLETE; wave++)
                    {
                        int damage = SpellDamageRules.Amount((IPlayable)s, 5 - wave);
                        if (damage <= 0) break;
                        SplitHits.Inline(g, c, s, 1, ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, damage), deathProcessing: true);
                    }
                })
            }));
            // JAM_005 MINION 4/3/4: OG_309's friendly Deathrattle minion target, with BOT_508's EnqueueTask(2, ActivateDeathrattleTask)
            cards.Add("JAM_005", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_DEATHRATTLE, 0 } }, new Power
            {
                PowerTask = new EnqueueTask(2, new ActivateDeathrattleTask(EntityType.TARGET))
            }));
            // JAM_006 SPELL 2: GIL_203 with JAM_006e
            cards.Add("JAM_006", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("JAM_006e", EntityType.OP_CONTROLLER)
            }));
            // JAM_006e ENCHANTMENT: GIL_203e with 5 on minions
            cards.Add("JAM_006e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(5))
                {
                    Condition = SelfCondition.IsMinion,
                    RemoveTrigger = (TriggerType.TURN_END, SelfCondition.IsOpTurn)
                }
            }));
            // JAM_013 SPELL 2: ICC_705's friendly minion enchantment (as a spell target) with JAM_013e, then EX1_533's IncludeTask
            // exclusion form for CS2_032's damage with 1 and spell damage to all other minions; Overload from the row
            cards.Add("JAM_013", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("JAM_013e", EntityType.TARGET),
                    new IncludeTask(EntityType.ALLMINIONS, new[] { EntityType.TARGET }),
                    new DamageTask(1, EntityType.STACK, true))
            }));
            // JAM_013e ENCHANTMENT: ICC_705e's shape (auto enchant from its text)
            cards.Add("JAM_013e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("JAM_013e")
            }));
            // JAM_021 MINION 2/2/1: OG_070's ComboTask on SOURCE, with ComplexTask.Poisonous; Rush from the row
            cards.Add("JAM_021", new CardDef(new Power
            {
                ComboTask = ComplexTask.Poisonous(EntityType.SOURCE)
            }));
            // JAM_027 MINION 2/2/2: Choose One between JAM_027a and JAM_027b, each a friendly minion target if available (EX1_166's
            // parent requirement)
            cards.Add("JAM_027", new CardDef(new Dictionary<PlayReq, int>(FriendlyMinionIfAvailable)));
            // JAM_027a SPELL 2: ICC_705 with JAM_027ae
            cards.Add("JAM_027a", new CardDef(new Dictionary<PlayReq, int>(FriendlyMinionIfAvailable), new Power
            {
                PowerTask = new AddEnchantmentTask("JAM_027ae", EntityType.TARGET)
            }));
            // JAM_027b SPELL 2: ICC_705 with JAM_027be
            cards.Add("JAM_027b", new CardDef(new Dictionary<PlayReq, int>(FriendlyMinionIfAvailable), new Power
            {
                PowerTask = new AddEnchantmentTask("JAM_027be", EntityType.TARGET)
            }));
            // JAM_027ae ENCHANTMENT: +2 Attack and Rush (JAIL_998e's shape)
            cards.Add("JAM_027ae", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Rush)
            }));
            // JAM_027be ENCHANTMENT: +2 Health and Lifesteal (JAIL_913e's shape)
            cards.Add("JAM_027be", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Health_N(2), Effects.Lifesteal)
            }));
            // JAM_028 MINION 5/2/2: CORE_ETC_523 (DeathMetalKnight)'s HealthCostCondition, always met
            cards.Add("JAM_028", new CardDef() { Configure = card => card.HealthCostCondition = Always });
            // JAM_034 MINION 4/4/4: GIL_203's opponent enchantment as a Battlecry, with JAM_034e; Tradeable from the row
            cards.Add("JAM_034", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("JAM_034e", EntityType.OP_CONTROLLER)
            }));
            // JAM_034e ENCHANTMENT: FP1_030e with 2
            cards.Add("JAM_034e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(2))
                {
                    Condition = SelfCondition.IsSpell,
                    RemoveTrigger = (TriggerType.TURN_END, SelfCondition.IsOpTurn)
                }
            }));
        }
    }
}
