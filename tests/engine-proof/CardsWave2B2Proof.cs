using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Wave2Play;

// Cards wave 2, batch B2 (CardSets/Standard/Wave2ClassicBCardsGen.cs): the other 52 Classic-format VAN_ copies (B1 is
// CardsWave2B1Proof). Each is played in a match and its effect checked: damage, healing, stats, summoned, drawn and discarded cards,
// costs, Secrets on the right turn, triggers and auras on the right side, deathrattles, Choose One options, hero replacement, and for a
// card with a trigger, an aura or a lasting enchantment a clone and snapshot round trip. A copy on its original's legacy definition plays
// that definition (CardsWave2Proof.LegacyCopies); where the copy has a definition of its own, the case shows what differs from the
// original as the engine has it.
internal static class CardsWave2B2Proof
{
    private static readonly string[] Batch =
    {
        "VAN_CS2_029", "VAN_EX1_284", "VAN_EX1_289", "VAN_EX1_294", "VAN_EX1_304", "VAN_EX1_308", "VAN_EX1_309", "VAN_EX1_310",
        "VAN_EX1_312", "VAN_EX1_319", "VAN_EX1_323", "VAN_EX1_334", "VAN_EX1_335", "VAN_EX1_339", "VAN_EX1_354", "VAN_EX1_362",
        "VAN_EX1_365", "VAN_EX1_383", "VAN_EX1_384", "VAN_EX1_390", "VAN_EX1_391", "VAN_EX1_393", "VAN_EX1_399", "VAN_EX1_412",
        "VAN_EX1_414", "VAN_EX1_507", "VAN_EX1_508", "VAN_EX1_509", "VAN_EX1_522", "VAN_EX1_534", "VAN_EX1_536", "VAN_EX1_549",
        "VAN_EX1_559", "VAN_EX1_571", "VAN_EX1_572", "VAN_EX1_573", "VAN_EX1_603", "VAN_EX1_606", "VAN_EX1_608", "VAN_EX1_609",
        "VAN_EX1_613", "VAN_EX1_614", "VAN_EX1_620", "VAN_EX1_622", "VAN_EX1_623", "VAN_EX1_625", "VAN_NEW1_003", "VAN_NEW1_008",
        "VAN_NEW1_014", "VAN_NEW1_020", "VAN_NEW1_021", "VAN_tt_004",
    };

    [GroupProof("cards-wave2-b2")]
    internal static void Run()
    {
        Check(Batch.All(AddedCards.Wave2.Contains), "B2 cards are wave-2 cards");
        Cases("cards wave 2 B2", Batch, new (string, Action)[]
        {
            ("VAN_CS2_029", Fireball), ("VAN_EX1_284", AzureDrake), ("VAN_EX1_289", IceBarrier), ("VAN_EX1_294", MirrorEntity),
            ("VAN_EX1_304", VoidTerror), ("VAN_EX1_308", Soulfire), ("VAN_EX1_309", SiphonSoul), ("VAN_EX1_310", Doomguard),
            ("VAN_EX1_312", TwistingNether), ("VAN_EX1_319", FlameImp), ("VAN_EX1_323", LordJaraxxus), ("VAN_EX1_334", ShadowMadness),
            ("VAN_EX1_335", Lightspawn), ("VAN_EX1_339", Thoughtsteal), ("VAN_EX1_354", LayOnHands), ("VAN_EX1_362", ArgentProtector),
            ("VAN_EX1_365", HolyWrath), ("VAN_EX1_383", TirionFordring), ("VAN_EX1_384", AvengingWrath), ("VAN_EX1_390", TaurenWarrior),
            ("VAN_EX1_391", Slam), ("VAN_EX1_393", AmaniBerserker), ("VAN_EX1_399", GurubashiBerserker), ("VAN_EX1_412", RagingWorgen),
            ("VAN_EX1_414", Grommash), ("VAN_EX1_507", MurlocWarleader), ("VAN_EX1_508", GrimscaleOracle), ("VAN_EX1_509", MurlocTidecaller),
            ("VAN_EX1_522", PatientAssassin), ("VAN_EX1_534", SavannahHighmane), ("VAN_EX1_536", EaglehornBow), ("VAN_EX1_549", BestialWrath),
            ("VAN_EX1_559", ArchmageAntonidas), ("VAN_EX1_571", ForceOfNature), ("VAN_EX1_572", Ysera), ("VAN_EX1_573", Cenarius),
            ("VAN_EX1_603", CruelTaskmaster), ("VAN_EX1_606", ShieldBlock), ("VAN_EX1_608", SorcerersApprentice), ("VAN_EX1_609", Snipe),
            ("VAN_EX1_613", EdwinVanCleef), ("VAN_EX1_614", IllidanStormrage), ("VAN_EX1_620", MoltenGiant), ("VAN_EX1_622", ShadowWordDeath),
            ("VAN_EX1_623", TempleEnforcer), ("VAN_EX1_625", Shadowform), ("VAN_NEW1_003", SacrificialPact), ("VAN_NEW1_008", AncientOfLore),
            ("VAN_NEW1_014", MasterOfDisguise), ("VAN_NEW1_020", WildPyromancer), ("VAN_NEW1_021", Doomsayer), ("VAN_tt_004", FlesheatingGhoul),
        });
    }

