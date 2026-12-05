using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Model.Effects;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 9 (CardSets.Client.AddedCards.Wave9): the cards whose behaviour the owner supplied (scratch notes and rulings of
    /// 2026-12-02), each written from a template the engine already plays: Ignis' weapon is composed as Kazakus, Golem Shaper's Golem
    /// (GeneratedDefinitionRules.IgnisWeapon); Dreamplanner Zephrys' Tours are a Decision Battlecry (as Mixologist); Rhythm and Roots'
    /// delayed summons are objectives (ObjectiveRules, as GDB_124); Reno's bullets rotate as Bru'kan's Invocations (Wave6Rules); the
    /// Molten Pick is an unplayable hand card with a turn-end trigger; the engine rules are in <see cref="Wave9Rules"/>.
    /// </summary>
    public static class Wave9CardsGen
    {
        private static IPlayable Give(Controller controller, IEntity source, Card card)
        {
            if (card == null || controller.HandZone.IsFull) return null;
            var entity = Entity.FromCard(controller, card, new EntityData
            {
                [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
            });
            Generic.AddHandPhase.Invoke(controller, entity);
            return entity;
        }

        private static Card[] Three(Game game, IEnumerable<string> ids) => Offer(game, ids.Select(Cards.FromId));

        // ------------------------------------------------------------------------------------------------ Ignis
        private static readonly string[] IgnisWeapons = { "TTN_060t", "TTN_060t1", "TTN_060t2" };
        private static readonly string[] IgnisTraits = { "TTN_060t3", "TTN_060t4", "TTN_060t5", "TTN_060t6", "TTN_060t9" };
        /// <summary>The special abilities by weapon (1, 5 and 10 Cost): the owner's values 1/5/10 pair with the rows' base, t and t1.</summary>
        private static readonly string[][] IgnisAbilities =
        {
            new[] { "TTN_060t10", "TTN_060t12", "TTN_060t13", "TTN_060t7", "TTN_060t8" },
            new[] { "TTN_060t10t", "TTN_060t12t", "TTN_060t13t", "TTN_060t7t", "TTN_060t8t" },
            new[] { "TTN_060t10t1", "TTN_060t12t1", "TTN_060t13t1", "TTN_060t7t1", "TTN_060t8t1" },
        };
        private static Card[] IgnisSecond(Game g, Controller c, IEntity s, TaskStack stack) => Three(g, IgnisTraits);
        private static Card[] IgnisThird(Game g, Controller c, IEntity s, TaskStack stack) =>
            Three(g, IgnisAbilities[Array.FindIndex(IgnisWeapons, id => Cards.FromId(id).AssetId == stack.Number1)]);
        private static void CraftWeapon(Game g, Controller c, IEntity s, IPlayable t, TaskStack stack) =>
            Give(c, s, GeneratedDefinitionRules.IgnisWeapon(Cards.FromAssetId(stack.Number1), Cards.FromAssetId(stack.Number2), stack.Playables.Last().Card));
        private static bool HasForged(Controller c) =>
            c.Game.HistoryFacts.Query.PlayerActions().Any(f => f.Kind == HistoryPlayerActionKind.ForgeCard && f.ControllerId == c.Id);

        private static void SummonRandomOf(Game game, Controller controller, IEntity source, int cost) =>
            Wave4M13CardsGen.SummonRandomCost(game, controller, source, c => c.Cost == cost, SummonSide.SPELL);

        private static Trigger AfterHeroAttacks(ISimpleTask task) => new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = task };

        // ------------------------------------------------------------------------------------------------ Dreamplanner Zephrys
        /// <summary>The three Travel Tours (the owner's lists; the set versions he named, the unmarked ones the original rows).</summary>
        internal static readonly string[] Extravagant =
        {
            "CORE_EX1_144", "EX1_295", "VAN_EX1_250", "CORE_EX1_164", "CS2_077", "CORE_EX1_110", "EX1_354", "CORE_EX1_016", "CORE_NEW1_008",
            "VAN_EX1_559", "VAN_EX1_411", "CORE_EX1_573", "CORE_EX1_323", "CORE_EX1_198", "CORE_EX1_298", "CORE_EX1_383", "CS1_113",
            "CORE_VAN_EX1_572", "CORE_EX1_105"
        };
        internal static readonly string[] Hectic =
        {
            "CORE_EX1_238", "EX1_308", "CORE_EX1_124", "CORE_CS2_024", "DS1_233", "VAN_CS2_045", "CORE_CS2_039", "EX1_241", "VAN_CS2_011",
            "CORE_CS2_029", "VAN_EX1_408", "CORE_CS2_046", "CORE_EX1_567", "CORE_EX1_116", "EX1_384", "CORE_NEW1_010", "CORE_EX1_414",
            "CORE_EX1_543", "CORE_EX1_279"
        };
        internal static readonly string[] Modest =
        {
            "VAN_EX1_066", "CORE_EX1_619", "CORE_EX1_622", "CORE_CS2_093", "CS2_026", "CORE_EX1_246", "CORE_CS1_112", "CORE_EX1_259", "EX1_334",
            "CORE_CS2_012", "EX1_626", "CS2_022", "CORE_EX1_197", "EX1_303", "CORE_EX1_309", "CORE_EX1_407", "NEW1_007", "CORE_CS2_028",
            "VAN_NEW1_004", "CORE_CS2_032", "CORE_EX1_312"
        };

        internal static string[] TourPool(string tourId) => tourId == "WORK_027t2" ? Extravagant : tourId == "WORK_027t3" ? Hectic : tourId == "WORK_027t1" ? Modest : null;

        /// <summary>Two different random cards of the chosen Tour's pool (only cards the engine plays: the wave gate's Implemented).</summary>
        private static void Tour(Game g, Controller c, IEntity s, IPlayable t, TaskStack stack)
        {
            var pool = TourPool(stack.Playables.LastOrDefault()?.Card.Id)?.Select(Cards.FromId)
                .Where(card => card != null && Client.WaveGate.Implemented(card)).ToList();
            if (pool == null) return;
            for (int i = 0; i < 2 && pool.Count > 0; i++)
            {
                var pick = PickOne(g, pool);
                pool.Remove(pick);
                Give(c, s, pick);
            }
        }

        // ------------------------------------------------------------------------------------------------ Rhythm and Roots
        /// <summary>ETC_387t's objective: three Ancients (ETC_387bt) or three Giants (ETC_387ct, <see cref="Wave9Rules.RootsGiants"/>).</summary>
        private static void RootsArrive(Game game, Controller controller, IEntity source, IPlayable target)
        {
            string id = source[Wave9Rules.RootsGiants] == 1 ? "ETC_387ct" : "ETC_387bt";
            for (int i = 0; i < 3 && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, id, SummonSide.SPELL);
        }

        private static void Plant(Game game, Controller controller, IEntity source, bool giants)
        {
            var objective = ObjectiveRules.Install((Spell)Entity.FromCard(controller, Cards.FromId("ETC_387t"), new EntityData
            {
                [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
            }));
            if (!giants) return;
            objective[Wave9Rules.RootsGiants] = 1;
            objective[GameTag.QUEST_PROGRESS_TOTAL] = 4;
            objective[GameTag.TAG_SCRIPT_DATA_NUM_1] = 4;
        }

        // ------------------------------------------------------------------------------------------------ Time-Lost Raptor
        private static void Raptors(Game g, Controller c, IEntity s, IPlayable t, TaskStack stack)
        {
            var raptor = Cards.FromId("WON_027");
            stack.Playables = c.BoardZone.Cast<IPlayable>().Where(m => m.Card.IsSameCardAs(raptor) && !((Minion)m).IsDead)
                .Concat(c.HandZone.Where(p => p is Minion && p.Card.IsSameCardAs(raptor)))
                .Concat(c.DeckZone.Where(p => p is Minion && p.Card.IsSameCardAs(raptor))).ToList();
        }

        // ------------------------------------------------------------------------------------------------ the Plagues
        private static readonly Func<IEntity, bool> AnyCard = me => true;

        private static void PlagueStart(Game game, Controller controller, IEntity source) =>
            Generic.DamageCharFunc((IPlayable)source, controller.Hero, 2, false);

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ---------------------------------------------------------------------------------------- TTN_751 Ignis, the Eternal Flame
            // MINION 4 2/4 (Neutral, Legendary): Battlecry: if you've Forged a card this game, craft a custom weapon (as Kazakus: the weapon
            // 1/5/10 Cost, then a trait among three of five, then a special ability among three of five of the weapon's tier; to the hand)
            cards.Add("TTN_751", new CardDef(new Power
            {
                PowerTask = new DecisionBattlecryTask("wave9/TTN_751/v1",
                    EffectContext.Task(ctx =>
                    {
                        bool forged = false;
                        ctx.RunLegacy(new CustomTask((g, c, s, t, stack) => forged = HasForged(c)));
                        return forged ? TaskState.COMPLETE : TaskState.STOP;
                    }),
                    new DiscoverThenContinueTask(IgnisWeapons[0], IgnisWeapons[1], IgnisWeapons[2]),
                    new CustomTask((g, c, s, t, stack) => stack.Number1 = stack.Playables.Last().Card.AssetId),
                    new DiscoverThenContinueTask(IgnisSecond),
                    new CustomTask((g, c, s, t, stack) => stack.Number2 = stack.Playables.Last().Card.AssetId),
                    new DiscoverThenContinueTask(IgnisThird),
                    new CustomTask(CraftWeapon))
            }) { Configure = card => card.ConsumesHistory = true });
            foreach (string id in IgnisWeapons.Concat(new[] { "TTN_060t3", "TTN_060t4", "TTN_060t5", "TTN_060t6" }))
                cards.Add(id, new CardDef(new Power()) { Configure = card => card.Implemented = true });
            // Spark of Ra-den: the hero is Immune while attacking (Gladiator's Longbow's DS1_188e, as ULD_ weapons borrow it)
            cards.Add("TTN_060t9", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TARGET) { TriggerSource = TriggerSource.HERO, SingleTask = new AddEnchantmentTask("DS1_188e", EntityType.HERO) }
            }));
            // Genius of Mimiron: after your hero attacks, summon a random 2 / 4 / 8-Cost minion
            cards.Add("TTN_060t10", new CardDef(new Power { Trigger = AfterHeroAttacks(Cust((g, c, s, t) => SummonRandomOf(g, c, s, 2))) }));
            cards.Add("TTN_060t10t", new CardDef(new Power { Trigger = AfterHeroAttacks(Cust((g, c, s, t) => SummonRandomOf(g, c, s, 4))) }));
            cards.Add("TTN_060t10t1", new CardDef(new Power { Trigger = AfterHeroAttacks(Cust((g, c, s, t) => SummonRandomOf(g, c, s, 8))) }));
            // Pain of Jotun: Battlecry: deal 2 / 4 / 6 damage
            cards.Add("TTN_060t12", new CardDef(new Power { PowerTask = new DamageTask(2, EntityType.TARGET) }));
            cards.Add("TTN_060t12t", new CardDef(new Power { PowerTask = new DamageTask(4, EntityType.TARGET) }));
            cards.Add("TTN_060t12t1", new CardDef(new Power { PowerTask = new DamageTask(6, EntityType.TARGET) }));
            // Wisdom of Freya: after your hero attacks, draw 1 / 2 / 3 cards
            cards.Add("TTN_060t13", new CardDef(new Power { Trigger = AfterHeroAttacks(new DrawTask(1)) }));
            cards.Add("TTN_060t13t", new CardDef(new Power { Trigger = AfterHeroAttacks(new DrawTask(2)) }));
            cards.Add("TTN_060t13t1", new CardDef(new Power { Trigger = AfterHeroAttacks(new DrawTask(3)) }));
            // Chill of Hodir: Deathrattle: deal 1 / 2 / 4 damage to all enemies
            cards.Add("TTN_060t7", new CardDef(new Power { DeathrattleTask = new DamageTask(1, EntityType.ENEMIES) }));
            cards.Add("TTN_060t7t", new CardDef(new Power { DeathrattleTask = new DamageTask(2, EntityType.ENEMIES) }));
            cards.Add("TTN_060t7t1", new CardDef(new Power { DeathrattleTask = new DamageTask(4, EntityType.ENEMIES) }));
            // Light of Tyr: after your hero attacks, gain 2 / 4 / 8 Armor
            cards.Add("TTN_060t8", new CardDef(new Power { Trigger = AfterHeroAttacks(new ArmorTask(2)) }));
            cards.Add("TTN_060t8t", new CardDef(new Power { Trigger = AfterHeroAttacks(new ArmorTask(4)) }));
            cards.Add("TTN_060t8t1", new CardDef(new Power { Trigger = AfterHeroAttacks(new ArmorTask(8)) }));

            // ---------------------------------------------------------------------------------------- ETC_386 Zok Fogsnout
            // MINION 6 6/6 (Druid, Legendary): Battlecry: summon two {0}/{1} Quilboar (ETC_386t) with Taunt: 1/1, +1 Attack for each
            // Attack your hero gained this turn and +1 Health for each Armor (Wave9Rules); the hand card shows the numbers
            cards.Add("ETC_386", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int attack = 1 + Wave9Rules.AttackGainedThisTurn(controller), health = 1 + Wave9Rules.ArmorGainedThisTurn(controller);
                    for (int i = 0; i < 2; i++)
                    {
                        var fan = Summon(game, controller, source, "ETC_386t");
                        if (fan != null) { fan[GameTag.ATK] = attack; fan[GameTag.HEALTH] = health; }
                    }
                })
            })
            {
                Configure = card =>
                {
                    card.HistoryDisplay(GameTag.TAG_SCRIPT_DATA_NUM_1, ZokAttack);
                    card.HistoryDisplay(GameTag.TAG_SCRIPT_DATA_NUM_2, ZokHealth);
                }
            });
            cards.Add("ETC_386t", new CardDef());

            // ---------------------------------------------------------------------------------------- GDB_142 The Ceaseless Expanse
            // MINION 100 10/10 (Neutral, Legendary): costs (1) less for each time a card was drawn, played or destroyed (Wave9Rules.CeaselessCount).
            // Battlecry: destroy all other minions
            cards.Add("GDB_142", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(Wave9Rules.CeaselessCount),
                PowerTask = new DestroyTask(EntityType.ALLMINIONS_NOSOURCE)
            }) { Configure = card => card.ConsumesHistory = true });

            // ---------------------------------------------------------------------------------------- WORK_027 Dreamplanner Zephrys
            // MINION 3 3/2 (Neutral, Elemental, Legendary): Battlecry: choose a Travel Tour (Extravagant, Hectic, Modest) and get two random
            // cards of its fixed pool (the owner's notes: no game state is read)
            cards.Add("WORK_027", new CardDef(new Power
            {
                PowerTask = new DecisionBattlecryTask("wave9/WORK_027/v1",
                    new DiscoverThenContinueTask("WORK_027t2", "WORK_027t3", "WORK_027t1"),
                    new CustomTask(Tour))
            }));
            foreach (string id in new[] { "WORK_027t1", "WORK_027t2", "WORK_027t3" })
                cards.Add(id, new CardDef(new Power()) { Configure = card => card.Implemented = true });

            // ---------------------------------------------------------------------------------------- JAM_037 Elite Tauren Champion
            // MINION 5 5/5 (Neutral, Legendary): Finale: start a ROCK DUEL: the opponent gets the Molten Pick of ROCK (JAM_037t)
            cards.Add("JAM_037", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (FinaleRules.Active(source)) Give(controller.Opponent, source, Cards.FromId("JAM_037t"));
                })
            }));
            // JAM_037t SPELL (unplayable): at the end of its holder's turn, explode for its damage (script data 1, 8 to start) unless the
            // holder spent all their Mana: then it goes to the opponent with +2 damage (Wave9Rules.MoltenPick)
            cards.Add("JAM_037t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    SingleTask = Cust((game, controller, source, target) => Wave9Rules.MoltenPick(game, controller, (IPlayable)source))
                }
            }) { Configure = Unplayable });

            // ---------------------------------------------------------------------------------------- GDB_447 Farseer Nobundo
            // MINION 5 6/4 (Shaman, Draenei, Legendary): Deathrattle: open the Galaxy's Lens (GDB_136t) in its place
            cards.Add("GDB_447", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    if (controller.BoardZone.IsFull) return;
                    var lens = (BoardObject)Entity.FromCard(controller, Cards.FromId(Wave9Rules.Lens), new EntityData
                    {
                        [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
                    });
                    int position = source is Minion me ? Math.Min(me.LastBoardPosition, controller.BoardZone.SlotCount) : -1;
                    Generic.PlayLocation(controller, game, lens, position, automatic: true);
                })
            }));
            // GDB_136t LOCATION 5 (2 uses): Spellburst: absorb the spell's power (after the spell resolves its asset id goes to script data 1,
            // "Cast {0}."); using it casts the absorbed spell (random legal targets)
            cards.Add("GDB_136t", new CardDef(new Power
            {
                Trigger = SpellburstRules.Make((game, controller, source, spell) =>
                {
                    if (spell != null && spell.Card.Type == CardType.SPELL) source[GameTag.TAG_SCRIPT_DATA_NUM_1] = spell.Card.AssetId;
                }),
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.None,
                    TargetCondition = Wave9Rules.LensReady,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        Wave9Rules.CastCard(game, controller, source, Cards.FromAssetId(source[GameTag.TAG_SCRIPT_DATA_NUM_1]));
                    })
                }
            }) { Configure = card => card.Implemented = true });

            // ---------------------------------------------------------------------------------------- WON_027 Time-Lost Raptor
            // MINION 2 1/1 (Hunter, Beast): Echo. Battlecry: Adapt your Time-Lost Raptors (on the board, in the hand and in the deck: the
            // owner's ruling; one Adapt, its choice applied to each)
            cards.Add("WON_027", new CardDef(new Power { PowerTask = ComplexTask.Create(new CustomTask(Raptors), new AdaptTask(EntityType.STACK)) }));

            // ---------------------------------------------------------------------------------------- TOY_812 Pipsi Painthoof
            // MINION 7 4/4 (Paladin, Legendary): Deathrattle: summon a random Divine Shield minion, a random Rush minion and a random Taunt
            // minion from your deck (three different cards)
            cards.Add("TOY_812", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var keyword in new[] { GameTag.DIVINE_SHIELD, GameTag.RUSH, GameTag.TAUNT })
                    {
                        var pick = PickOne(game, controller.DeckZone.Where(p => p is Minion && p[keyword] != 0).ToList());
                        if (pick != null) Wave4M6CardsGen.SummonFromDeck(game, controller, source, pick, SummonSide.DEATHRATTLE);
                    }
                })
            }));

            // ---------------------------------------------------------------------------------------- DEEP_000 Summoning Ward
            // SPELL 3 (Mage, Secret): when your turn starts, summon a copy of your highest Cost minion (random among ties: the owner's ruling;
            // it does not trigger without a minion or with a full board)
            cards.Add("DEEP_000", new CardDef(new Power
            {
                Trigger = TriggerBuilder.Type(TriggerType.TURN_START)
                    .SetSecretTasks(Cust((game, controller, source, target) =>
                    {
                        var minions = controller.BoardZone.Where(m => !m.IsDead && !m.ToBeDestroyed && !m.Untouchable).ToList();
                        if (minions.Count == 0 || controller.BoardZone.IsFull) return;
                        int top = minions.Max(m => m.Cost);
                        var pick = PickOne(game, minions.Where(m => m.Cost == top).ToList());
                        new SummonCopyTask(EntityType.TARGET, side: SummonSide.RIGHT).Process(game, controller, pick, pick, new TaskStack { Playables = new List<IPlayable>() });
                    }))
                    .SetCondition(new SelfCondition(me => me.Controller.BoardZone.CountInteractable(m => !m.IsDead) > 0 && !me.Controller.BoardZone.IsFull))
                    .GetTrigger()
            }));

            // ---------------------------------------------------------------------------------------- TOY_373 Puzzlemaster Khadgar
            // MINION 6 5/5 (Mage, Legendary): Battlecry: equip the 0/6 Magic Wisdomball (TOY_373t)
            cards.Add("TOY_373", new CardDef(new Power { PowerTask = new WeaponTask("TOY_373t") }));
            // TOY_373t WEAPON 3 0/6: at the end of your turn, cast a random one of the ten helpful Mage spells that has a valid target (the
            // owner's ruling) and lose 1 Durability (Wave9Rules.Wisdomball)
            cards.Add("TOY_373t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) => Wave9Rules.Wisdomball(game, controller, source))
                }
            }));

            // ---------------------------------------------------------------------------------------- WW_010 Doctor Holli'dae
            // MINION 5 4/5 (Shaman, Legendary): Battlecry: if your deck started with no duplicates, equip the Staff of the Nine Frogs
            cards.Add("WW_010", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!Wave6L4CardsGen.StartedNoDuplicates(controller)) return;
                    new WeaponTask("WW_010t").Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                    var staff = controller.Hero.Weapon;
                    if (staff == null || staff.Card.Id != "WW_010t") return;
                    staff[GameTag.TAG_SCRIPT_DATA_NUM_1] = 0; // the first Frog is a 0/1 (the owner's notes: 0/1, 1/2 ... 8/9)
                    staff[GameTag.TAG_SCRIPT_DATA_NUM_2] = 1;
                })
            }) { Configure = card => card.ConsumesHistory = true });
            // WW_010t WEAPON 5 2/9: after your hero attacks, summon a {0}/{1} Frog with Taunt (WW_010hexfrog); each Frog is bigger by +1/+1
            cards.Add("WW_010t", new CardDef(new Power
            {
                Trigger = AfterHeroAttacks(Cust((game, controller, source, target) =>
                {
                    var frog = Summon(game, controller, source, "WW_010hexfrog", SummonSide.SPELL);
                    if (frog == null) return;
                    frog[GameTag.ATK] = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
                    frog[GameTag.HEALTH] = source[GameTag.TAG_SCRIPT_DATA_NUM_2];
                    source[GameTag.TAG_SCRIPT_DATA_NUM_1] = source[GameTag.TAG_SCRIPT_DATA_NUM_1] + 1;
                    source[GameTag.TAG_SCRIPT_DATA_NUM_2] = source[GameTag.TAG_SCRIPT_DATA_NUM_2] + 1;
                }))
            }));
            cards.Add("WW_010hexfrog", new CardDef());

            // ---------------------------------------------------------------------------------------- WW_026 Skarr, the Catastrophe
            // MINION 7 7/7 (Shaman, Elemental, Legendary): Battlecry: deal @ damage to all enemies (1, +1 for each turn in a row you've
            // played an Elemental: the owner's ruling; as VAC_442, this card's own play not counted); the hand card shows the number
            cards.Add("WW_026", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int damage = SkarrDamage((IPlayable)source);
                    foreach (var enemy in LivingEnemies(controller)) Generic.DamageCharFunc((IPlayable)source, enemy, damage, false);
                })
            }) { Configure = card => card.HistoryDisplay(GameTag.TAG_SCRIPT_DATA_NUM_1, SkarrDamage) });

            // ---------------------------------------------------------------------------------------- WW_0700 Reno, Lone Ranger
            // HERO 8 (Neutral, Legendary, 5 Armor): Battlecry: if your deck started with no duplicates, remove all enemy minions from the
            // game. Hero Power Reno's Handcannon (WW_0700p, the row's HERO_POWER)
            cards.Add("WW_0700", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!Wave6L4CardsGen.StartedNoDuplicates(controller)) return;
                    foreach (var minion in controller.Opponent.BoardZone.Interactable.ToArray())
                    {
                        if (ShrineRules.InterceptLeave(minion)) continue;
                        Generic.RemoveMinionFromGame(minion);
                    }
                })
            }) { Configure = card => card.ConsumesHistory = true });
            // WW_0700p HEROPOWER 2: shoot this turn's magic bullet (a random one of the seven, on its target); at the start of each of its
            // owner's turns the Hero Power swaps to a random bullet (the owner's ruling; Wave6Rules.RotateHeroPower)
            var rotates = (Action<Card>)(card => card.RotatesEachTurn = true);
            cards.Add("WW_0700p", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var bullet = Cards.FromId(PickOne(game, Wave9Rules.Bullets));
                    bullet.Power.PowerTask.Process(game, controller, source, target, stack);
                })
            }) { Configure = rotates });
            ISimpleTask Shot(ISimpleTask then) => ComplexTask.Create(new DamageTask(2, EntityType.TARGET), then);
            cards.Add("WW_0700p1", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Shot(Cust((game, controller, source, target) => controller.UsedMana -= Math.Min(2, controller.UsedMana)))
            }) { Configure = rotates });
            cards.Add("WW_0700p2", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power { PowerTask = Shot(new ArmorTask(4)) }) { Configure = rotates });
            cards.Add("WW_0700p3", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power { PowerTask = Shot(new DamageTask(1, EntityType.OP_MINIONS)) }) { Configure = rotates });
            cards.Add("WW_0700p4", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Shot(Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.BoardZone.Where(m => !m.IsDead && !m.ToBeDestroyed).ToList());
                    if (pick != null) Enchant(game, "WW_0700p4e1", source, pick);
                }))
            }) { Configure = rotates });
            cards.Add("WW_0700p4e1", PlusPlus(2));
            cards.Add("WW_0700p5", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Shot(Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, HeroPool(source, controller, CardType.SPELL, c => true)))))
            }) { Configure = rotates });
            cards.Add("WW_0700p6", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Shot(Cust((game, controller, source, target) => SummonRandomOf(game, controller, source, 3)))
            }) { Configure = rotates });
            cards.Add("WW_0700p7", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power { PowerTask = Shot(new DrawTask(1)) }) { Configure = rotates });

            // ---------------------------------------------------------------------------------------- ETC_387 Rhythm and Roots
            // SPELL 4 (Druid, Choose One, Secretly): in 2 turns summon three 5/5 Ancients, or in 4 turns three 8/8 Giants (the objective
            // ETC_387t, which shows the opponent only "Rhythm and Roots")
            cards.Add("ETC_387", new CardDef());
            cards.Add("ETC_387b", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Plant(game, controller, source, false)) }));
            cards.Add("ETC_387c", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Plant(game, controller, source, true)) }));
            cards.Add("ETC_387t", new CardDef { Configure = card => ObjectiveRules.Declare(card, 2, Cust(RootsArrive), ownerEnd: false) });
            cards.Add("ETC_387ct", new CardDef());

            // ---------------------------------------------------------------------------------------- ETC_210 Climactic Necrotic Explosion
            // SPELL 10 (Death Knight, Legendary): Lifesteal. Deal {0} damage. Summon {1} {2}/{3} Souls: the card's script data 1 to 4 (6, 3,
            // 2, 2 to start; each Corpse spent raises one at random: Wave9Rules.CorpsesSpent). The Soul is ETC_522t (the row the card's
            // related-card tag names, Screaming Banshee's Soul)
            cards.Add("ETC_210", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter victim) Dmg(source, victim, source[GameTag.TAG_SCRIPT_DATA_NUM_1], true);
                    int souls = Math.Min(7, source[GameTag.TAG_SCRIPT_DATA_NUM_2]), attack = source[Wave9Rules.ScriptData3], health = source[Wave9Rules.ScriptData4];
                    for (int i = 0; i < souls && !controller.BoardZone.IsFull; i++)
                    {
                        var soul = Summon(game, controller, source, "ETC_522t", SummonSide.SPELL);
                        if (soul != null) { soul[GameTag.ATK] = attack; soul[GameTag.HEALTH] = health; }
                    }
                })
            }));

            // ---------------------------------------------------------------------------------------- ETC_207 Barrel of Monkeys
            // SPELL 2 (Hunter): summon a 1/4 Monkey with Taunt; it comes back to the hand in its next stage (3, 2, then the last Monkey), as a
            // Drink. The Monkey is the owner-approved stand-in TU5_CS2_127 (the retail token has no row)
            Wave4M16CardsGen.AddDrink(cards, new[] { "ETC_207", "ETC_207t", "ETC_207t2" }, null,
                (game, controller, source, target) => Summon(game, controller, source, "TU5_CS2_127", SummonSide.SPELL));
            cards.Add("TU5_CS2_127", new CardDef());

            // ---------------------------------------------------------------------------------------- the Plague cards (TITANS, Death Knight)
            // TTN_450 MINION 2 3/2: Deathrattle: shuffle two random Plagues into your opponent's deck
            cards.Add("TTN_450", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) Wave9Rules.ShuffleRandomPlague(game, controller, source);
                })
            }));
            // TTN_454 SPELL 2: deal 3 damage; shuffle two random Plagues into your opponent's deck
            cards.Add("TTN_454", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter victim) Dmg(source, victim, 3, true);
                    for (int i = 0; i < 2; i++) Wave9Rules.ShuffleRandomPlague(game, controller, source);
                })
            }));
            // TTN_455 MINION 4 4/3: Battlecry: destroy a Plague in your opponent's deck to deal 3 damage to all enemy minions
            cards.Add("TTN_455", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var plague = PickOne(game, controller.Opponent.DeckZone.Where(p => Wave9Rules.Plagues.Contains(p.Card.Id)).ToList());
                    if (plague == null) return;
                    Wave4M13CardsGen.DestroyCard(game, plague);
                    foreach (var enemy in controller.Opponent.BoardZone.Where(m => !m.IsDead && !m.ToBeDestroyed && !m.Untouchable).ToArray())
                        Generic.DamageCharFunc((IPlayable)source, enemy, 3, false);
                })
            }));
            // TTN_459 MINION 11 8/8: Rush, Reborn. Costs (1) less for each Plague shuffled into the enemy deck this game (by your cards)
            cards.Add("TTN_459", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => p.Controller[Wave9Rules.PlaguesShuffled]) }));
            // TTN_736 WEAPON 1 1/3: after your hero attacks, shuffle a random Plague into your opponent's deck
            cards.Add("TTN_736", new CardDef(new Power { Trigger = AfterHeroAttacks(Cust((game, controller, source, target) => Wave9Rules.ShuffleRandomPlague(game, controller, source))) }));
            // TTN_850 MINION 4 4/4 (Legendary): Battlecry: shuffle all three Plagues into your opponent's deck; Plagues they draw this game
            // are unending (TTN_850e1 on the opponent: a Plague cast when drawn goes back into the deck)
            cards.Add("TTN_850", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (string id in Wave9Rules.Plagues) Wave9Rules.ShufflePlague(game, controller, source, id);
                    if (controller.Opponent.AppliedEnchantments?.Any(e => e.Card.Id == Wave9Rules.Unending) != true)
                        Enchant(game, Wave9Rules.Unending, source, controller.Opponent);
                })
            }));
            cards.Add("TTN_850e1", new CardDef(new Power { Enchant = new Enchant() }));
            // The Plagues (Casts When Drawn; their controller is the player who draws them): take 2 damage, then Blood restores 2 Health to
            // the enemy hero, Unholy summons a 2/2 Undead for the opponent (the owner-approved stand-in ICC_900t, Ghoul), Frost makes the
            // next card cost (1) more (TTN_450e on the player, up to 10 of them)
            cards.Add("TTN_450t", Plague(Cust((game, controller, source, target) =>
            {
                PlagueStart(game, controller, source);
                new HealTask(2, EntityType.OP_HERO).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                Wave9Rules.PlagueEnds(game, controller, source);
            })));
            cards.Add("TTN_450t2", Plague(Cust((game, controller, source, target) =>
            {
                PlagueStart(game, controller, source);
                SummonFor(game, controller, source, "ICC_900t");
                Wave9Rules.PlagueEnds(game, controller, source);
            })));
            cards.Add("TTN_450t3", Plague(Cust((game, controller, source, target) =>
            {
                PlagueStart(game, controller, source);
                if ((controller.AppliedEnchantments?.Count(e => e.Card.Id == "TTN_450e") ?? 0) < 10) Enchant(game, "TTN_450e", source, controller);
                Wave9Rules.PlagueEnds(game, controller, source);
            })));
            AddZilliax(cards);

            // ---------------------------------------------------------------------------------------- TOY_524 Game Master Nemsy
            // MINION 5 3/6 (Warlock, Legendary): Battlecry: draw a Demon (she stays connected to that card, Wave9Rules.NemsyLink, also when it
            // is replaced in the hand). Deathrattle: the connected card, if it is a minion still in the hand, leaves the hand and takes her
            // place on the board (the owner's ruling: put into play, not played; she does not go anywhere)
            cards.Add("TOY_524", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p.Card.IsRace(Race.DEMON));
                    if (drawn != null) source[Wave9Rules.NemsyLink] = drawn.Id;
                }),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int id = source[Wave9Rules.NemsyLink];
                    if (id == 0 || controller.BoardZone.IsFull || !game.IdEntityDic.TryGetValue(id, out var linked)
                        || !(linked is Minion minion) || minion.Zone != controller.HandZone) return;
                    var stack = new TaskStack { Playables = new List<IPlayable> { minion } };
                    new RemoveFromHand(EntityType.STACK).Process(game, controller, source, null, stack);
                    new SummonTask(SummonSide.DEATHRATTLE, removeFromStack: true).Process(game, controller, source, null, stack);
                })
            }));

            // ---------------------------------------------------------------------------------------- BOT_914 Whizbang the Wonderful
            // MINION 4 4/5 (Neutral, Legendary): you start the game with one of Whizbang's Wonderful Decks (Wave9Whizbang.PrepareStartingDecks);
            // otherwise (generated, or in a Solo Adventure) a plain 4/5
            cards.Add("BOT_914", new CardDef());
            cards.Add("TTN_450e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.AddCost(1))
                {
                    Restless = true,
                    Condition = new SelfCondition(AnyCard),
                    RemoveTrigger = (TriggerType.PLAY_CARD, new SelfCondition(AnyCard))
                }
            }));
        }

        /// <summary>
        /// TOY_330 Zilliax Deluxe 3000 (the owner's rules): the deck card is customized while building the deck (DeckbuildingRules.Zilliax:
        /// two different Modules and an art piece); in the game it is the combined card (GeneratedDefinitionRules.Zilliax). The Modules'
        /// effects below are its parts' (Recursive Module shuffles the combined card).
        /// </summary>
        private static void AddZilliax(Dictionary<string, CardDef> cards)
        {
            foreach (string id in GeneratedDefinitionRules.ZilliaxArt)
                cards.Add(id, new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.ExcludeFromLegacyRandomPools = true; } });
            // Recursive Module 1 1/1: Deathrattle: shuffle this into your deck
            cards.Add("TOY_330t92", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                    Generic.ShuffleIntoDeck(controller, source, Entity.FromCard(controller, source.Card, new EntityData
                    {
                        [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
                    })))
            }));
            // Haywire Module 2 4/4: at the end of your turn, deal 3 damage to your hero
            cards.Add("TOY_330t93", new CardDef(new Power { Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new DamageTask(3, EntityType.HERO) } }));
            // Power Module 2 1/3: at the start of your turn, double this minion's Attack (TOY_330t94e, +its Attack)
            cards.Add("TOY_330t94", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Minion me && me.AttackDamage > 0) Enchant(game, "TOY_330t94e", source, me, me.AttackDamage);
                    })
                }
            }));
            cards.Add("TOY_330t94e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true } }));
            // Pylon Module 3 2/2: your other minions have +1 Attack (TOY_330t95e1)
            cards.Add("TOY_330t95", new CardDef(new Power { Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, "TOY_330t95e1") }));
            cards.Add("TOY_330t95e1", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // Virus Module 4 2/5: Elusive, Poisonous (row tags); Perfect Module 5 3/2: Divine Shield, Taunt, Lifesteal, Rush (row tags)
            cards.Add("TOY_330t96", new CardDef(new Power()) { Configure = card => card.Implemented = true });
            cards.Add("TOY_330t99", new CardDef(new Power()) { Configure = card => card.Implemented = true });
            // Twin Module 4 3/3: Battlecry: summon a copy of this
            cards.Add("TOY_330t97", new CardDef(new Power { PowerTask = new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT) }));
            // Ticking Module 4 1/3: costs (1) less for each friendly minion
            cards.Add("TOY_330t98", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => p.Controller.BoardZone.Count) }));
        }

        private static CardDef Plague(ISimpleTask effect) => new CardDef(new Power { PowerTask = effect, TopdeckTask = effect });

        private static void Unplayable(Card card)
        {
            card.Implemented = true;
            card.PlayRequirements[PlayReq.REQ_MINIMUM_ENEMY_MINIONS] = 99;
        }

        /// <summary>Zok's {0}: 1 + the Attack the hero gained this turn.</summary>
        private static int ZokAttack(IPlayable p) => 1 + Wave9Rules.AttackGainedThisTurn(p.Controller);

        /// <summary>Zok's {1}: 1 + the Armor the hero gained this turn.</summary>
        private static int ZokHealth(IPlayable p) => 1 + Wave9Rules.ArmorGainedThisTurn(p.Controller);

        /// <summary>Skarr's damage: 1 + the turns in a row the player has played an Elemental (Skarr's own play not counted).</summary>
        private static int SkarrDamage(IPlayable p) => 1 + Wave6L1ACardsGen.OtherElementalStreak(p);
    }
}
