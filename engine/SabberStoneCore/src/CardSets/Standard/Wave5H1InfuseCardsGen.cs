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
using static SabberStoneCore.CardSets.Standard.Wave4M7PathCardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H1: the Infuse cards (Actions/InfuseRules). Each card is declared with its Infused form (<see cref="Inf"/>:
    /// the "t" row, a card of its own with its own script) and the Infuse number of its row; the Infused form of a card that Infuses
    /// again (Huntsman Altimor, Sire Denathrius) declares its next form too.
    /// </summary>
    public static class Wave5H1InfuseCardsGen
    {
        private static IEnumerable<Card> DiedWhere(Game game, Controller controller, Func<Card, bool> where) =>
            DiedThisGame(game, controller).Where(where);

        /// <summary>Summons up to <paramref name="count"/> different friendly minions that died this game (picked at random, a minion that died twice is two).</summary>
        private static List<Minion> SummonDied(Game game, Controller controller, IEntity source, int count, Func<Card, bool> where)
        {
            var pool = DiedWhere(game, controller, where).ToList();
            var summoned = new List<Minion>();
            while (summoned.Count < count && pool.Count > 0 && !controller.BoardZone.IsFull)
            {
                var pick = PickOne(game, pool);
                pool.Remove(pick);
                var minion = Summon(game, controller, source, pick.Id);
                if (minion != null) summoned.Add(minion);
            }
            return summoned;
        }

        private static void SummonTotems(Game game, Controller controller, IEntity source, int count)
        {
            for (int i = 0; i < count; i++)
            {
                game.OnRandomHappened(true);
                Summon(game, controller, source, Cards.BasicTotems[game.Random.Next(Cards.BasicTotems.Count)].Id);
            }
        }

        private static CardDef Shadehound() => new CardDef(new Power
        {
            Trigger = new Trigger(TriggerType.ATTACK)
            {
                TriggerSource = TriggerSource.SELF,
                SingleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var beast in controller.BoardZone.Where(m => m != source && m.IsRace(Race.BEAST)).ToArray())
                        Enchant(game, "MAW_009e", source, beast);
                })
            }
        });

        private static CardDef Battlecry(PlayReq[] reqs, Action<Game, Controller, IEntity, IPlayable> body) =>
            new CardDef(Req(reqs), new Power { PowerTask = Cust(body) });

        private static readonly PlayReq[] EnemyMinionOptional = { PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET };
        private static readonly PlayReq[] AnyOptional = { PlayReq.REQ_TARGET_IF_AVAILABLE };

        private static void Devour(Game game, Controller controller, IEntity source, IEnumerable<Minion> eaten)
        {
            var list = eaten.Where(m => m != null && !Dead(m)).ToList();
            int attack = list.Sum(m => Math.Max(0, m.AttackDamage)), health = list.Sum(m => Math.Max(0, m.Health));
            foreach (var m in list) m.Destroy();
            if (list.Count > 0) Enchant(game, "REV_017e", source, source, attack, health);
        }

        private static IEnumerable<Minion> WithNeighbours(Minion m) => Neighbours(m).Append(m);

        private static void Gargons(Game game, Controller controller, IEntity source, int count)
        {
            var pool = new List<string> { "REV_353t3", "REV_353t4", "REV_353t5" };
            for (int i = 0; i < count && pool.Count > 0; i++)
            {
                var pick = PickOne(game, pool);
                pool.Remove(pick);
                Summon(game, controller, source, pick);
            }
        }

        private static void Disguise(Game game, Controller controller, IEntity source, Minion m)
        {
            if (m == null || Dead(m) || m.Zone != controller.BoardZone) return;
            var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == m.Cost + 2));
            if (pick != null) Generic.TransformBlock.Invoke(controller, pick, m);
        }

        private static CardDef Fangs(bool infused) => new CardDef(new Power
        {
            PowerTask = Cust((game, controller, source, target) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    var bat = Summon(game, controller, source, "REV_350t");
                    if (bat != null && infused) Enchant(game, "REV_350e", source, bat);
                }
            })
        });

        private static CardDef Biggun(bool infused) => new CardDef(new Power
        {
            PowerTask = Cust((game, controller, source, target) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    var recruit = Summon(game, controller, source, "CS2_101t");
                    if (recruit == null || !infused) continue;
                    Enchant(game, "REV_958e", source, recruit);
                    recruit[GameTag.DIVINE_SHIELD] = 1;
                }
            })
        });

        private static CardDef Rafaam(bool infused) => new CardDef(new Power
        {
            PowerTask = Cust((game, controller, source, target) =>
            {
                SummonDied(game, controller, source, 4, c => c[ImpMark] == 1);
                if (!infused) return;
                foreach (var imp in Imps(controller)) Enchant(game, "REV_835e", source, imp);
            })
        });
        private const GameTag ImpMark = (GameTag)1965;

        private static CardDef Axe(bool infused) => new CardDef(new Power
        {
            Trigger = new Trigger(TriggerType.AFTER_ATTACK)
            {
                TriggerSource = TriggerSource.HERO,
                SingleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.Where(m => m.Damage > 0).ToArray()) Enchant(game, infused ? "REV_933e2" : "REV_933e", source, m);
                })
            }
        });

        private static CardDef PartyTotem(int count) => new CardDef(new Power
        {
            Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = Cust((game, controller, source, target) => SummonTotems(game, controller, source, count)) }
        });

        private static CardDef Denathrius() => new CardDef(new Power
        {
            PowerTask = Cust((game, controller, source, target) => SplitDamage(game, controller, source, Math.Max(0, ((IPlayable)source)[GameTag.TAG_SCRIPT_DATA_NUM_2])))
        });

        private static readonly string[] Relics = { "REV_508", "REV_834", "REV_943" };

        private static void CastAllRelics(Game game, Controller controller)
        {
            foreach (string id in Relics)
            {
                if (game.State == State.COMPLETE) return;
                var spell = (Spell)Entity.FromCard(controller, Cards.FromId(id));
                game.TaskQueue.StartEvent();
                Generic.CastSpell.Invoke(controller, game, spell, null, 0);
                game.DeathProcessingAndAuraUpdate();
                game.TaskQueue.EndEvent();
            }
        }

        private static CardDef Stitched() => new CardDef(new Power
        {
            PowerTask = Cust((game, controller, source, target) => { if (Thirsty(source)) Enchant(game, "NX2_005e2", source, source); }),
            ComboTask = Cust((game, controller, source, target) =>
            {
                Enchant(game, "NX2_005e", source, source);
                if (Thirsty(source)) Enchant(game, "NX2_005e2", source, source);
            })
        }) { Configure = ManaPowered };

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // MAW_003 SPELL 1 (Shaman): choose a basic Totem and summon it. Infuse (3 Totems): summon all 4 instead (MAW_003t)
            cards.Add("MAW_003", Inf(new CardDef(new Power { PowerTask = new DiscoverTask(DiscoverType.BASIC_TOTEM, 4) }), "MAW_003t", 3));
            cards.Add("MAW_003t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var totem in Cards.BasicTotems.ToArray()) Summon(game, controller, source, totem.Id);
                })
            }));
            // MAW_009 MINION 5/6/5 (Hunter, Beast): whenever this attacks, give your other Beasts +2/+2 (MAW_009e). Infuse (3 Beasts): gain Rush (MAW_009t)
            cards.Add("MAW_009", Inf(Shadehound(), "MAW_009t", 3));
            cards.Add("MAW_009e", PlusPlus(2));
            cards.Add("MAW_009t", Shadehound());
            // MAW_012 SPELL 5 (Demon Hunter): summon a friendly Demon that died this game. Infuse (3 Demons): summon three instead (MAW_012t)
            cards.Add("MAW_012", Inf(new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => SummonDied(game, controller, source, 1, c => c.IsRace(Race.DEMON)))
            }), "MAW_012t", 3));
            cards.Add("MAW_012t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => SummonDied(game, controller, source, 3, c => c.IsRace(Race.DEMON)))
            }));
            // MAW_031 MINION 3/3/4 (Neutral): your Infuse cards also Infuse while in your deck (InfuseRules)
            cards.Add("MAW_031", new CardDef());
            // MAW_033 MINION 6/5/5 (Neutral, Legendary): Battlecry: destroy an enemy minion. Infuse (7): take control of it instead (MAW_033t)
            cards.Add("MAW_033", Inf(Battlecry(EnemyMinionOptional, (game, controller, source, target) => { if (target is Minion m && !Dead(m)) m.Destroy(); }), "MAW_033t", 7));
            cards.Add("MAW_033t", new CardDef(Req(EnemyMinionOptional), new Power { PowerTask = new ControlTask(EntityType.TARGET) }));
            // REV_013 MINION 5/5/5 (Neutral): Infuse (5): gain "Battlecry: deal 5 damage" (REV_013t)
            cards.Add("REV_013", Inf(new CardDef(), "REV_013t", 5));
            cards.Add("REV_013t", Battlecry(AnyOptional, (game, controller, source, target) => { if (target is ICharacter c) Dmg(source, c, 5, false); }));
            // REV_017 MINION 9/4/4 (Neutral): Battlecry: devour an enemy minion and gain its stats (REV_017e). Infuse (5): and its neighbors (REV_017t)
            cards.Add("REV_017", Inf(Battlecry(EnemyMinionOptional, (game, controller, source, target) => Devour(game, controller, source, new[] { target as Minion })), "REV_017t", 5));
            cards.Add("REV_017e", ScriptStats);
            cards.Add("REV_017t", Battlecry(EnemyMinionOptional, (game, controller, source, target) =>
                Devour(game, controller, source, target is Minion m ? WithNeighbours(m).ToArray() : new Minion[0])));
            // REV_019 MINION 5/3/5 (Neutral): Battlecry: draw a card. Infuse (4): draw 3 instead (REV_019t)
            cards.Add("REV_019", Inf(Battlecry(new PlayReq[0], (game, controller, source, target) => Generic.Draw(controller)), "REV_019t", 4));
            cards.Add("REV_019t", Battlecry(new PlayReq[0], (game, controller, source, target) => { for (int i = 0; i < 3; i++) Generic.Draw(controller); }));
            // REV_244 MINION 4/3/3 (Warlock, Demon): Battlecry: summon a copy of this. Infuse (3): summon two copies instead (REV_244t)
            cards.Add("REV_244", Inf(Battlecry(new PlayReq[0], (game, controller, source, target) => Summon(game, controller, source, source.Card.Id)), "REV_244t", 3));
            cards.Add("REV_244t", Battlecry(new PlayReq[0], (game, controller, source, target) =>
            {
                for (int i = 0; i < 2; i++) Summon(game, controller, source, source.Card.Id);
            }));
            // REV_252 SPELL 5 (Priest): destroy all minions with 3 or less Attack. Infuse (3): 6 or less (REV_252t)
            cards.Add("REV_252", Inf(Battlecry(new PlayReq[0], (game, controller, source, target) => DestroyWithAttack(game, 3)), "REV_252t", 3));
            cards.Add("REV_252t", Battlecry(new PlayReq[0], (game, controller, source, target) => DestroyWithAttack(game, 6)));
            // REV_336 SPELL 3 (Druid): summon two 2/2 Treants (REV_336t2). Infuse (5): two 5/5 Ancients instead (REV_336t3; the Infused spell is REV_336t4)
            cards.Add("REV_336", Inf(Battlecry(new PlayReq[0], (game, controller, source, target) => { for (int i = 0; i < 2; i++) Summon(game, controller, source, "REV_336t2"); }), "REV_336t4", 5));
            cards.Add("REV_336t3", new CardDef());
            cards.Add("REV_336t4", Battlecry(new PlayReq[0], (game, controller, source, target) => { for (int i = 0; i < 2; i++) Summon(game, controller, source, "REV_336t3"); }));
            // REV_350 SPELL 2 (Hunter): summon two 2/1 Bats (REV_350t). Infuse (3): give them +1/+2 (REV_350e; the Infused spell is REV_350t2)
            cards.Add("REV_350", Inf(Fangs(false), "REV_350t2", 3));
            cards.Add("REV_350e", Stats(1, 2));
            cards.Add("REV_350t2", Fangs(true));
            // REV_352 MINION 4/3/5 (Hunter, Beast): Rush. Infuse (3): also damages the minions next to whomever this attacks (REV_352t: Cleave)
            cards.Add("REV_352", Inf(new CardDef(), "REV_352t", 3));
            cards.Add("REV_352t", new CardDef() { Configure = card => card.Tags[CombatRules.Cleave] = 1 });
            // REV_353 MINION 7/5/4 (Hunter, Legendary): Battlecry: summon a Gargon Companion. Infuse (4): summon another (REV_353t). Infuse (4): and another (REV_353t2)
            cards.Add("REV_353", Inf(Battlecry(new PlayReq[0], (game, controller, source, target) => Gargons(game, controller, source, 1)), "REV_353t", 4));
            cards.Add("REV_353t", Inf(Battlecry(new PlayReq[0], (game, controller, source, target) => Gargons(game, controller, source, 2)), "REV_353t2", 4));
            cards.Add("REV_353t2", Battlecry(new PlayReq[0], (game, controller, source, target) => Gargons(game, controller, source, 3)));
            // REV_353t3 Hecutis 3/4/4 Taunt, REV_353t4 Barghast 3/2/4 (your other minions have +1 Attack), REV_353t5 Margore 3/4/2 Charge
            cards.Add("REV_353t3", new CardDef());
            cards.Add("REV_353t4", new CardDef(new Power { Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, "REV_353t4e") }));
            cards.Add("REV_353t4e", Attack(1));
            cards.Add("REV_353t5", new CardDef());
            // REV_601 SPELL 2 (Mage): deal $3 damage. Infuse (3): add a Frozen Touch to your hand (REV_601t)
            cards.Add("REV_601", Inf(new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is ICharacter c) Dmg(source, c, 3); })
            }), "REV_601t", 3));
            cards.Add("REV_601t", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Dmg(source, c, 3);
                    AddCardToHand(controller, Cards.FromId("REV_601"));
                })
            }));
            // REV_835 MINION 6/6/6 (Warlock, Legendary): Battlecry: resurrect four friendly Imps. Infuse (5): give your Imps +2/+2 (REV_835e; REV_835t)
            cards.Add("REV_835", Inf(Rafaam(false), "REV_835t", 5));
            cards.Add("REV_835e", PlusPlus(2));
            cards.Add("REV_835t", Rafaam(true));
            // REV_843 MINION 7/2/2 (Neutral): Infuse (3): gain stats equal to the Attack of the minions that Infused this (InfuseRules, REV_843e; REV_843t)
            cards.Add("REV_843", Inf(new CardDef(), "REV_843t", 3));
            cards.Add("REV_843e", ScriptStats);
            cards.Add("REV_843t", new CardDef());
            // REV_906 MINION 10/10/10 (Neutral, Legendary): Lifesteal. Battlecry: deal 5 damage amongst enemies. Endlessly Infuse (2): deal 1 more (REV_906t, again)
            cards.Add("REV_906", Inf(Denathrius(), "REV_906t", 2));
            cards.Add("REV_906t", Inf(Denathrius(), "REV_906t", 2));
            // REV_920 SPELL 1 (Shaman... Rogue): transform a friendly minion into one that costs (2) more. Infuse (4): all friendly minions instead (REV_920t)
            cards.Add("REV_920", Inf(new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => Disguise(game, controller, source, target as Minion))
            }), "REV_920t", 4));
            cards.Add("REV_920t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.ToArray()) Disguise(game, controller, source, m);
                })
            }));
            // REV_933 WEAPON 3 (Warrior): after your hero attacks, give your damaged minions +1/+2 (REV_933e). Infuse (2): +2/+2 instead (REV_933e2; REV_933t)
            cards.Add("REV_933", Inf(Axe(false), "REV_933t", 2));
            cards.Add("REV_933e", Stats(1, 2));
            cards.Add("REV_933e2", PlusPlus(2));
            cards.Add("REV_933t", Axe(true));
            // REV_935 MINION 3/0/3 (Shaman, Totem): at the end of your turn, summon a random basic Totem. Infuse (2): summon two instead (REV_935t)
            cards.Add("REV_935", Inf(PartyTotem(1), "REV_935t", 2));
            cards.Add("REV_935t", PartyTotem(2));
            // REV_937 MINION 8/8/8 (Demon Hunter, Legendary): Battlecry: Discover and cast a Relic. Infuse (5): cast all three instead (REV_937t)
            cards.Add("REV_937", Inf(Battlecry(new PlayReq[0], (game, controller, source, target) =>
                Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.CAST, Relics.Select(Cards.FromId).ToArray(), null)), "REV_937t", 5));
            cards.Add("REV_937t", Battlecry(new PlayReq[0], (game, controller, source, target) => CastAllRelics(game, controller)));
            // REV_938 SPELL 1 (Rogue): draw a spell. Infuse (2): add a Temporary copy of it to your hand (REV_938t)
            cards.Add("REV_938", Inf(Battlecry(new PlayReq[0], (game, controller, source, target) => DrawWhere(game, controller, p => p is Spell)), "REV_938t", 2));
            cards.Add("REV_938t", Battlecry(new PlayReq[0], (game, controller, source, target) =>
            {
                var drawn = DrawWhere(game, controller, p => p is Spell);
                if (drawn != null) MakeTemporary(AddCardToHand(controller, drawn.Card));
            }));
            // REV_956 MINION 2/2/3 (Neutral): Taunt. Infuse (3): gain +2/+2 (REV_956t is the 4/5)
            cards.Add("REV_956", Inf(new CardDef(), "REV_956t", 3));
            cards.Add("REV_956t", new CardDef());
            // REV_957 MINION 4/3/4 (Neutral, Murloc): Lifesteal. Infuse (4): this costs (0) (REV_957t)
            cards.Add("REV_957", Inf(new CardDef(), "REV_957t", 4));
            cards.Add("REV_957t", new CardDef());
            // REV_958 MINION 4/2/4 (Paladin): Battlecry: summon two Silver Hand Recruits. Infuse (3): give them +2 Attack (REV_958e) and Divine Shield (REV_958t)
            cards.Add("REV_958", Inf(Biggun(false), "REV_958t", 3));
            cards.Add("REV_958e", Attack(2));
            cards.Add("REV_958t", Biggun(true));
            // NX2_005 MINION 3/1/1 (Rogue, Naga): Combo: gain +2/+2 (NX2_005e). Infuse (2): gain +3/+3 (NX2_005t). Manathirst (8): gain +4/+4 (NX2_005e2)
            cards.Add("NX2_005", Inf(Stitched(), "NX2_005t", 2));
            cards.Add("NX2_005e", PlusPlus(2));
            cards.Add("NX2_005e2", PlusPlus(4));
            cards.Add("NX2_005t", Stitched());
            // NX2_011 SPELL 6 (Death Knight): draw 3 cards. Infuse (6): this costs (1) (NX2_011t)
            cards.Add("NX2_011", Inf(Battlecry(new PlayReq[0], (game, controller, source, target) => { for (int i = 0; i < 3; i++) Generic.Draw(controller); }), "NX2_011t", 6));
            cards.Add("NX2_011t", Battlecry(new PlayReq[0], (game, controller, source, target) => { for (int i = 0; i < 3; i++) Generic.Draw(controller); }));
        }

        private static void DestroyWithAttack(Game game, int attack)
        {
            foreach (var m in game.Minions.Where(m => m.AttackDamage <= attack).ToArray()) m.Destroy();
        }
    }
}
