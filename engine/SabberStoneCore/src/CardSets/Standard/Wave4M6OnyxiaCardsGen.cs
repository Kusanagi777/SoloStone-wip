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
    /// <summary>Cards wave 4, batch M6: Onyxia's Lair, ONY_001 to ONY_036 (see <see cref="Wave4M6CardsGen"/>).</summary>
    public static class Wave4M6OnyxiaCardsGen
    {
        private const string Whelp = "ONY_001t";

        private static void TriggerDeathrattleOf(Game game, IPlayable card)
        {
            game.TaskQueue.StartEvent();
            card.ActivateTask(PowerActivation.DEATHRATTLE, fromDeath: false);
            game.ProcessTasks();
            game.TaskQueue.EndEvent();
            game.DeathProcessingAndAuraUpdate();
        }

        private static bool IsDragon(IPlayable p) => p is ICharacter c && c.IsRace(Race.DRAGON);

        private static CardDef WingsOfHate(int count) => new CardDef(new Power
        {
            PowerTask = new SummonTask(Felwing, count, SummonSide.SPELL)
        });

        private static void DrakefireDiscover(Game game, Controller controller, IEntity source, int remaining)
        {
            var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.DRAGON));
            var offers = Offer(game, pool);
            if (offers.Length == 0) return;
            Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
                remaining > 1 ? FollowUp(DrakefireFollow, new[] { remaining - 1 }, false) : null);
        }

        private static Action<Game, Controller, IEntity, IPlayable, int[]> DrakefireFollow;

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            DrakefireFollow = Follow("drakefire", (g, c, s, chosen, d) => DrakefireDiscover(g, c, s, d[0]));
            // ONY_001 MINION 3/?/5 (Neutral, Dragon): Battlecry: if you're holding a Dragon, summon two 2/1 Whelps with Rush (ONY_001t)
            cards.Add("ONY_001", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsDragonInHand, SummonLater(Whelp, 2, SummonSide.RIGHT))
            }));
            // ONY_002 MINION 4/?/4 (Neutral, Taunt): if you end your turn with any unspent Mana, reduce this card's Cost by (1) (ONY_002e)
            cards.Add("ONY_002", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    Condition = new SelfCondition(me => me.Controller.RemainingMana > 0),
                    SingleTask = new AddEnchantmentTask("ONY_002e", EntityType.SOURCE)
                }
            }));
            cards.Add("ONY_002e", CostsLess(1));
            // ONY_004 MINION 8/?/10 (Neutral, Dragon, Legendary): Rush; immune while you control a Whelp; Battlecry: summon six 2/1 Whelps with Rush
            cards.Add("ONY_004", new CardDef(new Power
            {
                PowerTask = SummonLater(Whelp, 6, SummonSide.RIGHT),
                Aura = new AdaptiveEffect(new SelfCondition(me => me.Controller.BoardZone.Any(m => m.Card.Name.Contains("Whelp"))), GameTag.IMMUNE)
            }));
            // ONY_008 SPELL 2 (Hunter): draw a card; repeat until you have at least 3 cards
            cards.Add("ONY_008", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    do
                    {
                        bool empty = controller.DeckZone.Count == 0;
                        Generic.Draw(controller);
                        if (empty) break;
                    } while (controller.HandZone.Count < 3);
                })
            }));
            // ONY_009 MINION 4/?/5 (Hunter): Battlecry: summon a Beast from your deck that costs (5) or less
            cards.Add("ONY_009", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    SummonFromDeck(game, controller, source, PickOne(game, DeckMinions(controller).Where(m => m.Card.IsRace(Race.BEAST) && m.Cost <= 5).ToList())))
            }));
            // ONY_012 SPELL 2 (Shaman): give a minion +1/+2 and Spell Damage +1; when it dies, summon a Spirit Raptor (ONY_012t)
            cards.Add("ONY_012", new CardDef(MinionTarget, new Power { PowerTask = new AddEnchantmentTask("ONY_012e", EntityType.TARGET) }));
            cards.Add("ONY_012e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2), new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)),
                DeathrattleTask = new SummonTask("ONY_012t", SummonSide.DEATHRATTLE)
            }));
            cards.Add("ONY_012t", new CardDef());
            // ONY_013 SPELL 2 (Shaman): restore 5 Health to your hero; reduce the Cost of a random spell in your hand by (2) (ONY_013e)
            cards.Add("ONY_013", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new HealTask(5, EntityType.HERO),
                    Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, controller.HandZone.Where(p => p is Spell).ToList());
                        if (pick != null) Enchant(game, "ONY_013e", source, pick);
                    }))
            }));
            cards.Add("ONY_013e", CostsLess(2));
            // ONY_016 SPELL 1 (Demon Hunter): Wings of Hate, Rank 1 to 3 (RankRules): summon two, three, four 1/1 Felwings
            cards.Add("ONY_016", WingsOfHate(2));
            cards.Add("ONY_016t", WingsOfHate(3));
            cards.Add("ONY_016t2", WingsOfHate(4));
            // ONY_017 SPELL 3 (Priest): draw a minion; if it's a Dragon, summon two 2/1 Whelps with Rush
            cards.Add("ONY_017", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion);
                    if (drawn != null && IsDragon(drawn)) new SummonTask(Whelp, 2, SummonSide.SPELL).Process(game, controller, source, null, new TaskStack());
                })
            }));
            // ONY_020 MINION 1/?/3 (Paladin): after you cast a spell on this minion, it gains +2 Attack (ONY_020e)
            cards.Add("ONY_020", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY_SPELL_CASTED_ON_THE_OWNER,
                    SingleTask = new AddEnchantmentTask("ONY_020e", EntityType.SOURCE)
                }
            }));
            cards.Add("ONY_020e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // ONY_023 SPELL 1 (Warrior): gain +10 Attack and "Can't attack heroes" this turn (ONY_023e on your hero)
            cards.Add("ONY_023", new CardDef(new Power { PowerTask = new AddEnchantmentTask("ONY_023e", EntityType.HERO) }));
            cards.Add("ONY_023e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(10), new Effect(GameTag.CANNOT_ATTACK_HEROES, EffectOperator.SET, 1)) { IsOneTurnEffect = true }
            }));
            // ONY_026 MINION 4/?/4 (Priest, Dragon): Battlecry: if you're holding a Holy and a Shadow spell, 3 damage to all other minions
            cards.Add("ONY_026", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(
                    new SelfCondition(me => me.Controller.HandZone.Any(p => IsHoly(p)) && me.Controller.HandZone.Any(p => IsShadow(p))),
                    new DamageTask(3, EntityType.ALLMINIONS_NOSOURCE))
            }));
            // ONY_027 SPELL 2 (Paladin, Tradeable): give a minion +1/+1 (ONY_027e); repeat for each enemy minion
            cards.Add("ONY_027", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int times = 1 + controller.Opponent.BoardZone.Count;
                    Enchant(game, "ONY_027e", source, target, times, times);
                })
            }));
            cards.Add("ONY_027e", ScriptStats);
            // ONY_028 MINION 4/?/6 (Priest, Legendary): Divine Shield, Lifesteal; Deathrattle: shuffle a Fragment (ONY_028t) into your deck that resummons Mi'da when drawn
            cards.Add("ONY_028", new CardDef(new Power { DeathrattleTask = new AddCardTo("ONY_028t", EntityType.DECK) }));
            var summonMida = new SummonTask("ONY_028", SummonSide.SPELL);
            cards.Add("ONY_028t", new CardDef(new Power { TopdeckTask = summonMida, PowerTask = summonMida }));
            // ONY_029 SPELL 10 (Mage, Tradeable): Discover 2 Dragons; summon them
            cards.Add("ONY_029", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DrakefireDiscover(game, controller, source, 2))
            }));
            // ONY_031 SPELL 8 (Rogue): draw 5 cards; trigger any Deathrattles drawn
            cards.Add("ONY_031", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = new List<IPlayable>();
                    for (int i = 0; i < 5; i++)
                    {
                        var card = Generic.Draw(controller);
                        if (card != null && card.Zone == controller.HandZone) drawn.Add(card);
                    }
                    foreach (var card in drawn)
                        if (card is Minion m && m.Card.Deathrattle && card.Zone == controller.HandZone) TriggerDeathrattleOf(game, card);
                })
            }));
            // ONY_033 SPELL 6 (Warlock): summon a 3/3 Dread Imp to attack each enemy minion
            cards.Add("ONY_033", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var enemy in controller.Opponent.BoardZone.ToArray())
                    {
                        if (enemy.IsDead || enemy.Zone != controller.Opponent.BoardZone) continue;
                        var imp = Summon(game, controller, source, DreadImp, SummonSide.SPELL);
                        if (imp == null) break;
                        game.TaskQueue.StartEvent();
                        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, imp, enemy, new TaskStack());
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                    }
                })
            }));
            cards.Add("AV_316t", new CardDef());
            // ONY_006 SPELL 5 (Mage): deal 1 damage to a minion and its neighbors, plus 1 for each other spell in your hand (script data 1 is the base)
            cards.Add("ONY_006", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim)) return;
                    int amount = 1 + controller.HandZone.Count(p => p is Spell && p.Id != source.Id);
                    var zone = victim.Controller.BoardZone;
                    int pos = victim.ZonePosition;
                    var hit = new List<Minion> { victim };
                    if (pos > 0) hit.Add(zone[pos - 1]);
                    if (pos + 1 < zone.Count) hit.Add(zone[pos + 1]);
                    foreach (var m in hit) Generic.DamageCharFunc((IPlayable)source, m, amount, true);
                })
            }));
            // ONY_030 MINION 1/?/3 (Rogue): Battlecry: summon a random 1-Cost minion, plus 1 Cost for each other SI:7 card you've played this game
            cards.Add("ONY_030", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int cost = 1 + controller.PlayHistory.Count(e => e.SourceCard[(GameTag)1678] == 1 && e.SourceId != source.Id && e.SourceController == controller.PlayerId);
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost);
                    if (pool.Length == 0 || controller.BoardZone.IsFull) return;
                    Summon(game, controller, source, PickOne(game, pool).Id, SummonSide.RIGHT);
                })
            }));
            // ONY_034 SPELL 1 (Warlock): shuffle three Agonies (ONY_034t) into the opponent's deck; an Agony deals Fatigue damage when drawn
            // (the draw from an empty deck: the next Fatigue number)
            cards.Add("ONY_034", new CardDef(new Power { PowerTask = new AddCardTo("ONY_034t", EntityType.OP_DECK, 3) }));
            var agony = Cust((game, controller, source, target) =>
            {
                int damage = controller.Hero.Fatigue == 0 ? 1 : controller.Hero.Fatigue + 1;
                controller.Hero.Fatigue = damage;
                using (game.Facts.Fatigue())
                    Generic.DamageCharFunc(controller.Hero, controller.Hero, damage, false);
            });
            cards.Add("ONY_034t", new CardDef(new Power { TopdeckTask = agony, PowerTask = agony }));
            // ONY_036 MINION 5/?/4 (Demon Hunter): after you play the left- or right-most card in your hand, draw a card (BT_937's play history)
            cards.Add("ONY_036", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me =>
                    {
                        var history = me.Controller.PlayHistory;
                        if (history.Count == 0) return false;
                        var entry = history[history.Count - 1];
                        return entry.HandPosition >= 0 && (entry.HandPosition == 0 || entry.HandPosition == entry.HandCount - 1);
                    }),
                    SingleTask = new DrawTask()
                }
            }));
        }
    }
}