    private const string Yeti = "CS2_182"; // 4/5, no keyword
    private const string Raider = "CS2_168"; // 2/1 Murloc
    private const string Crocolisk = "CS2_120"; // 2/3 Beast
    private const string Golem = "CS2_186"; // 7/7
    private const string Shieldmasta = "CS2_179"; // 3/5 Taunt
    private const string Voidwalker = "CS2_065"; // 1/3 Demon Taunt
    private const string Coin = "GAME_005"; // a 0-Cost spell
    private const string Smite = "VAN_CS1_130"; // B1: 2 damage to any character
    private const string HolyLight = "VAN_CS2_089"; // B1: restore 6 Health

    private static void Check(bool condition, string message) => Wave2Play.Check(condition, message);

    private static void Stats(string id, int cost, int atk = -1, int health = -1)
    {
        var card = Cards.FromId(id);
        Check(card.Cost == cost && (atk < 0 || card.ATK == atk) && (health < 0 || card.Health == health),
            id + " is " + cost + (atk < 0 ? "" : " " + atk + "/" + health) + " (its own row)");
    }

    private static bool Dead(Controller player, Minion minion) => !player.BoardZone.Contains(minion);

    private static bool CanAttack(Controller player, Minion minion) =>
        player.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == minion.Id);

    private static void Fireball()
    {
        Stats("VAN_CS2_029", 4);
        Check(Cards.FromId("VAN_CS2_029")[(GameTag)1635] == 0 && Cards.FromId("CS2_029")[(GameTag)1635] != 0,
            "no spell school (CS2_029 has one): the reason wave 1 left it out");
        var g = New(); var me = g.Player1; var op = g.Player2;
        Play(g, me, "VAN_CS2_029", op.Hero);
        Check(op.Hero.Health == 24, "6 damage to a hero");
        var enemy = Summon(op, Golem);
        Play(g, me, "VAN_CS2_029", enemy);
        Check(enemy.Health == 1, "6 damage to a minion");
    }

    private static void AzureDrake()
    {
        Stats("VAN_EX1_284", 5, 4, 4);
        var g = New(); var me = g.Player1; var op = g.Player2;
        int deck = me.DeckZone.Count;
        var drake = (Minion)Play(g, me, "VAN_EX1_284");
        Check(me.HandZone.Count == 1 && me.DeckZone.Count == deck - 1, "Battlecry: draws a card");
        Check(drake.Health == 4 && me.CurrentSpellPower == 1, "a 4/4 with Spell Damage +1 (as the engine's EX1_284)");
        Play(g, me, "VAN_CS2_029", op.Hero);
        Check(op.Hero.Health == 23, "a spell deals 1 more");
    }

    private static void IceBarrier()
    {
        Stats("VAN_EX1_289", 3);
        var g = New(); var me = g.Player1; var op = g.Player2;
        Play(g, me, "VAN_EX1_289");
        Check(me.SecretZone.Count == 1, "a Secret");
        End(g);
        RoundTrip(g, "Ice Barrier", game =>
        {
            var p = game.Player1; var o = game.Player2;
            var a = Summon(o, Yeti); var mine = Summon(p, Yeti);
            Core2026Proof.Attack(game, a, mine);
            Check(p.Hero.Armor == 0 && p.SecretZone.Count == 1, "a minion attacked: nothing");
            var b = Summon(o, Yeti);
            Core2026Proof.Attack(game, b, p.Hero);
            Check(p.Hero.Armor == 4 && p.Hero.Health == 30 && p.SecretZone.Count == 0, "the hero attacked: 8 Armor first, then the 4 damage");
        });
    }

    private static void MirrorEntity()
    {
        Stats("VAN_EX1_294", 3);
        var g = New(); var me = g.Player1; var op = g.Player2;
        Play(g, me, "VAN_EX1_294");
        End(g);
        RoundTrip(g, "Mirror Entity", game =>
        {
            var p = game.Player1; var o = game.Player2;
            Play(game, o, Shieldmasta);
            Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Id == Shieldmasta && o.BoardZone.Count == 1 && p.SecretZone.Count == 0,
                "the opponent plays a minion: a copy for its owner's side");
        });
    }

    private static void VoidTerror()
    {
        Stats("VAN_EX1_304", 3, 3, 3);
        var g = New(CardClass.WARLOCK); var me = g.Player1;
        var left = Summon(me, Yeti); var right = Summon(me, Shieldmasta); var far = Summon(me, Raider);
        var source = Core2026Proof.Add(me, "VAN_EX1_304");
        me.BaseMana = 10; me.UsedMana = 0;
        Check(g.Process(PlayCardTask.Any(me, source, null, zonePosition: 1)), "played between the first two minions");
        var terror = (Minion)source;
        Check(Dead(me, left) && Dead(me, right) && !Dead(me, far) && terror.AttackDamage == 3 + 4 + 3 && terror.Health == 3 + 5 + 5,
            "Battlecry: destroys both neighbours and gains their Attack and Health (a 3/3 itself; EX1_304: 3/4)");
    }

    private static void Soulfire()
    {
        Stats("VAN_EX1_308", 0);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        Core2026Proof.Add(me, Yeti); Core2026Proof.Add(me, Yeti);
        Play(g, me, "VAN_EX1_308", op.Hero);
        Check(op.Hero.Health == 26 && me.HandZone.Count == 1 && me.GraveyardZone.Count(c => c.Card.Id == Yeti) == 1,
            "4 damage; a random card discarded (cost 0; EX1_308: 1)");
    }

    private static void SiphonSoul()
    {
        Stats("VAN_EX1_309", 6);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        me.Hero.Damage = 5;
        var enemy = Summon(op, Golem);
        Play(g, me, "VAN_EX1_309", enemy);
        Check(Dead(op, enemy) && me.Hero.Health == 28, "destroys a minion; restores 3 to its owner's hero");
    }

    private static void Doomguard()
    {
        Stats("VAN_EX1_310", 5, 5, 7);
        var g = New(CardClass.WARLOCK); var me = g.Player1;
        for (int i = 0; i < 3; i++) Core2026Proof.Add(me, Yeti);
        var guard = (Minion)Play(g, me, "VAN_EX1_310");
        Check(me.HandZone.Count == 1 && me.GraveyardZone.Count(c => c.Card.Id == Yeti) == 2, "Battlecry: discards two random cards");
        Check(guard.HasCharge && CanAttack(me, guard), "Charge");
    }

    private static void TwistingNether()
    {
        Stats("VAN_EX1_312", 8);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        Summon(me, Yeti); Summon(op, Golem); Summon(op, Shieldmasta);
        Play(g, me, "VAN_EX1_312");
        Check(me.BoardZone.Count == 0 && op.BoardZone.Count == 0 && me.Hero.Health == 30 && op.Hero.Health == 30, "destroys every minion");
    }

    private static void FlameImp()
    {
        Stats("VAN_EX1_319", 1, 3, 2);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        Play(g, me, "VAN_EX1_319");
        Check(me.Hero.Health == 27 && op.Hero.Health == 30, "Battlecry: 3 damage to its owner's hero");
    }

    private static void LordJaraxxus()
    {
        Stats("VAN_EX1_323", 9, 3, 15);
        var g = New(CardClass.WARLOCK); var me = g.Player1;
        me.Hero.Damage = 20;
        Play(g, me, "VAN_EX1_323");
        Check(me.Hero.Card.Id == "EX1_323h" && me.Hero.Health == 15 && me.BoardZone.Count == 0,
            "Battlecry: the hero becomes Lord Jaraxxus with 15 Health, the minion gone (Core 2026: a weapon only)");
        Check(me.Hero.Weapon?.Card.Id == "EX1_323w" && me.Hero.Weapon.AttackDamage == 3 && me.Hero.Weapon.Durability == 8, "a 3/8 Blood Fury");
        Check(me.Hero.HeroPower.Card.Id == "EX1_tk33", "Hero Power INFERNO!");
        End(g); End(g);
        RoundTrip(g, "Lord Jaraxxus", game =>
        {
            var p = game.Player1;
            var power = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER);
            Check(power != null && game.Process(power), "Hero Power accepted");
            Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Id == "EX1_tk34" && p.BoardZone[0].AttackDamage == 6 && p.BoardZone[0].Health == 6,
                "summons a 6/6 Infernal");
        });
    }

    private static void ShadowMadness()
    {
        Stats("VAN_EX1_334", 4);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var big = Summon(op, Yeti); var small = Summon(op, Shieldmasta);
        var card = Core2026Proof.Add(me, "VAN_EX1_334");
        Check(!CanTarget(me, card, big), "not a minion with 4 Attack");
        PlayHeld(g, me, card, small);
        Check(me.BoardZone.Contains(At<Minion>(g, small)) && CanAttack(me, At<Minion>(g, small)), "takes control of it, and it can attack");
        RoundTrip(g, "Shadow Madness", game =>
        {
            End(game);
            Check(game.Player2.BoardZone.Count == 2 && game.Player1.BoardZone.Count == 0, "until end of turn");
        });
    }

    private static void Lightspawn()
    {
        Stats("VAN_EX1_335", 4, 0, 5);
        var g = New(CardClass.PRIEST); var me = g.Player1;
        var spawn = (Minion)Play(g, me, "VAN_EX1_335");
        Check(spawn.AttackDamage == 5, "Attack equals its Health (5, as the engine's EX1_335)");
        RoundTrip(g, "Lightspawn", game =>
        {
            var s = At<Minion>(game, spawn);
            Play(game, game.Player1, Smite, s);
            Check(s.AttackDamage == 3 && s.Health == 3, "follows its Health when damaged");
        });
    }

    private static void Thoughtsteal()
    {
        Stats("VAN_EX1_339", 3);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        int deck = op.DeckZone.Count, own = me.DeckZone.Count;
        Play(g, me, "VAN_EX1_339");
        Check(me.HandZone.Count == 2 && me.HandZone.All(c => c.Card.Id == Yeti) && op.DeckZone.Count == deck && me.DeckZone.Count == own,
            "copies 2 cards of the opponent's deck into its owner's hand; the deck keeps them");
    }

    private static void LayOnHands()
    {
        Stats("VAN_EX1_354", 8);
        var g = New(CardClass.PALADIN); var me = g.Player1;
        me.Hero.Damage = 10;
        Play(g, me, "VAN_EX1_354", me.Hero);
        Check(me.Hero.Health == 28 && me.HandZone.Count == 3, "restores 8 and draws 3 (cost 8, as the engine's EX1_354)");
    }

    private static void ArgentProtector()
    {
        Stats("VAN_EX1_362", 2, 2, 2);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var card = Core2026Proof.Add(me, "VAN_EX1_362");
        Check(!CanTarget(me, card, enemy), "a friendly minion only");
        PlayHeld(g, me, card, mine);
        Check(mine.HasDivineShield && !enemy.HasDivineShield, "Battlecry: Divine Shield (a 2/2 itself, as the engine's EX1_362)");
    }

    private static void HolyWrath()
    {
        Stats("VAN_EX1_365", 5);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        Play(g, me, "VAN_EX1_365", op.Hero);
        Check(me.HandZone.Count == 1 && me.HandZone[0].Card.Id == Yeti && op.Hero.Health == 26,
            "draws a card and deals its Cost (4), to a hero too");
        var enemy = Summon(op, Golem);
        Play(g, me, "VAN_EX1_365", enemy);
        Check(enemy.Health == 3, "or to a minion");
    }

    private static void TirionFordring()
    {
        Stats("VAN_EX1_383", 8, 6, 6);
        var g = New(CardClass.PALADIN); var me = g.Player1;
        var tirion = (Minion)Play(g, me, "VAN_EX1_383");
        Check(tirion.HasDivineShield && tirion.HasTaunt && tirion.AttackDamage == 6, "a 6/6 with Divine Shield and Taunt (as the engine's EX1_383)");
        RoundTrip(g, "Tirion Fordring", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, tirion));
            var weapon = game.Player1.Hero.Weapon;
            Check(weapon?.Card.Id == "EX1_383t" && weapon.AttackDamage == 5 && weapon.Durability == 3, "Deathrattle: equips a 5/3 Ashbringer");
        });
    }

    private static void AvengingWrath()
    {
        Stats("VAN_EX1_384", 6);
        bool hero = false, minion = false;
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.PALADIN, seed); var me = g.Player1; var op = g.Player2;
            var enemy = Summon(op, Golem); var mine = Summon(me, Yeti);
            Play(g, me, "VAN_EX1_384");
            Check(enemy.Damage + op.Hero.Damage == 8 && mine.Damage == 0 && me.Hero.Damage == 0, "8 damage split among the enemy characters");
            hero |= op.Hero.Damage > 0; minion |= enemy.Damage > 0;
        }
        Check(hero && minion, "both the hero and the minion are hit across seeds");
    }

    // An enraged minion: undamaged it has its printed Attack, damaged the bonus, healed back the printed Attack again.
    private static void Enrage(string id, string label, int attack, int bonus, Func<Minion, bool> extra = null, string extraLabel = null)
    {
        var g = New(); var me = g.Player1;
        var minion = (Minion)Play(g, me, id);
        Check(minion.AttackDamage == attack && (extra == null || !extra(minion)), label + ": undamaged, no bonus");
        RoundTrip(g, label, game =>
        {
            var m = At<Minion>(game, minion);
            Play(game, game.Player1, Smite, m);
            Check(m.AttackDamage == attack + bonus && (extra == null || extra(m)), label + ": damaged, +" + bonus + " Attack" + (extraLabel ?? ""));
            Play(game, game.Player1, HolyLight, m);
            Check(m.AttackDamage == attack && (extra == null || !extra(m)), label + ": healed, the bonus goes");
        });
    }

    private static void TaurenWarrior()
    {
        Stats("VAN_EX1_390", 3, 2, 3);
        Check(Cards.FromId("VAN_EX1_390").Taunt, "Taunt");
        Enrage("VAN_EX1_390", "Tauren Warrior", 2, 3);
    }

    private static void Slam()
    {
        Stats("VAN_EX1_391", 2);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(op, Yeti); var raider = Summon(op, Raider);
        Play(g, me, "VAN_EX1_391", yeti);
        Check(yeti.Health == 3 && me.HandZone.Count == 1, "2 damage; it survives: draws a card");
        Play(g, me, "VAN_EX1_391", raider);
        Check(Dead(op, raider) && me.HandZone.Count == 1, "it dies: no card");
    }

    private static void AmaniBerserker()
    {
        Stats("VAN_EX1_393", 2, 2, 3);
        Enrage("VAN_EX1_393", "Amani Berserker", 2, 3);
    }

    private static void GurubashiBerserker()
    {
        Stats("VAN_EX1_399", 5, 2, 7);
        var g = New(); var me = g.Player1;
        var berserker = (Minion)Play(g, me, "VAN_EX1_399");
        RoundTrip(g, "Gurubashi Berserker", game =>
        {
            var b = At<Minion>(game, berserker);
            Play(game, game.Player1, Smite, b);
            Check(b.AttackDamage == 5, "takes damage: +3 Attack");
            Play(game, game.Player1, Smite, b);
            Check(b.AttackDamage == 8 && b.Health == 3, "each time (a 2/7, as the engine's EX1_399)");
        });
    }

    private static void RagingWorgen()
    {
        Stats("VAN_EX1_412", 3, 3, 3);
        Enrage("VAN_EX1_412", "Raging Worgen", 3, 1, m => m.HasWindfury, " and Windfury");
    }

    private static void Grommash()
    {
        Stats("VAN_EX1_414", 8, 4, 9);
        var g = New(CardClass.WARRIOR); var me = g.Player1;
        var grom = (Minion)Play(g, me, "VAN_EX1_414");
        Check(grom.HasCharge && CanAttack(me, grom), "Charge");
        Enrage("VAN_EX1_414", "Grommash Hellscream", 4, 6);
    }

    private static void MurlocWarleader()
    {
        Stats("VAN_EX1_507", 3, 3, 3);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Raider); var theirs = Summon(op, Raider); var yeti = Summon(me, Yeti); var enemyYeti = Summon(op, Yeti);
        var leader = (Minion)Play(g, me, "VAN_EX1_507");
        Check(mine.AttackDamage == 4 && mine.Health == 2 && theirs.AttackDamage == 4 && theirs.Health == 2 && yeti.AttackDamage == 4
            && enemyYeti.AttackDamage == 4 && enemyYeti.Health == 5 && leader.AttackDamage == 3 && leader.Health == 3,
            "ALL other Murlocs +2/+1, the enemy's too, no other minion on either side (EX1_507: your Murlocs, +2 Attack)");
        Check(mine.AppliedEnchantments.Any(e => e.Card.Id == "VAN_EX1_507e") && theirs.AppliedEnchantments.Any(e => e.Card.Id == "VAN_EX1_507e"),
            "its own enchantment VAN_EX1_507e on both sides");
        RoundTrip(g, "Murloc Warleader", game =>
        {
            var later = Summon(game.Player2, Raider);
            Check(later.AttackDamage == 4 && later.Health == 2, "an enemy Murloc summoned later gets it");
            Core2026Proof.Kill(game, At<Minion>(game, leader));
            Check(At<Minion>(game, mine).AttackDamage == 2 && At<Minion>(game, mine).Health == 1 && later.AttackDamage == 2, "gone with the Warleader");
        });
    }

    private static void GrimscaleOracle()
    {
        Stats("VAN_EX1_508", 1, 1, 1);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Raider); var theirs = Summon(op, Raider); var yeti = Summon(me, Yeti); var enemyYeti = Summon(op, Yeti);
        var oracle = (Minion)Play(g, me, "VAN_EX1_508");
        Check(mine.AttackDamage == 3 && theirs.AttackDamage == 3 && yeti.AttackDamage == 4 && enemyYeti.AttackDamage == 4 && oracle.AttackDamage == 1,
            "ALL other Murlocs +1 Attack, the enemy's too, no other minion on either side (EX1_508: your Murlocs)");
        RoundTrip(g, "Grimscale Oracle", game =>
        {
            var later = Summon(game.Player2, Raider);
            Check(later.AttackDamage == 3, "an enemy Murloc summoned later gets it");
            Core2026Proof.Kill(game, At<Minion>(game, oracle));
            Check(At<Minion>(game, theirs).AttackDamage == 2 && later.AttackDamage == 2, "gone with the Oracle");
        });
    }

    private static void MurlocTidecaller()
    {
        Stats("VAN_EX1_509", 1, 1, 2);
        var g = New(); var me = g.Player1;
        var tidecaller = (Minion)Play(g, me, "VAN_EX1_509");
        Check(tidecaller.AttackDamage == 1, "not for itself");
        RoundTrip(g, "Murloc Tidecaller", game =>
        {
            var t = At<Minion>(game, tidecaller);
            Summon(game.Player1, Raider);
            Check(t.AttackDamage == 2, "a friendly Murloc: +1 Attack");
            Summon(game.Player2, Raider);
            Check(t.AttackDamage == 3, "an enemy Murloc too (EX1_509: friendly only)");
            Summon(game.Player2, Yeti);
            Check(t.AttackDamage == 3, "another minion: nothing");
        });
    }

    private static void PatientAssassin()
    {
        Stats("VAN_EX1_522", 2, 1, 1);
        Check(Cards.FromId("VAN_EX1_522").Poisonous && EffectModules.ByDbfId[69961] == "VAN_EX1_522", "Poisonous (module; the row's tag 1944)");
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var assassin = (Minion)Play(g, me, "VAN_EX1_522");
        Check(assassin.HasStealth, "Stealth");
        var golem = Summon(op, Golem);
        RoundTrip(g, "Patient Assassin", game =>
        {
            Core2026Proof.Attack(game, At<Minion>(game, assassin), At<Minion>(game, golem));
            Check(Dead(game.Player2, At<Minion>(game, golem)), "destroys a minion it damages");
        });
    }

    private static void SavannahHighmane()
    {
        Stats("VAN_EX1_534", 6, 6, 5);
        var g = New(CardClass.HUNTER); var me = g.Player1;
        var highmane = (Minion)Play(g, me, "VAN_EX1_534");
        RoundTrip(g, "Savannah Highmane", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, highmane));
            var board = game.Player1.BoardZone;
            Check(board.Count == 2 && board.All(m => m.Card.Id == "EX1_534t" && m.AttackDamage == 2 && m.Health == 2 && m.Card.IsRace(Race.BEAST)),
                "Deathrattle: two 2/2 Hyenas (a 6/5 itself; EX1_534: 7/5)");
        });
    }

    private static void EaglehornBow()
    {
        Stats("VAN_EX1_536", 3, 3, 2);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        Play(g, me, "VAN_EX1_536");
        Check(me.Hero.Weapon?.Card.Id == "VAN_EX1_536" && me.Hero.Weapon.Durability == 2, "a 3/2 weapon");
        Play(g, me, "VAN_EX1_609");
        End(g);
        RoundTrip(g, "Eaglehorn Bow", game =>
        {
            var p = game.Player1; var o = game.Player2;
            Play(game, o, Yeti);
            Check(p.SecretZone.Count == 0 && p.Hero.Weapon.Durability == 3, "its owner's Secret revealed: +1 Durability");
            Play(game, o, "VAN_EX1_289");
            End(game);
            var attacker = Summon(p, Yeti);
            Core2026Proof.Attack(game, attacker, o.Hero);
            Check(o.SecretZone.Count == 0 && o.Hero.Armor == 4 && p.Hero.Weapon.Durability == 4,
                "the opponent's Secret revealed: +1 Durability too (EX1_536: its owner's only)");
        });
    }

    private static void BestialWrath()
    {
        Stats("VAN_EX1_549", 1);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var beast = Summon(op, Crocolisk); var yeti = Summon(me, Yeti);
        var card = Core2026Proof.Add(me, "VAN_EX1_549");
        Check(!CanTarget(me, card, yeti), "a Beast only");
        PlayHeld(g, me, card, beast);
        Check(beast.AttackDamage == 4 && beast.IsImmune, "an enemy Beast too: +2 Attack and Immune (EX1_549: a friendly Beast)");
        End(g);
        Check(beast.AttackDamage == 2 && !beast.IsImmune, "this turn only");
    }

    private static void ArchmageAntonidas()
    {
        Stats("VAN_EX1_559", 7, 5, 7);
        var g = New(); var me = g.Player1;
        Play(g, me, "VAN_EX1_559");
        RoundTrip(g, "Archmage Antonidas", game =>
        {
            Play(game, game.Player1, Coin);
            Check(game.Player1.HandZone.Count == 1 && game.Player1.HandZone[0].Card.Id == "VAN_CS2_029",
                "a spell its owner casts adds a Classic Fireball, the row its tag 1452 names (EX1_559: CS2_029)");
            End(game);
            int hand = game.Player1.HandZone.Count;
            Play(game, game.Player2, Coin);
            Check(game.Player1.HandZone.Count == hand && game.Player2.HandZone.All(c => c.Card.Id != "VAN_CS2_029"), "the opponent's spell does not");
        });
    }

    private static void ForceOfNature()
    {
        Stats("VAN_EX1_571", 6);
        Stats("VAN_EX1_tk9b", 1, 2, 2);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        Play(g, me, "VAN_EX1_571");
        Check(me.BoardZone.Count == 3 && me.BoardZone.All(m => m.Card.Id == "VAN_EX1_tk9b" && m.HasCharge && CanAttack(me, m)),
            "three 2/2 Treants with Charge, its own token (EX1_571 summons EX1_158t)");
        RoundTrip(g, "Force of Nature", game =>
        {
            Core2026Proof.Attack(game, game.Player1.BoardZone[0], game.Player2.Hero);
            Check(game.Player2.Hero.Health == 28, "they attack this turn");
            End(game);
            Check(game.Player1.BoardZone.Count == 0, "destroyed at the end of the turn");
        });
        // "the turn", not its owner's: a Treant its owner gets on the other player's turn dies when that turn ends too.
        var g2 = New(CardClass.DRUID);
        var treant = Summon(g2.Player2, "VAN_EX1_tk9b");
        End(g2);
        Check(Dead(g2.Player2, treant), "a Treant on the board of the player whose turn it is not: destroyed at the end of that turn too");
    }

    private static readonly string[] Dreams = { "DREAM_01", "DREAM_02", "DREAM_03", "DREAM_04", "DREAM_05" };

    // The Dream card its owner gets at the end of the first turn, played by the card id in a match with that seed.
    private static string FirstDream(string id, int seed, Action<Game, Minion> after = null)
    {
        var g = New(seed: seed); var me = g.Player1;
        var ysera = (Minion)Play(g, me, id);
        End(g);
        Check(me.HandZone.Count == 1 && Dreams.Contains(me.HandZone[0].Card.Id), id + ": end of its owner's turn, a Dream card: "
            + string.Join(",", me.HandZone.Select(c => c.Card.Id)));
        string dream = me.HandZone[0].Card.Id;
        after?.Invoke(g, ysera);
        return dream;
    }

    private static void Ysera()
    {
        Stats("VAN_EX1_572", 9, 4, 12);
        Check(!AddedCards.IsNewRow("VAN_EX1_572") && AddedCards.PriorRows.Contains("VAN_EX1_572"), "a row the file already had");
        var seen = new HashSet<string>();
        bool awakens = false;
        for (int seed = 1; seed <= 16; seed++)
        {
            string dream = FirstDream("VAN_EX1_572", seed, (g, ysera) =>
            {
                if (g.Player1.HandZone[0].Card.Id != "DREAM_02") return;
                End(g);
                PlayHeld(g, g.Player1, g.Player1.HandZone.First(c => c.Card.Id == "DREAM_02"));
                Check(!Dead(g.Player1, ysera) && ysera.Damage == 0 && g.Player2.Hero.Damage == 5, "Ysera Awakens spares this Ysera too");
                awakens = true;
            });
            string original = FirstDream("EX1_572", seed);
            Check(dream == original, "the same Dream card as EX1_572 with the same seed (seed " + seed + ": " + dream + " vs " + original + ")");
            seen.Add(dream);
        }
        Check(seen.Count > 1 && awakens, "random Dream cards across seeds, Ysera Awakens among them: " + string.Join(",", seen));
        var match = New(); var p = match.Player1;
        Play(match, p, "VAN_EX1_572");
        RoundTrip(match, "Ysera", game =>
        {
            End(game);
            Check(game.Player1.HandZone.Count == 1 && Dreams.Contains(game.Player1.HandZone[0].Card.Id), "end of its owner's turn: a Dream card");
            End(game);
            Check(game.Player1.HandZone.Count == 2, "not at the end of the opponent's turn (one card drawn)");
        });
    }

    private static void Cenarius()
    {
        Stats("VAN_EX1_573", 9, 5, 8);
        Stats("VAN_EX1_573a", 9); Stats("VAN_EX1_573b", 9);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var cenarius = (Minion)Play(g, me, "VAN_EX1_573", chooseOne: 1);
        Check(yeti.AttackDamage == 6 && yeti.Health == 7 && enemy.AttackDamage == 4 && cenarius.AttackDamage == 5 && cenarius.Health == 8,
            "option 1: its owner's other minions +2/+2");
        var g2 = New(CardClass.DRUID); var p = g2.Player1;
        Play(g2, p, "VAN_EX1_573", chooseOne: 2);
        Check(p.BoardZone.Count == 3 && p.BoardZone.Count(m => m.Card.Id == "EX1_573t" && m.HasTaunt && m.AttackDamage == 2 && m.Health == 2) == 2,
            "option 2: two 2/2 Treants with Taunt");
    }

    private static void CruelTaskmaster()
    {
        Stats("VAN_EX1_603", 2, 2, 2);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti);
        Play(g, me, "VAN_EX1_603", enemy);
        Check(enemy.Health == 4 && enemy.AttackDamage == 6, "Battlecry: 1 damage and +2 Attack (a 2/2 itself, as the engine's EX1_603)");
    }

    private static void ShieldBlock()
    {
        Stats("VAN_EX1_606", 3);
        var g = New(CardClass.WARRIOR); var me = g.Player1;
        Play(g, me, "VAN_EX1_606");
        Check(me.Hero.Armor == 5 && me.HandZone.Count == 1, "5 Armor and a card (cost 3, as the engine's EX1_606)");
    }

    private static void SorcerersApprentice()
    {
        Stats("VAN_EX1_608", 2, 3, 2);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var spell = Core2026Proof.Add(me, "VAN_CS2_029"); var minion = Core2026Proof.Add(me, Yeti); var theirs = Core2026Proof.Add(op, "VAN_CS2_029");
        var apprentice = (Minion)Play(g, me, "VAN_EX1_608");
        g.DeathProcessingAndAuraUpdate();
        Check(spell.Cost == 3 && minion.Cost == 4 && theirs.Cost == 4, "its owner's spells cost (1) less");
        RoundTrip(g, "Sorcerer's Apprentice", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, apprentice));
            Check(At<IPlayable>(game, spell).Cost == 4, "gone with the Apprentice");
        });
    }

    private static void Snipe()
    {
        Stats("VAN_EX1_609", 2);
        var g = New(CardClass.HUNTER); var me = g.Player1;
        Play(g, me, "VAN_EX1_609");
        Check(me.SecretZone.Count == 1, "a Secret");
        End(g);
        RoundTrip(g, "Snipe", game =>
        {
            var played = (Minion)Play(game, game.Player2, Yeti);
            Check(played.Health == 1 && game.Player1.SecretZone.Count == 0, "the opponent plays a minion: 4 damage to it");
        });
    }

    private static void EdwinVanCleef()
    {
        Stats("VAN_EX1_613", 3, 2, 2);
        var g = New(CardClass.ROGUE); var me = g.Player1;
        var alone = (Minion)Play(g, me, "VAN_EX1_613");
        Check(alone.AttackDamage == 2 && alone.Health == 2, "first card of the turn: no Combo");
        var g2 = New(CardClass.ROGUE); var p = g2.Player1;
        Play(g2, p, Coin); Play(g2, p, Coin);
        var edwin = (Minion)Play(g2, p, "VAN_EX1_613");
        Check(edwin.AttackDamage == 6 && edwin.Health == 6, "Combo: +2/+2 for each of the 2 cards played earlier this turn");
    }

    private static void IllidanStormrage()
    {
        Stats("VAN_EX1_614", 6, 7, 5);
        Stats("VAN_TU4e_002t", 1, 2, 1);
        var g = New(); var me = g.Player1;
        var illidan = (Minion)Play(g, me, "VAN_EX1_614");
        Check(me.BoardZone.Count == 1, "not for itself");
        RoundTrip(g, "Illidan Stormrage", game =>
        {
            var p = game.Player1;
            Play(game, p, Coin);
            Check(p.BoardZone.Count == 2 && p.BoardZone[1].Card.Id == "VAN_TU4e_002t" && p.BoardZone[1].AttackDamage == 2 && p.BoardZone[1].Health == 1
                && p.BoardZone[1].Card[GameTag.CARDRACE] == 0, "a card its owner plays: a 2/1 Flame of Azzinoth on its right, no minion type (EX1_614t is typed)");
            End(game);
            Play(game, game.Player2, Coin);
            Check(p.BoardZone.Count == 2, "the opponent's card: nothing");
        });
    }

    private static void MoltenGiant()
    {
        Stats("VAN_EX1_620", 20, 8, 8);
        var g = New(); var me = g.Player1;
        var held = Core2026Proof.Add(me, "VAN_EX1_620");
        Check(held.Cost == 20, "costs 20 with an undamaged hero");
        me.Hero.Damage = 15;
        g.DeathProcessingAndAuraUpdate();
        Check(held.Cost == 5, "(1) less for each damage its owner's hero has taken");
        PlayHeld(g, me, held);
    }

    private static void ShadowWordDeath()
    {
        Stats("VAN_EX1_622", 3);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(op, Yeti); var golem = Summon(op, Golem);
        var card = Core2026Proof.Add(me, "VAN_EX1_622");
        Check(!CanTarget(me, card, yeti), "not a minion with 4 Attack");
        PlayHeld(g, me, card, golem);
        Check(Dead(op, golem), "destroys a minion with 5 or more Attack (cost 3, as the engine's EX1_622)");
    }

    private static void TempleEnforcer()
    {
        Stats("VAN_EX1_623", 6, 6, 6);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var card = Core2026Proof.Add(me, "VAN_EX1_623");
        Check(!CanTarget(me, card, enemy), "a friendly minion only");
        PlayHeld(g, me, card, mine);
        Check(mine.Health == 8 && mine.AttackDamage == 4, "Battlecry: +3 Health");
    }

    private static void Shadowform()
    {
        Stats("VAN_EX1_625", 3);
        Check(EffectModules.ByDbfId[70062] == "VAN_EX1_625", "the hand glow is a module");
        var g = New(CardClass.PRIEST); var me = g.Player1;
        var held = Core2026Proof.Add(me, "VAN_EX1_625");
        Check(!PoweredUp.IsMet(held), "no glow outside Shadowform");
        PlayHeld(g, me, held);
        Check(me.Hero.HeroPower.Card.Id == "EX1_625t", "the Hero Power becomes Mind Spike (2 damage)");
        held = Core2026Proof.Add(me, "VAN_EX1_625");
        Check(PoweredUp.IsMet(held), "glows in Shadowform");
        PlayHeld(g, me, held);
        Check(me.Hero.HeroPower.Card.Id == "EX1_625t2", "already in Shadowform: Mind Shatter (3 damage)");
    }

    private static void SacrificialPact()
    {
        Stats("VAN_NEW1_003", 0);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        var demon = Summon(op, Voidwalker); var yeti = Summon(me, Yeti);
        me.Hero.Damage = 10;
        var card = Core2026Proof.Add(me, "VAN_NEW1_003");
        Check(!CanTarget(me, card, yeti), "a Demon only");
        PlayHeld(g, me, card, demon);
        Check(Dead(op, demon) && me.Hero.Health == 25, "an enemy Demon too: destroyed; restores 5 to its owner's hero");
    }

    private static void AncientOfLore()
    {
        Stats("VAN_NEW1_008", 7, 5, 5);
        Stats("VAN_NEW1_008a", 7); Stats("VAN_NEW1_008b", 7);
        var g = New(CardClass.DRUID); var me = g.Player1;
        int deck = me.DeckZone.Count;
        Play(g, me, "VAN_NEW1_008", chooseOne: 1);
        Check(me.HandZone.Count == 2 && me.DeckZone.Count == deck - 2, "option 1: draws 2 cards");
        me.Hero.Damage = 10;
        Play(g, me, "VAN_NEW1_008", me.Hero, chooseOne: 2);
        Check(me.Hero.Health == 25 && me.BoardZone.Count == 2, "option 2: restores 5 Health (NEW1_008b: 7)");
    }

    private static void MasterOfDisguise()
    {
        Stats("VAN_NEW1_014", 4, 4, 4);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var card = Core2026Proof.Add(me, "VAN_NEW1_014");
        Check(!CanTarget(me, card, enemy), "a friendly minion only");
        PlayHeld(g, me, card, mine);
        Check(mine.HasStealth, "Battlecry: Stealth");
        RoundTrip(g, "Master of Disguise", game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, mine).HasStealth, "still Stealthed on its owner's next turn (NEW1_014: until then)");
        });
    }

    private static void WildPyromancer()
    {
        Stats("VAN_NEW1_020", 2, 3, 2);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var pyro = (Minion)Play(g, me, "VAN_NEW1_020");
        var enemy = Summon(op, Yeti); var mine = Summon(me, Yeti);
        RoundTrip(g, "Wild Pyromancer", game =>
        {
            Play(game, game.Player1, Coin);
            Check(At<Minion>(game, pyro).Health == 1 && At<Minion>(game, enemy).Health == 4 && At<Minion>(game, mine).Health == 4
                && game.Player2.Hero.Health == 30, "after its owner casts a spell: 1 damage to every minion, itself too");
            End(game);
            Play(game, game.Player2, Coin);
            Check(At<Minion>(game, enemy).Health == 4, "not after the opponent's spell");
        });
    }

    private static void Doomsayer()
    {
        Stats("VAN_NEW1_021", 2, 0, 7);
        var g = New(); var me = g.Player1; var op = g.Player2;
        Summon(me, Yeti); Summon(op, Yeti);
        Play(g, me, "VAN_NEW1_021");
        RoundTrip(g, "Doomsayer", game =>
        {
            End(game);
            Check(game.Player1.BoardZone.Count == 2 && game.Player2.BoardZone.Count == 1, "not at the start of the opponent's turn");
            End(game);
            Check(game.Player1.BoardZone.Count == 0 && game.Player2.BoardZone.Count == 0, "start of its owner's turn: destroys every minion");
        });
    }

    private static void FlesheatingGhoul()
    {
        Stats("VAN_tt_004", 3, 2, 3);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var ghoul = (Minion)Play(g, me, "VAN_tt_004");
        var enemy = Summon(op, Yeti); var mine = Summon(me, Yeti);
        RoundTrip(g, "Flesheating Ghoul", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, enemy));
            Check(At<Minion>(game, ghoul).AttackDamage == 3, "an enemy minion dies: +1 Attack");
            Core2026Proof.Kill(game, At<Minion>(game, mine));
            Check(At<Minion>(game, ghoul).AttackDamage == 4, "a friendly one too");
        });
    }
}
