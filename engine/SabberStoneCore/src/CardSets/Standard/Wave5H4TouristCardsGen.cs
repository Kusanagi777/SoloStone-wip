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
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M16CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M17CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H4: the Tourist cards (Perils in Paradise). Tourist itself is a deck-building rule (a card of another class
    /// allowed in a deck, one per deck): the engine checks no deck contents against a class, so the cards are written for their own
    /// text and the deck rule is left to the owner (Actions/TouristRules). Comments: id, type, cost, the effect.
    /// </summary>
    public static class Wave5H4TouristCardsGen
    {
        private static bool IsBattlecry(IPlayable p) => p is Minion && p.Card[GameTag.BATTLECRY] == 1;

        private static void SwapStats(Game game, IEntity source, Minion a, Minion b)
        {
            if (a == null || b == null || a == b || Dead(a) || Dead(b)) return;
            int aa = a.AttackDamage, ah = a.Health, ba = b.AttackDamage, bh = b.Health;
            Enchant(game, "VAC_957e", source, a, ba, bh);
            Enchant(game, "VAC_957e", source, b, aa, ah);
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // VAC_336 MINION 2 (Rogue, Legendary): Battlecry: Discover a Hero card from the past (from another class)
            cards.Add("VAC_336", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PastPool(source, CardType.HERO, c => OtherClassCard(controller, c)))))
            }));
            // VAC_340 MINION 6 (Druid, Legendary): Taunt. At the end of your turn, eat a minion in the enemy's deck to gain +2/+2
            cards.Add("VAC_340", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, controller.Opponent.DeckZone.Where(p => p is Minion).ToList());
                        if (pick == null) return;
                        controller.Opponent.DeckZone.Remove(pick);
                        Enchant(game, "VAC_340e", source, source);
                    })
                }
            }));
            cards.Add("VAC_340e", PlusPlus(2));
            // VAC_413 MINION 5 (Warrior, Legendary): At the end of your turn, get a 2/3 Crocolisk. Deathrattle: give all minions in your hand +2/+3
            cards.Add("VAC_413", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("VAC_413t")))
                },
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.HandZone.Where(p => p is Minion).ToArray()) Enchant(game, "VAC_413e3", source, m);
                })
            }));
            cards.Add("VAC_413e3", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3)) }));
            cards.Add("VAC_413t", new CardDef());
            // VAC_424 MINION 4 (Paladin, Legendary): After you cast a spell, summon a random 2-Cost minion and give it Divine Shield
            cards.Add("VAC_424", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 2));
                        var minion = pick == null ? null : Summon(game, controller, source, pick.Id);
                        if (minion != null) minion.HasDivineShield = true;
                    })
                }
            }));
            // VAC_437 MINION 4 (Shaman, Legendary, Naga): Battlecry: draw a spell of each spell school
            cards.Add("VAC_437", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var schools = controller.DeckZone.Where(p => p is Spell && p.Card[GameTag.SPELL_SCHOOL] != 0)
                        .GroupBy(p => p.Card[GameTag.SPELL_SCHOOL]).OrderBy(g => g.Key).Select(g => g.Key).ToList();
                    foreach (int school in schools) DrawWhere(game, controller, p => p is Spell && p.Card[GameTag.SPELL_SCHOOL] == school);
                })
            }));
            // VAC_450 MINION 3 (Demon Hunter, Legendary, Murloc): After a friendly minion dies, summon a random minion that costs (1) more
            cards.Add("VAC_450", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me is Minion),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target == null) return;
                        int cost = target.Card.Cost + 1;
                        var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost));
                        if (pick != null) Summon(game, controller, source, pick.Id);
                    })
                }
            }));
            // VAC_501 MINION 5 (Priest, Legendary): Damage your hero takes on your turn is redirected to a random enemy (Character.TakeDamage, TouristRules)
            cards.Add("VAC_501", new CardDef(new Power()) { Configure = card => card.Implemented = true });
            // VAC_503 MINION 4 (Death Knight, Legendary, Naga): Your Deathrattles trigger twice. After you play a Deathrattle minion, destroy it
            cards.Add("VAC_503", new CardDef(new Power
            {
                Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.EXTRA_MINION_DEATHRATTLES_BASE, EffectOperator.SET, 1)),
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me is Minion m && m.Card.Deathrattle),
                    SingleTask = Cust((game, controller, source, target) => { if (target is Minion m && !Dead(m)) m.Destroy(); })
                }
            }));
            cards.Add("VAC_503e", new CardDef());
            // VAC_507 MINION 5 (Paladin, Legendary): Your spells that cost (2) or less cast twice (RepeatRules.TwoOrLess)
            cards.Add("VAC_507", new CardDef(new Power()) { Configure = card => { card.Implemented = true; RepeatRules.Declare(card, RepeatRules.TwoOrLess); } });
            cards.Add("VAC_507e", new CardDef());
            // VAC_519 MINION 5 (Mage, Legendary): Battlecry: in 3 turns, replay every spell you've cast between now and then (the objective VAC_519t3)
            cards.Add("VAC_519", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var vista = ObjectiveRules.Install((Spell)Entity.FromCard(controller, Cards.FromId("VAC_519t3")));
                    if (vista != null) vista[GameTag.TAG_SCRIPT_DATA_NUM_2] = CastSpells(game, controller).Count;
                })
            }) { Configure = card => card.ConsumesHistory = true });
            cards.Add("VAC_519t3", new CardDef
            {
                Configure = card =>
                {
                    card.ConsumesHistory = true;
                    ObjectiveRules.Declare(card, 3, Cust((game, controller, source, target) =>
                    {
                        var spells = CastSpells(game, controller).Skip(source[GameTag.TAG_SCRIPT_DATA_NUM_2]).ToList();
                        foreach (var spell in spells) Recast(game, controller, spell, 0, null, false);
                    }), ownerEnd: false);
                }
            });
            // VAC_957 MINION 3 (Priest, Legendary): Battlecry: choose 2 minions; swap their stats (VAC_957e). The first is the battlecry's target, the second a choice among the others
            var volSecond = Follow("VAC_957b", (g, c, s, chosen, d) =>
            {
                if (chosen is Minion b && g.IdEntityDic.TryGetValue(d[0], out var first)) SwapStats(g, s, first as Minion, b);
            });
            cards.Add("VAC_957", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion a) || Dead(a)) return;
                    var rest = game.Minions.Where(m => m != source && m != a && !Dead(m) && !m.Untouchable).Select(m => m.Id).ToList();
                    if (rest.Count == 0) return;
                    if (rest.Count == 1) { SwapStats(game, source, a, game.IdEntityDic[rest[0]] as Minion); return; }
                    Generic.CreateChoice.Invoke(controller, source, ChoiceType.GENERAL, ChoiceAction.STACK, rest);
                    controller.Choice.AfterChooseTask = FollowUp(volSecond, new[] { a.Id });
                })
            }));
            cards.Add("VAC_957e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0), Effects.SetMaxHealth(0)) { UseScriptTag = true } }));
            // WORK_013 MINION 3 (Demon Hunter/Hunter, Elemental): Battlecry: give +1/+1 to all other Battlecry minions in your hand, deck and battlefield
            cards.Add("WORK_013", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var all = controller.HandZone.Concat(controller.DeckZone).Concat(controller.BoardZone.Cast<IPlayable>()).Where(p => p != source && IsBattlecry(p)).ToArray();
                    foreach (var p in all) Enchant(game, "WORK_013e", source, p);
                })
            }));
            cards.Add("WORK_013e", PlusPlus(1));
            // WORK_063 MINION 6 (Mage? Rogue Tourist): Battlecry: swap the Costs of the lowest and highest Cost spells in your hand (WORK_063e)
            cards.Add("WORK_063", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var spells = controller.HandZone.Where(p => p is Spell).ToList();
                    if (spells.Count < 2) return;
                    var low = spells.First(p => p.Cost == spells.Min(x => x.Cost));
                    var high = spells.First(p => p.Cost == spells.Max(x => x.Cost));
                    if (low == high) return;
                    int lowCost = low.Cost, highCost = high.Cost;
                    Enchant(game, "WORK_063e", source, low, highCost);
                    Enchant(game, "WORK_063e", source, high, lowCost);
                })
            }));
            cards.Add("WORK_063e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } }));
        }
    }
}
