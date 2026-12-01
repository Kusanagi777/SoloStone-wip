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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M8: the MAW_ cards of Murder at Castle Nathria.</summary>
    public static class Wave4M8MawCardsGen
    {
        /// <summary>An Accusation: the spell puts the "Trial" enchantment on its controller (the accused minion's id in its script data); the
        /// Trial's trigger destroys the accused and ends the Trial.</summary>
        private static void Accuse(Dictionary<string, CardDef> cards, string spellId, string trialId, Trigger trigger)
        {
            cards.Add(spellId, new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion accused) Enchant(game, trialId, source, controller, accused.Id);
                })
            }));
            cards.Add(trialId, new CardDef(new Power { Trigger = trigger }));
        }

        private static ISimpleTask DestroyAccused => Cust((game, controller, source, target) =>
        {
            var accused = ById(game, (source as Enchantment)?.ScriptTag1 ?? 0) as Minion;
            if (accused != null && accused.Zone == accused.Controller.BoardZone && Alive(accused)) accused.Destroy();
            RemoveEnchantmentTask.Task.Process(game, controller, source, null, new TaskStack());
        });

        private static CardDef Motion(int damage) => new CardDef(new Power
        {
            Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
            {
                TriggerSource = TriggerSource.ENEMY,
                Condition = new SelfCondition(me => me.Controller.NumCardsPlayedThisTurn == 3), // the condition reads the played card
                SingleTask = ComplexTask.Secret(new DamageTask(damage, EntityType.OP_HERO, true))
            }
        });

        private static ISimpleTask DrawUntilFive => Cust((game, controller, source, target) =>
        {
            foreach (var p in new[] { game.CurrentPlayer, game.CurrentPlayer.Opponent })
                for (int i = 0; i < 10 && p.HandZone.Count < 5; i++) Generic.Draw(p);
        });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // MAW_001 SPELL 2 (Warlock): Choose a minion. Destroy it after your hero takes damage (MAW_001e on you)
            Accuse(cards, "MAW_001", "MAW_001e", new Trigger(TriggerType.TAKE_DAMAGE) { TriggerSource = TriggerSource.HERO, SingleTask = DestroyAccused });
            cards.Add("MAW_001e2", new CardDef());
            // MAW_019 SPELL 2 (Rogue): Choose a minion. Destroy it after another enemy minion dies (an enemy of its owner's opponent: the accuser's enemy minions)
            Accuse(cards, "MAW_019", "MAW_019e", new Trigger(TriggerType.DEATH)
            {
                TriggerSource = TriggerSource.OP_MINIONS,
                Condition = new SelfCondition(me => true),
                SingleTask = Cust((game, controller, source, target) =>
                {
                    int accusedId = (source as Enchantment)?.ScriptTag1 ?? 0;
                    if (target == null || target.Id == accusedId) return;
                    DestroyAccused.Process(game, controller, source, null, new TaskStack());
                })
            });
            cards.Add("MAW_019e2", new CardDef());
            // MAW_002 SPELL 3 (Warlock): Discover a friendly minion that died to resurrect; it has Rush and dies at the end of turn (MAW_002e)
            cards.Add("MAW_002", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var offers = Offer(game, DiedThisGame(game, controller).Where(c => c.Type == CardType.MINION));
                    if (offers.Length == 0 || controller.BoardZone.IsFull) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
                        new CustomTask((g, c, s, chosen, st) =>
                        {
                            if (chosen is Minion m && m.Zone == c.BoardZone) { m[GameTag.RUSH] = 1; TurnEnd(g, s, m, "MAW_002e"); }
                        }));
                })
            }));
            cards.Add("MAW_002e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END) { EitherTurn = true, SingleTask = Cust((game, controller, source, target) =>
                {
                    if ((source as Enchantment)?.Target is Minion m && Alive(m)) m.Destroy();
                }) }
            }));
            // MAW_004 MINION 5/?/3 (Warlock): Battlecry: swap this with a random minion from your opponent's deck
            cards.Add("MAW_004", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var me = source as Minion;
                    var pick = PickOne(game, controller.Opponent.DeckZone.Where(p => p is Minion).ToList());
                    if (me == null || pick == null || me.Zone != controller.BoardZone) return;
                    var theirs = pick.Card;
                    int pos = me.ZonePosition;
                    var card = me.Card;
                    controller.Opponent.DeckZone.Remove(pick);
                    me.Destroy();
                    game.DeathProcessingAndAuraUpdate();
                    var mine = Summon(game, controller, source, theirs.Id, SummonSide.SPELL);
                    var back = Entity.FromCard(controller.Opponent, card);
                    controller.Opponent.DeckZone.Add(back);
                    controller.Opponent.DeckZone.Shuffle();
                })
            }));
            // MAW_005 MINION 3/?/3 (Rogue... Shaman): Battlecry: shuffle 3 Framed (MAW_005t: Casts When Drawn, Overload (2)) into the opponent's deck
            cards.Add("MAW_005", new CardDef(new Power { PowerTask = new AddCardTo("MAW_005t", EntityType.OP_DECK, 3) }));
            cards.Add("MAW_005t", new CardDef(new Power { TopdeckTask = OverloadTask.Task }));
            // MAW_008 MINION 5/?/4 (Warrior... Warlock): Battlecry: both players draw until they have 5 cards
            cards.Add("MAW_008", new CardDef(new Power { PowerTask = DrawUntilFive }));
            // MAW_010 SPELL 2 (Hunter): Secret: after your opponent plays three cards in a turn, deal 6 damage to the enemy hero (MAW_010t: 9)
            cards.Add("MAW_010", Motion(6));
            cards.Add("MAW_010t", Motion(9));
            // MAW_011 MINION 4/?/6 (Hunter, Legendary): Battlecry: Discover a friendly Deathrattle minion that died this game; gain its Deathrattle and trigger it (MAW_011e)
            cards.Add("MAW_011", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var offers = Offer(game, DiedThisGame(game, controller).Where(c => c.Type == CardType.MINION && c.Deathrattle));
                    if (offers.Length == 0) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers,
                        new CustomTask((g, c, s, chosen, st) =>
                        {
                            if (chosen == null || !(s is Minion me) || me.Zone != c.BoardZone) return;
                            Generic.AddEnchantmentBlock(g, Cards.FromId("MAW_011e"), me, me, chosen.Id, 0, chosen.Id);
                            var task = chosen.Card.Power?.DeathrattleTask;
                            if (task == null) return;
                            g.TaskQueue.StartEvent();
                            g.TaskQueue.Enqueue(task, c, me, null);
                            g.ProcessTasks();
                            g.TaskQueue.EndEvent();
                            g.DeathProcessingAndAuraUpdate();
                        }));
                })
            }));
            cards.Add("MAW_011e", new CardDef(new Power { DeathrattleTask = ActivateCapturedDeathrattleTask.Task }));
            // MAW_013 SPELL 4 (Priest... Rogue): Remove a minion from the game
            cards.Add("MAW_013", new CardDef(MinionTarget, new Power { PowerTask = new MoveToSetaside(EntityType.TARGET) }));
            // MAW_015 SPELL 3 (Paladin): summon two Silver Hand Recruits; give your Silver Hand Recruits +1/+1 (MAW_015e)
            cards.Add("MAW_015", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2 && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "CS2_101t", SummonSide.SPELL);
                    EnchantAll(game, "MAW_015e", source, controller.BoardZone.Where(m => m.Card.Id == "CS2_101t").ToList());
                })
            }));
            cards.Add("MAW_015e", PlusPlus(1));
            // MAW_016 SPELL 4 (Paladin): reorder your deck from highest Cost to lowest Cost; draw a card
            cards.Add("MAW_016", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    controller.DeckZone.ReorderByCostDescending();
                    Generic.Draw(controller);
                })
            }));
            // MAW_017 MINION 2/?/3 (Paladin): Battlecry: if your deck has no Neutral cards, set a minion's stats to 1/1 (MAW_017e)
            cards.Add("MAW_017", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m && NoNeutralInDeck.Eval(source as IPlayable)) Enchant(game, "MAW_017e", source, m);
                })
            }) { Configure = TargetsWhen(c => !c.DeckZone.Any(p => p.Card.Class == CardClass.NEUTRAL)) });
            cards.Add("MAW_017e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1)) }));
            // MAW_018 SPELL 2 (Rogue): Secret: when your turn starts, Discover and cast a Secret from another class
            cards.Add("MAW_018", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = ComplexTask.Secret(Cust((game, controller, source, target) =>
                    {
                        var offers = Offer(game, SecretsOutsideClass(source, controller.HeroClass));
                        if (offers.Length == 0) return;
                        Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.CAST, offers, null);
                    }))
                }
            }));
            // MAW_022 MINION 2/?/4 (Priest, Dragon): Taunt. Deathrattle: copy two random cards from your opponent's hand
            cards.Add("MAW_022", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pool = controller.Opponent.HandZone.ToList();
                    for (int i = 0; i < 2 && pool.Count > 0; i++)
                    {
                        var pick = PickOne(game, pool);
                        pool.Remove(pick);
                        AddCopyToHand(game, controller, pick.Card);
                    }
                })
            }));
            // MAW_024 SPELL 4 (Druid): for the rest of the game, players draw an extra card at the start of their turn (MAW_024e3 on each player)
            cards.Add("MAW_024", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, "MAW_024e3", source, controller);
                    Enchant(game, "MAW_024e3", controller.Opponent.Hero, controller.Opponent);
                })
            }));
            cards.Add("MAW_024e2", new CardDef());
            cards.Add("MAW_024e3", new CardDef(new Power { Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = new DrawTask() } }));
            // MAW_025 MINION 1/?/2 (Druid): Choose One: Silence a minion (MAW_025a); or give a minion Immune this turn (MAW_025b, MAW_025e)
            cards.Add("MAW_025", new CardDef());
            cards.Add("MAW_025a", new CardDef(MinionTarget, new Power { PowerTask = new SilenceTask(EntityType.TARGET) }));
            cards.Add("MAW_025b", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target != null) TurnEffect(game, source, target, "MAW_025e"); })
            }));
            cards.Add("MAW_025e", new CardDef(new Power { Enchant = new Enchant(Effects.Immune) }));
            // MAW_026 SPELL 3 (Druid): Choose a minion. It goes Dormant for 3 turns (MAW_026e)
            cards.Add("MAW_026", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is Minion m) DormantRules.Make(m, 3, "MAW_026e", source); })
            }));
            cards.Add("MAW_026e", new CardDef(new Power()) { Configure = card => card.Implemented = true });
            // MAW_027 SPELL 1 (Shaman... Warrior): your opponent summons a random minion from their hand
            cards.Add("MAW_027", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var foe = controller.Opponent;
                    var pick = PickOne(game, foe.HandZone.Where(p => p is Minion).ToList());
                    if (pick == null || foe.BoardZone.IsFull) return;
                    foe.HandZone.Remove(pick);
                    var stack = new TaskStack { Playables = new List<IPlayable> { pick } };
                    new SummonTask(SummonSide.SPELL, removeFromStack: true).Process(game, foe, source, null, stack);
                })
            }));
            // MAW_029 MINION 3/?/3 (Warrior): Battlecry: if you have a weapon equipped, give it +1/+1 (MAW_029e2); otherwise draw a weapon
            cards.Add("MAW_029", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.Hero.Weapon != null) Enchant(game, "MAW_029e2", source, controller.Hero.Weapon);
                    else DrawWhere(game, controller, p => p is Weapon);
                })
            }));
            cards.Add("MAW_029e2", PlusPlus(1));
            // MAW_030 MINION 6/?/8 (Shaman): Battlecry: for each enemy minion, randomly gain Rush (MAW_030e2), Divine Shield (MAW_030e3) or Windfury (MAW_030e4)
            cards.Add("MAW_030", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = controller.Opponent.BoardZone.Count;
                    for (int i = 0; i < n; i++)
                    {
                        game.OnRandomHappened(true);
                        Enchant(game, new[] { "MAW_030e2", "MAW_030e3", "MAW_030e4" }[game.Random.Next(3)], source, source);
                    }
                })
            }));
            cards.Add("MAW_030e2", new CardDef(new Power { Enchant = new Enchant(Effects.Rush) }));
            cards.Add("MAW_030e3", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1)) }));
            cards.Add("MAW_030e4", new CardDef(new Power { Enchant = new Enchant(Effects.Windfury) }));
            // MAW_032 MINION 2/?/3 (Rogue... Neutral, Naga): Secrets can't be revealed (SecretTriggerTask asks Wave4M8CardsGen.SecretsBlocked)
            cards.Add("MAW_032", new CardDef(new Power()) { Configure = card => card.Implemented = true });
            // MAW_034 MINION 10/?/10 (Warlock... Neutral, Legendary): Battlecry: destroy your deck. This minion gains Immune (MAW_034e, MAW_034e2)
            cards.Add("MAW_034", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.DeckZone.ToList()) p.Destroy();
                    Enchant(game, "MAW_034e", source, source);
                })
            }));
            cards.Add("MAW_034e", new CardDef(new Power { Enchant = new Enchant(Effects.Immune) }));
            cards.Add("MAW_034e2", new CardDef());
            // MAW_101 MINION 6/?/6 (Mage): costs (3) less for each Secret you control
            cards.Add("MAW_101", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => 3 * p.Controller.SecretZone.Count) }));
        }

        /// <summary>The enchantment row on the minion that expires at the end of the turn.</summary>
        private static void TurnEnd(Game game, IEntity source, IEntity target, string id) => Enchant(game, id, source, target);
    }
}
