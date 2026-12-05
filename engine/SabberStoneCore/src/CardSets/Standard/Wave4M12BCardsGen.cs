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
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M12, part B: the spells, weapons and Locations of Festival of Legends (ETC_).</summary>
    public static class Wave4M12BCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Spells(cards);
            Harmonic(cards);
            Weapons(cards);
            Locations(cards);
        }

        // OG_123's TURN_START trigger in hand, as LOOT_080's ChangeEntityTask into the other form (Wave 2's Harmonic Mood)
        private static Trigger SwapsTo(string otherId) => new Trigger(TriggerType.TURN_START)
        {
            TriggerActivation = TriggerActivation.HAND,
            SingleTask = new ChangeEntityTask(otherId)
        };

        private static Minion SummonStats(Game game, Controller controller, IEntity source, string id, int attack, int health)
        {
            var minion = Summon(game, controller, source, id, SummonSide.SPELL);
            if (minion != null) { minion[GameTag.ATK] = attack; minion[GameTag.HEALTH] = health; }
            return minion;
        }

        private static void AllMinionsDamage(Game game, Controller controller, IEntity source, int amount)
        {
            foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray()) Generic.DamageCharFunc((IPlayable)source, m, amount, true);
        }

        private static void Spells(Dictionary<string, CardDef> cards)
        {
            // ETC_069 SPELL 2 (Warlock): take Fatigue damage, deal that much damage to all enemies
            cards.Add("ETC_069", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int damage = TakeFatigue(game, controller);
                    foreach (var enemy in EnemyCharacters(controller).ToArray())
                        if (game.State != State.COMPLETE) Generic.DamageCharFunc((IPlayable)source, enemy, damage, false);
                })
            }));
            // ETC_074 SPELL 1 (Rogue): discover a copy of a card your opponent played this game
            cards.Add("ETC_074", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, controller.Opponent.PlayHistory.Where(e => e.SourceCard != null).Select(e => e.SourceCard))))
            }));
            // ETC_076 SPELL 1 (Rogue): return a friendly minion to your hand; summon a Breakdancer (ETC_076t, Rush) with its stats
            cards.Add("ETC_076", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    int attack = m.AttackDamage, health = m.Health;
                    Generic.ReturnToHandBlock.Invoke(controller, m);
                    SummonStats(game, controller, source, "ETC_076t", attack, health);
                })
            }));
            cards.Add("ETC_076t", new CardDef());
            // ETC_079 SPELL 3 (Rogue, Legendary): return all friendly minions to your hand; they cost (1) this turn (ETC_079e)
            cards.Add("ETC_079", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.ToArray())
                    {
                        Generic.ReturnToHandBlock.Invoke(controller, m);
                        if (m.Zone == controller.HandZone) Enchant(game, "ETC_079e", source, m);
                    }
                })
            }));
            cards.Add("ETC_079e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) { IsOneTurnEffect = true } }));
            // ETC_082 SPELL 6 (Warlock): deal 3 damage to a character; if it dies, summon a Demon from your deck
            cards.Add("ETC_082", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter victim)) return;
                    Generic.DamageCharFunc((IPlayable)source, victim, 3, true);
                    if (victim.Health > 0 && !victim.ToBeDestroyed) return;
                    var demon = PickOne(game, DeckMinions(controller).Where(p => p.Card.IsRace(Race.DEMON)).ToList());
                    if (demon != null) SummonFromDeck(game, controller, source, demon, SummonSide.SPELL);
                })
            }));
            // ETC_200 SPELL 3 (Demon Hunter): draw two Rush minions; they cost (1) less (ETC_200e)
            cards.Add("ETC_200", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var drawn = DrawWhere(game, controller, p => p is Minion && p.Card.Rush);
                        if (drawn != null) Enchant(game, "ETC_200e", source, drawn);
                    }
                })
            }));
            cards.Add("ETC_200e", CostsLess(1));
            // ETC_201 SPELL 1 (Hunter): give a minion +1/+1 (ETC_201e); a copy with one fewer Banana (ETC_201t, ETC_201t2) goes to your hand
            cards.Add("ETC_201", Bananas("ETC_201t"));
            cards.Add("ETC_201t", Bananas("ETC_201t2"));
            cards.Add("ETC_201t2", Bananas(null));
            cards.Add("ETC_201e", PlusPlus(1));
            // ETC_208 SPELL 8 (Hunter, Legendary, Tradeable): resurrect all friendly Beasts that cost (5) or more
            cards.Add("ETC_208", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var dead = controller.GraveyardZone.Where(p => p.ToBeDestroyed && p.Card.Type == CardType.MINION && !ShrineRules.IsCorpse(p)
                        && p.Card.IsRace(Race.BEAST) && p.Card.Cost >= 5).ToList();
                    foreach (var beast in dead)
                        if (!controller.BoardZone.IsFull) Summon(game, controller, source, beast.Card.Id, SummonSide.SPELL);
                })
            }));
            // ETC_305 SPELL 3 (Priest): give a minion -5/-5 (ETC_305e); if it has 0 Attack, destroy it
            cards.Add("ETC_305", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Enchant(game, "ETC_305e", source, m);
                    if (!m.ToBeDestroyed && m.AttackDamage == 0) m.Destroy();
                })
            }));
            cards.Add("ETC_305e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(-5), Effects.Health_N(-5)) }));
            // ETC_320 SPELL 2 (Paladin, Tradeable): convert a friendly Divine Shield minion into a 5/5 Elemental (ETC_320t)
            cards.Add("ETC_320", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = new TransformTask("ETC_320t", EntityType.TARGET)
            }) { Configure = card => card.SourceTargetingPredicate = (_, target) => target is Minion m && m.HasDivineShield });
            cards.Add("ETC_320t", new CardDef());
            // ETC_330 SPELL 3 (Paladin, Legendary): give your hero Divine Shield; for the rest of the game, casting a Holy spell refreshes it (ETC_330e1)
            cards.Add("ETC_330", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    controller.Hero.HasDivineShield = true;
                    Enchant(game, "ETC_330e1", source, controller);
                })
            }));
            cards.Add("ETC_330e1", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(sender => IsHoly(sender)),
                    SingleTask = Cust((game, controller, source, target) => controller.Hero.HasDivineShield = true)
                }
            }));
            // ETC_335 SPELL 3 (Priest, Legendary): your first spell each turn costs (2) less (ETC_335e); lasts until you don't play a spell on your turn
            cards.Add("ETC_335", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Enchant(game, "ETC_335e", source, controller))
            }));
            cards.Add("ETC_335e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
                {
                    Restless = true,
                    Condition = new SelfCondition(me => me is Spell && !me.Controller.CardsPlayedThisTurn.Any(c => c.Type == CardType.SPELL))
                },
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    Condition = new SelfCondition(me => !me.Controller.CardsPlayedThisTurn.Any(c => c.Type == CardType.SPELL)),
                    SingleTask = Cust((game, controller, source, target) => { if (source is Enchantment e) e.Remove(); })
                }
            }));
            // ETC_411 SPELL 2 (Demon Hunter): summon two 1/1 Illidari with Rush (BT_036t); Outcast: summon one more
            cards.Add("ETC_411", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    Cust((game, controller, source, target) =>
                    {
                        for (int i = 0; i < 2; i++) Summon(game, controller, source, "BT_036t", SummonSide.SPELL);
                    }),
                    Outcast(Cust((game, controller, source, target) => Summon(game, controller, source, "BT_036t", SummonSide.SPELL))))
            }));
            // ETC_356 SPELL 5 (Shaman, Lifesteal): deal 6 damage to a minion; costs (3) less while you're Overloaded
            cards.Add("ETC_356", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, 6, true);
                }),
                Aura = new AdaptiveCostEffect(p => p.Controller.OverloadLocked > 0 ? 3 : 0)
            }));
            // ETC_362 SPELL 5 (Shaman, Legendary): transform a minion into Ragnaros the Firelord (EX1_298); Overload from the row
            cards.Add("ETC_362", new CardDef(MinionTarget, new Power { PowerTask = new TransformTask("EX1_298", EntityType.TARGET) }));
            // ETC_367 SPELL 0 (Shaman): this turn, each time you play a minion, add a random Shaman spell to your hand (ETC_367e)
            cards.Add("ETC_367", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => TurnEffect(game, source, controller, "ETC_367e"))
            }));
            cards.Add("ETC_367e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                        AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, CardClass.SHAMAN, c => true)))
                }
            }));
            // ETC_370 SPELL 7 (Shaman): summon a random 6, 5, 4 and 3-Cost minion; Overload from the row
            cards.Add("ETC_370", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (int cost in new[] { 6, 5, 4, 3 })
                    {
                        var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost));
                        if (pick != null && !controller.BoardZone.IsFull) Summon(game, controller, source, pick.Id, SummonSide.SPELL);
                    }
                })
            }));
            // ETC_372 SPELL 2 (Warrior): draw a card; repeat for each minion of a different type you control
            cards.Add("ETC_372", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int draws = 1 + DifferentTypes(controller.BoardZone.Cast<IPlayable>());
                    for (int i = 0; i < draws && game.State != State.COMPLETE; i++) Generic.Draw(controller);
                })
            }));
            // ETC_384 SPELL 4 (Druid): draw 2 cards; costs (1) less for each Attack your hero has
            cards.Add("ETC_384", new CardDef(new Power
            {
                PowerTask = new DrawTask(2),
                Aura = new AdaptiveCostEffect(p => p.Controller.Hero.AttackDamage)
            }));
            // ETC_413 SPELL 4 (Demon Hunter, Legendary): give your hero +2 Attack (ETC_413e) and Immune (ETC_413e2) this turn, then attack each enemy minion
            cards.Add("ETC_413", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var hero = controller.Hero;
                    TurnEffect(game, source, hero, "ETC_413e");
                    TurnEffect(game, source, hero, "ETC_413e2");
                    foreach (var victim in controller.Opponent.BoardZone.ToArray())
                    {
                        if (victim.ToBeDestroyed || victim.Zone?.Type != Zone.PLAY || game.State == State.COMPLETE || hero.Health <= 0) continue;
                        game.TaskQueue.StartEvent();
                        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, hero, victim, new TaskStack { Playables = new List<IPlayable>() });
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                    }
                })
            }));
            cards.Add("ETC_413e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } }));
            cards.Add("ETC_413e2", new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } }));
            // ETC_417 SPELL 5 (Warrior, Legendary): give all minions in your deck Attack and Health equal to their Cost (ETC_417e, script stats)
            cards.Add("ETC_417", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var minion in DeckMinions(controller)) Enchant(game, "ETC_417e", source, minion, minion.Cost, minion.Cost);
                })
            }));
            cards.Add("ETC_417e", Stats);
            // ETC_528 SPELL 3 (Mage): shoot 2 beams at random enemies that each deal 2 damage; each Lightshow you played before adds a beam
            cards.Add("ETC_528", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int beams = 2 + controller.PlayHistory.Count(e => e.SourceCard != null && e.SourceCard.Id == "ETC_528" && e.SourceId != source.Id);
                    for (int i = 0; i < beams && game.State != State.COMPLETE; i++) DamageRandomEnemy(game, controller, source, 2, true);
                })
            }));
            // ETC_532 SPELL 2 (Mage): discover a copy of another spell you've cast this game
            cards.Add("ETC_532", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, CastSpells(game, controller).Where(c => c.Id != "ETC_532"))))
            }));
            // ETC_535 SPELL 1 (Mage): add a random 1, 2 and 3-Cost Elemental to your hand
            cards.Add("ETC_535", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (int cost in new[] { 1, 2, 3 })
                        AddRandomToHand(game, controller, source, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost && c.IsRace(Race.ELEMENTAL)));
                })
            }));
            // ETC_838 SPELL 5 (Hunter): summon the highest Cost Beast from your hand; it goes Dormant for 2 turns (ETC_838e2)
            cards.Add("ETC_838", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var beasts = controller.HandZone.Where(p => p is Minion && p.Card.IsRace(Race.BEAST)).ToList();
                    if (beasts.Count == 0 || controller.BoardZone.IsFull) return;
                    int top = beasts.Max(p => p.Cost);
                    var pick = PickOne(game, beasts.Where(p => p.Cost == top).ToList());
                    Generic.RemoveFromZone(controller, pick);
                    var minion = Summon(game, controller, source, pick.Card.Id, SummonSide.SPELL);
                    if (minion != null) DormantRules.Make(minion, 2, "ETC_838e2", source);
                })
            }));
            cards.Add("ETC_838e2", new CardDef() { Configure = card => card.Power = new Power() });
        }

        // The Banana spells: +1/+1 to a minion, then the card with one Banana fewer returns to your hand
        private static CardDef Bananas(string next) => new CardDef(MinionTarget, new Power
        {
            PowerTask = Cust((game, controller, source, target) =>
            {
                if (target is Minion m) Enchant(game, "ETC_201e", source, m);
                if (next != null) AddCardToHand(controller, Cards.FromId(next));
            })
        });

        private static void Harmonic(Dictionary<string, CardDef> cards)
        {
            // ETC_314 SPELL 6 (Priest): 3 damage to all minions, summon a 6/6 Popstar (ETC_314t2); swaps each turn into ETC_314t
            cards.Add("ETC_314", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    AllMinionsDamage(game, controller, source, 3);
                    SummonStats(game, controller, source, "ETC_314t2", 6, 6);
                }),
                Trigger = SwapsTo("ETC_314t")
            }));
            // ETC_314t SPELL 6: 6 damage to all minions, summon a 3/3 Popstar; swaps back
            cards.Add("ETC_314t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    AllMinionsDamage(game, controller, source, 6);
                    SummonStats(game, controller, source, "ETC_314t2", 3, 3);
                }),
                Trigger = SwapsTo("ETC_314")
            }));
            cards.Add("ETC_314t2", new CardDef());
            // ETC_427 SPELL 3 (Death Knight): give 4 random minions in your hand +2/+2 (ETC_427e); swaps each turn into ETC_427t
            cards.Add("ETC_427", new CardDef(new Power
            {
                PowerTask = GiveHand(4, "ETC_427e"),
                Trigger = SwapsTo("ETC_427t")
            }));
            // ETC_427t SPELL 3: give 2 random minions in your hand +4/+4 (ETC_427e2); swaps back
            cards.Add("ETC_427t", new CardDef(new Power
            {
                PowerTask = GiveHand(2, "ETC_427e2"),
                Trigger = SwapsTo("ETC_427")
            }));
            cards.Add("ETC_427e", PlusPlus(2));
            cards.Add("ETC_427e2", PlusPlus(4));
            // ETC_506 SPELL 5 (Paladin): discover a 5-Cost minion and summon it with +1/+1 (ETC_506e); swaps each turn into ETC_506t
            cards.Add("ETC_506", new CardDef(new Power { PowerTask = DiscoverSummon(5, "ETC_506e"), Trigger = SwapsTo("ETC_506t") }));
            // ETC_506t SPELL 5: discover a 1-Cost minion and summon it with +5/+5 (ETC_506te); swaps back
            cards.Add("ETC_506t", new CardDef(new Power { PowerTask = DiscoverSummon(1, "ETC_506te"), Trigger = SwapsTo("ETC_506") }));
            cards.Add("ETC_506e", PlusPlus(1));
            cards.Add("ETC_506te", PlusPlus(5));
        }

        private static ISimpleTask GiveHand(int count, string enchantmentId) => Cust((game, controller, source, target) =>
        {
            var minions = controller.HandZone.Where(p => p is Minion).ToList();
            for (int i = 0; i < count && minions.Count > 0; i++)
            {
                var pick = PickOne(game, minions);
                minions.Remove(pick);
                Enchant(game, enchantmentId, source, pick);
            }
        });

        private static ISimpleTask DiscoverSummon(int cost, string enchantmentId)
        {
            var follow = Follow("discover-summon/" + enchantmentId, (g, c, s, chosen, d) => Enchant(g, enchantmentId, s, chosen));
            return Cust((game, controller, source, target) =>
            {
                var offers = Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost));
                if (offers.Length == 0) return;
                Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers, FollowUp(follow));
            });
        }

        private static void Weapons(Dictionary<string, CardDef> cards)
        {
            // ETC_084 WEAPON 1 (Warlock): whenever your hero would take damage on your turn, restore 2 Health instead; lose 1 Durability
            cards.Add("ETC_084", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PREDAMAGE)
                {
                    TriggerSource = TriggerSource.HERO,
                    FastExecution = true,
                    Condition = new SelfCondition(me => me.Controller == me.Game.CurrentPlayer && me.Game.CurrentEventData != null && me.Game.CurrentEventData.EventNumber > 0),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        game.CurrentEventData.EventNumber = 0;
                        controller.Hero.TakeHeal((IPlayable)source, 2);
                        LoseDurability(game, controller, source);
                    })
                }
            }));
            // ETC_312 WEAPON 1 (Priest): your Hero Power costs (0); after you use it, lose 1 Durability (ETC_312e names the discount)
            cards.Add("ETC_312", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0)),
                Trigger = new Trigger(TriggerType.INSPIRE)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) => LoseDurability(game, controller, source))
                }
            }));
            cards.Add("ETC_312e", new CardDef());
            // ETC_317 WEAPON 3/2 (Paladin): Deathrattle: give a random friendly minion +@/+@ (minions you played while equipped; ETC_317e, script stats)
            cards.Add("ETC_317", new CardDef(new Power
            {
                Trigger = Improves(TriggerType.AFTER_PLAY_MINION),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.BoardZone.Where(m => !m.ToBeDestroyed).ToList());
                    int n = Count(source);
                    if (pick != null) Enchant(game, "ETC_317e", source, pick, n, n);
                })
            }));
            cards.Add("ETC_317e", Stats);
            cards.Add("ETC_387bt", new CardDef());
            // ETC_388 WEAPON 4/2 (Druid): Deathrattle: summon @ 5/5 Ancients (ETC_387bt); cards that cost (5) or more played while equipped improve it
            cards.Add("ETC_388", new CardDef(new Power
            {
                Trigger = Improves(TriggerType.AFTER_PLAY_CARD, (sender, game) => sender.Card.Cost >= 5),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < Count(source) && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "ETC_387bt", SummonSide.DEATHRATTLE);
                })
            }));
            // ETC_405 WEAPON 4/2 (Demon Hunter): Deathrattle: draw @ cards; Outcast cards played while equipped improve it
            cards.Add("ETC_405", new CardDef(new Power
            {
                Trigger = Improves(TriggerType.AFTER_PLAY_CARD, (sender, game) => sender.Card[GameTag.OUTCAST] == 1),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < Count(source) && game.State != State.COMPLETE; i++) Generic.Draw(controller);
                })
            }));
            // ETC_423 WEAPON 3/2 (Death Knight): Deathrattle: summon a @/@ Lifesteal Undead (ETC_423t); each change of your hero's Health on your turn while equipped improves it
            cards.Add("ETC_423", new CardDef(new Power
            {
                Trigger = new MultiTrigger(
                    Improves(TriggerType.TAKE_DAMAGE, (sender, game) => sender.Controller == game.CurrentPlayer && game.CurrentEventData?.EventNumber > 0, TriggerSource.HERO),
                    Improves(TriggerType.HEAL, (sender, game) => sender.Controller == game.CurrentPlayer && game.CurrentEventData?.EventNumber > 0, TriggerSource.HERO)),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int n = Count(source);
                    var undead = Summon(game, controller, source, "ETC_423t", SummonSide.DEATHRATTLE);
                    if (undead != null) { undead[GameTag.ATK] = n; undead[GameTag.HEALTH] = n; }
                })
            }));
            cards.Add("ETC_423t", new CardDef());
            // ETC_518 WEAPON 3/2 (Rogue): Deathrattle: refresh @ Mana Crystals; Combo cards played while equipped improve it
            cards.Add("ETC_518", new CardDef(new Power
            {
                Trigger = Improves(TriggerType.AFTER_PLAY_CARD, (sender, game) => sender.Card.Combo),
                DeathrattleTask = Cust((game, controller, source, target) => controller.UsedMana = Math.Max(0, controller.UsedMana - Count(source)))
            }));
            // ETC_520 WEAPON 3/2 (Warrior): Deathrattle: deal @ damage to all minions; Armor gained while equipped improves it
            cards.Add("ETC_520", new CardDef(new Power
            {
                Trigger = Improves(TriggerType.ARMOR),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int n = Count(source);
                    foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray()) Generic.DamageCharFunc((IPlayable)source, m, n, false);
                })
            }));
            // ETC_521 WEAPON 2 (Mage): after you cast a spell, summon an Elemental (ETC_521t) with stats equal to its Cost; lose 1 Durability
            cards.Add("ETC_521", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        int cost = Math.Max(0, EventSource(game)?.Cost ?? 0);
                        var elemental = Summon(game, controller, source, "ETC_521t", SummonSide.RIGHT);
                        if (elemental != null) { elemental[GameTag.ATK] = cost; elemental[GameTag.HEALTH] = Math.Max(1, cost); }
                        LoseDurability(game, controller, source);
                    })
                }
            }));
            cards.Add("ETC_521t", new CardDef());
            // ETC_813 WEAPON 3/2 (Shaman): Deathrattle: your next spell costs (@) less (@ copies of ETC_813e that each take 1 off; a spell played ends them); Overload played while equipped improves it
            cards.Add("ETC_813", new CardDef(new Power
            {
                Trigger = Improves(TriggerType.AFTER_PLAY_CARD, (sender, game) => sender.Card.HasOverload),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < Count(source); i++) Enchant(game, "ETC_813e", source, controller);
                })
            }));
            cards.Add("ETC_813e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Restless = true, Condition = new SelfCondition(me => me is Spell) },
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) => { if (source is Enchantment e) e.Remove(); })
                }
            }));
            cards.Add("ETC_813e2", new CardDef());
            // ETC_832 WEAPON 4/2 (Hunter): Deathrattle: summon a random @-Cost Beast; spells cast while equipped improve it
            cards.Add("ETC_832", new CardDef(new Power
            {
                Trigger = Improves(TriggerType.AFTER_CAST),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int cost = Count(source);
                    var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost && c.IsRace(Race.BEAST)));
                    if (pick != null && !controller.BoardZone.IsFull) Summon(game, controller, source, pick.Id, SummonSide.DEATHRATTLE);
                })
            }));
        }

        private static void Locations(Dictionary<string, CardDef> cards)
        {
            // ETC_449 LOCATION 1 (Priest): restore 3 Health to all friendly characters
            cards.Add("ETC_449", LocationNoTarget((game, controller, source, target) =>
            {
                foreach (var ch in new ICharacter[] { controller.Hero }.Concat(controller.BoardZone).ToArray())
                    if (ch.Damage > 0) ch.TakeHeal((IPlayable)source, 3);
            }));
            // ETC_533 LOCATION 2 (Death Knight): spend 3 Corpses to give a friendly minion Reborn
            cards.Add("ETC_533", new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.Minion,
                    TargetCondition = (c, p) => p.Controller.Id == c.Id,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        if (target is Minion m && CorpseRules.TrySpend(controller, 3, source)) m[GameTag.REBORN] = 1;
                    })
                }
            }) { Configure = card => card.Implemented = true });
        }
    }
}
