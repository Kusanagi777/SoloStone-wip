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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M4: Forged in the Barrens, part 1 (BAR_030 to BAR_548; see <see cref="Wave4M4CardsGen"/>).</summary>
    public static class Wave4M4BarrensCardsGen
    {
        // A Rank-up spell's row: the effect of one rank (RankRules changes the card of the hand spell between the ranks)
        private static CardDef Rank(Dictionary<PlayReq, int> reqs, ISimpleTask task) => new CardDef(reqs, new Power { PowerTask = task });

        private static readonly string[] WatchPosts = { "BAR_074", "BAR_075", "BAR_076" };

        // Summon of the watch posts of this game, the Summons of the play history (a played one counts, a summoned one counts)
        private static int WatchPostsSummoned(IEntity me) => me.Game.HistoryFacts.Query.Summons()
            .Count(f => f.ControllerId == me.Controller.Id && f.Definition.ReadDefinition() is Card c && WatchPosts.Contains(c.Id));

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // BE_EVENT_103 Treasure Fiend is left out (see the report)
            // BAR_030 MINION 3/3/3 (Hunter, Beast): Discover a Beast, a Secret or a weapon of the class pool
            cards.Add("BAR_030", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) => DiscoverToHand(game, controller, source,
                    Offer(game, PoolOf(source, CardType.INVALID, controller.HeroClass, c => c.Type == CardType.WEAPON
                        || c.Type == CardType.MINION && c.IsRace(Race.BEAST) || c.Type == CardType.SPELL && c.IsSecret))))
            }));
            // BAR_033 MINION 2/1/3 (Hunter): at the start of your turn the minions of the hand get +1/+1 (BAR_033e)
            cards.Add("BAR_033", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = ComplexTask.Create(
                        new IncludeTask(EntityType.HAND),
                        new FilterStackTask(SelfCondition.IsMinion),
                        new AddEnchantmentTask("BAR_033e", EntityType.STACK))
                }
            }));
            cards.Add("BAR_033e", PlusPlus(1));
            // BAR_034 SPELL 2 (Hunter): Rank 1, a 2/2 Beast with Rush; BAR_034t Rank 2 (4/4), BAR_034t2 Rank 3 (6/6)
            cards.Add("BAR_034", Rank(SlotReq, new SummonTask("BAR_034t3", SummonSide.SPELL)));
            cards.Add("BAR_034t", Rank(SlotReq, new SummonTask("BAR_034t4", SummonSide.SPELL)));
            cards.Add("BAR_034t2", Rank(SlotReq, new SummonTask("BAR_034t5", SummonSide.SPELL)));
            cards.Add("BAR_034t3", new CardDef());
            cards.Add("BAR_034t4", new CardDef());
            cards.Add("BAR_034t5", new CardDef());
            // BAR_035 MINION 2/2/2 (Hunter): Rush; after you cast a spell, a 1/1 Hyena with Rush
            cards.Add("BAR_035", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new SummonTask("BAR_035t", SummonSide.RIGHT)
                }
            }));
            // BAR_037 MINION 4/3/4 (Hunter): Discover a Beast of the deck; every copy of it (hand, deck, board) gets +2/+1 (BAR_037e)
            cards.Add("BAR_037", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Minion m && m.IsRace(Race.BEAST), (game, controller, source, chosen) =>
                    EnchantAll(game, "BAR_037e", source, controller.HandZone.Cast<IPlayable>().Concat(controller.DeckZone).Concat(controller.BoardZone)
                        .Where(p => p.Card.IsSameCardAs(chosen.Card))))
            }));
            cards.Add("BAR_037e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) }));
            // BAR_038 MINION 3/2/3 (Hunter, Legendary): after a friendly Beast attacks, a Beast of the deck that costs (1) less is summoned
            cards.Add("BAR_038", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p is Minion m && m.IsRace(Race.BEAST)),
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (target == null) return;
                        int cost = target.Card.Cost - 1;
                        new RecruitTask(1, SelfCondition.IsRace(Race.BEAST), new SelfCondition(p => p.Card.Cost == cost))
                            .Process(game, controller, source, target, stack);
                    })
                }
            }));
            // BAR_040 MINION 2/3/2 (Shaman, Murloc): with another Murloc, 2 damage to a character
            cards.Add("BAR_040", new CardDef(OptionalTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (target is ICharacter victim && controller.BoardZone.Any(m => m != source && m.IsRace(Race.MURLOC)))
                        Generic.DamageCharFunc((IPlayable)source, victim, 2, false);
                })
            }) { Configure = TargetsWhen(c => c.BoardZone.Any(m => m.IsRace(Race.MURLOC))) });
            // BAR_041 SPELL 3 (Shaman): your minions +1/+1 (BAR_041e), Murlocs an extra +1/+1 (+2/+2 in all, BAR_041e2)
            cards.Add("BAR_041", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    foreach (var minion in controller.BoardZone.ToArray())
                        Enchant(game, minion.IsRace(Race.MURLOC) ? "BAR_041e2" : "BAR_041e", source, minion);
                })
            }));
            cards.Add("BAR_041e", PlusPlus(1));
            cards.Add("BAR_041e2", PlusPlus(2));
            // BAR_042 MINION 8/6/6 (Neutral, Elemental): draw your highest Cost spell, then summon a random minion of the same Cost
            cards.Add("BAR_042", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var spells = controller.DeckZone.Where(p => p is Spell).ToList();
                    if (spells.Count == 0) return;
                    int highest = spells.Max(p => p.Cost);
                    var drawn = Generic.Draw(controller, PickOne(game, spells.Where(p => p.Cost == highest).ToList()));
                    if (drawn == null) return;
                    ComplexTask.SummonRandomMinion(GameTag.COST, drawn.Cost).Process(game, controller, source, target, stack);
                })
            }));
            // BAR_043 MINION 2/1/3 (Shaman): at the start of your turn, draw a Murloc
            cards.Add("BAR_043", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsRace(Race.MURLOC)) }
            }));
            // BAR_044 SPELL 2 (Shaman, Nature): Rank 1, 2 damage to a minion and a random adjacent one; Rank 2 3, Rank 3 4
            cards.Add("BAR_044", Rank(MinionTarget, ChainLightning(2)));
            cards.Add("BAR_044t", Rank(MinionTarget, ChainLightning(3)));
            cards.Add("BAR_044t2", Rank(MinionTarget, ChainLightning(4)));
            // BAR_060 MINION 3/3/3 (Neutral): a 2/1 Hog with Rush
            cards.Add("BAR_060", new CardDef(new Power { PowerTask = new SummonTask("BAR_060t", SummonSide.RIGHT) }));
            cards.Add("BAR_060t", new CardDef());
            // BAR_062 MINION 2/3/2 (Neutral, Murloc): with another Murloc, +1/+1 (BAR_062e)
            cards.Add("BAR_062", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.BoardZone.Any(m => m != me && m.IsRace(Race.MURLOC))),
                    new AddEnchantmentTask("BAR_062e", EntityType.SOURCE))
            }));
            cards.Add("BAR_062e", PlusPlus(1));
            // BAR_063 MINION 2/1/3 (Neutral, Murloc): Rush; after you summon a Murloc, it gets +1 Attack and Rush (BAR_063e)
            cards.Add("BAR_063", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    Condition = SelfCondition.IsRace(Race.MURLOC),
                    SingleTask = new AddEnchantmentTask("BAR_063e", EntityType.TARGET)
                }
            }));
            cards.Add("BAR_063e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Rush) }));
            // BAR_072 MINION 5/1/5 (Neutral): Taunt; the Deathrattle summons a 5/8 Demonspawn with Taunt
            cards.Add("BAR_072", new CardDef(new Power { DeathrattleTask = new SummonTask("BAR_072t") }));
            cards.Add("BAR_072t", new CardDef());
            // BAR_074 MINION 2/2/3 (Neutral): after your opponent draws a card, it costs (1) more, up to 10 (BAR_074e)
            cards.Add("BAR_074", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (target != null && target.Zone == target.Controller.HandZone && target.Cost < 10) Enchant(game, "BAR_074e", source, target);
                    })
                }
            }));
            cards.Add("BAR_074e", new CardDef(new Power { Enchant = new Enchant(Effects.AddCost(1)) }));
            // BAR_075 MINION 4/4/6 (Neutral): whenever your opponent casts a spell, your minions get +1/+1 (BAR_075e)
            cards.Add("BAR_075", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.CAST_SPELL)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Create(new IncludeTask(EntityType.MINIONS), new AddEnchantmentTask("BAR_075e", EntityType.STACK))
                }
            }));
            cards.Add("BAR_075e", PlusPlus(1));
            // BAR_076 MINION 3/3/5 (Neutral): after your opponent plays a minion, a 2/2 Grunt
            cards.Add("BAR_076", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = new SummonTask("BAR_076t", SummonSide.RIGHT)
                }
            }));
            cards.Add("BAR_076t", new CardDef());
            // BAR_077 MINION 7/5/5 (Neutral, Legendary): a 5/5 Lookout for each Watch Post summoned this game (the summon history)
            cards.Add("BAR_077", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int count = WatchPostsSummoned(source);
                    for (int i = 0; i < count && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "BAR_077t");
                })
            }) { Configure = card => card.ConsumesHistory = true });
            cards.Add("BAR_077t", new CardDef());
            // BAR_079 Kazakus, Golem Shaper is left out (the Golem builder)
            // BAR_080 MINION 5/3/5 (Neutral, Legendary): choose a minion; it swaps with a random minion of its owner's hand
            cards.Add("BAR_080", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (!(target is Minion chosen) || chosen.Zone != chosen.Controller.BoardZone) return;
                    var owner = chosen.Controller;
                    var held = PickOne(game, owner.HandZone.Where(p => p is Minion).ToList());
                    if (held == null) return;
                    int position = chosen.ZonePosition;
                    Generic.ReturnToHandBlock.Invoke(owner, chosen);
                    if (held.Zone != owner.HandZone) return;
                    Generic.RemoveFromZone.Invoke(owner, held);
                    Generic.SummonBlock.Invoke(game, (Minion)held, Math.Min(position, owner.BoardZone.Count), source);
                })
            }));
            // BAR_081 MINION 4/5/4 (Neutral, Pirate): Discover a card of the opponent's deck; they draw theirs as well
            cards.Add("BAR_081", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                    DiscoverToHand(game, controller, source, Offer(game, controller.Opponent.DeckZone.Select(p => p.Card)),
                        (g, c, s, chosen) =>
                        {
                            var theirs = c.Opponent.DeckZone.FirstOrDefault(p => p.Card.IsSameCardAs(chosen.Card));
                            if (theirs != null) Generic.Draw(c.Opponent, theirs);
                        }))
            }));
            // BAR_305 SPELL 0 (Mage, Frost): Rank 1, freeze a random enemy minion; Rank 2 two, Rank 3 three
            cards.Add("BAR_305", Rank(null, FreezeRandom(1)));
            cards.Add("BAR_305t", Rank(null, FreezeRandom(2)));
            cards.Add("BAR_305t2", Rank(null, FreezeRandom(3)));
            // BAR_306 SPELL 2 (Demon Hunter, Fel Sigil): at the start of your next turn, 3 damage to all minions
            cards.Add("BAR_306", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START) { RemoveAfterTriggered = true, SingleTask = new DamageTask(3, EntityType.ALLMINIONS, true) }
            }));
            // BAR_307 MINION 4/3/4 (Priest, Naga): for each spell of the hand, 1 damage to a random enemy minion
            cards.Add("BAR_307", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int spells = controller.HandZone.Count(p => p is Spell);
                    for (int i = 0; i < spells; i++)
                    {
                        var victim = PickOne(game, controller.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable).ToList());
                        if (victim == null) return;
                        Generic.DamageCharFunc((IPlayable)source, victim, 1, false);
                    }
                })
            }));
            // BAR_308 SPELL 8 (Priest): a minion gets +3/+5 (BAR_308e); costs (1) less for each spell in your hand (an AdaptiveCostEffect)
            cards.Add("BAR_308", new CardDef(MinionTarget, new Power
            {
                PowerTask = new AddEnchantmentTask("BAR_308e", EntityType.TARGET),
                Aura = new AdaptiveCostEffect(p => p.Controller.HandZone.Count(h => h is Spell))
            }));
            cards.Add("BAR_308e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(5)) }));
            // BAR_312 MINION 2/1/3 (Priest): at the start of your turn, a copy of a spell of your opponent's deck to your hand
            cards.Add("BAR_312", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        var spell = PickOne(game, controller.Opponent.DeckZone.Where(p => p is Spell).ToList());
                        if (spell == null || controller.HandZone.IsFull) return;
                        Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, spell.Card));
                    })
                }
            }));
            // BAR_314 SPELL 2 (Priest, Holy): Rank 1, 1 damage to all enemy minions; Rank 2 2, Rank 3 3
            cards.Add("BAR_314", Rank(null, new DamageTask(1, EntityType.OP_MINIONS, true)));
            cards.Add("BAR_314t", Rank(null, new DamageTask(2, EntityType.OP_MINIONS, true)));
            cards.Add("BAR_314t2", Rank(null, new DamageTask(3, EntityType.OP_MINIONS, true)));
            // BAR_315 MINION 2/1/1 (Priest, Legendary): choose an enemy minion; Attack and Health are stolen from it until this has more of each
            // (the least amount that leaves this above it: BAR_315e1 and BAR_315e2 give it, BAR_315e3 and BAR_315e4 take it: the amount, negative for the taking ones, is in script data)
            cards.Add("BAR_315", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (!(source is Minion me) || !(target is Minion foe) || foe.Zone != foe.Controller.BoardZone) return;
                    // the least n with mine + n > theirs - n
                    int Steal(int mine, int theirs, int floor) => Math.Min(theirs < mine ? 0 : (theirs - mine) / 2 + 1, Math.Max(0, theirs - floor));
                    int attack = Steal(me.AttackDamage, foe.AttackDamage, 0), health = Steal(me.Health, foe.Health, 1);
                    if (attack > 0) { Enchant(game, "BAR_315e1", source, me, attack); Enchant(game, "BAR_315e3", source, foe, -attack); }
                    if (health > 0) { Enchant(game, "BAR_315e2", source, me, health); Enchant(game, "BAR_315e4", source, foe, -health); }
                })
            }));
            cards.Add("BAR_315e1", new CardDef(new Power { Enchant = Enchants.Enchants.AddAttackScriptTag }));
            cards.Add("BAR_315e2", new CardDef(new Power { Enchant = Enchants.Enchants.AddHealthScriptTag }));
            cards.Add("BAR_315e3", new CardDef(new Power { Enchant = Enchants.Enchants.AddAttackScriptTag }));
            cards.Add("BAR_315e4", new CardDef(new Power { Enchant = Enchants.Enchants.AddHealthScriptTag }));
            // BAR_316 MINION 4/4/4 (Rogue): 2 damage to a character, 4 if this entered your hand this turn (the hand-entry history)
            cards.Add("BAR_316", new CardDef(OptionalTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (!(target is ICharacter victim)) return;
                    bool fresh = game.HistoryFacts.Query.HandEntries(game.HistoryFacts.Query.ThisTurn).Any(f => f.EntityId == source.Id);
                    Generic.DamageCharFunc((IPlayable)source, victim, fresh ? 4 : 2, false);
                })
            }) { Configure = card => card.ConsumesHistory = true });
            // BAR_317 MINION 3/3/2 (Rogue): after you play a Battlecry or Combo card, draw a card
            cards.Add("BAR_317", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p.Card[GameTag.BATTLECRY] == 1 || p.Card[GameTag.COMBO] == 1),
                    SingleTask = new DrawTask()
                }
            }));
            // BAR_318 SPELL 1 (Rogue, Poison): your weapon gets "After your hero attacks, draw a card" (BAR_318e)
            cards.Add("BAR_318", new CardDef(Req(PlayReq.REQ_WEAPON_EQUIPPED), new Power { PowerTask = new AddEnchantmentTask("BAR_318e", EntityType.WEAPON) }));
            cards.Add("BAR_318e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = new DrawTask() }
            }));
            // BAR_319 SPELL 2 (Rogue): Rank 1, 2 damage; Rank 2 4, Rank 3 6
            cards.Add("BAR_319", Rank(AnyTarget, new DamageTask(2, EntityType.TARGET, true)));
            cards.Add("BAR_319t", Rank(AnyTarget, new DamageTask(4, EntityType.TARGET, true)));
            cards.Add("BAR_319t2", Rank(AnyTarget, new DamageTask(6, EntityType.TARGET, true)));
            // BAR_321 SPELL 1 (Rogue, Poison): your weapon +1 Attack (BAR_321e) and your hero is Immune while attacking (DS1_188e on each attack)
            cards.Add("BAR_321", new CardDef(Req(PlayReq.REQ_WEAPON_EQUIPPED), new Power { PowerTask = new AddEnchantmentTask("BAR_321e", EntityType.WEAPON) }));
            cards.Add("BAR_321e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1)),
                Trigger = new Trigger(TriggerType.TARGET) { TriggerSource = TriggerSource.HERO, SingleTask = new AddEnchantmentTask("DS1_188e", EntityType.HERO) }
            }));
            // BAR_322 WEAPON 3/2/2 (Rogue): after you play a Poison, +1 Durability (BAR_322e)
            cards.Add("BAR_322", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => IsPoison(p.Card)),
                    SingleTask = new AddEnchantmentTask("BAR_322e", EntityType.SOURCE)
                }
            }));
            cards.Add("BAR_322e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1)) }));
            // BAR_324 MINION 4/3/4 (Rogue, Naga): Battlecry and Deathrattle: a random Poison to the hand
            cards.Add("BAR_324", new CardDef(new Power { PowerTask = AddPoison, DeathrattleTask = AddPoison }));
            // BAR_325 MINION 2/3/2 (Demon Hunter, Beast): Deathrattle: summon a Deathrattle minion that costs (3) or less from your hand
            cards.Add("BAR_325", new CardDef(new Power { DeathrattleTask = SummonFromHand(3) }));
            // BAR_326 MINION 3/3/3 (Demon Hunter): Deathrattle: summon a Deathrattle minion that costs (4) or less from your hand
            cards.Add("BAR_326", new CardDef(new Power { DeathrattleTask = SummonFromHand(4) }));
            // BAR_327 SPELL 3 (Demon Hunter): two 2/2 Demons with Lifesteal
            cards.Add("BAR_327", new CardDef(SlotReq, new Power { PowerTask = new SummonTask("BAR_327t", 2, SummonSide.SPELL) }));
            cards.Add("BAR_327t", new CardDef());
            // BAR_328 MINION 4/4/4 (Demon Hunter, Naga): Outcast: draw 2 Deathrattle minions
            cards.Add("BAR_328", new CardDef(new Power { PowerTask = Outcast(ComplexTask.DrawFromDeck(2, SelfCondition.IsDeathrattleMinion)) }));
            // BAR_329 MINION 3/7/3 (Demon Hunter): summon 3 Deathrattle minions that cost (5) or less from your deck
            cards.Add("BAR_329", new CardDef(new Power
            {
                PowerTask = new RecruitTask(3, SelfCondition.IsDeathrattleMinion, new SelfCondition(p => p.Card.Cost <= 5))
            }));
            // BAR_330 WEAPON 1/1/2 (Demon Hunter): Deathrattle: draw a Deathrattle minion
            cards.Add("BAR_330", new CardDef(new Power { DeathrattleTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsDeathrattleMinion) }));
            // BAR_333 MINION 3/4/4 (Demon Hunter, Legendary): Outcast: Immune this turn (BAR_333e); attack the left and right-most enemy minions
            cards.Add("BAR_333", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    Outcast(new AddEnchantmentTask("BAR_333e", EntityType.SOURCE)),
                    new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (!(source is Minion me)) return;
                        var foes = controller.Opponent.BoardZone;
                        if (foes.Count == 0) return;
                        var targets = new List<Minion> { foes[0] };
                        if (foes.Count > 1) targets.Add(foes[foes.Count - 1]);
                        foreach (var foe in targets)
                        {
                            if (me.Zone != controller.BoardZone || me.ToBeDestroyed || foe.Zone != controller.Opponent.BoardZone || foe.ToBeDestroyed) continue;
                            game.TaskQueue.StartEvent();
                            new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, me, foe, stack ?? new TaskStack { Playables = new List<IPlayable>() });
                            game.ProcessTasks();
                            game.TaskQueue.EndEvent();
                            game.DeathProcessingAndAuraUpdate();
                        }
                    }))
            }));
            cards.Add("BAR_333e", new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } }));
            // BAR_430 MINION 3/3/3 (Neutral): copy your opponent's Secrets into play (the Secrets this player has not got yet)
            cards.Add("BAR_430", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    foreach (var secret in controller.Opponent.SecretZone.Where(s => s is Spell).ToArray())
                    {
                        if (controller.SecretZone.IsFull) return;
                        if (controller.SecretZone.HasSameCard(secret.Card)) continue;
                        var copy = (Spell)Entity.FromCard(controller, secret.Card);
                        copy.Power?.Trigger?.Activate(copy);
                        controller.SecretZone.Add(copy);
                        if (controller == game.CurrentPlayer) copy.IsExhausted = true;
                    }
                })
            }));
            // BAR_536 SPELL 2 (Druid, Nature): Rank 1, draw a Beast and reduce its Cost by (1) (BAR_536e); Rank 2 (2, BAR_536te), Rank 3 (3, BAR_536t2e)
            cards.Add("BAR_536", Rank(null, LivingSeed("BAR_536e")));
            cards.Add("BAR_536t", Rank(null, LivingSeed("BAR_536te")));
            cards.Add("BAR_536t2", Rank(null, LivingSeed("BAR_536t2e")));
            cards.Add("BAR_536e", CostsLess(1));
            cards.Add("BAR_536te", CostsLess(2));
            cards.Add("BAR_536t2e", CostsLess(3));
            // BAR_539 SPELL 8 (Druid): your Mana Crystals are set to 0 and the cards of the hand and deck cost (1) (BAR_539e)
            cards.Add("BAR_539", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    new ManaCrystalSetTask(0, false).Process(game, controller, source, target, stack);
                    EnchantAll(game, "BAR_539e", source, controller.HandZone.Cast<IPlayable>().Concat(controller.DeckZone));
                })
            }));
            cards.Add("BAR_539e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) }));
            // BAR_540 MINION 4/3/4 (Druid, Draenei, Legendary): Taunt; after a friendly Taunt minion dies, a new copy of it without Taunt
            cards.Add("BAR_540", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p is Minion m && m.HasTaunt),
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (target == null) return;
                        var copy = Summon(game, controller, source, target.Card.Id, SummonSide.DEATHRATTLE);
                        if (copy != null) copy[GameTag.TAUNT] = 0;
                    })
                }
            }));
            // BAR_542 SPELL 5 (Mage): draw 2 cards, refresh 2 Mana Crystals for each spell drawn
            cards.Add("BAR_542", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int spells = 0;
                    for (int i = 0; i < 2; i++) if (Generic.Draw(controller) is Spell) spells++;
                    if (spells > 0) new ManaCrystalFullTask(2 * spells).Process(game, controller, source, target, stack);
                })
            }));
            // BAR_544 MINION 4/3/4 (Mage): fire your Hero Power at all enemies
            cards.Add("BAR_544", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var power = controller.Hero.HeroPower;
                    if (power == null) return;
                    if (!power.Card.RequiresTarget && !power.Card.RequiresTargetIfAvailable)
                    {
                        FireHeroPower(game, power, null);
                        return;
                    }
                    foreach (var enemy in EnemyCharacters(controller).ToArray())
                        if (!enemy.ToBeDestroyed && !(enemy is Minion m && m.Untouchable)) FireHeroPower(game, power, enemy);
                })
            }));
            // BAR_545 MINION 3/4/3 (Mage, Elemental): cards that did not start in your deck cost (2) less, but not less than (1) (the floor of CostRules)
            cards.Add("BAR_545", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, new Effect(GameTag.COST, EffectOperator.SUB, 2)) { Condition = SelfCondition.IsNotStartInDeck }
            }) { Configure = card => card.ConsumesHistory = true });
            cards.Add("BAR_545e", CostsLess(2));
            // BAR_546 SPELL 1 (Mage, Fire): your Hero Power deals 1 more damage this game (BAR_546e on the hero)
            cards.Add("BAR_546", new CardDef(new Power { PowerTask = new AddEnchantmentTask("BAR_546e", EntityType.HERO) }));
            cards.Add("BAR_546e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.HEROPOWER_DAMAGE, EffectOperator.ADD, 1)) }));
            cards.Add("BAR_546e2", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.HEROPOWER_DAMAGE, EffectOperator.ADD, 1)) }));
            // BAR_547 MINION 8/8/8 (Mage, Naga, Legendary): with 10 damage dealt by your Hero Power this game, 10 damage to all enemies
            cards.Add("BAR_547", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.NumHeroPowerDamageThisGame >= 10),
                    new DamageTask(10, EntityType.ENEMIES))
            }));
        }

        // The Chain Lightning tasks: the damage to the target minion and a random adjacent one
        private static ISimpleTask ChainLightning(int amount) => ComplexTask.Create(
            new IncludeAdjacentTask(EntityType.TARGET),
            new RandomTask(1, EntityType.STACK),
            new DamageTask(amount, EntityType.STACK, true),
            new DamageTask(amount, EntityType.TARGET, true));

        // Freezes up to n random enemy minions
        private static ISimpleTask FreezeRandom(int n) => ComplexTask.Create(
            new IncludeTask(EntityType.OP_MINIONS),
            new RandomTask(n, EntityType.STACK),
            ComplexTask.Freeze(EntityType.STACK));

        // A random Poison of the pool to the hand
        private static readonly ISimpleTask AddPoison = new CustomTask((game, controller, source, target, stack) =>
            AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, CardClass.INVALID, IsPoison)));

        // A Deathrattle minion of the hand that costs n or less is summoned
        private static ISimpleTask SummonFromHand(int n) => ComplexTask.Create(
            new IncludeTask(EntityType.HAND),
            new FilterStackTask(SelfCondition.IsDeathrattleMinion, new SelfCondition(p => p.Cost <= n)),
            new RandomTask(1, EntityType.STACK),
            new RemoveFromHand(EntityType.STACK),
            new SummonTask());

        // Draws a Beast of the deck and reduces its Cost with the row
        private static ISimpleTask LivingSeed(string enchantmentId) => new CustomTask((game, controller, source, target, stack) =>
        {
            var drawn = DrawWhere(game, controller, p => p is Minion m && m.IsRace(Race.BEAST));
            if (drawn != null) Enchant(game, enchantmentId, source, drawn);
        });

        // Fires the Hero Power's effect at the target without paying for it
        private static void FireHeroPower(Game game, HeroPower power, ICharacter target)
        {
            game.TaskQueue.StartEvent();
            power.ActivateTask(PowerActivation.POWER, target, 0);
            game.ProcessTasks();
            game.TaskQueue.EndEvent();
            game.DeathProcessingAndAuraUpdate();
        }
    }
}
