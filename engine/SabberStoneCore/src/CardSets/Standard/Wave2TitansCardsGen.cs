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
    /// Cards wave 2, batch B8 (CardSets.Client.AddedCards.Wave2), part 3: TITANS with its mini-set. Each card is written from a
    /// template the engine already plays, with only the card's own numbers, targets and enchantment rows changed; a card whose script
    /// is exactly another card's takes that card's definition through <see cref="Wave2ClassicACardsGen.Legacy"/>. Random generation uses
    /// the legacy RandomMinionTask, which needs no offline pool declaration and applies the run generation filter. Containment Unit
    /// magnetizes with its own enchantment row (MagneticTask's enchantment id: the row is TTN_700e1, not the card's id plus "e").
    /// Inventor's Aura is a timed Aura spell (AuraSpellRules, TTN_851's shape). The enchantments are rows of the wave
    /// (AddedCards.Wave2Support).
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2TitansCardsGen
    {
        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // TTN_080 MINION 3/3/3: CFM_617 with 4 and TTN_080e1; Rush from the row
            cards.Add("TTN_080", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.HasBoardMinion(GameTag.ATK, 4, RelaSign.GEQ)),
                    new FlagTask(true, new AddEnchantmentTask("TTN_080e1", EntityType.SOURCE)))
            }));
            // TTN_080e1 ENCHANTMENT: CFM_617e (auto enchant from its text)
            cards.Add("TTN_080e1", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("TTN_080e1")
            }));
            // TTN_456 MINION 2/2/2: GVG_099 with 2; Lifesteal from the row
            cards.Add("TTN_456", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new RandomTask(1, EntityType.OP_MINIONS),
                    new DamageTask(2, EntityType.STACK))
            }));
            // TTN_466 MINION 6/5/5: legacy CFM_756 (gain Armor equal to the damage it deals); Rush from the row
            cards.Add("TTN_466", Legacy(cards, "CFM_756"));
            // TTN_467 WEAPON 4/3/3: ULD_709's hero ATTACK trigger with 4
            cards.Add("TTN_467", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new ArmorTask(4)
                }
            }));
            // TTN_700 MINION 7/6/6: BOT_312 with TTN_700e1 (MagneticTask's enchantment id), its Deathrattle DMF_732's
            // RandomMinionTask(COST, 8) and SummonTask
            cards.Add("TTN_700", new CardDef(new Power
            {
                PowerTask = new MagneticTask("TTN_700e1"),
                DeathrattleTask = ComplexTask.Create(
                    new RandomMinionTask(GameTag.COST, 8),
                    new SummonTask(SummonSide.DEATHRATTLE))
            }));
            // TTN_700e1 ENCHANTMENT: BOT_312e (auto magnetic enchant: the source's stats) with TTN_700's Deathrattle
            cards.Add("TTN_700e1", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("TTN_700e1"),
                DeathrattleTask = ComplexTask.Create(
                    new RandomMinionTask(GameTag.COST, 8),
                    new SummonTask(SummonSide.DEATHRATTLE))
            }));
            // TTN_754 MINION 3/2/5: LOOT_161 with TTN_754e
            cards.Add("TTN_754", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new GetGameTagTask(GameTag.ENTITY_ID, EntityType.TARGET),
                    new AddEnchantmentTask("TTN_754e", EntityType.SOURCE, false, true),
                    new DestroyTask(EntityType.TARGET))
            }));
            // TTN_754e ENCHANTMENT: LOOT_161e with one copy
            cards.Add("TTN_754e", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new IncludeTask(EntityType.TARGET),
                    new FuncPlayablesTask(p =>
                        new List<IPlayable> { p[0].Game.IdEntityDic[p[0][GameTag.TAG_SCRIPT_DATA_NUM_1]] }),
                    new CopyTask(EntityType.STACK, Zone.PLAY, 1))
            }));
            // TTN_832 MINION 3/4/4: EX1_319 with 4; Rush from the row
            cards.Add("TTN_832", new CardDef(new Power
            {
                PowerTask = new DamageTask(4, EntityType.HERO)
            }));
            // TTN_835 MINION 3/3/4: DAL_602's count then DrawNumberTask, the count being the Overloaded crystals (locked and owed),
            // which BRM_011's SetControllerGameTagTask pair unlocks
            cards.Add("TTN_835", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new FuncNumberTask(p => p.Controller.OverloadLocked + p.Controller.OverloadOwed),
                    new SetControllerGameTagTask(GameTag.OVERLOAD_LOCKED, 0),
                    new SetControllerGameTagTask(GameTag.OVERLOAD_OWED, 0),
                    new DrawNumberTask())
            }));
            // TTN_854 SPELL 2: TTN_851 (ResistanceAura)'s timed Aura spell for 2 of your turns (TIME_700's clock), a HAND aura on Mechs
            // with TTN_854e
            cards.Add("TTN_854", new CardDef()
            {
                Configure = card => AuraSpellRules.Declare(card, 2, AuraSpellClock.OwnerEnd,
                    aura: new Aura(AuraType.HAND, "TTN_854e") { Condition = SelfCondition.IsRace(Race.MECHANICAL) })
            });
            // TTN_854e ENCHANTMENT: GVG_006's ReduceCost(1)
            cards.Add("TTN_854e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(1))
            }));
            // YOG_403 MINION 3/2/2: CFM_902's Battlecry and Deathrattle sides with FP1_007's SummonTask of EX1_158t (a 2/2 Treant; its row
            // names no token)
            cards.Add("YOG_403", new CardDef(new Power
            {
                PowerTask = new SummonTask("EX1_158t", SummonSide.RIGHT),
                DeathrattleTask = new SummonTask("EX1_158t", SummonSide.DEATHRATTLE)
            }));
        }
    }
}
