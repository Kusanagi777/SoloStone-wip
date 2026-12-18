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
using static SabberStoneCore.Actions.QuestlineRules;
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
    /// Cards wave 5, batch H7: the Sidequests of Descent of Dragons and the Questlines of United in Stormwind (Actions/QuestlineRules).
    /// A quest is a spell in the quest zone whose trigger counts its condition (QuestRules.Advance) and whose Configure declares the reward
    /// effect (and, for a Questline stage, the next stage and the final reward card). The playing of the quest itself never counts.
    /// Comments: id, type, cost, the condition and the reward.
    /// </summary>
    public static class Wave5H7QuestCardsGen
    {
        private static readonly Dictionary<PlayReq, int> UnusedReq = Req(PlayReq.REQ_TARGET_IF_AVAILABLE);

        /// <summary>A quest trigger: the event's entity must not be the quest itself; <paramref name="when"/> filters the entity, the
        /// action counts (Advance) or keeps the memory.</summary>
        private static Trigger Watch(TriggerType type, Func<IPlayable, bool> when, Action<Spell, IPlayable> action, TriggerSource from = TriggerSource.FRIENDLY) =>
            new Trigger(type)
            {
                TriggerSource = from,
                Condition = when == null ? null : new SelfCondition(p => when(p)),
                SingleTask = new CustomTask((g, c, s, t, stack) =>
                {
                    if (!(s is Spell quest)) return;
                    var ev = t;
                    if (ev != null && ev.Id == quest.Id) return;
                    action(quest, ev);
                })
            };

        private static void Count(Spell quest, IPlayable ev) => QuestRules.Advance(quest);

        /// <summary>The Mana paid for the play of the card (the history fact of the play).</summary>
        private static int Paid(Game g, IPlayable card) =>
            g.HistoryFacts.Query.Plays().LastOrDefault(f => f.EntityId == card.Id)?.PaidCost ?? Math.Max(0, card.Cost);

        private static CardDef Quest(Trigger trigger, Action<Spell> reward, string next = null, string final = null, bool attackGain = false) =>
            new CardDef(new Power { Trigger = trigger }) { Configure = card => { card.Implemented = true; Declare(reward, next, final, attackGain)(card); } };

        private static CardDef QuestNoTrigger(Action<Spell> reward, Action<Card> more, string next = null, string final = null) =>
            new CardDef(new Power()) { Configure = card => { card.Implemented = true; Declare(reward, next, final)(card); more(card); } };

        private static Controller Owner(Spell q) => q.Controller;

        private static bool IsPirate(IPlayable p) => p is Minion m && m.Card.IsRace(Race.PIRATE);
        private static bool IsMinionCard(IPlayable p) => p is Minion;

        private static void EnchantFriendlyMinions(Spell q, string enchantment) =>
            EnchantAll(q.Game, enchantment, q, q.Controller.BoardZone.Where(m => !Dead(m)).ToArray());

        private static void Summons(Spell q, string id, int n)
        {
            for (int i = 0; i < n; i++) Summon(q.Game, q.Controller, q, id);
        }

        private static void DrawSpells(Spell q, int n)
        {
            for (int i = 0; i < n; i++) DrawWhere(q.Game, q.Controller, p => p is Spell);
        }

        /// <summary>Memory3..Memory8: the most cards a draw stage counts. 5 in 37.0; Gain Momentum counts 6 since 37.0.2 (RetailBalance).</summary>
        private const int DrawSlots = 6;

        /// <summary>The cards the stage saw drawn this turn (Memory3.. hold their entity ids), still in the hand.</summary>
        private static IEnumerable<IPlayable> DrawnThisTurn(Spell q)
        {
            for (int i = 0; i < DrawSlots; i++)
            {
                int id = q[(GameTag)((int)Memory3 + i)];
                if (id != 0 && q.Game.IdEntityDic.TryGetValue(id, out var e) && e is IPlayable p && p.Zone == q.Controller.HandZone) yield return p;
            }
        }

        private static CardDef DrawStage(string enchantment, string next, string final) => Quest(
            Watch(TriggerType.DRAW, null, (q, ev) =>
            {
                if (ev == null) return;
                if (q[Memory1] != q.Game.Turn)
                {
                    q[Memory1] = q.Game.Turn; q[Memory2] = 0; q.QuestProgress = 0;
                    for (int i = 0; i < DrawSlots; i++) q[(GameTag)((int)Memory3 + i)] = 0;
                }
                int slot = q[Memory2];
                if (slot < DrawSlots) q[(GameTag)((int)Memory3 + slot)] = ev.Id;
                q[Memory2] = slot + 1;
                QuestRules.Advance(q);
            }),
            q => { if (enchantment != null) foreach (var card in DrawnThisTurn(q).ToArray()) Enchant(q.Game, enchantment, q, card); },
            next, final);

        /// <summary>A stage that counts cards played of different costs (the cost bits of the stage's memory).</summary>
        private static CardDef CostBitsStage(Func<int, int> bitOfCost, Action<Spell> reward, string next, string final) => Quest(
            Watch(TriggerType.AFTER_PLAY_CARD, null, (q, ev) =>
            {
                if (ev == null) return;
                int bit = bitOfCost(Paid(q.Game, ev));
                if (bit == 0 || (q[Memory1] & bit) != 0) return;
                q[Memory1] |= bit;
                QuestRules.Advance(q);
            }), reward, next, final);

        /// <summary>A stage that counts spells of different schools (Fire 1, Frost 2, Arcane 4).</summary>
        private static CardDef SchoolStage(Action<Spell> reward, string next, string final) => Quest(
            Watch(TriggerType.AFTER_CAST, null, (q, ev) =>
            {
                if (ev == null) return;
                int bit = IsFireCard(ev.Card) ? 1 : IsFrost(ev.Card) ? 2 : IsSchool(ev.Card, 1) ? 4 : 0;
                if (bit == 0 || (q[Memory1] & bit) != 0) return;
                q[Memory1] |= bit;
                QuestRules.Advance(q);
            }), reward, next, final);

        /// <summary>A stage that counts Overload cards played.</summary>
        private static CardDef OverloadStage(Action<Spell> reward, string next, string final) => Quest(
            Watch(TriggerType.AFTER_PLAY_CARD, p => p.Card.HasOverload, Count), reward, next, final);

        private static CardDef PirateStage(Action<Spell> reward, string next, string final) => Quest(
            Watch(TriggerType.AFTER_PLAY_MINION, IsPirate, Count), reward, next, final);

        private static CardDef Si7Stage(Action<Spell> reward, string next, string final) => Quest(
            Watch(TriggerType.AFTER_PLAY_CARD, p => IsSi7(p.Card), Count), reward, next, final);

        /// <summary>A stage that counts the damage the hero takes on its owner's turn (damage listener on the quest).</summary>
        private static CardDef HeroDamageStage(Action<Spell> reward, string next, string final) => QuestNoTrigger(reward, card =>
            QuestRules.RegisterDamageListener(card.AssetId, (listener, fact) =>
                fact.TargetControllerId == listener.Controller.Id && fact.TargetId == listener.Controller.Hero.Id
                    && fact.TurnControllerId == listener.Controller.Id && fact.Amount > 0
                    ? new CustomTask((g, c, s, t, stack) => QuestRules.Advance((Spell)s, fact.Amount)) : null), next, final);

        private static void LifestealHit(Spell q, int amount)
        {
            var c = q.Controller;
            int dealt = SpellDamageRules.Amount(q, amount);
            Dmg(q, c.Opponent.Hero, amount);
            Heal(q, c.Hero, dealt);
        }

        private static void GrantEffect(Controller c, IEntity source, string enchantment) =>
            QuestRules.AddPlayerEffect(c, (IPlayable)source, enchantment);

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ======================= Sidequests (Descent of Dragons) =======================
            // DRG_008 SPELL 1 (Paladin): Sidequest: summon 5 minions. Reward: give your minions +1/+1
            cards.Add("DRG_008", Quest(Watch(TriggerType.AFTER_SUMMON, IsMinionCard, Count), q => EnchantFriendlyMinions(q, "DRG_008e")));
            cards.Add("DRG_008e", PlusPlus(1));
            // DRG_051 SPELL 1 (Druid): Sidequest: spend 10 Mana on minions. Reward: summon a minion from your deck
            cards.Add("DRG_051", Quest(Watch(TriggerType.AFTER_PLAY_MINION, null, (q, ev) =>
            {
                int paid = ev == null ? 0 : Paid(q.Game, ev);
                if (paid > 0) QuestRules.Advance(q, paid);
            }), q => SummonFromDeck(q.Game, q.Controller, q, PickOne(q.Game, DeckMinions(q.Controller)), SummonSide.SPELL)));
            // DRG_251 SPELL 1 (Hunter): Sidequest: summon 3 Rush minions. Reward: summon a 4/4 Gryphon with Rush
            cards.Add("DRG_251", Quest(Watch(TriggerType.AFTER_SUMMON, p => p is Minion m && m.IsRush, Count), q => Summons(q, "DRG_251t", 1)));
            cards.Add("DRG_251t", new CardDef());
            // DRG_255 SPELL 1 (Hunter): Sidequest: use your Hero Power three times. Reward: summon three Leper Gnomes
            cards.Add("DRG_255", Quest(Watch(TriggerType.INSPIRE, null, (q, ev) => QuestRules.Advance(q)), q => Summons(q, "DRG_255t2", 3)));
            cards.Add("DRG_255t2", new CardDef(new Power { DeathrattleTask = new DamageTask(2, EntityType.OP_HERO) }));
            // DRG_258 SPELL 2 (Paladin): Sidequest: take no damage for a turn (the opponent's). Reward: summon a 3/6 minion with Taunt
            cards.Add("DRG_258", Quest(new Trigger(TriggerType.TURN_START)
            {
                TriggerSource = TriggerSource.FRIENDLY,
                SingleTask = new CustomTask((g, c, s, t, stack) =>
                {
                    if (!(s is Spell q)) return;
                    int hero = c.Hero.Id;
                    bool hurt = g.HistoryFacts.Query.Damage().Any(f => f.VictimId == hero && f.Turn == g.Turn - 1 && f.Amount > 0);
                    if (!hurt) QuestRules.Advance(q);
                })
            }, q => Summons(q, "DRG_258t", 1)));
            cards.Add("DRG_258t", new CardDef());
            // DRG_317 SPELL 1 (Druid): Sidequest: attack twice with your hero. Reward: add 3 Claws to your hand
            cards.Add("DRG_317", Quest(Watch(TriggerType.AFTER_ATTACK, p => p is Hero, Count), q =>
            {
                for (int i = 0; i < 3; i++) AddCardToHand(q.Controller, Cards.FromId("CS2_005"));
            }));
            // DRG_323 SPELL 1 (Mage): Sidequest: spend 8 Mana on spells. Reward: summon a 6/6 Dragon
            cards.Add("DRG_323", Quest(Watch(TriggerType.AFTER_CAST, null, (q, ev) =>
            {
                int paid = ev == null ? 0 : Paid(q.Game, ev);
                if (paid > 0) QuestRules.Advance(q, paid);
            }), q => Summons(q, "DRG_323t", 1)));
            cards.Add("DRG_323t", new CardDef());
            // DRG_324 SPELL 1 (Mage): Sidequest: play an Elemental 2 turns in a row. Reward: draw 3 spells from your deck
            cards.Add("DRG_324", Quest(Watch(TriggerType.AFTER_PLAY_MINION, p => p is Minion m && m.Card.IsRace(Race.ELEMENTAL), (q, ev) =>
            {
                int turn = q.Game.Turn;
                int last = q[Memory1];
                if (last == turn) return;
                q[Memory1] = turn;
                if (last != turn - 2) q.QuestProgress = 0;
                QuestRules.Advance(q);
            }), q => DrawSpells(q, 3)));

            // ======================= Questlines (United in Stormwind) =======================
            // SW_028 Raid the Docks (Warrior): play 3 Pirates -> draw a weapon; Create a Distraction: 3 Pirates -> 2 damage to a random enemy twice;
            // Secure the Supplies: 3 Pirates -> Cap'n Rokara
            cards.Add("SW_028", PirateStage(q => DrawWhere(q.Game, q.Controller, p => p is Weapon), "SW_028t", null));
            cards.Add("SW_028t", PirateStage(q => { DamageRandomEnemy(q.Game, q.Controller, q, 2, true); DamageRandomEnemy(q.Game, q.Controller, q, 2, true); }, "SW_028t2", null));
            cards.Add("SW_028t2", PirateStage(q => { }, null, "SW_028t5"));
            // SW_028t5 MINION 5 7/7 (Warrior, Pirate, Legendary): Battlecry: summon The Juggernaut
            cards.Add("SW_028t5", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Summon(g, c, s, "SW_028t6")) }));
            // SW_028t6 MINION 5 (Warrior, Untouchable): Start of Your Turn: summon a Pirate, equip a Warrior weapon, fire two cannons for 2 damage
            cards.Add("SW_028t6", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, stack) =>
                    {
                        var pirates = PoolOf(s, CardType.MINION, CardClass.INVALID, card => card.IsRace(Race.PIRATE));
                        if (pirates.Length > 0 && !c.BoardZone.IsFull) Summon(g, c, s, PickOne(g, pirates).Id);
                        var weapons = PoolOf(s, CardType.WEAPON, CardClass.WARRIOR, card => true);
                        if (weapons.Length > 0) Do(new WeaponTask(PickOne(g, weapons).Id), g, c, s);
                        DamageRandomEnemy(g, c, s, 2);
                        DamageRandomEnemy(g, c, s, 2);
                    })
                }
            }));

            // SW_031 Command the Elements (Shaman): play 3 Overload cards -> unlock Overloaded Mana Crystals; Stir the Stones: 3 -> summon a 3/3 Elemental
            // with Taunt; Tame the Flames: 2 -> Stormcaller Bru'kan
            cards.Add("SW_031", OverloadStage(q => { q.Controller.OverloadLocked = 0; q.Controller.OverloadOwed = 0; }, "SW_031t", null));
            cards.Add("SW_031t", OverloadStage(q => Summons(q, "SW_031t8", 1), "SW_031t2", null));
            cards.Add("SW_031t2", OverloadStage(q => { }, null, "SW_031t7"));
            cards.Add("SW_031t8", new CardDef());   // Living Earth 3/3 Taunt Elemental
            // SW_031t7 MINION 5 7/7 (Shaman, Legendary): Battlecry: for the rest of the game, your spells cast twice
            cards.Add("SW_031t7", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => RepeatRules.GrantPermanent(c, (IPlayable)s, "SW_031t7e")) }));
            cards.Add("SW_031t7e", Plain());

            // SW_039 Final Showdown (Demon Hunter): draw 4 cards in one turn -> reduce the Cost of the cards drawn by (1); Gain Momentum: draw 5 ->
            // by (2); Close the Portal: draw 5 -> Demonslayer Kurtrus. Since 37.0.2: draw 5, 6 and 6 (QUEST_PROGRESS_TOTAL, RetailBalance).
            cards.Add("SW_039", DrawStage("SW_039te", "SW_039t", null));
            cards.Add("SW_039t", DrawStage("SW_039t2e", "SW_039t3", null));
            cards.Add("SW_039t3", DrawStage(null, null, "SW_039t3_t"));
            cards.Add("SW_039te", CostsLess(1));
            cards.Add("SW_039t2e", CostsLess(2));
            // SW_039t3_t MINION 5 7/7 (Demon Hunter, Legendary): Battlecry: for the rest of the game, cards you draw cost (2) less
            cards.Add("SW_039t3_t", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => GrantEffect(c, s, "SW_039t3_te")) }));
            cards.Add("SW_039t3_te", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(2)),
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    OwnerCondition = new SelfCondition(me => me is Enchantment e && e.Target is Controller),
                    SingleTask = new CustomTask((g, c, s, t, stack) =>
                    {
                        var drawn = t;
                        if (drawn != null && drawn.Zone == c.HandZone) Generic.AddEnchantmentBlock(g, Cards.FromId("SW_039t3_te"), (IPlayable)s, drawn);
                    })
                }
            }));

            // SW_052 Find the Imposter (Rogue): play 2 SI:7 cards -> add a Spy Gizmo (a random one); Learn the Truth: 2 -> a Spy Gizmo; Marked a Traitor: 2 -> Spymaster Scabbs
            Action<Spell> gizmo = q => AddRandomToHand(q.Game, q.Controller, q, new[] { "SW_052t4", "SW_052t5", "SW_052t6", "SW_052t7" }.Select(Cards.FromId).ToArray());
            cards.Add("SW_052", Si7Stage(gizmo, "SW_052t", null));
            cards.Add("SW_052t", Si7Stage(gizmo, "SW_052t2", null));
            cards.Add("SW_052t2", Si7Stage(q => { }, null, "SW_052t3"));
            // SW_052t3 MINION 5 7/7 (Rogue, Legendary): Battlecry: add one of each Spy Gizmo to your hand
            cards.Add("SW_052t3", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) => { foreach (var id in new[] { "SW_052t4", "SW_052t5", "SW_052t6", "SW_052t7" }) AddCardToHand(c, Cards.FromId(id)); })
            }));
            // SW_052t4 SPELL 1 (Rogue): return an enemy minion to its owner's hand; they can't play it next turn
            cards.Add("SW_052t4", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    if (!(t is Minion m)) return;
                    var owner = m.Controller;
                    Do(new ReturnHandTask(EntityType.TARGET), g, c, s, t);
                    var back = owner.HandZone.LastOrDefault();
                    if (back != null && back.Card.IsSameCardAs(m.Card)) PlayLockRules.LockHand(back, (IPlayable)s, "SW_052t4e", g.CurrentPlayer == back.Controller ? 2 : 1);
                })
            }));
            cards.Add("SW_052t4e", new CardDef(new Power { Trigger = PlayLockRules.Expiry() }));
            // SW_052t5 MINION 1 3/2 (Rogue, Mech): Battlecry: look at 3 cards in your opponent's deck, put one on top
            cards.Add("SW_052t5", new CardDef(new Power
            {
                PowerTask = new DecisionBattlecryTask("wave5/SW_052t5/v1", new DiscoverThenContinueTask(DiscoverEntitySource.EnemyDeck, DiscoverEntityAction.PutOnTop))
            }));
            // SW_052t6 SPELL 1 (Rogue): give a minion +2 Attack and Stealth
            cards.Add("SW_052t6", new CardDef(MinionTarget, new Power { PowerTask = Cust((g, c, s, t) => { if (t is Minion m) Enchant(g, "SW_052t6e", s, m); }) }));
            cards.Add("SW_052t6e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.StealthEff) }));
            // SW_052t7 WEAPON 1 3/2 (Rogue): Deathrattle: throw this at a random enemy minion
            cards.Add("SW_052t7", new CardDef(new Power
            {
                DeathrattleTask = Cust((g, c, s, t) =>
                {
                    var pick = PickOne(g, c.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                    if (pick != null) Dmg(s, pick, s is Weapon w ? w.AttackDamage : 3, false);
                })
            }));

            // SW_091 The Demon Seed (Warlock): take 12 damage on your turns -> Lifesteal, $3 damage to the enemy hero; Establish the Link: same;
            // Complete the Ritual: 12 -> Blightborn Tamsin
            cards.Add("SW_091", HeroDamageStage(q => LifestealHit(q, 3), "SW_091t", null));
            cards.Add("SW_091t", HeroDamageStage(q => LifestealHit(q, 3), "SW_091t3", null));
            cards.Add("SW_091t3", HeroDamageStage(q => { }, null, "SW_091t4"));
            // SW_091t4 MINION 5 7/7 (Warlock, Legendary): Battlecry: for the rest of the game, damage you take on your turn damages your opponent instead
            cards.Add("SW_091t4", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => GrantEffect(c, s, "SW_091t5")) }));
            cards.Add("SW_091t5", Plain());

            // SW_313 Rise to the Occasion (Paladin): play 3 different 1-Cost cards -> equip a 1/4 Light's Justice; Pave the Way: 3 -> your Hero Power
            // costs (1) less; Avenge the Fallen: 3 -> Lightborn Cariel
            Action<Spell, IPlayable> differentOneCost = (q, ev) =>
            {
                if (ev == null || Paid(q.Game, ev) != 1) return;
                int dbf = ev.Card.AssetId;
                if (q[Memory1] == dbf || q[Memory2] == dbf || q[Memory3] == dbf) return;
                if (q[Memory1] == 0) q[Memory1] = dbf; else if (q[Memory2] == 0) q[Memory2] = dbf; else q[Memory3] = dbf;
                QuestRules.Advance(q);
            };
            cards.Add("SW_313", Quest(Watch(TriggerType.AFTER_PLAY_CARD, null, differentOneCost), q => Do(new WeaponTask("CS2_091"), q.Game, q.Controller, q), "SW_313t", null));
            cards.Add("SW_313t", Quest(Watch(TriggerType.AFTER_PLAY_CARD, null, differentOneCost), q => Enchant(q.Game, "SW_313e1", q, q.Controller.Hero.HeroPower), "SW_313t2", null));
            cards.Add("SW_313t2", Quest(Watch(TriggerType.AFTER_PLAY_CARD, null, differentOneCost), q => { }, null, "SW_313t4"));
            cards.Add("SW_313e1", CostsLess(1));
            // SW_313t4 MINION 5 7/7 (Paladin, Legendary): Battlecry: for the rest of the game, your Silver Hand Recruits have +2/+2
            cards.Add("SW_313t4", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    GrantEffect(c, s, "SW_313t4e");
                    foreach (var recruit in c.BoardZone.Concat(c.HandZone.OfType<IPlayable>().Select(h => h)).Where(IsRecruit).ToArray())
                        Enchant(g, "SW_313t4ee", s, recruit);
                })
            }));
            cards.Add("SW_313t4e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsRecruit),
                    SingleTask = new CustomTask((g, c, s, t, stack) =>
                    {
                        var recruit = t;
                        if (recruit != null) Enchant(g, "SW_313t4ee", s, recruit);
                    })
                }
            }));
            cards.Add("SW_313t4ee", PlusPlus(2));

            // SW_428 Lost in the Park (Druid): gain 4 Attack with your hero -> gain 5 Armor; Defend the Squirrels: 5 -> 5 Armor and draw a card;
            // Feral Friendsy: 6 -> Guff the Tough
            cards.Add("SW_428", Quest(null, q => Do(new ArmorTask(5), q.Game, q.Controller, q), "SW_428t", null, attackGain: true));
            cards.Add("SW_428t", Quest(null, q => { Do(new ArmorTask(5), q.Game, q.Controller, q); Generic.Draw(q.Controller); }, "SW_428t2", null, attackGain: true));
            cards.Add("SW_428t2", Quest(null, q => { }, null, "SW_428t4", attackGain: true));
            // SW_428t4 MINION 5 8/8 (Druid, Beast, Taunt, Legendary): Battlecry: give your hero +8 Attack this turn. Gain 8 Armor
            cards.Add("SW_428t4", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) => { Enchant(g, "SW_428t4e", s, c.Hero); Do(new ArmorTask(8), g, c, s); })
            }));
            cards.Add("SW_428t4e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(8)) { IsOneTurnEffect = true } }));

            // SW_433 Seek Guidance (Priest): play a 2, 3 and 4-Cost card -> Discover a card from your deck; Discover the Void Shard: a 5 and a 6-Cost
            // card -> Discover a card from your deck; Illuminate the Void: a 7 and an 8-Cost card -> Xyrella, the Sanctified
            var discoverDeck = DiscoverFromDeck(p => true, (g, c, s, chosen) => DrawChosen(c, chosen));
            Func<int, int> costs234 = c => c == 2 ? 1 : c == 3 ? 2 : c == 4 ? 4 : 0;
            Func<int, int> costs56 = c => c == 5 ? 1 : c == 6 ? 2 : 0;
            Func<int, int> costs78 = c => c == 7 ? 1 : c == 8 ? 2 : 0;
            Action<Spell> discoverFromDeck = q => Do(discoverDeck, q.Game, q.Controller, q);
            cards.Add("SW_433", CostBitsStage(costs234, discoverFromDeck, "SW_433t", null));
            cards.Add("SW_433t", CostBitsStage(costs56, discoverFromDeck, "SW_433t2", null));
            cards.Add("SW_433t2", CostBitsStage(costs78, q => { }, null, "SW_433t3"));
            // SW_433t3 MINION 5 7/7 (Priest, Taunt, Legendary): Battlecry: shuffle the Purified Shard into your deck
            cards.Add("SW_433t3", new CardDef(new Power { PowerTask = new AddCardTo("SW_433t3a", EntityType.DECK) }));
            // SW_433t3a SPELL 10 (Priest, Legendary): destroy the enemy hero
            cards.Add("SW_433t3a", new CardDef(new Power { PowerTask = new DestroyTask(EntityType.OP_HERO) }));

            // SW_450 Sorcerer's Gambit (Mage): cast a Fire, Frost and Arcane spell -> draw a spell; Stall for Time: same -> Discover a spell;
            // Reach the Portal Room: same -> Arcanist Dawngrasp
            cards.Add("SW_450", SchoolStage(q => DrawSpells(q, 1), "SW_450t", null));
            cards.Add("SW_450t", SchoolStage(q => DiscoverToHand(q.Game, q.Controller, q, Offer(q.Game, HeroPool(q, q.Controller, CardType.SPELL, x => true))), "SW_450t2", null));
            cards.Add("SW_450t2", SchoolStage(q => { }, null, "SW_450t4"));
            // SW_450t4 MINION 5 7/7 (Mage, Legendary): Battlecry: for the rest of the game, you have Spell Damage +3
            cards.Add("SW_450t4", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) => { GrantEffect(c, s, "SW_450t4e"); c[GameTag.SPELLPOWER] = c[GameTag.SPELLPOWER] + 3; })
            }));
            cards.Add("SW_450t4e", Plain());
        }

        private static bool IsRecruit(IPlayable p) => p != null && p.Card.Id == "CS2_101t";
    }
}
