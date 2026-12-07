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
//   MODE=runs    N runs per explorer and chapter I-IV (EXPLORERS=, CHAPTERS= narrow them): each run (NewTombsRun, deck 1, the basic
//                power, the first free signature) is walked end to end; every fight and tavern visit is played (the visit by the fair AI
//                with the dealt hand, Bob never acting), the run player takes offer 0, then the next in turn (k mod the offer's size).
//                One G line per fight, one V line per visit, one R line per run; a run a question stops prints "BLOCKED <id>" and ends.
//   MODE=decks   every boss's deck of every level of chapters I-IV in the mode (BOSSES=id,... narrows them), one game each, against
//                the explorers' deck 1 taken in turn (Jythiros in III/5 and III/6, owner Q14); a level a question stops prints BLOCKED.
//   MODE=ties    N fights at round 3 per explorer (EXPLORERS=): the first game is recorded as a tie (retried, reshuffled), the retry
//                is played; the retried plan's boss deck and Health are the tie's, its match seed a fresh one.
//   HEROIC=1 plays every mode in Heroic. While a question stops a mode's first fight the harness prints "BLOCKED <id>" and exits 0
//                (no question is open since the owner's third batch of answers, 2026-12-07).
// Common: SEED_BASE (default 5130000); TURN_CAP (default 300) caps a game with no turn limit (a capped game is a failure).
// Expected: RETAIL_RUN faults=0 fallbacks=0 failed=0 blocked=; per fight the run hero's Health (50; a chapter's 15 + 5 per win), the
// boss's Health from the data (Tekahn 300, a Plague Lord its staged Health, a regular boss 10 x its round, owner Q1), its
// phases' lists, extras and DrawTo (a regular boss: its level deck and, in Heroic, its px power), the phases entered in order, no
// Coin, the chapter's twist (when a match rule) and the run's anomaly (the finale: none), the relay's decks and Health, the stored
// Plague Lord Health after the fight (a loss: the boss's Health left; a win: the mode's start); per visit the dealt table and Gold.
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
// The Gold of a visit: by visit index (the last value for a later visit); -1 when the list is empty.
static int GoldOf(List<int> byVisit, int done) => byVisit == null || byVisit.Count == 0 ? -1 : byVisit[Math.Min(done, byVisit.Count - 1)];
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
var chapters = retail.Chapters.Where(c => c.Rounds > 1 && (List("CHAPTERS") is string[] only ? only.Contains(c.Chapter.ToString()) : true)).ToList();
var lords = retail.PlagueLords.Encounters.Where(id => List("LORDS") is string[] only ? only.Contains(id) : true).ToList();
var healths = (List("HEALTHS") ?? new[] { "300", "250", "150", "60" }).Select(int.Parse).ToList();
var testBudget = new Budget(6000, 2000, 300, 6, 3, 100, 8, turnSearchSeconds: 6, turnWallSeconds: 8);

int faults = 0, failed = 0, bossFallbacks = 0, playerFallbacks = 0, fights = 0, playerWins = 0, bossWins = 0, caps = 0, ties = 0, forcedTies = 0;
int visits = 0, pastBothVisits = 0, deepest = 0;
int lordStart = heroic ? retail.PlagueLords.HeroicStart?.Value ?? 0 : retail.PlagueLords.NormalStart;
var blocked = new SortedSet<string>(StringComparer.Ordinal);
void Check(bool ok, string what, List<string> problems) { if (!ok) problems.Add(what); }
string Ids(IEnumerable<Card> cards) => string.Join(",", (cards ?? new Card[0]).Select(c => c.Id));
List<string> FreeSignatures(RetailClass c) => c.Signatures.Where(t => t.Condition == RetailAdventureData.SigFree).OrderBy(t => t.Sort).Select(t => t.Card).ToList();

