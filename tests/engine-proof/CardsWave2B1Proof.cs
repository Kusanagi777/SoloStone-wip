using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Wave2Play;

// Cards wave 2, batch B1 (CardSets/Standard/Wave2ClassicACardsGen.cs): the first 51 Classic-format VAN_ copies. Each is played in a
// match and its effect checked: damage, healing, stats, summoned and drawn cards, costs, triggers on the right side, deathrattles,
// and for a card with a trigger or an aura a clone and snapshot round trip. A copy on its original's legacy definition plays that
// definition (CardsWave2Proof.LegacyCopies); where Core 2026 rebalanced the original, the case shows the Classic numbers.
internal static class CardsWave2B1Proof
{
    private static readonly string[] Batch =
    {
        "VAN_CS1_112", "VAN_CS1_113", "VAN_CS1_130", "VAN_CS2_009", "VAN_CS2_012", "VAN_CS2_032", "VAN_CS2_038", "VAN_CS2_042",
        "VAN_CS2_045", "VAN_CS2_062", "VAN_CS2_076", "VAN_CS2_077", "VAN_CS2_084", "VAN_CS2_088", "VAN_CS2_089", "VAN_CS2_093",
        "VAN_CS2_094", "VAN_CS2_097", "VAN_CS2_122", "VAN_CS2_188", "VAN_CS2_203", "VAN_CS2_221", "VAN_CS2_222", "VAN_CS2_233",
        "VAN_DS1_175", "VAN_DS1_184", "VAN_EX1_002", "VAN_EX1_005", "VAN_EX1_007", "VAN_EX1_009", "VAN_EX1_014", "VAN_EX1_085",
        "VAN_EX1_093", "VAN_EX1_095", "VAN_EX1_103", "VAN_EX1_110", "VAN_EX1_116", "VAN_EX1_129", "VAN_EX1_131", "VAN_EX1_134",
        "VAN_EX1_145", "VAN_EX1_158", "VAN_EX1_165", "VAN_EX1_169", "VAN_EX1_170", "VAN_EX1_248", "VAN_EX1_249", "VAN_EX1_258",
        "VAN_EX1_259", "VAN_EX1_275", "VAN_EX1_277",
    };

    [GroupProof("cards-wave2-b1")]
    internal static void Run()
    {
        Check(Batch.All(AddedCards.Wave2.Contains), "B1 cards are wave-2 cards");
        Cases("cards wave 2 B1", Batch, new (string, Action)[]
        {
            ("VAN_CS1_112", HolyNova), ("VAN_CS1_113", MindControl), ("VAN_CS1_130", HolySmite), ("VAN_CS2_009", MarkOfTheWild),
            ("VAN_CS2_012", Swipe), ("VAN_CS2_032", Flamestrike), ("VAN_CS2_038", AncestralSpirit), ("VAN_CS2_042", FireElemental),
            ("VAN_CS2_045", RockbiterWeapon), ("VAN_CS2_062", Hellfire), ("VAN_CS2_076", Assassinate), ("VAN_CS2_077", Sprint),
            ("VAN_CS2_084", HuntersMark), ("VAN_CS2_088", GuardianOfKings), ("VAN_CS2_089", HolyLight), ("VAN_CS2_093", Consecration),
            ("VAN_CS2_094", HammerOfWrath), ("VAN_CS2_097", TruesilverChampion), ("VAN_CS2_122", RaidLeader), ("VAN_CS2_188", AbusiveSergeant),
            ("VAN_CS2_203", IronbeakOwl), ("VAN_CS2_221", SpitefulSmith), ("VAN_CS2_222", StormwindChampion), ("VAN_CS2_233", BladeFlurry),
            ("VAN_DS1_175", TimberWolf), ("VAN_DS1_184", Tracking), ("VAN_EX1_002", BlackKnight), ("VAN_EX1_005", BigGameHunter),
            ("VAN_EX1_007", AcolyteOfPain), ("VAN_EX1_009", AngryChicken), ("VAN_EX1_014", KingMukla), ("VAN_EX1_085", MindControlTech),
            ("VAN_EX1_093", DefenderOfArgus), ("VAN_EX1_095", GadgetzanAuctioneer), ("VAN_EX1_103", ColdlightSeer), ("VAN_EX1_110", Cairne),
            ("VAN_EX1_116", Leeroy), ("VAN_EX1_129", FanOfKnives), ("VAN_EX1_131", DefiasRingleader), ("VAN_EX1_134", Si7Agent),
            ("VAN_EX1_145", Preparation), ("VAN_EX1_158", SoulOfTheForest), ("VAN_EX1_165", DruidOfTheClaw), ("VAN_EX1_169", Innervate),
            ("VAN_EX1_170", EmperorCobra), ("VAN_EX1_248", FeralSpirit), ("VAN_EX1_249", BaronGeddon), ("VAN_EX1_258", UnboundElemental),
            ("VAN_EX1_259", LightningStorm), ("VAN_EX1_275", ConeOfCold), ("VAN_EX1_277", ArcaneMissiles),
        });
    }

