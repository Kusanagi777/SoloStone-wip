using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Model.Effects;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 8, batch X3 (CardSets.Client.AddedCards.Wave8): the left-out cards a web lookup settled. Each is written from a
    /// template the engine already plays: Resort Valet's newest expansion is the match meta's (Timelord Nozdormu's
    /// <c>OfflinePools.NewestSetId</c>); Dr. Stitchensew's three Discovers are a Decision Battlecry (as Mixologist) and the chain is
    /// carried by its Stitched Toys enchantment; the Badlands Jail's Dormant timer borrows JAIL_997e3 as Red Card (TOY_644) does (the
    /// export has no condition row of its own); Lifesaving Aura is a timed Aura (AuraSpellRules); Mimiron's Switch takes its second
    /// minion as Fight Over Me takes its second (DecisionSpellTask with a board selection) and swaps as Mirror Dimension's VAC_957.
    /// </summary>
    public static class Wave8X3CardsGen
    {
        /// <summary>The six gadgets of Mimiron, the Mastermind (hearthstone.wiki.gg; no row exists for a seventh, TTN_920t4).</summary>
        internal static readonly string[] Gadgets = { "TTN_920t5", "TTN_920t10", "TTN_920t6", "TTN_920t8", "TTN_920t9", "TTN_920t7" };

        // ------------------------------------------------------------------------------------------------ Dr. Stitchensew
        private static Card[] OfferMinion(Game g, Controller c, IEntity s, int cost) =>
            Offer(g, HeroPool(s, c, CardType.MINION, card => card.Cost == cost));
        private static Card[] Stitch5(Game g, Controller c, IEntity s, TaskStack stack) => OfferMinion(g, c, s, 5);
        private static Card[] Stitch3(Game g, Controller c, IEntity s, TaskStack stack) => OfferMinion(g, c, s, 3);
        private static Card[] Stitch1(Game g, Controller c, IEntity s, TaskStack stack) => OfferMinion(g, c, s, 1);
        private static int Chosen(TaskStack stack) => stack.Playables.LastOrDefault()?.Card.AssetId ?? 0;

        /// <summary>
        /// Stitched Toys (TOY_830e) on the minion: "Deathrattle: Summon {0}". Script data 1 is the minion it summons (the client's
        /// {0}), script data 2 and <see cref="Wave8Rules.StitchLast"/> the ones stitched after it. A chain without a first minion
        /// stitches nothing; a missing link (no offer) ends the chain there.
        /// </summary>
        private static void Stitch(Game game, IEntity creator, IPlayable minion, int first, int second, int third)
        {
            if (first == 0) (first, second, third) = (second, third, 0);
            if (first == 0) (first, second) = (second, 0);
            if (first == 0 || minion == null) return;
            Enchant(game, "TOY_830e", creator, minion, first, second);
            var stitched = minion.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "TOY_830e");
            if (stitched != null && third != 0) stitched[Wave8Rules.StitchLast] = third;
        }

        // ------------------------------------------------------------------------------------------------ Mimiron's Switch
        /// <summary>The two minions swap their Attack and Health (VAC_957's swap with the gadget's Body Swap row).</summary>
        private static void Switch(Game game, IEntity source, int firstId, int secondId)
        {
            var a = game.IdEntityDic.TryGetValue(firstId, out var x) ? x as Minion : null;
            var b = game.IdEntityDic.TryGetValue(secondId, out var y) ? y as Minion : null;
            if (a == null || b == null || a == b || Dead(a) || Dead(b)) return;
            int aa = a.AttackDamage, ah = a.Health, ba = b.AttackDamage, bh = b.Health;
            Enchant(game, "TTN_920t7e", source, a, ba, bh);
            Enchant(game, "TTN_920t7e", source, b, aa, ah);
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // VAC_432 MINION 4 3/3 (Neutral, Pirate): Battlecry: Discover a card from the newest expansion (the match meta's newest set,
            // as TIME_063 reads it; cards of your class and Neutral ones)
            cards.Add("VAC_432", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, HeroPool(source, controller, CardType.INVALID,
                        c => (int)c.Set == game.OfflinePools.NewestSetId))))
            }));

            // TOY_829 HERO 6 (Death Knight, Legendary): Battlecry: destroy the enemy minion with the most Attack (random among ties); shuffle
            // Horseman's Head (TOY_829t) into your deck. Hero Power TOY_829hp3 (the row's HERO_POWER)
            cards.Add("TOY_829", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var enemies = controller.Opponent.BoardZone.Where(m => !m.Untouchable && !Dead(m)).ToList();
                    if (enemies.Count > 0)
                    {
                        int top = enemies.Max(m => m.AttackDamage);
                        var pick = PickOne(game, enemies.Where(m => m.AttackDamage == top).ToList());
                        pick.Destroy();
                        game.DeathProcessingAndAuraUpdate();
                    }
                    Generic.ShuffleIntoDeck(controller, source, Entity.FromCard(controller, Cards.FromId("TOY_829t"), new EntityData
                    {
                        [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
                    }));
                })
            }));
            // TOY_829hp3 HEROPOWER 2: deal 3 damage (the starting Pulsing Pumpkins)
            cards.Add("TOY_829hp3", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power { PowerTask = new DamageTask(3, EntityType.TARGET) }));
            // TOY_829hp HEROPOWER 2: deal 3 damage, then Discover an Undead (the upgraded Pulsing Pumpkins)
            cards.Add("TOY_829hp", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = ComplexTask.Create(new DamageTask(3, EntityType.TARGET), Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, HeroPool(source, controller, CardType.MINION, c => c.IsRace(Race.UNDEAD))))))
            }));
            // TOY_829t SPELL 2: Casts When Drawn: the Pulsing Pumpkins Hero Power becomes the upgraded one (hearthstone.wiki.gg: "upgraded";
            // the hero portrait's change is cosmetic)
            var head = Cust((game, controller, source, target) =>
            {
                if (controller.Hero.HeroPower?.Card.Id == "TOY_829hp3")
                    new ReplaceHeroPower(Cards.FromId("TOY_829hp")).Process(game, controller, controller.Hero, null,
                        new TaskStack { Playables = new List<IPlayable>() });
            });
            cards.Add("TOY_829t", new CardDef(new Power { PowerTask = head, TopdeckTask = head }));

            // TOY_830 MINION 5 5/4 (Death Knight, Naga, Legendary): Battlecry: Discover a 5, 3 and 1-Cost minion to stitch to this.
            // Deathrattle: summon the 5-Cost minion (hearthstone.wiki.gg: the Deathrattle is granted, Stitched Toys TOY_830e, and each
            // summoned minion of the chain gets one for the next: 5, 3, 1). Each pick is a Discover of the history (PrepareDiscover).
            cards.Add("TOY_830", new CardDef(new Power
            {
                PowerTask = new DecisionBattlecryTask("wave8/TOY_830/v1",
                    new DiscoverThenContinueTask(Stitch5, DiscoverRealRules.PrepareDiscover),
                    new CustomTask((g, c, s, t, stack) => stack.Number1 = Chosen(stack)),
                    new DiscoverThenContinueTask(Stitch3, DiscoverRealRules.PrepareDiscover),
                    new CustomTask((g, c, s, t, stack) => stack.Number2 = Chosen(stack)),
                    new DiscoverThenContinueTask(Stitch1, DiscoverRealRules.PrepareDiscover),
                    new CustomTask((g, c, s, t, stack) =>
                    {
                        if (s is Minion me && me.Zone == c.BoardZone && !Dead(me)) Stitch(g, s, me, stack.Number1, stack.Number2, Chosen(stack));
                    }))
            }));
            cards.Add("TOY_830e", new CardDef(new Power
            {
                // An enchantment's Deathrattle runs with the dead minion as source and the enchantment as target.
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is IEntity stitched)) return;
                    var card = Cards.FromAssetId(stitched[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    if (card == null) return;
                    var summoned = Summon(game, controller, source, card.Id, SummonSide.DEATHRATTLE);
                    if (summoned != null) Stitch(game, source, summoned, stitched[GameTag.TAG_SCRIPT_DATA_NUM_2], stitched[Wave8Rules.StitchLast], 0);
                })
            }));

            // TTN_920 MINION 3 2/5 (Rogue, Mech, Legendary): after you play a Mech, get a random one of Mimiron's six Gadgets
            cards.Add("TTN_920", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    // The condition reads the played minion; the task skips Mimiron's own play.
                    Condition = Conditions.SelfCondition.IsRace(Race.MECHANICAL),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (game.CurrentEventData?.EventSource is Minion played && played.Id != source.Id)
                            AddRandomToHand(game, controller, source, Gadgets.Select(Cards.FromId).ToArray());
                    })
                }
            }));
            // TTN_920t5 SPELL 0: the next card you play this turn costs (2) less (TTN_920e2 on your hero for the turn)
            cards.Add("TTN_920t5", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Wave6L4CardsGen.NextCostsMuchLess(game, controller, source, "TTN_920e2", 2, null, null, true))
            }));
            cards.Add("TTN_920e2", Wave6L4CardsGen.RuleRow(true));
            // TTN_920t10 SPELL 1: deal 3 damage
            cards.Add("TTN_920t10", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power { PowerTask = new DamageTask(3, EntityType.TARGET, true) }));
            // TTN_920t6 SPELL 1: give a friendly minion +3 Attack (TTN_920e1); it gains Stealth until your next turn (TTN_920t6e1)
            cards.Add("TTN_920t6", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(new AddEnchantmentTask("TTN_920e1", EntityType.TARGET), new AddEnchantmentTask("TTN_920t6e1", EntityType.TARGET))
            }));
            cards.Add("TTN_920e1", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) }));
            cards.Add("TTN_920t6e1", new CardDef(Power.OneTurnStealthEnchantmentPower));
            // TTN_920t8 SPELL 1: give a minion Taunt and Divine Shield
            cards.Add("TTN_920t8", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(new SetGameTagTask(GameTag.TAUNT, 1, EntityType.TARGET), new SetGameTagTask(GameTag.DIVINE_SHIELD, 1, EntityType.TARGET))
            }));
            // TTN_920t9 SPELL 1: return a minion to its owner's hand
            cards.Add("TTN_920t9", new CardDef(MinionTarget, new Power { PowerTask = new ReturnHandTask(EntityType.TARGET) }));
            // TTN_920t7 SPELL 1: choose two minions; they swap stats (the play target, then a chosen other minion; TTN_920t7e on both)
            var swap = Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET);
            swap[PlayReq.REQ_MINIMUM_TOTAL_MINIONS] = 2;
            cards.Add("TTN_920t7", new CardDef(swap, new Power
            {
                PowerTask = new DecisionSpellTask("wave8/TTN_920t7/v1",
                    new SelectEntityThenContinueTask(new SelectorSpec(SelectorSource.Board, SelectorSide.Both, cardType: CardType.MINION,
                        excludePlayTarget: true, ifEmpty: EmptySelectorAction.StopRecipe)),
                    EffectContext.Task(ctx =>
                    {
                        int first = ctx.TargetId ?? 0, second = ctx.LastChosenEntityId;
                        return ctx.RunLegacy(new CustomTask((g, c, s, t, stack) => Switch(g, s, first, second)));
                    }))
            }));
            cards.Add("TTN_920t7e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0), Effects.SetMaxHealth(0)) { UseScriptTag = true } }));

            // VAC_922 SPELL 1 (Paladin, Holy, Aura): at the end of your turn, get a Sunscreen (VAC_917t); lasts 3 turns (a timed Aura of
            // AuraSpellRules, the turn it is cast counting: three Sunscreens)
            cards.Add("VAC_922", new CardDef { Configure = card => AuraSpellRules.Declare(card, 3, AuraSpellClock.OwnerEnd, effect: new AddCardTo("VAC_917t", EntityType.HAND)) });

            // WW_359 MINION 4 4/4 (Neutral, Legendary): Battlecry: if you have 20 or less Health, open the Badlands Jail (the Location
            // WW_359t enters the board to the right of the Sheriff: put into play, not played; nothing with a full board)
            cards.Add("WW_359", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.Hero.Health > 20 || controller.BoardZone.IsFull) return;
                    var jail = (BoardObject)Entity.FromCard(controller, Cards.FromId("WW_359t"), new EntityData
                    {
                        [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
                    });
                    int position = source is Minion me && me.Zone == controller.BoardZone ? me.ZonePosition + 1 : -1;
                    Generic.PlayLocation(controller, game, jail, position, automatic: true);
                })
            }));
            // WW_359t LOCATION 4 (3 uses): make a minion go Dormant for 3 turns (TOY_644's Dormant branch for any minion, with JAIL_997e3)
            cards.Add("WW_359t", Wave6L5CardsGen.Loc((game, controller, source, target) =>
            {
                if (target is Minion minion && minion.Zone == minion.Controller.BoardZone && !minion.Untouchable && !minion.ToBeDestroyed && minion.Health > 0)
                    DormantRules.Make(minion, 3, "JAIL_997e3", source);
            }, LocationTargetKind.Minion));
        }
    }
}
