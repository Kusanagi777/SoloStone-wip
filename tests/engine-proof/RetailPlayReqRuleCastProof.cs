using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

// The boss powers the wiki marks auto-cast (the 21 rule-cast powers, ULDA_BOSS_62p Mirage and LOOTA_BOSS_52p Doors Are Closing)
// are ordinary clickable hero powers for every holder: legal by Cost, once per turn and their HearthstoneJSON build 36393
// playRequirements, their use running the card's effect. Only the encounter boss also uses them by rule (its automatic use after
// its turn-start draw, the old auto-cast condition being its policy; the Vault's room and its 5-Mana end, Mirage's illusion
// triggers), and only where retail lets the power be used; its AI never presses them besides. Any other holder (the run player
// after ULDA_306 Stolen Titan Secrets, also in a later fight) only clicks them: nothing fires by itself.
// T1: each power's requirements, kind and policy. S1: stolen with ULDA_306, each is offered and never auto-used. S2: carried into
// a later fight, the same, and the Vault's room never lands on the run player. C1-C4: the run player's clicks (effects,
// requirements, Makeover's target set, Massive Tentacles' 8-minion test). B1-B4: the boss's automatic use is unchanged where retail
// allows it, refused where retail would not (Makeover with only an Elusive minion, hero powers disabled), and its AI never
// presses the power by hand.
internal static class RetailPlayReqRuleCastProof
{
    private const string Yeti = "CS2_182", Stolen = "ULDA_306", Elusive = "NEW1_023", Mindbreaker = "ICC_902";
    private const string Devour = "LOOTA_BOSS_34p", Vault = "LOOTA_BOSS_52p", Makeover = "DALA_BOSS_32p", Totems = "DALA_BOSS_18p",
        Bribery = "DALA_BOSS_56p", Mirage = "ULDA_BOSS_62p", Destruction = "ULDA_BOSS_72p", Tentacles = "ULDA_BOSS_78p";
    private static readonly List<string> Failures = new();

    private const PlayReq TTP = PlayReq.REQ_TARGET_TO_PLAY, MINION = PlayReq.REQ_MINION_TARGET, FRIENDLY = PlayReq.REQ_FRIENDLY_TARGET,
        SLOTS = PlayReq.REQ_NUM_MINION_SLOTS, MIN_ENEMY = PlayReq.REQ_MINIMUM_ENEMY_MINIONS;

    private static Dictionary<PlayReq, int> R(params PlayReq[] reqs) => reqs.ToDictionary(r => r, r => 0);

    // The live 36393 requirements (value-less ones at 0: the engine ignores their value; Sand Surge's REQ_MINION_TARGET is inert
    // on an untargeted power and is not carried).
    private static readonly (string Id, Dictionary<PlayReq, int> Reqs)[] Retail =
    {
        ("LOOTA_BOSS_20p", R()), (Devour, R()), (Vault, R()), ("LOOTA_BOSS_53p", R()),
        ("DALA_BOSS_16p", R()), (Totems, R(SLOTS)), (Makeover, R(TTP, MINION, FRIENDLY)), ("DALA_BOSS_39p", R()),
        ("DALA_BOSS_50p", R()), ("DALA_BOSS_55p", R()), (Bribery, R(SLOTS)), ("DALA_BOSS_59p", R()), ("DALA_BOSS_66p", R()),
        ("ULDA_BOSS_08p", R()), ("ULDA_BOSS_22p", R()), ("ULDA_BOSS_28p", R()), ("ULDA_BOSS_33p", R()),
        ("ULDA_BOSS_46p", R()), ("ULDA_BOSS_48p", R()), (Mirage, R()), (Destruction, new Dictionary<PlayReq, int> { { MIN_ENEMY, 1 } }),
        (Tentacles, R()), ("GILA_BOSS_60p", R()),
        // The Heroic Heist powers cast by rule as their Normal powers are (plan 2026-12-06-dalaran-heist-retail Task 3): build
        // 36393 has no px requirements, so each carries its Normal power's.
        ("DALA_BOSS_16px", R()), ("DALA_BOSS_18px", R(SLOTS)), ("DALA_BOSS_50px", R()), ("DALA_BOSS_55px", R()), ("DALA_BOSS_59px", R()),
        // Commander Bolan's A Quest! (plan Task 7): no play requirement in the client data; cast by rule on his first turn.
        ("DALA_BOSS_75p", R()),
        // The Heroic Tombs powers cast by rule as their Normal powers are (plan 2026-12-06-tombs-of-terror-retail Task 3): no px
        // requirements in build 36393, so each carries its Normal power's.
        ("ULDA_BOSS_08px", R()), ("ULDA_BOSS_22px", R()),
    };
    private static readonly HashSet<PlayReq> Valued = new() { MIN_ENEMY };

