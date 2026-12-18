using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using static Core2026Proof;

// The Dungeon Run encounter powers and boss cards of families 01 and 07-12 are legal exactly when retail allows them: their
// play requirements are the HearthstoneJSON build 36393 playRequirements (the ones that act; an untargeted card's
// REQ_MINION_TARGET / REQ_FRIENDLY_TARGET are inert and are not carried), and nothing else gates them. The old "it would do
// nothing, so it is not offered" conditions are the encounter boss's AI policy (DungeonRunEncounters.BossWouldUse), which
// only the boss's move choice reads (FairBotState's action lists; group retail-play-req pins the mechanism).
// T1: each card's requirements and the absence of any other gate. F01-F12: per family, the states where the old gate refused
// and retail allows (offered; the boss's AI declines), where retail refuses and the old gate allowed (not offered), and the
// target sets retail names. K1-K3: A. F. Kay's idle turns are her AI's (the wiki: "her AI prevents her from playing any of her
// cards until turn 6"), not a game rule.
internal static class RetailPlayReqF01F12Proof
{
    private const string Yeti = "CS2_182", Wisp = "CS2_231", Fireball = "CS2_029", Coin = "GAME_005", Shrine = "TRLA_154";
    private const string Leper = "EX1_029", MasterChest = "LOOT_357l";
    private static readonly string[] HunterSecrets = { "EX1_610", "EX1_611", "EX1_554", "EX1_609", "LOE_021" };
    private static readonly List<string> Failures = new();

    private const PlayReq TTP = PlayReq.REQ_TARGET_TO_PLAY, MINION = PlayReq.REQ_MINION_TARGET, FRIENDLY = PlayReq.REQ_FRIENDLY_TARGET,
        ENEMY = PlayReq.REQ_ENEMY_TARGET, SLOTS = PlayReq.REQ_NUM_MINION_SLOTS;

    // The live 36393 requirements of every card these families convert (value-less ones at 0: the engine ignores their value).
    private static readonly (string Id, Dictionary<PlayReq, int> Reqs)[] Retail =
    {
        ("GILA_BOSS_25p", R(PlayReq.REQ_SECRET_ZONE_CAP_FOR_NON_SECRET)), ("ULDA_BOSS_44p", R()),
        ("LOOTA_BOSS_27p", R(TTP, MINION)), ("LOOTA_BOSS_06p", R(TTP, MINION, FRIENDLY)), ("LOOTA_BOSS_29p", R(TTP, MINION, FRIENDLY)),
        ("LOOTA_BOSS_09p", R(TTP, MINION, ENEMY)), ("LOOTA_BOSS_10p", R()), ("LOOTA_BOSS_12p", R(TTP, MINION, FRIENDLY)), ("LOOTA_BOSS_21p", R()),
        ("LOOTA_BOSS_15p", R()), ("LOOTA_BOSS_36p", R()), ("LOOTA_BOSS_37p", R()), ("LOOTA_BOSS_39p", R()),
        ("LOOTA_BOSS_40p", new Dictionary<PlayReq, int> { { TTP, 0 }, { MINION, 0 }, { ENEMY, 0 }, { PlayReq.REQ_TARGET_MIN_ATTACK, 1 } }),
        ("LOOTA_BOSS_41p", R(SLOTS)), ("LOOTA_BOSS_46p", R()),
        ("LOOTA_BOSS_22p", R()), ("LOOTA_BOSS_25p", R()), ("LOOTA_BOSS_49p", R(SLOTS)), ("LOOTA_BOSS_50p", R(SLOTS)), ("LOOTA_BOSS_99p", R()),
        ("LOOTA_BOSS_54p", R()),
        ("GILA_BOSS_20p", R()), ("GILA_BOSS_26p", R(TTP, MINION, ENEMY)), ("GILA_BOSS_29p", R(SLOTS)), ("GILA_BOSS_32p", R()), ("GILA_BOSS_34p", R()),
        ("GILA_BOSS_35p", R(TTP, MINION, FRIENDLY)), ("GILA_BOSS_36p", new Dictionary<PlayReq, int> { { PlayReq.REQ_MINIMUM_ENEMY_MINIONS, 1 } }),
        ("GILA_BOSS_37p", R()), ("GILA_BOSS_38p", R()), ("GILA_BOSS_27t", new Dictionary<PlayReq, int> { { PlayReq.REQ_MINIMUM_TOTAL_MINIONS, 1 } }),
        ("GILA_BOSS_40p", R(TTP, MINION)), ("GILA_BOSS_41p", R()), ("GILA_BOSS_42p", R()), ("GILA_BOSS_43p", R()), ("GILA_BOSS_51p", R()),
        ("GILA_BOSS_52p", R(TTP, MINION, FRIENDLY)), ("GILA_BOSS_52p2", R()), ("GILA_BOSS_54p", R()), ("GILA_BOSS_55p", R()),
        ("GILA_BOSS_56p", R(TTP, MINION, FRIENDLY)), ("GILA_BOSS_57p", R()), ("GILA_BOSS_58p", R(TTP, MINION)), ("GILA_BOSS_62p", R()),
        ("GILA_BOSS_57t", R(PlayReq.REQ_FRIENDLY_MINION_DIED_THIS_GAME)),
        ("GILA_BOSS_64p", R()),
    };
    // Requirements whose value the engine reads.
    private static readonly HashSet<PlayReq> Valued = new() { PlayReq.REQ_TARGET_MIN_ATTACK, PlayReq.REQ_MINIMUM_ENEMY_MINIONS, PlayReq.REQ_MINIMUM_TOTAL_MINIONS };