    private const string Yeti = "CS2_182"; // 4/5, no keyword

    private static void Check(bool condition, string message) => Wave2Play.Check(condition, message);

    private static void Stats(string id, int cost, int atk = -1, int health = -1)
    {
        var card = Cards.FromId(id);
        Check(card.Cost == cost && (atk < 0 || card.ATK == atk) && (health < 0 || card.Health == health),
            id + " is " + cost + (atk < 0 ? "" : " " + atk + "/" + health) + " (its own row)");
    }

    private static bool Dead(Controller player, Minion minion) => !player.BoardZone.Contains(minion);

    private static void HolyNova()
    {
        Stats("VAN_CS1_112", 5);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Yeti); mine.Damage = 3; me.Hero.Damage = 5;
        var a = Summon(op, Yeti); var b = Summon(op, Yeti);
        Play(g, me, "VAN_CS1_112");
        Check(a.Health == 3 && b.Health == 3 && op.Hero.Health == 28, "2 damage to every enemy, the hero too (Core 2026: minions only)");
        Check(mine.Health == 4 && me.Hero.Health == 27, "2 healing to every friendly character");
    }

    private static void MindControl()
    {
        Stats("VAN_CS1_113", 10);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var own = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var card = Core2026Proof.Add(me, "VAN_CS1_113");
        Check(!CanTarget(me, card, own) && !CanTarget(me, card, op.Hero), "an enemy minion only");
        PlayHeld(g, me, card, enemy);
        Check(me.BoardZone.Contains(At<Minion>(g, enemy)) && op.BoardZone.Count == 0, "takes control of the enemy minion");
    }

    private static void HolySmite()
    {
        Stats("VAN_CS1_130", 1);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        Play(g, me, "VAN_CS1_130", op.Hero);
        Check(op.Hero.Health == 28, "2 damage to a hero (Core 2026: 3 to a minion only)");
        var enemy = Summon(op, Yeti);
        Play(g, me, "VAN_CS1_130", enemy);
        Check(enemy.Health == 3, "2 damage to a minion");
    }

    private static void MarkOfTheWild()
    {
        Stats("VAN_CS2_009", 2);
        var g = New(CardClass.DRUID); var me = g.Player1;
        var yeti = Summon(me, Yeti);
        Play(g, me, "VAN_CS2_009", yeti);
        Check(yeti.AttackDamage == 6 && yeti.Health == 7 && yeti.HasTaunt, "+2/+2 and Taunt (Core 2026: +2/+3)");
        Check(yeti.AppliedEnchantments.Any(e => e.Card.Id == "VAN_CS2_009e"), "its own enchantment VAN_CS2_009e");
        RoundTrip(g, "Mark of the Wild", game => End(game));
    }

    private static void Swipe()
    {
        Stats("VAN_CS2_012", 4);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var target = Summon(op, Yeti); var other = Summon(op, Yeti); var mine = Summon(me, Yeti);
        Play(g, me, "VAN_CS2_012", target);
        Check(target.Health == 1 && other.Health == 4 && op.Hero.Health == 29 && mine.Health == 5, "4 to the target, 1 to every other enemy");
    }

    private static void Flamestrike()
    {
        Stats("VAN_CS2_032", 7);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var a = Summon(op, Yeti); var b = Summon(op, Yeti); var mine = Summon(me, Yeti);
        Play(g, me, "VAN_CS2_032");
        Check(a.Health == 1 && b.Health == 1 && op.Hero.Health == 30 && mine.Health == 5, "4 to each enemy minion, not the hero");
    }

    private static void AncestralSpirit()
    {
        Stats("VAN_CS2_038", 2);
        var g = New(CardClass.SHAMAN); var me = g.Player1;
        var yeti = Summon(me, Yeti); yeti.Damage = 2;
        Play(g, me, "VAN_CS2_038", yeti);
        RoundTrip(g, "Ancestral Spirit", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, yeti));
            var back = game.Player1.BoardZone.Single();
            Check(back.Card.Id == Yeti && back.Health == 5 && back.Id != yeti.Id, "the destroyed minion returns, at full Health");
        });
    }

    private static void FireElemental()
    {
        Stats("VAN_CS2_042", 6, 6, 5);
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti);
        Play(g, me, "VAN_CS2_042", enemy);
        Check(enemy.Health == 2, "Battlecry: 3 damage (Core 2026: 4)");
        Play(g, me, "VAN_CS2_042", op.Hero);
        Check(op.Hero.Health == 27, "a hero too");
    }

    private static void RockbiterWeapon()
    {
        Stats("VAN_CS2_045", 1);
        var g = New(CardClass.SHAMAN); var me = g.Player1;
        var yeti = Summon(me, Yeti);
        var card = Core2026Proof.Add(me, "VAN_CS2_045");
        Check(!CanTarget(me, card, g.Player2.Hero), "a friendly character only");
        PlayHeld(g, me, card, yeti);
        Check(yeti.AttackDamage == 7, "+3 Attack");
        End(g);
        Check(yeti.AttackDamage == 4, "this turn only");
    }

    private static void Hellfire()
    {
        Stats("VAN_CS2_062", 4);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        Play(g, me, "VAN_CS2_062");
        Check(mine.Health == 2 && enemy.Health == 2 && me.Hero.Health == 27 && op.Hero.Health == 27, "3 damage to every character");
    }

    private static void Assassinate()
    {
        Stats("VAN_CS2_076", 5);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti); var own = Summon(me, Yeti);
        var card = Core2026Proof.Add(me, "VAN_CS2_076");
        Check(!CanTarget(me, card, own), "an enemy minion only");
        PlayHeld(g, me, card, enemy);
        Check(Dead(op, enemy), "destroys it");
    }

    private static void Sprint()
    {
        Stats("VAN_CS2_077", 7);
        var g = New(CardClass.ROGUE); var me = g.Player1;
        int deck = me.DeckZone.Count;
        Play(g, me, "VAN_CS2_077");
        Check(me.HandZone.Count == 4 && me.DeckZone.Count == deck - 4, "draws 4 cards");
    }

    private static void HuntersMark()
    {
        Stats("VAN_CS2_084", 0);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti);
        Play(g, me, "VAN_CS2_084", enemy);
        Check(enemy.Health == 1 && enemy.BaseHealth == 1, "Health becomes 1");
    }

    private static void GuardianOfKings()
    {
        Stats("VAN_CS2_088", 7, 5, 6);
        var g = New(CardClass.PALADIN); var me = g.Player1;
        me.Hero.Damage = 10;
        var guardian = (Minion)Play(g, me, "VAN_CS2_088");
        Check(me.Hero.Health == 26 && !guardian.HasTaunt, "Battlecry: restores 6 to the hero; no Taunt (Core 2026: Taunt)");
    }

    private static void HolyLight()
    {
        Stats("VAN_CS2_089", 2);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(op, Yeti); yeti.Damage = 4;
        Play(g, me, "VAN_CS2_089", yeti);
        Check(yeti.Health == 5, "restores 6 to any character");
        me.Hero.Damage = 10;
        Play(g, me, "VAN_CS2_089", me.Hero);
        Check(me.Hero.Health == 26, "the hero too");
    }

    private static void Consecration()
    {
        Stats("VAN_CS2_093", 4);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti); var mine = Summon(me, Yeti);
        Play(g, me, "VAN_CS2_093");
        Check(enemy.Health == 3 && op.Hero.Health == 28 && mine.Health == 5 && me.Hero.Health == 30, "2 to every enemy");
    }

    private static void HammerOfWrath()
    {
        Stats("VAN_CS2_094", 4);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        Play(g, me, "VAN_CS2_094", op.Hero);
        Check(op.Hero.Health == 27 && me.HandZone.Count == 1, "3 damage and a card drawn");
    }

    private static void TruesilverChampion()
    {
        Stats("VAN_CS2_097", 4, 4, 2);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        Play(g, me, "VAN_CS2_097");
        Check(me.Hero.Weapon?.Card.Id == "VAN_CS2_097" && me.Hero.Weapon.AttackDamage == 4 && me.Hero.Weapon.Durability == 2, "a 4/2 weapon");
        me.Hero.Damage = 5;
        RoundTrip(g, "Truesilver Champion", game =>
        {
            var hero = game.Player1.Hero;
            var attack = game.Player1.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == game.Player2.Hero.Id);
            Check(attack != null && game.Process(attack), "hero attack accepted");
            Check(hero.Health == 27 && game.Player2.Hero.Health == 26, "the hero attacks for 4 and restores 2 to itself");
        });
    }

    private static void RaidLeader()
    {
        Stats("VAN_CS2_122", 3, 2, 2);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var leader = (Minion)Play(g, me, "VAN_CS2_122");
        Check(yeti.AttackDamage == 5 && leader.AttackDamage == 2 && enemy.AttackDamage == 4, "other friendly minions +1 Attack");
        RoundTrip(g, "Raid Leader", game =>
        {
            Summon(game.Player1, Yeti);
            Check(game.Player1.BoardZone.Where(m => m.Card.Id == Yeti).All(m => m.AttackDamage == 5), "a minion summoned later gets it");
            Core2026Proof.Kill(game, At<Minion>(game, leader));
            Check(game.Player1.BoardZone.All(m => m.AttackDamage == 4), "gone with the Raid Leader");
        });
    }

    private static void AbusiveSergeant()
    {
        Stats("VAN_CS2_188", 1, 2, 1);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti);
        Play(g, me, "VAN_CS2_188", enemy);
        Check(enemy.AttackDamage == 6, "Battlecry: +2 Attack");
        End(g);
        Check(enemy.AttackDamage == 4, "this turn only");
        var empty = New(); Play(empty, empty.Player1, "VAN_CS2_188");
        Check(empty.Player1.BoardZone.Count == 1, "played without a target on an empty board");
    }

    private static void IronbeakOwl()
    {
        Stats("VAN_CS2_203", 2, 2, 1);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var taunt = Summon(op, "CS2_179");
        Play(g, me, "VAN_CS2_203", taunt);
        Check(taunt.IsSilenced && !taunt.HasTaunt, "Battlecry: Silence");
    }

    private static void SpitefulSmith()
    {
        Stats("VAN_CS2_221", 5, 4, 6);
        var g = New(CardClass.WARRIOR); var me = g.Player1;
        Play(g, me, "CS2_106");
        var smith = (Minion)Play(g, me, "VAN_CS2_221");
        Check(me.Hero.Weapon.AttackDamage == 3, "no bonus while undamaged");
        smith.Damage = 1;
        g.DeathProcessingAndAuraUpdate();
        Check(me.Hero.Weapon.AttackDamage == 5, "Enrage: the weapon has +2 Attack");
        RoundTrip(g, "Spiteful Smith", game =>
        {
            var smithThere = At<Minion>(game, smith);
            smithThere.Damage = 0;
            game.DeathProcessingAndAuraUpdate();
            Check(game.Player1.Hero.Weapon.AttackDamage == 3, "healed: the bonus goes");
        });
    }

    private static void StormwindChampion()
    {
        Stats("VAN_CS2_222", 7, 6, 6);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var champion = (Minion)Play(g, me, "VAN_CS2_222");
        Check(yeti.AttackDamage == 5 && yeti.Health == 6 && champion.AttackDamage == 6 && champion.Health == 6 && enemy.AttackDamage == 4,
            "other friendly minions +1/+1; a 6/6 itself (Core 2026: 7/7)");
        RoundTrip(g, "Stormwind Champion", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, champion));
            Check(At<Minion>(game, yeti).AttackDamage == 4 && At<Minion>(game, yeti).Health == 5, "gone with the Champion");
        });
    }

    private static void BladeFlurry()
    {
        Stats("VAN_CS2_233", 2);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var card = Core2026Proof.Add(me, "VAN_CS2_233");
        Check(!me.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == card.Id), "needs a weapon");
        Play(g, me, "CS2_106");
        var enemy = Summon(op, Yeti); var mine = Summon(me, Yeti);
        PlayHeld(g, me, card);
        Check(enemy.Health == 2 && op.Hero.Health == 27 && mine.Health == 5 && me.Hero.Weapon == null,
            "the weapon's 3 damage to every enemy, the hero too (CS2_233: minions only); the weapon is destroyed");
    }

    private static void TimberWolf()
    {
        Stats("VAN_DS1_175", 1, 1, 1);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var beast = Summon(me, "CS2_120"); var other = Summon(me, Yeti); var enemyBeast = Summon(op, "CS2_120");
        var wolf = (Minion)Play(g, me, "VAN_DS1_175");
        Check(beast.AttackDamage == 3 && other.AttackDamage == 4 && enemyBeast.AttackDamage == 2 && wolf.AttackDamage == 1,
            "other friendly Beasts +1 Attack");
        RoundTrip(g, "Timber Wolf", game =>
        {
            var later = Summon(game.Player1, "CS2_172");
            Check(later.AttackDamage == 4, "a Beast summoned later gets it");
        });
    }

    private static void Tracking()
    {
        Stats("VAN_DS1_184", 1);
        var g = New(CardClass.HUNTER); var me = g.Player1;
        int deck = me.DeckZone.Count;
        Play(g, me, "VAN_DS1_184");
        Check(me.Choice != null && me.Choice.Choices.Count == 3, "looks at the top 3 cards (Core 2026: Discover)");
        int pick = me.Choice.Choices[1];
        Check(g.Process(ChooseTask.Pick(me, pick)), "pick accepted");
        Check(me.HandZone.Count == 1 && me.HandZone[0].Id == pick && me.DeckZone.Count == deck - 3, "draws one; the other two leave the deck");
    }

    private static void BlackKnight()
    {
        Stats("VAN_EX1_002", 6, 4, 5);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var taunt = Summon(op, "CS2_179"); var plain = Summon(op, Yeti); var ownTaunt = Summon(me, "CS2_179");
        var card = Core2026Proof.Add(me, "VAN_EX1_002");
        Check(!CanTarget(me, card, plain) && !CanTarget(me, card, ownTaunt), "an enemy minion with Taunt only");
        PlayHeld(g, me, card, taunt);
        Check(Dead(op, taunt) && !Dead(op, plain), "destroys it");
    }

    private static void BigGameHunter()
    {
        Stats("VAN_EX1_005", 3, 4, 2);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, "CS2_186"); var yeti = Summon(op, Yeti);
        var card = Core2026Proof.Add(me, "VAN_EX1_005");
        Check(!CanTarget(me, card, yeti), "a minion with 7 or more Attack only");
        PlayHeld(g, me, card, golem);
        Check(Dead(op, golem), "destroys it");
    }

    private static void AcolyteOfPain()
    {
        Stats("VAN_EX1_007", 3, 1, 3);
        var g = New(); var me = g.Player1;
        var acolyte = (Minion)Play(g, me, "VAN_EX1_007");
        RoundTrip(g, "Acolyte of Pain", game =>
        {
            Play(game, game.Player1, "VAN_CS1_130", At<Minion>(game, acolyte));
            Check(game.Player1.HandZone.Count == 1, "takes damage: its owner draws");
            Play(game, game.Player1, "VAN_CS1_130", At<Minion>(game, acolyte));
            Check(game.Player1.HandZone.Count == 2 && Dead(game.Player1, At<Minion>(game, acolyte)) && game.Player2.HandZone.Count == 0,
                "a lethal hit draws too, for its owner only");
        });
    }

    private static void AngryChicken()
    {
        Stats("VAN_EX1_009", 1, 1, 1);
        var g = New(); var me = g.Player1;
        var chicken = (Minion)Play(g, me, "VAN_EX1_009");
        Play(g, me, "VAN_CS2_009", chicken);
        Check(chicken.AttackDamage == 3, "undamaged: no bonus");
        RoundTrip(g, "Angry Chicken", game =>
        {
            var c = At<Minion>(game, chicken);
            Play(game, game.Player1, "VAN_CS1_130", c);
            Check(c.AttackDamage == 8, "Enrage: +5 Attack");
        });
    }

    private static void KingMukla()
    {
        Stats("VAN_EX1_014", 3, 5, 5);
        var g = New(); var me = g.Player1; var op = g.Player2;
        Play(g, me, "VAN_EX1_014");
        Check(op.HandZone.Count == 2 && op.HandZone.All(p => p.Card.Id == "EX1_014t") && me.HandZone.Count == 0, "the opponent gets 2 Bananas");
    }

    private static void MindControlTech()
    {
        Stats("VAN_EX1_085", 3, 3, 3);
        var g = New(); var me = g.Player1; var op = g.Player2;
        for (int i = 0; i < 3; i++) Summon(op, Yeti);
        var held = Core2026Proof.Add(me, "VAN_EX1_085");
        Check(!PoweredUp.IsMet(held), "no glow with 3 enemy minions");
        PlayHeld(g, me, held);
        Check(op.BoardZone.Count == 3 && me.BoardZone.Count == 1, "3 enemy minions: nothing taken");
        Summon(op, Yeti);
        held = Core2026Proof.Add(me, "VAN_EX1_085");
        Check(PoweredUp.IsMet(held), "glows with 4 enemy minions");
        PlayHeld(g, me, held);
        Check(op.BoardZone.Count == 3 && me.BoardZone.Count == 3 && me.BoardZone.Count(m => m.Card.Id == Yeti) == 1, "4 enemy minions: takes control of one");
    }

    private static void DefenderOfArgus()
    {
        Stats("VAN_EX1_093", 4, 2, 3);
        var g = New(); var me = g.Player1;
        var left = Summon(me, Yeti); var right = Summon(me, Yeti); var far = Summon(me, Yeti);
        var source = Core2026Proof.Add(me, "VAN_EX1_093");
        me.BaseMana = 10; me.UsedMana = 0;
        Check(g.Process(PlayCardTask.Any(me, source, null, zonePosition: 1)), "played between the first two minions");
        Check(left.AttackDamage == 5 && left.Health == 6 && left.HasTaunt && right.AttackDamage == 5 && right.HasTaunt
            && far.AttackDamage == 4 && !far.HasTaunt, "Battlecry: adjacent minions +1/+1 and Taunt");
    }

    private static void GadgetzanAuctioneer()
    {
        Stats("VAN_EX1_095", 5, 4, 4);
        var g = New(); var me = g.Player1;
        Play(g, me, "VAN_EX1_095");
        RoundTrip(g, "Gadgetzan Auctioneer", game =>
        {
            Play(game, game.Player1, "GAME_005");
            Check(game.Player1.HandZone.Count == 1, "a spell its owner casts draws a card");
            End(game);
            int hand = game.Player1.HandZone.Count, opponent = game.Player2.HandZone.Count;
            Play(game, game.Player2, "GAME_005");
            Check(game.Player1.HandZone.Count == hand && game.Player2.HandZone.Count == opponent, "the opponent's spell does not");
        });
    }

    private static void ColdlightSeer()
    {
        Stats("VAN_EX1_103", 3, 2, 3);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, "CS2_168"); var theirs = Summon(op, "CS2_168"); var yeti = Summon(me, Yeti);
        var seer = (Minion)Play(g, me, "VAN_EX1_103");
        Check(mine.Health == 3 && theirs.Health == 3 && yeti.Health == 5 && seer.Health == 3,
            "Battlecry: ALL other Murlocs +2 Health, the enemy's too (EX1_103: your Murlocs)");
    }

    private static void Cairne()
    {
        Stats("VAN_EX1_110", 6, 4, 5);
        Stats("VAN_EX1_110t", 4, 4, 5);
        var g = New(); var me = g.Player1;
        var cairne = (Minion)Play(g, me, "VAN_EX1_110");
        Check(!cairne.HasTaunt, "no Taunt (Core 2026: Taunt)");
        RoundTrip(g, "Cairne Bloodhoof", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, cairne));
            var baine = game.Player1.BoardZone.Single();
            Check(baine.Card.Id == "VAN_EX1_110t" && baine.AttackDamage == 4 && baine.Health == 5, "Deathrattle: a 4/5 Baine Bloodhoof, its own token (Core 2026: 5/5)");
        });
    }

    private static void Leeroy()
    {
        Stats("VAN_EX1_116", 4, 6, 2);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var leeroy = (Minion)Play(g, me, "VAN_EX1_116");
        Check(op.BoardZone.Count == 2 && op.BoardZone.All(m => m.Card.Id == "EX1_116t"), "Battlecry: two 1/1 Whelps for the opponent");
        Check(leeroy.HasCharge && me.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == leeroy.Id), "Charge");
    }

    private static void FanOfKnives()
    {
        Stats("VAN_EX1_129", 3);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti); var mine = Summon(me, Yeti);
        Play(g, me, "VAN_EX1_129");
        Check(enemy.Health == 4 && op.Hero.Health == 30 && mine.Health == 5 && me.HandZone.Count == 1, "1 to each enemy minion; draws a card");
    }

    private static void DefiasRingleader()
    {
        Stats("VAN_EX1_131", 2, 3, 2);
        var g = New(CardClass.ROGUE); var me = g.Player1;
        Play(g, me, "VAN_EX1_131");
        Check(me.BoardZone.Count == 1, "no Combo: no Bandit");
        Play(g, me, "VAN_EX1_131");
        Check(me.BoardZone.Count == 3 && me.BoardZone.Count(m => m.Card.Id == "EX1_131t") == 1, "Combo: a 2/1 Defias Bandit");
    }

    private static void Si7Agent()
    {
        Stats("VAN_EX1_134", 3, 3, 3);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        Play(g, me, "GAME_005");
        Play(g, me, "VAN_EX1_134", op.Hero);
        Check(op.Hero.Health == 28, "Combo: 2 damage (Core 2026: 3)");
    }

    private static void Preparation()
    {
        Stats("VAN_EX1_145", 0);
        var g = New(CardClass.ROGUE); var me = g.Player1;
        Play(g, me, "VAN_EX1_145");
        var sprint = Core2026Proof.Add(me, "VAN_CS2_077");
        var minion = Core2026Proof.Add(me, Yeti);
        g.DeathProcessingAndAuraUpdate();
        Check(sprint.Cost == 4 && minion.Cost == 4, "the next spell costs (3) less (EX1_145o: 2); a minion does not");
        RoundTrip(g, "Preparation", game =>
        {
            PlayHeld(game, game.Player1, At<IPlayable>(game, sprint));
            var next = Core2026Proof.Add(game.Player1, "VAN_CS2_077");
            game.DeathProcessingAndAuraUpdate();
            Check(next.Cost == 7, "only the next spell");
        });
    }

    private static void SoulOfTheForest()
    {
        Stats("VAN_EX1_158", 4);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var a = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        Play(g, me, "VAN_EX1_158");
        RoundTrip(g, "Soul of the Forest", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, a));
            Core2026Proof.Kill(game, At<Minion>(game, enemy));
            Check(game.Player1.BoardZone.Single().Card.Id == "EX1_158t" && game.Player2.BoardZone.Count == 0,
                "your minions: Deathrattle summons a 2/2 Treant; not the enemy's");
        });
    }

    private static void DruidOfTheClaw()
    {
        Stats("VAN_EX1_165", 5, 4, 4);
        var g = New(CardClass.DRUID); var me = g.Player1;
        Play(g, me, "VAN_EX1_165", chooseOne: 1);
        var cat = me.BoardZone.Single();
        Check(cat.Card.Id == "VAN_EX1_165t1" && cat.AttackDamage == 4 && cat.Health == 4 && cat.HasCharge
            && me.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == cat.Id), "Cat Form: a 4/4 with Charge (EX1_165t1 is 7/6 Rush)");
        Play(g, me, "VAN_EX1_165", chooseOne: 2);
        var bear = me.BoardZone.Single(m => m.Id != cat.Id);
        Check(bear.Card.Id == "VAN_EX1_165t2" && bear.AttackDamage == 4 && bear.Health == 6 && bear.HasTaunt && !bear.HasCharge,
            "Bear Form: a 4/6 with Taunt (EX1_165t2 is 4/9)");
        // Choose Both (Fandral Staghelm) plays both options in turn: the second transform wins, a 4/6 with Taunt. The card has no
        // Choose Both form of its own (no Classic-format Fandral exists).
        var both = New(CardClass.DRUID); var p = both.Player1;
        Summon(p, "OG_044");
        Play(both, p, "VAN_EX1_165");
        Check(p.BoardZone.Count(m => m.Card.Id == "VAN_EX1_165t2") == 1, "Choose Both: both options, the Bear Form last");
    }

    private static void Innervate()
    {
        Stats("VAN_EX1_169", 0);
        var g = New(CardClass.DRUID); var me = g.Player1;
        me.BaseMana = 3; me.UsedMana = 0; me.TemporaryMana = 0;
        var card = Core2026Proof.Add(me, "VAN_EX1_169");
        var task = me.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == card.Id);
        Check(g.Process(task), "played");
        Check(me.TemporaryMana == 2 && me.RemainingMana == 5, "2 Mana Crystals this turn (EX1_169: 1)");
    }

    private static void EmperorCobra()
    {
        Stats("VAN_EX1_170", 3, 2, 3);
        Check(Cards.FromId("VAN_EX1_170").Poisonous && EffectModules.ByDbfId[69874] == "VAN_EX1_170", "Poisonous (module; the row's tag 1944)");
        var g = New(); var me = g.Player1; var op = g.Player2;
        var cobra = (Minion)Play(g, me, "VAN_EX1_170");
        var yeti = Summon(op, Yeti);
        RoundTrip(g, "Emperor Cobra", game =>
        {
            Core2026Proof.Attack(game, At<Minion>(game, cobra), At<Minion>(game, yeti));
            Check(Dead(game.Player2, At<Minion>(game, yeti)), "destroys a minion it damages");
        });
    }

    private static void FeralSpirit()
    {
        Stats("VAN_EX1_248", 3);
        Stats("VAN_EX1_tk11", 2, 2, 3);
        var g = New(CardClass.SHAMAN); var me = g.Player1;
        Play(g, me, "VAN_EX1_248");
        Check(me.BoardZone.Count == 2 && me.BoardZone.All(m => m.Card.Id == "VAN_EX1_tk11" && m.HasTaunt && m.AttackDamage == 2 && m.Health == 3
            && !m.Card.IsRace(Race.BEAST)), "two 2/3 Spirit Wolves with Taunt, no minion type (EX1_tk11 is a Beast)");
        Check(me.OverloadOwed == 2, "Overload: (2) (EX1_248: 1)");
    }

    private static void BaronGeddon()
    {
        Stats("VAN_EX1_249", 7, 7, 5);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var baron = (Minion)Play(g, me, "VAN_EX1_249");
        RoundTrip(g, "Baron Geddon", game =>
        {
            End(game);
            Check(At<Minion>(game, mine).Health == 3 && At<Minion>(game, enemy).Health == 3 && game.Player1.Hero.Health == 28
                && game.Player2.Hero.Health == 28 && At<Minion>(game, baron).Health == 5, "end of its owner's turn: 2 to every other character");
            End(game);
            Check(game.Player2.Hero.Health == 28, "not at the end of the opponent's turn");
        });
    }

    private static void UnboundElemental()
    {
        Stats("VAN_EX1_258", 3, 2, 4);
        var g = New(CardClass.SHAMAN); var me = g.Player1;
        var elemental = (Minion)Play(g, me, "VAN_EX1_258");
        RoundTrip(g, "Unbound Elemental", game =>
        {
            Play(game, game.Player1, "EX1_243");
            Check(At<Minion>(game, elemental).AttackDamage == 3 && At<Minion>(game, elemental).Health == 5, "an Overload card: +1/+1");
            Play(game, game.Player1, Yeti);
            Check(At<Minion>(game, elemental).AttackDamage == 3, "another card: nothing");
            End(game);
            Play(game, game.Player2, "EX1_243");
            Check(At<Minion>(game, elemental).AttackDamage == 3, "the opponent's Overload card: nothing");
        });
    }

    private static void LightningStorm()
    {
        Stats("VAN_EX1_259", 3);
        var seen = new HashSet<int>();
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.SHAMAN, seed); var me = g.Player1; var op = g.Player2;
            var enemies = new[] { Summon(op, Yeti), Summon(op, Yeti), Summon(op, Yeti) };
            var mine = Summon(me, Yeti);
            Play(g, me, "VAN_EX1_259");
            foreach (var e in enemies) seen.Add(e.Damage);
            Check(enemies.All(e => e.Damage == 2 || e.Damage == 3) && op.Hero.Health == 30 && mine.Health == 5 && me.OverloadOwed == 2,
                "2 to 3 damage to each enemy minion; Overload: (2)");
        }
        Check(seen.SetEquals(new[] { 2, 3 }), "both amounts occur (Core 2026: 3 flat)");
    }

    private static void ConeOfCold()
    {
        Stats("VAN_EX1_275", 4);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var a = Summon(op, Yeti); var b = Summon(op, Yeti); var c = Summon(op, Yeti); var d = Summon(op, Yeti);
        Play(g, me, "VAN_EX1_275", b);
        Check(new[] { a, b, c }.All(m => m.IsFrozen && m.Health == 4) && !d.IsFrozen && d.Health == 5, "the target and its neighbours: Freeze and 1 damage");
    }

    private static void ArcaneMissiles()
    {
        Stats("VAN_EX1_277", 1);
        bool hero = false, minion = false;
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.MAGE, seed); var me = g.Player1; var op = g.Player2;
            var enemy = Summon(op, Yeti); var mine = Summon(me, Yeti);
            Play(g, me, "VAN_EX1_277");
            Check(enemy.Damage + op.Hero.Damage == 3 && mine.Damage == 0 && me.Hero.Damage == 0, "3 damage split among the enemy characters");
            hero |= op.Hero.Damage > 0; minion |= enemy.Damage > 0;
        }
        Check(hero && minion, "both the hero and the minion are hit across seeds");
    }
}
