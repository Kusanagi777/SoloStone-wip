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
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M6CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M6: the Alterac Valley objectives ("Lasts 3 turns": ObjectiveRules, as AV_400 and AV_661 of wave 3) and the
    /// cards that need one of the engine's existing rules (StatGainRules, the play history, the captured Deathrattle).
    /// </summary>
    public static class Wave4M6AlteracCCardsGen
    {
        /// <summary>An objective whose effect runs at the end of each of its owner's three turns.</summary>
        private static CardDef EndOfTurnObjective(ISimpleTask effect) => new CardDef
        {
            Configure = card => ObjectiveRules.Declare(card, 3, effect, ownerEnd: true, everyTick: true)
        };

        /// <summary>A Beast of the deck summoned with Rush; if it kills a minion this turn the effect repeats (AV_336e on it).</summary>
        private static void IchmanSummon(Game game, Controller controller, IEntity source)
        {
            var pick = PickOne(game, DeckMinions(controller).Where(m => m.Card.IsRace(Race.BEAST)).ToList());
            var beast = SummonFromDeck(game, controller, source, pick, SummonSide.DEFAULT);
            if (beast != null) TurnEffect(game, source, beast, "AV_336e");
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // AV_147 SPELL 2 (Hunter, objective): at the end of your turn, draw a Secret and set its Cost to (1) (AV_147e); lasts 3 turns
            cards.Add("AV_147", EndOfTurnObjective(Cust((game, controller, source, target) =>
            {
                var drawn = DrawWhere(game, controller, p => p is Spell s && s.IsSecret);
                if (drawn != null) Enchant(game, "AV_147e", source, drawn);
            })));
            cards.Add("AV_147e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) }));
            // AV_268 SPELL 4 (Shaman, objective): at the end of your turn, summon a 3/4 Elemental that Freezes (AV_257t)
            cards.Add("AV_268", EndOfTurnObjective(Cust((game, controller, source, target) => Summon(game, controller, source, "AV_257t", SummonSide.SPELL))));
            // AV_290 SPELL 10 (Mage, objective): at the end of your turn, cast another spell from your deck
            cards.Add("AV_290", EndOfTurnObjective(Cust((game, controller, source, target) =>
            {
                var pick = PickOne(game, controller.DeckZone.Where(p => p is Spell).ToList());
                if (pick == null) return;
                var card = pick.Card;
                Generic.RemoveFromZone.Invoke(controller, pick);
                Recast(game, controller, card, 0, null, true);
            })));
            // AV_344 SPELL 4 (Paladin, objective): after you summon a minion, give it +2/+2 (AV_344e); lasts 3 turns (counted at the start of your turns)
            cards.Add("AV_344", new CardDef
            {
                Configure = card =>
                {
                    ObjectiveRules.Declare(card, 3, null, ownerEnd: false);
                    card.Power.Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        Condition = SelfCondition.IsMinion,
                        SingleTask = new AddEnchantmentTask("AV_344e", EntityType.EVENT_SOURCE)
                    };
                }
            });
            cards.Add("AV_344e", PlusPlus(2));
            // AV_360 SPELL 3 (Druid, objective): at the end of your turn, summon a 2/2 Wolf with Stealth (AV_211t)
            cards.Add("AV_360", EndOfTurnObjective(Cust((game, controller, source, target) => Summon(game, controller, source, "AV_211t", SummonSide.SPELL))));
            // AV_657 SPELL 3 (Warlock, objective): at the end of your turn, destroy your lowest Attack minion to summon a 4/4 Shade (AV_657t)
            cards.Add("AV_657", EndOfTurnObjective(Cust((game, controller, source, target) =>
            {
                var minions = controller.BoardZone.Where(m => !m.ToBeDestroyed).ToList();
                if (minions.Count == 0) return;
                int low = minions.Min(m => m.AttackDamage);
                var pick = PickOne(game, minions.Where(m => m.AttackDamage == low).ToList());
                pick.Destroy();
                game.DeathProcessingAndAuraUpdate();
                Summon(game, controller, source, "AV_657t", SummonSide.SPELL);
            })));
            cards.Add("AV_657t", new CardDef());
            // AV_660 SPELL 2 (Warrior, objective): at the end of your turn, deal 1 damage to all minions
            cards.Add("AV_660", EndOfTurnObjective(new DamageTask(1, EntityType.ALLMINIONS, true)));
            // AV_664 SPELL 3 (Priest, objective): at the end of your turn, give your minions +2 Health (AV_664e2)
            cards.Add("AV_664", EndOfTurnObjective(Cust((game, controller, source, target) => EnchantAll(game, "AV_664e2", source, controller.BoardZone.ToList()))));
            cards.Add("AV_664e2", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) }));

            // AV_284 MINION 5/?/6 (Mage, Legendary): Battlecry: draw 2 spells; swap their Costs with this minion's stats: the first spell's Cost and this
            // minion's Attack, the second's and its Health (AV_284e on the spell, AV_284e2 and AV_284e3 on the minion)
            cards.Add("AV_284", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion me)) return;
                    int attack = me.AttackDamage, health = me.Health;
                    var first = DrawWhere(game, controller, p => p is Spell);
                    var second = DrawWhere(game, controller, p => p is Spell);
                    if (first != null)
                    {
                        int cost = first.Cost;
                        Enchant(game, "AV_284e", source, first, attack);
                        Enchant(game, "AV_284e2", source, me, cost);
                    }
                    if (second != null)
                    {
                        int cost = second.Cost;
                        Enchant(game, "AV_284e", source, second, health);
                        Enchant(game, "AV_284e3", source, me, cost);
                    }
                })
            }));
            cards.Add("AV_284e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } }));
            cards.Add("AV_284e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0)) { UseScriptTag = true } }));
            cards.Add("AV_284e3", new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(0)) { UseScriptTag = true } }));
            // AV_345 MINION 2/2/3 (Paladin, Legendary, Rush): whenever this minion gains Attack or Health, double that amount, wherever it is
            // (StatGainRules; the extra gain is AV_139e's stat row, ignored on its own gain)
            cards.Add("AV_345", new CardDef(new Power())
            {
                Configure = card =>
                {
                    card.Implemented = true;
                    card.ExcludeFromLegacyRandomPools = true;
                    StatGainRules.DeclareListener(card, (saidan, gain) =>
                    {
                        if (gain.TargetId != saidan.Id || gain.EffectId == "AV_139e") return;
                        Generic.AddEnchantmentBlock(saidan.Game, Cards.FromId("AV_139e"), saidan, saidan, gain.Attack, gain.Health);
                    });
                }
            });
            // AV_210 MINION 3/3/4 (Druid): Battlecry: cast the other choice from the last Choose One spell you've cast (the play history's option)
            cards.Add("AV_210", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var last = controller.PlayHistory.LastOrDefault(e => e.SourceCard.Type == CardType.SPELL && e.SourceCard.ChooseOne && e.SubOption > 0);
                    if (last.SourceCard == null) return;
                    int other = last.SubOption == 1 ? 2 : 1;
                    Recast(game, controller, last.SourceCard, other, null, true);
                })
            }));
            // AV_336 MINION 5/?/9 (Hunter, Legendary): Battlecry: summon a Beast from your deck with Rush (AV_336e); if it kills a minion this turn, repeat
            cards.Add("AV_336", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => IchmanSummon(game, controller, source)) }));
            cards.Add("AV_336e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Rush),
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.ENCHANTMENT_TARGET,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (game.CurrentEventData?.EventTarget is Minion victim && victim.IsDead && !controller.BoardZone.IsFull)
                            IchmanSummon(game, controller, source);
                    })
                }
            }));
            // AV_128 MINION 6/?/4 (Neutral, Beast): frozen until you cast a Fire spell (script data 1 once one was cast)
            cards.Add("AV_128", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(new SelfCondition(me => me[GameTag.TAG_SCRIPT_DATA_NUM_1] == 0), GameTag.FROZEN),
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventSource is Spell s && IsFireCard(s.Card)),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.TAG_SCRIPT_DATA_NUM_1] = 1;
                        if (source is Minion m) m.IsFrozen = false;
                    })
                }
            }));
            // AV_317 SPELL 4 (Warlock, Legendary): Discover a friendly Deathrattle minion that died this game; give your minions its Deathrattle (AV_317e)
            var av317 = Follow("AV_317", (g, c, s, chosen, d) =>
            {
                if (chosen == null) return;
                foreach (var minion in c.BoardZone.ToList())
                    Generic.AddEnchantmentBlock(g, Cards.FromId("AV_317e"), (IPlayable)s, minion, chosen.Id, 0, chosen.Id);
            });
            cards.Add("AV_317", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var dead = controller.GraveyardZone.OfType<Minion>().Where(m => m.Card.Deathrattle).GroupBy(m => m.Card.Identity).Select(g => g.Last()).ToList();
                    var offers = new List<IPlayable>();
                    while (dead.Count > 0 && offers.Count < 3)
                    {
                        var pick = PickOne(game, dead);
                        offers.Add(pick);
                        dead.Remove(pick);
                    }
                    if (offers.Count == 0) return;
                    Generic.CreateChoice.Invoke(controller, source, ChoiceType.GENERAL, ChoiceAction.STACK, offers.Select(m => m.Id).ToList());
                    controller.Choice.AfterChooseTask = FollowUp(av317);
                })
            }));
            cards.Add("AV_317e", new CardDef(new Power { DeathrattleTask = ActivateCapturedDeathrattleTask.Task }));
        }
    }
}
