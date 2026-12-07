using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

// c-retail-uld-run (plan docs/superpowers/plans/2026-12-06-tombs-of-terror-retail.md, Task 12): retail Tombs of Terror fights with the
// fair AI on both sides (c-retail-dal-run's harness for uld-v1.json). Real engine games through the retail setup path (RetailRun.BuildPlan
// -> DungeonRunBossPilot.Build -> DungeonRunSetup.Configure / ApplyAfterStart), the run player through RunPilot (re-planned when the
// relay changes its hero, as c-bosspilot-run does), the game loop of c-bosspilot-run (PlayGame.cs, linked), the harvest and
// RetailProgressRules.RecordFight with the Plague Lord Health store.
//   MODE=finale  Normal: the Chapter V finale, each explorer first (EXPLORERS= narrows them), N runs each, the free powers and
//                signatures (no progress).
//   MODE=plague  Normal: each Plague Lord (LORDS=id,... narrows them) from a round-8 state at the staged Healths 300 / 250 / 150 / 60
//                (HEALTHS= narrows them), the explorer's deck 1 and signature, 50 Health; N fights each, the explorers taken in turn.
//   MODE=runs, MODE=decks, MODE=ties and HEROIC=1 (every mode) need the owner's answers (chunk 6): while a question stops the
//                mode's first fight the harness prints "BLOCKED <id>" and exits 0.
// Common: SEED_BASE (default 5130000); TURN_CAP (default 300) caps a game with no turn limit (a capped game is a failure).
// Expected: RETAIL_RUN faults=0 fallbacks=0 failed=0 blocked=; per fight the run hero's Health (50; a chapter's 15 + 5 per win), the
// boss's Health from the data (Tekahn 300, a Plague Lord its staged Health), its phases' lists, extras and DrawTo, the phases entered in
// order, no Coin, the chapter's twist (when a match rule) and the run's anomaly (the finale: none), the relay's decks and Health, and
// the stored Plague Lord Health after the fight (a loss: the boss's Health left; a win: the start).
static object FromJson(System.Text.Json.JsonElement e)
{
    switch (e.ValueKind)
    {
        case System.Text.Json.JsonValueKind.Object: { var d = new Dictionary<string, object>(); foreach (var p in e.EnumerateObject()) d[p.Name] = FromJson(p.Value); return d; }
        case System.Text.Json.JsonValueKind.Array: { var l = new List<object>(); foreach (var x in e.EnumerateArray()) l.Add(FromJson(x)); return l; }
        case System.Text.Json.JsonValueKind.String: return e.GetString();
        case System.Text.Json.JsonValueKind.Number: return e.TryGetInt64(out long v) ? (object)v : e.GetDouble();
        case System.Text.Json.JsonValueKind.True: return true;
        case System.Text.Json.JsonValueKind.False: return false;
        default: return null;
    }
}
NpcWorldJson.Parser = text => { using var doc = System.Text.Json.JsonDocument.Parse(text); return FromJson(doc.RootElement); };

string Env(string name) => Environment.GetEnvironmentVariable(name) is string v && v.Length > 0 ? v : null;
string[] List(string name) => Env(name)?.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
string root = VerifyPaths.Data;
string R(string f) => File.ReadAllText(Path.Combine(root, f));
var data = DungeonRunData.Parse(R("dungeon-run/run-v1.json"), R("dungeon-run/pool-v1.json"), R("npc/decks-v1.json"), R("dungeon-run/catalog-v1.json"),
    R("dungeon-run/schedule-v1.json"), R("dungeon-run/tavern-v1.json"), R("dungeon-run/encounters-v1.json"));
var retail = RetailAdventureData.Parse(R("retail-adventures/uld-v1.json"), R("dungeon-run/reference/buckets.json"));
var errors = RetailAdventureValidator.Validate(retail, data, _ => true);
if (errors.Count > 0) throw new Exception("uld-v1.json does not validate: " + string.Join(" | ", errors.Take(5)));
var rules = new RetailRun(retail, new DungeonRun(data));
string mode = Env("MODE") ?? "finale";
int n = Env("N") is string ns ? int.Parse(ns) : 1;
bool heroic = Env("HEROIC") == "1";
long seedBase = Env("SEED_BASE") is string sb ? long.Parse(sb) : 5130000;
int harnessCap = Env("TURN_CAP") is string tc ? int.Parse(tc) : 300;
var explorers = retail.Classes.Where(c => List("EXPLORERS") is string[] only ? only.Contains(c.Class) : true).ToList();
var lords = retail.PlagueLords.Encounters.Where(id => List("LORDS") is string[] only ? only.Contains(id) : true).ToList();
var healths = (List("HEALTHS") ?? new[] { "300", "250", "150", "60" }).Select(int.Parse).ToList();
var testBudget = new Budget(6000, 2000, 300, 6, 3, 100, 8, turnSearchSeconds: 6, turnWallSeconds: 8);

