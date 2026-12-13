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

using static SabberStoneCore.CardSets.Standard.Wave4M6AlteracBCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M17, part C: the StarCraft cards (SC_) of The Great Dark Beyond and the Caverns of Time cards (WON_).</summary>
    public static class Wave4M17CCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Zerg(cards);
            Protoss(cards);
            Caverns(cards);
        }

        private static readonly string[] SpareParts = { "PART_001", "PART_002", "PART_003", "PART_004", "PART_005", "PART_006", "PART_007" };

        private static bool HasZergOther(Controller controller, IEntity source) => controller.BoardZone.Any(m => m != source && IsZerg(m));

        private static void Zerg(Dictionary<string, CardDef> cards)
        {
            // SC_001 SPELL 1 (Death Knight): get a 1/1 Baneling that explodes (SC_019t); if you control a Zerg minion, get another
            cards.Add("SC_001", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    AddCardToHand(controller, Cards.FromId("SC_019t"));
                    if (controller.BoardZone.Any(m => IsZerg(m))) AddCardToHand(controller, Cards.FromId("SC_019t"));
                })
            }));
            // SC_019t MINION 1 (Zerg): Deathrattle: deal damage equal to this minion's Attack to all enemy minions
            cards.Add("SC_019t", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int amount = source is Minion me ? me.AttackDamage : 1;
                    foreach (var m in controller.Opponent.BoardZone.ToList()) Dmg(source, m, amount, false);
                })
            }));
            // SC_008 MINION 3 (Hunter, Zerg): Battlecry: deal 2 damage to a random enemy; repeat for each other Zerg minion you control
            cards.Add("SC_008", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int times = 1 + controller.BoardZone.Count(m => m != source && IsZerg(m));
                    for (int i = 0; i < times; i++) DamageRandomEnemy(game, controller, source, 2, false);
                })
            }));
            // SC_009 MINION 4 (Demon Hunter, Zerg): after a friendly minion attacks, deal 1 damage to a random enemy (2 if it's a Zerg)
            cards.Add("SC_009", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var attacker = target ?? EventSource(game);
                        DamageRandomEnemy(game, controller, source, IsZerg(attacker) ? 2 : 1, false);
                    })
                }
            }));
            // SC_010 MINION 1 (Zerg): Battlecry: summon a 1/1 Zergling
            cards.Add("SC_010", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Summon(game, controller, source, "SC_010", SummonSide.RIGHT)) }));
            // SC_012 MINION 2 (Hunter, Zerg): when you draw this, get a copy of it; Battlecry: if you control another Zerg minion, gain +1/+2 (SC_012e)
            cards.Add("SC_012", new CardDef(new Power
            {
                TopdeckTask = Cust((game, controller, source, target) => AddCardToHand(controller, source.Card)),
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (HasZergOther(controller, source)) Enchant(game, "SC_012e", source, source);
                })
            }));
            cards.Add("SC_012e", Stats(1, 2));
            // SC_015 SPELL 3 (Zerg): draw two Zerg cards; they cost (1) less
            cards.Add("SC_015", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var drawn = DrawZerg(game, controller);
                        if (drawn != null) Enchant(game, Less1, source, drawn);
                    }
                })
            }));
            // SC_021 SPELL 2 (Hunter, Zerg): give your minions +1 Attack (SC_021e2); give your Zerg an extra +1/+1 (SC_021e)
            cards.Add("SC_021", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.ToList())
                        Enchant(game, IsZerg(m) ? "SC_021e" : "SC_021e2", source, m);
                })
            }));
            cards.Add("SC_021e", Stats(2, 1));
            cards.Add("SC_021e2", Attack(1));
            // SC_023 MINION 2 (Warlock, Zerg): Taunt, can't attack; has +3 Attack if you control a Location
            cards.Add("SC_023", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => p.Controller.BoardZone.HasLocations ? 3 : 0)
            }));
        }

        private static void Protoss(Dictionary<string, CardDef> cards)
        {
            // SC_750 SPELL 4 (Protoss): draw 2 Protoss cards; summon a 3/4 Zealot with Charge (SC_751t)
            cards.Add("SC_750", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) DrawWhere(game, controller, p => IsProtoss(p));
                    Summon(game, controller, source, "SC_751t", SummonSide.SPELL);
                })
            }));
            cards.Add("SC_751t", new CardDef());
            // SC_751 LOCATION 4 (Protoss): your next Protoss minion costs (3) less (SC_751e)
            cards.Add("SC_751", LocationNoTarget((game, controller, source, target) => Enchant(game, "SC_751e", source, controller)));
            cards.Add("SC_751e", NextCostsLess(3, p => p is Minion && IsProtoss(p)));
            // SC_753 SPELL 2 (Protoss): deal $3 damage; if this kills a minion, your Protoss minions cost (1) less this game (SC_755e)
            cards.Add("SC_753", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter c)) return;
                    Dmg(source, c, 3, true);
                    game.DeathProcessingAndAuraUpdate();
                    if (c is Minion m && Dead(m)) Enchant(game, "SC_755e", source, controller);
                })
            }));
            // SC_755 SPELL 0 (Druid, Protoss): your next Protoss card this turn costs (2) less (SC_755e2); SC_755e: Protoss minions cost (1) less this game
            cards.Add("SC_755", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "SC_755e2", source, controller)) }));
            cards.Add("SC_755e", CostsLessThisGame(p => p is Minion && IsProtoss(p), 1));
            cards.Add("SC_755e2", NextCardCostsLess(2, e => e is IPlayable p && IsProtoss(p), true));
            // SC_756 MINION 12 (Druid, Mech, Protoss): at the end of your turn, summon four 4/1 Interceptors that attack random enemies (SC_756t)
            cards.Add("SC_756", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var made = new List<Minion>();
                        for (int i = 0; i < 4; i++)
                        {
                            var m = Summon(game, controller, source, "SC_756t", SummonSide.RIGHT);
                            if (m != null) made.Add(m);
                        }
                        foreach (var m in made) if (m.Zone == controller.BoardZone && !Dead(m)) AttackRandomEnemy(game, controller, m, null);
                    })
                }
            }));
            cards.Add("SC_756t", new CardDef());
            // SC_759 SPELL 2 (Mage, Protoss): gain 6 Armor; your next Protoss spell costs (2) less (SC_759e)
            cards.Add("SC_759", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    controller.Hero.GainArmor((IPlayable)source, 6);
                    Enchant(game, "SC_759e", source, controller);
                })
            }));
            cards.Add("SC_759e", NextCostsLess(2, p => p is Spell && IsProtoss(p)));
            // SC_760 SPELL 3 (Mage, Protoss): deal $5 damage to a minion; get a random Protoss spell
            cards.Add("SC_760", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m) Dmg(source, m, 5, true);
                    GetFromFamily(game, controller, source, CardType.SPELL, IsProtossCard);
                })
            }));
            // SC_761 SPELL 2 (Rogue, Protoss): draw a Protoss minion; Combo: it costs (2) less
            cards.Add("SC_761", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DrawWhere(game, controller, p => p is Minion && IsProtoss(p))),
                ComboTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion && IsProtoss(p));
                    if (drawn != null) Enchant(game, Less2, source, drawn);
                })
            }));
            // SC_762 MINION 12 (Priest, Mech, Protoss): Taunt; Battlecry and Deathrattle: get two random Protoss minions
            var two = Cust((game, controller, source, target) =>
            {
                for (int i = 0; i < 2; i++) GetFromFamily(game, controller, source, CardType.MINION, IsProtossCard);
            });
            cards.Add("SC_762", new CardDef(new Power { PowerTask = two, DeathrattleTask = two }));
            // SC_763 MINION 7 (Druid, Mech, Protoss): Taunt, Divine Shield; Battlecry: spend 4 Mana to double this minion's stats (SC_763e)
            cards.Add("SC_763", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion m) || controller.RemainingMana < 4) return;
                    controller.UsedMana += 4;
                    Enchant(game, "SC_763e", source, m, m.AttackDamage, m.Health);
                })
            }));
            cards.Add("SC_763e", ScriptStats);
            // SC_764 MINION 2 (Priest, Mech, Protoss): Lifesteal; Deathrattle: your Protoss minions cost (1) less this game (SC_755e)
            cards.Add("SC_764", new CardDef(new Power { DeathrattleTask = Cust((game, controller, source, target) => Enchant(game, "SC_755e", source, controller)) }));
            // SC_783 MINION 3 (Mech, Protoss): Rush, Divine Shield; Battlecry: if this costs (0), gain +2/+2 (SC_783e)
            cards.Add("SC_783", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (PlayedFree(source)) Enchant(game, "SC_783e", source, source); })
            }));
            cards.Add("SC_783e", PlusPlus(2));
        }

        private static bool NoDuplicates(IEnumerable<IPlayable> list)
        {
            var l = list.ToList();
            for (int i = 0; i < l.Count; i++)
                for (int j = i + 1; j < l.Count; j++)
                    if (l[i].Card.IsSameCardAs(l[j].Card)) return false;
            return true;
        }

        private static void Caverns(Dictionary<string, CardDef> cards)
        {
            // WON_013 MINION 2 (Druid, Beast): Taunt; Battlecry and Deathrattle: add two 1/1 Turtles with Taunt to your hand
            var turtles = Cust((game, controller, source, target) => { for (int i = 0; i < 2; i++) AddCardToHand(controller, Cards.FromId("WON_013t")); });
            cards.Add("WON_013", new CardDef(new Power { PowerTask = turtles, DeathrattleTask = turtles }));
            foreach (var id in new[] { "WON_013t", "WON_013t2", "WON_013t3", "WON_013t4" }) cards.Add(id, new CardDef());
            // WON_014 SPELL 2 (Druid, Rare): Choose One - gain an empty Mana Crystal (WON_014s); or draw a card (WON_014s2)
            cards.Add("WON_014", new CardDef());
            cards.Add("WON_014s", new CardDef(new Power { PowerTask = new ManaCrystalEmptyTask(1) }));
            cards.Add("WON_014s2", new CardDef(new Power { PowerTask = new DrawTask() }));
            // WON_028 SPELL 6 (Hunter, Rare): summon copies of two Beasts in your deck that cost (3) or less
            cards.Add("WON_028", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = controller.DeckZone.Where(p => p is Minion m && m.Card.IsRace(Race.BEAST) && p.Card.Cost <= 3).ToList();
                    for (int i = 0; i < 2 && pool.Count > 0; i++)
                    {
                        var pick = PickOne(game, pool);
                        pool.Remove(pick);
                        Summon(game, controller, source, pick.Card.Id, SummonSide.SPELL);
                    }
                })
            }));
            // WON_051 SPELL 4 (Paladin, Rare): give four random minions in your hand +4/+4, +3/+3, +2/+2, and +1/+1 (WON_051e)
            cards.Add("WON_051", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = controller.HandZone.Where(p => p is Minion).ToList();
                    for (int n = 4; n >= 1 && pool.Count > 0; n--)
                    {
                        var pick = PickOne(game, pool);
                        pool.Remove(pick);
                        Enchant(game, "WON_051e", source, pick, n, n);
                    }
                })
            }));
            cards.Add("WON_051e", ScriptStats);
            // WON_065 MINION 1 (Priest, Dragon): after you summon a minion, give it +1 Health (WON_065e)
            cards.Add("WON_065", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target is Minion m && m.Controller == controller && !Dead(m)) Enchant(game, "WON_065e", source, m);
                    })
                }
            }));
            // WON_066 MINION 7 (Priest, Dragon, Legendary): Battlecry: if your deck has no duplicates, Discover a Dragon; deal damage equal to its Cost to all other minions
            var won066 = Follow("WON_066", (g, c, s, chosen, d) =>
            {
                int cost = chosen.Card.Cost;
                foreach (var m in g.Minions.Where(x => x != s).ToList()) Dmg(s, m, cost, false);
            });
            cards.Add("WON_066", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!NoDuplicates(controller.DeckZone)) return;
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.DRAGON))), won066);
                })
            }));
            // WON_079 MINION 4 (Rogue, Legendary): Battlecry: summon a 0/1 Gong for your opponent; Combo: gain Rush
            cards.Add("WON_079", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => SummonFor(game, controller, source, "WON_079t")),
                ComboTask = Cust((game, controller, source, target) =>
                {
                    SummonFor(game, controller, source, "WON_079t");
                    if (source is Minion m) GrantRush(m);
                })
            }));
            // WON_079t MINION: Scarab Gong, whenever this takes damage, fill your enemy's board with 1/1 Scarabs (WON_079t2)
            cards.Add("WON_079t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        while (!controller.Opponent.BoardZone.IsFull)
                            if (SummonFor(game, controller, source, "WON_079t2") == null) break;
                    })
                }
            }));
            cards.Add("WON_079t2", new CardDef());
            // WON_104 MINION 4 (Warlock): Battlecry: summon a 1/3 Voidwalker with Taunt; if your opponent has more minions, repeat
            cards.Add("WON_104", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    do
                    {
                        if (Summon(game, controller, source, "CS2_065", SummonSide.RIGHT) == null) break;
                    } while (controller.Opponent.BoardZone.Count > controller.BoardZone.Count);
                })
            }));
            // WON_115 SPELL 4 (Warrior): get 2 Spare Parts; summon two 1/1 Boom Bots; shuffle a Bomb into your opponent's deck
            cards.Add("WON_115", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) AddCardToHand(controller, Cards.FromId(PickOne(game, SpareParts)));
                    for (int i = 0; i < 2; i++) Summon(game, controller, source, "GVG_110t", SummonSide.SPELL);
                    new AddCardTo("BOT_511t", EntityType.OP_DECK).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            // WON_116 MINION 4 (Warrior): Taunt; Battlecry: Discover a Taunt minion; gain Armor equal to its Cost
            var won116 = Follow("WON_116", (g, c, s, chosen, d) => c.Hero.GainArmor((IPlayable)s, chosen.Card.Cost));
            cards.Add("WON_116", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c[GameTag.TAUNT] == 1)),
                        won116))
            }));
            // WON_138 MINION 2 (class 12, Pirate): Deathrattle: give a random friendly Pirate +2/+2 (WON_138e)
            cards.Add("WON_138", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.BoardZone.Where(m => m != source && !Dead(m) && m.IsRace(Race.PIRATE)).ToList());
                    if (pick != null) Enchant(game, "WON_138e", source, pick);
                })
            }));
            cards.Add("WON_138e", PlusPlus(2));
            // WON_139 MINION 3 (class 12, Mech): Battlecry: draw a Mech; it costs (2) less
            cards.Add("WON_139", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion m && m.Card.IsRace(Race.MECHANICAL));
                    if (drawn != null) Enchant(game, Less2, source, drawn);
                })
            }));
            // WON_140 MINION 4 (class 12, Dragon): Battlecry: reduce the Cost of all Dragons in your hand by (1) and give them +1/+1 (WON_140e)
            cards.Add("WON_140", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.Where(IsDragon).ToList())
                    {
                        Enchant(game, Less1, source, p);
                        Enchant(game, "WON_140e", source, p);
                    }
                })
            }));
            cards.Add("WON_140e", PlusPlus(1));
            // WON_146 MINION 5 (class 12, Dragon, Legendary): Dormant for 2 turns; when this awakens, reduce the Cost of all Dragons in your hand by (4)
            cards.Add("WON_146", new CardDef { Configure = card => card.Dormant = new DormantDefinition(2, "WON_146e", onAwaken: Cust((game, controller, source, target) =>
            {
                foreach (var p in controller.HandZone.Where(IsDragon).ToList()) Enchant(game, Less4, source, p);
            })) });
            cards.Add("WON_146e", new CardDef { Configure = card => card.Power = new Power() });
            // WON_317 MINION 2 (Rogue, Naga): Deathrattle: get a random card (from your opponent's class)
            cards.Add("WON_317", new CardDef(new Power { DeathrattleTask = ComplexTask.AddRandomOpClassCardToHand }));
            // WON_345 MINION 6 (class 12, Legendary): Taunt? Deathrattle: summon a Taunt minion from your deck
            cards.Add("WON_345", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.DeckZone.Where(p => p is Minion && p.Card[GameTag.TAUNT] == 1).ToList());
                    if (pick != null) SummonFromDeck(game, controller, source, pick, SummonSide.DEATHRATTLE);
                })
            }));
            // WON_357 MINION 3 (class 12): whenever this minion takes damage, draw a card
            cards.Add("WON_357", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new DrawTask()
                }
            }));
        }
    }
}
