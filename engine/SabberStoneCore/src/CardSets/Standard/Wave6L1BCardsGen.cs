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
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M16CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L1, part B: the spells (Drinks, Choose Thrice, the Brochures that flip each turn, Burndown...).</summary>
    public static class Wave6L1BCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // VAC_508 SPELL 2 (Druid): gain 2 Mana Crystals next turn only (the next-turn Mana of TemporaryRules)
            cards.Add("VAC_508", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    TemporaryRules.NextTurnMana(controller);
                    TemporaryRules.NextTurnMana(controller);
                })
            }));

            // VAC_558 SPELL 10 (Paladin, Epic): summon three 5/5 Pirates; costs (1) less for each spell you've cast on characters this game
            cards.Add("VAC_558", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.PlayHistory.Count(e => e.SourceCard != null && e.SourceCard.Type == CardType.SPELL && e.TargetCard != null)),
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++) Summon(game, controller, source, "VAC_558t", SummonSide.SPELL);
                })
            }));
            cards.Add("VAC_558t", new CardDef());

            // VAC_907 SPELL 8 (Druid, Epic): Choose Thrice - draw 2 cards; gain 5 Armor; refresh 3 Mana Crystals
            var starsOptions = new[] { "VAC_907t1", "VAC_907t2", "VAC_907t3" };
            var stars = ChooseThrice("VAC_907", starsOptions, (game, controller, source, id) =>
            {
                if (id == "VAC_907t1") { Generic.Draw(controller); Generic.Draw(controller); }
                else if (id == "VAC_907t2") Run(new ArmorTask(5), game, controller, source);
                else controller.UsedMana = Math.Max(0, controller.UsedMana - 3);
            });
            cards.Add("VAC_907", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => OfferThrice(game, controller, source, starsOptions, 3, stars, "VAC_907")) }));
            foreach (string id in starsOptions) cards.Add(id, new CardDef());

            // VAC_916 SPELL 1 (Paladin): Drink x3, give a character Divine Shield (the "Cold One" row is the text's earlier form: +1 Attack when it
            // already had one; the current card has no such effect)
            AddDrink(cards, new[] { "VAC_916", "VAC_916t2", "VAC_916t3" }, AnyTarget, (game, controller, source, target) =>
            {
                if (target is ICharacter c) c[GameTag.DIVINE_SHIELD] = 1;
            });

            // WORK_001 SPELL 4 (Paladin, Rare): discover two minions that cost (5) or less; they gain each other's Attack and Health
            Action<Game, Controller, IEntity, IPlayable, int[]> trust = null;
            trust = Follow("WORK_001", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                if (data == null || data.Length == 0 || data[0] == 0)
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost <= 5 && !c.IsSameCardAs(chosen.Card));
                    DiscoverToHand(game, controller, source, Offer(game, pool), trust, new[] { chosen.Id });
                    return;
                }
                if (!game.IdEntityDic.TryGetValue(data[0], out var other) || !(other is Minion first) || !(chosen is Minion second)) return;
                int a1 = first.AttackDamage, h1 = first.Health, a2 = second.AttackDamage, h2 = second.Health;
                Enchant(game, "WORK_001e", source, first, a2, h2);
                Enchant(game, "WORK_001e2", source, second, a1, h1);
            });
            cards.Add("WORK_001", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost <= 5)), trust, new[] { 0 }))
            }));
            cards.Add("WORK_001e", ScriptStats);
            cards.Add("WORK_001e2", ScriptStats);

            // WORK_007 SPELL 2 (Warlock, Rare): Tradeable, Temporary; destroy a minion
            cards.Add("WORK_007", new CardDef(MinionTarget, new Power
            {
                HandEntryTask = Cust((game, controller, source, target) => MakeTemporary((IPlayable)source)),
                PowerTask = Cust((game, controller, source, target) => (target as Minion)?.Destroy())
            }));

            // WORK_014 SPELL 2 (Demon Hunter, Rare): Lifesteal; deal $4 damage to a minion; put a random Demon that costs (5) or more on top of your deck
            cards.Add("WORK_014", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Dmg(source, c, 4, true);
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost >= 5 && c.IsRace(Race.DEMON));
                    if (pool.Length > 0) AddOnTop(controller, source, PickOne(game, pool));
                })
            }));

            // The Brochures: each flips into the other at the start of each of its owner's turns while in the hand
            // WORK_017 SPELL 2 (Priest, Rare): give a minion Immune this turn and +2/+2 (WORK_017e, WORK_017e2); flips into Gilneas Brochure
            cards.Add("WORK_017", Brochure("WORK_017t", MinionTarget, (game, controller, source, target) =>
            {
                if (!(target is Minion m)) return;
                Enchant(game, "WORK_017e", source, m);
                Enchant(game, "WORK_017e2", source, m);
            }));
            cards.Add("WORK_017e", new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } }));
            cards.Add("WORK_017e2", PlusPlus(2));
            // WORK_017t SPELL 2: silence a minion and give it -2/-2 (WORK_017te)
            cards.Add("WORK_017t", Brochure("WORK_017", MinionTarget, (game, controller, source, target) =>
            {
                if (!(target is Minion m)) return;
                m.Silence();
                Enchant(game, "WORK_017te", source, m);
            }));
            cards.Add("WORK_017te", PlusPlus(-2));
            // WORK_030 SPELL 2 (Shaman, Rare): deal $3 damage to a minion and Freeze its neighbors; flips into Blackrock Brochure
            cards.Add("WORK_030", Brochure("WORK_030t", MinionTarget, (game, controller, source, target) =>
            {
                if (!(target is Minion m)) return;
                var neighbours = Wave5H1CardsGen.Neighbours(m).ToArray();
                Dmg(source, m, 3, true);
                foreach (var n in neighbours) n.IsFrozen = true;
            }));
            // WORK_030t SPELL 2: deal $3 damage to a minion and $1 to its neighbors
            cards.Add("WORK_030t", Brochure("WORK_030", MinionTarget, (game, controller, source, target) =>
            {
                if (!(target is Minion m)) return;
                var neighbours = Wave5H1CardsGen.Neighbours(m).ToArray();
                Dmg(source, m, 3, true);
                foreach (var n in neighbours) Dmg(source, n, 1, true);
            }));
            // WORK_050 SPELL 4 (Druid): draw two minions and give them +2/+2 (WORK_050e); flips into Dalaran Brochure
            cards.Add("WORK_050", Brochure("WORK_050t", null, (game, controller, source, target) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion);
                    if (drawn != null) Enchant(game, "WORK_050e", source, drawn);
                }
            }));
            cards.Add("WORK_050e", PlusPlus(2));
            // WORK_050t SPELL 4: draw two spells; they cost (1) less
            cards.Add("WORK_050t", Brochure("WORK_050", null, (game, controller, source, target) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    var drawn = DrawWhere(game, controller, p => p is Spell);
                    if (drawn is Playable pl) CostRules.AddModifier(pl, EffectOperator.SUB, 1);
                }
            }));

            // WORK_024 SPELL 2 (Druid, Rare): get two 3/3 Bears with Taunt; each turn they are in your hand they gain +1/+1
            cards.Add("WORK_024", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    AddCardToHand(controller, Cards.FromId("WORK_024t"));
                    AddCardToHand(controller, Cards.FromId("WORK_024t"));
                })
            }));
            cards.Add("WORK_024t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    SingleTask = Cust((game, controller, source, target) => Enchant(game, "WORK_024te", source, source))
                }
            }));
            cards.Add("WORK_024te", PlusPlus(1));

            // WORK_026 SPELL 3 (Mage, Rare): draw 3 cards and light them on fire; in 3 turns any still in hand are destroyed
            cards.Add("WORK_026", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var drawn = Generic.Draw(controller);
                        if (drawn != null && drawn.Zone == controller.HandZone) Enchant(game, "WORK_026e2", source, drawn);
                    }
                })
            }));
            cards.Add("WORK_026e", new CardDef());
            cards.Add("WORK_026e3", new CardDef());
            cards.Add("WORK_026e2", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        e[GameTag.TAG_SCRIPT_DATA_NUM_2] = e[GameTag.TAG_SCRIPT_DATA_NUM_2] + 1;
                        if (e[GameTag.TAG_SCRIPT_DATA_NUM_2] < 3) return;
                        if (e.Target is IPlayable card && card.Zone == controller.HandZone) DestroyCard(game, card);
                        e.Remove();
                    })
                }
            }));

            // VAC_926 SPELL 6 (Demon Hunter, Epic): summon 2 minions from your deck and give them Rush; they go back at the end of your turn (VAC_926e)
            cards.Add("VAC_926", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var pick = PickOne(game, DeckMinions(controller));
                        var m = SummonFromDeck(game, controller, source, pick, SummonSide.SPELL);
                        if (m == null) continue;
                        Wave4M17CardsGen.GrantRush(m);
                        Enchant(game, "VAC_926e", source, m);
                    }
                })
            }));
            cards.Add("VAC_926e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Enchantment e && e.Target is Minion m && m.Zone == controller.BoardZone && !m.ToBeDestroyed)
                            new MoveToDeck(EntityType.STACK).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable> { m } });
                    })
                }
            }));

            // VAC_955 MINION 3 3/3 (Dragon, Legendary): Battlecry: get a 2-Cost Cheese that summons three 1-Cost minions; it upgrades each turn
            cards.Add("VAC_955", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("VAC_955t"))) }));
            // VAC_955t SPELL 2 (Legendary): summon three random @-Cost minions (@ upgrades each turn in your hand)
            cards.Add("VAC_955t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int cost = Math.Max(1, source[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    for (int i = 0; i < 3; i++) SummonRandomCost(game, controller, source, c => c.Cost == cost, SummonSide.SPELL);
                }),
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    SingleTask = Cust((game, controller, source, target) => Upgrade((IPlayable)source))
                }
            }));

            // WORK_070 SPELL 2 (Death Knight): Discover a card from your deck; spend 5 Corpses to copy it (the copy dies at the end of turn, WORK_070e)
            cards.Add("WORK_070", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => true, (game, controller, source, chosen) =>
                {
                    if (chosen == null) return;
                    DrawChosen(controller, chosen);
                    if (!CorpseRules.TrySpend(controller, 5, source)) return;
                    var copy = AddCardToHand(controller, chosen.Card);
                    MakeTemporary(copy);
                })
            }));
            cards.Add("WORK_070e", new CardDef());
        }

        /// <summary>A Brochure: casts its effect, and flips into the other Brochure at the start of each of its owner's turns while in the hand.</summary>
        private static CardDef Brochure(string other, Dictionary<PlayReq, int> reqs, Action<Game, Controller, IEntity, IPlayable> body)
        {
            var power = new Power
            {
                PowerTask = Cust(body),
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    SingleTask = Cust((game, controller, source, target) => HandProgressRules.TransformHeld((IPlayable)source, Cards.FromId(other)))
                }
            };
            return reqs == null ? new CardDef(power) : new CardDef(reqs, power);
        }
    }
}