// One fight: its games until it is decided (a fault or a tie restages it; at most 4 games). forceTie: the first game is recorded as a
// tie, whatever it ended as. Returns the G line's fields.
(string Result, int Games, int Turns, int Hp, int BossLeft, int BossStart, int Form, string Heroes, List<string> Problems) Fight(RetailAdventureRecord rec, RetailProgress store, bool forceTie = false)
{
    var s = rec.Run;
    var problems = new List<string>();
    string result = "-", heroesSeen = "";
    int games = 0, turns = 0, hp = 0, left = 0, start = 0, form = 0;
    int wins = s.Wins;
    List<string> firstDeck = null; int firstSeed = 0, firstHealth = 0;
    for (int k = 0; k < 4 && s.Wins == wins && s.Phase == RetailPhase.PreMatch && s.Tavern == null; k++)
    {
        var plan = rules.BuildPlan(s);
        var boss = rules.CurrentBossRow(s);
        bool finale = rules.IsFinale(s), lord = !finale && rules.IsPlagueLord(boss.Id), phased = finale || lord;
        var ld = retail.LevelDecks[boss.Id];
        var phases = ld.Phases.OrderBy(p => p.Phase).ToList();
        start = plan.BossHealth;
        // The plan against the data.
        int expectHero = finale ? retail.Finale.ExplorerHealth : retail.Health.Start + retail.Health.PerWin * s.Wins + s.HealthBonus;
        var table = s.Heroic ? retail.BossHealthTable.Heroic : retail.BossHealthTable.Normal;
        int expectBoss = finale ? phases[0].Health : lord ? rules.PlagueHealthOf(s) : table.Value[RetailRun.Round(s)];
        Check(plan.PlayerHeroHealth == expectHero, "plan hero Health " + plan.PlayerHeroHealth + ", not " + expectHero, problems);
        Check(plan.BossHealth == expectBoss, "plan boss Health " + plan.BossHealth + ", not " + expectBoss, problems);
        if (phased)
        {
            Check(plan.BossFormStart == rules.PhaseOf(expectBoss) - 1, "form start " + plan.BossFormStart + " at Health " + expectBoss, problems);
            Check(plan.BossForms.Count == phases.Count && phases.Skip(1).Select((p, i) => (p, f: plan.BossForms[i + 1])).All(x =>
                    Ids(x.f.Deck) == string.Join(",", RetailRun.DrawPhaseDeck(x.p, s.Heroic)) && Ids(x.f.DrawFirst) == string.Join(",", s.Heroic ? x.p.HeroicExtras : x.p.NormalExtras)
                    && x.f.DrawTo == x.p.DrawTo && x.f.HoldOnSet && x.f.Health == x.p.Health),
                "the boss's forms are not its phases' lists, extras and DrawTo", problems);
            // Heroic Tekahn (owner 2026-12-07 Q15): his Normal phase 1 and 2 powers at cost 0, phase 3 at its own.
            if (finale && s.Heroic)
                Check(string.Join(",", plan.BossForms.Select(f => f.Power.Id + "@" + (f.PowerCost?.ToString() ?? "-"))) == "ULDA_BOSS_67p1@0,ULDA_BOSS_67p2@0,ULDA_BOSS_67p3@-" && plan.BossHeroPowerCost == 0,
                    "Heroic Tekahn's powers are not 67p1@0, 67p2@0, 67p3", problems);
        }
        else
        {
            // A regular boss has the forms of its encounter row (Lich Baz'hial: the Phylactery's scripted form), not none; form 0 is
            // the row itself (DungeonRun.BossFields.cs), so a row with forms plans one more.
            Check((plan.BossForms?.Count ?? 0) == (boss.Forms.Count == 0 ? 0 : boss.Forms.Count + 1) && Ids(plan.BossDeck) == string.Join(",", rules.BossDeckFor(s)), "the regular boss's deck is not its level deck", problems);
            if (s.Heroic && retail.Heroic.BossPowers.TryGetValue(boss.Id, out string px)) Check(plan.BossHeroPowerId == px, "Heroic power " + plan.BossHeroPowerId + ", not " + px, problems);
        }
        Check(plan.NoCoin && plan.NoTurnLimit == phased, "Coin on the plan, or a turn limit " + (phased ? "on a phased boss" : "missing on a regular boss"), problems);
        var bossDeckIds = plan.BossDeck.Select(c => c.Id).ToList();
        if (firstDeck == null) { firstDeck = bossDeckIds; firstSeed = RetailRun.MatchSeed(s); firstHealth = plan.BossHealth; }
        else
        {
            Check(bossDeckIds.SequenceEqual(firstDeck) && plan.BossHealth == firstHealth, "the restaged fight's boss deck or Health changed", problems);
            if (s.TieIndex > 0) Check(RetailRun.MatchSeed(s) != firstSeed, "the retried tie kept its match seed", problems);
        }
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
        int cap = phased ? Math.Min(plan.TurnLimit, harnessCap) : Step9.TurnCap(plan);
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
        if (r == "turn-cap" && phased) problems.Add("the game reached the harness cap of " + cap + " turns");
        var outcome = r == "player" ? DungeonRunOutcome.Win : r == "turn-cap" ? DungeonRunOutcome.TurnLimit : r == "tie" ? DungeonRunOutcome.Tie : DungeonRunOutcome.Loss;
        bool forced = forceTie && k == 0;
        if (forced) { outcome = DungeonRunOutcome.Tie; r = "forced-tie(" + r + ")"; forcedTies++; }
        int chapter = s.Chapter, deckBefore = s.Deck.Count;
        var record = RetailProgressRules.RecordFight(rules, rec, outcome, forced ? null : harvest, forced ? null : end, null, store);
        // ULDA_306 Stolen Titan Secrets copying a boss power the admission table refuses for the run player: the combined mode's
        // rule (DungeonRun.PowerOverrideError) keeps it for that fight only, so its note is the rule working, not a failure.
        foreach (var note in record.Notes)
            if (note.StartsWith("power override refused: ") && note.Contains("is not admitted for the run player")) Console.Error.WriteLine("  NOTE " + note);
            else problems.Add("refused: " + note);
        var row = store.PlagueHealth.FirstOrDefault(h => h.Chapter == chapter);
        if (outcome == DungeonRunOutcome.Tie) Check(s.Phase == RetailPhase.PreMatch && s.Wins == wins && s.Deck.Count == deckBefore && !record.RunEnded, "a tie was not a retry", problems);
        else if (finale) Check(record.Plague == null && store.PlagueHealth.Count == 0, "the finale stored a Plague Lord Health", problems);
        else if (lord && outcome == DungeonRunOutcome.Win) Check(row?.Health == lordStart && s.Phase == RetailPhase.Won, "a won Plague Lord fight did not store the start or win the run", problems);
        else if (lord) Check(row?.Health == Math.Max(1, end.BossRemainingHealth) && s.Phase == RetailPhase.Lost,
            "a lost Plague Lord fight stored " + (row?.Health.ToString() ?? "nothing") + ", not " + Math.Max(1, end.BossRemainingHealth), problems);
        else if (outcome != DungeonRunOutcome.Win && !end.Escaped)
            Check(s.Deck.Count == deckBefore && s.Phase == RetailPhase.Lost && s.LostTo == boss.Id, "a lost fight changed the run deck or did not end the run", problems);
        hp = Math.Max(0, game.Player1.Hero.Health); left = end.BossRemainingHealth; form = end.BossForm;
        heroesSeen = string.Join(">", heroes);
        result = r;
    }
    if (s.Wins == wins && s.Phase == RetailPhase.PreMatch && s.Tavern == null) problems.Add("the fight was not decided in 4 games");
    return (result, games, turns, hp, left, start, form, heroesSeen, problems);
}

