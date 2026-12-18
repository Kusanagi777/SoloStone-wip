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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M1 (CardSets.Client.AddedCards.Wave4): Descent of Dragons, Saviors of Uldum and Year of the Dragon cards,
    /// and a few older ones, whose effect wording the engine had no card for. Rows the card file already had (unscripted stubs) are
    /// scripted here and no longer in their set files; a stub the frozen legacy lists hold is behind the wave gate. Each card is
    /// written from the engine's existing card or task named in its comment. Comments: id, type, cost/attack/health, the template.
    /// </summary>
    public static class Wave4M1CardsGen
    {
        private static Dictionary<PlayReq, int> Req(params PlayReq[] reqs)
        {
            var result = new Dictionary<PlayReq, int>();
            foreach (var req in reqs) result[req] = 0;
            return result;
        }

        private static readonly Dictionary<PlayReq, int> MinionTarget = Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET);
        private static readonly Dictionary<PlayReq, int> OptionalTarget = Req(PlayReq.REQ_TARGET_IF_AVAILABLE);

        private static bool IsLackey(IEntity e) => e?.Card[GameTag.MARK_OF_EVIL] == 1;

        // A random card of the match's pool (of the hero's class when ownClass), as the pool a RandomCardTask draws from, one entity on
        // the stack.
        private static ISimpleTask RandomCardWhere(CardType type, bool ownClass, Func<Card, bool> where) => new CustomTask((game, controller, source, target, stack) =>
        {
            var pool = RandomCardTask.GetCardList(source, type, ownClass ? controller.HeroClass : CardClass.INVALID).Where(where).ToArray();
            if (pool.Length == 0) { stack.Playables = new List<IPlayable>(); return; }
            stack.Playables = new List<IPlayable> { Entity.FromCard(controller, pool.Choose(game.Random)) };
            game.OnRandomHappened(true);
        });

        private static readonly SelfCondition NoNeutralInDeck = new SelfCondition(me => !me.Controller.DeckZone.Any(p => p.Card.Class == CardClass.NEUTRAL));
        private static readonly SelfCondition OpControlsDragon = new SelfCondition(me => me.Controller.Opponent.BoardZone.Any(m => m.IsRace(Race.DRAGON)));
        private static readonly SelfCondition ControlsQuest = new SelfCondition(me => me.Controller.SecretZone.HasLegacyQuest);

        // After-play condition: the played minion has the Race
        private static SelfCondition PlayedMinionIs(Race race) => new SelfCondition(me => me.Game.CurrentEventData?.EventSource is ICharacter played && played.IsRace(race));
        private static readonly SelfCondition PlayedLackey = new SelfCondition(me => IsLackey(me.Game.CurrentEventData?.EventSource));

        // Twinspell copy of a card: the same effect (the "ts" row)
        private static CardDef Twin(CardDef def) => def;


        private static CardDef FreshScent() => new CardDef(new Dictionary<PlayReq, int>
        {
            { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.BEAST }
        }, new Power { PowerTask = new AddEnchantmentTask("YOD_005e", EntityType.TARGET) });

        private static CardDef AirRaid() => new CardDef(new Power
        {
            PowerTask = ComplexTask.Create(
                new SummonTask("CS2_101t", SummonSide.SPELL, true),
                new SummonTask("CS2_101t", SummonSide.SPELL, true),
                ComplexTask.Taunt(EntityType.STACK))
        });


        private static bool IsLackeyCard(Card card) => card[GameTag.MARK_OF_EVIL] == 1;

        // Three distinct Lackeys of the engine's list, at random
        private static Card[] LackeyOffers(Game game, Controller controller, IEntity source, TaskStack stack)
        {
            var lackeys = OfflineCardPools.ForGame(game, AddLackeyTask.Lackeys).ToArray();
            for (int i = lackeys.Length - 1; i > 0; i--)
            { int j = game.Random.Next(i + 1); var swap = lackeys[i]; lackeys[i] = lackeys[j]; lackeys[j] = swap; }
            game.OnRandomHappened(true);
            return lackeys.Take(3).ToArray();
        }

        // The card chosen in a Discover goes to the hand (as Wave2LichKing's)
        private static readonly ISimpleTask ChosenToHand = new CustomTask((g, c, s, t, stack) =>
        {
            var chosen = stack.Playables?.LastOrDefault();
            if (chosen == null) return;
            Generic.AddHandPhase(c, c.SetasideZone.Remove(chosen));
        });

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // DAL_742 MINION 8/6/6: your Windfury minions attack up to four times while this is unsilenced (CombatRules.AttackLimit); Windfury
            // from the row
            cards.Add("DAL_742", new CardDef());
            // DRG_006 SPELL 2: DRG_500's Dragon check after 3 damage to a minion, then the same damage to the enemy hero
            cards.Add("DRG_006", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.TARGET, true),
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsDragonInHand),
                    new FlagTask(true, new DamageTask(3, EntityType.OP_HERO, true)))
            }));
            // DRG_007 WEAPON 3/3/2: an immune weapon loses no Durability (Attack.cs): immune while you control a Dragon
            cards.Add("DRG_007", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(new SelfCondition(me => me.Controller.BoardZone.Any(m => m.IsRace(Race.DRAGON))), GameTag.IMMUNE)
            }));
            // DRG_022 SPELL 3: TRL_119's attack of the target against a random minion in the stack, here a neighbour of the target
            cards.Add("DRG_022", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeAdjacentTask(EntityType.TARGET),
                    new RandomTask(1, EntityType.STACK),
                    new AttackTask(EntityType.TARGET, EntityType.STACK))
            }));
            // DRG_025 WEAPON 3/2/2: after the hero attacks, Town Crier's (GIL_580) draw of a Pirate
            cards.Add("DRG_025", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsRace(Race.PIRATE))
                }
            }));
            // DRG_033 SPELL 6: draw 3; its own hand cost aura of 3 while a Dragon is in the hand (an AdaptiveCostEffect)
            cards.Add("DRG_033", new CardDef(new Power
            {
                PowerTask = new DrawTask(3),
                Aura = new AdaptiveCostEffect(p => p.Controller.HandZone.Any(h => h is ICharacter c && c.IsRace(Race.DRAGON)) ? 3 : 0)
            }));
            // DRG_034 MINION 5/4/4: draw 2 cards that did not start in the deck (SelfCondition.IsNotStartInDeck)
            cards.Add("DRG_034", new CardDef(new Power
            {
                PowerTask = ComplexTask.DrawFromDeck(2, SelfCondition.IsNotStartInDeck)
            }));
            // DRG_035 MINION 1/1/1: two Sky Pirates to the hand
            cards.Add("DRG_035", new CardDef(new Power
            {
                PowerTask = new AddCardTo("DRG_035t", EntityType.HAND, 2)
            }));
            // DRG_036 MINION 5/7/5: Deathrattle shuffles Waxadred's Candle into the deck
            cards.Add("DRG_036", new CardDef(new Power
            {
                DeathrattleTask = new AddCardTo("DRG_036t", EntityType.DECK)
            }));
            // DRG_036t SPELL 5: Casts When Drawn, summons Waxadred (DAL_582t's Topdeck definition)
            cards.Add("DRG_036t", new CardDef(new Power
            {
                TopdeckTask = new SummonTask("DRG_036"),
                PowerTask = new SummonTask("DRG_036")
            }));
            // DRG_049 MINION 2/2/2: Deathrattle gives a random Dragon in the hand DRG_049e (+2/+2)
            cards.Add("DRG_049", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(SelfCondition.IsRace(Race.DRAGON)),
                    new RandomTask(1, EntityType.STACK),
                    new AddEnchantmentTask("DRG_049e", EntityType.STACK))
            }));
            cards.Add("DRG_049e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) }));
            // DRG_056 MINION 2/2/2: after a Pirate of yours is played, summon this from the hand (KAR_205's hand trigger; the
            // card leaves the hand as BOT_267's recruit does)
            cards.Add("DRG_056", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = PlayedMinionIs(Race.PIRATE),
                    SingleTask = ComplexTask.Create(
                        new ConditionTask(EntityType.HERO, SelfCondition.IsNotBoardFull),
                        new FlagTask(true, ComplexTask.Create(
                            new IncludeTask(EntityType.SOURCE),
                            new RemoveFromHand(EntityType.STACK),
                            new SummonTask())))
                }
            }));
            // DRG_057 MINION 1/1/2: at the start of your turn gain +1 Health (DRG_057e)
            cards.Add("DRG_057", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = new AddEnchantmentTask("DRG_057e", EntityType.SOURCE)
                }
            }));
            cards.Add("DRG_057e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(1)) }));
            // DRG_058 MINION 4/2/5: +2 Attack for each Dragon in your hand (an AdaptiveEffect, as GVG_021's)
            cards.Add("DRG_058", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD,
                    p => 2 * p.Controller.HandZone.Count(h => h is ICharacter c && c.IsRace(Race.DRAGON)))
            }));
            // DRG_059 MINION 3/3/3: with a Mech, +1/+1 and Rush through DRG_059e
            cards.Add("DRG_059", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsControllingRace(Race.MECHANICAL),
                    new AddEnchantmentTask("DRG_059e", EntityType.SOURCE))
            }));
            cards.Add("DRG_059e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1), Effects.Rush) }));
            // DRG_060 MINION 3/1/3: BRM_012's count-then-enchant, over the opponent's hand
            cards.Add("DRG_060", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new CountTask(EntityType.OP_HAND),
                    new AddEnchantmentTask("DRG_060e", EntityType.SOURCE, true))
            }));
            cards.Add("DRG_060e", new CardDef(new Power { Enchant = Enchants.Enchants.AddAttackScriptTag }));
            // DRG_062 MINION 2/3/2: each Neutral card of the deck becomes a random card of your class (ChangeEntityBlock, as UNG_929)
            cards.Add("DRG_062", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var neutrals = controller.DeckZone.Where(p => p.Card.Class == CardClass.NEUTRAL).ToArray();
                    if (neutrals.Length == 0) return;
                    var pool = RandomCardTask.GetCardList(source, CardType.INVALID, controller.HeroClass);
                    if (pool.Count == 0) return;
                    foreach (var card in neutrals)
                        Generic.ChangeEntityBlock.Invoke(controller, card, pool.Choose(game.Random), false);
                    game.OnRandomHappened(true);
                })
            }));
            // DRG_063 MINION 4/4/4: with an enemy Dragon, DRG_063e (+4/+4 and Rush)
            cards.Add("DRG_063", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(OpControlsDragon, new AddEnchantmentTask("DRG_063e", EntityType.SOURCE))
            }));
            cards.Add("DRG_063e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4), Effects.Health_N(4), Effects.Rush) }));
            // DRG_064 MINION 4/3/9: three random 1-Cost minions for the opponent (BRM_... Summon for the opponent: SummonOpTask)
            cards.Add("DRG_064", new CardDef(new Power
            {
                PowerTask = ComplexTask.Repeat(ComplexTask.Create(
                    new RandomMinionTask(GameTag.COST, 1, 1, RelaSign.EQ, false, false, true),
                    new SummonOpTask()), 3)
            }));
            // DRG_071 MINION 3/4/3: Deathrattle shuffles two Albatrosses into the opponent's deck
            cards.Add("DRG_071", new CardDef(new Power
            {
                DeathrattleTask = new AddCardTo("DRG_071t", EntityType.OP_DECK, 2)
            }));
            // DRG_072 MINION 5/3/3: with a Dragon in hand, two random Murlocs
            cards.Add("DRG_072", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsDragonInHand,
                    ComplexTask.Repeat(ComplexTask.SummonRandomMinion(GameTag.CARDRACE, (int)Race.MURLOC), 2))
            }));
            // DRG_074 MINION 6/6/6: your other Mechs get DRG_074e, Stealth until your next turn (TRL_302e's removal at turn start)
            cards.Add("DRG_074", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS_NOSOURCE),
                    new FilterStackTask(SelfCondition.IsRace(Race.MECHANICAL)),
                    new AddEnchantmentTask("DRG_074e", EntityType.STACK))
            }));
            // DRG_075 MINION 5/3/5: two random 1-Cost spells of your class
            cards.Add("DRG_075", new CardDef(new Power
            {
                PowerTask = ComplexTask.Repeat(ComplexTask.Create(
                    RandomCardWhere(CardType.SPELL, true, c => c.Cost == 1), new AddStackTo(EntityType.HAND)), 2)
            }));
            // DRG_076 MINION 5/5/4: transform a friendly minion into a copy of this (TransformTask to a new DRG_076); Rush from the row
            cards.Add("DRG_076", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_FRIENDLY_TARGET, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_NONSELF_TARGET), new Power
            {
                PowerTask = new TransformTask("DRG_076", EntityType.TARGET)
            }));
            // DRG_077 MINION 6/5/5: both players draw; a drawn Dragon is summoned for its drawer
            cards.Add("DRG_077", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DrawTask(true),
                    new FilterStackTask(SelfCondition.IsRace(Race.DRAGON)),
                    new RemoveFromHand(EntityType.STACK),
                    new SummonTask(),
                    new DrawOpTask(null, true),
                    new FilterStackTask(SelfCondition.IsRace(Race.DRAGON)),
                    new RemoveFromHand(EntityType.STACK),
                    new SummonOpTask())
            }));
            // DRG_078 MINION 1/0/5: at the start of your turn, 5 damage to all minions (its own Health 5 included)
            cards.Add("DRG_078", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = new DamageTask(5, EntityType.ALLMINIONS)
                }
            }));
            // DRG_088 MINION 3/3/4: +3 Attack for each other Dread Raven (an AdaptiveEffect over the board)
            cards.Add("DRG_088", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD,
                    p => 3 * p.Controller.BoardZone.Count(m => m != p && m.Card.Id == "DRG_088"))
            }));
            // DRG_089 MINION 9/8/8: with no duplicates in the deck, two other random Dragons that cost (0) (DRG_089e)
            cards.Add("DRG_089", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsNoDupeInDeck,
                    ComplexTask.Repeat(ComplexTask.Create(
                        RandomCardWhere(CardType.MINION, false, c => c.IsRace(Race.DRAGON)),
                        new AddStackTo(EntityType.HAND),
                        new AddEnchantmentTask("DRG_089e", EntityType.STACK)), 2))
            }));
            cards.Add("DRG_089e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) }));
            // DRG_091 MINION 7/1/7: at the end of your turn fill the board with Tentacles
            cards.Add("DRG_091", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.Repeat(new SummonTask("DRG_091t", SummonSide.RIGHT), 6)
                }
            }));
            // DRG_092 MINION 2/2/3: DAL_607's draw trigger, transforming the drawn card into a random Legendary minion
            cards.Add("DRG_092", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new ChangeEntityTask(EntityType.TARGET, CardType.MINION, rarity: Rarity.LEGENDARY)
                }
            }));
            // DRG_095 MINION 6/7/6: CS2_084's Health of 1 on every enemy minion (DRG_095e)
            cards.Add("DRG_095", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.OP_MINIONS),
                    new AddEnchantmentTask("DRG_095e", EntityType.STACK))
            }));
            cards.Add("DRG_095e", new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(1)) }));
            // DRG_096 MINION 5/5/5: UNG_929's weapon-shifting hand trigger over Legendary minions, each turn a 5/5 (DRG_096e, DRG_096e2)
            cards.Add("DRG_096", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    SingleTask = ComplexTask.Create(
                        new ChangeEntityTask(EntityType.SOURCE, CardType.MINION, rarity: Rarity.LEGENDARY, removeEnchantments: true),
                        new AddEnchantmentTask("DRG_096e", EntityType.SOURCE),
                        new AddEnchantmentTask("DRG_096e2", EntityType.SOURCE))
                }
            }));
            cards.Add("DRG_096e", new CardDef(new Power
            {
                Enchant = new Enchant() { RemoveWhenPlayed = true },
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = ComplexTask.Create(
                        new ChangeEntityTask(EntityType.TARGET, CardType.MINION, rarity: Rarity.LEGENDARY, removeEnchantments: true),
                        new AddEnchantmentTask("DRG_096e", EntityType.TARGET),
                        new AddEnchantmentTask("DRG_096e2", EntityType.TARGET))
                }
            }));
            cards.Add("DRG_096e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(5)) { RemoveWhenPlayed = true } }));
            // DRG_104 MINION 3/2/5: after the third spell cast in a turn (SpellsPlayedThisTurn counts that spell), a 5/5 Elemental
            cards.Add("DRG_104", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.SpellsPlayedThisTurn(3),
                    SingleTask = new SummonTask("DRG_104t2", SummonSide.RIGHT)
                }
            }));
            // DRG_201 MINION 5/5/5: with a Dragon in hand, 3 damage to all other characters
            cards.Add("DRG_201", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsDragonInHand, new DamageTask(3, EntityType.ALL_NOSOURCE))
            }));
            // DRG_204 SPELL 3: 1 damage (Spell Damage) to a random minion, then once more for each card in the hand
            cards.Add("DRG_204", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    ComplexTask.DamageRandomTargets(1, EntityType.ALLMINIONS, 1, true),
                    new CountTask(EntityType.HAND),
                    new EnqueueNumberTask(ComplexTask.DamageRandomTargets(1, EntityType.ALLMINIONS, 1, true)))
            }));
            // DRG_207 MINION 6/2/2: a Taunt Demon with stats equal to the hand size (DRG_207t 1/1 Taunt, its tags set to the hand size)
            cards.Add("DRG_207", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int size = controller.HandZone.Count;
                    var local = new TaskStack { Playables = new List<IPlayable>() };
                    new SummonTask("DRG_207t", SummonSide.RIGHT, true).Process(game, controller, source, target, local);
                    if (local.Playables.LastOrDefault() is Minion demon && demon.Zone == controller.BoardZone)
                    {
                        demon[GameTag.ATK] = size;
                        demon[GameTag.HEALTH] = size;
                    }
                })
            }));
            // DRG_209 MINION 8/4/12: whenever your hero takes damage, a 6/6 Nether Drake (GVG_100's hero damage trigger)
            cards.Add("DRG_209", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new SummonTask("DRG_209t", SummonSide.RIGHT)
                }
            }));
            // DRG_223 MINION 5/5/5: with Overloaded Mana Crystals, 5 damage to a character (the target is asked for only while Mana Crystals are Overloaded)
            cards.Add("DRG_223", new CardDef(OptionalTarget, new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.OverloadLocked > 0),
                    new DamageTask(5, EntityType.TARGET))
            }) { Configure = card => card.TargetingAvailabilityPredicate = (controller, _) => controller.OverloadLocked > 0 });
            // DRG_224 MINION 6/5/5: two Storm Eggs, which hatch into Storm Drakes at the start of your next turn
            cards.Add("DRG_224", new CardDef(new Power
            {
                PowerTask = new SummonTask("DRG_224t", 2, SummonSide.RIGHT)
            }));
            cards.Add("DRG_224t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = new TransformTask("DRG_224t2", EntityType.SOURCE)
                }
            }));
            // DRG_231 MINION 7/7/7: with no Neutral card in the deck, five random Paladin cards
            cards.Add("DRG_231", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(NoNeutralInDeck, ComplexTask.Repeat(ComplexTask.Create(
                    new RandomCardTask(CardType.INVALID, CardClass.PALADIN), new AddStackTo(EntityType.HAND)), 5))
            }));
            // DRG_232 MINION 4/4/2: with no Neutral card in the deck, the 4/2 Truesilver Champion (DRG_232t)
            cards.Add("DRG_232", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(NoNeutralInDeck, new WeaponTask("DRG_232t"))
            }));
            // DRG_232t WEAPON 4/4/2: CS2_097's trigger restoring 3
            cards.Add("DRG_232t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new HealTask(3, EntityType.HERO)
                }
            }));
            // DRG_233 SPELL 1: +1/+2 (DRG_233e) and, holding a Dragon, Divine Shield
            cards.Add("DRG_233", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("DRG_233e", EntityType.TARGET),
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsDragonInHand),
                    new FlagTask(true, ComplexTask.DivineShield(EntityType.TARGET)))
            }));
            cards.Add("DRG_233e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) }));
            // DRG_235 MINION 3/3/3: the Deathrattle gives a random Dragon in the hand +3/+3 and this Deathrattle (DRG_235e)
            cards.Add("DRG_235", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(SelfCondition.IsRace(Race.DRAGON)),
                    new RandomTask(1, EntityType.STACK),
                    new AddEnchantmentTask("DRG_235e", EntityType.STACK))
            }));
            cards.Add("DRG_235e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(3)),
                DeathrattleTask = ComplexTask.Create(
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(SelfCondition.IsRace(Race.DRAGON)),
                    new RandomTask(1, EntityType.STACK),
                    new AddEnchantmentTask("DRG_235e", EntityType.STACK))
            }));
            // DRG_254 MINION 3/2/3: Discover a Dragon (DRG_052's); Poisonous from the row
            cards.Add("DRG_254", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(DiscoverType.DRAGON)
            }));
            // DRG_257 MINION 4/5/4: Dragons in the deck cost (2) less (DRG_257e3)
            cards.Add("DRG_257", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.DECK),
                    new FilterStackTask(SelfCondition.IsRace(Race.DRAGON)),
                    new AddEnchantmentTask("DRG_257e3", EntityType.STACK))
            }));
            cards.Add("DRG_257e3", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) }));
            // DRG_304 MINION 5/4/5: with a Dragon in hand, 3 damage to all enemy minions
            cards.Add("DRG_304", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Conditional(SelfCondition.IsDragonInHand, new DamageTask(3, EntityType.OP_MINIONS))
            }));
            // DRG_307 SPELL 3: 2 damage to all minions, only the enemy's while holding a Dragon
            cards.Add("DRG_307", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsDragonInHand,
                    new DamageTask(2, EntityType.OP_MINIONS, true),
                    new DamageTask(2, EntityType.ALLMINIONS, true))
            }));
            // DRG_311 SPELL 1: Choose One (DRG_311a summons a Treant, DRG_311b gives a minion +2 Health and Taunt)
            cards.Add("DRG_311", new CardDef());
            cards.Add("DRG_311a", new CardDef(new Power { PowerTask = new SummonTask("DRG_311t", SummonSide.SPELL) }));
            cards.Add("DRG_311b", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("DRG_311e", EntityType.TARGET),
                    ComplexTask.Taunt(EntityType.TARGET))
            }));
            cards.Add("DRG_311e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2), Effects.TauntEff) }));
            // DRG_314 SPELL 5: draw 2; costs (2) less for each Treant you control
            cards.Add("DRG_314", new CardDef(new Power
            {
                PowerTask = new DrawTask(2),
                Aura = new AdaptiveCostEffect(p => 2 * p.Controller.BoardZone.Count(m => m.Card.Name == "Treant"))
            }));
            // DRG_315 SPELL 0: every minion of the deck gets +2/+2 (DRG_315e) and, up to Cost 10, costs (1) more (DRG_315e2)
            cards.Add("DRG_315", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.DECK),
                    new FilterStackTask(SelfCondition.IsMinion),
                    new AddEnchantmentTask("DRG_315e", EntityType.STACK),
                    new FilterStackTask(SelfCondition.IsCost(10, RelaSign.LEQ)),
                    new FilterStackTask(new SelfCondition(me => me.Cost < 10)),
                    new AddEnchantmentTask("DRG_315e2", EntityType.STACK))
            }));
            cards.Add("DRG_315e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) }));
            cards.Add("DRG_315e2", new CardDef(new Power { Enchant = new Enchant(Effects.AddCost(1)) }));
            // DRG_318 SPELL 2: draw a card, then with a Dragon in hand an empty Mana Crystal
            cards.Add("DRG_318", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DrawTask(),
                    ComplexTask.Conditional(SelfCondition.IsDragonInHand, new ManaCrystalEmptyTask(1)))
            }));
            // DRG_320 MINION 9/4/12: seven Dream Portals shuffled into the deck
            cards.Add("DRG_320", new CardDef(new Power
            {
                PowerTask = new AddCardTo("DRG_320t", EntityType.DECK, 7)
            }));
            // DRG_320t SPELL 9: Casts When Drawn, summons a random Dragon
            cards.Add("DRG_320t", new CardDef(new Power
            {
                TopdeckTask = ComplexTask.SummonRandomMinion(GameTag.CARDRACE, (int)Race.DRAGON),
                PowerTask = ComplexTask.SummonRandomMinion(GameTag.CARDRACE, (int)Race.DRAGON)
            }));
            // DRG_322 MINION 6/4/4: with a Dragon in hand, DRG_322e: the next spell this turn costs (0) (EX1_612o's aura)
            cards.Add("DRG_322", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsDragonInHand, new AddEnchantmentTask("DRG_322e", EntityType.CONTROLLER))
            }));
            cards.Add("DRG_322e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.SetCost(0))
                {
                    Condition = SelfCondition.IsSpell,
                    RemoveTrigger = (TriggerType.CAST_SPELL, SelfCondition.IsSpell)
                },
                Trigger = new Trigger(TriggerType.TURN_END) { EitherTurn = true, SingleTask = RemoveEnchantmentTask.Task }
            }));
            // DRG_402 MINION 9/5/5: a copy of a friendly minion to the hand, the deck and the board (TRL_... CopyTask)
            cards.Add("DRG_402", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_FRIENDLY_TARGET, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_NONSELF_TARGET), new Power
            {
                PowerTask = ComplexTask.Create(
                    new CopyTask(EntityType.TARGET, Zone.HAND),
                    new CopyTask(EntityType.TARGET, Zone.DECK),
                    new CopyTask(EntityType.TARGET, Zone.PLAY))
            }));
            // GVG_016 MINION 5/8/8: whenever your opponent plays a card, remove the top 3 cards of your deck
            cards.Add("GVG_016", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    // Upstream 0.7.0's script: the removed cards go to the graveyard (its Dungeon Run proof checks it).
                    SingleTask = ComplexTask.Create(
                        new MoveToGraveYard(EntityType.TOPCARDFROMDECK),
                        new MoveToGraveYard(EntityType.TOPCARDFROMDECK),
                        new MoveToGraveYard(EntityType.TOPCARDFROMDECK))
                }
            }));
            // GVG_077 MINION 6/9/9: at the end of each turn, destroy this if it is your only minion
            cards.Add("GVG_077", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    Condition = new SelfCondition(me => me.Controller.BoardZone.Count == 1),
                    SingleTask = new DestroyTask(EntityType.SOURCE)
                }
            }));
            // GVG_092 MINION 3/3/2: draw a card; a drawn minion becomes a Chicken (GVG_092t)
            cards.Add("GVG_092", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DrawTask(true),
                    new FilterStackTask(SelfCondition.IsMinion),
                    new CustomTask((game, controller, source, target, stack) =>
                    {
                        // The Chicken replaces the minion whole (the enchantments and the Cost it had are gone)
                        foreach (var drawn in stack.Playables.ToArray())
                            Generic.ChangeEntityBlock.Invoke(controller, drawn, Cards.FromId("GVG_092t"), true);
                    }))
            }));
            // LOE_073 MINION 8/8/8: with another Beast, Taunt (LOE_073e); Taunt is not in the row's tags
            cards.Add("LOE_073", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.BoardZone.Any(m => m != me && m.IsRace(Race.BEAST))),
                    new AddEnchantmentTask("LOE_073e", EntityType.SOURCE))
            }));
            // LOE_118 WEAPON 1/2/3: ULDA_714's hero-damage rule (EncounterRules.HeroDamageTaken) while this weapon is equipped
            cards.Add("LOE_118", new CardDef());
            // AT_067 MINION 4/5/3: GVG_113's cleave rule
            cards.Add("AT_067", new CardDef() { Configure = card => card.Tags[CombatRules.Cleave] = 1 });

            // ULD_137 MINION 4/2/3: with a spell that costs (5) or more in the hand, two 2/2 Treants
            cards.Add("ULD_137", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.Has5PlusCostSpellInHand, new SummonTask("ULD_137t", 2, SummonSide.RIGHT))
            }));
            // ULD_139 MINION 5/5/5: with no duplicates in the deck, the hand is duplicated
            cards.Add("ULD_139", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsNoDupeInDeck, ComplexTask.Create(new IncludeTask(EntityType.HAND), new CopyTask(EntityType.STACK, Zone.HAND)))
            }));
            // ULD_156 MINION 7/2/4: with no duplicates in the deck, King Krush
            cards.Add("ULD_156", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsNoDupeInDeck, new SummonTask("ULD_156t3", SummonSide.RIGHT))
            }));
            // ULD_157 MINION 2/2/3: with a Quest, draw a card
            cards.Add("ULD_157", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(ControlsQuest, new DrawTask())
            }));
            // ULD_161 MINION 3/4/5: whenever this attacks, 3 damage to your hero
            cards.Add("ULD_161", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new DamageTask(3, EntityType.HERO)
                }
            }));
            // ULD_162 MINION 3/3/3: destroy a friendly Lackey to summon a 5/5 Demon
            cards.Add("ULD_162", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_FRIENDLY_TARGET, PlayReq.REQ_MINION_TARGET), new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (target == null || !IsLackey(target)) return;
                    target.Destroy();
                    game.DeathProcessingAndAuraUpdate();
                    new SummonTask("ULD_162t", SummonSide.RIGHT).Process(game, controller, source, target, stack);
                })
            }) { Configure = card => card.SourceTargetingPredicate = (_, target) => IsLackey(target) });
            // ULD_163 MINION 2/2/1: discard your highest-Cost card (kept in this minion's script data); its Deathrattle adds two copies
            cards.Add("ULD_163", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (controller.HandZone.IsEmpty) return;
                    int top = controller.HandZone.Max(p => p.Cost);
                    var candidates = controller.HandZone.Where(p => p.Cost == top).ToArray();
                    var chosen = candidates.Length == 1 ? candidates[0] : candidates.Choose(game.Random);
                    if (candidates.Length > 1) game.OnRandomHappened(true);
                    source[GameTag.TAG_SCRIPT_DATA_NUM_1] = chosen.Card.AssetId;
                    Generic.DiscardBlock.Invoke(controller, chosen);
                }),
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int dbf = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
                    if (dbf == 0) return;
                    new AddCardTo(Cards.FromAssetId(dbf), EntityType.HAND, 2).Process(game, controller, source, target, stack);
                })
            }));
            // ULD_167 MINION 4/3/5: whenever your hero takes damage on your turn, a random 3-Cost minion
            cards.Add("ULD_167", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.HERO,
                    Condition = SelfCondition.IsMyTurn,
                    SingleTask = ComplexTask.SummonRandomMinion(GameTag.COST, 3)
                }
            }));
            // ULD_170 MINION 3/3/3: with a Lackey, 3 damage to a character
            cards.Add("ULD_170", new CardDef(OptionalTarget, new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsControllingLackey, new DamageTask(3, EntityType.TARGET))
            }) { Configure = card => card.TargetingAvailabilityPredicate = (controller, _) => controller.BoardZone.Any(m => IsLackey(m)) });
            // ULD_182 MINION 2/2/4: at the end of your turn, 1 damage to another random friendly minion
            cards.Add("ULD_182", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.MINIONS_NOSOURCE, 1)
                }
            }));
            // ULD_189 MINION 5/3/3: double this minion's Health (ULD_189e, a doubling of its Health)
            cards.Add("ULD_189", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new GetGameTagTask(GameTag.HEALTH, EntityType.SOURCE),
                    new AddEnchantmentTask("ULD_189e", EntityType.SOURCE, true))
            }));
            cards.Add("ULD_189e", new CardDef(new Power { Enchant = Enchants.Enchants.AddHealthScriptTag }));
            // ULD_197 MINION 2/3/2: all enemy minions -2 Attack this turn (ULD_197e)
            cards.Add("ULD_197", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.OP_MINIONS),
                    new AddEnchantmentTask("ULD_197e", EntityType.STACK))
            }));
            cards.Add("ULD_197e", new CardDef(new Power
            {
                Enchant = new Enchant(ATK.Effect(EffectOperator.SUB, 2)) { IsOneTurnEffect = true }
            }));
            // ULD_198 MINION 4/3/10: at the start of your turn, shuffle this minion into your deck; Taunt from the row
            cards.Add("ULD_198", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = new MoveToDeck(EntityType.SOURCE)
                }
            }));
            // ULD_214 MINION 3/5/4: your opponent's cards cost (1) less (JAM_006e's OP_HAND aura); Reborn from the row
            cards.Add("ULD_214", new CardDef(new Power
            {
                Aura = new Aura(AuraType.OP_HAND, Effects.ReduceCost(1))
            }));
            // ULD_238 MINION 6/4/6: with no duplicates in the deck, 10 damage randomly split among enemy minions (EX1_384's enqueue)
            cards.Add("ULD_238", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsNoDupeInDeck,
                    new EnqueueTask(10, ComplexTask.DamageRandomTargets(1, EntityType.OP_MINIONS, 1)))
            }));
            // ULD_276 MINION 2/0/2: at the end of your turn, a Lackey to your hand
            cards.Add("ULD_276", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new AddLackeyTask(1)
                }
            }));
            // ULD_289 MINION 2/3/2: a random Murloc to each player's hand
            cards.Add("ULD_289", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new RandomMinionTask(GameTag.CARDRACE, (int)Race.MURLOC),
                    new AddStackTo(EntityType.HAND),
                    new RandomMinionTask(GameTag.CARDRACE, (int)Race.MURLOC, opponent: true),
                    new AddStackTo(EntityType.OP_HAND))
            }));
            // ULD_324 SPELL 4: destroy a minion, shuffle three Worthless Imps into your deck
            cards.Add("ULD_324", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DestroyTask(EntityType.TARGET),
                    new AddCardTo("ULD_324t", EntityType.DECK, 3))
            }));
            // ULD_702 MINION 5/8/8: after your opponent plays a minion, give it Reborn; Reborn from the row
            cards.Add("ULD_702", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = new SetGameTagTask(GameTag.REBORN, 1, EntityType.EVENT_SOURCE)
                }
            }));
            // ULD_703 MINION 5/0/5: at the end of your turn, with 3 of these, 5 damage to a random enemy
            cards.Add("ULD_703", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    Condition = new SelfCondition(me => me.Controller.BoardZone.Count(m => m.Card.Id == "ULD_703") >= 3),
                    SingleTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 5)
                }
            }));
            // ULD_706 MINION 6/5/5: Deathrattle: each player summons the lowest-Cost minion of their hand
            cards.Add("ULD_706", new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    foreach (var player in new[] { controller, controller.Opponent })
                    {
                        if (player.BoardZone.IsFull) continue;
                        var minions = player.HandZone.Where(p => p is Minion).ToArray();
                        if (minions.Length == 0) continue;
                        int low = minions.Min(p => p.Cost);
                        var lowest = minions.Where(p => p.Cost == low).ToArray();
                        var pick = lowest.Length == 1 ? lowest[0] : lowest.Choose(game.Random);
                        if (lowest.Length > 1) game.OnRandomHappened(true);
                        if (Generic.RemoveFromZone(player, pick))
                            Generic.SummonBlock.Invoke(game, (Minion)pick, -1, source);
                    }
                })
            }));
            // ULD_708 WEAPON 3/2/2: after your hero attacks, a Lackey to your hand
            cards.Add("ULD_708", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new AddLackeyTask(1)
                }
            }));
            // ULD_712 MINION 2/2/1: a 1/1 Locust with Rush (ULD_430t)
            cards.Add("ULD_712", new CardDef(new Power
            {
                PowerTask = new SummonTask("ULD_430t", SummonSide.RIGHT)
            }));
            // ULD_715 SPELL 1: each player equips a 2/2 Poisonous Knife
            cards.Add("ULD_715", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new WeaponTask("ULD_715t"), new WeaponTask("ULD_715t", true))
            }));
            // ULD_717 SPELL 1: destroy all your minions; for each, destroy a random enemy minion
            cards.Add("ULD_717", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int count = controller.BoardZone.Count;
                    foreach (var minion in controller.BoardZone.ToArray()) minion.Destroy();
                    for (int i = 0; i < count; i++)
                        ComplexTask.DestroyRandomTargets(1, EntityType.OP_MINIONS).Process(game, controller, source, target, new TaskStack());
                })
            }));
            // ULD_719 MINION 3/1/1: two 1/1 Desert Hares
            cards.Add("ULD_719", new CardDef(new Power
            {
                PowerTask = new SummonTask("ULD_719", 2, SummonSide.RIGHT)
            }));

            // DRG_055 MINION 4/4/2: equip a random weapon of yours that was destroyed (WeaponTask over a fresh copy from the graveyard)
            cards.Add("DRG_055", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var destroyed = controller.GraveyardZone.Where(p => p is Weapon).ToArray();
                    if (destroyed.Length == 0) return;
                    var pick = destroyed.Length == 1 ? destroyed[0] : destroyed.Choose(game.Random);
                    if (destroyed.Length > 1) game.OnRandomHappened(true);
                    var equip = new TaskStack { Playables = new List<IPlayable> { Entity.FromCard(controller, pick.Card) } };
                    new WeaponTask().Process(game, controller, source, target, equip);
                })
            }));
            // DRG_109 MINION 8/8/8: costs (1) less for each card you have played this game that did not start in your deck (the play
            // history, as WON_003's)
            cards.Add("DRG_109", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.Plays()
                    .Count(f => f.ControllerId == p.Controller.Id && f.OriginKnown && !f.StartedInDeck))
            }) { Configure = card => card.ConsumesHistory = true });
            // ULD_160 SPELL 1: Discover a Lackey (three of the Lackeys the engine hands out, offered by DiscoverThenContinueTask's own
            // offer function as Wave2LichKing's), the chosen one to the hand
            cards.Add("ULD_160", new CardDef(new Power
            {
                PowerTask = new DecisionSpellTask("wave4/ULD_160/v1",
                    new DiscoverThenContinueTask(LackeyOffers, DiscoverRealRules.PrepareDiscover),
                    ChosenToHand)
            }));
            // ULD_413 WEAPON 4/3/2: summon copies of your Totems
            cards.Add("ULD_413", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS),
                    new FilterStackTask(SelfCondition.IsRace(Race.TOTEM)),
                    new CopyTask(EntityType.STACK, Zone.PLAY))
            }));
            // YOD_009 HERO 10/30: Battlecry: all minions disappear (set aside, no Deathrattles); its Hero Power is passive
            cards.Add("YOD_009", new CardDef(new Power
            {
                PowerTask = new MoveToSetaside(EntityType.ALLMINIONS)
            }));
            cards.Add("YOD_009h", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = new CastRandomSpellTask() }
            }));
            // YOD_023 SPELL 1: Discover a Lackey, Mech, or Dragon: a random one of each, the chosen one to the hand
            cards.Add("YOD_023", new CardDef(new Power
            {
                PowerTask = new DecisionSpellTask("wave4/YOD_023/v1",
                    new DiscoverThenContinueTask((game, controller, source, stack) =>
                    {
                        var offers = new List<Card>();
                        var lackeys = OfflineCardPools.ForGame(game, AddLackeyTask.Lackeys);
                        if (lackeys.Length > 0) offers.Add(lackeys.Choose(game.Random));
                        foreach (var race in new[] { Race.MECHANICAL, Race.DRAGON })
                        {
                            var pool = RandomCardTask.GetCardList(source, CardType.MINION, race: race).Where(c => !IsLackeyCard(c) && !c.IsSameCardAs(source.Card)).ToArray();
                            if (pool.Length > 0) offers.Add(pool.Choose(game.Random));
                        }
                        game.OnRandomHappened(true);
                        return offers.ToArray();
                    }, DiscoverRealRules.PrepareDiscover),
                    ChosenToHand)
            }));
            // YOD_001 SPELL 2: Twinspell, Choose One: YOD_001b draws a card, YOD_001c summons the 3/2 Eagle (YOD_001t); the twin (YOD_001ts)
            // plays the same options (Loader/ChooseOneOptions)
            cards.Add("YOD_001", new CardDef());
            cards.Add("YOD_001ts", new CardDef());
            cards.Add("YOD_001b", new CardDef(new Power { PowerTask = new DrawTask() }));
            cards.Add("YOD_001c", new CardDef(new Power { PowerTask = new SummonTask("YOD_001t", SummonSide.SPELL) }));
            cards.Add("YOD_001t", new CardDef());
            // YOD_004 MINION 3/2/4: after a friendly Mech dies, a random Mech to the hand
            cards.Add("YOD_004", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    Condition = SelfCondition.IsRace(Race.MECHANICAL),
                    SingleTask = ComplexTask.Create(
                        new RandomMinionTask(GameTag.CARDRACE, (int)Race.MECHANICAL),
                        new AddStackTo(EntityType.HAND))
                }
            }));
            // YOD_005 SPELL 2: Twinspell, +2/+2 (YOD_005e) to a Beast
            cards.Add("YOD_005", FreshScent());
            cards.Add("YOD_005ts", FreshScent());
            cards.Add("YOD_005e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) }));
            // YOD_006 MINION 4/3/5: Stealth from the row; whenever this attacks, a Mana Crystal this turn only (CS2_...'s TempManaTask)
            cards.Add("YOD_006", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new TempManaTask(1)
                }
            }));
            // YOD_007 MINION 7/7/6: after an Elemental was played last turn, a copy of this
            cards.Add("YOD_007", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.ElementalPlayedLastTurn, new SummonTask("YOD_007", SummonSide.RIGHT))
            }));
            // YOD_012 SPELL 2: Twinspell, two Silver Hand Recruits with Taunt
            cards.Add("YOD_012", AirRaid());
            cards.Add("YOD_012ts", AirRaid());
            // YOD_013 MINION 1/1/1: Discover a spell from your deck, drawn (DiscoverEntitySource.DeckSpells; DiscoverRealRules.Open offers
            // nothing for this card without a Dragon in the hand)
            cards.Add("YOD_013", new CardDef(new Power
            {
                PowerTask = new DecisionBattlecryTask("wave4/YOD_013/v1",
                    new DiscoverThenContinueTask(DiscoverEntitySource.DeckSpells, DiscoverEntityAction.Draw))
            }));
            // YOD_014 MINION 6/4/4: damage to a minion equal to its Attack
            cards.Add("YOD_014", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET), new Power
            {
                PowerTask = ComplexTask.Create(
                    new GetGameTagTask(GameTag.ATK, EntityType.TARGET),
                    new DamageNumberTask(EntityType.TARGET))
            }));
            // YOD_015 SPELL 3: Discover a 2-Cost minion, summoned with +3 Health (YOD_015e)
            cards.Add("YOD_015", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(CardType.MINION, CardClass.INVALID, (GameTag.COST, RelaSign.EQ, 2), ChoiceAction.SUMMON,
                    new AddEnchantmentTask("YOD_015e", EntityType.TARGET))
            }));
            cards.Add("YOD_015e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(3)) }));
            // YOD_017 MINION 5/3/2: Combo, draw a card for each card played this turn before this one
            cards.Add("YOD_017", new CardDef(new Power
            {
                ComboTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int played = Math.Max(0, controller.CardsPlayedThisTurn.Count - 1);
                    for (int i = 0; i < played; i++) Generic.Draw(controller);
                })
            }));
            // YOD_022 MINION 1/1/3: after you play a minion, 1 damage to all minions
            cards.Add("YOD_022", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new DamageTask(1, EntityType.ALLMINIONS)
                }
            }));
            // YOD_024 MINION 3/2/3: whenever this takes damage, a 1/1 Boom Bot (GVG_110t)
            cards.Add("YOD_024", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new SummonTask("GVG_110t", SummonSide.RIGHT)
                }
            }));
            // YOD_025 SPELL 2: Discover a Warlock card, twice
            cards.Add("YOD_025", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DiscoverTask(CardType.INVALID, CardClass.WARLOCK),
                    new DiscoverTask(CardType.INVALID, CardClass.WARLOCK))
            }));
            // YOD_028 MINION 3/2/2: summon a 1-Cost minion from your deck
            cards.Add("YOD_028", new CardDef(new Power
            {
                PowerTask = new RecruitTask(1, SelfCondition.IsMinion, SelfCondition.IsCost(1))
            }));
            // YOD_029 MINION 5/3/4: two Ice Shards (their Freeze is the row's tag)
            cards.Add("YOD_029", new CardDef(new Power
            {
                PowerTask = new SummonTask("YOD_029t", 2, SummonSide.RIGHT)
            }));
            cards.Add("YOD_029t", new CardDef());
            // YOD_030 MINION 2/3/2: with a Quest, a Coin
            cards.Add("YOD_030", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(ControlsQuest, new AddCardTo("GAME_005", EntityType.HAND))
            }));
            // YOD_032 MINION 4/3/3: costs (1) less for each damage dealt to your opponent this turn (their hero's damage taken)
            cards.Add("YOD_032", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.Opponent.Hero.DamageTakenThisTurn)
            }));
            // YOD_033 MINION 5/5/5: the opponent's Battlecry cards cost (5) more next turn (FP1_030e's aura, over Battlecry cards)
            cards.Add("YOD_033", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("YOD_033e", EntityType.OP_CONTROLLER)
            }));
            cards.Add("YOD_033e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(5))
                {
                    Condition = SelfCondition.IsBattleCryCard,
                    RemoveTrigger = (TriggerType.TURN_END, SelfCondition.IsOpTurn)
                }
            }));
            // YOD_035 MINION 4/2/3: after you play a Lackey, a Lackey to your hand
            cards.Add("YOD_035", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = PlayedLackey,
                    SingleTask = new AddLackeyTask(1)
                }
            }));
            // YOD_036 MINION 5/6/5: with a Dragon in hand, destroy a random enemy minion
            cards.Add("YOD_036", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsDragonInHand, ComplexTask.DestroyRandomTargets(1, EntityType.OP_MINIONS))
            }));
            // YOD_038 MINION 4/2/3: Taunt from the row; with a Quest played this game (the play history), the 4/2 Parrot (YOD_038t)
            cards.Add("YOD_038", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(
                    new SelfCondition(me => me.Game.HistoryFacts.Query.Plays().Any(f => f.ControllerId == me.Controller.Id && f.DefinitionKnown && f.Definition.ReadDefinition().IsQuest)),
                    new SummonTask("YOD_038t", SummonSide.RIGHT))
            }) { Configure = card => card.ConsumesHistory = true });
            cards.Add("YOD_038t", new CardDef());
            // YOD_040 MINION 2/2/3: with a spell that costs (5) or more in the hand, 5 Armor
            cards.Add("YOD_040", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.Has5PlusCostSpellInHand, new ArmorTask(5))
            }));
            // YOD_041 SPELL 10: three 5/6 Taunt Elementals (YOD_041t); Overload from the row
            cards.Add("YOD_041", new CardDef(new Power
            {
                PowerTask = new SummonTask("YOD_041t", 3, SummonSide.SPELL)
            }));
            cards.Add("YOD_041t", new CardDef());
            // YOD_042 WEAPON 4/1/4: after you cast a spell, summon a random Legendary minion of that Cost and lose 1 Durability
            cards.Add("YOD_042", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        int cost = game.CurrentEventData?.EventSource?.Cost ?? -1;
                        var pool = RandomCardTask.GetCardList(source, CardType.MINION, rarity: Rarity.LEGENDARY).Where(c => c.Cost == cost).ToArray();
                        if (pool.Length > 0 && !controller.BoardZone.IsFull)
                        {
                            new SummonTask(SummonSide.DEFAULT, pool.Choose(game.Random)).Process(game, controller, source, target, new TaskStack());
                            game.OnRandomHappened(true);
                        }
                        new DamageWeaponTask(false, 1).Process(game, controller, source, target, new TaskStack());
                    })
                }
            }));
        }
    }
}
