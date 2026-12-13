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
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M17CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L3CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L3, part A: The Great Dark Beyond (GDB_) cards.</summary>
    public static class Wave6L3ACardsGen
    {
        private static Action<Game, Controller, IEntity, IPlayable, int[]> PocketFollow, HataaruFollow, SatelliteFollow;
        private const GameTag SporeCount = (GameTag)35199;
        private const GameTag SporeBase = (GameTag)35200;

        private static void Pocket(Game game, Controller controller, IEntity source, int[] seen)
        {
            if (seen.Length > 400) return;
            var offers = Offer(game, PoolOf(source, CardType.SPELL, controller.HeroClass, c => true));
            if (offers.Length == 0) return;
            bool repeated = offers.Any(o => seen.Contains(o.AssetId));
            var next = seen.Concat(offers.Select(o => o.AssetId)).Distinct().ToArray();
            DiscoverToHand(game, controller, source, offers, repeated ? null : PocketFollow, repeated ? null : next);
        }

        private static void HataaruDiscover(Game game, Controller controller, IEntity source)
        {
            var offers = Offer(game, PoolOf(source, CardType.SPELL, controller.HeroClass, c => true));
            DiscoverToHand(game, controller, source, offers, HataaruFollow);
        }

        /// <summary>GDB_234t Replicating Spore: summons a random 5-Cost minion and every one an earlier Spore summoned (kept in the controller's numbered tags).</summary>
        private static void Spore(Game game, Controller controller, IEntity source)
        {
            int n = controller[SporeCount];
            for (int i = 0; i < n; i++) Summon(game, controller, source, Cards.FromAssetId(controller[SporeBase + i]).Id, SummonSide.SPELL);
            var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 5);
            if (pool.Length == 0) return;
            var pick = PickOne(game, pool);
            Summon(game, controller, source, pick.Id, SummonSide.SPELL);
            controller[SporeBase + n] = pick.AssetId;
            controller[SporeCount] = n + 1;
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            PocketFollow = Follow("GDB_133", (g, c, s, chosen, d) => Pocket(g, c, s, d ?? Array.Empty<int>()));
            HataaruFollow = Follow("GDB_136", (g, c, s, chosen, d) =>
            {
                if (chosen == null || chosen.Zone != c.HandZone) return;
                Enchant(g, Less1, s, chosen);
                Enchant(g, "GDB_136e", s, c, chosen.Id);
            });
            SatelliteFollow = Follow("GDB_462", (g, c, s, chosen, d) =>
                DiscoverToHand(g, c, s, Offer(g, PoolOf(s, CardType.MINION, CardClass.INVALID, IsDraeneiCard))));

            // GDB_118 MINION 5 5/6 (Demon Hunter, Demon, Legendary): Battlecry: add a Star of Origination to the left end and a Star of Conclusion to the right end of your hand
            cards.Add("GDB_118", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!controller.HandZone.IsFull) controller.HandZone.Add(Entity.FromCard(controller, Cards.FromId("GDB_118t")), 0);
                    if (!controller.HandZone.IsFull) AddCardToHand(controller, Cards.FromId("GDB_118t2"));
                })
            }));
            cards.Add("GDB_118t", new CardDef(new Power { Trigger = StarsCollide("GDB_118t2", true) }) { Configure = Unplayable });
            cards.Add("GDB_118t2", new CardDef(new Power { Trigger = StarsCollide("GDB_118t", false) }) { Configure = Unplayable });

            // GDB_121 MINION 2 2/3 (Warlock, Elemental): Battlecry: Demons that didn't start in your deck cost (1) less this game
            cards.Add("GDB_121", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Enchant(game, "GDB_121e", source, controller))
            }) { Configure = UsesHistory });
            cards.Add("GDB_121e", CostsLessThisGame(p => IsDemonMinion(p) && !p.Game.HistoryFacts.Query.StartedInDeck(p.Id, p.Controller.Id), 1));

            // GDB_128 MINION 6 6/6 (Warlock, Demon, Legendary): Battlecry: summon every Demon you played this game that didn't start in your deck
            cards.Add("GDB_128", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var entry in NonDeckDemonPlays(controller))
                    {
                        if (entry.SourceId == source.Id) continue;
                        if (controller.BoardZone.IsFull) break;
                        Summon(game, controller, source, entry.SourceCard.Id, SummonSide.RIGHT);
                    }
                })
            }) { Configure = UsesHistory });

            // GDB_129 MINION 4 4/4 (Warlock?, Demon, Epic): Battlecry: draw a card from your opponent's deck; if you don't play it this turn, put it back (GDB_129e)
            cards.Add("GDB_129", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var opponent = controller.Opponent;
                    if (opponent.DeckZone.Count == 0 || controller.HandZone.IsFull) return;
                    var pick = PickOne(game, opponent.DeckZone.ToList());
                    opponent.DeckZone.Remove(pick);
                    opponent.SetasideZone.Add(pick);
                    var mine = AddCardToHand(controller, pick.Card);
                    if (mine != null) Enchant(game, "GDB_129e", source, controller, mine.Id);
                })
            }));
            cards.Add("GDB_129e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        if (game.IdEntityDic.TryGetValue(e[GameTag.TAG_SCRIPT_DATA_NUM_1], out var held) && held is IPlayable card && card.Zone == controller.HandZone)
                        {
                            controller.HandZone.Remove(card);
                            controller.SetasideZone.Add(card);
                            controller.Opponent.DeckZone.AddGenerated(card.Card, e, shuffle: true);
                        }
                        e.Remove();
                    })
                }
            }));

            // GDB_131 MINION 7 7/7 (Priest, Draenei, Legendary): Taunt. Deathrattle: trigger the Battlecries and Deathrattles of all other Draenei you played this game
            cards.Add("GDB_131", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var entry in controller.PlayHistory.ToList())
                    {
                        var card = entry.SourceCard;
                        if (card == null || entry.SourceId == source.Id || !IsDraeneiCard(card) || card.Power == null) continue;
                        if (card.Power.PowerTask != null && card[GameTag.BATTLECRY] == 1)
                        {
                            ICharacter chosen = null;
                            var temp = (Minion)Entity.FromCard(controller, card, null, controller.SetasideZone);
                            var legal = temp.ValidPlayTargets.Where(temp.IsValidPlayTarget).ToArray();
                            if (legal.Length > 0) { chosen = legal[game.Random.Next(legal.Length)]; game.OnRandomHappened(true); }
                            card.Power.PowerTask.Process(game, controller, source, chosen, new TaskStack { Playables = new List<IPlayable>() });
                        }
                        if (card.Power.DeathrattleTask != null)
                            card.Power.DeathrattleTask.Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                    }
                })
            }) { Configure = UsesHistory });

            // GDB_133 SPELL 4 (Mage, Epic): Discover a spell; repeat until you see one for the second time
            cards.Add("GDB_133", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Pocket(game, controller, source, Array.Empty<int>()))
            }));

            // GDB_136 MINION 5 5/5 (Priest, Draenei, Legendary): Battlecry: Discover a spell and reduce its Cost by (1); if you play it this turn, repeat this effect
            cards.Add("GDB_136", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => HataaruDiscover(game, controller, source))
            }));
            cards.Add("GDB_136e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || target == null || target.Id != e[GameTag.TAG_SCRIPT_DATA_NUM_1]) return;
                        e.Remove();
                        HataaruDiscover(game, controller, e.Creator ?? e);
                    })
                }
            }) { Configure = card => { card.Implemented = true; } });

            // GDB_144 MINION 6 9/9 (Paladin, Legendary): Lifesteal. After a hero takes damage, they become Immune for the rest of the turn (GDB_144e)
            cards.Add("GDB_144", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEAL_DAMAGE)
                {
                    TriggerSource = TriggerSource.ALL,
                    Condition = SelfCondition.IsEventTargetIs(CardType.HERO),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (game.CurrentEventData?.EventTarget is Hero hero && !hero.IsImmune) Enchant(game, "GDB_144e", source, hero);
                    })
                }
            }));
            cards.Add("GDB_144e", new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } }));

            // GDB_234 MINION 6 6/6 (Warrior? Legendary): Start of Game: shuffle 7 Replicating Spores into your deck. Battlecry: cast one
            cards.Add("GDB_234", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Spore(game, controller, source))
            }) { Configure = card => StartOfGameRules.Declare(card, source =>
            {
                for (int i = 0; i < 7; i++)
                    if (source.Controller.DeckZone.AddGenerated(Cards.FromId("GDB_234t"), source, shuffle: true) == null) break;
            }) });
            cards.Add("GDB_234t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Spore(game, controller, source))
            }));

            // GDB_237 SPELL 5 (Hunter, Rare): summon two 2/5 Beasts with Taunt (GDB_237t); costs (1) less for each card you Discovered this game
            cards.Add("GDB_237", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.Discoveries().Count(f => f.ControllerId == p.Controller.Id)),
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "GDB_237t", SummonSide.SPELL);
                    Summon(game, controller, source, "GDB_237t", SummonSide.SPELL);
                })
            }) { Configure = UsesHistory });
            cards.Add("GDB_237t", new CardDef());

            // GDB_304 MINION 6 7/? (Mage, Elemental, Legendary): Battlecry: give all Elementals in your deck Fire Spell Damage +1 (GDB_304e)
            cards.Add("GDB_304", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.DeckZone.Where(p => p is Minion && p.Card.IsRace(Race.ELEMENTAL)).ToArray()) Enchant(game, "GDB_304e", source, p);
                })
            }));
            cards.Add("GDB_304e", new CardDef(new Power { Enchant = new Enchant(new Effect(SpellDamageRules.SpellPowerFire, EffectOperator.ADD, 1)) }));

            // GDB_341 MINION 8 8/8 (Elemental): costs (1) less for each adjacent card played while in your hand
            cards.Add("GDB_341", new CardDef(new Power
            {
                Trigger = AdjacentPlay((game, controller, card) => Enchant(game, Less1, card, card))
            }));

            // GDB_439 SPELL 2 (Priest, Rare): give a minion +1/+1 and Divine Shield; costs (0) if you played an adjacent card this turn
            cards.Add("GDB_439", new CardDef(MinionTarget, new Power
            {
                Trigger = AdjacentPlay((game, controller, card) =>
                {
                    MarkAdjacent(card);
                    CostRules.SetCostThisTurn((Playable)card, 0);
                }),
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Enchant(game, "GDB_439e", source, m);
                    m.HasDivineShield = true;
                })
            }));
            cards.Add("GDB_439e", PlusPlus(1));

            // GDB_462 SPELL 1 (Paladin, Rare): Discover a Draenei; if you played an adjacent card this turn, Discover another
            cards.Add("GDB_462", new CardDef(new Power
            {
                Trigger = AdjacentPlay((game, controller, card) => MarkAdjacent(card)),
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, IsDraeneiCard)),
                        AdjacentThisTurn(source) ? SatelliteFollow : null))
            }));

            // GDB_469 MINION 1 1/3 (Death Knight, Draenei): after another friendly minion is Reborn, summon a copy of it
            cards.Add("GDB_469", new CardDef(new Power()) { Configure = card =>
            {
                card.Implemented = true;
                card.AfterReborn = (self, reborn) =>
                {
                    var game = self.Game;
                    new SummonCopyTask(EntityType.TARGET, false, false, SummonSide.RIGHT)
                        .Process(game, self.Controller, self, reborn, new TaskStack { Playables = new List<IPlayable>() });
                };
            } });

            // GDB_470 MINION 6 5/5 (Death Knight, Draenei, Legendary): Battlecry: the next card you play this turn costs Corpses instead of Mana (GDB_470e)
            cards.Add("GDB_470", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var turn = TurnEffect(game, source, controller.Hero, "GDB_470e");
                    CostRules.AddNextCardRule(controller, SabberStoneCore.Model.Costs.CostPaymentKind.Corpses, enchantmentId: turn?.Id ?? 0);
                })
            }));
            cards.Add("GDB_470e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { IsOneTurnEffect = true } }));

            // GDB_472 MINION 3 3/3 (Rogue, Demon, Legendary): undamaged enemy minions take double damage (Wave6Rules.Outgoing). Combo: get a Backstab
            cards.Add("GDB_472", new CardDef(new Power
            {
                ComboTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("CS2_072")))
            }) { Configure = card => { card.Implemented = true; card.DoubleDamageToUndamaged = true; } });

            // GDB_475 SPELL 1 (Death Knight): give a minion Taunt and Lifesteal; if you played an adjacent card this turn, also Reborn
            cards.Add("GDB_475", new CardDef(MinionTarget, new Power
            {
                Trigger = AdjacentPlay((game, controller, card) => MarkAdjacent(card)),
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    m[GameTag.TAUNT] = 1; m[GameTag.LIFESTEAL] = 1;
                    if (AdjacentThisTurn(source)) m[GameTag.REBORN] = 1;
                })
            }));

            // GDB_448 MINION 9 6/6 (Shaman, Elemental, Legendary): your Battlecry minions cost (1), but immediately die after being played
            cards.Add("GDB_448", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.SetCost(1)) { Restless = true, Condition = new SelfCondition(me => me is Minion && me.Card[GameTag.BATTLECRY] == 1) },
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target is Minion m && m.Card[GameTag.BATTLECRY] == 1 && m.Zone == controller.BoardZone) m.Destroy();
                    })
                }
            }));

            // GDB_841 MINION 1 1/2 (Hunter, Draenei): after you Discover a card, get a copy of it
            cards.Add("GDB_841", new CardDef(new Power()) { Configure = card =>
            {
                card.Implemented = true;
                card.AfterDiscovered = (self, discovered) =>
                {
                    // A copy of the chosen entity (it keeps the changes made to the offer); the choice is already in the hand or resolved.
                    if (!self.Controller.HandZone.IsFull) Generic.Copy(self.Controller, self, discovered, Zone.HAND);
                };
            } });

            // GDB_842 MINION 3 12/12 (Hunter, Beast, Legendary): Dormant for 5 turns. At the end of your turn, destroy the minion to the right of this to awaken 2 turns sooner
            cards.Add("GDB_842", new CardDef { Configure = card => card.Dormant = new DormantDefinition(5, "GDB_842e2", whileDormantId: "GDB_842e3") });
            cards.Add("GDB_842e2", new CardDef { Configure = card => card.Power = new Power() });
            cards.Add("GDB_842e3", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || !(e.Target is Minion gorm) || !gorm.IsDormant) return;
                        int right = gorm.ZonePosition + 1;
                        if (right >= controller.BoardZone.Count) return;
                        var victim = controller.BoardZone[right];
                        victim.Destroy();
                        DormantRules.Accelerate(gorm, 2);
                    })
                }
            }));

            // GDB_873 SPELL 2 (Rogue, Epic): Discover a Combo minion; the next one you play triggers its Combo twice (GDB_873e)
            cards.Add("GDB_873", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, controller.HeroClass, c => c.Combo)));
                    if (controller.AppliedEnchantments?.Any(e => e.Card.Id == "GDB_873e") != true) Enchant(game, "GDB_873e", source, controller);
                })
            }));
            cards.Add("GDB_873e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me is Minion m && m.Card.Combo),
                    SingleTask = RemoveEnchantmentTask.Task
                }
            }));
        }

        private static void Unplayable(Card card)
        {
            card.Implemented = true;
            card.PlayRequirements[PlayReq.REQ_MINIMUM_ENEMY_MINIONS] = 99;
        }

        /// <summary>The Stars: when this one is next to the other Star in the hand, deal 5 damage to all enemies and both go (the left Star runs it).</summary>
        private static Trigger StarsCollide(string otherId, bool runs) => new Trigger(TriggerType.ZONE)
        {
            TriggerActivation = TriggerActivation.HAND,
            TriggerSource = TriggerSource.ALL,
            SingleTask = Cust((game, controller, source, target) =>
            {
                if (!runs || !(source is IPlayable star) || star.Zone != controller.HandZone) return;
                int right = star.ZonePosition + 1;
                if (right >= controller.HandZone.Count) return;
                var other = controller.HandZone[right];
                if (other.Card.Id != otherId) return;
                controller.HandZone.Remove(other); controller.SetasideZone.Add(other);
                controller.HandZone.Remove(star); controller.SetasideZone.Add(star);
                foreach (var e in LivingEnemies(controller)) Dmg(star, e, 5, true);
            })
        };
    }
}
