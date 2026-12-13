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
using SabberStoneCore.Tasks.PlayerTasks;

// c-retail-gil-run (plan docs/superpowers/plans/2026-12-05-monster-hunt-retail.md, Task 9): whole retail Monster Hunt runs and the
// Final Challenge with the fair AI on both sides (c-retail-loot-run's harness for gil-v1.json). Real engine games through the retail setup path (RetailRun.BuildPlan -> DungeonRunBossPilot.Build ->
// DungeonRunSetup.Configure / ApplyAfterStart), the boss as in the encounter harness, the run player through RunPilot, the game
// loop of c-bosspilot-run (PlayGame.cs, linked), the harvest reported as LocalLadder reports it and RetailRun.RecordOutcome.
//   MODE=runs   N runs per class (CLASSES=DRUID,... narrows them): each run is walked end to end; every fight is played, and
//               the run player takes offer 0, then the next offer in turn (k mod the offer's size, k counting the picks).
//               One G line per fight, one R line per run (class, wins, end phase, deck size).
//   MODE=decks  every bossDecks boss and every pool boss (BOSSES=id,... narrows them) against every hunter's starter (CLASSES
//               narrows them), one game each, at round 1.
//   MODE=final  N Final Challenge attempts (RetailFinalChallenge): the run player plays a hero card whenever it can, then the AI.
// The run player never presses Temporal Loop (GILA_900p is filtered from its options). Common: SEED_BASE (default 4230000).
// Expected: RETAIL_RUN faults=0 fallbacks=0 failed=0; hero Health per fight 10 +5 per win (doubled by LOOTA_800 Potion of
// Vitality; 20 in the Final Challenge); no Coin at the start of a fight (the boss's 4 cards its own); one form per boss in a run.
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
var retail = RetailAdventureData.Parse(R("retail-adventures/gil-v1.json"), R("dungeon-run/reference/buckets.json"));
var errors = RetailAdventureValidator.Validate(retail, data, _ => true);
if (errors.Count > 0) throw new Exception("gil-v1.json does not validate: " + string.Join(" | ", errors.Take(5)));
var rules = new RetailRun(retail, new DungeonRun(data));
var final = new RetailFinalChallenge(rules);
string mode = Env("MODE") ?? "runs";
int n = Env("N") is string ns ? int.Parse(ns) : 1;
long seedBase = Env("SEED_BASE") is string sb ? long.Parse(sb) : 4230000;
var classes = retail.Classes.Where(c => List("CLASSES") is string[] only ? only.Contains(c.Class) : true).ToList();
var testBudget = new Budget(6000, 2000, 300, 6, 3, 100, 8, turnSearchSeconds: 6, turnWallSeconds: 8);

int faults = 0, failed = 0, bossFallbacks = 0, playerFallbacks = 0, fights = 0, playerWins = 0, bossWins = 0, caps = 0, ties = 0, heroCardsPlayed = 0, loopsPressed = 0;
int deepest = 0;
void Check(bool ok, string what, List<string> problems) { if (!ok) problems.Add(what); }

