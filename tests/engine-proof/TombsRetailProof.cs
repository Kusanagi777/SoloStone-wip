using System.Text.RegularExpressions;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

// The retail Tombs of Terror (plan docs/superpowers/plans/2026-12-06-tombs-of-terror-retail.md).
// Group "tombs-heroic-powers" (Task 3): the 38 Heroic boss powers (ULDA_BOSS_NNpx and the Plague Lords' px phase powers).
// TH0 the card data holds 38 px powers and each is scripted;
// TH1 each px power, held by a boss in a run fight, is usable (or casts by its rule, or is a Passive) and resolves for the boss's
//     side without a fault through a boss turn, a run player's turn and the next boss turn, at its CardDefs Cost (build 254477;
//     no COST tag: 0);
// TH2 a px that differs from its Normal power in numbers or in its target shows the px numbers or target;
// TH3 the boss's fair view after a px power that copies or steals the run player's cards (27px, 43px, 65px) holds none of the
//     run player's hidden cards.
internal static partial class TombsRetailProof
{
    private const string Yeti = "CS2_182", Wisp = "CS2_231", Missiles = "EX1_277", Golem = "CS2_186", Raider = "CS2_168", Bomb = "BOT_031";
    // A card only the run player holds (hand and deck): the boss's fair view must never name it.
    private const string Marker = "EX1_062";
    private static readonly List<string> Failures = new();

