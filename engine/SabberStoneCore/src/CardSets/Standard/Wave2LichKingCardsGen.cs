using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.CardSets.Client.Sets;
using SabberStoneCore.CardSets.DungeonRun;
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
    /// Cards wave 2, batch B7 (CardSets.Client.AddedCards.Wave2): March of the Lich King with its mini-set, Path of Arthas, and the
    /// hidden Core and Legacy copies of them and of older cards. Each card is written from a template the engine already plays, with
    /// only the card's own numbers, targets and enchantment rows changed; a card whose script is exactly another card's takes that
    /// card's definition through <see cref="Wave2ClassicACardsGen.Legacy"/>. Random spells use the legacy RandomCardTask, which needs
    /// no offline pool declaration and applies the run generation filter; the any-class spell Discover samples SandsOfTime's
    /// any-class spell filter as TIME_EVENT_999 does (OfflineCardPools.SampleDistinct, which applies the same filter). Scourge Tamer
    /// runs Build-A-Beast's craft (BuildABeast.Begin). The tokens and enchantments are rows of the wave (AddedCards.Wave2Support).
    /// The copies whose original plays the same (CORE_ICC_910, CORE_LOOT_051, CORE_LOOT_507, CORE_RLK_042, LEG_CS3_013,
    /// LEG_CS3_017, LEG_CS3_034, LEG_RLK_125, LEG_RLK_705) are reprint rows: Reprints.ApplyAdded gives each its
    /// original's behaviour, so none has a definition here.
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2LichKingCardsGen
    {
        // BT_814's Outcast gate (OutcastRules.PlayedFromEdge of the played card) before the task.
        private static ISimpleTask Outcast(ISimpleTask task) => ComplexTask.Create(
            new ConditionTask(EntityType.SOURCE, new SelfCondition(p => OutcastRules.PlayedFromEdge(p))),
            new FlagTask(true, task));

        // TIME_EVENT_999 (SandsOfTime)'s Discover of a spell from any class, then the chosen card into the hand (RelicOfKings) with
        // the enchantment row on it.
        private static ISimpleTask DiscoverAnyClassSpell(string key, string enchantmentId) => new DecisionBattlecryTask(key,
            new DiscoverThenContinueTask((g, c, s, stack) => OfflineCardPools.SampleDistinct(g, SandsOfTime.AnyClassSpells(), c.HeroClass,
                s.Card.AssetId), DiscoverRealRules.PrepareDiscover),
            new CustomTask((g, c, s, t, stack) =>
            {
                var chosen = stack.Playables.LastOrDefault();
                if (chosen == null) return;
                // A Shatter card (upstream 0.7.0) splits as it enters the hand; hold the split until the pick has its discount.
                using (chosen.Card.Shatter != null ? c.HandZone.DeferCardStateEntry() : null)
                {
                    Generic.AddHandPhase(c, c.SetasideZone.Remove(chosen));
                    if (chosen.Zone == c.HandZone) Generic.AddEnchantmentBlock(g, Cards.FromId(enchantmentId), (IPlayable)s, chosen);
                }
            }));

        // JAIL_200 (InfestTheScullery)'s count of the controller's hero attacks this game, from 1.
        private static int HeroAttacks(IPlayable s) => 1 + s.Game.HistoryFacts.Query.AttacksFinished()
            .Where(f => f.ControllerId == s.Controller.Id && f.AttackerType == CardType.HERO && f.ReachedCombat)
            .Select(f => f.AttackId).Distinct().Count();

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // CORE_ICC_466 MINION 4/2/3: legacy BOT_224 (a copy of this on its right); Taunt from the row
            cards.Add("CORE_ICC_466", Legacy(cards, "BOT_224"));
            // CS3_013 MINION 3/4/3: EX1_029 with 3
            cards.Add("CS3_013", new CardDef(new Power
            {
                DeathrattleTask = new DamageTask(3, EntityType.OP_HERO)
            }));
            // CS3_017 MINION 3/3/3: CORE_BT_480's Outcast gate, then CS2_005's one-turn hero enchantment with CS3_017e
            cards.Add("CS3_017", new CardDef(new Power
            {
                PowerTask = Outcast(new AddEnchantmentTask("CS3_017e", EntityType.HERO))
            }));
            // CS3_017e ENCHANTMENT: CS2_005o (auto enchant from its text)
            cards.Add("CS3_017e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("CS3_017e")
            }));
            // CS3_034 MINION 9/4/12: TRLA_140's draw of random spells from the deck until the hand is full
            // (DungeonRunShrines.DrawUntilFull)
            cards.Add("CS3_034", new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, stack) => DungeonRunShrines.DrawUntilFull(g, c, p => p.Card.Type == CardType.SPELL))
            }));
            // NX2_009 SPELL 1: CS2_026's Freeze on a minion target, then TRL_097's copy of it into the hand
            cards.Add("NX2_009", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    ComplexTask.Freeze(EntityType.TARGET),
                    new CopyTask(EntityType.TARGET, Zone.HAND))
            }));
            // NX2_012 SPELL 2: CS2_005's one-turn hero enchantment with NX2_012e, then EX1_578's damage of the hero's Attack, with spell
            // damage
            cards.Add("NX2_012", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("NX2_012e", EntityType.HERO),
                    new GetGameTagTask(GameTag.ATK, EntityType.HERO),
                    new DamageNumberTask(EntityType.TARGET, true))
            }));
            // NX2_012e ENCHANTMENT: CS2_005o (auto enchant from its text)
            cards.Add("NX2_012e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("NX2_012e")
            }));
            // NX2_024 MINION 1/2/3: CFM_667's Deathrattle with 4, no Battlecry; Rush from the row
            cards.Add("NX2_024", new CardDef(new Power
            {
                DeathrattleTask = new DamageTask(4, EntityType.HERO)
            }));
            // NX2_050 MINION 1/1/3: GIL_681 (empty; every minion type from the row)
            cards.Add("NX2_050", new CardDef());
            // RLK_029 MINION 6/4/6: LOE_046 with 4; Taunt from the row
            cards.Add("RLK_029", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new IncludeTask(EntityType.ENEMIES),
                    new RandomTask(1, EntityType.STACK),
                    new DamageTask(4, EntityType.STACK))
            }));
            // RLK_042 SPELL 0: SCH_427's MEND_041 (WizenedWildspeaker) RefreshMana with 2, its own task (sharing SCH_427's would move
            // SCH_427's snapshot key to CORE_RLK_042, which the registry visits first); its Frost rune from the row
            cards.Add("RLK_042", new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, stack) => new EffectContext(g, c.Id, s.Id, stack: stack).RefreshMana(2))
            }));
            // RLK_104 MINION 4/2/2: legacy UNG_848 (2 damage to all other minions)
            cards.Add("RLK_104", Legacy(cards, "UNG_848"));
            // RLK_119 MINION 3/3/4: CORE_EDR_002 (PoisonBreath)'s friendly Undead target, as a Battlecry; CAP_804 (SpecterSpecialist)'s
            // Reborn grant
            cards.Add("RLK_119", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.UNDEAD } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new SetGameTagTask(GameTag.REBORN, 1, EntityType.TARGET),
                    new SetGameTagTask(GameTag.HAS_BEEN_REBORN, 0, EntityType.TARGET))
            }));
            // RLK_125 SPELL 2: CS2_076 on any minion, then EX1_319's DamageTask(3, HERO), no spell damage; its Blood rune from the row
            cards.Add("RLK_125", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DestroyTask(EntityType.TARGET),
                    new DamageTask(3, EntityType.HERO))
            }));
            // RLK_207 MINION 1/2/1: CORE_BT_480's Outcast gate, then CORE_YOP_001's controller enchantment with RLK_207e; Rush from the row
            cards.Add("RLK_207", new CardDef(new Power
            {
                PowerTask = Outcast(new AddEnchantmentTask("RLK_207e", EntityType.CONTROLLER))
            }));
            // RLK_207e ENCHANTMENT: YOP_001e (IllidariStudies.ConfigureDiscount), for an Outcast card
            cards.Add("RLK_207e", Wave2ScholomanceCardsGen.NextOneDiscount(new SelfCondition(p => p.Card[GameTag.OUTCAST] > 0)));
            // RLK_512 SPELL 3: CS2_029 with 4, then EX1_145's controller enchantment with RLK_025o; its Frost rune from the row
            cards.Add("RLK_512", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(4, EntityType.TARGET, true),
                    new AddEnchantmentTask("RLK_025o", EntityType.CONTROLLER))
            }));
            // RLK_025o ENCHANTMENT: EX1_145o with 2 (gone at the end of the turn: the row's TAG_ONE_TURN_EFFECT)
            cards.Add("RLK_025o", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
                {
                    Condition = SelfCondition.IsSpell,
                    RemoveTrigger = (TriggerType.CAST_SPELL, null)
                }
            }));
            // RLK_532 MINION 3/2/5: KAR_205 with RLK_532; Taunt from the row
            cards.Add("RLK_532", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DISCARD)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new SummonTask("RLK_532")
                }
            }));
            // RLK_535 MINION 5/7/7: legacy EX1_310 (discard two random cards); Rush from the row
            cards.Add("RLK_535", Legacy(cards, "EX1_310"));
            // RLK_539 MINION 7/6/6: TRL_057 with 6; Lifesteal from the row
            cards.Add("RLK_539", new CardDef(new Power
            {
                Trigger = TriggerBuilder
                    .Type(TriggerType.TURN_END)
                    .SetTask(new DamageTask(6, EntityType.OP_HERO))
                    .GetTrigger()
            }));
            // RLK_547 MINION 2/1/3: TIME_EVENT_999's any-class spell Discover as a Battlecry, the pick with RLK_547e
            cards.Add("RLK_547", new CardDef(new Power
            {
                PowerTask = DiscoverAnyClassSpell("wave2/RLK_547/v1", "RLK_547e")
            }));
            // RLK_547e ENCHANTMENT: UNG_941e with 1
            cards.Add("RLK_547e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(1))
            }));
            // RLK_550 MINION 5/3/6: DAL_710 on the other friendly minions, with RLK_550e
            cards.Add("RLK_550", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("RLK_550e", EntityType.MINIONS_NOSOURCE)
            }));
            // RLK_550e ENCHANTMENT: DAL_710e with DAL_710's AddEnchantmentTask on MINIONS and RLK_550e2
            cards.Add("RLK_550e", new CardDef(new Power
            {
                DeathrattleTask = new AddEnchantmentTask("RLK_550e2", EntityType.MINIONS)
            }));
            // RLK_550e2 ENCHANTMENT: BRM_033e (auto enchant from its text)
            cards.Add("RLK_550e2", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("RLK_550e2")
            }));
            // RLK_551 MINION 7/3/8: BE_550 (TankRegiment)'s Deathrattle; Taunt, Lifesteal and Reborn from the row
            cards.Add("RLK_551", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 3)
            }));
            // RLK_573 SPELL 1: CFM_690's PowerTask and ComboTask with 1, the Combo drawing (EX1_154b's DrawTask)
            cards.Add("RLK_573", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = new DamageTask(1, EntityType.TARGET, true),
                ComboTask = ComplexTask.Create(
                    new DamageTask(1, EntityType.TARGET, true),
                    new DrawTask())
            }));
            // RLK_590 SPELL 9: TRL_900's fill of the free hand slots with SCH_525's legacy RandomCardTask (any class, spells), and
            // EX1_105's AdaptiveCostEffect
            cards.Add("RLK_590", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new FuncNumberTask(p => p.Controller.HandZone.FreeSpace),
                    new EnqueueNumberTask(ComplexTask.Create(
                        new RandomCardTask(CardType.SPELL, CardClass.INVALID),
                        new AddStackTo(EntityType.HAND)))),
                Aura = new AdaptiveCostEffect(p => p.Controller.HandZone.Count - 1)
            }));
            // RLK_705 SPELL 3: BOT_420 with RLK_705t; its Unholy rune from the row
            cards.Add("RLK_705", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_NUM_MINION_SLOTS, 1 } }, new Power
            {
                PowerTask = new SummonTask("RLK_705t", 2)
            }));
            // RLK_705t MINION 1/1/1: token; Reborn from the row
            cards.Add("RLK_705t", new CardDef());
            // RLK_818 SPELL 1: FIR_909 (BurstingShot) with 1
            cards.Add("RLK_818", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new RandomTask(3, EntityType.ENEMIES),
                    new DamageTask(1, EntityType.STACK, true))
            }));
            // RLK_821 MINION 1/1/2: ICC_828p (BuildABeast)'s craft as a Battlecry
            cards.Add("RLK_821", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new IncludeTask(EntityType.SOURCE), EffectContext.Task(BuildABeast.Begin))
            }));
            // RLK_825 MINION 4/3/3: JAIL_200 (InfestTheScullery)'s hero attack count from 1 (HistoryDisplay, ConsumesHistory), as
            // EX1_578's DamageNumberTask on a Battlecry target
            cards.Add("RLK_825", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new FuncNumberTask(HeroAttacks),
                    new DamageNumberTask(EntityType.TARGET))
            }) { Configure = card => card.HistoryDisplay(GameTag.TAG_SCRIPT_DATA_NUM_1, HeroAttacks) });
            // RLK_910 SPELL 3: DAL_710 with RLK_910e
            cards.Add("RLK_910", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("RLK_910e", EntityType.MINIONS)
            }));
            // RLK_910e ENCHANTMENT: DAL_710e with BE_550 (TankRegiment)'s Deathrattle
            cards.Add("RLK_910e", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 3)
            }));
            // RLK_915 MINION 3/3/3: BRM_034 (3 damage while holding a Dragon), and its hand glow
            cards.Add("RLK_915", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE_AND_DRAGON_IN_HAND, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsDragonInHand),
                    new FlagTask(true, new DamageTask(3, EntityType.TARGET)))
            }) { Configure = card => card.PoweredUpWhen(LegacyPoweredUpRules.HoldingDragon) });
            // RLK_916 MINION 4/4/4: BRM_033 with RLK_916e, and its hand glow; Rush from the row
            cards.Add("RLK_916", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsDragonInHand),
                    new FlagTask(true, new AddEnchantmentTask("RLK_916e", EntityType.SOURCE)))
            }) { Configure = card => card.PoweredUpWhen(LegacyPoweredUpRules.HoldingDragon) });
            // RLK_916e ENCHANTMENT: BRM_033e (auto enchant from its text)
            cards.Add("RLK_916e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("RLK_916e")
            }));
            // RLK_918 SPELL 2: AT_084 on a friendly minion as a spell, with RLK_918e, and CS2_005's one-turn hero enchantment with
            // RLK_918e2
            cards.Add("RLK_918", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("RLK_918e", EntityType.TARGET),
                    new AddEnchantmentTask("RLK_918e2", EntityType.HERO))
            }));
            // RLK_918e ENCHANTMENT: AT_084e (auto enchant from its text)
            cards.Add("RLK_918e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("RLK_918e")
            }));
            // RLK_918e2 ENCHANTMENT: CS2_005o's one-turn +2 Attack (the row's text has no "this turn", which the auto enchant reads)
            cards.Add("RLK_918e2", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true }
            }));
            // RLK_921 MINION 1/2/1: legacy LOOT_013 (2 damage to your hero); Divine Shield from the row
            cards.Add("RLK_921", Legacy(cards, "LOOT_013"));
            // RLK_922 SPELL 3: AT_074 with RLK_922e, EX1_371's Divine Shield, and BOT_447's DamageTask on the hero with 3 and spell
            // damage
            cards.Add("RLK_922", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("RLK_922e", EntityType.TARGET),
                    ComplexTask.DivineShield(EntityType.TARGET),
                    new DamageTask(3, EntityType.HERO, true))
            }));
            // RLK_922e ENCHANTMENT: AT_074e2 (auto enchant from its text)
            cards.Add("RLK_922e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("RLK_922e")
            }));
            // RLK_926 MINION 3/4/5: TRL_057 with 2 on HERO
            cards.Add("RLK_926", new CardDef(new Power
            {
                Trigger = TriggerBuilder
                    .Type(TriggerType.TURN_END)
                    .SetTask(new DamageTask(2, EntityType.HERO))
                    .GetTrigger()
            }));
        }
    }
}
