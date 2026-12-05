using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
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
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H7: Invoke and the Galakrond family of Descent of Dragons (Actions/InvokeRules: the player's Invoke counter,
    /// the upgrade of the Galakrond hero card at two and four Invokes, Galakrond's Hero Power as the Invoke effect). Comments: id, type,
    /// cost, the effect. The Galakrond heroes' own rows (DRG_6x0, t2, t3) hold the Battlecry of their level; the Hero Powers are DRG_238p*.
    /// </summary>
    public static class Wave5H7InvokeCardsGen
    {
        private static readonly Dictionary<PlayReq, int> UndamagedTarget = Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_UNDAMAGED_TARGET);
        private static readonly Dictionary<PlayReq, int> EnemyTarget = Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_ENEMY_TARGET);

        private static void Invoke(Game g, Controller c, IEntity s) => InvokeRules.Invoke(g, c, s);
        private static ISimpleTask Inv => Cust((g, c, s, t) => Invoke(g, c, s));

        private static void Claw(Game g, Controller c, IEntity s) => Do(new WeaponTask("DRG_238ht"), g, c, s);

        private static void RandomDemons(Game g, Controller c, IEntity s, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var pool = PoolOf(s, CardType.MINION, CardClass.INVALID, card => card.IsRace(Race.DEMON));
                if (pool.Length == 0 || c.BoardZone.IsFull) return;
                Summon(g, c, s, PickOne(g, pool).Id);
            }
        }

        private static void DrawFree(Game g, Controller c, IEntity s, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var card = Generic.Draw(c);
                if (card != null && card.Zone == c.HandZone) Enchant(g, "DRG_610e", s, card);
            }
        }

        private static void DrawBuffed(Game g, Controller c, IEntity s, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var card = DrawWhere(g, c, p => p is Minion);
                if (card != null) Enchant(g, "DRG_650e", s, card);
            }
        }

        private static void DestroyRandomEnemies(Game g, Controller c, IEntity s, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var pick = PickOne(g, c.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                if (pick == null) return;
                DestroyCard(g, pick);
            }
        }

        /// <summary>The four Devastations of Kronx (Decimation, Reanimation, Domination, Annihilation).</summary>
        private static readonly Action<Game, Controller, IEntity>[] Devastations =
        {
            (g, c, s) => { Dmg(s, c.Opponent.Hero, 5, false); Heal(s, c.Hero, 5); },
            (g, c, s) => Summon(g, c, s, "DRG_099t2t"),
            (g, c, s) => { foreach (var m in c.BoardZone.Where(m => m != s && !Dead(m)).ToArray()) Enchant(g, "DRG_099t3e", s, m); },
            (g, c, s) => { foreach (var m in c.BoardZone.Concat(c.Opponent.BoardZone).Where(m => m != s && !Dead(m)).ToArray()) Dmg(s, m, 5, false); },
        };

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ----- Galakrond's Hero Powers and Invoke effects, one per Galakrond line
            Action<Game, Controller, IEntity> malice = (g, c, s) => { Summon(g, c, s, "DRG_238t12t2"); Summon(g, c, s, "DRG_238t12t2"); };
            Action<Game, Controller, IEntity> guile = (g, c, s) => Do(new AddLackeyTask(1), g, c, s);
            Action<Game, Controller, IEntity> fury = (g, c, s) => Summon(g, c, s, "DRG_238t14t3");
            Action<Game, Controller, IEntity> might = (g, c, s) => Enchant(g, "DRG_238t10e", s, c.Hero);
            Action<Game, Controller, IEntity> wit = (g, c, s) => AddRandomToHand(g, c, s, PoolOf(s, CardType.MINION, CardClass.PRIEST, card => true));
            InvokeRules.DeclareEffect("DRG_600", malice);
            InvokeRules.DeclareEffect("DRG_610", guile);
            InvokeRules.DeclareEffect("DRG_620", fury);
            InvokeRules.DeclareEffect("DRG_650", might);
            InvokeRules.DeclareEffect("DRG_660", wit);
            // DRG_238p (Warrior), p2 (Rogue), p3 (Warlock), p4 (Shaman), p5 (Priest): the Hero Powers (2 Mana)
            cards.Add("DRG_238p", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => might(g, c, s)) }));
            cards.Add("DRG_238p2", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => guile(g, c, s)) }));
            cards.Add("DRG_238p3", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => malice(g, c, s)) }));
            cards.Add("DRG_238p4", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => fury(g, c, s)) }));
            cards.Add("DRG_238p5", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => wit(g, c, s)) }));
            cards.Add("DRG_238t10e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true } }));
            cards.Add("DRG_238t12t2", new CardDef());   // Draconic Imp 1/1
            cards.Add("DRG_238t14t3", new CardDef());   // Windswept Elemental 2/1 Rush
            cards.Add("DRG_238ht", new CardDef());      // Dragon Claw 5/2

            // ----- the Galakrond heroes (Battlecry by level; t3 also equips the 5/2 Claw)
            // DRG_600 HERO 7 (Warlock): Battlecry: summon 1 / 2 / 4 random Demons (t3: and equip a Claw)
            cards.Add("DRG_600", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => RandomDemons(g, c, s, 1)) }));
            cards.Add("DRG_600t2", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => RandomDemons(g, c, s, 2)) }));
            cards.Add("DRG_600t3", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => { RandomDemons(g, c, s, 4); Claw(g, c, s); }) }));
            // DRG_610 HERO 7 (Rogue): Battlecry: draw 1 / 2 / 4 cards, they cost (0)
            cards.Add("DRG_610", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => DrawFree(g, c, s, 1)) }));
            cards.Add("DRG_610t2", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => DrawFree(g, c, s, 2)) }));
            cards.Add("DRG_610t3", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => { DrawFree(g, c, s, 4); Claw(g, c, s); }) }));
            cards.Add("DRG_610e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) }));
            // DRG_620 HERO 7 (Shaman): Battlecry: summon two 2/2 / 4/4 / 8/8 Storms with Rush
            cards.Add("DRG_620", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => { Summon(g, c, s, "DRG_620t4"); Summon(g, c, s, "DRG_620t4"); }) }));
            cards.Add("DRG_620t2", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => { Summon(g, c, s, "DRG_620t5"); Summon(g, c, s, "DRG_620t5"); }) }));
            cards.Add("DRG_620t3", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => { Summon(g, c, s, "DRG_620t6"); Summon(g, c, s, "DRG_620t6"); Claw(g, c, s); }) }));
            cards.Add("DRG_620t4", new CardDef());
            cards.Add("DRG_620t5", new CardDef());
            cards.Add("DRG_620t6", new CardDef());
            // DRG_650 HERO 7 (Warrior): Battlecry: draw 1 / 2 / 4 minions, give them +4/+4
            cards.Add("DRG_650", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => DrawBuffed(g, c, s, 1)) }));
            cards.Add("DRG_650t2", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => DrawBuffed(g, c, s, 2)) }));
            cards.Add("DRG_650t3", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => { DrawBuffed(g, c, s, 4); Claw(g, c, s); }) }));
            cards.Add("DRG_650e", PlusPlus(4));
            // DRG_660 HERO 7 (Priest): Battlecry: destroy 1 / 2 / 4 random enemy minions
            cards.Add("DRG_660", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => DestroyRandomEnemies(g, c, s, 1)) }));
            cards.Add("DRG_660t2", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => DestroyRandomEnemies(g, c, s, 2)) }));
            cards.Add("DRG_660t3", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => { DestroyRandomEnemies(g, c, s, 4); Claw(g, c, s); }) }));

            // ----- Kronx
            // DRG_099 MINION 6/6/6 (Neutral): Battlecry: draw Galakrond. If you're already Galakrond, unleash a Devastation
            cards.Add("DRG_099", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    bool already = InvokeRules.IsGalakrondHero(c);
                    string main = InvokeRules.MainLine(c);
                    var inDeck = c.DeckZone.Where(p => InvokeRules.IsGalakrond(p.Card)).ToList();
                    var pick = inDeck.FirstOrDefault(p => InvokeRules.Line(p.Card) == main) ?? inDeck.FirstOrDefault();
                    if (pick != null) Generic.Draw(c, pick);
                    if (already) Devastations[g.Random.Next(Devastations.Length)](g, c, s);
                })
            }));
            cards.Add("DRG_099t1", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Devastations[0](g, c, s)) }));
            cards.Add("DRG_099t2", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Devastations[1](g, c, s)) }));
            cards.Add("DRG_099t3", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Devastations[2](g, c, s)) }));
            cards.Add("DRG_099t4", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Devastations[3](g, c, s)) }));
            cards.Add("DRG_099t2t", new CardDef());     // Reanimated Dragon 8/8 Taunt
            cards.Add("DRG_099t3e", PlusPlus(2));

            // ----- the Invoke cards
            // DRG_019 MINION 3/3/3 (Warrior, Dragon): Rush. Battlecry: if you've Invoked twice, summon 2 copies of this
            cards.Add("DRG_019", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    if (!InvokeRules.InvokedTwice(c)) return;
                    Summon(g, c, s, "DRG_019");
                    Summon(g, c, s, "DRG_019");
                })
            }));
            // DRG_021 WEAPON 2/1/2 (Warrior): Battlecry: Invoke Galakrond
            cards.Add("DRG_021", new CardDef(new Power { PowerTask = Inv }));
            // DRG_027 MINION 4/3/3 (Rogue): Battlecry: if you've Invoked twice, add 3 Coins to your hand
            cards.Add("DRG_027", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    if (!InvokeRules.InvokedTwice(c)) return;
                    for (int i = 0; i < 3; i++) AddCardToHand(c, Cards.FromId("GAME_005"));
                })
            }));
            // DRG_030 SPELL 1 (Rogue): give a minion +1 Attack. Invoke Galakrond
            cards.Add("DRG_030", new CardDef(MinionTarget, new Power
            {
                InfoCardId = "DRG_030e",
                PowerTask = Cust((g, c, s, t) => { if (t is Minion m) Enchant(g, "DRG_030e", s, m); Invoke(g, c, s); })
            }));
            cards.Add("DRG_030e", Stats(1, 0));
            // DRG_050 MINION 2/4/4 (Neutral): Rush. Battlecry: Invoke Galakrond
            cards.Add("DRG_050", new CardDef(new Power { PowerTask = Inv }));
            // DRG_202 MINION 1/3/3 (Warlock): Battlecry: Invoke Galakrond. Gain +1 Attack for each other friendly minion
            cards.Add("DRG_202", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    Invoke(g, c, s);
                    int others = c.BoardZone.Count(m => m != s && !Dead(m));
                    if (others > 0 && s is Minion self) Enchant(g, "DRG_202e", s, self, others);
                })
            }));
            cards.Add("DRG_202e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true } }));
            // DRG_203 MINION 5/4/4 (Warlock): Battlecry: if you've Invoked twice, draw 3 cards
            cards.Add("DRG_203", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) => { if (InvokeRules.InvokedTwice(c)) for (int i = 0; i < 3; i++) Generic.Draw(c); })
            }));
            // DRG_217 SPELL 5 (Shaman): summon two 2/3 Spirit Wolves with Taunt. If you've Invoked twice, give them +3/+3
            cards.Add("DRG_217", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    bool twice = InvokeRules.InvokedTwice(c);
                    for (int i = 0; i < 2; i++)
                    {
                        var wolf = Summon(g, c, s, "DRG_217t");
                        if (twice && wolf != null) Enchant(g, "DRG_217e", s, wolf);
                    }
                })
            }));
            cards.Add("DRG_217e", PlusPlus(3));
            cards.Add("DRG_217t", new CardDef());       // Spirit Wolf 2/3 Taunt
            // DRG_218 MINION 3/5/5 (Shaman): Battlecry: Invoke Galakrond twice
            cards.Add("DRG_218", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => { Invoke(g, c, s); Invoke(g, c, s); }) }));
            // DRG_242 MINION 4/5/5 (Neutral, Taunt): Battlecry: Invoke Galakrond
            cards.Add("DRG_242", new CardDef(new Power { PowerTask = Inv }));
            // DRG_246 SPELL 5 (Priest): destroy a minion. Invoke Galakrond
            cards.Add("DRG_246", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((g, c, s, t) => { if (t is Minion m) DestroyCard(g, m); Invoke(g, c, s); })
            }));
            // DRG_247 SPELL 3 (Rogue): deal $3 damage to an undamaged character. Invoke Galakrond
            cards.Add("DRG_247", new CardDef(UndamagedTarget, new Power
            {
                PowerTask = Cust((g, c, s, t) => { if (t is ICharacter ch) Dmg(s, ch, 3); Invoke(g, c, s); })
            }));
            // DRG_248 SPELL 1 (Shaman): freeze an enemy. Invoke Galakrond
            cards.Add("DRG_248", new CardDef(EnemyTarget, new Power
            {
                PowerTask = Cust((g, c, s, t) => { if (t != null) Do(new SetGameTagTask(GameTag.FROZEN, 1, EntityType.TARGET), g, c, s, t); Invoke(g, c, s); })
            }));
            // DRG_249 SPELL 3 (Warrior): Invoke Galakrond. Deal $1 damage to all minions
            cards.Add("DRG_249", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    Invoke(g, c, s);
                    foreach (var m in c.BoardZone.Concat(c.Opponent.BoardZone).Where(m => !Dead(m)).ToArray()) Dmg(s, m, 1);
                })
            }));
            // DRG_250 SPELL 3 (Warlock): Invoke Galakrond. Give your minions +1 Attack
            cards.Add("DRG_250", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) => { Invoke(g, c, s); EnchantAll(g, "DRG_250e", s, c.BoardZone.Where(m => !Dead(m)).ToArray()); })
            }));
            cards.Add("DRG_250e", Stats(1, 0));
            // DRG_300 MINION 4/3/4 (Priest, Dragon): Battlecry: if you've Invoked twice, reduce the Cost of the cards in your hand by (1)
            cards.Add("DRG_300", new CardDef(new Power
            {
                PowerTask = Cust((g, c, s, t) =>
                {
                    if (!InvokeRules.InvokedTwice(c)) return;
                    foreach (var card in c.HandZone.ToArray()) Enchant(g, "DRG_300e", s, card);
                })
            }));
            cards.Add("DRG_300e", CostsLess(1));
            // DRG_303 MINION 1/1/2 (Priest): Battlecry: Invoke Galakrond
            cards.Add("DRG_303", new CardDef(new Power { PowerTask = Inv }));
        }
    }
}
