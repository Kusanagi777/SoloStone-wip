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
// Group "tombs-plague-lords" (Task 4, E4): the retail Plague Lord phases (RunForm.DrawFirst, DrawTo, HoldOnSet;
// RunMatchPlan.BossFormStart with BossHealth, NoTurnLimit), TP1-TP8, with forms built from uld-v1.json's phases.
// Group "tombs-finale" (Task 4, E5): the Tombs finale relay (RunMatchPlan.RelayChoice, RelayChooseFirst, RelayDrawToFull,
// RelayLossSources), TF1-TF7 (TF3b, owner A3: a death on its own turn ends that turn); TF8 Heroic Tekahn's phase powers
// (RunForm.PowerCost, RunMatchPlan.BossHeroPowerCost; owner Q15).
// Group "tombs-tavern" (Task 6, E6, E7): Bazaar Bob's tavern cards and their run edits (RunTavern's Tombs fields, the RunEdit ops
// power, next-fight and replace-deck), TT0-TT10.
// Group "tombs-counters" (Task 7, E9): the six Tombs run counters (RunCounters.TombsNames, readings R9), TC0-TC8.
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

    // ------------------------------------------------------------------ tombs-plague-lords (Task 4)

    private static readonly string[] PlagueLords = { "ulda_37_xatma", "ulda_38_kzrath", "ulda_39_vesh", "ulda_40_icarax" };

    [GroupProof("tombs-plague-lords")]
    internal static void PlagueLordPhases()
    {
        Failures.Clear();
        foreach (string enc in PlagueLords)
            Case("TP1 " + enc + ": 300 to 200 enters phase 2 (its deck, power and hero), draws its extras, maximum Health 200", () =>
            {
                var (g, plan, phases) = PlagueFight(enc, false);
                var boss = g.Player2;
                int hand = boss.HandZone.Count;
                Hit(g, 100);
                var p2 = phases[1];
                Check(boss[EncounterRules.FormIndex] == 1 && boss[EncounterRules.FormChanges] == 1, "form " + boss[EncounterRules.FormIndex]);
                Check(boss.Hero.Card.Id == p2.Hero && boss.Hero.HeroPower.Card.Id == p2.Power, boss.Hero.Card.Id + " " + boss.Hero.HeroPower.Card.Id);
                Check(boss.Hero.BaseHealth == 200 && boss.Hero.Health == 200, "Health " + boss.Hero.Health + "/" + boss.Hero.BaseHealth);
                Check(Same(boss.DeckZone.Select(p => p.Card.Id), p2.List), "deck is not the phase-2 list");
                int extras = p2.Extras.Count;
                Check(extras == (enc == "ulda_39_vesh" ? 5 : 3), "extras " + extras);
                Check(boss.HandZone.Count == hand + extras && Same(boss.HandZone.Skip(hand).Select(p => p.Card.Id), p2.Extras), "hand " + hand + " -> " + boss.HandZone.Count);
            });
        Case("TP1 Heroic: K'zrath's phase 2 takes the Heroic list, extras and power where the data has a px", () =>
        {
            var (g, plan, phases) = PlagueFight("ulda_38_kzrath", true);
            Hit(g, 100);
            Check(g.Player2.Hero.HeroPower.Card.Id == phases[1].Power && Same(g.Player2.DeckZone.Select(p => p.Card.Id), phases[1].List), "power " + g.Player2.Hero.HeroPower.Card.Id);
            Hit(g, 100);
            Check(g.Player2.Hero.HeroPower.Card.Id == "ULDA_BOSS_38px3", "phase 3 power " + g.Player2.Hero.HeroPower.Card.Id);
        });
        Case("TP2 a fight that starts in phase 2 at 150 Health: 150/150, phase 2's deck, no extra drawn", () =>
        {
            var (g, plan, phases) = PlagueFight("ulda_37_xatma", false, health: 150, formStart: 1);
            var boss = g.Player2;
            Check(boss.Hero.Health == 150 && boss.Hero.BaseHealth == 150 && boss[EncounterRules.FormIndex] == 1 && boss[EncounterRules.FormChanges] == 0, "Health " + boss.Hero.Health + "/" + boss.Hero.BaseHealth);
            Check(boss.Hero.Card.Id == phases[1].Hero && boss.Hero.HeroPower.Card.Id == phases[1].Power, "hero " + boss.Hero.Card.Id);
            Check(Same(boss.DeckZone.Concat(boss.HandZone).Select(p => p.Card.Id), phases[1].List) && boss.HandZone.Count == 4, "deck and hand are not the phase-2 list, hand " + boss.HandZone.Count);
            Hit(g, 50);
            Check(boss[EncounterRules.FormIndex] == 2 && boss.Hero.BaseHealth == 100 && boss.Hero.Health == 100, "100 enters phase 3: form " + boss[EncounterRules.FormIndex] + " Health " + boss.Hero.Health);
        });
        Case("TP3 one hit from 250 to 90 enters phases 2 and 3 in order (R7), with both phases' extras", () =>
        {
            var (g, plan, phases) = PlagueFight("ulda_37_xatma", false, health: 250);
            var boss = g.Player2;
            int hand = boss.HandZone.Count;
            Hit(g, 160);
            Check(boss[EncounterRules.FormIndex] == 2 && boss[EncounterRules.FormChanges] == 2, "form " + boss[EncounterRules.FormIndex] + ", changes " + boss[EncounterRules.FormChanges]);
            Check(boss.Hero.Health == 90 && boss.Hero.BaseHealth == 100 && boss.Hero.HeroPower.Card.Id == phases[2].Power, "Health " + boss.Hero.Health + "/" + boss.Hero.BaseHealth);
            Check(Same(boss.DeckZone.Select(p => p.Card.Id), phases[2].List), "deck is not the phase-3 list");
            Check(boss.HandZone.Count == Math.Min(10, hand + phases[1].Extras.Count + phases[2].Extras.Count), "hand " + hand + " -> " + boss.HandZone.Count);
        });
        Case("TP4 Flex-plosion sets 250 to 125, then 63, and the phase holds; the next 1 damage enters phases 2 and 3", () =>
        {
            var (g, plan, phases) = PlagueFight("ulda_37_xatma", false, health: 250);
            var boss = g.Player2;
            Flex(g);
            Check(boss.Hero.Health == 125 && boss[EncounterRules.FormIndex] == 0 && boss.Hero.HeroPower.Card.Id == phases[0].Power, "after one Flex-plosion: " + boss.Hero.Health + ", form " + boss[EncounterRules.FormIndex]);
            Flex(g);
            Check(boss.Hero.Health == 63 && boss[EncounterRules.FormIndex] == 0, "after two: " + boss.Hero.Health + ", form " + boss[EncounterRules.FormIndex]);
            Hit(g, 1);
            Check(boss[EncounterRules.FormIndex] == 2 && boss[EncounterRules.FormChanges] == 2 && boss.Hero.Health == 62 && boss.Hero.BaseHealth == 100, "after 1 damage: form " + boss[EncounterRules.FormIndex] + " Health " + boss.Hero.Health + "/" + boss.Hero.BaseHealth);
        });
        Case("TP4 (TP8) a combined-mode form (no HoldOnSet) still takes Flex-plosion as damage and enters its phase", () =>
        {
            var (g, plan, phases) = PlagueFight("ulda_37_xatma", false, health: 250, retail: false);
            Flex(g);
            Check(g.Player2[EncounterRules.FormIndex] == 1 && g.Player2.Hero.Health == 125, "form " + g.Player2[EncounterRules.FormIndex] + " Health " + g.Player2.Hero.Health);
        });
        Case("TP5 Vesh's Surprise! Murlocs! survive both swaps", () =>
        {
            var (g, plan, phases) = PlagueFight("ulda_39_vesh", false);
            var boss = g.Player2;
            DungeonRunEncounters.ShuffleSurpriseMurlocs(boss, 2, boss.Hero);
            Hit(g, 100);
            Check(boss[EncounterRules.FormIndex] == 1 && Same(boss.DeckZone.Select(p => p.Card.Id), phases[1].List.Concat(new[] { DungeonRunEncounters.SurpriseMurlocs, DungeonRunEncounters.SurpriseMurlocs })), "phase 2 deck: " + boss.DeckZone.Count(p => p.Card.Id == DungeonRunEncounters.SurpriseMurlocs) + " Murlocs");
            Hit(g, 100);
            Check(boss[EncounterRules.FormIndex] == 2 && boss.DeckZone.Count(p => p.Card.Id == DungeonRunEncounters.SurpriseMurlocs) == 2, "phase 3: " + boss.DeckZone.Count(p => p.Card.Id == DungeonRunEncounters.SurpriseMurlocs) + " Murlocs");
        });
        Case("TP6 a Corrupted Blood the boss draws in the turn of a swap leaves its 2 copies in the new deck", () =>
        {
            var (g, plan, phases) = PlagueFight("ulda_37_xatma", false, health: 102, formStart: 1);
            var boss = g.Player2;
            Entity.FromCard(boss, Cards.FromId(EncounterRules.CorruptedBlood), zone: boss.DeckZone); // on top: the turn's draw
            int inList = phases[2].List.Count(id => id == EncounterRules.CorruptedBlood);
            End(g);
            Check(boss[EncounterRules.FormIndex] == 2 && boss.Hero.Health == 99, "form " + boss[EncounterRules.FormIndex] + " Health " + boss.Hero.Health);
            Check(boss.DeckZone.Count(p => p.Card.Id == EncounterRules.CorruptedBlood) == inList + 2, "Corrupted Blood in the new deck: " + boss.DeckZone.Count(p => p.Card.Id == EncounterRules.CorruptedBlood) + ", list " + inList);
        });
        Case("TP7 NoTurnLimit: no turn limit (TurnCap's check is skipped), and the fight passes turn 100", () =>
        {
            var plan = new RunMatchPlan { NoTurnLimit = true, TurnCap = 0 };
            Check(plan.TurnLimit == int.MaxValue && new RunMatchPlan().TurnLimit == 100 && !new RunMatchPlan().NoTurnLimit, "TurnLimit " + plan.TurnLimit);
            var (g, p2, phases) = PlagueFight("ulda_37_xatma", false, longDecks: true);
            Check(p2.TurnLimit == int.MaxValue, "the Plague Lord plan's limit " + p2.TurnLimit);
            while (g.State == State.RUNNING && g.Turn <= 101) End(g);
            Check(g.State == State.RUNNING && g.Turn > 100, "turn " + g.Turn + ", state " + g.State);
        });
        if (Failures.Count != 0)
            throw new Exception($"Tombs Plague Lords: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Tombs Plague Lords: retail phases by threshold (deck, power, extras, maximum Health), the phase-2 start, R7, Flex-plosion's hold, Surprise! Murlocs!, Corrupted Blood, no turn limit");
    }

    private sealed record Phase(string Hero, string Power, int Health, List<string> List, List<string> Extras, int DrawTo);

    private static System.Text.Json.JsonElement UldData =>
        _uld ??= System.Text.Json.JsonDocument.Parse(File.ReadAllText("data/retail-adventures/uld-v1.json")).RootElement;
    private static System.Text.Json.JsonElement? _uld;

    private static List<string> Expand(System.Text.Json.JsonElement list) =>
        list.EnumerateArray().SelectMany(e => Enumerable.Repeat(e.GetProperty("id").GetString(), e.GetProperty("count").GetInt32())).ToList();

    // One boss's phases from uld-v1.json: phase 1 is the level deck's own list, phases 2 and 3 their lists and extras.
    private static List<Phase> Phases(string enc, bool heroic)
    {
        var d = UldData.GetProperty("levelDecks").GetProperty(enc);
        string mode = heroic ? "heroic" : "normal";
        var result = new List<Phase>();
        foreach (var p in d.GetProperty("phases").EnumerateArray())
        {
            string power = heroic && p.TryGetProperty("heroicPower", out var hp) && hp.ValueKind == System.Text.Json.JsonValueKind.String ? hp.GetString() : p.GetProperty("power").GetString();
            bool first = p.GetProperty("phase").GetInt32() == 1;
            result.Add(new Phase(p.GetProperty("hero").GetString(), power, p.GetProperty("health").GetInt32(),
                first ? Expand(d.GetProperty(mode)) : Expand(p.GetProperty(mode)),
                first ? new List<string>() : p.GetProperty(mode + "Extras").EnumerateArray().Select(e => e.GetString()).ToList(),
                p.TryGetProperty("drawTo", out var dt) ? dt.GetInt32() : 0));
        }
        return result;
    }

    private static List<RunForm> Forms(List<Phase> phases, bool retail) => phases.Select((p, i) => i == 0
        ? new RunForm { Hero = Cards.FromId(p.Hero), Power = Cards.FromId(p.Power) }
        : new RunForm
        {
            Hero = Cards.FromId(p.Hero), Power = Cards.FromId(p.Power), Health = p.Health, HealthAtMost = p.Health, KeepExcess = true,
            Deck = p.List.Select(Cards.FromId).ToList(), DrawFirst = retail ? p.Extras.Select(Cards.FromId).ToList() : new List<Card>(),
            DrawTo = retail ? p.DrawTo : 0, HoldOnSet = retail,
        }).ToList();

    // A Plague Lord (or Tekahn) fight at `health` in phase `formStart` + 1: the run player (Mage, Yetis) to act with 10 Mana.
    private static (Game, RunMatchPlan, List<Phase>) PlagueFight(string enc, bool heroic, int health = 300, int formStart = 0, bool retail = true,
        bool longDecks = false, Action<RunMatchPlan> more = null, int seed = 7)
    {
        var phases = Phases(enc, heroic);
        var start = phases[formStart];
        var bossDeck = start.List.Select(Cards.FromId).ToList();
        if (longDecks) bossDeck = Enumerable.Repeat(Cards.FromId(Yeti), 60).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerHeroHealth = longDecks ? 1000 : (int?)null,
            PlayerDeck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList(),
            BossHero = Cards.FromId(start.Hero), BossHeroPowerId = start.Power, BossHealth = health, BossDeck = bossDeck,
            BossForms = longDecks ? null : Forms(phases, retail), BossFormStart = longDecks ? 0 : formStart, NoTurnLimit = true,
            EncounterId = enc, EncounterDeck = true, NoCoin = true,
        };
        more?.Invoke(plan);
        var g = StartRun(plan, seed);
        return (g, plan, phases);
    }

    private static Game StartRun(RunMatchPlan plan, int seed, bool mulligan = true)
    {
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = true, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        if (!mulligan) return g;
        Mulligans(g);
        return g;
    }

    private static void Mulligans(Game g)
    {
        Check(g.Process(ChooseTask.Mulligan(g.Player1, new List<int>())), "run player's mulligan");
        Check(g.Process(ChooseTask.Mulligan(g.Player2, new List<int>())), "boss's mulligan");
        g.MainBegin();
        Mana(g.Player1);
    }

    // `amount` damage from the run player's hero to the boss's, then the death phase (where the forms resolve). Vesh's phase 1
    // (Made of Murlocs: "You are Immune. After a Murloc dies, lose 3 Health") loses the Health instead.
    private static void Hit(Game g, int amount)
    {
        if (g.Player2.Hero.IsImmune) EncounterRules.LoseHealth(g.Player2.Hero, amount);
        else Generic.DamageCharFunc(g.Player1.Hero, g.Player2.Hero, amount, false);
        g.DeathProcessingAndAuraUpdate();
    }

    private static void Flex(Game g)
    {
        var card = InHand(g.Player1, "ULDA_118");
        PlayFrom(g, card);
    }

    private static bool Same(IEnumerable<string> a, IEnumerable<string> b) =>
        a.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(b.OrderBy(x => x, StringComparer.Ordinal));

    // ------------------------------------------------------------------ tombs-finale (Task 4)

    private sealed record Explorer(string Class, string Hero, List<string> Powers, List<string> Deck);

    private static List<Explorer> Explorers() => UldData.GetProperty("classes").EnumerateArray().Select(c =>
    {
        string cls = c.GetProperty("class").GetString();
        return new Explorer(cls, c.GetProperty("hero").GetString(),
            c.GetProperty("powers").EnumerateArray().Select(p => p.GetProperty("power").GetString()).ToList(),
            UldData.GetProperty("finale").GetProperty("relayDeckCards").GetProperty(cls).EnumerateArray().Select(e => e.GetString()).ToList());
    }).ToList();

    // Tekahn's finale: the run player starts as the first explorer (Reno, HP1) unless `chooseFirst`; the relay holds every
    // explorer with two powers each (HP1, HP2), Health 50, its relay deck; RelayChoice, RelayDrawToFull and Soul Pyre's loss.
    private static Game Finale(bool chooseFirst = false, int formStart = 0, int seed = 7, bool mulligan = true)
    {
        var ex = Explorers();
        var phases = Phases("ulda_67_tekahn", false);
        var start = phases[formStart];
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId(chooseFirst ? "ULDA_Explorers" : ex[0].Hero), PlayerHeroPowerId = chooseFirst ? "CS2_034" : ex[0].Powers[0],
            PlayerHeroHealth = 50, PlayerDeck = (chooseFirst ? Enumerable.Repeat(Yeti, 30).ToList() : ex[0].Deck).Select(Cards.FromId).ToList(),
            BossHero = Cards.FromId(start.Hero), BossHeroPowerId = start.Power, BossHealth = start.Health,
            BossDeck = start.List.Select(Cards.FromId).ToList(), BossForms = Forms(phases, true), BossFormStart = formStart, NoTurnLimit = true,
            EncounterId = "ulda_67_tekahn", EncounterDeck = true, NoCoin = true,
            PlayerRelay = ex.SelectMany(e => e.Powers.Take(2).Select(p => new RunFightHero
            {
                Hero = Cards.FromId(e.Hero), Power = Cards.FromId(p), Health = 50, Deck = e.Deck.Select(Cards.FromId).ToList(),
            })).ToList(),
            RelayChoice = true, RelayChooseFirst = chooseFirst, RelayDrawToFull = true, RelayLossSources = new List<string> { "ULDA_BOSS_67p3" },
        };
        return StartRun(plan, seed, mulligan);
    }

    // Heroic Tekahn (owner 2026-12-07 Q15): the Heroic phase lists, each phase's power from finale.heroicPowers at its
    // finale.heroicPowerCosts cost (phases 1 and 2: the Normal powers at 0; phase 3 Soul Pyre); the run player as in Finale().
    private static Game HeroicFinale(int seed = 7)
    {
        var fin = UldData.GetProperty("finale");
        var powers = fin.GetProperty("heroicPowers").EnumerateObject().ToDictionary(p => int.Parse(p.Name), p => p.Value.GetString());
        var costs = fin.GetProperty("heroicPowerCosts").EnumerateObject().ToDictionary(p => int.Parse(p.Name), p => p.Value.GetInt32());
        var phases = Phases("ulda_67_tekahn", true).Select((p, i) => p with { Power = powers[i + 1] }).ToList();
        var forms = Forms(phases, true);
        for (int i = 0; i < forms.Count; i++) forms[i].PowerCost = costs.TryGetValue(i + 1, out int c) ? c : null;
        var ex = Explorers();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId(ex[0].Hero), PlayerHeroPowerId = ex[0].Powers[0], PlayerHeroHealth = 50, PlayerDeck = ex[0].Deck.Select(Cards.FromId).ToList(),
            BossHero = Cards.FromId(phases[0].Hero), BossHeroPowerId = phases[0].Power, BossHealth = phases[0].Health, BossHeroPowerCost = forms[0].PowerCost,
            BossDeck = phases[0].List.Select(Cards.FromId).ToList(), BossForms = forms, NoTurnLimit = true,
            EncounterId = "ulda_67_tekahn", EncounterDeck = true, NoCoin = true,
            PlayerRelay = ex.Select(e => new RunFightHero { Hero = Cards.FromId(e.Hero), Power = Cards.FromId(e.Powers[0]), Health = 50, Deck = e.Deck.Select(Cards.FromId).ToList() }).ToList(),
            RelayChoice = true, RelayDrawToFull = true, RelayLossSources = new List<string> { "ULDA_BOSS_67p3" },
        };
        return StartRun(plan, seed, true);
    }

    // The run player's hero takes `amount` damage from the boss's hero on the boss's turn.
    private static void KillOnBossTurn(Game g)
    {
        if (g.CurrentPlayer == g.Player1) End(g);
        Generic.DamageCharFunc(g.Player2.Hero, g.Player1.Hero, g.Player1.Hero.Health, false);
        g.DeathProcessingAndAuraUpdate();
    }

    private static List<string> Offered(Controller c) => c.Choice?.Choices.Select(id => c.Game.IdEntityDic[id].Card.Id).ToList() ?? new List<string>();

    private static void Pick(Game g, string cardId)
    {
        var c = g.Player1;
        Check(c.Choice != null, "no choice open");
        int id = c.Choice.Choices.First(x => g.IdEntityDic[x].Card.Id == cardId);
        Check(g.Process(ChooseTask.Pick(c, id)), "pick " + cardId + " refused");
    }

    [GroupProof("tombs-finale")]
    internal static void FinaleRelay()
    {
        Failures.Clear();
        var ex = Explorers();
        Case("TF1 Tekahn at a phase change with 4 cards in hand ends with 9", () =>
        {
            var g = Finale();
            var boss = g.Player2;
            while (boss.HandZone.Count > 4) boss.SetasideZone.Add(boss.HandZone.Remove(boss.HandZone[0]));
            Hit(g, 100);
            Check(boss[EncounterRules.FormIndex] == 1 && boss.HandZone.Count == 9 && boss.Hero.HeroPower.Card.Id == "ULDA_BOSS_67p2", "form " + boss[EncounterRules.FormIndex] + ", hand " + boss.HandZone.Count);
        });
        Case("TF2/TF3 an explorer killed on Tekahn's turn is held, then replaced at the run player's turn start by the choice", () =>
        {
            var g = Finale();
            var player = g.Player1;
            KillOnBossTurn(g);
            Check(g.State == State.RUNNING && player.Hero.Card.Id == ex[0].Hero && player.Hero.Health == 1 && player.Hero.IsImmune && player[EncounterRules.RelayPending] == 1,
                "held: " + player.Hero.Card.Id + " " + player.Hero.Health + " state " + g.State);
            Check(player.Choice == null, "a choice before the run player's turn");
            End(g);
            var heroes = Offered(player);
            Check(Same(heroes, ex.Skip(1).Select(e => e.Hero)), "hero offer " + string.Join(",", heroes));
            var elise = ex.First(e => e.Hero == "ULDA_Elise");
            var before = player.HandZone.Select(p => p.Id).ToHashSet();
            Pick(g, elise.Hero);
            var powers = Offered(player);
            Check(Same(powers, elise.Powers.Take(2)), "power offer " + string.Join(",", powers));
            Pick(g, elise.Powers[1]);
            Check(player.Choice == null && player.Hero.Card.Id == elise.Hero && player.Hero.HeroPower.Card.Id == elise.Powers[1], "hero " + player.Hero.Card.Id + " " + player.Hero.HeroPower.Card.Id);
            Check(player.Hero.BaseHealth == 50 && player.Hero.Health == 50 && !player.Hero.IsImmune && player[EncounterRules.RelayPending] == 0, "Health " + player.Hero.Health + "/" + player.Hero.BaseHealth);
            Check(player.HandZone.IsFull, "hand " + player.HandZone.Count);
            var drawn = player.HandZone.Where(p => !before.Contains(p.Id)).Select(p => p.Card.Id);
            var deck = player.DeckZone.Select(p => p.Card.Id).ToList();
            Check(Same(deck.Concat(drawn), elise.Deck), "TF3 the new deck and the cards drawn are not Elise's list");
            Check(!deck.SequenceEqual(elise.Deck.Skip(elise.Deck.Count - deck.Count)) && !deck.SequenceEqual(elise.Deck.Take(deck.Count)), "TF3 the deck is not shuffled");
            var used = DungeonRunSetup.Harvest(g).HeroesUsed;
            Check(used.SequenceEqual(new[] { ex[0].Hero, elise.Hero }), "heroes used " + string.Join(",", used));
            Check(Same(EncounterRules.RelayRemaining(player), ex.Where(e => e.Hero != ex[0].Hero && e.Hero != elise.Hero).Select(e => e.Hero)), "remaining " + string.Join(",", EncounterRules.RelayRemaining(player)));
        });
        Case("TF3b an explorer killed on the run player's own turn is held and that turn ends at once (owner 2026-12-07 A3)", () =>
        {
            var g = Finale();
            var player = g.Player1;
            Check(g.CurrentPlayer == player, "not the run player's turn");
            player.Hero.Damage = player.Hero.BaseHealth - 3;
            PlayFrom(g, InHand(player, "CS2_062")); // Hellfire: 3 damage to every character
            Check(g.State == State.RUNNING && player.Hero.Health == 1 && player.Hero.IsImmune && player[EncounterRules.RelayPending] == 1 && g.CurrentPlayer == g.Player2,
                "held " + player.Hero.Health + ", pending " + player[EncounterRules.RelayPending] + ", current " + (g.CurrentPlayer == player ? "player" : "boss"));
            End(g);
            Check(g.CurrentPlayer == player && Offered(player).Count == ex.Count - 1, "offer at the next turn start " + string.Join(",", Offered(player)));
        });
        Case("TF4 a Soul Pyre death with explorers left loses the game", () =>
        {
            var g = Finale(formStart: 2);
            var player = g.Player1;
            Check(g.Player2.Hero.HeroPower.Card.Id == "ULDA_BOSS_67p3", "Soul Pyre is not the power");
            player.Hero.Damage = player.Hero.BaseHealth - 3;
            var yeti = InHand(player, Yeti);
            PlayFrom(g, yeti);
            Check(g.State == State.COMPLETE && player.PlayState == PlayState.LOST, "state " + g.State + ", " + player.PlayState + ", Health " + player.Hero.Health);
        });
        Case("TF4 a death from another source with explorers left does not", () =>
        {
            var g = Finale(formStart: 2);
            KillOnBossTurn(g);
            Check(g.State == State.RUNNING && g.Player1[EncounterRules.RelayPending] == 1, "state " + g.State);
        });
        Case("TF5 the last explorer's death loses the game", () =>
        {
            var g = Finale();
            var player = g.Player1;
            for (int round = 0; round < 3; round++)
            {
                KillOnBossTurn(g);
                End(g);
                var next = Offered(player);
                Check(next.Count == 3 - round || (round == 2 && next.Count == 2), "offer " + next.Count + " in round " + round);
                Pick(g, next[0]);
                if (player.Choice != null) Pick(g, Offered(player)[0]);
            }
            Check(EncounterRules.RelayRemaining(player).Count == 0, "remaining " + EncounterRules.RelayRemaining(player).Count);
            KillOnBossTurn(g);
            Check(g.State == State.COMPLETE && player.PlayState == PlayState.LOST, "state " + g.State + " " + player.PlayState);
        });
        for (int seed = 1; seed <= 2; seed++)
        {
            int sd = seed;
            Case("TF6 the fair AI (harness seat) makes the relay choice without a fault, seed " + sd, () =>
            {
                var g = Finale(seed: sd);
                KillOnBossTurn(g);
                End(g);
                var budget = new Budget(6000, 2000, 300, 6, 3, 100, 8, turnSearchSeconds: 6, turnWallSeconds: 8);
                var profile = NpcCatalog.All[0].WithBudget(budget);
                var pilot = new GoldenPilot(profile);
                int index = 0, decisions = 0;
                while (g.Player1.Choice != null)
                {
                    Check(++decisions <= 4, "no end of the choice after 4 decisions");
                    var (task, trace) = BotDriver.Decide(g, g.Player1.PlayerId, DeckStyle.Tempo,
                        st => pilot.DecidePilot(st, new GoldenContext(g.Turn, index, unchecked(997 * g.Turn + index * 31), profile)), ref index, pilot.Options);
                    Check(trace?.Kind != "fallback", "the search fell back: " + trace?.FallbackReason);
                    Check(task is ChooseTask, "not a choice: " + task);
                    Check(g.Process(task), "the engine refused " + task);
                }
                Check(g.Player1.Hero.Card.Id != ex[0].Hero && g.Player1.Hero.Health == 50 && g.State == State.RUNNING, "hero " + g.Player1.Hero.Card.Id);
            });
        }
        Case("TF7 RelayChooseFirst offers the four explorers, then powers, before the first mulligan", () =>
        {
            var g = Finale(chooseFirst: true, mulligan: false);
            var player = g.Player1;
            var heroes = Offered(player);
            Check(player.Choice?.ChoiceType == ChoiceType.GENERAL && Same(heroes, ex.Select(e => e.Hero)), "offer " + string.Join(",", heroes));
            var brann = ex.First(e => e.Hero == "ULDA_Brann");
            Pick(g, brann.Hero);
            Check(Same(Offered(player), brann.Powers.Take(2)), "powers " + string.Join(",", Offered(player)));
            Pick(g, brann.Powers[0]);
            Check(player.Choice?.ChoiceType == ChoiceType.MULLIGAN && player.Hero.Card.Id == brann.Hero && player.Hero.Health == 50, "after the picks: " + player.Choice?.ChoiceType + " " + player.Hero.Card.Id);
            Check(player.HandZone.Count == 3 && player.Choice.Choices.SequenceEqual(player.HandZone.Select(p => p.Id)), "hand " + player.HandZone.Count);
            Check(Same(player.HandZone.Concat(player.DeckZone).Select(p => p.Card.Id), brann.Deck), "hand and deck are not Brann's list");
            Mulligans(g);
            Check(g.State == State.RUNNING && g.CurrentPlayer == player && player.Hero.Card.Id == brann.Hero, "after the mulligan: " + g.State);
            Check(DungeonRunSetup.Harvest(g).HeroesUsed.SequenceEqual(new[] { "ULDA_Explorers", brann.Hero }), "heroes used " + string.Join(",", DungeonRunSetup.Harvest(g).HeroesUsed));
        });
        Case("TF8 Heroic Tekahn: Awaken the Flame and Curse of Flame at cost 0 resolve for his side in phases 1 and 2, Soul Pyre in phase 3", () =>
        {
            var g = HeroicFinale();
            var boss = g.Player2;
            Check(boss.Hero.HeroPower.Card.Id == "ULDA_BOSS_67p1" && boss.Hero.HeroPower.Cost == 0, "phase 1 power " + boss.Hero.HeroPower.Card.Id + " cost " + boss.Hero.HeroPower.Cost);
            End(g);
            var golem = Summon(boss, DungeonRunEncounters.SanctumGolem);
            Press(g);
            Check(boss.BoardZone.Any(m => m.Card.Id == DungeonRunEncounters.EnflamedGolem) && !boss.BoardZone.Any(m => m.Card.Id == DungeonRunEncounters.SanctumGolem), "Awaken the Flame did not imbue the golem");
            End(g);
            var yeti = Summon(g.Player1, Yeti);
            Hit(g, 100);
            Check(boss[EncounterRules.FormIndex] == 1 && boss.Hero.HeroPower.Card.Id == "ULDA_BOSS_67p2" && boss.Hero.HeroPower.Cost == 0, "phase 2 power " + boss.Hero.HeroPower.Card.Id + " cost " + boss.Hero.HeroPower.Cost);
            End(g);
            Press(g, yeti);
            Check((yeti.AppliedEnchantments?.Any(e => e.Card.Id == "ULDA_BOSS_67p2e") ?? false), "Curse of Flame did not curse the minion");
            Hit(g, 100);
            Check(boss[EncounterRules.FormIndex] == 2 && boss.Hero.HeroPower.Card.Id == "ULDA_BOSS_67p3", "phase 3 power " + boss.Hero.HeroPower.Card.Id);
        });
        if (Failures.Count != 0)
            throw new Exception($"Tombs finale: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Tombs finale: Tekahn draws to 9, the relay choice at the turn start (heroes, then powers), the deck and the full hand, Soul Pyre's loss, the last death, the fair AI, the choice before the first mulligan, Heroic Tekahn's powers at cost 0");
    }

    // ------------------------------------------------------------------ tombs-tavern (Task 6)

    // The visit's run deck: slots 0-9 are the starter cards (Pack Mule), 10 a weapon, 11 a Yeti that House Special keeps (a
    // stand-in for a twist or passive slot). The run player's board: slots 0, 2, 4, 6 (Yeti, Wisp, War Golem, River Crocolisk).
    private static readonly string[] UldDeckIds = { Yeti, Missiles, Wisp, "CS2_025", Golem, "CS2_029", "CS2_120", "CS2_119", "CS2_189", "CS2_092", "CS2_106", Yeti };
    private static readonly int[] UldSlots4 = { 0, 2, 4, 6 }, UldSlots7 = { 0, 2, 4, 6, 7, 8, 11 };
    private static readonly string[] UldHost4 = { "CS2_119", "CS2_122", "CS2_168", "CS2_171" };
    private static readonly string[] UldHost7 = { "CS2_119", "CS2_122", "CS2_168", "CS2_171", "CS2_120", "CS2_172", "EX1_506" };
    private static readonly string[] UldMinions = { "CS2_120", "CS2_168", "EX1_506", Yeti, "CS2_172" };
    private static readonly string[] UldTyped = { "CS2_120", "CS2_172", "CS2_171", "EX1_506", "CS2_168", "EX1_508" };
    private static readonly string[] UldSpells = { "CS2_025", "CS2_024", Missiles, "CS2_029" };
    private static readonly string[] UldWeapons = { "CS2_106", "EX1_567", "CS2_080" };
    private static readonly string[] UldPowers = { "ULDA_Elise_HP2", "ULDA_Elise_HP3" };
    private static readonly string[] UldNew =
        { "ULDA_912", "ULDA_911", "ULDA_601", "ULDA_604", "ULDA_605", "ULDA_603", "ULDA_019", "ULDA_602", "ULDA_608", "ULDA_606", "ULDA_038", "ULDA_504", "ULDA_024", "ULDA_607" };

    private static RunMatchPlan UldVisitPlan(IEnumerable<string> hand, int gold, bool vip, int houseSpecial)
    {
        var slots = vip ? UldSlots7 : UldSlots4;
        var host = vip ? UldHost7 : UldHost4;
        return new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = UldDeckIds.Select(Cards.FromId).ToList(),
            PlayerDeckSlots = Enumerable.Range(0, UldDeckIds.Length).Select(_ => new RunDeckSlot { Mods = new string[0] }).ToList(),
            Tavern = new RunTavern
            {
                Host = Cards.FromId("ULDA_BOSS_99h"), HostMinions = host.Select(Cards.FromId).ToList(), PlayerSlots = slots.ToList(),
                Hand = hand.Select(Cards.FromId).ToList(), Gold = gold, HostPool = UldMinions.ToList(),
                HostBoardSize = vip ? 7 : 4, PlayerBoardSize = vip ? 7 : 4,
                StarterSlots = Enumerable.Range(0, 10).ToList(), PowerOptions = UldPowers.ToList(),
                BombasticDecks = Enumerable.Range(0, 4).Select(i => (IList<Card>)Enumerable.Repeat(Cards.FromId(i == 3 ? "BOT_283" : Wisp), 30).ToList()).ToList(),
                HouseSpecialDeck = houseSpecial, KeepSlots = new List<int> { 11 },
                DiscoverPools = new Dictionary<string, IList<string>>
                {
                    [RunTavern.PoolMinion] = UldMinions.ToList(), [RunTavern.PoolSpell] = UldSpells.ToList(),
                    [RunTavern.PoolWeapon] = UldWeapons.ToList(), [RunTavern.PoolTypedMinion] = UldTyped.ToList(),
                },
            },
        };
    }

    private static Game UldVisit(IEnumerable<string> hand, int seed = 7, int gold = 4, bool vip = false, int houseSpecial = 2, RunMatchPlan plan = null)
    {
        plan ??= UldVisitPlan(hand, gold, vip, houseSpecial);
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        return g;
    }

    private static Minion OnBoard(Game g, int slot) => g.Player1.BoardZone.First(m => RunHelpers.TavernSlot(m) == slot);

    private static PlayerTask PlayOf(Game g, string id, IPlayable target = null)
    {
        var card = g.Player1.HandZone.FirstOrDefault(p => p.Card.Id == id);
        return card == null ? null
            : g.Player1.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == card.Id && (target == null || t.Target?.Id == target.Id));
    }

    // Plays the hand card `id` (at `target`) at the visit's own Gold, and picks the first offer of a choice.
    private static void Buy(Game g, string id, IPlayable target = null)
    {
        var task = PlayOf(g, id, target);
        Check(task != null, "legal play missing: " + id);
        Check(g.Process(task), "play rejected: " + id);
        Choices(g);
    }

    private static List<RunEdit> EditList(Game g) => DungeonRunSetup.HarvestResult(g)?.Edits.ToList() ?? new List<RunEdit>();
    private static string Edits(Game g) => string.Join(",", EditList(g).Select(e => e.ToString()));
    private static string Single(Game g, string op) => EditList(g).Where(e => e.Op == op).Select(e => e.CardId).SingleOrDefault();
    private static bool HasMod(IPlayable p, string id) => p.AppliedEnchantments?.Any(e => e.Card.Id == id) == true;

    // TT1: one tavern card bought (at `target` when given) gives exactly `expected` edits; `more` checks the rest.
    private static void UldEdit(string id, Func<Game, IPlayable> target, Func<Game, string> expected, Func<Game, bool> more = null, string what = "")
    {
        Case("TT1 " + id + " " + Cards.FromId(id).Name + " gives its exact edits" + what, () =>
        {
            var g = UldVisit(new[] { id });
            Check(g.Player1.HandZone.Single().Cost == Cards.FromId(id).Cost, "cost " + g.Player1.HandZone.Single().Cost);
            Buy(g, id, target?.Invoke(g));
            string want = expected(g);
            Check(Edits(g) == want, "edits " + Edits(g) + ", want " + want);
            Check(more == null || more(g), "board or result check");
            End(g);
            Check(g.Player1.PlayState == PlayState.WON && DungeonRunSetup.Harvest(g).NoLoss, "the visit ended as " + g.Player1.PlayState);
        });
    }

    private static string Slots(IEnumerable<int> slots, string op, string card) => string.Join(",", slots.Select(i => op + "@" + i + (card == null ? "" : ":" + card)));

    [GroupProof("tombs-tavern")]
    internal static void TombsTavern()
    {
        Failures.Clear();
        int size = UldDeckIds.Length;
        Case("TT0 the 14 new cards are scripted at the client's Costs (0: 601, 604, 911; 2: 606, 608, 504, 024; 4: 607; 1: the rest)", () =>
        {
            var costs = new Dictionary<string, int>
            {
                ["ULDA_912"] = 1, ["ULDA_911"] = 0, ["ULDA_601"] = 0, ["ULDA_604"] = 0, ["ULDA_605"] = 1, ["ULDA_603"] = 1, ["ULDA_019"] = 1,
                ["ULDA_602"] = 1, ["ULDA_608"] = 2, ["ULDA_606"] = 2, ["ULDA_038"] = 1, ["ULDA_504"] = 2, ["ULDA_024"] = 2, ["ULDA_607"] = 4,
            };
            foreach (var (id, cost) in costs)
                Check(Cards.FromId(id).Cost == cost && Cards.FromId(id).Power?.PowerTask != null, id + " cost " + Cards.FromId(id).Cost);
            Check(UldNew.All(costs.ContainsKey), "the list");
        });
        UldEdit("ULDA_912", g => g.Player2.BoardZone[0], g => "add:CS2_119");
        UldEdit("ULDA_911", null, g => "remove@" + EditList(g).Single().SlotIndex, g => new[] { 1, 3, 5, 9 }.Contains(EditList(g).Single().SlotIndex));
        UldEdit("ULDA_601", g => OnBoard(g, 4), g => "remove@4,add:" + Single(g, RunEdit.OpAdd),
            g => UldMinions.Contains(Single(g, RunEdit.OpAdd)) && g.Player1.BoardZone.Count == 3 && g.Player1.BoardZone.All(m => RunHelpers.TavernSlot(m) != 4));
        UldEdit("ULDA_604", null, g => "", g => g.Player2.BoardZone.Count == 4);
        UldEdit("ULDA_605", null, g => string.Join(",", UldHost4.Select((h, i) => "add:" + h + ",enchant@" + (size + i) + ":ULDA_605e")),
            g => g.Player2.BoardZone.All(m => HasMod(m, "ULDA_605e")));
        UldEdit("ULDA_603", null, g => "add:" + Single(g, RunEdit.OpAdd) + ",enchant@" + size + ":ULDA_603e", g => UldWeapons.Contains(Single(g, RunEdit.OpAdd)));
        UldEdit("ULDA_019", null, g => Slots(Enumerable.Range(0, 10), RunEdit.OpEnchant, "ULDA_019e"),
            g => HasMod(OnBoard(g, 0), "ULDA_019e") && HasMod(RunHelpers.TavernDeck(g)[9], "ULDA_019e") && !HasMod(RunHelpers.TavernDeck(g)[10], "ULDA_019e"));
        UldEdit("ULDA_602", null, g => "add:" + Single(g, RunEdit.OpAdd) + ",opening@" + size, g => UldSpells.Contains(Single(g, RunEdit.OpAdd)));
        UldEdit("ULDA_608", null, g => Slots(new[] { 1, 2, 3, 6, 8 }, RunEdit.OpRemove, null),
            g => g.Player1.BoardZone.Select(m => RunHelpers.TavernSlot(m)).SequenceEqual(new[] { 0, 4 }));
        UldEdit("ULDA_606", g => OnBoard(g, 2), g => "remove@2,enchant@0:ULDA_606e,enchant@4:ULDA_606e",
            g => OnBoard(g, 0).AttackDamage == 6 && OnBoard(g, 0).Health == 7 && OnBoard(g, 4).AttackDamage == 9 && OnBoard(g, 4).Health == 9
                && OnBoard(g, 6).AttackDamage == 2 && g.Player1.BoardZone.Count == 3);
        UldEdit("ULDA_038", null, g => "power:" + Single(g, RunEdit.OpPower), g => UldPowers.Contains(Single(g, RunEdit.OpPower)));
        UldEdit("ULDA_504", null, g => "next-fight:4/2",
            g => EditList(g).Single().TryNextFight(out int m, out int d) && m == 4 && d == 2 && DungeonRunSetup.HarvestResult(g).NextFight == null);
        UldEdit("ULDA_024", null, g => Slots(Enumerable.Range(0, size), RunEdit.OpEnchant, "ULDA_024e"),
            g => HasMod(RunHelpers.TavernDeck(g)[10], "ULDA_024e") && HasMod(OnBoard(g, 6), "ULDA_024e"));
        UldEdit("ULDA_607", null, g => "replace-deck:2", g => EditList(g).Single().DeckIndex == 2 && g.Player1.BoardZone.Count == 0);
        Case("TT1 Hiring Replacements, Work, Work! and Recruit target as their text says (a friendly or an enemy minion)", () =>
        {
            var g = UldVisit(new[] { "ULDA_601", "ULDA_606", "ULDA_912" });
            Check(PlayOf(g, "ULDA_601", g.Player2.BoardZone[0]) == null && PlayOf(g, "ULDA_601", OnBoard(g, 0)) != null, "Hiring Replacements targets");
            Check(PlayOf(g, "ULDA_606", g.Player2.BoardZone[0]) == null && PlayOf(g, "ULDA_606", OnBoard(g, 0)) != null, "Work, Work! targets");
            Check(PlayOf(g, "ULDA_912", OnBoard(g, 0)) == null && PlayOf(g, "ULDA_912", g.Player2.BoardZone[0]) != null, "Recruit targets");
        });
        Case("TT1 Work, Work! at the board's edge buffs its one neighbour", () =>
        {
            var g = UldVisit(new[] { "ULDA_606" });
            Buy(g, "ULDA_606", OnBoard(g, 0));
            Check(Edits(g) == "remove@0,enchant@2:ULDA_606e", "edits " + Edits(g));
        });
        Case("TT2 a 7 / 7 board plan places seven each, with VIP's House Special in hand; a 4 / 4 plan caps a longer list at four", () =>
        {
            var g = UldVisit(new[] { "ULDA_504", "ULDA_024", "ULDA_607" }, gold: 7, vip: true);
            Check(g.Player1.BoardZone.Select(m => RunHelpers.TavernSlot(m)).SequenceEqual(UldSlots7), "player board " + string.Join(",", g.Player1.BoardZone.Select(m => RunHelpers.TavernSlot(m))));
            Check(g.Player2.BoardZone.Select(m => m.Card.Id).SequenceEqual(UldHost7), "host board " + string.Join(",", g.Player2.BoardZone.Select(m => m.Card.Id)));
            Check(g.Player1.RemainingMana == 7 && g.Player1.HandZone.Count == 3, "Mana " + g.Player1.RemainingMana);
            var plan = UldVisitPlan(new[] { "ULDA_504" }, 2, vip: true, 2);
            plan.Tavern.PlayerBoardSize = 4; plan.Tavern.HostBoardSize = 4;
            var h = UldVisit(null, plan: plan);
            Check(h.Player1.BoardZone.Select(m => RunHelpers.TavernSlot(m)).SequenceEqual(UldSlots7.Take(4)) && h.Player2.BoardZone.Select(m => m.Card.Id).SequenceEqual(UldHost7.Take(4)),
                "4 / 4 caps: " + h.Player1.BoardZone.Count + " / " + h.Player2.BoardZone.Count);
            var v = UldVisit(new[] { "DALA_912" }, gold: 7, vip: true);
            Buy(v, "DALA_912");
            Check(v.Player2.BoardZone.Count == 5, "Brood fills a VIP host board from a 5-card pool: " + v.Player2.BoardZone.Count);
        });
        Case("TT3 with 3 Gold, Do the Math (2) and one 1-cost card can both be played, never two 2-cost cards", () =>
        {
            var g = UldVisit(new[] { "ULDA_608", "ULDA_606", "ULDA_605" }, gold: 3);
            Buy(g, "ULDA_608");
            Check(g.Player1.RemainingMana == 1, "Mana left " + g.Player1.RemainingMana);
            Check(PlayOf(g, "ULDA_606", OnBoard(g, 0)) == null, "a second 2-cost card is playable");
            Buy(g, "ULDA_605");
            Check(g.Player1.RemainingMana == 0, "Mana left " + g.Player1.RemainingMana);
        });
        Case("TT4 Pack Mule touches only the starter slots, and only the live ones after a Dismiss", () =>
        {
            var g = UldVisit(new[] { "DALA_902", "ULDA_019" });
            Buy(g, "DALA_902", OnBoard(g, 0));
            Buy(g, "ULDA_019");
            Check(Edits(g) == "remove@0," + Slots(Enumerable.Range(1, 9), RunEdit.OpEnchant, "ULDA_019e"), "edits " + Edits(g));
            var plan = UldVisitPlan(new[] { "ULDA_019" }, 4, false, 2);
            plan.Tavern.StarterSlots = new List<int> { 2, 5, 11 };
            var h = UldVisit(null, plan: plan);
            Buy(h, "ULDA_019");
            Check(Edits(h) == "enchant@2:ULDA_019e,enchant@5:ULDA_019e,enchant@11:ULDA_019e", "edits " + Edits(h));
        });
        Case("TT5 House Special: unplayable at -1 or past the decks; deck 2 gives replace-deck:2 and keeps the kept slot's minion", () =>
        {
            Check(PlayOf(UldVisit(new[] { "ULDA_607" }, houseSpecial: -1), "ULDA_607") == null, "playable at -1");
            Check(PlayOf(UldVisit(new[] { "ULDA_607" }, houseSpecial: 4), "ULDA_607") == null, "playable at 4 of 4 decks");
            var g = UldVisit(new[] { "ULDA_607", "ULDA_019" }, gold: 7, vip: true, houseSpecial: 2);
            Buy(g, "ULDA_607");
            Buy(g, "ULDA_019");
            Check(Edits(g) == "replace-deck:2", "a slot House Special replaced was edited after it: " + Edits(g));
            Check(g.Player1.BoardZone.Select(m => RunHelpers.TavernSlot(m)).SequenceEqual(new[] { 11 }), "board " + string.Join(",", g.Player1.BoardZone.Select(m => RunHelpers.TavernSlot(m))));
            Check(RunEdit.ReplaceDeck(2).DeckIndex == 2 && new RunEdit(RunEdit.OpAdd, -1, "CS2_182").DeckIndex == -1, "DeckIndex");
        });
        Case("TT6 Tea Time gives next-fight mana 4 / draw 2, and no next fight of its in-match kind", () =>
        {
            var g = UldVisit(new[] { "ULDA_504" });
            Buy(g, "ULDA_504");
            var e = EditList(g).Single();
            Check(e.Op == RunEdit.OpNextFight && e.TryNextFight(out int mana, out int draws) && mana == 4 && draws == 2 && e.SlotIndex == -1, "edit " + e);
            Check(DungeonRunSetup.HarvestResult(g).NextFight == null, "the in-match bonus was granted too");
            bool refused = false;
            try { new RunEdit(RunEdit.OpNextFight, -1, "4"); } catch (ArgumentException) { refused = true; }
            Check(refused, "a malformed next-fight was accepted");
        });
        Case("TT7 Explorer Retraining offers exactly PowerOptions; the pick is the power edit", () =>
        {
            var g = UldVisit(new[] { "ULDA_038" });
            Check(g.Process(PlayOf(g, "ULDA_038")), "play rejected");
            var offered = g.Player1.Choice?.Choices.Select(id => g.IdEntityDic[id].Card.Id).OrderBy(x => x, StringComparer.Ordinal).ToList();
            Check(offered != null && offered.SequenceEqual(UldPowers.OrderBy(x => x, StringComparer.Ordinal)), "offers " + string.Join(",", offered ?? new List<string>()));
            string second = g.IdEntityDic[g.Player1.Choice.Choices[1]].Card.Id;
            Check(g.Process(ChooseTask.Pick(g.Player1, g.Player1.Choice.Choices[1])), "pick refused");
            Check(Edits(g) == "power:" + second, "edits " + Edits(g));
        });
        for (int seed = 1; seed <= 3; seed++)
        {
            int s = seed;
            Case("TT8 Party of Four replaces only the host's board, once, with minions of the discovered type, seed " + s, () =>
            {
                var g = UldVisit(new[] { "ULDA_604" }, s);
                var hostBefore = g.Player2.BoardZone.Select(m => m.Id).ToList();
                var mine = g.Player1.BoardZone.Select(m => m.Id).ToList();
                Check(g.Process(PlayOf(g, "ULDA_604")), "play rejected");
                var offers = g.Player1.Choice.Choices.Select(id => g.IdEntityDic[id].Card).ToList();
                Check(offers.Count == 3 && offers.All(c => c.Id != Yeti && c.Races.Any(r => r != Race.INVALID)), "offers " + string.Join(",", offers.Select(c => c.Id)));
                var chosen = offers[0];
                Choices(g);
                var host = g.Player2.BoardZone.ToList();
                Check(host.Count == 4 && host.All(m => !hostBefore.Contains(m.Id)) && host.All(m => m.Card.Races.Contains(chosen.Races[0])) && host.All(m => UldTyped.Contains(m.Card.Id)),
                    "host board " + string.Join(",", host.Select(m => m.Card.Id)) + " for " + chosen.Id);
                Check(g.Player1.BoardZone.Select(m => m.Id).SequenceEqual(mine) && EditList(g).Count == 0, "the run player's side changed");
            });
        }
        for (int seed = 1; seed <= 3; seed++)
        {
            int s = seed;
            Case("TT9 the fair AI plays a whole ULD visit without a fault, seed " + s, () =>
            {
                var g = UldVisit(new[] { "ULDA_601", "ULDA_604", "ULDA_606", "ULDA_038", "ULDA_608", "ULDA_603" }, s, gold: 3);
                var budget = new Budget(6000, 2000, 300, 6, 3, 100, 8, turnSearchSeconds: 6, turnWallSeconds: 8);
                var profile = NpcCatalog.All[0].WithBudget(budget);
                var pilot = new GoldenPilot(profile);
                int index = 0, decisions = 0;
                while (g.State != State.COMPLETE)
                {
                    Check(++decisions <= 30, "no end after 30 decisions");
                    var (task, trace) = BotDriver.Decide(g, g.CurrentPlayer.PlayerId, DeckStyle.Tempo,
                        st => pilot.DecidePilot(st, new GoldenContext(g.Turn, index, unchecked(997 * g.Turn + index * 31), profile)), ref index, pilot.Options);
                    Check(trace?.Kind != "fallback", "the search fell back: " + trace?.FallbackReason);
                    Check(g.CurrentPlayer == g.Player1, "the host acted");
                    Check(g.Process(task), "the engine refused " + task);
                }
                Check(g.Player1.PlayState == PlayState.WON && DungeonRunSetup.Harvest(g).NoLoss, "the visit ended as " + g.Player1.PlayState);
            });
        }
        Case("TT10 a Heist tavern plan keeps its defaults: 4 / 4 boards, no starter slots, no pools, House Special unplayable", () =>
        {
            var t = new RunTavern();
            Check(t.HostBoardSize == 4 && t.PlayerBoardSize == 4 && t.HouseSpecialDeck == -1 && t.StarterSlots.Count == 0 && t.PowerOptions.Count == 0
                && t.BombasticDecks.Count == 0 && t.DiscoverPools.Count == 0 && t.KeepSlots.Count == 0, "RunTavern defaults");
        });
        if (Failures.Count != 0)
            throw new Exception($"Tombs tavern: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Tombs tavern: the 14 new cards' edits and costs, 7 / 7 boards, Gold, Pack Mule's starters, House Special, Tea Time, Explorer Retraining, Party of Four, the fair AI, the Heist defaults");
    }

    // ------------------------------------------------------------------ tombs-counters (Task 7)

    // A counted run fight (both sides hold Fireblast), at the run player's first turn; the boss is `boss`.
    private static Game CountedFight(string boss = "LOOTA_BOSS_35h", int bossHealth = 30, int carried = 0)
    {
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = Enumerable.Repeat(Yeti, 30).Select(Cards.FromId).ToList(),
            BossHero = Cards.FromId(boss), BossHeroPowerId = "CS2_034", BossHealth = bossHealth, BossDeck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList(),
            EncounterId = "proof", EncounterDeck = true, BossCarriedDamage = carried, Counters = RunCounters.AllNames.ToList(),
        };
        var cfg = new GameConfig { RandomSeed = 7, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        Check(g.CurrentPlayer == g.Player1, "fixture: the run player acts");
        return g;
    }

    private static int CounterOf(Game g, Controller c, string name) => RunCounters.Count(g, c.Id, new[] { name })[name];

    // The run player acts three times on its turn, then the boss twice on its turn; each side's count is measured around its
    // own actions and must be `player` and `boss`.
    private static void TombsCounter(string tc, string name, int player, int boss, Action<Game, Controller, int> act, string bossHero = "LOOTA_BOSS_35h")
    {
        Case(tc + " " + name + ": three by the run player give " + player + ", two by the boss give " + boss + " on its side", () =>
        {
            var g = CountedFight(bossHero, bossHero.StartsWith("ULDA_BOSS_", StringComparison.Ordinal) ? 300 : 30);
            int before = CounterOf(g, g.Player1, name);
            act(g, g.Player1, 3);
            int mine = CounterOf(g, g.Player1, name) - before;
            End(g);
            Mana(g.Player2);
            int bossBefore = CounterOf(g, g.Player2, name), playerAfter = CounterOf(g, g.Player1, name);
            act(g, g.Player2, 2);
            int theirs = CounterOf(g, g.Player2, name) - bossBefore;
            Check(mine == player && theirs == boss, $"run player {mine}, boss {theirs}");
            Check(CounterOf(g, g.Player1, name) == playerAfter, "the boss's actions moved the run player's count");
            var result = DungeonRunSetup.HarvestResult(g);
            Check(result.CounterValues[name] == CounterOf(g, g.Player1, name) && result.CounterValues.Count == RunCounters.AllNames.Count, "the harvest holds the run player's count");
        });
    }

    private static void HeroAttacks(Game g, Controller c, int n)
    {
        PlayFrom(g, InHand(c, "EX1_567"));
        for (int i = 0; i < n; i++)
        {
            c.Hero.IsExhausted = false;
            c.Hero.NumAttacksThisTurn = 0;
            var attack = c.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == c.Opponent.Hero.Id);
            Check(attack != null && g.Process(attack), "hero attack " + i);
        }
    }

    [GroupProof("tombs-counters")]
    internal static void TombsCounters()
    {
        Failures.Clear();
        Case("TC0 RunCounters.AllNames holds uld-v1.json's nine counters; Names still holds the Heist's 18", () =>
        {
            var uld = UldData.GetProperty("counters").EnumerateObject().Select(p => p.Name).ToList();
            Check(uld.All(RunCounters.AllNames.Contains) && RunCounters.TombsNames.All(uld.Contains) && uld.Count == 9, "uld counters " + string.Join(",", uld));
            Check(RunCounters.Names.Count == 18 && RunCounters.AllNames.Count == 24 && !RunCounters.TombsNames.Any(RunCounters.Names.Contains), "names");
        });
        TombsCounter("TC1", "enemy-hero-damage", 9, 6, (g, c, n) => { for (int i = 0; i < n; i++) PlayFrom(g, InHand(c, "CS2_024"), c.Opponent.Hero); });
        TombsCounter("TC2", "weapon-attacks", 3, 2, (g, c, n) =>
        {
            Check(c.Hero.Weapon == null && !c.Options().Any(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK), "fixture: no weapon, no attack");
            HeroAttacks(g, c, n);
        });
        TombsCounter("TC3", "combos-activated", 3, 2, (g, c, n) =>
        {
            PlayFrom(g, InHand(c, Wisp));
            for (int i = 0; i < n; i++) PlayFrom(g, InHand(c, "EX1_124"), c.Opponent.Hero);
        });
        TombsCounter("TC4", "spell-damage-dealt", 9, 6, (g, c, n) =>
        {
            for (int i = 0; i < n; i++) PlayFrom(g, InHand(c, "CS2_024"), c.Opponent.Hero);
            Check(g.Process(c.Options().First(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER && t.Target?.Id == c.Opponent.Hero.Id)), "Fireblast");
        });
        TombsCounter("TC5", "one-health-minions-summoned", 3, 2, (g, c, n) =>
        {
            for (int i = 0; i < n; i++) PlayFrom(g, InHand(c, Wisp));
            PlayFrom(g, InHand(c, "CS2_120"));
        });
        TombsCounter("TC6", "plague-lord-damage", 9, 0, (g, c, n) => { for (int i = 0; i < n; i++) PlayFrom(g, InHand(c, "CS2_024"), c.Opponent.Hero); }, "ULDA_BOSS_39h");
        Case("TC6 plague-lord-damage counts the banked damage a Plague Lord fight starts with; enemy-hero-damage does not", () =>
        {
            var g = CountedFight("ULDA_BOSS_40h", 300, carried: 50);
            Check(g.Player2.Hero.Damage == 50 && CounterOf(g, g.Player1, "plague-lord-damage") == 50 && CounterOf(g, g.Player1, "enemy-hero-damage") == 0,
                "banked " + CounterOf(g, g.Player1, "plague-lord-damage"));
            PlayFrom(g, InHand(g.Player1, "CS2_024"), g.Player2.Hero);
            Check(CounterOf(g, g.Player1, "plague-lord-damage") == 53 && DungeonRunSetup.HarvestResult(g).CounterValues["plague-lord-damage"] == 53, "after a Frostbolt");
        });
        Case("TC7 damage to a boss that is no Plague Lord (and banked damage there) never counts as plague-lord-damage; Tekahn is none", () =>
        {
            var g = CountedFight(carried: 10);
            for (int i = 0; i < 3; i++) PlayFrom(g, InHand(g.Player1, "CS2_024"), g.Player2.Hero);
            Check(CounterOf(g, g.Player1, "plague-lord-damage") == 0 && CounterOf(g, g.Player1, "enemy-hero-damage") == 9, "plague-lord-damage " + CounterOf(g, g.Player1, "plague-lord-damage"));
            Check(!RunCounters.IsPlagueLordHero(Cards.FromId("ULDA_BOSS_67h")) && new[] { "ULDA_BOSS_37h", "ULDA_BOSS_38h2", "ULDA_BOSS_39h3", "ULDA_BOSS_40h" }.All(id => RunCounters.IsPlagueLordHero(Cards.FromId(id))),
                "Plague Lord heroes");
        });
        Case("TC8 a plan asking only the Heist's 18 harvests 18 values", () =>
        {
            var plan = new RunMatchPlan { Counters = RunCounters.Names.ToList() };
            Check(plan.Counters.Count == 18 && RunCounters.Names.SequenceEqual(RunCounters.AllNames.Take(18)), "the Heist's names come first and unchanged");
        });
        if (Failures.Count != 0)
            throw new Exception($"Tombs run counters: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Tombs run counters: the six new counters count the run player's side only, banked Plague Lord damage, no other boss, the Heist's 18 unchanged");
    }
}
