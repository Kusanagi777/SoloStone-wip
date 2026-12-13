using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Effects;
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
    /// Cards wave 5, batch H7: the 12 Titans (Actions/TitanRules on the Old Gods' ability action). Each Titan declares its three ability
    /// rows (hidden spells), when an ability can be chosen (a target or a weapon is needed), the effect of each and the step run after
    /// it ("After this uses an ability"). The effects are the Titan's own actions: damage is not Spell Damage. Comments: id, class,
    /// cost, stats; the abilities in the order of the rows.
    /// </summary>
    public static class Wave5H7TitanCardsGen
    {
        private delegate void Effect(Game g, Controller c, Minion b, TaskStack stack);

        private sealed class Ab
        {
            internal Effect Run;
            internal SelectorSpec Select;
            internal SelectorSpec Select2;
        }

        private static Ab A(Effect run, SelectorSpec select = null, SelectorSpec select2 = null) => new Ab { Run = run, Select = select, Select2 = select2 };

        private static ICharacter Chosen(TaskStack stack) => stack.Playables?.LastOrDefault() as ICharacter;

        /// <summary>Builds the ability recipe of a Titan: one branch per ability (its target choice, then its effect) and the after step.</summary>
        private static SuspendableTask Build(string id, Ab[] abilities, Action<Game, Controller, Minion, int> after)
        {
            var tasks = new List<ISimpleTask>();
            for (int i = 0; i < abilities.Length; i++)
            {
                var ab = abilities[i];
                var inner = new List<ISimpleTask>();
                if (ab.Select != null) inner.Add(new SelectEntityThenContinueTask(ab.Select));
                if (ab.Select2 != null) inner.Add(new SelectEntityThenContinueTask(ab.Select2));
                inner.Add(OldGodRules.Power((g, c, s, t, stack) => ab.Run(g, c, (Minion)s, stack), targeted: ab.Select != null));
                tasks.Add(OldGodRules.Branch($"engine/titan/{id}/{i}/v1", i, inner.ToArray()));
            }
            if (after != null)
                tasks.Add(new CustomTask((g, c, s, t, stack) =>
                {
                    if (s is Minion body && g.State != State.COMPLETE) after(g, c, body, stack.Number1);
                }));
            return OldGodRules.Recipe($"engine/titan/{id}/v1", tasks.ToArray());
        }

        private static void Declare(string id, string[] abilities, Func<Minion, int, bool> usable, Ab[] effects, Action<Game, Controller, Minion, int> after)
        {
            TitanRules.Declare(id, abilities, usable, Build(id, effects, after));
            foreach (var row in abilities) Rows.Add(row);
        }

        private static readonly List<string> Rows = new List<string>();

        private static SelectorSpec AnyCharacter() => new SelectorSpec(SelectorSource.Board, SelectorSide.Both, includeHeroes: true);
        private static SelectorSpec EnemyMinion(string group = null, bool excludeEarlier = false) =>
            new SelectorSpec(SelectorSource.Board, SelectorSide.Enemy, cardType: CardType.MINION, groupKey: group, excludeEarlierPicks: excludeEarlier);

        private static bool HasEnemyMinion(Minion b) => b.Controller.Opponent.BoardZone.Any(m => !Dead(m) && !m.Untouchable && !m.HasStealth);
        private static bool HasWeapon(Minion b) => b.Controller.Hero.Weapon != null;

        private static void Enchant(Game g, string id, IEntity source, IEntity target, int n1 = -1, int n2 = -1) =>
            Wave4M3CardsGen.Enchant(g, id, source, target, n1, n2);

        private static CardDef Ability() => new CardDef();

        /// <summary>The effect of V-07-TR-0N Prime's ability on the minion (it and, after, another friendly minion).</summary>
        private static readonly Action<Game, Controller, Minion, int>[] V07 =
        {
            (g, c, m, i) => { Enchant(g, "TTN_721te", m, m); DamageRandomEnemy(g, c, m, 4); },
            (g, c, m, i) => { Enchant(g, "TTN_721t1e", m, m); Generic.Draw(c); },
            (g, c, m, i) => Enchant(g, "TTN_721t2e2", m, m),
        };

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            var deathrattleDiscover = Follow("wave5/h7/titan/crystal-carving", (g, c, s, chosen, data) =>
            {
                if (chosen != null && chosen.Zone == c.HandZone) Enchant(g, "TTN_862t1e", s, chosen);
            });

            // ------------- TTN_075 Norgannon (Mage, 6 Mana 3/8): "After this uses an ability, double the power of the other abilities."
            // Progenitor's Power: deal 3 damage; Ancient Knowledge: enemy cards cost (1) more next turn; Unlimited Potential: cast 1 random Mage Secret.
            Declare("TTN_075", new[] { "TTN_075t", "TTN_075t2", "TTN_075t3" }, null, new[]
            {
                A((g, c, b, stack) => { var t = Chosen(stack); if (t != null) Dmg(b, t, 3 * TitanRules.Multiplier(b), false); }, AnyCharacter()),
                A((g, c, b, stack) =>
                {
                    for (int i = 0, n = TitanRules.Multiplier(b); i < n; i++) Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_075t2e"), b, c);
                }),
                A((g, c, b, stack) =>
                {
                    for (int i = 0, n = TitanRules.Multiplier(b); i < n; i++)
                        CastRandom(g, c, b, card => card.Type == CardType.SPELL && card.IsSecret && card.Class == CardClass.MAGE);
                }),
            }, (g, c, b, index) => b[TitanRules.Power] = TitanRules.Multiplier(b) * 2);
            cards.Add("TTN_075", new CardDef());
            cards.Add("TTN_075t", Ability()); cards.Add("TTN_075t2", Ability()); cards.Add("TTN_075t3", Ability());
            // the cost increase of the enemy's cards until the end of their next turn: one aura enchantment per point, on the Titan's controller
            cards.Add("TTN_075t2e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(1)) { Restless = true },
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    SingleTask = new CustomTask((g, c, s, t, stack) =>
                    {
                        if (s is Enchantment e && g.CurrentPlayer == e.Controller.Opponent) e.Remove();
                    })
                }
            }));
            cards.Add("TTN_075t2e2", new CardDef());

            // ------------- TTN_092 Aggramar, the Avenger (Hunter, 6 Mana 3/6): Titan. Battlecry: equip a 3/3 Taeshalach.
            // Maintain Order: your weapon draws a card after your hero attacks; Commanding Presence: it summons a 3/3 Enforcer with Taunt; Swift Slash: +2 Attack and Immune while attacking.
            cards.Add("TTN_092", new CardDef(new Power { PowerTask = new WeaponTask("TTN_092t") }));
            cards.Add("TTN_092t", new CardDef());
            Declare("TTN_092", new[] { "TTN_092t1", "TTN_092t2", "TTN_092t3" }, (b, i) => HasWeapon(b), new[]
            {
                A((g, c, b, stack) => { if (c.Hero.Weapon != null) Enchant(g, "TTN_092e", b, c.Hero.Weapon); }),
                A((g, c, b, stack) => { if (c.Hero.Weapon != null) Enchant(g, "TTN_092e2", b, c.Hero.Weapon); }),
                A((g, c, b, stack) => { if (c.Hero.Weapon != null) Enchant(g, "TTN_092e3", b, c.Hero.Weapon); }),
            }, null);
            cards.Add("TTN_092t1", Ability()); cards.Add("TTN_092t2", Ability()); cards.Add("TTN_092t3", Ability());
            cards.Add("TTN_092e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new CustomTask((g, c, s, t, stack) => Generic.Draw(c))
                }
            }));
            cards.Add("TTN_092e2", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new CustomTask((g, c, s, t, stack) => Summon(g, c, s, "TTN_092e2t"))
                }
            }));
            cards.Add("TTN_092e2t", new CardDef());
            cards.Add("TTN_092e3", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2)),
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new AddEnchantmentTask("DS1_188e", EntityType.HERO)
                }
            }));

            // ------------- TTN_415 Khaz'goroth (Warrior, 6 Mana 4/5): "After this uses an ability, gain Immune this turn and attack a random enemy minion."
            // Titanforge: +2/+2, draw a weapon; Tempering: +5 Attack, your hero +5 Attack this turn; Heart of Flame: +5 Health, 5 Armor.
            Declare("TTN_415", new[] { "TTN_415t", "TTN_415t2", "TTN_415t3" }, null, new[]
            {
                A((g, c, b, stack) => { Enchant(g, "TTN_415te", b, b); DrawWhere(g, c, p => p is Weapon); }),
                A((g, c, b, stack) => { Enchant(g, "TTN_415t2e", b, b); TurnEffect(g, b, c.Hero, "TTN_415t2e"); }),
                A((g, c, b, stack) => { Enchant(g, "TTN_415t2e2", b, b); Do(new ArmorTask(5), g, c, b); }),
            }, (g, c, b, index) =>
            {
                Enchant(g, "TTN_415e", b, b);
                var pick = PickOne(g, c.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                if (pick != null && !Dead(b)) AttackWith(g, c, b, pick);
            });
            cards.Add("TTN_415", new CardDef());
            cards.Add("TTN_415t", Ability()); cards.Add("TTN_415t2", Ability()); cards.Add("TTN_415t3", Ability());
            cards.Add("TTN_415te", PlusPlus(2));
            cards.Add("TTN_415t2e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(5)) }));
            cards.Add("TTN_415t2e2", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(5)) }));
            cards.Add("TTN_415e", new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } }));

            // ------------- TTN_429 Aman'Thul (Priest, 7 Mana 3/10): "After this uses an ability, Discover any Legendary minion from any class."
            // Shape the Stars: choose a non-Titan minion, summon a copy of it with +2/+2; Strike from History: choose two enemy minions, remove them
            // from the game; Vision of Heroes: summon a random 6-Cost minion with Taunt and Lifesteal.
            Declare("TTN_429", new[] { "TTN_429t", "TTN_429t2", "TTN_429t3" }, (b, i) => i == 0 ? b.Controller.BoardZone.Concat(b.Controller.Opponent.BoardZone).Any(m => !Dead(m) && !m.Untouchable && !m.HasStealth && !TitanRules.IsTitan(m.Card.Id) && m != b)
                : i == 1 ? HasEnemyMinion(b) : true, new[]
            {
                A((g, c, b, stack) =>
                {
                    var target = Chosen(stack) as Minion;
                    if (target == null || c.BoardZone.IsFull) return;
                    var local = new TaskStack { Playables = new List<IPlayable>() };
                    new SummonCopyTask(EntityType.TARGET, false, true).Process(g, c, b, target, local);
                    if (local.Playables.LastOrDefault() is Minion copy) Enchant(g, "TTN_429e", b, copy);
                }, new SelectorSpec(SelectorSource.Board, SelectorSide.Both, cardType: CardType.MINION, filter: (m, source) => !TitanRules.IsTitan(m.Card.Id))),
                A((g, c, b, stack) =>
                {
                    foreach (var m in (stack.Playables ?? new List<IPlayable>()).OfType<Minion>().Where(m => m.Zone == m.Controller.BoardZone).ToArray())
                        Do(new MoveToSetaside(EntityType.TARGET), g, c, b, m);
                }, EnemyMinion("wave5/h7/aman-strike", true), EnemyMinion("wave5/h7/aman-strike", true)),
                A((g, c, b, stack) =>
                {
                    var m = SummonRandomCost(g, c, b, card => card.Cost == 6, SummonSide.RIGHT);
                    if (m == null) return;
                    m.HasTaunt = true;
                    m[GameTag.LIFESTEAL] = 1;
                }),
            }, (g, c, b, index) =>
                DiscoverToHand(g, c, b, Offer(g, PoolOf(b, CardType.MINION, CardClass.INVALID, card => card.Rarity == Rarity.LEGENDARY))));
            cards.Add("TTN_429", new CardDef());
            cards.Add("TTN_429t", Ability()); cards.Add("TTN_429t2", Ability()); cards.Add("TTN_429t3", Ability());
            cards.Add("TTN_429e", PlusPlus(2));

            // ------------- TTN_721 V-07-TR-0N Prime (Rogue, Mech, 6 Mana 3/5): "T1T4N: This minion's abilities repeat on another random friendly minion."
            // Attach the Cannons!: +2/+1, 4 damage to a random enemy; Full Power!: +1/+2, draw a card; Maximize Defenses!: +3 Health and Elusive.
            Declare("TTN_721", new[] { "TTN_721t", "TTN_721t1", "TTN_721t2" }, null, new[]
            {
                A((g, c, b, stack) => V07[0](g, c, b, 0)),
                A((g, c, b, stack) => V07[1](g, c, b, 1)),
                A((g, c, b, stack) => V07[2](g, c, b, 2)),
            }, (g, c, b, index) =>
            {
                var others = c.BoardZone.Where(m => m != b && !Dead(m) && !m.IsDormant).ToList();
                var pick = PickOne(g, others);
                if (pick != null && index >= 0 && index < V07.Length) V07[index](g, c, pick, index);
            });
            cards.Add("TTN_721", new CardDef());
            cards.Add("TTN_721t", Ability()); cards.Add("TTN_721t1", Ability()); cards.Add("TTN_721t2", Ability());
            cards.Add("TTN_721te", PlusPlusStats(2, 1));
            cards.Add("TTN_721t1e", PlusPlusStats(1, 2));
            cards.Add("TTN_721t2e2", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(3), Effects.CantBeTargetedBySpellsAndHeroPowers) }));

            // ------------- TTN_737 The Primus (Death Knight, 8 Mana 7/9): "After this uses an ability, Discover a card with that Rune."
            // Runes of Blood: destroy an enemy minion, this minion and your hero gain its Health; Runes of the Unholy: summon two 3/3 Undead with Taunt
            // and Reborn; Runes of Frost: your next spell costs (3) less and has Spell Damage +3.
            Declare("TTN_737", new[] { "TTN_737t", "TTN_737t1", "TTN_737t3" }, (b, i) => i != 0 || HasEnemyMinion(b), new[]
            {
                A((g, c, b, stack) =>
                {
                    if (!(Chosen(stack) is Minion m)) return;
                    int health = m.Health;
                    DestroyCard(g, m);
                    Enchant(g, "TTN_737te", b, b, health);
                    Enchant(g, "TTN_737te", b, c.Hero, health);
                }, EnemyMinion()),
                A((g, c, b, stack) => { Summon(g, c, b, "TTN_737t2"); Summon(g, c, b, "TTN_737t2"); }),
                A((g, c, b, stack) => Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_737e"), b, c)),
            }, (g, c, b, index) =>
            {
                var rune = index == 0 ? GameTag.COST_BLOOD : index == 1 ? GameTag.COST_UNHOLY : GameTag.COST_FROST;
                var pool = new[] { CardType.MINION, CardType.SPELL, CardType.WEAPON, CardType.HERO }
                    .SelectMany(type => PoolOf(b, type, CardClass.DEATHKNIGHT, card => card[rune] > 0)).ToArray();
                DiscoverToHand(g, c, b, Offer(g, pool));
            });
            cards.Add("TTN_737", new CardDef());
            cards.Add("TTN_737t", Ability()); cards.Add("TTN_737t1", Ability()); cards.Add("TTN_737t3", Ability());
            cards.Add("TTN_737t2", new CardDef());
            cards.Add("TTN_737te", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(0)) { UseScriptTag = true } }));
            // Chill of Death: your next spell costs (3) less and has Spell Damage +3 (Spell Damage while that spell is played)
            cards.Add("TTN_737e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(3)) { Restless = true, Condition = new SelfCondition(me => me is Spell) },
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.PLAY_CARD)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        Condition = new SelfCondition(me => me is Spell),
                        SingleTask = new CustomTask((g, c, s, t, stack) =>
                        {
                            if (s is Enchantment e && e[TitanRules.Power] == 0) { e[TitanRules.Power] = 1; c[GameTag.SPELLPOWER] = c[GameTag.SPELLPOWER] + 3; }
                        })
                    },
                    new Trigger(TriggerType.AFTER_PLAY_CARD)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        Condition = new SelfCondition(me => me is Spell),
                        SingleTask = new CustomTask((g, c, s, t, stack) =>
                        {
                            if (!(s is Enchantment e)) return;
                            if (e[TitanRules.Power] != 0) c[GameTag.SPELLPOWER] = c[GameTag.SPELLPOWER] - 3;
                            e.Remove();
                        })
                    })
            }));

            // ------------- TTN_800 Golganneth, the Thunderer (Shaman, 6 Mana 5/7): "Your first spell each turn costs (3) less."
            // Roaring Oceans: 3 damage to all enemies, restore 6 Health to all friendly characters; Lord of Skies: 20 damage to another minion;
            // Shargahn's Wrath: draw 3 Overload cards.
            Declare("TTN_800", new[] { "TTN_800t", "TTN_800t2", "TTN_800t3" }, (b, i) => i != 1 || b.Controller.BoardZone.Concat(b.Controller.Opponent.BoardZone).Any(m => m != b && !Dead(m) && !m.Untouchable && !m.HasStealth), new[]
            {
                A((g, c, b, stack) =>
                {
                    foreach (var e in EnemyCharacters(c).ToArray()) Dmg(b, e, 3, false);
                    foreach (var f in FriendlyCharacters(c).ToArray()) Heal(b, f, 6);
                }),
                A((g, c, b, stack) => { if (Chosen(stack) is Minion m) Dmg(b, m, 20, false); },
                    new SelectorSpec(SelectorSource.Board, SelectorSide.Both, cardType: CardType.MINION, filter: (m, source) => m.Id != source.Id)),
                A((g, c, b, stack) => { for (int i = 0; i < 3; i++) DrawWhere(g, c, p => p.Card.HasOverload); }),
            }, null);
            cards.Add("TTN_800", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(3))
                {
                    Restless = true,
                    Condition = new SelfCondition(me => me is Spell && !me.Controller.CardsPlayedThisTurn.Any(c => c.Type == CardType.SPELL))
                }
            }));
            cards.Add("TTN_800t", Ability()); cards.Add("TTN_800t2", Ability()); cards.Add("TTN_800t3", Ability());

            // ------------- TTN_858 Amitus, the Peacekeeper (Paladin, 7 Mana 1/8): Titan, Taunt. "Your minions can't take more than 2 damage at a time." (TitanRules.CapsDamage)
            // Reinforced: draw 2 minions, set their Attack, Health and Cost to 2; Empowered: your other minions +2/+2; Pacified: set the Attack and Health of all enemy minions to 2.
            Declare("TTN_858", new[] { "TTN_858t1", "TTN_858t2", "TTN_858t3" }, null, new[]
            {
                A((g, c, b, stack) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var drawn = DrawWhere(g, c, p => p is Minion);
                        if (drawn == null) continue;
                        Enchant(g, "TTN_858t1e", b, drawn);
                        Enchant(g, "TTN_858t1e1", b, drawn);
                    }
                }),
                A((g, c, b, stack) => EnchantAll(g, "TTN_858t2e1", b, c.BoardZone.Where(m => m != b && !Dead(m)).ToArray())),
                A((g, c, b, stack) => EnchantAll(g, "TTN_858t3e", b, c.Opponent.BoardZone.Where(m => !Dead(m)).ToArray())),
            }, null);
            cards.Add("TTN_858", new CardDef());
            cards.Add("TTN_858t1", Ability()); cards.Add("TTN_858t2", Ability()); cards.Add("TTN_858t3", Ability());
            cards.Add("TTN_858t1e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(2)) }));
            cards.Add("TTN_858t1e1", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(2)) }));
            cards.Add("TTN_858t2e1", PlusPlus(2));
            cards.Add("TTN_858t3e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(2)) }));

            // ------------- TTN_862 Argus, the Emerald Star (Demon Hunter, 7 Mana 5/9): "Minions to the left of this have Rush, and ones to the right have Lifesteal."
            // Crystal Carving: Discover a Deathrattle minion, it costs (3) less; Show of Force: reduce the Cost of all minions in your hand by (2);
            // Argunite Army: summon four 2/2 Elementals with Taunt (two on each side).
            Declare("TTN_862", new[] { "TTN_862t1", "TTN_862t2", "TTN_862t3" }, null, new[]
            {
                A((g, c, b, stack) =>
                    DiscoverToHand(g, c, b, Offer(g, PoolOf(b, CardType.MINION, CardClass.INVALID, card => card.Deathrattle)), deathrattleDiscover)),
                A((g, c, b, stack) => { foreach (var m in c.HandZone.Where(p => p is Minion).ToArray()) Enchant(g, "TTN_862t3e", b, m); }),
                A((g, c, b, stack) =>
                {
                    Summon(g, c, b, "TTN_862t4", SummonSide.LEFT); Summon(g, c, b, "TTN_862t4", SummonSide.LEFT);
                    Summon(g, c, b, "TTN_862t4", SummonSide.RIGHT); Summon(g, c, b, "TTN_862t4", SummonSide.RIGHT);
                }),
            }, null);
            cards.Add("TTN_862", new CardDef(new Power
            {
                Aura = new MultiAura(
                    new Aura(AuraType.BOARD, Effects.Rush) { Restless = true, Condition = new SelfCondition(me => ArgusSide(me) < 0) },
                    new Aura(AuraType.BOARD, Effects.Lifesteal) { Restless = true, Condition = new SelfCondition(me => ArgusSide(me) > 0) })
            }));
            cards.Add("TTN_862t1", Ability()); cards.Add("TTN_862t2", Ability()); cards.Add("TTN_862t3", Ability());
            cards.Add("TTN_862t1e", CostsLess(3));
            cards.Add("TTN_862t3e", CostsLess(2));
            cards.Add("TTN_862t4", new CardDef());

            // ------------- TTN_903 Eonar, the Life-Binder (Druid, 10 Mana 5/7): "After this uses an ability, summon a 5/5 Ancient with Taunt."
            // Spontaneous Growth: draw cards until your hand is full; Bountiful Harvest: restore your hero to full Health; Flourish: refresh your Mana Crystals.
            Declare("TTN_903", new[] { "TTN_903t", "TTN_903t2", "TTN_903t3" }, null, new[]
            {
                A((g, c, b, stack) => { for (int i = 0; i < 12 && !c.HandZone.IsFull && !c.DeckZone.IsEmpty && g.State != State.COMPLETE; i++) Generic.Draw(c); }),
                A((g, c, b, stack) => Heal(b, c.Hero, Math.Max(0, c.Hero.BaseHealth - c.Hero.Health))),
                A((g, c, b, stack) => { c.UsedMana = 0; }),
            }, (g, c, b, index) => Summon(g, c, b, "TTN_903t4"));
            cards.Add("TTN_903", new CardDef());
            cards.Add("TTN_903t", Ability()); cards.Add("TTN_903t2", Ability()); cards.Add("TTN_903t3", Ability());

            // ------------- TTN_960 Sargeras, the Destroyer (Warlock, Demon, 9 Mana 6/9): Titan. Battlecry: open a portal (The Twisting Nether, TTN_960t)
            // that summons two 3/2 Imps at the end of each turn. To the Void!: send all other minions into the Twisting Nether (remove them from the
            // game); Inferno!: summon two 6/6 Infernals from the Twisting Nether; Legion Invasion!: future Demons from the Nether have +2 Health and Taunt.
            // The abilities need a friendly Twisting Nether; one Nether is enough however many there are.
            Func<Controller, Minion> nether = c => c.BoardZone.FirstOrDefault(m => m.Card.Id == "TTN_960t" && !Dead(m));
            cards.Add("TTN_960", new CardDef(new Power { PowerTask = Cust((g, c, s, t) => Summon(g, c, s, "TTN_960t")) }));
            Declare("TTN_960", new[] { "TTN_960t2", "TTN_960t3", "TTN_960t4" }, null, new[]
            {
                A((g, c, b, stack) =>
                {
                    if (nether(c) == null) return;
                    foreach (var m in c.BoardZone.Concat(c.Opponent.BoardZone).Where(m => m != b && m.Card.Id != "TTN_960t" && !Dead(m) && !m.Untouchable).ToArray())
                        Do(new MoveToSetaside(EntityType.TARGET), g, c, b, m);
                }),
                A((g, c, b, stack) =>
                {
                    if (nether(c) == null) return;
                    Summon(g, c, b, "TTN_960t5"); Summon(g, c, b, "TTN_960t5");
                }),
                A((g, c, b, stack) =>
                {
                    var portal = nether(c);
                    if (portal == null) return;
                    portal[TitanRules.Power] = 1;
                    Enchant(g, "TTN_960t4e2", b, portal);
                }),
            }, null);
            cards.Add("TTN_960t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, stack) =>
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            var imp = Summon(g, c, s, "TTN_960t6");
                            if (imp != null && s[TitanRules.Power] != 0) Enchant(g, "TTN_960t4e", s, imp);
                        }
                    })
                }
            }));
            cards.Add("TTN_960t2", Ability()); cards.Add("TTN_960t3", Ability()); cards.Add("TTN_960t4", Ability());
            cards.Add("TTN_960t4e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2), Effects.TauntEff) }));
            cards.Add("TTN_960t4e2", Plain());
            cards.Add("TTN_960t5", new CardDef());
            cards.Add("TTN_960t6", new CardDef());

            // ------------- YOG_516 Yogg-Saron, Unleashed (class 12, 9 Mana 7/5): "After this uses an ability, cast two random spells."
            // Reign of Chaos: take control of an enemy minion; Induce Insanity: force each enemy minion to attack a random enemy minion;
            // Tentacle Swarm: fill your hand with 1/1 Chaotic Tendrils.
            Declare("YOG_516", new[] { "YOG_516t", "YOG_516t2", "YOG_516t3" }, (b, i) => i != 0 || HasEnemyMinion(b) && !b.Controller.BoardZone.IsFull, new[]
            {
                A((g, c, b, stack) => { if (Chosen(stack) is Minion m) Do(new ControlTask(EntityType.TARGET), g, c, b, m); }, EnemyMinion()),
                A((g, c, b, stack) =>
                {
                    foreach (var attacker in c.Opponent.BoardZone.Where(m => !Dead(m)).ToArray())
                    {
                        if (Dead(attacker) || attacker.Zone != attacker.Controller.BoardZone) continue;
                        var pick = PickOne(g, c.Opponent.BoardZone.Where(m => m != attacker && !Dead(m) && !m.Untouchable).ToList());
                        if (pick != null) AttackWith(g, c.Opponent, attacker, pick);
                    }
                }),
                A((g, c, b, stack) => { while (!c.HandZone.IsFull) AddCardToHand(c, Cards.FromId("YOG_514")); }),
            }, (g, c, b, index) =>
            {
                for (int i = 0; i < 2 && g.State != State.COMPLETE; i++)
                    CastRandom(g, c, b, card => card.Type == CardType.SPELL);
            });
            cards.Add("YOG_516", new CardDef());
            cards.Add("YOG_516t", Ability()); cards.Add("YOG_516t2", Ability()); cards.Add("YOG_516t3", Ability());
        }

        private static CardDef PlusPlusStats(int attack, int health) =>
            new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(attack), Effects.Health_N(health)) });

        /// <summary>Argus: -1 when the minion is left of an Argus on its board (Rush), +1 when it is to the right (Lifesteal), else 0.</summary>
        internal static int ArgusSide(IPlayable minion)
        {
            var argus = minion.Controller.BoardZone.FirstOrDefault(m => m.Card.Id == "TTN_862" && !m.IsSilenced && !m.IsDormant && m != minion);
            if (argus == null) return 0;
            return minion.ZonePosition < argus.ZonePosition ? -1 : 1;
        }
    }
}
