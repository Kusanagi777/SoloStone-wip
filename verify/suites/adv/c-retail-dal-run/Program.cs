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

// c-retail-dal-run (plan docs/superpowers/plans/2026-12-06-dalaran-heist-retail.md, Task 12): whole retail Dalaran Heist runs with the
// fair AI on both sides (c-retail-trl-run's harness for dal-v1.json). Real engine games through the retail setup path (RetailRun.BuildPlan
// -> DungeonRunBossPilot.Build -> DungeonRunSetup.Configure / ApplyAfterStart), the boss as in the encounter harness, the run player
// through RunPilot, the game loop of c-bosspilot-run (PlayGame.cs, linked), the harvest (DungeonRunSetup.HarvestResult: edits, Good
// Food, counters) and RetailProgressRules.RecordFight.
//   MODE=runs   N runs per class and chapter (CLASSES=, CHAPTERS= narrow them; HEROIC=1 plays Heroic): each run
//               (RetailRun.NewHeistRun, deck 1, the basic power) is walked end to end; every fight and tavern visit is played (the
//               visit by the fair AI with the dealt hand, the host never acting), and the run player takes offer 0, then the next
//               in turn (k mod the offer's size). One G line per fight, one V line per visit, one R line per run.
//   MODE=decks  every boss's deck of every level of every chapter in the mode (BOSSES=id,... narrows them; HEROIC=1), one game each,
//               against the first class's deck 1 taken in turn.
//   MODE=bolan  Commander Bolan in Chapter V round 5, each of his five quests forced once (the plan's quests narrowed to it);
//               a completed quest must open his reward, a dead Snapjaw end the run.
//   MODE=ties   N fights at round 3 per class (CLASSES=): the first game is recorded as a tie (owner Q3: retried, reshuffled), the
//               retry is played; the retried plan's boss deck and Health are the tie's, its match seed a fresh one.
// Common: SEED_BASE (default 4380000); ANOMALY=<card> starts every run with that anomaly (default none).
// Expected: RETAIL_RUN faults=0 fallbacks=0 failed=0; per fight the run hero's Health 10 + 5 per win (+ Good Food), the boss's printed
// Health, its Mana bonus by round (1 / 2 / 3 in rounds 6 / 7 / 8, 3 in 9-12), no Coin, the chapter's twist (when a match rule) and
// the run's anomaly in the plan's global rules; Bolan Immune and undamaged.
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
var retail = RetailAdventureData.Parse(R("retail-adventures/dal-v1.json"), R("dungeon-run/reference/buckets.json"));
var errors = RetailAdventureValidator.Validate(retail, data, _ => true);
if (errors.Count > 0) throw new Exception("dal-v1.json does not validate: " + string.Join(" | ", errors.Take(5)));
var rules = new RetailRun(retail, new DungeonRun(data));
string mode = Env("MODE") ?? "runs";
int n = Env("N") is string ns ? int.Parse(ns) : 1;
bool heroic = Env("HEROIC") == "1";
string anomaly = Env("ANOMALY");
long seedBase = Env("SEED_BASE") is string sb ? long.Parse(sb) : 4380000;
var classes = retail.Classes.Where(c => List("CLASSES") is string[] only ? only.Contains(c.Class) : true).ToList();
var chapters = retail.Chapters.Where(c => List("CHAPTERS") is string[] only ? only.Contains(c.Chapter.ToString()) : true).ToList();
var testBudget = new Budget(6000, 2000, 300, 6, 3, 100, 8, turnSearchSeconds: 6, turnWallSeconds: 8);

int faults = 0, failed = 0, bossFallbacks = 0, playerFallbacks = 0, fights = 0, playerWins = 0, bossWins = 0, caps = 0, ties = 0, forcedTies = 0;
int visits = 0, pastBothVisits = 0, deepest = 0;
void Check(bool ok, string what, List<string> problems) { if (!ok) problems.Add(what); }
int[] manaByRound = { 0, 0, 0, 0, 0, 1, 2, 3, 3, 3, 3, 3 };