// One fight: the round's games until it is decided (a fault restages the round; at most 4 games). Returns the G line's fields.
(string Result, int Games, int Turns, int Hp, int HpStart, int BossLeft, int BossStart, List<string> Problems) Fight(RetailRunState s, RetailProgress progress, bool isFinal = false)
{
    var problems = new List<string>();
    string result = "-"; int games = 0, turns = 0, hp = 0, hpStart = 0, left = 0, start = 0;
    int wins = s.Wins;
    for (int k = 0; k < 4 && s.Wins == wins && s.Phase == RetailPhase.PreMatch; k++)
    {
        var plan = isFinal ? final.BuildPlan(s) : rules.BuildPlan(s);
        var boss = rules.CurrentBossRow(s);
        int cap = Step9.TurnCap(plan);
        start = plan.BossHealth;
        int expectHero = isFinal ? retail.FinalChallenge.Health : retail.Health.Start + retail.Health.PerWin * s.Wins;
        Check(plan.PlayerHeroHealth == expectHero, "plan hero Health " + plan.PlayerHeroHealth + ", not " + expectHero, problems);
        Check(plan.BossStartManaBonus == (isFinal || s.Wins == retail.Rounds.Count - 1 ? 2 : 0), "boss mana bonus " + plan.BossStartManaBonus, problems);
        if (isFinal) Check(plan.PlayerHeroCards.Count == 3 && plan.PlayerOpeningPassives.Count == 3, "the Final Challenge plan lacks its hero cards or opening passives", problems);
        Check(plan.EncounterId == boss.Id && plan.EncounterDeck, "plan is not the boss row's", problems);
        var pilot = DungeonRunBossPilot.Build(boss, plan, data, runClasses: new[] { s.Class });
        var npcProfile = pilot.Profile.WithBudget(testBudget);
        var golden = new GoldenPilot(npcProfile, pilot.Plan, null, pilot.SecretPrior);
        var cfg = new GameConfig { RandomSeed = RetailRun.MatchSeed(s), Shuffle = true, SkipMulligan = false, History = false, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var game = new Game(cfg);
        game.StartGame();
        if (game.FirstPlayer != game.Player1) throw new Exception("player not first");
        // Owner 2026-12-05 I1: nobody gets The Coin; the boss's four opening cards are its own, all in its mulligan.
        Check(plan.NoCoin && game.Player2.HandZone.Count == 4 + cfg.Player2OpeningHandBonus
            && game.Player2.Choice?.Choices.Count == game.Player2.HandZone.Count, "the boss starts with " + game.Player2.HandZone.Count + " cards", problems);
        DungeonRunSetup.ApplyAfterStart(game, plan);
        bool coin = new[] { game.Player1, game.Player2 }.Any(c => c.HandZone.Any(x => x.Card.Id == "GAME_005") || c.DeckZone.Any(x => x.Card.Id == "GAME_005"));
        Check(!coin, "The Coin in a hand or deck at the start (retail: no Coin)", problems);
        hpStart = game.Player1.Hero.Health;
        int doubled = s.Passives.Contains("LOOTA_800") ? 2 : 1;
        Check(hpStart == expectHero * doubled, "the run hero starts at " + hpStart + " Health, not " + expectHero * doubled, problems);
        var prior = RunPilot.BossSecretPrior(plan);
        var pp = RunPilot.Build(s.Class + "." + (wins + 1), game.Player1.Hero.Card, plan.PlayerDeck.Select(c => c.Id).ToList(), testBudget);
        var playerGolden = new GoldenPilot(pp.Profile, pp.Plan, null, prior);
        rules.BeginMatch(s);
        games++;
        var pchoice = game.Player1.Choice;
        var pview = new MulliganView(pchoice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
            false, pp.Deck.CardIds, game.Player2.Hero.Card.Class);
        game.Process(ChooseTask.Mulligan(game.Player1, BotDriver.Mulligan(pview, new DeckPlanMulligan(pp.Plan)).ToList()));
        var choice = game.Player2.Choice;
        var view = new MulliganView(choice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
            false, pilot.Deck.CardIds, game.Player1.Hero.Card.Class);
        game.Process(ChooseTask.Mulligan(game.Player2, BotDriver.Mulligan(view, new DeckPlanMulligan(pilot.Plan)).ToList()));
        game.MainBegin();
        var bossSide = new FairSide(game, game.Player2.PlayerId, pilot.Deck.Style, golden, npcProfile, boss.Id);
        var playerSide = new FairSide(game, game.Player1.PlayerId, pp.Deck.Style, playerGolden, pp.Profile, "player " + boss.Id);
        // The run player never presses Temporal Loop (plan Task 9).
        playerSide.Enabled = t => !(t is HeroPowerTask && game.Player1.Hero.HeroPower.Card.Id == "GILA_900p");
        playerSide.OnTask = t => { if (t is HeroPowerTask && game.Player1.Hero.HeroPower.Card.Id == "GILA_900p") loopsPressed++; };
        // The Final Challenge: the run player plays a hero card whenever it can (its own choice is answered by the AI).
        PlayerTask PlayerDecide()
        {
            if (isFinal && game.Player1.Choice == null && game.CurrentPlayer == game.Player1)
            {
                var hero = game.Player1.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Card.Type == CardType.HERO);
                if (hero != null) { heroCardsPlayed++; return hero; }
            }
            return playerSide.Decide();
        }
        try { PlayGame.Loop(game, cap, bossSide.Decide, PlayerDecide, null, actionLimit: 15 * Math.Max(100, cap)); }
        finally { bossFallbacks += bossSide.Fallbacks; playerFallbacks += playerSide.Fallbacks; }
        turns += game.Turn;
        string r = game.State != State.COMPLETE ? "turn-cap" : game.Player2.PlayState == PlayState.WON ? "boss" : game.Player1.PlayState == PlayState.WON ? "player" : "tie";
        var end = DungeonRunSetup.Harvest(game);
        var outcome = r == "player" ? DungeonRunOutcome.Win : r == "turn-cap" ? DungeonRunOutcome.TurnLimit : r == "tie" ? DungeonRunOutcome.Tie : DungeonRunOutcome.Loss;
        int deckBefore = s.Deck.Count;
        var notes = new List<string>();
        if (isFinal) final.RecordOutcome(s, outcome, game.RunResult, end);
        else notes = rules.RecordOutcome(s, outcome, game.RunResult, end);
        foreach (var note in notes) problems.Add("refused: " + note);
        if (outcome == DungeonRunOutcome.Win && !isFinal)
        {
            RetailProgressRules.RecordBossWin(progress, s.Class);
            int adds = game.RunResult?.Edits.Count(e => e.Op == RunEdit.OpAdd) ?? 0;
            Check(notes.Count > 0 || s.Deck.Count >= deckBefore + adds - (game.RunResult?.Edits.Count(e => e.Op == RunEdit.OpRemove) ?? 0), "a won fight's deck adds did not reach the run deck", problems);
        }
        else if (!isFinal) Check(s.Deck.Count == deckBefore, "a lost fight changed the run deck", problems);
        hp = Math.Max(0, game.Player1.Hero.Health); left = end.BossRemainingHealth;
        result = r;
    }
    if (result == "-") problems.Add("the round was not decided in 4 games");
    return (result, games, turns, hp, hpStart, left, start, problems);
}

