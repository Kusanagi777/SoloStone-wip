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
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M15, part A: the minions and weapons of Whizbang's Workshop (MIS_ and TOY_).</summary>
    public static class Wave4M15ACardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Minions1(cards);
            Minions2(cards);
            Minions3(cards);
            Weapons(cards);
        }

        private static bool IsPirate(Card c) => c.IsRace(Race.PIRATE);
        private static CardDef StatRow(int attack, int health) => new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(attack), Effects.Health_N(health)) });
        private static CardDef Plain => new CardDef(new Power { Enchant = new Enchant() });

        private static void Minions1(Dictionary<string, CardDef> cards)
        {
            // MIS_026 MINION 2/? (Warlock... class 12, Legendary): after you draw a minion, get a 1/1 copy of it that costs (1) (MIS_026e)
            cards.Add("MIS_026", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(target is Minion drawn)) return;
                        var copy = AddCardToHand(controller, drawn.Card);
                        if (copy != null) Enchant(game, "MIS_026e", source, copy);
                    })
                }
            }));
            cards.Add("MIS_026e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1).Concat(new[] { Effects.SetCost(1) }).ToArray()) }));
            // MIS_303 MINION 2/? (Mage, Rare): Elusive; after you cast a spell, cast a random spell that costs (1) more
            cards.Add("MIS_303", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        int cost = Math.Max(0, EventSource(game)?.Cost ?? 0) + 1;
                        CastRandom(game, controller, source, c => c.Cost == cost);
                    })
                }
            }));
            // MIS_308 MINION 2/? (class 12): at the end of your turn, shuffle a Bomb (BOT_511t, 5 damage when drawn) into your opponent's deck
            cards.Add("MIS_308", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new AddCardTo("BOT_511t", EntityType.OP_DECK) }
            }));
            // MIS_703 MINION 6/? (Warlock, Demon): Taunt; Battlecry: set your hero's remaining Health to 15 (MIS_703e)
            cards.Add("MIS_703", new CardDef(new Power { PowerTask = new AddEnchantmentTask("MIS_703e", EntityType.HERO) }));
            cards.Add("MIS_703e", new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(15)) }));
            // MIS_710 MINION 1/? (Demon Hunter, Undead): this minion's Attack is improved by your hero's
            cards.Add("MIS_710", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => p.Controller.Hero.AttackDamage)
            }));
            // MIS_711 MINION 8/? (Warrior, Mech): Rush; Deathrattle: shuffle three Bombs into your opponent's deck
            cards.Add("MIS_711", new CardDef(new Power { DeathrattleTask = new AddCardTo("BOT_511t", EntityType.OP_DECK, 3) }));
            // MIS_712 MINION 7/? (Druid, Beast, Legendary): Taunt, Elusive; Battlecry: if you have 10 Mana Crystals, gain +7/+7 (MIS_712e)
            cards.Add("MIS_712", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.BaseMana >= 10) Enchant(game, "MIS_712e", source, source);
                })
            }));
            cards.Add("MIS_712e", PlusPlus(7));
            // MIS_911 MINION 3/? (Demon Hunter... class 14, Demon): after your hero attacks, summon another Gibbering Reject
            cards.Add("MIS_911", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) => Summon(game, controller, source, "MIS_911", SummonSide.RIGHT))
                }
            }));
            // TOY_054 MINION 2/? (class 12, Undead): Battlecry: if you've cast a spell while holding this, discover a card from your deck
            var toy054 = DiscoverFromDeck(p => true, (g, c, s, chosen) => DrawChosen(c, chosen));
            cards.Add("TOY_054", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!AnyCast((IPlayable)source)) return;
                    toy054.Process(game, controller, source, null, new TaskStack());
                })
            }) { Configure = UsesHistory });
            // TOY_350 MINION 3/? (Hunter, Beast): Battlecry: give each other friendly Beast a random Bonus Effect
            cards.Add("TOY_350", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.ToArray())
                        if (m != source && !Dead(m) && m.Card.IsRace(Race.BEAST)) BonusEffects.GiveRandom(m, (IPlayable)source, 1);
                })
            }));
            // TOY_355 MINION 3/? (Hunter, Legendary): after a friendly Beast dies, get a random Legendary Beast from the past; it costs (2) less (TOY_355e2)
            cards.Add("TOY_355", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me is Minion m && m.Card.IsRace(Race.BEAST)),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.BEAST) && c.Rarity == Rarity.LEGENDARY && !Cards.IsFormatLegal(c, FormatType.FT_STANDARD));
                        var got = AddRandomToHand(game, controller, source, pool);
                        if (got != null) Enchant(game, "TOY_355e2", source, got);
                    })
                }
            }));
            cards.Add("TOY_355e2", CostsLess(2));
            // TOY_357 MINION 6/? (Hunter, Legendary): Charge; Battlecry: return all minions with less Attack than this to their owner's decks
            cards.Add("TOY_357", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int attack = ((Minion)source).AttackDamage;
                    foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray())
                        if (m != source && !Dead(m) && m.AttackDamage < attack)
                            new MoveToDeck(EntityType.STACK).Process(game, m.Controller, source, null, new TaskStack { Playables = new List<IPlayable> { m } });
                })
            }));
            // TOY_370 MINION 2/? (Mage, Elemental): Battlecry: deal 2 damage to a random enemy, three times
            cards.Add("TOY_370", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++) DamageRandomEnemy(game, controller, source, 2);
                })
            }));
            // TOY_382 MINION 3/? (Priest): Deathrattle: get two 0-Cost Bandages (TOY_382t, restore 3 Health)
            cards.Add("TOY_382", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) AddCardToHand(controller, Cards.FromId("TOY_382t"));
                })
            }));
            cards.Add("TOY_382t", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) c.TakeHeal((IPlayable)source, 3);
                })
            }));
            // TOY_383 MINION 5/? (Priest, Legendary): Battlecry: shuffle copies of 5 random friendly minions that died this game into your deck; they cost (0) (TOY_383e2)
            cards.Add("TOY_383", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var died = DiedThisGame(game, controller).Where(c => c.Type == CardType.MINION).ToList();
                    for (int i = 0; i < 5 && died.Count > 0; i++)
                    {
                        var pick = PickOne(game, died);
                        died.Remove(pick);
                        var entity = Entity.FromCard(controller, pick);
                        if (Generic.ShuffleIntoDeck(controller, source, entity)) Enchant(game, "TOY_383e2", source, entity);
                    }
                })
            }) { Configure = UsesHistory });
            cards.Add("TOY_383e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) }));
            // TOY_386 MINION 2/? (class 12, Dragon): Battlecry: if you're holding a Dragon, give it and this minion +1/+1 (TOY_386e)
            cards.Add("TOY_386", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var dragon = PickOne(game, controller.HandZone.Where(p => p is Minion m && m.Card.IsRace(Race.DRAGON)).ToList());
                    if (dragon == null) return;
                    Enchant(game, "TOY_386e", source, dragon);
                    Enchant(game, "TOY_386e", source, source);
                })
            }));
            cards.Add("TOY_386e", PlusPlus(1));
            // TOY_390 MINION 3/? (class 12): Deathrattle: reduce the Cost of two spells in your hand by (1) (TOY_390e)
            cards.Add("TOY_390", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var spells = controller.HandZone.Where(p => p is Spell).ToList();
                    for (int i = 0; i < 2 && spells.Count > 0; i++)
                    {
                        var pick = PickOne(game, spells);
                        spells.Remove(pick);
                        Enchant(game, "TOY_390e", source, pick);
                    }
                })
            }));
            cards.Add("TOY_390e", CostsLess(1));
            // TOY_391 MINION 3/? (class 12): Battlecry: draw a minion that costs (5) or more; give it a funny mustache (TOY_391e)
            cards.Add("TOY_391", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion && p.Card.Cost >= 5);
                    if (drawn != null) Enchant(game, "TOY_391e", source, drawn);
                })
            }));
            cards.Add("TOY_391e", Plain);
            // TOY_504 MINION 4/? (Shaman, Legendary): Battlecry: draw 2 spells that cost (5) or more; transform them into 1/1 Slimes (TOY_504t) that cast the spells
            cards.Add("TOY_504", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var drawn = DrawWhere(game, controller, p => p is Spell && p.Card.Cost >= 5);
                        if (drawn == null) continue;
                        int assetId = drawn.Card.AssetId;
                        Generic.RemoveFromZone(controller, drawn);
                        AddWithScript(controller, "TOY_504t", assetId);
                    }
                })
            }));
            cards.Add("TOY_504t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var card = Cards.FromAssetId(source[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    if (card != null && card.Type == CardType.SPELL) Recast(game, controller, card, 0);
                })
            }));
        }

        private static void Minions2(Dictionary<string, CardDef> cards)
        {
            // TOY_505 MINION 2/? (Rogue): after you summon a Pirate, draw a card
            cards.Add("TOY_505", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target is Minion m && m.Controller == controller && IsPirate(m.Card)) Generic.Draw(controller);
                    })
                }
            }));
            // TOY_511 MINION 5/? (Rogue, Pirate, Legendary): after you summon a Pirate, summon a copy of it that attacks a random enemy, then dies
            cards.Add("TOY_511", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(target is Minion m) || m.Controller != controller || !IsPirate(m.Card) || m[GameTag.TAG_SCRIPT_DATA_NUM_6] == 15 || source[GameTag.TAG_SCRIPT_DATA_NUM_6] == 15) return;
                        source[GameTag.TAG_SCRIPT_DATA_NUM_6] = 15;
                        var copy = Summon(game, controller, source, m.Card.Id, SummonSide.RIGHT);
                        if (copy != null)
                        {
                            copy[GameTag.TAG_SCRIPT_DATA_NUM_6] = 15;
                            AttackRandomEnemy(game, controller, copy, null);
                            if (!Dead(copy)) copy.Destroy();
                        }
                        source[GameTag.TAG_SCRIPT_DATA_NUM_6] = 0;
                    })
                }
            }));
            // TOY_515 MINION 3/? (Rogue, Legendary): after you play a 1-Cost minion, get a copy of it that costs (0) (TOY_515e3)
            cards.Add("TOY_515", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target == null || target.Id == source.Id || target.Card.Cost != 1) return;
                        var copy = AddCardToHand(controller, target.Card);
                        if (copy != null) Enchant(game, "TOY_515e3", source, copy);
                    })
                }
            }));
            cards.Add("TOY_515e3", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) }));
            // TOY_518 MINION 1/? (class 12, Pirate): after you summon a Pirate, give it +1 Attack (TOY_518e)
            cards.Add("TOY_518", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target is Minion m && m.Controller == controller && IsPirate(m.Card) && !Dead(m)) Enchant(game, "TOY_518e", source, m);
                    })
                }
            }));
            cards.Add("TOY_518e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // TOY_526 MINION 5/? (Warlock, Demon, Epic): Battlecry: attack YOUR hero
            cards.Add("TOY_526", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (source is Minion me && !Dead(me)) AttackWith(game, controller, me, controller.Hero);
                })
            }));
            // TOY_531 MINION 3/? (class 12, Legendary): whenever you cast a spell, fill your board with random minions of that Cost
            cards.Add("TOY_531", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        int cost = Math.Max(0, EventSource(game)?.Cost ?? 0);
                        while (!controller.BoardZone.IsFull)
                            if (SummonRandomCost(game, controller, source, c => c.Cost == cost, SummonSide.RIGHT) == null) break;
                    })
                }
            }));
            // TOY_607 MINION 7/? (Warrior, Legendary): Battlecry: resurrect two different friendly Mechs that cost (5) or more; they attack random enemies
            cards.Add("TOY_607", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var died = DiedThisGame(game, controller).Where(c => c.Type == CardType.MINION && c.IsRace(Race.MECHANICAL) && c.Cost >= 5)
                        .GroupBy(c => c.Id).Select(g => g.First()).ToList();
                    for (int i = 0; i < 2 && died.Count > 0 && !controller.BoardZone.IsFull; i++)
                    {
                        var pick = PickOne(game, died);
                        died.Remove(pick);
                        var m = Summon(game, controller, source, pick.Id);
                        if (m != null) AttackRandomEnemy(game, controller, m, null);
                    }
                })
            }) { Configure = UsesHistory });
            // TOY_651 MINION 3/? (Warrior, Rare): whenever you gain Armor, summon another Lab Patron (once per turn)
            cards.Add("TOY_651", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ARMOR)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source[GameTag.TAG_SCRIPT_DATA_NUM_2] == game.Turn) return;
                        source[GameTag.TAG_SCRIPT_DATA_NUM_2] = game.Turn;
                        Summon(game, controller, source, "TOY_651", SummonSide.RIGHT);
                    })
                }
            }));
            // TOY_703 MINION 6/? (class 12, Elemental, Legendary): Battlecry: draw a minion; transform all other friendly minions into copies of it
            cards.Add("TOY_703", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion);
                    if (drawn == null) return;
                    foreach (var m in controller.BoardZone.ToArray())
                        if (m != source && !Dead(m)) Generic.TransformBlock(controller, drawn.Card, m);
                })
            }));
            // TOY_806 MINION 5/? (Druid, Legendary): Battlecry: shuffle 10 random Legendary minions into your deck; they cost (1) (TOY_806e)
            cards.Add("TOY_806", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Rarity == Rarity.LEGENDARY);
                    for (int i = 0; i < 10 && pool.Length > 0; i++)
                    {
                        var entity = Entity.FromCard(controller, PickOne(game, pool));
                        if (Generic.ShuffleIntoDeck(controller, source, entity)) Enchant(game, "TOY_806e", source, entity);
                    }
                })
            }));
            cards.Add("TOY_806e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) }));
            // TOY_814 MINION 3 (class 12): Deathrattle: summon five 1/1 Toy Soldiers with random Bonus Effects (TOY_814t, t2..t8)
            cards.Add("TOY_814", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 5 && !controller.BoardZone.IsFull; i++)
                    {
                        int k = game.Random.Next(8);
                        game.OnRandomHappened(true);
                        Summon(game, controller, source, "TOY_814t" + (k == 0 ? "" : (k + 1).ToString()), SummonSide.DEATHRATTLE);
                    }
                })
            }));
            for (int k = 0; k < 8; k++) cards.Add("TOY_814t" + (k == 0 ? "" : (k + 1).ToString()), new CardDef());
            // TOY_820 MINION 4/? (class 12, Mech): at the end of your turn, destroy a minion with less Attack than this
            cards.Add("TOY_820", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Minion me)) return;
                        var pick = PickOne(game, controller.BoardZone.Concat(controller.Opponent.BoardZone)
                            .Where(m => m != me && !Dead(m) && !m.Untouchable && m.AttackDamage < me.AttackDamage).ToList());
                        if (pick != null) pick.Destroy();
                    })
                }
            }));
            // TOY_821 MINION 4/? (Death Knight, Naga): Rush; after you cast a Frost spell, gain Reborn
            cards.Add("TOY_821", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(sender => IsFrostSpell(sender)),
                    SingleTask = Cust((game, controller, source, target) => source[GameTag.REBORN] = 1)
                }
            }));
            // TOY_824 MINION 2/? (Death Knight, Naga): at the end of your turn, deal this minion's Attack damage randomly split among enemies
            cards.Add("TOY_824", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Minion me) SplitDamage(game, controller, source, Math.Max(0, me.AttackDamage));
                    })
                }
            }));
            // TOY_827 MINION 3/? (Death Knight, Naga): Taunt; Battlecry: spend 5 Corpses to summon a copy of this
            cards.Add("TOY_827", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!controller.BoardZone.IsFull && CorpseRules.TrySpend(controller, 5, source)) Summon(game, controller, source, "TOY_827", SummonSide.RIGHT);
                })
            }));
        }

        private static void Minions3(Dictionary<string, CardDef> cards)
        {
            // TOY_878 MINION 3/? (class 12): after your opponent plays a minion, transform into a 3/4 copy of it (TOY_878e)
            cards.Add("TOY_878", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(target is Minion played) || !(source is Minion me) || Dead(me)) return;
                        int pos = me.ZonePosition;
                        if (Generic.TransformBlock(controller, played.Card, me) && pos < controller.BoardZone.Count) Enchant(game, "TOY_878e", source, controller.BoardZone[pos]);
                    })
                }
            }));
            cards.Add("TOY_878e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(3), Effects.SetMaxHealth(4)) }));
            // TOY_891 MINION 5/? (class 12): Battlecry: if you control a Location, draw 2 cards
            cards.Add("TOY_891", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!controller.BoardZone.HasLocations) return;
                    Generic.Draw(controller);
                    Generic.Draw(controller);
                })
            }));
            // TOY_893 MINION 4/? (class 12, Naga): Deathrattle: resummon this with -1/-1 (the script data counts the resummons; WW_342e script stats)
            cards.Add("TOY_893", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int level = source[GameTag.TAG_SCRIPT_DATA_NUM_1] + 1;
                    if (source.Card.ATK - level < 1 || source.Card.Health - level < 1) return;
                    var golem = Summon(game, controller, source, "TOY_893", SummonSide.DEATHRATTLE);
                    if (golem == null) return;
                    golem[GameTag.TAG_SCRIPT_DATA_NUM_1] = level;
                    Enchant(game, "WW_342e", source, golem, -level, -level);
                })
            }));
            // TOY_894 MINION 1/? (class 12, Beast): Rush; Battlecry: swap Attack with another minion (TOY_894e)
            cards.Add("TOY_894", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion other) || !(source is Minion me) || other == me) return;
                    int mine = me.AttackDamage, theirs = other.AttackDamage;
                    Enchant(game, "TOY_894e", source, me, theirs - mine, 0);
                    Enchant(game, "TOY_894e", source, other, mine - theirs, 0);
                })
            }));
            cards.Add("TOY_894e", ScriptStats);
            // TOY_896 MINION 1/? (class 12, Dragon): Divine Shield, Lifesteal; Battlecry: swap stats with another minion (TOY_896e)
            cards.Add("TOY_896", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion other) || !(source is Minion me) || other == me) return;
                    int ma = me.AttackDamage, mh = me.Health, ta = other.AttackDamage, th = other.Health;
                    Enchant(game, "TOY_896e", source, me, ta - ma, th - mh);
                    Enchant(game, "TOY_896e", source, other, ma - ta, mh - th);
                })
            }));
            cards.Add("TOY_896e", ScriptStats);
            // TOY_897 MINION 2/? (class 12, Beast): Deathrattle: shuffle a copy of this into your deck with permanently doubled Attack and Health (WW_342e script stats)
            cards.Add("TOY_897", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int level = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
                    int extra = (1 << (level + 1)) - 1;
                    var copy = Entity.FromCard(controller, source.Card);
                    copy[GameTag.TAG_SCRIPT_DATA_NUM_1] = level + 1;
                    if (Generic.ShuffleIntoDeck(controller, source, copy)) Enchant(game, "WW_342e", source, copy, source.Card.ATK * extra, source.Card.Health * extra);
                })
            }));
            // TOY_913 MINION 4/? (Demon Hunter, Legendary): Battlecry, Outcast and Deathrattle: get a random first-edition Demon Hunter card (TOY_913t1..t3)
            Action<Game, Controller> give = (game, controller) =>
            {
                int k = 1 + game.Random.Next(3);
                game.OnRandomHappened(true);
                AddCardToHand(controller, Cards.FromId("TOY_913t" + k));
            };
            cards.Add("TOY_913", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    Cust((game, controller, source, target) => give(game, controller)),
                    Outcast(Cust((game, controller, source, target) => give(game, controller)))),
                DeathrattleTask = Cust((game, controller, source, target) => give(game, controller))
            }));
            for (int k = 1; k <= 3; k++) cards.Add("TOY_913t" + k, new CardDef());
            // TOY_914 MINION 4/? (Warlock, Demon): Taunt; Deathrattle: summon two 4/6 Knights with Taunt (TOY_914t)
            cards.Add("TOY_914", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "TOY_914t", SummonSide.DEATHRATTLE);
                    Summon(game, controller, source, "TOY_914t", SummonSide.DEATHRATTLE);
                })
            }));
            cards.Add("TOY_914t", new CardDef());
            // TOY_916 MINION 3/? (Warlock, Rare): Battlecry: draw a Shadow spell; get a Temporary copy of it
            cards.Add("TOY_916", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => IsShadow(p));
                    if (drawn != null) MakeTemporary(AddCardToHand(controller, drawn.Card));
                })
            }));
            // TOY_960 MINION 6/? (class 12, Legendary): Battlecry: get copies of every 1-Attack or 1-Health minion you've played this game
            cards.Add("TOY_960", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var card in PlayedMinionCards(game, controller).Where(c => c.ATK == 1 || c.Health == 1).GroupBy(c => c.Id).Select(g => g.First()).ToList())
                        AddCardToHand(controller, card);
                })
            }) { Configure = UsesHistory });
        }

        private static void Weapons(Dictionary<string, CardDef> cards)
        {
            // MIS_101 WEAPON 5/? (Death Knight, Rare): whenever your hero attacks, spend 3 Corpses to gain +1 Durability (MIS_101e)
            cards.Add("MIS_101", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (CorpseRules.TrySpend(controller, 3, source)) Enchant(game, "MIS_101e", source, source);
                    })
                }
            }));
            cards.Add("MIS_101e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1)) }));
            // TOY_358 WEAPON 1/? (Hunter): after your hero attacks, summon a 1/1 Hound (TOY_358t)
            cards.Add("TOY_358", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) => Summon(game, controller, source, "TOY_358t", SummonSide.SPELL))
                }
            }));
            cards.Add("TOY_358t", new CardDef());
            // TOY_522 WEAPON 3/? (Rogue, Epic): after your hero attacks, summon a 1/1 Pirate (TOY_522t) that attacks a random enemy
            cards.Add("TOY_522", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pirate = Summon(game, controller, source, "TOY_522t", SummonSide.SPELL);
                        if (pirate != null) AttackRandomEnemy(game, controller, pirate, null);
                    })
                }
            }));
            cards.Add("TOY_522t", new CardDef());
            // TOY_641 WEAPON 3/? (Demon Hunter): Deathrattle: draw a Demon and reduce its Cost by (2) (TOY_641e)
            cards.Add("TOY_641", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion m && m.Card.IsRace(Race.DEMON));
                    if (drawn != null) Enchant(game, "TOY_641e", source, drawn);
                })
            }));
            cards.Add("TOY_641e", CostsLess(2));
            // TOY_810 WEAPON 2/? (Paladin): Lifesteal; after your hero attacks, give minions in your hand +1/+1 (TOY_810e)
            cards.Add("TOY_810", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) => EnchantAll(game, "TOY_810e", source, controller.HandZone.Where(p => p is Minion).ToArray()))
                }
            }));
            cards.Add("TOY_810e", PlusPlus(1));
        }
    }
}
