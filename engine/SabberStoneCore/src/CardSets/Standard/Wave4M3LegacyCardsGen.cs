using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Costs;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M3: the Legacy copies, Classic-format copy and the other cards (see <see cref="Wave4M3CardsGen"/>).</summary>
    public static class Wave4M3LegacyCardsGen
    {

        private static readonly SelfCondition HeroAttackedThisTurn = new SelfCondition(me =>
            me.Game.HistoryFacts.Query.AttacksFinished(me.Game.HistoryFacts.Query.ThisTurn).Any(f =>
                f.ControllerId == me.Controller.Id && f.AttackerType == CardType.HERO && f.ReachedCombat));

        // A Gift card: Discover one of three fixed spells; the one chosen is Temporary (TemporaryRules.Make)
        private static CardDef Gift(params string[] ids) => new CardDef(new Power
        {
            PowerTask = new CustomTask((game, controller, source, target, stack) =>
                Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.HAND,
                    ids.Select(Cards.FromId).ToArray(), FollowUp(MakeTemporary)))
        });

        private static Action<Game, Controller, IEntity, IPlayable, int[]> MakeTemporary;

        // Up to three different cards of the deck, as Card rows
        private static Card[] DeckOffers(Game game, Controller controller, Func<IPlayable, bool> filter)
        {
            var remaining = controller.DeckZone.Where(p => filter(p)).ToList();
            var offers = new List<Card>();
            while (remaining.Count > 0 && offers.Count < 3)
            {
                var pick = remaining.Choose(game.Random);
                offers.Add(pick.Card);
                remaining.RemoveAll(p => p.Card.IsSameCardAs(pick.Card));
            }
            if (offers.Count > 0) game.OnRandomHappened(true);
            return offers.ToArray();
        }

        private static CardDef Corpses() => new CardDef();

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            MakeTemporary = Follow("gift/temporary", (g, c, s, chosen, d) => TemporaryRules.Make(chosen));
            Classic(cards);
            Gifts(cards);
            LegacyCards(cards);
            DeathKnight(cards);
            Toys(cards);
        }

        private static void Classic(Dictionary<string, CardDef> cards)
        {
            // BT_036 SPELL 3 (Demon Hunter): three 1/1 Illidari Initiates (BT_036t) with Rush
            cards.Add("BT_036", new CardDef(new Power { PowerTask = new SummonTask("BT_036t", 3, SummonSide.SPELL) }));
            // BT_323 MINION 3/2/2 (Demon Hunter, Demon): look at 3 cards of the deck and put one on top (Tracking's choice of deck entities)
            var bt323 = Follow("BT_323", (g, c, s, chosen, d) => c.DeckZone.PutOnTop(chosen));
            cards.Add("BT_323", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var remaining = controller.DeckZone.ToList();
                    var picks = new List<int>();
                    while (remaining.Count > 0 && picks.Count < 3)
                    {
                        var pick = remaining.Choose(game.Random);
                        picks.Add(pick.Id);
                        remaining.RemoveAll(p => p.Card.IsSameCardAs(pick.Card));
                    }
                    if (picks.Count == 0) return;
                    game.OnRandomHappened(true);
                    Generic.CreateChoice(controller, source, ChoiceType.GENERAL, ChoiceAction.STACK, picks);
                    controller.Choice.AfterChooseTask = FollowUp(bt323);
                })
            }));
            // BT_352 MINION 4/2/3 (Demon Hunter, Demon): after your hero attacks, a 2/2 Satyr (BT_352t)
            cards.Add("BT_352", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = new SummonTask("BT_352t") }
            }));
            cards.Add("BT_352t", new CardDef());
            // BT_495 MINION 6/5/4 (Demon Hunter): if your hero attacked this turn, 4 damage
            cards.Add("BT_495", new CardDef(OptionalTarget, new Power
            {
                PowerTask = ComplexTask.Conditional(HeroAttackedThisTurn, new DamageTask(4, EntityType.TARGET))
            }) { Configure = card => card.TargetingAvailabilityPredicate = (controller, _) => controller.Game.HistoryFacts.Query.AttacksFinished(controller.Game.HistoryFacts.Query.ThisTurn).Any(f =>
                f.ControllerId == controller.Id && f.AttackerType == CardType.HERO && f.ReachedCombat) });
            // CS3_002 SPELL 4 (Warlock): destroy a friendly minion; if you had 5 or more, a 5/5 Demon (CS3_002t)
            cards.Add("CS3_002", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    bool five = controller.BoardZone.Count >= 5;
                    if (target is Minion m) m.Destroy();
                    game.DeathProcessingAndAuraUpdate();
                    if (five) Summon(game, controller, source, "CS3_002t", SummonSide.SPELL);
                })
            }));
            cards.Add("CS3_002t", new CardDef());
            // CS3_003 MINION 4/5/5 (Warlock, Demon): your opponent discards a minion; the Deathrattle returns it (its asset id is kept in the script data)
            cards.Add("CS3_003", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var minions = controller.Opponent.HandZone.Where(p => p is Minion).ToList();
                    if (minions.Count == 0) return;
                    var pick = minions.Count == 1 ? minions[0] : minions.Choose(game.Random);
                    if (minions.Count > 1) game.OnRandomHappened(true);
                    if (Generic.DiscardBlock.Invoke(controller.Opponent, pick)) source[GameTag.TAG_SCRIPT_DATA_NUM_1] = pick.Card.AssetId;
                }),
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int asset = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
                    if (asset == 0 || controller.Opponent.HandZone.IsFull) return;
                    Generic.AddHandPhase.Invoke(controller.Opponent, Entity.FromCard(controller.Opponent, Cards.FromAssetId(asset)));
                })
            }));
            // CS3_005 MINION 2/2/2 (Rogue): Combo: a copy of the last card your opponent played goes to your hand
            cards.Add("CS3_005", new CardDef(new Power
            {
                ComboTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int last = controller.Opponent.LastCardPlayed;
                    if (last == 0 || !game.IdEntityDic.TryGetValue(last, out var played) || controller.HandZone.IsFull) return;
                    Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, played.Card));
                })
            }));
            // CS3_008 MINION 2/1/1 (Warrior, Pirate): the next weapon you play costs (1) less (CS3_008e, a HAND aura that ends with the weapon)
            cards.Add("CS3_008", new CardDef(new Power { PowerTask = new AddEnchantmentTask("CS3_008e", EntityType.CONTROLLER) }));
            cards.Add("CS3_008e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
                {
                    Condition = SelfCondition.IsWeapon,
                    RemoveTrigger = (TriggerType.PLAY_CARD, SelfCondition.IsWeapon)
                }
            }));
            // CS3_009 SPELL 3 (Warrior): a random Warrior minion, spell and weapon to the hand
            cards.Add("CS3_009", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new RandomCardTask(CardType.MINION, CardClass.WARRIOR), new AddStackTo(EntityType.HAND),
                    new RandomCardTask(CardType.SPELL, CardClass.WARRIOR), new AddStackTo(EntityType.HAND),
                    new RandomCardTask(CardType.WEAPON, CardClass.WARRIOR), new AddStackTo(EntityType.HAND))
            }));
            // CS3_016 SPELL 1 (Paladin): Secret, after an enemy minion deals 3 or more damage, destroy it
            cards.Add("CS3_016", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEAL_DAMAGE)
                {
                    TriggerSource = TriggerSource.OP_MINIONS,
                    Condition = SelfCondition.IsCurrentEventNumber(3, RelaSign.GEQ),
                    SingleTask = ComplexTask.Secret(new DestroyTask(EntityType.TARGET))
                }
            }));
            // CS3_019 MINION 2/2/2 (Demon Hunter): Charge, Lifesteal; after you play a card with Outcast, return this to your hand
            cards.Add("CS3_019", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => IsOutcast(me.Game.CurrentEventData?.EventSource)),
                    SingleTask = new ReturnHandTask(EntityType.SOURCE)
                }
            }));
            // CS3_027 SPELL 1 (Priest): Silence a minion, then +3 Health (CS3_027e)
            cards.Add("CS3_027", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(new SilenceTask(EntityType.TARGET), new AddEnchantmentTask("CS3_027e", EntityType.TARGET))
            }));
            cards.Add("CS3_027e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(3)) }));
            // CS3_029 SPELL 2 (Paladin): the Silver Hand Recruits you summon this game get +1 Attack (CS3_029e on you, CS3_029e2 on them)
            cards.Add("CS3_029", new CardDef(new Power { PowerTask = new AddEnchantmentTask("CS3_029e", EntityType.CONTROLLER) }));
            cards.Add("CS3_029e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    Condition = SelfCondition.IsSilverHandRecruit,
                    SingleTask = new AddEnchantmentTask("CS3_029e2", EntityType.TARGET)
                }
            }));
            cards.Add("CS3_029e2", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // EX1_196 MINION 2/2/1 (Priest): an enemy minion gets -2 Attack until your next turn (the enchantment ends at your turn start, as DRG_074e)
            cards.Add("EX1_196", new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power { PowerTask = new AddEnchantmentTask("EX1_196e", EntityType.TARGET) }));
            cards.Add("EX1_196e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(-2)),
                Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = RemoveEnchantmentTask.Task, RemoveAfterTriggered = true }
            }));
        }

        private static void Gifts(Dictionary<string, CardDef> cards)
        {
            // GIFT_02 .. GIFT_12 SPELL 1: Discover a Temporary spell of three fixed ones (Gift); Harth Stonebrew (GIFT_01) and Arthas's Gift (GIFT_04) are left out
            cards.Add("GIFT_02", Gift("CS2_024", "CS2_023", "CS2_029"));
            cards.Add("GIFT_03", Gift("BRM_013", "EX1_617", "EX1_537"));
            cards.Add("GIFT_05", Gift("EX1_619", "CS2_093", "CS2_092"));
            cards.Add("GIFT_06", Gift("EX1_259", "EX1_246", "CS2_046"));
            cards.Add("GIFT_07", Gift("CS2_108", "EX1_606", "EX1_407"));
            cards.Add("GIFT_08", Gift("SW_040", "BT_035", "BT_235"));
            cards.Add("GIFT_09", Gift("CS2_072", "CS2_074", "EX1_129"));
            cards.Add("GIFT_10", Gift("OG_047", "CS2_013", "CS2_012"));
            cards.Add("GIFT_11", Gift("EX1_302", "EX1_309", "EX1_312"));
            cards.Add("GIFT_12", Gift("CS2_004", "CS2_234", "CS1_113"));
        }

        private static void LegacyCards(Dictionary<string, CardDef> cards)
        {
            // LEG_CS3_015 MINION 2/1/1 (Hunter): Discover a copy of a Beast of the deck
            cards.Add("LEG_CS3_015", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var offers = DeckOffers(game, controller, p => p is Minion m && m.IsRace(Race.BEAST));
                    if (offers.Length > 0) Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
                })
            }));
            // LEG_CS3_028 SPELL 2 (Priest): Discover a spell of the deck and draw it (Tracking's choice of deck entities)
            cards.Add("LEG_CS3_028", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Spell, (game, controller, source, chosen) =>
                {
                    int index = controller.DeckZone.ToList().IndexOf(chosen);
                    if (index >= 0) Generic.Draw(controller, index);
                })
            }));
            // LEG_CS3_031 MINION 9/8/8 (Dragon): choose a character; a friendly one is restored 8 Health, an enemy one takes 8 damage
            cards.Add("LEG_CS3_031", new CardDef(OptionalTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (target == null) return;
                    if (target.Controller == controller) new HealTask(8, EntityType.TARGET).Process(game, controller, source, target, stack);
                    else new DamageTask(8, EntityType.TARGET).Process(game, controller, source, target, stack);
                })
            }));
            // LEG_CS3_032 MINION 9/8/8 (Dragon): at the end of each turn, your board is filled with 1/1 Whelps (EX1_116t)
            cards.Add("LEG_CS3_032", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        while (!controller.BoardZone.IsFull && Summon(game, controller, source, "EX1_116t") != null) { }
                    })
                }
            }));
            // LEG_CS3_033 MINION 4/9/12 (Dragon): one of each Dream card to the hand
            cards.Add("LEG_CS3_033", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddCardTo("DREAM_01", EntityType.HAND), new AddCardTo("DREAM_02", EntityType.HAND), new AddCardTo("DREAM_03", EntityType.HAND),
                    new AddCardTo("DREAM_04", EntityType.HAND), new AddCardTo("DREAM_05", EntityType.HAND))
            }));
            // LEG_CS3_036 MINION 12/10/12 (Dragon): destroy all other minions, then discard a card for each
            cards.Add("LEG_CS3_036", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var others = controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => m != source).ToArray();
                    foreach (var m in others) m.Destroy();
                    for (int i = 0; i < others.Length && !controller.HandZone.IsEmpty; i++)
                    {
                        var card = controller.HandZone.Count == 1 ? controller.HandZone[0] : controller.HandZone[game.Random.Next(controller.HandZone.Count)];
                        if (controller.HandZone.Count > 1) game.OnRandomHappened(true);
                        Generic.DiscardBlock.Invoke(controller, card);
                    }
                })
            }));
        }

        private static void DeathKnight(Dictionary<string, CardDef> cards)
        {
            // LEG_RLK_034 SPELL 1 (Death Knight): 3 damage to a minion; if it dies, gain a Corpse
            cards.Add("LEG_RLK_034", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (target is ICharacter hit && (hit.Health <= 0 || hit.ToBeDestroyed)) CorpseRules.Gain(controller, 1);
                    }))
            }));
            // LEG_RLK_039 SPELL 1: gain 4 Corpses; four Crates (RLK_039t) into the deck
            cards.Add("LEG_RLK_039", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new CustomTask((game, controller, source, target, stack) => CorpseRules.Gain(controller, 4)),
                    new AddCardTo("RLK_039t", EntityType.DECK, 4))
            }));
            cards.Add("RLK_039t", new CardDef(new Power { TopdeckTask = new SummonTask("RLK_070t"), PowerTask = new SummonTask("RLK_070t") }));
            cards.Add("RLK_070t", new CardDef());
            // LEG_RLK_071 MINION 4/7/6: destroy a random minion in your opponent's hand, deck and battlefield
            cards.Add("LEG_RLK_071", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var op = controller.Opponent;
                    var inHand = op.HandZone.Where(p => p is Minion).ToList();
                    var inDeck = op.DeckZone.Where(p => p is Minion).ToList();
                    var onBoard = op.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable).ToList();
                    if (inHand.Count > 0) { var pick = inHand.Choose(game.Random); game.OnRandomHappened(true); Generic.RemoveFromZone.Invoke(op, pick); }
                    if (inDeck.Count > 0) { var pick = inDeck.Choose(game.Random); game.OnRandomHappened(true); Generic.RemoveFromZone.Invoke(op, pick); }
                    if (onBoard.Count > 0) { var pick = onBoard.Choose(game.Random); game.OnRandomHappened(true); pick.Destroy(); }
                })
            }));
            // LEG_RLK_077 MINION 3/3/5: two 1/1 Possessed Fighters (RLK_077t) with Rush and Reborn
            cards.Add("LEG_RLK_077", new CardDef(new Power { PowerTask = new SummonTask("RLK_077t", 2) }));
            cards.Add("RLK_077t", new CardDef());
            // LEG_RLK_079 MINION 1/1/2: 2 damage to an enemy and to your hero
            cards.Add("LEG_RLK_079", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                PowerTask = ComplexTask.Create(new DamageTask(2, EntityType.TARGET), new DamageTask(2, EntityType.HERO))
            }));
            // LEG_RLK_082 MINION 4/6/5: Taunt; the Deathrattle returns this to your hand, where it costs Health instead of Mana
            cards.Add("LEG_RLK_082", new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (controller.HandZone.IsFull) return;
                    var card = Entity.FromCard(controller, source.Card);
                    if (!Generic.AddHandPhase.Invoke(controller, card) || !(card is Playable playable)) return;
                    var actor = Enchantment.GetInstance(controller, (IPlayable)source, card, Cards.FromId("DMF_056e"));
                    CostRules.AddPaymentOverride(playable, CostPaymentKind.Health, enchantmentId: actor.Id);
                })
            }));
            // LEG_RLK_085 MINION 9/8/8: all your Corpses become 1/1 Risen Golems (RLK_085t) with Rush; for each that cannot fit, one golem gets +2/+2 (RLK_085e)
            cards.Add("LEG_RLK_085", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int corpses = CorpseRules.SpendUpTo(controller, CorpseRules.Available(controller));
                    var golems = new List<Minion>();
                    int left = corpses;
                    while (left > 0 && !controller.BoardZone.IsFull)
                    {
                        var golem = Summon(game, controller, source, "RLK_085t");
                        if (golem == null) break;
                        golems.Add(golem); left--;
                    }
                    for (; left > 0 && golems.Count > 0; left--)
                    {
                        var pick = golems[game.Random.Next(golems.Count)];
                        game.OnRandomHappened(true);
                        Enchant(game, "RLK_085e", source, pick);
                    }
                })
            }));
            cards.Add("RLK_085t", new CardDef());
            cards.Add("RLK_085e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) }));
            // LEG_RLK_101 SPELL 2: draw a card; spend 2 Corpses to draw another
            cards.Add("LEG_RLK_101", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    Generic.Draw(controller);
                    if (CorpseRules.TrySpend(controller, 2, source)) Generic.Draw(controller);
                })
            }));
            // LEG_RLK_115 MINION 3/4/3: enemy characters can't be healed (HealingRules.Heal reads it)
            cards.Add("LEG_RLK_115", new CardDef());
            // LEG_RLK_224 MINION 3/6/6: draw 2 spells; if both are Frost spells, 2 damage to all enemies
            cards.Add("LEG_RLK_224", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var drawn = new List<IPlayable>();
                    for (int i = 0; i < 2; i++)
                    {
                        var spells = controller.DeckZone.Where(p => p is Spell).ToList();
                        if (spells.Count == 0) break;
                        var pick = spells.Count == 1 ? spells[0] : spells.Choose(game.Random);
                        if (spells.Count > 1) game.OnRandomHappened(true);
                        var card = Generic.Draw(controller, pick);
                        if (card != null) drawn.Add(card);
                    }
                    if (drawn.Count == 2 && drawn.All(p => p.Card[GameTag.SPELL_SCHOOL] == 3))
                        new DamageTask(2, EntityType.ENEMIES).Process(game, controller, source, null, stack);
                })
            }));
            // LEG_RLK_226 MINION 4/3/3: Taunt; the Deathrattle spends 3 Corpses to summon a 3/3 Risen Ymirjar (RLK_226t) with Taunt
            cards.Add("LEG_RLK_226", new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (controller.BoardZone.IsFull || !CorpseRules.TrySpend(controller, 3, source)) return;
                    Summon(game, controller, source, "RLK_226t");
                })
            }));
            cards.Add("RLK_226t", new CardDef());
            // LEG_RLK_710 WEAPON 2/3/2: after your hero attacks, a spell of the hand costs (1) less (RLK_710e)
            cards.Add("LEG_RLK_710", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = ComplexTask.Create(
                        new IncludeTask(EntityType.HAND), new FilterStackTask(SelfCondition.IsSpell),
                        new RandomTask(1, EntityType.STACK), new AddEnchantmentTask("RLK_710e", EntityType.STACK))
                }
            }));
            cards.Add("RLK_710e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) }));
            // LEG_RLK_715 SPELL 1: draw a weapon; spend a Corpse to reduce its Cost by (1) (RLK_715e)
            cards.Add("LEG_RLK_715", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var weapons = controller.DeckZone.Where(p => p is Weapon).ToList();
                    if (weapons.Count == 0) return;
                    var pick = weapons.Count == 1 ? weapons[0] : weapons.Choose(game.Random);
                    if (weapons.Count > 1) game.OnRandomHappened(true);
                    var drawn = Generic.Draw(controller, pick);
                    if (drawn != null && drawn.Zone == controller.HandZone && CorpseRules.TrySpend(controller, 1, source)) Enchant(game, "RLK_715e", source, drawn);
                })
            }));
            cards.Add("RLK_715e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) }));
            // LEG_RLK_744 MINION 9/8/8: costs (1) less for each Corpse you have spent this game
            cards.Add("LEG_RLK_744", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller[GameTag.CORPSES_SPENT_THIS_GAME])
            }));
            // LEG_RLK_752 MINION 4/5/3: two 2/1 Rime Elementals (RLK_907t), their Deathrattle deals 2 damage to a random enemy
            cards.Add("LEG_RLK_752", new CardDef(new Power { PowerTask = new SummonTask("RLK_907t", 2) }));
            cards.Add("RLK_907t", new CardDef(new Power { DeathrattleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 2) }));
            // LEG_RLK_753 MINION 2/2/2: spend a Corpse to gain +1/+2 (RLK_753e)
            cards.Add("LEG_RLK_753", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (CorpseRules.TrySpend(controller, 1, source)) Enchant(game, "RLK_753e", source, source);
                })
            }));
            cards.Add("RLK_753e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) }));
        }

        private static void Toys(Dictionary<string, CardDef> cards)
        {
            // TOY_100 MINION 4/6/6: Rush; also damages the minions next to whomever it attacks (CombatRules.Cleave); the Deathrattle deals 2 damage to all enemies
            cards.Add("TOY_100", new CardDef(new Power { DeathrattleTask = new DamageTask(2, EntityType.ENEMIES) })
            {
                Configure = card => card.Tags[CombatRules.Cleave] = 1
            });
            // TOY_102 MINION 2/4/2: Taunt; the adjacent minions are Immune while attacking (Ravitz's IMMUNE_WHILE_ATTACKING aura)
            cards.Add("TOY_102", new CardDef(new Power
            {
                Aura = new Aura(AuraType.ADJACENT, new Effect(GameTag.IMMUNE_WHILE_ATTACKING, EffectOperator.ADD, 1))
            }));
            cards.Add("TOY_102e", new CardDef() { Configure = card => card.Power = new Power() });
            // VAN_PRO_001 MINION 5/5/5 (Classic format): PRO_001's battlecry with its own Power of the Horde (VAN_PRO_001c, PRO_001c's definition)
            // (the entourage lists of RandomEntourageTask are frozen inputs of the original ids, so the copies pick from their own arrays)
            cards.Add("VAN_PRO_001", new CardDef(new[] { "PRO_001a", "PRO_001b", "VAN_PRO_001c" }, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    string[] chords = { "PRO_001a", "PRO_001b", "VAN_PRO_001c" };
                    foreach (var owner in new[] { controller, controller.Opponent })
                    {
                        game.OnRandomHappened(true);
                        if (!owner.HandZone.IsFull) Generic.AddHandPhase.Invoke(owner, Entity.FromCard(owner, Cards.FromId(chords[game.Random.Next(chords.Length)])));
                    }
                })
            }));
            cards.Add("VAN_PRO_001c", new CardDef(Req(PlayReq.REQ_NUM_MINION_SLOTS), new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    string[] horde = { "CS2_121", "EX1_021", "EX1_023", "EX1_110", "EX1_390", "CS2_179" };
                    game.OnRandomHappened(true);
                    Summon(game, controller, source, horde[game.Random.Next(horde.Length)], SummonSide.SPELL);
                })
            }));
        }
    }
}
