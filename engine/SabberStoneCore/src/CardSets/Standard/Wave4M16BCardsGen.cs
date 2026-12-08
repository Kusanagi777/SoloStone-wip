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
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M14CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M16CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M16, part B: the spells, Drinks and Locations of Perils in Paradise (VAC_ and WORK_).</summary>
    public static class Wave4M16BCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Drinks(cards);
            Spells1(cards);
            Spells2(cards);
            Locations(cards);
        }

        private static readonly CardClass[] Classes =
        {
            CardClass.DEATHKNIGHT, CardClass.DEMONHUNTER, CardClass.DRUID, CardClass.HUNTER, CardClass.MAGE, CardClass.PALADIN,
            CardClass.PRIEST, CardClass.ROGUE, CardClass.SHAMAN, CardClass.WARLOCK, CardClass.WARRIOR
        };

        private static void Drinks(Dictionary<string, CardDef> cards)
        {
            // VAC_323 SPELL 2 (Shaman): Drink x3, deal $1 damage to all enemies
            AddDrink(cards, new[] { "VAC_323", "VAC_323t", "VAC_323t2" }, null, (game, controller, source, target) =>
            {
                foreach (var e in LivingEnemies(controller)) Dmg(source, e, 1, true);
            });
            // VAC_404 SPELL 1 (Priest): Drink x3, deal $2 damage to a minion and $2 damage to your hero
            AddDrink(cards, new[] { "VAC_404", "VAC_404t1", "VAC_404t2" }, MinionTarget, (game, controller, source, target) =>
            {
                if (target is ICharacter c) Dmg(source, c, 2, true);
                Dmg(source, controller.Hero, 2, true);
            });
            // VAC_520 SPELL 1 (Mage): Drink x3, deal $2 damage randomly split among all enemy minions
            AddDrink(cards, new[] { "VAC_520", "VAC_520t", "VAC_520t2" }, null, (game, controller, source, target) =>
            {
                int amount = SpellDamageRules.Amount((IPlayable)source, 2);
                for (int i = 0; i < amount; i++)
                {
                    var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                    if (pick == null) break;
                    Dmg(source, pick, 1, false);
                }
            });
            // VAC_951 SPELL 3 (Warlock): Drink x3, Lifesteal, deal $3 damage to a minion
            AddDrink(cards, new[] { "VAC_951", "VAC_951t", "VAC_951t2" }, MinionTarget, (game, controller, source, target) =>
            {
                if (target is ICharacter c) Dmg(source, c, 3, true);
            });
        }

        private static void Spells1(Dictionary<string, CardDef> cards)
        {
            // VAC_305 SPELL 5 (Shaman): summon two 2/4 Elementals with Taunt (VAC_305t, Deathrattle: gain 4 Armor)
            cards.Add("VAC_305", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "VAC_305t", SummonSide.SPELL);
                    Summon(game, controller, source, "VAC_305t", SummonSide.SPELL);
                })
            }));
            // VAC_308 SPELL 2 (Shaman): get two random spells from spell schools you haven't cast this game
            cards.Add("VAC_308", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var cast = SchoolsCast(controller);
                    var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c[GameTag.SPELL_SCHOOL] != 0 && !cast.Contains(c[GameTag.SPELL_SCHOOL]));
                    for (int i = 0; i < 2; i++) AddRandomToHand(game, controller, source, pool);
                })
            }) { Configure = UsesHistory });
            // VAC_324 SPELL 4 (Shaman): transform a minion into a random one that costs (1) more, then summon a copy of it
            cards.Add("VAC_324", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m) || Dead(m)) return;
                    int cost = m.Cost + 1;
                    var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost));
                    if (pick == null) return;
                    var owner = m.Controller;
                    Generic.TransformBlock(owner, pick, m);
                    Summon(game, owner, source, pick.Id, SummonSide.SPELL);
                })
            }));
            // VAC_329 SPELL 3 (Shaman, Epic): get a random Naga and a random spell; they cost (2) less
            cards.Add("VAC_329", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var naga = AddRandomToHand(game, controller, source, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.NAGA)));
                    if (naga != null) Enchant(game, "TOY_355e2", source, naga);
                    var spell = AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, CardClass.INVALID, c => true));
                    if (spell != null) Enchant(game, "TOY_355e2", source, spell);
                })
            }));
                        // VAC_335 SPELL 1 (Rogue): get two random 1-Cost spells from other classes
            cards.Add("VAC_335", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c.Cost == 1 && OtherClassCard(controller, c));
                    for (int i = 0; i < 2; i++) AddRandomToHand(game, controller, source, pool);
                })
            }));
            // VAC_414 SPELL 3 (Priest): deal $2 damage to all enemies; if your hero took damage this turn, deal $1 more
            cards.Add("VAC_414", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int amount = 2 + (controller.Hero.DamageTakenThisTurn > 0 ? 1 : 0);
                    foreach (var e in LivingEnemies(controller)) Dmg(source, e, amount, true);
                })
            }));
            // VAC_416 SPELL 5 (Hunter, Epic): destroy an enemy minion; deal damage equal to its Attack randomly split among all enemies
            cards.Add("VAC_416", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m) || Dead(m)) return;
                    int attack = m.AttackDamage;
                    m.Destroy();
                    SplitDamage(game, controller, source, attack, false);
                })
            }));
            // VAC_419 SPELL 1 (Priest): deal $4 damage to both heroes
            cards.Add("VAC_419", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Dmg(source, controller.Hero, 4, true);
                    Dmg(source, controller.Opponent.Hero, 4, true);
                })
            }));
            // VAC_428 SPELL 1 (Mage, Epic): choose a minion; if it's an enemy, Freeze it; if friendly, give it Spell Damage +1 (VAC_428e)
            cards.Add("VAC_428", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    if (m.Controller != controller) m.IsFrozen = true;
                    else Enchant(game, "VAC_428e", source, m);
                })
            }));
            cards.Add("VAC_428e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)) }));
            // VAC_445 SPELL 4 (Death Knight): summon five 1/1 Ghouls that attack random enemies
            cards.Add("VAC_445", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var ghouls = new List<Minion>();
                    for (int i = 0; i < 5; i++)
                    {
                        var g = Summon(game, controller, source, "VAC_445t", SummonSide.SPELL);
                        if (g != null) ghouls.Add(g);
                    }
                    foreach (var g in ghouls) if (!Dead(g)) AttackRandomEnemy(game, controller, g, null);
                })
            }));
            cards.Add("VAC_445t", new CardDef());
            // VAC_457 SPELL 3 (Priest): each player summons their highest Cost minion that died this game
            cards.Add("VAC_457", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var c in new[] { controller, controller.Opponent })
                    {
                        var died = DiedThisGame(game, c).Where(x => x.Type == CardType.MINION).ToList();
                        if (died.Count == 0) continue;
                        int top = died.Max(x => x.Cost);
                        var pick = PickOne(game, died.Where(x => x.Cost == top).ToList());
                        if (pick != null) Summon(game, c, source, pick.Id, SummonSide.SPELL);
                    }
                })
            }) { Configure = UsesHistory });
            // VAC_509 SPELL 8 (Mage, Epic): summon three 3/6 Water Elementals that Freeze; they attack random enemies
            cards.Add("VAC_509", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var list = new List<Minion>();
                    for (int i = 0; i < 3; i++)
                    {
                        var w = Summon(game, controller, source, "VAC_509t", SummonSide.SPELL);
                        if (w != null) list.Add(w);
                    }
                    foreach (var w in list) if (!Dead(w)) AttackRandomEnemy(game, controller, w, null);
                })
            }));
            cards.Add("VAC_509t", new CardDef());
            // VAC_513 SPELL 2 (Death Knight, Epic): freeze a character; draw a card for each Frozen character
            cards.Add("VAC_513", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) c.IsFrozen = true;
                    int frozen = new[] { game.Player1, game.Player2 }.Sum(p => (p.Hero.IsFrozen ? 1 : 0) + p.BoardZone.Count(m => m.IsFrozen));
                    for (int i = 0; i < frozen; i++) Generic.Draw(controller);
                })
            }));
            // VAC_526 SPELL 4 (Warrior, Rare): deal $7 damage to a minion; give a random minion in your hand stats equal to the excess damage (VAC_526e)
            cards.Add("VAC_526", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m) || Dead(m)) return;
                    int amount = SpellDamageRules.Amount((IPlayable)source, 7);
                    int excess = Math.Max(0, amount - m.Health);
                    Dmg(source, m, 7, true);
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                    if (pick != null && excess > 0) Enchant(game, "VAC_526e", source, pick, excess, excess);
                })
            }));
            cards.Add("VAC_526e", ScriptStats);
            // VAC_528 SPELL 3 (Warrior, Rare): draw three minions of different minion types
            cards.Add("VAC_528", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var used = new HashSet<Race>();
                    for (int i = 0; i < 3; i++)
                    {
                        var drawn = DrawWhere(game, controller, p => p is Minion && p.Card.Races.Count > 0 && !used.Contains(MainRace(p.Card)));
                        if (drawn == null) break;
                        used.Add(MainRace(drawn.Card));
                    }
                })
            }));
            // VAC_939 SPELL 2 (Warlock): destroy a friendly minion to draw 3 cards
            cards.Add("VAC_939", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m) || Dead(m)) return;
                    m.Destroy();
                    for (int i = 0; i < 3; i++) Generic.Draw(controller);
                })
            }));
        }

        private static void Spells2(Dictionary<string, CardDef> cards)
        {
            // VAC_948 SPELL 8 (Druid, Rare): resurrect three of your different highest Cost Taunt minions
            cards.Add("VAC_948", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var died = DiedThisGame(game, controller).Where(c => c.Type == CardType.MINION && c.Taunt)
                        .GroupBy(c => c.Id).Select(g => g.First()).OrderByDescending(c => c.Cost).Take(3).ToList();
                    ResurrectAll(game, controller, source, died);
                })
            }) { Configure = UsesHistory });
            // VAC_952 SPELL 4 (Warlock, Rare): deal $4 damage to a minion; if it dies, your next Deathrattle minion costs (3) less (VAC_952e)
            cards.Add("VAC_952", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m) || Dead(m)) return;
                    Dmg(source, m, 4, true);
                    if (Dead(m)) Enchant(game, "VAC_952e", source, controller);
                })
            }));
            cards.Add("VAC_952e", NextCostsLess(3, p => p is Minion && p.Card.Deathrattle));
            // VAC_953 SPELL 3 (Mage, Rare): deal $2 damage to all minions; if none die, deal $2 more
            cards.Add("VAC_953", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var all = controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => !Dead(m)).ToList();
                    foreach (var m in all) Dmg(source, m, 2, true);
                    if (all.Any(m => Dead(m))) return;
                    foreach (var m in all) Dmg(source, m, 2, true);
                })
            }));
            // VAC_408 SPELL 2 (Hunter, Rare): discover a minion from your deck; give all copies of it +2/+1 wherever they are (VAC_408e)
            cards.Add("VAC_408", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Minion, (game, controller, source, chosen) =>
                {
                    var copies = controller.DeckZone.Concat(controller.HandZone).Concat(controller.BoardZone.Cast<IPlayable>())
                        .Where(p => p.Card.IsSameCardAs(chosen.Card)).ToList();
                    foreach (var c in copies) Enchant(game, "VAC_408e", source, c);
                })
            }));
            cards.Add("VAC_408e", Stats(2, 1));
            // VAC_410 SPELL 6 (Hunter, Rare): choose an enemy; summon two 3/3 Birds with Immune while attacking to attack it
            cards.Add("VAC_410", new CardDef(EnemyTarget9, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var birds = new List<Minion>();
                    for (int i = 0; i < 2; i++)
                    {
                        var b = Summon(game, controller, source, "VAC_410t", SummonSide.SPELL);
                        if (b != null) birds.Add(b);
                    }
                    foreach (var b in birds)
                        if (target is ICharacter victim && !Dead(b) && !Dead(victim)) AttackWith(game, controller, b, victim);
                })
            }));
            cards.Add("VAC_410t", new CardDef());
            // VAC_417 SPELL 6 (Priest, Epic): summon a copy of an enemy minion; if you have 20 or less Health, destroy the original
            cards.Add("VAC_417", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m) || Dead(m)) return;
                    Summon(game, controller, source, m.Card.Id, SummonSide.SPELL);
                    if (controller.Hero.Health <= 20) m.Destroy();
                })
            }));
            // VAC_533 SPELL 3 (Warrior, Epic): summon a 0/4 Entree for your opponent; when it dies, you summon a minion from your deck
            cards.Add("VAC_533", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => SummonFor(game, controller, source, "VAC_533t")) }));
            // VAC_925 SPELL 2 (Demon Hunter): at the start of your next turn, summon two 1/1 Pirates with Charge
            cards.Add("VAC_925", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    RemoveAfterTriggered = true,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        Summon(game, controller, source, "VAC_926t", SummonSide.SPELL);
                        Summon(game, controller, source, "VAC_926t", SummonSide.SPELL);
                    })
                }
            }));
            // VAC_928 SPELL 3 (Demon Hunter, Rare): both players draw 3 cards; Outcast: only you do
            cards.Add("VAC_928", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++) Generic.Draw(controller);
                    if (OutcastRules.PlayedFromEdge((IPlayable)source)) return;
                    for (int i = 0; i < 3; i++) Generic.Draw(controller.Opponent);
                })
            }));
            // VAC_931 SPELL 3 (Demon Hunter, Rare): choose a minion; this turn, your hero steals 4 Attack from it (VAC_931e, VAC_931e1)
            cards.Add("VAC_931", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m) || Dead(m)) return;
                    int stolen = Math.Min(4, Math.Max(0, m.AttackDamage));
                    TurnEffect(game, source, m, "VAC_931e", -stolen);
                    TurnEffect(game, source, controller.Hero, "VAC_931e1", stolen);
                })
            }));
            cards.Add("VAC_931e", ScriptAttack);
            cards.Add("VAC_931e1", ScriptAttack);
            // VAC_944 SPELL 2 (Warlock, Epic): give a minion +3/+3 and "At the start of your turn, deal 3 damage to your hero" (VAC_944e)
            cards.Add("VAC_944", new CardDef(MinionTarget, new Power { PowerTask = Cust((game, controller, source, target) => { if (target != null) Enchant(game, "VAC_944e", source, target); }) }));
            cards.Add("VAC_944e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(3)),
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) => Generic.DamageCharFunc(controller.Hero, controller.Hero, 3, false))
                }
            }));
            // WORK_003 SPELL 4 (Paladin): restore #4 Health to your hero, summon 3 Silver Hand Recruits, draw 2 cards
            cards.Add("WORK_003", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    controller.Hero.TakeHeal((IPlayable)source, 4);
                    for (int i = 0; i < 3; i++) Summon(game, controller, source, "CS2_101t", SummonSide.SPELL);
                    Generic.Draw(controller);
                    Generic.Draw(controller);
                })
            }));
            // WORK_004 SPELL 4 (Rogue, Rare): shuffle a card from each other class into your deck; they cost (1) (WORK_004e); draw one
            cards.Add("WORK_004", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var shuffled = new List<IPlayable>();
                    foreach (var cls in Classes.Where(c => c != controller.HeroClass))
                    {
                        var pool = PoolOf(source, CardType.MINION, cls, c => true).Concat(PoolOf(source, CardType.SPELL, cls, c => true))
                            .Concat(PoolOf(source, CardType.WEAPON, cls, c => true)).Where(c => c.Class == cls).ToArray();
                        var pick = PickOne(game, pool);
                        if (pick == null) continue;
                        var entity = Entity.FromCard(controller, pick);
                        if (!Generic.ShuffleIntoDeck(controller, source, entity)) continue;
                        Enchant(game, "WORK_004e", source, entity);
                        shuffled.Add(entity);
                    }
                    var draw = PickOne(game, shuffled);
                    if (draw != null) Generic.Draw(controller, draw);
                })
            }));
            cards.Add("WORK_004e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) }));
            // WORK_008 SPELL 4 (Warlock, Rare): deal $4 damage to all minions; excess damage hits your hero
            cards.Add("WORK_008", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int amount = SpellDamageRules.Amount((IPlayable)source, 4);
                    int excess = 0;
                    var all = controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => !Dead(m)).ToList();
                    foreach (var m in all)
                    {
                        excess += Math.Max(0, amount - m.Health);
                        Dmg(source, m, 4, true);
                    }
                    if (excess > 0) Dmg(source, controller.Hero, excess, false);
                })
            }));
            // WORK_012 SPELL 7 (Mage): fill your board with random Naga
            cards.Add("WORK_012", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.NAGA));
                    while (!controller.BoardZone.IsFull)
                    {
                        var pick = PickOne(game, pool);
                        if (pick == null || Summon(game, controller, source, pick.Id, SummonSide.SPELL) == null) break;
                    }
                })
            }));
            // WORK_020 SPELL 4 (Hunter, Rare): add 8 Bananas to your hand; any that can't fit are randomly fed to friendly minions in play
            cards.Add("WORK_020", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 8; i++)
                    {
                        if (!controller.HandZone.IsFull) { AddCardToHand(controller, Cards.FromId("EX1_014t")); continue; }
                        var pick = PickOne(game, controller.BoardZone.Where(m => !Dead(m)).ToList());
                        if (pick != null) Enchant(game, "EX1_014te", source, pick);
                    }
                })
            }));
            // WORK_021 SPELL 3 (Warrior, Rare): give a random minion in your hand +4/+4 (WORK_021e); if it's the only one there, reduce its Cost by (2)
            cards.Add("WORK_021", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var minions = controller.HandZone.Where(p => p is Minion).ToList();
                    var pick = PickOne(game, minions);
                    if (pick == null) return;
                    Enchant(game, "WORK_021e", source, pick);
                    if (minions.Count == 1) Enchant(game, "TOY_355e2", source, pick);
                })
            }));
            cards.Add("WORK_021e", PlusPlus(4));
                        // WORK_028 SPELL 4 (Death Knight, Rare): give ALL minions Reborn, then destroy all minions
            cards.Add("WORK_028", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var all = controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => !Dead(m)).ToList();
                    foreach (var m in all) m[GameTag.REBORN] = 1;
                    foreach (var m in all) m.Destroy();
                })
            }));
            // VAC_700 SPELL 8 (Rogue, Epic): destroy two random enemy minions; costs (1) less for each card you've played from another class
            cards.Add("VAC_700", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList();
                    for (int i = 0; i < 2 && pool.Count > 0; i++)
                    {
                        var pick = PickOne(game, pool);
                        pool.Remove(pick);
                        pick.Destroy();
                    }
                }),
                Aura = new AdaptiveCostEffect(p => p.Controller.PlayHistory.Count(e => OtherClassCard(p.Controller, e.SourceCard)))
            }));
        }

        private static void Locations(Dictionary<string, CardDef> cards)
        {
            // VAC_334 LOCATION 3 (Rogue, Rare): draw a card; if you play it this turn, reopen this
            cards.Add("VAC_334", ReopeningLocation((game, controller, source, target) =>
            {
                var drawn = Generic.Draw(controller);
                source[GameTag.TAG_SCRIPT_DATA_NUM_1] = drawn?.Id ?? 0;
                source[GameTag.TAG_SCRIPT_DATA_NUM_2] = game.Turn;
            }, TriggerType.AFTER_PLAY_CARD, (game, source, ev) =>
                ev != null && source[GameTag.TAG_SCRIPT_DATA_NUM_1] != 0 && ev.Id == source[GameTag.TAG_SCRIPT_DATA_NUM_1] && source[GameTag.TAG_SCRIPT_DATA_NUM_2] == game.Turn));
            // VAC_409 LOCATION 2 (Hunter, Rare): your next Battlecry minion costs (1) less (VAC_409e); after you play a Battlecry minion, reopen this
            cards.Add("VAC_409", ReopeningLocation((game, controller, source, target) => Enchant(game, "VAC_409e", source, controller),
                TriggerType.AFTER_PLAY_CARD, (game, source, ev) => ev != null && IsBattlecryMinion(ev)));
            cards.Add("VAC_409e", NextCostsLess(1, IsBattlecryMinion));
            // VAC_425 LOCATION 4 (Death Knight, Rare): deal 3 damage randomly split among all enemies; after a friendly minion dies, reopen this
            cards.Add("VAC_425", ReopeningLocation((game, controller, source, target) => SplitDamage(game, controller, source, 3, false),
                TriggerType.DEATH, (game, source, ev) => ev is Minion));
            // VAC_517 LOCATION 3 (Druid, Rare): discover a Taunt minion; after you gain Armor, reopen this
            cards.Add("VAC_517", ReopeningLocation((game, controller, source, target) =>
                DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Taunt))),
                TriggerType.ARMOR, (game, source, ev) => true));
            // VAC_522 LOCATION 3 (Mage): discover a spell that costs (3) or less; after you cast a spell, reopen this
            cards.Add("VAC_522", ReopeningLocation((game, controller, source, target) =>
                DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c.Cost <= 3))),
                TriggerType.AFTER_CAST, (game, source, ev) => true));
            // VAC_929 LOCATION 4 (Demon Hunter, Rare): summon two 1/1 Pirates with Charge; after your hero attacks, reopen this
            cards.Add("VAC_929", ReopeningLocation((game, controller, source, target) =>
            {
                Summon(game, controller, source, "VAC_926t", SummonSide.SPELL);
                Summon(game, controller, source, "VAC_926t", SummonSide.SPELL);
            }, TriggerType.AFTER_ATTACK, (game, source, ev) => true));
        }
    }
}
