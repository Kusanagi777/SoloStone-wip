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
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H2: the Corrupt cards (Actions/CorruptRules). A card that Corrupts is declared with its Corrupted form
    /// (<see cref="CorruptRules.Declare"/>); the Corrupted form is a card of its own with its own script ("t" rows).
    /// </summary>
    public static class Wave5H2CorruptCardsGen
    {
        // An explicit static constructor: the static Follow fields below must register before AddAll runs (without it the type is
        // beforefieldinit and the fields initialise at their first use in play, after the snapshot registry was built).
        static Wave5H2CorruptCardsGen() { }

        private static void Corrupts(Dictionary<string, CardDef> cards, string id, string corrupted, CardDef original, CardDef corruptedDef)
        {
            CorruptRules.Declare(id, corrupted);
            cards.Add(id, original);
            if (corruptedDef != null) cards.Add(corrupted, corruptedDef);
        }

        private static CardDef Task(ISimpleTask task, Dictionary<PlayReq, int> reqs = null) =>
            reqs == null ? new CardDef(new Power { PowerTask = task }) : new CardDef(reqs, new Power { PowerTask = task });

        private static CardDef Body(Action<Game, Controller, IEntity, IPlayable> body, Dictionary<PlayReq, int> reqs = null) => Task(Cust(body), reqs);

        private static void DestroyRandomEnemies(Game game, Controller controller, IEntity source, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                if (pick == null) return;
                Do(new DestroyTask(EntityType.TARGET), game, controller, source, pick);
                game.DeathProcessingAndAuraUpdate();
            }
        }

        private static void RemoveTop(Controller owner, int count)
        {
            for (int i = 0; i < count && !owner.DeckZone.IsEmpty; i++)
            {
                var top = owner.DeckZone.Last();
                owner.DeckZone.Remove(top);
                owner.SetasideZone.Add(top);
            }
        }

        private static void FillBoard(Game game, Controller controller, IEntity source)
        {
            while (!controller.BoardZone.IsFull && Summon(game, controller, source, source.Card.Id) != null) { }
        }

        private static Card[] SecretPool(IEntity source) =>
            PoolOf(source, CardType.SPELL, CardClass.MAGE, c => c.IsSecret);

        private static readonly Action<Game, Controller, IEntity, IPlayable, int[]> RingTossSecond = Follow("DMF_105t", (game, controller, source, chosen, data) =>
        {
            var first = chosen?.Card;
            var pool = SecretPool(source).Where(c => first == null || !c.IsSameCardAs(first)).ToArray();
            Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.CAST, Offer(game, pool), null);
        });


        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // DMF_054 SPELL 2 (Priest): draw a minion. Corrupt: reduce its Cost by (2) (DMF_054e)
            Corrupts(cards, "DMF_054", "DMF_054t",
                Body((game, controller, source, target) => DrawWhere(game, controller, p => p is Minion)),
                Body((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion);
                    if (drawn != null) Enchant(game, "DMF_054e", source, drawn);
                }));
            cards.Add("DMF_054e", CostsLess(2));
            // DMF_061 MINION 3/2/3 (Druid): Choose One - draw a card; or summon a 2/2 Treant. Corrupt: do both (DMF_061t, a Battlecry)
            Corrupts(cards, "DMF_061", "DMF_061t", new CardDef(),
                Task(ComplexTask.Create(new SummonTask("DMF_061t2", 1), new DrawTask())));
            cards.Add("DMF_061a", Task(new DrawTask()));
            cards.Add("DMF_061b", Task(new SummonTask("DMF_061t2", 1)));
            // DMF_064 MINION 5/5/5 (Paladin, Mech): Divine Shield, Taunt. Corrupt: gain +3/+3 and Taunt (DMF_064t is the 8/8)
            Corrupts(cards, "DMF_064", "DMF_064t", new CardDef(), new CardDef());
            // DMF_073 MINION 3/3/3 (Neutral, Mech): Divine Shield. Corrupt: gain Rush
            Corrupts(cards, "DMF_073", "DMF_073t", new CardDef(), new CardDef());
            // DMF_078 MINION 7/6/? (Neutral): Taunt. Corrupt: this costs (0)
            Corrupts(cards, "DMF_078", "DMF_078t", new CardDef(), new CardDef());
            cards.Add("DMF_078e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) }));
            // DMF_080 MINION 5/4/? (Neutral, Beast): Rush. Corrupt: gain +4/+4
            Corrupts(cards, "DMF_080", "DMF_080t", new CardDef(), new CardDef());
            // DMF_082 MINION 3/0/? (Neutral): your other minions have +1 Attack. Corrupt: this gains +4 Attack
            Corrupts(cards, "DMF_082", "DMF_082t", StatueDef(), StatueDef());
            cards.Add("DMF_082e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // DMF_083 MINION 2/1/? (Hunter, Beast): Corrupt: gain Poisonous
            Corrupts(cards, "DMF_083", "DMF_083t", new CardDef(), new CardDef());
            // DMF_090 SPELL 2 (Hunter): give all Beasts in your hand +1/+1. Corrupt: +2/+2 instead (DMF_090e2 / DMF_090e)
            Corrupts(cards, "DMF_090", "DMF_090t",
                Body((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.Where(p => p is Minion m && m.Card.IsRace(Race.BEAST)).ToArray()) Enchant(game, "DMF_090e2", source, p);
                }),
                Body((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.Where(p => p is Minion m && m.Card.IsRace(Race.BEAST)).ToArray()) Enchant(game, "DMF_090e", source, p);
                }));
            cards.Add("DMF_090e", PlusPlus(2));
            cards.Add("DMF_090e2", PlusPlus(1));
            // DMF_101 MINION 5/3/? (Mage, Elemental): Battlecry: deal 3 damage to a minion. Corrupt: deal 12 instead
            Corrupts(cards, "DMF_101", "DMF_101t",
                Body((game, controller, source, target) => { if (target is Minion m) Dmg(source, m, 3, false); }, OptionalMinionTarget),
                Body((game, controller, source, target) => { if (target is Minion m) Dmg(source, m, 12, false); }, OptionalMinionTarget));
            // DMF_105 SPELL 4 (Mage): Discover a Secret and cast it. Corrupt: Discover 2 Secrets and cast them
            Corrupts(cards, "DMF_105", "DMF_105t",
                Body((game, controller, source, target) =>
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.CAST, Offer(game, SecretPool(source)), null)),
                Body((game, controller, source, target) =>
                {
                    var offers = Offer(game, SecretPool(source));
                    if (offers.Length == 0) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.CAST, offers, FollowUp(RingTossSecond));
                }));
            // DMF_117 SPELL 4 (Warlock): destroy a random enemy minion. Corrupt: destroy 2. Corrupt Again: destroy 3
            CorruptRules.Declare("DMF_117t", "DMF_117t2");
            Corrupts(cards, "DMF_117", "DMF_117t",
                Body((game, controller, source, target) => DestroyRandomEnemies(game, controller, source, 1)),
                Body((game, controller, source, target) => DestroyRandomEnemies(game, controller, source, 2)));
            cards.Add("DMF_117t2", Body((game, controller, source, target) => DestroyRandomEnemies(game, controller, source, 3)));
            // DMF_118 MINION 6/8/? (Warlock, Demon, Legendary): Battlecry: remove the top 5 cards from your deck. Corrupt: your opponent's deck instead
            Corrupts(cards, "DMF_118", "DMF_118t",
                Body((game, controller, source, target) => RemoveTop(controller, 5)),
                Body((game, controller, source, target) => RemoveTop(controller.Opponent, 5)));
            // DMF_124 MINION 2/2/? (Neutral): Corrupt: gain +1/+1. Can be Corrupted endlessly (DMF_124t Corrupts into itself, +1/+1 each time)
            Corrupts(cards, "DMF_124", "DMF_124t", new CardDef(), new CardDef());
            CorruptRules.Declare("DMF_124t", "DMF_124t");
            // DMF_163 MINION 9/4/? (Neutral): Taunt. Battlecry: summon 2 copies of this. Corrupt: fill your board with copies of this
            Corrupts(cards, "DMF_163", "DMF_163t",
                Body((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) Summon(game, controller, source, source.Card.Id);
                }),
                Body((game, controller, source, target) => FillBoard(game, controller, source)));
            // DMF_174 MINION 4/3/? (Neutral): Battlecry: restore 4 Health. Corrupt: deal 4 damage instead
            Corrupts(cards, "DMF_174", "DMF_174t",
                Body((game, controller, source, target) => { if (target is ICharacter c) Heal(source, c, 4); }, OptionalTarget),
                Body((game, controller, source, target) => { if (target is ICharacter c) Dmg(source, c, 4, false); }, OptionalTarget));
            // DMF_184 MINION 3/4/? (Priest): Taunt. Corrupt: gain +4 Health
            Corrupts(cards, "DMF_184", "DMF_184t", new CardDef(), new CardDef());
            // DMF_186 SPELL 4 (Priest): summon a random 4-Cost minion. Corrupt: a 7-Cost minion instead
            Corrupts(cards, "DMF_186", "DMF_186a",
                Body((game, controller, source, target) => SummonRandomOfCost(game, controller, source, 4)),
                Body((game, controller, source, target) => SummonRandomOfCost(game, controller, source, 7)));
            // DMF_188 MINION 10/10/10 (Neutral, Legendary): Battlecry: add a copy of each Corrupted card you have played this game to your hand; they cost (0) this turn
            cards.Add("DMF_188", Body((game, controller, source, target) =>
            {
                var played = controller.PlayHistory.Where(e => e.SourceCard != null && e.SourceCard[(GameTag)1551] == 1).Select(e => e.SourceCard).ToArray();
                foreach (var card in played)
                {
                    var copy = AddCardToHand(controller, card);
                    if (copy != null) TurnEffect(game, source, copy, "DMF_188e2");
                }
            }));
            cards.Add("DMF_188e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) }));
            // DMF_244 SPELL 3 (Paladin): summon 3 Silver Hand Recruits. Corrupt: summon 5
            Corrupts(cards, "DMF_244", "DMF_244t",
                Task(new SummonTask("CS2_101t", 3, SummonSide.SPELL)), Task(new SummonTask("CS2_101t", 5, SummonSide.SPELL)));
            // DMF_247 MINION 3/2/3 (Demon Hunter, Demon): Taunt. Corrupt: gain +1/+1 and Lifesteal
            Corrupts(cards, "DMF_247", "DMF_247t", new CardDef(), new CardDef());
            // DMF_248 MINION 3/4/? (Demon Hunter, Elemental): Corrupt: become a weapon (DMF_248t)
            Corrupts(cards, "DMF_248", "DMF_248t", new CardDef(), new CardDef());
            // DMF_517 MINION 2/3/? (Rogue): Corrupt: gain +2 Attack and Stealth
            Corrupts(cards, "DMF_517", "DMF_517a", new CardDef(), new CardDef());
            // DMF_526 SPELL 1 (Warrior): draw a Rush minion. Corrupt: give it +2/+1 (DMF_526e)
            Corrupts(cards, "DMF_526", "DMF_526a",
                Body((game, controller, source, target) => DrawWhere(game, controller, p => p is Minion && p[GameTag.RUSH] == 1)),
                Body((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion && p[GameTag.RUSH] == 1);
                    if (drawn != null) Enchant(game, "DMF_526e", source, drawn);
                }));
            cards.Add("DMF_526e", Stats(2, 1));
            // DMF_701 SPELL 4 (Shaman): deal $4 damage. Corrupt: then deal $2 damage to all enemy minions
            Corrupts(cards, "DMF_701", "DMF_701t",
                Task(new DamageTask(4, EntityType.TARGET, true), AnyTarget),
                Task(ComplexTask.Create(new DamageTask(4, EntityType.TARGET, true), new DamageTask(2, EntityType.OP_MINIONS, true)), AnyTarget));
            // DMF_703 MINION 3/1/? (Shaman): Battlecry: summon a 3/2 Duelist. Corrupt: summon two
            Corrupts(cards, "DMF_703", "DMF_703t",
                Task(new SummonTask("DMF_703t2", 1)), Task(new SummonTask("DMF_703t2", 2)));
            cards.Add("DMF_703t2", new CardDef());
            // DMF_730 SPELL 3 (Druid): give your hero +4 Attack this turn (DMF_730e). Corrupt: and gain 6 Armor
            Corrupts(cards, "DMF_730", "DMF_730t",
                Body((game, controller, source, target) => TurnEffect(game, source, controller.Hero, "DMF_730e")),
                Body((game, controller, source, target) =>
                {
                    TurnEffect(game, source, controller.Hero, "DMF_730e");
                    controller.Hero.Armor += 6;
                }));
            cards.Add("DMF_730e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4)) }));
            // YOP_003 MINION 3/3/? (Neutral): Battlecry: shuffle 2 Soul Fragments into your deck. Corrupt: and draw a card
            Corrupts(cards, "YOP_003", "YOP_003t",
                Task(ShuffleFragments(2)), Task(ComplexTask.Create(ShuffleFragments(2), new DrawTask())));
            // YOP_007 MINION 5/3/? (Priest, Legendary): Battlecry: reduce the Cost of all Corrupt and Corrupted cards in your hand and deck by (2)
            cards.Add("YOP_007", Body((game, controller, source, target) =>
            {
                foreach (var p in controller.HandZone.Concat(controller.DeckZone).Where(p => CorruptRules.IsCorruptRelated(p.Card)).ToArray())
                    Enchant(game, "YOP_007e", source, p);
            }));
            cards.Add("YOP_007e", CostsLess(2));
            // YOP_011 WEAPON 7/5/? (Paladin): Corrupt: gain Lifesteal
            Corrupts(cards, "YOP_011", "YOP_011t", new CardDef(), new CardDef());
            // YOP_015 SPELL 2 (Neutral): give a minion +2 Attack (YOP_015e). Corrupt: and your weapon
            Corrupts(cards, "YOP_015", "YOP_015t",
                Body((game, controller, source, target) => { if (target is Minion m) Enchant(game, "YOP_015e", source, m); }, MinionTarget),
                Body((game, controller, source, target) =>
                {
                    if (target is Minion m) Enchant(game, "YOP_015e", source, m);
                    var weapon = controller.Hero.Weapon;
                    if (weapon != null) Enchant(game, "YOP_015e", source, weapon);
                }, MinionTarget));
            cards.Add("YOP_015e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // YOP_025 MINION 3/3/? (Druid, Dragon): Taunt. Corrupt: gain +2/+2
            Corrupts(cards, "YOP_025", "YOP_025t", new CardDef(), new CardDef());
            // WON_064 SPELL 2 (Priest): Tradeable. Destroy a 4-Attack minion. Corrupt: destroy ALL 4-Attack minions
            Corrupts(cards, "WON_064", "WON_064ts",
                Task(new DestroyTask(EntityType.TARGET), Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET)),
                Body((game, controller, source, target) =>
                {
                    foreach (var m in game.Minions.Where(m => m.AttackDamage == 4 && !m.Untouchable).ToArray()) Do(new DestroyTask(EntityType.TARGET), game, controller, source, m);
                }));
            cards["WON_064"].Configure = card => card.SourceTargetingPredicate = (_, target) => target is Minion m && m.AttackDamage == 4;
        }

        private static CardDef StatueDef() => new CardDef(new Power { Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, "DMF_082e") });

        private static void SummonRandomOfCost(Game game, Controller controller, IEntity source, int cost)
        {
            var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost));
            if (pick != null) Summon(game, controller, source, pick.Id);
        }
    }
}
