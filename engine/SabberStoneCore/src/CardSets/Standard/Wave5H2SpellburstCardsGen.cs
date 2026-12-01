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
    /// Cards wave 5, batch H2: the Spellburst cards (Actions/SpellburstRules: a one-time trigger after the first spell its controller casts
    /// with the card in play). Comments: id, type, cost/attack/health, the effect. The Spellburst task runs with the spell as its target.
    /// </summary>
    public static class Wave5H2SpellburstCardsGen
    {
        // An explicit static constructor: the static Follow fields below must register before AddAll runs (without it the type is
        // beforefieldinit and the fields initialise at their first use in play, after the snapshot registry was built).
        static Wave5H2SpellburstCardsGen() { }

        private const int Holy = 2;
        private const int Shadow = 6;

        private static CardDef Sb(Action<Game, Controller, IEntity, IPlayable> body) =>
            new CardDef(new Power { Trigger = SpellburstRules.Make(body) });

        private static Power SbPower(Action<Game, Controller, IEntity, IPlayable> body) => new Power { Trigger = SpellburstRules.Make(body) };

        private static void Gain(Game game, string enchantmentId, IEntity source, int num1 = -1, int num2 = -1) => Enchant(game, enchantmentId, source, source, num1, num2);

        private static DormantDefinition Dormant2() => new DormantDefinition(2, "BT_737e");

        private static void ShuffleHand(Game game, Controller controller)
        {
            var hand = controller.HandZone;
            for (int i = hand.Count - 1; i > 0; i--)
            {
                int j = game.Random.Next(i + 1);
                if (j == i) continue;
                game.OnRandomHappened(true);
                hand.Swap(hand[i], hand[j]);
            }
        }

        private static IEnumerable<Minion> AllOtherMinions(Game game, IEntity source) => game.Minions.Where(m => m != source).ToArray();

        private static void DamageOtherMinions(Game game, IEntity source, int amount)
        {
            foreach (var m in AllOtherMinions(game, source)) Dmg(source, m, amount, false);
        }

        /// <summary>The minions that died to the cast of the spell (Headmaster Kel'Thuzad), oldest first.</summary>
        private static List<Card> DestroyedBy(Game game, IPlayable spell)
        {
            var query = game.HistoryFacts.Query;
            var cast = query.Casts().LastOrDefault(f => f.EntityId == spell.Id);
            if (cast == null) return new List<Card>();
            return query.Deaths().Where(f => f.CastId == cast.CastId && f.DefinitionKnown).Select(f => f.Definition.ReadDefinition()).ToList();
        }

        private static void AddCopies(Controller controller, Card card, int count)
        {
            for (int i = 0; i < count; i++) AddCardToHand(controller, card);
        }

        private static void CastFromDeck(Game game, Controller controller, IEntity source)
        {
            var spell = PickOne(game, controller.DeckZone.Where(p => p is Spell).ToList());
            if (spell == null) return;
            var card = spell.Card;
            controller.DeckZone.Remove(spell);
            controller.SetasideZone.Add(spell);
            var probe = (Spell)Entity.FromCard(controller, card);
            ICharacter target = null;
            if (!probe.ChooseOne && source is ICharacter me && probe.ValidPlayTargets.Contains(me)) target = me;
            Recast(game, controller, card, 0, target, false);
        }

        private static readonly Action<Game, Controller, IEntity, IPlayable, int[]> DiscoverIvory = Follow("YOP_018", (game, controller, source, chosen, data) =>
        {
            if (chosen != null && source is IPlayable keeper) keeper[GameTag.TAG_SCRIPT_DATA_NUM_1] = chosen.Card.AssetId;
        });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // YOP_010 MINION 3/4/4 (Paladin, Beast): Divine Shield, Dormant for 2 turns. Spellburst: give your minions Divine Shield
            cards.Add("YOP_010", new CardDef(SbPower((game, controller, source, spell) =>
            {
                foreach (var m in controller.BoardZone.ToArray()) if (!m.Untouchable) m[GameTag.DIVINE_SHIELD] = 1;
            })) { Configure = card => card.Dormant = Dormant2() });
            // YOP_018 MINION 5/4/? (Neutral, Legendary): Battlecry: Discover a Dual Class spell from any class. Spellburst: get another copy of it
            cards.Add("YOP_018", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c[GameTag.MULTIPLE_CLASSES] != 0);
                    DiscoverToHand(game, controller, source, Offer(game, pool), DiscoverIvory);
                }),
                Trigger = SpellburstRules.Make((game, controller, source, spell) =>
                {
                    var card = Cards.FromAssetId(((IPlayable)source)[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    if (card != null) AddCardToHand(controller, card);
                })
            }));
            cards.Add("YOP_018e", new CardDef(new Power { Enchant = new Enchant() }));
            // YOP_020 MINION 1/1/1 (Mage): Spellburst: deal 3 damage to all Frozen enemies
            cards.Add("YOP_020", Sb((game, controller, source, spell) =>
            {
                foreach (var e in EnemyCharacters(controller).Where(e => e.IsFrozen).ToArray()) Dmg(source, e, 3, false);
            }));
            // SCH_120 MINION 4/2/? (Priest): Taunt. Spellburst: gain control of a random enemy minion with 2 or less Attack
            cards.Add("SCH_120", Sb((game, controller, source, spell) =>
            {
                var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => m.AttackDamage <= 2 && !m.Untouchable).ToList());
                if (pick != null && !controller.BoardZone.IsFull) Do(new ControlTask(EntityType.TARGET), game, controller, source, pick);
            }));
            // SCH_141 MINION 4/3/4 (Paladin/Priest, Legendary, Human): Spellburst: cast a spell from your deck (targets this if possible)
            cards.Add("SCH_141", Sb((game, controller, source, spell) => CastFromDeck(game, controller, source)));
            // SCH_157 MINION 3/1/? (Neutral): Spellburst: cast a random spell of the same Cost
            cards.Add("SCH_157", Sb((game, controller, source, spell) =>
            {
                int cost = spell.Card.Cost;
                CastRandom(game, controller, source, c => c.Cost == cost);
            }));
            // SCH_182 MINION 3/1/? (Druid/Hunter, Legendary): Rush, Windfury. Spellburst: gain Attack and Health equal to the spell's Cost
            cards.Add("SCH_182", Sb((game, controller, source, spell) => Gain(game, "SCH_182e", source, spell.Cost, spell.Cost)));
            cards.Add("SCH_182e", ScriptStats);
            // SCH_224 MINION 5/4/? (Neutral, Legendary): Spellburst: if the spell destroys any minions, summon them
            cards.Add("SCH_224", Sb((game, controller, source, spell) =>
            {
                foreach (var dead in DestroyedBy(game, spell))
                {
                    if (controller.BoardZone.IsFull) break;
                    Summon(game, controller, source, dead.Id);
                }
            }));
            cards.Add("SCH_224e3", new CardDef(new Power { Enchant = new Enchant() }));
            cards.Add("SCH_224t", new CardDef());
            // SCH_230 MINION 6/4/? (Neutral, Dragon): Spellburst: add 2 random spells from your class to your hand
            cards.Add("SCH_230", Sb((game, controller, source, spell) =>
            {
                for (int i = 0; i < 2; i++) AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, controller.HeroClass, c => !c.IsUngeneratedQuest));
            }));
            // SCH_231 MINION 1/1/2: Spellburst: gain +2 Attack
            cards.Add("SCH_231", Sb((game, controller, source, spell) => Gain(game, "SCH_231e", source)));
            cards.Add("SCH_231e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // SCH_232 MINION 4/3/? (Neutral, Dragon): Spellburst: gain +1 Attack and Taunt
            cards.Add("SCH_232", Sb((game, controller, source, spell) => Gain(game, "SCH_232e", source)));
            cards.Add("SCH_232e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.TAUNT, EffectOperator.SET, 1)) }));
            // SCH_234 MINION 4/4/? (Rogue): Stealth. Spellburst: add a Combo card to your hand
            cards.Add("SCH_234", Sb((game, controller, source, spell) =>
                AddRandomToHand(game, controller, source, PoolOf(source, CardType.INVALID, CardClass.INVALID, c => c[GameTag.COMBO] == 1 && c.Type != CardType.HERO))));
            // SCH_236 MINION 2/2/? (Shaman): Spellburst: return the spell to your hand
            cards.Add("SCH_236", Sb((game, controller, source, spell) => AddCardToHand(controller, spell.Card)));
            // SCH_238 WEAPON 4/4/? (Warrior): Spellburst: your hero also damages the minions next to whomever it attacks this turn (SCH_238e)
            cards.Add("SCH_238", Sb((game, controller, source, spell) => TurnEffect(game, source, controller.Hero, "SCH_238e")));
            cards.Add("SCH_238e", new CardDef(new Power { Enchant = new Enchant(new Effect(CombatRules.Cleave, EffectOperator.SET, 1)) }));
            // SCH_239 MINION 4/3/? (Hunter, Beast): Spellburst: destroy a random enemy minion
            cards.Add("SCH_239", Sb((game, controller, source, spell) =>
            {
                var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                if (pick != null) Do(new DestroyTask(EntityType.TARGET), game, controller, source, pick);
            }));
            // SCH_241 MINION 3/3/? (Mage): Spellburst: deal 4 damage randomly split among all enemy minions
            cards.Add("SCH_241", Sb((game, controller, source, spell) =>
            {
                for (int i = 0; i < 4; i++)
                {
                    var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                    if (pick == null) return;
                    Dmg(source, pick, 1, false);
                }
            }));
            // SCH_242 MINION 2/1/? (Druid): Spellburst: summon a Gibberling
            cards.Add("SCH_242", Sb((game, controller, source, spell) => Summon(game, controller, source, "SCH_242")));
            // SCH_243 MINION 4/3/5 (Mage): Spellburst: summon two 1/3 Mana Wyrms
            cards.Add("SCH_243", Sb((game, controller, source, spell) =>
            {
                for (int i = 0; i < 2; i++) Summon(game, controller, source, "NEW1_012");
            }));
            // SCH_248 MINION 1/1/? (Neutral): Battlecry: deal 1 damage to a minion. Spellburst: return this to your hand
            cards.Add("SCH_248", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is Minion m) Dmg(source, m, 1, false); }),
                Trigger = SpellburstRules.Make((game, controller, source, spell) => Do(new ReturnHandTask(EntityType.SOURCE), game, controller, source))
            }));
            // SCH_313 MINION 4/2/? (Neutral, Human): Spellburst: deal 2 damage to all other minions
            cards.Add("SCH_313", Sb((game, controller, source, spell) => DamageOtherMinions(game, source, 2)));
            // SCH_523 WEAPON 3/2/? (Paladin): Spellburst: summon a Student with Taunt and stats equal to the spell's Cost
            cards.Add("SCH_523", Sb((game, controller, source, spell) =>
            {
                var student = Summon(game, controller, source, "SCH_523t");
                if (student == null) return;
                int cost = Math.Max(0, spell.Cost);
                student.AttackDamage = cost;
                student.BaseHealth = cost;
            }));
            cards.Add("SCH_523t", new CardDef());
            // SCH_532 MINION 3/4/? (Paladin): Divine Shield. Spellburst: gain Divine Shield
            cards.Add("SCH_532", Sb((game, controller, source, spell) => source[GameTag.DIVINE_SHIELD] = 1));
            // SCH_614 MINION 6/5/? (Druid, Legendary): Spellburst: refresh your Mana Crystals
            cards.Add("SCH_614", Sb((game, controller, source, spell) => controller.UsedMana = 0));
            // GDB_116 MINION 1/1/? (Demon Hunter): Outcast and Spellburst: shuffle your hand
            cards.Add("GDB_116", new CardDef(new Power
            {
                PowerTask = Outcast(Cust((game, controller, source, target) => ShuffleHand(game, controller))),
                Trigger = SpellburstRules.Make((game, controller, source, spell) => ShuffleHand(game, controller))
            }));
            // GDB_127 MINION 3/3/? (Warlock, Legendary): Spellburst: steal 2 Health from a random enemy (Shadow spells do not remove it)
            cards.Add("GDB_127", new CardDef(new Power
            {
                Trigger = SpellburstRules.Make((game, controller, source, spell) =>
                {
                    var pick = PickOne(game, LivingEnemies(controller));
                    if (pick == null) return;
                    Enchant(game, "GDB_127eb", source, pick);
                    Enchant(game, "GDB_127e2b", source, source);
                }, Shadow)
            }));
            cards.Add("GDB_127eb", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(-2)) }));
            cards.Add("GDB_127e2b", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) }));
            // GDB_134 MINION 6/4/? (Mage, Draenei): at the end of your turn, deal 3 damage to a random enemy. Spellburst: summon an Arkwing Pilot
            cards.Add("GDB_134", new CardDef(new Power
            {
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.TURN_END)
                    {
                        SingleTask = Cust((game, controller, source, target) => DamageRandomEnemy(game, controller, source, 3, false))
                    },
                    SpellburstRules.Make((game, controller, source, spell) => Summon(game, controller, source, "GDB_134")))
            }));
            // GDB_143 MINION 3/3/? (Neutral, Legendary): Spellburst: give a minion in your hand +3/+3 and this Spellburst (GDB_143e), unless it has them
            cards.Add("GDB_143", Sb((game, controller, source, spell) => PassShaffar(game, controller, source)));
            cards.Add("GDB_143e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(3)),
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    SingleTask = Cust((game, controller, source, spell) => PassShaffar(game, controller, source))
                }
            }));
            // GDB_226 MINION 5/3/? (Warrior, Demon): Battlecry, Spellburst and Deathrattle: deal 2 damage to all other minions
            cards.Add("GDB_226", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DamageOtherMinions(game, source, 2)),
                DeathrattleTask = Cust((game, controller, source, target) => DamageOtherMinions(game, source, 2)),
                Trigger = SpellburstRules.Make((game, controller, source, spell) => DamageOtherMinions(game, source, 2))
            }));
            // GDB_310 MINION 3/2/? (Neutral): Spell Damage +1. Spellburst: draw 2 spells
            cards.Add("GDB_310", Sb((game, controller, source, spell) =>
            {
                for (int i = 0; i < 2; i++) DrawWhere(game, controller, p => p is Spell);
            }));
            // GDB_311 MINION 3/2/? (Neutral): Spellburst: get a random minion of the spell's Cost; set its Cost to (0)
            cards.Add("GDB_311", Sb((game, controller, source, spell) =>
            {
                int cost = spell.Card.Cost;
                var minion = AddRandomToHand(game, controller, source, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost));
                if (minion != null) Enchant(game, "DMF_078e", source, minion);
            }));
            // GDB_322 MINION 6/6/? (Neutral, Beast): Rush. Spellburst: gain Divine Shield
            cards.Add("GDB_322", Sb((game, controller, source, spell) => source[GameTag.DIVINE_SHIELD] = 1));
            // GDB_330 MINION 3/5/? (Neutral, Demon): Lifesteal. Spellburst: attack a random enemy minion
            cards.Add("GDB_330", Sb((game, controller, source, spell) =>
            {
                var attacker = source as Minion;
                var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable && !m.HasStealth).ToList());
                if (attacker != null && pick != null && !Dead(attacker)) AttackWith(game, controller, attacker, pick);
            }));
            // GDB_434 MINION 4/3/? (Shaman, Elemental): Battlecry: your Asteroids deal 1 more damage this game. Spellburst: shuffle 3 of them into your deck
            cards.Add("GDB_434", new CardDef(new Power
            {
                Trigger = SpellburstRules.Make((game, controller, source, spell) =>
                    new AddCardTo("GDB_430", EntityType.DECK, 3).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() }))
            }));
            // GDB_442 MINION 3/3/? (Priest, Legendary): Spellburst: summon a random 3-Cost minion (Holy spells do not remove it)
            cards.Add("GDB_442", new CardDef(new Power
            {
                Trigger = SpellburstRules.Make((game, controller, source, spell) =>
                {
                    var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 3));
                    if (pick != null) Summon(game, controller, source, pick.Id);
                }, Holy)
            }));
            // GDB_454 MINION 1/3/? (Priest, Draenei): Deathrattle: restore 6 Health to the enemy hero. Spellburst: silence this minion
            cards.Add("GDB_454", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) => Heal(source, controller.Opponent.Hero, 6)),
                Trigger = SpellburstRules.Make((game, controller, source, spell) => Do(new SilenceTask(EntityType.SOURCE), game, controller, source))
            }));
            // GDB_463 MINION 2/2/? (Neutral, Draenei): Divine Shield. Spellburst: draw a Draenei
            cards.Add("GDB_463", Sb((game, controller, source, spell) => DrawWhere(game, controller, p => p is Minion m && m.Card.IsRace(Race.DRAENEI))));
            // GDB_728 MINION 2/2/? (Paladin, Draenei): Battlecry and Spellburst: draw a Libram
            cards.Add("GDB_728", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DrawWhere(game, controller, p => p is Spell && p.Card[Libram] == 1)),
                Trigger = SpellburstRules.Make((game, controller, source, spell) => DrawWhere(game, controller, p => p is Spell && p.Card[Libram] == 1))
            }));
            // GDB_843 WEAPON 3/2/? (Hunter): has +2 Attack if you have Discovered this turn. Spellburst: your hero is Immune this turn (GDB_843e2)
            cards.Add("GDB_843", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => DiscoveredThisTurn(p) ? 2 : 0),
                Trigger = SpellburstRules.Make((game, controller, source, spell) => TurnEffect(game, source, controller.Hero, "GDB_843e2"))
            }) { Configure = card => card.PoweredUpWhen(DiscoveredThisTurn) });
            cards.Add("GDB_843e2", new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } }));
            // GDB_855 MINION 8/8/8 (Druid, Beast): Elusive, Taunt. Spellburst: give your hero +8 Attack this turn (GDB_855e) and gain 8 Armor
            cards.Add("GDB_855", Sb((game, controller, source, spell) =>
            {
                TurnEffect(game, source, controller.Hero, "GDB_855e");
                controller.Hero.Armor += 8;
            }));
            cards.Add("GDB_855e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(8)) }));
            // GDB_860 MINION 5/4/? (Neutral, Dragon): Spellburst: double this minion's Attack
            cards.Add("GDB_860", Sb((game, controller, source, spell) =>
                Gain(game, "GDB_860e", source, Math.Max(0, ((Minion)source).AttackDamage), 0)));
            cards.Add("GDB_860e", ScriptStats);
            // GDB_870 MINION 2/1/? (Rogue, Demon): Combo and Spellburst: gain +2 Attack and Stealth
            cards.Add("GDB_870", new CardDef(new Power
            {
                ComboTask = Cust((game, controller, source, target) => { Gain(game, "GDB_870e2", source); source[GameTag.STEALTH] = 1; }),
                Trigger = SpellburstRules.Make((game, controller, source, spell) => { Gain(game, "GDB_870e2", source); source[GameTag.STEALTH] = 1; })
            }));
            cards.Add("GDB_870e2", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
        }

        /// <summary>Bolide Behemoth: "Your Asteroids deal 1 more damage this game", once for each Bolide Behemoth the controller played.</summary>
        internal static int AsteroidBonus(Controller controller)
        {
            var bolide = Cards.FromId("GDB_434");
            return controller.PlayHistory.Count(e => e.SourceCard != null && e.SourceCard.IsSameCardAs(bolide));
        }

        private static bool DiscoveredThisTurn(IPlayable source)
        {
            var history = source.Game.HistoryFacts.Query;
            return history.Discoveries(history.ThisTurn).Any(f => f.ControllerId == source.Controller.Id);
        }

        /// <summary>Give a minion in the hand that does not have them yet +3/+3 and this Spellburst.</summary>
        private static void PassShaffar(Game game, Controller controller, IEntity source)
        {
            var pick = PickOne(game, controller.HandZone.Where(p => p is Minion && p != source && !(p.AppliedEnchantments?.Any(e => e.Card.Id == "GDB_143e") ?? false)).ToList());
            if (pick != null) Enchant(game, "GDB_143e", source, pick);
        }
    }
}
