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
using static SabberStoneCore.CardSets.Standard.Wave4M7PathCardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M14CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;

using static SabberStoneCore.CardSets.Standard.Wave4M17CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M17, part B: the spells (and a few minions that shuffle spells) of The Great Dark Beyond (GDB_).</summary>
    public static class Wave4M17BCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            DiscoverTwoFollow = Follow("GDB_479", (g, c, s, chosen, d) =>
            {
                if (chosen is Minion m) { m[GameTag.TAUNT] = 1; m[BonusEffects.Elusive] = 1; }
                DiscoverTwo(g, c, s, d[0]);
            });
            Spells1(cards);
            Spells2(cards);
        }

        private static void Heal(Game game, Controller controller, IEntity source, int amount)
        {
            if (amount > 0) new HealTask(amount, EntityType.HERO).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
        }

        private static bool Zero(IEntity source) => PlayedFree(source);

        private static void Shuffle(Game game, Controller controller, IEntity source, IEnumerable<Card> cardsToShuffle, string row = null)
        {
            foreach (var c in cardsToShuffle)
            {
                var entity = Entity.FromCard(controller, c);
                if (Generic.ShuffleIntoDeck(controller, source, entity) && row != null) Enchant(game, row, source, entity);
            }
        }

        private static void Spells1(Dictionary<string, CardDef> cards)
        {
            // GDB_113 SPELL 6 (Death Knight): summon a 5/5 Undead with Taunt and give your hero +5 Health; spend 5 Corpses to do it again
            cards.Add("GDB_113", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        if (i == 1 && !CorpseRules.TrySpend(controller, 5, source)) return;
                        Summon(game, controller, source, "GDB_113t", SummonSide.SPELL);
                        Enchant(game, "GDB_113e", source, controller.Hero, 5);
                    }
                })
            }));
            cards.Add("GDB_113e", ScriptHealth);
            cards.Add("GDB_113t", new CardDef());
            // GDB_119 SPELL 1 (Demon Hunter, Epic): get two 4/4 Crewmates; put a random Demon that costs (3) or less between them
            cards.Add("GDB_119", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Crewmate(game, controller, source);
                    GetRandom(game, controller, source, CardType.MINION, c => c.IsRace(Race.DEMON) && c.Cost <= 3);
                    Crewmate(game, controller, source);
                })
            }));
            // GDB_122 SPELL 3 (Warlock, Rare): give a minion +3/+3; if it's a Demon, your next one costs (2) less
            cards.Add("GDB_122", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Enchant(game, "GDB_122e", source, m);
                    if (m.Card.IsRace(Race.DEMON)) Enchant(game, "GDB_122e2", source, controller);
                })
            }));
            cards.Add("GDB_122e", PlusPlus(3));
            cards.Add("GDB_122e2", NextCostsLess(2, IsDemonMinion));
            // GDB_123 SPELL 1 (Warlock): get a random Demon that costs (2) less. Repeatable this turn
            cards.Add("GDB_123", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    Cust((game, controller, source, target) => GetRandom(game, controller, source, CardType.MINION, c => c.IsRace(Race.DEMON), Less2)),
                    Wave2AlteracCardsGen.GhostlyRepeat())
            }));
            // GDB_125 SPELL 0 (Warlock, Epic): Tradeable; restore all damage your hero has taken this turn
            cards.Add("GDB_125", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Heal(game, controller, source, controller.Hero.DamageTakenThisTurn)) }));
            // GDB_126 SPELL 8 (Warlock, Epic): destroy all minions except Demons
            cards.Add("GDB_126", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in game.Minions.Where(x => !x.Card.IsRace(Race.DEMON)).ToList()) m.Destroy();
                })
            }));
            // GDB_137 SPELL 3 (Paladin): Libram; draw 2 minions; if this costs (0), give them +2/+1 (GDB_137e1)
            cards.Add("GDB_137", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool zero = Zero(source);
                    for (int i = 0; i < 2; i++)
                    {
                        var drawn = DrawWhere(game, controller, p => p is Minion);
                        if (drawn != null && zero) Enchant(game, "GDB_137e1", source, drawn);
                    }
                })
            }));
            cards.Add("GDB_137e1", Stats(2, 1));
            // GDB_138 SPELL 4 (Paladin, Epic): Libram; give a minion +3/+3; if this costs (0), return this to your hand at the end of your turn (GDB_138e2)
            cards.Add("GDB_138", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool zero = Zero(source);
                    if (target is Minion m) Enchant(game, "GDB_138e", source, m);
                    if (zero) Enchant(game, "GDB_138e2", source, controller);
                })
            }));
            cards.Add("GDB_138e", PlusPlus(3));
            cards.Add("GDB_138e2", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Enchantment e) e.Remove();
                        AddCardToHand(controller, Cards.FromId("GDB_138"));
                    })
                }
            }));
            // GDB_139 SPELL 6 (Paladin, Rare): Libram; summon three 3/3 Draenei with Divine Shield; if this costs (0), give them Rush
            cards.Add("GDB_139", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool zero = Zero(source);
                    for (int i = 0; i < 3; i++)
                    {
                        var m = Summon(game, controller, source, "GDB_139t", SummonSide.SPELL);
                        if (m != null && zero) GrantRush(m);
                    }
                })
            }));
            cards.Add("GDB_139t", new CardDef());
            // GDB_227 SPELL 2 (Warrior, Rare): Discover a spell; spend 2 Armor to Discover another
            var gdb227 = Follow("GDB_227", (g, c, s, chosen, d) =>
            {
                if (c.Hero.Armor < 2) return;
                c.Hero.Armor -= 2;
                DiscoverToHand(g, c, s, Offer(g, PoolOf(s, CardType.SPELL, c.HeroClass, x => true)));
            });
            cards.Add("GDB_227", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, controller.HeroClass, c => true)), gdb227);
                })
            }));
            // GDB_228 SPELL 4 (Warrior): draw 2 cards; costs (1) less for each Draenei you control
            cards.Add("GDB_228", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.BoardZone.Count(m => IsDraenei(m))),
                PowerTask = Cust((game, controller, source, target) => { Generic.Draw(controller); Generic.Draw(controller); })
            }));
            // GDB_233 SPELL 10 (Warrior, Epic): fill your board with random 2-Cost minions that attack random enemies
            cards.Add("GDB_233", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var made = new List<Minion>();
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 2);
                    while (!controller.BoardZone.IsFull && pool.Length > 0)
                    {
                        var m = Summon(game, controller, source, PickOne(game, pool).Id, SummonSide.SPELL);
                        if (m == null) break;
                        made.Add(m);
                    }
                    foreach (var m in made) if (m.Zone == controller.BoardZone && !Dead(m)) AttackRandomEnemy(game, controller, m, null);
                })
            }));
            // GDB_301 SPELL 8 (Mage, Epic): fill your hand with random Fire spells; they cost (1)
            cards.Add("GDB_301", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    while (!controller.HandZone.IsFull)
                        if (GetRandom(game, controller, source, CardType.SPELL, IsFireCard, Set1) == null) break;
                })
            }));
            // GDB_302 MINION 3 (Mage, Elemental): Battlecry: destroy the top 3 cards of your deck; Fire spells and Elementals are drawn instead
            cards.Add("GDB_302", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var card in controller.DeckZone.Reverse().Take(3).ToList())
                    {
                        if (card.Zone != controller.DeckZone) continue;
                        if (card is Spell s && IsFire(s) || card is Minion m && m.Card.IsRace(Race.ELEMENTAL)) Generic.Draw(controller, card);
                        else DestroyCard(game, card);
                    }
                })
            }));
            // GDB_303 MINION 3 (Mage, Elemental): Battlecry: shuffle 5 random Fire spells into your deck; they cost (2) less
            cards.Add("GDB_303", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, IsFireCard);
                    var picks = new List<Card>();
                    for (int i = 0; i < 5; i++) { var p = PickOne(game, pool); if (p != null) picks.Add(p); }
                    Shuffle(game, controller, source, picks, Less2);
                })
            }));
            // GDB_305 SPELL 5 (Mage): deal $2 damage to all enemies; costs (1) less for each Elemental you control
            cards.Add("GDB_305", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.BoardZone.Count(m => m.Card.IsRace(Race.ELEMENTAL))),
                PowerTask = Cust((game, controller, source, target) => { foreach (var e in LivingEnemies(controller)) Dmg(source, e, 2, true); })
            }));
            // GDB_430 SPELL 1: Asteroid, Casts When Drawn: deal $2 damage to a random enemy
            cards.Add("GDB_430", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => DamageRandomEnemy(game, controller, source, 2 + Wave5H2SpellburstCardsGen.AsteroidBonus(controller), true)) }));
            // GDB_445 SPELL 6 (Shaman, Rare): deal $5 damage to all minions; shuffle 5 Asteroids into your deck
            cards.Add("GDB_445", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in game.Minions.ToList()) Dmg(source, m, 5, true);
                    new AddCardTo("GDB_430", EntityType.DECK, 5).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            // GDB_451 SPELL 2 (Shaman, Rare): Discover a different spell from your deck; shuffle 3 copies of it into your deck
            cards.Add("GDB_451", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Spell, (game, controller, source, chosen) =>
                {
                    var card = chosen.Card;
                    Generic.Draw(controller, chosen);
                    Shuffle(game, controller, source, Enumerable.Repeat(card, 3));
                })
            }));
            // GDB_456 SPELL 2 (Mage): deal $4 damage to a random enemy; if you played an Elemental last turn, choose the target
            cards.Add("GDB_456", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABE_AND_ELEMENTAL_PLAYED_LAST_TURN), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Dmg(source, c, 4, true);
                    else DamageRandomEnemy(game, controller, source, 4, true);
                })
            }));
        }

        private static void Spells2(Dictionary<string, CardDef> cards)
        {
            // GDB_460 SPELL 2 (Priest): deal $3 damage to a minion; give a random minion in your hand +3 Health (GDB_460e2)
            cards.Add("GDB_460", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m) Dmg(source, m, 3, true);
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                    if (pick != null) Enchant(game, "GDB_460e2", source, pick);
                })
            }));
            cards.Add("GDB_460e2", Stats(0, 3));
            // GDB_464 SPELL 0 (Priest, Epic): set EVERY minion's Attack and Health to the lower of the two (GDB_464e, GDB_464e2)
            cards.Add("GDB_464", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in game.Minions.ToList())
                    {
                        int low = Math.Min(m.AttackDamage, m.Health);
                        if (m.AttackDamage > low) Enchant(game, "GDB_464e", source, m, low);
                        if (m.Health > low) Enchant(game, "GDB_464e2", source, m, low);
                    }
                })
            }));
            cards.Add("GDB_464e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0)) { UseScriptTag = true } }));
            cards.Add("GDB_464e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(0)) { UseScriptTag = true } }));
            // GDB_467 SPELL 8 (Rogue, Epic): shuffle your hand into your deck; reduce the Cost of cards in your deck by (3)
            cards.Add("GDB_467", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    new MoveToDeck(EntityType.HAND).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                    foreach (var p in controller.DeckZone.ToList()) Enchant(game, Less3, source, p);
                })
            }));
            // GDB_473 SPELL 1 (Demon Hunter, Rare): deal $2 damage; get a 4/4 Crewmate with a random Bonus Effect
            cards.Add("GDB_473", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Dmg(source, c, 2, true);
                    Crewmate(game, controller, source);
                })
            }));
            // GDB_478 SPELL 3 (Death Knight): Discover a 3-Cost Deathrattle minion; summon it with Reborn
            var gdb478 = Follow("GDB_478", (g, c, s, chosen, d) => { if (chosen is Minion m) m[GameTag.REBORN] = 1; });
            cards.Add("GDB_478", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var offers = Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 3 && c[GameTag.DEATHRATTLE] == 1));
                    if (offers.Length == 0) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers, FollowUp(gdb478));
                })
            }));
            // GDB_479 SPELL 9 (Shaman, Epic): Discover two 8-Cost minions to summon with Taunt and Elusive
            cards.Add("GDB_479", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    DiscoverTwo(game, controller, source, 2);
                })
            }));
            // GDB_844 SPELL 2 (Hunter): Discover a Beast that costs (5) or more; reduce its Cost by (2)
            var gdb844 = Follow("GDB_844", (g, c, s, chosen, d) => Enchant(g, Less2, s, chosen));
            cards.Add("GDB_844", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.BEAST) && c.Cost >= 5)),
                        gdb844))
            }));
            // GDB_851 SPELL 2 (Druid, Rare): Choose One - deal $2 damage to two random enemy minions (GDB_851a); or make an enemy minion Dormant for 2 turns (GDB_851b)
            cards.Add("GDB_851", new CardDef());
            cards.Add("GDB_851a", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList();
                    for (int i = 0; i < 2 && pool.Count > 0; i++)
                    {
                        var pick = PickOne(game, pool);
                        pool.Remove(pick);
                        Dmg(source, pick, 2, true);
                    }
                })
            }));
            cards.Add("GDB_851b", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is Minion m && !Dead(m)) DormantRules.Make(m, 2, "GDB_851e", source); })
            }));
            cards.Add("GDB_851e", new CardDef { Configure = card => card.Power = new Power() });
            // GDB_852 SPELL 1 (Druid): draw a card; if it's a spell, it costs (1) less
            cards.Add("GDB_852", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = Generic.Draw(controller);
                    if (drawn is Spell && drawn.Zone == controller.HandZone) Enchant(game, Less1, source, drawn);
                })
            }));
            // GDB_857 SPELL 7 (Druid, Epic): Discover a 10-Cost minion from the past; set its Cost to (1)
            var gdb857 = Follow("GDB_857", (g, c, s, chosen, d) => Enchant(g, Set1, s, chosen));
            cards.Add("GDB_857", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source,
                        Offer(game, PastPool(source, CardType.MINION, c => c.Cost == 10)),
                        gdb857))
            }));
            // GDB_881 SPELL 3 (Rogue, Rare): deal $3 damage to a minion; reduce the Cost of Combo cards in your hand by (1)
            cards.Add("GDB_881", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m) Dmg(source, m, 3, true);
                    foreach (var p in controller.HandZone.Where(x => x.Card[GameTag.COMBO] == 1).ToList()) Enchant(game, Less1, source, p);
                })
            }));
            // GDB_882 SPELL 5 (Druid, Epic): summon three 2/3 Elementals with Taunt; if your board is full, give your minions +1/+1 (GDB_882e)
            cards.Add("GDB_882", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++) Summon(game, controller, source, "GDB_882t", SummonSide.SPELL);
                    if (controller.BoardZone.IsFull) foreach (var m in controller.BoardZone.ToList()) Enchant(game, "GDB_882e", source, m);
                })
            }));
            cards.Add("GDB_882e", PlusPlus(1));
            cards.Add("GDB_882t", new CardDef());
        }

        /// <summary>Discovers <paramref name="rounds"/> minions of the pool one after the other, each summoned with Taunt and Elusive.</summary>
        private static void DiscoverTwo(Game game, Controller controller, IEntity source, int rounds)
        {
            if (rounds <= 0) return;
            var offers = Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 8));
            if (offers.Length == 0) return;
            Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
                FollowUp(DiscoverTwoFollow, new[] { rounds - 1 }, false));
        }

        private static Action<Game, Controller, IEntity, IPlayable, int[]> DiscoverTwoFollow;
    }
}
