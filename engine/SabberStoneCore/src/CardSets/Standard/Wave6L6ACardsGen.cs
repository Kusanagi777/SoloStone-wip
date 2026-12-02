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
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L6, part A: Alterac Valley heroes and spells, and the older cards that reuse a script of an earlier batch.</summary>
    public static class Wave6L6ACardsGen
    {
        private static readonly string[] ImprovedSecrets = { "AV_113t1", "AV_113t2", "AV_113t3", "AV_113t7", "AV_113t8", "AV_113t9" };

        private static Action<Game, Controller, IEntity, IPlayable, int[]> TavishPick;
        private static Action<Game, Controller, IEntity, IPlayable, int[]> BrukanFirst;
        private static Action<Game, Controller, IEntity, IPlayable, int[]> BrukanSecond;

        private static readonly string[] Invocations = { "AV_258t", "AV_258t2", "AV_258t3", "AV_258t4" };
        private static readonly string[] InvocationPowers = { "AV_258pt", "AV_258p2", "AV_258pt3", "AV_258pt4" };

        /// <summary>The Improved Secrets of the pool that the controller does not hold yet (a Discover offers only cards that can be cast).</summary>
        private static Card[] TavishOffer(Game game, Controller controller) =>
            Offer(game, ImprovedSecrets.Select(Cards.FromId).Where(c => !controller.SecretZone.HasSameCard(c)));

        private static void OfferSecret(Game game, Controller controller, IEntity source, int left)
        {
            var offers = TavishOffer(game, controller);
            if (offers.Length == 0) return;
            Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.CAST, offers, left > 1 ? FollowUp(TavishPick, new[] { left - 1 }) : null);
            if (controller.Choice != null) game.Facts.MarkDiscover(controller);
        }

        /// <summary>Applies the effect of an Invocation (the Elements of Bru'kan).</summary>
        private static void Invoke(Game game, Controller controller, IEntity source, string spellId)
        {
            switch (spellId)
            {
                case "AV_258t": // Earth: two 2/3 Elementals with Taunt
                    for (int i = 0; i < 2; i++) Summon(game, controller, source, "AV_258t6", SummonSide.SPELL);
                    break;
                case "AV_258t2": // Water: restore 6 Health to all friendly characters
                    foreach (var c in FriendlyCharacters(controller).ToList()) c.TakeHeal((IPlayable)source, 6);
                    break;
                case "AV_258t3": // Fire: 6 damage to the enemy hero
                    Generic.DamageCharFunc((IPlayable)source, controller.Opponent.Hero, 6, true);
                    break;
                case "AV_258t4": // Lightning: 2 damage to all enemy minions
                    foreach (var m in controller.Opponent.BoardZone.ToList()) Generic.DamageCharFunc((IPlayable)source, m, 2, true);
                    break;
            }
        }

        private static void OfferElements(Controller controller, IEntity source, string[] ids, Action<Game, Controller, IEntity, IPlayable, int[]> follow, int[] data) =>
            Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
                ids.Select(Cards.FromId).ToArray(), FollowUp(follow, data));

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ---- the scripts of earlier batches, for the older ids ----
            // DRG_037 Flik Skyshiv, DRG_090 Murozond the Infinite, GIFT_04 Arthas's Gift, TOY_101 Night Elf Huntress: as their Core copies (batch L5)
            cards.Add("DRG_037", cards["CORE_DRG_037"]);
            cards.Add("DRG_090", cards["CORE_DRG_090"]);
            cards.Add("GIFT_04", cards["CORE_GIFT_04"]);
            cards.Add("TOY_101", cards["CORE_TOY_101"]);
            // LEG_CS3_001 Aegwynn, the Guardian: Spell Damage +2; the next minion you draw inherits it (CS3_001, batch L5)
            cards.Add("LEG_CS3_001", cards["CS3_001"]);

            // AT_034 Poisoned Blade: a Hero Power that equips a weapon gives it +1 Attack instead of replacing it (as WON_318)
            cards.Add("AT_034", new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.HeroPowerBuffsWeapon = true; } });

            // ---- AV_113 Beaststalker Tavish ----
            // AV_113 HERO 6 (Hunter, Legendary): Battlecry: Discover and cast 2 Improved Secrets (the second offer holds no Secret already in play)
            TavishPick = Follow("AV_113", (game, controller, source, chosen, data) => OfferSecret(game, controller, source, data[0]));
            cards.Add("AV_113", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => OfferSecret(game, controller, source, 2))
            }));
            // AV_113p HEROPOWER 2: summon an Animal Companion
            cards.Add("AV_113p", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var roster = CompanionRules.Roster(controller);
                    game.OnRandomHappened(true);
                    Summon(game, controller, source, roster[game.Random.Next(roster.Length)], SummonSide.RIGHT);
                })
            }));
            // AV_113t1 Improved Explosive Trap: when your hero is attacked, 3 damage to all enemies
            cards.Add("AV_113t1", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    Condition = SelfCondition.IsProposedDefender(CardType.HERO),
                    SingleTask = ComplexTask.Secret(new DamageTask(3, EntityType.ENEMIES, true))
                }
            }));
            // AV_113t2 Improved Freezing Trap: when an enemy minion attacks, return it to its owner's hand; it costs (4) more (AV_113t2e)
            cards.Add("AV_113t2", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.OP_MINIONS,
                    SingleTask = ComplexTask.Create(
                        new ConditionTask(EntityType.TARGET, SelfCondition.IsNotDead),
                        new FlagTask(true, ComplexTask.Secret(
                            new ReturnHandTask(EntityType.TARGET),
                            new AddAuraEffect(Effects.AddCost(4), EntityType.TARGET))))
                }
            }));
            cards.Add("AV_113t2e", new CardDef());
            // AV_113t3 Improved Snake Trap: when one of your minions is attacked, summon three 2/2 Snakes
            cards.Add("AV_113t3", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    Condition = SelfCondition.IsProposedDefender(CardType.MINION),
                    SingleTask = ComplexTask.Secret(new SummonTask("AV_113t3t2", 3))
                }
            }));
            cards.Add("AV_113t3t2", new CardDef());
            // AV_113t7 Improved Pack Tactics: when a friendly minion is attacked, summon two 3/3 copies (BT_203e sets 3/3)
            cards.Add("AV_113t7", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    Condition = SelfCondition.IsProposedDefender(CardType.MINION),
                    SingleTask = ComplexTask.Secret(
                        new SummonCopyTask(EntityType.EVENT_TARGET, false, true, SummonSide.SPELL),
                        new SummonCopyTask(EntityType.EVENT_TARGET, false, true, SummonSide.SPELL),
                        new AddEnchantmentTask("BT_203e", EntityType.STACK))
                }
            }));
            // AV_113t8 Improved Open the Cages: when your turn starts and you control two minions, summon two Animal Companions
            cards.Add("AV_113t8", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    EitherTurn = true,
                    Condition = SelfCondition.IsMyTurn + SelfCondition.IsBoardCount(2),
                    SingleTask = ComplexTask.Secret(new CustomTask((game, controller, source, target, stack) =>
                    {
                        var roster = CompanionRules.Roster(controller);
                        for (int i = 0; i < 2; i++)
                        {
                            game.OnRandomHappened(true);
                            Summon(game, controller, source, roster[game.Random.Next(roster.Length)], SummonSide.SPELL);
                        }
                    }))
                }
            }));
            // AV_113t9 Improved Ice Trap: when your opponent casts a spell, return it to their hand instead; it costs (2) more (AV_113t9e)
            cards.Add("AV_113t9", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.CAST_SPELL)
                {
                    SingleTask = ComplexTask.Secret(
                        new SetGameTagTask(GameTag.CANT_PLAY, 1, EntityType.TARGET),
                        Cust((game, controller, source, target) =>
                        {
                            if (target == null || controller.Opponent.HandZone.IsFull) return;
                            var copy = Entity.FromCard(controller.Opponent, target.Card);
                            Generic.AddHandPhase.Invoke(controller.Opponent, copy);
                            Enchant(game, "AV_113t9e", source, copy);
                        }),
                        new FuncNumberTask((IPlayable p) =>
                        {
                            Trigger.InvalidateAll(p.Game);
                            return 0;
                        })),
                    FastExecution = true,
                }
            }));
            cards.Add("AV_113t9e", new CardDef(new Power { Enchant = new Enchant(Effects.AddCost(2)) }));

            // ---- AV_115 Amplified Snowflurry ----
            // AV_115 MINION 2 2/2 (Mage, Elemental): Battlecry: your next Hero Power costs (0) and Freezes its target (AV_115e5; Wave6Rules.AfterHeroPowerEffect)
            cards.Add("AV_115", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Enchant(game, "AV_115e5", source, controller))
            }));
            cards.Add("AV_115e5", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0)) { RemoveTrigger = (TriggerType.INSPIRE, null) }
            }));

            // ---- AV_202 Rokara, the Valorous ----
            // AV_202 HERO 7 (Warrior, Legendary): Battlecry: equip a 5/2 Unstoppable Force
            cards.Add("AV_202", new CardDef(new Power { PowerTask = new WeaponTask("AV_202t2") }));
            // AV_202p HEROPOWER 2: deal 2 damage. Honorable Kill: gain 1-4 Armor
            cards.Add("AV_202p", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, 2, false);
                }),
                HonorableKillTask = Cust((game, controller, source, victim) =>
                {
                    game.OnRandomHappened(true);
                    new ArmorTask(game.Random.Next(1, 5)).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            // AV_202t2 WEAPON 7 (5/2): after you attack a minion, smash it into the enemy hero: the minion deals damage equal to its Attack to the enemy hero
            cards.Add("AV_202t2", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(game.CurrentEventData?.EventTarget is Minion smashed) || smashed.Controller == controller || smashed.ToBeDestroyed || smashed.Health <= 0 || smashed.Zone != smashed.Controller.BoardZone) return;
                        int damage = smashed.AttackDamage;
                        if (damage > 0) Generic.DamageCharFunc(smashed, smashed.Controller.Hero, damage, false);
                    })
                }
            }));

            // ---- AV_204 Kurtrus, Demon-Render ----
            // AV_204 HERO 6 (Demon Hunter, Legendary): Battlecry: summon two Demons with Rush (AV_204t2) that have 1 Attack and 4 Health, and +1 Attack for each time your hero attacked this game
            cards.Add("AV_204", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int attacks = game.HistoryFacts.Query.Events<AttackStartedFact>().Count(f => f.AttackerType == CardType.HERO && f.ControllerId == controller.Id);
                    for (int i = 0; i < 2; i++)
                    {
                        var demon = Summon(game, controller, source, "AV_204t2", SummonSide.SPELL);
                        if (demon != null && attacks > 0) Enchant(game, "TTN_811e1", source, demon, attacks, 0);
                    }
                })
            }) { Configure = card => card.ConsumesHistory = true });
            cards.Add("AV_204t2", new CardDef());
            // AV_204p HEROPOWER 1: +2 Attack this turn. After a friendly minion attacks, refresh this (AV_204e carries that for the turn)
            cards.Add("AV_204p", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "AV_204e", source, controller.Hero)) }));
            cards.Add("AV_204e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true },
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me is Minion),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var power = controller.Hero.HeroPower;
                        if (power != null && power.Card.Id == "AV_204p") power.IsExhausted = false;
                    })
                }
            }));

            // ---- AV_205 Wildheart Guff ----
            // AV_205 HERO 5 (Druid, Legendary): Battlecry: set your maximum Mana to 20, gain an empty Mana Crystal and draw a card
            cards.Add("AV_205", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    controller[GameTag.MAXRESOURCES] = 20;
                    Generic.ChangeManaCrystal.Invoke(controller, 1, false);
                    Generic.Draw(controller);
                })
            }));
            // AV_205p HEROPOWER 2: Choose One: draw a card (AV_205pb); or gain an empty Mana Crystal (AV_205a)
            cards.Add("AV_205p", new CardDef());
            cards.Add("AV_205pb", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Generic.Draw(controller)) }));
            cards.Add("AV_205a", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Generic.ChangeManaCrystal.Invoke(controller, 1, false)) }));

            // ---- AV_206 Lightforged Cariel ----
            // AV_206 HERO 8 (Paladin, Legendary): Battlecry: deal 2 damage to all enemies. Equip a 2/5 Immovable Object
            cards.Add("AV_206", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new DamageTask(2, EntityType.ENEMIES, true), new WeaponTask("AV_146"))
            }));
            // AV_206p HEROPOWER 2: give a random minion in your hand +4/+4
            cards.Add("AV_206p", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                    if (pick != null) Enchant(game, "AV_206pe", source, pick);
                })
            }));
            cards.Add("AV_206pe", PlusPlus(4));
            // AV_146 WEAPON 7 (2/5, Paladin, Legendary): doesn't lose Durability; your hero takes half damage, rounded up
            cards.Add("AV_146", new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.ImmovableObject = true; } });

            // ---- AV_258 Bru'kan of the Elements ----
            // AV_258 HERO 8 (Shaman, Legendary): Battlecry: choose 2 of 4 Invocations and resolve them; your Hero Power becomes one of the other 2 and swaps to another one at each of your turn starts
            BrukanFirst = Follow("AV_258", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                Invoke(game, controller, source, chosen.Card.Id);
                int first = Array.IndexOf(Invocations, chosen.Card.Id);
                OfferElements(controller, source, Invocations.Where(i => i != chosen.Card.Id).ToArray(), BrukanSecond, new[] { first });
            });
            BrukanSecond = Follow("AV_258b", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                Invoke(game, controller, source, chosen.Card.Id);
                int first = data[0], second = Array.IndexOf(Invocations, chosen.Card.Id);
                var rest = Enumerable.Range(0, 4).Where(i => i != first && i != second).ToList();
                game.OnRandomHappened(true);
                int pick = rest[game.Random.Next(rest.Count)];
                new ReplaceHeroPower(Cards.FromId(InvocationPowers[pick])).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
            });
            cards.Add("AV_258", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => OfferElements(controller, source, Invocations, BrukanFirst, new int[0]))
            }));
            // The four Invocation powers (each swaps to another one at the start of its owner's turn: Wave6Rules.RotateHeroPower)
            cards.Add("AV_258pt", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => { for (int i = 0; i < 2; i++) Summon(game, controller, source, "AV_258t6", SummonSide.RIGHT); }) })
            { Configure = card => card.RotatesEachTurn = true });
            cards.Add("AV_258p2", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => { foreach (var c in FriendlyCharacters(controller).ToList()) c.TakeHeal((IPlayable)source, 6); }) })
            { Configure = card => card.RotatesEachTurn = true });
            cards.Add("AV_258pt3", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Generic.DamageCharFunc((IPlayable)source, controller.Opponent.Hero, 6, false)) })
            { Configure = card => card.RotatesEachTurn = true });
            cards.Add("AV_258pt4", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => { foreach (var m in controller.Opponent.BoardZone.ToList()) Generic.DamageCharFunc((IPlayable)source, m, 2, false); }) })
            { Configure = card => card.RotatesEachTurn = true });
            cards.Add("AV_258p", new CardDef());
            cards.Add("AV_258pt7", new CardDef());
            cards.Add("AV_258t6", new CardDef());
            foreach (var id in Invocations) cards.Add(id, new CardDef());

            // ---- AV_283 Rune of the Archmage ----
            // AV_283 SPELL 9 (Mage): cast 20 Mana worth of Mage spells at enemies (random spells that cost no more than what is left; enemies are preferred as targets)
            cards.Add("AV_283", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, CardClass.MAGE, c => c.Cost >= 1 && c.Collectible && !c.IsQuest && c.Id != "AV_283").ToList();
                    int left = 20, guard = 0;
                    while (left > 0 && guard++ < 60 && game.State != State.COMPLETE)
                    {
                        var fits = pool.Where(c => c.Cost <= left).ToList();
                        if (fits.Count == 0) break;
                        var pick = PickOne(game, fits);
                        left -= pick.Cost;
                        Recast(game, controller, pick, 0, null, true);
                    }
                })
            }));

            // ---- AV_405 Contraband Stash ----
            // AV_405 SPELL 5 (Rogue): replay 5 cards from other classes that you played this game (neutral cards are of no class)
            cards.Add("AV_405", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var own = controller.HeroClass;
                    var plays = game.HistoryFacts.Query.Plays().Where(f => f.ControllerId == controller.Id && f.DefinitionKnown).Select(FactCard)
                        .Where(c => Wave6L1CardsGen.Playable(c) && !c.IsSameCardAs(source.Card) && c.Class != CardClass.NEUTRAL && c.Class != own && c.Class != CardClass.INVALID).ToList();
                    for (int i = 0; i < 5 && plays.Count > 0; i++)
                    {
                        var pick = PickOne(game, plays);
                        plays.Remove(pick);
                        Wave6L1CardsGen.Replay(game, controller, source, pick);
                    }
                })
            }) { Configure = card => card.ConsumesHistory = true });
        }
    }
}