int faults = 0, failed = 0, bossFallbacks = 0, playerFallbacks = 0, fights = 0, playerWins = 0, bossWins = 0, caps = 0, ties = 0;
var blocked = new SortedSet<string>(StringComparer.Ordinal);
void Check(bool ok, string what, List<string> problems) { if (!ok) problems.Add(what); }
string Ids(IEnumerable<Card> cards) => string.Join(",", (cards ?? new Card[0]).Select(c => c.Id));
List<string> FreeSignatures(RetailClass c) => c.Signatures.Where(t => t.Condition == RetailAdventureData.SigFree).OrderBy(t => t.Sort).Select(t => t.Card).ToList();

// One fight: its games until it is decided (a fault or a tie restages it; at most 4 games). Returns the G line's fields.
(string Result, int Games, int Turns, int Hp, int BossLeft, int BossStart, int Form, string Heroes, List<string> Problems) Fight(RetailAdventureRecord rec, RetailProgress store)
{
    var s = rec.Run;
    var problems = new List<string>();
    string result = "-", heroesSeen = "";
    int games = 0, turns = 0, hp = 0, left = 0, start = 0, form = 0;
    int wins = s.Wins;
    for (int k = 0; k < 4 && s.Wins == wins && s.Phase == RetailPhase.PreMatch && s.Tavern == null; k++)
    {
        var plan = rules.BuildPlan(s);
        var boss = rules.CurrentBossRow(s);
        bool finale = rules.IsFinale(s);
        var ld = retail.LevelDecks[boss.Id];
        var phases = ld.Phases.OrderBy(p => p.Phase).ToList();
        start = plan.BossHealth;
        // The plan against the data.
        int expectHero = finale ? retail.Finale.ExplorerHealth : retail.Health.Start + retail.Health.PerWin * s.Wins + s.HealthBonus;
        int expectBoss = finale ? phases[0].Health : rules.PlagueHealthOf(s);
        Check(plan.PlayerHeroHealth == expectHero, "plan hero Health " + plan.PlayerHeroHealth + ", not " + expectHero, problems);
        Check(plan.BossHealth == expectBoss, "plan boss Health " + plan.BossHealth + ", not " + expectBoss, problems);
        Check(plan.BossFormStart == rules.PhaseOf(expectBoss) - 1, "form start " + plan.BossFormStart + " at Health " + expectBoss, problems);
        Check(plan.BossForms.Count == phases.Count && phases.Skip(1).Select((p, i) => (p, f: plan.BossForms[i + 1])).All(x =>
                Ids(x.f.Deck) == string.Join(",", RetailRun.DrawPhaseDeck(x.p, s.Heroic)) && Ids(x.f.DrawFirst) == string.Join(",", s.Heroic ? x.p.HeroicExtras : x.p.NormalExtras)
                && x.f.DrawTo == x.p.DrawTo && x.f.HoldOnSet && x.f.Health == x.p.Health),
            "the boss's forms are not its phases' lists, extras and DrawTo", problems);
        Check(plan.NoCoin && plan.NoTurnLimit, "Coin or turn limit on the plan", problems);
        var rulesWanted = new List<string>();
        string twist = retail.ChapterAt(s.Chapter).Twist;
        if (!finale && twist != null && DungeonRunGlobalRules.IsScripted(twist)) rulesWanted.Add(twist);
        if (!finale && s.Anomaly != null) rulesWanted.Add(s.Anomaly);
        Check(plan.GlobalRules.SequenceEqual(rulesWanted), "global rules " + string.Join(",", plan.GlobalRules) + ", not " + string.Join(",", rulesWanted), problems);
        if (finale)
        {
            var relayBad = retail.Classes.Where(c => plan.PlayerRelay.Count(e => e.Hero.Id == c.Hero) != 1
                || plan.PlayerRelay.Where(e => e.Hero.Id == c.Hero).Any(e => e.Health != retail.Finale.ExplorerHealth
                    || Ids(e.Deck) != string.Join(",", retail.Finale.RelayDeckCards[c.Class].Concat(FreeSignatures(c))))).Select(c => c.Class).ToList();
            Check(relayBad.Count == 0 && plan.RelayChoice, "relay entries of " + string.Join(",", relayBad) + " are not 50 Health with the relay deck and free signatures", problems);
        }
        Step9.CloseEscape(plan);
        var pilot = DungeonRunBossPilot.Build(boss, plan, data, runClasses: finale ? retail.Classes.SelectMany(c => c.AllClasses).ToArray() : rules.ExplorerRow(s.Class).AllClasses.ToArray());
        var npcProfile = pilot.Profile.WithBudget(testBudget);
        var golden = new GoldenPilot(npcProfile, pilot.Plan, null, pilot.SecretPrior);
        var cfg = new GameConfig { RandomSeed = RetailRun.MatchSeed(s), Shuffle = true, SkipMulligan = false, History = false, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var game = new Game(cfg);
        game.StartGame();
        if (game.FirstPlayer != game.Player1) throw new Exception("player not first");
        DungeonRunSetup.ApplyAfterStart(game, plan);
        bool coin = new[] { game.Player1, game.Player2 }.Any(c => c.HandZone.Any(x => x.Card.Id == "GAME_005") || c.DeckZone.Any(x => x.Card.Id == "GAME_005"));
        Check(!coin, "The Coin in a hand or deck at the start (retail: no Coin)", problems);
        Check(game.Player1.Hero.Health == expectHero, "the run hero starts at " + game.Player1.Hero.Health + " Health, not " + expectHero, problems);
        Check(game.Player2.Hero.Health == expectBoss, "the boss starts at " + game.Player2.Hero.Health + " Health, not " + expectBoss, problems);
        var prior = RunPilot.BossSecretPrior(plan);
        var pp = RunPilot.Build((s.Class ?? "explorers") + "." + boss.Id, game.Player1.Hero.Card, plan.PlayerDeck.Select(c => c.Id).ToList(), testBudget);
        var playerGolden = new GoldenPilot(pp.Profile, pp.Plan, null, prior);
        rules.BeginMatch(s);
        games++;
        var pchoice = game.Player1.Choice;
        if (pchoice != null && pchoice.ChoiceType == ChoiceType.MULLIGAN)
        {
            var pview = new MulliganView(pchoice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
                false, pp.Deck.CardIds, game.Player2.Hero.Card.Class);
            game.Process(ChooseTask.Mulligan(game.Player1, BotDriver.Mulligan(pview, new DeckPlanMulligan(pp.Plan)).ToList()));
        }
        var choice = game.Player2.Choice;
        if (choice != null)
        {
            var view = new MulliganView(choice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
                false, pilot.Deck.CardIds, game.Player1.Hero.Card.Class);
            game.Process(ChooseTask.Mulligan(game.Player2, BotDriver.Mulligan(view, new DeckPlanMulligan(pilot.Plan)).ToList()));
        }
        if (game.Step != Step.MAIN_ACTION) game.MainBegin();
        var bossSide = new FairSide(game, game.Player2.PlayerId, pilot.Deck.Style, golden, npcProfile, boss.Id);
        var playerSide = new FairSide(game, game.Player1.PlayerId, pp.Deck.Style, playerGolden, pp.Profile, "player " + boss.Id);
        string hero = game.Player1.Hero.Card.Id;
        var heroes = new List<string> { hero };
        PlayerTask Player()
        {
            // The relay changed the run player's hero: the pilot follows the cards it now holds.
            if (game.Player1.Hero.Card.Id != hero)
            {
                hero = game.Player1.Hero.Card.Id;
                heroes.Add(hero);
                var ids = game.Player1.DeckZone.Concat(game.Player1.HandZone).Select(c => c.Card.Id).ToList();
                var np = RunPilot.Replan((s.Class ?? "explorers") + "." + heroes.Count, game.Player1.Hero.Card, ids, testBudget);
                playerSide.Golden = new GoldenPilot(np.Profile, np.Plan, null, prior);
                playerSide.Profile = np.Profile;
            }
            return playerSide.Decide();
        }
        int cap = Math.Min(plan.TurnLimit, harnessCap);
        try { PlayGame.Loop(game, cap, bossSide.Decide, Player, null, actionLimit: 15 * Math.Max(100, cap)); }
        finally { bossFallbacks += bossSide.Fallbacks; playerFallbacks += playerSide.Fallbacks; }
        turns += game.Turn;
        string r = game.State != State.COMPLETE ? "turn-cap" : game.Player2.PlayState == PlayState.WON ? "boss" : game.Player1.PlayState == PlayState.WON ? "player" : "tie";
        var end = DungeonRunSetup.Harvest(game);
        var harvest = DungeonRunSetup.HarvestResult(game);
        // The phases entered in order: one form change per phase from the start form to the end form (R7: a hit over two thresholds enters both).
        Check(end.BossForm >= plan.BossFormStart && end.BossFormChanges == end.BossForm - plan.BossFormStart,
            "phases: start form " + plan.BossFormStart + ", end form " + end.BossForm + ", changes " + end.BossFormChanges, problems);
        if (finale) Check(heroes.All(h => retail.Classes.Any(c => c.Hero == h)) && heroes.Distinct().Count() == heroes.Count, "relay heroes " + string.Join(",", heroes), problems);
        if (r == "turn-cap") problems.Add("the game reached the harness cap of " + cap + " turns");
        var outcome = r == "player" ? DungeonRunOutcome.Win : r == "turn-cap" ? DungeonRunOutcome.TurnLimit : r == "tie" ? DungeonRunOutcome.Tie : DungeonRunOutcome.Loss;
        int chapter = s.Chapter;
        var record = RetailProgressRules.RecordFight(rules, rec, outcome, harvest, end, null, store);
        foreach (var note in record.Notes) problems.Add("refused: " + note);
        var row = store.PlagueHealth.FirstOrDefault(h => h.Chapter == chapter);
        if (finale) Check(record.Plague == null && store.PlagueHealth.Count == 0, "the finale stored a Plague Lord Health", problems);
        else if (outcome == DungeonRunOutcome.Win) Check(row?.Health == retail.PlagueLords.NormalStart && s.Phase == RetailPhase.Won, "a won Plague Lord fight did not store the start or win the run", problems);
        else if (outcome != DungeonRunOutcome.Tie) Check(row?.Health == Math.Max(1, end.BossRemainingHealth) && s.Phase == RetailPhase.Lost,
            "a lost Plague Lord fight stored " + (row?.Health.ToString() ?? "nothing") + ", not " + Math.Max(1, end.BossRemainingHealth), problems);
        else Check(s.Phase == RetailPhase.PreMatch && s.Wins == wins, "a tie was not a retry", problems);
        hp = Math.Max(0, game.Player1.Hero.Health); left = end.BossRemainingHealth; form = end.BossForm;
        heroesSeen = string.Join(">", heroes);
        result = r;
    }
    if (s.Wins == wins && s.Phase == RetailPhase.PreMatch && s.Tavern == null) problems.Add("the fight was not decided in 4 games");
    return (result, games, turns, hp, left, start, form, heroesSeen, problems);
}

void Play(string head, RetailAdventureRecord rec, RetailProgress store)
{
    var s = rec.Run;
    string boss = rules.CurrentBoss(s);
    var sw = Stopwatch.StartNew();
    string line;
    fights++;
    try
    {
        var f = Fight(rec, store);
        switch (f.Result) { case "player": playerWins++; break; case "boss": bossWins++; break; case "turn-cap": caps++; break; case "tie": ties++; break; }
        failed += f.Problems.Count;
        foreach (string p in f.Problems) Console.Error.WriteLine($"  CHECK {head} {boss}: {p}");
        line = $"result={f.Result} games={f.Games} turns={f.Turns} hp={f.Hp} boss={f.BossLeft}/{f.BossStart} form={f.Form} heroes={f.Heroes} stored={string.Join(",", store.PlagueHealth.Select(h => h.Chapter + ":" + h.Health))} checks={(f.Problems.Count == 0 ? "ok" : "FAIL" + f.Problems.Count)}";
    }
    catch (Exception e) { faults++; line = "result=FAULT " + e.GetType().Name + ": " + e.Message.Split('\n')[0]; }
    Console.WriteLine($"G {head} ch={s.Chapter}{(s.Heroic ? "H" : "")} explorer={s.Class ?? "-"} boss={boss} deck={s.Deck.Count} anomaly={s.Anomaly ?? "-"} {line} {sw.ElapsedMilliseconds / 1000.0,6:F1}s");
}

RetailAdventureRecord Rec(RetailRunState s) => new RetailAdventureRecord { Adventure = retail.Id, Mode = s.Heroic ? retail.Heroic.ModeId : retail.ModeId, Run = s };
RetailRunState ChapterRun(RetailClass c, int chapter, long seed) =>
    rules.NewTombsRun(c.Class, chapter, c.Decks.OrderBy(d => d.Sort).First().DeckId, null, FreeSignatures(c)[0], heroic, null, seed);
// The question that stops a mode's first fight, or null.
string FirstBlock(RetailRunState s) { string q = rules.Blocked(s); if (q != null) { blocked.Add(q); Console.WriteLine("BLOCKED " + q + " (mode " + mode + (heroic ? ", Heroic" : "") + ")"); } return q; }

switch (mode)
{
    case "finale":
        if (FirstBlock(rules.NewFinaleRun(heroic, explorers[0].Class, null, seedBase)) != null) break;
        foreach (var c in explorers)
            for (int g = 0; g < n; g++)
            {
                var rec = Rec(rules.NewFinaleRun(heroic, c.Class, null, seedBase + 1000L * retail.Classes.IndexOf(c) + g));
                Play($"mode=finale g={g} first={c.Class}", rec, rec.Progress);
            }
        break;
    case "plague":
    {
        var first = ChapterRun(explorers[0], retail.Chapters.First(ch => ch.FinalBoss == lords[0]).Chapter, seedBase);
        first.Wins = first.Bosses.Count - 1;
        if (FirstBlock(first) != null) break;
        int turn = 0;
        foreach (string lord in lords)
        {
            int chapter = retail.Chapters.First(ch => ch.FinalBoss == lord).Chapter;
            foreach (int health in healths)
                for (int g = 0; g < n; g++)
                {
                    var c = explorers[turn++ % explorers.Count];
                    var rec = Rec(ChapterRun(c, chapter, seedBase + 10000L * chapter + 100L * health + g));
                    var s = rec.Run;
                    s.Wins = s.Bosses.Count - 1;
                    var store = rec.Progress;
                    if (health != retail.PlagueLords.NormalStart) store.PlagueHealth.Add(new RetailPlagueHealth { Chapter = chapter, Health = health });
                    RetailProgressRules.StageIfDue(rules, s, store);
                    if (s.PlagueLordHealth != health) { failed++; Console.Error.WriteLine($"  CHECK mode=plague {lord} {health}: staged {s.PlagueLordHealth}"); }
                    Play($"mode=plague g={g} staged={health}", rec, store);
                }
        }
        break;
    }
    case "runs":
    case "decks":
    case "ties":
    {
        var probe = ChapterRun(explorers[0], 1, seedBase);
        if (FirstBlock(probe) != null) break;
        throw new NotSupportedException("MODE=" + mode + " plays once the owner's answers are in (plan chunk 6, Tasks 16-17); no question blocks it now, so write it there.");
    }
    default: throw new Exception("unknown MODE " + mode);
}

foreach (var kv in SearchTelemetry.Details()) Console.Error.WriteLine($"SWALLOWED {kv.Value} x {kv.Key}");
Console.WriteLine($"retail run harness: mode {mode}, heroic {heroic}, explorers {explorers.Count}, n {n}, seed base {seedBase}");
Console.WriteLine($"fights {fights}, player wins {playerWins}, boss wins {bossWins}, turn caps {caps}, ties {ties}, swallowed leaf exceptions {SearchTelemetry.SwallowedLeafErrors}");
Console.WriteLine($"RETAIL_RUN faults={faults} fallbacks={bossFallbacks + playerFallbacks} failed={failed} blocked={string.Join(",", blocked)}");
return faults + failed + bossFallbacks + playerFallbacks + SearchTelemetry.SwallowedLeafErrors;
