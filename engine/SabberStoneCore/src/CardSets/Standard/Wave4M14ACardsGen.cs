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
using static SabberStoneCore.CardSets.Standard.Wave4M14CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M14, part A: the minions of Titans (TTN_ and YOG_). Comments: id, type, stats, the effect.</summary>
    public static class Wave4M14ACardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Magnetics(cards);
            Neutrals(cards);
            ClassMinions(cards);
            Yogg(cards);
        }

        private static bool IsMech(Minion m) => m.Card.IsRace(Race.MECHANICAL) && !Dead(m);

        private static Minion SummonEarthen(Game game, Controller controller, IEntity source)
        {
            int earlier = game.HistoryFacts.Query.Summons().Count(f => f.ControllerId == controller.Id && Cards.FromAssetId(f.DbfId)?.IsSameCardAs(Cards.FromId("TTN_900t")) == true);
            var golem = Summon(game, controller, source, "TTN_900t");
            if (golem != null && earlier > 0) Enchant(game, "TTN_900e2", source, golem, 2 * earlier, 2 * earlier);
            return golem;
        }

        private static void LeaperGift(Game game, Controller controller, IEntity source)
        {
            var pick = PickOne(game, controller.BoardZone.Where(IsMech).ToList());
            if (pick != null) Enchant(game, "TTN_734e2", source, pick);
        }

        private static void Magnetics(Dictionary<string, CardDef> cards)
        {
            // TTN_077 MINION 2/2/3 (Mage, Mech): Magnetic; freezes any character it damages (the Freeze tag of the host)
            cards.Add("TTN_077", new CardDef(new Power { PowerTask = new MagneticTask("TTN_077e") }) { Configure = card => card.Tags[GameTag.FREEZE] = 1 });
            cards.Add("TTN_077e", Mag(new Effect(GameTag.FREEZE, EffectOperator.SET, 1)));
            // TTN_471 MINION 2/1/? (Warrior, Mech): Magnetic; also damages the minions next to whomever it attacks
            cards.Add("TTN_471", new CardDef(new Power { PowerTask = new MagneticTask("TTN_471e") }) { Configure = card => card.Tags[CombatRules.Cleave] = 1 });
            cards.Add("TTN_471e", Mag(new Effect(CombatRules.Cleave, EffectOperator.SET, 1)));
            // TTN_852 MINION 2/2/? (Paladin, Mech): Magnetic; after this attacks, give a random minion in your hand +1/+1 (TTN_852e2)
            var minibot = new Trigger(TriggerType.AFTER_ATTACK)
            {
                TriggerSource = TriggerSource.SELF,
                SingleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                    if (pick != null) Enchant(game, "TTN_852e2", source, pick);
                })
            };
            cards.Add("TTN_852", new CardDef(new Power { PowerTask = new MagneticTask("TTN_852e"), Trigger = minibot }));
            cards.Add("TTN_852e", Mag());
            cards.Add("TTN_852e2", PlusPlus(1));
            // TTN_921 MINION 4/3/? (Rogue, Mech): Magnetic; whenever this attacks, get a Coin
            cards.Add("TTN_921", new CardDef(new Power
            {
                PowerTask = new MagneticTask("TTN_921e"),
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("GAME_005")))
                }
            }));
            cards.Add("TTN_921e", Mag());
            // TTN_734 MINION 2/2/? (Neutral, Mech): Magnetic, Deathrattle: give a friendly Mech +2/+2 and this Deathrattle (TTN_734e2)
            cards.Add("TTN_734", new CardDef(new Power
            {
                PowerTask = new MagneticTask("TTN_734e"),
                DeathrattleTask = Cust((game, controller, source, target) => LeaperGift(game, controller, source))
            }));
            cards.Add("TTN_734e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true },
                DeathrattleTask = Cust((game, controller, source, target) => LeaperGift(game, controller, source))
            }));
            cards.Add("TTN_734e2", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(2)),
                DeathrattleTask = Cust((game, controller, source, target) => LeaperGift(game, controller, source))
            }));
            // TTN_719 Sparkbots (TTN_719t..t7, 1/1 Mechs): Magnetic with the keyword of the index. Their rows TTN_719e..e7 are the
            // engine's Bonus Effect enchantments (BonusEffects.ConfigureEnchantment, keyword only), so the Sparkbot's +1/+1 goes on
            // the host as a script-stats row (WW_342e) once the Magnetic row is attached.
            for (int i = 0; i < 8; i++)
            {
                string row = "TTN_719e" + (i == 0 ? "" : i.ToString());
                cards.Add("TTN_719t" + (i == 0 ? "" : i.ToString()), new CardDef(new Power { PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion s)) return;
                    int pos = s.ZonePosition;
                    var host = pos < controller.BoardZone.SlotCount - 1
                        ? (controller.BoardZone.HasLocations ? controller.BoardZone.GetSlot(pos + 1) as Minion : controller.BoardZone[pos + 1]) : null;
                    int atk = s.AttackDamage, health = s.BaseHealth;
                    new MagneticTask(row).Process(game, controller, source, null, new TaskStack());
                    if (host != null && s.Zone == controller.SetasideZone) Enchant(game, "WW_342e", source, host, atk, health);
                }) }));
            }
            // TTN_860 MINION 1/1/? (Neutral, Mech): Battlecry: get a Sparkbot with a random Bonus Effect
            cards.Add("TTN_860", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => GetSparkbot(game, controller)) }));
            // TTN_716 MINION 4/6 (Neutral, Mech, Legendary): Battlecry: get two random Magnetic Mechs that cost (2) less (TTN_716e)
            cards.Add("TTN_716", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = Cards.All.Where(c => c.Type == CardType.MINION && c.Collectible && c.Implemented && c.Modular && c.IsRace(Race.MECHANICAL)
                        && SabberStoneCore.CardSets.Client.WaveGate.Implemented(c) && Cards.IsFormatLegal(c, game.FormatType) && !game.BlocksGenerated(c))
                        .GroupBy(c => c.Identity).Select(g => g.First()).ToArray();
                    for (int i = 0; i < 2; i++)
                    {
                        var got = AddRandomToHand(game, controller, source, pool);
                        if (got != null) Enchant(game, "TTN_716e", source, got);
                    }
                })
            }));
            cards.Add("TTN_716e", CostsLess(2));
            // TTN_723 MINION 4/5 (Neutral, Mech): Battlecry: draw a Mech; your next Mech costs (2) less (TTN_723e)
            cards.Add("TTN_723", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    DrawWhere(game, controller, p => p is Minion m && m.Card.IsRace(Race.MECHANICAL));
                    Enchant(game, "TTN_723e", source, controller);
                })
            }));
            cards.Add("TTN_723e", NextCostsLess(2, p => p is Minion m && m.Card.IsRace(Race.MECHANICAL)));
        }

        private static void Neutrals(Dictionary<string, CardDef> cards)
        {
            // TTN_078 MINION 1/2/4 (Hunter, Rare): after you summon a minion with more Attack than this, give all friendly minions +1 Attack (TTN_078e)
            cards.Add("TTN_078", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(target is Minion summoned) || !(source is Minion me) || summoned.Controller != controller || summoned.AttackDamage <= me.AttackDamage) return;
                        EnchantAll(game, "TTN_078e", source, controller.BoardZone.Cast<IPlayable>());
                    })
                }
            }));
            cards.Add("TTN_078e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // TTN_095 MINION 2/2/2 (Mage, Elemental): Battlecry: your next Elemental costs (2) less (TTN_095e)
            cards.Add("TTN_095", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "TTN_095e", source, controller)) }));
            cards.Add("TTN_095e", NextCostsLess(2, p => p is Minion m && m.Card.IsRace(Race.ELEMENTAL)));
            // TTN_479 MINION 2/2/3 (Elemental): after you summon an Elemental, give it +1/+1 (TTN_479e)
            cards.Add("TTN_479", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target is Minion m && m.Controller == controller && m.Card.IsRace(Race.ELEMENTAL) && !Dead(m)) Enchant(game, "TTN_479e", source, m);
                    })
                }
            }));
            cards.Add("TTN_479e", PlusPlus(1));
            // TTN_711 MINION 3/4/? (Neutral): Taunt; whenever this is attacked, draw a card
            cards.Add("TTN_711", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (game.ProposedDefender == source.Id || game.CurrentEventData?.EventTarget?.Id == source.Id) Generic.Draw(controller);
                    })
                }
            }));
            // TTN_713 MINION 2/4/5 (Neutral, Beast): Rush; has +4 Attack on your turn
            cards.Add("TTN_713", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => p.Game.CurrentPlayer == p.Controller ? 4 : 0)
            }));
            // TTN_714 MINION 4/4/4 (Neutral, Rare): Battlecry: discover a weapon from any class
            cards.Add("TTN_714", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.WEAPON, CardClass.INVALID, c => true))))
            }));
            // TTN_715 MINION 4/4/? (Neutral, Dragon): Taunt; when you draw this, add a random Dragon to your hand
            cards.Add("TTN_715", new CardDef(new Power
            {
                TopdeckTask = Cust((game, controller, source, target) =>
                    AddRandomToHand(game, controller, source, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.DRAGON))))
            }));
            // TTN_731 MINION 4/3/5 (Neutral): after you draw your second card in a turn, destroy this
            cards.Add("TTN_731", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (controller.NumCardsDrawnThisTurn == 2 && source is Minion me && !Dead(me)) me.Destroy();
                    })
                }
            }));
            // TTN_812 MINION 1/2/? (Neutral): after this attacks, get a 2/3 Val'kyr that costs (1) (TTN_812t)
            cards.Add("TTN_812", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("TTN_812t")))
                }
            }));
            cards.Add("TTN_812t", new CardDef());
            // TTN_859 MINION 3/3/? (Neutral, Epic): Deathrattle: get a copy of the last card your opponent played
            cards.Add("TTN_859", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var last = game.HistoryFacts.Query.Plays().LastOrDefault(f => f.ControllerId == controller.Opponent.Id);
                    var card = last == null ? null : Cards.FromAssetId(last.DbfId);
                    if (card != null) AddCardToHand(controller, card);
                })
            }) { Configure = UsesHistory });
            // TTN_861 MINION 2/3 (Demon Hunter): Taunt, Deathrattle: summon two 2/2 Elementals with Taunt (TTN_862t4)
            cards.Add("TTN_861", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "TTN_862t4", SummonSide.DEATHRATTLE);
                    Summon(game, controller, source, "TTN_862t4", SummonSide.DEATHRATTLE);
                })
            }));
            // TTN_833 MINION 2/2/? (Shaman): at the end of your turn, reduce the Cost of a random Overload card in your hand by (1) (TTN_833e)
            cards.Add("TTN_833", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, controller.HandZone.Where(p => p.Card.HasOverload && p.Card.Overload > 0).ToList());
                        if (pick != null) Enchant(game, "TTN_833e", source, pick);
                    })
                }
            }));
            cards.Add("TTN_833e", CostsLess(1));
            // TTN_833t Waveling is another card's token
            // TTN_907 MINION 3/4 (Paladin, Dragon): at the end of your turn, if this didn't attack, draw 2 cards
            cards.Add("TTN_907", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Minion me && me.NumAttacksThisTurn == 0) { Generic.Draw(controller); Generic.Draw(controller); }
                    })
                }
            }));
            // TTN_856 MINION 4/5 (Paladin): at the end of your turn, summon a 2/2 Earthen (TTN_900t) that gains +2/+2 for each other Earthen you've summoned
            cards.Add("TTN_856", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = Cust((game, controller, source, target) => SummonEarthen(game, controller, source)) }
            }) { Configure = UsesHistory });
            // TTN_900 MINION 3/2 (Paladin): Deathrattle: the same Earthen
            cards.Add("TTN_900", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) => SummonEarthen(game, controller, source))
            }) { Configure = UsesHistory });
            cards.Add("TTN_900t", new CardDef());
            cards.Add("TTN_900e2", ScriptStats);
            // TTN_487 MINION 3/6 (Warlock, Legendary): Battlecry: discover a minion from your deck; summon a Tentacle (TTN_487t) with its stats and Taunt
            cards.Add("TTN_487", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Minion, (game, controller, source, chosen) =>
                {
                    var tentacle = Summon(game, controller, source, "TTN_487t");
                    if (tentacle != null) Enchant(game, "WW_342e", source, tentacle, chosen.Card.ATK - 1, chosen.Card.Health - 1);
                })
            }));
            cards.Add("TTN_487t", new CardDef());
            // TTN_481 MINION 5/5 (Priest, Legendary): Taunt, Deathrattle: summon each other minion you've played this game that did not start in your deck
            cards.Add("TTN_481", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var plays = game.HistoryFacts.Query.Plays().Where(f => f.ControllerId == controller.Id && f.CardType == CardType.MINION
                        && f.OriginKnown && !f.StartedInDeck && f.EntityId != source.Id).ToList();
                    foreach (var f in plays)
                    {
                        if (controller.BoardZone.IsFull) break;
                        var card = Cards.FromAssetId(f.DbfId);
                        if (card != null) Summon(game, controller, source, card.Id, SummonSide.DEATHRATTLE);
                    }
                })
            }) { Configure = UsesHistory });
        }

        private static void ClassMinions(Dictionary<string, CardDef> cards)
        {
            // TTN_441 MINION 8/8 (Priest, Epic): Battlecry: transform into an 8/8 copy of a random minion in your hand (TTN_441e2)
            cards.Add("TTN_441", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                    if (pick == null || !(source is Minion me)) return;
                    int pos = me.ZonePosition;
                    if (Generic.TransformBlock(controller, pick.Card, me) && pos < controller.BoardZone.Count) Enchant(game, "TTN_441e2", source, controller.BoardZone[pos]);
                })
            }));
            cards.Add("TTN_441e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(8)) }));
            // TTN_468 MINION 3/3 (Warrior, Elemental): Battlecry: draw a spell; reduce the Cost of a random Fire spell in your hand by (1) (TTN_468e)
            cards.Add("TTN_468", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    DrawWhere(game, controller, p => p is Spell);
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Spell && IsFire(p)).ToList());
                    if (pick != null) Enchant(game, "TTN_468e", source, pick);
                })
            }));
            cards.Add("TTN_468e", CostsLess(1));
            // TTN_475 MINION 4/4 (Mage, Elemental): Battlecry: draw a card; repeat for each Elemental you played last turn
            cards.Add("TTN_475", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = 1 + controller.NumElementalsPlayedLastTurn;
                    for (int i = 0; i < n; i++) Generic.Draw(controller);
                })
            }));
            // TTN_484 MINION 2/2 (Priest, Rare): Battlecry: discover a Legendary Priest minion from the past (not Standard-legal)
            cards.Add("TTN_484", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.PRIEST, c => c.Rarity == Rarity.LEGENDARY && !Cards.IsFormatLegal(c, FormatType.FT_STANDARD));
                    DiscoverToHand(game, controller, source, Offer(game, pool));
                })
            }));
            // TTN_925 MINION 3/2 (Rogue, Rare): Battlecry: discover a spell from another class that costs (3) or less
            cards.Add("TTN_925", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, c => CardClassRules.FromAnotherClass(c, controller.HeroClass) && c.Cost <= 3);
                    DiscoverToHand(game, controller, source, Offer(game, pool));
                })
            }));
            // TTN_752 MINION 8/8 (Hunter, Legendary): Battlecry: set the stats of the next three minions you play to 8/8 (TTN_752e on you, TTN_752e1 on them)
            cards.Add("TTN_752", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "TTN_752e", source, controller, 3)) }));
            cards.Add("TTN_752e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me is Minion && !IsCard(me, "TTN_752")),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target is Minion m && !Dead(m)) Enchant(game, "TTN_752e1", source, m);
                        source[GameTag.TAG_SCRIPT_DATA_NUM_1] -= 1;
                        if (source[GameTag.TAG_SCRIPT_DATA_NUM_1] <= 0 && source is Enchantment e) e.Remove();
                    })
                }
            }));
            cards.Add("TTN_752e1", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(8)) }));
            // TTN_926 MINION 5/7 (Druid): Choose One - summon three 2/2 Treants (TTN_926a); or transform your Treants into 5/5 Ancients with Taunt (TTN_926b)
            cards.Add("TTN_926", new CardDef());
            cards.Add("TTN_926a", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++) Summon(game, controller, source, "TTN_950t2", SummonSide.SPELL);
                })
            }));
            cards.Add("TTN_926b", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var treant in controller.BoardZone.Where(m => m.Card.Name == "Treant").ToArray())
                        Generic.TransformBlock(controller, Cards.FromId("TTN_903t4"), treant);
                })
            }));
            cards.Add("TTN_903t4", new CardDef());
            cards.Add("TTN_950t2", new CardDef());
            // TTN_940 MINION 4/8 (Druid, Legendary): Choose One - summon copies of all other friendly minions (TTN_940a); or duplicate your hand (TTN_940b)
            cards.Add("TTN_940", new CardDef());
            cards.Add("TTN_940a", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.Where(x => x.Id != source.Id && !Dead(x)).ToArray())
                    {
                        if (controller.BoardZone.IsFull) break;
                        new SummonCopyTask(EntityType.TARGET).Process(game, controller, source, m, new TaskStack { Playables = new List<IPlayable>() });
                    }
                })
            }));
            cards.Add("TTN_940b", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.ToArray()) AddCardToHand(controller, p.Card);
                })
            }));
        }

        private static void Yogg(Dictionary<string, CardDef> cards)
        {
            // YOG_514 Chaotic Tendril is the engine's existing card (Sets/THE_LOST_CITY/ChaoticTendril)
            // YOG_515 MINION 5/5 (Neutral, Epic): Battlecry: get two 1/1 Chaotic Tendrils
            cards.Add("YOG_515", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    AddCardToHand(controller, Cards.FromId("YOG_514"));
                    AddCardToHand(controller, Cards.FromId("YOG_514"));
                })
            }));
            // YOG_517 MINION 2/3 (Warlock): at the end of your turn, get a Chaotic Tendril
            cards.Add("YOG_517", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("YOG_514"))) }
            }));
            // YOG_523 MINION 4/4 (Shaman): Taunt, Deathrattle: get two Chaotic Tendrils
            cards.Add("YOG_523", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    AddCardToHand(controller, Cards.FromId("YOG_514"));
                    AddCardToHand(controller, Cards.FromId("YOG_514"));
                })
            }));
            // YOG_402 MINION 4/4 (Demon Hunter): Battlecry: deal 1 damage for each card you have drawn this turn
            cards.Add("YOG_402", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = controller.NumCardsDrawnThisTurn;
                    if (n > 0 && target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, n, false);
                })
            }));
            // YOG_411 MINION 4/4 (Neutral, Rare): Battlecry: if you've cast 5 or more spells this game, deal 2 damage to all enemies
            cards.Add("YOG_411", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (SpellsCast(controller) < 5) return;
                    foreach (var e in LivingEnemies(controller).ToArray()) Generic.DamageCharFunc((IPlayable)source, e, 2, false);
                })
            }) { Configure = UsesHistory });
            // YOG_518 MINION 3/3 (Mage, Rare): Battlecry: if you've cast 5 or more spells this game, draw 2 cards
            cards.Add("YOG_518", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (SpellsCast(controller) >= 5) { Generic.Draw(controller); Generic.Draw(controller); }
                })
            }) { Configure = UsesHistory });
            // YOG_521 MINION 2/3 (Demon Hunter, Elemental): Battlecry: if you've cast 5 or more spells this game, give your hero +4 Attack this turn (YOG_521e)
            cards.Add("YOG_521", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (SpellsCast(controller) >= 5) TurnEffect(game, source, controller.Hero, "YOG_521e");
                })
            }) { Configure = UsesHistory });
            cards.Add("YOG_521e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4)) { IsOneTurnEffect = true } }));
            // YOG_528 MINION 3/3 (Druid, Rare): Battlecry: if you've cast 5 or more spells this game, refresh 4 Mana Crystals
            cards.Add("YOG_528", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (SpellsCast(controller) >= 5) controller.UsedMana = Math.Max(0, controller.UsedMana - 4);
                })
            }) { Configure = UsesHistory });
            // YOG_500 MINION 7/7 (Warrior, Legendary): Rush, Battlecry: gain 4 Armor; Deathrattle: lose 4 Armor to resummon this
            cards.Add("YOG_500", new CardDef(new Power
            {
                PowerTask = new ArmorTask(4),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    if (controller.Hero.Armor < 4) return;
                    controller.Hero.Armor -= 4;
                    Summon(game, controller, source, "YOG_500", SummonSide.DEATHRATTLE);
                })
            }));
            // YOG_501 MINION 2/2 (Warrior, Rare): Battlecry: transform into a copy of a damaged minion
            cards.Add("YOG_501", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_DAMAGED_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion) new TransformCopyTask().Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            // YOG_506 MINION 3/3 (Hunter, Beast, Rare): Rush, Deathrattle: summon a Chimaera (YOG_506t) with stats equal to this minion's Attack (script stats)
            cards.Add("YOG_506", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int atk = source is Minion me ? me.AttackDamage : 3;
                    var chimaera = Summon(game, controller, source, "YOG_506t", SummonSide.DEATHRATTLE);
                    if (chimaera != null) Enchant(game, "WW_342e", source, chimaera, atk - 1, atk - 1);
                })
            }));
            cards.Add("YOG_506t", new CardDef());
            // YOG_510 MINION 4/4 (Paladin, Mech): Deathrattle: draw another minion; set its Attack, Health and Cost to 5 (YOG_510e, YOG_510e2)
            cards.Add("YOG_510", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion);
                    if (drawn == null) return;
                    Enchant(game, "YOG_510e", source, drawn);
                    Enchant(game, "YOG_510e2", source, drawn);
                })
            }));
            cards.Add("YOG_510e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(5)) }));
            cards.Add("YOG_510e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(5)) }));
            // YOG_512 MINION 2/4 (Death Knight, Naga): after you summon an Undead, give it Poisonous
            cards.Add("YOG_512", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target is Minion m && m.Controller == controller && m.Card.IsRace(Race.UNDEAD) && !Dead(m)) m[GameTag.POISONOUS] = 1;
                    })
                }
            }));
            // YOG_519 MINION 7/5 (Mage, Elemental): Battlecry: if you played an Elemental last turn, deal 7 damage randomly split between all enemies
            cards.Add("YOG_519", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.NumElementalsPlayedLastTurn > 0) SplitDamage(game, controller, source, 7);
                })
            }));
            // YOG_520 MINION 1/5 (Priest, Naga, Legendary): after a friendly Undead dies, deal 2 damage to the enemy hero and get a random Shadow Priest spell
            cards.Add("YOG_520", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    Condition = SelfCondition.IsRace(Race.UNDEAD),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        Generic.DamageCharFunc((IPlayable)source, controller.Opponent.Hero, 2, false);
                        AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, CardClass.PRIEST, c => c[GameTag.SPELL_SCHOOL] == 6));
                    })
                }
            }));
            // YOG_524 MINION 1/1 (Shaman, Beast): Battlecry: get a random Overload card
            cards.Add("YOG_524", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.HasOverload && c.Overload > 0)
                        .Concat(PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c.HasOverload && c.Overload > 0))
                        .Concat(PoolOf(source, CardType.WEAPON, CardClass.INVALID, c => c.HasOverload && c.Overload > 0)).ToArray();
                    AddRandomToHand(game, controller, source, pool);
                })
            }));
            // YOG_527 MINION 4/4 (Rogue, Mech): Battlecry: if you control another Mech, deal 4 damage
            cards.Add("YOG_527", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter victim && controller.BoardZone.Any(m => m.Id != source.Id && m.Card.IsRace(Race.MECHANICAL)))
                        Generic.DamageCharFunc((IPlayable)source, victim, 4, false);
                })
            }));
        }
    }
}
