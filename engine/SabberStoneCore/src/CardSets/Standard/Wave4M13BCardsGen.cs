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
using static SabberStoneCore.CardSets.Standard.Wave4M8CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M6CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M13, part B: the minions of Showdown in the Badlands (WW_).</summary>
    public static class Wave4M13BCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Elementals(cards);
            Sludge(cards);
            Deathrattles(cards);
            Battlecries(cards);
            Dragons(cards);
            Others(cards);
        }

        private static void Elementals(Dictionary<string, CardDef> cards)
        {
            // WW_024 MINION 5/5 (Shaman, Elemental): if you played an Elemental last turn, summon two 3/3 Cows with Rush (WW_024t)
            cards.Add("WW_024", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.NumElementalsPlayedLastTurn == 0) return;
                    Summon(game, controller, source, "WW_024t");
                    Summon(game, controller, source, "WW_024t");
                })
            }));
            cards.Add("WW_024t", new CardDef());
            // WW_025 MINION 8/8 (class 12, Elemental): costs (1) less for each turn in a row you've played an Elemental
            cards.Add("WW_025", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => ElementalStreak(p)) }) { Configure = UsesHistory });
            // WW_326 MINION 4/3 (Shaman, Elemental): Rush, Overload (2); Battlecry: if you played an Elemental last turn, don't Overload
            cards.Add("WW_326", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.NumElementalsPlayedLastTurn > 0) controller.OverloadOwed = Math.Max(0, controller.OverloadOwed - 2);
                })
            }));
            // WW_397 MINION 3/4 (class 12, Elemental): Taunt, Deathrattle: deal 2 damage to all minions except friendly Elementals
            cards.Add("WW_397", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray())
                        if (m != source && !(m.Controller == controller && m.Card.IsRace(Race.ELEMENTAL))) Generic.DamageCharFunc((IPlayable)source, m, 2, false);
                })
            }));
            // WW_424 MINION 3/4 (Mage, Elemental): Battlecry: summon a copy of this for each turn in a row you've played an Elemental
            cards.Add("WW_424", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = ElementalStreak((IPlayable)source, true);
                    for (int i = 0; i < n && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, source.Card.Id);
                })
            }) { Configure = UsesHistory });
            // WW_428 MINION 4/3 (class 12, Elemental): Battlecry: if you played an Elemental last turn, discover any Elemental from the past (not Standard-legal)
            cards.Add("WW_428", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.NumElementalsPlayedLastTurn == 0) return;
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => IsElementalCard(c) && !Cards.IsFormatLegal(c, FormatType.FT_STANDARD));
                    DiscoverToHand(game, controller, source, Offer(game, pool));
                })
            }));
            // WW_440 MINION 6/8 (class 12, Elemental, Legendary): Taunt, Deathrattle: summon an Elemental and a Beast from your deck
            cards.Add("WW_440", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var race in new[] { Race.ELEMENTAL, Race.BEAST })
                    {
                        var pick = PickOne(game, controller.DeckZone.Where(p => p is Minion && p.Card.IsRace(race)).ToList());
                        if (pick != null) SummonFromDeck(game, controller, source, pick, SummonSide.DEATHRATTLE);
                    }
                })
            }));
        }

        private static void Sludge(Dictionary<string, CardDef> cards)
        {
            // WW_044t SPELL 3 (Barrel of Sludge): when played, discarded or destroyed, deal 4 damage to the lowest Health enemy (the destroyed case: DestroyCard)
            cards.Add("WW_044t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => BarrelBlast(game, controller, source, true)),
                Trigger = new Trigger(TriggerType.DISCARD)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) => BarrelBlast(game, controller, source))
                }
            }));
            // WW_041 MINION 3/2 (Warlock): Battlecry and Deathrattle: put a Barrel of Sludge on the bottom of your deck
            cards.Add("WW_041", new CardDef(new Power { PowerTask = BottomTask("WW_044t"), DeathrattleTask = BottomTask("WW_044t") }));
            // WW_042 MINION 7/? (Warlock, Demon): at the end of your turn, destroy the bottom 3 cards of your deck
            cards.Add("WW_042", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var card in BottomCards(controller, 3)) DestroyCard(game, card);
                    })
                }
            }));
            // WW_043 MINION 2/? (Warlock): Rush; whenever this takes damage, get a Barrel of Sludge and add one to the bottom of your deck
            cards.Add("WW_043", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        GiveBarrel(controller, source);
                        AddToBottom(game, controller, source, "WW_044t");
                    })
                }
            }));
            // WW_044 MINION 2/? (class 12): Deathrattle: get a Barrel of Sludge
            cards.Add("WW_044", new CardDef(new Power { DeathrattleTask = Cust((game, controller, source, target) => GiveBarrel(controller, source)) }));
        }

        private static void Deathrattles(Dictionary<string, CardDef> cards)
        {
            // WW_331 MINION 2/? (class 12, Tradeable... Deathrattle): get a Tradeable Snake Oil (WW_331t, no effect)
            cards.Add("WW_331", new CardDef(new Power { DeathrattleTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("WW_331t"))) }));
            cards.Add("WW_331t", new CardDef());
            // WW_332 MINION 4/4 (class 12, Undead): Deathrattle: shuffle 2 Tradeable Snake Oils into your opponent's deck
            cards.Add("WW_332", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) controller.Opponent.DeckZone.AddGenerated(Cards.FromId("WW_331t"), source, -1, true);
                })
            }));
            // WW_344 MINION 2/2 (Paladin, Dragon): Divine Shield, Deathrattle: draw a Holy spell
            cards.Add("WW_344", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) => DrawWhere(game, controller, p => p is Spell && IsHoly(p)))
            }));
            // WW_367 MINION 2/? (Warrior, Naga): Taunt, Deathrattle: give Taunt minions in your hand and deck +1/+1 (WW_367e)
            cards.Add("WW_367", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.Concat(controller.DeckZone).Where(x => x is Minion m && m.Card.Taunt).ToArray()) Enchant(game, "WW_367e", source, p);
                })
            }));
            cards.Add("WW_367e", PlusPlus(1));
            // WW_373 MINION 6/? (Death Knight, Naga, Legendary): Rush; costs (1) less for each minion that died this game; Deathrattle: take control of a random enemy minion
            cards.Add("WW_373", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.Deaths().Count()),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable).ToList());
                    if (pick != null && !controller.BoardZone.IsFull)
                        new ControlTask(EntityType.TARGET).Process(game, controller, source, pick, new TaskStack { Playables = new List<IPlayable>() });
                })
            }) { Configure = UsesHistory });
            // WW_431 MINION 1/3 (class 12, Beast): at the end of your turn, load two bullets (kept in script data); Deathrattle: fire 1 damage per bullet at random enemies
            cards.Add("WW_431", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) => source[GameTag.TAG_SCRIPT_DATA_NUM_1] += 2)
                },
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int bullets = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
                    for (int i = 0; i < bullets; i++) DamageRandomEnemy(game, controller, source, 1);
                })
            }));
            // WW_809 MINION 3/3 (Hunter, Beast): Deathrattle: if this has 4 or more Attack, summon a Bovine Skeleton
            cards.Add("WW_809", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    if (source is Minion m && m.AttackDamage >= 4) Summon(game, controller, source, source.Card.Id, SummonSide.DEATHRATTLE);
                })
            }));
            // WW_814 MINION 2/? (Hunter, Beast, Legendary): Battlecry and Deathrattle: summon a random Beast with Cost equal to this minion's Attack
            cards.Add("WW_814", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => SpurfangBeast(game, controller, source, SummonSide.RIGHT)),
                DeathrattleTask = Cust((game, controller, source, target) => SpurfangBeast(game, controller, source, SummonSide.DEATHRATTLE))
            }));
        }

        private static void SpurfangBeast(Game game, Controller controller, IEntity source, SummonSide side)
        {
            int cost = ((Minion)source).AttackDamage;
            SummonRandomCost(game, controller, source, c => c.Cost == cost && c.IsRace(Race.BEAST), side);
        }

        private static void Battlecries(Dictionary<string, CardDef> cards)
        {
            // WW_335 MINION 4/3 (Paladin): Battlecry: your next Holy spell costs (2) less (WW_335e on you)
            cards.Add("WW_335", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "WW_335e", source, controller)) }));
            cards.Add("WW_335e", NextCostsLess(2, p => p is Spell && IsHoly(p)));
            // WW_342 MINION 1/5 (Paladin): Rush, Lifesteal; Battlecry: gain +1 Attack for each card in your hand (WW_342e, script stats)
            cards.Add("WW_342", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = controller.HandZone.Count;
                    if (n > 0) Enchant(game, "WW_342e", source, source, n, 0);
                })
            }));
            cards.Add("WW_342e", ScriptStats);
            // WW_346 MINION 2/6 (Warrior, Beast): Taunt; Battlecry: deal damage to all enemy minions equal to this minion's Attack
            cards.Add("WW_346", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = ((Minion)source).AttackDamage;
                    foreach (var m in controller.Opponent.BoardZone.ToArray()) Generic.DamageCharFunc((IPlayable)source, m, n, false);
                })
            }));
            // WW_394 MINION 3/3 (Priest, Legendary): Battlecry: copy each 1-Cost card in your hand
            cards.Add("WW_394", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.Where(x => x.Cost == 1).ToArray()) AddCardToHand(controller, p.Card);
                })
            }));
            // WW_398 MINION 3/4 (class 12, Naga): Battlecry: shuffle your hand into your deck, then draw that many cards
            cards.Add("WW_398", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var hand = controller.HandZone.ToArray();
                    foreach (var p in hand)
                    {
                        Generic.RemoveFromZone(controller, p);
                        Generic.ShuffleIntoDeck(controller, source, p);
                    }
                    for (int i = 0; i < hand.Length; i++) Generic.Draw(controller);
                })
            }));
            // WW_407 MINION 3/2 (Demon Hunter, Undead): Battlecry: if you've cast a spell while holding this, give your hero +3 Attack this turn (WW_407e)
            cards.Add("WW_407", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (AnyCast((IPlayable)source)) TurnEffect(game, source, controller.Hero, "WW_407e");
                })
            }) { Configure = UsesHistory });
            cards.Add("WW_407e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true } }));
            // WW_433 MINION 3/3 (class 12): Battlecry: if you're holding another 3-Cost card, summon a random 3-Cost minion
            cards.Add("WW_433", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.HandZone.Any(p => p.Cost == 3)) SummonRandomCost(game, controller, source, c => c.Cost == 3, SummonSide.RIGHT);
                })
            }));
            // WW_901 MINION 2/2 (class 12): Battlecry: if you're holding another 2-Cost card, get a Coin
            cards.Add("WW_901", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.HandZone.Any(p => p.Cost == 2)) AddCardToHand(controller, Cards.FromId("GAME_005"));
                })
            }));
            // WW_906 MINION 4/4 (class 12): Battlecry: if you're holding another 4-Cost card, deal 4 damage
            cards.Add("WW_906", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter victim && controller.HandZone.Any(p => p.Cost == 4)) Generic.DamageCharFunc((IPlayable)source, victim, 4, false);
                })
            }) { Configure = TargetsWhen(c => c.HandZone.Count(p => p.Cost == 4) >= 2) });
            // WW_815 MINION 3/4 (Hunter, Legendary): Battlecry: if your deck started with no duplicates, gain Immune this turn (WW_815e) and attack all enemies
            cards.Add("WW_815", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsNoDupeInDeck, Cust((game, controller, source, target) =>
                {
                    var me = (Minion)source;
                    TurnEffect(game, source, me, "WW_815e");
                    foreach (var victim in controller.Opponent.BoardZone.ToArray().Cast<ICharacter>().Concat(new ICharacter[] { controller.Opponent.Hero }))
                    {
                        if (me.ToBeDestroyed || me.Zone?.Type != Zone.PLAY || game.State == State.COMPLETE || Dead(victim)) continue;
                        AttackWith(game, controller, me, victim);
                    }
                }))
            }));
            cards.Add("WW_815e", new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } }));
            // WW_392 MINION 5/? (Priest, Legendary): Battlecry: if your deck started with no duplicates, summon 5/5 copies of 4 random minions in your deck (WW_392e)
            cards.Add("WW_392", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsNoDupeInDeck, Cust((game, controller, source, target) =>
                {
                    var pool = controller.DeckZone.Where(p => p is Minion).ToList();
                    for (int i = 0; i < 4 && pool.Count > 0 && !controller.BoardZone.IsFull; i++)
                    {
                        var pick = PickOne(game, pool);
                        pool.Remove(pick);
                        SummonWith(game, controller, source, pick.Card, "WW_392e");
                    }
                }))
            }));
            cards.Add("WW_392e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(5)) }));
        }

        private static void Dragons(Dictionary<string, CardDef> cards)
        {
            // WW_819 MINION 2/2 (Druid, Dragon): Battlecry: if you're holding a Dragon, gain an empty Mana Crystal
            cards.Add("WW_819", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.HandZone.Any(IsDragon)) new ManaCrystalEmptyTask(1).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            // WW_822 MINION 3/? (Druid, Dragon): Taunt; Battlecry: summon a copy of this for each Dragon in your hand
            cards.Add("WW_822", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = controller.HandZone.Count(IsDragon);
                    for (int i = 0; i < n && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, source.Card.Id);
                })
            }));
            // WW_825 MINION 4/9 (Druid, Dragon, Legendary): Rush, Lifesteal, Taunt; costs (1) less for each Dragon you've summoned this game
            cards.Add("WW_825", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.Summons().Count(f => f.ControllerId == p.Controller.Id && f.EntityId != p.Id && f.Races.Contains(Race.DRAGON)))
            }) { Configure = UsesHistory });
        }

        private static void Others(Dictionary<string, CardDef> cards)
        {
            // WW_387 MINION 4/6 (Priest): Taunt; costs (1) less for each 1-Cost card you've played this game
            cards.Add("WW_387", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => PlayedCards(p.Controller, p.Id).Count(c => c.Cost == 1)) }));
            // WW_402 MINION 1/? (Demon Hunter, Undead): after you play a Naga, deal 2 damage to a random enemy and draw a spell; then after you cast a spell, deal 2 and draw a Naga; and so on
            cards.Add("WW_402", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target == null || target.Id == source.Id) return;
                        bool wantSpell = source[GameTag.TAG_SCRIPT_DATA_NUM_1] == 1;
                        if (wantSpell ? !(target is Spell) : !IsNagaMinion(target)) return;
                        source[GameTag.TAG_SCRIPT_DATA_NUM_1] = wantSpell ? 0 : 1;
                        DamageRandomEnemy(game, controller, source, 2);
                        if (wantSpell) DrawWhere(game, controller, IsNagaMinion);
                        else DrawWhere(game, controller, p => p is Spell);
                    })
                }
            }));
            // WW_347 and the other weapons are in part C
            // WW_415 MINION 3/6 (Rogue, Epic): after you play a Coin, get a random Legendary minion from another class and set its Cost to (1) (JAM_019e)
            cards.Add("WW_415", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => IsCard(me, "GAME_005")),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Rarity == Rarity.LEGENDARY && c.Class != controller.HeroClass && c.Class != CardClass.NEUTRAL);
                        var got = AddRandomToHand(game, controller, source, pool);
                        if (got != null) Enchant(game, "JAM_019e", source, got);
                    })
                }
            }));
            // WW_827 and the whelp are not in this batch
            // WW_600 SPELL 4 (Priest): summon a 4/4 copy of a random minion in your opponent's hand (WW_600e)
            cards.Add("WW_600", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.Opponent.HandZone.Where(p => p is Minion).ToList());
                    if (pick != null) SummonWith(game, controller, source, pick.Card, "WW_600e", SummonSide.SPELL);
                })
            }));
            cards.Add("WW_600e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(4)) }));
        }
    }
}