// One fight with its G line; false when it faulted (the run cannot go on).
bool Play(string head, RetailRunState s, RetailProgress progress, bool isFinal = false)
{
    int round = s.Wins + 1, deck = s.Deck.Count;
    string boss = rules.CurrentBoss(s);
    var sw = Stopwatch.StartNew();
    string line; bool ok = true;
    fights++;
    try
    {
        var f = Fight(s, progress, isFinal);
        switch (f.Result) { case "player": playerWins++; break; case "boss": bossWins++; break; case "turn-cap": caps++; break; case "tie": ties++; break; }
        failed += f.Problems.Count;
        foreach (string p in f.Problems) Console.Error.WriteLine($"  CHECK {head} {boss}: {p}");
        line = $"result={f.Result} games={f.Games} turns={f.Turns} hp={f.Hp}/{f.HpStart} boss={f.BossLeft}/{f.BossStart} checks={(f.Problems.Count == 0 ? "ok" : "FAIL" + f.Problems.Count)}";
    }
    catch (Exception e) { faults++; ok = false; line = "result=FAULT " + e.GetType().Name + ": " + e.Message.Split('\n')[0]; }
    Console.WriteLine($"G {head} class={s.Class} round={round} boss={boss} deck={deck} passives={string.Join(",", s.Passives)} treasures={string.Join(",", s.Treasures)} {line} {sw.ElapsedMilliseconds / 1000.0,6:F1}s");
    return ok;
}

