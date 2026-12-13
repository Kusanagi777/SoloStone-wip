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
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M16CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L1, part E: Griftah and its Amulets, Announce Darkness, Robocaller, The Ryecleaver and its Bread.</summary>
    public static class Wave6L1ECardsGen
    {
        private const GameTag DialThree = (GameTag)2889;
        private const int SandwichKey = 9061;
        private const string Slice = "VAC_525t1";

        // The real Amulets (the "t" rows) and their phony versions (the rows the opponent gets).
        private static readonly (string real, string phony)[] Amulets =
        {
            ("VAC_959t01t", "VAC_959t01"), ("VAC_959t05t", "VAC_959t05"), ("VAC_959t06t", "VAC_959t06"), ("VAC_959t07t", "VAC_959t07"),
            ("VAC_959t08t", "VAC_959t08"), ("VAC_959t09t", "VAC_959t09"), ("VAC_959t10t", "VAC_959t10"),
        };

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // VAC_959 MINION 4 4/4 (Legendary): Battlecry: Discover an amazing Amulet to give to both players (the enemy's is the phony version)
            var griftah = Follow("VAC_959", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                var pair = Amulets.FirstOrDefault(a => a.real == chosen.Card.Id);
                if (pair.phony != null) AddCardToHand(controller.Opponent, Cards.FromId(pair.phony));
            });
            cards.Add("VAC_959", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, Amulets.Select(a => Cards.FromId(a.real))), griftah))
            }));
            // Passions: take control of an enemy minion until the end of your turn (phony: it has 1 Attack this turn)
            cards.Add("VAC_959t01t", new CardDef(EnemyMinionTarget, new Power { PowerTask = Cust((g, c, s, t) => Borrow(g, c, s, t, false)) }));
            cards.Add("VAC_959t01", new CardDef(EnemyMinionTarget, new Power { PowerTask = Cust((g, c, s, t) => Borrow(g, c, s, t, true)) }));
            cards.Add("VAC_959t01e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Charge, new Effect(GameTag.CONTROLLER_CHANGED_THIS_TURN, EffectOperator.SET, 1)),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    SingleTask = ComplexTask.Create(RemoveEnchantmentTask.Task, new ControlTask(EntityType.TARGET, true))
                }
            }));
            cards.Add("VAC_959t01e2", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        // "Attack set to 1 this turn": the Attack the minion had (the enchantment's number) comes back when the turn ends.
                        if (!(source is Enchantment e)) return;
                        if (e.Target is Minion m && e.ScriptTag1 > 1) m.AttackDamage = m.AttackDamage + (e.ScriptTag1 - 1);
                        e.Remove();
                    })
                }
            }));
            // Tracking: get 3 random Legendary cards (phony: then transform them into Commons)
            cards.Add("VAC_959t05t", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Tracking(g, c, s, false)) }));
            cards.Add("VAC_959t05", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Tracking(g, c, s, true)) }));
            // Critters: summon a random 4-Cost minion and give it Taunt (phony: it can't attack)
            cards.Add("VAC_959t06t", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Critter(g, c, s, false)) }));
            cards.Add("VAC_959t06", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Critter(g, c, s, true)) }));
            cards.Add("VAC_959t06e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.CANT_ATTACK, EffectOperator.SET, 1)) }));
            // Warding: deal $6 damage (phony: to a minion)
            cards.Add("VAC_959t07t", new CardDef(AnyTarget, new Power { PowerTask = Cust((g, c, s, t) => { if (t is ICharacter ch) Dmg(s, ch, 6, true); }) }));
            cards.Add("VAC_959t07", new CardDef(MinionTarget, new Power { PowerTask = Cust((g, c, s, t) => { if (t is ICharacter ch) Dmg(s, ch, 6, true); }) }));
            // Energy: restore 12 Health to your hero (phony: then take 6 damage)
            cards.Add("VAC_959t08t", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Heal(s, c.Hero, 12)) }));
            cards.Add("VAC_959t08", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) => { Heal(s, c.Hero, 12); Dmg(s, c.Hero, 6, true); })
            }));
            // Mobility: draw 3 cards (phony: discard 2 of them)
            cards.Add("VAC_959t09t", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => { for (int i = 0; i < 3; i++) Generic.Draw(c); }) }));
            cards.Add("VAC_959t09", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    var drawn = new List<IPlayable>();
                    for (int i = 0; i < 3; i++) { var d = Generic.Draw(c); if (d != null && d.Zone == c.HandZone) drawn.Add(d); }
                    for (int i = 0; i < 2 && drawn.Count > 0; i++)
                    {
                        var pick = PickOne(g, drawn);
                        drawn.Remove(pick);
                        Generic.DiscardBlock.Invoke(c, pick);
                    }
                })
            }));
            // Strides: reduce the Cost of all cards in your hand by (1) (phony: except spells)
            cards.Add("VAC_959t10t", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Strides(c, true)) }));
            cards.Add("VAC_959t10", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Strides(c, false)) }));

            // VAC_941 SPELL 1 (Warlock, Epic): replace your Hero Power with Life Tap and every non-Warlock card of your hand and deck with a random Warlock card;
            // the replaced cards and Life Tap cost (1) less
            cards.Add("VAC_941", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var tap = Cards.FromAssetId(Cards.FromId("HERO_07")[GameTag.HERO_POWER]);
                    if (tap != null)
                    {
                        Run(new ReplaceHeroPower(tap), game, controller, source);
                        if (controller.Hero.HeroPower is Playable hp) CostRules.AddModifier(hp, EffectOperator.SUB, 1);
                    }
                    var pool = Cards.All.Where(c => c.Class == CardClass.WARLOCK && c.Collectible && c.Implemented && !c.IsUngeneratedQuest
                        && (c.Type == CardType.MINION || c.Type == CardType.SPELL || c.Type == CardType.WEAPON || c.Type == CardType.LOCATION)
                        && Cards.IsFormatLegal(c, game.FormatType) && SabberStoneCore.CardSets.Client.WaveGate.Implemented(c) && !game.BlocksGenerated(c))
                        .GroupBy(c => c.Identity).Select(g => g.First()).ToArray();
                    if (pool.Length == 0) return;
                    foreach (var held in controller.HandZone.Concat(controller.DeckZone).Where(p => p.Card.Class != CardClass.WARLOCK).ToArray())
                    {
                        var changed = Generic.ChangeEntityBlock(controller, held, PickOne(game, pool), true);
                        if (changed is Playable p) CostRules.AddModifier(p, EffectOperator.SUB, 1);
                    }
                })
            }));
            cards.Add("VAC_941e", new CardDef());

            // WORK_006 MINION 3 3/3 (Rogue, Mech, Rare): Battlecry: draw an {0}, {1} and {2}-Cost card (each number dialed at random, 0 to 9, each turn the card is in your hand; 8, 8, 8 to start)
            cards.Add("WORK_006", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var tag in new[] { GameTag.TAG_SCRIPT_DATA_NUM_1, GameTag.TAG_SCRIPT_DATA_NUM_2, DialThree })
                    {
                        int cost = source[tag];
                        DrawWhere(game, controller, p => p.Cost == cost);
                    }
                }),
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        game.OnRandomHappened(true);
                        source[GameTag.TAG_SCRIPT_DATA_NUM_1] = game.Random.Next(10);
                        source[GameTag.TAG_SCRIPT_DATA_NUM_2] = game.Random.Next(10);
                        source[DialThree] = game.Random.Next(10);
                    })
                }
            }));

            // VAC_525 WEAPON 5 4/2 (Warrior, Legendary): Battlecry and Deathrattle: get a Slice of Bread; a second Slice sandwiches the minions between the two
            // into a 2-Cost Minion Sandwich (that summons them). Slices cannot be played.
            cards.Add("VAC_525", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId(Slice))),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var before = controller.HandZone.Where(p => p.Card.Id == Slice).ToList();
                    var second = AddCardToHand(controller, Cards.FromId(Slice));
                    if (second == null || before.Count == 0) return;
                    var first = before.OrderBy(p => p.ZonePosition).Last();
                    var between = controller.HandZone.Where(p => p is Minion && p.ZonePosition > first.ZonePosition && p.ZonePosition < second.ZonePosition).ToList();
                    if (between.Count == 0) return;
                    var sandwich = AddCardToHand(controller, Cards.FromId("VAC_525t2"));
                    foreach (var minion in between)
                    {
                        if (sandwich != null) PayloadRules.StoreCard(sandwich, SandwichKey, minion.Card);
                        Generic.RemoveFromZone(controller, minion);
                        controller.SetasideZone.Add(minion);
                    }
                    foreach (var slice in new[] { first, second }) DestroyCard(game, slice);
                })
            }));
            cards.Add(Slice, new CardDef(new Power { HandEntryTask = Cust((game, controller, source, target) => source[GameTag.CANT_PLAY] = 1) }) { Configure = card => card.Implemented = true });
            cards.Add("VAC_525t2", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var entry in PayloadRules.Entries(source, SandwichKey))
                        Summon(game, controller, source, entry.Card.Id, SummonSide.SPELL);
                })
            }));
            cards.Add("VAC_525e", new CardDef());
        }

        private static void Borrow(Game game, Controller controller, IEntity source, IPlayable target, bool phony)
        {
            if (!(target is Minion m) || m.Controller == controller || controller.BoardZone.IsFull) return;
            Run(new ControlTask(EntityType.TARGET), game, controller, source, m);
            if (m.Controller != controller) return;
            Enchant(game, "VAC_959t01e", source, m);
            if (phony && m.AttackDamage > 1)
            {
                int attack = m.AttackDamage;
                Enchant(game, "VAC_959t01e2", source, m, attack);
                m.AttackDamage = 1;
            }
        }

        private static void Tracking(Game game, Controller controller, IEntity source, bool phony)
        {
            var legendary = PoolOf(source, CardType.INVALID, CardClass.INVALID, c => c.Rarity == Rarity.LEGENDARY && c.Type != CardType.HERO && c.Type != CardType.HERO_POWER);
            var commons = PoolOf(source, CardType.INVALID, CardClass.INVALID, c => c.Rarity == Rarity.COMMON && (c.Type == CardType.MINION || c.Type == CardType.SPELL || c.Type == CardType.WEAPON));
            for (int i = 0; i < 3 && legendary.Length > 0; i++)
            {
                var got = AddRandomToHand(game, controller, source, legendary);
                if (got != null && phony && commons.Length > 0) Generic.ChangeEntityBlock(controller, got, PickOne(game, commons), true);
            }
        }

        private static void Critter(Game game, Controller controller, IEntity source, bool phony)
        {
            var m = SummonRandomCost(game, controller, source, c => c.Cost == 4, SummonSide.SPELL);
            if (m == null) return;
            m[GameTag.TAUNT] = 1;
            if (phony) Enchant(game, "VAC_959t06e", source, m);
        }

        private static void Strides(Controller controller, bool spellsToo)
        {
            foreach (var p in controller.HandZone.ToArray())
                if ((spellsToo || !(p is Spell)) && p is Playable pl) CostRules.AddModifier(pl, EffectOperator.SUB, 1);
        }

        private static void Heal(IEntity source, ICharacter target, int amount) => Wave5H1CardsGen.Heal(source, target, amount);
    }
}
