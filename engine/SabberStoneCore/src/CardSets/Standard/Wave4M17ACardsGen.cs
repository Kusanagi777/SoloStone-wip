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

using static SabberStoneCore.CardSets.Standard.Wave4M17CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M17, part A: the minions and weapons of The Great Dark Beyond (GDB_).</summary>
    public static class Wave4M17ACardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Draenei(cards);
            Others(cards);
            Crew(cards);
        }

        private static void NextDraenei(Dictionary<string, CardDef> cards, string minionId, string rowId, Action<Game, Controller, Enchantment, IPlayable> effect, string rowOfBuff = null, CardDef buff = null, int count = 1)
        {
            cards.Add(minionId, new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, rowId, source, controller, count)) }));
            cards.Add(rowId, AfterNext(IsDraenei, effect));
            if (rowOfBuff != null) cards.Add(rowOfBuff, buff);
        }

        private static void Draenei(Dictionary<string, CardDef> cards)
        {
            // GDB_135 MINION 4 (Mage, Draenei): Battlecry: the next Draenei you play refreshes Mana Crystals equal to its Attack (GDB_135e)
            NextDraenei(cards, "GDB_135", "GDB_135e", (game, controller, e, played) =>
                controller.UsedMana = Math.Max(0, controller.UsedMana - (played is Minion m ? m.AttackDamage : 0)));
            // GDB_229 MINION 3 (Warrior, Draenei): Battlecry: the next Draenei you play immediately attacks a random enemy (GDB_229e)
            NextDraenei(cards, "GDB_229", "GDB_229e", (game, controller, e, played) =>
            {
                if (played is Minion m && m.Zone == controller.BoardZone && !Dead(m)) AttackRandomEnemy(game, controller, m, null);
            });
            // GDB_232 MINION 4 (Warrior, Draenei): Battlecry: the next Draenei you play gives your hero its Attack for that turn (GDB_232e, GDB_232e2)
            NextDraenei(cards, "GDB_232", "GDB_232e", (game, controller, e, played) =>
            {
                if (played is Minion m) Enchant(game, "GDB_232e2", e, controller.Hero, m.AttackDamage);
            });
            cards.Add("GDB_232e2", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true, IsOneTurnEffect = true } }));
            // GDB_444 MINION 2 (Shaman, Draenei): Battlecry: the next Draenei you play costs (2) less, but has Overload: (2) (GDB_444e)
            cards.Add("GDB_444", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "GDB_444e", source, controller)) }));
            cards.Add("GDB_444e", AfterNext(IsDraenei, null, IsDraenei, 2, 2));
            // GDB_450 MINION 4 (class 12, Draenei): Battlecry: gain two random Bonus Effects; the next Draenei you play gains two as well (GDB_450e)
            cards.Add("GDB_450", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (source is Minion m) BonusEffects.GiveRandom(m, (IPlayable)source, 2);
                    Enchant(game, "GDB_450e", source, controller);
                })
            }));
            cards.Add("GDB_450e", AfterNext(IsDraenei, (game, controller, e, played) =>
            {
                if (played is Minion m && !Dead(m)) BonusEffects.GiveRandom(m, e.Creator ?? e, 2);
            }));
            // GDB_455 MINION 4 (Priest, Draenei, Legendary): Battlecry: the next two Draenei you play summon a copy of themselves (GDB_455e)
            NextDraenei(cards, "GDB_455", "GDB_455e", (game, controller, e, played) =>
            {
                if (played is Minion m && m.Zone == controller.BoardZone) Summon(game, controller, m, m.Card.Id, SummonSide.RIGHT);
            }, count: 2);
            // GDB_720 MINION 1 (class 12, Draenei): Battlecry: the next Draenei you play gains +2/+1 (GDB_720e, GDB_720e1)
            NextDraenei(cards, "GDB_720", "GDB_720e", (game, controller, e, played) =>
            {
                if (played is Minion m && !Dead(m)) Enchant(game, "GDB_720e1", e, m);
            });
            cards.Add("GDB_720e1", Stats(2, 1));
            // GDB_861 MINION 2 (class 12, Draenei, Rush): Battlecry: the next Draenei you play gains +2 Health and Rush (GDB_861e, GDB_861e2)
            NextDraenei(cards, "GDB_861", "GDB_861e", (game, controller, e, played) =>
            {
                if (played is Minion m && !Dead(m)) { Enchant(game, "GDB_861e2", e, m); GrantRush(m); }
            });
            cards.Add("GDB_861e2", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2), Effects.Rush) }));
            // GDB_722 MINION 3 (class 12, Draenei): Battlecry and Deathrattle: give all Draenei in your hand +2/+1 (GDB_722e)
            var crimson = Cust((game, controller, source, target) =>
            {
                foreach (var p in controller.HandZone.Where(IsDraenei).ToArray()) Enchant(game, "GDB_722e", source, p);
            });
            cards.Add("GDB_722", new CardDef(new Power { PowerTask = crimson, DeathrattleTask = crimson }));
            cards.Add("GDB_722e", Stats(2, 1));
            // GDB_723 MINION 2 (class 12, Draenei): Battlecry: get 3 random Temporary Draenei
            cards.Add("GDB_723", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, IsDraeneiCard);
                    for (int i = 0; i < 3; i++) MakeTemporary(AddRandomToHand(game, controller, source, pool));
                })
            }));
            // GDB_461 MINION 1 (class 12): Battlecry: get a copy of the last Draenei you played
            cards.Add("GDB_461", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var last = PlayedMinionCards(game, controller).Where(IsDraeneiCard).LastOrDefault();
                    if (last != null) AddCardToHand(controller, last);
                })
            }));
            // GDB_721 MINION 4 (Paladin, Draenei): Divine Shield; Battlecry and Deathrattle: your Librams cost (1) less this game (GDB_726e)
            var libram = Cust((game, controller, source, target) => Enchant(game, "GDB_726e", source, controller));
            cards.Add("GDB_721", new CardDef(new Power { PowerTask = libram, DeathrattleTask = libram }));
            // GDB_726 WEAPON 3 (Paladin): Battlecry and Deathrattle: your Librams cost (1) less this game (GDB_726e)
            cards.Add("GDB_726", new CardDef(new Power { PowerTask = libram, DeathrattleTask = libram }));
            cards.Add("GDB_726e", CostsLessThisGame(p => p is Spell && p.Card[Wave4M2CardsGen.Libram] == 1, 1));
            // GDB_230 MINION 4 (Warrior, Draenei): Immune while attacking; at the end of EACH turn, swap this minion's Attack and Health (GDB_230e)
            cards.Add("GDB_230", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    SingleTask = Cust((game, controller, source, target) =>
                        new SwapAttackHealthTask(EntityType.SOURCE, "GDB_230e").Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() }))
                }
            }));
            cards.Add("GDB_230e", new CardDef { Configure = card => card.Power = new Power() });
            // GDB_231 WEAPON 2 (Warrior): after your hero attacks, give all Draenei in your hand +2 Attack (GDB_231e)
            cards.Add("GDB_231", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var p in controller.HandZone.Where(IsDraenei).ToArray()) Enchant(game, "GDB_231e", source, p);
                    })
                }
            }));
            cards.Add("GDB_231e", Attack(2));
            // GDB_235 MINION 5 (Warrior, Draenei, Legendary): after this attacks, all other friendly minions can attack again
            cards.Add("GDB_235", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var m in controller.BoardZone.ToArray()) if (m != source && !Dead(m) && m.NumAttacksThisTurn > 0) { m.NumAttacksThisTurn = 0; m.IsExhausted = false; }
                    })
                }
            }));
            // GDB_841 MINION 1 (Hunter, Draenei): after you Discover a card, get a copy of it: not scripted (no Discover event)
        }

        private static void Others(Dictionary<string, CardDef> cards)
        {
            // GDB_132 MINION 3 (class 12, Demon): Battlecry: 2 damage to an enemy minion; if it dies, Discover a Demon
            cards.Add("GDB_132", new CardDef(OptionalEnemyMinion, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Dmg(source, m, 2, false);
                    game.DeathProcessingAndAuraUpdate();
                    if (!Dead(m)) return;
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.DEMON))));
                })
            }));
            // GDB_321 MINION 5 (class 12, All): after this survives damage, gain a random Bonus Effect
            cards.Add("GDB_321", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Minion m && !Dead(m)) BonusEffects.GiveRandom(m, m, 1);
                    })
                }
            }));
            // GDB_331 MINION 8 (class 12, Elemental): Deathrattle: summon two 4/4 Splitting Boulders, then 2/2 Stones, then 1/1 Pebbles
            cards.Add("GDB_331", new CardDef(new Power { DeathrattleTask = new SummonTask("GDB_331t1", 2, SummonSide.DEATHRATTLE) }));
            cards.Add("GDB_331t1", new CardDef(new Power { DeathrattleTask = new SummonTask("GDB_331t2", 2, SummonSide.DEATHRATTLE) }));
            cards.Add("GDB_331t2", new CardDef(new Power { DeathrattleTask = new SummonTask("GDB_331t3", 2, SummonSide.DEATHRATTLE) }));
            cards.Add("GDB_331t3", new CardDef());
            // GDB_333 MINION 1 (class 12, Pirate): Deathrattle: your next weapon costs (1) less (GDB_333e)
            cards.Add("GDB_333", new CardDef(new Power { DeathrattleTask = Cust((game, controller, source, target) => Enchant(game, "GDB_333e", source, controller)) }));
            cards.Add("GDB_333e", NextCostsLess(1, p => p is Weapon));
            // GDB_343 MINION 3 (class 12, Elemental): Rush, Taunt, Stealth
            cards.Add("GDB_343", new CardDef());
            // GDB_435 MINION 2 (class 12, Elemental): Battlecry: shuffle 3 Asteroids into your deck
            cards.Add("GDB_435", new CardDef(new Power { PowerTask = new AddCardTo("GDB_430", EntityType.DECK, 3) }));
            // GDB_901 MINION 3 (Shaman, Elemental): Battlecry: 3 damage to an enemy minion; shuffle 3 Asteroids into your deck
            cards.Add("GDB_901", new CardDef(OptionalEnemyMinion, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m) Dmg(source, m, 3, false);
                    new AddCardTo("GDB_430", EntityType.DECK, 3).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            // GDB_440 MINION 4 (Priest): Battlecry: if the combined Health of both heroes is exactly 42, set your hero's Health to 42 (GDB_440e)
            cards.Add("GDB_440", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int mine = controller.Hero.Health, theirs = controller.Opponent.Hero.Health;
                    if (mine + theirs == 42) Enchant(game, "GDB_440e", source, controller.Hero, 42 - mine);
                })
            }));
            cards.Add("GDB_440e", ScriptHealth);
            // GDB_443 MINION 7 (Shaman, Draenei): Battlecry: Discover a spell from your deck; reduce its Cost by (5)
            cards.Add("GDB_443", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Spell, (game, controller, source, chosen) =>
                {
                    var drawn = Generic.Draw(controller, chosen);
                    if (drawn != null && drawn.Zone == controller.HandZone) Enchant(game, Less5, source, drawn);
                })
            }));
            // GDB_468 MINION 10 (Death Knight): Taunt, Reborn; Deathrattle: resurrect a different friendly Deathrattle minion
            cards.Add("GDB_468", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                    Resurrect(game, controller, source, c => c[GameTag.DEATHRATTLE] == 1 && !c.IsSameCardAs(source.Card)))
            }));
            // GDB_477 MINION 8 (Death Knight, Beast, Legendary): Battlecry: destroy both players' decks except the 8 highest Cost cards in each
            cards.Add("GDB_477", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var player in new[] { controller, controller.Opponent })
                    {
                        var keep = player.DeckZone.OrderByDescending(p => p.Cost).Take(8).ToList();
                        foreach (var card in player.DeckZone.ToList()) if (!keep.Contains(card)) DestroyCard(game, card);
                    }
                })
            }));
            // GDB_840 MINION 2 (Hunter): Deathrattle: summon a 3/5 Beast that attacks the lowest Health enemy (GDB_840t)
            cards.Add("GDB_840", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var beast = Summon(game, controller, source, "GDB_840t", SummonSide.DEATHRATTLE);
                    var low = LowestEnemy(game, controller);
                    if (beast != null && low != null) AttackWith(game, controller, beast, low);
                })
            }));
            cards.Add("GDB_840t", new CardDef());
            // GDB_862 MINION 7 (class 12, Draenei): Taunt, Deathrattle: get two random Holy spells that cost (3) less
            cards.Add("GDB_862", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) GetRandom(game, controller, source, CardType.SPELL, IsHolyCard9, Less3);
                })
            }));
            // GDB_863 MINION 5 (class 12, Draenei): Battlecry: set the Cost of a random spell in your hand to this minion's Cost (GDB_863e)
            cards.Add("GDB_863", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Spell).ToList());
                    if (pick != null) Enchant(game, "GDB_863e", source, pick, ((IPlayable)source).Card.Cost);
                })
            }));
            cards.Add("GDB_863e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } }));
            // GDB_874 MINION 2 (class 12, Draenei): Battlecry: at the start of your next turn, Discover a spell (GDB_874e)
            cards.Add("GDB_874", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "GDB_874e", source, controller)) }));
            cards.Add("GDB_874e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Enchantment e) e.Remove();
                        DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, controller.HeroClass, c => true)));
                    })
                }
            }));
            // GDB_878 MINION 2 (class 12, Murloc): Battlecry: give your other Murlocs "Deathrattle: Draw a card" (GDB_878e)
            cards.Add("GDB_878", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.Where(x => x != source && x.IsRace(Race.MURLOC)).ToArray()) Enchant(game, "GDB_878e", source, m);
                })
            }));
            cards.Add("GDB_878e", new CardDef(new Power { DeathrattleTask = new DrawTask() }));
            // GDB_141 MINION 3 (Paladin, Draenei, Legendary): Rush; Deathrattle: get three different Librams from an older timeline (Librams that are not Standard legal)
            cards.Add("GDB_141", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pool = PastPool(source, CardType.SPELL, c => c[Wave4M2CardsGen.Libram] == 1);
                    foreach (var c in Offer(game, pool, 3)) AddCardToHand(controller, c);
                })
            }));
            // GDB_846 MINION 3 (Hunter, Draenei, Legendary): Battlecry: replace your Hero Power with Tracking (GDB_846hp: Discover a card from your deck)
            cards.Add("GDB_846", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    new ReplaceHeroPower(Cards.FromId("GDB_846hp")).Process(game, controller, controller.Hero, null, new TaskStack { Playables = new List<IPlayable>() }))
            }));
            cards.Add("GDB_846hp", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => true, (game, controller, source, chosen) => Generic.Draw(controller, chosen))
            }));
            // GDB_472 MINION 3 (Rogue, Demon, Legendary): Combo: get a Backstab; undamaged enemy minions take double damage: not scripted (no damage multiplier)
        }

        private static void Crew(Dictionary<string, CardDef> cards)
        {
            // GDB_471t..t8 MINION 4 (Draenei Crewmates, each with its own keyword): Battlecry: summon every adjoining Crewmate of your hand
            foreach (var id in CrewIds)
                cards.Add(id, new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => SummonAdjoiningCrew(game, controller, source)) }));
            // GDB_471 MINION 2 (Demon Hunter, Draenei): at the end of your turn, get a 4/4 Crewmate with a random Bonus Effect
            cards.Add("GDB_471", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) => Crewmate(game, controller, source))
                }
            }));
            // GDB_117 MINION 4 (Demon Hunter, Draenei, Legendary): Rush; Battlecry: shuffle all 8 Crewmates into your deck; Deathrattle: draw two Crewmates
            cards.Add("GDB_117", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var id in CrewIds) new AddCardTo(id, EntityType.DECK, 1).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                }),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) DrawWhere(game, controller, IsCrew);
                })
            }));
        }
    }
}
