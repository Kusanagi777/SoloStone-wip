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
using SabberStoneCore.src.Loader;
using static SabberStoneCore.CardSets.Standard.Wave2ClassicACardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 2, batch B8 (CardSets.Client.AddedCards.Wave2), part 1: Murder at Castle Nathria with its mini-set. Each card is
    /// written from a template the engine already plays, with only the card's own numbers, targets and enchantment rows changed; a
    /// card whose script is exactly another card's takes that card's definition through <see cref="Wave2ClassicACardsGen.Legacy"/>.
    /// Discover uses the legacy DiscoverTask, which needs no offline pool declaration and applies the run generation filter. The
    /// token and enchantments are rows of the wave (AddedCards.Wave2Support). The hidden Core copies (CORE_MAW_020, CORE_REV_251,
    /// CORE_REV_307, CORE_REV_313, CORE_REV_319, CORE_REV_338, CORE_REV_510, CORE_REV_511, CORE_REV_517, CORE_REV_837,
    /// CORE_REV_838, CORE_REV_845, CORE_REV_930, CORE_REV_952) are reprint rows: Reprints.ApplyAdded gives each its original's
    /// behaviour, so none has a definition here.
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2NathriaCardsGen
    {
        // BE_560 (BrassknuckleBrawler)'s Armor condition, with 4.
        private static bool FourArmor(IPlayable source) => source.Controller.Hero.Armor >= 4;

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // MAW_020 MINION 6/4/4: FIR_919 (EverburningPhoenix)'s AdaptiveCostEffect (1 less per card played this turn), without its
            // Deathrattle; Rush from the row
            cards.Add("MAW_020", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.NumCardsPlayedThisTurn)
            }));
            // MAW_028 MINION 5/4/4: BE_560 (BrassknuckleBrawler) with 4 Armor, as CFM_617's ConditionTask and FlagTask, with MAW_028e2,
            // and its hand glow; Taunt from the row
            cards.Add("MAW_028", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, new SelfCondition(FourArmor)),
                    new FlagTask(true, new AddEnchantmentTask("MAW_028e2", EntityType.SOURCE)))
            }) { Configure = card => card.PoweredUpWhen(FourArmor) });
            // MAW_028e2 ENCHANTMENT: BE_560e (auto enchant from its text)
            cards.Add("MAW_028e2", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("MAW_028e2")
            }));
            // REV_251 MINION 5/6/5: BOT_251's Deathrattle (destroy a random enemy minion), not Magnetic
            cards.Add("REV_251", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.DestroyRandomTargets(1, EntityType.OP_MINIONS)
            }));
            // REV_307 SPELL 2: OG_061 with 2 and REV_336t2
            cards.Add("REV_307", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(2, EntityType.TARGET, true),
                    new SummonTask("REV_336t2", SummonSide.SPELL))
            }));
            // REV_336t2 MINION 1/2/2: token
            cards.Add("REV_336t2", new CardDef());
            // REV_313 SPELL 1: SW_059's DiscoverTask with an after-choose enchantment, DiscoverTask(SPELL) with REV_313e
            cards.Add("REV_313", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(DiscoverType.SPELL, new AddEnchantmentTask("REV_313e", EntityType.TARGET))
            }));
            // REV_313e ENCHANTMENT: UNG_941e with 2, for this turn (a one-turn cost effect: CostRules' modifier ending with the turn)
            cards.Add("REV_313e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(2)) { IsOneTurnEffect = true }
            }));
            // REV_319 MINION 8/8/8: TRL_329's draw from the deck (a minion instead of a Rush minion) with REV_319e on it, as a Deathrattle
            // (printed by Client/Sets/Wave2PrintedDeathrattles: the row has no DEATHRATTLE tag); Taunt from the row
            cards.Add("REV_319", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new IncludeTask(EntityType.DECK),
                    new FilterStackTask(SelfCondition.IsMinion),
                    new RandomTask(1, EntityType.STACK),
                    new DrawStackTask(),
                    new AddEnchantmentTask("REV_319e", EntityType.STACK))
            }));
            // REV_319e ENCHANTMENT: UNG_941e with 8
            cards.Add("REV_319e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(8))
            }));
            // REV_338 MINION 1/1/2: CFM_753 (minions in your hand) with REV_338e
            cards.Add("REV_338", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(SelfCondition.IsMinion),
                    new AddEnchantmentTask("REV_338e", EntityType.STACK))
            }));
            // REV_338e ENCHANTMENT: TIME_037e with 1 (auto enchant from its text)
            cards.Add("REV_338e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("REV_338e")
            }));
            // REV_510 MINION 4/7/7: NEW1_030's DiscardTask(HAND) as a Battlecry, and OG_109's DrawTask with 3 as a Deathrattle
            cards.Add("REV_510", new CardDef(new Power
            {
                PowerTask = new DiscardTask(EntityType.HAND),
                DeathrattleTask = new DrawTask(3)
            }));
            // REV_511 MINION 2/5/4: BE_566 (WormriddledWriggler)'s choice of a card in hand shuffled into the deck, without the discount
            cards.Add("REV_511", new CardDef(new Power
            {
                PowerTask = new DecisionBattlecryTask("wave2/REV_511/v1",
                    new SelectEntityThenContinueTask(),
                    EffectContext.Task(ctx => ctx.LastChosenEntityId == 0 ? TaskState.COMPLETE :
                        ctx.RunLegacy(new CustomTask((g, c, s, t, stack) =>
                        {
                            if (t.Zone != c.HandZone || c.DeckZone.IsFull) return;
                            c.HandZone.Remove(t);
                            while (t.AppliedEnchantments?.Count > 0) t.AppliedEnchantments[0].Remove();
                            t.Reset();
                            Generic.ShuffleIntoDeck(c, s, t);
                        }), ctx.LastChosenEntityId)))
            }));
            // REV_517 SPELL 8: UNG_948's SummonCopyTask on a friendly minion, three times (BOT_508's EnqueueTask); Overload from the row
            cards.Add("REV_517", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new EnqueueTask(3, new SummonCopyTask(EntityType.TARGET))
            }));
            // REV_837 MINION 5/5/5: JAIL_890 (CaptiveNathrezim)'s aura (minions in both hands cost (2) more)
            cards.Add("REV_837", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HANDS, Effects.AddCost(2)) { Condition = SelfCondition.IsMinion }
            }));
            // REV_838 MINION 10/8/8: legacy OG_028 (1 less per Totem summoned this game)
            cards.Add("REV_838", Legacy(cards, "OG_028"));
            // REV_845 MINION 2/2/2: BE_550 (TankRegiment)'s Deathrattle with 2 (a random enemy)
            cards.Add("REV_845", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 2)
            }));
            // REV_930 MINION 2/1/4: EX1_412's EnrageEffect with REV_930e
            cards.Add("REV_930", new CardDef(new Power
            {
                Aura = new EnrageEffect(AuraType.SELF, "REV_930e")
            }));
            // REV_930e ENCHANTMENT: EX1_412e's shape, +2 Attack and Charge written out (the row's text names only Charge)
            cards.Add("REV_930e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Charge)
            }));
            // REV_952 MINION 1/2/1: DAL_366t3's AddCardTo with CS2_101t, as a Deathrattle
            cards.Add("REV_952", new CardDef(new Power
            {
                DeathrattleTask = new AddCardTo("CS2_101t", EntityType.HAND, 2)
            }));
        }
    }
}
