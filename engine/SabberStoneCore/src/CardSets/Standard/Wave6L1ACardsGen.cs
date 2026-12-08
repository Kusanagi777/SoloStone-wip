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
    /// <summary>Cards wave 6, batch L1, part A: replays, upgrades, history counts, Drinks and the simple Perils in Paradise cards.</summary>
    public static class Wave6L1ACardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            _ = TopFollow;
            // VAC_321 MINION 7 2/10 (Elemental, Legendary): at the end of your turn, upgrade your Eruptions; Battlecry: shuffle 5 Eruptions into your deck
            cards.Add("VAC_321", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 5; i++)
                        if (controller.DeckZone.AddGenerated(Cards.FromId("VAC_321t"), source, shuffle: true) == null) break;
                }),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var p in controller.HandZone.Concat(controller.DeckZone).Where(p => p.Card.Id == "VAC_321t").ToArray()) Upgrade(p);
                    })
                }
            }));
            // VAC_321t SPELL 1 (Legendary): Casts When Drawn, deal @ damage to all enemies (@ = the card's upgrades, 1 to start)
            cards.Add("VAC_321t", new CardDef(new Power
            {
                TopdeckTask = Cust((game, controller, source, target) =>
                {
                    int amount = Math.Max(1, source[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    foreach (var e in LivingEnemies(controller)) Dmg(source, e, amount, true);
                })
            }));

            // VAC_333 MINION 4 4/4 (Rogue, Pirate): Battlecry: replay the last card you played from another class
            cards.Add("VAC_333", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = controller.PlayHistory.Count - 1; i >= 0; i--)
                    {
                        var entry = controller.PlayHistory[i];
                        if (entry.SourceId == source.Id || !OtherClassCard(controller, entry.SourceCard) || !Playable(entry.SourceCard)) continue;
                        Replay(game, controller, source, entry.SourceCard);
                        break;
                    }
                })
            }));

            // VAC_337 MINION 3 2/4 (Warrior): Tradeable, Taunt; when you draw this, get a copy of it
            cards.Add("VAC_337", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) => AddCopyToHand(game, controller, source.Card))
                }
            }));

            // VAC_338 SPELL 1 (Warrior): Drink x3, give a minion in your hand +2/+1 (a random one: the card has no target)
            AddDrink(cards, new[] { "VAC_338", "VAC_338t", "VAC_338t2" }, null, (game, controller, source, target) =>
            {
                var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                if (pick != null) Enchant(game, "VAC_338e", source, pick);
            });
            cards.Add("VAC_338e", Stats(2, 1));

            // VAC_341 MINION 4 3/4 (Warrior, Beast): Battlecry: destroy an enemy minion with Attack less than or equal to this minion's
            cards.Add("VAC_341", new CardDef(OptionalEnemyMinion, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m && source is Minion me && m.AttackDamage <= me.AttackDamage) m.Destroy();
                })
            })
            {
                Configure = card => card.SourceTargetingPredicate = (me, t) => t is Minion m && me is Minion self && m.AttackDamage <= self.AttackDamage
            });

            // VAC_406 MINION 4 3/5 (Taunt): Deathrattle: ALL other minions fall asleep (summoning sickness: they cannot attack until their owner's next turn)
            cards.Add("VAC_406", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in game.Player1.BoardZone.Concat(game.Player2.BoardZone).Where(m => m.Id != source.Id).ToArray())
                    {
                        m.IsExhausted = true;
                        m[GameTag.EXHAUSTED] = 1;
                    }
                })
            }));
            cards.Add("VAC_406e", new CardDef());

            // VAC_407 MINION 3 3/3 (Hunter, Beast): Battlecry: repeat the last spell you cast at an enemy (at a random enemy if possible)
            cards.Add("VAC_407", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = controller.PlayHistory.Count - 1; i >= 0; i--)
                    {
                        var entry = controller.PlayHistory[i];
                        if (entry.SourceCard == null || entry.SourceCard.Type != CardType.SPELL || entry.TargetController == 0
                            || entry.TargetController == entry.SourceController) continue;
                        Replay(game, controller, source, entry.SourceCard, preferEnemies: true);
                        break;
                    }
                })
            }));

            // VAC_415 MINION 7 4/5 (Hunter, Beast, Legendary): Battlecry: repeat each card you played last turn
            cards.Add("VAC_415", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var played = game.HistoryFacts.Query.Plays().Where(f => f.ControllerId == controller.Id && f.Turn == game.Turn - 2
                        && f.EntityId != source.Id && f.DefinitionKnown).OrderBy(f => f.Sequence).Select(FactCard).Where(Playable).ToArray();
                    foreach (var card in played) Replay(game, controller, source, card);
                })
            }) { Configure = UsesHistory });

            // VAC_418 MINION 5 5/5 (Priest, Naga): Taunt; costs (1) less for each time your hero has taken damage on your turn
            cards.Add("VAC_418", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => OwnTurnHeroDamage(p.Controller).Count()) }) { Configure = UsesHistory });

            // VAC_426 MINION 4 4/3 (Death Knight, Pirate, Legendary): Deathrattle: for the rest of the game, your minions have +1 Attack (VAC_426e on you)
            cards.Add("VAC_426", new CardDef(new Power { DeathrattleTask = new AddEnchantmentTask("VAC_426e", EntityType.CONTROLLER) }));
            cards.Add("VAC_426e", new CardDef(new Power { Aura = new Aura(AuraType.BOARD, Effects.Attack_N(1)) }));
            cards.Add("VAC_426e2", new CardDef());

            // VAC_427 SPELL 2 (Death Knight, Frost): deal $3 damage; spend 3 Corpses to return this to your hand at the end of your turn (VAC_427e)
            cards.Add("VAC_427", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Dmg(source, c, 3, true);
                    if (CorpseRules.TrySpend(controller, 3, source)) Enchant(game, "VAC_427e", source, controller);
                })
            }));
            cards.Add("VAC_427e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        AddCardToHand(controller, Cards.FromId("VAC_427"));
                        if (source is Enchantment e) e.Remove();
                    })
                }
            }));

            // VAC_431 SPELL 6 (Mage): draw a different spell; summon a random minion of that spell's Cost
            cards.Add("VAC_431", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Spell && !p.Card.IsSameCardAs(source.Card));
                    if (drawn == null) return;
                    int cost = drawn.Cost;
                    SummonRandomCost(game, controller, source, c => c.Cost == cost, SummonSide.SPELL);
                })
            }));

            // VAC_439 MINION 10 8/8: costs (2) less for each time you've used a Location this game
            cards.Add("VAC_439", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => 2 * LocationsUsed(p.Controller)) }) { Configure = UsesHistory });

            // VAC_440 MINION 3 2/3 (Pirate): enemy cards that didn't start in their deck cost (2) more
            cards.Add("VAC_440", new CardDef(new Power
            {
                Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(2))
                {
                    Condition = new SelfCondition(me => me is IPlayable p && !p.Game.HistoryFacts.Query.StartedInDeck(p.Id, p.Controller.Id))
                }
            }) { Configure = UsesHistory });

            // VAC_442 MINION 4 4/3 (Elemental): Battlecry: deal @ damage (1, improved by each turn in a row you've played an Elemental)
            cards.Add("VAC_442", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Dmg(source, c, 1 + OtherElementalStreak((IPlayable)source), false);
                })
            }) { Configure = UsesHistory });

            // VAC_444 MINION 3 3/3: Battlecry: choose three cards from your deck to put on top in that order
            cards.Add("VAC_444", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => OfferTop(game, controller, source, Array.Empty<int>()))
            }));

            // VAC_447 MINION 6 6/6 (Pirate): has Charge if this didn't start in your deck
            cards.Add("VAC_447", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(new SelfCondition(me => !me.Game.HistoryFacts.Query.StartedInDeck(me.Id, me.Controller.Id)), GameTag.CHARGE)
            }) { Configure = UsesHistory });

            // VAC_961 MINION 2 1/1 (Hunter, Beast): Battlecry: repeat the last 1-Cost card you played
            cards.Add("VAC_961", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var last = game.HistoryFacts.Query.Plays().Where(f => f.ControllerId == controller.Id && f.EntityId != source.Id && f.DefinitionKnown
                        && f.PaidCost == 1).OrderBy(f => f.Sequence).Select(FactCard).LastOrDefault(Playable);
                    if (last != null) Replay(game, controller, source, last);
                })
            }) { Configure = UsesHistory });
        }

        internal static int OtherElementalStreak(IPlayable p)
        {
            var game = p.Game;
            var turns = game.HistoryFacts.Query.Plays()
                .Where(f => f.ControllerId == p.Controller.Id && f.EntityId != p.Id && f.CardType == CardType.MINION && f.Races.Any(r => r == Race.ELEMENTAL || r == Race.ALL))
                .Select(f => f.Turn).ToHashSet();
            int turn = game.Turn, n = 0;
            if (!turns.Contains(turn)) turn -= 2;
            while (turn > 0 && turns.Contains(turn)) { n++; turn -= 2; }
            return n;
        }

        private static readonly Action<Game, Controller, IEntity, IPlayable, int[]> TopFollow = Follow("VAC_444", (game, controller, source, chosen, data) =>
        {
            var picked = data.ToList();
            if (chosen != null) picked.Add(chosen.Id);
            OfferTop(game, controller, source, picked.ToArray());
        });

        /// <summary>Overplanner: three rounds of a choice among three random deck cards (not the earlier picks); then the picks go on top, the first on top.</summary>
        private static void OfferTop(Game game, Controller controller, IEntity source, int[] picked)
        {
            var rest = controller.DeckZone.Where(p => !picked.Contains(p.Id)).ToList();
            if (picked.Length >= 3 || rest.Count == 0)
            {
                // The first pick ends on top: put the last pick first.
                foreach (int id in Enumerable.Reverse(picked))
                    if (game.IdEntityDic.TryGetValue(id, out var e) && e is IPlayable p && p.Zone == controller.DeckZone) MoveToTop(controller, p);
                return;
            }
            var offers = new List<int>();
            while (offers.Count < 3 && rest.Count > 0)
            {
                var pick = PickOne(game, rest);
                rest.Remove(pick);
                offers.Add(pick.Id);
            }
            if (offers.Count == 1) { OfferTop(game, controller, source, picked.Append(offers[0]).ToArray()); return; }
            Generic.CreateChoice(controller, source, ChoiceType.GENERAL, ChoiceAction.STACK, offers);
            controller.Choice.AfterChooseTask = FollowUp(TopFollow, picked, false);
        }
    }
}
