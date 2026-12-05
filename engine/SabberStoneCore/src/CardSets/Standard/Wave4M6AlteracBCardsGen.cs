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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M6: Fractured in Alterac Valley, AV_226 to AV_711 (see <see cref="Wave4M6CardsGen"/>).</summary>
    public static class Wave4M6AlteracBCardsGen
    {
        private static CardDef Plain() => new CardDef();

        /// <summary>A hand cost aura of the enchantment on the controller that ends once a card of the filter is played.</summary>
        internal static CardDef NextCardCostsLess(int amount, Func<IEntity, bool> filter, bool thisTurn = false) => new CardDef(new Power
        {
            Trigger = thisTurn ? new Trigger(TriggerType.TURN_END) { EitherTurn = true, SingleTask = RemoveEnchantmentTask.Task } : null,
            Aura = new Aura(AuraType.HAND, Effects.ReduceCost(amount))
            {
                Restless = true,
                Condition = new SelfCondition(me => filter(me)),
                RemoveTrigger = (TriggerType.PLAY_CARD, new SelfCondition(me => filter(me)))
            }
        });

        private static void Hit(Game game, IPlayable source, Minion m)
        {
            Generic.DamageCharFunc(source, m, 1, true);
            m.IsFrozen = true;
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // AV_226 SPELL 2 (Hunter, Secret): when your opponent casts a spell, return it to their hand instead; it costs (1) more (AV_226e)
            cards.Add("AV_226", new CardDef(new Power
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
                            Enchant(game, "AV_226e", source, copy);
                        }),
                        new FuncNumberTask((IPlayable p) =>
                        {
                            Trigger.InvalidateAll(p.Game);
                            return 0;
                        })),
                    FastExecution = true,
                }
            }));
            cards.Add("AV_226e", new CardDef(new Power { Enchant = new Enchant(Effects.AddCost(1)) }));
            // AV_250 SPELL 3 (Shaman): 1 damage to a minion and Freeze it; if it survives, repeat this on another minion
            cards.Add("AV_250", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var done = new HashSet<int>();
                    var current = target as Minion;
                    while (current != null)
                    {
                        done.Add(current.Id);
                        Hit(game, (IPlayable)source, current);
                        game.DeathProcessingAndAuraUpdate();
                        if (current.IsDead || current.Zone?.Type != Zone.PLAY) return;
                        current = PickOne(game, game.Minions.Where(m => !done.Contains(m.Id) && !m.ToBeDestroyed && m.Health > 0 && !m.Untouchable).ToList());
                    }
                })
            }));
            // AV_251 MINION 3/?/3 (Shaman): after an enemy is Frozen, deal 3 damage to it
            cards.Add("AV_251", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.FROZEN)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target is ICharacter victim && source is IPlayable me) Generic.DamageCharFunc(me, victim, 3, false);
                    })
                }
            }));
            // AV_257 MINION 6/?/7 (Shaman, Elemental, Legendary): Battlecry: for each Frost spell you've cast this game, summon a 3/4 Elemental that Freezes (AV_257t)
            cards.Add("AV_257", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int count = CastSpells(game, controller).Count(IsFrost);
                    for (int i = 0; i < count && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "AV_257t", SummonSide.RIGHT);
                })
            }) { Configure = card => card.ConsumesHistory = true });
            cards.Add("AV_257t", Plain());
            // AV_292 SPELL 3 (Druid): give a minion +2/+2 (AV_292e), then give your Beasts +1/+1 (AV_292e2)
            cards.Add("AV_292", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, "AV_292e", source, target);
                    foreach (var m in controller.BoardZone.Where(x => x.IsRace(Race.BEAST)).ToList()) Enchant(game, "AV_292e2", source, m);
                })
            }));
            cards.Add("AV_292e", PlusPlus(2));
            cards.Add("AV_292e2", PlusPlus(1));
            // AV_294 MINION 2/?/2 (Druid, Beast): Battlecry: give all other friendly characters +1 Attack this turn (AV_294e)
            cards.Add("AV_294", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.Where(x => x.Id != source.Id).ToList()) TurnEffect(game, source, m, "AV_294e");
                    TurnEffect(game, source, controller.Hero, "AV_294e");
                })
            }));
            cards.Add("AV_294e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) { IsOneTurnEffect = true } }));
            // AV_295 SPELL 2 (Druid, Choose One): draw your lowest Cost card; or draw your highest Cost card
            cards.Add("AV_295", new CardDef());
            cards.Add("AV_295a", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DrawByCost(game, controller, false))
            }));
            cards.Add("AV_295b", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DrawByCost(game, controller, true))
            }));
            // AV_296 MINION 2/?/3 (Druid): Battlecry: your next Choose One card costs (2) less (AV_296e's hand aura, until one is played)
            cards.Add("AV_296", new CardDef(new Power { PowerTask = new AddEnchantmentTask("AV_296e", EntityType.CONTROLLER) }));
            cards.Add("AV_296e", NextCardCostsLess(2, me => me is IPlayable p && p.Card.ChooseOne));
            // AV_312 MINION 3/?/3 (Warlock): Battlecry: destroy a friendly minion; summon a minion from your deck that costs (1) more
            cards.Add("AV_312", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET, PlayReq.REQ_NONSELF_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim)) return;
                    int cost = victim.Cost + 1;
                    victim.Destroy();
                    game.DeathProcessingAndAuraUpdate();
                    var pick = PickOne(game, DeckMinions(controller).Where(m => m.Cost == cost).ToList());
                    SummonFromDeck(game, controller, source, pick);
                })
            }));
            // AV_321 MINION 4/?/3 (Warrior): after you play a Taunt minion, draw a card
            cards.Add("AV_321", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventSource is Minion m && m.HasTaunt),
                    SingleTask = new DrawTask()
                }
            }));
            // AV_322 SPELL 3 (Warrior): destroy a damaged minion; Freeze all other minions
            cards.Add("AV_322", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_DAMAGED_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    target?.Destroy();
                    foreach (var m in game.Minions.Where(x => target == null || x.Id != target.Id).ToList()) m.IsFrozen = true;
                })
            }));
            // AV_323 MINION 2/?/3 (Warrior, Taunt): Battlecry: add two 2/4 Grunts with Taunt (AV_323t) to your hand
            cards.Add("AV_323", new CardDef(new Power { PowerTask = new AddCardTo("AV_323t", EntityType.HAND, 2) }));
            cards.Add("AV_323t", Plain());
            // AV_324 SPELL 1 (Priest): choose a minion; it steals 1 Health from all other minions (AV_324e2 on it, AV_324e3 on the others)
            cards.Add("AV_324", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var others = game.Minions.Where(m => target == null || m.Id != target.Id).ToList();
                    foreach (var m in others) Enchant(game, "AV_324e3", source, m);
                    if (target != null && others.Count > 0) Enchant(game, "AV_324e2", source, target, 0, others.Count);
                })
            }));
            cards.Add("AV_324e2", ScriptStats);
            cards.Add("AV_324e3", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(-1)) }));
            // AV_326 MINION 1/?/2 (Priest, Elemental): after a friendly minion is healed, give it +2 Attack (AV_326e)
            cards.Add("AV_326", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.HEAL)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    SingleTask = new AddEnchantmentTask("AV_326e", EntityType.EVENT_TARGET)
                }
            }));
            cards.Add("AV_326e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // AV_328 MINION 5/?/5 (Priest, Naga, Taunt): Deathrattle: draw a Holy spell and a Shadow spell
            cards.Add("AV_328", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    DrawWhere(game, controller, p => IsHoly(p));
                    DrawWhere(game, controller, p => IsShadow(p));
                })
            }));
            // AV_329 SPELL 2 (Priest): give a minion +2 Health, then set its Attack to be equal to its Health (AV_329e)
            cards.Add("AV_329", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    int health = m.Health + 2;
                    Enchant(game, "AV_329e", source, m, health - m.AttackDamage, 2);
                })
            }));
            cards.Add("AV_329e", ScriptStats);
            // AV_330 SPELL 1 (Priest): restore 3 Health to all characters; if any are still damaged, draw a card
            cards.Add("AV_330", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new HealTask(3, EntityType.ALL),
                    Cust((game, controller, source, target) =>
                    {
                        bool damaged = game.Minions.Any(m => m.Damage > 0) || game.Heroes.Any(h => h.Damage > 0);
                        if (damaged) Generic.Draw(controller);
                    }))
            }));
            // AV_331 MINION 1/?/4 (Priest, Legendary): Battlecry: take control of an enemy minion; Deathrattle: give the minion back
            cards.Add("AV_331", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion stolen) || !(source is Minion me)) return;
                    var owner = stolen.Controller;
                    new ControlTask(EntityType.TARGET).Process(game, controller, source, target, new TaskStack());
                    if (stolen.Controller == controller) me[GameTag.TAG_SCRIPT_DATA_NUM_1] = stolen.Id;
                }),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int id = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
                    if (id <= 0 || !game.IdEntityDic.TryGetValue(id, out var entity) || !(entity is Minion stolen)) return;
                    if (stolen.Zone?.Type != Zone.PLAY || stolen.Controller != controller) return;
                    var back = controller.Opponent;
                    if (back.BoardZone.IsFull) { stolen.Destroy(); return; }
                    new ControlTask(EntityType.TARGET).Process(game, back, source, stolen, new TaskStack());
                })
            }));
            // AV_333 SPELL 3 (Hunter): Discover a friendly Beast that died this game; summon it
            cards.Add("AV_333", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var beasts = game.HistoryFacts.Query.Deaths().Where(f => f.ControllerId == controller.Id && f.DefinitionKnown)
                        .Select(f => f.Definition.ReadDefinition()).Where(c => c.Type == CardType.MINION && c.IsRace(Race.BEAST)).ToList();
                    var offers = Offer(game, beasts);
                    if (offers.Length == 0) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers, null);
                })
            }) { Configure = card => card.ConsumesHistory = true });
            // AV_334 MINION 4/?/4 (Hunter, Beast): Rush; Deathrattle: your next Beast costs (2) less (AV_334e2)
            cards.Add("AV_334", new CardDef(new Power { DeathrattleTask = new AddEnchantmentTask("AV_334e2", EntityType.CONTROLLER) }));
            cards.Add("AV_334e2", NextCardCostsLess(2, me => me is Minion m && m.IsRace(Race.BEAST)));
            // AV_338 SPELL 3 (Paladin): give a minion +2/+1 (AV_338e) and Divine Shield; it gains Lifesteal until end of turn (AV_338e2)
            cards.Add("AV_338", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("AV_338e", EntityType.TARGET),
                    ComplexTask.DivineShield(EntityType.TARGET),
                    Cust((game, controller, source, target) => TurnEffect(game, source, target, "AV_338e2")))
            }));
            cards.Add("AV_338e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) }));
            cards.Add("AV_338e2", new CardDef(new Power { Enchant = new Enchant(Effects.Lifesteal) { IsOneTurnEffect = true } }));
            // AV_339 MINION 8/?/8 (Paladin, Rush): after this attacks a minion, summon a 5/5 Defender with Taunt (AV_342t)
            cards.Add("AV_339", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = new SummonTask(StormpikeDefender, SummonSide.RIGHT)
                }
            }));
            // AV_341 WEAPON 3/?/5 (Paladin): Deathrattle: summon the lowest Cost minion in your hand
            cards.Add("AV_341", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var minions = controller.HandZone.Where(p => p is Minion).ToList();
                    if (minions.Count == 0 || controller.BoardZone.IsFull) return;
                    int low = minions.Min(p => p.Cost);
                    var pick = PickOne(game, minions.Where(p => p.Cost == low).ToList());
                    var stack = new TaskStack { Playables = new List<IPlayable> { pick } };
                    new RemoveFromHand(EntityType.STACK).Process(game, controller, source, null, stack);
                    new SummonTask(SummonSide.DEFAULT, removeFromStack: true).Process(game, controller, source, null, stack);
                })
            }));
            // AV_342 SPELL 5 (Paladin): summon a 5/5 Defender with Taunt (AV_342t); if your hero was healed this turn, summon another
            cards.Add("AV_342", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool healed = controller.AmountHeroHealedThisTurn > 0;
                    Summon(game, controller, source, StormpikeDefender, SummonSide.SPELL);
                    if (healed) Summon(game, controller, source, StormpikeDefender, SummonSide.SPELL);
                })
            }));
            cards.Add("AV_342t", Plain());
            // AV_343 MINION 3/?/3 (Paladin): Battlecry: draw a spell that costs (3) or less; it costs (0) this turn (AV_343e)
            cards.Add("AV_343", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Spell && p.Cost <= 3);
                    if (drawn != null) TurnEffect(game, source, drawn, "AV_343e");
                })
            }));
            cards.Add("AV_343e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { IsOneTurnEffect = true } }));
            // AV_401 MINION 2/?/2 (Neutral): after you cast a spell, give a random minion in your hand +1/+1 (AV_401e)
            cards.Add("AV_401", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = ComplexTask.BuffRandomMinion(EntityType.HAND, "AV_401e")
                }
            }));
            cards.Add("AV_401e", PlusPlus(1));
            // AV_403 MINION 5/?/5 (Rogue, Legendary): Battlecry: replace your minions in hand and deck with ones from other classes; they cost (2) less (AV_403e2)
            cards.Add("AV_403", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Class != CardClass.NEUTRAL && c.Class != controller.HeroClass && c.Collectible);
                    if (pool.Length == 0) return;
                    foreach (var p in controller.HandZone.Concat(controller.DeckZone).Where(x => x is Minion).ToList())
                    {
                        var changed = Generic.ChangeEntityBlock.Invoke(controller, p, PickOne(game, pool), false);
                        if (changed != null) Enchant(game, "AV_403e2", source, changed);
                    }
                })
            }));
            cards.Add("AV_403e2", CostsLess(2));
            // AV_601 MINION 2/?/2 (Rogue, Naga, Stealth): after you play a Deathrattle minion, become a 2/2 copy of it with Rush (AV_601e)
            cards.Add("AV_601", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventSource is Minion m && m.HasDeathrattle && m.Id != me.Id),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var played = game.CurrentEventData?.EventSource as Minion;
                        if (played == null || !(source is Minion me)) return;
                        var card = played.Card;
                        if (!Generic.TransformBlock.Invoke(controller, card, me)) return;
                        var now = controller.BoardZone.FirstOrDefault(m => m.Card.Id == card.Id && m.Id != played.Id && m.Id != me.Id) ?? me;
                        Enchant(game, "AV_601e", source, now);
                        now.IsRush = true;
                    })
                }
            }));
            cards.Add("AV_601e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(2)) }));
            // AV_710 SPELL 2 (Rogue): Discover a Deathrattle minion from another class; it costs (2) less (AV_710e)
            var av710 = Follow("AV_710", (g, c, s, chosen, d) => Enchant(g, "AV_710e", s, chosen));
            cards.Add("AV_710", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Deathrattle && c.Class != CardClass.NEUTRAL && c.Class != controller.HeroClass);
                    DiscoverToHand(game, controller, source, Offer(game, pool), av710);
                })
            }));
            cards.Add("AV_710e", CostsLess(2));
            // AV_711 MINION 3/?/3 (Rogue): Battlecry: if you're holding a card from another class, summon a copy of this
            cards.Add("AV_711", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!controller.HandZone.Any(p => p.Card.Class != CardClass.NEUTRAL && p.Card.Class != controller.HeroClass)) return;
                    Summon(game, controller, source, source.Card.Id, SummonSide.RIGHT);
                })
            }));
        }

        private static void DrawByCost(Game game, Controller controller, bool highest)
        {
            if (controller.DeckZone.Count == 0) { Generic.Draw(controller); return; }
            int best = highest ? controller.DeckZone.Max(p => p.Cost) : controller.DeckZone.Min(p => p.Cost);
            var pick = PickOne(game, controller.DeckZone.Where(p => p.Cost == best).ToList());
            Generic.Draw(controller, pick);
        }
    }
}
