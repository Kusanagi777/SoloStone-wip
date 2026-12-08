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
    /// <summary>Cards wave 6, batch L1, part C: the minions with their own mechanics (Carress, Service Ace, Vona, Cubicle, King Tide...).</summary>
    public static class Wave6L1CCardsGen
    {
        // Spell school tags: 1 Arcane, 2 Fire, 3 Frost, 4 Nature, 5 Holy, 6 Shadow, 7 Fel. Carress' forms, one per pair of schools.
        private static readonly (int a, int b, string id)[] CarressForms =
        {
            (1, 2, "VAC_449t"), (1, 3, "VAC_449t1"), (1, 4, "VAC_449t2"), (1, 5, "VAC_449t3"), (1, 6, "VAC_449t4"), (1, 7, "VAC_449t5"),
            (2, 3, "VAC_449t6"), (2, 4, "VAC_449t7"), (2, 5, "VAC_449t8"), (2, 6, "VAC_449t9"), (2, 7, "VAC_449t10"),
            (3, 4, "VAC_449t11"), (3, 5, "VAC_449t12"), (3, 6, "VAC_449t13"), (3, 7, "VAC_449t14"),
            (4, 5, "VAC_449t15"), (4, 6, "VAC_449t16"), (4, 7, "VAC_449t17"), (5, 6, "VAC_449t18"), (5, 7, "VAC_449t19"), (6, 7, "VAC_449t20"),
        };

        /// <summary>What a school adds to Carress' Battlecry.</summary>
        private static void CarressEffect(Game game, Controller controller, IEntity source, int school)
        {
            switch (school)
            {
                case 1: Generic.Draw(controller); Generic.Draw(controller); break;
                case 2: Dmg(source, controller.Opponent.Hero, 6, false); break;
                case 3:
                    {
                        var pool = controller.Opponent.BoardZone.Where(m => !Dead(m)).ToList();
                        for (int i = 0; i < 3 && pool.Count > 0; i++) { var pick = PickOne(game, pool); pool.Remove(pick); pick.IsFrozen = true; }
                        break;
                    }
                case 4: Enchant(game, "VAC_449e1", source, source); ((Minion)source)[GameTag.TAUNT] = 1; break;
                case 5: Wave5H1CardsGen.Heal(source, controller.Hero, 6); break;
                case 6:
                    {
                        var pool = controller.Opponent.BoardZone.Where(m => !Dead(m)).ToList();
                        for (int i = 0; i < 2 && pool.Count > 0; i++) { var pick = PickOne(game, pool); pool.Remove(pick); pick.Destroy(); }
                        break;
                    }
                default:
                    foreach (var m in controller.Opponent.BoardZone.ToArray()) if (!Dead(m)) Dmg(source, m, 2, false);
                    break;
            }
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // VAC_449 MINION 3 3/3 (Shaman, Undead, Legendary): while in your hand, play two different spell schools to transform into the form of that pair
            cards.Add("VAC_449", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var held = (IPlayable)source;
                        if (held.Zone != controller.HandZone) return;
                        var schools = HeldSchools(held);
                        if (schools.Count < 2) return;
                        int lo = Math.Min(schools[0], schools[1]), hi = Math.Max(schools[0], schools[1]);
                        var form = CarressForms.FirstOrDefault(f => f.a == lo && f.b == hi);
                        if (form.id != null) HandProgressRules.TransformHeld(held, Cards.FromId(form.id));
                    })
                }
            }) { Configure = UsesHistory });
            cards.Add("VAC_449e1", PlusPlus(2));
            foreach (var form in CarressForms)
            {
                var f = form;
                cards.Add(f.id, new CardDef(new Power
                {
                    PowerTask = Cust((game, controller, source, target) =>
                    {
                        CarressEffect(game, controller, source, f.a);
                        CarressEffect(game, controller, source, f.b);
                    })
                }));
            }

            // VAC_919 MINION 4 2/5 (Paladin, Rare): Taunt; Battlecry: the next spell you cast has Lifesteal (VAC_919e on you)
            cards.Add("VAC_919", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "VAC_919e", source, controller)) }));
            cards.Add("VAC_919e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.CAST_SPELL)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var spell = (target ?? EventSource(game)) as Spell;
                        if (spell == null) return;
                        spell[GameTag.LIFESTEAL] = 1;
                        if (source is Enchantment e) e.Remove();
                    })
                }
            }));
            cards.Add("VAC_919e2", new CardDef());

            // VAC_920 MINION 2 2/3 (Paladin, Epic): after this minion gains Attack, reduce the Cost of the highest Cost card in your hand by (1)
            cards.Add("VAC_920", new CardDef(new Power())
            {
                Configure = card =>
                {
                    card.Implemented = true;
                    StatGainRules.DeclareListener(card, (ace, gain) =>
                    {
                        if (gain.TargetId != ace.Id || gain.Attack <= 0 || ace.Zone != ace.Controller.BoardZone) return;
                        var hand = ace.Controller.HandZone;
                        if (hand.Count == 0) return;
                        int top = hand.Max(p => p.Cost);
                        var pick = PickOne(ace.Game, hand.Where(p => p.Cost == top).ToList());
                        if (pick != null) ReduceHandCost(ace.Game, ace, pick, "VAC_920e");
                    });
                }
            });
            cards.Add("VAC_920e", CostsLess(1));

            // VAC_945 MINION 6 4/4 (Warlock, Legendary): Battlecry: if you've taken 8 damage on your turns, summon Ourobos
            cards.Add("VAC_945", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (OwnTurnHeroDamage(controller).Sum(f => f.Amount) >= 8) Summon(game, controller, source, "VAC_945t", SummonSide.RIGHT);
                })
            }) { Configure = UsesHistory });
            // VAC_945t MINION 8 8/8 (Beast, Legendary): Taunt; Deathrattle: give a minion in your hand "Deathrattle: Summon Ourobos" (VAC_945e)
            cards.Add("VAC_945t", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                    if (pick != null) Enchant(game, "VAC_945e", source, pick);
                })
            }));
            cards.Add("VAC_945e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                DeathrattleTask = Cust((game, controller, source, target) => Summon(game, controller, source, "VAC_945t", SummonSide.DEATHRATTLE))
            }));

            // WORK_042 MINION 5 4/5 (Rare): Battlecry: destroy a friendly minion; summon a copy of it at the end of your turns (WORK_042e)
            cards.Add("WORK_042", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m) || m.Controller != controller || m.Id == source.Id) return;
                    int asset = m.Card.AssetId;
                    m.Destroy();
                    Enchant(game, "WORK_042e", source, source, asset);
                })
            }));
            cards.Add("WORK_042e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        var card = Cards.FromAssetId(e.ScriptTag1);
                        if (card != null) Summon(game, controller, e.Target ?? source, card.Id, SummonSide.RIGHT);
                    })
                }
            }));

            // WORK_043 MINION 10 3/3 (Legendary): Battlecry: summon three minions from your deck that are from different expansions
            cards.Add("WORK_043", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var sets = new HashSet<int>();
                    var pool = DeckMinions(controller);
                    for (int i = 0; i < 3 && pool.Count > 0; i++)
                    {
                        var eligible = pool.Where(p => !sets.Contains(p.Card[GameTag.CARD_SET])).ToList();
                        var pick = PickOne(game, eligible);
                        if (pick == null) break;
                        sets.Add(pick.Card[GameTag.CARD_SET]);
                        pool.Remove(pick);
                        SummonFromDeck(game, controller, source, pick);
                    }
                })
            }));

            // WORK_031 MINION 2 4/2 (Priest, Rare): Battlecry: put the highest Cost card in your hand on top of your deck
            cards.Add("WORK_031", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.HandZone.Count == 0) return;
                    int top = controller.HandZone.Max(p => p.Cost);
                    var pick = PickOne(game, controller.HandZone.Where(p => p.Cost == top).ToList());
                    if (pick != null) MoveToTop(controller, pick);
                })
            }));

            // VAC_506 MINION 6 4/6 (Druid, Pirate, Legendary): Battlecry: summon 2 random Locations
            cards.Add("VAC_506", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = LocationPool(source).ToList();
                    for (int i = 0; i < 2 && pool.Count > 0; i++)
                    {
                        var pick = PickOne(game, pool);
                        pool.Remove(pick);
                        Replay(game, controller, source, pick);
                    }
                })
            }));

            // VAC_524 MINION 4 4/4 (Mage, Legendary): Battlecry: both players' spells cost (5) until the end of your next turn (VAC_524e on you for your spells and the countdown, VAC_524e2 on you too for the opponent's spells)
            cards.Add("VAC_524", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, "VAC_524e", source, controller);
                    Enchant(game, "VAC_524e2", source, controller);
                })
            }));
            cards.Add("VAC_524e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.SetCost(5)) { Condition = SelfCondition.IsSpell },
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        e[GameTag.TAG_SCRIPT_DATA_NUM_2] = e[GameTag.TAG_SCRIPT_DATA_NUM_2] + 1;
                        if (e[GameTag.TAG_SCRIPT_DATA_NUM_2] < 2) return;
                        foreach (var rival in (controller.AppliedEnchantments ?? new List<Enchantment>()).Where(x => x.Card.Id == "VAC_524e2").ToArray()) rival.Remove();
                        e.Remove();
                    })
                }
            }));
            cards.Add("VAC_524e2", new CardDef(new Power { Aura = new Aura(AuraType.OP_HAND, Effects.SetCost(5)) { Condition = SelfCondition.IsSpell } }));
        }
    }
}
