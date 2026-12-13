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
using MenagerieMug = SabberStoneCore.CardSets.Client.Sets.MenagerieMug;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 2, batch B9 (CardSets.Client.AddedCards.Wave2), part 4: The Great Dark Beyond and Caverns of Time. Each card is
    /// written from a template the engine already plays, with only the card's own numbers, targets and enchantment rows changed.
    /// Random summons use the legacy RandomMinionTask, which needs no offline pool declaration and applies the run generation
    /// filter. The enchantments are rows of the wave (AddedCards.Wave2Support). The hidden Core copy CORE_WON_142 is a reprint row:
    /// Reprints.ApplyAdded gives it WON_142's behaviour, so it has no definition here.
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2SpaceCardsGen
    {
        // EDR_481 (MythicalRunebear)'s Attack condition, with 5.
        private static bool FiveAttack(IPlayable source) => ((Minion)source).AttackDamage >= 5;

        // BE_151 (Vaultkeeper)'s Deathrattle half: the enchantment on the minions that were beside it when it died (its PositionAnchor
        // tag keeps them).
        private static ISimpleTask BuffDeathNeighbours(string enchantment) => new CustomTask((g, c, s, t, stack) => {
            foreach (var neighbour in DeathContextRules.DeathNeighbours(s))
                Generic.AddEnchantmentBlock(g, Cards.FromId(enchantment), (IPlayable)s, neighbour);
        });

        // Two of FP1_002's summons, each GVG_096's RandomMinionTask(COST, n) and SummonTask.
        private static ISimpleTask SummonTwoRandom(int cost) => ComplexTask.Create(
            new RandomMinionTask(GameTag.COST, cost), new SummonTask(SummonSide.SPELL),
            new RandomMinionTask(GameTag.COST, cost), new SummonTask(SummonSide.SPELL));

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // GDB_320 MINION 7/5/6: BE_733 (TitanicThrasher)'s AdaptiveCostEffect (1 less per enemy minion); Taunt and Lifesteal from
            // the row
            cards.Add("GDB_320", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.Opponent.BoardZone.CountExceptUntouchables)
            }));
            // GDB_457 SPELL 2: GIL_145 with GDB_457e1; Echo from the row
            cards.Add("GDB_457", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("GDB_457e1", EntityType.TARGET)
            }));
            // GDB_457e1 ENCHANTMENT: JAIL_447e's shape with +1/+2 and Rush
            cards.Add("GDB_457e1", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2), Effects.Rush)
            }));
            // GDB_864 SPELL 1: CATA_499 (DisposableAcolytes)'s two 1-Cost summons, as GVG_096's RandomMinionTask; Overload from the row
            cards.Add("GDB_864", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_NUM_MINION_SLOTS, 1 } }, new Power
            {
                PowerTask = SummonTwoRandom(1)
            }));
            // GDB_875 MINION 1/2/1: CORE_DMF_511 (FoxyFraud) with GDB_875e
            cards.Add("GDB_875", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("GDB_875e", EntityType.CONTROLLER)
            }));
            // GDB_875e ENCHANTMENT: DMF_511e with 1, lasting until the next Combo card (its row has no one-turn tag)
            cards.Add("GDB_875e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Condition = SelfCondition.IsComboCard },
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.IsComboCard,
                    SingleTask = RemoveEnchantmentTask.Task
                }
            }));
            // GDB_877 MINION 3/2/1: BE_151's Deathrattle with GDB_877e; Rush from the row
            cards.Add("GDB_877", new CardDef(new Power
            {
                DeathrattleTask = BuffDeathNeighbours("GDB_877e")
            }) { Configure = card => card.Tags[DeathContextRules.PositionAnchor] = 1 });
            // GDB_877e ENCHANTMENT: JAIL_447e's shape with +1/+1 and Rush
            cards.Add("GDB_877e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1), Effects.Rush)
            }));
            // GDB_883 SPELL 4: EDR_461's two summons with 2 (GVG_096's RandomMinionTask), then CATA_111's refresh with 2
            cards.Add("GDB_883", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    SummonTwoRandom(2),
                    EffectContext.Task(ctx => ctx.RefreshMana(2)))
            }));
            // GDB_902 SPELL 3: JAM_013's damage to every minion but the target, with 3
            cards.Add("GDB_902", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.ALLMINIONS, new[] { EntityType.TARGET }),
                    new DamageTask(3, EntityType.STACK, true))
            }));
            // WON_052 MINION 4/3/5: EDR_481 (MythicalRunebear) with 5 Attack, and its hand glow; Taunt from the row
            cards.Add("WON_052", new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, stack) => {
                    if (FiveAttack((IPlayable)s))
                        new EffectContext(g, c.Id, s.Id, stack: stack).RunLegacy(new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT));
                })
            }) { Configure = card => card.PoweredUpWhen(FiveAttack) });
            // WON_142 MINION 5/3/3: WON_141 (MenagerieMug)'s Buff with WON_142e and 3 minions
            cards.Add("WON_142", new CardDef(new Power
            {
                PowerTask = MenagerieMug.Buff("WON_142e", 3)
            }));
            // WON_142e ENCHANTMENT: WON_141e with 2
            cards.Add("WON_142e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(2))
            }));
        }
    }
}
