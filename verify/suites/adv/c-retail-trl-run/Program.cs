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

// c-retail-trl-run (plan docs/superpowers/plans/2026-12-05-rumble-run-retail.md, Task 8): whole retail Rumble Runs with the fair AI
// on both sides (c-retail-gil-run's harness for trl-v1.json). Real engine games through the retail setup path (RetailRun.BuildPlan
// -> DungeonRunBossPilot.Build -> DungeonRunSetup.Configure / ApplyAfterStart), the boss as in the encounter harness, the run player
// through RunPilot, the game loop of c-bosspilot-run (PlayGame.cs, linked), the harvest reported as LocalLadder reports it and
// RetailProgressRules.RecordFight.
//   MODE=runs   N runs per shrine (SHRINES=id,... narrows them): each run (RetailRun.NewShrineRun) is walked end to end; every
//               fight is played, and the run player takes offer 0, then the next offer in turn (k mod the offer's size, k
//               counting the picks). One G line per fight, one R line per run (shrine, wins, end phase, deck size, next offer).
//   MODE=decks  every champion's deck of every round rule (rounds 1, 3, 4, 5 and 6: low-draw, med-draw, med-no-round5, med, high;
//               CHAMPIONS=id,... narrows them), one game each, against the first shrine (data order) of a class other than the
//               champion's, the classes taken in turn so each class's first shrine starter plays.
//   MODE=ties   N fights at round 3 (a drawn deck) per shrine of SHRINES (default: the nine low shrines): the first game is
//               recorded as a tie (owner Q1: retried), the retry is played; the retried plan's boss deck, boss shrine and Health
//               are the tie's, its match seed a fresh one (tie.deal, Open O5, provisional).
// Common: SEED_BASE (default 4320000).
// Expected: RETAIL_RUN faults=0 fallbacks=0 failed=0; per fight Rikkar's Health 20 +5 per win, the boss's 10 x round, its Mana
// bonus 1 in round 7 and 2 in round 8, both shrines on the board at the run player's first turn (TRLA_804: two), no Coin.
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
var retail = RetailAdventureData.Parse(R("retail-adventures/trl-v1.json"), R("dungeon-run/reference/buckets.json"));
var errors = RetailAdventureValidator.Validate(retail, data, _ => true);
if (errors.Count > 0) throw new Exception("trl-v1.json does not validate: " + string.Join(" | ", errors.Take(5)));
var rules = new RetailRun(retail, new DungeonRun(data));
string mode = Env("MODE") ?? "runs";
int n = Env("N") is string ns ? int.Parse(ns) : 1;
long seedBase = Env("SEED_BASE") is string sb ? long.Parse(sb) : 4320000;
var shrines = retail.Shrines.Where(x => List("SHRINES") is string[] only ? only.Contains(x.Id) : mode != "ties" || x.Tier == RetailAdventureData.TierLow).ToList();
var testBudget = new Budget(6000, 2000, 300, 6, 3, 100, 8, turnSearchSeconds: 6, turnWallSeconds: 8);

int faults = 0, failed = 0, bossFallbacks = 0, playerFallbacks = 0, fights = 0, playerWins = 0, bossWins = 0, caps = 0, ties = 0, forcedTies = 0;
int deepest = 0;
void Check(bool ok, string what, List<string> problems) { if (!ok) problems.Add(what); }

