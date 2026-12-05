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
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M16CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L1, part D: the cards that use the wave's small engine rules (Wave6Rules, a Battlecry that targets a friendly Location,
    /// Dormant for 2 turns, the mana cap) and the Treasures of Marin the Manager and the Carry-On Suitcase.</summary>
    public static class Wave6L1DCardsGen
    {
        private static readonly string[] Treasures = { "VAC_702t", "VAC_702t2", "VAC_702t3", "VAC_702t4" };

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // VAC_956 MINION 2 2/3 (Mech): after you use a Location, gain 3 Armor
            cards.Add("VAC_956", new CardDef(new Power())
            {
                Configure = card =>
                {
                    card.Implemented = true;
                    card.AfterLocationUsed = (minion, location) => Run(new ArmorTask(3), minion.Game, minion.Controller, minion);
                }
            });

            // VAC_527 MINION 8 6/6 (Warrior, Dragon, Epic): Rush, Elusive; can only take 1 damage at a time (Wave6Rules.CapsDamage)
            cards.Add("VAC_527", new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.CapsDamageTakenAtOne = true; } });

            // VAC_936 MINION 4 1/8 (Beast, Rare): deals octuple damage to minions (Wave6Rules.Outgoing)
            cards.Add("VAC_936", new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.OctupleDamageToMinions = true; } });

            // VAC_529 MINION 5 5/5: Battlecry: summon a copy of a friendly Location (a Battlecry that targets a friendly Location)
            cards.Add("VAC_529", new CardDef(new Power
            {
                BattlecryLocationTarget = LocationTargetKind.FriendlyLocation,
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is BoardObject location && location.Controller == controller) Replay(game, controller, source, location.Card);
                })
            }));

            // VAC_932 WEAPON 6 5/2 (Demon Hunter, Epic): doesn't lose Durability while you control a minion with 5 or more Attack (an immune weapon loses none)
            cards.Add("VAC_932", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(new SelfCondition(me => me.Controller.BoardZone.Any(m => m.AttackDamage >= 5)), GameTag.IMMUNE)
            }));
            cards.Add("VAC_932e", new CardDef());

            // VAC_511 MINION 5 3/5 (Druid, Dragon, Rare): Dormant for 2 turns; while Dormant, summon a 3/5 Dragon with Taunt at the end of your turn
            cards.Add("VAC_511", new CardDef { Configure = card => card.Dormant = new DormantDefinition(2, "VAC_511e2", whileDormantId: "VAC_511e") });
            cards.Add("VAC_511e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Enchantment e && e.Target is Minion sleeper && sleeper.IsDormant) Summon(game, controller, sleeper, "VAC_511t", SummonSide.RIGHT);
                    })
                }
            }));
            cards.Add("VAC_511e2", new CardDef { Configure = card => card.Power = new Power() });
            cards.Add("VAC_511t", new CardDef());

            // VAC_949 SPELL 3 (Druid, Epic): increase your maximum Mana by 3 and gain an empty Mana Crystal
            cards.Add("VAC_949", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    controller[GameTag.MAXRESOURCES] = controller[GameTag.MAXRESOURCES] + 3;
                    Generic.ChangeManaCrystal(controller, 1, false);
                })
            }));

            // WORK_022 SPELL 3 (Warrior, Rare): give your hero +3 Attack and "Also damages adjacent minions" this turn (WORK_022e)
            cards.Add("WORK_022", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "WORK_022e", source, controller.Hero)) }));
            cards.Add("WORK_022e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(3), new Effect((GameTag)SabberStoneCore.Actions.CombatRules.Cleave, EffectOperator.SET, 1)) { IsOneTurnEffect = true }
            }));

            // WORK_025 MINION 4 2/4 (Druid, Beast, Rare): Rush, Taunt; Battlecry: Choose Thrice - gain +2 Attack; or +2 Health
            var crunchOptions = new[] { "WORK_025a", "WORK_025b" };
            var crunch = ChooseThrice("WORK_025", crunchOptions, (game, controller, source, id) =>
                Enchant(game, id == "WORK_025a" ? "WORK_025ae" : "WORK_025be", source, source));
            cards.Add("WORK_025", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => OfferThrice(game, controller, source, crunchOptions, 3, crunch, "WORK_025")) }));
            cards.Add("WORK_025a", new CardDef());
            cards.Add("WORK_025b", new CardDef());
            cards.Add("WORK_025ae", Attack(2));
            cards.Add("WORK_025be", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) }));

            // VAC_702 MINION 7 6/6 (Pirate, Legendary): Battlecry: choose a fantastic treasure; shuffle the other 3 into your deck
            var marin = Follow("VAC_702", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                AddCardToHand(controller, chosen.Card);
                foreach (string id in Treasures.Where(id => id != chosen.Card.Id))
                    controller.DeckZone.AddGenerated(Cards.FromId(id), source, shuffle: true);
            });
            cards.Add("VAC_702", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, Treasures.Select(Cards.FromId).ToArray(), FollowUp(marin)))
            }));
            // VAC_702t SPELL 3: discover a Legendary minion; summon two copies of it
            var crown = Follow("VAC_702t", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                for (int i = 0; i < 2; i++) Summon(game, controller, source, chosen.Card.Id, SummonSide.SPELL);
            });
            cards.Add("VAC_702t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var offers = Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Rarity == Rarity.LEGENDARY));
                    if (offers.Length > 0) Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers, FollowUp(crown));
                })
            }));
            // VAC_702t2 SPELL 3: draw a card; fill your hand with copies of it
            cards.Add("VAC_702t2", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = Generic.Draw(controller);
                    if (drawn == null) return;
                    var card = drawn.Card;
                    while (!controller.HandZone.IsFull && AddCardToHand(controller, card) != null) { }
                })
            }));
            // VAC_702t3 SPELL 3: draw 3 cards and set their Cost to (1)
            cards.Add("VAC_702t3", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++)
                        if (Generic.Draw(controller) is Playable p && p.Zone == controller.HandZone) CostRules.AddModifier(p, EffectOperator.SET, 1);
                })
            }));
            // VAC_702t4 MINION 3 6/6 (Legendary, Taunt): Battlecry: replace your hand with Legendary minions; they cost (1) less
            cards.Add("VAC_702t4", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Rarity == Rarity.LEGENDARY);
                    if (pool.Length == 0) return;
                    foreach (var held in controller.HandZone.ToArray())
                    {
                        var changed = Generic.ChangeEntityBlock(controller, held, PickOne(game, pool), true);
                        if (changed is Playable p) CostRules.AddModifier(p, EffectOperator.SUB, 1);
                    }
                })
            }));

            // VAC_935 MINION 4 5/4 (Beast, Epic): Battlecry: get a 1-Cost Suitcase; pack the top 2 cards of your deck into it
            cards.Add("VAC_935", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var packed = new List<IPlayable>();
                    for (int i = 0; i < 2 && controller.DeckZone.Count > 0; i++) packed.Add(controller.DeckZone.TopCard);
                    if (packed.Count == 0) return;
                    foreach (var p in packed) { Generic.RemoveFromZone(controller, p); controller.SetasideZone.Add(p); }
                    var suitcase = AddCardToHand(controller, Cards.FromId(packed.Count == 2 ? "VAC_935t" : "VAC_935t2"));
                    if (suitcase == null) return;
                    suitcase[GameTag.TAG_SCRIPT_DATA_NUM_1] = packed[0].Card.AssetId;
                    if (packed.Count == 2) suitcase[GameTag.TAG_SCRIPT_DATA_NUM_2] = packed[1].Card.AssetId;
                })
            }));
            ISimpleTask Unpack() => Cust((game, controller, source, target) =>
            {
                foreach (var tag in new[] { GameTag.TAG_SCRIPT_DATA_NUM_1, GameTag.TAG_SCRIPT_DATA_NUM_2 })
                {
                    var card = source[tag] > 0 ? Cards.FromAssetId(source[tag]) : null;
                    if (card != null) AddCardToHand(controller, card);
                }
            });
            cards.Add("VAC_935t", new CardDef(new Power { PowerTask = Unpack() }));
            cards.Add("VAC_935t2", new CardDef(new Power { PowerTask = Unpack() }));
            cards.Add("VAC_935e", new CardDef());
        }
    }
}
