using System.Text.Json;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

// The retail Rumble Run's boss cards (plan docs/superpowers/plans/2026-12-05-rumble-run-retail.md, Task 3, research E1): the
// cards trl-v1.json's championDecks put in boss decks although the combined mode's admission table keeps them from a boss
// (its admissionLifts, scope boss). Group "rumble-boss-cards":
// RR-B1 each of the 29 lifted teammates, played by the boss in a run fight with its champion's shrine armed and then dormant,
//       resolves its client text for the boss's side without a fault (side-sensitive ones checked by value), and the boss's
//       fair view never holds the run player's hidden cards;
// RR-B2 Weaponized Zombie (TRLA_148) in the boss's deck: its Start of Game draw happens for the boss; its Deathrattle buffs a
//       boss minion, never the dormant shrine;
// RR-B3 Prince Keleseth (ICC_851, a Battlecry in the client's text): the boss's deck minions get +1/+1 only when the boss's deck
//       has no 2-Cost card; the run player's deck is untouched;
// RR-B4 Gral, the Shark (TRL_409): eats a minion of the boss's own deck (the client text: "in your deck") and gives it back to
//       the boss's hand when it dies; the boss's own-deck ledger (OwnDeckLedger) samples the boss's deck size from its decklist,
//       the eaten card an unnamed exit held as Gral's stored card (the fair view keeps an own stored payload private);
// RR-B5 Secret Plan (BOT_402) in Zul'jin's high deck: the row's bossGeneratedSecrets turns the boss's generated Secrets on, and
//       the boss Discovers a Hunter Secret.
// Group "rumble-retail" (Task 5, research E4): a retail Rumble Run fight's plan as RetailRun.BuildPlan sets it (the run's shrine,
// its copies and upgrades, the boss's tiered shrine, no Coin, the boss's Mana bonus):
// RR-S1 both shrines are on the board after the mulligans, none before them (the engine's timing; retail shows them during the
//       mulligan: plan Open O2, a known deviation, provisional);
// RR-S2 the boss's shrine destroyed goes dormant and returns after 3 of the boss's turns;
// RR-S3 Pact with the Loa (TRLA_805) makes the run player's shrine return after 2 of its turns;
// RR-S4 Everlasting Devotion (TRLA_804) starts the run player with two shrines;
// RR-S5 the boss's first turn has 2 Mana in round 7 (bonus 1) and 3 in round 8 (bonus 2); nobody holds The Coin.
internal static class RumbleRetailProof
{
    private const string Yeti = "CS2_182", Wisp = "CS2_231", Croc = "CS2_120", Missiles = "EX1_277", Drake = "EX1_284";
    // A card only the run player holds (hand and deck): the boss's fair view must never name it.
    private const string Marker = "EX1_062";
    private static readonly List<string> Failures = new();

    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, message);

    /// <summary>Each lifted teammate and the shrine of the champion list that holds it (trl-v1.json championDecks; med or high).</summary>
    internal static readonly (string Id, string Shrine)[] Teammates =
    {
        ("TRLA_122", "TRLA_115"), ("TRLA_123", "TRLA_112"), ("TRLA_125", "TRLA_112"), ("TRLA_131", "TRLA_129"), ("TRLA_132", "TRLA_129"),
        ("TRLA_133", "TRLA_129"), ("TRLA_134", "TRLA_108"), ("TRLA_142", "TRLA_105"), ("TRLA_143", "TRLA_137"), ("TRLA_144", "TRLA_105"),
        ("TRLA_149", "TRLA_114"), ("TRLA_150", "TRLA_147"), ("TRLA_157", "TRLA_154"), ("TRLA_159", "TRLA_109"), ("TRLA_165", "TRLA_162"),
        ("TRLA_166", "TRLA_110"), ("TRLA_167", "TRLA_110"), ("TRLA_169", "TRLA_162"), ("TRLA_173", "TRLA_170"), ("TRLA_174", "TRLA_104"),
        ("TRLA_175", "TRLA_104"), ("TRLA_176", "TRLA_170"), ("TRLA_177", "TRLA_104"), ("TRLA_181", "TRLA_178"), ("TRLA_182", "TRLA_179"),
        ("TRLA_183", "TRLA_179"), ("TRLA_189", "TRLA_187"), ("TRLA_192", "TRLA_187"), ("TRLA_193", "TRLA_186"),
    };

    [GroupProof("rumble-boss-cards")]
    internal static void Run()
    {
        Failures.Clear();
        Check(Teammates.Length == 29 && Teammates.Select(t => t.Id).Distinct().Count() == 29, "29 distinct lifted teammates");
        foreach (var (id, shrine) in Teammates)
            foreach (bool dormant in new[] { false, true })
                Case("RR-B1 " + id + " " + Cards.FromId(id).Name + " for the boss, its shrine " + shrine + (dormant ? " dormant" : " armed"),
                    () => Teammate(id, shrine, dormant));
        Case("RR-B2 Weaponized Zombie in the boss's deck is drawn for the boss at the start of the game, and its Deathrattle buffs a boss minion, never the dormant shrine", WeaponizedZombie);
        Case("RR-B3 Prince Keleseth played by the boss buffs the boss's deck minions only when its deck has no 2-Cost card", Keleseth);
        Case("RR-B4 Gral eats a minion of the boss's own deck, gives it back to the boss's hand when it dies, and the boss's own-deck ledger stays the deck's size and decklist", Gral);
        Case("RR-B5 Secret Plan in Zul'jin's high deck Discovers a Hunter Secret for the boss (the row's bossGeneratedSecrets)", SecretPlan);
        if (Failures.Count != 0)
            throw new Exception($"Rumble Run boss cards: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Rumble Run boss cards: the 29 teammates, Weaponized Zombie, Prince Keleseth, Gral and Secret Plan on the boss's side");
    }

    [GroupProof("rumble-retail")]
    internal static void RunRetail()
    {
        Failures.Clear();
        Case("RR-S1 a retail Rumble Run fight has both shrines on the board after the mulligans and none before (Open O2)", BothShrines);
        Case("RR-S2 the boss's shrine destroyed goes dormant and returns after 3 of the boss's turns", () => Revive(upgrades: null, playerSide: false, turns: 3));
        Case("RR-S3 Pact with the Loa (TRLA_805): the run player's destroyed shrine returns after 2 of its turns", () => Revive(new[] { DungeonRunShrines.PactWithTheLoa }, playerSide: true, turns: 2));
        Case("RR-S3b without an upgrade the run player's destroyed shrine returns after 3 of its turns", () => Revive(null, playerSide: true, turns: 3));
        Case("RR-S4 Everlasting Devotion (TRLA_804): the run player starts with two shrines", TwoShrines);
        Case("RR-S5 the boss's first turn has 2 Mana in round 7 and 3 in round 8; nobody holds The Coin", BossMana);
        if (Failures.Count != 0)
            throw new Exception($"Rumble Run retail fights: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Rumble Run retail fights: both shrines after the mulligans, dormant shrines return, TRLA_804 / TRLA_805, the boss's Mana in rounds 7-8, no Coin");
    }

    // A retail Rumble Run fight up to the mulligans: Rikkar (Mage, TRLA_128 Jan'alai's Flame) against Voone with Akali's Horn
    // (TRLA_171), the fields RetailRun.BuildPlan sets. Returns the game after StartGame and ApplyAfterStart (the mulligans open).
    private static (Game Game, RunMatchPlan Plan) RetailFight(IList<string> upgrades = null, int manaBonus = 0, int seed = 11)
    {
        const string playerShrine = "TRLA_128", bossShrine = "TRLA_171";
        var (encounter, hero, power) = Champion(CardClass.WARRIOR);
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("TRLA_209h_Mage"), PlayerHeroPowerId = "CS2_034", PlayerHeroHealth = 20,
            PlayerDeck = Enumerable.Repeat(Yeti, 10).Select(Cards.FromId).ToList(),
            BossHero = Cards.FromId(hero), BossHeroPowerId = power, BossHealth = 70, BossDeck = Mixed().Select(Cards.FromId).ToList(),
            BossStartManaBonus = manaBonus, EncounterId = encounter, EncounterDeck = true, BossShrine = bossShrine,
            PlayerShrine = playerShrine, PlayerShrineUpgrades = new List<string>(upgrades ?? new string[0]),
            PlayerShrineCopies = DungeonRunShrines.Copies(upgrades),
            ExcludedGenerated = DungeonRunAdmission.GeneratedRejects(true), ExcludedGeneratedBoss = DungeonRunAdmission.GeneratedRejectsBoss(true),
            PlayerGeneratedSecrets = true, NoCoin = true,
        };
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = true, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        return (g, plan);
    }

    private static void Mulligans(Game g)
    {
        g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
    }

    private static bool NoCoin(Game g) =>
        new[] { g.Player1, g.Player2 }.All(c => c.HandZone.All(p => p.Card.Id != "GAME_005") && c.DeckZone.All(p => p.Card.Id != "GAME_005"));

    private static void BothShrines()
    {
        var (g, _) = RetailFight();
        Check(ShrineRules.Of(g.Player1).Count == 0 && ShrineRules.Of(g.Player2).Count == 0, "no shrine on a board during the mulligan (Open O2: the engine's timing)");
        Mulligans(g);
        Check(g.CurrentPlayer == g.Player1, "the run player goes first");
        Check(ShrineRules.Of(g.Player1).Count == 1 && ShrineRules.IsAwake(ShrineRules.Of(g.Player1)[0]) && ShrineRules.Of(g.Player1)[0].Card.Id == "TRLA_128",
            "the run player's shrine TRLA_128 is on its board, awake (" + string.Join(",", g.Player1.BoardZone.Select(m => m.Card.Id + (m.IsDormant ? "/dormant" : ""))) + ")");
        Check(ShrineRules.Of(g.Player2).Count == 1 && ShrineRules.IsAwake(ShrineRules.Of(g.Player2)[0]) && ShrineRules.Of(g.Player2)[0].Card.Id == "TRLA_171",
            "the boss's shrine TRLA_171 is on its board, awake (" + string.Join(",", g.Player2.BoardZone.Select(m => m.Card.Id + (m.IsDormant ? "/dormant" : ""))) + ")");
        Check(NoCoin(g), "nobody holds The Coin");
    }

    // Destroys one side's shrine on the run player's first turn and counts that side's turns until it is awake again.
    private static void Revive(IList<string> upgrades, bool playerSide, int turns)
    {
        var (g, _) = RetailFight(upgrades);
        Mulligans(g);
        var side = playerSide ? g.Player1 : g.Player2;
        Check(ShrineRules.ReviveTurns(side) == turns, "revive turns " + ShrineRules.ReviveTurns(side) + ", expected " + turns);
        Kill(g, Shrine(side));
        var form = ShrineRules.Of(side).SingleOrDefault();
        Check(form != null && ShrineRules.IsDormantForm(form) && ShrineRules.TurnsLeft(form) == turns, "the destroyed shrine is dormant with " + turns + " turns left (" + ShrineRules.TurnsLeft(form) + ")");
        int own = 0;
        for (int i = 0; i < 2 * turns + 4 && !(ShrineRules.Of(side).Count == 1 && ShrineRules.IsAwake(ShrineRules.Of(side)[0])); i++)
        {
            End(g);
            if (g.CurrentPlayer == side) own++;
        }
        Check(ShrineRules.Of(side).Count == 1 && ShrineRules.IsAwake(ShrineRules.Of(side)[0]) && own == turns,
            "the shrine is awake again at the start of its owner's turn " + turns + " after its death (" + own + " owner turns)");
    }

    private static void TwoShrines()
    {
        var (g, plan) = RetailFight(new[] { DungeonRunShrines.EverlastingDevotion });
        Check(plan.PlayerShrineCopies == 2, "the plan has two shrine copies");
        Mulligans(g);
        Check(ShrineRules.Of(g.Player1).Count == 2 && ShrineRules.Of(g.Player1).All(ShrineRules.IsAwake), "the run player starts with two awake shrines");
        Check(ShrineRules.Of(g.Player2).Count == 1, "the boss starts with one shrine");
    }

    private static void BossMana()
    {
        foreach (var (bonus, mana) in new[] { (0, 1), (1, 2), (2, 3) })
        {
            var (g, _) = RetailFight(manaBonus: bonus);
            Mulligans(g);
            Check(NoCoin(g), "nobody holds The Coin (bonus " + bonus + ")");
            End(g);
            Check(g.CurrentPlayer == g.Player2 && g.Player2.RemainingMana == mana, "the boss's first turn has " + g.Player2.RemainingMana + " Mana with bonus " + bonus + ", expected " + mana);
        }
    }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.Message}" + (e is ArgumentException || e is NullReferenceException || e is InvalidOperationException || e is InvalidCastException ? " at " + e.StackTrace?.Trim().Split('\n').Take(3).Aggregate((a, b) => a + " / " + b.Trim()) : "")); }
    }

    // ------------------------------------------------------------------ fixture

    // A run fight through the run setup with the retail plan's generation lists: the run player (player 1, Mage, the marker in
    // hand and deck) and a boss (player 2) with board shrine `shrine`; both shrines land after the mulligans. `bossActs` passes
    // the first turn so the boss acts.
    private static Game Fight(string shrine, IEnumerable<string> bossDeck = null, bool bossActs = true, int seed = 7, bool generatedSecrets = false)
    {
        var (encounter, hero, power) = Champion(Cards.FromId(shrine).Class);
        var playerDeck = Enumerable.Repeat(Yeti, 29).Append(Marker).Select(Cards.FromId).ToList();
        var deck = (bossDeck ?? Mixed()).Select(Cards.FromId).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = playerDeck, PlayerHeroHealth = 40,
            BossHero = Cards.FromId(hero), BossHeroPowerId = power, BossHealth = 60, BossDeck = deck,
            EncounterId = encounter, EncounterDeck = true, BossShrine = shrine, BossGeneratedSecrets = generatedSecrets,
            ExcludedGenerated = DungeonRunAdmission.GeneratedRejects(true),
            ExcludedGeneratedBoss = DungeonRunAdmission.GeneratedRejectsBoss(true),
            PlayerGeneratedSecrets = true, NoCoin = true,
        };
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        Check(g.CurrentPlayer == g.Player1, "fixture: the run player goes first");
        if (shrine != null) Check(ShrineRules.Of(g.Player2).Count == 1 && ShrineRules.IsAwake(ShrineRules.Of(g.Player2)[0]), "fixture: the boss's shrine " + shrine + " is on its board");
        if (!g.Player1.HandZone.Any(p => p.Card.Id == Marker)) InHand(g.Player1, Marker);
        if (bossActs) End(g);
        return g;
    }

    private static readonly Dictionary<CardClass, string> Champions = new()
    {
        [CardClass.WARRIOR] = "trl_200_voone", [CardClass.SHAMAN] = "trl_201_zentimo", [CardClass.ROGUE] = "trl_202_hooktusk",
        [CardClass.PALADIN] = "trl_203_thekal", [CardClass.HUNTER] = "trl_204_zuljin", [CardClass.DRUID] = "trl_205_loti",
        [CardClass.WARLOCK] = "trl_206_jeklik", [CardClass.MAGE] = "trl_207_malacrass", [CardClass.PRIEST] = "trl_208_talanji",
    };

    // The shrine class's champion: its encounter row's hero and Hero Power (data/dungeon-run/encounters-v1.json).
    private static (string Encounter, string Hero, string Power) Champion(CardClass cls)
    {
        string id = Champions[cls];
        using var enc = JsonDocument.Parse(File.ReadAllText("data/dungeon-run/encounters-v1.json"));
        var row = enc.RootElement.GetProperty("encounters").EnumerateArray().First(e => e.GetProperty("id").GetString() == id);
        return (id, row.GetProperty("hero").GetString(), row.GetProperty("power").GetString());
    }

    // A boss deck with Beasts, spells and Dragons, so the teammates that draw or discover one find some.
    private static IEnumerable<string> Mixed() =>
        Enumerable.Repeat(Yeti, 8).Concat(Enumerable.Repeat(Croc, 8)).Concat(Enumerable.Repeat(Missiles, 7)).Concat(Enumerable.Repeat(Drake, 7));

    private static IPlayable InHand(Controller c, string id)
    {
        if (c.HandZone.IsFull) c.SetasideZone.Add(c.HandZone.Remove(c.HandZone[0]));
        var e = Entity.FromCard(c, Cards.FromId(id));
        Generic.AddHandPhase.Invoke(c, e);
        c.Game.DeathProcessingAndAuraUpdate();
        return e;
    }

    private static void Mana(Controller c) { c.BaseMana = 10; c.UsedMana = 0; c.TemporaryMana = 0; c.OverloadLocked = 0; c.OverloadOwed = 0; }

    // Plays a card from the hand of the side to act (no target when it needs none, else the first legal one), then answers any
    // Discover with its first option.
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

    private static Minion Shrine(Controller c) => ShrineRules.Of(c).FirstOrDefault();

    private static void Dormant(Game g, Controller c)
    {
        var shrine = Shrine(c);
        Kill(g, shrine);
        Check(ShrineRules.Of(c).Count == 1 && ShrineRules.IsDormantForm(ShrineRules.Of(c)[0]), "the boss's shrine is dormant");
    }

    private static List<Minion> Minions(Controller c) => c.BoardZone.Where(m => !ShrineRules.IsMarked(m)).ToList();

    // The boss's fair view (as the boss's pilot builds it) holds none of the run player's hidden cards: the marker in the run
    // player's hand and deck is never named.
    private static void NoLeak(Game g)
    {
        var bot = FairBotState.Create(g, g.Player2.PlayerId, 1, DeckStyle.Tempo, new FairOptions { TrackOwnDeck = true });
        var view = bot.FingerprintGame;
        var player = view.Player1.PlayerId == g.Player1.PlayerId ? view.Player1 : view.Player2;
        Check(player.HandZone.All(p => p.Card.Id != Marker) && player.DeckZone.All(p => p.Card.Id != Marker), "the boss's fair view names the run player's hidden marker card");
    }

    // ------------------------------------------------------------------ RR-B1

    private static void Teammate(string id, string shrine, bool dormant)
    {
        var g = Fight(shrine, generatedSecrets: shrine == "TRLA_110");
        var boss = g.Player2;
        var player = g.Player1;
        Check(g.CurrentPlayer == boss, "the boss acts");
        if (dormant) Dormant(g, boss);
        var wisp = Summon(player, Wisp);
        var target = Summon(player, Yeti);
        var friend = Summon(boss, Yeti);
        int playerHand = player.HandZone.Count, bossArmor = boss.Hero.Armor;
        var before = Minions(player).ToDictionary(m => m.Id, m => m.AttackDamage);
        var card = InHand(boss, id);
        int bossHand = boss.HandZone.Count;
        PlayFrom(g, card);
        Check(card.Controller == boss, "the teammate is the boss's");
        if (card is Minion me) Check(me.Zone == boss.BoardZone || me.Zone == boss.GraveyardZone, "the teammate is on the boss's board (or died there)");
        Check(player.HandZone.Count <= playerHand, "nothing reached the run player's hand");
        Check(Minions(player).All(m => !before.ContainsKey(m.Id) || m.AttackDamage <= before[m.Id]), "no run player's minion gained Attack");
        Specific(id, g, (Minion)card, friend, wisp, target, bossHand, bossArmor, dormant);
        // The rest of the boss's turn and a turn of each side: an attack (Overkill, Rush), a spell, the Hero Power.
        if (card is Minion m2 && m2.Zone == boss.BoardZone && wisp.Zone == player.BoardZone && boss.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == m2.Id && t.Target?.Id == wisp.Id))
        {
            Attack(g, m2, wisp);
            Choices(g);
        }
        var spell = boss.HandZone.FirstOrDefault(p => p.Card.Id == Missiles) ?? InHand(boss, Missiles);
        PlayFrom(g, spell);
        var power = boss.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER);
        if (power != null) { g.Process(power); Choices(g); }
        End(g);
        Mana(player);
        var attacker = Minions(player).FirstOrDefault(m => m.Card.Id == Yeti && m.Zone == player.BoardZone);
        if (attacker != null)
        {
            attacker.IsExhausted = false;
            var hit = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == attacker.Id);
            if (hit != null) g.Process(hit);
        }
        End(g);
        End(g);
        Check(g.State == State.RUNNING, "the game is still running (" + g.State + ")");
        NoLeak(g);
    }

    // The side-sensitive teammates: their effect lands on the boss's side (checked right after the boss plays them).
    private static void Specific(string id, Game g, Minion me, Minion friend, Minion wisp, Minion target, int bossHand, int bossArmor, bool dormant)
    {
        var boss = g.Player2;
        var player = g.Player1;
        switch (id)
        {
            case "TRLA_123": // Succoring Skyscreamer: the boss gaining Armor draws the boss a card that costs (2) less
            {
                // Shield Block: "Gain 5 Armor. Draw a card." The hand: the spell leaves, its draw and Skyscreamer's draw arrive.
                var block = InHand(boss, "EX1_606");
                int hand = boss.HandZone.Count, deck = boss.DeckZone.Count;
                PlayFrom(g, block);
                Check(boss.HandZone.Count == hand + 1 && boss.DeckZone.Count == deck - 2, "the boss drew on gaining Armor (hand " + hand + " -> " + boss.HandZone.Count + ")");
                break;
            }
            case "TRLA_133": // Fireslinger: after the boss casts a spell, a Fireball at a random enemy (the run player's side)
            {
                // The run player's minions set aside: the hero is the only enemy, so the Fireball (6) follows the Moonfire (1).
                foreach (var m in Minions(player)) player.SetasideZone.Add(player.BoardZone.Remove(m));
                int hp = player.Hero.Health;
                var spell = InHand(boss, "CS2_008");
                PlayFrom(g, spell, player.Hero);
                Check(player.Hero.Health == hp - 7, "a Fireball hit the run player's hero (" + hp + " -> " + player.Hero.Health + ")");
                break;
            }
            case "TRLA_165": // Battlestarved Lynx: the boss draws Beasts from its own deck
                Check((boss.HandZone.IsFull || boss.DeckZone.All(p => !p.Card.IsRace(Race.BEAST))) && boss.HandZone.Count(p => p.Card.Id == Croc) > 0,
                    "the boss drew Beasts (River Crocolisks) from its deck until its hand was full");
                break;
            case "TRLA_169": // Slamma Jamma: the boss's other minions' Attack doubles
                Check(friend.AttackDamage >= 8 && target.AttackDamage == 4, "the boss's Yeti doubled (" + friend.AttackDamage + "), the run player's did not (" + target.AttackDamage + ")");
                break;
            case "TRLA_175": // Seasoned Pitbrawler: the boss gains twice the Armor
            {
                int armor = boss.Hero.Armor;
                boss.Hero.GainArmor(boss.Hero, 2);
                Check(boss.Hero.Armor == armor + 4, "the boss gained twice the Armor (" + armor + " -> " + boss.Hero.Armor + ")");
                break;
            }
            case "TRLA_177": // Unbound Punisher: the run player's minions die, the boss gains 2 Armor for each
                Check(Minions(player).Count == 0 && friend.Zone == boss.BoardZone && boss.Hero.Armor >= bossArmor + 4, "the run player's minions were destroyed and the boss gained Armor ("
                    + Minions(player).Count + ", armor " + boss.Hero.Armor + ")");
                break;
            case "TRLA_182": // Vile Necrodoctor: 3 damage to the run player's minions, none to the boss's
                Check(wisp.Zone != player.BoardZone && target.Health == 2 && friend.Health == 5, "3 damage to each enemy minion only (" + target.Health + ", " + friend.Health + ")");
                break;
            case "TRLA_183": // Warp Stalker: the boss's Hero Power any number of times
            {
                Mana(boss);
                var first = boss.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER);
                Check(first != null && g.Process(first), "the boss's Hero Power is usable");
                Choices(g);
                Check(boss.Options().Any(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER), "the boss's Hero Power is usable again");
                break;
            }
            case "TRLA_174": // Ironhorn Drummer: the boss's minions can't go below 1 Health on the boss's turn
                Generic.DamageCharFunc(player.Hero, friend, 20, false);
                g.DeathProcessingAndAuraUpdate();
                Check(friend.Zone == boss.BoardZone && friend.Health == 1, "the boss's Yeti stays at 1 on the boss's turn (" + friend.Health + ")");
                break;
            case "TRLA_143": // Gloryseeker: damage to it goes to the boss's hero
            {
                int hp = boss.Hero.Health + boss.Hero.Armor;
                Generic.DamageCharFunc(player.Hero, me, 2, false);
                g.DeathProcessingAndAuraUpdate();
                Check(me.Damage == 0 && boss.Hero.Health + boss.Hero.Armor == hp - 2, "the boss's hero took Gloryseeker's damage");
                break;
            }
            case "TRLA_157": // Leap Frog: 3 damage to a random enemy minion (the run player's)
                Check(wisp.Zone != player.BoardZone || target.Damage > 0, "the run player's side took the Leap Frog damage");
                Check(friend.Damage == 0, "the boss's own minion took none");
                break;
        }
    }

    // ------------------------------------------------------------------ RR-B2 to RR-B5

    private static void WeaponizedZombie()
    {
        var deck = Enumerable.Repeat(Yeti, 29).Append("TRLA_148").ToList();
        var g = Fight("TRLA_114", deck, bossActs: false);
        var boss = g.Player2;
        Check(boss.HandZone.Count(p => p.Card.Id == "TRLA_148") == 1 && boss.DeckZone.All(p => p.Card.Id != "TRLA_148"), "the boss drew Weaponized Zombie at the start of the game");
        Check(g.Player1.HandZone.All(p => p.Card.Id != "TRLA_148"), "not the run player");
        End(g);
        Dormant(g, boss);
        var zombie = boss.HandZone.First(p => p.Card.Id == "TRLA_148");
        PlayFrom(g, zombie);
        var yeti = Summon(boss, Yeti);
        Kill(g, (Minion)zombie);
        Check(yeti.AttackDamage == 5 && yeti.Health == 6, "the boss's Yeti got +1/+1 from the Deathrattle (" + yeti.AttackDamage + "/" + yeti.Health + ")");
        Check(ShrineRules.Of(boss).All(s => s.AttackDamage == s.Card.ATK), "the dormant shrine got nothing");
        NoLeak(g);
    }

    private static void Keleseth()
    {
        foreach (bool qualifies in new[] { true, false })
        {
            var deck = Enumerable.Repeat(Yeti, 29).Append(qualifies ? Yeti : "CS2_172").ToList();
            var g = Fight("TRLA_154", deck);
            var boss = g.Player2;
            if (!qualifies) Check(boss.DeckZone.Any(p => p.Cost == 2), "fixture: a 2-Cost card is still in the boss's deck");
            PlayFrom(g, InHand(boss, "ICC_851"));
            bool buffed = boss.DeckZone.Where(p => p is Minion).All(p => p.AppliedEnchantments?.Any(e => e.Card.Id == "ICC_851e") == true);
            bool none = boss.DeckZone.All(p => p.AppliedEnchantments?.Any(e => e.Card.Id == "ICC_851e") != true);
            Check(qualifies ? buffed && boss.DeckZone.Count > 0 : none, qualifies ? "every minion of the boss's deck got +1/+1" : "no buff with a 2-Cost card in the deck");
            Check(g.Player1.DeckZone.All(p => p.AppliedEnchantments?.Any(e => e.Card.Id == "ICC_851e") != true), "the run player's deck is untouched");
            NoLeak(g);
        }
    }

    private static void Gral()
    {
        // One minion (a Boulderfist Ogre) among spells: Gral can only eat it.
        var deck = new[] { "CS2_200" }.Concat(Enumerable.Repeat("CS2_008", 29)).ToList();
        var g = Fight("TRLA_186", deck);
        var boss = g.Player2;
        if (boss.HandZone.Any(p => p.Card.Id == "CS2_200"))
            throw new Exception("fixture: the Ogre was drawn");
        int count = boss.DeckZone.Count;
        var gral = (Minion)InHand(boss, "TRL_409");
        PlayFrom(g, gral);
        Check(boss.DeckZone.Count == count - 1 && boss.DeckZone.All(p => p.Card.Id != "CS2_200"), "Gral ate the Ogre from the boss's own deck");
        Check(gral.AttackDamage == 2 + 6 && gral.Health == 2 + 7, "Gral gained the Ogre's stats (" + gral.AttackDamage + "/" + gral.Health + ")");
        // The ledger follows the fair view's rule for a stored payload (FairOptions.ShowOwnCarriedCards off): the eaten card is a
        // deck exit its owner does not name, so one unnamed slot of the boss's decklist leaves the bag, as for its other unnamed
        // exits; the sample is always the deck's size and only the boss's own decklist.
        var ledger = OwnDeckLedger.Observe(g, boss, null);
        foreach (int seed in new[] { 1, 2, 3 })
        {
            var sample = ledger.Sample(g, boss, seed);
            Check(sample.Values.Sum() == boss.DeckZone.Count, "the boss's own-deck ledger samples " + sample.Values.Sum() + " cards for a deck of " + boss.DeckZone.Count);
            Check(sample.Keys.All(id => deck.Contains(id)), "the ledger samples only the boss's decklist: " + string.Join(",", sample.Keys));
        }
        NoLeak(g);
        Kill(g, gral);
        Check(boss.HandZone.Any(p => p.Card.Id == "CS2_200") && g.Player1.HandZone.All(p => p.Card.Id != "CS2_200"), "the Deathrattle gave the Ogre back to the boss's hand");
    }

    private static void SecretPlan()
    {
        bool rowSecrets;
        using (var enc = JsonDocument.Parse(File.ReadAllText("data/dungeon-run/encounters-v1.json")))
            rowSecrets = enc.RootElement.GetProperty("encounters").EnumerateArray().First(e => e.GetProperty("id").GetString() == "trl_204_zuljin")
                .TryGetProperty("bossGeneratedSecrets", out var v) && v.GetBoolean();
        Check(rowSecrets, "Zul'jin's row turns the boss's generated Secrets on");
        var g = Fight("TRLA_110", generatedSecrets: rowSecrets);
        var boss = g.Player2;
        var plan = InHand(boss, "BOT_402");
        Mana(boss);
        var task = boss.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == plan.Id);
        Check(g.Process(task), "Secret Plan played");
        Check(boss.Choice != null && boss.Choice.Choices.Count > 0, "a Discover is open for the boss");
        var options = boss.Choice.Choices.Select(id => g.IdEntityDic[id].Card).ToList();
        Check(options.All(c => c.IsSecret && c.Class == CardClass.HUNTER), "every option is a Hunter Secret: " + string.Join(",", options.Select(c => c.Id)));
        var pick = boss.Choice.Choices[0];
        Check(g.Process(ChooseTask.Pick(boss, pick)), "the boss picks");
        Check(boss.HandZone.Any(p => p.Id == pick && p.Card.IsSecret), "the Secret is in the boss's hand");
        Check(g.Player1.Choice == null, "the run player has no choice");
        NoLeak(g);
    }
}
