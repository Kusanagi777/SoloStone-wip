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
    /// <summary>Cards wave 4, batch M13, part C: the spells, weapons and spell-like minions of Showdown in the Badlands (WW_).</summary>
    public static class Wave4M13CCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Damage(cards);
            Bottles(cards);
            Summons(cards);
            Bonus(cards);
            Picks(cards);
        }

        private static IEffect KeywordEffect(int index)
        {
            switch (index)
            {
                case 1: return new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1);
                case 2: return Effects.TauntEff;
                case 3: return Effects.Rush;
                case 4: return Effects.Windfury;
                case 5: return Effects.CantBeTargetedBySpellsAndHeroPowers;
                case 6: return new Effect(GameTag.POISONOUS, EffectOperator.SET, 1);
                case 7: return Effects.Lifesteal;
                default: return new Effect(GameTag.REBORN, EffectOperator.SET, 1);
            }
        }

        private static void Damage(Dictionary<string, CardDef> cards)
        {
            // WW_006 SPELL 2 (Rogue, Epic): throw two 2-damage darts at random enemy minions; if both hit the same minion, get a Coin
            cards.Add("WW_006", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Minion first = null;
                    bool same = false;
                    for (int i = 0; i < 2; i++)
                    {
                        var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                        if (pick == null) return;
                        if (i == 0) first = pick; else same = pick == first;
                        Generic.DamageCharFunc((IPlayable)source, pick, 2, true);
                    }
                    if (same) AddCardToHand(controller, Cards.FromId("GAME_005"));
                })
            }));
            // WW_090 SPELL 7 (Shaman): deal 6 damage to all minions; summon a 6/6 Tumbleweed (WW_090t)
            cards.Add("WW_090", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray()) Generic.DamageCharFunc((IPlayable)source, m, 6, true);
                    game.DeathProcessingAndAuraUpdate();
                    Summon(game, controller, source, "WW_090t", SummonSide.SPELL);
                })
            }));
            cards.Add("WW_090t", new CardDef());
            // WW_354 SPELL 1 (Death Knight): deal damage to a minion equal to your Corpses
            cards.Add("WW_354", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = CorpseRules.Available(controller);
                    if (target is Minion m && n > 0) Generic.DamageCharFunc((IPlayable)source, m, n, true);
                })
            }));
            // WW_405 SPELL 4 (Demon Hunter): deal 6 damage split among the lowest Health enemies (one point at a time)
            cards.Add("WW_405", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 6; i++)
                    {
                        var low = LowestEnemy(game, controller);
                        if (low == null) return;
                        Generic.DamageCharFunc((IPlayable)source, low, 1, true);
                        game.DeathProcessingAndAuraUpdate();
                    }
                })
            }));
            // WW_409 SPELL 3 (Demon Hunter): deal 2 damage; your next Naga, next Fel spell and next weapon cost (1) less (WW_409e, e2, e3 on you)
            cards.Add("WW_409", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, 2, true);
                    Enchant(game, "WW_409e", source, controller);
                    Enchant(game, "WW_409e2", source, controller);
                    Enchant(game, "WW_409e3", source, controller);
                })
            }));
            cards.Add("WW_409e", NextCostsLess(1, IsNagaMinion));
            cards.Add("WW_409e2", NextCostsLess(1, p => p is Spell && IsFel(p)));
            cards.Add("WW_409e3", NextCostsLess(1, p => p is Weapon));
            cards.Add("WW_409e1", CostsLess(1));
            // WW_441 SPELL 3 (Warlock): when this is played, discarded or destroyed, draw 2 cards
            cards.Add("WW_441", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => FuelDraw(controller)),
                Trigger = new Trigger(TriggerType.DISCARD)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) => FuelDraw(controller))
                }
            }));
        }

        private static void Bottles(Dictionary<string, CardDef> cards)
        {
            // WW_393 SPELL 4 (Priest): deal 10 damage to an enemy minion; save any excess in a 1-Cost Bottle (WW_393t, the excess in its script data)
            cards.Add("WW_393", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    int before = m.Health;
                    int dealt = Generic.DamageCharFunc((IPlayable)source, m, 10, true);
                    if (dealt > before) AddWithScript(controller, "WW_393t", dealt - before);
                })
            }));
            cards.Add("WW_393t", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
                    if (target is Minion m && n > 0) Generic.DamageCharFunc((IPlayable)source, m, n, true);
                })
            }));
            // WW_395 SPELL 2 (Priest): restore 8 Health to a damaged character; save any excess in a 1-Cost Bottle (WW_395t)
            cards.Add("WW_395", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_DAMAGED_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter c)) return;
                    int before = c.Damage;
                    c.TakeHeal((IPlayable)source, 8);
                    int excess = 8 - (before - c.Damage);
                    if (excess > 0) AddWithScript(controller, "WW_395t", excess);
                })
            }));
            cards.Add("WW_395t", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
                    if (target is ICharacter c && n > 0) c.TakeHeal((IPlayable)source, n);
                })
            }));
            // WW_052 SPELL 5 (Priest): summon 10 1/1 Lightbugs with Lifesteal (WW_052t); save the excess in a 1-Cost Bottle (WW_052t2)
            cards.Add("WW_052", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int summoned = 0;
                    for (int i = 0; i < 10 && !controller.BoardZone.IsFull; i++)
                        if (Summon(game, controller, source, "WW_052t", SummonSide.SPELL) != null) summoned++;
                    if (summoned < 10) AddWithScript(controller, "WW_052t2", 10 - summoned);
                })
            }));
            cards.Add("WW_052t", new CardDef());
            cards.Add("WW_052t2", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
                    for (int i = 0; i < n && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "WW_052t", SummonSide.SPELL);
                })
            }));
        }

        private static void Summons(Dictionary<string, CardDef> cards)
        {
            // WW_051 SPELL 2 (Paladin, Epic): both players summon three 3/3 Outlaws (WW_051t); give yours Rush
            cards.Add("WW_051", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var mine = Summon(game, controller, source, "WW_051t", SummonSide.SPELL);
                        if (mine != null) mine[GameTag.RUSH] = 1;
                    }
                    for (int i = 0; i < 3; i++) SummonFor(game, controller, source, "WW_051t");
                })
            }));
            cards.Add("WW_051t", new CardDef());
            // WW_345 SPELL 6 (Paladin, Legendary): get eight 3/2 Bandits with Bonus Effects (WW_345t1..8); any that can't fit in your hand are summoned
            cards.Add("WW_345", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 1; i <= 8; i++)
                    {
                        var card = Cards.FromId("WW_345t" + i);
                        if (controller.HandZone.IsFull) { if (!controller.BoardZone.IsFull) Summon(game, controller, source, card.Id, SummonSide.SPELL); }
                        else AddCardToHand(controller, card);
                    }
                })
            }));
            for (int i = 1; i <= 8; i++) cards.Add("WW_345t" + i, new CardDef());
            // WW_368 SPELL 3 (Death Knight): summon four 1/1 Undead with Rush that die at the end of the turn (WW_368t)
            cards.Add("WW_368", new CardDef(new Power { PowerTask = new SummonTask("WW_368t", 4, SummonSide.SPELL) }));
            cards.Add("WW_368t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) => { if (source is Minion m && !m.ToBeDestroyed) m.Destroy(); })
                }
            }));
            // WW_806 SPELL 1 (Hunter): summon two 1/1 Snakes with Stealth (WW_806t)
            cards.Add("WW_806", new CardDef(new Power { PowerTask = new SummonTask("WW_806t", 2, SummonSide.SPELL) }));
            cards.Add("WW_806t", new CardDef());
            // WW_357 MINION 2/? (Death Knight, Naga, Legendary): at the end of your turn, gain 5 Corpses; spend 5 Corpses to give your hero +5 Health (WW_357e).
            // The spending is a start-of-turn trigger (the text: "at the start of your turn")
            cards.Add("WW_357", new CardDef(new Power
            {
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.TURN_END)
                    {
                        SingleTask = Cust((game, controller, source, target) => CorpseRules.Gain(controller, 5))
                    },
                    new Trigger(TriggerType.TURN_START)
                    {
                        SingleTask = Cust((game, controller, source, target) =>
                        {
                            if (CorpseRules.TrySpend(controller, 5, source)) Enchant(game, "WW_357e", source, controller.Hero);
                        })
                    })
            }));
            cards.Add("WW_357e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(5)) }));
            // WW_372 MINION 7/? (Warrior, Legendary): Battlecry: shuffle 3 T.N.T. (WW_372t) into your opponent's deck
            cards.Add("WW_372", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++) controller.Opponent.DeckZone.AddGenerated(Cards.FromId("WW_372t"), source, -1, true);
                })
            }));
            // WW_372t SPELL 6 (Casts When Drawn): destroy a random card in your hand, deck and board (except T.N.T.)
            cards.Add("WW_372t", new CardDef(new Power
            {
                TopdeckTask = Cust((game, controller, source, target) =>
                {
                    var hand = PickOne(game, controller.HandZone.Where(p => p.Id != source.Id).ToList());
                    if (hand != null) DestroyCard(game, hand);
                    var deck = PickOne(game, controller.DeckZone.Where(p => p.Id != source.Id).ToList());
                    if (deck != null) DestroyCard(game, deck);
                    var board = PickOne(game, controller.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable).ToList());
                    if (board != null) board.Destroy();
                })
            }));
        }

        private static void Bonus(Dictionary<string, CardDef> cards)
        {
            // WW_810 SPELL 4 (Hunter): give a minion +3/+3 and a random Bonus Effect; when it dies, summon a Chameleon (WW_810t1..8, the effect's own)
            cards.Add("WW_810", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    var eligible = BonusEffects.Eligible(m);
                    var tag = PickOne(game, eligible.Select(t => (object)t).ToList());
                    for (int i = 1; i <= 8; i++)
                        if (tag != null && BonusTag(i) == (GameTag)tag) { Enchant(game, "WW_810t" + i + "e1", source, m); return; }
                })
            }));
            for (int i = 1; i <= 8; i++)
            {
                cards.Add("WW_810t" + i, new CardDef());
                cards.Add("WW_810t" + i + "e1", new CardDef(new Power
                {
                    Enchant = new Enchant(Effects.AttackHealth_N(3).Concat(new[] { KeywordEffect(i) }).ToArray()),
                    DeathrattleTask = new SummonTask("WW_810t" + i, SummonSide.DEATHRATTLE)
                }));
            }
            // WW_811 SPELL 2 (Hunter): draw a minion; give it +1/+1 and "Deathrattle: get a Ten Gallon Hat" (WW_811e)
            cards.Add("WW_811", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion);
                    if (drawn != null) Enchant(game, "WW_811e", source, drawn);
                })
            }));
            cards.Add("WW_811e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(1)),
                DeathrattleTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("WW_811")))
            }));
            // WW_812 SPELL 3 (Hunter): give your minions "Deathrattle: summon a random Beast that costs (3) or less" (WW_812e)
            cards.Add("WW_812", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => EnchantAll(game, "WW_812e", source, controller.BoardZone.Cast<IPlayable>()))
            }));
            cards.Add("WW_812e", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                    SummonRandomCost(game, controller, source, c => c.Cost <= 3 && c.IsRace(Race.BEAST), SummonSide.DEATHRATTLE))
            }));
            // WW_813 WEAPON 2 (Hunter, Epic): after your hero attacks, get an Arcane Shot
            cards.Add("WW_813", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("DS1_185")))
                }
            }));
            // WW_347 WEAPON 4 (Warrior): after you play a Taunt minion, gain +1 Durability (WW_347e)
            cards.Add("WW_347", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me is Minion m && m.HasTaunt),
                    SingleTask = Cust((game, controller, source, target) => Enchant(game, "WW_347e", source, source))
                }
            }));
            cards.Add("WW_347e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1)) }));
        }

        private static void Picks(Dictionary<string, CardDef> cards)
        {
            // WW_027 SPELL 2 (Shaman, Epic): give a minion +2/+3 (WW_027e); if it has a minion type, draw one of that type
            cards.Add("WW_027", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Enchant(game, "WW_027e", source, m);
                    var races = m.Card.Races.ToList();
                    if (races.Count == 0) return;
                    var race = races[0];
                    DrawWhere(game, controller, p => p is Minion && p.Card.IsRace(race));
                })
            }));
            cards.Add("WW_027e", Stats(2, 3));
            // WW_092 SPELL 1 (Warlock): look at the bottom 3 cards of your deck; draw one and destroy the others
            var ww092 = Follow("WW_092", (g, c, s, chosen, d) =>
            {
                // The bottom cards come back by their ids: a cloned game destroys its own, never the original's.
                foreach (int id in d)
                {
                    if (chosen != null && id == chosen.Id) continue;
                    if (g.IdEntityDic.TryGetValue(id, out var other) && other is IPlayable o) DestroyCard(g, o);
                }
                if (chosen != null) Generic.Draw(c, chosen);
            });
            cards.Add("WW_092", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var bottom = BottomCards(controller, 3);
                    if (bottom.Count == 0) return;
                    Generic.CreateChoice(controller, source, ChoiceType.GENERAL, ChoiceAction.STACK, bottom.Select(p => p.Id).ToList());
                    controller.Choice.AfterChooseTask = FollowUp(ww092, bottom.Select(p => p.Id).ToArray(), false);
                })
            }));
            // WW_404 SPELL 1 (Demon Hunter): discover a Naga; if you've played a Naga while holding this, reduce its Cost by (1)
            cards.Add("WW_404", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => NagaWhileHolding(p) ? 1 : 0),
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.NAGA)))))
            }) { Configure = UsesHistory });
            // WW_416 SPELL 2 (Rogue): get a random Epic, Rare and Common card from other classes
            cards.Add("WW_416", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var rarity in new[] { Rarity.EPIC, Rarity.RARE, Rarity.COMMON })
                    {
                        var pool = new[] { CardType.MINION, CardType.SPELL, CardType.WEAPON }
                            .SelectMany(t => PoolOf(source, t, CardClass.INVALID, c => c.Rarity == rarity && c.Class != controller.HeroClass && c.Class != CardClass.NEUTRAL)).ToArray();
                        AddRandomToHand(game, controller, source, pool);
                    }
                })
            }));
            // WW_821 SPELL 2 (Druid, Epic): Choose One - get two random Dragons that cost (5) or less (WW_821t1); or two that cost more than (5) (WW_821t2)
            cards.Add("WW_821", new CardDef());
            cards.Add("WW_821t1", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => TwoDragons(game, controller, source, c => c.Cost <= 5)) }));
            cards.Add("WW_821t2", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => TwoDragons(game, controller, source, c => c.Cost > 5)) }));
        }

        private static void TwoDragons(Game game, Controller controller, IEntity source, Func<Card, bool> cost)
        {
            var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.DRAGON) && cost(c));
            for (int i = 0; i < 2; i++) AddRandomToHand(game, controller, source, pool);
        }
    }
}
