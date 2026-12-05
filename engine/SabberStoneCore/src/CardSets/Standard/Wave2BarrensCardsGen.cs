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
using static SabberStoneCore.CardSets.Standard.Wave2ClassicACardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 2, batch B5 (CardSets.Client.AddedCards.Wave2), part 1: Forged in the Barrens and its mini-set. Each card is written
    /// from a template the engine already plays, with only the card's own numbers, targets and enchantment rows changed; a card whose
    /// script is exactly another card's takes that card's definition through <see cref="Wave2ClassicACardsGen.Legacy"/>. Discover uses
    /// the legacy task, which needs no offline pool declaration and applies the run generation filter. The enchantments and the token
    /// are rows of the wave (AddedCards.Wave2Support). The hidden Core copy of this part's card (CORE_BAR_535) is a reprint row:
    /// Reprints.ApplyAdded gives it its original's behaviour, so it has no definition here.
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2BarrensCardsGen
    {
        // SCH_609 (SurvivalOfTheFittest)'s task: the enchantment row on every minion in the controller's hand, deck and board.
        private static ISimpleTask EnchantMinionsEverywhere(string enchantmentId) => new CustomTask((g, c, s, t, stack) =>
        {
            foreach (var minion in c.HandZone.Concat(c.DeckZone).Concat(c.BoardZone.GetAll()).OfType<Minion>().ToArray())
                Generic.AddEnchantmentBlock(g, Cards.FromId(enchantmentId), (IPlayable)s, minion);
        });

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // BAR_026 MINION 3/2/4: legacy GIL_667 (Deathrattle: heal the own hero 4); Taunt from the row
            cards.Add("BAR_026", Legacy(cards, "GIL_667"));
            // BAR_027 MINION 4/5/7: CFM_667's Deathrattle (DamageTask 5 on the own HERO), without its Battlecry
            cards.Add("BAR_027", new CardDef(new Power
            {
                DeathrattleTask = new DamageTask(5, EntityType.HERO)
            }));
            // BAR_032 SPELL 4: LeylineRepeatTask's excess burst (Generic.DamageCharFunc on the target with spell damage, the excess over its
            // Health to the enemy hero without it) with 6 on a chosen minion
            cards.Add("BAR_032", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, stack) =>
                {
                    if (!(t is Minion minion) || minion.Zone != minion.Controller.BoardZone) return;
                    int health = minion.Health;
                    int dealt = Generic.DamageCharFunc((IPlayable)s, minion, 6, true);
                    int excess = Math.Max(0, dealt - health);
                    if (excess > 0) Generic.DamageCharFunc((IPlayable)s, c.Opponent.Hero, excess, false);
                })
            }));
            // BAR_045 MINION 3/2/5: UNG_070 with BAR_045e
            cards.Add("BAR_045", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.ElementalPlayedLastTurn),
                    new FlagTask(true, new AddEnchantmentTask("BAR_045e", EntityType.SOURCE)))
            }));
            // BAR_045e ENCHANTMENT: auto enchant from its text (Rush, Windfury)
            cards.Add("BAR_045e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("BAR_045e")
            }));
            // BAR_061 MINION 3/4/3: GVG_023 with BAR_061e
            cards.Add("BAR_061", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BAR_061e", EntityType.WEAPON)
            }));
            // BAR_061e ENCHANTMENT: GVG_023a
            cards.Add("BAR_061e", new CardDef(new Power
            {
                Enchant = new Enchant(GameTag.ATK, EffectOperator.ADD, 1)
            }));
            // BAR_064 MINION 2/1/3: BOT_531 with BAR_064e
            cards.Add("BAR_064", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BAR_064e", EntityType.CONTROLLER)
            }));
            // BAR_064e ENCHANTMENT: BOT_531e (Spell Damage +2 until the next spell or the end of the turn)
            cards.Add("BAR_064e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 2))
                {
                    RemoveTrigger = (TriggerType.TURN_END, null),
                },
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    SingleTask = RemoveEnchantmentTask.Task
                }
            }));
            // BAR_065 MINION 3/1/3: legacy DAL_741 (Discover a spell); Poisonous from the row
            cards.Add("BAR_065", Legacy(cards, "DAL_741"));
            // BAR_069 MINION 4/5/10: legacy BOT_448 (6 damage to itself); Taunt from the row
            cards.Add("BAR_069", Legacy(cards, "BOT_448"));
            // BAR_082 MINION 3/2/4: ICC_243 with ReduceCost(1) on every Deathrattle card (SelfCondition.IsDeathrattleCard)
            cards.Add("BAR_082", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
                {
                    Condition = SelfCondition.IsDeathrattleCard
                }
            }));
            // BAR_309 SPELL 3: AT_111 with 5
            cards.Add("BAR_309", new CardDef(new Power
            {
                PowerTask = new HealTask(5, EntityType.HEROES)
            }));
            // BAR_533 SPELL 2: CS2_027 with BAR_533t
            cards.Add("BAR_533", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_NUM_MINION_SLOTS, 1 } }, new Power
            {
                PowerTask = new SummonTask("BAR_533t", 2)
            }));
            // BAR_533t MINION 1/1/2: Taunt from the row
            cards.Add("BAR_533t", new CardDef());
            // BAR_534 SPELL 4: CFM_614 with BAR_534e
            cards.Add("BAR_534", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("BAR_534e", EntityType.MINIONS)
            }));
            // BAR_534e ENCHANTMENT: auto enchant from its text
            cards.Add("BAR_534e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("BAR_534e")
            }));
            // BAR_535 MINION 4/3/5: LOOT_413 with 5; Taunt from the row
            cards.Add("BAR_535", new CardDef(new Power
            {
                DeathrattleTask = new ArmorTask(5)
            }));
            // BAR_537 MINION 2/2/3: EDR_844 (NaralexHeraldOfTheFlights)'s restless HAND aura, with ReduceCost(2) on a Taunt minion while the
            // controller has played no Taunt minion this turn
            cards.Add("BAR_537", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
                {
                    Restless = true,
                    Condition = new SelfCondition(p => p.Card.Type == CardType.MINION && p.Card.Taunt
                        && !p.Game.HistoryFacts.Query.Plays().Any(f => f.ControllerId == p.Controller.Id && f.Turn == p.Game.Turn
                            && f.Definition.ReadDefinition() is Card played && played.Type == CardType.MINION && played.Taunt))
                }
            }) { Configure = card => card.ConsumesHistory = true });
            // BAR_745 MINION 2/2/4: legacy EX1_319 (3 damage to the own hero)
            cards.Add("BAR_745", Legacy(cards, "EX1_319"));
            // BAR_750 MINION 4/2/6: legacy OG_083 (1 damage to the enemy minions); Taunt from the row
            cards.Add("BAR_750", Legacy(cards, "OG_083"));
            // BAR_844 WEAPON 4/3/3: TRL_241's hero AFTER_ATTACK trigger on a killed defender, with DrawTask
            cards.Add("BAR_844", new CardDef(new Power
            {
                Trigger = TriggerBuilder.Type(TriggerType.AFTER_ATTACK)
                    .SetTask(new DrawTask())
                    .SetCondition(SelfCondition.IsDefenderDead)
                    .SetSource(TriggerSource.HERO)
                    .GetTrigger()
            }));
            // BAR_881 SPELL 4: EnchantMinionsEverywhere with BAR_881e
            cards.Add("BAR_881", new CardDef(new Power
            {
                PowerTask = EnchantMinionsEverywhere("BAR_881e")
            }));
            // BAR_881e ENCHANTMENT: SCH_609e with 1
            cards.Add("BAR_881e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(1))
            }));
            // BAR_910 SPELL 1: LOOT_017 with CS2_025's spell DamageTask (2 on OP_MINIONS) in place of the heal
            cards.Add("BAR_910", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DestroyTask(EntityType.TARGET),
                    new DamageTask(2, EntityType.OP_MINIONS, true))
            }));
            // WC_004 MINION 3/4/3: ULD_410's BuffRandomMinion on a Beast in hand with WC_004t, as a Deathrattle; Taunt from the row
            cards.Add("WC_004", new CardDef(new Power
            {
                InfoCardId = "WC_004t",
                DeathrattleTask = ComplexTask.BuffRandomMinion(EntityType.HAND, "WC_004t", SelfCondition.IsRace(Race.BEAST))
            }));
            // WC_004t ENCHANTMENT: ULD_410e with 2
            cards.Add("WC_004t", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(2))
            }));
            // WC_032 WEAPON 3/2/3: FP1_021's weapon Deathrattle with EX1_184's DivineShield on MINIONS
            cards.Add("WC_032", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.DivineShield(EntityType.MINIONS)
            }));
            // WC_040 MINION 8/8/8: ICC_083 with AddCost(2); Taunt from the row
            cards.Add("WC_040", new CardDef(new Power
            {
                Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(2))
                {
                    Condition = SelfCondition.IsSpell
                }
            }));
        }
    }
}
