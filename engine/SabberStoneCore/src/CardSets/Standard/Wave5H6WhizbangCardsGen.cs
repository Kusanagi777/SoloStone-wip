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
    /// Cards wave 5, batch H6: the Miniaturize and Gigantify cards of Whizbang's Workshop (Actions/MiniaturizeRules and GigantifyRules: when the
    /// card is played, its Mini (1/1, 1 Mana) / Gigantic (8/8, 8 Mana) row is added to the hand). Each card's effect is written once and
    /// added under its Mini and Gigantic rows too (a separate card row each, the same text). Comments: id, type, cost, the effect.
    /// </summary>
    public static class Wave5H6WhizbangCardsGen
    {
        private static Dictionary<PlayReq, int> Optional => Req(PlayReq.REQ_TARGET_IF_AVAILABLE);

        /// <summary>The definition under the card's row and its Mini / Gigantic rows (a definition per row).</summary>
        private static void Rows(Dictionary<string, CardDef> cards, Func<CardDef> make, string id, string mini = null, string giant = null)
        {
            cards.Add(id, make());
            if (mini != null) { cards.Add(mini, make()); MiniaturizeRules.Declare(id, mini); }
            if (giant != null) { cards.Add(giant, make()); GigantifyRules.Declare(id, giant); }
        }

        private static Dictionary<PlayReq, int> DemonTarget()
        {
            var req = Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_FRIENDLY_TARGET, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_TARGET_WITH_RACE);
            req[PlayReq.REQ_TARGET_WITH_RACE] = (int)Race.DEMON;
            return req;
        }

        private static int AttackOf(IEntity e) => e is Minion m ? m.AttackDamage : 0;

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ---- Gigantify
            // MIS_006 MINION 2/3/3 (Death Knight, Naga): Gigantify. Battlecry: Discover an Undead. Reduce its Cost by this minion's Attack (MIS_006e1)
            var geist = Follow("MIS_006", (g, c, s, chosen, d) => { if (chosen != null && d[0] > 0) Enchant(g, "MIS_006e1", s, chosen, d[0]); });
            Rows(cards, () => new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) => DiscoverToHand(g, c, s,
                    Offer(g, PoolOf(s, CardType.MINION, CardClass.INVALID, x => x.IsRace(Race.UNDEAD))), geist, new[] { AttackOf(s) }))
            }), "MIS_006", null, "MIS_006t");
            cards.Add("MIS_006e1", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true } }));
            // MIS_025 MINION 5/5/5 (Neutral, Mech, Legendary): Miniaturize, Gigantify. After you play a minion with the same Attack as this, summon a copy of it
            Func<CardDef> replicator = () => new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((g, c, s, t) =>
                    {
                        if (EventSource(g) is Minion played && played.Id != s.Id && played.AttackDamage == AttackOf(s) && !c.BoardZone.IsFull)
                            Summon(g, c, s, played.Card.Id, SummonSide.RIGHT);
                    })
                }
            });
            Rows(cards, replicator, "MIS_025", "MIS_025t", "MIS_025t1");
            // MIS_300 MINION 2/3/3 (Druid, Beast): Gigantify. Elusive, Lifesteal, Taunt
            Rows(cards, () => new CardDef(), "MIS_300", null, "MIS_300t");
            // MIS_307 MINION 1/1/1 (Shaman, Murloc): Gigantify. Battlecry: summon a Tinyfin (MIS_307t) with Rush and stats equal to this minion's
            Rows(cards, () => new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    if (!(s is Minion me)) return;
                    int attack = me.AttackDamage, health = me.Health;
                    var fin = Summon(g, c, s, "MIS_307t", SummonSide.RIGHT);
                    if (fin != null) { fin.AttackDamage = attack; fin.BaseHealth = health; }
                })
            }), "MIS_307", null, "MIS_307t1");
            cards.Add("MIS_307t", new CardDef());
            // MIS_918 MINION 3/3/5 (Paladin, Mech): Gigantify. Costs (1) less for each Holy spell you've cast this game
            Func<CardDef> lightbot = () => new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.Casts().Count(f => f.ControllerId == p.Controller.Id
                    && f.CasterKind == HistoryCastKind.Player && f.Outcome == HistoryCastOutcome.Completed && IsHolyCard9(FactCard(f))))
            });
            Rows(cards, lightbot, "MIS_918", null, "MIS_918t");

            // ---- Miniaturize
            // TOY_307 MINION 3/3/3 (Neutral, Elemental): Miniaturize. Battlecry: get 2 random Temporary Frost spells
            Rows(cards, () => new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    for (int i = 0; i < 2; i++)
                        MakeTemporary(AddRandomToHand(g, c, s, PoolOf(s, CardType.SPELL, CardClass.INVALID, IsFrost)));
                })
            }), "TOY_307", "TOY_307t");
            // TOY_312 MINION 4/4/4 (Neutral): Miniaturize. Rush. After this deals exact lethal damage on your turn (Honorable Kill), draw a card
            Rows(cards, () => new CardDef(new Power { HonorableKillTask = Cust((g, c, s, victim) => Do(new DrawTask(), g, c, s)) }), "TOY_312", "TOY_312t");
            // TOY_340 MINION 2/3/3 (Neutral): Miniaturize. The first time you cast a spell, gain +2/+2 (TOY_340t)
            Rows(cards, () => new CardDef(new Power { Trigger = SpellburstRules.Make((g, c, s, spell) => Enchant(g, "TOY_340t", s, s)) }), "TOY_340", "TOY_340t1");
            cards.Add("TOY_340t", PlusPlus(2));
            // TOY_341 MINION 6/5/5 (Neutral): Miniaturize. Battlecry: if you've played a higher Cost card while holding this, deal 4 damage
            Rows(cards, () => new CardDef(Optional, new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    long since = HeldSince((IPlayable)s);
                    int cost = s.Card.Cost;
                    bool higher = g.HistoryFacts.Query.Plays().Any(f => f.ControllerId == c.Id && f.Sequence > since && f.EntityId != s.Id && f.PaidCost > cost);
                    if (higher && t is ICharacter ch) Dmg(s, ch, 4, false);
                })
            }), "TOY_341", "TOY_341t");
            // TOY_351 MINION 1/3/4 (Hunter): Miniaturize. Deathrattle: get a copy of a random Beast in your deck. It costs (3) less (TOY_351e1)
            Rows(cards, () => new CardDef(new Power
            {
                DeathrattleTask = Cust((g, c, s, t) =>
                {
                    var pick = PickOne(g, c.DeckZone.Where(p => p.Card.IsRace(Race.BEAST)).ToList());
                    if (pick == null) return;
                    var copy = AddCardToHand(c, pick.Card);
                    if (copy != null) Enchant(g, "TOY_351e1", s, copy);
                })
            }), "TOY_351", "TOY_351t");
            cards.Add("TOY_351e1", CostsLess(3));
            // TOY_375 MINION 3/?/5 (Mage, Elemental): Miniaturize. Battlecry: freeze an enemy minion. Gain Armor equal to its Attack
            Rows(cards, () => new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    if (!(t is Minion m)) return;
                    int attack = m.AttackDamage;
                    m.IsFrozen = true;
                    c.Hero.GainArmor((IPlayable)s, attack);
                })
            }), "TOY_375", "TOY_375t");
            // TOY_380 MINION 3/?/6 (Priest, Dragon): Miniaturize. Taunt. Deathrattle: summon a 4/4 Whelp with Elusive (TOY_380t2)
            Rows(cards, () => new CardDef(new Power { DeathrattleTask = Cust((g, c, s, t) => Summon(g, c, s, "TOY_380t2")) }), "TOY_380", "TOY_380t");
            cards.Add("TOY_380t2", new CardDef());
            // TOY_513 MINION 4/4/4 (Shaman, Elemental): Miniaturize. Battlecry: give your hero +1 Attack and Windfury this turn (TOY_513e)
            Rows(cards, () => new CardDef(new Power { PowerTask = Cust((g, c, s, t) => TurnEffect(g, s, c.Hero, "TOY_513e")) }), "TOY_513", "TOY_513t");
            cards.Add("TOY_513e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.WINDFURY, EffectOperator.ADD, 1)) { IsOneTurnEffect = true } }));
            // TOY_521 MINION 4/5/? (Rogue, Pirate): Miniaturize. Battlecry: your next card this turn costs (2) less (TOY_521e)
            Rows(cards, () => new CardDef(new Power { PowerTask = Cust((g, c, s, t) => TurnEffect(g, s, c, "TOY_521e")) }), "TOY_521", "TOY_521t1");
            cards.Add("TOY_521e", NextCostsLess(2, p => true));
            // TOY_601 MINION 6/7/10 (Neutral, Mech): Miniaturize. At the end of your turn, summon a 6/7 Bot (TOY_601t2) that attacks a random enemy
            Rows(cards, () => new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((g, c, s, t) =>
                    {
                        var bot = Summon(g, c, s, "TOY_601t2");
                        if (bot != null) AttackRandomEnemy(g, c, bot, new TaskStack());
                    })
                }
            }), "TOY_601", "TOY_601t");
            cards.Add("TOY_601t2", new CardDef());
            // TOY_604 WEAPON 3/2/3 (Warlock?): Miniaturize. Deathrattle: trigger the Deathrattle of a random friendly Mech
            Rows(cards, () => new CardDef(new Power
            {
                DeathrattleTask = Cust((g, c, s, t) =>
                {
                    var pick = PickOne(g, c.BoardZone.Where(m => m.IsRace(Race.MECHANICAL) && m.HasDeathrattle).ToList());
                    if (pick != null) TriggerDeathrattleOf(g, pick);
                })
            }), "TOY_604", "TOY_604t");
            // TOY_652 MINION 6/?/5 (Demon Hunter, Demon): Miniaturize. Battlecry: Discover a Demon. Set its stats and Cost to this minion's (TOY_652e, TOY_652e2)
            var shopper = Follow("TOY_652", (g, c, s, chosen, d) =>
            {
                if (chosen == null) return;
                Enchant(g, "TOY_652e", s, chosen, d[0], d[1]);
                Enchant(g, "TOY_652e2", s, chosen, d[2]);
            });
            Rows(cards, () => new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) => DiscoverToHand(g, c, s,
                    Offer(g, PoolOf(s, CardType.MINION, CardClass.INVALID, x => x.IsRace(Race.DEMON))), shopper,
                    new[] { AttackOf(s), s is Minion m ? m.Health : 0, s.Card.Cost }))
            }), "TOY_652", "TOY_652t");
            cards.Add("TOY_652e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0), Effects.SetMaxHealth(0)) { UseScriptTag = true } }));
            cards.Add("TOY_652e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } }));
            // TOY_801 MINION 3/?/4 (Druid, Dragon): Miniaturize. Choose One - gain Spell Damage +1 (TOY_801b, TOY_801e); or draw a spell (TOY_801a)
            Rows(cards, () => new CardDef(), "TOY_801", "TOY_801t");
            cards.Add("TOY_801a", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => DrawWhere(g, c, p => p is Spell)) }));
            cards.Add("TOY_801b", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Enchant(g, "TOY_801e", s, s)) }));
            cards.Add("TOY_801e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)) }));
            // TOY_811 MINION 3/?/3 (Paladin, Beast): Miniaturize. Rush, Lifesteal, Divine Shield
            Rows(cards, () => new CardDef(), "TOY_811", "TOY_811t");
            // TOY_813 MINION 3/?/5 (Paladin, Legendary): Miniaturize. Taunt. Battlecry: set a minion's Attack and Health to this minion's (TOY_813e3)
            Rows(cards, () => new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET), new Power
            {
                PowerTask = Cust((g, c, s, t) => { if (t is Minion m && s is Minion me) Enchant(g, "TOY_813e3", s, m, me.AttackDamage, me.Health); })
            }), "TOY_813", "TOY_813t");
            cards.Add("TOY_813e3", new CardDef(new Power { Enchant = Enchants.Enchants.SetAttackHealthScriptTag }));
            // TOY_828 MINION 2/?/5 (Death Knight, Naga): Miniaturize. Taunt. Deathrattle: give Undead in your hand +2/+2 (TOY_828e4)
            Rows(cards, () => new CardDef(new Power
            {
                DeathrattleTask = Cust((g, c, s, t) =>
                    EnchantAll(g, "TOY_828e4", s, c.HandZone.Where(p => p is Minion && p.Card.IsRace(Race.UNDEAD))))
            }), "TOY_828", "TOY_828t");
            cards.Add("TOY_828e4", PlusPlus(2));
            // TOY_906 MINION 4/?/7 (Warrior, Mech, Legendary): Taunt. After this takes damage, get two random Minis
            cards.Add("TOY_906", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData != null && me.Game.CurrentEventData.EventNumber > 0),
                    SingleTask = Cust((g, c, s, t) =>
                    {
                        var minis = Cards.All.Where(x => x[(GameTag)3319] == 1 && x.Implemented && SabberStoneCore.CardSets.Client.WaveGate.Implemented(x)).ToArray();
                        for (int i = 0; i < 2; i++) AddRandomToHand(g, c, s, minis);
                    })
                }
            }));
            // TOY_915 MINION 4/?/4 (Warlock, Neutral): Miniaturize. Battlecry: give a friendly Demon +2 Attack and Immune this turn (TOY_915e)
            Rows(cards, () => new CardDef(DemonTarget(), new Power
            {
                PowerTask = Cust((g, c, s, t) => { if (t is Minion m && m.IsRace(Race.DEMON)) TurnEffect(g, s, m, "TOY_915e"); })
            }), "TOY_915", "TOY_915t");
            cards.Add("TOY_915e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Immune) { IsOneTurnEffect = true } }));
        }
    }
}
