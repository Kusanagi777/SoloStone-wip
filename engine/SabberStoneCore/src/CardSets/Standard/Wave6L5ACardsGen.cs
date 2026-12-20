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
using static SabberStoneCore.CardSets.Standard.Wave4M8CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L5CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L5, part A: the Murder at Castle Nathria (MAW_ and REV_) cards that wave 4 left out.</summary>
    public static class Wave6L5ACardsGen
    {
        private static Action<Game, Controller, IEntity, IPlayable, int[]> RevealFollow, GuessFollow, TheotarFirst, TheotarSecond, EvidenceFollow;

        // ---------------------------------------------------------------------------------------------------- the Suspicious cards
        // The kinds of card a Suspicious card discovers (and the guess offers decoys of): 0 spell, 1 Legendary minion, 2 weapon, 3 a 1-Cost card.
        private static Card[] GuessPool(IEntity source, int kind, CardClass cardClass)
        {
            switch (kind)
            {
                case 0: return PoolOf(source, CardType.SPELL, cardClass, c => true);
                case 1: return PoolOf(source, CardType.MINION, cardClass, c => c.Rarity == Rarity.LEGENDARY);
                case 2: return PoolOf(source, CardType.WEAPON, cardClass, c => true);
                default: return new[] { CardType.MINION, CardType.SPELL, CardType.WEAPON, CardType.LOCATION }
                    .SelectMany(t => PoolOf(source, t, cardClass, c => c.Cost == 1)).ToArray();
            }
        }

        /// <summary>Battlecry of a Suspicious card: Discover from the pool; the opponent guesses the choice at the start of their next turn.</summary>
        internal static ISimpleTask SuspiciousDiscover(int kind) => Cust((game, controller, source, target) =>
            DiscoverToHand(game, controller, source, Offer(game, GuessPool(source, kind, controller.HeroClass)), RevealFollow, new[] { kind }));

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // The choice of the Suspicious card is kept on the opponent (REV_000e, owned by them: its trigger runs at their next turn start).
            RevealFollow = Follow("REV_000", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                var opponent = controller.Opponent;
                Enchant(game, "REV_000e", opponent.Hero, opponent, chosen.Card.AssetId, data[0] + 10 * (int)controller.HeroClass);
            });
            // The guess: the opponent chooses among the real card and two others of the same kind; right means they get a copy.
            GuessFollow = Follow("REV_000g", (game, controller, source, chosen, data) =>
            {
                if (chosen == null || chosen.Card.AssetId != data[0]) return;
                var copy = Entity.FromCard(controller, Cards.FromAssetId(data[0]));
                if (!controller.HandZone.IsFull) Generic.AddHandPhase.Invoke(controller, copy);
            });
            cards.Add("REV_000", new CardDef(new Power { PowerTask = SuspiciousDiscover(0) }));
            cards.Add("REV_002", new CardDef(new Power { PowerTask = SuspiciousDiscover(1) }));
            cards.Add("REV_006", new CardDef(new Power { PowerTask = SuspiciousDiscover(2) }));
            cards.Add("REV_000e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || controller.Choice != null) return;
                        int asset = e[GameTag.TAG_SCRIPT_DATA_NUM_1], code = e[GameTag.TAG_SCRIPT_DATA_NUM_2];
                        var real = Cards.FromAssetId(asset);
                        e.Remove();
                        if (real == null) return;
                        var decoys = Offer(game, GuessPool(controller.Opponent.Hero, code % 10, (CardClass)(code / 10)).Where(c => !c.IsSameCardAs(real)), 2).ToList();
                        decoys.Insert(decoys.Count == 0 ? 0 : game.Random.Next(decoys.Count + 1), real);
                        Generic.CreateChoiceCards(controller, e, null, ChoiceType.GENERAL, ChoiceAction.STACK, decoys.ToArray(), FollowUp(GuessFollow, new[] { asset }));
                    })
                }
            }));

            // ---------------------------------------------------------------------------------------------------- Imps
            // MAW_000 MINION 2 1/1 (Warlock, Demon, Imp): Battlecry: choose a friendly Imp. Transform into a copy of it
            cards.Add("MAW_000", new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion imp && source is Minion me && imp != me)
                        new TransformCopyTask().Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });
                })
            })
            {
                Configure = card =>
                {
                    card.TargetingAvailabilityPredicate = (c, _) => c.BoardZone.Any(m => IsImp(m.Card));
                    card.SourceTargetingPredicate = (me, t) => t is Minion m && me != t && IsImp(m.Card);
                }
            });
            // REV_242 MINION 1 1/3 (Warlock): has +1 Attack for each Imp you control
            cards.Add("REV_242", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => ImpCount(p.Controller))
            }));
            // REV_245 SPELL 2 (Warlock, Epic): draw a card. Repeat for each Imp you control
            cards.Add("REV_245", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = 1 + ImpCount(controller);
                    for (int i = 0; i < n; i++) Generic.Draw(controller);
                })
            }));
            // REV_371 LOCATION 2 (Warlock, Rare): give a friendly minion +1/+1. Repeat for each Imp you control (REV_371e)
            cards.Add("REV_371", Loc((game, controller, source, target) =>
            {
                if (!(target is Minion m)) return;
                int n = 1 + ImpCount(controller);
                for (int i = 0; i < n; i++) Enchant(game, "REV_371e", source, m);
            }, LocationTargetKind.Minion, (c, t) => t.Controller == c));
            cards.Add("REV_371e", PlusPlus(1));

            // ---------------------------------------------------------------------------------------------------- MAW_014 / MAW_021 / REV_337
            // MAW_014 MINION 4 2/6 (Demon Hunter, Legendary): Battlecry: your opponent can only play their left- and right-most cards on their next turn
            cards.Add("MAW_014", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    Enchant(game, "MAW_014e2", controller.Opponent.Hero, controller.Opponent, 1))
            }));
            cards.Add("MAW_014e2", new CardDef(new Power { Enchant = new Enchant(), Trigger = Wave6L3CardsGen.LastsTurns() }));
            // MAW_021 SPELL 3 (Priest): give a friendly minion +2/+3 and "Elusive on your opponent's turn" (MAW_021e; MAW_021e2 is the Elusive of one such turn)
            cards.Add("MAW_021", new CardDef(FriendlyMinionTarget, new Power { PowerTask = new AddEnchantmentTask("MAW_021e", EntityType.TARGET) }));
            cards.Add("MAW_021e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3)),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var host = (source as Enchantment)?.Target as Minion;
                        if (host == null || host.Zone != host.Controller.BoardZone) return;
                        if (host.AppliedEnchantments?.Any(x => x.Card.Id == "MAW_021e2") == true) return;
                        Enchant(game, "MAW_021e2", controller.Opponent.Hero, host);
                    })
                }
            }));
            cards.Add("MAW_021e2", new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(GameTag.CANT_BE_TARGETED_BY_SPELLS, EffectOperator.SET, 1)),
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
            }));
            // REV_337 SPELL 2 (Warrior, Epic): your minions can't be reduced below 1 Health this turn. They each attack a random enemy minion
            cards.Add("REV_337", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    TurnEffect(game, source, controller, "REV_337e2");
                    foreach (var m in controller.BoardZone.ToArray())
                    {
                        if (m.Zone != controller.BoardZone || m.ToBeDestroyed || m.IsDormant) continue;
                        var enemies = controller.Opponent.BoardZone.Where(e => !e.ToBeDestroyed && !e.Untouchable).ToList();
                        var victim = PickOne(game, enemies);
                        if (victim == null) return;
                        game.TaskQueue.StartEvent();
                        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, m, victim, new TaskStack { Playables = new List<IPlayable>() });
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                    }
                })
            }));
            cards.Add("REV_337e", new CardDef());
            cards.Add("REV_337e2", new CardDef(new Power { Enchant = new Enchant(), Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task } }));

            // ---------------------------------------------------------------------------------------------------- copied from the opponent
            // MAW_023 SPELL 1 (Priest, Rare): choose a minion. Destroy it after you play a card copied from the opponent (Trial on you: MAW_023e, the accused: MAW_023e2)
            // (Wave 4's batch M8 wrote the Trial for the Accusation of REV_ cards; this one is keyed on the tracking of copies)
            cards.Add("MAW_023", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion accused)) return;
                    Enchant(game, "MAW_023e", source, controller, accused.Id);
                    Enchant(game, "MAW_023e2", source, accused);
                })
            }));
            cards.Add("MAW_023e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => PayloadRules.CopiedFromOpponent(p)),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        var accused = ById(game, e[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                        e.Remove();
                        if (accused is Minion m && m.Zone == m.Controller.BoardZone) m.Destroy();
                    })
                }
            }));
            cards.Add("MAW_023e2", new CardDef(new Power { Enchant = new Enchant(), Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = Cust((game, controller, source, target) => { }) } }));
            // REV_011 MINION 3 4/4 (Priest, Legendary): after you play a card copied from the opponent, steal the original
            cards.Add("REV_011", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => PayloadRules.CopiedFromOpponent(p)),
                    SingleTask = Cust((game, controller, source, target) => StealOriginal(game, controller, source, game.CurrentEventData?.EventSource as IPlayable))
                }
            }));
            cards.Add("REV_011e", new CardDef());
            // REV_246 MINION 2 2/2 (Priest, Epic): Battlecry: reduce the Cost of cards copied from your opponent by (3) (in the hand and the deck)
            cards.Add("REV_246", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.Concat(controller.DeckZone).Where(PayloadRules.CopiedFromOpponent).ToArray())
                        Enchant(game, "REV_246e2", source, p);
                })
            }));
            cards.Add("REV_246e2", CostsLess(2)); // 37.0.2: (3) -> (2), also for CORE_REV_246 (its reprint)
            // REV_377 MINION 3 3/4 (Neutral, Rare): after a card is added to your hand from another class, copy it
            cards.Add("REV_377", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ZONE)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p.Zone == p.Controller.HandZone && p.Controller[CourierBusy] == 0
                        && CardSets.DungeonRun.UldumRules.IsOtherClass(p.Controller, p.Card)),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var added = target;
                        if (added == null || added.Zone != controller.HandZone || controller.HandZone.IsFull) return;
                        controller[CourierBusy] = 1;
                        try { Generic.Copy(controller, source, added, Zone.HAND); }
                        finally { controller[CourierBusy] = 0; }
                    })
                }
            }));

            // ---------------------------------------------------------------------------------------------------- choices among hand cards
            // REV_238 MINION 6 4/4 (Neutral, Legendary): Battlecry: Discover a card in each player's hand and swap them
            TheotarFirst = Follow("REV_238", (game, controller, source, chosen, data) =>
            {
                if (chosen == null || chosen.Zone != controller.HandZone) return;
                var ids = RandomIds(game, controller.Opponent.HandZone);
                if (ids.Count == 0) return;
                ChooseAmong(controller, source, ids, TheotarSecond, new[] { chosen.Id });
            });
            TheotarSecond = Follow("REV_238b", (game, controller, source, chosen, data) =>
            {
                var mine = ById(game, data[0]);
                if (chosen == null || mine == null || mine.Zone != controller.HandZone || chosen.Zone != controller.Opponent.HandZone) return;
                var theirs = (IPlayable)chosen;
                var other = controller.Opponent;
                controller.HandZone.Remove(mine); controller.SetasideZone.Add(mine);
                other.HandZone.Remove(theirs); other.SetasideZone.Add(theirs);
                var giveThem = Generic.Copy(other, source, mine, Zone.SETASIDE);
                var giveMe = Generic.Copy(controller, source, theirs, Zone.SETASIDE);
                if (giveThem != null) Generic.AddHandPhase.Invoke(other, giveThem);
                if (giveMe != null) Generic.AddHandPhase.Invoke(controller, giveMe);
            });
            cards.Add("REV_238", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.HandZone.Count == 0 || controller.Opponent.HandZone.Count == 0) return;
                    ChooseAmong(controller, source, RandomIds(game, controller.HandZone), TheotarFirst);
                })
            }));
            // REV_507 SPELL 0 (Demon Hunter, Rare): give your hero +3 Attack this turn. Pick from 3 cards in your hand to shuffle into your deck
            EvidenceFollow = Follow("REV_507", (game, controller, source, chosen, data) =>
            {
                if (chosen != null && chosen.Zone == controller.HandZone) ShuffleIntoDeckOf(controller, source, chosen);
            });
            cards.Add("REV_507", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    TurnEffect(game, source, controller.Hero, "REV_507e");
                    ChooseAmong(controller, source, RandomIds(game, controller.HandZone), EvidenceFollow);
                })
            }));
            cards.Add("REV_507e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true } }));
            // REV_959 MINION 3 4/3 (Rogue, Epic): Battlecry: if you control a Secret, choose a card in your opponent's hand to shuffle into their deck
            // (the opponent's hand is face down: a blind choice is a random card)
            cards.Add("REV_959", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.SecretZone.Count == 0) return;
                    var pick = PickOne(game, controller.Opponent.HandZone.ToList());
                    if (pick != null) ShuffleIntoDeckOf(controller.Opponent, source, pick);
                })
            }));

            // ---------------------------------------------------------------------------------------------------- the rest
            // REV_018 MINION 3 3/3 (Neutral, Legendary): your deck size and starting Health are 40 (the deck size is a deck-building rule; the Health is Start of Game)
            cards.Add("REV_018", new CardDef(new Power()) { Configure = card => { card.Implemented = true; StartOfGameRules.Declare(card, source =>
                {
                    // the starting Health is 40 once, whatever number of Renathals the deck holds
                    if (source.Controller[(GameTag)35965] != 0) return;
                    source.Controller[(GameTag)35965] = 1;
                    Enchant(source.Game, "REV_018e", source, source.Controller.Hero);
                }); } });
            cards.Add("REV_018e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(10)) }));
            // REV_829 MINION 4 5/4 (Rogue, Elemental, Legendary): Stealth. Deathrattle: store Halkias's soul inside of a friendly Secret. It resummons Halkias when triggered
            cards.Add("REV_829", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var secret = PickOne(game, controller.SecretZone.ToList());
                    if (secret == null) return;
                    Enchant(game, "REV_829e", source, controller, secret.Card.AssetId, source.Card.AssetId);
                })
            }));
            cards.Add("REV_829e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.SECRET_REVEALED)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || game.CurrentEventData?.EventSource?.Card.AssetId != e[GameTag.TAG_SCRIPT_DATA_NUM_1]) return;
                        var halkias = Cards.FromAssetId(e[GameTag.TAG_SCRIPT_DATA_NUM_2]);
                        e.Remove();
                        if (halkias != null) Summon(game, controller, source, halkias.Id, SummonSide.RIGHT);
                    })
                }
            }));
            // REV_942 LOCATION 2 (Demon Hunter, Rare): the next Relic you play this turn casts twice (REV_942e)
            cards.Add("REV_942", Loc((game, controller, source, target) =>
            {
                RepeatRules.Grant(controller, (IPlayable)source, "REV_942e", 1);
                var entry = controller.AppliedEnchantments.Last(e => e.Card.Id == "REV_942e");
                entry[RepeatRules.RelicOnly] = 1;
                entry.ExpireAtEndOfTurn();
            }));
            cards.Add("REV_942e", new CardDef(new Power { Enchant = new Enchant() }));
            cards.Add("REV_942e2", new CardDef());
            // REV_925 MINION 4 3/4 (Shaman, Undead, Legendary): if this would transform into a minion, summon that minion instead
            cards.Add("REV_925", new CardDef(new Power()) { Configure = card =>
            {
                card.Implemented = true;
                TransformRules.Register(card.Id, (self, intended) =>
                {
                    Summon(self.Game, self.Controller, self, intended.Id, SummonSide.RIGHT);
                    return null;
                });
            } });

            // REV_022 MINION 3 3/4 (Neutral, Murloc, Legendary): Battlecry: solve 3 Clues about your opponent's cards to get copies of them. Three prompts of three
            // cards each: a card of their starting hand, a card of their current hand, a card of their deck. A wrong guess ends the Battlecry (wiki)
            ClueThird = Follow("REV_022c", (game, controller, source, chosen, data) =>
            {
                if (chosen == null || chosen.Card.AssetId != data[2]) return;
                foreach (int asset in data)
                    if (!controller.HandZone.IsFull) Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, Cards.FromAssetId(asset)));
            });
            ClueSecond = Follow("REV_022b", (game, controller, source, chosen, data) =>
            {
                if (chosen == null || chosen.Card.AssetId != data[1]) return;
                var deck = PickOne(game, controller.Opponent.DeckZone.ToList());
                if (deck == null) { ClueThird.Invoke(game, controller, source, chosen, new[] { data[0], data[1], data[1] }); return; }
                AskClue(game, controller, source, deck.Card, ClueThird, new[] { data[0], data[1], deck.Card.AssetId });
            });
            ClueFirst = Follow("REV_022a", (game, controller, source, chosen, data) =>
            {
                if (chosen == null || chosen.Card.AssetId != data[0]) return;
                var hand = PickOne(game, controller.Opponent.HandZone.ToList());
                if (hand == null) { ClueSecond.Invoke(game, controller, source, chosen, new[] { data[0], data[0] }); return; }
                AskClue(game, controller, source, hand.Card, ClueSecond, new[] { data[0], hand.Card.AssetId });
            });
            cards.Add("REV_022", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var opponent = controller.Opponent;
                    var q = game.HistoryFacts.Query;
                    long opened = q.Events<TurnStartedFact>().FirstOrDefault(f => f.ControllerId == opponent.Id)?.Sequence ?? long.MaxValue;
                    var starting = q.HandEntries().Where(f => f.ControllerId == opponent.Id && f.Sequence < opened)
                        .Select(f => game.IdEntityDic.TryGetValue(f.EntityId, out var e) ? e as IPlayable : null).Where(e => e != null).ToList();
                    var pick = PickOne(game, starting);
                    if (pick == null) { ClueFirst.Invoke(game, controller, source, null, null); return; }
                    AskClue(game, controller, source, pick.Card, ClueFirst, new[] { pick.Card.AssetId });
                })
            }));

            // REV_370 MINION 8 7/9 (Neutral, Epic): Battlecry: choose an enemy minion. Throw a random minion from your hand at it (it is put onto the battlefield and attacks it)
            cards.Add("REV_370", new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim) || victim.Zone != victim.Controller.BoardZone || controller.BoardZone.IsFull) return;
                    var thrown = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList()) as Minion;
                    if (thrown == null) return;
                    Generic.RemoveFromZone.Invoke(controller, thrown);
                    Generic.SummonBlock.Invoke(game, thrown, -1, source);
                    if (thrown.Zone != controller.BoardZone || victim.Zone != victim.Controller.BoardZone) return;
                    game.TaskQueue.StartEvent();
                    new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, thrown, victim, new TaskStack { Playables = new List<IPlayable>() });
                    game.ProcessTasks();
                    game.TaskQueue.EndEvent();
                    game.DeathProcessingAndAuraUpdate();
                })
            }));
        }

        private static Action<Game, Controller, IEntity, IPlayable, int[]> ClueFirst, ClueSecond, ClueThird;

        /// <summary>A Clue prompt: the real card among two other cards (at random), the guess goes through the follow-up.</summary>
        private static void AskClue(Game game, Controller controller, IEntity source, Card real, Action<Game, Controller, IEntity, IPlayable, int[]> follow, int[] data)
        {
            var decoys = Offer(game, PoolOf(source, CardType.INVALID, CardClass.INVALID, c => !c.IsSameCardAs(real) && c.Type != CardType.HERO && c.Type != CardType.HERO_POWER), 2).ToList();
            decoys.Insert(game.Random.Next(decoys.Count + 1), real);
            Generic.CreateChoiceCards(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, decoys.ToArray(), FollowUp(follow, data));
        }

        private static IPlayable StealOriginalOf(Game game, IPlayable copy) => ById(game, copy[PayloadRules.CopyOriginal]);

        /// <summary>The original of the card the controller played (a copy from the opponent): a card in their hand or deck goes to the controller's hand, a minion on their board is taken over.</summary>
        private static void StealOriginal(Game game, Controller controller, IEntity source, IPlayable copy)
        {
            var original = copy == null ? null : StealOriginalOf(game, copy);
            if (original == null || original.Controller != controller.Opponent || !original.Card.IsSameCardAs(copy.Card)) return;
            if (original.Zone == original.Controller.HandZone || original.Zone == original.Controller.DeckZone)
            {
                if (controller.HandZone.IsFull) return;
                var held = Generic.Copy(controller, source, original, Zone.SETASIDE, initialize: stolen =>
                {
                    // The stolen card is the original, not a copy: it keeps no copy provenance.
                    stolen.NativeTags.Remove(PayloadRules.CopySourceController);
                    stolen.NativeTags.Remove(PayloadRules.CopyOriginal);
                });
                if (original.Zone == original.Controller.HandZone) original.Controller.HandZone.Remove(original); else original.Controller.DeckZone.Remove(original);
                original.Controller.SetasideZone.Add(original);
                if (held != null) Generic.AddHandPhase.Invoke(controller, held);
            }
            else if (original is Minion m && m.Zone == m.Controller.BoardZone)
                new ControlTask(EntityType.TARGET).Process(game, controller, source, m, new TaskStack { Playables = new List<IPlayable>() });
        }

        private const GameTag CourierBusy = (GameTag)35961;
    }
}