    // CardDefs build 254477: each px power's COST tag (none: 0), and the hero whose form holds it.
    private static readonly Dictionary<string, (int Cost, string Hero)> Px = new()
    {
        ["ULDA_BOSS_01px"] = (2, "ULDA_BOSS_01h"), ["ULDA_BOSS_02px"] = (2, "ULDA_BOSS_02h"), ["ULDA_BOSS_04px"] = (1, "ULDA_BOSS_04h"),
        ["ULDA_BOSS_08px"] = (0, "ULDA_BOSS_08h"), ["ULDA_BOSS_12px"] = (1, "ULDA_BOSS_12h"), ["ULDA_BOSS_15px"] = (1, "ULDA_BOSS_15h"),
        ["ULDA_BOSS_17px"] = (1, "ULDA_BOSS_17h"), ["ULDA_BOSS_18px"] = (0, "ULDA_BOSS_18h"), ["ULDA_BOSS_19px"] = (1, "ULDA_BOSS_19h"),
        ["ULDA_BOSS_22px"] = (0, "ULDA_BOSS_22h"), ["ULDA_BOSS_24px"] = (0, "ULDA_BOSS_24h"), ["ULDA_BOSS_27px"] = (2, "ULDA_BOSS_27h"),
        ["ULDA_BOSS_31px"] = (1, "ULDA_BOSS_31h"), ["ULDA_BOSS_36px"] = (1, "ULDA_BOSS_36h"), ["ULDA_BOSS_37px3"] = (0, "ULDA_BOSS_37h3"),
        ["ULDA_BOSS_38px1"] = (0, "ULDA_BOSS_38h2"), ["ULDA_BOSS_38px3"] = (0, "ULDA_BOSS_38h3"), ["ULDA_BOSS_39px2"] = (0, "ULDA_BOSS_39h2"),
        ["ULDA_BOSS_39px3"] = (10, "ULDA_BOSS_39h3"), ["ULDA_BOSS_40px2"] = (0, "ULDA_BOSS_40h2"), ["ULDA_BOSS_41px"] = (1, "ULDA_BOSS_41h"),
        ["ULDA_BOSS_42px"] = (1, "ULDA_BOSS_42h"), ["ULDA_BOSS_43px"] = (0, "ULDA_BOSS_43h"), ["ULDA_BOSS_44px"] = (1, "ULDA_BOSS_44h"),
        ["ULDA_BOSS_49px"] = (2, "ULDA_BOSS_49h"), ["ULDA_BOSS_53px"] = (0, "ULDA_BOSS_53h"), ["ULDA_BOSS_57px"] = (0, "ULDA_BOSS_57h"),
        ["ULDA_BOSS_59px"] = (1, "ULDA_BOSS_59h"), ["ULDA_BOSS_60px"] = (2, "ULDA_BOSS_60h"), ["ULDA_BOSS_61px"] = (2, "ULDA_BOSS_61h"),
        ["ULDA_BOSS_65px"] = (1, "ULDA_BOSS_65h"), ["ULDA_BOSS_66px"] = (2, "ULDA_BOSS_66h"), ["ULDA_BOSS_70px"] = (0, "ULDA_BOSS_70h"),
        ["ULDA_BOSS_71px"] = (1, "ULDA_BOSS_71h"), ["ULDA_BOSS_74px"] = (1, "ULDA_BOSS_74h"), ["ULDA_BOSS_75px"] = (1, "ULDA_BOSS_75h"),
        ["ULDA_BOSS_76px"] = (1, "ULDA_BOSS_76h"), ["ULDA_BOSS_77px"] = (0, "ULDA_BOSS_77h"),
    };

    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, message);

    [GroupProof("tombs-heroic-powers")]
    internal static void Run()
    {
        Failures.Clear();
        var px = Cards.All.Where(c => Regex.IsMatch(c.Id, @"^ULDA_BOSS_\d\dpx\d?$")).Select(c => c.Id).OrderBy(id => id, StringComparer.Ordinal).ToList();
        Case("TH0 the card data holds the 38 px powers and each is scripted", () =>
        {
            Check(px.SequenceEqual(Px.Keys.OrderBy(id => id, StringComparer.Ordinal)), "px powers in the card data: " + px.Count + " " + string.Join(",", px.Except(Px.Keys)));
            var missing = px.Where(id => !DungeonRunEncounters.IsScripted(id)).ToList();
            Check(missing.Count == 0, "not scripted: " + string.Join(", ", missing));
        });
        foreach (string id in Px.Keys)
            Case("TH1 " + id + " " + Cards.FromId(id).Name + " for the boss", () => Exercise(id, leak: false));
        Case("TH2 01px Boom Bullets gives the other Goblin Bombs +2 Attack", () =>
        {
            var g = Fight("ULDA_BOSS_01px"); var old = Summon(g.Player2, Bomb); Press(g);
            Check(old.AttackDamage == 2 && g.Player2.BoardZone.Count(m => m.Card.Id == Bomb) == 2, "old Bomb attack " + old.AttackDamage);
        });
        Case("TH2 22px Power of Wrath deals 2 to every damaged minion", () =>
        {
            var g = Fight("ULDA_BOSS_22px"); var y = Summon(g.Player1, Yeti); y.Damage = 1; var w = Summon(g.Player2, Golem); Press(g);
            Check(y.Damage == 3 && w.Damage == 0, "Yeti " + y.Damage + ", undamaged Golem " + w.Damage);
        });
        Case("TH2 27px \"Retired\" Treasure Hunter's copy costs (2) less", () =>
        {
            var g = Fight("ULDA_BOSS_27px"); Press(g);
            var copy = g.Player2.HandZone.Single();
            Check(copy.Cost == Math.Max(0, copy.Card.Cost - 2), copy.Card.Id + " costs " + copy.Cost + ", printed " + copy.Card.Cost);
        });
        Case("TH2 36px Madness Incarnate gives +3 Attack this turn", () =>
        {
            var g = Fight("ULDA_BOSS_36px"); Summon(g.Player1, Golem); Press(g);
            Check(g.Player2.Hero.AttackDamage == 3, "hero attack " + g.Player2.Hero.AttackDamage);
        });
        Case("TH2 38px1 Evoke Panic forces the run player's lowest-Health minion, not the boss's", PanicEnemyRow);
        Case("TH2 38px3 Murmurs of Mortality destroys a random enemy minion after a friendly minion dies", () =>
        {
            var g = Fight("ULDA_BOSS_38px3"); var y = Summon(g.Player1, Yeti); var w = Summon(g.Player2, Wisp); Kill(g, w);
            Check(y.Zone?.Type == Zone.GRAVEYARD || y.ToBeDestroyed, "run player's Yeti in " + y.Zone?.Type);
        });
        Case("TH2 39px2 Ashes Anew destroys an enemy Murloc and summons a Scaly Golem for the boss", () =>
        {
            var g = Fight("ULDA_BOSS_39px2"); var r = Summon(g.Player1, Raider); Press(g, r);
            Check(r.Zone?.Type == Zone.GRAVEYARD && g.Player2.BoardZone.Count(m => m.Card.Id == DungeonRunEncounters.ScalyGolem) == 1, "Raider in " + r.Zone?.Type + ", boss board " + g.Player2.BoardZone.Count);
        });
        Case("TH2 49px Demon Emissary summons a Demon that costs (5) or less", () =>
        {
            int above3 = 0;
            for (int seed = 1; seed <= 24; seed++)
            {
                var g = Fight("ULDA_BOSS_49px", seed); Press(g);
                var d = g.Player2.BoardZone.Single();
                Check(d.Card.IsRace(Race.DEMON) && d.Card.Cost <= 5, d.Card.Id + " cost " + d.Card.Cost);
                if (d.Card.Cost > 3) above3++;
            }
            Check(above3 > 0, "no Demon above (3) in 24 seeds");
        });
        Case("TH2 66px Lord of the South Wind gives the servant Taunt, Windfury, Rush and Divine Shield", () =>
        {
            var g = Fight("ULDA_BOSS_66px"); Press(g);
            var s = g.Player2.BoardZone.Single();
            Check(s.Card.Id == DungeonRunEncounters.TombsD.Servant && s.HasTaunt && s.HasWindfury && s.IsRush && s.HasDivineShield, "servant " + s.Card.Id);
        });
        Case("TH2 75px Hunt the Weak deals 2, then 4 after its target survives", () =>
        {
            var g = Fight("ULDA_BOSS_75px"); var golem = Summon(g.Player1, Golem); Press(g, golem);
            Check(golem.Damage == 2, "first hit " + golem.Damage);
            End(g); End(g); Press(g, golem);
            Check(golem.Damage == 6, "second hit total " + golem.Damage);
        });
        foreach (string id in new[] { "ULDA_BOSS_27px", "ULDA_BOSS_43px", "ULDA_BOSS_65px" })
            Case("TH3 " + id + " " + Cards.FromId(id).Name + ": the boss's fair view holds no hidden card of the run player", () => Exercise(id, leak: true));
        if (Failures.Count != 0)
            throw new Exception($"Tombs Heroic powers: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Tombs Heroic powers: the 38 px powers resolve for the boss at their CardDefs costs and numbers, no leak");
    }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.Message}" + (e is ArgumentException || e is NullReferenceException || e is InvalidOperationException || e is InvalidCastException ? " at " + e.StackTrace?.Trim().Split('\n').Take(3).Aggregate((a, b) => a + " / " + b.Trim()) : "")); }
    }

    // ------------------------------------------------------------------ fixture

    // A run fight through the run setup: the run player (player 1, Mage, Yetis and the marker in hand and deck) and the boss
    // (player 2, the Tombs hero whose form holds `power`, a Yeti deck); the boss to act with 10 Mana and an empty hand.
    private static Game Fight(string power, int seed = 7)
    {
        var playerDeck = Enumerable.Repeat(Yeti, 29).Append(Marker).Select(Cards.FromId).ToList();
        var bossDeck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = playerDeck,
            BossHero = Cards.FromId(Px[power].Hero), BossHeroPowerId = power, BossHealth = 30, BossDeck = bossDeck,
            EncounterId = "proof", EncounterDeck = true,
        };
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        if (!g.Player1.HandZone.Any(p => p.Card.Id == Marker)) InHand(g.Player1, Marker);
        End(g);
        Check(g.CurrentPlayer == g.Player2 && g.Player2.Hero.HeroPower.Card.Id == power, "fixture: the boss acts with " + power);
        foreach (var p in g.Player2.HandZone.ToArray()) g.Player2.SetasideZone.Add(g.Player2.HandZone.Remove(p));
        Mana(g.Player2);
        return g;
    }

    private static IPlayable InHand(Controller c, string id)
    {
        if (c.HandZone.IsFull) c.SetasideZone.Add(c.HandZone.Remove(c.HandZone[0]));
        var e = Entity.FromCard(c, Cards.FromId(id));
        Generic.AddHandPhase.Invoke(c, e);
        c.Game.DeathProcessingAndAuraUpdate();
        return e;
    }

    private static void Mana(Controller c) { c.BaseMana = 10; c.UsedMana = 0; c.TemporaryMana = 0; c.OverloadLocked = 0; c.OverloadOwed = 0; }

    private static List<PlayerTask> Powers(Controller c) => c.Options().Where(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER).ToList();

    // The boss presses its power (at `target` when given, else a use its AI would make, else the first legal one) and pays it.
    private static void Press(Game g, ICharacter target = null)
    {
        var boss = g.Player2;
        Mana(boss);
        var uses = Powers(boss);
        var use = target != null ? uses.FirstOrDefault(t => t.ActionTarget == target) : uses.FirstOrDefault(DungeonRunEncounters.BossWouldUse) ?? uses.FirstOrDefault();
        Check(use != null, "the power is not offered (" + uses.Count + " uses)");
        int cost = boss.Hero.HeroPower.Cost;
        Check(g.Process(use), "the press was refused");
        Check(boss.UsedMana == cost, "paid " + boss.UsedMana + ", cost " + cost);
        Choices(g);
    }

    private static void PlayFrom(Game g, IPlayable card, ICharacter target = null)
    {
        var c = g.CurrentPlayer;
        Mana(c);
        var task = c.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == card.Id && (target == null || t.Target?.Id == target.Id));
        Check(task != null, "legal play missing: " + card.Card.Id);
        Check(g.Process(task), "play rejected: " + card.Card.Id);
        Choices(g);
    }

    private static void Choices(Game g)
    {
        for (int i = 0; i < 5 && g.CurrentPlayer.Choice != null; i++)
            Check(g.Process(ChooseTask.Pick(g.CurrentPlayer, g.CurrentPlayer.Choice.Choices[0])), "choice accepted");
    }

    private static void Ready(Minion m) { m.IsExhausted = false; m.NumAttacksThisTurn = 0; }

    // The boss's fair view (as the boss's pilot builds it) never names the marker in the run player's hand or deck.
    private static void NoLeak(Game g)
    {
        var bot = FairBotState.Create(g, g.Player2.PlayerId, 1, DeckStyle.Tempo, new FairOptions { TrackOwnDeck = true });
        var view = bot.FingerprintGame;
        var player = view.Player1.PlayerId == g.Player1.PlayerId ? view.Player1 : view.Player2;
        Check(player.HandZone.All(p => p.Card.Id != Marker) && player.DeckZone.All(p => p.Card.Id != Marker), "the boss's fair view names the run player's hidden marker card");
    }

    // ------------------------------------------------------------------ TH1 / TH3

    // Both boards hold a damaged Yeti and a Wisp (the run player's also a Murloc), the boss holds a spell and a minion and two
    // friendly minions of it died this game (one with Reborn); the boss casts the spell and uses its power, the run player attacks the boss's hero,
    // and the boss starts its next turn.
    private static void Exercise(string id, bool leak)
    {
        var g = Fight(id);
        var boss = g.Player2;
        var player = g.Player1;
        var hp = boss.Hero.HeroPower;
        Check(hp.Cost == Px[id].Cost, "cost " + hp.Cost + ", CardDefs " + Px[id].Cost);
        Kill(g, Summon(boss, Wisp));
        // A Reborn minion of the boss's died this game (Mummy Ritual's corpse); its Reborn copy stays on the board.
        Kill(g, Summon(boss, Cards.All.Where(c => c.Collectible && c.Implemented && c.Type == CardType.MINION && c[GameTag.REBORN] == 1).OrderBy(c => c.Id, StringComparer.Ordinal).First().Id));
        Summon(boss, Yeti).Damage = 1;
        Summon(boss, Wisp);
        var attacker = Summon(player, Yeti);
        attacker.Damage = 1;
        Summon(player, Wisp);
        Summon(player, Raider);
        InHand(boss, Yeti);
        var spell = InHand(boss, Missiles);
        PlayFrom(g, spell);
        bool pressed = false;
        Mana(boss);
        if (g.State == State.RUNNING && Powers(boss).Count > 0) { Press(g); pressed = true; }
        if (g.State == State.RUNNING) End(g);
        if (g.State == State.RUNNING && attacker.Zone == player.BoardZone && !attacker.IsFrozen)
        {
            Ready(attacker);
            var attack = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source == attacker && t.Target == boss.Hero);
            if (attack != null) Check(g.Process(attack), "the run player's attack was refused");
        }
        if (g.State == State.RUNNING) End(g);
        Check(g.State == State.RUNNING || g.State == State.COMPLETE, "game state " + g.State);
        bool passive = Cards.FromId(id).Text?.Contains("Passive") == true;
        Check(pressed || passive || DungeonRunEncounters.AutoCasts(boss.Hero.HeroPower) > 0, "neither pressed, Passive nor cast by its rule");
        if (leak) NoLeak(g);
    }

    // ------------------------------------------------------------------ TH2

    // The boss's row holds a 1-Health Wisp beside a Yeti (the lowest Health of both rows); the run player's row a Yeti beside a
    // War Golem. The Heroic power forces the run player's Yeti (its row's lowest) to attack the Golem; the boss's Wisp is untouched.
    private static void PanicEnemyRow()
    {
        var g = Fight("ULDA_BOSS_38px1");
        var wisp = Summon(g.Player2, Wisp);
        Summon(g.Player2, Yeti);
        var yeti = Summon(g.Player1, Yeti);
        var golem = Summon(g.Player1, Golem);
        Press(g);
        Check(golem.Damage == 4 && wisp.Damage == 0 && wisp.Zone?.Type == Zone.PLAY, "Golem damage " + golem.Damage + ", boss's Wisp damage " + wisp.Damage + " in " + wisp.Zone?.Type);
        Check(yeti.Zone?.Type != Zone.PLAY || yeti.Damage == 7, "Yeti damage " + yeti.Damage);
    }
}
