using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Effects;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;
using static SabberStoneCore.CardSets.Standard.Wave2ClassicACardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 2, batch B6 (CardSets.Client.AddedCards.Wave2), part 1: Fractured in Alterac Valley and its mini-set. Each card is
    /// written from a template the engine already plays, with only the card's own numbers, targets and enchantment rows changed; a
    /// card whose script is exactly another card's takes that card's definition through <see cref="Wave2ClassicACardsGen.Legacy"/>.
    /// Discover uses the legacy task, which needs no offline pool declaration and applies the run generation filter. The tokens and
    /// enchantments are rows of the wave (AddedCards.Wave2Support). The hidden Core copy of this part's card (CORE_ONY_024) is a
    /// reprint row: Reprints.ApplyAdded gives it its original's behaviour, so it has no definition here.
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2AlteracCardsGen
    {
        // DAL_432's repeat (a Ghostly copy of the played card into the hand, gone at the end of the turn), not into a full hand
        // (DungeonRunHeistActives' DALA_731 copy).
        internal static ISimpleTask GhostlyRepeat() => new CustomTask((g, c, s, t, stack) =>
        {
            if (c.HandZone.IsFull) return;
            var echoTags = new EntityData
            {
                {GameTag.GHOSTLY, 1}
            };
            IPlayable echoPlayable = Entity.FromCard(in c, s.Card, echoTags, c.HandZone);
            echoPlayable[GameTag.DISPLAYED_CREATOR] = s.Id;
            c.Game.AuraUpdate();
            c.Game.GhostlyCards.Add(echoPlayable.Id);
        });

        // CORE_BAR_311 (DevouringPlague)'s split: the amount with Spell Damage (doubled by SPELLPOWER_DOUBLE: SpellDamageRules.Amount)
        // in 1-damage hits on random enemy minions, with death processing after each.
        internal static ISimpleTask SplitOnEnemyMinions(int amount) => new CustomTask((g, c, s, t, stack) =>
            SplitHits.Inline(g, c, s, SpellDamageRules.Amount((IPlayable)s, amount),
                ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 1), deathProcessing: true));

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // AV_102 MINION 3/3/3: CFM_621t19's Freeze of two random enemies as a Deathrattle (LOOT_413), on OP_MINIONS
            cards.Add("AV_102", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new RandomTask(2, EntityType.OP_MINIONS),
                    ComplexTask.Freeze(EntityType.STACK))
            }));
            // AV_130 MINION 6/9/3: BOT_910's hand buff as a Deathrattle, with AV_130e
            cards.Add("AV_130", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(SelfCondition.IsMinion),
                    new AddEnchantmentTask("AV_130e", EntityType.STACK))
            }));
            // AV_130e ENCHANTMENT: BOT_910e (auto enchant from its text)
            cards.Add("AV_130e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("AV_130e")
            }));
            // AV_133 MINION 6/2/10: CFM_756's DEAL_DAMAGE trigger on SELF, with ComplexTask.Freeze on the damaged character (the row has
            // TRIGGER_VISUAL and no FREEZE tag, and Card.Freeze is read from the row's tags only); Taunt from the row
            cards.Add("AV_133", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEAL_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = ComplexTask.Freeze(EntityType.EVENT_TARGET)
                }
            }));
            // AV_134 MINION 4/3/3: FIR_919 (EverburningPhoenix)'s AdaptiveCostEffect, without its Deathrattle
            cards.Add("AV_134", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.NumCardsPlayedThisTurn)
            }));
            // AV_201 MINION 3/1/5: AT_028 with AV_201e
            cards.Add("AV_201", new CardDef(new Power
            {
                ComboTask = new AddEnchantmentTask("AV_201e", EntityType.SOURCE)
            }));
            // AV_201e ENCHANTMENT: AT_028e (auto enchant from its text)
            cards.Add("AV_201e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("AV_201e")
            }));
            // AV_213 SPELL 2: DAL_752's DrawMinionTask with 1, then EX1_365's Cost read and KAR_057's HealNumberTask on the own hero
            cards.Add("AV_213", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DrawMinionTask(false, 1, true),
                    new GetGameTagTask(GameTag.COST, EntityType.STACK),
                    new HealNumberTask(EntityType.HERO))
            }));
            // AV_218 SPELL 7: CFM_621t29 with AV_218t
            cards.Add("AV_218", new CardDef(new Power
            {
                PowerTask = new TransformTask("AV_218t", EntityType.ALLMINIONS)
            }));
            // AV_218t MINION 1/1/1: token (no text)
            cards.Add("AV_218t", new CardDef());
            // AV_238 MINION 2/4/2: legacy UNG_919 (attacks the opponent's played minion); Stealth from the row
            cards.Add("AV_238", Legacy(cards, "UNG_919"));
            // AV_261 MINION 3/1/6: CFM_658 with AV_261e
            cards.Add("AV_261", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    SingleTask = new AddEnchantmentTask("AV_261e", EntityType.SOURCE)
                }
            }));
            // AV_261e ENCHANTMENT: CFM_658e
            cards.Add("AV_261e", new CardDef(new Power
            {
                Enchant = new OngoingEnchant(Effects.Attack_N(1))
            }));
            // AV_266 SPELL 1: DAL_577's Freeze of a minion, then EX1_626's DrawTask
            cards.Add("AV_266", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    ComplexTask.Freeze(EntityType.TARGET),
                    new DrawTask())
            }));
            // AV_285 SPELL 3: CORE_BAR_311's split with 5, then DAL_432's repeat (the row's NON_KEYWORD_ECHO is not read)
            cards.Add("AV_285", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    SplitOnEnemyMinions(5),
                    GhostlyRepeat())
            }));
            // AV_291 MINION 7/4/5: BE_017 (NzothDreamsEnd)'s history AdaptiveCostEffect, counting the controller's Beast summons;
            // Taunt from the row
            cards.Add("AV_291", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.Summons()
                    .Count(f => f.ControllerId == p.Controller.Id && f.Definition.ReadDefinition().IsRace(Race.BEAST)))
            }) { Configure = card => card.ConsumesHistory = true });
            // AV_298 MINION 6/3/5: UNG_061's AdaptiveCostEffect, counting the controller's hand entries (HistoryQuery.HandEntries) of a
            // card no Rogue deck may hold (CardClassRules: neither Rogue nor neutral); Rush from the row
            cards.Add("AV_298", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.HandEntries()
                    .Count(f => f.ControllerId == p.Controller.Id && f.EntityId != 0 && p.Game.IdEntityDic.TryGetValue(f.EntityId, out var entry)
                        && !CardClassRules.IsAllowedInDeck(entry.Card, CardClass.ROGUE)))
            }) { Configure = card => card.ConsumesHistory = true });
            // AV_308 MINION 1/2/1: CATA_697 (MalevolentMutant)'s Fel spell choice in hand and CopyTask, under its own recipe key
            cards.Add("AV_308", new CardDef(new Power
            {
                PowerTask = new DecisionBattlecryTask("wave2/AV_308/v1",
                    new SelectEntityThenContinueTask(new SelectorSpec(SelectorSource.Hand, cardType: CardType.SPELL, spellSchool: 7)),
                    EffectContext.Task(ctx => ctx.LastChosenEntityId == 0 ? TaskState.COMPLETE :
                        ctx.RunLegacy(new CopyTask(EntityType.TARGET, Zone.HAND), ctx.LastChosenEntityId)))
            }));
            // AV_309 MINION 3/4/1: FP1_007 with AV_309t
            cards.Add("AV_309", new CardDef(new Power
            {
                DeathrattleTask = new SummonTask("AV_309t", SummonSide.DEATHRATTLE)
            }));
            // AV_309t MINION 3/4/1: token (no text)
            cards.Add("AV_309t", new CardDef());
            // AV_325 MINION 6/3/7: CFM_341 on OP_MINIONS; Taunt from the row
            cards.Add("AV_325", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new GetGameTagTask(GameTag.ATK, EntityType.SOURCE),
                    new DamageNumberTask(EntityType.OP_MINIONS))
            }));
            // AV_335 MINION 3/4/3: KAR_037 with AV_335e and Stealth for Taunt
            cards.Add("AV_335", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsControllingSecret),
                    new FlagTask(true, ComplexTask.Create(
                        new AddEnchantmentTask("AV_335e", EntityType.SOURCE),
                        ComplexTask.Stealth(EntityType.SOURCE))))
            }));
            // AV_335e ENCHANTMENT: KAR_037t (auto enchant from its text)
            cards.Add("AV_335e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("AV_335e")
            }));
            // AV_704 MINION 7/8/4: LOE_046 with 8
            cards.Add("AV_704", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new IncludeTask(EntityType.ENEMIES),
                    new RandomTask(1, EntityType.STACK),
                    new DamageTask(8, EntityType.STACK))
            }));
            // ONY_007 MINION 8/4/12: BRM_002 with 4
            cards.Add("ONY_007", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new EnqueueTask(4, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1))
                }
            }));
            // ONY_011 SPELL 5: CORE_BAR_311's split with 10; Overload from the row
            cards.Add("ONY_011", new CardDef(new Power
            {
                PowerTask = SplitOnEnemyMinions(10)
            }));
            // ONY_019 MINION 4/3/4: ULD_136's DiscoverTask(SCRIPTED_CHOOSE_ONE) with UNG_941's after-choose enchantment, ONY_019e
            cards.Add("ONY_019", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(DiscoverType.SCRIPTED_CHOOSE_ONE, new AddEnchantmentTask("ONY_019e", EntityType.TARGET))
            }));
            // ONY_019e ENCHANTMENT: JAIL_861e (CHOOSE_BOTH on the card)
            cards.Add("ONY_019e", new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(GameTag.CHOOSE_BOTH, EffectOperator.SET, 1))
            }));
            // ONY_024 MINION 4/4/5: TLC_620 (Fortify)'s Armor read and DamageNumberTask on an enemy minion as a Battlecry, without its
            // Armor gain or spell damage; Taunt from the row
            cards.Add("ONY_024", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new GetGameTagTask(GameTag.ARMOR, EntityType.HERO),
                    new DamageNumberTask(EntityType.TARGET))
            }));
            // ONY_025 SPELL 1: BOT_437 on any minion, with ONY_025e; Tradeable from the row
            cards.Add("ONY_025", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("ONY_025e", EntityType.TARGET)
            }));
            // ONY_025e ENCHANTMENT: auto enchant from its text (+2/+1, Rush)
            cards.Add("ONY_025e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("ONY_025e")
            }));
            // ONY_035 MINION 5/6/6: BOT_251's DestroyRandomTargets on OP_MINIONS, then EX1_306's DiscardRandomCard
            cards.Add("ONY_035", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    ComplexTask.DestroyRandomTargets(1, EntityType.OP_MINIONS),
                    ComplexTask.DiscardRandomCard(1))
            }));
        }
    }
}
