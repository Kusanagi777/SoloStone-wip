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
using static SabberStoneCore.CardSets.Standard.Wave4M14CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H6: the Forge cards (Actions/ForgeRules: a hand action that turns the card into its Forged form, a card row of its
    /// own; each pair is declared there). The base row plays the card's normal text, the Forged row the text with the Forge effect.
    /// Comments: id, type, cost, the effect.
    /// </summary>
    public static class Wave5H6ForgeCardsGen
    {
        private static Dictionary<PlayReq, int> Optional => Req(PlayReq.REQ_TARGET_IF_AVAILABLE);
        private static Dictionary<PlayReq, int> MinionTarget => Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET);

        /// <summary>The cards of the type of the player's class and Neutral (a "Discover a ..." pool).</summary>
        private static Card[] ClassPool(IEntity source, Controller controller, CardType type, Func<Card, bool> where) =>
            PoolOf(source, type, controller.HeroClass, where).Concat(PoolOf(source, type, CardClass.NEUTRAL, where)).GroupBy(c => c.Identity).Select(g => g.First()).ToArray();

        /// <summary>Damage split one point at a time among the enemy minions (the total carries the Spell Damage once).</summary>
        private static void SplitEnemyMinions(Game game, Controller controller, IEntity source, int total)
        {
            for (int i = 0; i < total; i++)
            {
                var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                if (pick == null) return;
                Dmg(source, pick, 1, false);
            }
        }

        private static void RandomSpell(Game game, Controller controller, IEntity source) =>
            AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, CardClass.INVALID, c => true));

        private static void Declare(string id, string forged) => ForgeRules.Declare(id, forged);

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // Cost rows used here and by the Dredge cards: costs (3) less, costs (1) less, costs (2) less
            cards.Add("TTN_076e", CostsLess(3));
            cards.Add("TTN_865e", CostsLess(1));
            cards.Add("TTN_724e", CostsLess(2));

            // TTN_039 MINION 2/2/? (Neutral): Battlecry: get a random Holy spell. Forge: also restore 6 Health to your hero
            Declare("TTN_039", "TTN_039t");
            cards.Add("TTN_039", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => AddRandomToHand(g, c, s, PoolOf(s, CardType.SPELL, CardClass.INVALID, IsHolyCard9))) }));
            cards.Add("TTN_039t", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    AddRandomToHand(g, c, s, PoolOf(s, CardType.SPELL, CardClass.INVALID, IsHolyCard9));
                    Heal(s, c.Hero, 6);
                })
            }));
            // TTN_042 MINION 3/3/3 (Neutral): Rush. Forge: gain +3/+2 (the Forged row has the stats)
            Declare("TTN_042", "TTN_042t");
            cards.Add("TTN_042", new CardDef());
            cards.Add("TTN_042t", new CardDef());
            // TTN_076 MINION 3/4/4 (Neutral, Mech): Battlecry: Discover a spell. Forge: it costs (3) less
            Declare("TTN_076", "TTN_076t");
            var guide = Follow("TTN_076t", (g, c, s, chosen, d) => { if (chosen != null) Enchant(g, "TTN_076e", s, chosen); });
            cards.Add("TTN_076", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) => DiscoverToHand(g, c, s, Offer(g, ClassPool(s, c, CardType.SPELL, x => true))))
            }));
            cards.Add("TTN_076t", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) => DiscoverToHand(g, c, s, Offer(g, ClassPool(s, c, CardType.SPELL, x => true)), guide))
            }));
            // TTN_302 SPELL 2 (Hunter): Discover and cast a Secret. Forge: do it twice
            Declare("TTN_302", "TTN_302t");
            ISimpleTask Secret() => new DiscoverTask(CardType.SPELL, CardClass.INVALID, (GameTag.SECRET, RelaSign.EQ, 1), ChoiceAction.CAST);
            cards.Add("TTN_302", new CardDef(new Power { PowerTask = Secret() }));
            cards.Add("TTN_302t", new CardDef(new Power { PowerTask = ComplexTask.Create(Secret(), Secret()) }));
            // TTN_430 SPELL 2 (Priest): Discover a copy of a minion in your deck. Forge: get another copy
            Declare("TTN_430", "TTN_430t");
            cards.Add("TTN_430", new CardDef(new Power { PowerTask = DiscoverFromDeck(p => p is Minion, (g, c, s, chosen) => CopyToHand(c, chosen.Card)) }));
            cards.Add("TTN_430t", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Minion, (g, c, s, chosen) => { CopyToHand(c, chosen.Card); CopyToHand(c, chosen.Card); })
            }));
            // TTN_457 MINION 3/3/? (Death Knight, Naga): Battlecry: spend 3 Corpses to deal 3 damage. Forge: gain them instead
            Declare("TTN_457", "TTN_457t");
            cards.Add("TTN_457", new CardDef(Optional, new Power
            {
                PowerTask = Cust((g, c, s, t) => { if (t is ICharacter ch && CorpseRules.TrySpend(c, 3, s)) Dmg(s, ch, 3, false); })
            }));
            cards.Add("TTN_457t", new CardDef(Optional, new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    CorpseRules.Gain(c, 3);
                    if (t is ICharacter ch) Dmg(s, ch, 3, false);
                })
            }));
            // TTN_458 MINION 3/?/5 (Neutral, Mech): Battlecry: deal 5 damage randomly split among all enemy minions. Forge: gain Lifesteal (the Forged row has it)
            Declare("TTN_458", "TTN_458t");
            var disposal = new CardDef(new Power { PowerTask = Cust((g, c, s, t) => SplitEnemyMinions(g, c, s, 5)) });
            cards.Add("TTN_458", disposal);
            cards.Add("TTN_458t", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => SplitEnemyMinions(g, c, s, 5)) }));
            // TTN_477 SPELL 3 (Mage): deal $3 damage. Get a random spell. Forge: this casts twice
            Declare("TTN_477", "TTN_477t1");
            cards.Add("TTN_477", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((g, c, s, t) => { if (t is ICharacter ch) Dmg(s, ch, 3); RandomSpell(g, c, s); })
            }));
            cards.Add("TTN_477t1", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    for (int i = 0; i < 2; i++) { if (t is ICharacter ch) Dmg(s, ch, 3); RandomSpell(g, c, s); }
                })
            }));
            // TTN_490 MINION 3/?/4 (Warlock): Battlecry: discard a spell to summon two 3/2 Imps (BAR_914t3). Forge: give them +2 Health and Taunt (DRG_311e)
            Declare("TTN_490", "TTN_490t");
            Action<Game, Controller, IEntity, bool> sargeras = (g, c, s, forged) =>
            {
                var spell = PickOne(g, c.HandZone.Where(p => p is Spell).ToList());
                if (spell == null) return;
                Generic.DiscardBlock.Invoke(c, spell);
                for (int i = 0; i < 2; i++)
                {
                    var imp = Summon(g, c, s, "BAR_914t3");
                    if (imp != null && forged) Enchant(g, "DRG_311e", s, imp);
                }
            };
            cards.Add("TTN_490", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => sargeras(g, c, s, false)) }));
            cards.Add("TTN_490t", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => sargeras(g, c, s, true)) }));
            // TTN_724 MINION 8/8/8 (Neutral): Taunt. Forge: costs (2) less. Can be Forged endlessly (the Forged row Forges into itself, TTN_724e each time)
            Declare("TTN_724", "TTN_724t");
            Declare("TTN_724t", "TTN_724t");
            ForgeRules.DeclareEndless("TTN_724t", "TTN_724e");
            cards.Add("TTN_724", new CardDef());
            cards.Add("TTN_724t", new CardDef());
            // TTN_729 MINION 3/3/3 (Neutral, Elemental): after you Forge a card, get a copy of it (ForgeRules.Forge)
            cards.Add("TTN_729", new CardDef());
            // TTN_730 MINION 3/4/? (Rogue, Mech): at the end of your turn, summon a copy of this. Forge: gain Magnetic
            Declare("TTN_730", "TTN_730t");
            Func<Trigger> copies = () => new Trigger(TriggerType.TURN_END)
            {
                SingleTask = Cust((g, c, s, t) => { if (s is Minion m && !m.IsDead) Summon(g, c, s, m.Card.Id); })
            };
            cards.Add("TTN_730", new CardDef(new Power { Trigger = copies() }));
            cards.Add("TTN_730t", new CardDef(new Power { PowerTask = new MagneticTask("TTN_730e2"), Trigger = copies() }));
            cards.Add("TTN_730e2", Mag());
            // TTN_753 SPELL 3 (Warrior): deal $5 damage to a minion. Forge: then deal $5 damage split among all enemy minions
            Declare("TTN_753", "TTN_753t");
            cards.Add("TTN_753", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((g, c, s, t) => { if (t is Minion m) Dmg(s, m, 5); })
            }));
            cards.Add("TTN_753t", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    if (t is Minion m) Dmg(s, m, 5);
                    SplitEnemyMinions(g, c, s, SpellDamageRules.Amount((IPlayable)s, 5));
                })
            }));
            // TTN_801 MINION 3/4/5 (Shaman, Elemental): after you cast a Nature spell, summon a 4/2 Elemental (TTN_801t1). Forge: with Rush (TTN_801t2)
            Declare("TTN_801", "TTN_801t");
            Func<string, Trigger> storms = token => new Trigger(TriggerType.AFTER_CAST)
            {
                TriggerSource = TriggerSource.FRIENDLY,
                Condition = new SelfCondition(sender => IsNature(sender)),
                SingleTask = Cust((g, c, s, t) => Summon(g, c, s, token))
            };
            cards.Add("TTN_801", new CardDef(new Power { Trigger = storms("TTN_801t1") }));
            cards.Add("TTN_801t", new CardDef(new Power { Trigger = storms("TTN_801t2") }));
            cards.Add("TTN_801t1", new CardDef());
            cards.Add("TTN_801t2", new CardDef());
            // TTN_855t SPELL 5 (Paladin): resurrect 3 different minions from your class and set their stats to 2/2 (TTN_855e1). Forge: resurrect another (TTN_855, 4)
            Declare("TTN_855t", "TTN_855");
            Action<Game, Controller, IEntity, int> tyr = (g, c, s, count) =>
            {
                var pool = DiedThisGame(g, c).Where(x => x.Class == c.HeroClass).GroupBy(x => x.Identity).Select(grp => grp.First()).ToList();
                for (int i = 0; i < count && pool.Count > 0 && !c.BoardZone.IsFull; i++)
                {
                    var pick = PickOne(g, pool);
                    pool.Remove(pick);
                    SummonWith(g, c, s, pick, "TTN_855e1", SummonSide.SPELL);
                }
            };
            cards.Add("TTN_855t", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => tyr(g, c, s, 3)) }));
            cards.Add("TTN_855", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => tyr(g, c, s, 4)) }));
            cards.Add("TTN_855e1", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(2)) }));
            // TTN_865 SPELL 3 (Death Knight): draw 2 cards. Forge: draw cards until you have as many in hand as your opponent first
            Declare("TTN_865", "TTN_865t");
            cards.Add("TTN_865", new CardDef(new Power { PowerTask = new DrawTask(2) }));
            cards.Add("TTN_865t", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    while (c.HandZone.Count < c.Opponent.HandZone.Count && !c.HandZone.IsFull && c.DeckZone.Count > 0) Generic.Draw(c);
                    Do(new DrawTask(2), g, c, s);
                })
            }));
            // TTN_951 SPELL 2 (Druid): draw a Choose One card. Forge: it has both effects combined (JAIL_861e, Choose Both)
            Declare("TTN_951", "TTN_951t");
            cards.Add("TTN_951", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => DrawWhere(g, c, p => p.Card.ChooseOne)) }));
            cards.Add("TTN_951t", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    var drawn = DrawWhere(g, c, p => p.Card.ChooseOne);
                    if (drawn != null && drawn.Zone == c.HandZone) Enchant(g, "JAIL_861e", s, drawn);
                })
            }));
            // YOG_502 SPELL 4 (Warrior): deal damage equal to your Armor to all minions. Forge: gain 3 Armor first
            Declare("YOG_502", "YOG_502t");
            Action<Game, Controller, IEntity, int> sanitize = (g, c, s, armor) =>
            {
                if (armor > 0) c.Hero.GainArmor((IPlayable)s, armor);
                int amount = SpellDamageRules.Amount((IPlayable)s, c.Hero.Armor);
                if (c.Hero.Armor <= 0) return;
                foreach (var m in g.Minions.ToArray()) Dmg(s, m, amount, false);
            };
            cards.Add("YOG_502", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => sanitize(g, c, s, 0)) }));
            cards.Add("YOG_502t", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => sanitize(g, c, s, 3)) }));
            // YOG_525 MINION 2/3/? (Paladin, Mech): Battlecry: give all minions in your hand +1/+1 (YOG_525e). Forge: +2/+2 instead (YOG_525e1)
            Declare("YOG_525", "YOG_525t");
            cards.Add("YOG_525", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => EnchantAll(g, "YOG_525e", s, c.HandZone.Where(p => p is Minion))) }));
            cards.Add("YOG_525t", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => EnchantAll(g, "YOG_525e1", s, c.HandZone.Where(p => p is Minion))) }));
            cards.Add("YOG_525e", PlusPlus(1));
            cards.Add("YOG_525e1", PlusPlus(2));
            // DEEP_027 MINION 6/?/4 (Druid, Elemental): Taunt. Choose One - discard 2 cards (DEEP_027a); or destroy one of your Mana Crystals (DEEP_027b). Forge: do neither
            Declare("DEEP_027", "DEEP_027t");
            cards.Add("DEEP_027", new CardDef());
            cards.Add("DEEP_027a", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var pick = PickOne(g, c.HandZone.ToList());
                        if (pick != null) Generic.DiscardBlock.Invoke(c, pick);
                    }
                })
            }));
            cards.Add("DEEP_027b", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) => { if (c.BaseMana > 0) Do(new ManaCrystalSetTask(c.BaseMana - 1, false), g, c, s); })
            }));
            cards.Add("DEEP_027t", new CardDef());
            // DEEP_024 MINION 4/4/4 (Priest, Elemental, Rare): Lifesteal. Quickdraw: deal 5 damage (the optional target). Forge: change Quickdraw to Battlecry
            Declare("DEEP_024", "DEEP_024t");
            cards.Add("DEEP_024", new CardDef(Optional, new Power
            {
                PowerTask = Cust((g, c, s, t) => { if (QuickdrawRules.Active(s) && t is ICharacter ch) Dmg(s, ch, 5, false); })
            }));
            cards.Add("DEEP_024t", new CardDef(Optional, new Power
            {
                PowerTask = Cust((g, c, s, t) => { if (t is ICharacter ch) Dmg(s, ch, 5, false); })
            }));
        }
    }
}