    [GroupProof("retail-play-req-rule-cast")]
    internal static void Run()
    {
        if (ForkRunScriptSkips.Skip("retail-play-req-rule-cast")) return;
        Failures.Clear();
        Case("T1 each rule-cast power is a clickable power with exactly its live 36393 requirements, an effect and a boss-only automatic use", Requirements);
        Case("S1 stolen with Stolen Titan Secrets, each power is offered to the run player and never used by itself", StolenNeverAutoFires);
        Case("S2 carried into a later fight, each power is offered to the run player and never used by itself; the Vault's room stays the boss's", CarriedNeverAutoFires);
        Case("C1 the run player's clicks run the effect: Devour, Totemic Summons, Doors Are Closing, Mirage", PlayerClicks);
        Case("C2 the run player's requirements: Totemic Summons and Bribery need a board slot, Lord of Destruction an enemy minion", PlayerRequirements);
        Case("C3 Makeover aims at a friendly minion a hero power can target (not an Elusive one) and gives that one a haircut", PlayerMakeover);
        Case("C4 Massive Tentacles destroys nothing with fewer than 8 minions on the battlefield and every minion with 8", PlayerTentacles);
        Case("B1 the boss still uses Devour by rule after its draw; its AI never presses it, which the engine still offers", BossDevour);
        Case("B2 the boss uses Makeover by rule on a friendly minion a hero power can target, never on an Elusive one", BossMakeover);
        Case("B3 the boss does not use its power by rule while hero powers are disabled (Mindbreaker)", BossDisabled);
        Case("B4 the Vault's room and its 5-Mana end, and Mirage's use and illusion, stay the boss's", BossVaultAndMirage);
        if (Failures.Count != 0)
            throw new Exception($"Retail play requirements (rule-cast powers): {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS retail play requirements: rule-cast boss powers are clickable as retail has them and fire by rule for the boss only");
    }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.Message}"); }
    }

    private static void Verify(bool condition, string message) => Core2026Proof.Check(condition, message);

    // ------------------------------------------------------------------ fixtures

    // A Dungeon Run fight through the run setup: the run player (player 1, holding `playerPower`) acts first, the boss (player 2)
    // holds `bossPower`; both decks are Yetis.
    private static Game Fight(string bossPower, string playerPower = "CS2_034", int seed = 7)
    {
        var yetis = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = playerPower, PlayerDeck = yetis,
            BossHero = Cards.FromId("LOOTA_BOSS_35h"), BossHeroPowerId = bossPower, BossHealth = 30, BossDeck = yetis.ToList(),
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
        Verify(g.CurrentPlayer == g.Player1 && g.Player2.Hero.HeroPower.Card.Id == bossPower && g.Player1.Hero.HeroPower.Card.Id == playerPower,
            $"fixture: the run player ({playerPower}) acts first against {bossPower}");
        return g;
    }

    private static void Mana(Controller c) { c.BaseMana = 10; c.UsedMana = 0; }
    private static IPlayable Hand(Controller c, string id)
    {
        var e = Entity.FromCard(c, Cards.FromId(id));
        Generic.AddHandPhase.Invoke(c, e);
        c.Game.DeathProcessingAndAuraUpdate();
        return e;
    }
    private static Minion Summon(Controller c, string id = Yeti)
    {
        var m = (Minion)Entity.FromCard(c, Cards.FromId(id));
        Generic.SummonBlock.Invoke(c.Game, m, -1, c.Hero);
        c.Game.DeathProcessingAndAuraUpdate();
        return m;
    }
    private static void FillBoard(Controller c) { while (!c.BoardZone.IsFull) Summon(c); }

    private static List<PlayerTask> Powers(Controller c) => c.Options().Where(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER).ToList();
    private static int Uses(Controller c) => DungeonRunEncounters.AutoCasts(c.Hero.HeroPower);

    // The run player's next turn starts with 10 Mana Crystals (the boss's turn in between ends at once): nothing of the power fires
    // by itself at that turn start.
    private static void NextPlayerTurn(Game g)
    {
        if (g.CurrentPlayer == g.Player1) End(g);
        g.Player1.BaseMana = 9;
        if (g.State != State.COMPLETE) End(g);
    }

    // The run player's power is legal now (its requirements made to hold: a friendly and an enemy minion, a free slot).
    private static void Offered(Game g, string id, string where)
    {
        var p = g.Player1;
        Mana(p);
        p.Hero.HeroPower.IsExhausted = false;
        if (!p.BoardZone.Any(m => !m.CantBeTargetedByHeroPowers)) Summon(p);
        if (p.Opponent.BoardZone.Count == 0) Summon(p.Opponent);
        Verify(Powers(p).Count > 0, $"{id} not offered to the run player ({where})");
        // The boss's policy (BossWouldUse) is read for the encounter boss only: the run player's own fair view keeps the press.
        var view = new GoldenPilot(NpcCatalog.All[0]).Options.FairViewFactory(g, p.PlayerId, 71, DeckStyle.Tempo);
        Verify(!DungeonRunEncounters.IsEncounterBoss(p) && view.Actions.Any(a => a.Type == PlayerTaskType.HERO_POWER),
            $"{id}: the run player's fair view drops the press ({where})");
    }

    // ------------------------------------------------------------------ T1

    private static void Requirements()
    {
        var wrong = new List<string>();
        foreach (var (id, reqs) in Retail)
        {
            var card = Cards.FromId(id);
            var entry = DungeonRunEncounters.Find(id);
            if (card == null || entry == null) { wrong.Add(id + " missing"); continue; }
            var have = card.PlayRequirements ?? new Dictionary<PlayReq, int>();
            bool same = have.Count == reqs.Count && reqs.All(r => have.TryGetValue(r.Key, out int v) && (!Valued.Contains(r.Key) || v == r.Value));
            if (!same) wrong.Add($"{id} has {{{string.Join(",", have.Select(r => r.Key + "=" + r.Value))}}}");
            if (card.SourceTargetingPredicate != null) wrong.Add(id + " has a target predicate");
            if (reqs.Count == 0 && card.PlayAvailabilityPredicate != null) wrong.Add(id + " has an availability predicate and no requirement");
            if (card.Power?.PowerTask == null) wrong.Add(id + " has no effect on use");
            if (entry.Kind != EncounterCardKind.Power) wrong.Add($"{id} is a {entry.Kind}");
            if (DungeonRunEncounters.PassivePowers.Contains(id) || DungeonRunCardsGen.PassiveHeroPowers.Contains(id)) wrong.Add(id + " is a passive power");
            if (id != Vault && entry.AfterDraw == null) wrong.Add(id + " has no automatic use");
            if (!entry.NeedsActivation) wrong.Add(id + " is not started at match start");
            if (!entry.RuleCast || entry.Worth == null || entry.Worth(null)) wrong.Add(id + " is not marked used by rule only");
        }
        var listed = DungeonRunEncounters.RuleCastPowers.OrderBy(id => id, StringComparer.Ordinal).ToList();
        if (!listed.SequenceEqual(Retail.Select(r => r.Id).OrderBy(id => id, StringComparer.Ordinal))) wrong.Add("RuleCastPowers: " + string.Join(",", listed));
        Verify(wrong.Count == 0, string.Join("; ", wrong));
    }

    // ------------------------------------------------------------------ S1-S2: the run player never auto-uses

    private static void StolenNeverAutoFires()
    {
        var wrong = new List<string>();
        foreach (var (id, _) in Retail)
        {
            try
            {
                var g = Fight(id);
                var p = g.Player1;
                Mana(p);
                var theft = Hand(p, Stolen);
                Verify(g.Process(PlayCardTask.Any(p, theft)), "Stolen Titan Secrets refused");
                Verify(p.Hero.HeroPower.Card.Id == id, "Stolen Titan Secrets copied " + p.Hero.HeroPower.Card.Id);
                Offered(g, id, "the turn it is stolen");
                NextPlayerTurn(g);
                Verify(g.State != State.COMPLETE && g.CurrentPlayer == p, "the game did not reach the run player's next turn");
                Verify(Uses(p) == 0 && p.UsedMana == 0, $"used by itself at the run player's turn start (uses {Uses(p)}, Mana used {p.UsedMana})");
                Offered(g, id, "the next turn");
            }
            catch (Exception e) { wrong.Add($"{id}: {e.Message}"); }
        }
        Verify(wrong.Count == 0, string.Join("; ", wrong));
    }

    private static void CarriedNeverAutoFires()
    {
        var wrong = new List<string>();
        foreach (var (id, _) in Retail)
        {
            try
            {
                var g = Fight("LOOTA_BOSS_35p", id);
                var p = g.Player1;
                Verify(Uses(p) == 0 && p.UsedMana == 0, $"used by itself at the first turn start (uses {Uses(p)})");
                NextPlayerTurn(g);
                Verify(g.State != State.COMPLETE && g.CurrentPlayer == p, "the game did not reach the run player's next turn");
                Verify(Uses(p) == 0 && p.UsedMana == 0, $"used by itself at the run player's turn start (uses {Uses(p)}, Mana used {p.UsedMana})");
                Verify(p[EncounterRules.RoomRules] == 0 && p.Opponent[EncounterRules.RoomRules] == 0, "a room's rules landed: " + p[EncounterRules.RoomRules]);
                Offered(g, id, "a later fight");
            }
            catch (Exception e) { wrong.Add($"{id}: {e.Message}"); }
        }
        Verify(wrong.Count == 0, string.Join("; ", wrong));
    }

    // ------------------------------------------------------------------ C1-C4: the run player's clicks

    private static Game Holding(string id)
    {
        var g = Fight("LOOTA_BOSS_35p", id);
        Mana(g.Player1);
        return g;
    }

    private static void PlayerClicks()
    {
        var g = Holding(Devour);
        int deck = g.Player2.DeckZone.Count;
        Verify(g.Process(Powers(g.Player1).Single()) && g.Player2.DeckZone.Count == deck - 2 && g.Player1.UsedMana == 0,
            $"Devour: boss deck {deck} -> {g.Player2.DeckZone.Count}");
        Verify(g.Player1.Hero.HeroPower.IsExhausted && Powers(g.Player1).Count == 0, "Devour is offered twice in a turn");

        g = Holding(Totems);
        Verify(g.Process(Powers(g.Player1).Single()) && g.Player1.BoardZone.Count == 1 && g.Player1.UsedMana == 2,
            $"Totemic Summons: board {g.Player1.BoardZone.Count}, Mana used {g.Player1.UsedMana}");

        g = Holding(Vault);
        Verify(g.Process(Powers(g.Player1).Single()) && g.Player1.UsedMana == 5, "Doors Are Closing refused");
        Verify(g.State == State.COMPLETE && g[EncounterRules.NoLoss] == 1, $"Doors Are Closing did not end the game (state {g.State})");

        g = Holding(Mirage);
        int hand = g.Player2.HandZone.Count;
        Verify(g.Process(Powers(g.Player1).Single()) && g.Player2.HandZone.Count == hand + 1, $"Mirage: boss hand {hand} -> {g.Player2.HandZone.Count}");
    }

    private static void PlayerRequirements()
    {
        foreach (string id in new[] { Totems, Bribery })
        {
            var g = Holding(id);
            Verify(Powers(g.Player1).Count == 1, id + " not offered with a free slot");
            FillBoard(g.Player1);
            Verify(Powers(g.Player1).Count == 0, id + " offered on a full board");
        }
        var d = Holding(Destruction);
        Verify(Powers(d.Player1).Count == 0, "Lord of Destruction offered with no enemy minion");
        var victim = Summon(d.Player2);
        Verify(Powers(d.Player1).Count == 1 && d.Process(Powers(d.Player1)[0]), "Lord of Destruction not offered with an enemy minion");
        Verify(victim.AppliedEnchantments?.Any(e => e.Card.Id == "ULDA_BOSS_72e") == true, "the enemy minion is not Cursed!");
    }

    private static void PlayerMakeover()
    {
        var g = Holding(Makeover);
        var p = g.Player1;
        Verify(Powers(p).Count == 0, "Makeover offered with no friendly minion");
        Summon(p.Opponent);
        var elusive = Summon(p, Elusive);
        Verify(elusive.CantBeTargetedByHeroPowers && Powers(p).Count == 0, "Makeover offered on an Elusive minion only");
        var yeti = Summon(p);
        var targets = Powers(p).Select(t => t.ActionTarget).ToList();
        Verify(targets.Count == 1 && targets[0] == yeti, "Makeover's targets: " + string.Join(",", targets));
        Verify(g.Process(Powers(p)[0]), "Makeover refused");
        Verify(yeti.AppliedEnchantments?.Any(e => e.Card.Id.StartsWith("DALA_BOSS_32e")) == true, "the chosen minion has no haircut");
    }

    private static void PlayerTentacles()
    {
        var g = Holding(Tentacles);
        var p = g.Player1;
        for (int i = 0; i < 4; i++) { Summon(p); Summon(p.Opponent); }
        Verify(Powers(p).Count == 1, "Massive Tentacles not offered");
        Verify(g.Process(Powers(p)[0]) && p.BoardZone.Count == 0 && p.Opponent.BoardZone.Count == 0,
            $"8 minions: the use left {p.BoardZone.Count} + {p.Opponent.BoardZone.Count}");

        g = Holding(Tentacles);
        p = g.Player1;
        for (int i = 0; i < 3; i++) { Summon(p); Summon(p.Opponent); }
        Summon(p);
        Verify(p.BoardZone.Count + p.Opponent.BoardZone.Count == 7 && g.Process(Powers(p).Single()), "Massive Tentacles refused with 7 minions");
        Verify(p.BoardZone.Count == 4 && p.Opponent.BoardZone.Count == 3 && p.UsedMana == 0, $"7 minions: the use destroyed some ({p.BoardZone.Count} + {p.Opponent.BoardZone.Count})");
    }

    // ------------------------------------------------------------------ B1-B4: the boss

    private static void BossDevour()
    {
        var g = Fight(Devour);
        var boss = g.Player2;
        int deck = g.Player1.DeckZone.Count;
        End(g);
        Verify(g.CurrentPlayer == boss && Uses(boss) == 1 && g.Player1.DeckZone.Count == deck - 2, $"the boss did not use Devour by rule (uses {Uses(boss)})");
        boss.Hero.HeroPower.IsExhausted = false;
        Verify(Powers(boss).Count == 1, "the engine does not offer the boss its Devour (it is legal)");
        Verify(!DungeonRunEncounters.BossWouldUse(Powers(boss)[0]), "the boss's AI would press Devour by hand");
        var view = new GoldenPilot(NpcCatalog.All[0]).Options.FairViewFactory(g, boss.PlayerId, 71, DeckStyle.Tempo);
        Verify(!view.Actions.Any(a => a.Type == PlayerTaskType.HERO_POWER) && !view.OrderedActions.Any(a => a.Type == PlayerTaskType.HERO_POWER),
            "the boss's fair view lists a press of Devour");
        End(g); End(g);
        Verify(Uses(boss) == 2, "the boss's second turn: uses " + Uses(boss));
    }

    private static void BossMakeover()
    {
        var g = Fight(Makeover);
        var boss = g.Player2;
        var elusive = Summon(boss, Elusive);
        End(g);
        Verify(Uses(boss) == 0 && boss.UsedMana == 0, $"Makeover used by rule with only an Elusive minion (uses {Uses(boss)})");
        Verify(elusive.AppliedEnchantments?.Any(e => e.Card.Id.StartsWith("DALA_BOSS_32e")) != true, "the Elusive minion got a haircut");
        End(g);
        var yeti = Summon(boss);
        End(g);
        Verify(Uses(boss) == 1 && boss.UsedMana == 1, $"Makeover not used by rule with a targetable minion (uses {Uses(boss)})");
        Verify(yeti.AppliedEnchantments?.Any(e => e.Card.Id.StartsWith("DALA_BOSS_32e")) == true, "the targetable minion has no haircut");
    }

    private static void BossDisabled()
    {
        var g = Fight(Devour);
        Summon(g.Player1, Mindbreaker);
        Verify(g.Player2.HeroPowerDisabled, "fixture: Mindbreaker disables hero powers");
        int deck = g.Player1.DeckZone.Count;
        End(g);
        Verify(Uses(g.Player2) == 0 && g.Player1.DeckZone.Count == deck, $"Devour used by rule with hero powers disabled (uses {Uses(g.Player2)})");
    }

    private static void BossVaultAndMirage()
    {
        var g = Fight(Vault);
        Verify(g.Player2[EncounterRules.RoomRules] != 0 && g.Player1[EncounterRules.RoomRules] == 0, "the Vault's room is not the boss's alone");
        g.Player2.BaseMana = 4;
        End(g);
        Verify(g.State == State.COMPLETE && g[EncounterRules.NoLoss] == 1 && g.Player2.Hero.ToBeDestroyed | g.Player2.Hero.IsDead,
            $"the Vault did not close at 5 Mana Crystals (state {g.State})");

        var m = Fight(Mirage);
        int hand = m.Player1.HandZone.Count;
        End(m);
        Verify(Uses(m.Player2) == 1 && m.Player1.HandZone.Count == hand + 1, $"the boss did not use Mirage by rule (uses {Uses(m.Player2)})");
        Verify(m.Player1.HandZone.Any(c => c[EncounterRules.MirageIllusion] != 0), "no illusion in the run player's hand");
    }
}
