using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Model.Effects;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 8, batch X1 (CardSets.Client.AddedCards.Wave8): cards whose mechanic earlier waves found too large for a batch.
    /// Two chosen targets go through the suspendable spell recipe (DecisionSpellTask with a board selection, as Earthen Roar);
    /// the custom potion and Golem are composed definitions (GeneratedDefinitionRules.Potion/Golem); the engine rules are in
    /// <see cref="Wave8Rules"/>.
    /// </summary>
    public static class Wave8X1CardsGen
    {
        /// <summary>The nine 1-Cost Kazakus ingredients Mixologist offers (hearthstone.wiki.gg; Aya Lotus Kingpin's audited list).</summary>
        private static string[] Ingredients => Client.Sets.AyaLotusKingpin.Ingredients;

        /// <summary>Kazakus, Golem Shaper's second choices (the keyword) and third choices by Golem (Lesser 1, Greater 5, Superior 10).</summary>
        private static readonly string[] GolemKeywords = { "BAR_079t4", "BAR_079t5", "BAR_079t6", "BAR_079t7", "BAR_079t8", "BAR_079t9" };
        private static readonly string[][] GolemEffects =
        {
            new[] { "BAR_079t10", "BAR_079t11", "BAR_079t12", "BAR_079t13", "BAR_079t14", "BAR_079t15" },
            new[] { "BAR_079t10b", "BAR_079t11", "BAR_079t12b", "BAR_079t13b", "BAR_079t14b", "BAR_079t15b" },
            new[] { "bar_079t10c", "BAR_079t11", "BAR_079t12c", "BAR_079t13c", "BAR_079t14c", "BAR_079t15c" },
        };
        private static readonly string[] Golems = { "BAR_079_m1", "BAR_079_m2", "BAR_079_m3" };

        private static IPlayable Give(Controller controller, IEntity source, Card card)
        {
            if (card == null) return null;
            var entity = Entity.FromCard(controller, card, new EntityData
            {
                [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
            });
            Generic.AddHandPhase.Invoke(controller, entity);
            return entity;
        }

        private static Card[] Three(Game game, IEnumerable<string> ids) => Offer(game, ids.Select(Cards.FromId));

        // ------------------------------------------------------------------------------------------------ Mixologist
        private static Card[] MixFirst(Game g, Controller c, IEntity s, TaskStack stack) => Three(g, Ingredients);
        private static Card[] MixSecond(Game g, Controller c, IEntity s, TaskStack stack) =>
            Three(g, Ingredients.Where(id => Cards.FromId(id).AssetId != stack.Number1));

        /// <summary>Mixologist's Special with the two chosen ingredients, in the ingredients' order (as the engine's Kazakus potions).</summary>
        private static void Mix(Game g, Controller c, IEntity s, IPlayable t, TaskStack stack)
        {
            Card first = Cards.FromAssetId(stack.Number1), second = stack.Playables.Last().Card;
            if (first[GameTag.TAG_SCRIPT_DATA_NUM_1] > second[GameTag.TAG_SCRIPT_DATA_NUM_1]) (first, second) = (second, first);
            Give(c, s, GeneratedDefinitionRules.Potion(first, second, "VAC_523t"));
        }

        // ------------------------------------------------------------------------------------------------ Kazakus, Golem Shaper
        private static int Tier(int golemAssetId) => Array.FindIndex(Golems, id => Cards.FromId(id).AssetId == golemAssetId);
        private static Card[] GolemSecond(Game g, Controller c, IEntity s, TaskStack stack) => Three(g, GolemKeywords);
        private static Card[] GolemThird(Game g, Controller c, IEntity s, TaskStack stack) => Three(g, GolemEffects[Tier(stack.Number1)]);

        private static void BuildGolem(Game g, Controller c, IEntity s, IPlayable t, TaskStack stack) =>
            Give(c, s, GeneratedDefinitionRules.Golem(Cards.FromAssetId(stack.Number1), Cards.FromAssetId(stack.Number2), stack.Playables.Last().Card));

        /// <summary>Up to n distinct random enemy minions that are in play and alive (one random event).</summary>
        private static List<Minion> RandomEnemyMinions(Game game, Controller controller, int n)
        {
            var pool = controller.Opponent.BoardZone.Where(m => !m.Untouchable && !m.IsDead && !m.ToBeDestroyed).ToList();
            var picks = new List<Minion>();
            while (pool.Count > 0 && picks.Count < n)
            {
                var pick = PickOne(game, pool);
                picks.Add(pick);
                pool.Remove(pick);
            }
            return picks;
        }

        /// <summary>A Golem Battlecry that hits random enemy minions (Icecap, Firebloom): n of them, all for n = 0.</summary>
        private static ISimpleTask EnemyMinions(int n, Action<Game, IEntity, Minion> act) => Cust((game, controller, source, target) =>
        {
            var hit = n == 0 ? controller.Opponent.BoardZone.Where(m => !m.Untouchable && !m.IsDead && !m.ToBeDestroyed).ToList()
                : RandomEnemyMinions(game, controller, n);
            foreach (var m in hit) act(game, source, m);
        });

        // ------------------------------------------------------------------------------------------------ Fight Over Me
        /// <summary>The first chosen enemy minion attacks the second (a triggered attack, as Mass Hysteria's); a copy of each that died goes to the hand.</summary>
        private static void FightOverMe(Game game, Controller controller, IEntity source, int firstId, int secondId)
        {
            var first = game.IdEntityDic.TryGetValue(firstId, out var a) ? a as Minion : null;
            var second = game.IdEntityDic.TryGetValue(secondId, out var b) ? b as Minion : null;
            if (first == null || second == null) return;
            if (CombatRules.CanFight(first) && CombatRules.CanFight(second) && !game.CycleBudgetExhausted
                && game.TriggeredAttackDepth < Game.MaxTriggeredAttackDepth)
            {
                var before = game.CurrentEventData;
                game.TriggeredAttackDepth++;
                try { Generic.AttackBlock.Invoke(first.Controller, first, second, true, false); }
                finally { game.TriggeredAttackDepth--; }
                first.Controller.NumOptionsPlayedThisTurn--;
                game.CurrentEventData = before;
            }
            game.DeathProcessingAndAuraUpdate();
            foreach (var minion in new[] { first, second })
                if (minion.Zone != null && minion.Zone.Type == Zone.GRAVEYARD) Give(controller, source, minion.Card);
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // TTN_924 MINION 3 2/4 (Neutral, Dragon): Cards can't cost less than (2). (Wave8Rules.CostFloor: an aura on both hands)
            cards.Add("TTN_924", new CardDef(new Power { Aura = new Aura(AuraType.HANDS, Wave8Rules.RazorsEdge) }));
            cards.Add("TTN_924e", new CardDef(new Power { Enchant = new Enchant() }));

            // TTN_932 SPELL 1 (Warlock): destroy a friendly minion to destroy an enemy minion (the play target, then a chosen enemy minion)
            var consume = Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET);
            consume[PlayReq.REQ_MINIMUM_ENEMY_MINIONS] = 1;
            cards.Add("TTN_932", new CardDef(consume, new Power
            {
                PowerTask = new DecisionSpellTask("wave8/TTN_932/v1",
                    new SelectEntityThenContinueTask(new SelectorSpec(SelectorSource.Board, SelectorSide.Enemy, cardType: CardType.MINION)),
                    EffectContext.Task(ctx =>
                    {
                        if (ctx.TargetId is int friendly) ctx.Destroy(friendly);
                        return ctx.LastChosenEntityId == 0 ? TaskState.COMPLETE : ctx.Destroy(ctx.LastChosenEntityId);
                    }))
            }));

            // ETC_316 SPELL 4 (Priest, Shadow): choose two enemy minions; they fight; copies of any that die go to your hand
            var fight = Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET);
            fight[PlayReq.REQ_MINIMUM_ENEMY_MINIONS] = 2;
            cards.Add("ETC_316", new CardDef(fight, new Power
            {
                PowerTask = new DecisionSpellTask("wave8/ETC_316/v1",
                    new SelectEntityThenContinueTask(new SelectorSpec(SelectorSource.Board, SelectorSide.Enemy, cardType: CardType.MINION,
                        excludePlayTarget: true, ifEmpty: EmptySelectorAction.StopRecipe)),
                    EffectContext.Task(ctx =>
                    {
                        int first = ctx.TargetId ?? 0, second = ctx.LastChosenEntityId;
                        return ctx.RunLegacy(new CustomTask((g, c, s, t, stack) => FightOverMe(g, c, s, first, second)));
                    }))
            }));

            // TTN_718 MINION 3 4/3 (Neutral, Dragon): Battlecry: get a random card from your starting hand (TurnQueueRules.StartingHand,
            // recorded after the mulligan when a starting deck holds a Starlight Whelp: Wave8Rules.CapturesOpening)
            cards.Add("TTN_718", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, TurnQueueRules.StartingHand(controller));
                    if (pick != null) Give(controller, source, pick);
                })
            }));

            // TTN_330 MINION 8 6/10 (Neutral): Rush. Whenever this attacks a minion, put it in your hand. Deathrattle: move any in your
            // hand to your opponent's (Wave8Rules.KologarnSteal / KologarnReturn: the cards are marked with the Kologarn that took them)
            cards.Add("TTN_330", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = Cust((game, controller, source, target) =>
                        Wave8Rules.KologarnSteal(game, (Minion)source, game.CurrentEventData?.EventTarget))
                },
                DeathrattleTask = Cust((game, controller, source, target) => Wave8Rules.KologarnReturn(game, controller, source))
            }));

            // VAC_523 MINION 3 2/3 (Neutral): Battlecry: craft a custom 1-Cost Potion (as Kazakus, always 1-Cost: two choices among the
            // nine 1-Cost ingredients, three offers each, the second without the first pick; Mixologist's Special VAC_523t)
            cards.Add("VAC_523", new CardDef(new Power
            {
                PowerTask = new DecisionBattlecryTask("wave8/VAC_523/v1",
                    new DiscoverThenContinueTask(MixFirst),
                    new CustomTask((g, c, s, t, stack) => stack.Number1 = stack.Playables.Last().Card.AssetId),
                    new DiscoverThenContinueTask(MixSecond),
                    new CustomTask(Mix))
            }));
            cards.Add("VAC_523t", new CardDef(new Power()) { Configure = card => card.Implemented = true });

            // BAR_079 MINION 4 3/3 (Neutral, Legendary): Battlecry: if your deck has no 4-Cost cards, build a custom Golem (choose its
            // Cost, then a keyword among three of six, then an effect among three of the six of that Cost; the Golem goes to your hand)
            cards.Add("BAR_079", new CardDef(new Power
            {
                PowerTask = new DecisionBattlecryTask("wave8/BAR_079/v1",
                    EffectContext.Task(ctx =>
                    {
                        bool none = true;
                        ctx.RunLegacy(new CustomTask((g, c, s, t, stack) => none = !c.DeckZone.Any(card => card.Cost == 4)));
                        return none ? TaskState.COMPLETE : TaskState.STOP;
                    }),
                    new DiscoverThenContinueTask(Golems[0], Golems[1], Golems[2]),
                    new CustomTask((g, c, s, t, stack) => stack.Number1 = stack.Playables.Last().Card.AssetId),
                    new DiscoverThenContinueTask(GolemSecond),
                    new CustomTask((g, c, s, t, stack) => stack.Number2 = stack.Playables.Last().Card.AssetId),
                    new DiscoverThenContinueTask(GolemThird),
                    new CustomTask(BuildGolem))
            }));
            foreach (string id in Golems.Concat(GolemKeywords).Concat(new[] { "BAR_079t14", "BAR_079t14b", "BAR_079t14c" }))
                cards.Add(id, new CardDef(new Power()) { Configure = card => card.Implemented = true });
            // The Battlecries of the third choices (run with the Golem as their source)
            cards.Add("BAR_079t10", new CardDef(new Power { PowerTask = new AddEnchantmentTask("BAR_079t10e", EntityType.MINIONS_NOSOURCE) }));
            cards.Add("BAR_079t10b", new CardDef(new Power { PowerTask = new AddEnchantmentTask("BAR_079t10be", EntityType.MINIONS_NOSOURCE) }));
            cards.Add("bar_079t10c", new CardDef(new Power { PowerTask = new AddEnchantmentTask("BAR_079t10ce", EntityType.MINIONS_NOSOURCE) }));
            cards.Add("BAR_079t10e", PlusPlus(1));
            cards.Add("BAR_079t10be", PlusPlus(2));
            cards.Add("BAR_079t10ce", PlusPlus(4));
            cards.Add("BAR_079t11", new CardDef(new Power { PowerTask = new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT) }));
            cards.Add("BAR_079t12", new CardDef(new Power { PowerTask = EnemyMinions(1, (g, s, m) => g.Facts.Freeze(m, s)) }));
            cards.Add("BAR_079t12b", new CardDef(new Power { PowerTask = EnemyMinions(2, (g, s, m) => g.Facts.Freeze(m, s)) }));
            cards.Add("BAR_079t12c", new CardDef(new Power { PowerTask = EnemyMinions(0, (g, s, m) => g.Facts.Freeze(m, s)) }));
            cards.Add("BAR_079t13", new CardDef(new Power { PowerTask = EnemyMinions(1, (g, s, m) => Generic.DamageCharFunc((IPlayable)s, m, 3, false)) }));
            cards.Add("BAR_079t13b", new CardDef(new Power { PowerTask = EnemyMinions(2, (g, s, m) => Generic.DamageCharFunc((IPlayable)s, m, 3, false)) }));
            cards.Add("BAR_079t13c", new CardDef(new Power { PowerTask = EnemyMinions(0, (g, s, m) => Generic.DamageCharFunc((IPlayable)s, m, 3, false)) }));
            cards.Add("BAR_079t15", new CardDef(new Power { PowerTask = new DrawTask() }));
            cards.Add("BAR_079t15b", new CardDef(new Power { PowerTask = new DrawTask(2) }));
            cards.Add("BAR_079t15c", new CardDef(new Power { PowerTask = new DrawTask(4) }));
        }
    }
}
