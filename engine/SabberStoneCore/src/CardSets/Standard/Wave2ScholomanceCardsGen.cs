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
    /// Cards wave 2, batch B4 (CardSets.Client.AddedCards.Wave2), part 1: Scholomance Academy. Each card is written from a template
    /// the engine already plays, with only the card's own numbers, targets and enchantment rows changed; a card whose script is
    /// exactly another card's takes that card's definition through <see cref="Wave2ClassicACardsGen.Legacy"/>. Discover and random
    /// generation use the legacy tasks (DiscoverTask, RandomMinionTask, RandomRaceMinionOfCostTask, RandomCardTask), which need no
    /// offline pool declaration and apply the run generation filter. The enchantments and the token are rows of the wave
    /// (AddedCards.Wave2Support). The hidden Core copies of this part's cards (CORE_SCH_158, CORE_SCH_312) are reprint rows:
    /// Reprints.ApplyAdded gives each its original's behaviour, so neither has a definition here.
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2ScholomanceCardsGen
    {
        // CORE_YOP_001 (IllidariStudies.ConfigureDiscount): a controller enchantment whose HAND aura makes the matching cards cost
        // (1) less until a friendly matching card is played.
        internal static CardDef NextOneDiscount(SelfCondition matching) => new CardDef(new Power
        {
            Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Condition = matching },
            Trigger = new Trigger(TriggerType.PLAY_CARD)
            {
                TriggerSource = TriggerSource.FRIENDLY,
                Condition = matching,
                SingleTask = RemoveEnchantmentTask.Task
            }
        });

        // EDR_847 (DreamboundDisciple)'s grant: the next Hero Power costs (0), held by the enchantment row.
        private static ISimpleTask NextHeroPowerFree(string enchantmentId) => new CustomTask((g, c, s, t, stack) =>
        {
            var actor = Enchantment.GetInstance(c, (IPlayable)s, c, Cards.FromId(enchantmentId));
            CostRules.AddNextHeroPowerRule(c, setCost: 0, enchantmentId: actor.Id);
        });

        private static readonly SelfCondition SpellDamageMinion = new SelfCondition(p => p is Minion minion && minion.SpellPower > 0);

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // SCH_133 MINION 1/1/1: legacy BOT_224 (a copy of this on its right)
            cards.Add("SCH_133", Legacy(cards, "BOT_224"));
            // SCH_138 SPELL 5: TIME_043 (PMMInfinitizer) on any minion, as a spell, with SCH_138e and SCH_138e2
            cards.Add("SCH_138", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("SCH_138e", EntityType.TARGET),
                    new AddEnchantmentTask("SCH_138e2", EntityType.TARGET))
            }));
            // SCH_138e ENCHANTMENT: auto enchant from its text
            cards.Add("SCH_138e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("SCH_138e")
            }));
            // SCH_138e2 ENCHANTMENT: TIME_043e2 (PMMInfinitizer.ConfigurePacified); the row's TAG_ONE_TURN_EFFECT
            cards.Add("SCH_138e2", new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(GameTag.CANNOT_ATTACK_HEROES, EffectOperator.SET, 1)) { IsOneTurnEffect = true }
            }));
            // SCH_158 SPELL 1: CORE_YOP_001 (IllidariStudies) as legacy tasks, DiscoverTask(DEMON) then SCH_158e on the controller
            cards.Add("SCH_158", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DiscoverTask(DiscoverType.DEMON),
                    new AddEnchantmentTask("SCH_158e", EntityType.CONTROLLER))
            }));
            // SCH_158e ENCHANTMENT: YOP_001e for a Demon
            cards.Add("SCH_158e", NextOneDiscount(SelfCondition.IsRace(Race.DEMON)));
            // SCH_233 SPELL 1: CORE_YOP_001 as legacy tasks, DiscoverTask(DRAGON) then SCH_233e
            cards.Add("SCH_233", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DiscoverTask(DiscoverType.DRAGON),
                    new AddEnchantmentTask("SCH_233e", EntityType.CONTROLLER))
            }));
            // SCH_233e ENCHANTMENT: YOP_001e for a Dragon
            cards.Add("SCH_233e", NextOneDiscount(SelfCondition.IsRace(Race.DRAGON)));
            // SCH_237 SPELL 1: CORE_YOP_001 as legacy tasks, DAL_608's criteria DiscoverTask (minions with RUSH) then SCH_237e
            cards.Add("SCH_237", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DiscoverTask(CardType.MINION, tagValueCriteria: (GameTag.RUSH, RelaSign.GEQ, 1)),
                    new AddEnchantmentTask("SCH_237e", EntityType.CONTROLLER))
            }));
            // SCH_237e ENCHANTMENT: YOP_001e for a Rush minion
            cards.Add("SCH_237e", NextOneDiscount(SelfCondition.HasRush));
            // SCH_244 MINION 5/4/5: GVG_096's Deathrattle with DAL_774's RandomRaceMinionOfCostTask(3, BEAST); Taunt from the row
            cards.Add("SCH_244", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new RandomRaceMinionOfCostTask(3, Race.BEAST),
                    new SummonTask(SummonSide.DEATHRATTLE))
            }));
            // SCH_245 MINION 5/4/4: legacy LOE_003 (Discover a spell); Spell Damage from the row
            cards.Add("SCH_245", Legacy(cards, "LOE_003"));
            // SCH_270 SPELL 1: CORE_YOP_001 as legacy tasks, the criteria DiscoverTask (minions with SPELLPOWER) then SCH_270e
            cards.Add("SCH_270", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DiscoverTask(CardType.MINION, tagValueCriteria: (GameTag.SPELLPOWER, RelaSign.GEQ, 1)),
                    new AddEnchantmentTask("SCH_270e", EntityType.CONTROLLER))
            }));
            // SCH_270e ENCHANTMENT: YOP_001e for a Spell Damage minion
            cards.Add("SCH_270e", NextOneDiscount(SpellDamageMinion));
            // SCH_300 SPELL 1: CORE_YOP_001 as legacy tasks, DiscoverTask(DEATHRATTLE_MINIONS) then SCH_300e
            cards.Add("SCH_300", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DiscoverTask(DiscoverType.DEATHRATTLE_MINIONS),
                    new AddEnchantmentTask("SCH_300e", EntityType.CONTROLLER))
            }));
            // SCH_300e ENCHANTMENT: YOP_001e for a Deathrattle minion
            cards.Add("SCH_300e", NextOneDiscount(SelfCondition.IsDeathrattleMinion));
            // SCH_301 WEAPON 2/1/3: CFM_631's AFTER_ATTACK (HERO) trigger with SCH_301e on the controller
            cards.Add("SCH_301", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new AddEnchantmentTask("SCH_301e", EntityType.CONTROLLER)
                }
            }));
            // SCH_301e ENCHANTMENT: BOT_531e's controller Spell Damage aura with 1, ended at the end of the turn (and by the row's
            // TAG_ONE_TURN_EFFECT), not by a spell
            cards.Add("SCH_301e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1))
                {
                    RemoveTrigger = (TriggerType.TURN_END, null)
                }
            }));
            // SCH_312 MINION 1/1/1: EDR_847 (DreamboundDisciple)'s grant with SCH_312e, as a Battlecry only
            cards.Add("SCH_312", new CardDef(new Power
            {
                PowerTask = NextHeroPowerFree("SCH_312e")
            }));
            // SCH_312e ENCHANTMENT: EDR_847e (holds the rule)
            cards.Add("SCH_312e", new CardDef() { Configure = card => card.Power = new Power() });
            // SCH_333 SPELL 1: CORE_YOP_001 as legacy tasks, DiscoverTask(SPELL) then SCH_333e
            cards.Add("SCH_333", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DiscoverTask(DiscoverType.SPELL),
                    new AddEnchantmentTask("SCH_333e", EntityType.CONTROLLER))
            }));
            // SCH_333e ENCHANTMENT: YOP_001e for a spell
            cards.Add("SCH_333e", NextOneDiscount(SelfCondition.IsSpell));
            // SCH_350 MINION 1/1/2: CFM_693's Combo slot with DAL_163's class DiscoverTask (Mage spells)
            cards.Add("SCH_350", new CardDef(new Power
            {
                ComboTask = new DiscoverTask(CardType.SPELL, CardClass.MAGE)
            }));
            // SCH_427 SPELL 0: MEND_041 (WizenedWildspeaker)'s RefreshMana with 2, unconditional; Overload from the row
            cards.Add("SCH_427", new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, stack) => new EffectContext(g, c.Id, s.Id, stack: stack).RefreshMana(2))
            }));
            // SCH_525 SPELL 2: BOT_084 with RandomCardTask(MINION, TAUNT)
            cards.Add("SCH_525", new CardDef(new Power
            {
                PowerTask = new EnqueueTask(2,
                    ComplexTask.Create(
                        new RandomCardTask(CardType.MINION, CardClass.INVALID, gameTagFilter: new[] { GameTag.TAUNT }),
                        new AddStackTo(EntityType.HAND)))
            }));
            // SCH_526 MINION 3/3/2: EX1_619 on ALLMINIONS_NOSOURCE with SCH_526e; ICC_064's Deathrattle
            cards.Add("SCH_526", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("SCH_526e", EntityType.ALLMINIONS_NOSOURCE),
                DeathrattleTask = new DamageTask(1, EntityType.ALLMINIONS)
            }));
            // SCH_526e ENCHANTMENT: EX1_619e
            cards.Add("SCH_526e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.SetMaxHealth(1))
            }));
            // SCH_535 SPELL 8: CFM_065 with 3; Lifesteal from the row
            cards.Add("SCH_535", new CardDef(new Power
            {
                PowerTask = new DamageTask(3, EntityType.ALLMINIONS, true)
            }));
            // SCH_623 SPELL 5: NEW1_022's AdaptiveCostEffect (the weapon's Attack) and CS2_077's DrawTask with 2
            cards.Add("SCH_623", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.Hero.Weapon?.AttackDamage ?? 0),
                PowerTask = new DrawTask(count: 2)
            }));
            // SCH_705 MINION 4/5/4: BT_814's Outcast gate (OutcastRules.PlayedFromEdge) then GIL_682's SummonTask with SCH_705t
            cards.Add("SCH_705", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, new SelfCondition(p => OutcastRules.PlayedFromEdge(p))),
                    new FlagTask(true, new SummonTask("SCH_705t", 2)))
            }));
            // SCH_705t MINION 1/1/1: no text
            cards.Add("SCH_705t", new CardDef());
            // SCH_711 MINION 8/8/8: GVG_096 with 7
            cards.Add("SCH_711", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new RandomMinionTask(GameTag.COST, 7),
                    new SummonTask(SummonSide.DEATHRATTLE))
            }));
        }
    }
}