// One boss fight: the round's games until it is decided (a fault or a tie restages the round; at most 4 games). forceTie: the first
// game is recorded as a tie, whatever it ended as. quest: Bolan's plan narrowed to that quest kind. Returns the G line's fields.
(string Result, int Games, int Turns, int Hp, int HpStart, int BossLeft, int BossStart, List<string> Problems) Fight(RetailAdventureRecord rec, bool forceTie = false, string quest = null)
{
    var s = rec.Run;
    var problems = new List<string>();
    string result = "-"; int games = 0, turns = 0, hp = 0, hpStart = 0, left = 0, start = 0;
    int wins = s.Wins, round = s.Wins + 1;
    List<string> firstDeck = null; int firstSeed = 0;
    for (int k = 0; k < 4 && s.Wins == wins && s.Phase == RetailPhase.PreMatch && s.Tavern == null; k++)
    {
        var plan = rules.BuildPlan(s);
        var boss = rules.CurrentBossRow(s);
        bool bolan = rules.IsBolan(boss.Id);
        if (quest != null) { var keep = plan.BossQuests.Where(q => q.Kind == quest).ToList(); plan.BossQuests.Clear(); foreach (var q in keep) plan.BossQuests.Add(q); }
        int cap = Step9.TurnCap(plan);
        start = plan.BossHealth;
        int expectHero = retail.Health.Start + retail.Health.PerWin * s.Wins + s.HealthBonus;
        int printed = RetailRun.PrintedHealth(boss);
        Check(plan.PlayerHeroHealth == expectHero, "plan hero Health " + plan.PlayerHeroHealth + ", not " + expectHero, problems);
        Check(plan.BossHealth == printed, "plan boss Health " + plan.BossHealth + ", not the printed " + printed, problems);
        Check(plan.BossStartManaBonus == manaByRound[round - 1], "boss mana bonus " + plan.BossStartManaBonus + " in round " + round, problems);
        Check(plan.EncounterId == boss.Id && plan.EncounterDeck, "plan is not the boss row's", problems);
        var chapter = retail.ChapterAt(s.Chapter);
        var rulesWanted = new List<string>();
        if (DungeonRunGlobalRules.IsScripted(chapter.Twist)) rulesWanted.Add(chapter.Twist);
        if (s.Anomaly != null) rulesWanted.Add(s.Anomaly);
        Check(plan.GlobalRules.SequenceEqual(rulesWanted), "global rules " + string.Join(",", plan.GlobalRules) + ", not " + string.Join(",", rulesWanted), problems);
        if (s.Heroic && retail.Heroic.BossPowers.TryGetValue(boss.Id, out string px)) Check(plan.BossHeroPowerId == px, "Heroic power " + plan.BossHeroPowerId + ", not " + px, problems);
        var bossDeck = plan.BossDeck.Select(c => c.Id).ToList();
        if (firstDeck == null) { firstDeck = bossDeck; firstSeed = RetailRun.MatchSeed(s); }
        else
        {
            Check(bossDeck.SequenceEqual(firstDeck), "the restaged round's boss deck changed", problems);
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
        // Retail: nobody gets The Coin; the boss's four opening cards are its own (Bolan: none, an empty deck).
        int bossHand = bolan ? 0 : 4 + cfg.Player2OpeningHandBonus;
        Check(plan.NoCoin && game.Player2.HandZone.Count == bossHand, "the boss starts with " + game.Player2.HandZone.Count + " cards, not " + bossHand, problems);
        DungeonRunSetup.ApplyAfterStart(game, plan);
        bool coin = new[] { game.Player1, game.Player2 }.Any(c => c.HandZone.Any(x => x.Card.Id == "GAME_005") || c.DeckZone.Any(x => x.Card.Id == "GAME_005"));
        Check(!coin, "The Coin in a hand or deck at the start (retail: no Coin)", problems);
        hpStart = game.Player1.Hero.Health;
        // LOOTA_800 Potion of Vitality (a pool passive): "Double your starting Health", applied at the start of the game.
        int expectStart = s.Passives.Contains("LOOTA_800") ? 2 * expectHero : expectHero;
        Check(hpStart == expectStart, "the run hero starts at " + hpStart + " Health, not " + expectStart, problems);
        Check(game.Player2.Hero.Health == printed, "the boss starts at " + game.Player2.Hero.Health + " Health, not " + printed, problems);
        var prior = RunPilot.BossSecretPrior(plan);
        var pp = RunPilot.Build(s.Class + "." + round, game.Player1.Hero.Card, plan.PlayerDeck.Select(c => c.Id).ToList(), testBudget);
        var playerGolden = new GoldenPilot(pp.Profile, pp.Plan, null, prior);
        rules.BeginMatch(s);
        games++;
        var pchoice = game.Player1.Choice;
        if (pchoice != null)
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
        try { PlayGame.Loop(game, cap, bossSide.Decide, playerSide.Decide, null, actionLimit: 15 * Math.Max(100, cap)); }
        finally { bossFallbacks += bossSide.Fallbacks; playerFallbacks += playerSide.Fallbacks; }
        turns += game.Turn;
        if (bolan) Check(game.Player2.Hero.Damage == 0, "Bolan took " + game.Player2.Hero.Damage + " damage", problems);
        string r = game.State != State.COMPLETE ? "turn-cap" : game.Player2.PlayState == PlayState.WON ? "boss" : game.Player1.PlayState == PlayState.WON ? "player" : "tie";
        var end = DungeonRunSetup.Harvest(game);
        var harvest = DungeonRunSetup.HarvestResult(game);
        var outcome = r == "player" ? DungeonRunOutcome.Win : r == "turn-cap" ? DungeonRunOutcome.TurnLimit : r == "tie" ? DungeonRunOutcome.Tie : DungeonRunOutcome.Loss;
        bool forced = forceTie && k == 0;
        if (forced) { outcome = DungeonRunOutcome.Tie; r = "forced-tie(" + r + ")"; forcedTies++; }
        int deckBefore = s.Deck.Count;
        var record = RetailProgressRules.RecordFight(rules, rec, outcome, forced ? null : harvest, forced ? null : end, null);
        foreach (var note in record.Notes) problems.Add("refused: " + note);
        if (outcome == DungeonRunOutcome.Tie)
            Check(s.Phase == RetailPhase.PreMatch && s.Wins == wins && s.Deck.Count == deckBefore && !record.RunEnded, "a tie was not a retry of the round", problems);
        else if (outcome == DungeonRunOutcome.Win)
        {
            if (bolan) Check(s.PendingReward != null && s.PendingReward.Offered.Count > 0, "a won Bolan fight opened no reward", problems);
        }
        else Check(s.Deck.Count == deckBefore && s.Phase == RetailPhase.Lost && s.LostTo == boss.Id, "a lost fight changed the run deck or did not end the run", problems);
        hp = Math.Max(0, game.Player1.Hero.Health); left = end.BossRemainingHealth;
        result = r + (bolan ? "[" + string.Join(",", EncounterRules.ActiveQuests(game).Select(q => q.Value.Card.Id)) + "]" : "");
    }
    if (s.Wins == wins && s.Phase == RetailPhase.PreMatch && s.Tavern == null) problems.Add("the round was not decided in 4 games");
    return (result, games, turns, hp, hpStart, left, start, problems);
}

// One fight with its G line; false when it faulted (the run cannot go on).
bool Play(string head, RetailAdventureRecord rec, bool forceTie = false, string quest = null)
{
    var s = rec.Run;
    int round = s.Wins + 1, deck = s.Deck.Count;
    string boss = rules.CurrentBoss(s);
    var sw = Stopwatch.StartNew();
    string line; bool ok = true;
    fights++;
    try
    {
        var f = Fight(rec, forceTie, quest);
        string last = f.Result.StartsWith("forced-tie", StringComparison.Ordinal) ? "tie" : f.Result.Split('[')[0];
        switch (last) { case "player": playerWins++; break; case "boss": bossWins++; break; case "turn-cap": caps++; break; case "tie": ties++; break; }
        failed += f.Problems.Count;
        foreach (string p in f.Problems) Console.Error.WriteLine($"  CHECK {head} {boss}: {p}");
        line = $"result={f.Result} games={f.Games} turns={f.Turns} hp={f.Hp}/{f.HpStart} boss={f.BossLeft}/{f.BossStart} checks={(f.Problems.Count == 0 ? "ok" : "FAIL" + f.Problems.Count)}";
    }
    catch (Exception e) { faults++; ok = false; line = "result=FAULT " + e.GetType().Name + ": " + e.Message.Split('\n')[0]; }
    Console.WriteLine($"G {head} ch={s.Chapter}{(s.Heroic ? "H" : "")} class={s.Class} round={round} boss={boss} deck={deck} anomaly={s.Anomaly ?? "-"} passives={string.Join(",", s.Passives)} treasures={string.Join(",", s.Treasures)} {line} {sw.ElapsedMilliseconds / 1000.0,6:F1}s");
    return ok;
}

// One tavern visit played by the fair AI with the dealt hand (the host never acts); false when it faulted.
bool Visit(string head, RetailAdventureRecord rec)
{
    var s = rec.Run;
    var v = s.Tavern;
    var problems = new List<string>();
    var sw = Stopwatch.StartNew();
    string line; bool ok = true;
    visits++;
    try
    {
        var plan = rules.BuildPlan(s);
        Check(plan.Tavern != null && plan.Tavern.Host.Id == v.Host && plan.GlobalRules.Count == 0 && plan.Counters.Count == 0, "the visit's plan is not the tavern's", problems);
        var cfg = new GameConfig { RandomSeed = RetailRun.MatchSeed(s), Shuffle = true, SkipMulligan = false, History = false, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var game = new Game(cfg);
        game.StartGame();
        DungeonRunSetup.ApplyAfterStart(game, plan);
        // The host's dealt minions are all on its board; a summon reaction among them can add more (Spiritsinger Umbra triggering a
        // later one's Deathrattle, a Colossal minion's appendages).
        var hostIds = game.Player2.BoardZone.Select(m => m.Card.Id).ToList();
        Check(game.Player1.BoardZone.Count == v.PlayerSlots.Count && game.Player2.BoardZone.Count >= v.HostMinions.Count
            && v.HostMinions.GroupBy(id => id).All(g => hostIds.Count(x => x == g.Key) >= g.Count()) && game.Player1.HandZone.Count == v.Hand.Count
            && game.Player1.BaseMana == retail.Tavern.Gold, $"the table: boards {game.Player1.BoardZone.Count}/{game.Player2.BoardZone.Count}, hand {game.Player1.HandZone.Count}, Gold {game.Player1.BaseMana}", problems);
        var pp = RunPilot.Build(s.Class + ".tavern" + v.AfterRound, game.Player1.Hero.Card, plan.PlayerDeck.Select(c => c.Id).ToList(), testBudget);
        var playerSide = new FairSide(game, game.Player1.PlayerId, pp.Deck.Style, new GoldenPilot(pp.Profile, pp.Plan, null, null), pp.Profile, "player tavern");
        rules.BeginMatch(s);
        try { PlayGame.Loop(game, 3, () => throw new Exception("the tavern host acted"), playerSide.Decide, null, actionLimit: 60); }
        finally { playerFallbacks += playerSide.Fallbacks; }
        var end = DungeonRunSetup.Harvest(game);
        var harvest = DungeonRunSetup.HarvestResult(game);
        Check(game.State == State.COMPLETE && game.Player1.PlayState == PlayState.WON && end.NoLoss, "the visit ended as " + game.Player1.PlayState, problems);
        int wins = s.Wins, deckBefore = s.Deck.Count, bonus = s.HealthBonus;
        var record = RetailProgressRules.RecordFight(rules, rec, DungeonRunOutcome.Win, harvest, end, null);
        foreach (var note in record.Notes) problems.Add("refused: " + note);
        int adds = harvest?.Edits.Count(e => e.Op == RunEdit.OpAdd) ?? 0, removes = harvest?.Edits.Count(e => e.Op == RunEdit.OpRemove) ?? 0;
        Check(s.Tavern == null && s.TavernsDone.Contains(v.AfterRound) && s.Wins == wins && s.Phase == RetailPhase.PreMatch && s.Deck.Count == deckBefore + adds - removes
            && s.HealthBonus == bonus + (harvest?.HealthBonus ?? 0) && !record.RunEnded, "the visit's result was not applied as the edits say", problems);
        failed += problems.Count;
        foreach (string p in problems) Console.Error.WriteLine($"  CHECK {head} tavern: {p}");
        line = $"edits={string.Join(",", harvest?.Edits.Select(e => e.ToString()) ?? new string[0])} healthBonus={s.HealthBonus} decisions={playerSide.Decisions} checks={(problems.Count == 0 ? "ok" : "FAIL" + problems.Count)}";
    }
    catch (Exception e) { faults++; ok = false; line = "result=FAULT " + e.GetType().Name + ": " + e.Message.Split('\n')[0]; }
    Console.WriteLine($"V {head} ch={s.Chapter} class={s.Class} after={v.AfterRound} host={v.Host} name=\"{v.Name}\" hostMinions={string.Join(",", v.HostMinions)} slots={string.Join(",", v.PlayerSlots)} hand={string.Join(",", v.Hand)} {line} {sw.ElapsedMilliseconds / 1000.0,6:F1}s");
    return ok;
}

RetailAdventureRecord Rec(RetailRunState s) => new RetailAdventureRecord { Adventure = retail.Id, Mode = s.Heroic ? retail.Heroic.ModeId : retail.ModeId, Run = s };
RetailRunState NewRun(RetailClass c, int chapter, long seed) => rules.NewHeistRun(c.Class, chapter, c.Decks[0].DeckId, c.Power, heroic, anomaly, seed);

switch (mode)
{
    case "runs":
        foreach (var ch in chapters)
            foreach (var c in classes)
                for (int g = 0; g < n; g++)
                {
                    var rec = Rec(NewRun(c, ch.Chapter, seedBase + 10000L * ch.Chapter + 1000L * retail.Classes.IndexOf(c) + g));
                    var s = rec.Run;
                    int k = 0;
                    bool faulted = false;
                    while (s.Active && !faulted)
                    {
                        if (s.Phase == RetailPhase.Picks)
                        {
                            if (s.PendingReward != null) rules.PickReward(s, k % s.PendingReward.Offered.Count);
                            if (s.PendingTreasure != null) rules.PickTreasure(s, k % s.PendingTreasure.Offered.Count);
                            if (s.PendingLoot.Count > 0) rules.PickLoot(s, k % s.PendingLoot.Count);
                            k++;
                            continue;
                        }
                        faulted = s.Tavern != null ? !Visit($"mode=runs g={g}", rec) : !Play($"mode=runs g={g}", rec);
                    }
                    deepest = Math.Max(deepest, s.Wins);
                    if (s.TavernsDone.Count == 2) pastBothVisits++;
                    Console.WriteLine($"R mode=runs g={g} ch={s.Chapter}{(s.Heroic ? "H" : "")} class={s.Class} wins={s.Wins} end={(faulted ? "FAULT" : s.Phase.ToString())} lostTo={s.LostTo ?? "-"} deck={s.Deck.Count}"
                        + $" mods={s.DeckMods.Count} opening={s.Opening.Count} healthBonus={s.HealthBonus} taverns={string.Join(",", s.TavernsDone)} passives={string.Join(",", s.Passives)}"
                        + $" treasures={string.Join(",", s.Treasures)} chaptersWon={string.Join(",", rec.Progress.ChaptersWon)} counters={string.Join(",", rec.Progress.Counters.Select(x => x.Class + ":" + x.Count))}");
                }
        Console.WriteLine($"deepest run: {deepest} wins; runs past both tavern visits: {pastBothVisits}");
        break;
    case "decks":
    {
        var only = List("BOSSES");
        int turn = 0;
        foreach (var (boss, _) in retail.LevelDecks.Where(x => only == null || only.Contains(x.Key)).OrderBy(x => x.Key, StringComparer.Ordinal))
            foreach (var ch in retail.Chapters)
                foreach (var level in ch.Levels.Where(l => l.Value.Contains(boss)).Select(l => l.Key))
                {
                    var c = retail.Classes[turn++ % retail.Classes.Count];
                    var rec = Rec(NewRun(c, ch.Chapter, seedBase + 100L * level + turn));
                    var s = rec.Run;
                    s.Bosses[level - 1] = boss;
                    s.Wins = level - 1;
                    Play($"mode=decks boss={boss} level={level}", rec);
                }
        break;
    }
    case "bolan":
        foreach (var q in retail.Bolan.Quests)
        {
            var c = classes[retail.Bolan.Quests.IndexOf(q) % classes.Count];
            var rec = Rec(NewRun(c, 5, seedBase + 500 + retail.Bolan.Quests.IndexOf(q)));
            var s = rec.Run;
            s.Bosses[4] = retail.Bolan.Encounter;
            s.Wins = 4;
            Play($"mode=bolan quest={q.Kind}", rec, quest: q.Kind);
        }
        break;
    case "ties":
        foreach (var c in classes)
            for (int g = 0; g < n; g++)
            {
                var rec = Rec(NewRun(c, chapters[0].Chapter, seedBase + 2000L + 1000L * retail.Classes.IndexOf(c) + g));
                rec.Run.Wins = 2;
                Play($"mode=ties g={g}", rec, forceTie: true);
                if (rec.Run.TieIndex == 0 && rec.Run.Wins == 2 && rec.Run.Active && rec.Run.Tavern == null)
                {
                    failed++;
                    Console.Error.WriteLine($"  CHECK mode=ties g={g} {c.Class}: the retried round is still open with no tie recorded");
                }
            }
        Console.WriteLine($"forced ties {forcedTies}");
        break;
    default: throw new Exception("unknown MODE " + mode);
}

foreach (var kv in SearchTelemetry.Details()) Console.Error.WriteLine($"SWALLOWED {kv.Value} x {kv.Key}");
Console.WriteLine($"retail run harness: mode {mode}, heroic {heroic}, anomaly {anomaly ?? "-"}, classes {classes.Count}, chapters {chapters.Count}, n {n}, seed base {seedBase}");
Console.WriteLine($"fights {fights}, tavern visits {visits}, player wins {playerWins}, boss wins {bossWins}, turn caps {caps}, ties {ties}, swallowed leaf exceptions {SearchTelemetry.SwallowedLeafErrors}");
Console.WriteLine($"RETAIL_RUN faults={faults} fallbacks={bossFallbacks + playerFallbacks} failed={failed}");
return faults + failed + bossFallbacks + playerFallbacks + SearchTelemetry.SwallowedLeafErrors;
