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
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M17CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H3: Starships and Starship Pieces (Actions/StarshipRules: a dying Piece builds a Dormant-like Starship that can be
    /// launched for 5 Mana). A Piece is written twice from one body: its own card (what it does on the board) and its enchantment row (what
    /// the launched Starship gets: keywords, triggers, Deathrattles); effects that happen at the launch (the Battlecries that "also trigger
    /// on launch", "when this is launched") are declared with StarshipRules.DeclarePiece. Comments: id, type, cost/attack/health, the effect.
    /// </summary>
    public static class Wave5H3StarshipCardsGen
    {
        // An explicit static constructor: the static Follow fields below must register before AddAll runs (without it the type is
        // beforefieldinit and the fields initialise at their first use in play, after the snapshot registry was built).
        static Wave5H3StarshipCardsGen() { }

        private const int Arcane = 1;
        private static readonly GameTag Terran = (GameTag)3458;

        private static Minion Host(IEntity e) => e is Enchantment en ? en.Target as Minion : e as Minion;

        private static bool IsTerran(Card c) => c != null && c[Terran] == 1;

        private static Dictionary<PlayReq, int> OptionalEnemyPieceTarget => Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET);

        private static void ArmorFor(Game game, Controller controller, IEntity source, int amount)
        {
            if (amount > 0) Do(new ArmorTask(amount), game, controller, source);
        }

        private static ISimpleTask GainArmor(int amount) => Cust((game, controller, source, target) => ArmorFor(game, controller, source, amount));

        private static void DamageAllEnemies(IEntity source, Controller controller, int amount, bool minionsOnly = false)
        {
            foreach (var e in EnemyCharacters(controller).ToArray())
                if (!(minionsOnly && e is Hero) && !(e is Minion m && m.Untouchable)) Dmg(source, e, amount, false);
        }

        private static void DestroyRandomEnemyMinion(Game game, Controller controller, IEntity source)
        {
            var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
            if (pick != null) Do(new DestroyTask(EntityType.TARGET), game, controller, source, pick);
        }

        private static void GainPerOtherMinion(Game game, Controller controller, IEntity source, Minion host)
        {
            if (host == null) return;
            int n = controller.BoardZone.Count(m => m != host && !m.Untouchable);
            for (int i = 0; i < n; i++) Enchant(game, "SC_405e", source, host);
        }

        private static readonly string[] StarportPieces = { "SC_403a", "SC_403b", "SC_403c", "SC_403d", "SC_403f" };

        private static void SummonStarportPiece(Game game, Controller controller, IEntity source) =>
            Summon(game, controller, source, StarportPieces[game.Random.Next(StarportPieces.Length)], SummonSide.SPELL);

        private static void SummonMarines(Game game, Controller controller, IEntity source, int count)
        {
            for (int i = 0; i < count; i++) Summon(game, controller, source, "SC_403t", SummonSide.SPELL);
        }

        private static readonly Action<Game, Controller, IEntity, IPlayable, int[]> SchematicFollow = Follow("GDB_102", (game, controller, source, chosen, data) =>
        {
            if (chosen != null) Enchant(game, "SW_060t", source, chosen);
        });

        private static Card[] OtherClassPieces(Controller controller, IEntity source) =>
            FamilyPool(source, CardType.MINION, c => StarshipRules.IsPiece(c) && c.Class != controller.HeroClass && c.Class != CardClass.NEUTRAL);

        // A piece's body, written for the card (ench false) and for its enchantment row (ench true).
        private static CardDef Piece(string id, string enchantmentId, Func<bool, Power> body, Action<Game, Controller, Minion> onLaunch = null)
        {
            StarshipRules.DeclarePiece(id, enchantmentId, onLaunch);
            var power = body(false);
            bool empty = power.Trigger == null && power.Aura == null && power.DeathrattleTask == null && power.PowerTask == null && power.Enchant == null;
            return empty ? new CardDef() : new CardDef(power);
        }

        private static CardDef PieceRow(Func<bool, Power> body, params IEffect[] keywords)
        {
            var power = body(true);
            if (keywords.Length > 0) power.Enchant = new Enchant(keywords);
            return new CardDef(power);
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ---- the framework's rows: Starship forms by class, the stats tracker and the "being built" marker
            foreach (var ship in new[] { "GDB_100t2", "GDB_100t4", "GDB_100t5", "GDB_100t6", "GDB_100t7", "GDB_100t8", "GDB_100t9", "SC_999t" })
                cards.Add(ship, new CardDef());
            // GDB_100e1 ENCHANTMENT: the stats of the Pieces that died (script data: Attack, Health)
            cards.Add(StarshipRules.TrackerId, ScriptStats);
            // GDB_100e3 ENCHANTMENT (invisible): the Starship is being built (the Dormant condition it waits on until it is launched)
            cards.Add(StarshipRules.AssemblyId, new CardDef(new Power { Enchant = new Enchant() }));

            // GDB_100 MINION 4/3/? (Neutral, Rare): Taunt. Deathrattle: gain 4 Armor. Starship Piece
            cards.Add("GDB_100", Piece("GDB_100", "GDB_100e", ench => new Power { DeathrattleTask = GainArmor(4) }));
            cards.Add("GDB_100e", PieceRow(ench => new Power { DeathrattleTask = GainArmor(4) }, Effects.TauntEff));
            // GDB_100a/b/c SPELL (the Exodar's Protocols)
            // Emergency Repairs: gain Armor equal to the Starship's Health, twice
            cards.Add("GDB_100a", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var ship = StarshipRules.LastLaunched(controller);
                    if (ship == null) return;
                    for (int i = 0; i < 2; i++) ArmorFor(game, controller, source, Math.Max(0, ship.Health));
                })
            }));
            // Offensive Formation: deal damage equal to the Starship's Attack randomly split between all enemies
            cards.Add("GDB_100b", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var ship = StarshipRules.LastLaunched(controller);
                    if (ship == null) return;
                    int damage = Math.Max(0, ship.AttackDamage);
                    for (int i = 0; i < damage; i++) DamageRandomEnemy(game, controller, source, 1, false);
                })
            }));
            // Crew Transport: get copies of all of the Starship's Pieces; set their Costs to (1)
            cards.Add("GDB_100c", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var ship = StarshipRules.LastLaunched(controller);
                    if (ship == null) return;
                    foreach (var piece in StarshipRules.PiecesOf(ship))
                    {
                        var copy = AddCardToHand(controller, piece);
                        if (copy != null) Enchant(game, "AV_147e", source, copy);
                    }
                })
            }));

            // GDB_101 MINION 2/2/? (Neutral, Common): Divine Shield. Starship Piece
            cards.Add("GDB_101", Piece("GDB_101", "GDB_101e", ench => new Power()));
            cards.Add("GDB_101e", PieceRow(ench => new Power(), new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1)));

            // GDB_102 SPELL 1 (Rogue, Rare): Discover a Starship Piece from another class; it costs (1) less (SW_060t)
            cards.Add("GDB_102", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, OtherClassPieces(controller, source)), SchematicFollow))
            }));

            // GDB_103 MINION 2/1/? (Druid, Common): Elusive. Your first spell each turn costs (1) less. Starship Piece
            Func<bool, Power> cloak = ench => new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
                {
                    Restless = true,
                    Condition = new SelfCondition(me => me is Spell && !me.Controller.CardsPlayedThisTurn.Any(c => c.Type == CardType.SPELL))
                }
            };
            cards.Add("GDB_103", Piece("GDB_103", "GDB_103e", cloak));
            cards.Add("GDB_103e", PieceRow(cloak, Effects.CantBeTargetedBySpellsAndHeroPowers));
            cards.Add("GDB_103e2", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) }));

            // GDB_104 MINION 3/2/? (Warlock, Rare): Spellburst: deal this minion's Attack damage to 2 random enemy minions. Starship Piece
            Func<bool, Power> felfire = ench => new Power
            {
                Trigger = SpellburstRules.Make((game, controller, source, spell) =>
                {
                    var host = Host(source);
                    if (host == null) return;
                    int damage = Math.Max(0, host.AttackDamage);
                    var pool = controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList();
                    for (int i = 0; i < 2 && pool.Count > 0; i++)
                    {
                        var pick = PickOne(game, pool);
                        pool.Remove(pick);
                        Dmg(host, pick, damage, false);
                    }
                })
            };
            cards.Add("GDB_104", Piece("GDB_104", "GDB_104e", felfire));
            cards.Add("GDB_104e", PieceRow(felfire));

            // GDB_105 MINION 3/2/? (Demon Hunter, Common): Rush, Windfury. Starship Piece
            cards.Add("GDB_105", Piece("GDB_105", "GDB_105e", ench => new Power()));
            cards.Add("GDB_105e", PieceRow(ench => new Power(), Effects.Rush, Effects.Windfury));

            // GDB_106 MINION 2/3/? (Death Knight, Epic): Spellburst: trigger a random friendly minion's Deathrattle. Starship Piece
            Func<bool, Power> guiding = ench => new Power
            {
                Trigger = SpellburstRules.Make((game, controller, source, spell) =>
                {
                    var pick = PickOne(game, controller.BoardZone.Where(m => m.HasDeathrattle && !m.Untouchable && !Dead(m)).ToList());
                    if (pick != null) TriggerDeathrattleOf(game, pick);
                })
            };
            cards.Add("GDB_106", Piece("GDB_106", "GDB_106e", guiding));
            cards.Add("GDB_106e", PieceRow(guiding));

            // GDB_107 MINION 3/2/? (Hunter, Epic): after your opponent plays a minion, attack it. Starship Piece
            Func<bool, Power> claw = ench => new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var attacker = Host(source);
                        var victim = (target ?? EventSource(game)) as Minion;
                        if (attacker == null || victim == null || Dead(attacker) || Dead(victim) || attacker.Zone != controller.BoardZone || victim.Zone != controller.Opponent.BoardZone) return;
                        game.TaskQueue.StartEvent();
                        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, attacker, victim, new TaskStack { Playables = new List<IPlayable>() });
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                    })
                }
            };
            cards.Add("GDB_107", Piece("GDB_107", "GDB_107e", claw));
            cards.Add("GDB_107e", PieceRow(claw));

            // GDB_108 MINION 3/3/? (Druid, Rare): after you cast an Arcane spell, recast it (random targets). Starship Piece
            Func<bool, Power> reactor = ench => new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var host = Host(source);
                        var spell = (target ?? EventSource(game)) as Spell;
                        if (host == null || spell == null || spell.Card[GameTag.SPELL_SCHOOL] != Arcane || host[StarshipRules.Busy] != 0) return;
                        host[StarshipRules.Busy] = 1;
                        try { Recast(game, controller, spell.Card, 0, null, false); }
                        finally { host[StarshipRules.Busy] = 0; }
                    })
                }
            };
            cards.Add("GDB_108", Piece("GDB_108", "GDB_108e", reactor));
            cards.Add("GDB_108e", PieceRow(reactor));

            // GDB_109 MINION 2/3/? (Warlock, Common): Lifesteal. Starship Piece
            cards.Add("GDB_109", Piece("GDB_109", "GDB_109e", ench => new Power()));
            cards.Add("GDB_109e", PieceRow(ench => new Power(), Effects.Lifesteal));

            // GDB_110 MINION 2/2/? (Demon Hunter, Rare): after this attacks, give your other minions +1 Attack (GDB_110e2). Starship Piece
            Func<bool, Power> battery = ench => new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = ench ? TriggerSource.ENCHANTMENT_TARGET : TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var host = Host(source);
                        foreach (var m in controller.BoardZone.Where(m => m != host && !m.Untouchable).ToArray()) Enchant(game, "GDB_110e2", source, m);
                    })
                }
            };
            cards.Add("GDB_110", Piece("GDB_110", "GDB_110e", battery));
            cards.Add("GDB_110e", PieceRow(battery));
            cards.Add("GDB_110e2", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));

            // GDB_111 MINION 2/2/? (Hunter, Rare): Deathrattle: deal damage equal to this minion's Attack to a random enemy. Starship Piece
            Func<bool, Power> biopod = ench => new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                    DamageRandomEnemy(game, controller, source, Math.Max(0, Host(source)?.AttackDamage ?? 0), false))
            };
            cards.Add("GDB_111", Piece("GDB_111", "GDB_111e", biopod));
            cards.Add("GDB_111e", PieceRow(biopod));

            // GDB_112 MINION 3/2/? (Death Knight, Rare): Deathrattle: summon a minion with Cost equal to this minion's Attack (up to 10). Starship Piece
            Func<bool, Power> spire = ench => new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int cost = Math.Min(10, Math.Max(0, (Host(source)?.AttackDamage) ?? 0));
                    var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost));
                    if (pick != null) Summon(game, controller, source, pick.Id, SummonSide.DEATHRATTLE);
                })
            };
            cards.Add("GDB_112", Piece("GDB_112", "GDB_112e", spire));
            cards.Add("GDB_112e", PieceRow(spire));

            // GDB_120 MINION 7/6/? (Neutral, Legendary): Battlecry: if you're building a Starship, launch it and choose a Protocol
            cards.Add("GDB_120", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (StarshipRules.LaunchFree(controller) == null) return;
                    var protocols = new[] { Cards.FromId("GDB_100a"), Cards.FromId("GDB_100b"), Cards.FromId("GDB_100c") };
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.CAST, protocols, null);
                })
            }));

            // GDB_124 SPELL 6 (Warlock, Rare): in 2 turns, summon two 6/6 Demons with Taunt. If you're building a Starship, summon them now
            cards.Add("GDB_124", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (StarshipRules.IsBuilding(controller))
                    {
                        for (int i = 0; i < 2; i++) Summon(game, controller, source, "GDB_124t2", SummonSide.SPELL);
                        return;
                    }
                    ObjectiveRules.Install((Spell)Entity.FromCard(controller, Cards.FromId("GDB_124t")));
                })
            }));
            cards.Add("GDB_124t", new CardDef
            {
                Configure = card => ObjectiveRules.Declare(card, 2,
                    Cust((game, controller, source, target) =>
                    {
                        for (int i = 0; i < 2; i++) Summon(game, controller, source, "GDB_124t2", SummonSide.SPELL);
                    }), ownerEnd: false)
            });
            cards.Add("GDB_124t2", new CardDef());

            // GDB_130 MINION 2/2/3 (Neutral, Common): Taunt. Battlecry: if you're building a Starship, gain +2/+2 (GDB_130e)
            cards.Add("GDB_130", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (StarshipRules.IsBuilding(controller)) Enchant(game, "GDB_130e", source, source);
                })
            }));
            cards.Add("GDB_130e", PlusPlus(2));

            // GDB_340 MINION 5/4/5 (Neutral, Epic): Tradeable. Battlecry: destroy an enemy Starship or Starship Piece
            cards.Add("GDB_340", new CardDef(OptionalEnemyPieceTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m && !m.ToBeDestroyed && !m.IsDead)
                    {
                        if (StarshipRules.IsShipCard(m.Card) && m.IsDormant) StarshipRules.Destroy(m);
                        else m.Destroy();
                    }
                })
            }) { Configure = card => card.SourceTargetingPredicate = (_, t) => t is Minion m && (StarshipRules.IsPiece(m.Card) || StarshipRules.IsShipCard(m.Card)) });

            // GDB_465 SPELL 3 (Rogue, Common): deal $5 damage to an undamaged character. Costs (1) if you're building a Starship
            cards.Add("GDB_465", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_UNDAMAGED_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Dmg(source, c, 5);
                }),
                Aura = new AdaptiveCostEffect(p => StarshipRules.IsBuilding(p.Controller) ? 2 : 0)
            }));

            // GDB_466 MINION 5/5/? (Rogue, Legendary): Starship Piece. When this is launched, summon a copy of the Starship
            cards.Add("GDB_466", Piece("GDB_466", "GDB_466e", ench => new Power(), (game, controller, ship) =>
            {
                if (!controller.BoardZone.IsFull) Do(new SummonCopyTask(EntityType.TARGET), game, controller, ship, ship);
            }));
            cards.Add("GDB_466e", Plain());

            // GDB_474 SPELL 3 (Demon Hunter, Rare): draw 2 cards. If you're building a Starship, they cost (2) less (DMF_054e)
            cards.Add("GDB_474", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool building = StarshipRules.IsBuilding(controller);
                    for (int i = 0; i < 2; i++)
                    {
                        var drawn = Generic.Draw(controller);
                        if (building && drawn != null && drawn.Zone == controller.HandZone) Enchant(game, "DMF_054e", source, drawn);
                    }
                })
            }));

            // GDB_476 SPELL 4 (Death Knight, Common): destroy a minion. If you're building a Starship, also destroy a random neighbor
            cards.Add("GDB_476", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Minion neighbour = StarshipRules.IsBuilding(controller) ? PickOne(game, m.GetAdjacentMinions().Where(n => !Dead(n)).ToList()) : null;
                    Do(new DestroyTask(EntityType.TARGET), game, controller, source, m);
                    if (neighbour != null && !Dead(neighbour)) Do(new DestroyTask(EntityType.TARGET), game, controller, source, neighbour);
                })
            }));

            // GDB_845 SPELL 2 (Hunter, Rare): deal $3 damage to a minion. If you're building a Starship, also damage its neighbors
            cards.Add("GDB_845", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    var neighbours = StarshipRules.IsBuilding(controller) ? m.GetAdjacentMinions() : new Minion[0];
                    Dmg(source, m, 3);
                    foreach (var n in neighbours) Dmg(source, n, 3);
                })
            }));

            // GDB_856 MINION 3/3/? (Druid, Legendary): Battlecry: if you're building a Starship, get 3 different Arcane spells; they cost (2) less
            cards.Add("GDB_856", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!StarshipRules.IsBuilding(controller)) return;
                    foreach (var spell in Offer(game, PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c[GameTag.SPELL_SCHOOL] == Arcane && !c.IsUngeneratedQuest && !c.HideStat)))
                    {
                        var added = AddCardToHand(controller, spell);
                        if (added != null) Enchant(game, "DMF_054e", source, added);
                    }
                })
            }));

            // GDB_876 MINION 3/2/? (Rogue, Common): Battlecry: get a random Starship Piece from another class
            cards.Add("GDB_876", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    AddRandomToHand(game, controller, source, OtherClassPieces(controller, source)))
            }));

            // SC_400 HERO 7 (Neutral, Legendary): Battlecry: relaunch every Starship that you launched this game (hero power SC_400p)
            cards.Add("SC_400", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => StarshipRules.Relaunch(controller, source))
            }));
            // SC_400p HEROPOWER 2: summon a 2/2 Marine with Taunt. Give your Terran minions +2 Attack (SC_400e)
            cards.Add("SC_400p", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "SC_403t", SummonSide.SPELL);
                    foreach (var m in controller.BoardZone.Where(m => IsTerran(m.Card) && !m.Untouchable).ToArray()) Enchant(game, "SC_400e", source, m);
                })
            }));
            cards.Add("SC_400e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            cards.Add("SC_403t", new CardDef());

            // SC_401 MINION 1/1/? (Neutral, Rare, Mech): Battlecry: your next Starship launch costs (2) less
            cards.Add("SC_401", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => StarshipRules.DiscountNextLaunch(controller, 2)) }));

            // SC_403 LOCATION 2: summon a 2/1 Starship Piece with an effect when launched (Viking, Liberator, Raven, Banshee or Medivac)
            cards.Add("SC_403", LocationNoTarget((game, controller, source, target) => SummonStarportPiece(game, controller, source)));
            // SC_403a MINION 1/2/1 (Mech): Starship Piece. When this is launched, gain 5 Armor
            cards.Add("SC_403a", Piece("SC_403a", "SC_403ae", ench => new Power(), (game, controller, ship) => ArmorFor(game, controller, ship, 5)));
            cards.Add("SC_403ae", Plain());
            // SC_403b MINION 1/2/1 (Mech): Starship Piece. When this is launched, deal 2 damage to all enemy minions
            cards.Add("SC_403b", Piece("SC_403b", "SC_403be", ench => new Power(), (game, controller, ship) =>
            {
                foreach (var m in controller.Opponent.BoardZone.Where(m => !m.Untouchable && !Dead(m)).ToArray()) Dmg(ship, m, 2, false);
            }));
            cards.Add("SC_403be", Plain());
            // SC_403c MINION 1/2/1 (Mech): Starship Piece. When this is launched, gain 2 random Bonus Effects
            cards.Add("SC_403c", Piece("SC_403c", "SC_403ce", ench => new Power(), (game, controller, ship) => BonusEffects.GiveRandom(ship, ship, 2)));
            cards.Add("SC_403ce", Plain());
            // SC_403d MINION 1/2/1 (Mech): Starship Piece. When this is launched, deal 3 damage to a random enemy
            cards.Add("SC_403d", Piece("SC_403d", "SC_403de", ench => new Power(), (game, controller, ship) => DamageRandomEnemy(game, controller, ship, 3, false)));
            cards.Add("SC_403de", Plain());
            // SC_403f MINION 1/2/1 (Mech): Starship Piece. When this is launched, summon two 2/2 Marines with Taunt
            cards.Add("SC_403f", Piece("SC_403f", "SC_403fe", ench => new Power(), (game, controller, ship) => SummonMarines(game, controller, ship, 2)));
            cards.Add("SC_403fe", Plain());

            // SC_404 SPELL 3 (Paladin, Common): summon two 2/2 Marines with Taunt. Your next Starship launch costs (2) less
            cards.Add("SC_404", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    SummonMarines(game, controller, source, 2);
                    StarshipRules.DiscountNextLaunch(controller, 2);
                })
            }));

            // SC_405 MINION 2/1/? (Paladin, Rare, Mech): Starship Piece. Battlecry: gain +1/+1 for each other friendly minion. Also triggers on launch
            StarshipRules.DeclarePiece("SC_405", "SC_405te", (game, controller, ship) => GainPerOtherMinion(game, controller, ship, ship));
            cards.Add("SC_405", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => GainPerOtherMinion(game, controller, source, source as Minion)) }));
            cards.Add("SC_405e", PlusPlus(1));
            cards.Add("SC_405te", Plain());

            // SC_406 MINION 4/3/? (Warrior, Rare, Mech): Starship Piece. Battlecry: destroy a random enemy minion. Also triggers on launch
            StarshipRules.DeclarePiece("SC_406", "SC_406e", (game, controller, ship) => DestroyRandomEnemyMinion(game, controller, ship));
            cards.Add("SC_406", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => DestroyRandomEnemyMinion(game, controller, source)) }));
            cards.Add("SC_406e", Plain());

            // SC_407 SPELL 1 (Shaman, Common): set a minion's Health to 1 (SC_407e). Your next Starship launch costs (2) less
            cards.Add("SC_407", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m) Enchant(game, "SC_407e", source, m);
                    StarshipRules.DiscountNextLaunch(controller, 2);
                })
            }));
            cards.Add("SC_407e", new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(1)) }));

            // SC_408 MINION 4/6/2 (Neutral, Common): Stealth. Battlecry: if you're building a Starship, destroy the lowest-Cost card in your opponent's hand
            cards.Add("SC_408", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!StarshipRules.IsBuilding(controller)) return;
                    var hand = controller.Opponent.HandZone.ToList();
                    if (hand.Count == 0) return;
                    int lowest = hand.Min(c => c.Cost);
                    var pick = PickOne(game, hand.Where(c => c.Cost == lowest).ToList());
                    if (pick == null) return;
                    controller.Opponent.HandZone.Remove(pick);
                    controller.Opponent.GraveyardZone.Add(pick);
                })
            }));

            // SC_409 MINION 2/1/? (Shaman, Common, Mech): Starship Piece. Battlecry: deal 1 damage to all enemies. Also triggers on launch
            StarshipRules.DeclarePiece("SC_409", "SC_409e", (game, controller, ship) => DamageAllEnemies(ship, controller, 1));
            cards.Add("SC_409", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => DamageAllEnemies(source, controller, 1)) }));
            cards.Add("SC_409e", Plain());

            // SC_410 SPELL 3 (Neutral, Terran, Common): draw 2 Terran cards. Summon a 2/1 Starship Piece with an effect when launched
            cards.Add("SC_410", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) DrawWhere(game, controller, p => IsTerran(p.Card));
                    SummonStarportPiece(game, controller, source);
                })
            }));

            // SC_411 SPELL 1 (Warrior, Common): deal $2 damage and gain 2 Armor. Your next Starship launch costs (2) less
            cards.Add("SC_411", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Dmg(source, c, 2);
                    ArmorFor(game, controller, source, 2);
                    StarshipRules.DiscountNextLaunch(controller, 2);
                })
            }));

            // SC_412 MINION 4/4/4 (Paladin, Rare, Mech): your other minions have +1 Attack (SC_412e1). Becomes the Hellbat (+2 Attack and Rush) once you launched a Starship
            cards.Add("SC_412", new CardDef(new Power { Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, "SC_412e1") }));
            cards.Add("SC_412e1", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            cards.Add("SC_412e2", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Rush) }));
            cards.Add("SC_412t", new CardDef(new Power { Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, "SC_412e2") }));
            StarshipRules.DeclareLaunchedForm("SC_412", "SC_412t");

            // SC_413 MINION 5/5/5 (Shaman, Rare, Mech): Battlecry: deal 10 damage to a random enemy minion. Deployed form: excess damage hits the enemy hero
            cards.Add("SC_413", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => SiegeTank(game, controller, source, false)) }));
            cards.Add("SC_413t", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => SiegeTank(game, controller, source, true)) }));
            StarshipRules.DeclareLaunchedForm("SC_413", "SC_413t");

            // SC_414 MINION 8/8/8 (Warrior, Rare, Mech): Battlecry: deal 5 damage. Explosive Payload form: repeat at a random enemy for each Starship you've launched
            cards.Add("SC_414", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is ICharacter c) Dmg(source, c, 5, false); })
            }));
            cards.Add("SC_414t", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Dmg(source, c, 5, false);
                    int repeats = StarshipRules.Launched(controller);
                    for (int i = 0; i < repeats; i++) DamageRandomEnemy(game, controller, source, 5, false);
                })
            }));
            StarshipRules.DeclareLaunchedForm("SC_414", "SC_414t");
        }

        private static void SiegeTank(Game game, Controller controller, IEntity source, bool deployed)
        {
            var victim = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
            if (victim == null) return;
            int excess = Math.Max(0, 10 - Math.Max(0, victim.Health));
            Dmg(source, victim, 10, false);
            if (deployed && excess > 0) Dmg(source, controller.Opponent.Hero, excess, false);
        }
    }
}
