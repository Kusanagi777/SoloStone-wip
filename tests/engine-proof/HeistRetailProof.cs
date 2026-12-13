using System.Text.RegularExpressions;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

// The retail Dalaran Heist (plan docs/superpowers/plans/2026-12-06-dalaran-heist-retail.md). Group "heist-heroic-powers"
// (Task 3): the 47 Heroic boss powers (DALA_BOSS_NNpx) and Dark Iron Bouncer.
// HP1 each px power, held by a boss in a run fight, is usable (or casts by its rule, or is a Passive) and resolves for the
//     boss's side without a fault through a boss turn, a run player's turn and the next boss turn; its cost is the CardDefs cost
//     (no COST tag: 0);
// HP2 a px that differs from its Normal power only in numbers shows the px numbers (01px deals 2 with Lifesteal, ...);
// HP3 Dark Iron Bouncer (BRMA01_3) survives Brawl (EX1_407) with three other minions on the board, on either side;
// HP4 the boss's fair view after a px power that reveals, swaps or steals cards (16px, 42px, 44px, 59px) holds none of the run
//     player's hidden cards.
// Group "heist-counters" (Task 5): the run stat counters (RunCounters, RunMatchPlan.Counters, RunMatchResult.CounterValues).
internal static class HeistRetailProof
{
    private const string Yeti = "CS2_182", Wisp = "CS2_231", Missiles = "EX1_277", Golem = "CS2_186", Worgen = "EX1_010";
    private const string Brawl = "EX1_407", Bouncer = "BRMA01_3";
    // A card only the run player holds (hand and deck): the boss's fair view must never name it.
    private const string Marker = "EX1_062";
    private static readonly List<string> Failures = new();

    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, message);

    [GroupProof("heist-heroic-powers")]
    internal static void Run()
    {
        Failures.Clear();
        var px = Cards.All.Where(c => Regex.IsMatch(c.Id, @"^DALA_BOSS_\d\dpx$")).Select(c => c.Id).OrderBy(id => id, StringComparer.Ordinal).ToList();
        Case("HP0 the client data holds 47 px powers and each is scripted", () =>
        {
            Check(px.Count == 47, "px powers in the card data: " + px.Count);
            var missing = px.Where(id => !DungeonRunEncounters.IsScripted(id)).ToList();
            Check(missing.Count == 0, "not scripted: " + string.Join(", ", missing));
        });
        foreach (string id in px)
            Case("HP1 " + id + " " + Cards.FromId(id).Name + " for the boss", () => Exercise(id, leak: false));
        Case("HP2 01px Chomp deals 2 with Lifesteal", Chomp);
        Case("HP2 06px \"Tank Up!\" gains 4 Armor", () => { var g = Fight("DALA_BOSS_06px"); int a = g.Player2.Hero.Armor; Press(g); Check(g.Player2.Hero.Armor == a + 4, "armor " + a + " -> " + g.Player2.Hero.Armor); });
        Case("HP2 08px Apple Toss deals 2 to the lowest Health enemy", () => { var g = Fight("DALA_BOSS_08px"); var y = Summon(g.Player1, Yeti); Press(g); Check(y.Damage == 2, "damage " + y.Damage); });
        Case("HP2 11px Backstabber gives a summoned Stealth minion +2 Attack", Backstabber);
        Case("HP2 14px Order Up! summons two Kind Waitresses", () => { var g = Fight("DALA_BOSS_14px"); int n = g.Player2.BoardZone.Count; Press(g); Check(g.Player2.BoardZone.Count == n + 2, "board " + n + " -> " + g.Player2.BoardZone.Count); });
        Case("HP2 35px Healing Hands restores friendly minions to full Health at the start of the boss's turn", HealingHands);
        Case("HP2 40px Immolation Aura deals 3 to a minion that attacks the boss", ImmolationAura);
        Case("HP2 44px Dark Tidings gives a deck minion +4/+4", DarkTidings);
        Case("HP2 50px Sand Breath deals 4 to a random enemy", () => { var g = Fight("DALA_BOSS_50px"); int d = g.Player1.Hero.Damage; Press(g); Check(g.Player1.Hero.Damage == d + 4, "hero damage " + d + " -> " + g.Player1.Hero.Damage); });
        Case("HP2 52px Hold the Gates! gives +4 Health and Taunt", HoldTheGates);
        Case("HP2 63px Bully deals 4 to a damaged minion", () => { var g = Fight("DALA_BOSS_63px"); var m = Summon(g.Player1, Golem); m.Damage = 1; Press(g, m); Check(m.Damage == 5, "damage " + m.Damage); });
        Case("HP2 70px Bombardment deals 3 to every enemy minion and none of the boss's", Bombardment);
        Case("HP2 71px Summon Protectors summons two Taunt Treants", () => { var g = Fight("DALA_BOSS_71px"); int n = g.Player2.BoardZone.Count; Press(g); Check(g.Player2.BoardZone.Count == n + 2 && g.Player2.BoardZone.All(m => m.HasTaunt), "board " + n + " -> " + g.Player2.BoardZone.Count); });
        for (int seed = 1; seed <= 8; seed++)
        {
            int s = seed;
            Case("HP3 Dark Iron Bouncer on the boss's board survives the run player's Brawl, seed " + s, () => BrawlCase(s, bouncerSide: 2));
            Case("HP3 Dark Iron Bouncer on the run player's board survives the run player's Brawl, seed " + s, () => BrawlCase(s, bouncerSide: 1));
        }
        Case("HP3 Brawl without Dark Iron Bouncer still leaves one minion", () => BrawlCase(3, bouncerSide: 0));
        foreach (string id in new[] { "DALA_BOSS_16px", "DALA_BOSS_42px", "DALA_BOSS_44px", "DALA_BOSS_59px" })
            Case("HP4 " + id + " " + Cards.FromId(id).Name + ": the boss's fair view holds no hidden card of the run player", () => Exercise(id, leak: true));
        if (Failures.Count != 0)
            throw new Exception($"Heist Heroic powers: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Heist Heroic powers: the 47 px powers resolve for the boss at their costs and numbers, Dark Iron Bouncer wins Brawls, no leak");
    }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.Message}" + (e is ArgumentException || e is NullReferenceException || e is InvalidOperationException || e is InvalidCastException ? " at " + e.StackTrace?.Trim().Split('\n').Take(3).Aggregate((a, b) => a + " / " + b.Trim()) : "")); }
    }

    // ------------------------------------------------------------------ fixture

    // A run fight through the run setup: the run player (player 1, Mage, Yetis and the marker in hand and deck) and the boss
    // (player 2, its Heist hero holding `power`, a Yeti deck); the boss to act with 10 Mana and an empty hand.
    private static Game Fight(string power, int seed = 7)
    {
        var playerDeck = Enumerable.Repeat(Yeti, 29).Append(Marker).Select(Cards.FromId).ToList();
        var bossDeck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList();
        var hero = Cards.FromId(power.Substring(0, power.Length - 2) + "h") ?? Cards.FromId("LOOTA_BOSS_35h");
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = playerDeck,
            BossHero = hero, BossHeroPowerId = power, BossHealth = 30, BossDeck = bossDeck,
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

    // ------------------------------------------------------------------ HP1 / HP4

    // Both boards hold a damaged Yeti and a Wisp, the boss holds a spell and a minion and a friendly minion of it died this game;
    // the boss casts the spell and uses its power, the run player attacks the boss's hero, and the boss starts its next turn.
    private static void Exercise(string id, bool leak)
    {
        var card = Cards.FromId(id);
        var g = Fight(id);
        var boss = g.Player2;
        var player = g.Player1;
        var hp = boss.Hero.HeroPower;
        int cost = card.Tags.TryGetValue(GameTag.COST, out int c) ? c : 0;
        Check(hp.Cost == cost, "cost " + hp.Cost + ", CardDefs " + cost);
        Kill(g, Summon(boss, Wisp));
        Summon(boss, Yeti).Damage = 1;
        Summon(boss, Wisp);
        var attacker = Summon(player, Yeti);
        attacker.Damage = 1;
        Summon(player, Wisp);
        InHand(boss, Yeti);
        var spell = InHand(boss, Missiles);
        PlayFrom(g, spell);
        bool pressed = false;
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
        bool passive = card.Text?.Contains("Passive") == true;
        Check(pressed || passive || DungeonRunEncounters.AutoCasts(boss.Hero.HeroPower) > 0, "neither pressed, Passive nor cast by its rule");
        if (leak) NoLeak(g);
    }

    // ------------------------------------------------------------------ HP2

    private static void Chomp()
    {
        var g = Fight("DALA_BOSS_01px");
        g.Player2.Hero.Damage = 5;
        var y = Summon(g.Player1, Yeti);
        Press(g, y);
        Check(y.Damage == 2, "Yeti damage " + y.Damage);
        Check(g.Player2.Hero.Damage == 3, "boss hero damage " + g.Player2.Hero.Damage + " (Lifesteal 2 expected 3)");
    }

    private static void Backstabber()
    {
        var g = Fight("DALA_BOSS_11px");
        PlayFrom(g, InHand(g.Player2, Worgen));
        var w = g.Player2.BoardZone.First(m => m.Card.Id == Worgen);
        Check(w.AttackDamage == w.Card.ATK + 2, "Worgen Infiltrator attack " + w.AttackDamage);
    }

    private static void HealingHands()
    {
        var g = Fight("DALA_BOSS_35px");
        var y = Summon(g.Player2, Golem);
        y.Damage = 5;
        End(g);
        End(g);
        Check(g.CurrentPlayer == g.Player2 && y.Damage == 0, "War Golem damage " + y.Damage);
    }

    private static void ImmolationAura()
    {
        var g = Fight("DALA_BOSS_40px");
        var a = Summon(g.Player1, Golem);
        End(g);
        Ready(a);
        Check(g.Process(MinionAttackTask.Any(g.Player1, a, g.Player2.Hero)), "attack accepted");
        Check(a.Damage == 3, "attacker damage " + a.Damage);
    }

    private static void DarkTidings()
    {
        var g = Fight("DALA_BOSS_44px");
        Press(g);
        var top = g.Player2.DeckZone.TopCard;
        Check(top.Card.Id == Yeti && ((Minion)top).AttackDamage == 8 && ((Minion)top).Health == 9, "top card " + top.Card.Id + " " + ((Minion)top).AttackDamage + "/" + ((Minion)top).Health);
    }

    private static void HoldTheGates()
    {
        var g = Fight("DALA_BOSS_52px");
        var y = Summon(g.Player2, Yeti);
        Press(g, y);
        Check(y.Health == 9 && y.HasTaunt, "Yeti " + y.AttackDamage + "/" + y.Health + " taunt " + y.HasTaunt);
    }

    private static void Bombardment()
    {
        var g = Fight("DALA_BOSS_70px");
        var mine = Summon(g.Player2, Golem);
        var theirs = Summon(g.Player1, Golem);
        Press(g);
        Check(theirs.Damage == 3 && mine.Damage == 0, "run player's Golem " + theirs.Damage + ", boss's " + mine.Damage);
    }

    // ------------------------------------------------------------------ HP3

    // The run player plays Brawl on its turn with four minions on the board; with the Bouncer on side 1 or 2, the Bouncer is the
    // one left; with none (side 0), exactly one is left.
    private static void BrawlCase(int seed, int bouncerSide)
    {
        var g = Fight("DALA_BOSS_01px", seed);
        End(g);
        var player = g.Player1;
        var boss = g.Player2;
        Summon(player, Yeti);
        Summon(boss, Yeti);
        Summon(boss, Wisp);
        Minion bouncer = bouncerSide == 1 ? Summon(player, Bouncer) : bouncerSide == 2 ? Summon(boss, Bouncer) : Summon(player, Golem);
        Check(player.BoardZone.Count + boss.BoardZone.Count == 4, "four minions on the board");
        PlayFrom(g, InHand(player, Brawl));
        var left = player.BoardZone.Concat(boss.BoardZone).ToList();
        Check(left.Count == 1, "minions left " + left.Count);
        if (bouncerSide != 0) Check(left[0] == bouncer, "survivor " + left[0].Card.Id);
    }

    // ------------------------------------------------------------------ heist-counters (Task 5)

    // HC1-HC18 one scripted fight each: the counted action done three times by the run player on its turn and twice by the
    // boss on its turn gives 3 for the run player and 2 for the boss (each side measured around its own actions);
    // HC19 a plan with no Counters harvests an empty CounterValues; HC20 a clone's counts never reach the real game's result.
    [GroupProof("heist-counters")]
    internal static void RunHeistCounters()
    {
        Failures.Clear();
        Case("HC0 RunCounters.Names holds the 18 counters of dal-v1.json", () =>
        {
            using var dal = System.Text.Json.JsonDocument.Parse(File.ReadAllText("data/retail-adventures/dal-v1.json"));
            var data = dal.RootElement.GetProperty("counters").EnumerateObject().Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal);
            Check(SabberStoneCore.CardSets.DungeonRun.RunCounters.Names.OrderBy(n => n, StringComparer.Ordinal).SequenceEqual(data), "names differ from the data");
        });
        Counter("HC1", "choose-one-played", (g, c, n) => { for (int i = 0; i < n; i++) PlayFrom(g, InHand(c, "EX1_160")); });
        Counter("HC2", "attack-gained", (g, c, n) => { for (int i = 0; i < n; i++) PressOwn(g); }, power: Shapeshift);
        Counter("HC3", "secrets-played", (g, c, n) =>
        {
            var secrets = c == g.Player1 ? new[] { "EX1_287", "EX1_289", "EX1_294" } : new[] { "EX1_130", "EX1_136" };
            foreach (string s in secrets.Take(n)) PlayFrom(g, InHand(c, s));
        });
        Counter("HC4", "beasts-summoned", (g, c, n) => SummonRace(c, Race.BEAST, n));
        Counter("HC5", "elementals-summoned", (g, c, n) => SummonRace(c, Race.ELEMENTAL, n));
        Counter("HC6", "minions-frozen", (g, c, n) =>
        {
            var foes = Enumerable.Range(0, n).Select(_ => Summon(c.Opponent, Golem)).ToList();
            foreach (var foe in foes) PlayFrom(g, InHand(c, "CS2_024"), foe);
        });
        Counter("HC7", "weapons-equipped", (g, c, n) => { for (int i = 0; i < n; i++) PlayFrom(g, InHand(c, "CS2_106")); });
        Counter("HC8", "divine-shields-lost", (g, c, n) =>
        {
            // Argent Squires of this side lose their Divine Shields (whoever pops them).
            for (int i = 0; i < n; i++) Summon(c, "EX1_008").HasDivineShield = false;
        });
        Counter("HC9", "health-restored", (g, c, n) => { c.Hero.Damage = n; PlayFrom(g, InHand(c, "CS2_007"), c.Hero); });
        Counter("HC10", "spells-cast", (g, c, n) => { for (int i = 0; i < n; i++) PlayFrom(g, InHand(c, "CS2_025")); });
        Counter("HC11", "pirates-summoned", (g, c, n) => SummonRace(c, Race.PIRATE, n));
        Counter("HC12", "cards-drawn", (g, c, n) => { for (int i = 0; i < n; i++) Generic.Draw(c); });
        Counter("HC13", "totems-summoned", (g, c, n) => SummonRace(c, Race.TOTEM, n));
        Counter("HC14", "mana-overloaded", (g, c, n) =>
        {
            // Overload 2 (Forked Lightning) + 1 (Lightning Bolt) for 3; the boss's 2 is one Forked Lightning.
            Summon(c.Opponent, Golem); Summon(c.Opponent, Golem);
            PlayFrom(g, InHand(c, "EX1_251"));
            if (n == 3) PlayFrom(g, InHand(c, "EX1_238"), c.Opponent.BoardZone[0]);
        });
        Counter("HC15", "hero-power-used", (g, c, n) => { for (int i = 0; i < n; i++) PressOwn(g); }, power: Shapeshift);
        Counter("HC16", "demons-summoned", (g, c, n) => SummonRace(c, Race.DEMON, n));
        Counter("HC17", "minions-damaged", (g, c, n) =>
        {
            for (int i = 0; i < n; i++) Summon(c.Opponent, Golem);
            PlayFrom(g, InHand(c, "CS2_025"));
        });
        Counter("HC18", "armor-gained", (g, c, n) => { for (int i = 0; i < n; i++) PressOwn(g); }, power: Shapeshift);
        Case("HC19 a plan with no Counters counts nothing and harvests an empty CounterValues", () =>
        {
            var g = CountedFight(null);
            for (int i = 0; i < 3; i++) PlayFrom(g, InHand(g.Player1, "CS2_025"));
            Check(g.RunCounterNames.Count == 0, "counter names " + g.RunCounterNames.Count);
            var result = DungeonRunSetup.HarvestResult(g);
            Check(result == null || result.CounterValues.Count == 0, "counter values " + result?.CounterValues.Count);
        });
        Case("HC20 a clone's spells never reach the real game's counters; the harvest is the real game's and IsEmpty is unchanged", () =>
        {
            var g = CountedFight(SabberStoneCore.CardSets.DungeonRun.RunCounters.Names);
            PlayFrom(g, InHand(g.Player1, "CS2_025"));
            PlayFrom(g, InHand(g.Player1, "CS2_106"));
            var clone = g.Clone();
            for (int i = 0; i < 3; i++) PlayFrom(clone, InHand(clone.Player1, "CS2_025"));
            PlayFrom(clone, InHand(clone.Player1, "EX1_411"));
            var inClone = SabberStoneCore.CardSets.DungeonRun.RunCounters.Count(clone, clone.Player1.Id, new[] { "weapons-equipped" });
            Check(inClone["weapons-equipped"] == 2, "the clone counts its own weapons: " + inClone["weapons-equipped"]);
            var result = DungeonRunSetup.HarvestResult(g);
            Check(result != null && result.CounterValues["spells-cast"] == 1 && result.CounterValues["weapons-equipped"] == 1,
                "real spells-cast " + result?.CounterValues["spells-cast"] + ", weapons-equipped " + result?.CounterValues["weapons-equipped"]);
            Check(result.CounterValues.Count == 18 && result.IsEmpty, "18 values and IsEmpty");
        });
        if (Failures.Count != 0)
            throw new Exception($"Heist run counters: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Heist run counters: the 18 counters count the run player's side only, an uncounted plan counts nothing, a clone never reaches the real result");
    }

    private const string Shapeshift = "CS2_017";

    // A counted run fight (the run player and the boss both hold `power`), at the run player's first turn.
    private static Game CountedFight(IEnumerable<string> counters, string power = "CS2_034")
    {
        var playerDeck = Enumerable.Repeat(Yeti, 29).Append(Marker).Select(Cards.FromId).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = power, PlayerDeck = playerDeck,
            BossHero = Cards.FromId("LOOTA_BOSS_35h"), BossHeroPowerId = power, BossHealth = 30, BossDeck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList(),
            EncounterId = "proof", EncounterDeck = true,
        };
        if (counters != null) plan.Counters = counters.ToList();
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

    // The side to act presses its own power (made ready again for each press).
    private static void PressOwn(Game g)
    {
        var c = g.CurrentPlayer;
        Mana(c);
        c.Hero.HeroPower.IsExhausted = false;
        var use = c.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER);
        Check(use != null && g.Process(use), "hero power press");
    }

    private static void SummonRace(Controller c, Race race, int n)
    {
        var card = Cards.All.Where(x => x.Type == CardType.MINION && x.Collectible && x.Implemented && x.Races.Count == 1 && x.Races[0] == race)
            .OrderBy(x => string.IsNullOrEmpty(x.Text) ? 0 : 1).ThenBy(x => x.Id, StringComparer.Ordinal).First();
        for (int i = 0; i < n; i++) Summon(c, card.Id);
    }

    // The run player acts three times on its turn (measured around it), then the boss twice on its turn (measured around it).
    private static void Counter(string hc, string name, Action<Game, Controller, int> act, string power = "CS2_034")
    {
        Case(hc + " " + name + ": three by the run player give 3, two by the boss give 2 on the boss's side", () =>
        {
            var g = CountedFight(SabberStoneCore.CardSets.DungeonRun.RunCounters.Names, power);
            int Value(Controller c) => SabberStoneCore.CardSets.DungeonRun.RunCounters.Count(g, c.Id, new[] { name })[name];
            int before = Value(g.Player1);
            act(g, g.Player1, 3);
            int player = Value(g.Player1) - before;
            End(g);
            Mana(g.Player2);
            int bossBefore = Value(g.Player2), playerAfter = Value(g.Player1);
            act(g, g.Player2, 2);
            int boss = Value(g.Player2) - bossBefore;
            Check(player == 3 && boss == 2, $"run player {player}, boss {boss}");
            var result = DungeonRunSetup.HarvestResult(g);
            Check(result.CounterValues[name] == Value(g.Player1), "the harvest holds the run player's count");
        });
    }

    // ------------------------------------------------------------------ heist-tavern (Task 6)

    // The visit's run deck: minions and three spells (slots 1, 3, 5); slots 0 and 9 are two copies of one Yeti; slot 7's
    // River Crocolisk carries a Stories Told mod (+2/+2).
    private static readonly string[] TavernDeckIds = { Yeti, Missiles, Wisp, "CS2_025", Golem, "CS2_024", Worgen, "CS2_120", "CS2_172", Yeti };
    private static readonly int[] TavernSlots = { 0, 7, 9, 2 };
    private static readonly string[] HostIds = { "CS2_119", "CS2_122", "CS2_168", "CS2_171" };
    private static readonly string[] HostPoolIds = { "CS2_118", "CS2_121", "CS2_127", "CS2_131", "CS2_141", "CS2_150", "CS2_162" };
    private static readonly string[] LegendaryIds = { "EX1_016", "EX1_002", "EX1_116", "NEW1_030", "EX1_562" };

    private static RunMatchPlan TavernPlan(IEnumerable<string> hand, int gold = 2) => new RunMatchPlan
    {
        PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = TavernDeckIds.Select(Cards.FromId).ToList(),
        PlayerDeckSlots = Enumerable.Range(0, TavernDeckIds.Length).Select(i => new RunDeckSlot { Mods = i == 7 ? new[] { "DALA_908e" } : new string[0] }).ToList(),
        Tavern = new RunTavern
        {
            Host = Cards.FromId("DALA_BOSS_99h"), HostMinions = HostIds.Select(Cards.FromId).ToList(), PlayerSlots = TavernSlots.ToList(),
            Hand = hand.Select(Cards.FromId).ToList(), Gold = gold, HostPool = HostPoolIds.ToList(), LegendaryPool = LegendaryIds.ToList(),
        },
    };

    private static Game Visit(IEnumerable<string> hand, int seed = 7, int gold = 2)
    {
        var plan = TavernPlan(hand, gold);
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        return g;
    }

    private static Minion OnBoard(Game g, int slot) => g.Player1.BoardZone.First(m => RunHelpers.TavernSlot(m) == slot);

    // Plays the hand card `id` (at `target`) at the visit's own Mana, and picks the first offer of a choice.
    private static void Buy(Game g, string id, IPlayable target = null)
    {
        var card = g.Player1.HandZone.First(p => p.Card.Id == id);
        var task = g.Player1.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == card.Id && (target == null || t.Target?.Id == target.Id));
        Check(task != null, "legal play missing: " + id);
        Check(g.Process(task), "play rejected: " + id);
        Choices(g);
    }

    private static string Edits(Game g) => string.Join(",", DungeonRunSetup.HarvestResult(g)?.Edits.Select(e => e.ToString()) ?? new string[0]);

    [GroupProof("heist-tavern")]
    internal static void RunHeistTavern()
    {
        Failures.Clear();
        Case("HT1 the visit starts with the run player first, 2 Mana, the hand as given, 4 + 4 minions, no card drawn, no mulligan", () =>
        {
            var hand = new[] { "DALA_908", "DALA_902", "DALA_904", "DALA_911" };
            var g = Visit(hand);
            Check(g.CurrentPlayer == g.Player1 && g.Step == Step.MAIN_ACTION && g.Player1.Choice == null && g.Player2.Choice == null, "the run player acts, no mulligan: step " + g.Step);
            Check(g.Player1.RemainingMana == 2 && g.Player1.BaseMana == 2, "Mana " + g.Player1.RemainingMana + "/" + g.Player1.BaseMana);
            Check(g.Player1.HandZone.Select(p => p.Card.Id).SequenceEqual(hand), "hand " + string.Join(",", g.Player1.HandZone.Select(p => p.Card.Id)));
            Check(g.Player2.HandZone.Count == 0 && g.Player2.DeckZone.Count == 0, "the host holds no card and no deck");
            Check(g.Player1.DeckZone.Count == TavernDeckIds.Length, "the run deck stays whole in the deck zone: " + g.Player1.DeckZone.Count);
            Check(g.Player1.BoardZone.Select(m => RunHelpers.TavernSlot(m)).SequenceEqual(TavernSlots), "player board slots " + string.Join(",", g.Player1.BoardZone.Select(m => RunHelpers.TavernSlot(m))));
            Check(g.Player1.BoardZone.Select(m => m.Card.Id).SequenceEqual(TavernSlots.Select(s => TavernDeckIds[s])), "player board cards");
            Check(g.Player2.BoardZone.Select(m => m.Card.Id).SequenceEqual(HostIds), "host board " + string.Join(",", g.Player2.BoardZone.Select(m => m.Card.Id)));
            var croc = OnBoard(g, 7);
            Check(croc.AttackDamage == 4 && croc.Health == 5, "slot 7's mod is on its board minion: " + croc.AttackDamage + "/" + croc.Health);
            Check(g.Player2.Hero.Card.Id == "DALA_BOSS_99h" && g.Player2.Hero.Health == 40, "the host is Bob with 40 Health");
            Check(g.Player1.Hero.Fatigue == 0 && g.Player2.Hero.Fatigue == 0, "no fatigue");
        });
        Case("HT2 no minion or hero can attack, the host plays nothing, draws nothing and never takes a turn", () =>
        {
            var g = Visit(new[] { "DALA_904" });
            foreach (var m in g.Player1.BoardZone) Ready(m);
            g.Player1.Hero.IsExhausted = false;
            Check(!g.Player1.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK || t.PlayerTaskType == PlayerTaskType.HERO_ATTACK), "an attack is offered");
            Check(g.Player1.BoardZone.All(m => !m.CanAttack) && g.Player2.BoardZone.All(m => !m.CanAttack), "a minion can attack");
            Check(EncounterRules.PlaysNoCards(g.Player2) && EncounterRules.NeverDraws(g.Player2) && EncounterRules.NeverDraws(g.Player1), "room rules");
            var host = g.Player2;
            Generic.Draw(host);
            Generic.Draw(g.Player1);
            Check(host.HandZone.Count == 0 && g.Player1.HandZone.Count == 1 && g.Player1.Hero.Fatigue == 0, "a draw did something");
            End(g);
            Check(g.State == State.COMPLETE && g.Turn == 1, "the host took a turn: state " + g.State + ", turn " + g.Turn);
        });
        Case("HT3 End Turn ends the visit as a run player win with the edits; a concede keeps the edits in the result", () =>
        {
            var g = Visit(new[] { "DALA_908", "DALA_904" });
            Buy(g, "DALA_908", OnBoard(g, 0));
            End(g);
            Check(g.State == State.COMPLETE && g.Player1.PlayState == PlayState.WON && g.Player2.PlayState == PlayState.LOST, "player " + g.Player1.PlayState);
            Check(DungeonRunSetup.Harvest(g).NoLoss, "the harvest reports no loss");
            Check(Edits(g) == "enchant@0:DALA_908e", "edits " + Edits(g));
            var h = Visit(new[] { "DALA_908", "DALA_904" });
            Buy(h, "DALA_904");
            Check(h.Process(ConcedeTask.Any(h.Player1)), "concede accepted");
            var result = DungeonRunSetup.HarvestResult(h);
            Check(h.State == State.COMPLETE && result != null && result.HealthBonus == 5, "concede: health bonus " + result?.HealthBonus);
        });
        TavernEdit("DALA_901", g => g.Player2.BoardZone[0], g => "add:CS2_119");
        TavernEdit("DALA_902", g => OnBoard(g, 7), g => "remove@7", g => g.Player1.BoardZone.Count == 3 && g.Player1.BoardZone.All(m => RunHelpers.TavernSlot(m) != 7));
        TavernEdit("DALA_903", null, g => "enchant@" + Lucky(g) + ":DALA_903e", g => Lucky(g) >= 0);
        TavernEdit("DALA_904", null, g => "", g => DungeonRunSetup.HarvestResult(g).HealthBonus == 5);
        TavernEdit("DALA_905", g => OnBoard(g, 2), g => "opening@2", g => OnBoard(g, 2).AppliedEnchantments.Any(e => e.Card.Id == "DALA_905e"));
        TavernEdit("DALA_906", null, g => string.Join(",", HostIds.Select((id, i) => "add:" + id + ",enchant@" + (TavernDeckIds.Length + i) + ":DALA_906e")),
            g => g.Player2.BoardZone.All(m => m.AppliedEnchantments.Any(e => e.Card.Id == "DALA_906e")));
        TavernEdit("DALA_907", null, g => "add:" + DungeonRunSetup.HarvestResult(g).Edits.Single().CardId, g => LegendaryIds.Contains(DungeonRunSetup.HarvestResult(g).Edits.Single().CardId));
        TavernEdit("DALA_908", g => OnBoard(g, 0), g => "enchant@0:DALA_908e", g => OnBoard(g, 0).AttackDamage == 6 && OnBoard(g, 0).Health == 7);
        TavernEdit("DALA_909", null, g => "remove@0,remove@7,remove@9,remove@2", g => g.Player1.BoardZone.Count == 0);
        TavernEdit("DALA_910", g => OnBoard(g, 7), g => "add:CS2_120,add:CS2_120,add:CS2_120");
        TavernEdit("DALA_911", null, g => "remove@" + DungeonRunSetup.HarvestResult(g).Edits.Single().SlotIndex,
            g => new[] { 1, 3, 5 }.Contains(DungeonRunSetup.HarvestResult(g).Edits.Single().SlotIndex));
        TavernEdit("DALA_912", null, g => "", g => g.Player2.BoardZone.Count == 4);
        TavernEdit("DALA_913", g => OnBoard(g, 9), g => "enchant@9:DALA_913e", g => OnBoard(g, 9).AttackDamage == 8 && OnBoard(g, 9).Health == 9);
        TavernEdit("DALA_914", null, g => "enchant@" + DungeonRunSetup.HarvestResult(g).Edits.Single().SlotIndex + ":DALA_914e",
            g => new[] { 1, 3, 5 }.Contains(DungeonRunSetup.HarvestResult(g).Edits.Single().SlotIndex)
                && RunHelpers.TavernDeck(g)[DungeonRunSetup.HarvestResult(g).Edits.Single().SlotIndex].AppliedEnchantments.Any(e => e.Card.Id == "DALA_914e"));
        for (int seed = 1; seed <= 3; seed++)
        {
            int s = seed;
            Case("HT5 Brood replaces exactly the host's board once with four distinct pool minions, the run player's 4 stay, seed " + s, () =>
            {
                var g = Visit(new[] { "DALA_912" }, s);
                var hostBefore = g.Player2.BoardZone.Select(m => m.Id).ToList();
                var mine = g.Player1.BoardZone.Select(m => m.Id).ToList();
                Buy(g, "DALA_912");
                var host = g.Player2.BoardZone.ToList();
                Check(host.Count == 4 && host.All(m => !hostBefore.Contains(m.Id)) && host.Select(m => m.Card.Id).Distinct().Count() == 4
                    && host.All(m => HostPoolIds.Contains(m.Card.Id)), "host board " + string.Join(",", host.Select(m => m.Card.Id)));
                Check(g.Player1.BoardZone.Select(m => m.Id).SequenceEqual(mine), "the run player's board changed");
            });
        }
        Case("HT6 Tell a Story on two copies of one card gives two different slots", () =>
        {
            var g = Visit(new[] { "DALA_908", "DALA_908" });
            Buy(g, "DALA_908", OnBoard(g, 0));
            Buy(g, "DALA_908", OnBoard(g, 9));
            Check(Edits(g) == "enchant@0:DALA_908e,enchant@9:DALA_908e", "edits " + Edits(g));
        });
        foreach (string id in new[] { "DALA_911", "DALA_914" })
            Case("HT7 " + id + " with three spells in the deck shows three, one per spell slot", () =>
            {
                var g = Visit(new[] { id });
                var card = g.Player1.HandZone.First();
                var task = g.Player1.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == card.Id);
                Check(g.Process(task), "play rejected");
                var choice = g.Player1.Choice;
                Check(choice != null && choice.Choices.Count == 3, "offers " + choice?.Choices.Count);
                var slots = choice.Choices.Select(e => RunHelpers.TavernSlot(g.IdEntityDic[e])).OrderBy(x => x).ToList();
                Check(slots.SequenceEqual(new[] { 1, 3, 5 }), "offer slots " + string.Join(",", slots));
            });
        Case("HT8 Gold 2 buys two 1-cost cards and any number of 0-cost ones, never a third 1-cost", () =>
        {
            var g = Visit(new[] { "DALA_904", "DALA_908", "DALA_913", "DALA_912", "DALA_909" });
            Buy(g, "DALA_904");
            Buy(g, "DALA_908", OnBoard(g, 0));
            var tall = g.Player1.HandZone.First(p => p.Card.Id == "DALA_913");
            Check(!g.Player1.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == tall.Id), "a third 1-cost card is playable");
            Buy(g, "DALA_912");
            Buy(g, "DALA_909");
            Check(g.Player1.RemainingMana == 0, "Mana left " + g.Player1.RemainingMana);
        });
        for (int seed = 1; seed <= 3; seed++)
        {
            int s = seed;
            Case("HT9 the fair AI plays a whole visit without a fault, seed " + s, () =>
            {
                var g = Visit(new[] { "DALA_901", "DALA_908", "DALA_911", "DALA_912" }, s);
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
        if (Failures.Count != 0)
            throw new Exception($"Heist tavern: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Heist tavern: the visit's start, rooms and end, the 14 tavern cards' edits, Brood, two copies, the spell offers, Gold, the fair AI");
    }

    private static int Lucky(Game g)
    {
        var e = DungeonRunSetup.HarvestResult(g)?.Edits.SingleOrDefault();
        return e != null && e.Op == RunEdit.OpEnchant && e.CardId == "DALA_903e" ? e.SlotIndex : -1;
    }

    // HT4: one tavern card bought (at `target` when given) gives exactly `expected` edits; `more` checks the board.
    private static void TavernEdit(string id, Func<Game, IPlayable> target, Func<Game, string> expected, Func<Game, bool> more = null)
    {
        Case("HT4 " + id + " " + Cards.FromId(id).Name + " gives its exact edits", () =>
        {
            var g = Visit(new[] { id });
            Buy(g, id, target?.Invoke(g));
            string want = expected(g);
            Check(Edits(g) == want, "edits " + Edits(g) + ", want " + want);
            Check(more == null || more(g), "board check");
            End(g);
            Check(g.Player1.PlayState == PlayState.WON, "the visit ended as " + g.Player1.PlayState);
        });
    }

    // ------------------------------------------------------------------ heist-bolan (Task 7)

    // Bolan's five quests as the data file states them (dal-v1.json "bolan.quests"), in file order.
    private static List<RunQuest> BolanQuests()
    {
        using var dal = System.Text.Json.JsonDocument.Parse(File.ReadAllText("data/retail-adventures/dal-v1.json"));
        var quests = new List<RunQuest>();
        foreach (var q in dal.RootElement.GetProperty("bolan").GetProperty("quests").EnumerateArray())
        {
            var quest = new RunQuest { Enchantment = q.GetProperty("enchantment").GetString(), Kind = q.GetProperty("kind").GetString() };
            foreach (var s in q.GetProperty("schedule").EnumerateArray())
                quest.Schedule.Add(new RunQuestStep
                {
                    Turn = s.GetProperty("turn").GetInt32(), Card = s.TryGetProperty("card", out var c) ? c.GetString() : null,
                    Pool = s.TryGetProperty("pool", out var p) ? p.GetString() : null, Count = s.GetProperty("count").GetInt32(),
                    PlayerSide = s.GetProperty("side").GetString() == "player",
                });
            quest.KillAll = q.GetProperty("killAll").EnumerateArray().Select(x => x.GetString()).ToList();
            if (q.TryGetProperty("escort", out var e)) quest.Escort = e.GetString();
            if (q.TryGetProperty("surviveUntilPlayerTurn", out var t)) quest.SurviveUntilPlayerTurn = t.GetInt32();
            quests.Add(quest);
        }
        return quests;
    }

    // A Bolan fight through the run setup at the run player's first turn: the plan's quests (`kinds`, all five when null),
    // Bolan Immune with an empty deck.
    private static Game Bolan(int seed, params string[] kinds)
    {
        var quests = BolanQuests().Where(q => kinds.Length == 0 || kinds.Contains(q.Kind)).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList(),
            BossHero = Cards.FromId("DALA_BOSS_75h"), BossHeroPowerId = "DALA_BOSS_75p", BossHealth = 30, BossDeck = new List<Card>(),
            BossQuests = quests, BossImmune = true, NoCoin = true, EncounterId = "dala_75_bolan", EncounterDeck = true,
        };
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        if (g.Player1.Choice != null) g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        if (g.Player2.Choice != null) g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        if (g.Step != Step.MAIN_ACTION) g.MainBegin();
        Check(g.CurrentPlayer == g.Player1 && g.Turn == 1, "fixture: the run player's first turn");
        return g;
    }

    private static List<Minion> QuestMinions(Controller c) => c.BoardZone.Where(m => m[EncounterRules.QuestOf] != 0).ToList();

    // Ends turns until Bolan's turn `k` has started (his quest summons and his rule cast done).
    private static void ToBolanTurn(Game g, int k, Action<Game> beforeEachBolanTurn = null)
    {
        while (g.State != State.COMPLETE && !(g.CurrentPlayer == g.Player2 && g.Turn / 2 == k))
        {
            if (g.CurrentPlayer == g.Player1) beforeEachBolanTurn?.Invoke(g);
            End(g);
        }
    }

    // Sets aside the boss's minions that are no quest's kill target, so every summon of the data has room.
    private static void MakeRoom(Game g)
    {
        var killAll = BolanQuests().SelectMany(q => q.KillAll).ToHashSet();
        foreach (var m in g.Player2.BoardZone.ToArray())
            if (!killAll.Contains(m.Card.Id)) g.Player2.SetasideZone.Add(g.Player2.BoardZone.Remove(m));
    }

    private static void Won(Game g, string what) =>
        Check(g.State == State.COMPLETE && g.Player1.PlayState == PlayState.WON && DungeonRunSetup.Harvest(g).NoLoss, what + ": " + g.State + " " + g.Player1.PlayState);

    [GroupProof("heist-bolan")]
    internal static void RunHeistBolan()
    {
        Failures.Clear();
        Case("HB1 A Quest! is cast on Bolan's first turn and gives one of five, each of the five over seeds 1-100", () =>
        {
            var seen = new Dictionary<string, int>();
            for (int seed = 1; seed <= 100; seed++)
            {
                var g = Bolan(seed);
                Check(EncounterRules.ActiveQuests(g).Count == 0, "a quest before Bolan's turn");
                End(g);
                var active = EncounterRules.ActiveQuests(g);
                Check(active.Count == 1 && DungeonRunEncounters.AutoCasts(g.Player2.Hero.HeroPower) == 1, "seed " + seed + ": quests " + active.Count);
                string id = active[0].Value.Card.Id;
                seen[id] = seen.TryGetValue(id, out int n) ? n + 1 : 1;
                End(g);
                End(g);
                Check(EncounterRules.ActiveQuests(g).Count == 1 && DungeonRunEncounters.AutoCasts(g.Player2.Hero.HeroPower) == 1, "seed " + seed + ": a second quest");
            }
            Check(seen.Count == 5, "quests drawn: " + string.Join(", ", seen.Select(p => p.Key + "=" + p.Value)));
        });
        foreach (var quest in BolanQuests())
        {
            var q = quest;
            Case("HB2 the " + q.Kind + " quest summons on the turns and sides of the data", () =>
            {
                var g = Bolan(3, q.Kind);
                int last = q.Schedule.Max(s => s.Turn);
                var seenIds = new HashSet<int>();
                for (int k = 1; k <= last; k++)
                {
                    ToBolanTurn(g, k, MakeRoom);
                    Check(g.State != State.COMPLETE, "the game ended before Bolan's turn " + k);
                    var fresh = QuestMinions(g.Player1).Concat(QuestMinions(g.Player2)).Where(m => seenIds.Add(m.Id)).ToList();
                    var want = q.Schedule.Where(s => s.Turn == k).ToList();
                    Check(fresh.Count == want.Sum(s => s.Count), "Bolan turn " + k + ": " + fresh.Count + " summons, data " + want.Sum(s => s.Count));
                    foreach (var s in want)
                    {
                        var side = s.PlayerSide ? g.Player1 : g.Player2;
                        var mine = fresh.Where(m => m.Controller == side).ToList();
                        Check(s.Card != null ? mine.Count(m => m.Card.Id == s.Card) == s.Count : mine.Count(m => m.Card.Races.Contains(Race.MURLOC) || m.Card.Races.Contains(Race.ALL)) == s.Count,
                            "Bolan turn " + k + ": " + string.Join(",", mine.Select(m => m.Card.Id)) + " on " + (s.PlayerSide ? "the run player's" : "Bolan's") + " side");
                    }
                }
            });
        }
        Case("HB3 Megafin killed by the run player's spell in its own turn ends the game at once as a run player win", () =>
        {
            var g = Bolan(5, "murloc");
            ToBolanTurn(g, 6, MakeRoom);
            var megafin = g.Player2.BoardZone.FirstOrDefault(m => m.Card.Id == "UNG_942t");
            Check(megafin != null, "no Megafin on Bolan's turn 6");
            End(g);
            Check(g.State != State.COMPLETE, "the game ended before the kill");
            PlayFrom(g, InHand(g.Player1, "EX1_279"), megafin);
            Won(g, "after the kill");
        });
        Case("HB4 Bear completes only after both bears are dead", () =>
        {
            var g = Bolan(5, "bear");
            ToBolanTurn(g, 1);
            End(g);
            Kill(g, g.Player2.BoardZone.First(m => m.Card.Id == "CS2_125"));
            Check(g.State != State.COMPLETE, "ended with the War Bear still to come");
            ToBolanTurn(g, 3);
            End(g);
            Check(g.State != State.COMPLETE, "ended with the War Bear alive");
            Kill(g, g.Player2.BoardZone.First(m => m.Card.Id == "TRL_550"));
            Won(g, "both bears dead");
        });
        Case("HB5 Plants completes only after the fourth Voraxx is summoned and none is alive", () =>
        {
            var g = Bolan(5, "plants");
            for (int k = 1; k <= 4; k++)
            {
                ToBolanTurn(g, k);
                End(g);
                Check(g.State != State.COMPLETE, "ended before the kill of Voraxx " + k);
                foreach (var m in g.Player2.BoardZone.Where(m => m.Card.Id == "UNG_843").ToArray()) Kill(g, m);
                if (k < 4) Check(g.State != State.COMPLETE, "ended after " + k + " Voraxx");
            }
            Won(g, "after the fourth");
        });
        Case("HB6 Turtle: the Snapjaw alive at the start of the run player's turn 6 wins", () =>
        {
            var g = Bolan(5, "turtle");
            while (g.State != State.COMPLETE && g.Turn < 11) End(g);
            Check(g.Turn == 11, "the game ended on turn " + g.Turn + " (run player turn " + (g.Turn + 1) / 2 + ")");
            Won(g, "run player turn 6");
        });
        Case("HB6 Turtle: both predators dead earlier wins", () =>
        {
            var g = Bolan(5, "turtle");
            ToBolanTurn(g, 2);
            End(g);
            Kill(g, g.Player2.BoardZone.First(m => m.Card.Id == "EX1_534t"));
            Check(g.State != State.COMPLETE, "ended with the Anaconda still to come");
            ToBolanTurn(g, 3);
            End(g);
            Kill(g, g.Player2.BoardZone.First(m => m.Card.Id == "UNG_086"));
            Won(g, "both predators dead");
            Check(g.Turn == 7, "turn " + g.Turn);
        });
        Case("HB6 Turtle: the Snapjaw dead loses", () =>
        {
            var g = Bolan(5, "turtle");
            ToBolanTurn(g, 1);
            End(g);
            Kill(g, g.Player1.BoardZone.First(m => m.Card.Id == "CS2_119"));
            Check(g.State == State.COMPLETE && g.Player1.PlayState == PlayState.LOST && !DungeonRunSetup.Harvest(g).NoLoss, "after the Snapjaw's death: " + g.State + " " + g.Player1.PlayState);
        });
        Case("HB7 Bolan takes no damage and no Fatigue and never draws", () =>
        {
            var g = Bolan(5, "plants");
            PlayFrom(g, InHand(g.Player1, "CS2_062"));
            Check(g.Player2.Hero.Damage == 0 && g.Player2.Hero.IsImmune && g.Player1.Hero.Damage == 3, "Bolan took " + g.Player2.Hero.Damage);
            for (int i = 0; i < 6; i++) End(g);
            Check(g.Player2.Hero.Fatigue == 0 && g.Player2.Hero.Damage == 0 && g.Player2.HandZone.Count == 0 && g.Player2.DeckZone.Count == 0, "fatigue " + g.Player2.Hero.Fatigue + ", hand " + g.Player2.HandZone.Count);
        });
        Case("HB8 two quests active: the first completion ends the game, once", () =>
        {
            var g = Bolan(5, "gnoll", "bear");
            ToBolanTurn(g, 1);
            var given = EncounterRules.ActiveQuests(g).Single().Key;
            EncounterRules.GiveQuest(g, 1 - given);
            Check(EncounterRules.ActiveQuests(g).Count == 2, "two active");
            Check(g.Player2.BoardZone.Any(m => m.Card.Id == "CS2_125") && g.Player2.BoardZone.Count(m => m.Card.Id == "NEW1_040t") == 2, "both quests' first summons");
            ToBolanTurn(g, 2);
            End(g);
            Kill(g, g.Player2.BoardZone.First(m => m.Card.Id == "NEW1_040"));
            Won(g, "Hogger dead");
            int changes = g.Player1.PlayState == PlayState.WON ? 1 : 0;
            Kill(g, g.Player2.BoardZone.First(m => m.Card.Id == "CS2_125"));
            Check(changes == 1 && g.Player1.PlayState == PlayState.WON && g.Player2.PlayState == PlayState.LOST, "a second end");
        });
        Case("HB10 O6 revised: Megafin with no room on Bolan's board waits while it is full, lands on his next turn with a free space, and the quest is won", () =>
        {
            var g = Bolan(5, "murloc");
            ToBolanTurn(g, 5, MakeRoom);
            End(g);
            while (!g.Player2.BoardZone.IsFull) BossMinion(g);
            var mark = EncounterRules.ActiveQuests(g).Single().Value;
            ToBolanTurn(g, 6);
            Check(g.State != State.COMPLETE && !g.Player2.BoardZone.Any(m => m.Card.Id == "UNG_942t") && mark[EncounterRules.QuestBossPending] != 0,
                "Bolan's turn 6 on a full board: pending " + mark[EncounterRules.QuestBossPending] + ", board " + string.Join(",", g.Player2.BoardZone.Select(m => m.Card.Id)));
            End(g);
            ToBolanTurn(g, 7);
            Check(g.State != State.COMPLETE && !g.Player2.BoardZone.Any(m => m.Card.Id == "UNG_942t") && mark[EncounterRules.QuestBossPending] != 0, "Megafin landed on a full board");
            End(g);
            Kill(g, g.Player2.BoardZone.First(m => m.Card.Id == Yeti));
            Check(g.State != State.COMPLETE, "the game ended with Megafin still waiting");
            ToBolanTurn(g, 8);
            var megafin = g.Player2.BoardZone.FirstOrDefault(m => m.Card.Id == "UNG_942t");
            Check(megafin != null && megafin[EncounterRules.QuestOf] != 0 && mark[EncounterRules.QuestBossPending] == 0, "Megafin did not land on Bolan's turn 8 with a free space");
            End(g);
            Check(g.State != State.COMPLETE, "the game ended before the kill");
            PlayFrom(g, InHand(g.Player1, "EX1_279"), megafin);
            Won(g, "Megafin killed after it waited");
        });
        Case("HB10 O6 revised: Plants does not complete while the fourth Voraxx waits for room", () =>
        {
            var g = Bolan(5, "plants");
            for (int k = 1; k <= 3; k++)
            {
                ToBolanTurn(g, k);
                End(g);
                foreach (var m in g.Player2.BoardZone.Where(m => m.Card.Id == "UNG_843").ToArray()) Kill(g, m);
            }
            while (!g.Player2.BoardZone.IsFull) BossMinion(g);
            ToBolanTurn(g, 4);
            End(g);
            Check(g.State != State.COMPLETE && !g.Player2.BoardZone.Any(m => m.Card.Id == "UNG_843"), "ended with the fourth Voraxx waiting");
            Kill(g, g.Player2.BoardZone.First(m => m.Card.Id == Yeti));
            Check(g.State != State.COMPLETE, "ended after a Yeti's death with the fourth Voraxx waiting");
            ToBolanTurn(g, 5);
            End(g);
            var voraxx = g.Player2.BoardZone.Where(m => m.Card.Id == "UNG_843").ToArray();
            Check(voraxx.Length == 1 && g.State != State.COMPLETE, "the fourth Voraxx: " + voraxx.Length);
            Kill(g, voraxx[0]);
            Won(g, "the fourth Voraxx dead");
        });
        Case("HB10 O6 revised: a waiting Bolan-side summon lands before the turn's own steps (the bears: Grizzly waits, the War Bear follows)", () =>
        {
            var g = Bolan(5, "bear");
            while (!g.Player2.BoardZone.IsFull) BossMinion(g);
            ToBolanTurn(g, 1);
            var mark = EncounterRules.ActiveQuests(g).Single().Value;
            Check(!g.Player2.BoardZone.Any(m => m.Card.Id == "CS2_125") && mark[EncounterRules.QuestBossPending] != 0, "the Grizzly landed on a full board");
            ToBolanTurn(g, 2);
            Check(!g.Player2.BoardZone.Any(m => m.Card.Id == "CS2_125") && mark[EncounterRules.QuestBossPending] != 0, "the Grizzly landed on a full board on turn 2");
            End(g);
            foreach (var y in g.Player2.BoardZone.Where(m => m.Card.Id == Yeti).Take(2).ToArray()) Kill(g, y);
            ToBolanTurn(g, 3);
            var order = g.Player2.BoardZone.Where(m => m[EncounterRules.QuestOf] != 0).OrderBy(m => m.Id).Select(m => m.Card.Id).ToList();
            Check(order.SequenceEqual(new[] { "CS2_125", "TRL_550" }) && mark[EncounterRules.QuestBossPending] == 0, "Bolan's turn 3: " + string.Join(",", order));
            End(g);
            foreach (var m in g.Player2.BoardZone.Where(m => m[EncounterRules.QuestOf] != 0).ToArray()) Kill(g, m);
            Won(g, "both bears dead");
        });
        for (int seed = 1; seed <= 2; seed++)
        {
            int s = seed;
            Case("HB9 the fair AI plays a whole Bolan game without a fault, seed " + s, () =>
            {
                var g = Bolan(s);
                var budget = new Budget(6000, 2000, 300, 6, 3, 100, 8, turnSearchSeconds: 6, turnWallSeconds: 8);
                var profile = NpcCatalog.All[0].WithBudget(budget);
                var pilot = new GoldenPilot(profile);
                int index = 0, decisions = 0;
                while (g.State != State.COMPLETE && g.Turn <= 40)
                {
                    Check(++decisions <= 800, "no end after 800 decisions");
                    var (task, trace) = BotDriver.Decide(g, g.CurrentPlayer.PlayerId, DeckStyle.Tempo,
                        st => pilot.DecidePilot(st, new GoldenContext(g.Turn, index, unchecked(997 * g.Turn + index * 31), profile)), ref index, pilot.Options);
                    Check(trace?.Kind != "fallback", "the search fell back: " + trace?.FallbackReason);
                    Check(g.Process(task), "the engine refused " + task);
                }
                Check(g.Player2.Hero.Damage == 0, "Bolan took damage");
                Console.WriteLine("  HB9 seed " + s + ": " + g.State + " at turn " + g.Turn + ", run player " + g.Player1.PlayState + ", quest " + string.Join(",", EncounterRules.ActiveQuests(g).Select(q => q.Value.Card.Id)));
            });
        }
        if (Failures.Count != 0)
            throw new Exception($"Heist Bolan: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Heist Bolan: A Quest! by rule, the five quests' summons, completions, the escort, Immune with no draws, concurrent quests, the fair AI");
    }

    // ------------------------------------------------------------------ heist-wisdomball (Task 7b)

    // A run fight holding DALA_740 Wondrous Wisdomball at run round `round` (50: every roll hits), at the run player's first
    // turn; only the pairs `pairs` may roll (DungeonRunContent.WisdomPairFilter, reset by WCase). `bossMana` is the boss's
    // start bonus; `pool` the run's treasure pool.
    private static Game Wise(int round = 50, int seed = 7, int bossMana = 0, IEnumerable<string> pool = null)
    {
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList(),
            BossHero = Cards.FromId("LOOTA_BOSS_35h"), BossHeroPowerId = "CS2_102", BossHealth = 30, BossDeck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList(),
            EncounterId = "proof", EncounterDeck = true, PlayerTreasures = new List<string> { "DALA_740" }, Round = round, BossStartManaBonus = bossMana,
            RunContext = pool == null ? null : new RunContext(0, null, pool, null, null, null),
        };
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        if (g.Player1.Choice != null) g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        if (g.Player2.Choice != null) g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        if (g.Step != Step.MAIN_ACTION) g.MainBegin();
        Check(g.CurrentPlayer == g.Player1 && g.Player1.AppliedEnchantments.Any(e => e.Card.Id == "DALA_740e"), "fixture: the run player's turn with the Wisdomball enchantment");
        return g;
    }

    // A case in which only `pairs` may roll.
    private static void WCase(string name, int[] pairs, Action body) => Case(name, () =>
    {
        DungeonRunContent.WisdomPairFilter = pair => pairs.Contains(pair);
        try { body(); }
        finally { DungeonRunContent.WisdomPairFilter = null; }
    });

    private static bool Fired(Game g) => g.Player1[EncounterRules.WisdomTurn] == g.Turn + 1;

    // Ends turns until the run player's next turn has started.
    private static void ToMyTurn(Game g)
    {
        End(g);
        if (g.State != State.COMPLETE && g.CurrentPlayer == g.Player2) End(g);
    }

    private static Minion BossMinion(Game g, string id = Yeti)
    {
        var m = (Minion)Entity.FromCard(g.Player2, Cards.FromId(id));
        Generic.SummonBlock.Invoke(g, m, -1, g.Player2.Hero);
        return m;
    }

    private static void EmptyDeck(Controller c)
    {
        foreach (var p in c.DeckZone.ToArray()) c.SetasideZone.Add(c.DeckZone.Remove(p));
    }

    [GroupProof("heist-wisdomball")]
    internal static void RunHeistWisdomball()
    {
        Failures.Clear();
        Case("WB1 the chance is 2% x the run round (round 1 outside a run), at most 100", () =>
        {
            DungeonRunContent.WisdomPairFilter = _ => false;
            try
            {
                foreach (var (round, want) in new[] { (1, 2), (8, 16), (12, 24), (50, 100), (60, 100) })
                    Check(DungeonRunContent.WisdomChance(Wise(round)) == want, "round " + round + ": " + DungeonRunContent.WisdomChance(Wise(round)));
                Check(DungeonRunContent.WisdomChance(new Game(new GameConfig { RandomSeed = 1, FormatType = FormatType.FT_WILD })) == 2, "outside a run");
            }
            finally { DungeonRunContent.WisdomPairFilter = null; }
        });
        WCase("WB2 the rolls use the game RNG: round 12 hits about 24 of 100 draws (one per game), the same seeds give the same hits", new[] { 7 }, () =>
        {
            string Hits()
            {
                var bits = new System.Text.StringBuilder();
                for (int seed = 1; seed <= 100; seed++)
                {
                    var g = Wise(12, seed);
                    Generic.Draw(g.Player1);
                    bits.Append(Fired(g) ? '1' : '0');
                }
                return bits.ToString();
            }
            string a = Hits(), b = Hits();
            int n = a.Count(ch => ch == '1');
            Check(n >= 10 && n <= 40, "hits " + n);
            Check(a == b, "the same seeds hit differently");
        });
        WCase("WB3 at most one effect a turn: the extra draw at the turn's start stops the copies and a second extra draw that turn; the next turn rolls again", new[] { 3, 6 }, () =>
        {
            var g = Wise();
            Check(Fired(g), "turn 1: no effect");
            int hand = g.Player1.HandZone.Count;
            Generic.Draw(g.Player1);
            Check(g.Player1.HandZone.Count == hand + 1, "turn 1: a draw gave " + (g.Player1.HandZone.Count - hand));
            hand = g.Player1.HandZone.Count;
            ToMyTurn(g);
            Check(Fired(g) && g.Player1.HandZone.Count == hand + 2, "turn 3: the draw and one extra card, got " + (g.Player1.HandZone.Count - hand));
        });
        WCase("WB4 pair 1: the opponent's extra starting Mana is matched", new[] { 1 }, () =>
        {
            var g = Wise(bossMana: 2);
            Check(g.Player1.BaseMana == 3, "Mana " + g.Player1.BaseMana);
            DungeonRunContent.WisdomPairFilter = _ => false;
            var h = Wise(bossMana: 2);
            Check(h.Player1.BaseMana == 1, "control: Mana " + h.Player1.BaseMana);
        });
        WCase("WB5 pair 3: the turn's start draws an extra card", new[] { 3 }, () =>
        {
            var g = Wise();
            DungeonRunContent.WisdomPairFilter = _ => false;
            var h = Wise();
            Check(g.Player1.HandZone.Count == h.Player1.HandZone.Count + 1, "hand " + g.Player1.HandZone.Count + " vs " + h.Player1.HandZone.Count);
        });
        WCase("WB6 pair 4: the turn's draw costs the Mana Crystals", new[] { 4 }, () =>
        {
            var g = Wise();
            ToMyTurn(g);
            var drawn = g.Player1.HandZone.Last();
            Check(Fired(g) && drawn.Cost == g.Player1.BaseMana && g.Player1.BaseMana == 2, "drawn " + drawn.Card.Id + " costs " + drawn.Cost + ", Mana " + g.Player1.BaseMana);
        });
        WCase("WB7 pair 5: with at most two cards in hand the turn's start adds three random minions (DALA_740ts3)", new[] { 5 }, () =>
        {
            var g = Wise();
            End(g);
            foreach (var p in g.Player1.HandZone.ToArray()) g.Player1.SetasideZone.Add(g.Player1.HandZone.Remove(p));
            End(g);
            var added = g.Player1.HandZone.Where(p => p.Card.Id != Yeti).ToList();
            Check(Fired(g) && added.Count == 3 && added.All(p => p.Card.Type == CardType.MINION), "added " + string.Join(",", added.Select(p => p.Card.Id)));
        });
        WCase("WB8 pair 6: a drawn minion (here in the opponent's turn) gets 2-4 extra copies in hand (DALA_740ts)", new[] { 6 }, () =>
        {
            var g = Wise();
            End(g);
            foreach (var p in g.Player1.HandZone.ToArray()) g.Player1.SetasideZone.Add(g.Player1.HandZone.Remove(p));
            Generic.Draw(g.Player1);
            int n = g.Player1.HandZone.Count;
            Check(Fired(g) && n >= 3 && n <= 5 && g.Player1.HandZone.All(p => p.Card.Id == Yeti), "hand " + n);
        });
        WCase("WB9 pair 7: a drawn minion (here in the opponent's turn) costs the Mana Crystals", new[] { 7 }, () =>
        {
            var g = Wise();
            End(g);
            var drawn = Generic.Draw(g.Player1);
            Check(Fired(g) && drawn != null && drawn.Cost == g.Player1.BaseMana, "cost " + drawn?.Cost);
        });
        WCase("WB10 pair 8: a played minion becomes a random Legendary minion (DALA_740ts4)", new[] { 8 }, () =>
        {
            var g = Wise();
            PlayFrom(g, InHand(g.Player1, Wisp));
            var m = g.Player1.BoardZone.Single();
            Check(Fired(g) && m.Card.Rarity == Rarity.LEGENDARY && m.Card.Type == CardType.MINION, "board " + m.Card.Id);
        });
        WCase("WB11 pair 9: a cast spell is cast again on a random target", new[] { 9 }, () =>
        {
            var g = Wise();
            PlayFrom(g, InHand(g.Player1, "CS2_008"), g.Player2.Hero);
            int damage = g.Player1.Hero.Damage + g.Player2.Hero.Damage;
            Check(Fired(g) && damage == 2 && g.Player2.Hero.Damage >= 1, "damage " + g.Player1.Hero.Damage + "/" + g.Player2.Hero.Damage);
        });
        WCase("WB12 pair 10: a cast spell is cast again on the same target", new[] { 10 }, () =>
        {
            var g = Wise();
            PlayFrom(g, InHand(g.Player1, "CS2_008"), g.Player2.Hero);
            Check(Fired(g) && g.Player2.Hero.Damage == 2 && g.Player1.Hero.Damage == 0, "damage " + g.Player2.Hero.Damage);
        });
        WCase("WB13 pair 11: a played Treasure shuffles three random Treasures of the run's pool into the deck", new[] { 11 }, () =>
        {
            var g = Wise(pool: new[] { Wisp });
            int deck = g.Player1.DeckZone.Count;
            PlayFrom(g, InHand(g.Player1, Wisp));
            Check(Fired(g) && g.Player1.DeckZone.Count == deck + 3 && g.Player1.DeckZone.Count(p => p.Card.Id == Wisp) == 3, "deck " + g.Player1.DeckZone.Count);
            var h = Wise();
            deck = h.Player1.DeckZone.Count;
            PlayFrom(h, InHand(h.Player1, Wisp));
            Check(!Fired(h) && h.Player1.DeckZone.Count == deck, "no run pool: a card is no Treasure");
        });
        WCase("WB14 pair 12: a friendly minion that dies is shuffled into the deck", new[] { 12 }, () =>
        {
            var g = Wise();
            PlayFrom(g, InHand(g.Player1, Wisp));
            int deck = g.Player1.DeckZone.Count;
            g.Player1.BoardZone.Single().Destroy();
            g.DeathProcessingAndAuraUpdate();
            Check(Fired(g) && g.Player1.DeckZone.Count == deck + 1 && g.Player1.DeckZone.Count(p => p.Card.Id == Wisp) == 1, "deck " + g.Player1.DeckZone.Count);
        });
        WCase("WB15 pair 13: an enemy summon gives three random Taunt minions (DALA_740ts5)", new[] { 13 }, () =>
        {
            var g = Wise();
            End(g);
            BossMinion(g);
            Check(Fired(g) && g.Player1.BoardZone.Count == 3 && g.Player1.BoardZone.All(m => m.HasTaunt), "board " + string.Join(",", g.Player1.BoardZone.Select(m => m.Card.Id)));
        });
        WCase("WB16 pair 16: the second enemy summon of a turn destroys every minion", new[] { 16 }, () =>
        {
            var g = Wise();
            PlayFrom(g, InHand(g.Player1, Wisp));
            End(g);
            BossMinion(g);
            Check(!Fired(g) && g.Player2.BoardZone.Count == 1, "the first summon fired");
            BossMinion(g);
            g.DeathProcessingAndAuraUpdate();
            Check(Fired(g) && g.Player1.BoardZone.Count == 0 && g.Player2.BoardZone.Count == 0, "boards " + g.Player1.BoardZone.Count + "/" + g.Player2.BoardZone.Count);
        });
        WCase("WB17 pair 14: an enemy minion attacking the hero gives three random Taunt minions", new[] { 14 }, () =>
        {
            var g = Wise();
            End(g);
            var m = BossMinion(g, Wisp);
            Ready(m);
            Check(g.Process(MinionAttackTask.Any(g.Player2, m, g.Player1.Hero)), "attack accepted");
            Check(Fired(g) && g.Player1.BoardZone.Count == 3 && g.Player1.BoardZone.All(x => x.HasTaunt), "board " + g.Player1.BoardZone.Count);
        });
        WCase("WB18 pair 15: the second enemy attack on the hero in a turn Freezes every enemy minion", new[] { 15 }, () =>
        {
            var g = Wise();
            End(g);
            var a = BossMinion(g, Wisp);
            var b = BossMinion(g, Wisp);
            var c = BossMinion(g, Wisp);
            Ready(a); Ready(b);
            Check(g.Process(MinionAttackTask.Any(g.Player2, a, g.Player1.Hero)), "first attack accepted");
            Check(!Fired(g) && !c.IsFrozen, "the first attack fired");
            Check(g.Process(MinionAttackTask.Any(g.Player2, b, g.Player1.Hero)), "second attack accepted");
            Check(Fired(g) && g.Player2.BoardZone.All(x => x.IsFrozen), "frozen " + g.Player2.BoardZone.Count(x => x.IsFrozen));
        });
        WCase("WB19 pair 17: the end of the owner's turn gives it an extra turn", new[] { 17 }, () =>
        {
            var g = Wise();
            int turn = g.Turn;
            End(g);
            Check(g.CurrentPlayer == g.Player1 && g.Turn == turn + 1, "turn " + g.Turn + ", current " + g.CurrentPlayer.Name);
            DungeonRunContent.WisdomPairFilter = _ => false;
            End(g);
            Check(g.CurrentPlayer == g.Player2 && g.Turn == turn + 2, "after the extra turn the opponent's turn: current " + g.CurrentPlayer.Name);
        });
        WCase("WB20 pair 18: damage taken by the hero is restored", new[] { 18 }, () =>
        {
            var g = Wise();
            g.Player1.Hero.TakeDamage(g.Player2.Hero, 3);
            Check(Fired(g) && g.Player1.Hero.Damage == 0, "damage " + g.Player1.Hero.Damage);
        });
        WCase("WB21 pair 19: Fatigue damage refills the deck with ten random cards", new[] { 19 }, () =>
        {
            var g = Wise();
            EmptyDeck(g.Player1);
            Generic.Draw(g.Player1);
            Check(Fired(g) && g.Player1.Hero.Fatigue == 1 && g.Player1.DeckZone.Count == 10, "deck " + g.Player1.DeckZone.Count + ", Fatigue " + g.Player1.Hero.Fatigue);
        });
        WCase("WB22 pair 20: Fatigue damage resets the Fatigue: the next Fatigue deals 1", new[] { 20 }, () =>
        {
            var g = Wise();
            EmptyDeck(g.Player1);
            g.Player1.Hero.Fatigue = 4;
            Generic.Draw(g.Player1);
            Check(Fired(g) && g.Player1.Hero.Fatigue == 0 && g.Player1.Hero.Damage == 5, "Fatigue " + g.Player1.Hero.Fatigue + ", damage " + g.Player1.Hero.Damage);
            ToMyTurn(g);
            Check(g.Player1.Hero.Damage == 6, "the next Fatigue dealt " + (g.Player1.Hero.Damage - 5));
        });
        WCase("WB23 pair 21: lethal damage makes the hero Immune (DALA_740e2) until the end of the opponent's turn", new[] { 21 }, () =>
        {
            var g = Wise();
            g.Player1.Hero.Damage = g.Player1.Hero.BaseHealth - 2;
            g.Player1.Hero.TakeDamage(g.Player2.Hero, 5);
            Check(Fired(g) && g.Player1.Hero.Health == 2 && g.Player1.Hero.IsImmune && g.State != State.COMPLETE, "Health " + g.Player1.Hero.Health + ", Immune " + g.Player1.Hero.IsImmune);
            End(g);
            Check(g.Player1.Hero.IsImmune, "Immune lost at the end of its own turn");
            End(g);
            Check(!g.Player1.Hero.IsImmune && g.Player1.Hero.AppliedEnchantments.All(e => e.Card.Id != "DALA_740e2"), "still Immune on its next turn");
        });
        WCase("WB24 a filtered or missed roll does nothing: no pair may roll, nothing fires all game long", new int[0], () =>
        {
            var g = Wise();
            for (int i = 0; i < 6 && g.State != State.COMPLETE; i++)
            {
                Check(!Fired(g), "turn " + g.Turn + " fired");
                End(g);
            }
        });
        if (Failures.Count != 0)
            throw new Exception($"Heist Wisdomball: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Heist Wisdomball: the chance by round on the game RNG, one effect a turn, pairs 1 and 3-21");
    }
}
