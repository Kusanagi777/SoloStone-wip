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
using HighlightConditions = SabberStoneCore.CardSets.Client.Sets.CataclysmHighlightConditions;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 2, batch B9 (CardSets.Client.AddedCards.Wave2), part 1: Showdown in the Badlands with its mini-set. Each card is
    /// written from a template the engine already plays, with only the card's own numbers, targets and enchantment rows changed; a
    /// card whose script is exactly another card's takes that card's definition through <see cref="Wave2ClassicACardsGen.Legacy"/>.
    /// Discover and random summons use the legacy DiscoverTask, RandomMinionNumberTask and RandomMinionTask, which need no offline pool
    /// declaration and apply the run generation filter. The enchantments are rows of the wave (AddedCards.Wave2Support).
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2BadlandsCardsGen
    {
        // DINO_426 (RitualOfLife)'s copy: the pick stays in your hand, and a copy of it with the enchantment is summoned.
        private static ISimpleTask SummonEnchantedCopy(string enchantment) => new CustomTask((g, c, s, t, stack) => {
            if (!(t is Minion chosen) || c.BoardZone.IsFull) return;
            var made = (Minion)Entity.FromCard(c, chosen.Card, new EntityData { [GameTag.DISPLAYED_CREATOR] = s.Id });
            new AddEnchantmentTask(enchantment, EntityType.TARGET).Process(g, c, s, made, stack);
            Generic.SummonBlock(g, made, c.BoardZone.SlotCount, s);
        });

        // CATA_111 (DarkscaleBroodmother)'s Battlecry with the number of crystals refreshed named.
        private static ISimpleTask RefreshIfHoldingDragon(int crystals) => new CustomTask((g, c, s, t, stack) => {
            if (HighlightConditions.HoldingAnotherDragon((IPlayable)s))
                new SetControllerGameTagTask(GameTag.RESOURCES_USED, Math.Max(0, c.UsedMana - crystals)).Process(g, c, s, t, stack);
        });

        // EDR_819 (Ursoc)'s attack, guarded the same way: the minion attacks the minion that was just played, unless either has left
        // play, is about to die, or the played minion is Untouchable or Immune.
        private static readonly ISimpleTask AttackPlayed = new CustomTask((g, c, s, t, stack) => {
            if (!(s is Minion attacker) || attacker.Zone != c.BoardZone || attacker.ToBeDestroyed || attacker.Health <= 0) return;
            if (!(t is Minion victim) || victim.Zone != victim.Controller.BoardZone || victim.ToBeDestroyed || victim.Untouchable
                || victim.IsImmune || victim.Health <= 0) return;
            new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(g, c, s, victim, stack);
        });

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // DEEP_003 SPELL 1: damage with 1, then KAR_097t's RandomMinionNumberTask(COST) and SummonTask, the Cost being the damage
            // dealt with Spell Damage (SpellDamageRules.Amount)
            cards.Add("DEEP_003", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(1, EntityType.TARGET, true),
                    new FuncNumberTask(p => SpellDamageRules.Amount(p, 1)),
                    new RandomMinionNumberTask(GameTag.COST),
                    new SummonTask(SummonSide.SPELL))
            }));
            // DEEP_030 MINION 2/2/1: LOOT_014 as both Battlecry and Deathrattle
            cards.Add("DEEP_030", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DrawTask(),
                    new DamageTask(2, EntityType.HERO)),
                DeathrattleTask = ComplexTask.Create(
                    new DrawTask(),
                    new DamageTask(2, EntityType.HERO))
            }));
            // DEEP_034 MINION 2/3/2: legacy GIL_645 (draw if you played an Elemental last turn)
            cards.Add("DEEP_034", Legacy(cards, "GIL_645"));
            // WW_080 SPELL 2: AT_055's HealTask with 5, then DAL_371's DiscoverTask(SPELL)
            cards.Add("WW_080", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new HealTask(5, EntityType.TARGET),
                    new DiscoverTask(DiscoverType.SPELL))
            }));
            // WW_300 MINION 2/1/2: BOT_280's trigger after the opponent plays a minion, with EDR_819's attack on it; Stealth and
            // Poisonous from the row
            cards.Add("WW_300", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = AttackPlayed
                }
            }));
            // WW_336 SPELL 7: CS1_112's damage to all enemies with 3, and TRL_515's AdaptiveCostEffect (1 less per enemy minion)
            cards.Add("WW_336", new CardDef(new Power
            {
                PowerTask = new DamageTask(3, EntityType.ENEMIES, true),
                Aura = new AdaptiveCostEffect(p => p.Controller.Opponent.BoardZone.Count)
            }));
            // WW_351 MINION 5/3/4: TRL_329's draw from the deck with Beasts and WW_351e, only on a card that reached your hand (as
            // CORE_CS2_053, FarSight: an overdrawn card is burned without it)
            cards.Add("WW_351", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.DECK),
                    new FilterStackTask(SelfCondition.IsRace(Race.BEAST)),
                    new RandomTask(1, EntityType.STACK),
                    new DrawStackTask(),
                    new FilterStackTask(SelfCondition.IsInZone(Zone.HAND)),
                    new AddEnchantmentTask("WW_351e", EntityType.STACK))
            }));
            // WW_351e ENCHANTMENT: TRL_329e's shape with 3 less
            cards.Add("WW_351e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(3))
            }));
            // WW_366 MINION 10/4/6: EX1_105's AdaptiveCostEffect (1 less per other card in your hand); Taunt and Divine Shield from the row
            cards.Add("WW_366", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.HandZone.Count - 1)
            }));
            // WW_391 MINION 2/1/2: legacy EX1_575 (draw at the end of your turn)
            cards.Add("WW_391", Legacy(cards, "EX1_575"));
            // WW_406 MINION 6/6/6: CORE_BT_480 (CrimsonSigilRunner)'s Outcast with BOT_224's copy of this; Rush from the row
            cards.Add("WW_406", new CardDef(new Power
            {
                PowerTask = EffectContext.Task(ctx =>
                    ctx.PlayedFromEdge ? ctx.RunLegacy(new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT)) : TaskState.COMPLETE)
            }));
            // WW_410 SPELL 7: GIL_506 with 7, then DrawTask with 7
            cards.Add("WW_410", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(7, EntityType.TARGET, true),
                    new DrawTask(7))
            }));
            // WW_423 MINION 2/2/2: TRL_059 with WW_423e
            cards.Add("WW_423", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new ReturnHandTask(EntityType.TARGET),
                    new AddEnchantmentTask("WW_423e", EntityType.TARGET))
            }));
            // WW_423e ENCHANTMENT: TRL_059e's shape with +2/+2
            cards.Add("WW_423e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(2))
            }));
            // WW_427 SPELL 9: UNG_025's split with 10 over all enemies (GVG_004's ENEMIES), then DAL_553's random 10-Cost summon
            cards.Add("WW_427", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    SplitHits.Inline(10, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1), deathProcessing: false, spellDmg: true),
                    ComplexTask.SummonRandomMinion(GameTag.COST, 10))
            }));
            // WW_435 MINION 2/1/3: DS1_178's aura on your Beasts with WW_435e
            cards.Add("WW_435", new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, "WW_435e") { Condition = SelfCondition.IsRace(Race.BEAST) }
            }));
            // WW_435e ENCHANTMENT: DAL_607e's Rush, without its end-of-turn destroy
            cards.Add("WW_435e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Rush)
            }));
            // WW_807 MINION 2/1/2: LOOT_033's draw with a Beast, then CFM_305's minions in your hand with WW_807e, as a Deathrattle
            cards.Add("WW_807", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    ComplexTask.DrawFromDeck(1, SelfCondition.IsRace(Race.BEAST)),
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(SelfCondition.IsMinion),
                    new AddEnchantmentTask("WW_807e", EntityType.STACK))
            }));
            // WW_807e ENCHANTMENT: CFM_305e's shape with +1/+1
            cards.Add("WW_807e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(1))
            }));
            // WW_818 SPELL 1: DINO_426 (RitualOfLife)'s Discover and copy, with 2-Cost minions (the legacy DiscoverTask's Cost criterion)
            // and WW_818e
            cards.Add("WW_818", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(CardType.MINION, tagValueCriteria: (GameTag.COST, RelaSign.EQ, 2),
                    afterDiscoverTask: SummonEnchantedCopy("WW_818e"))
            }));
            // WW_818e ENCHANTMENT: DINO_426e with 1/2
            cards.Add("WW_818e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.SetAttack(1), Effects.SetMaxHealth(2))
            }));
            // WW_820 MINION 4/5/4: TRL_569 with 5
            cards.Add("WW_820", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 },
                { PlayReq.REQ_TARGET_IF_AVAILABLE_AND_DRAGON_IN_HAND, 0 } }, new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsDragonInHand,
                    new DamageTask(5, EntityType.TARGET))
            }));
            // WW_826 MINION 4/3/5: CATA_111 (DarkscaleBroodmother) with 4 crystals, and its hand glow; Taunt from the row
            cards.Add("WW_826", new CardDef(new Power
            {
                PowerTask = RefreshIfHoldingDragon(4)
            }) { Configure = card => card.PoweredUpWhen(HighlightConditions.HoldingAnotherDragon) });
        }
    }
}