// One fight: the round's games until it is decided (a fault or a tie restages the round; at most 4 games). forceTie: the first
// game is recorded as a tie, whatever it ended as. Returns the G line's fields.
(string Result, int Games, int Turns, int Hp, int HpStart, int BossLeft, int BossStart, List<string> Problems) Fight(RetailAdventureRecord rec, bool forceTie = false)
{
    var s = rec.Run;
    var problems = new List<string>();
    string result = "-"; int games = 0, turns = 0, hp = 0, hpStart = 0, left = 0, start = 0;
    int wins = s.Wins, round = s.Wins + 1;
    List<string> firstDeck = null; string firstShrine = null; int firstSeed = 0;
    for (int k = 0; k < 4 && s.Wins == wins && s.Phase == RetailPhase.PreMatch; k++)
    {
        var plan = rules.BuildPlan(s);
        var boss = rules.CurrentBossRow(s);
        int cap = Step9.TurnCap(plan);
        start = plan.BossHealth;
        int expectHero = retail.Health.Start + retail.Health.PerWin * s.Wins;
        Check(plan.PlayerHeroHealth == expectHero, "plan hero Health " + plan.PlayerHeroHealth + ", not " + expectHero, problems);
        Check(plan.BossHealth == 10 * round, "plan boss Health " + plan.BossHealth + ", not " + 10 * round, problems);
        Check(plan.BossStartManaBonus == (round == 7 ? 1 : round == 8 ? 2 : 0), "boss mana bonus " + plan.BossStartManaBonus + " in round " + round, problems);
        Check(plan.EncounterId == boss.Id && plan.EncounterDeck, "plan is not the boss row's", problems);
        Check(plan.PlayerShrine == s.Shrine && plan.BossShrine != null && plan.BossShrine == rules.BossShrine(s), "plan shrines " + plan.PlayerShrine + " / " + plan.BossShrine, problems);
        var bossDeck = plan.BossDeck.Select(c => c.Id).ToList();
        if (firstDeck == null) { firstDeck = bossDeck; firstShrine = plan.BossShrine; firstSeed = RetailRun.MatchSeed(s); }
        else
        {
            // A restaged round (a tie's retry, a fault): the same boss deck card for card and the same boss shrine; a retried tie
            // deals from a fresh match seed (tie.deal reshuffle, Open O5 provisional).
            Check(bossDeck.SequenceEqual(firstDeck) && plan.BossShrine == firstShrine, "the restaged round's boss deck or shrine changed", problems);
            if (s.TieIndex > 0) Check(RetailRun.MatchSeed(s) != firstSeed, "the retried tie kept its match seed", problems);
        }
        var pilot = DungeonRunBossPilot.Build(boss, plan, data, runClasses: new[] { s.Class });
        var npcProfile = pilot.Profile.WithBudget(testBudget);
        var golden = new GoldenPilot(npcProfile, pilot.Plan, null, pilot.SecretPrior);
        var cfg = new GameConfig { RandomSeed = RetailRun.MatchSeed(s), Shuffle = true, SkipMulligan = false, History = false, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var game = new Game(cfg);
        game.StartGame();
        if (game.FirstPlayer != game.Player1) throw new Exception("player not first");
        // Retail (research section 6): nobody gets The Coin; the boss's four opening cards are its own, all in its mulligan.
        Check(plan.NoCoin && game.Player2.HandZone.Count == 4 + cfg.Player2OpeningHandBonus
            && game.Player2.Choice?.Choices.Count == game.Player2.HandZone.Count, "the boss starts with " + game.Player2.HandZone.Count + " cards", problems);
        DungeonRunSetup.ApplyAfterStart(game, plan);
        bool coin = new[] { game.Player1, game.Player2 }.Any(c => c.HandZone.Any(x => x.Card.Id == "GAME_005") || c.DeckZone.Any(x => x.Card.Id == "GAME_005"));
        Check(!coin, "The Coin in a hand or deck at the start (retail: no Coin)", problems);
        hpStart = game.Player1.Hero.Health;
        Check(hpStart == expectHero, "Rikkar starts at " + hpStart + " Health, not " + expectHero, problems);
        Check(game.Player2.Hero.Health == 10 * round, "the boss starts at " + game.Player2.Hero.Health + " Health, not " + 10 * round, problems);
        var prior = RunPilot.BossSecretPrior(plan);
        var pp = RunPilot.Build(s.Class + "." + round, game.Player1.Hero.Card, plan.PlayerDeck.Select(c => c.Id).ToList(), testBudget);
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
        // Both shrines land after the mulligans (the engine's timing, Open O2): on the board at the run player's first turn.
        Check(game.CurrentPlayer == game.Player1 && ShrineRules.Of(game.Player1).Count == plan.PlayerShrineCopies && ShrineRules.Of(game.Player2).Count == 1,
            "shrines at the first turn: player " + ShrineRules.Of(game.Player1).Count + " (expected " + plan.PlayerShrineCopies + "), boss " + ShrineRules.Of(game.Player2).Count, problems);
        var bossSide = new FairSide(game, game.Player2.PlayerId, pilot.Deck.Style, golden, npcProfile, boss.Id);
        var playerSide = new FairSide(game, game.Player1.PlayerId, pp.Deck.Style, playerGolden, pp.Profile, "player " + boss.Id);
        try { PlayGame.Loop(game, cap, bossSide.Decide, playerSide.Decide, null, actionLimit: 15 * Math.Max(100, cap)); }
        finally { bossFallbacks += bossSide.Fallbacks; playerFallbacks += playerSide.Fallbacks; }
        turns += game.Turn;
        string r = game.State != State.COMPLETE ? "turn-cap" : game.Player2.PlayState == PlayState.WON ? "boss" : game.Player1.PlayState == PlayState.WON ? "player" : "tie";
        var end = DungeonRunSetup.Harvest(game);
        var outcome = r == "player" ? DungeonRunOutcome.Win : r == "turn-cap" ? DungeonRunOutcome.TurnLimit : r == "tie" ? DungeonRunOutcome.Tie : DungeonRunOutcome.Loss;
        bool forced = forceTie && k == 0;
        if (forced) { outcome = DungeonRunOutcome.Tie; r = "forced-tie(" + r + ")"; forcedTies++; }
        int deckBefore = s.Deck.Count;
        var record = RetailProgressRules.RecordFight(rules, rec, outcome, forced ? null : game.RunResult, forced ? null : end, null);
        foreach (var note in record.Notes) problems.Add("refused: " + note);
        if (outcome == DungeonRunOutcome.Tie)
            Check(s.Phase == RetailPhase.PreMatch && s.Wins == wins && s.Deck.Count == deckBefore && !record.RunEnded, "a tie was not a retry of the round", problems);
        else if (outcome == DungeonRunOutcome.Win)
        {
            int adds = game.RunResult?.Edits.Count(e => e.Op == RunEdit.OpAdd) ?? 0;
            Check(record.Notes.Count > 0 || s.Deck.Count >= deckBefore + adds - (game.RunResult?.Edits.Count(e => e.Op == RunEdit.OpRemove) ?? 0), "a won fight's deck adds did not reach the run deck", problems);
        }
        else Check(s.Deck.Count == deckBefore && s.Phase == RetailPhase.Lost && s.LostTo == boss.Id, "a lost fight changed the run deck or did not end the run", problems);
        hp = Math.Max(0, game.Player1.Hero.Health); left = end.BossRemainingHealth;
        result = r;
    }
    if (s.Wins == wins && s.Phase == RetailPhase.PreMatch) problems.Add("the round was not decided in 4 games");
    return (result, games, turns, hp, hpStart, left, start, problems);
}

// One fight with its G line; false when it faulted (the run cannot go on).
bool Play(string head, RetailAdventureRecord rec, bool forceTie = false)
{
    var s = rec.Run;
    int round = s.Wins + 1, deck = s.Deck.Count;
    string boss = rules.CurrentBoss(s), bossShrine = rules.BossShrine(s);
    var sw = Stopwatch.StartNew();
    string line; bool ok = true;
    fights++;
    try
    {
        var f = Fight(rec, forceTie);
        string last = f.Result.StartsWith("forced-tie", StringComparison.Ordinal) ? "tie" : f.Result;
        switch (last) { case "player": playerWins++; break; case "boss": bossWins++; break; case "turn-cap": caps++; break; case "tie": ties++; break; }
        failed += f.Problems.Count;
        foreach (string p in f.Problems) Console.Error.WriteLine($"  CHECK {head} {boss}: {p}");
        line = $"result={f.Result} games={f.Games} turns={f.Turns} hp={f.Hp}/{f.HpStart} boss={f.BossLeft}/{f.BossStart} checks={(f.Problems.Count == 0 ? "ok" : "FAIL" + f.Problems.Count)}";
    }
    catch (Exception e) { faults++; ok = false; line = "result=FAULT " + e.GetType().Name + ": " + e.Message.Split('\n')[0]; }
    Console.WriteLine($"G {head} shrine={s.Shrine} round={round} boss={boss} bossShrine={bossShrine} deck={deck} passives={string.Join(",", s.Passives)} treasures={string.Join(",", s.Treasures)} {line} {sw.ElapsedMilliseconds / 1000.0,6:F1}s");
    return ok;
}

RetailAdventureRecord Rec(RetailRunState s) => new RetailAdventureRecord { Adventure = "TRL", Mode = retail.ModeId, Run = s };

switch (mode)
{
    case "runs":
        foreach (var x in shrines)
            for (int g = 0; g < n; g++)
            {
                var rec = Rec(rules.NewShrineRun(x.Id, seedBase + 1000L * retail.Shrines.IndexOf(x) + g));
                var s = rec.Run;
                // Owner 2026-12-05 Q2 and the carried-over rules: eight champions of the other classes, no repeats.
                if (s.Bosses.Distinct().Count() != s.Bosses.Count || s.Bosses.Any(b => retail.ChampionClassOf(b) == x.Class))
                {
                    failed++;
                    Console.Error.WriteLine($"  CHECK mode=runs g={g} {x.Id}: bosses {string.Join(",", s.Bosses)}");
                }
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
                    faulted = !Play($"mode=runs g={g}", rec);
                }
                deepest = Math.Max(deepest, s.Wins);
                Console.WriteLine($"R mode=runs g={g} shrine={x.Id} class={s.Class} wins={s.Wins} end={(faulted ? "FAULT" : s.Phase.ToString())} lostTo={s.LostTo ?? "-"} deck={s.Deck.Count}"
                    + $" passives={string.Join(",", s.Passives)} treasures={string.Join(",", s.Treasures)} crowns={string.Join(",", rec.Progress.Crowns)}"
                    + $" cardBack={rec.Progress.CardBackGranted} nextOffer={string.Join(",", rec.Progress.ShrineOffer)}");
            }
        Console.WriteLine($"deepest run: {deepest} wins");
        break;
    case "decks":
    {
        var champions = retail.Champions.Where(p => List("CHAMPIONS") is string[] only ? only.Contains(p.Value) : true).OrderBy(p => p.Value, StringComparer.Ordinal).ToList();
        int turn = 0;
        foreach (var (cls, champion) in champions)
            foreach (int round in new[] { 1, 3, 4, 5, 6 })
            {
                // The classes other than the champion's, in data order, taken in turn: their first shrine (data order).
                var others = retail.Classes.Where(c => c.Class != cls).ToList();
                var playerClass = others[turn++ % others.Count].Class;
                var shrine = retail.ShrinesOf(playerClass).First();
                var rec = Rec(rules.NewShrineRun(shrine.Id, seedBase + 100L * round + retail.Classes.FindIndex(c => c.Class == cls)));
                var s = rec.Run;
                int at = s.Bosses.IndexOf(champion);
                s.Bosses[at] = s.Bosses[round - 1];
                s.Bosses[round - 1] = champion;
                s.Wins = round - 1;
                Play($"mode=decks champion={champion} rule={retail.RoundAt(round).DeckRule}", rec);
            }
        break;
    }
    case "ties":
        foreach (var x in shrines)
            for (int g = 0; g < n; g++)
            {
                var rec = Rec(rules.NewShrineRun(x.Id, seedBase + 2000L + 1000L * retail.Shrines.IndexOf(x) + g));
                rec.Run.Wins = 2;
                Play($"mode=ties g={g}", rec, forceTie: true);
                if (rec.Run.TieIndex == 0 && rec.Run.Wins == 2 && rec.Run.Active)
                {
                    failed++;
                    Console.Error.WriteLine($"  CHECK mode=ties g={g} {x.Id}: the retried round is still open with no tie recorded");
                }
            }
        Console.WriteLine($"forced ties {forcedTies}");
        break;
    default: throw new Exception("unknown MODE " + mode);
}

foreach (var kv in SearchTelemetry.Details()) Console.Error.WriteLine($"SWALLOWED {kv.Value} x {kv.Key}");
Console.WriteLine($"retail run harness: mode {mode}, shrines {shrines.Count}, n {n}, seed base {seedBase}");
Console.WriteLine($"fights {fights}, player wins {playerWins}, boss wins {bossWins}, turn caps {caps}, ties {ties}, swallowed leaf exceptions {SearchTelemetry.SwallowedLeafErrors}");
Console.WriteLine($"RETAIL_RUN faults={faults} fallbacks={bossFallbacks + playerFallbacks} failed={failed}");
return faults + failed + bossFallbacks + playerFallbacks + SearchTelemetry.SwallowedLeafErrors;