// One fight with its G line; false when it faulted (the run cannot go on).
bool Play(string head, RetailAdventureRecord rec, RetailProgress store, bool forceTie = false)
{
    var s = rec.Run;
    string boss = rules.CurrentBoss(s);
    int round = s.Wins + 1;
    var sw = Stopwatch.StartNew();
    string line; bool ok = true;
    fights++;
    try
    {
        var f = Fight(rec, store, forceTie);
        string last = f.Result.StartsWith("forced-tie", StringComparison.Ordinal) ? "tie" : f.Result;
        switch (last) { case "player": playerWins++; break; case "boss": bossWins++; break; case "turn-cap": caps++; break; case "tie": ties++; break; }
        failed += f.Problems.Count;
        foreach (string p in f.Problems) Console.Error.WriteLine($"  CHECK {head} {boss}: {p}");
        line = $"result={f.Result} games={f.Games} turns={f.Turns} hp={f.Hp} boss={f.BossLeft}/{f.BossStart} form={f.Form} heroes={f.Heroes} stored={string.Join(",", store.PlagueHealth.Select(h => h.Chapter + ":" + h.Health))} checks={(f.Problems.Count == 0 ? "ok" : "FAIL" + f.Problems.Count)}";
    }
    catch (Exception e) { faults++; ok = false; line = "result=FAULT " + e.GetType().Name + ": " + e.Message.Split('\n')[0]; Console.Error.WriteLine("FAULT " + head + ": " + e); }
    Console.WriteLine($"G {head} ch={s.Chapter}{(s.Heroic ? "H" : "")} explorer={s.Class ?? "-"} round={round} boss={boss} deck={s.Deck.Count} anomaly={s.Anomaly ?? "-"} passives={string.Join(",", s.Passives)} {line} {sw.ElapsedMilliseconds / 1000.0,6:F1}s");
    return ok;
}

