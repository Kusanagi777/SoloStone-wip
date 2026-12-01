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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M7: March of the Lich King, part 1 (Death Knight, Demon Hunter, Rogue, Priest, Warlock, Mage, Shaman).</summary>
    public static class Wave4M7LichKingACardsGen
    {
        /// <summary>Manathirst (N): the card is empowered with at least N Mana Crystals.</summary>
        internal static bool Manathirst(Controller c, int n) => c.BaseMana >= n;

        internal static bool ManathirstEight(IPlayable p) => Manathirst(p.Controller, 8);

        private static bool IsOutcastCard(Card c) => c[GameTag.OUTCAST] == 1;

        private static Card[] OutcastPool(IEntity source) => PoolOf(source, CardType.INVALID, CardClass.INVALID, IsOutcastCard);

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // RLK_012 WEAPON 3/?/? (Death Knight): after your hero attacks and kills a minion, gain 2 Corpses
            cards.Add("RLK_012", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (game.CurrentEventData?.EventTarget is Minion hit && Dead(hit)) CorpseRules.Gain(controller, 2);
                    })
                }
            }));
            // RLK_035 SPELL 5 (Death Knight): detonate a Corpse to deal 1 damage to all minions; if any are still alive, repeat
            cards.Add("RLK_035", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    while (CorpseRules.TrySpend(controller, 1, source))
                    {
                        foreach (var m in game.Minions.ToList()) Dmg(source, m, 1);
                        game.DeathProcessingAndAuraUpdate();
                        if (!game.Minions.Any(m => !Dead(m))) break;
                    }
                })
            }));
            // RLK_051 SPELL 2 (Death Knight): give your hero +5 Health (RLK_051e); spend 3 Corpses to gain 5 more and draw a card
            cards.Add("RLK_051", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, "RLK_051e", source, controller.Hero, 5);
                    if (!CorpseRules.TrySpend(controller, 3, source)) return;
                    Enchant(game, "RLK_051e", source, controller.Hero, 5);
                    Generic.Draw(controller);
                })
            }));
            cards.Add("RLK_051e", ScriptHealth);
            // RLK_070 MINION 2/?/2 (Neutral): Deathrattle: summon a 2/2 Undead Peasant (RLK_070t)
            cards.Add("RLK_070", new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_070t", SummonSide.DEATHRATTLE) }));
            // RLK_113 MINION 4/?/3 (Neutral, Undead): Deathrattle: if it's your opponent's turn, 3 damage to them
            cards.Add("RLK_113", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    if (game.CurrentPlayer != controller) Dmg(source, controller.Opponent.Hero, 3, false);
                })
            }));
            // RLK_117 MINION 5/?/? (Neutral, Undead): after this minion attacks, destroy it
            cards.Add("RLK_117", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) => (source as Minion)?.Destroy())
                }
            }));
            // RLK_120 MINION 3/?/3 (Death Knight, Mech): Battlecry: shred (destroy) a random minion in your deck to gain 4 Corpses
            cards.Add("RLK_120", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.DeckZone.Where(p => p is Minion).ToList());
                    if (pick == null) return;
                    Wave4M13CardsGen.DestroyCard(game, pick);
                    CorpseRules.Gain(controller, 4);
                })
            }));
            // RLK_123 MINION 2/?/2 (Neutral, Undead): Battlecry: if a friendly Undead died after your last turn, deal 2 damage
            cards.Add("RLK_123", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (UndeadDiedSinceLastTurn(game, controller)) Dmg(source, target as ICharacter, 2, false);
                })
            }) { Configure = TargetsIfUndeadDied });
            // RLK_206 SPELL 2 (Demon Hunter): draw a card; if it's not a minion, 4 damage to the lowest Health enemy
            cards.Add("RLK_206", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = Generic.Draw(controller);
                    if (drawn == null || drawn is Minion) return;
                    var lowest = LivingEnemies(controller).GroupBy(e => e.Health).OrderBy(g => g.Key).FirstOrDefault();
                    if (lowest != null) Dmg(source, PickOne(game, lowest.ToList()), 4);
                })
            }));
            // RLK_208 SPELL 4 (Demon Hunter): 4 damage; if your deck has no minions, summon four 1/1 Illidari with Rush (BT_036t)
            cards.Add("RLK_208", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Dmg(source, target as ICharacter, 4);
                    if (controller.DeckZone.Any(p => p is Minion)) return;
                    for (int i = 0; i < 4 && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "BT_036t", SummonSide.SPELL);
                })
            }));
            // RLK_210 MINION 2/?/2 (Demon Hunter): after you play an Outcast card, add a random Outcast card to your hand
            cards.Add("RLK_210", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => IsOutcast(me)),
                    SingleTask = Cust((game, controller, source, target) => AddRandomToHand(game, controller, source, OutcastPool(source)))
                }
            }));
            // RLK_211 SPELL 5 (Demon Hunter): summon two 3/3 Felfiends with Lifesteal (RLK_211t); if your deck has no minions, two more
            cards.Add("RLK_211", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = controller.DeckZone.Any(p => p is Minion) ? 2 : 4;
                    for (int i = 0; i < n && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "RLK_211t", SummonSide.SPELL);
                })
            }));
            cards.Add("RLK_211t", new CardDef());
            // RLK_212 MINION 9/?/9 (Demon Hunter, Demon): Taunt, Rush. After this minion survives damage, deal that amount to the enemy hero
            cards.Add("RLK_212", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = new SelfCondition(me => me is Minion m && !Dead(m)),
                    SingleTask = Cust((game, controller, source, target) =>
                        Dmg(source, controller.Opponent.Hero, game.CurrentEventData?.EventNumber ?? 0, false))
                }
            }));
            // RLK_213 MINION 5/?/7 (Demon Hunter, Demon): Rush. Costs (1) less for each Outcast card you've played this game
            cards.Add("RLK_213", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.PlayHistory.Count(e => e.SourceController == p.Controller.PlayerId && IsOutcastCard(e.SourceCard)))
            }) { Configure = card => card.ConsumesHistory = true });
            // RLK_215 MINION 3/?/4 (Demon Hunter, Legendary): Battlecry: add a random Outcast card to the left and right sides of your hand; they cost (2) less (RLK_834e is the row of the discount)
            cards.Add("RLK_215", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = OutcastPool(source);
                    if (pool.Length == 0) return;
                    var left = AddRandomToHand(game, controller, source, pool);
                    if (left != null) { controller.HandZone.Remove(left); controller.HandZone.Add(left, 0); Enchant(game, "RLK_834e", source, left); }
                    var right = AddRandomToHand(game, controller, source, pool);
                    if (right != null) Enchant(game, "RLK_834e", source, right);
                })
            }));
            // RLK_216 MINION 2/?/2 (Rogue, Undead): Battlecry: reduce the Cost of all Deathrattle cards in your deck by (1) (RLK_216e)
            cards.Add("RLK_216", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.DeckZone.Where(x => x.Card.Deathrattle).ToList()) Enchant(game, "RLK_216e", source, p);
                })
            }));
            cards.Add("RLK_216e", CostsLess(1));
            // RLK_217 MINION 4/?/4 (Rogue, Undead): Deathrattle: add a 4/4 copy (RLK_217e) of another Deathrattle minion in your deck to your hand; it costs (4) less (RLK_217e2)
            cards.Add("RLK_217", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.DeckZone.Where(p => p is Minion && p.Card.Deathrattle).ToList());
                    if (pick == null || controller.HandZone.IsFull) return;
                    var copy = Entity.FromCard(controller, pick.Card);
                    Generic.AddHandPhase.Invoke(controller, copy);
                    Enchant(game, "RLK_217e", source, copy);
                    Enchant(game, "RLK_217e2", source, copy);
                })
            }));
            cards.Add("RLK_217e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(4)) }));
            cards.Add("RLK_217e2", CostsLess(4));
            // RLK_220 MINION 4/?/5 (Neutral, Undead): Lifesteal. Whenever this attacks, deal 2 damage to the enemy hero
            cards.Add("RLK_220", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) => Dmg(source, controller.Opponent.Hero, 2, false))
                }
            }));
            // RLK_225 MINION 3/?/3 (Death Knight, Beast, Legendary): Battlecry: Infect all enemy minions; when they die, you summon a 2/2 Zombie with Taunt (RLK_118t3)
            cards.Add("RLK_225", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var enemy in controller.Opponent.BoardZone.ToArray()) Enchant(game, "RLK_225e", source, enemy);
                })
            }));
            cards.Add("RLK_225e", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) => SummonFor(game, controller, source, "RLK_118t3"))
            }));
            // RLK_529 MINION 2/?/4 (Rogue): Poisonous. Battlecry: if a friendly Undead died after your last turn, deal 1 damage to a minion
            cards.Add("RLK_529", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (UndeadDiedSinceLastTurn(game, controller)) Dmg(source, target as ICharacter, 1, false);
                })
            }) { Configure = TargetsIfUndeadDied });
            // RLK_531 MINION 4/?/5 (Warlock): Battlecry: resurrect a friendly Undead; give it Reborn
            cards.Add("RLK_531", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = DiedThisGame(game, controller).Where(IsUndead).ToList();
                    var pick = PickOne(game, pool);
                    if (pick == null || controller.BoardZone.IsFull) return;
                    var m = Summon(game, controller, source, pick.Id);
                    if (m != null) m[GameTag.REBORN] = 1;
                })
            }));
            // RLK_592 MINION 5/?/8 (Neutral, Undead, Legendary): Reborn. Battlecry and Deathrattle: give another random friendly Undead +5/+5 and Taunt (RLK_592e)
            var invincible = Cust((game, controller, source, target) =>
            {
                var pick = PickOne(game, controller.BoardZone.Where(m => IsUndead(m.Card) && !Dead(m) && m.Id != source.Id).ToList());
                if (pick != null) Enchant(game, "RLK_592e", source, pick);
            });
            cards.Add("RLK_592", new CardDef(new Power { PowerTask = invincible, DeathrattleTask = invincible }));
            cards.Add("RLK_592e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(5), Effects.Health_N(5), Effects.TauntEff) }));
            // RLK_536 SPELL 2 (Warlock): trigger a friendly minion's Deathrattle, then destroy it
            cards.Add("RLK_536", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    if (m.HasDeathrattle) TriggerDeathrattleOf(game, m);
                    if (!Dead(m)) m.Destroy();
                })
            }));
            // RLK_537 SPELL 4 (Warlock): destroy a minion; give its stats to a random Undead in your hand (RLK_537e)
            cards.Add("RLK_537", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    int atk = m.AttackDamage, hp = Math.Max(0, m.Health);
                    m.Destroy();
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Minion && IsUndead(p.Card)).ToList());
                    if (pick != null) Enchant(game, "RLK_537e", source, pick, atk, hp);
                })
            }));
            cards.Add("RLK_537e", ScriptStats);
            // RLK_538 MINION 1/?/1 (Warlock, Undead, Legendary): after a friendly minion dies, gain its Deathrattle (RLK_538e)
            cards.Add("RLK_538", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    Condition = new SelfCondition(me => me.Card.Deathrattle),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target == null || target.Controller.Id != controller.Id || source.Zone == null) return;
                        Generic.AddEnchantmentBlock(game, Cards.FromId("RLK_538e"), (IPlayable)source, source, target.Id, 0, target.Id);
                    })
                }
            }));
            cards.Add("RLK_538e", new CardDef(new Power { DeathrattleTask = ActivateCapturedDeathrattleTask.Task }));
            // RLK_540 MINION 5/?/5 (Warlock, Undead): Battlecry: discard a random Undead (its card is kept in the minion's script data). Deathrattle: summon a copy of it
            cards.Add("RLK_540", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.Where(p => IsUndead(p.Card)).ToList());
                    if (pick == null) return;
                    var card = pick.Card;
                    Generic.DiscardBlock.Invoke(controller, pick);
                    source[GameTag.TAG_SCRIPT_DATA_NUM_1] = card.AssetId;
                }),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var card = source[GameTag.TAG_SCRIPT_DATA_NUM_1] == 0 ? null : Cards.FromAssetId(source[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    if (card != null) Summon(game, controller, source, card.Id);
                })
            }));
            // RLK_542 MINION 3/?/3 (Mage): Deathrattle: add 2 Arcane Bolts (RLK_843) to your hand
            cards.Add("RLK_542", new CardDef(new Power { DeathrattleTask = new AddCardTo("RLK_843", EntityType.HAND, 2) }));
            // RLK_548 MINION 1/?/3 (Mage): Battlecry: add an Arcane Bolt to your hand
            cards.Add("RLK_548", new CardDef(new Power { PowerTask = new AddCardTo("RLK_843", EntityType.HAND) }));
            // RLK_843 SPELL 1 (Mage): deal 2 damage; Manathirst (8): 3 instead
            cards.Add("RLK_843", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Cust((game, controller, source, target) => Dmg(source, target as ICharacter, Manathirst(controller, 8) ? 3 : 2))
            }) { Configure = card => card.PoweredUpWhen(ManathirstEight) });
            // RLK_543 MINION 3/?/2 (Mage): your Arcane spells cost (1) less (RLK_543e)
            cards.Add("RLK_543", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, new Effect(GameTag.COST, EffectOperator.SUB, 1)) { Condition = new SelfCondition(p => p is Spell && p.Card[GameTag.SPELL_SCHOOL] == 1) }
            }));
            cards.Add("RLK_543e", CostsLess(1));
            // RLK_544 SPELL 8 (Mage): summon two 5/6 Golems with Taunt and Elusive (RLK_544t)
            cards.Add("RLK_544", new CardDef(new Power { PowerTask = new SummonTask("RLK_544t", 2, SummonSide.SPELL) }));
            cards.Add("RLK_544t", new CardDef());
            // RLK_552 MINION 3/?/3 (Shaman, Undead): Battlecry: if a friendly Undead died after your last turn, summon two 3/2 Zombies (RLK_909t)
            cards.Add("RLK_552", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(UndeadDied, new SummonTask("RLK_909t", 2, SummonSide.RIGHT))
            }));
            // RLK_553 SPELL 4 (Shaman): draw 2 minions; for each that costs (5) or more, summon a 2/3 Spirit with Taunt (RLK_553t)
            cards.Add("RLK_553", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var drawn = DrawWhere(game, controller, p => p is Minion);
                        if (drawn != null && drawn.Card.Cost >= 5) Summon(game, controller, source, "RLK_553t", SummonSide.SPELL);
                    }
                })
            }));
            cards.Add("RLK_553t", new CardDef());
            // RLK_554 MINION 2/?/5 (Shaman, Undead): Taunt, Reborn. Deathrattle: summon a 4/4 Undead with Taunt (RLK_554t)
            cards.Add("RLK_554", new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_554t", SummonSide.DEATHRATTLE) }));
            cards.Add("RLK_554t", new CardDef());
            // RLK_909 SPELL 2 (Shaman): give a minion "Deathrattle: Summon two 3/2 Zombies" (RLK_909e); Overload (1)
            cards.Add("RLK_909", new CardDef(MinionTarget, new Power { PowerTask = new AddEnchantmentTask("RLK_909e", EntityType.TARGET) }));
            cards.Add("RLK_909e", new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_909t", 2, SummonSide.DEATHRATTLE) }));
            cards.Add("RLK_909t", new CardDef());
            // RLK_911 SPELL 9 (Shaman): summon a copy of each minion in your hand; they attack random enemy minions, then die
            cards.Add("RLK_911", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var card in controller.HandZone.Where(p => p is Minion).Select(p => p.Card).ToList())
                    {
                        var m = Summon(game, controller, source, card.Id, SummonSide.SPELL);
                        if (m == null) break;
                        var victim = PickOne(game, controller.Opponent.BoardZone.Where(x => !Dead(x) && !x.Untouchable).Cast<Minion>().ToList());
                        if (victim != null) AttackWith(game, controller, m, victim);
                        if (!Dead(m) && m.Zone == controller.BoardZone) m.Destroy();
                    }
                })
            }));
            // RLK_913 MINION 6/?/6 (Shaman, Legendary): Rush, Windfury. After this attacks and kills a minion, resurrect it on your side
            cards.Add("RLK_913", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (game.CurrentEventData?.EventTarget is Minion hit && Dead(hit)) Summon(game, controller, source, hit.Card.Id);
                    })
                }
            }));
        }
    }
}