switch (mode)
{
    case "runs":
        for (int ci = 0; ci < classes.Count; ci++)
            for (int g = 0; g < n; g++)
            {
                var cls = classes[ci];
                var s = rules.NewRun(cls.Class, seedBase + 1000L * retail.Classes.IndexOf(cls) + g);
                // Owner 2026-12-05 M7: one form per boss in a run.
                if (s.Bosses.Select(rules.BossOf).Distinct().Count() != s.Bosses.Count)
                {
                    failed++;
                    Console.Error.WriteLine($"  CHECK mode=runs g={g} {cls.Class}: two forms of one boss: {string.Join(",", s.Bosses)}");
                }
                var progress = new RetailProgress();
                int k = 0;
                bool faulted = false;
                while (s.Active && !faulted)
                {
                    if (s.Phase == RetailPhase.Picks)
                    {
                        if (s.PendingTreasure != null) rules.PickTreasure(s, k % s.PendingTreasure.Offered.Count);
                        if (s.PendingLoot.Count > 0) rules.PickLoot(s, k % s.PendingLoot.Count);
                        k++;
                        continue;
                    }
                    faulted = !Play($"mode=runs g={g}", s, progress);
                }
                if (!s.Active) RetailProgressRules.RecordRunEnd(retail, progress, s);
                deepest = Math.Max(deepest, s.Wins);
                Console.WriteLine($"R mode=runs g={g} class={s.Class} wins={s.Wins} end={(faulted ? "FAULT" : s.Phase.ToString())} lostTo={s.LostTo ?? "-"} deck={s.Deck.Count}"
                    + $" passives={string.Join(",", s.Passives)} treasures={string.Join(",", s.Treasures)} crowns={string.Join(",", progress.Crowns)}");
            }
        Console.WriteLine($"deepest run: {deepest} wins");
        break;
    case "decks":
    {
        var bosses = retail.BossDecks.Keys.Concat(retail.Rounds.SelectMany(r => r.Pool.Concat(r.ClassPools.Values.SelectMany(p => p))))
            .Distinct().Where(id => List("BOSSES") is string[] only ? only.Contains(id) : true).OrderBy(id => id, StringComparer.Ordinal).ToList();
        foreach (var id in bosses)
            foreach (var cls in classes)
            {
                var s = rules.NewRun(cls.Class, seedBase + retail.Classes.IndexOf(cls));
                // Round 1 against this boss: an earlier draw of it moves out of the way (no repeats).
                for (int r = 1; r < s.Bosses.Count; r++) if (rules.BossOf(s.Bosses[r]) == rules.BossOf(id)) s.Bosses[r] = s.Bosses[0];
                s.Bosses[0] = id;
                Play($"mode=decks deck={id}", s, new RetailProgress());
            }
        break;
    }
    case "final":
        for (int g = 0; g < n; g++)
        {
            var s = final.NewAttempt(seedBase + 9000 + g);
            bool ok = Play($"mode=final g={g}", s, new RetailProgress(), isFinal: true);
            var fcp = new RetailProgress();
            var grants = s.Phase == RetailPhase.Won || s.Phase == RetailPhase.Lost ? RetailProgressRules.RecordFinalChallengeEnd(retail, fcp, s.Phase == RetailPhase.Won) : new List<RetailGrant>();
            if (s.Phase == RetailPhase.Won && (grants.Count != 1 || grants[0].CardBackId != 131)) { failed++; Console.Error.WriteLine($"  CHECK mode=final g={g}: a win did not grant card back 131 once"); }
            Console.WriteLine($"R mode=final g={g} end={(ok ? s.Phase.ToString() : "FAULT")} grants={string.Join(",", grants.Select(x => x.CardBackId))}");
        }
        Console.WriteLine($"hero cards played {heroCardsPlayed}");
        break;
    default: throw new Exception("unknown MODE " + mode);
}

foreach (var kv in SearchTelemetry.Details()) Console.Error.WriteLine($"SWALLOWED {kv.Value} x {kv.Key}");
Console.WriteLine($"retail run harness: mode {mode}, classes {classes.Count}, n {n}, seed base {seedBase}");
Console.WriteLine($"fights {fights}, player wins {playerWins}, boss wins {bossWins}, turn caps {caps}, ties {ties}, swallowed leaf exceptions {SearchTelemetry.SwallowedLeafErrors}, Temporal Loop presses {loopsPressed}");
failed += loopsPressed;
Console.WriteLine($"RETAIL_RUN faults={faults} fallbacks={bossFallbacks + playerFallbacks} failed={failed}");
return faults + failed + bossFallbacks + playerFallbacks + SearchTelemetry.SwallowedLeafErrors;