// One tavern visit played by the fair AI with the dealt hand (Bob never acts); false when it faulted.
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
        bool vip = retail.Tavern.Vip != null && s.Passives.Contains(retail.Tavern.Vip.Passive);
        int hand = vip ? retail.Tavern.Vip.Hand : retail.Tavern.Deal.Value.CardsDealt;
        Check(plan.Tavern != null && plan.Tavern.Host.Id == v.Host && plan.GlobalRules.Count == 0 && plan.Counters.Count == 0, "the visit's plan is not the tavern's", problems);
        Check(v.Hand.Count <= hand && v.HostMinions.Count == (vip ? retail.Tavern.Vip.HostBoard : retail.Tavern.HostBoard)
            && plan.Tavern.Gold == GoldOf(vip ? retail.Tavern.Vip.GoldByVisit : retail.Tavern.GoldByVisit, s.TavernsDone.Count)
            && plan.Tavern.HouseSpecialDeck == v.HouseSpecialDeck, $"the deal: hand {v.Hand.Count}, Bob {v.HostMinions.Count}, Gold {plan.Tavern.Gold}, House Special {plan.Tavern.HouseSpecialDeck}", problems);
        var cfg = new GameConfig { RandomSeed = RetailRun.MatchSeed(s), Shuffle = true, SkipMulligan = false, History = false, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var game = new Game(cfg);
        game.StartGame();
        DungeonRunSetup.ApplyAfterStart(game, plan);
        // Bob's dealt minions are all on his board; a summon reaction among them can add more.
        var hostIds = game.Player2.BoardZone.Select(m => m.Card.Id).ToList();
        Check(game.Player1.BoardZone.Count == v.PlayerSlots.Count && game.Player2.BoardZone.Count >= v.HostMinions.Count
            && v.HostMinions.GroupBy(id => id).All(g => hostIds.Count(x => x == g.Key) >= g.Count()) && game.Player1.HandZone.Count == v.Hand.Count
            && game.Player1.BaseMana == plan.Tavern.Gold, $"the table: boards {game.Player1.BoardZone.Count}/{game.Player2.BoardZone.Count}, hand {game.Player1.HandZone.Count}, Gold {game.Player1.BaseMana}", problems);
        var pp = RunPilot.Build(s.Class + ".tavern" + v.AfterRound, game.Player1.Hero.Card, plan.PlayerDeck.Select(c => c.Id).ToList(), testBudget);
        var playerSide = new FairSide(game, game.Player1.PlayerId, pp.Deck.Style, new GoldenPilot(pp.Profile, pp.Plan, null, null), pp.Profile, "player tavern");
        rules.BeginMatch(s);
        try { PlayGame.Loop(game, 3, () => throw new Exception("the tavern host acted"), playerSide.Decide, null, actionLimit: 60); }
        finally { playerFallbacks += playerSide.Fallbacks; }
        var end = DungeonRunSetup.Harvest(game);
        var harvest = DungeonRunSetup.HarvestResult(game);
        Check(game.State == State.COMPLETE && game.Player1.PlayState == PlayState.WON && end.NoLoss, "the visit ended as " + game.Player1.PlayState, problems);
        int wins = s.Wins, deckBefore = s.Deck.Count;
        var record = RetailProgressRules.RecordFight(rules, rec, DungeonRunOutcome.Win, harvest, end, null, rec.Progress);
        foreach (var note in record.Notes) problems.Add("refused: " + note);
        int adds = harvest?.Edits.Count(e => e.Op == RunEdit.OpAdd) ?? 0, removes = harvest?.Edits.Count(e => e.Op == RunEdit.OpRemove) ?? 0;
        bool replaced = harvest?.Edits.Any(e => e.Op == RunEdit.OpReplaceDeck) ?? false;
        Check(s.Tavern == null && s.TavernsDone.Contains(v.AfterRound) && s.Wins == wins && s.Phase == RetailPhase.PreMatch && (replaced || s.Deck.Count == deckBefore + adds - removes)
            && !record.RunEnded, "the visit's result was not applied as the edits say", problems);
        failed += problems.Count;
        foreach (string p in problems) Console.Error.WriteLine($"  CHECK {head} tavern: {p}");
        line = $"edits={string.Join(",", harvest?.Edits.Select(e => e.ToString()) ?? new string[0])} decisions={playerSide.Decisions} checks={(problems.Count == 0 ? "ok" : "FAIL" + problems.Count)}";
    }
    catch (Exception e) { faults++; ok = false; line = "result=FAULT " + e.GetType().Name + ": " + e.Message.Split('\n')[0]; }
    Console.WriteLine($"V {head} ch={s.Chapter}{(s.Heroic ? "H" : "")} explorer={s.Class} after={v.AfterRound} host={v.Host} name=\"{v.Name}\" hostMinions={string.Join(",", v.HostMinions)} slots={string.Join(",", v.PlayerSlots)} hand={string.Join(",", v.Hand)} houseSpecial={v.HouseSpecialDeck} {line} {sw.ElapsedMilliseconds / 1000.0,6:F1}s");
    return ok;
}

