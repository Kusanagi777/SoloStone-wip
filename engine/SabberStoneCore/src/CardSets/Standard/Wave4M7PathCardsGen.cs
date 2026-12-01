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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M7: Path of Arthas (RLK_015 to RLK_740) and the NX2 cards of March of the Lich King.</summary>
    public static class Wave4M7PathCardsGen
    {
        internal static Dictionary<PlayReq, int> EnemyTarget => Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_ENEMY_TARGET);

        internal static CardDef ScriptAttack => new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true } });
        internal static CardDef ScriptHealth => new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(0)) { UseScriptTag = true } });

        internal static CardDef Attack(int n) => new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(n)) });

        private static CardDef Zhorsemen(string id) => new CardDef(new Power
        {
            DeathrattleTask = Cust((game, controller, source, target) =>
            {
                var horsemen = new[] { "NX2_034", "NX2_034t", "NX2_034t1", "NX2_034t2" };
                var died = DiedThisGame(game, controller).Select(c => c.Id).Distinct().Where(horsemen.Contains).Count();
                if (died >= 4) controller.Opponent.Hero.Destroy();
            })
        });

        private static CardDef Zombees(string tokenId) => new CardDef(new Power
        {
            Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
            {
                SingleTask = ComplexTask.Create(
                    new ConditionTask(EntityType.EVENT_SOURCE, SelfCondition.IsNotDead, SelfCondition.IsNotUntouchable),
                    new FlagTask(true, ComplexTask.Secret(Cust((game, controller, source, target) =>
                    {
                        if (!(target is Minion played)) return;
                        for (int i = 0; i < 4; i++)
                        {
                            if (Dead(played) || played.Zone != played.Controller.BoardZone) break;
                            var bee = Summon(game, controller, source, tokenId, SummonSide.SPELL);
                            if (bee == null) break;
                            AttackWith(game, controller, bee, played);
                        }
                    }))))
            }
        });

        /// <summary>Training Session: Discover a Taunt minion; playing it this turn repeats the Discover (NX2_029e on you holds the card's id).</summary>
        internal static void TrainingDiscover(Game game, Controller controller, IEntity source)
        {
            var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c[GameTag.TAUNT] == 1);
            DiscoverToHand(game, controller, source, Offer(game, pool), TrainingFollow);
        }

        private static Action<Game, Controller, IEntity, IPlayable, int[]> TrainingFollow;

        internal static bool ThreeSpellsHeld(IPlayable p) => SpellsCastWhileHolding(p) >= 3;

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            TrainingFollow = Follow("NX2_029", (g, c, s, chosen, d) => TurnEffect(g, s, c, "NX2_029e", chosen.Id));
            // RLK_015 SPELL 3 (Death Knight): 3 damage to an enemy and Freeze it; 1 damage to all other enemies
            cards.Add("RLK_015", new CardDef(EnemyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter hit)) return;
                    Dmg(source, hit, 3);
                    hit.IsFrozen = true;
                    foreach (var enemy in LivingEnemies(controller).Where(e => e.Id != hit.Id).ToList()) Dmg(source, enemy, 1);
                })
            }));
            // RLK_018 SPELL 2 (Death Knight): 3 damage to a minion; if it dies, summon a 2/2 Zombie with Rush (RLK_018t)
            cards.Add("RLK_018", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter hit)) return;
                    Dmg(source, hit, 3);
                    if (Dead(hit)) Summon(game, controller, source, "RLK_018t", SummonSide.SPELL);
                })
            }));
            cards.Add("RLK_018t", new CardDef());
            // RLK_038 SPELL 1 (Death Knight): 2 damage to an enemy and Freeze it
            cards.Add("RLK_038", new CardDef(EnemyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter hit)) return;
                    Dmg(source, hit, 2);
                    hit.IsFrozen = true;
                })
            }));
            // RLK_056 SPELL 2 (Death Knight): choose an enemy minion; your minions attack it; resummon any that die
            cards.Add("RLK_056", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim)) return;
                    foreach (var mine in controller.BoardZone.ToArray())
                    {
                        if (Dead(victim) || victim.Zone != victim.Controller.BoardZone) break;
                        if (Dead(mine) || mine.Zone != controller.BoardZone) continue;
                        var card = mine.Card;
                        AttackWith(game, controller, mine, victim);
                        if (mine.Zone != controller.BoardZone || Dead(mine)) Summon(game, controller, source, card.Id, SummonSide.SPELL);
                    }
                })
            }));
            // RLK_057 SPELL 2 (Death Knight): transform an Undead into a 4/5 Undead Monstrosity with Rush (RLK_057t)
            cards.Add("RLK_057", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.UNDEAD } }, new Power
            {
                PowerTask = new TransformTask("RLK_057t", EntityType.TARGET)
            }));
            cards.Add("RLK_057t", new CardDef());
            // RLK_066 MINION 2/?/2 (Death Knight): Battlecry: spend a Corpse to Discover a Blood Rune card (RLK_066e is its health gift)
            cards.Add("RLK_066", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.INVALID, CardClass.INVALID, c => c[GameTag.COST_BLOOD] > 0);
                    if (pool.Length == 0 || !CorpseRules.TrySpend(controller, 1, source)) return;
                    DiscoverToHand(game, controller, source, Offer(game, pool));
                })
            }));
            // RLK_110 MINION 1/?/1 (Death Knight): Battlecry: gain +1 Attack for each Frost spell in your hand (RLK_110e)
            cards.Add("RLK_110", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = controller.HandZone.Count(IsFrostSpell);
                    for (int i = 0; i < n; i++) Enchant(game, "RLK_110e", source, source);
                })
            }));
            cards.Add("RLK_110e", Attack(1));
            // RLK_122 SPELL 9 (Death Knight, Legendary): fill your board with random Undead
            cards.Add("RLK_122", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, IsUndead);
                    while (pool.Length > 0 && !controller.BoardZone.IsFull)
                        if (Summon(game, controller, source, PickOne(game, pool).Id, SummonSide.SPELL) == null) break;
                })
            }));
            // RLK_504 MINION 4/?/5 (Death Knight): Battlecry: spend up to 10 Corpses to summon a Risen Groom (RLK_506t) with Taunt and that much Attack and Health
            cards.Add("RLK_504", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = CorpseRules.SpendUpTo(controller, 10);
                    if (n == 0) return;
                    var groom = Summon(game, controller, source, "RLK_506t");
                    if (groom != null && n > 1) Enchant(game, "RLK_537e", source, groom, n - 1, n - 1);
                })
            }));
            cards.Add("RLK_506t", new CardDef());
            // RLK_516 WEAPON 2/?/? (Death Knight): after your hero attacks a minion, 2 damage to the enemy hero
            cards.Add("RLK_516", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = Cust((game, controller, source, target) => Dmg(source, controller.Opponent.Hero, 2, false))
                }
            }));
            // RLK_711 MINION 3/?/2 (Death Knight): Battlecry: give a minion in your hand Attack equal to this minion's Attack (RLK_711e)
            cards.Add("RLK_711", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                    if (pick != null) Enchant(game, "RLK_711e", source, pick, ((Minion)source).AttackDamage);
                })
            }));
            cards.Add("RLK_711e", ScriptAttack);
            // RLK_713 MINION 4/?/4 (Death Knight, Legendary): Deathrattle: copy all Frost spells in your hand
            cards.Add("RLK_713", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var spell in controller.HandZone.Where(IsFrostSpell).ToList()) CopyToHand(controller, spell.Card);
                })
            }));
            // RLK_730 SPELL 5 (Death Knight): Lifesteal. Infect all enemy minions: at the end of your turns they take 2 damage (RLK_730e)
            cards.Add("RLK_730", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var enemy in controller.Opponent.BoardZone.ToArray()) Enchant(game, "RLK_730e", source, enemy);
                })
            }));
            cards.Add("RLK_730e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || !(e.Target is Minion victim) || e.Creator == null) return;
                        if (game.CurrentPlayer.Id != e.Creator.Controller.Id) return;
                        Dmg(e.Creator, victim, 2, false);
                    })
                }
            }));
            // RLK_731 MINION 2/?/3 (Death Knight): Battlecry: spend 2 Corpses to give all minions in your hand +2 Attack (RLK_731e)
            cards.Add("RLK_731", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!CorpseRules.TrySpend(controller, 2, source)) return;
                    foreach (var m in controller.HandZone.Where(p => p is Minion).ToList()) Enchant(game, "RLK_731e", source, m);
                })
            }));
            cards.Add("RLK_731e", Attack(2));
            // RLK_740 WEAPON 4/?/? (Death Knight): Battlecry: spend up to 3 Corpses; Freeze that many random enemy minions
            cards.Add("RLK_740", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = CorpseRules.SpendUpTo(controller, 3);
                    var pool = controller.Opponent.BoardZone.Where(m => !m.IsFrozen).Cast<Minion>().ToList();
                    for (int i = 0; i < n && pool.Count > 0; i++)
                    {
                        var pick = PickOne(game, pool);
                        pick.IsFrozen = true;
                        pool.Remove(pick);
                    }
                })
            }));

            // NX2_002 MINION 1/?/3 (Mage): after you cast a spell, 1 damage to all enemy minions
            cards.Add("NX2_002", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var m in controller.Opponent.BoardZone.ToArray()) Dmg(source, m, 1);
                    })
                }
            }));
            // NX2_003 MINION 4/?/3 (Mage, Elemental): Battlecry: if you cast a spell last turn, Discover an Elemental
            cards.Add("NX2_003", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!controller.SpellCastLastTurn) return;
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.ELEMENTAL))));
                })
            }));
            // NX2_004 SPELL ? (Rogue): 1 damage to a minion; 4 instead if you've played a card from another class this turn
            cards.Add("NX2_004", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool other = controller.CardsPlayedThisTurn.Any(c => c.Class != CardClass.ROGUE && c.Class != CardClass.NEUTRAL);
                    Dmg(source, target as ICharacter, other ? 4 : 1);
                })
            }));
            // NX2_006 MINION 1/?/1 (Rogue, Pirate): after your hero attacks, summon a 1/1 Undead Pirate (NX2_006t)
            cards.Add("NX2_006", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = new SummonTask("NX2_006t", SummonSide.RIGHT) }
            }));
            cards.Add("NX2_006t", new CardDef());
            // NX2_007 MINION 2/?/3 (Shaman, Elemental): Battlecry: if you played an Elemental last turn, summon three 1/1 Murlocs (NX2_007t)
            cards.Add("NX2_007", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.ElementalPlayedLastTurn, new SummonTask("NX2_007t", 3, SummonSide.RIGHT))
            }));
            cards.Add("NX2_007t", new CardDef());
            // NX2_008 SPELL 1 (Shaman): choose a minion; Discover one that costs (1) more to transform it into
            cards.Add("NX2_008", new CardDef(MinionTarget, new Power
            {
                // A decision recipe (snapshot-safe while the Discover is pending): the target's Cost + 1 rides in the saved stack.
                PowerTask = new DecisionSpellTask("wave4/NX2_008/v1",
                    new CustomTask((g, c, s, t, stack) => stack.Number = t is Minion victim ? victim.Card.Cost + 1 : -1),
                    new DiscoverThenContinueTask((g, c, s, stack) => stack.Number < 0 ? new Card[0]
                        : Offer(g, PoolOf(s, CardType.MINION, CardClass.INVALID, card => card.Cost == stack.Number)), DiscoverRealRules.PrepareDiscover),
                    new CustomTask((g, c, s, t, stack) =>
                    {
                        var chosen = stack.Playables?.LastOrDefault();
                        if (chosen == null) return;
                        Generic.RemoveFromZone(c, chosen);
                        if (t is Minion victim && !Dead(victim) && victim.Zone == victim.Controller.BoardZone)
                            new TransformTask(chosen.Card, EntityType.TARGET).Process(g, c, s, victim, new TaskStack());
                    }))
            }));
            // NX2_013 SPELL 2 (Hunter): Secret: after your opponent plays a minion, summon four 1/1 Zombees (NX2_013t) to attack it
            cards.Add("NX2_013", Zombees("NX2_013t"));
            cards.Add("NX2_013t", new CardDef());
            // NX2_013t2 SPELL 2 (Hunter, Legendary): the Improved Secret: four 2/2 Zombees (NX2_013t3)
            cards.Add("NX2_013t2", Zombees("NX2_013t3"));
            cards.Add("NX2_013t3", new CardDef());
            // NX2_014 MINION 1/?/1 (Hunter): Battlecry: draw a 1-Cost spell
            cards.Add("NX2_014", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DrawWhere(game, controller, p => p is Spell && p.Card.Cost == 1))
            }));
            // NX2_016 SPELL 2 (Warlock): give all friendly Demons and Murlocs "Deathrattle: Summon a 2/2 Imploc" (NX2_016e, NX2_016t)
            cards.Add("NX2_016", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.Where(x => x.IsRace(Race.DEMON) || x.IsRace(Race.MURLOC)).ToList()) Enchant(game, "NX2_016e", source, m);
                })
            }));
            cards.Add("NX2_016e", new CardDef(new Power { DeathrattleTask = new SummonTask("NX2_016t", SummonSide.DEATHRATTLE) }));
            cards.Add("NX2_016t", new CardDef());
            // NX2_017 SPELL 3 (Warlock): 2 damage to all minions; 1 more if you've discarded a card this game
            cards.Add("NX2_017", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = controller.NumDiscardedThisGame > 0 ? 3 : 2;
                    foreach (var m in game.Minions.ToList()) Dmg(source, m, n);
                })
            }));
            // NX2_019 SPELL 1 (Priest): 2 damage to a minion; if it dies, 3 damage to the enemy hero
            cards.Add("NX2_019", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter hit)) return;
                    Dmg(source, hit, 2);
                    if (Dead(hit)) Dmg(source, controller.Opponent.Hero, 3);
                })
            }));
            // NX2_020 SPELL 4 (Priest): destroy a minion; restore its Health to all friendly characters
            cards.Add("NX2_020", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim)) return;
                    int amount = Math.Max(0, victim.Health);
                    victim.Destroy();
                    var friends = controller.BoardZone.Cast<ICharacter>().Concat(new ICharacter[] { controller.Hero }).ToList();
                    HealingRules.Heal(source as IPlayable, friends, amount);
                })
            }));
            // NX2_023 MINION 4/?/4 (Warrior, Mech, Legendary): Taunt. Battlecry: if your deck has no Neutral cards, draw a minion of each minion type
            cards.Add("NX2_023", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(NoNeutralInDeck, Cust((game, controller, source, target) =>
                {
                    foreach (var race in MinionTypes) DrawWhere(game, controller, p => p is Minion m && m.IsRace(race));
                }))
            }));
            // NX2_025 WEAPON 1/?/? (Demon Hunter): Deathrattle: add a random Outcast card to your hand
            cards.Add("NX2_025", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                    AddRandomToHand(game, controller, source, PoolOf(source, CardType.INVALID, CardClass.INVALID, c => c[GameTag.OUTCAST] == 1)))
            }));
            // NX2_026 MINION 5/?/6 (Demon Hunter, Demon): Battlecry: if you've cast three spells while holding this, summon a different Demon from your deck
            cards.Add("NX2_026", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (SpellsCastWhileHolding(source as IPlayable) < 3) return;
                    var pick = PickOne(game, controller.DeckZone.Where(p => p is Minion m && m.IsRace(Race.DEMON) && !p.Card.IsSameCardAs(source.Card)).ToList());
                    SummonFromDeck(game, controller, source, pick);
                })
            }) { Configure = card => { card.ConsumesHistory = true; card.PoweredUpWhen(ThreeSpellsHeld); } });
            // NX2_027 MINION 3/?/6 (Warrior): Taunt. Battlecry: if you have 5 or more Armor, summon a copy of this
            cards.Add("NX2_027", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.Hero.Armor >= 5), Cust((game, controller, source, target) =>
                    Summon(game, controller, source, source.Card.Id)))
            }));
            // NX2_029 SPELL 1 (Paladin): Discover a Taunt minion; if you play it this turn, repeat this
            cards.Add("NX2_029", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => TrainingDiscover(game, controller, source)) }));
            cards.Add("NX2_029e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || target == null || target.Id != e[GameTag.TAG_SCRIPT_DATA_NUM_1]) return;
                        e.Remove();
                        TrainingDiscover(game, controller, e);
                    })
                }
            }));
            // NX2_036 LOCATION 3 (Death Knight): destroy a friendly minion to summon a 5/5 Shambling Horror with Rush (NX2_036t)
            cards.Add("NX2_036", new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.Minion,
                    TargetCondition = (c, p) => p.Controller.Id == c.Id,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        if (!(target is Minion victim)) return;
                        victim.Destroy();
                        Summon(game, controller, source, "NX2_036t", SummonSide.SPELL);
                    })
                }
            }) { Configure = card => card.Implemented = true });
            cards.Add("NX2_036t", new CardDef());
            // NX2_032 MINION 5/?/4 (Death Knight): Deathrattle: spend all your Mana; summon that many 2/2 Ghouls with Rush (NX2_032t)
            cards.Add("NX2_032", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int n = controller.RemainingMana;
                    controller.UsedMana += n;
                    for (int i = 0; i < n && !controller.BoardZone.IsFull; i++)
                        if (Summon(game, controller, source, "NX2_032t") == null) break;
                })
            }));
            cards.Add("NX2_032t", new CardDef());
            // NX2_034 MINION 6/?/6 (Death Knight, Legendary): Deathrattle: shuffle the other 3 Horsemen into your deck; the Horsemen destroy the enemy hero when all four have died
            cards.Add("NX2_034", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new AddCardTo("NX2_034t", EntityType.DECK), new AddCardTo("NX2_034t1", EntityType.DECK), new AddCardTo("NX2_034t2", EntityType.DECK))
            }));
            cards.Add("NX2_034t", Zhorsemen("NX2_034t"));
            cards.Add("NX2_034t1", Zhorsemen("NX2_034t1"));
            cards.Add("NX2_034t2", Zhorsemen("NX2_034t2"));
            // NX2_035 MINION 2/?/3 (Death Knight): Battlecry: if you've cast three spells while holding this, Freeze 3 random enemy minions
            cards.Add("NX2_035", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (SpellsCastWhileHolding(source as IPlayable) < 3) return;
                    var pool = controller.Opponent.BoardZone.Cast<Minion>().ToList();
                    for (int i = 0; i < 3 && pool.Count > 0; i++)
                    {
                        var pick = PickOne(game, pool);
                        pick.IsFrozen = true;
                        pool.Remove(pick);
                    }
                })
            }) { Configure = card => { card.ConsumesHistory = true; card.PoweredUpWhen(ThreeSpellsHeld); } });
        }
    }
}