    private static Dictionary<PlayReq, int> R(params PlayReq[] reqs) => reqs.ToDictionary(r => r, r => 0);

    [GroupProof("retail-play-req-f01-f12")]
    internal static void Run()
    {
        if (ForkRunScriptSkips.Skip("retail-play-req-f01-f12")) return;
        Failures.Clear();
        Case("T1 each card carries exactly its live 36393 requirements and no other gate (no shape, no target predicate)", Requirements);
        Case("F01 Tricks and Traps is offered with a full Secret zone; the boss's AI declines it there", Family01);
        Case("F07a Harden Sculpture is offered on a full board (any minion, no slot requirement); the boss's AI declines it there", HardenSculpture);
        Case("F07b Evolvomancy, Greater Evolution and Charge! aim at friendly minions only, Freeze at enemy minions only", Family07Targets);
        Case("F07c Swallow Whole is offered with no minion; the AI presses it only when the victim may be an enemy minion", SwallowWhole);
        Case("F08a Divinity, Sprouting Spore, Arcane Infusion, Giant Stomp and Fungal Infection are offered where they do nothing; the AI declines", Family08NoOps);
        Case("F08b Fading Light aims at enemy minions only; Join the Fray needs a slot on the boss's own board", Family08Reqs);
        Case("F09a Catch and Release, Vindictive Breath and Magic Candle are offered where they do nothing; the AI declines", Family09NoOps);
        Case("F09b Mushroom, Mushroom needs a board slot, not hand room; Encroaching Darkness needs a board slot", Family09Slots);
        Case("K1 A. F. Kay's hand cards are legal before her sixth turn (no room rule); her AI declines every play", KayIdleIsPolicy);
        Case("K2 the boss's fair view drops Kay's plays before her sixth turn and keeps them from it; the run player's plays are never dropped", KayFairView);
        Case("K3 FairBotState.BossDeclines declines Kay's real-game plays before her sixth turn, so FastFinish never makes one; from her sixth turn FastFinish plays her card; the run player's plays are never declined", KayFastFinish);
        Case("F10a Guttural Howl, Unstable Growth, Devour Soul, It's Raining Fin and Call of the Raven are offered where they do nothing; the AI declines", Family10NoOps);
        Case("F10b Nab: any enemy minion, also with a full board and on a run shrine; the AI aims only where the sack can hold it", Nab);
        Case("F10c Infatuation needs a board slot; with room and nothing to take it is offered and declined", Infatuation);
        Case("F10d Bloodthirst may aim at a Lifesteal minion (the AI does not); Witch's Kiss needs an enemy minion", Family10Targets);
        Case("F10e Amalgamate (GILA_BOSS_27t) needs a minion on a board", Amalgamate);
        Case("F11a Grafted Bark, Survival, Bulldoze, Grave Mistake, Death and Taxes, Beast Within, One with the Trees, Unfinished Business, Desecrate and Cull the Meek are offered where they do nothing; the AI declines", Family11NoOps);
        Case("F11b Soot Up may aim at a Stealthed minion, Terrify at a minion whose owner's deck is full, A New Face at friendly minions only", Family11Targets);
        Case("F11c Shallow Graves (GILA_BOSS_57t) needs a friendly minion that died this game", ShallowGraves);
        Case("F12 Hypnotize is offered with both hands empty; the AI declines", Hypnotize);
        if (Failures.Count != 0)
            throw new Exception($"Retail play requirements F01-F12: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS retail play requirements F01-F12: the encounter powers and boss cards of families 01 and 07-12 are legal as retail has them; the old gates are the boss AI's policy, A. F. Kay's idle turns included");
    }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.Message}"); }
    }

    private static void Verify(bool condition, string message) => Core2026Proof.Check(condition, message);

    // ------------------------------------------------------------------ fixtures

    // A Dungeon Run fight through the run setup: the run player (player 1) and the boss (player 2, holding `power`), both decks
    // Yetis; the boss to act with 10 Mana and an empty hand.
    private static Game Fight(string power, string hero = "LOOTA_BOSS_35h", string shrine = null, int seed = 7)
    {
        var yetis = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = yetis,
            BossHero = Cards.FromId(hero), BossHeroPowerId = power, BossHealth = 30, BossDeck = yetis.ToList(),
            EncounterId = "proof", EncounterDeck = true,
        };
        if (shrine != null) plan.PlayerShrine = shrine;
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        End(g);
        Verify(g.CurrentPlayer == g.Player2 && g.Player2.Hero.HeroPower.Card.Id == power, "fixture: the boss acts with " + power);
        Clear(g.Player2);
        Mana(g.Player2);
        return g;
    }

    private static void Mana(Controller c) { c.BaseMana = 10; c.UsedMana = 0; }
    private static void Clear(Controller c) { foreach (var p in c.HandZone.ToArray()) c.SetasideZone.Add(c.HandZone.Remove(p)); }
    private static IPlayable Hand(Controller c, string id)
    {
        var e = Entity.FromCard(c, Cards.FromId(id));
        Generic.AddHandPhase.Invoke(c, e);
        c.Game.DeathProcessingAndAuraUpdate();
        return e;
    }
    private static void FillHand(Controller c, string id = Yeti) { while (!c.HandZone.IsFull) Hand(c, id); }
    private static void FillBoard(Controller c, string id = Yeti) { while (!c.BoardZone.IsFull) Summon(c, id); }

    private static List<PlayerTask> Powers(Controller c) => c.Options().Where(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER).ToList();
    private static List<IPlayable> Targets(Controller c) => Powers(c).Select(t => t.ActionTarget).Where(t => t != null).ToList();
    private static bool Plays(Controller c, IPlayable card) => c.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source == card);

    // Retail allows the press, and it would do nothing: the engine offers it, the boss's AI declines every use.
    private static void OfferedDeclined(Game g, string what)
    {
        var uses = Powers(g.Player2);
        Verify(uses.Count > 0, what + ": not offered (retail allows it)");
        Verify(!uses.Any(DungeonRunEncounters.BossWouldUse), what + ": the boss's AI would press it");
    }

    private static void OfferedUsed(Game g, string what)
    {
        var uses = Powers(g.Player2);
        Verify(uses.Count > 0 && uses.Any(DungeonRunEncounters.BossWouldUse), what + $": offered {uses.Count}, the boss's AI declines it");
    }

    private static void NotOffered(Game g, string what) => Verify(Powers(g.Player2).Count == 0, what + ": offered (retail refuses it)");

    private static bool AimsAt(Game g, IPlayable target) =>
        Powers(g.Player2).Where(t => t.ActionTarget == target).Any(DungeonRunEncounters.BossWouldUse);

    // ------------------------------------------------------------------ T1

    private static readonly HashSet<string> TextOnlyShape = new HashSet<string> { "LOOTA_BOSS_06p", "LOOTA_BOSS_29p" };

    private static void Requirements()
    {
        var wrong = new List<string>();
        foreach (var (id, reqs) in Retail)
        {
            var card = Cards.FromId(id);
            var have = card.PlayRequirements;
            bool same = have.Count == reqs.Count && reqs.All(r => have.TryGetValue(r.Key, out int v) && (!Valued.Contains(r.Key) || v == r.Value));
            if (!same) wrong.Add($"{id} has {{{string.Join(",", have.Select(r => r.Key + "=" + r.Value))}}}");
            if (card.SourceTargetingPredicate != null) wrong.Add(id + " has a target predicate");
            // Evolvomancy and Greater Evolution carry a text-only shape (the owner's "friendly minion" rewording): no gate.
            if (TextOnlyShape.Contains(id)) { if (card.PlayAvailabilityPredicate != null) wrong.Add(id + " has an availability gate"); }
            else if (DungeonRunEncounters.Find(id)?.Shape != null) wrong.Add(id + " has a shape (an availability gate)");
        }
        Verify(wrong.Count == 0, string.Join("; ", wrong));
    }

    // ------------------------------------------------------------------ family 01

    private static void Family01()
    {
        var g = Fight("ULDA_BOSS_44p", "ULDA_BOSS_44h");
        OfferedUsed(g, "Tricks and Traps with an empty Secret zone");
        foreach (string id in HunterSecrets) DungeonRunEncounters.PutSecret(g.Player2, Cards.FromId(id));
        Verify(g.Player2.SecretZone.IsFull, "fixture: a full Secret zone");
        OfferedDeclined(g, "Tricks and Traps with a full Secret zone");
        var full = g.Player2.SecretZone.Select(s => s.Card.Id).ToList();
        Hand(g.Player2, "EX1_287");
        Verify(g.Process(Powers(g.Player2)[0]) && g.Player2.SecretZone.Select(s => s.Card.Id).SequenceEqual(full) && g.Player2.UsedMana == 2,
            "the use with a full Secret zone changed the zone or was not paid");
    }

    // ------------------------------------------------------------------ family 07

    private static void HardenSculpture()
    {
        var g = Fight("LOOTA_BOSS_27p", "LOOTA_BOSS_27h");
        var theirs = Summon(g.Player1, Yeti);
        OfferedUsed(g, "Harden Sculpture with room");
        FillBoard(g.Player2);
        OfferedDeclined(g, "Harden Sculpture on a full board");
        Verify(Targets(g.Player2).Contains(theirs) && Targets(g.Player2).Count == 8, "Harden Sculpture's targets are not every minion: " + Targets(g.Player2).Count);
    }

    private static void Family07Targets()
    {
        foreach (string power in new[] { "LOOTA_BOSS_06p", "LOOTA_BOSS_29p", "LOOTA_BOSS_12p", "LOOTA_BOSS_09p" })
        {
            var g = Fight(power);
            var own = Summon(g.Player2, Yeti);
            var theirs = Summon(g.Player1, Yeti);
            var targets = Targets(g.Player2);
            bool enemy = power == "LOOTA_BOSS_09p";
            Verify(targets.Count == 1 && targets[0] == (enemy ? theirs : own), $"{power} aims at {string.Join(",", targets.Select(t => t.Controller == g.Player2 ? "own" : "enemy"))}");
        }
    }

    private static void SwallowWhole()
    {
        var g = Fight("LOOTA_BOSS_21p", "LOOTA_BOSS_21h");
        OfferedDeclined(g, "Swallow Whole with no minion");
        Summon(g.Player2, Yeti);
        Summon(g.Player1, Wisp);
        OfferedDeclined(g, "Swallow Whole when the highest Attack is the boss's own Yeti");
        Summon(g.Player1, Yeti);
        OfferedUsed(g, "Swallow Whole with an enemy Yeti among the highest Attack");
    }

    // ------------------------------------------------------------------ family 08

    private static void Family08NoOps()
    {
        var divinity = Fight("LOOTA_BOSS_15p", "LOOTA_BOSS_15h");
        OfferedDeclined(divinity, "Divinity with no minion");
        var shielded = Summon(divinity.Player2, Yeti);
        shielded.HasDivineShield = true;
        OfferedDeclined(divinity, "Divinity when every minion has Divine Shield");
        Summon(divinity.Player2, Yeti);
        OfferedUsed(divinity, "Divinity with an unshielded minion");

        var spore = Fight("LOOTA_BOSS_36p", "LOOTA_BOSS_36h");
        OfferedUsed(spore, "Sprouting Spore with room");
        FillBoard(spore.Player2);
        OfferedDeclined(spore, "Sprouting Spore on a full board");

        var infusion = Fight("LOOTA_BOSS_37p", "LOOTA_BOSS_37h");
        OfferedUsed(infusion, "Arcane Infusion with hand room");
        FillHand(infusion.Player2);
        OfferedDeclined(infusion, "Arcane Infusion with a full hand");

        var stomp = Fight("LOOTA_BOSS_39p", "LOOTA_BOSS_39h");
        Summon(stomp.Player2, Yeti);
        OfferedDeclined(stomp, "Giant Stomp with no enemy minion");
        Summon(stomp.Player1, Yeti);
        OfferedUsed(stomp, "Giant Stomp with an enemy minion");

        var fungal = Fight("LOOTA_BOSS_46p", "LOOTA_BOSS_46h");
        Summon(fungal.Player1, Yeti);
        OfferedDeclined(fungal, "Fungal Infection with no own minion");
        Summon(fungal.Player2, Yeti);
        OfferedUsed(fungal, "Fungal Infection with an own minion");
    }

    private static void Family08Reqs()
    {
        var g = Fight("LOOTA_BOSS_40p", "LOOTA_BOSS_40h");
        var own = Summon(g.Player2, Yeti);
        var theirs = Summon(g.Player1, Yeti);
        Verify(Targets(g.Player2).Count == 1 && Targets(g.Player2)[0] == theirs && own.AttackDamage > 0, "Fading Light aims at " + Targets(g.Player2).Count + " minions");

        var fray = Fight("LOOTA_BOSS_41p", "LOOTA_BOSS_41h");
        FillBoard(fray.Player2);
        NotOffered(fray, "Join the Fray with the boss's board full and room on the enemy board");
        var fray2 = Fight("LOOTA_BOSS_41p", "LOOTA_BOSS_41h");
        FillBoard(fray2.Player1);
        Verify(Powers(fray2.Player2).Count == 1, "Join the Fray is not offered with room on the boss's board and a full enemy board");
    }

    // ------------------------------------------------------------------ family 09

    private static void Family09NoOps()
    {
        var tad = Fight("LOOTA_BOSS_22p", "LOOTA_BOSS_22h");
        OfferedUsed(tad, "Catch and Release with room");
        FillBoard(tad.Player2);
        OfferedDeclined(tad, "Catch and Release on a full board");

        var breath = Fight("LOOTA_BOSS_25p", "LOOTA_BOSS_25h");
        for (int i = 0; i < DungeonRunEncounters.MasterChests; i++) Summon(breath.Player2, MasterChest);
        Verify(DungeonRunEncounters.MissingChests(breath.Player2) == 0, "fixture: five Master Chests");
        OfferedDeclined(breath, "Vindictive Breath with no Master Chest missing");
        Kill(breath, breath.Player2.BoardZone.First());
        OfferedUsed(breath, "Vindictive Breath with a Master Chest missing");

        var candle = Fight("LOOTA_BOSS_99p", "LOOTA_BOSS_99h");
        OfferedUsed(candle, "Magic Candle with hand room");
        FillHand(candle.Player2);
        OfferedDeclined(candle, "Magic Candle with a full hand");
    }

    private static void Family09Slots()
    {
        var max = Fight("LOOTA_BOSS_50p", "LOOTA_BOSS_50h");
        OfferedUsed(max, "Mushroom, Mushroom with room");
        FillHand(max.Player2);
        OfferedDeclined(max, "Mushroom, Mushroom with a full hand");
        Clear(max.Player2);
        FillBoard(max.Player2);
        NotOffered(max, "Mushroom, Mushroom with a full board");

        var darkness = Fight("LOOTA_BOSS_49p", "LOOTA_BOSS_49h");
        OfferedUsed(darkness, "Encroaching Darkness with room");
        FillBoard(darkness.Player2);
        NotOffered(darkness, "Encroaching Darkness with a full board");
    }

    // ------------------------------------------------------------------ A. F. Kay

    private const string Kay = "LOOTA_BOSS_54p", KayHero = "LOOTA_BOSS_54h";

    private static int KayTurn(Game g) => g.Player2.Hero.HeroPower[GameTag.TAG_SCRIPT_DATA_NUM_1];

    private static void ToKayTurn(Game g, int turn)
    {
        while (KayTurn(g) < turn) { End(g); End(g); }
        Verify(g.CurrentPlayer == g.Player2 && KayTurn(g) == turn, "fixture: Kay's turn " + turn);
        Clear(g.Player2);
        Mana(g.Player2);
    }

    private static void KayIdleIsPolicy()
    {
        var g = Fight(Kay, KayHero);
        var boss = g.Player2;
        Verify(KayTurn(g) == 1, "fixture: Kay's first turn, counted " + KayTurn(g));
        Verify(!EncounterRules.PlaysNoCards(boss), "a room rule blocks Kay's hand (her idle turns are her AI's)");
        var yeti = Hand(boss, Yeti);
        Verify(Plays(boss, yeti), "Kay's Yeti is not a legal play on her first turn");
        var play = boss.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source == yeti);
        Verify(!DungeonRunEncounters.BossWouldUse(play), "Kay's AI plays a card on her first turn");
        Verify(boss.Options().Where(t => t.PlayerTaskType != PlayerTaskType.PLAY_CARD).All(DungeonRunEncounters.BossWouldUse), "Kay's AI declines a non-play option");
        ToKayTurn(g, DungeonRunEncounters.KayFirstActiveTurn - 1);
        var fifth = Hand(boss, Yeti);
        Verify(Plays(boss, fifth) && boss.Options().Where(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD).All(t => !DungeonRunEncounters.BossWouldUse(t)),
            "on her fifth turn Kay's AI plays a card, or the play is not legal");
        ToKayTurn(g, DungeonRunEncounters.KayFirstActiveTurn);
        var sixth = Hand(boss, Yeti);
        Verify(Plays(boss, sixth) && boss.Options().Where(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD).All(DungeonRunEncounters.BossWouldUse),
            "from her sixth turn Kay's AI still declines her plays");
        Verify(g.Process(boss.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source == sixth)) && sixth.Zone == boss.BoardZone, "the sixth-turn play failed");
    }

    private static void KayFairView()
    {
        var pilot = new GoldenPilot(NpcCatalog.All[0]);
        FairBotState View(Game game, Controller c) => pilot.Options.FairViewFactory(game, c.PlayerId, 71, DeckStyle.Tempo);
        bool PlaysIn(FairBotState view) => view.Actions.Any(a => a.Type == PlayerTaskType.PLAY_CARD) && view.OrderedActions.Any(a => a.Type == PlayerTaskType.PLAY_CARD);

        var g = Fight(Kay, KayHero);
        Hand(g.Player2, Yeti);
        Verify(!PlaysIn(View(g, g.Player2)), "the boss's fair view keeps Kay's play on her first turn");
        Verify(View(g, g.Player2).Actions.Any(a => a.Type == PlayerTaskType.END_TURN), "the boss's fair view lost END_TURN");
        // The run player holding Kay's power is not the encounter boss: its plays stay.
        var player = g.Player1;
        End(g);
        new ReplaceHeroPower(Cards.FromId(Kay)).Process(g, player, player.Hero, null);
        Clear(player); Mana(player);
        var mine = Hand(player, Yeti);
        Verify(Plays(player, mine) && PlaysIn(View(g, player)), "the run player holding Idle lost a play in its fair view");
        End(g);
        ToKayTurn(g, DungeonRunEncounters.KayFirstActiveTurn);
        Hand(g.Player2, Yeti);
        Verify(PlaysIn(View(g, g.Player2)), "the boss's fair view drops Kay's play on her sixth turn");
    }

    // The clock-cut path (FastFinish.Choose) reads the real game's list, not the fair view's, and filters it with BossDeclines.
    private static void KayFastFinish()
    {
        var pilot = new GoldenPilot(NpcCatalog.All[0]);
        FairBotState View(Game game, Controller c) => pilot.Options.FairViewFactory(game, c.PlayerId, 71, DeckStyle.Tempo);
        BotAction[] Legal(Controller c) => c.Options().Select(BotAction.From).ToArray();
        BotAction PlayOf(Controller c, IPlayable card) =>
            BotAction.From(c.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source == card));

        var g = Fight(Kay, KayHero);
        var boss = g.Player2;
        var yeti = Hand(boss, Yeti);
        var view = View(g, boss);
        Verify(view.BossDeclines(PlayOf(boss, yeti)), "BossDeclines keeps Kay's Yeti play on her first turn");
        Verify(!view.BossDeclines(BotAction.From(boss.Options().First(t => t.PlayerTaskType == PlayerTaskType.END_TURN))), "BossDeclines declines END_TURN");
        var first = FastFinish.Choose(view, Legal(boss), out string firstKind);
        Verify(first == null || first.Type != PlayerTaskType.PLAY_CARD, $"FastFinish plays a card of Kay's on her first turn ({firstKind}: {first})");
        // The run player holding Kay's power is not the encounter boss: its plays are never declined.
        var player = g.Player1;
        End(g);
        new ReplaceHeroPower(Cards.FromId(Kay)).Process(g, player, player.Hero, null);
        Clear(player); Mana(player);
        var mine = Hand(player, Yeti);
        Verify(!View(g, player).BossDeclines(PlayOf(player, mine)), "BossDeclines declines a play of the run player holding Idle");
        End(g);
        ToKayTurn(g, DungeonRunEncounters.KayFirstActiveTurn);
        var sixth = Hand(boss, Yeti);
        var later = View(g, boss);
        Verify(!later.BossDeclines(PlayOf(boss, sixth)), "BossDeclines declines Kay's play on her sixth turn");
        var pick = FastFinish.Choose(later, Legal(boss), out string kind);
        Verify(kind == FastFinish.Mana && pick != null && pick.Type == PlayerTaskType.PLAY_CARD && pick.Source == sixth.Id,
            $"FastFinish does not play Kay's Yeti on her sixth turn ({kind}: {pick})");
    }

    // ------------------------------------------------------------------ family 10

    private static void Family10NoOps()
    {
        var wolf = Fight("GILA_BOSS_20p", "GILA_BOSS_20h");
        Hand(wolf.Player2, Fireball);
        OfferedDeclined(wolf, "Guttural Howl with no minion in hand");
        Hand(wolf.Player2, Yeti);
        OfferedUsed(wolf, "Guttural Howl with a minion in hand");

        var niira = Fight("GILA_BOSS_32p", "GILA_BOSS_32h");
        OfferedDeclined(niira, "Unstable Growth with no minion");
        Summon(niira.Player1, Yeti);
        OfferedUsed(niira, "Unstable Growth with a minion");

        var havnixx = Fight("GILA_BOSS_34p", "GILA_BOSS_34h");
        OfferedUsed(havnixx, "Devour Soul above 1 Health");
        var hero = havnixx.Player1.Hero;
        hero.Damage = hero.Health + hero.Damage - 1;
        Verify(hero.Health == 1, "fixture: the run hero at 1 Health");
        OfferedDeclined(havnixx, "Devour Soul at 1 Health");

        foreach (var (power, heroId) in new[] { ("GILA_BOSS_37p", "GILA_BOSS_37h"), ("GILA_BOSS_38p", "GILA_BOSS_38h") })
        {
            var g = Fight(power, heroId);
            OfferedUsed(g, power + " with hand room");
            FillHand(g.Player2);
            OfferedDeclined(g, power + " with a full hand");
        }
    }

    private static void Nab()
    {
        var g = Fight("GILA_BOSS_26p", "GILA_BOSS_26h", shrine: Shrine);
        var shrine = ShrineRules.Of(g.Player1).FirstOrDefault();
        Verify(shrine != null && !shrine.IsDormant, "fixture: the run player's awake shrine");
        var theirs = Summon(g.Player1, Yeti);
        var own = Summon(g.Player2, Yeti);
        var targets = Targets(g.Player2);
        Verify(targets.Contains(theirs) && targets.Contains(shrine) && !targets.Contains(own), "Nab's targets are not the enemy minions: " + targets.Count);
        Verify(AimsAt(g, theirs) && !AimsAt(g, shrine), "the boss's AI aims Nab at the shrine, or not at the Yeti");
        FillBoard(g.Player2);
        var full = Targets(g.Player2);
        Verify(full.Contains(theirs), "Nab is not offered on a full board (retail has no slot requirement)");
        OfferedDeclined(g, "Nab on a full board");
        Verify(g.Process(Powers(g.Player2).First(t => t.ActionTarget == theirs)) && theirs.Zone == g.Player1.BoardZone && g.Player2.UsedMana == 2,
            "the use on a full board took the minion or was not paid");
    }

    private static void Infatuation()
    {
        var g = Fight("GILA_BOSS_29p", "GILA_BOSS_29h");
        Summon(g.Player1, Yeti);
        OfferedDeclined(g, "Infatuation with nothing to take");
        Summon(g.Player1, Wisp);
        OfferedUsed(g, "Infatuation with a 1-Attack enemy minion");
        FillBoard(g.Player2);
        NotOffered(g, "Infatuation with a full board");
    }

    private static void Family10Targets()
    {
        var g = Fight("GILA_BOSS_35p", "GILA_BOSS_35h");
        var thirsty = Summon(g.Player2, Yeti);
        var drinker = Summon(g.Player2, Yeti);
        drinker.HasLifeSteal = true;
        Verify(Targets(g.Player2).Contains(drinker) && Targets(g.Player2).Contains(thirsty), "Bloodthirst cannot aim at a Lifesteal minion");
        Verify(AimsAt(g, thirsty) && !AimsAt(g, drinker), "the boss's AI aims Bloodthirst at the Lifesteal minion, or not at the other");

        var kiss = Fight("GILA_BOSS_36p", "GILA_BOSS_36h");
        Summon(kiss.Player2, Yeti);
        NotOffered(kiss, "Witch's Kiss with only the boss's own minion");
        Summon(kiss.Player1, Yeti);
        OfferedUsed(kiss, "Witch's Kiss with an enemy minion");
    }

    private static void Amalgamate()
    {
        var g = Fight("GILA_BOSS_27p", "GILA_BOSS_27h");
        var card = Hand(g.Player2, "GILA_BOSS_27t");
        Verify(!Plays(g.Player2, card), "Amalgamate is playable with no minion on a board");
        Summon(g.Player1, Yeti);
        Verify(Plays(g.Player2, card), "Amalgamate is not playable with a minion on a board");
    }

    // ------------------------------------------------------------------ family 11

    private static void Family11NoOps()
    {
        var bark = Fight("GILA_BOSS_40p", "GILA_BOSS_40h");
        var yeti = Summon(bark.Player1, Yeti);
        Verify(AimsAt(bark, yeti), "Grafted Bark with hand room: the AI does not aim it at a Yeti");
        FillHand(bark.Player2);
        OfferedDeclined(bark, "Grafted Bark with a full hand");

        var fittest = Fight("GILA_BOSS_41p", "GILA_BOSS_41h");
        Summon(fittest.Player2, Yeti);
        OfferedDeclined(fittest, "Survival of the Fittest with no enemy minion");
        Summon(fittest.Player1, Yeti);
        OfferedUsed(fittest, "Survival of the Fittest with a minion on each board");

        var bulldoze = Fight("GILA_BOSS_42p", "GILA_BOSS_42h");
        Summon(bulldoze.Player1, Yeti);
        bulldoze.Player2.Hero.Armor = 0;
        OfferedDeclined(bulldoze, "Bulldoze with no Armor");
        bulldoze.Player2.Hero.Armor = 5;
        OfferedUsed(bulldoze, "Bulldoze with Armor and a minion");
        Kill(bulldoze, bulldoze.Player1.BoardZone.Single());
        OfferedDeclined(bulldoze, "Bulldoze with Armor and no minion");

        var grave = Fight("GILA_BOSS_43p", "GILA_BOSS_43h");
        Summon(grave.Player1, Yeti);
        OfferedDeclined(grave, "Grave Mistake with no Deathrattle minion");
        Summon(grave.Player1, Leper);
        OfferedUsed(grave, "Grave Mistake with a Deathrattle minion");

        var taxes = Fight("GILA_BOSS_51p", "GILA_BOSS_51h");
        Summon(taxes.Player2, Yeti);
        OfferedDeclined(taxes, "Death and Taxes with no enemy minion");
        Summon(taxes.Player1, Yeti);
        OfferedUsed(taxes, "Death and Taxes with an enemy minion");

        var beast = Fight("GILA_BOSS_52p2", "GILA_BOSS_52h2");
        Summon(beast.Player1, Yeti);
        OfferedDeclined(beast, "Beast Within with no own minion");
        Summon(beast.Player2, Yeti);
        OfferedUsed(beast, "Beast Within with an own minion");

        var trees = Fight("GILA_BOSS_54p", "GILA_BOSS_54h");
        Hand(trees.Player2, Fireball); Hand(trees.Player2, Wisp);
        OfferedDeclined(trees, "One with the Trees with no minion that costs (1) or more in hand");
        Hand(trees.Player2, Yeti);
        OfferedUsed(trees, "One with the Trees with a Yeti in hand");

        var wisps = Fight("GILA_BOSS_55p", "GILA_BOSS_55h");
        OfferedUsed(wisps, "Unfinished Business with room");
        FillBoard(wisps.Player2);
        OfferedDeclined(wisps, "Unfinished Business on a full board");

        foreach (var (power, heroId) in new[] { ("GILA_BOSS_57p", "GILA_BOSS_57h"), ("GILA_BOSS_62p", "GILA_BOSS_62h") })
        {
            var g = Fight(power, heroId);
            OfferedDeclined(g, power + " with no minion");
            Summon(g.Player1, Yeti);
            OfferedUsed(g, power + " with a minion");
        }
    }

    private static void Family11Targets()
    {
        var soot = Fight("GILA_BOSS_52p", "GILA_BOSS_52h");
        var plain = Summon(soot.Player2, Yeti);
        var hidden = Summon(soot.Player2, Yeti);
        hidden.HasStealth = true;
        Verify(Targets(soot.Player2).Contains(hidden) && Targets(soot.Player2).Contains(plain), "Soot Up cannot aim at a Stealthed minion");
        Verify(AimsAt(soot, plain) && !AimsAt(soot, hidden), "the boss's AI aims Soot Up at the Stealthed minion, or not at the other");

        var grum = Fight("GILA_BOSS_58p", "GILA_BOSS_58h");
        var theirs = Summon(grum.Player1, Yeti);
        var own = Summon(grum.Player2, Yeti);
        while (!grum.Player1.DeckZone.IsFull) grum.Player1.DeckZone.Add(Entity.FromCard(grum.Player1, Cards.FromId(Yeti)));
        Verify(Targets(grum.Player2).Contains(theirs) && Targets(grum.Player2).Contains(own), "Terrify cannot aim at a minion whose owner's deck is full");
        Verify(AimsAt(grum, own) && !AimsAt(grum, theirs), "the boss's AI aims Terrify at a minion whose owner's deck is full, or not at the other");

        var face = Fight("GILA_BOSS_56p", "GILA_BOSS_56h");
        var mine = Summon(face.Player2, Yeti);
        Summon(face.Player1, Yeti);
        Verify(Targets(face.Player2).Count == 1 && Targets(face.Player2)[0] == mine, "A New Face aims at an enemy minion");
    }

    private static void ShallowGraves()
    {
        var g = Fight("GILA_BOSS_57p", "GILA_BOSS_57h");
        var card = Hand(g.Player2, "GILA_BOSS_57t");
        Verify(!Plays(g.Player2, card), "Shallow Graves is playable before any minion died");
        Kill(g, Summon(g.Player1, Yeti));
        Verify(!Plays(g.Player2, card), "Shallow Graves is playable after only an enemy minion died");
        Kill(g, Summon(g.Player2, Yeti));
        Verify(Plays(g.Player2, card), "Shallow Graves is not playable after a friendly minion died");
    }

    // ------------------------------------------------------------------ family 12

    private static void Hypnotize()
    {
        var g = Fight("GILA_BOSS_64p", "GILA_BOSS_64h");
        Clear(g.Player1);
        OfferedDeclined(g, "Hypnotize with both hands empty");
        Hand(g.Player1, Yeti);
        OfferedUsed(g, "Hypnotize with a card in the run player's hand");
    }
}