RetailAdventureRecord Rec(RetailRunState s) => new RetailAdventureRecord { Adventure = retail.Id, Mode = s.Heroic ? retail.Heroic.ModeId : retail.ModeId, Run = s };
RetailRunState ChapterRun(RetailClass c, int chapter, long seed) =>
    rules.NewTombsRun(c.Class, chapter, c.Decks.OrderBy(d => d.Sort).First().DeckId, null, FreeSignatures(c)[0], heroic, null, seed);
// The question that stops a mode's first fight, or null.
string FirstBlock(RetailRunState s) { string q = rules.Blocked(s); if (q != null) { blocked.Add(q); Console.WriteLine("BLOCKED " + q + " (mode " + mode + (heroic ? ", Heroic" : "") + ")"); } return q; }
// The question that stops a later step of a run (none is open since the owner's third batch, 2026-12-07), printed and counted, or null.
string StepBlock(string head, RetailRunState s) { string q = rules.Blocked(s); if (q != null) { blocked.Add(q); Console.WriteLine("BLOCKED " + q + " " + head + " round " + (s.Wins + 1) + (s.Tavern != null ? " (tavern visit)" : " boss " + rules.CurrentBoss(s))); } return q; }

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
                    if (health != lordStart) store.PlagueHealth.Add(new RetailPlagueHealth { Chapter = chapter, Health = health });
                    RetailProgressRules.StageIfDue(rules, s, store);
                    if (s.PlagueLordHealth != health) { failed++; Console.Error.WriteLine($"  CHECK mode=plague {lord} {health}: staged {s.PlagueLordHealth}"); }
                    Play($"mode=plague g={g} staged={health}", rec, store);
                }
        }
        break;
    }
    case "runs":
    {
        if (FirstBlock(ChapterRun(explorers[0], chapters[0].Chapter, seedBase)) != null) break;
        foreach (var ch in chapters)
            foreach (var c in explorers)
                for (int g = 0; g < n; g++)
                {
                    var rec = Rec(ChapterRun(c, ch.Chapter, seedBase + 10000L * ch.Chapter + 1000L * retail.Classes.IndexOf(c) + g));
                    var s = rec.Run;
                    int k = 0;
                    bool faulted = false;
                    string stop = null;
                    while (s.Active && !faulted && stop == null)
                    {
                        if (s.Phase == RetailPhase.Picks)
                        {
                            if (s.PendingReward != null) rules.PickReward(s, k % s.PendingReward.Offered.Count);
                            if (s.PendingTreasure != null) rules.PickTreasure(s, k % s.PendingTreasure.Offered.Count);
                            if (s.PendingLoot.Count > 0) rules.PickLoot(s, k % s.PendingLoot.Count);
                            k++;
                            continue;
                        }
                        if ((stop = StepBlock($"mode=runs g={g} ch={ch.Chapter} explorer={c.Class}", s)) != null) break;
                        if (s.Tavern == null && rules.IsPlagueLord(rules.CurrentBoss(s))) RetailProgressRules.StageIfDue(rules, s, rec.Progress);
                        faulted = s.Tavern != null ? !Visit($"mode=runs g={g}", rec) : !Play($"mode=runs g={g}", rec, rec.Progress);
                    }
                    deepest = Math.Max(deepest, s.Wins);
                    if (s.TavernsDone.Count == 2) pastBothVisits++;
                    Console.WriteLine($"R mode=runs g={g} ch={s.Chapter}{(s.Heroic ? "H" : "")} explorer={s.Class} wins={s.Wins} end={(faulted ? "FAULT" : stop != null ? "BLOCKED-" + stop : s.Phase.ToString())} lostTo={s.LostTo ?? "-"} deck={s.Deck.Count}"
                        + $" mods={s.DeckMods.Count} healthBonus={s.HealthBonus} taverns={string.Join(",", s.TavernsDone)} passives={string.Join(",", s.Passives)} treasures={string.Join(",", s.Treasures)}"
                        + $" stored={string.Join(",", rec.Progress.PlagueHealth.Select(h => h.Chapter + ":" + h.Health))}");
                }
        Console.WriteLine($"deepest run: {deepest} wins; runs past both tavern visits: {pastBothVisits}");
        break;
    }
    case "decks":
    {
        if (FirstBlock(ChapterRun(explorers[0], chapters[0].Chapter, seedBase)) != null) break;
        var only = List("BOSSES");
        int turn = 0;
        foreach (var boss in retail.LevelDecks.Keys.Where(id => only == null || only.Contains(id)).OrderBy(x => x, StringComparer.Ordinal))
            foreach (var ch in chapters)
                foreach (var level in ch.Levels.Where(l => l.Value.Contains(boss)).Select(l => l.Key))
                {
                    var c = explorers[turn++ % explorers.Count];
                    var rec = Rec(ChapterRun(c, ch.Chapter, seedBase + 100L * level + turn));
                    var s = rec.Run;
                    s.Bosses[level - 1] = boss;
                    s.Wins = level - 1;
                    if (rules.IsPlagueLord(boss)) RetailProgressRules.StageIfDue(rules, s, rec.Progress);
                    if (StepBlock($"mode=decks boss={boss} level={level}", s) != null) continue;
                    Play($"mode=decks boss={boss} level={level}", rec, rec.Progress);
                }
        break;
    }
    case "ties":
    {
        if (FirstBlock(ChapterRun(explorers[0], chapters[0].Chapter, seedBase)) != null) break;
        foreach (var c in explorers)
            for (int g = 0; g < n; g++)
            {
                var rec = Rec(ChapterRun(c, chapters[0].Chapter, seedBase + 2000L + 1000L * retail.Classes.IndexOf(c) + g));
                rec.Run.Wins = 2;
                if (StepBlock($"mode=ties g={g} explorer={c.Class}", rec.Run) != null) continue;
                Play($"mode=ties g={g}", rec, rec.Progress, forceTie: true);
                if (rec.Run.TieIndex == 0 && rec.Run.Wins == 2 && rec.Run.Active && rec.Run.Tavern == null)
                {
                    failed++;
                    Console.Error.WriteLine($"  CHECK mode=ties g={g} {c.Class}: the retried round is still open with no tie recorded");
                }
            }
        Console.WriteLine($"forced ties {forcedTies}");
        break;
    }
    default: throw new Exception("unknown MODE " + mode);
}

foreach (var kv in SearchTelemetry.Details()) Console.Error.WriteLine($"SWALLOWED {kv.Value} x {kv.Key}");
Console.WriteLine($"retail run harness: mode {mode}, heroic {heroic}, explorers {explorers.Count}, n {n}, seed base {seedBase}");
Console.WriteLine($"fights {fights}, tavern visits {visits}, player wins {playerWins}, boss wins {bossWins}, turn caps {caps}, ties {ties}, swallowed leaf exceptions {SearchTelemetry.SwallowedLeafErrors}");
Console.WriteLine($"RETAIL_RUN faults={faults} fallbacks={bossFallbacks + playerFallbacks} failed={failed} blocked={string.Join(",", blocked)}");
return faults + failed + bossFallbacks + playerFallbacks + SearchTelemetry.SwallowedLeafErrors;
