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
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M14CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M14, part B: the spells, weapons and Locations of Titans (TTN_ and YOG_).</summary>
    public static class Wave4M14BCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Spells(cards);
            Yogg(cards);
        }

        private static void DamageAllEnemies(Game game, IEntity source, Controller controller, int amount, bool spell)
        {
            foreach (var e in LivingEnemies(controller).ToArray()) Generic.DamageCharFunc((IPlayable)source, e, amount, spell);
        }

        private static void Spells(Dictionary<string, CardDef> cards)
        {
            // TTN_719 SPELL 2 (Rogue): get three 1/1 Magnetic Sparkbots with random Bonus Effects (TTN_719t..t7)
            cards.Add("TTN_719", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++) GetSparkbot(game, controller);
                })
            }));
            // TTN_081 SPELL 1 (Hunter): get three 4/1 Worms (TTN_081t, cost (1))
            cards.Add("TTN_081", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++) AddCardToHand(controller, Cards.FromId("TTN_081t"));
                })
            }));
            cards.Add("TTN_081t", new CardDef());
            // TTN_085 SPELL 5 (Mage, Epic): draw 2 cards; costs (1) less for each different spell school you've cast this game
            cards.Add("TTN_085", new CardDef(new Power
            {
                PowerTask = new DrawTask(2),
                Aura = new AdaptiveCostEffect(p => SchoolsCast(p.Controller).Count)
            }) { Configure = UsesHistory });
            // TTN_476 SPELL 1 (Mage, Rare): discover a spell from a spell school you haven't cast this game (from any class)
            cards.Add("TTN_476", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var cast = SchoolsCast(controller);
                    var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c[GameTag.SPELL_SCHOOL] != 0 && !cast.Contains(c[GameTag.SPELL_SCHOOL]));
                    DiscoverToHand(game, controller, source, Offer(game, pool));
                })
            }) { Configure = UsesHistory });
            // TTN_480 SPELL 7 (Mage, Epic): for each spell school you have cast this game, summon a 4/5 Vortex with a random Bonus Effect (TTN_480t..t7)
            cards.Add("TTN_480", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = SchoolsCast(controller).Count;
                    for (int i = 0; i < n && !controller.BoardZone.IsFull; i++)
                    {
                        int k = game.Random.Next(8);
                        game.OnRandomHappened(true);
                        Summon(game, controller, source, "TTN_480t" + (k == 0 ? "" : k.ToString()), SummonSide.SPELL);
                    }
                })
            }) { Configure = UsesHistory });
            for (int i = 0; i < 8; i++) cards.Add("TTN_480t" + (i == 0 ? "" : i.ToString()), new CardDef());
            // TTN_460 SPELL 3 (Warlock, Rare): deal 5 damage randomly split among all enemy minions; restore 2 Health to your hero for each killed
            cards.Add("TTN_460", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var hit = new HashSet<Minion>();
                    for (int i = 0; i < 5; i++)
                    {
                        var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                        if (pick == null) break;
                        hit.Add(pick);
                        Generic.DamageCharFunc((IPlayable)source, pick, 1, false);
                    }
                    int killed = hit.Count(Dead);
                    for (int i = 0; i < killed; i++) controller.Hero.TakeHeal((IPlayable)source, 2);
                })
            }));
            // TTN_463 SPELL 4 (Warlock): discard your highest Cost card; deal damage equal to its Cost to all minions
            cards.Add("TTN_463", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.HandZone.IsEmpty) return;
                    int top = controller.HandZone.Max(p => p.Cost);
                    var pick = PickOne(game, controller.HandZone.Where(p => p.Cost == top).ToList());
                    Generic.DiscardBlock.Invoke(controller, pick);
                    foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray()) Generic.DamageCharFunc((IPlayable)source, m, top, true);
                })
            }));
            // TTN_483 SPELL 4 (Priest): give all enemy minions -2 Attack (TTN_483e); destroy any with 0 Attack
            cards.Add("TTN_483", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var minions = controller.Opponent.BoardZone.ToArray();
                    foreach (var m in minions) Enchant(game, "TTN_483e", source, m);
                    foreach (var m in minions) if (!Dead(m) && m.AttackDamage <= 0) m.Destroy();
                })
            }));
            cards.Add("TTN_483e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(-2)) }));
            // TTN_486 SPELL 1 (Warlock): give a friendly minion +3/+3 until your next turn (TTN_486e)
            cards.Add("TTN_486", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is Minion m) Enchant(game, "TTN_486e", source, m); })
            }));
            cards.Add("TTN_486e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(3)),
                Trigger = TriggerBuilder.Type(TriggerType.TURN_START).SetTask(RemoveEnchantmentTask.Task)
            }));
            // TTN_504 SPELL 2 (Hunter): Secret: when a friendly minion is attacked, give it +3/+3 (TTN_504e)
            cards.Add("TTN_504", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    Condition = SelfCondition.IsProposedDefender(CardType.MINION),
                    SingleTask = ComplexTask.Secret(new AddEnchantmentTask("TTN_504e", EntityType.EVENT_TARGET))
                }
            }));
            cards.Add("TTN_504e", PlusPlus(3));
            // TTN_728 SPELL 2 (Rogue, Rare): discover a Mech from your deck; give it +2/+1 (TTN_728e1)
            cards.Add("TTN_728", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Minion m && m.Card.IsRace(Race.MECHANICAL), (game, controller, source, chosen) =>
                {
                    foreach (var copy in controller.DeckZone.Where(p => p.Card.IsSameCardAs(chosen.Card)).Take(1).ToArray())
                    {
                        int index = controller.DeckZone.ToList().IndexOf(copy);
                        var drawn = index >= 0 ? Generic.Draw(controller, index) : null;
                        if (drawn != null) Enchant(game, "TTN_728e1", source, drawn);
                    }
                })
            }));
            cards.Add("TTN_728e1", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) }));
            // TTN_735 SPELL 2 (Death Knight): discover a spell from your deck; if it's a Frost spell, Freeze a random enemy minion
            cards.Add("TTN_735", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Spell, (game, controller, source, chosen) =>
                {
                    foreach (var copy in controller.DeckZone.Where(p => p.Card.IsSameCardAs(chosen.Card)).Take(1).ToArray())
                    {
                        int index = controller.DeckZone.ToList().IndexOf(copy);
                        if (index >= 0) Generic.Draw(controller, index);
                    }
                    if (!IsFrost(chosen.Card)) return;
                    var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                    if (pick != null) pick.IsFrozen = true;
                })
            }));
            // TTN_803 SPELL 2 (Warrior): give a random minion in your hand +3/+3 (TTN_803e); lose 3 Armor to do it again
            cards.Add("TTN_803", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        if (i == 1)
                        {
                            if (controller.Hero.Armor < 3) return;
                            controller.Hero.Armor -= 3;
                        }
                        var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                        if (pick != null) Enchant(game, "TTN_803e", source, pick);
                    }
                })
            }));
            cards.Add("TTN_803e", PlusPlus(3));
            // TTN_831 SPELL 5 (Shaman): deal 3 damage to all enemies; costs (1) less for each Nature spell you've cast this turn
            cards.Add("TTN_831", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DamageAllEnemies(game, source, controller, 3, true)),
                Aura = new AdaptiveCostEffect(p => p.Controller.CardsPlayedThisTurn.Count(c => c.Type == CardType.SPELL && IsNatureCard(c)))
            }));
            // TTN_841 SPELL 5 (Demon Hunter): give your hero +4 Attack this turn (TTN_841e1); costs (1) less for each card you've drawn this turn
            cards.Add("TTN_841", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => TurnEffect(game, source, controller.Hero, "TTN_841e1")),
                Aura = new AdaptiveCostEffect(p => p.Controller.NumCardsDrawnThisTurn)
            }));
            cards.Add("TTN_841e1", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4)) { IsOneTurnEffect = true } }));
            // TTN_853 SPELL 4 (Paladin, Epic): set an enemy minion's Health to 1 (TTN_853e), then deal 1 damage to all enemies
            cards.Add("TTN_853", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m) Enchant(game, "TTN_853e", source, m);
                    DamageAllEnemies(game, source, controller, 1, true);
                })
            }));
            cards.Add("TTN_853e", new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(1)) }));
            // TTN_922 SPELL 1 (Rogue): shuffle the two left-most cards in your hand into your deck; draw 3 cards
            cards.Add("TTN_922", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.Take(2).ToArray())
                    {
                        Generic.RemoveFromZone(controller, p);
                        Generic.ShuffleIntoDeck(controller, source, p);
                    }
                    for (int i = 0; i < 3; i++) Generic.Draw(controller);
                })
            }));
            // TTN_954 SPELL 8 (Druid): give your minions +2/+2 (TTN_954e); costs (1) less for each Treant you've summoned this game
            cards.Add("TTN_954", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => EnchantAll(game, "TTN_954e", source, controller.BoardZone.Cast<IPlayable>())),
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.Summons().Count(f => f.ControllerId == p.Controller.Id && Cards.FromAssetId(f.DbfId)?.Name == "Treant"))
            }) { Configure = UsesHistory });
            cards.Add("TTN_954e", PlusPlus(2));
            // TTN_465 LOCATION 3 (Warlock, Rare): choose a friendly minion; summon a Giant (TTN_465t) with its stats and Rush
            cards.Add("TTN_465", FriendlyMinionLocation((game, controller, source, target) =>
            {
                if (!(target is Minion m)) return;
                var giant = Summon(game, controller, source, "TTN_465t", SummonSide.SPELL);
                if (giant != null) Enchant(game, "WW_342e", source, giant, m.AttackDamage - 1, m.Health - 1);
            }));
            cards.Add("TTN_465t", new CardDef());
            // TTN_725 WEAPON 4 (Shaman, Rare): after your hero attacks, deal 3 damage to the lowest Health enemy
            cards.Add("TTN_725", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var low = LowestEnemy(game, controller);
                        if (low != null) Generic.DamageCharFunc((IPlayable)source, low, 3, false);
                    })
                }
            }));
        }

        private static void Yogg(Dictionary<string, CardDef> cards)
        {
            // YOG_301 SPELL 3 (Warlock, Rare): both players take Fatigue damage, twice
            cards.Add("YOG_301", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        TakeFatigue(game, controller);
                        TakeFatigue(game, controller.Opponent);
                    }
                })
            }));
            // YOG_507 SPELL 2 (Mage, Rare): discover a spell; if you have enough Mana to play it, cast a copy of it at a random enemy
            var yog507 = Follow("YOG_507", (g, c, s, chosen, d) =>
            {
                if (chosen.Cost <= c.RemainingMana) Recast(g, c, chosen.Card, 0, null, true);
            });
            cards.Add("YOG_507", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, c => true);
                    DiscoverToHand(game, controller, source, Offer(game, pool), yog507);
                })
            }));
            // YOG_508 SPELL 2 (Priest): choose a character; if it's friendly, restore 6 Health; if it's an enemy, deal 3 damage
            cards.Add("YOG_508", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter c)) return;
                    if (c.Controller == controller) c.TakeHeal((IPlayable)source, 6);
                    else Generic.DamageCharFunc((IPlayable)source, c, 3, true);
                })
            }));
            // YOG_509 SPELL 4 (Paladin, Rare): give a friendly minion +2/+2 (YOG_509e); deal its Attack damage to all other minions
            cards.Add("YOG_509", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Enchant(game, "YOG_509e", source, m);
                    int atk = m.AttackDamage;
                    foreach (var other in controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(x => x.Id != m.Id).ToArray())
                        Generic.DamageCharFunc((IPlayable)source, other, atk, true);
                })
            }));
            cards.Add("YOG_509e", PlusPlus(2));
            // YOG_511 SPELL 1 (Death Knight): discover a weapon; spend 3 Corpses to give it +1/+1 (YOG_511e)
            var yog511 = Follow("YOG_511", (g, c, s, chosen, d) =>
            {
                if (CorpseRules.TrySpend(c, 3, s)) Enchant(g, "YOG_511e", s, chosen);
            });
            cards.Add("YOG_511", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.WEAPON, CardClass.INVALID, c => true);
                    DiscoverToHand(game, controller, source, Offer(game, pool), yog511);
                })
            }));
            cards.Add("YOG_511e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1)) }));
            // YOG_513 SPELL 4 (Death Knight, Rare): give a friendly Undead +2/+2 (YOG_513e); spend 5 Corpses to summon a copy of it
            var undeadTarget = Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET, PlayReq.REQ_TARGET_WITH_RACE);
            undeadTarget[PlayReq.REQ_TARGET_WITH_RACE] = (int)Race.UNDEAD;
            cards.Add("YOG_513", new CardDef(undeadTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Enchant(game, "YOG_513e", source, m);
                    if (!controller.BoardZone.IsFull && CorpseRules.TrySpend(controller, 5, source))
                        new SummonCopyTask(EntityType.TARGET).Process(game, controller, source, m, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            cards.Add("YOG_513e", PlusPlus(2));
            // YOG_526 SPELL 2 (Rogue): deal 3 damage; Combo: get a Chaotic Tendril. A Combo spell runs its ComboTask instead of
            // its PowerTask while Combo is active (CastSpell), so both name the same task, which reads Combo itself.
            var tentacleGrip = Cust((game, controller, source, target) =>
            {
                if (target is ICharacter c) Generic.DamageCharFunc((IPlayable)source, c, 3, true);
                if (controller.IsComboActive) AddCardToHand(controller, Cards.FromId("YOG_514"));
            });
            cards.Add("YOG_526", new CardDef(AnyTarget, new Power { PowerTask = tentacleGrip, ComboTask = tentacleGrip }));
            // YOG_529 SPELL 0 (Druid, Rare): Choose One - spend all your Mana, gain that much Attack this turn (YOG_529a); or twice as much Armor (YOG_529b)
            cards.Add("YOG_529", new CardDef());
            cards.Add("YOG_529a", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = SpendAllMana(controller);
                    if (n > 0) TurnEffect(game, source, controller.Hero, "YOG_529e", n);
                })
            }));
            cards.Add("YOG_529b", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = SpendAllMana(controller);
                    if (n > 0) new ArmorTask(2 * n).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            cards.Add("YOG_529e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true, IsOneTurnEffect = true } }));
        }

        private static int SpendAllMana(Controller controller)
        {
            int n = Math.Max(0, controller.RemainingMana);
            controller.UsedMana += n;
            return n;
        }
    }
}
