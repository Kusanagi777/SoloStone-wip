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
using static SabberStoneCore.CardSets.Standard.Wave4M7PathCardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M8CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M14CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M16CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M16, part A: the minions and weapons of Perils in Paradise (VAC_ and WORK_).</summary>
    public static class Wave4M16ACardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Minions1(cards);
            Minions2(cards);
            Minions3(cards);
            Weapons(cards);
        }

        private static Trigger AfterHeroAttack(Action<Game, Controller, IEntity, IPlayable> body) => new Trigger(TriggerType.AFTER_ATTACK)
        {
            TriggerSource = TriggerSource.HERO,
            SingleTask = Cust(body)
        };

        private static void Minions1(Dictionary<string, CardDef> cards)
        {
            // VAC_301 MINION 7 (Shaman, Epic): Battlecry: summon a random 5-Cost minion; repeat for each spell school you've cast this game
            cards.Add("VAC_301", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int times = 1 + SchoolsCast(controller).Count;
                    for (int i = 0; i < times; i++) SummonRandomCost(game, controller, source, c => c.Cost == 5, SummonSide.RIGHT);
                })
            }) { Configure = UsesHistory });
            // VAC_304 MINION 2 (class 12, Undead): Battlecry: if you've cast 3 spells while holding this, discover one of them
            cards.Add("VAC_304", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var casts = HeldCasts((IPlayable)source);
                    if (casts.Count < 3) return;
                    DiscoverToHand(game, controller, source, Offer(game, casts));
                })
            }) { Configure = UsesHistory });
            // VAC_305t MINION 3: Ice Sculpture, Taunt, Deathrattle: gain 4 Armor
            cards.Add("VAC_305t", new CardDef(new Power { DeathrattleTask = new ArmorTask(4) }));
            // VAC_328 MINION 3: Taunt; this is permanently Frozen
            cards.Add("VAC_328", new CardDef(new Power { Aura = new AdaptiveEffect(new SelfCondition(me => true), GameTag.FROZEN) }));
            // VAC_332 MINION 3 (Rogue, Pirate): Battlecry: the next card you play from another class costs (2) less (VAC_332e)
            cards.Add("VAC_332", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "VAC_332e", source, controller)) }));
            cards.Add("VAC_332e", NextCostsLess(2, OtherClass));
            // VAC_339 MINION 9 (Warrior, Elemental): Taunt; at the end of your turn, summon an Elemental with stats equal to this minion's (WW_342e script stats)
            cards.Add("VAC_339", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Minion m)) return;
                        var token = Summon(game, controller, source, "VAC_339t", SummonSide.RIGHT);
                        if (token != null) Enchant(game, "WW_342e", source, token, m.AttackDamage - token.AttackDamage, m.Health - token.Health);
                    })
                }
            }));
            cards.Add("VAC_339t", new CardDef());
            // VAC_402 MINION 3 (Death Knight, Naga): Deathrattle: freeze 3 random enemies; any that were already Frozen take 5 damage instead
            cards.Add("VAC_402", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pool = LivingEnemies(controller);
                    for (int i = 0; i < 3 && pool.Count > 0; i++)
                    {
                        var pick = PickOne(game, pool);
                        pool.Remove(pick);
                        FreezeOrHit(game, source, pick, 5);
                    }
                })
            }));
            // VAC_412 MINION 1 (Hunter, Beast): Rush; Battlecry: summon a 2/1 Worm for your opponent
            cards.Add("VAC_412", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => SummonFor(game, controller, source, "VAC_412t")) }));
            cards.Add("VAC_412t", new CardDef());
            // VAC_421 MINION 7 (class 12): Battlecry: summon an 8/8 Beast for your opponent; it attacks all of their minions
            cards.Add("VAC_421", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var beast = SummonFor(game, controller, source, "VAC_421t");
                    if (beast == null) return;
                    foreach (var m in controller.Opponent.BoardZone.ToArray())
                    {
                        if (m == beast || Dead(m) || Dead(beast)) continue;
                        AttackWith(game, controller.Opponent, beast, m);
                    }
                })
            }));
            cards.Add("VAC_421t", new CardDef());
            // VAC_423 MINION 5 (Priest): Taunt; Battlecry: set the Cost of the top card of your deck to (0) (VAC_423e4)
            cards.Add("VAC_423", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.DeckZone.Count > 0) Enchant(game, "VAC_423e4", source, controller.DeckZone.TopCard);
                })
            }));
            cards.Add("VAC_423e4", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) }));
            // VAC_429 MINION 4 (Death Knight, Naga): costs (1) if a character is Frozen
            cards.Add("VAC_429", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => AnyFrozen(p.Game) ? 1 : p.Card.Cost, EffectOperator.SET) }));
            // VAC_435 MINION 3 (Mage): your first spell each turn costs (2) less
            cards.Add("VAC_435", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
                {
                    Restless = true,
                    Condition = new SelfCondition(me => me is Spell && !me.Controller.CardsPlayedThisTurn.Any(c => c.Type == CardType.SPELL))
                }
            }));
            // VAC_438 MINION 2 (class 12, Pirate): Battlecry: discover a Location from any class
            cards.Add("VAC_438", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, LocationPool(source))))
            }));
            // VAC_441 MINION 6 (class 12): after you draw a card, 50% chance to draw another
            cards.Add("VAC_441", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        game.OnRandomHappened(true);
                        if (game.Random.Next(2) == 0) Generic.Draw(controller);
                    })
                }
            }));
            // VAC_446 MINION 5 (class 12, Legendary): at the end of your turn, give all other friendly minions that didn't attack +2/+2 (VAC_446e)
            cards.Add("VAC_446", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var m in controller.BoardZone.ToArray())
                            if (m != source && !Dead(m) && m.NumAttacksThisTurn == 0) Enchant(game, "VAC_446e", source, m);
                    })
                }
            }));
            cards.Add("VAC_446e", PlusPlus(2));
            // VAC_461 MINION 2 (class 12, Pirate): Deathrattle: get a random Drink spell (it has 3 uses)
            cards.Add("VAC_461", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    game.OnRandomHappened(true);
                    AddCardToHand(controller, Cards.FromId(DrinkIds[game.Random.Next(DrinkIds.Length)]));
                })
            }));
            // VAC_463 MINION 3 (class 12, Pirate): your cards from another class cost (1) less
            cards.Add("VAC_463", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Restless = true, Condition = new SelfCondition(me => OtherClass(me)) }
            }));
            // VAC_514 MINION 2 (Death Knight, Pirate): Rush; Deathrattle: summon a 1/1 Dreadhound with Reborn
            cards.Add("VAC_514", new CardDef(new Power { DeathrattleTask = Cust((game, controller, source, target) => Summon(game, controller, source, "VAC_514t")) }));
            cards.Add("VAC_514t", new CardDef());
            // VAC_518 MINION 3 (Druid): Taunt; Deathrattle: draw another Taunt minion; reduce its Cost by (2) (VAC_518e)
            cards.Add("VAC_518", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion && p.Card.Taunt);
                    if (drawn != null) Enchant(game, "VAC_518e", source, drawn);
                })
            }));
            cards.Add("VAC_518e", CostsLess(2));
            // VAC_521 MINION 3 (class 12, Naga): Taunt; Battlecry: if you're holding a spell that costs (5) or more, summon a copy of this
            cards.Add("VAC_521", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.HandZone.Any(p => p is Spell && p.Cost >= 5)) Summon(game, controller, source, source.Card.Id);
                })
            }));
        }

        private static void Minions2(Dictionary<string, CardDef> cards)
        {
            // VAC_531 MINION 5 (class 12, Murloc): after a minion is summoned for your opponent during your turn, Silence and destroy it
            cards.Add("VAC_531", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (game.CurrentPlayer != controller) return;
                        if (!((target ?? EventSource(game)) is Minion m) || Dead(m)) return;
                        m.IsSilenced = true;
                        m.Destroy();
                    })
                }
            }));
            // VAC_532 MINION 2 (class 12, Pirate): after an adjacent minion attacks, deal 1 damage to a random enemy
            cards.Add("VAC_532", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var attacker = EventSource(game) ?? target;
                        if (!(attacker is Minion a) || !(source is Minion me) || a == me || a.Zone != me.Zone) return;
                        if (Math.Abs(a.ZonePosition - me.ZonePosition) == 1) DamageRandomEnemy(game, controller, source, 1);
                    })
                }
            }));
            // VAC_533t MINION 3: Entree 0/4, Deathrattle: your opponent summons a minion from their deck
            cards.Add("VAC_533t", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var owner = controller.Opponent;
                    var pick = PickOne(game, owner.DeckZone.Where(p => p is Minion).ToList());
                    if (pick != null) SummonFromDeck(game, owner, source, pick);
                })
            }));
            // VAC_701 MINION 3 (Rogue, Pirate): Battlecry: set the Attack and Durability of your weapon to 3 (VAC_701e)
            cards.Add("VAC_701", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.Hero.Weapon != null) Enchant(game, "VAC_701e", source, controller.Hero.Weapon);
                })
            }));
            cards.Add("VAC_701e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.ATK, EffectOperator.SET, 3), new Effect(GameTag.DURABILITY, EffectOperator.SET, 3)) }));
            // VAC_917 MINION 4 (Paladin): Battlecry: draw your lowest Cost card; Deathrattle: draw your highest Cost card
            cards.Add("VAC_917", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DrawByCost(game, controller, false)),
                DeathrattleTask = Cust((game, controller, source, target) => DrawByCost(game, controller, true))
            }));
            // VAC_924 MINION 6 (class 12, Pirate): Battlecry: if you control another Pirate, equip a random weapon from your deck
            cards.Add("VAC_924", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!controller.BoardZone.Any(m => m != source && m.Card.IsRace(Race.PIRATE))) return;
                    var weapon = PickOne(game, controller.DeckZone.Where(p => p is Weapon).ToList());
                    if (weapon == null) return;
                    Generic.RemoveFromZone(controller, weapon);
                    controller.Hero.AddWeapon((Weapon)weapon);
                })
            }));
            // VAC_927 MINION 2 (Demon Hunter, Demon): after a friendly Pirate attacks, give your hero +1 Attack this turn (VAC_927e)
            cards.Add("VAC_927", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if ((EventSource(game) ?? target) is Minion a && a.Card.IsRace(Race.PIRATE)) TurnEffect(game, source, controller.Hero, "VAC_927e");
                    })
                }
            }));
            cards.Add("VAC_927e", Attack(1));
            // VAC_930 MINION 7 (Demon Hunter, Demon): whenever this attacks, give your hero +5 Attack this turn (VAC_930e)
            cards.Add("VAC_930", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) => TurnEffect(game, source, controller.Hero, "VAC_930e"))
                }
            }));
            cards.Add("VAC_930e", Attack(5));
            // VAC_933 MINION 1 (Demon Hunter, Legendary): Battlecry: shuffle six Parachutes into your deck (they summon a 1/1 Pirate with Charge when drawn)
            cards.Add("VAC_933", new CardDef(new Power { PowerTask = new AddCardTo("VAC_933t", EntityType.DECK, 6) }));
            cards.Add("VAC_933t", new CardDef(new Power { TopdeckTask = Cust((game, controller, source, target) => Summon(game, controller, source, "VAC_926t", SummonSide.SPELL)) }));
            cards.Add("VAC_926t", new CardDef());
            // VAC_937 MINION 3 (class 12, Pirate): Battlecry: give a friendly Pirate Windfury
            cards.Add("VAC_937", new CardDef(FriendlyRaceTargetOptional(Race.PIRATE), new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is Minion m) m.HasWindfury = true; })
            }));
            // VAC_938 MINION 3 (class 12, Pirate): whenever another friendly Pirate attacks, give it +1/+1 (VAC_938e)
            cards.Add("VAC_938", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if ((EventSource(game) ?? target) is Minion a && a != source && a.Card.IsRace(Race.PIRATE)) Enchant(game, "VAC_938e", source, a);
                    })
                }
            }));
            cards.Add("VAC_938e", PlusPlus(1));
            // VAC_940 MINION 1 (Warlock, Demon): Battlecry: summon two 1/1 Felbeasts; deal 3 damage to your hero
            cards.Add("VAC_940", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "VAC_940t");
                    Summon(game, controller, source, "VAC_940t");
                    Dmg(source, controller.Hero, 3, false);
                })
            }));
            cards.Add("VAC_940t", new CardDef());
            // VAC_942 MINION 2 (Warlock, Demon): Battlecry: gain stats equal to the damage your hero has taken this turn (VAC_942e)
            cards.Add("VAC_942", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int taken = controller.Hero.DamageTakenThisTurn;
                    if (taken > 0) Enchant(game, "VAC_942e", source, source, taken, taken);
                })
            }));
            cards.Add("VAC_942e", ScriptStats);
            // VAC_943 MINION 3 (Warlock, Demon, Rare): Taunt; Deathrattle: if it's your turn, summon a 6/6 Imp with Taunt
            cards.Add("VAC_943", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    if (game.CurrentPlayer == controller) Summon(game, controller, source, "VAC_943t");
                })
            }));
            cards.Add("VAC_943t", new CardDef());
            // VAC_946 MINION 3 (class 12, Naga): Battlecry: summon a 0/2 Nerubian Egg; Deathrattle: destroy it
            cards.Add("VAC_946", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var egg = Summon(game, controller, source, "FP1_007");
                    if (egg != null) source[GameTag.TAG_SCRIPT_DATA_NUM_1] = egg.Id;
                }),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    if (ById(game, source[GameTag.TAG_SCRIPT_DATA_NUM_1]) is Minion egg && egg.Zone == egg.Controller.BoardZone) egg.Destroy();
                })
            }));
            // VAC_947 MINION 4 (class 12, Elemental): Battlecry: give all other minions -1/-1; Deathrattle: give all other minions +1/+1
            cards.Add("VAC_947", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    EnchantAll(game, "VAC_947e1", source, controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => m != source && !Dead(m)).Cast<IPlayable>())),
                DeathrattleTask = Cust((game, controller, source, target) =>
                    EnchantAll(game, "VAC_947e2", source, controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => m != source && !Dead(m)).Cast<IPlayable>()))
            }));
            cards.Add("VAC_947e1", PlusPlus(-1));
            cards.Add("VAC_947e2", PlusPlus(1));
            // VAC_950 MINION 7 (Druid, Elemental): Rush, Taunt; costs (1) if you have at least 10 Mana Crystals
            cards.Add("VAC_950", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => p.Controller.BaseMana >= 10 ? 1 : p.Card.Cost, EffectOperator.SET) }));
            // VAC_954 MINION 4 (Shaman, Undead): Battlecry: reduce the Cost of a spell of each school in your hand by (2) (VAC_954e1)
            cards.Add("VAC_954", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var group in controller.HandZone.Where(p => p is Spell && p.Card[GameTag.SPELL_SCHOOL] != 0).GroupBy(p => p.Card[GameTag.SPELL_SCHOOL]).ToList())
                    {
                        var pick = PickOne(game, group.ToList());
                        if (pick != null) Enchant(game, "VAC_954e1", source, pick);
                    }
                })
            }));
            cards.Add("VAC_954e1", CostsLess(2));
        }

        private static void Minions3(Dictionary<string, CardDef> cards)
        {
            // WORK_002 MINION 2 (Paladin, Mech): Battlecry: give your 1-Attack minions +1/+1 (WORK_002e)
            cards.Add("WORK_002", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    EnchantAll(game, "WORK_002e", source, controller.BoardZone.Where(m => !Dead(m) && m.AttackDamage == 1).Cast<IPlayable>()))
            }));
            cards.Add("WORK_002e", PlusPlus(1));
            // WORK_011 MINION 2 (Shaman, Totem): at the end of your turn, give adjacent minions +1/+1 (WORK_011e)
            cards.Add("WORK_011", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Minion me) foreach (var m in me.GetAdjacentMinions()) Enchant(game, "WORK_011e", source, m);
                    })
                }
            }));
            cards.Add("WORK_011e", PlusPlus(1));
            // WORK_015 MINION 6 (Demon Hunter, Demon): Rush; Deathrattle: reduce the Cost of a random minion in your hand by (6) (WORK_015e)
            cards.Add("WORK_015", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                    if (pick != null) Enchant(game, "WORK_015e", source, pick);
                })
            }));
            cards.Add("WORK_015e", CostsLess(6));
            // WORK_018 MINION 3 (Hunter, Beast): Deathrattle: summon two 2/1 Ponies
            cards.Add("WORK_018", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "WORK_018t");
                    Summon(game, controller, source, "WORK_018t");
                })
            }));
            cards.Add("WORK_018t", new CardDef());
            // WORK_019 MINION 5 (Hunter, Beast): Taunt; whenever this takes damage, get a Coin
            cards.Add("WORK_019", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("GAME_005")))
                }
            }));
            // WORK_023 MINION 4 (Warrior, Mech): Taunt; whenever this takes damage, gain 3 Armor
            cards.Add("WORK_023", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE) { TriggerSource = TriggerSource.SELF, SingleTask = new ArmorTask(3) }
            }));
            // WORK_032 MINION 3 (Priest, Naga): Battlecry: if your hero took damage this turn, summon a copy of this
            cards.Add("WORK_032", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.Hero.DamageTakenThisTurn > 0) Summon(game, controller, source, source.Card.Id);
                })
            }));
            // WORK_040 MINION 3 (class 12, Rare): after ANY card is drawn, make it Temporary
            cards.Add("WORK_040", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.ALL,
                    SingleTask = Cust((game, controller, source, target) => MakeTemporary(target ?? EventSource(game)))
                }
            }));
            // WORK_041 MINION 2 (class 12): Deathrattle: your next Location costs (2) less (WORK_041e)
            cards.Add("WORK_041", new CardDef(new Power { DeathrattleTask = Cust((game, controller, source, target) => Enchant(game, "WORK_041e", source, controller)) }));
            cards.Add("WORK_041e", NextCostsLess(2, p => p.Card.Type == CardType.LOCATION));
        }

        private static Dictionary<PlayReq, int> FriendlyRaceTargetOptional(Race race)
        {
            var req = Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET, PlayReq.REQ_TARGET_WITH_RACE);
            req[PlayReq.REQ_TARGET_WITH_RACE] = (int)race;
            return req;
        }

        private static void Weapons(Dictionary<string, CardDef> cards)
        {
            // VAC_921 WEAPON 3 (Paladin): after your hero attacks, get a 1-Cost Sunscreen that gives +1/+2
            cards.Add("VAC_921", new CardDef(new Power { Trigger = AfterHeroAttack((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("VAC_917t"))) }));
            cards.Add("VAC_917t", new CardDef(MinionTarget, new Power { PowerTask = Cust((game, controller, source, target) => { if (target != null) Enchant(game, "VAC_917e", source, target); }) }));
            cards.Add("VAC_917e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) }));
            // VAC_960 WEAPON 3 (Hunter): after your hero attacks, summon a 1-Cost minion from your deck
            cards.Add("VAC_960", new CardDef(new Power
            {
                Trigger = AfterHeroAttack((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.DeckZone.Where(p => p is Minion && p.Cost == 1).ToList());
                    if (pick != null) SummonFromDeck(game, controller, source, pick, SummonSide.SPELL);
                })
            }));
            // WORK_016 WEAPON 3 (Demon Hunter): after your hero attacks, deal 3 damage to your hero
            cards.Add("WORK_016", new CardDef(new Power { Trigger = AfterHeroAttack((game, controller, source, target) => Dmg(source, controller.Hero, 3, false)) }));
        }
    }
}
