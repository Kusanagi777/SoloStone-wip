using System.Collections.Generic;
using System.Linq;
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
    /// Cards wave 2, batch B5 (CardSets.Client.AddedCards.Wave2), part 2: United in Stormwind and its mini-set. Each card is written
    /// from a template the engine already plays, with only the card's own numbers, targets and enchantment rows changed; a card whose
    /// script is exactly another card's takes that card's definition through <see cref="Wave2ClassicACardsGen.Legacy"/>. Discover and
    /// random generation use the legacy tasks (DiscoverTask, RandomMinionTask), which need no offline pool declaration and apply the
    /// run generation filter. The enchantments are rows of the wave (AddedCards.Wave2Support). The hidden Core copies of this part's
    /// cards (CORE_SW_030, CORE_SW_094, CORE_SW_107, CORE_SW_441) are reprint rows: Reprints.ApplyAdded gives each its original's
    /// behaviour, so none has a definition here.
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2StormwindCardsGen
    {
        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // DED_521 MINION 8/9/8: GVG_090 with 12
            cards.Add("DED_521", new CardDef(new Power
            {
                PowerTask = new EnqueueTask(12, ComplexTask.DamageRandomTargets(1, EntityType.ALL_NOSOURCE, 1))
            }));
            // SW_006 MINION 4/3/3: GVG_096 with 3
            cards.Add("SW_006", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new RandomMinionTask(GameTag.COST, 3),
                    new SummonTask(SummonSide.DEATHRATTLE))
            }));
            // SW_030 MINION 3/2/4: EX1_575 with ArmorTask(3)
            cards.Add("SW_030", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new ArmorTask(3)
                }
            }));
            // SW_040 SPELL 2: EDR_255 (RenewingFlames) with 2
            cards.Add("SW_040", new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, stack) =>
                {
                    var ctx = new EffectContext(g, c.Id, s.Id);
                    for (int i = 0; i < 2; i++)
                    {
                        var enemies = c.Opponent.BoardZone.Interactable.Where(m => !m.Untouchable).Cast<ICharacter>()
                            .Append(c.Opponent.Hero).Where(e => !e.IsDead).ToArray();
                        if (enemies.Length == 0) break;
                        int health = enemies.Min(e => e.Health);
                        var lowest = enemies.Where(e => e.Health == health).ToArray();
                        var chosen = lowest[g.Random.Next(lowest.Length)];
                        g.OnRandomHappened(true);
                        ctx.Damage(chosen.Id, 2, true);
                    }
                })
            }));
            // SW_046 SPELL 2: CS2_025; Lifesteal and Tradeable from the row
            cards.Add("SW_046", new CardDef(new Power
            {
                PowerTask = new DamageTask(1, EntityType.OP_MINIONS, true)
            }));
            // SW_054 MINION 5/4/5: EX1_093 with SW_054e; Taunt from the row
            cards.Add("SW_054", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeAdjacentTask(EntityType.SOURCE),
                    new AddEnchantmentTask("SW_054e", EntityType.STACK))
            }));
            // SW_054e ENCHANTMENT: auto enchant from its text
            cards.Add("SW_054e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("SW_054e")
            }));
            // SW_059 MINION 2/1/2: LOE_039's DiscoverTask(MECHANICAL) with TRL_077's after-choose AddEnchantmentTask on the picked card,
            // SW_059e
            cards.Add("SW_059", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(DiscoverType.MECHANICAL, new AddEnchantmentTask("SW_059e", EntityType.TARGET))
            }));
            // SW_059e ENCHANTMENT: ULD_410e with 1
            cards.Add("SW_059e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(1))
            }));
            // SW_062 MINION 10/5/4: legacy EX1_105 (costs (1) less per other card in hand); Rush from the row
            cards.Add("SW_062", Legacy(cards, "EX1_105"));
            // SW_063 MINION 6/5/5: EX1_162 with SW_063e
            cards.Add("SW_063", new CardDef(new Power
            {
                Aura = new AdjacentAura("SW_063e")
            }));
            // SW_063e ENCHANTMENT: auto enchant from its text (Windfury)
            cards.Add("SW_063e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("SW_063e")
            }));
            // SW_067 MINION 1/1/3: AT_069 on a friendly minion, with AT_069e
            cards.Add("SW_067", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("AT_069e", EntityType.TARGET)
            }));
            // SW_071 MINION 5/4/6: BRM_024 on the own HERO, with SW_071e
            cards.Add("SW_071", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.HERO, SelfCondition.IsHealth(15, RelaSign.LEQ)),
                    new FlagTask(true, new AddEnchantmentTask("SW_071e", EntityType.SOURCE)))
            }));
            // SW_071e ENCHANTMENT: auto enchant from its text (+2/+4, Taunt)
            cards.Add("SW_071e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("SW_071e")
            }));
            // SW_086 MINION 5/4/4: CFM_610 with SW_086e; Tradeable from the row
            cards.Add("SW_086", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS),
                    new FilterStackTask(SelfCondition.IsRace(Race.DEMON)),
                    new AddEnchantmentTask("SW_086e", EntityType.STACK))
            }));
            // SW_086e ENCHANTMENT: auto enchant from its text
            cards.Add("SW_086e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("SW_086e")
            }));
            // SW_090 SPELL 1: CATA_303 (PurifyingBreath) with 2, healing the own hero 3
            cards.Add("SW_090", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, stack) =>
                {
                    if (!(t is Minion target)) return;
                    var ctx = new EffectContext(g, c.Id, s.Id, target.Id, stack);
                    ctx.Damage(target.Id, 2, spellDamage: true);
                    if (target.IsDead) ctx.Heal(c.Hero.Id, 3);
                })
            }));
            // SW_093 MINION 3/3/4: TRL_243 with SW_093e
            cards.Add("SW_093", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("SW_093e", EntityType.HERO)
            }));
            // SW_093e ENCHANTMENT: auto enchant from its text (+2 Attack this turn)
            cards.Add("SW_093e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("SW_093e")
            }));
            // SW_094 SPELL 3: AT_064's ArmorTask with 8; Tradeable from the row
            cards.Add("SW_094", new CardDef(new Power
            {
                PowerTask = new ArmorTask(8)
            }));
            // SW_107 SPELL 4: CFM_065 with 3; Tradeable from the row
            cards.Add("SW_107", new CardDef(new Power
            {
                PowerTask = new DamageTask(3, EntityType.ALLMINIONS, true)
            }));
            // SW_314 WEAPON 3/3/2: KAR_028's HERO aura (CANNOT_ATTACK_HEROES), without its extra-attack trigger; Lifesteal from the row
            cards.Add("SW_314", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HERO, new Effect(GameTag.CANNOT_ATTACK_HEROES, EffectOperator.SET, 1))
            }));
            // SW_315 MINION 3/2/2: TIME_037 (DiscipleoftheDove) as legacy tasks: DrawFromDeck of a minion, then CFM_305 with SW_315e
            cards.Add("SW_315", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion),
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(SelfCondition.IsMinion),
                    new AddEnchantmentTask("SW_315e", EntityType.STACK))
            }));
            // SW_315e ENCHANTMENT: auto enchant from its text
            cards.Add("SW_315e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("SW_315e")
            }));
            // SW_321 SPELL 3: AT_064's spell DamageTask with 3, then TRL_390 with SW_321e
            cards.Add("SW_321", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new AddEnchantmentTask("SW_321e", EntityType.HERO))
            }));
            // SW_321e ENCHANTMENT: TRL_390e2 without the one-turn end (lasts until the next Hero Power)
            cards.Add("SW_321e", new CardDef(new Power
            {
                Enchant = new Enchant(GameTag.HEROPOWER_DAMAGE, EffectOperator.ADD, 2),
                Trigger = TriggerBuilder
                    .Type(TriggerType.INSPIRE)
                    .SetTask(RemoveEnchantmentTask.Task)
                    .SetRemoveAfterTriggered()
                    .GetTrigger()
            }));
            // SW_412 SPELL 1: OG_176 with 3; Tradeable from the row
            cards.Add("SW_412", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_UNDAMAGED_TARGET, 0 } }, new Power
            {
                PowerTask = new DamageTask(3, EntityType.TARGET, true)
            }));
            // SW_437 SPELL 2: EX1_158 with SW_437e
            cards.Add("SW_437", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("SW_437e", EntityType.MINIONS)
            }));
            // SW_437e ENCHANTMENT: EX1_158e with DrawTask
            cards.Add("SW_437e", new CardDef(new Power
            {
                DeathrattleTask = new DrawTask()
            }));
            // SW_441 SPELL 1: EX1_626 without the draw; Tradeable from the row
            cards.Add("SW_441", new CardDef(new Power
            {
                PowerTask = new SilenceTask(EntityType.OP_MINIONS)
            }));
            // SW_452 SPELL 3: BT_814's Outcast gate (OutcastRules.PlayedFromEdge), then CS2_012's spell DamageTask with 5 at the edge and 3
            // elsewhere, on a minion; Lifesteal from the row
            cards.Add("SW_452", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, new SelfCondition(p => Actions.OutcastRules.PlayedFromEdge(p))),
                    new FlagTask(true, new DamageTask(5, EntityType.TARGET, true)),
                    new FlagTask(false, new DamageTask(3, EntityType.TARGET, true)))
            }));
        }
    }
}
