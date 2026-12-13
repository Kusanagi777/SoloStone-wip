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
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H6: the Dredge cards of Voyage to the Sunken City and March of the Lich King (Actions/DredgeRules.Dredge:
    /// the bottom three cards of the deck, the chosen one goes on top, then the card's effect reads it). Comments: id, type, cost, the effect.
    /// </summary>
    public static class Wave5H6DredgeCardsGen
    {
        // Enchantment rows that only lower a Cost by a fixed amount (the rows of wave-5 cards, reused where the data has no row of its own).
        private const string Less1 = "TTN_865e", Less3 = "TTN_076e";

        private static void DrawTop(Controller c, IPlayable chosen)
        {
            int index = c.DeckZone.ToList().IndexOf(chosen);
            if (index >= 0) Generic.Draw(c, index);
        }

        private static CardDef Bc(ISimpleTask task) => new CardDef(new Power { PowerTask = task });

        private static ISimpleTask Dr(Action<Game, Controller, IEntity, IPlayable> after) =>
            DredgeRules.Dredge(after == null ? (Action<Game, Controller, IEntity, IPlayable, int[]>)null : (g, c, s, chosen, d) => after(g, c, s, chosen));

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // NX2_018 MINION 4/5/4 (Death Knight, Naga): Battlecry: Dredge. If it's an Undead, deal 5 damage to the enemy hero
            cards.Add("NX2_018", Bc(Dr((g, c, s, chosen) => { if (chosen.Card.IsRace(Race.UNDEAD)) Dmg(s, c.Opponent.Hero, 5, false); })));
            // TID_003 MINION 4/4/4 (Shaman, Murloc): Battlecry: Dredge. If it's a Murloc, summon a 2/2 copy of it (TID_003e2)
            cards.Add("TID_003", Bc(Dr((g, c, s, chosen) => { if (chosen is Minion && chosen.Card.IsRace(Race.MURLOC)) SummonWith(g, c, s, chosen.Card, "TID_003e2"); })));
            cards.Add("TID_003e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(2)) }));
            // TID_099 MINION 2/2/2 (Hunter, Mech): Battlecry: Dredge. If it's a 1-Cost minion, summon it
            cards.Add("TID_099", Bc(Dr((g, c, s, chosen) => { if (chosen is Minion && chosen.Cost == 1) SummonFromDeck(g, c, s, chosen); })));
            // TID_700 MINION 4/4/4 (Priest, Elemental, Rare): Battlecry: Dredge for your opponent. Set its Cost to (6) (TID_700e)
            cards.Add("TID_700", Bc(DredgeRules.Dredge((g, c, s, chosen, d) => Enchant(g, "TID_700e", s, chosen), forOpponent: true)));
            cards.Add("TID_700e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(6)) }));
            // TID_703 SPELL 4 (Death Knight): Dredge. Reveal it and deal damage equal to its Cost to all minions
            cards.Add("TID_703", Bc(Dr((g, c, s, chosen) =>
            {
                int cost = chosen.Cost;
                if (cost <= 0) return;
                int amount = SpellDamageRules.Amount((IPlayable)s, cost);
                foreach (var m in g.Minions.ToArray()) Dmg(s, m, amount, false);
            })));
            // TID_714 MINION 4/3/? (Warrior, Elemental): Taunt. Battlecry: Dredge. Gain Armor equal to its Cost
            cards.Add("TID_714", Bc(Dr((g, c, s, chosen) => c.Hero.GainArmor((IPlayable)s, chosen.Cost))));
            // TSC_070 WEAPON 3/? (Hunter): after your hero attacks, Dredge. If it's a Beast, reduce its Cost by (2) (as the Leviathan's: deferred to the end of the attack)
            cards.Add("TSC_070", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = AfterAttackRules.Register(74755, Dr((g, c, s, chosen) => { if (chosen.Card.IsRace(Race.BEAST)) Enchant(g, "WW_358e", s, chosen); }))
                }
            }));
            // TSC_083 MINION 2/2/2 (Paladin, Mech): Battlecry: Dredge. If it's a minion, give it this minion's Attack and Health (TSC_083e)
            cards.Add("TSC_083", new CardDef(new Power
            {
                PowerTask = DredgeRules.Dredge((g, c, s, chosen, d) => { if (chosen is Minion) Enchant(g, "TSC_083e", s, chosen, d[0], d[1]); },
                    capture: (g, c, s) => new[] { s is Minion m ? m.AttackDamage : 0, s is Minion n ? n.Health : 0 })
            }));
            cards.Add("TSC_083e", ScriptStats);
            // TSC_086 WEAPON 2/? (Rogue): Battlecry: Dredge. If it's a Pirate, give this weapon and the Pirate +2 Attack (TSC_086e)
            cards.Add("TSC_086", Bc(Dr((g, c, s, chosen) =>
            {
                if (!(chosen is Minion) || !chosen.Card.IsRace(Race.PIRATE)) return;
                Enchant(g, "TSC_086e", s, chosen);
                if (s is Weapon w && w.Zone == c.Hero.Weapon?.Zone) Enchant(g, "TSC_086e", s, s);
            })));
            cards.Add("TSC_086e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // TSC_210 SPELL 0 (Priest): Dredge. If it's a spell, reduce its Cost by (3)
            cards.Add("TSC_210", Bc(Dr((g, c, s, chosen) => { if (chosen is Spell) Enchant(g, Less3, s, chosen); })));
            // TSC_637 SPELL 1 (Shaman): deal $2 damage. Dredge
            var geyser = Dr(null);
            cards.Add("TSC_637", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    if (t is ICharacter ch) Dmg(s, ch, 2);
                    Do(geyser, g, c, s);
                })
            }));
            // TSC_642 MINION 1/2/1 (Mech, Rogue): Battlecry: Dredge. If it's a Mech, draw it
            cards.Add("TSC_642", Bc(Dr((g, c, s, chosen) => { if (chosen is Minion && chosen.Card.IsRace(Race.MECHANICAL)) DrawTop(c, chosen); })));
            // TSC_654 SPELL 0 (Druid): Dredge. If you have the Mana to play the card this turn, draw it
            cards.Add("TSC_654", Bc(Dr((g, c, s, chosen) => { if (c.RemainingMana >= chosen.Cost) DrawTop(c, chosen); })));
            // TSC_753 MINION 3/3/? (Warlock, Murloc): Battlecry: Dredge. If it's a Murloc, it costs Health instead of Mana (TSC_753e)
            cards.Add("TSC_753", Bc(Dr((g, c, s, chosen) => { if (chosen is Minion && chosen.Card.IsRace(Race.MURLOC)) Enchant(g, "TSC_753e", s, chosen); })));
            cards.Add("TSC_753e", new CardDef(new Power { Aura = new Aura(AuraType.ATTACHED, new Effect(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1)) }));
            // TSC_909 MINION 2/2/2 (Pirate, Neutral): Battlecry: Dredge
            cards.Add("TSC_909", Bc(Dr(null)));
            // TSC_911 MINION 3/?/4 (Neutral): Battlecry: Dredge. Reduce its Cost by (1)
            cards.Add("TSC_911", Bc(Dr((g, c, s, chosen) => Enchant(g, Less1, s, chosen))));
            // TSC_915 WEAPON 5/? (Death Knight): Battlecry: Dredge
            cards.Add("TSC_915", Bc(Dr(null)));
            // TSC_916 SPELL 1 (Rogue): Dredge. Combo: draw a card (the card dredged is on top)
            cards.Add("TSC_916", new CardDef(new Power
            {
                PowerTask = Dr(null),
                ComboTask = DredgeRules.Dredge((g, c, s, chosen, d) => Do(new DrawTask(), g, c, s))
            }));
            // TSC_925 SPELL 1 (Shaman?): summon a 1/1 Murloc (TSC_925t), then Dredge. If it's also a Murloc, summon one more
            var rockBottom = Dr((g, c, s, chosen) => { if (chosen is Minion && chosen.Card.IsRace(Race.MURLOC)) Summon(g, c, s, "TSC_925t", SummonSide.SPELL); });
            cards.Add("TSC_925", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    Summon(g, c, s, "TSC_925t", SummonSide.SPELL);
                    Do(rockBottom, g, c, s);
                })
            }));
            cards.Add("TSC_925t", new CardDef());
            // TSC_940 SPELL 3 (Warrior): reduce the Cost of the bottom five cards in your deck by (3) (TSC_940e2), then Dredge
            var depths = Dr(null);
            cards.Add("TSC_940", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    foreach (var card in c.DeckZone.Take(5).ToArray()) Enchant(g, "TSC_940e2", s, card);
                    Do(depths, g, c, s);
                })
            }));
            cards.Add("TSC_940e2", CostsLess(3));
            // TSC_942 MINION 3/2/2 (Warrior, Pirate): Battlecry: Dredge. If it's a minion or a weapon, give it +1/+1 (TSC_942e)
            cards.Add("TSC_942", Bc(Dr((g, c, s, chosen) => { if (chosen is Minion) Enchant(g, "TSC_942e", s, chosen); else if (chosen is Weapon) Enchant(g, "TSC_943e", s, chosen); })));
            cards.Add("TSC_942e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) }));
        }
    }
}
