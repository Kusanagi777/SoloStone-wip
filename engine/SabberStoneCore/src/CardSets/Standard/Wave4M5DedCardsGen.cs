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
    /// <summary>Cards wave 4, batch M5: the Defias Brotherhood / Pirate cards of United in Stormwind (DED_*; see <see cref="Wave4M5CardsGen"/>).</summary>
    public static class Wave4M5DedCardsGen
    {
        // Edwin: draws a card; playing it this turn gives Edwin +2/+2 and repeats (DED_510e on the controller holds the card and Edwin)
        private static void EdwinDraw(Game game, Controller controller, IEntity edwin)
        {
            var drawn = Generic.Draw(controller);
            if (drawn == null || drawn.Zone != controller.HandZone) return;
            TurnEffect(game, edwin, controller, "DED_510e", drawn.Id, edwin.Id);
        }

        // Goliath: each rocket is a pick among the enemy minions (a Choice of their entities, the next rocket's Choice chained as its NextChoice);
        // with one target left the rockets all go to it without asking
        private static Action<Game, Controller, IEntity, IPlayable, int[]> RocketsFollow;

        private static void Rockets(Game game, Controller controller, IEntity source, int left, Choice parent)
        {
            while (left > 0)
            {
                var targets = controller.Opponent.BoardZone.Where(m => !m.Untouchable && !m.ToBeDestroyed && m.Health > 0).ToList();
                if (targets.Count == 0) return;
                if (targets.Count == 1)
                {
                    Generic.DamageCharFunc((IPlayable)source, targets[0], 2, false);
                    left--;
                    continue;
                }
                int remaining = left - 1;
                var after = FollowUp(RocketsFollow, new[] { remaining }, false);
                if (parent == null)
                {
                    if (!Generic.CreateChoice.Invoke(controller, source, ChoiceType.GENERAL, ChoiceAction.STACK, targets.Select(m => m.Id).ToList())) return;
                    controller.Choice.AfterChooseTask = after;
                }
                else
                {
                    parent.NextChoice = new Choice(controller)
                    {
                        ChoiceType = ChoiceType.GENERAL,
                        ChoiceAction = ChoiceAction.STACK,
                        Choices = targets.Select(m => m.Id).ToList(),
                        SourceId = source.Id,
                        AfterChooseTask = after
                    };
                }
                return;
            }
        }

        private static void RecastLast(Game game, Controller c, Func<PlayHistoryEntry, bool> which, ICharacter target = null)
        {
            var last = c.PlayHistory.LastOrDefault(e => e.SourceCard.Type == CardType.SPELL && which(e));
            if (last.SourceCard == null) return;
            Recast(game, c, last.SourceCard, last.SubOption, target);
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            RocketsFollow = Follow("DED_525", (g, player, src, chosen, d) =>
            {
                if (chosen is Minion hit && hit.Zone == player.Opponent.BoardZone) Generic.DamageCharFunc((IPlayable)src, hit, 2, false);
                Rockets(g, player, src, d[0], player.Choice);
            });
            // DED_001 MINION 1/1/1 (Druid, Choose One): EX1_165's pattern, DED_001at Shark (3/1 Rush) or DED_001bt Turtle (1/3 Taunt); Choose Both DED_001c
            cards.Add("DED_001", new CardDef(new Power { PowerTask = new TransformTask("DED_001c", EntityType.SOURCE) }));
            cards.Add("DED_001a", new CardDef(new Power { PowerTask = new TransformTask("DED_001at", EntityType.SOURCE) }));
            cards.Add("DED_001b", new CardDef(new Power { PowerTask = new TransformTask("DED_001bt", EntityType.SOURCE) }));
            cards.Add("DED_001at", new CardDef());
            cards.Add("DED_001bt", new CardDef());
            cards.Add("DED_001c", new CardDef());
            // DED_002 SPELL 2 (Druid): Discover a copy of a card in your deck (SW_443-like deck Discover of batch M3); the copy is played this turn
            // -> draw the original (DED_002e on the controller until the end of the turn: copy and original ids)
            cards.Add("DED_002", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => true, (game, controller, source, chosen) =>
                {
                    var copy = Generic.Copy(controller, source, chosen, Zone.HAND);
                    if (copy != null) TurnEffect(game, source, controller, "DED_002e", copy.Id, chosen.Id);
                })
            }));
            cards.Add("DED_002e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || target == null || target.Id != e[GameTag.TAG_SCRIPT_DATA_NUM_1]) return;
                        if (game.IdEntityDic.TryGetValue(e[GameTag.TAG_SCRIPT_DATA_NUM_2], out var original) && original is IPlayable o && o.Zone == controller.DeckZone)
                            Generic.Draw(controller, o);
                        e.Remove();
                    })
                }
            }));
            // DED_003 MINION 2/2/2 (Druid, Pirate): draw a Choose One spell and split it into its two options (ChooseOneOptions)
            cards.Add("DED_003", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Spell && p.Card.ChooseOne);
                    if (drawn == null) return;
                    var options = SabberStoneCore.Loader.ChooseOneOptions.Resolve(drawn.Card);
                    Generic.RemoveFromZone(controller, drawn);
                    foreach (var option in options)
                        if (!controller.HandZone.IsFull) Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, option));
                })
            }));
            // DED_004 WEAPON 1/2/2 (Rogue, Tradeable): after you Trade this, a random spell in your hand costs (1) less (DED_004e)
            TradeRules.Declare("DED_004", (controller, traded) =>
            {
                var spell = PickOne(controller.Game, controller.HandZone.Where(p => p is Spell).ToList());
                ReduceHandCost(controller.Game, traded, spell, "DED_004e");
            });
            cards.Add("DED_004", new CardDef());
            cards.Add("DED_004e", CostsLess(1));
            // DED_005 SPELL 1 (Rogue): swap this for a random card in the opponent's deck (a copy of this is shuffled into theirs)
            cards.Add("DED_005", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var opponent = controller.Opponent;
                    var pick = PickOne(game, opponent.DeckZone.ToList());
                    if (pick == null || controller.HandZone.IsFull) return;
                    Generic.Draw(controller, pick);
                    Generic.ShuffleIntoDeck(opponent, source, Entity.FromCard(opponent, source.Card));
                })
            }));
            // DED_006 MINION 7/6/6 (Warlock, Pirate): your Pirates have Charge (the aura of the board, Pirates only; DED_006e2 is its indicator)
            cards.Add("DED_006", new CardDef(new Power { Aura = new Aura(AuraType.BOARD, Effects.Charge) { Condition = SelfCondition.IsRace(Race.PIRATE) } }));
            cards.Add("DED_006e2", new CardDef());
            // DED_007 MINION 3/5/3 (Hunter, Pirate): 2 damage to a random enemy, repeated for each of your Beasts
            cards.Add("DED_007", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int times = 1 + controller.BoardZone.Count(m => m.Card.IsRace(Race.BEAST));
                    for (int i = 0; i < times; i++) DamageRandomEnemy(game, controller, source, 2);
                })
            }));
            // DED_008 MINION 4/3/3 (Hunter, Beast): a copy of the last friendly Deathrattle minion that died to your hand
            cards.Add("DED_008", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var died = game.HistoryFacts.Query.Deaths().LastOrDefault(f => f.ControllerId == controller.Id && f.DefinitionKnown && f.Definition.ReadDefinition().Deathrattle);
                    if (died == null || controller.HandZone.IsFull) return;
                    Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, died.Definition.ReadDefinition()));
                })
            }) { Configure = card => card.ConsumesHistory = true });
            // DED_009 SPELL 2 (Hunter, Tradeable): +2/+3 to a minion (DED_009e); after you Trade this, a random friendly minion gets Rush
            Action<Controller, IPlayable> biscuit = (controller, traded) =>
            {
                var minion = PickOne(controller.Game, controller.BoardZone.ToList());
                if (minion != null) minion[GameTag.RUSH] = 1;
            };
            TradeRules.Declare("DED_009", biscuit);
            TradeRules.Declare("CORE_DED_009", biscuit);
            cards.Add("DED_009", new CardDef(MinionTarget, new Power { PowerTask = new AddEnchantmentTask("DED_009e", EntityType.TARGET) }));
            cards.Add("DED_009e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3)) }));
            // DED_500 MINION 2/5/2 (Neutral, Pirate, Taunt): swap the Attack of the highest and lowest Attack minion (DED_500e sets it)
            cards.Add("DED_500", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var all = controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => m.Id != source.Id).ToList();
                    if (all.Count < 2) return;
                    int hi = all.Max(m => m.AttackDamage), lo = all.Min(m => m.AttackDamage);
                    if (hi == lo) return;
                    var high = PickOne(game, all.Where(m => m.AttackDamage == hi).ToList());
                    var low = PickOne(game, all.Where(m => m.AttackDamage == lo).ToList());
                    Enchant(game, "DED_500e", source, high, lo);
                    Enchant(game, "DED_500e", source, low, hi);
                })
            }));
            cards.Add("DED_500e", new CardDef(new Power { Enchant = Enchants.Enchants.SetAttackScriptTag }));
            // DED_501 MINION 4/3/4 (Neutral... Shaman? class 5 Paladin, Beast): repeat the last spell you cast on a friendly minion on this
            cards.Add("DED_501", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion me)) return;
                    RecastLast(game, controller, e => e.TargetCard != null && e.TargetCard.Type == CardType.MINION && e.TargetController == controller.PlayerId, me);
                })
            }));
            // DED_502 SPELL 3 (Paladin): a minion's stats become 1/1 (DED_502e); a random minion in your hand gets the lost stats (DED_502e2)
            cards.Add("DED_502", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion minion)) return;
                    int attack = Math.Max(0, minion.AttackDamage - 1), health = Math.Max(0, minion.Health - 1);
                    Enchant(game, "DED_502e", source, minion);
                    var inHand = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                    if (inHand != null && (attack > 0 || health > 0)) Enchant(game, "DED_502e2", source, inHand, attack, health);
                })
            }));
            cards.Add("DED_502e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1)) }));
            cards.Add("DED_502e2", ScriptStats);
            // DED_503 MINION 1/2/1 (Rogue, Pirate): with damage taken this turn by your hero, that much to an enemy minion
            cards.Add("DED_503", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int amount = controller.Hero.DamageTakenThisTurn;
                    if (amount > 0 && target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, amount, false);
                })
            }) { Configure = TargetsWhen(c => c.Hero.DamageTakenThisTurn > 0) });
            // DED_504 SPELL 1 (Rogue, Tradeable): summon 2 1/1 Imps (script data 1 holds the number); Traded: 2 more
            TradeRules.Declare("DED_504", (controller, traded) => traded[GameTag.TAG_SCRIPT_DATA_NUM_1] += 2);
            cards.Add("DED_504", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int count = Math.Max(1, source[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    for (int i = 0; i < count; i++) Summon(game, controller, source, "EX1_598", SummonSide.SPELL);
                })
            }));
            // DED_505 MINION 4/4/4 (Warlock, Demon): Battlecry and Deathrattle: draw a spell; your hero takes damage equal to its Cost
            var hullbreaker = Cust((game, controller, source, target) =>
            {
                var drawn = DrawWhere(game, controller, p => p is Spell);
                if (drawn != null) Generic.DamageCharFunc((IPlayable)source, controller.Hero, drawn.Cost, false);
            });
            cards.Add("DED_505", new CardDef(new Power { PowerTask = hullbreaker, DeathrattleTask = hullbreaker }));
            // DED_506 SPELL 5 (Warrior? class 14 Demon Hunter, Tradeable): draw 3 cards; costs (3) if drawn this turn
            cards.Add("DED_506", new CardDef(new Power
            {
                PowerTask = new DrawTask(3),
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.HandEntries(p.Game.HistoryFacts.Query.ThisTurn)
                    .Any(f => f.EntityId == p.Id && (f.EntryKind == HistoryHandEntryKind.Draw)) ? Math.Max(0, p.Card.Cost - 3) : 0)
            }) { Configure = card => card.ConsumesHistory = true });
            // DED_507 MINION 2/3/2 (Demon Hunter, Demon): 2 damage to the left and right-most enemy minions
            cards.Add("DED_507", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var board = controller.Opponent.BoardZone.Where(m => !m.Untouchable).ToList();
                    if (board.Count == 0) return;
                    var first = board.First(); var last = board.Last();
                    Generic.DamageCharFunc((IPlayable)source, first, 2, false);
                    if (last != first) Generic.DamageCharFunc((IPlayable)source, last, 2, false);
                })
            }));
            // DED_508 SPELL 6 (Demon Hunter): summon two minions from your deck; they fight (each deals its Attack to the other)
            cards.Add("DED_508", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var summoned = new List<Minion>();
                    for (int i = 0; i < 2; i++)
                    {
                        var pick = PickOne(game, controller.DeckZone.Where(p => p is Minion).ToList());
                        if (pick == null || controller.BoardZone.IsFull) break;
                        var copy = Summon(game, controller, source, pick.Card.Id, SummonSide.SPELL);
                        if (copy != null) { Generic.RemoveFromZone(controller, pick); summoned.Add(copy); }
                    }
                    if (summoned.Count == 2) Fight(game, (IPlayable)source, summoned[0], summoned[1]);
                })
            }));
            // DED_509 MINION 3/3/3 (Shaman, Beast): repeat the last Battlecry you played (Shudderwock's way: a random legal target)
            cards.Add("DED_509", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => RepeatBattlecry(game, controller, source, controller.PlayHistory.LastOrDefault(e => e.SourceId != source.Id && e.SourceCard.Type == CardType.MINION && e.SourceCard[GameTag.BATTLECRY] == 1).SourceCard)) }));
            // DED_510 MINION 4/4/4 (Rogue, Pirate, Legendary): draw a card; if you play it this turn, +2/+2 (DED_510e2) and repeat
            cards.Add("DED_510", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => EdwinDraw(game, controller, source)) }));
            cards.Add("DED_510e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || target == null || target.Id != e[GameTag.TAG_SCRIPT_DATA_NUM_1]) return;
                        e.Remove();
                        if (!game.IdEntityDic.TryGetValue(e[GameTag.TAG_SCRIPT_DATA_NUM_2], out var edwin) || !(edwin is Minion m) || m.Zone != controller.BoardZone) return;
                        Enchant(game, "DED_510e2", edwin, m);
                        EdwinDraw(game, controller, m);
                    })
                }
            }));
            cards.Add("DED_510e2", PlusPlus(2));
            // DED_511 MINION 4/3/4 (Shaman, Pirate): end of your turn, your weapon becomes a random weapon that costs (1) more
            cards.Add("DED_511", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var weapon = controller.Hero.Weapon;
                        if (weapon == null) return;
                        int cost = weapon.Card.Cost + 1;
                        var pool = PoolOf(source, CardType.WEAPON, CardClass.INVALID, c => c.Cost == cost);
                        var card = PickOne(game, pool);
                        if (card != null) new WeaponTask(card.Id).Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });
                    })
                }
            }));
            // DED_512 SPELL 3 (Priest? Death Knight class 6 is Priest: Shadow... Tradeable): resurrect 1 friendly Deathrattle minion; Traded: 1 more
            TradeRules.Declare("DED_512", (controller, traded) => traded[GameTag.TAG_SCRIPT_DATA_NUM_1] += 1);
            cards.Add("DED_512", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int count = Math.Max(1, source[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    ComplexTask.SummonRandomMinionThatDied(amount: count, deadCard: card => card.Deathrattle).Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            // DED_513 MINION 3/2/3 (Priest, Pirate): with a Shadow spell in your hand, 2 damage
            cards.Add("DED_513", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter victim && controller.HandZone.Any(IsShadow)) Generic.DamageCharFunc((IPlayable)source, victim, 2, false);
                })
            }) { Configure = TargetsWhen(c => c.HandZone.Any(IsShadow)) });
            // DED_514 MINION 3/3/3 (Priest, Beast): add a copy of the next card your opponent plays to your hand (DED_514e on the controller)
            cards.Add("DED_514", new CardDef(new Power { PowerTask = new AddEnchantmentTask("DED_514e", EntityType.CONTROLLER) }));
            cards.Add("DED_514e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    RemoveAfterTriggered = true,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target == null || controller.HandZone.IsFull) return;
                        Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, target.Card));
                    })
                }
            }));
            // DED_515 MINION 6/4/6 (Mage, Beast): repeat the last spell you cast that costs (6) or more
            cards.Add("DED_515", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => RecastLast(game, controller, e => e.SourceCard.Cost >= 6))
            }));
            // DED_516 MINION 3/4/3 (Mage, Pirate): draw a spell; gain Armor equal to its Cost
            cards.Add("DED_516", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Spell);
                    if (drawn != null && drawn.Cost > 0) new ArmorTask(drawn.Cost).Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            // DED_517 SPELL 5 (Mage): 8 damage to an enemy minion; summon a Remnant with stats equal to the excess damage
            cards.Add("DED_517", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim)) return;
                    int amount = SpellDamageRules.Amount((IPlayable)source, 8), health = victim.Health;
                    int taken = Generic.DamageCharFunc((IPlayable)source, victim, 8, true);
                    int excess = amount - health;
                    if (taken <= 0 || excess <= 0) return;
                    var remnant = Summon(game, controller, source, "DED_517t", SummonSide.SPELL);
                    if (remnant != null) { remnant.AttackDamage = excess; remnant.BaseHealth = excess; }
                })
            }));
            cards.Add("DED_517t", new CardDef());
            // DED_518 SPELL 2 (Hunter? class 10 Warrior): 3 damage to a minion and 1 to all other minions
            cards.Add("DED_518", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var others = controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(m => m.Id != target?.Id).ToArray();
                    if (target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, 3, true);
                    foreach (var m in others) Generic.DamageCharFunc((IPlayable)source, m, 1, true);
                })
            }));
            // DED_519 MINION 3/3/3 (Warrior, Pirate): after your hero attacks, 2 damage to a random enemy twice
            cards.Add("DED_519", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        for (int i = 0; i < 2; i++) DamageRandomEnemy(game, controller, source, 2);
                    })
                }
            }));
            // DED_522 MINION 2/3/2 (Shaman, Murloc, Legendary): Lifesteal; Deathrattle: equip a 2/3 Stirring Rod with Lifesteal
            cards.Add("DED_522", new CardDef(new Power { DeathrattleTask = new WeaponTask("DED_522t") }));
            cards.Add("DED_522t", new CardDef());
            // DED_523 MINION 2/3/2 (Warlock? class 12 neutral, Pirate): destroy a Beast and gain +1/+1 (DED_523e)
            cards.Add("DED_523", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.BEAST } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DestroyTask(EntityType.TARGET),
                    new ConditionTask(EntityType.TARGET, new SelfCondition(p => p is Minion)),
                    new FlagTask(true, new AddEnchantmentTask("DED_523e", EntityType.SOURCE)))
            }));
            cards.Add("DED_523e", PlusPlus(1));
            // DED_524 MINION 3/4/3 (Neutral, Pirate): draw a card for each different spell school you've cast this game
            cards.Add("DED_524", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int schools = game.HistoryFacts.Query.Casts().Where(f => f.ControllerId == controller.Id && f.SpellSchool != 0).Select(f => f.SpellSchool).Distinct().Count();
                    for (int i = 0; i < schools; i++) Generic.Draw(controller);
                })
            }) { Configure = card => card.ConsumesHistory = true });
            // DED_525 MINION 8/8/8 (Warlock? neutral, Mech, Legendary): fire five rockets at enemy minions that deal 2 damage each, you pick the targets
            cards.Add("DED_525", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Rockets(game, controller, source, 5, null)) }));
            // DED_527 WEAPON 4/5/4 (Warrior, Tradeable): after you Trade this, +2 Durability (DED_527e)
            TradeRules.Declare("DED_527", (controller, traded) => Enchant(controller.Game, "DED_527e", traded, traded));
            cards.Add("DED_527", new CardDef());
            cards.Add("DED_527e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.DURABILITY, EffectOperator.ADD, 2)) }));
        }
    }
}
