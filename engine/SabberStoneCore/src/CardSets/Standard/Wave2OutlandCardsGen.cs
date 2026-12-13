using System;
using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.EffectSystem;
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
    /// Cards wave 2, batch B3 (CardSets.Client.AddedCards.Wave2): Ashes of Outland, Demon Hunter Initiate and the Legacy cards of
    /// that year. Each card is written from a template the engine already plays, with only the card's own numbers, targets and
    /// enchantment rows changed; a card whose script is exactly another card's takes that card's definition through
    /// <see cref="Wave2ClassicACardsGen.Legacy"/> (the same objects, read before any module re-registers the other card). The
    /// enchantments and the token are rows of the wave (AddedCards.Wave2Support). The hidden Core copies of this batch's cards
    /// (CORE_BT_235, CORE_BT_271, CORE_BT_514, CORE_CS3_012, CORE_CS3_021, CORE_EX1_194, CORE_EX1_195, CORE_TOY_103) are reprint
    /// rows: Reprints.ApplyAdded gives each its original's behaviour, so none has a definition here.
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2OutlandCardsGen
    {
        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // BT_100 SPELL 3: BE_854 (AetherialKindling) as legacy tasks, RandomMinionTask(COST, 3) + SummonTask as GVG_096; Overload
            // from the row
            cards.Add("BT_100", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new RandomMinionTask(GameTag.COST, 3),
                    new SummonTask())
            }));
            // BT_101 SPELL 4: CS2_038 on MINIONS with BT_101e
            cards.Add("BT_101", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BT_101e", EntityType.MINIONS)
            }));
            // BT_101e ENCHANTMENT: CS2_038e
            cards.Add("BT_101e", new CardDef(new Power
            {
                DeathrattleTask = new CopyTask(EntityType.SOURCE, Zone.PLAY)
            }));
            // BT_124 SPELL 2: TRL_329's draw (IncludeTask DECK, a random weapon, DrawStackTask, enchant the drawn card) with BT_124e
            cards.Add("BT_124", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.DECK),
                    new FilterStackTask(SelfCondition.IsWeapon),
                    new RandomTask(1, EntityType.STACK),
                    new DrawStackTask(),
                    new AddEnchantmentTask("BT_124e", EntityType.STACK))
            }));
            // BT_124e ENCHANTMENT: EX1_409e (Attack and Durability, a weapon's)
            cards.Add("BT_124e", new CardDef(new Power
            {
                Enchant = new Enchant(
                    new Effect(GameTag.ATK, EffectOperator.ADD, 1),
                    new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1))
            }));
            // BT_131 MINION 9/5/5: NEW1_029 with BT_131e
            cards.Add("BT_131", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BT_131e", EntityType.CONTROLLER)
            }));
            // BT_131e ENCHANTMENT: NEW1_029t on the own HAND with AT_045's SetCost(1), spells only, removed at the end of this turn
            // (OG_104e)
            cards.Add("BT_131e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.SetCost(1))
                {
                    Condition = SelfCondition.IsSpell,
                    RemoveTrigger = (TriggerType.TURN_END, null)
                }
            }));
            // BT_142 MINION 1/2/1: CS2_105 with BT_142e, as a Battlecry
            cards.Add("BT_142", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BT_142e", EntityType.HERO)
            }));
            // BT_142e ENCHANTMENT: TIME_218e (StaticShock.ConfigureBuff)
            cards.Add("BT_142e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1)) { IsOneTurnEffect = true }
            }));
            // BT_160 MINION 4/3/3: DAL_710 on MINIONS_NOSOURCE with BT_160e
            cards.Add("BT_160", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BT_160e", EntityType.MINIONS_NOSOURCE)
            }));
            // BT_160e ENCHANTMENT: DAL_710e summoning BT_160t
            cards.Add("BT_160e", new CardDef(new Power
            {
                DeathrattleTask = new SummonTask("BT_160t", side: SummonSide.DEATHRATTLE)
            }));
            // BT_160t MINION 1/1/1: no text
            cards.Add("BT_160t", new CardDef());
            // BT_202 MINION 1/2/1: CFM_338's BuffRandomMinion(HAND, Beast) as CFM_336's Deathrattle, with BT_202e
            cards.Add("BT_202", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.BuffRandomMinion(EntityType.HAND, "BT_202e", SelfCondition.IsRace(Race.BEAST))
            }));
            // BT_202e ENCHANTMENT: auto enchant from its text
            cards.Add("BT_202e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("BT_202e")
            }));
            // BT_205 SPELL 4: AT_064's DamageTask(3) then CFM_334's BuffRandomMinion(HAND, Beast) with BT_205e
            cards.Add("BT_205", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    ComplexTask.BuffRandomMinion(EntityType.HAND, "BT_205e", SelfCondition.IsRace(Race.BEAST)))
            }));
            // BT_205e ENCHANTMENT: auto enchant from its text
            cards.Add("BT_205e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("BT_205e")
            }));
            // BT_212 MINION 4/5/2: LOE_019 with BT_212e; Rush from the row
            cards.Add("BT_212", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_DEATHRATTLE, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new GetGameTagTask(GameTag.ENTITY_ID, EntityType.TARGET),
                    new AddEnchantmentTask("BT_212e", EntityType.SOURCE, false, true))
            }));
            // BT_212e ENCHANTMENT: LOE_019e
            cards.Add("BT_212e", new CardDef(new Power
            {
                DeathrattleTask = ActivateCapturedDeathrattleTask.Task
            }));
            // BT_213 SPELL 2: TRL_244 with BT_213e
            cards.Add("BT_213", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.DECK),
                    new FilterStackTask(SelfCondition.IsRace(Race.BEAST)),
                    new RandomTask(1, EntityType.STACK),
                    new DrawStackTask(),
                    new AddEnchantmentTask("BT_213e", EntityType.STACK))
            }));
            // BT_213e ENCHANTMENT: auto enchant from its text
            cards.Add("BT_213e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("BT_213e")
            }));
            // BT_233 SPELL 1: AT_064 with 2 and 2, on a minion (REQ_MINION_TARGET)
            cards.Add("BT_233", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(2, EntityType.TARGET, true),
                    new ArmorTask(2))
            }));
            // BT_235 SPELL 5: CFM_065 with 4
            cards.Add("BT_235", new CardDef(new Power
            {
                PowerTask = new DamageTask(4, EntityType.ALLMINIONS, true)
            }));
            // BT_252 SPELL 1: CFM_061's HealTask with 3, then LOE_003's DiscoverTask(SPELL)
            cards.Add("BT_252", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new HealTask(3, EntityType.TARGET),
                    new DiscoverTask(DiscoverType.SPELL))
            }));
            // BT_253 SPELL 5: CATA_306 (Schism) with BT_253e, on any minion: the copy is the caster's, from a minion of either side
            cards.Add("BT_253", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("BT_253e", EntityType.TARGET),
                    new CustomTask((g, c, s, t, stack) =>
                    {
                        if (!c.BoardZone.IsFull && t is Minion minion && minion.Zone == minion.Controller.BoardZone)
                            Generic.Copy(c, s, t, Zone.PLAY, preserveBoardMinionState: true);
                    }))
            }));
            // BT_253e ENCHANTMENT: auto enchant from its text
            cards.Add("BT_253e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("BT_253e")
            }));
            // BT_257 SPELL 3: JAIL_913 (HoldThemOff) with BT_257e
            cards.Add("BT_257", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("BT_257e", EntityType.TARGET)
            }));
            // BT_257e ENCHANTMENT: JAIL_913e with 2 and 3
            cards.Add("BT_257e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3), new Effect(GameTag.LIFESTEAL, EffectOperator.SET, 1))
            }));
            // BT_262 MINION 2/1/4: AT_017 with BT_262e, and its hand glow
            cards.Add("BT_262", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsDragonInHand,
                    new AddEnchantmentTask("BT_262e", EntityType.SOURCE))
            }) { Configure = card => card.PoweredUpWhen(LegacyPoweredUpRules.HoldingDragon) });
            // BT_262e ENCHANTMENT: AT_017e with Lifesteal in place of Taunt
            cards.Add("BT_262e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.LIFESTEAL, EffectOperator.SET, 1))
            }));
            // BT_271 WEAPON 7/5/3: legacy ICC_834w (the hero's attack also hits the defender's neighbours)
            cards.Add("BT_271", Legacy(cards, "ICC_834w"));
            // BT_481 MINION 9/8/8: GVG_063's in-hand DEATH trigger (FRIENDLY) adding 1 to TAG_SCRIPT_DATA_NUM_1 (UpgradeEachTurn's
            // task); Battlecry BOT_254's EnqueueTask(2, number, RandomMinionNumberTask(COST), SummonTask) with that number, at most 10
            cards.Add("BT_481", new CardDef(new Power
            {
                PowerTask = new EnqueueTask(2,
                    ComplexTask.Create(
                        new FuncNumberTask(p => Math.Min(10, p[GameTag.TAG_SCRIPT_DATA_NUM_1])),
                        new RandomMinionNumberTask(GameTag.COST),
                        new SummonTask())),
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = ComplexTask.Create(
                        new GetGameTagTask(GameTag.TAG_SCRIPT_DATA_NUM_1, EntityType.SOURCE),
                        new MathAddTask(1),
                        new SetGameTagNumberTask(GameTag.TAG_SCRIPT_DATA_NUM_1, EntityType.SOURCE))
                }
            }));
            // BT_487 MINION 8/5/10: legacy DAL_592; Rush from the row
            cards.Add("BT_487", Legacy(cards, "DAL_592"));
            // BT_512 SPELL 8: CS2_105 with BT_512e
            cards.Add("BT_512", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BT_512e", EntityType.HERO)
            }));
            // BT_512e ENCHANTMENT: TIME_218e with 8
            cards.Add("BT_512e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(8)) { IsOneTurnEffect = true }
            }));
            // BT_514 SPELL 2: EX1_400, twice
            cards.Add("BT_514", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(1, EntityType.ALLMINIONS, true),
                    new DamageTask(1, EntityType.ALLMINIONS, true))
            }));
            // BT_714 MINION 3/4/3: legacy ICC_058
            cards.Add("BT_714", Legacy(cards, "ICC_058"));
            // BT_715 MINION 2/2/3: ICC_031 with BT_715e; Taunt from the row
            cards.Add("BT_715", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new AddEnchantmentTask("BT_715e", EntityType.SOURCE)
                }
            }));
            // BT_715e ENCHANTMENT: ICC_031e
            cards.Add("BT_715e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2))
            }));
            // BT_716 MINION 7/4/10: EX1_399 with BT_716e; Taunt from the row
            cards.Add("BT_716", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new AddEnchantmentTask("BT_716e", EntityType.SOURCE)
                }
            }));
            // BT_716e ENCHANTMENT: EX1_399e with 2
            cards.Add("BT_716e", new CardDef(new Power
            {
                Enchant = new OngoingEnchant(Effects.Attack_N(2))
            }));
            // BT_720 MINION 5/1/8: BRM_033's self enchantment, unconditional, with BT_720e; Taunt and Rush from the row
            cards.Add("BT_720", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BT_720e", EntityType.SOURCE)
            }));
            // BT_720e ENCHANTMENT: EX1_055o with 4, as an Enchant
            cards.Add("BT_720e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(4)) { IsOneTurnEffect = true }
            }));
            // BT_722 MINION 1/2/1: EX1_603's DamageTask(1) then EX1_362's Divine Shield, on any minion but itself
            cards.Add("BT_722", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_NONSELF_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(1, EntityType.TARGET),
                    ComplexTask.DivineShield(EntityType.TARGET))
            }));
            // BT_723 MINION 1/2/1: EX1_603's DamageTask(1) then BOT_067's Rush enchantment BOT_067e (no row of its own in 254477)
            cards.Add("BT_723", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_NONSELF_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(1, EntityType.TARGET),
                    new AddEnchantmentTask("BOT_067e", EntityType.TARGET))
            }));
            // BT_727 MINION 1/1/4: legacy AT_026
            cards.Add("BT_727", Legacy(cards, "AT_026"));
            // BT_729 MINION 5/3/3: TLC_901 (Fumigate) as a Battlecry, not spell damage
            cards.Add("BT_729", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, stack) =>
                {
                    if (!(t is Minion target)) return;
                    var targets = new List<int>();
                    foreach (Minion m in c.BoardZone.GetAll()) if (m == target || m.Card.SharesRaceWith(target.Card)) targets.Add(m.Id);
                    foreach (Minion m in c.Opponent.BoardZone.GetAll()) if (m == target || m.Card.SharesRaceWith(target.Card)) targets.Add(m.Id);
                    new EffectContext(g, c.Id, s.Id, stack: stack).DamageBatch(targets, 3);
                })
            }));
            // BT_732 MINION 6/6/3: EX1_082 with 6 on ALLMINIONS_NOSOURCE (BOT_104's minions only)
            cards.Add("BT_732", new CardDef(new Power
            {
                PowerTask = SplitHits.Inline(6, ComplexTask.DamageRandomTargets(1, EntityType.ALLMINIONS_NOSOURCE, 1), deathProcessing: false)
            }));
            // BT_734 MINION 8/12/12: AT_125's ZONE trigger (CANNOT_ATTACK_HEROES; the row has no such tag)
            cards.Add("BT_734", Legacy(cards, "AT_125"));
            // BT_740 SPELL 3: legacy CS2_114; Lifesteal from the row
            cards.Add("BT_740", Legacy(cards, "CS2_114"));
            // BT_814 MINION 4/5/3: CORE_BT_480 (CrimsonSigilRunner)'s Outcast gate (OutcastRules.PlayedFromEdge of the played minion) as
            // a ConditionTask on SOURCE, then BT_814e; Rush from the row
            cards.Add("BT_814", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, new SelfCondition(p => OutcastRules.PlayedFromEdge(p))),
                    new FlagTask(true, new AddEnchantmentTask("BT_814e", EntityType.SOURCE)))
            }));
            // BT_814e ENCHANTMENT: AT_057o
            cards.Add("BT_814e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("BT_814e")
            }));
            // CS3_012 MINION 4/3/5: EX1_145 with CS3_012e
            cards.Add("CS3_012", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("CS3_012e", EntityType.CONTROLLER)
            }));
            // CS3_012e ENCHANTMENT: EX1_145o; the row's TAG_ONE_TURN_EFFECT ends it with the turn
            cards.Add("CS3_012e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(3))
                {
                    Condition = SelfCondition.IsSpell,
                    RemoveTrigger = (TriggerType.CAST_SPELL, null)
                }
            }));
            // CS3_021 MINION 7/4/10: CORE_SCH_605 (LakeThresher) and GVG_113, the engine's cleave rule; Taunt from the row
            cards.Add("CS3_021", new CardDef() { Configure = card => card.Tags[CombatRules.Cleave] = 1 });
            // EX1_194 SPELL 4: OG_094 with EX1_194e
            cards.Add("EX1_194", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("EX1_194e", EntityType.TARGET)
            }));
            // EX1_194e ENCHANTMENT: OG_094e
            cards.Add("EX1_194e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("EX1_194e")
            }));
            // EX1_195 MINION 2/2/3: CORE_ULD_191 (BeamingSidekick) with EX1_195e
            cards.Add("EX1_195", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("EX1_195e", EntityType.TARGET)
            }));
            // EX1_195e ENCHANTMENT: ULD_191e (BeamingSidekick.ConfigureBuff)
            cards.Add("EX1_195e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Health_N(2))
            }));
            // TOY_103 MINION 5/3/6: legacy DAL_592; Rush from the row
            cards.Add("TOY_103", Legacy(cards, "DAL_592"));
        }
    }
}
