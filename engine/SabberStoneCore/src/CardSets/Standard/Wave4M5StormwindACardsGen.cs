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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M5: United in Stormwind, SW_001 to SW_113 (see <see cref="Wave4M5CardsGen"/>).</summary>
    public static class Wave4M5StormwindACardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // SW_001 WEAPON 2 (Mage): after you spend 5 Mana on spells, a spell in your hand costs (5) less (SW_001e2); lose 1 Durability.
            // The spent Mana is counted in script data 1 from the paid cost of the play.
            cards.Add("SW_001", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Weapon weapon) || target == null) return;
                        var play = game.HistoryFacts.Query.Plays().LastOrDefault(f => f.EntityId == target.Id && f.ControllerId == controller.Id);
                        if (play == null) return;
                        int spent = weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] + play.PaidCost;
                        while (spent >= 5)
                        {
                            spent -= 5;
                            var spell = PickOne(game, controller.HandZone.Where(p => p is Spell).ToList());
                            if (spell != null) Enchant(game, "SW_001e2", weapon, spell);
                            LoseDurability(game, controller, weapon);
                        }
                        weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] = spent;
                    })
                }
            }) { Configure = card => card.ConsumesHistory = true });
            cards.Add("SW_001e2", CostsLess(5));
            // SW_003 WEAPON 5 (Rogue): after you draw 4 cards, the cards in your hand cost (1) less (SW_003e); lose 1 Durability
            cards.Add("SW_003", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Weapon weapon)) return;
                        int drawn = weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] + 1;
                        if (drawn < 4) { weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] = drawn; return; }
                        weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] = 0;
                        foreach (var card in controller.HandZone.ToArray()) Enchant(game, "SW_003e", weapon, card);
                        LoseDurability(game, controller, weapon);
                    })
                }
            }));
            cards.Add("SW_003e", CostsLess(1));
            // SW_012 WEAPON 1 (Priest): after you cast a Shadow spell, 1 damage to all enemies; lose 1 Durability
            cards.Add("SW_012", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsShadow),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        new DamageTask(1, EntityType.ENEMIES).Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });
                        LoseDurability(game, controller, source);
                    })
                }
            }));
            // SW_021 MINION 6/6/? (Warrior): Deathrattle: summon a minion from your deck (EX1_... Recruit)
            cards.Add("SW_021", new CardDef(new Power { DeathrattleTask = new RecruitTask(1) }));
            // SW_023 SPELL 1 (Warrior, Tradeable): enemy minions attack a friendly minion
            cards.Add("SW_023", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim)) return;
                    foreach (var attacker in controller.Opponent.BoardZone.ToArray())
                    {
                        if (victim.ToBeDestroyed || victim.Health <= 0 || victim.Zone != controller.BoardZone) break;
                        if (attacker.ToBeDestroyed || attacker.Health <= 0 || attacker.Zone != controller.Opponent.BoardZone || attacker.Untouchable) continue;
                        game.TaskQueue.StartEvent();
                        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller.Opponent, attacker, victim, new TaskStack { Playables = new List<IPlayable>() });
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                    }
                })
            }));
            // SW_024 MINION 7/7/? (Warrior, Legendary): at the end of your turn, attack a random enemy minion; if it dies, +3/+3 (SW_024e)
            cards.Add("SW_024", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Minion lothar) || lothar.ToBeDestroyed) return;
                        var victim = PickOne(game, controller.Opponent.BoardZone.Where(m => !m.Untouchable && !m.ToBeDestroyed).ToList());
                        if (victim == null) return;
                        game.TaskQueue.StartEvent();
                        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, lothar, victim, new TaskStack { Playables = new List<IPlayable>() });
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                        if (victim.Zone?.Type != Zone.PLAY && lothar.Zone == controller.BoardZone) Enchant(game, "SW_024e", lothar, lothar);
                    })
                }
            }));
            cards.Add("SW_024e", PlusPlus(3));
            // SW_025 WEAPON 2 (Shaman): after your hero attacks, a Battlecry minion in your hand costs (1) less (SW_025e)
            cards.Add("SW_025", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var minion = PickOne(game, controller.HandZone.Where(p => p is Minion m && m.HasBattleCry).ToList());
                        if (minion != null) Enchant(game, "SW_025e", source, minion);
                    })
                }
            }));
            cards.Add("SW_025e", CostsLess(1));
            // SW_026 MINION 2/4/? (Shaman, Naga): after you play a card with Overload, summon a 2/3 Spirit Wolf with Taunt (EX1_tk11)
            cards.Add("SW_026", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.IsOverloadCard,
                    SingleTask = new SummonTask("EX1_tk11", SummonSide.RIGHT)
                }
            }));
            // SW_027 SPELL 1 (Warrior): 2 damage to a minion; 5 with a Pirate
            cards.Add("SW_027", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter victim)
                        Generic.DamageCharFunc((IPlayable)source, victim, controller.BoardZone.Any(m => m.IsRace(Race.PIRATE)) ? 5 : 2, true);
                })
            }));
            // SW_029 MINION 2/2/? (Warrior, Pirate): draw a Pirate
            cards.Add("SW_029", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DrawWhere(game, controller, p => p is Minion m && m.IsRace(Race.PIRATE)))
            }));
            // SW_032 MINION 4/4/? (Shaman, Elemental): the Elementals in your hand and deck cost (1) less (SW_032e)
            cards.Add("SW_032", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.Concat(controller.DeckZone).Where(x => x is Minion m && m.IsRace(Race.ELEMENTAL)).ToArray())
                        Enchant(game, "SW_032e", source, p);
                })
            }));
            cards.Add("SW_032e", CostsLess(1));
            // SW_034 SPELL 6 (Shaman): four random 5-Cost minions, made 2/2 (SW_034e)
            cards.Add("SW_034", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 4 && !controller.BoardZone.IsFull; i++)
                    {
                        var card = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 5));
                        if (card == null) return;
                        var minion = Summon(game, controller, source, card.Id, SummonSide.SPELL);
                        if (minion != null) Enchant(game, "SW_034e", source, minion);
                    }
                })
            }));
            cards.Add("SW_034e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(2)) }));
            // SW_035 SPELL 3 (Shaman, Nature): Discover a minion that costs (1) plus (1) for each Overload card you've played this game, summon it
            cards.Add("SW_035", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int cost = Math.Max(1, source[GameTag.TAG_SCRIPT_DATA_NUM_1]) + controller.PlayHistory.Count(e => e.SourceCard.HasOverload);
                    new DiscoverTask(CardType.MINION, CardClass.INVALID, (GameTag.COST, RelaSign.EQ, cost), ChoiceAction.SUMMON, null)
                        .Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            // SW_036 MINION 2/3/? (Neutral): at the end of your turn, a card in your hand costs (1) less (SW_036e), or 50% (1) more (SW_036e2)
            cards.Add("SW_036", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var card = PickOne(game, controller.HandZone.ToList());
                        if (card == null) return;
                        game.OnRandomHappened(true);
                        Enchant(game, game.Random.Next(2) == 0 ? "SW_036e" : "SW_036e2", source, card);
                    })
                }
            }));
            cards.Add("SW_036e", CostsLess(1));
            cards.Add("SW_036e2", new CardDef(new Power { Enchant = new Enchant(Effects.AddCost(1)) }));
            // SW_037 MINION 6/7/? (Demon Hunter, Demon, Taunt): costs (1) less for each card drawn this turn
            cards.Add("SW_037", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => p.Controller.NumCardsDrawnThisTurn) }));
            // SW_041 SPELL 1 (Demon Hunter, Fel): at the start of your next turn, draw a card and reduce its Cost by (1) (SW_041e2)
            cards.Add("SW_041", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    RemoveAfterTriggered = true,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var drawn = Generic.Draw(controller);
                        if (drawn != null && drawn.Zone == controller.HandZone) Enchant(game, "SW_041e2", source, drawn);
                    })
                }
            }));
            cards.Add("SW_041e2", CostsLess(1));
            // SW_042 MINION 4/4/? (Demon Hunter, Tradeable): Deathrattle: summon a Persistent Peddler from your deck
            cards.Add("SW_042", new CardDef(new Power { DeathrattleTask = new RecruitTask(1, new SelfCondition(p => p.Card.Id == "SW_042")) }));
            // SW_043 MINION 4/4/? (Demon Hunter, Demon): draw a Fel spell; it costs (2) less (SW_043e)
            cards.Add("SW_043", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, IsFel);
                    if (drawn != null) Enchant(game, "SW_043e", source, drawn);
                })
            }));
            cards.Add("SW_043e", CostsLess(2));
            // SW_044 MINION 7/8/? (Demon Hunter, Legendary): cast all the Fel spells you've played this game, at enemies if possible
            cards.Add("SW_044", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var entry in controller.PlayHistory.Where(e => SabberStoneCore.CardSets.Client.Sets.FelfireBlaze.IsFelCard(e.SourceCard)).ToArray())
                        Recast(game, controller, entry.SourceCard, entry.SubOption, null, true);
                })
            }));
            // SW_045 MINION 2/2/? (Neutral, Legendary): whenever you Trade, Discover a card from your deck to draw instead (TradeRules.ReplaceDraw)
            cards.Add("SW_045", new CardDef());
            var jaxonDiscover = DiscoverFromDeck(p => true, (game, player, source, chosen) => Generic.Draw(player, chosen));
            TradeRules.ReplaceDraw = (controller, traded) =>
            {
                var jaxon = controller.BoardZone.FirstOrDefault(m => m.Card.Id == "SW_045" && !m.IsSilenced);
                if (jaxon == null) return false;
                jaxonDiscover.Process(controller.Game, controller, jaxon, null, new TaskStack { Playables = new List<IPlayable>() });
                return controller.Choice != null;
            };
            // SW_048 WEAPON 1 (Paladin): after a friendly minion loses Divine Shield, the minions in your hand get +1/+1 (SW_048e); lose 1 Durability
            cards.Add("SW_048", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.LOSE_DIVINE_SHIELD)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var minion in controller.HandZone.Where(p => p is Minion).ToArray()) Enchant(game, "SW_048e", source, minion);
                        LoseDurability(game, controller, source);
                    })
                }
            }));
            cards.Add("SW_048e", PlusPlus(1));
            // SW_049 SPELL 1 (Paladin, Holy): Discover a Secret, weapon or Divine Shield minion
            cards.Add("SW_049", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c.IsSecret)
                        .Concat(PoolOf(source, CardType.WEAPON, CardClass.INVALID, c => true))
                        .Concat(PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.DivineShield));
                    DiscoverToHand(game, controller, source, Offer(game, pool));
                })
            }));
            // SW_050 MINION 3/2/? (Rogue, Legendary): the disguise (an appearance as another class) changes no rule; plays as a vanilla minion
            cards.Add("SW_050", new CardDef());
            // SW_056 MINION 3/4/? (Neutral): restore Health to your hero equal to your hand size
            cards.Add("SW_056", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    HealingRules.Heal((IPlayable)source, new ICharacter[] { controller.Hero }, controller.HandZone.Count))
            }));
            // SW_057 MINION 5/3/? (Neutral, Mech): can only attack if you have at least 8 cards in hand
            cards.Add("SW_057", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(new SelfCondition(me => me.Controller.HandZone.Count < 8), GameTag.CANT_ATTACK)
            }));
            // SW_060 MINION 2/2/? (Neutral): at the end of your turn, a Nature spell in your hand costs (1) less (SW_060t)
            cards.Add("SW_060", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var spell = PickOne(game, controller.HandZone.Where(IsNature).ToList());
                        if (spell != null) Enchant(game, "SW_060t", source, spell);
                    })
                }
            }));
            cards.Add("SW_060t", CostsLess(1));
            // SW_064 MINION 3/3/? (Neutral): choose a friendly Beast; shuffle three 3/3 copies of it into your deck (SW_064e)
            cards.Add("SW_064", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.BEAST } }, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target == null) return;
                    for (int i = 0; i < 3; i++)
                    {
                        var copy = Entity.FromCard(controller, target.Card);
                        if (!Generic.ShuffleIntoDeck(controller, source, copy)) break;
                        Enchant(game, "SW_064e", source, copy);
                    }
                })
            }));
            cards.Add("SW_064e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(3)) }));
            // SW_065 MINION 1/2/? (Neutral): Discover a spell that didn't start in your deck
            cards.Add("SW_065", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var inDeck = new HashSet<string>(controller.DeckCards.Select(c => c.Id));
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, CardClass.INVALID, c => !inDeck.Contains(c.Id))));
                })
            }));
            // SW_069 MINION 2/3/? (Neutral, Mech... Deathrattle): at the end of your turn, store a card from your deck (SW_069e keeps it);
            // Deathrattle: the stored cards go to your hand (each SW_069e has the Deathrattle)
            cards.Add("SW_069", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, controller.DeckZone.ToList());
                        if (pick == null) return;
                        var card = pick.Card;
                        Generic.RemoveFromZone(controller, pick);
                        Enchant(game, "SW_069e", source, source, card.AssetId);
                    })
                }
            }));
            cards.Add("SW_069e", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var card = target is Enchantment e ? Cards.FromAssetId(e.ScriptTag1) : null;
                    if (card != null && !controller.HandZone.IsFull) Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, card));
                })
            }));
            // SW_070 MINION 3/2/? (Neutral): Battlecry: a Coin to your hand; Deathrattle: one to your opponent's
            cards.Add("SW_070", new CardDef(new Power
            {
                PowerTask = new AddCardTo("GAME_005", EntityType.HAND),
                DeathrattleTask = new AddCardTo("GAME_005", EntityType.OP_HAND)
            }));
            // SW_073 MINION 3/4/? (Neutral): whenever your opponent casts a spell, a random spell with the same Cost to your hand
            cards.Add("SW_073", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.CAST_SPELL)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target == null) return;
                        int cost = target.Card.Cost;
                        AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c.Cost == cost));
                    })
                }
            }));
            // SW_074 MINION 2/3/? (Neutral): a Golden copy of a random card in your hand
            cards.Add("SW_074", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.ToList());
                    if (pick == null || controller.HandZone.IsFull) return;
                    var copy = Generic.Copy(controller, source, pick, Zone.HAND);
                    if (copy != null) copy[GameTag.PREMIUM] = 1;
                })
            }));
            // SW_075 MINION 1/1/? (Neutral, Beast): Deathrattle: if 10 Elwynn Boars died this game, equip a 15/3 Sword of a Thousand Truths
            cards.Add("SW_075", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int dead = game.HistoryFacts.Query.Deaths().Count(f => f.ControllerId == controller.Id && f.DefinitionKnown && f.Definition.ReadDefinition().Id == "SW_075");
                    if (dead >= 10) new WeaponTask("SW_075t").Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });
                })
            }) { Configure = card => card.ConsumesHistory = true });
            // SW_075t WEAPON 10 (Neutral, Legendary): after your hero attacks, destroy your opponent's Mana Crystals
            cards.Add("SW_075t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                        Generic.ChangeManaCrystal.Invoke(controller.Opponent, -controller.Opponent.BaseMana, false))
                }
            }));
            // SW_076 MINION 4/6/? (Neutral, Taunt): two 0/5 Castle Walls with Taunt
            cards.Add("SW_076", new CardDef(new Power { PowerTask = new SummonTask("SW_076t", 2, SummonSide.RIGHT) }));
            cards.Add("SW_076t", new CardDef());
            // SW_077 MINION 5/2/? (Neutral): starts Dormant; after you play 3 cards, awakens (SW_077e counts, as the Dormant listener)
            cards.Add("SW_077", new CardDef { Configure = card => card.Dormant = new DormantDefinition(null, "SW_077e", whileDormantId: "SW_077e") });
            cards.Add("SW_077e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || !(e.Target is Minion sleeper) || !sleeper.IsDormant || target == null || target.Id == sleeper.Id) return;
                        e[GameTag.TAG_SCRIPT_DATA_NUM_2]++;
                        if (e[GameTag.TAG_SCRIPT_DATA_NUM_2] >= 3) DormantRules.Awaken(sleeper);
                    })
                }
            }));
            // SW_078 MINION 6/6/? (Neutral, Legendary): the minions in your deck become random Dragons that keep their stats and Cost (SW_078e, SW_078e2)
            cards.Add("SW_078", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var minion in controller.DeckZone.Where(p => p is Minion).Cast<Minion>().ToArray())
                    {
                        var dragon = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.DRAGON)));
                        if (dragon == null) return;
                        int attack = minion.Card.ATK, health = minion.Card.Health, cost = minion.Cost;
                        var changed = Generic.ChangeEntityBlock(controller, minion, dragon, true);
                        if (changed == null) continue;
                        Enchant(game, "SW_078e", source, changed, attack, health);
                        Enchant(game, "SW_078e2", source, changed, cost);
                    }
                })
            }));
            cards.Add("SW_078e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0), Effects.SetMaxHealth(0)) { UseScriptTag = true } }));
            cards.Add("SW_078e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } }));
            // SW_080 MINION 4/6/? (Neutral, Legendary): at the start and end of each player's turn, draw a card
            cards.Add("SW_080", new CardDef(new Power
            {
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.TURN_START) { EitherTurn = true, SingleTask = new DrawTask() },
                    new Trigger(TriggerType.TURN_END) { EitherTurn = true, SingleTask = new DrawTask() })
            }));
            // SW_081 MINION 7/8/? (Neutral, Legendary): draw a Rush minion to gain Rush; repeat for Taunt and Divine Shield
            cards.Add("SW_081", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion varian)) return;
                    if (DrawWhere(game, controller, p => p is Minion m && m.Card.Rush) != null) varian.IsRush = true;
                    if (DrawWhere(game, controller, p => p is Minion m && m.Card.Taunt) != null) varian.HasTaunt = true;
                    if (DrawWhere(game, controller, p => p is Minion m && m.Card.DivineShield) != null) varian.HasDivineShield = true;
                })
            }));
            // SW_084 MINION 2/2/? (Warlock, Demon): whenever this attacks, 2 damage to your hero
            cards.Add("SW_084", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK) { TriggerSource = TriggerSource.SELF, SingleTask = new DamageTask(2, EntityType.HERO) }
            }));
            // SW_085 SPELL 4 (Warlock, Fel): a Fiend with Taunt and stats equal to your hand size
            cards.Add("SW_085", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int size = controller.HandZone.Count;
                    var fiend = Summon(game, controller, source, "SW_085t", SummonSide.SPELL);
                    if (fiend != null) { fiend.AttackDamage = size; fiend.BaseHealth = size; }
                })
            }));
            cards.Add("SW_085t", new CardDef());
            // SW_087 SPELL 3 (Warlock): +1/+1 (SW_087e); when it dies, an endless Dreadsteed: SW_087t's Deathrattle sets SW_087e2 on you,
            // which summons it at the end of the turn
            cards.Add("SW_087", new CardDef(MinionTarget, new Power { PowerTask = new AddEnchantmentTask("SW_087e", EntityType.TARGET) }));
            cards.Add("SW_087e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(1)),
                DeathrattleTask = new SummonTask("SW_087t", SummonSide.DEATHRATTLE)
            }));
            cards.Add("SW_087t", new CardDef(new Power { DeathrattleTask = new AddEnchantmentTask("SW_087e2", EntityType.CONTROLLER) }));
            cards.Add("SW_087e2", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        (source as Enchantment)?.Remove();
                        Summon(game, controller, source, "SW_087t", SummonSide.SPELL);
                    })
                }
            }));
            // SW_089 MINION 3/6/? (Warlock): damage equal to your hand size to all other minions
            cards.Add("SW_089", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int size = controller.HandZone.Count;
                    foreach (var minion in controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => m.Id != source.Id).ToArray())
                        Generic.DamageCharFunc((IPlayable)source, minion, size, false);
                })
            }));
            // SW_092 MINION 8/6/? (Warlock, Demon, Legendary): costs (1) if your hand is full
            cards.Add("SW_092", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => p.Controller.HandZone.IsFull ? p.Card.Cost - 1 : 0) }));
            // SW_095 SPELL 1 (Shaman): draw an Overload card
            cards.Add("SW_095", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DrawWhere(game, controller, p => p.Card.HasOverload))
            }));
            // SW_097 MINION 3/4/? (Warrior, Mech): after this takes damage, shuffle two Golem Parts into your deck (SW_097t casts when drawn:
            // a 2/1 Damaged Golem)
            cards.Add("SW_097", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE) { TriggerSource = TriggerSource.SELF, SingleTask = new AddCardTo("SW_097t", EntityType.DECK, 2) }
            }));
            var golem = Cust((game, controller, source, target) => Summon(game, controller, source, "skele21", SummonSide.SPELL));
            cards.Add("SW_097t", new CardDef(new Power { TopdeckTask = golem, PowerTask = golem }));
            // SW_109 MINION 4/7/? (Mage): cast the highest Cost spell from your hand
            cards.Add("SW_109", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var spells = controller.HandZone.Where(p => p is Spell).ToList();
                    if (spells.Count == 0) return;
                    int top = spells.Max(p => p.Cost);
                    var pick = PickOne(game, spells.Where(p => p.Cost == top).ToList());
                    var card = pick.Card;
                    Generic.RemoveFromZone(controller, pick);
                    Recast(game, controller, card, 0);
                })
            }));
            // SW_110 SPELL 2 (Mage, Fire): damage equal to script data 1 (2); shuffle an Ignite into your deck that deals one more
            cards.Add("SW_110", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int damage = Math.Max(1, source[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    if (target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, damage, true);
                    var next = Entity.FromCard(controller, source.Card);
                    next[GameTag.TAG_SCRIPT_DATA_NUM_1] = damage + 1;
                    Generic.ShuffleIntoDeck(controller, source, next);
                })
            }));
            // SW_111 MINION 4/5/? (Mage, Elemental): after you cast a Fire spell, draw a spell
            cards.Add("SW_111", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsFire),
                    SingleTask = Cust((game, controller, source, target) => DrawWhere(game, controller, p => p is Spell))
                }
            }));
            // SW_112 MINION 2/2/? (Mage): your next Fire spell has Spell Damage +2 (SW_112e, on you, gives the spell its own Spell Damage)
            cards.Add("SW_112", new CardDef(new Power { PowerTask = new AddEnchantmentTask("SW_112e", EntityType.CONTROLLER) }));
            cards.Add("SW_112e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsFire),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target is Spell spell) spell[GameTag.SPELLPOWER] += 2;
                        (source as Enchantment)?.Remove();
                    })
                }
            }));
            // SW_113 MINION 6/8/? (Mage, Legendary): with a Fire spell cast on each of your last three turns, cast 3 Fireballs at random enemies
            cards.Add("SW_113", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var query = game.HistoryFacts.Query;
                    var myTurns = query.Events<TurnStartedFact>().Where(f => f.ControllerId == controller.Id).Select(f => f.Turn).ToList();
                    if (myTurns.Count < 3) return;
                    var fireTurns = new HashSet<int>(query.Casts().Where(f => f.ControllerId == controller.Id && f.DefinitionKnown && IsFireCard(f.Definition.ReadDefinition())).Select(f => f.Turn));
                    if (!myTurns.Skip(myTurns.Count - 3).All(fireTurns.Contains)) return;
                    for (int i = 0; i < 3; i++) Recast(game, controller, Cards.FromId("CS2_029"), 0, null, true);
                })
            }) { Configure = card => card.ConsumesHistory = true });
        }
    }
}
