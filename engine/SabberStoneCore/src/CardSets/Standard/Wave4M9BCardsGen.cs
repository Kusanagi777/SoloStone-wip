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
using static SabberStoneCore.CardSets.Standard.Wave4M8CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M9: the TSC_ cards of Voyage to the Sunken City, part B (TSC_006 to TSC_648).</summary>
    public static class Wave4M9BCardsGen
    {
        private static bool IsMurloc(IPlayable p) => p is Minion m && m.IsRace(Race.MURLOC);
        private static bool IsMech(IPlayable p) => p is Minion m && m.IsRace(Race.MECHANICAL);
        private static bool IsNaga(IPlayable p) => p is Minion m && m.IsRace(Race.NAGA);

        /// <summary>The spells of the hand that a Nagaling's teaching leaves (the Discover keeps the chosen spell's id in the Nagaling's script data).</summary>
        private static int LowestCost(IEnumerable<IPlayable> cards) => cards.Min(c => c.Card.Cost);

        /// <summary>Draws the minion of the deck with the lowest Cost (a random one among them).</summary>
        private static IPlayable DrawLowestMinion(Game game, Controller controller)
        {
            var minions = DeckMinions(controller);
            if (minions.Count == 0) return null;
            int low = minions.Min(m => m.Card.Cost);
            var pick = PickOne(game, minions.Where(m => m.Card.Cost == low).ToList());
            return Generic.Draw(controller, pick);
        }

        private static List<Minion> LivingEnemyMinions(Controller controller) => controller.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable && m.Health > 0).ToList();

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // TSC_017 MINION 4/?/4 (Neutral, Naga): Battlecry: with a spell cast while holding this, deal 3 damage
            cards.Add("TSC_017", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (AnyCast((IPlayable)source)) Dmg(source, target as ICharacter, 3, false); })
            }) { Configure = HeldRule(AnyCast, true) });
            // TSC_020 MINION 3/?/6 (Neutral, Naga): Taunt. Battlecry: swap the Cost of a random spell in each player's hand
            cards.Add("TSC_020", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var mine = PickOne(game, controller.HandZone.Where(p => p is Spell).ToList());
                    var theirs = PickOne(game, controller.Opponent.HandZone.Where(p => p is Spell).ToList());
                    if (mine == null || theirs == null) return;
                    int a = mine.Cost, b = theirs.Cost;
                    CostRules.AddModifier((Playable)mine, EffectOperator.SET, b);
                    CostRules.AddModifier((Playable)theirs, EffectOperator.SET, a);
                })
            }));
            // TSC_034 MINION 4/?/5 (Neutral, Murloc): Battlecry: draw 3 Murlocs
            cards.Add("TSC_034", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++) if (DrawWhere(game, controller, IsMurloc) == null) break;
                })
            }));
            // TSC_039 MINION 2/?/3 (Warlock, Murloc): Battlecry: put a 'Sunken Scavenger' on the bottom of your deck
            cards.Add("TSC_039", new CardDef(new Power { PowerTask = BottomTask("TSC_039t") }));
            // TSC_039t MINION 2/?/3 (Warlock, Murloc): Battlecry: give your other Murlocs +1/+1 wherever they are
            cards.Add("TSC_039t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    EnchantAll(game, "TSC_039te", source, controller.HandZone.Concat(controller.DeckZone).Concat(controller.BoardZone)
                        .Where(p => p.Id != source.Id && IsMurloc(p)).ToList()))
            }));
            cards.Add("TSC_039te", Stats(1, 1));
            // TSC_052 MINION 5/?/4 (Neutral, Naga): Battlecry: add a Nagaling to your hand; Discover a spell that costs (3) or less to teach it
            var tsc052 = Follow("TSC_052", (g, c, s, chosen, d) =>
            {
                // The Nagaling comes back by its id: a cloned game teaches its own.
                if (!g.IdEntityDic.TryGetValue(d[0], out var nagaling)) return;
                nagaling[GameTag.TAG_SCRIPT_DATA_NUM_1] = chosen.Card.AssetId;
                new MoveToSetaside(EntityType.TARGET).Process(g, c, s, chosen, new TaskStack());
            });
            cards.Add("TSC_052", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.HandZone.IsFull) return;
                    var nagaling = Entity.FromCard(controller, Cards.FromId("TSC_052t"));
                    Generic.AddHandPhase.Invoke(controller, nagaling);
                    var offers = Offer(game, HeroPool(source, controller, CardType.SPELL, c => c.Cost <= 3));
                    DiscoverToHand(game, controller, source, offers, tsc052, new[] { nagaling.Id });
                })
            }));
            // TSC_052t MINION 1/?/1 (Neutral, Naga): Battlecry: cast the spell it was taught
            cards.Add("TSC_052t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var spell = Cards.FromAssetId(source[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    if (spell != null) Recast(game, controller, spell, 0);
                })
            }));
            // TSC_054 MINION 4/?/3 (Mage, Mech): after you summon another Mech, deal 3 damage randomly split among all enemies
            cards.Add("TSC_054", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    Condition = new SelfCondition(IsMech),
                    SingleTask = Cust((game, controller, source, target) => SplitDamage(game, controller, source, 3))
                }
            }));
            // TSC_055 SPELL 3 (Mage): draw a Mech; reduce the Cost of the Mechs in your hand by (1)
            cards.Add("TSC_055", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    DrawWhere(game, controller, IsMech);
                    EnchantAll(game, "TSC_055e", source, controller.HandZone.Where(IsMech).ToList());
                })
            }));
            cards.Add("TSC_055e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) }));
            // TSC_056 SPELL 2 (Mage): choose a minion; when it dies, deal 3 damage to all other minions (TSC_056e's Deathrattle)
            cards.Add("TSC_056", new CardDef(MinionTarget, new Power { PowerTask = new AddEnchantmentTask("TSC_056e", EntityType.TARGET) }));
            cards.Add("TSC_056e", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var dying = (source as Enchantment)?.Target;
                    foreach (var m in game.Player1.BoardZone.Concat(game.Player2.BoardZone).Where(m => m.Id != dying?.Id).ToList()) Dmg(source, m, 3, false);
                })
            }));
            // TSC_057 MINION 5/?/4 (Demon Hunter): Rush. Deathrattle: put a 'Sunken Defector' on the bottom of your deck
            cards.Add("TSC_057", new CardDef(new Power { DeathrattleTask = BottomTask("TSC_057t") }));
            // TSC_057t MINION 5/?/4 (Demon Hunter, Naga): Charge. After this attacks, deal 5 damage to a random enemy minion
            cards.Add("TSC_057t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, LivingEnemyMinions(controller));
                        if (pick != null) Dmg(source, pick, 5, false);
                    })
                }
            }));
            // TSC_058 SPELL 2 (Demon Hunter): 2 damage; costs (0) if you played a Naga while holding this
            cards.Add("TSC_058", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => Dmg(source, target as ICharacter, 2)),
                Aura = new AdaptiveCostEffect(p => NagaWhileHolding(p) ? 2 : 0)
            }) { Configure = card => card.ConsumesHistory = true });
            // TSC_060 MINION 2/?/3 (Paladin, Beast): Battlecry: with a Holy spell in your hand, gain Taunt and Divine Shield
            cards.Add("TSC_060", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.HandZone.Any(IsHoly)),
                    ComplexTask.Create(ComplexTask.Taunt(EntityType.SOURCE), ComplexTask.DivineShield(EntityType.SOURCE)))
            }));
            // TSC_061 SPELL 10 (Paladin): give a minion +4/+4 and Divine Shield; costs (1) less for each Mana spent on Holy spells this game
            cards.Add("TSC_061", new CardDef(MinionTarget, new Power
            {
                PowerTask = new AddEnchantmentTask("TSC_061e", EntityType.TARGET),
                Aura = new AdaptiveCostEffect(p => ManaSpentOn(p.Controller, IsHolyCard9))
            }) { Configure = card => card.ConsumesHistory = true });
            cards.Add("TSC_061e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4), Effects.Health_N(4), new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1)) }));
            // TSC_064 MINION 5/?/7 (Neutral, Naga): Battlecry: with three spells cast while holding this, deal 3 damage to all enemies
            cards.Add("TSC_064", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!ThreeCasts((IPlayable)source)) return;
                    foreach (var e in LivingEnemies(controller)) Dmg(source, e, 3, false);
                })
            }) { Configure = HeldRule(ThreeCasts) });
            // TSC_067 MINION 4/?/4 (Neutral, Legendary): Battlecry: put 3 Colossal minions on the bottom of your deck
            cards.Add("TSC_067", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = ColossalPool(source);
                    for (int i = 0; i < 3 && pool.Length > 0; i++) AddToBottom(game, controller, source, PickOne(game, pool).Id);
                })
            }));
            // TSC_069 MINION 2/?/3 (Neutral, all types): Battlecry: choose a friendly minion; Discover a minion of the same type
            cards.Add("TSC_069", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion chosen)) return;
                    var races = chosen.Card.Races.ToArray();
                    if (races.Length == 0) return;
                    bool all = races.Contains(Race.ALL);
                    var pool = HeroPool(source, controller, CardType.MINION, c => c.Races.Any() && (all || c.Races.Contains(Race.ALL) || c.Races.Any(r => races.Contains(r))));
                    DiscoverToHand(game, controller, source, Offer(game, pool));
                })
            }));
            // TSC_071 MINION 4/?/4 (Hunter, Naga): Battlecry: with a spell cast while holding this, your next spell casts twice
            cards.Add("TSC_071", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (AnyCast((IPlayable)source)) RepeatRules.Grant(controller, (IPlayable)source, "TSC_071e2");
                })
            }) { Configure = HeldRule(AnyCast) });
            cards.Add("TSC_071e", new CardDef { Configure = card => card.Power = new Power() });
            cards.Add("TSC_071e2", new CardDef { Configure = card => card.Power = new Power() });
            // TSC_072 SPELL 3 (Hunter): draw a Naga and a spell
            cards.Add("TSC_072", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    DrawWhere(game, controller, IsNaga);
                    DrawWhere(game, controller, p => p is Spell);
                })
            }));
            // TSC_073 MINION 2/?/3 (Hunter, Naga, Legendary): after you cast a spell, deal damage equal to its Cost to the enemy hero
            cards.Add("TSC_073", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target != null && target.Cost > 0) Dmg(source, controller.Opponent.Hero, target.Cost, false);
                    })
                }
            }));
            // TSC_074 MINION 2/?/3 (Paladin, Legendary): after you cast a Holy spell on this, cast it again on another friendly minion
            cards.Add("TSC_074", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY_SPELL_CASTED_ON_THE_OWNER,
                    Condition = new SelfCondition(IsHoly),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var other = PickOne(game, controller.BoardZone.Where(m => m.Id != source.Id && !m.ToBeDestroyed && !m.Untouchable).ToList());
                        if (other != null && target != null) Recast(game, controller, target.Card, 0, other);
                    })
                }
            }));
            // TSC_079 SPELL 2 (Paladin): scan the bottom 5 cards of your deck; draw any Mechs found, then shuffle your deck
            cards.Add("TSC_079", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var scanned = controller.DeckZone.ToList();
                    scanned = scanned.Take(5).ToList();
                    foreach (var card in scanned.Where(IsMech).ToList()) Generic.Draw(controller, card);
                    controller.DeckZone.Shuffle();
                })
            }));
            // TSC_085 MINION 2/?/3 (Rogue, Pirate): after your hero attacks, draw a Pirate
            cards.Add("TSC_085", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsRace(Race.PIRATE))
                }
            }));
            // TSC_087 MINION 3/?/4 (Mage, Naga, Legendary): Battlecry: with three spells cast while holding this, add those spells back to your hand
            cards.Add("TSC_087", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var held = HeldCasts((IPlayable)source);
                    if (held.Count < 3) return;
                    foreach (var spell in held.Take(3)) AddCopyToHand(game, controller, spell);
                })
            }) { Configure = HeldRule(ThreeCasts) });
            // TSC_209 SPELL 8 (Priest): destroy all minions and all copies of them (wherever they are)
            cards.Add("TSC_209", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var minions = game.Player1.BoardZone.Concat(game.Player2.BoardZone).ToList();
                    var ids = new HashSet<int>(minions.Select(m => m.Card.Identity));
                    foreach (var p in new[] { game.Player1, game.Player2 })
                        foreach (var card in p.HandZone.Concat(p.DeckZone).Where(c => ids.Contains(c.Card.Identity)).ToList())
                        {
                            var zone = card.Zone;
                            if (!DrawReplacementRules.DestroyOffboard(card)) p.GraveyardZone.Add(zone.Remove(card));
                        }
                    foreach (var m in minions) m.Destroy();
                })
            }));
            // TSC_211 SPELL 1 (Priest): silence a friendly minion, then deal damage equal to its Attack randomly split among all enemy minions
            cards.Add("TSC_211", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion silenced)) return;
                    silenced.Silence();
                    int damage = silenced.AttackDamage;
                    for (int i = 0; i < damage; i++)
                    {
                        var pick = PickOne(game, LivingEnemyMinions(controller));
                        if (pick == null) return;
                        Dmg(source, pick, 1, false);
                    }
                })
            }));
            // TSC_212 MINION 3/?/3 (Priest, Naga): Battlecry: with three spells cast while holding this, draw 3 cards
            cards.Add("TSC_212", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!ThreeCasts((IPlayable)source)) return;
                    for (int i = 0; i < 3; i++) Generic.Draw(controller);
                })
            }) { Configure = HeldRule(ThreeCasts) });
            // TSC_213 MINION 2/?/3 (Priest, Naga): Battlecry: gain +1/+1 for each spell you've cast this turn (TSC_213e)
            cards.Add("TSC_213", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = game.HistoryFacts.Query.Casts().Count(f => f.ControllerId == controller.Id && f.Turn == game.Turn
                        && f.CasterKind == HistoryCastKind.Player && f.Outcome == HistoryCastOutcome.Completed);
                    if (n > 0) Enchant(game, "TSC_213e", source, source, n, n);
                })
            }));
            cards.Add("TSC_213e", ScriptStats);
            // TSC_215 SPELL 1 (Priest): give a minion +1/+2; with a Naga played while holding this, add a Serpent Wig to your hand
            cards.Add("TSC_215", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target != null) Enchant(game, "TSC_215e", source, target);
                    if (NagaWhileHolding((IPlayable)source)) AddCopyToHand(game, controller, source.Card);
                })
            }) { Configure = HeldRule(NagaWhileHolding) });
            cards.Add("TSC_215e", Stats(1, 2));
            // TSC_217 MINION 2/?/3 (Demon Hunter, Naga): Outcast: reduce the Cost of the left and right-most cards in your hand by (1)
            cards.Add("TSC_217", new CardDef(new Power
            {
                PowerTask = Outcast(Cust((game, controller, source, target) =>
                {
                    var hand = controller.HandZone.ToList();
                    if (hand.Count == 0) return;
                    Enchant(game, "TSC_217e", source, hand[0]);
                    if (hand.Count > 1) Enchant(game, "TSC_217e", source, hand[hand.Count - 1]);
                }))
            }));
            cards.Add("TSC_217e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) }));
            // TSC_218 MINION 1/?/4 (Demon Hunter, Naga, Legendary): Immune while attacking. After you cast a spell, attack the lowest Health enemy
            cards.Add("TSC_218", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Minion me) || me.Zone != controller.BoardZone || me.ToBeDestroyed) return;
                        var foes = LivingEnemies(controller);
                        if (foes.Count == 0) return;
                        int low = foes.Min(f => f.Health);
                        var pick = PickOne(game, foes.Where(f => f.Health == low).ToList());
                        if (pick != null) AttackWith(game, controller, me, pick);
                    })
                }
            }));
            // TSC_608 SPELL 3 (Demon Hunter): draw your two lowest Cost minions
            cards.Add("TSC_608", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { DrawLowestMinion(game, controller); DrawLowestMinion(game, controller); })
            }));
            // TSC_609 MINION 3/?/7 (Demon Hunter, Naga): Taunt. Battlecry: with three spells cast while holding this, summon two copies of this
            cards.Add("TSC_609", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!ThreeCasts((IPlayable)source)) return;
                    for (int i = 0; i < 2; i++) Summon(game, controller, source, source.Card.Id);
                })
            }) { Configure = HeldRule(ThreeCasts) });
            // TSC_610 MINION 4/?/4 (Demon Hunter, Beast): Battlecry: if your hero attacked this turn, deal 2 damage to all enemies
            cards.Add("TSC_610", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.Hero.NumAttacksThisTurn == 0) return;
                    foreach (var e in LivingEnemies(controller)) Dmg(source, e, 2, false);
                })
            }));
            // TSC_614 MINION 3/?/2 (Warlock, Murloc): Deathrattle: give all Murlocs in your hand +1/+1
            cards.Add("TSC_614", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                    EnchantAll(game, "TSC_614e", source, controller.HandZone.Where(IsMurloc).ToList()))
            }));
            cards.Add("TSC_614e", Stats(1, 1));
            // TSC_620 MINION 2/?/4 (Mage, Naga): after you play a Naga, refresh two Mana Crystals; then after you cast a spell, refresh two; and so on
            cards.Add("TSC_620", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target == null || target.Id == source.Id) return;
                        bool wantSpell = source[GameTag.TAG_SCRIPT_DATA_NUM_1] == 1;
                        if (wantSpell ? !(target is Spell) : !IsNaga(target)) return;
                        source[GameTag.TAG_SCRIPT_DATA_NUM_1] = wantSpell ? 0 : 1;
                        controller.UsedMana -= Math.Min(2, controller.UsedMana);
                    })
                }
            }));
            // TSC_630 MINION 5/?/7 (Shaman, Naga): Battlecry: cast a copy of a Fire, Frost and Nature spell in your hand (random targets)
            cards.Add("TSC_630", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var casts = new List<Card>();
                    foreach (Func<Card, bool> kind in new Func<Card, bool>[] { IsFireCard, IsFrost, IsNatureCard })
                    {
                        var pick = PickOne(game, controller.HandZone.Where(p => p is Spell && kind(p.Card)).ToList());
                        if (pick != null) casts.Add(pick.Card);
                    }
                    foreach (var spell in casts) Recast(game, controller, spell, 0);
                })
            }));
            // TSC_631 SPELL 1 (Shaman): add three 1/1 Piranha Swarmers to your hand
            cards.Add("TSC_631", new CardDef(new Power { PowerTask = new AddCardTo("TSC_638", EntityType.HAND, 3) }));
            // TSC_632 MINION 1/?/2 (Neutral, Mech): Divine Shield. Battlecry: give a random Mech in your hand +1/+1
            cards.Add("TSC_632", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.Where(IsMech).ToList());
                    if (pick != null) Enchant(game, "TSC_632e", source, pick);
                })
            }));
            cards.Add("TSC_632e", Stats(1, 1));
            // TSC_633 MINION 2/?/3 (Shaman, Murloc): at the end of your turn, add a 1/1 Piranha Swarmer to your hand
            cards.Add("TSC_633", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new AddCardTo("TSC_638", EntityType.HAND) }
            }));
            // TSC_635 MINION 3/?/3 (Shaman, Elemental, Legendary): Fire Spell Damage +2 (SpellDamageRules.SchoolBonus); your Nature spells cost (1) less; after you cast a Frost spell, gain 3 Armor
            cards.Add("TSC_635", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Condition = new SelfCondition(p => p is Spell && IsNatureCard(p.Card)) },
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsFrostSpell),
                    SingleTask = new ArmorTask(3)
                }
            }));
            cards.Add("TSC_635e", new CardDef());
            // TSC_638 MINION 1/?/1 (Neutral, Beast): Rush. After you summon a Piranha Swarmer, gain +1 Attack (TSC_638e); the t-rows are the same
            foreach (var id in new[] { "TSC_638", "TSC_638t", "TSC_638t2", "TSC_638t3", "TSC_638t4" })
                cards.Add(id, new CardDef(new Power
                {
                    Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                    {
                        TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                        Condition = new SelfCondition(me => me.Card.Id.StartsWith("TSC_638")),
                        SingleTask = new AddEnchantmentTask("TSC_638e", EntityType.SOURCE)
                    }
                }));
            cards.Add("TSC_638e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // TSC_640 MINION 3/?/3 (Neutral, Elemental): Battlecry and Deathrattle: summon a 1/1 Piranha Swarmer
            cards.Add("TSC_640", new CardDef(new Power
            {
                PowerTask = new SummonTask("TSC_638", SummonSide.RIGHT),
                DeathrattleTask = new SummonTask("TSC_638", SummonSide.DEATHRATTLE)
            }));
            // TSC_643 MINION 2/?/2 (Mage, Naga): Battlecry: with a spell cast while holding this, Discover a spell
            cards.Add("TSC_643", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!AnyCast((IPlayable)source)) return;
                    DiscoverToHand(game, controller, source, Offer(game, HeroPool(source, controller, CardType.SPELL, c => true)));
                })
            }) { Configure = HeldRule(AnyCast) });
            // TSC_644 MINION 4/?/3 (Paladin, Mech): Divine Shield. Battlecry: put a 'Sunken Mooncatcher' on the bottom of your deck
            cards.Add("TSC_644", new CardDef(new Power { PowerTask = BottomTask("TSC_644t") }));
            // TSC_644t MINION 4/?/3 (Paladin, Mech): Divine Shield. Battlecry: summon a copy of this
            cards.Add("TSC_644t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Summon(game, controller, source, "TSC_644t"))
            }));
            // TSC_645 MINION 5/?/6 (Neutral, Mech): Rush. Deathrattle: summon two random Mechs that cost (3) or less
            cards.Add("TSC_645", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.MECHANICAL) && c.Cost <= 3);
                    for (int i = 0; i < 2 && pool.Length > 0 && !controller.BoardZone.IsFull; i++)
                        Summon(game, controller, source, PickOne(game, pool).Id, SummonSide.DEATHRATTLE);
                })
            }));
            // TSC_646 MINION 2/?/3 (Neutral): Battlecry: if you control a Mech, summon two 2/1 Mechafish
            cards.Add("TSC_646", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!controller.BoardZone.Any(m => m.Id != source.Id && IsMech(m))) return;
                    for (int i = 0; i < 2; i++) Summon(game, controller, source, "TSC_646t");
                })
            }));
            cards.Add("TSC_646t", new CardDef());
            // TSC_648 MINION 3/?/5 (Shaman, Naga): Battlecry: summon a 3/3 Elemental for each spell school you've cast this game
            cards.Add("TSC_648", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int schools = CastSpells(game, controller).Select(c => c[GameTag.SPELL_SCHOOL]).Where(s => s > 0).Distinct().Count();
                    for (int i = 0; i < schools && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "TSC_648t");
                })
            }));
            cards.Add("TSC_648t", new CardDef());
        }
    }
}
