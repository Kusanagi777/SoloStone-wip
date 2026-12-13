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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M3: Madness at the Darkmoon Faire and Year of the Pegasus mini-set (see <see cref="Wave4M3CardsGen"/>).
    /// Comments: id, type, cost/attack/health, the template.
    /// </summary>
    public static class Wave4M3DarkmoonCardsGen
    {
        private static ISimpleTask Outcast(ISimpleTask task) => ComplexTask.Create(
            new ConditionTask(EntityType.SOURCE, new SelfCondition(p => OutcastRules.PlayedFromEdge(p))),
            new FlagTask(true, task));

        private static readonly Dictionary<PlayReq, int> FriendlyDemonTarget = Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_FRIENDLY_TARGET,
            PlayReq.REQ_MINION_TARGET, PlayReq.REQ_TARGET_WITH_RACE);

        // The minion cards of the match's pool, a random one at a time
        private static Card RandomMinionCard(Game game, IEntity source, Func<Card, bool> where = null)
        {
            var pool = RandomCardTask.GetCardList(source, CardType.MINION, CardClass.INVALID).Where(c => where == null || where(c)).ToArray();
            if (pool.Length == 0) return null;
            game.OnRandomHappened(true);
            return pool.Choose(game.Random);
        }

        // The mark of the Illidari of Expendable Performers: the id of the DMF_224e enchantment that watches them
        private const GameTag IllidariMark = (GameTag)35101;

        // A row that only holds a name and text (an enchantment whose rule is read elsewhere, or a spell the Wheel names): an empty Power, as Wave2's DMF_056e
        private static CardDef Held() => new CardDef() { Configure = card => card.Power = new Power() };

        private static IEnumerable<Controller> Both(Controller c) => new[] { c, c.Opponent };

        private static readonly string[] Wheel = { "DMF_004t1", "DMF_004t2", "DMF_004t3", "DMF_004t4", "DMF_004t5", "DMF_004t6" };

        // The result of the Wheel of Yogg-Saron, run as Yogg-Saron (the spells of the Wheel are the rows' names only)
        private static void SpinWheel(Game game, Controller controller, IEntity source)
        {
            int result = game.Random.Next(Wheel.Length);
            game.OnRandomHappened(true);
            switch (result)
            {
                case 0: // Mysterybox: a random spell for every spell cast this game
                    for (int i = controller.NumSpellsPlayedThisGame; i > 0 && game.State != State.COMPLETE; i--) CastRandom(game, controller, source, c => true);
                    break;
                case 1: // Hand of Fate: the hand is filled with random spells that cost (0) this turn
                    while (!controller.HandZone.IsFull)
                    {
                        var pool = RandomCardTask.GetCardList(source, CardType.SPELL, CardClass.INVALID).Where(c => !c.IsUngeneratedQuest && !c.HideStat).ToArray();
                        if (pool.Length == 0) break;
                        var spell = Entity.FromCard(controller, pool.Choose(game.Random));
                        game.OnRandomHappened(true);
                        Generic.AddHandPhase.Invoke(controller, spell);
                        Enchant(game, "DMF_004t1e", source, spell);
                    }
                    break;
                case 2: // Curse of Flesh: both boards are filled with random minions, mine get Rush
                    foreach (var side in Both(controller))
                    {
                        while (!side.BoardZone.IsFull)
                        {
                            var card = RandomMinionCard(game, source);
                            if (card == null) break;
                            var minion = side == controller ? Summon(game, controller, source, card.Id, SummonSide.SPELL) : SummonFor(game, controller, source, card.Id);
                            if (minion == null) break;
                            if (side == controller) minion[GameTag.RUSH] = 1;
                        }
                    }
                    break;
                case 3: // Mindflayer Goggles: control three random enemy minions
                    new TaskStack();
                    ComplexTask.Create(new IncludeTask(EntityType.OP_MINIONS), new RandomTask(3, EntityType.STACK), new ControlTask(EntityType.STACK))
                        .Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                    break;
                case 4: // Devouring Hunger: all other minions die, Yogg-Saron gains their Attack and Health
                    {
                        int attack = 0, health = 0;
                        foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => m != source).ToArray())
                        {
                            attack += m.AttackDamage; health += m.Health;
                            m.Destroy();
                        }
                        if (attack > 0 || health > 0)
                            new ApplyEffectTask(EntityType.SOURCE, Effects.Attack_N(attack), Effects.Health_N(health))
                                .Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                    }
                    break;
                default: // Rod of Roasting: Pyroblast at random targets until a hero dies
                    for (int i = 0; i < 400 && game.State != State.COMPLETE; i++)
                    {
                        var targets = new List<ICharacter> { controller.Hero, controller.Opponent.Hero };
                        targets.AddRange(controller.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable));
                        targets.AddRange(controller.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable));
                        var target = targets[game.Random.Next(targets.Count)];
                        game.OnRandomHappened(true);
                        var pyroblast = (Spell)Entity.FromCard(controller, Cards.FromId("EX1_279"));
                        game.TaskQueue.StartEvent();
                        Generic.CastSpell.Invoke(controller, game, pyroblast, target, 0);
                        game.DeathProcessingAndAuraUpdate();
                        game.TaskQueue.EndEvent();
                        if (controller.Hero.Health <= 0 || controller.Opponent.Hero.Health <= 0 || controller.Hero.ToBeDestroyed || controller.Opponent.Hero.ToBeDestroyed) break;
                    }
                    break;
            }
        }

        // DMF_075a/a2: the Guess the Weight comparison, the cost of the card drawn first against the next one
        private static void GuessWeight(Game game, Controller controller, bool more)
        {
            var first = controller.LastCardDrawn != 0 && game.IdEntityDic.TryGetValue(controller.LastCardDrawn, out var f) ? f : null;
            var next = controller.DeckZone.IsEmpty ? null : controller.DeckZone.TopCard;
            if (first == null || next == null) return;
            bool right = more ? next.Cost > first.Cost : next.Cost < first.Cost;
            if (right) Generic.Draw(controller);
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Neutral(cards);
            ClassCardsOne(cards);
            ClassCardsTwo(cards);
            Mini(cards);
        }

        private static void Neutral(Dictionary<string, CardDef> cards)
        {
            // DMF_002 MINION 9/5/5: resurrect a friendly minion of each minion type (the dead of the graveyard, as DiscoverType.DIED_THIS_GAME reads it)
            cards.Add("DMF_002", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var dead = controller.GraveyardZone.Where(p => p.ToBeDestroyed && p.Card.Type == CardType.MINION && !ShrineRules.IsCorpse(p)).ToList();
                    foreach (var race in MinionTypes)
                    {
                        if (controller.BoardZone.IsFull) return;
                        var options = dead.Where(p => p.Card.IsRace(race)).ToList();
                        if (options.Count == 0) continue;
                        var pick = options.Count == 1 ? options[0] : options.Choose(game.Random);
                        if (options.Count > 1) game.OnRandomHappened(true);
                        dead.Remove(pick);
                        Summon(game, controller, source, pick.Card.Id);
                    }
                })
            }));
            // DMF_004 MINION 10/7/5: with 10 spells cast this game, one result of the Wheel of Yogg-Saron (its six spells are rows)
            cards.Add("DMF_004", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.NumSpellsPlayedThisGame >= 10),
                    new CustomTask((game, controller, source, target, stack) => SpinWheel(game, controller, source)))
            }));
            foreach (string id in new[] { "DMF_004t1", "DMF_004t2", "DMF_004t3", "DMF_004t4", "DMF_004t5", "DMF_004t6" }) cards.Add(id, Held());
            cards.Add("DMF_004t1e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { IsOneTurnEffect = true } }));
            cards.Add("DMF_004t5e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(0)) }));
            // DMF_065 MINION 3/2/3: two Bananas (DMF_065t) for each player
            cards.Add("DMF_065", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new AddCardTo("DMF_065t", EntityType.HAND, 2), new AddCardTo("DMF_065t", EntityType.OP_HAND, 2))
            }));
            cards.Add("DMF_065e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) }));
            cards.Add("DMF_065t", new CardDef(MinionTarget, new Power { PowerTask = new AddEnchantmentTask("DMF_065e", EntityType.TARGET) }));
            // DMF_069 MINION 6/6/6 (Mech): Rush; the Deathrattle draws a minion and gives it +3/+3
            cards.Add("DMF_069", new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var minions = controller.DeckZone.Where(p => p is Minion).ToList();
                    if (minions.Count == 0) return;
                    var pick = minions.Count == 1 ? minions[0] : minions.Choose(game.Random);
                    if (minions.Count > 1) game.OnRandomHappened(true);
                    var drawn = Generic.Draw(controller, pick);
                    if (drawn != null && drawn.Zone == controller.HandZone) Enchant(game, "DMF_069e", source, drawn);
                })
            }));
            cards.Add("DMF_069e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) }));
            // DMF_075 SPELL 2: draw a card; the guess (DMF_075a more, DMF_075a2 less) draws the next card when it is right, as the cost shows
            cards.Add("DMF_075", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new DrawTask(), new CustomTask((game, controller, source, target, stack) =>
                {
                    if (controller.DeckZone.IsEmpty || controller.LastCardDrawn == 0) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.CAST,
                        new[] { Cards.FromId("DMF_075a"), Cards.FromId("DMF_075a2") }, null);
                }))
            }));
            cards.Add("DMF_075a", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) => GuessWeight(game, controller, true))
            }));
            cards.Add("DMF_075a2", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) => GuessWeight(game, controller, false))
            }));
            // DMF_079 MINION 2/3/2: MIS-style cast of a Secret from the deck (ComplexTask.PutSecretFromDeck, as Mad Scientist)
            cards.Add("DMF_079", new CardDef(new Power { PowerTask = ComplexTask.PutSecretFromDeck }));
            // DMF_081 MINION 4/4/3: Taunt; a random 4-Cost minion into the opponent's hand
            cards.Add("DMF_081", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new RandomMinionTask(GameTag.COST, 4, 1, RelaSign.EQ, false, false, true), new AddStackTo(EntityType.OP_HAND))
            }));
            // DMF_202 MINION 3/3/5: a 1/1 Rider with Rush (DMF_523t) for each minion in the hand
            cards.Add("DMF_202", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int count = controller.HandZone.Count(p => p is Minion);
                    for (int i = 0; i < count && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "DMF_523t");
                })
            }));
            // DMF_125 MINION 1/1/1: the lowest-Cost card of the hand is shuffled into the deck, then a card is drawn
            cards.Add("DMF_125", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (!controller.HandZone.IsEmpty)
                    {
                        int lowest = controller.HandZone.Min(p => p.Cost);
                        var options = controller.HandZone.Where(p => p.Cost == lowest).ToList();
                        var pick = options.Count == 1 ? options[0] : options.Choose(game.Random);
                        if (options.Count > 1) game.OnRandomHappened(true);
                        if (Generic.RemoveFromZone.Invoke(controller, pick)) Generic.ShuffleIntoDeck(controller, source, pick);
                    }
                    Generic.Draw(controller);
                })
            }));
            // DMF_520 MINION 2/2/2: after you summon a Rush minion, +2 Attack (DMF_520e)
            cards.Add("DMF_520", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    Condition = SelfCondition.HasRush,
                    SingleTask = new AddEnchantmentTask("DMF_520e", EntityType.TARGET)
                }
            }));
            cards.Add("DMF_520e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // DMF_229 MINION 3/4/3 (Demon Hunter): draw a card; playing it this turn gives the hero +4 Attack this turn (DMF_229e2 on you holds the card's id)
            cards.Add("DMF_229", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var drawn = Generic.Draw(controller);
                    if (drawn != null && drawn.Zone == controller.HandZone) Enchant(game, "DMF_229e2", source, controller, drawn.Id);
                })
            }));
            cards.Add("DMF_229e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4)) { IsOneTurnEffect = true } }));
            cards.Add("DMF_229e2", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (!(source is Enchantment e) || target == null || e.ScriptTag1 != target.Id) return;
                        Enchant(game, "DMF_229e", e, controller.Hero);
                        e.Remove();
                    })
                }
            }));
            // DMF_254 C'Thun, the Shattered is left out: its pieces and Start of Game (see the report)
        }

        private static void ClassCardsOne(Dictionary<string, CardDef> cards)
        {
            // DMF_053 MINION 8/8/9 (Priest): at the end of your turn a 5/5 copy of a minion of your deck (DMF_053e sets 5/5)
            cards.Add("DMF_053", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        var minions = controller.DeckZone.Where(p => p is Minion).ToList();
                        if (minions.Count == 0 || controller.BoardZone.IsFull) return;
                        var pick = minions.Count == 1 ? minions[0] : minions.Choose(game.Random);
                        if (minions.Count > 1) game.OnRandomHappened(true);
                        SummonWith(game, controller, source, pick.Card, "DMF_053e");
                    })
                }
            }));
            cards.Add("DMF_053e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(5)) }));
            // DMF_055 SPELL 8 (Priest): a 10/10 copy of a minion of your deck (DMF_055e sets 10/10)
            cards.Add("DMF_055", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var minions = controller.DeckZone.Where(p => p is Minion).ToList();
                    if (minions.Count == 0 || controller.BoardZone.IsFull) return;
                    var pick = minions.Count == 1 ? minions[0] : minions.Choose(game.Random);
                    if (minions.Count > 1) game.OnRandomHappened(true);
                    SummonWith(game, controller, source, pick.Card, "DMF_055e", SummonSide.SPELL);
                })
            }));
            cards.Add("DMF_055e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(10)) }));
            // DMF_058 SPELL 2 (Druid): the next spell this turn casts twice (RepeatRules.Grant, as Tyrande's; the row ends with the turn)
            cards.Add("DMF_058", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) => RepeatRules.Grant(controller, (IPlayable)source, "DMF_058e"))
            }));
            cards.Add("DMF_058e", Held());
            cards.Add("DMF_058o", Held());
            // DMF_733 MINION 3/2/3 (Druid): Solar Eclipse and Lunar Eclipse (DMF_057) to the hand
            cards.Add("DMF_733", new CardDef(new Power
            {
                // a Core copy (CORE_DMF_733) adds the Core copies of the two Eclipses
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    string prefix = source.Card.Id.StartsWith("CORE_") ? "CORE_" : "";
                    foreach (string id in new[] { "DMF_058", "DMF_057" })
                        new AddCardTo(prefix + id, EntityType.HAND).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            // DMF_734 MINION 4/4/5 (Druid): Taunt; the Deathrattle gives a random friendly minion "Deathrattle: Summon Greybough" (DMF_734e)
            cards.Add("DMF_734", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS),
                    new RandomTask(1, EntityType.STACK),
                    // the enchantment remembers which card it came from (the Core copy summons itself)
                    new CustomTask((game, controller, source, target, stack) =>
                    {
                        foreach (var p in stack.Playables) Enchant(game, "DMF_734e", source, p, source.Card.AssetId);
                    }))
            }));
            cards.Add("DMF_734e", new CardDef(new Power
            {
                // "Summon Greybough": the card that gave the Deathrattle (the Core copy summons itself)
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                    Summon(game, controller, source, Cards.FromAssetId(((target as Enchantment) ?? (source as Enchantment))?.ScriptTag1 ?? 0)?.Id ?? "DMF_734", SummonSide.DEATHRATTLE))
            }));
            // DMF_084 SPELL 8 (Hunter): three friendly Deathrattle minions that died this game, at random
            cards.Add("DMF_084", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var dead = controller.GraveyardZone.Where(p => p.ToBeDestroyed && p.Card.Type == CardType.MINION && p.Card[GameTag.DEATHRATTLE] == 1
                        && !ShrineRules.IsCorpse(p)).ToList();
                    for (int i = 0; i < 3 && dead.Count > 0 && !controller.BoardZone.IsFull; i++)
                    {
                        var pick = dead.Count == 1 ? dead[0] : dead.Choose(game.Random);
                        if (dead.Count > 1) game.OnRandomHappened(true);
                        dead.Remove(pick);
                        Summon(game, controller, source, pick.Card.Id, SummonSide.SPELL);
                    }
                })
            }));
            // DMF_085 MINION 8/7/5 (Hunter, Mech): the Deathrattle fires four missiles of 2 damage at random enemies (DMF_103's loop)
            cards.Add("DMF_085", new CardDef(new Power
            {
                DeathrattleTask = new EnqueueTask(4, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 2))
            }));
            // DMF_086 SPELL 3 (Hunter): a 3/3 Strider (DMF_086e), again for each Secret you control
            cards.Add("DMF_086", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int count = 1 + controller.SecretZone.Count;
                    for (int i = 0; i < count && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "DMF_086e", SummonSide.SPELL);
                })
            }));
            cards.Add("DMF_086e", new CardDef());
            // DMF_087 MINION 5/5/5 (Hunter, Beast): Rush; after it kills a minion the excess damage hits the enemy hero (DeathContextRules.ExcessCombat 2:
            // as Briarspawn Drake, but only when the minion dies, so not through a Divine Shield or Immune)
            cards.Add("DMF_087", new CardDef() { Configure = card => card.Tags[DeathContextRules.ExcessCombat] = 2 });
            // DMF_088 WEAPON 2/4/2 (Hunter): after your hero attacks, Discover a Secret and cast it
            cards.Add("DMF_088", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new DiscoverTask(CardType.SPELL, CardClass.INVALID, (GameTag.SECRET, RelaSign.EQ, 1), ChoiceAction.CAST)
                }
            }));
            // DMF_089 MINION 4/6/4 (Hunter): a minion of the deck is summoned, attacks the enemy hero, then dies
            cards.Add("DMF_089", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var local = new TaskStack { Playables = new List<IPlayable>() };
                    new RecruitTask(1, true).Process(game, controller, source, null, local);
                    var minion = local.Playables?.FirstOrDefault() as Minion;
                    if (minion == null || minion.Zone != controller.BoardZone) return;
                    game.TaskQueue.StartEvent();
                    new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, minion, controller.Opponent.Hero, new TaskStack { Playables = new List<IPlayable>() });
                    game.ProcessTasks();
                    game.TaskQueue.EndEvent();
                    game.DeathProcessingAndAuraUpdate();
                    if (minion.Zone == controller.BoardZone) minion.Destroy();
                })
            }));
            // DMF_123 SPELL 2 (Hunter): Secret, when your turn starts and you control two minions, summon an Animal Companion
            cards.Add("DMF_123", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    EitherTurn = true,
                    Condition = SelfCondition.IsMyTurn + SelfCondition.IsBoardCount(2),
                    SingleTask = ComplexTask.Secret(new CustomTask((game, controller, source, target, stack) =>
                    {
                        var roster = CompanionRules.Roster(controller);
                        game.OnRandomHappened(true);
                        Summon(game, controller, source, roster[game.Random.Next(roster.Length)], SummonSide.SPELL);
                    }))
                }
            }));
            // DMF_028 etc. are Wave 2; DMF_100 MINION 3/2/2 (Mage, Elemental): two Sugar Elementals
            cards.Add("DMF_100", new CardDef(new Power { PowerTask = new AddCardTo("DMF_100t", EntityType.HAND, 2) }));
            cards.Add("DMF_100t", new CardDef());
            // DMF_102 MINION 2/2/3 (Mage): the first Secret you play each turn costs (1) (a HAND cost aura, as BT_255's)
            cards.Add("DMF_102", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.SetCost(1))
                {
                    Restless = true,
                    Condition = new SelfCondition(me => me is Spell && me.Card[GameTag.SECRET] == 1
                        && !me.Controller.CardsPlayedThisTurn.Any(p => p[GameTag.SECRET] == 1))
                }
            }));
            cards.Add("DMF_102e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) }));
            // DMF_104 SPELL 8 (Mage): an 8/8 Elemental, again for each Elemental played last turn
            cards.Add("DMF_104", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int count = 1 + controller.NumElementalsPlayedLastTurn;
                    for (int i = 0; i < count && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "DMF_104t", SummonSide.SPELL);
                })
            }));
            cards.Add("DMF_104t", new CardDef());
            // DMF_106 MINION 4/4/4 (Mage): with a Secret, a copy of this (DAL_..'s SummonCopyTask, no battlecry)
            cards.Add("DMF_106", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsControllingSecret, new SummonCopyTask(EntityType.SOURCE))
            }));
            // DMF_107 SPELL 3 (Mage): Secret, at the end of your opponent's turn, with no damage taken during it, draw 3 cards
            cards.Add("DMF_107", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    Condition = SelfCondition.IsOpTurn + new SelfCondition(me => me.Controller.Hero.DamageTakenThisTurn == 0),
                    SingleTask = ComplexTask.Secret(new DrawTask(3))
                }
            }));
            // DMF_109 MINION 6/5/5 (Mage): draws one card, one more for each friendly Secret that has triggered this game
            cards.Add("DMF_109", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int count = 1 + SecretsTriggered(controller);
                    for (int i = 0; i < count; i++) Generic.Draw(controller);
                })
            }));
            // DMF_513 SPELL 2 (Rogue): Secret, after a minion attacks your hero, a copy of it with Stealth
            cards.Add("DMF_513", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.OP_MINIONS,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventTarget == me.Controller.Opponent.Hero),
                    SingleTask = ComplexTask.Secret(
                        new SummonCopyTask(EntityType.TARGET, false, true),
                        ComplexTask.Stealth(EntityType.STACK))
                }
            }));
            // DMF_512 SPELL 4 (Rogue): Stealth for your hero until your next turn (DMF_512e)
            cards.Add("DMF_512", new CardDef(new Power { PowerTask = new AddEnchantmentTask("DMF_512e", EntityType.HERO) }));
            cards.Add("DMF_512e", new CardDef(Power.OneTurnStealthEnchantmentPower));
            // DMF_514 MINION 4/3/3 (Rogue): the Deathrattle shuffles three Tickets into the deck; drawn, each summons a 3/3 Plush Bear
            cards.Add("DMF_514", new CardDef(new Power { DeathrattleTask = new AddCardTo("DMF_514t", EntityType.DECK, 3) }));
            cards.Add("DMF_514t", new CardDef(new Power { TopdeckTask = new SummonTask("DMF_514t2"), PowerTask = new SummonTask("DMF_514t2") }));
            cards.Add("DMF_514t2", new CardDef());
            // DMF_515 SPELL 2 (Rogue): draw a spell; Combo: and a minion
            cards.Add("DMF_515", new CardDef(new Power
            {
                PowerTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsSpell),
                ComboTask = ComplexTask.Create(ComplexTask.DrawFromDeck(1, SelfCondition.IsSpell), ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion))
            }));
            // DMF_516 MINION 5/7/6 (Rogue): Discover a card of the deck and draw all its copies (Tracking's deck Discover)
            cards.Add("DMF_516", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => true, (game, controller, source, chosen) =>
                {
                    foreach (var copy in controller.DeckZone.Where(p => p.Card.IsSameCardAs(chosen.Card)).ToArray())
                    {
                        int index = controller.DeckZone.ToList().IndexOf(copy);
                        if (index >= 0) Generic.Draw(controller, index);
                    }
                })
            }));
            // DMF_518 SPELL 5 (Rogue): destroy a minion; costs (1) less for each card of the deck that did not start there
            cards.Add("DMF_518", new CardDef(MinionTarget, new Power
            {
                PowerTask = new DestroyTask(EntityType.TARGET),
                Aura = new AdaptiveCostEffect(p => p.Controller.DeckZone.Count(c => SelfCondition.IsNotStartInDeck.Eval(c)))
            }));
            // DMF_521 MINION 4/2/4 (Rogue? Warrior, Pirate): Taunt; equips a 3/2 Jawbreaker
            cards.Add("DMF_521", new CardDef(new Power { PowerTask = new WeaponTask("DMF_521t") }));
            cards.Add("DMF_521t", new CardDef());
            // DMF_523 MINION 2/1/2 (Warrior, Mech): Rush; the Deathrattle adds two 1/1 Riders with Rush to the hand
            cards.Add("DMF_523", new CardDef(new Power { DeathrattleTask = new AddCardTo("DMF_523t", EntityType.HAND, 2) }));
            cards.Add("DMF_523t", new CardDef());
            // DMF_524 WEAPON 1/2/3 (Warrior): after your hero attacks, a Mech, a Dragon and a Pirate of the hand get +1/+1
            cards.Add("DMF_524", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        foreach (var race in new[] { Race.MECHANICAL, Race.DRAGON, Race.PIRATE })
                        {
                            var options = controller.HandZone.Where(p => p is Minion m && m.IsRace(race)).ToList();
                            if (options.Count == 0) continue;
                            var pick = options.Count == 1 ? options[0] : options.Choose(game.Random);
                            if (options.Count > 1) game.OnRandomHappened(true);
                            Enchant(game, "DMF_524e", source, pick);
                        }
                    })
                }
            }));
            cards.Add("DMF_524e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) }));
            // DMF_525 MINION 5/3/5 (Warrior): draw a Mech, a Dragon and a Pirate
            cards.Add("DMF_525", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    ComplexTask.DrawFromDeck(1, SelfCondition.IsRace(Race.MECHANICAL)),
                    ComplexTask.DrawFromDeck(1, SelfCondition.IsRace(Race.DRAGON)),
                    ComplexTask.DrawFromDeck(1, SelfCondition.IsRace(Race.PIRATE)))
            }));
            // DMF_528 MINION 5/5/5 (Warrior, Dragon): Rush; costs (1) less for each friendly minion with a unique minion type
            cards.Add("DMF_528", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.BoardZone.Count(m => m.Card.Races.Count > 0
                    && !p.Controller.BoardZone.Any(o => o != m && o.Card.Races.Any(r => m.Card.Races.Contains(r)))))
            }));
            // DMF_529 MINION 2/1/4 (Warrior): after a friendly Rush minion attacks, 2 damage to the enemy hero
            cards.Add("DMF_529", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    Condition = SelfCondition.HasRush,
                    SingleTask = new DamageTask(2, EntityType.OP_HERO)
                }
            }));
        }

        private static void ClassCardsTwo(Dictionary<string, CardDef> cards)
        {
            // DMF_111 MINION 3/3/4 (Warlock): a friendly Demon gets +3 Attack and Lifesteal this turn (DMF_111e)
            cards.Add("DMF_111", new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.DEMON }
            }, new Power { PowerTask = new AddEnchantmentTask("DMF_111e", EntityType.TARGET) }));
            cards.Add("DMF_111e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3), Effects.Lifesteal) { IsOneTurnEffect = true } }));
            // DMF_113 SPELL 3 (Warlock): draw two minions; if both are Demons they cost (2) less (DMF_113e)
            cards.Add("DMF_113", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var drawn = new List<IPlayable>();
                    for (int i = 0; i < 2; i++)
                    {
                        var minions = controller.DeckZone.Where(p => p is Minion).ToList();
                        if (minions.Count == 0) break;
                        var pick = minions.Count == 1 ? minions[0] : minions.Choose(game.Random);
                        if (minions.Count > 1) game.OnRandomHappened(true);
                        var card = Generic.Draw(controller, pick);
                        if (card != null) drawn.Add(card);
                    }
                    if (drawn.Count == 2 && drawn.All(p => p.Zone == controller.HandZone && p.Card.IsRace(Race.DEMON)))
                        foreach (var p in drawn) Enchant(game, "DMF_113e", source, p);
                })
            }));
            cards.Add("DMF_113e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) }));
            // DMF_115 MINION 3/3/3 (Warlock): a Mana Crystal of each player is destroyed
            cards.Add("DMF_115", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new ManaCrystalEmptyTask(-1), new ManaCrystalEmptyTask(-1, true))
            }));
            // DMF_533 MINION 6/6/6 (Warlock, Demon): Taunt; the Deathrattle summons two 3/2 Imps
            cards.Add("DMF_533", new CardDef(new Power { DeathrattleTask = new SummonTask("DMF_533t", 2) }));
            cards.Add("DMF_533t", new CardDef());
            // DMF_534 SPELL 5 (Warlock): swap the Cost and Attack of all minions of the deck (DMF_534e, DMF_534e2)
            cards.Add("DMF_534", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    foreach (var minion in controller.DeckZone.Where(p => p is Minion).Cast<Minion>().ToArray())
                    {
                        int cost = minion.Cost, attack = minion.AttackDamage;
                        if (cost == attack) continue;
                        Enchant(game, "DMF_534e", source, minion, cost);
                        Enchant(game, "DMF_534e2", source, minion, attack);
                    }
                })
            }));
            cards.Add("DMF_534e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0)) { UseScriptTag = true } }));
            cards.Add("DMF_534e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } }));
            // DMF_116 MINION 4/4/4 (Priest): a minion is copied as a 4/4 (DMF_116e), then the chosen minion is Silenced (DAL_030's copy)
            cards.Add("DMF_116", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new TransformCopyTask(true),
                    new AddEnchantmentTask("DMF_116e", EntityType.STACK),
                    new SilenceTask(EntityType.TARGET))
            }));
            cards.Add("DMF_116e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(4)) }));
            // DMF_120 MINION 2/3/5 (Priest): after you cast a spell, a random card of the hand costs (1) less (DMF_120e2)
            cards.Add("DMF_120", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = ComplexTask.Create(new IncludeTask(EntityType.HAND), new RandomTask(1, EntityType.STACK), new AddEnchantmentTask("DMF_120e2", EntityType.STACK))
                }
            }));
            cards.Add("DMF_120e2", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) }));
            // DMF_121 MINION 3/5/3 (Priest, Mech): Taunt; +1/+1 for each spell in the hand (DMF_121e2)
            cards.Add("DMF_121", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int count = controller.HandZone.Count(p => p is Spell);
                    if (count > 0) Enchant(game, "DMF_121e2", source, source, count);
                })
            }));
            cards.Add("DMF_121e2", new CardDef(new Power { Enchant = Enchants.Enchants.AddAttackHealthScriptTag }));
            // DMF_187 SPELL 3 (Priest): Discover a spell, then the spells of the hand cost (1) less (DMF_187e)
            cards.Add("DMF_187", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(DiscoverType.SPELL, ComplexTask.Create(
                    new IncludeTask(EntityType.HAND), new FilterStackTask(SelfCondition.IsSpell), new AddEnchantmentTask("DMF_187e", EntityType.STACK)))
            }));
            cards.Add("DMF_187e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) }));
            // DMF_194 MINION 2/3/2 (Shaman, Murloc): the Deathrattle draws a Dragon
            cards.Add("DMF_194", new CardDef(new Power { DeathrattleTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsRace(Race.DRAGON)) }));
            // DMF_700 SPELL 1 (Shaman): all minions become random minions of the same Cost
            cards.Add("DMF_700", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    foreach (var minion in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray())
                    {
                        int cost = minion.Card.Cost;
                        var card = RandomMinionCard(game, source, c => c.Cost == cost);
                        if (card != null) new TransformTask(card, EntityType.TARGET).Process(game, controller, source, minion, new TaskStack { Playables = new List<IPlayable>() });
                    }
                })
            }));
            // DMF_705 WEAPON 3/3/2 (Shaman): after your hero attacks, a random friendly minion gets +1/+1 (DMF_705e)
            cards.Add("DMF_705", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = ComplexTask.Create(new IncludeTask(EntityType.MINIONS), new RandomTask(1, EntityType.STACK), new AddEnchantmentTask("DMF_705e", EntityType.STACK))
                }
            }));
            cards.Add("DMF_705e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) }));
            // DMF_706 SPELL 2 (Shaman): a 3/2 Duelist, another if your hero attacked this turn
            cards.Add("DMF_706", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new SummonTask("DMF_706t", SummonSide.SPELL),
                    new ConditionTask(EntityType.SOURCE, SelfCondition.HasMyHeroAttackedThisTurn),
                    new FlagTask(true, new SummonTask("DMF_706t", SummonSide.SPELL)))
            }));
            cards.Add("DMF_706t", new CardDef());
            // DMF_707 MINION 3/3/4 (Shaman, Murloc): after a friendly Murloc dies, a random Legendary minion to the hand
            cards.Add("DMF_707", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    Condition = SelfCondition.IsRace(Race.MURLOC),
                    SingleTask = ComplexTask.Create(new RandomCardTask(CardType.MINION, CardClass.INVALID, rarity: Rarity.LEGENDARY), new AddStackTo(EntityType.HAND))
                }
            }));
            // DMF_708 MINION 4/5/4 (Shaman): on your turn your hero has +2 Attack and Windfury (DMF_708e as a hero aura)
            cards.Add("DMF_708", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HERO, new Effect(GameTag.ATK, EffectOperator.ADD, 2), new Effect(GameTag.WINDFURY, EffectOperator.SET, 1))
                {
                    Restless = true,
                    Condition = SelfCondition.IsMyTurn
                }
            }));
            cards.Add("DMF_708e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Windfury) }));
            // DMF_709 MINION 3/0/4... Totem: at the end of your turn the other Totems of hand, deck and board get +1/+1 (DMF_709e)
            cards.Add("DMF_709", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        foreach (var p in controller.HandZone.Concat(controller.DeckZone).Concat(controller.BoardZone.Cast<IPlayable>()).Where(p => p != source && p is Minion m && m.IsRace(Race.TOTEM)).ToArray())
                            Enchant(game, "DMF_709e", source, p);
                    })
                }
            }));
            cards.Add("DMF_709e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) }));
            // DMF_194..: Paladin
            // DMF_235 MINION 3/4/5 (Paladin): the Silver Hand Recruits of your board get +1 Attack and Divine Shield (DMF_235e)
            cards.Add("DMF_235", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS_NOSOURCE),
                    new FilterStackTask(SelfCondition.IsSilverHandRecruit),
                    new AddEnchantmentTask("DMF_235e", EntityType.STACK),
                    ComplexTask.DivineShield(EntityType.STACK))
            }));
            cards.Add("DMF_235e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // DMF_236 SPELL 1 (Paladin): Secret, when the opponent casts a spell, they cast a random spell of the same Cost instead
            cards.Add("DMF_236", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.CAST_SPELL)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    FastExecution = true,
                    SingleTask = ComplexTask.Secret(
                        new SetGameTagTask(GameTag.CANT_PLAY, 1, EntityType.TARGET),
                        new CustomTask((game, controller, source, target, stack) =>
                        {
                            int cost = target?.Card.Cost ?? 0;
                            Trigger.InvalidateAll(game);
                            CastRandom(game, controller.Opponent, source, c => c.Cost == cost && c.Class != CardClass.INVALID);
                        }))
                }
            }));
            cards.Add("DMF_236t", Held());
            // DMF_237 MINION 3/3/2 (Paladin): whenever you summon a 1-Health minion, +1/+2 (DMF_237e)
            cards.Add("DMF_237", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    Condition = new SelfCondition(me => me is Minion m && m.Health == 1),
                    SingleTask = new AddEnchantmentTask("DMF_237e", EntityType.TARGET)
                }
            }));
            cards.Add("DMF_237e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) }));
            // DMF_238 WEAPON 3/3/6 (Paladin): a 6/6 Taunt Holy Elemental
            cards.Add("DMF_238", new CardDef(new Power { PowerTask = new SummonTask("DMF_238t") }));
            cards.Add("DMF_238t", new CardDef());
            // DMF_240 MINION 5/5/5 (Paladin, Demon): for the rest of the game, Silver Hand Recruits you summon get Divine Shield (DMF_240e)
            cards.Add("DMF_240", new CardDef(new Power { PowerTask = new AddEnchantmentTask("DMF_240e", EntityType.CONTROLLER) }));
            cards.Add("DMF_240e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    Condition = SelfCondition.IsSilverHandRecruit,
                    SingleTask = ComplexTask.DivineShield(EntityType.TARGET)
                }
            }));
            // DMF_241 MINION 7/8/7 (Paladin, Draenei): with no Neutral cards in the deck, Rush, Lifesteal, Taunt and Divine Shield
            cards.Add("DMF_241", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(NoNeutralInDeck, ComplexTask.Create(
                    new ApplyEffectTask(EntityType.SOURCE, Effects.Rush, Effects.Lifesteal),
                    ComplexTask.Taunt(EntityType.SOURCE),
                    ComplexTask.DivineShield(EntityType.SOURCE)))
            }));
            // CS3_029 and CS3_016 are in the legacy file
            // DMF_217 MINION 3/4/3 (Demon Hunter): your Outcast cards cost (1) less
            cards.Add("DMF_217", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Restless = true, Condition = new SelfCondition(me => IsOutcast(me)) }
            }));
            cards.Add("DMF_217e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) }));
            // DMF_219 SPELL 3 (Demon Hunter): your hero gets +4 Attack and Immune this turn (DMF_219e)
            cards.Add("DMF_219", new CardDef(new Power { PowerTask = new AddEnchantmentTask("DMF_219e", EntityType.HERO) }));
            cards.Add("DMF_219e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4), Effects.Immune) { IsOneTurnEffect = true } }));
            // DMF_221 SPELL 1 (Demon Hunter): Lifesteal; 1 damage to a minion and its neighbors
            cards.Add("DMF_221", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(1, EntityType.TARGET, true),
                    new IncludeAdjacentTask(EntityType.TARGET),
                    new DamageTask(1, EntityType.STACK, true))
            }));
            // DMF_222 MINION 2/3/2 (Demon Hunter): after you play an Outcast card, +1/+1 (DMF_222e)
            cards.Add("DMF_222", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => IsOutcast(me.Game.CurrentEventData?.EventSource)),
                    SingleTask = new AddEnchantmentTask("DMF_222e", EntityType.SOURCE)
                }
            }));
            cards.Add("DMF_222e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) }));
            // DMF_223 MINION 3/4/3 (Demon Hunter): Rush; the Deathrattle summons two 1/1 Assistants with Taunt
            cards.Add("DMF_223", new CardDef(new Power { DeathrattleTask = new SummonTask("DMF_223t", 2) }));
            cards.Add("DMF_223t", new CardDef());
            // DMF_224 SPELL 7 (Demon Hunter): seven 1/1 Illidari (BT_036t) with Rush; if they all die this turn, seven more (DMF_224e on you,
            // each Illidari is marked with the id of the enchantment; the last death of the marked ones summons the second seven once)
            cards.Add("DMF_224", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    Enchant(game, "DMF_224e", source, controller, game.Turn);
                    var enchantment = controller.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "DMF_224e");
                    if (enchantment == null) return;
                    for (int i = 0; i < 7 && !controller.BoardZone.IsFull; i++)
                    {
                        var minion = Summon(game, controller, source, "BT_036t", SummonSide.SPELL);
                        if (minion != null) minion[IllidariMark] = enchantment.Id;
                    }
                })
            }));
            cards.Add("DMF_224e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (!(source is Enchantment e) || e.ScriptTag1 != game.Turn) return;
                        bool marked = false;
                        foreach (var m in controller.GraveyardZone) if (m[IllidariMark] == e.Id) { marked = true; break; }
                        if (!marked) foreach (var m in controller.BoardZone) if (m[IllidariMark] == e.Id) { marked = true; break; }
                        if (!marked) return;
                        if (controller.BoardZone.Any(m => m[IllidariMark] == e.Id && !m.ToBeDestroyed && m.Health > 0)) return;
                        e.Remove();
                        for (int i = 0; i < 7 && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "BT_036t", SummonSide.SPELL);
                    })
                }
            }));
            // DMF_225 SPELL 1 (Demon Hunter): 2 damage to a minion; if it dies, a Temporary copy of this goes to the hand
            cards.Add("DMF_225", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(2, EntityType.TARGET, true),
                    new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (!(target is ICharacter hit) || !(hit.Health <= 0 || hit.ToBeDestroyed)) return;
                        var copy = Entity.FromCard(controller, source.Card);
                        TemporaryRules.Make(copy);
                        Generic.AddHandPhase.Invoke(controller, copy);
                    }))
            }));
            // DMF_226 MINION 6/6/6 (Demon Hunter, Demon): Rush; costs (1) if your hero has 6 or more Attack
            cards.Add("DMF_226", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.Hero.AttackDamage >= 6 ? Math.Max(0, p.Card.Cost - 1) : 0)
            }));
            // DMF_230 MINION 2/4/2 (Demon Hunter): Lifesteal; your Lifesteal hurts the enemy hero instead of healing you (HealingRules.Lifesteal reads it)
            cards.Add("DMF_230", new CardDef());
            cards.Add("DMF_230e", Held());
            // DMF_231 MINION 6/5/4 (Demon Hunter): copies of the left- and right-most cards of the hand
            cards.Add("DMF_231", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (controller.HandZone.IsEmpty) return;
                    var left = controller.HandZone[0];
                    var right = controller.HandZone[controller.HandZone.Count - 1];
                    foreach (var card in new[] { left, right })
                    {
                        if (controller.HandZone.IsFull) return;
                        Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, card.Card));
                    }
                })
            }));
            // DMF_249 SPELL 3 (Demon Hunter): draw 2 cards; playing both this turn draws 2 more (the controller's DMF_249e holds the two ids)
            cards.Add("DMF_249", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var first = Generic.Draw(controller);
                    var second = Generic.Draw(controller);
                    if (first == null || second == null || first.Zone != controller.HandZone || second.Zone != controller.HandZone) return;
                    Enchant(game, "DMF_249e", source, controller, first.Id, second.Id);
                })
            }));
            cards.Add("DMF_249e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (!(source is Enchantment e) || target == null) return;
                        if (target.Id == e.ScriptTag1) e[GameTag.TAG_SCRIPT_DATA_NUM_1] = 0;
                        else if (target.Id == e.ScriptTag2) e[GameTag.TAG_SCRIPT_DATA_NUM_2] = 0;
                        else return;
                        if (e.ScriptTag1 == 0 && e.ScriptTag2 == 0)
                        {
                            e.Remove();
                            new DrawTask(2).Process(game, controller, source, null, stack);
                        }
                    })
                }
            }));
        }

        private static SelfCondition PlayedMinionIs(Race race) => new SelfCondition(me => me.Game.CurrentEventData?.EventSource is ICharacter played && played.IsRace(race));

        private static void Mini(Dictionary<string, CardDef> cards)
        {
            // YOP_004 MINION 5/5/5 (Warlock, Demon): the Deathrattle shuffles three different random Prime Legendary minions into the deck
            cards.Add("YOP_004", new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var primes = new List<string> { "BT_019t", "BT_028t", "BT_109t", "BT_123t", "BT_136t", "BT_197t", "BT_210t", "BT_309t", "BT_713t" };
                    for (int i = 0; i < 3 && primes.Count > 0; i++)
                    {
                        string id = primes.Choose(game.Random);
                        game.OnRandomHappened(true);
                        primes.Remove(id);
                        Generic.ShuffleIntoDeck(controller, source, Entity.FromCard(controller, Cards.FromId(id)));
                    }
                })
            }));
            // YOP_005 SPELL 4 (Twinspell-less, Warrior and Hunter): a 2/4 Taunt Guard; if it is your only minion, another
            cards.Add("YOP_005", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    Summon(game, controller, source, "YOP_005t", SummonSide.SPELL);
                    if (controller.BoardZone.Count == 1) Summon(game, controller, source, "YOP_005t", SummonSide.SPELL);
                })
            }));
            cards.Add("YOP_005t", new CardDef());
            // YOP_006 SPELL 4: an enemy minion attacks random minions until it dies
            cards.Add("YOP_006", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (!(target is Minion attacker)) return;
                    for (int i = 0; i < 300 && attacker.Zone == attacker.Controller.BoardZone && !attacker.ToBeDestroyed && attacker.Health > 0 && game.State != State.COMPLETE; i++)
                    {
                        var victims = controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => m != attacker && !m.ToBeDestroyed && !m.Untouchable && m.Health > 0).ToList();
                        if (victims.Count == 0) return;
                        var victim = victims[game.Random.Next(victims.Count)];
                        game.OnRandomHappened(true);
                        game.TaskQueue.StartEvent();
                        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, attacker, victim, new TaskStack { Playables = new List<IPlayable>() });
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                    }
                })
            }));
            // YOP_008 MINION 3/6/4 (Priest, Elemental): healing effects of the owner also give the healed minions +2 Health (HealingRules.Heal reads it)
            cards.Add("YOP_008", new CardDef());
            cards.Add("YOP_008e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) }));
            // YOP_009 SPELL 4 (Paladin and Warrior): a friendly 1-Cost, 2-Cost and 3-Cost minion that died are resurrected
            cards.Add("YOP_009", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var dead = controller.GraveyardZone.Where(p => p.ToBeDestroyed && p.Card.Type == CardType.MINION && !ShrineRules.IsCorpse(p)).ToList();
                    for (int cost = 1; cost <= 3; cost++)
                    {
                        if (controller.BoardZone.IsFull) return;
                        var options = dead.Where(p => p.Card.Cost == cost).ToList();
                        if (options.Count == 0) continue;
                        var pick = options.Count == 1 ? options[0] : options.Choose(game.Random);
                        if (options.Count > 1) game.OnRandomHappened(true);
                        Summon(game, controller, source, pick.Card.Id, SummonSide.SPELL);
                    }
                })
            }));
            // YOP_012 MINION 3/2/3 (Naga): Deathrattles can't trigger (DeathrattleRules.Suppressed)
            cards.Add("YOP_012", new CardDef());
            cards.Add("YOP_012e", Held());
            // YOP_013 WEAPON 1/1/2 (Warrior): +3 Attack while your hero has Armor
            cards.Add("YOP_013", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => p.Controller.Hero.Armor > 0 ? 3 : 0)
            }));
            cards.Add("YOP_013e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) }));
            // YOP_014 MINION 3/2/3 (Warrior, Mech): with Armor, +2/+2 (YOP_014e)
            cards.Add("YOP_014", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.Hero.Armor > 0), new AddEnchantmentTask("YOP_014e", EntityType.SOURCE))
            }));
            cards.Add("YOP_014e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) }));
            // YOP_016 MINION 3/3/3 (Rogue): holding a Secret, cast it and draw a card
            cards.Add("YOP_016", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var secrets = controller.HandZone.Where(p => p is Spell s && s.IsSecret).Cast<Spell>().ToList();
                    if (secrets.Count == 0) return;
                    var pick = secrets.Count == 1 ? secrets[0] : secrets.Choose(game.Random);
                    if (secrets.Count > 1) game.OnRandomHappened(true);
                    game.TaskQueue.StartEvent();
                    Generic.CastSpell.Invoke(controller, game, pick, null, 0);
                    game.TaskQueue.EndEvent();
                    Generic.Draw(controller);
                })
            }));
            // YOP_017 SPELL 2 (Rogue): Secret, when your opponent draws their second card in a turn, it becomes a Banana (EX1_014t)
            cards.Add("YOP_017", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    Condition = new SelfCondition(me => me.Game.CurrentPlayer.NumCardsDrawnThisTurn == 2),
                    SingleTask = ComplexTask.Secret(new ChangeEntityTask("EX1_014t", EntityType.TARGET))
                }
            }));
            // YOP_019 SPELL 2 (Mage): a Mana Biscuit (YOP_019t) to the hand; it refreshes 2 Mana Crystals
            cards.Add("YOP_019", new CardDef(new Power { PowerTask = new AddCardTo("YOP_019t", EntityType.HAND) }));
            cards.Add("YOP_019t", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) => controller.UsedMana = Math.Max(0, controller.UsedMana - 2))
            }));
            // YOP_023 SPELL 2 (Shaman): 1 damage to all enemy minions, again if you are Overloaded
            cards.Add("YOP_023", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(1, EntityType.OP_MINIONS, true),
                    new ConditionTask(EntityType.SOURCE, new SelfCondition(me => me.Controller.OverloadLocked > 0 || me.Controller.OverloadOwed > 0)),
                    new FlagTask(true, new DamageTask(1, EntityType.OP_MINIONS, true)))
            }));
            // YOP_028 MINION 3/3/4 (Hunter): after you play a Beast, a random Beast to the hand
            cards.Add("YOP_028", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = PlayedMinionIs(Race.BEAST),
                    SingleTask = ComplexTask.Create(new RandomMinionTask(GameTag.CARDRACE, (int)Race.BEAST), new AddStackTo(EntityType.HAND))
                }
            }));
            // YOP_029 SPELL 1 (Priest): Discover a card with a Cost equal to your remaining Mana Crystals
            cards.Add("YOP_029", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                    new DiscoverTask(CardType.INVALID, CardClass.INVALID, (GameTag.COST, RelaSign.EQ, controller.RemainingMana)).Process(game, controller, source, target, stack))
            }));
            // YOP_032 MINION 1/1/1: 4 Armor for each hero
            cards.Add("YOP_032", new CardDef(new Power { PowerTask = ComplexTask.Create(new ArmorTask(4), new ArmorTask(4, true)) }));
            // YOP_035 MINION 6/3/5 (Beast): can only take 1 damage at a time (Character.TakeDamage)
            cards.Add("YOP_035", new CardDef());
            // YOP_024 Guidance (look at two spells, or both with Overload) is left out: see the report
            // BG31_BOB MINION 6/4/4: choose an action of the Battlegrounds (BG31_BOBt .. t4, cast on choosing)
            cards.Add("BG31_BOB", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.CAST,
                        new[] { Cards.FromId("BG31_BOBt"), Cards.FromId("BG31_BOBt2"), Cards.FromId("BG31_BOBt3"), Cards.FromId("BG31_BOBt4") }, null))
            }));
            cards.Add("BG31_BOBt", new CardDef(new Power { PowerTask = ComplexTask.Freeze(EntityType.OP_MINIONS) }));
            cards.Add("BG31_BOBt2", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(ComplexTask.RandomCardCopyToHandFrom(EntityType.OP_MINIONS), new AddCardTo("GAME_005", EntityType.OP_HAND, 3))
            }));
            cards.Add("BG31_BOBt3", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new CustomTask((game, controller, source, target, stack) => controller.UsedMana = Math.Max(0, controller.UsedMana - 3)),
                    new DiscoverTask(CardType.MINION, CardClass.INVALID, (GameTag.COST, RelaSign.EQ, 3)))
            }));
            cards.Add("BG31_BOBt4", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var minions = controller.DeckZone.Where(p => p is Minion).ToList();
                    if (minions.Count == 0) return;
                    var pick = minions.Count == 1 ? minions[0] : minions.Choose(game.Random);
                    if (minions.Count > 1) game.OnRandomHappened(true);
                    var drawn = Generic.Draw(controller, pick);
                    if (drawn == null) return;
                    for (int i = 0; i < 2 && !controller.HandZone.IsFull; i++) Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, drawn.Card));
                })
            }));
        }
    }
}
