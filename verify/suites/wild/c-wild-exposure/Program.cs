using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.RandomPools;
using SabberStoneCore.Tasks.PlayerTasks;

// Wild Task W0.8 (docs/superpowers/plans/2026-12-07-wild-format-and-old-expansions.md, pass rule G4): the per-set exposure
// harness. It treats SET as opened (WildFormat.OverrideOpenedForHarness, first), builds Wild decks that hold the set's cards and
// plays them in real Wild games (FormatType.FT_WILD, GenerationFormat.Wild), the fair AI on both sides (PlayGame.Loop, a copy of
// p9/c-bosspilot-run's), and counts how often each card of the set was drawn and played.
//   MODE=wildset   SET=<set name>: every card of the set (WildFormat.SetCards, ordered by dbfId; FROM / N take a card-index range
//                  of that list) in at least GAMES decks. A deck is one class: its set cards of that class and the set's neutral
//                  cards, spread so each card is in GAMES decks (a neutral card's k-th deck is class (index + k) mod 11, a
//                  multi-class card's its classes in turn), at most PER_DECK (default 10) set cards a deck, two copies each
//                  (one of a Legendary), filled to the deck size with Wild-legal Classic cards (Standard cards when Classic runs
//                  out) by a fixed ordinal rule. Decks are played in pairs: deck 2g against deck 2g + 1 in game g.
//                  ONLY=id,id (combined Wild run sweep, design D6) keeps only those cards of the set, before FROM / N.
//   MODE=wildcard  SET=<set name> IDS=id,id: each named card in player 1's opening hand (GameConfig.Player1OpeningSlots, kept
//                  in the mulligan) for GAMES games, against a filler deck.
//   MODE=universe  (no SET; combined Wild run design D6) one "U card=<id> set=<set name> standard=<0|1> excluded=<0|1>" line per
//                  print of the combined universe, the cards its exclusion list keeps out included (CombinedUniverse.Reason null
//                  or excluded), ordered by dbfId: the input of tools/wild_sweep.py, the same whatever the list holds.
// Every deck passes the checks LocalShop.ValidateDeck(..., format: "Wild") makes of a deck's cards: Wild legality
// (LocalCardCatalog.IsWildLegal), copy limits across printings (LocalCardCatalog.WithinCopyLimits), the class and rune rules
// (LocalDecks), the deck size and the sideboard rules (DeckbuildingRules.Validate). A deck that fails is a fault.
// Game g: seed SEED_BASE + g (default 9300000), the fair AI on both sides, turn cap 100. At every pending Discover or Choose that
// a side is about to answer on its own turn, the game is saved (Game.SaveSnapshot) and loaded back (Game.LoadSnapshot); the
// loaded game must offer the same options (entity and card ids) with the Wild pool, or it counts a snapfail. Play goes on with
// the loaded game. "played" = the card left the hand by a play action of either side. A set card that changes in hand counts as
// itself (W1.3): a hand entity once seen as a set card keeps that origin (Shifting Scroll, a Worgen), and an Unidentified card's
// revealed forms (its Entourage, ChangeUnidentifiedTask on entering the hand) and a remixed card's forms count as it.
// A game that faults, falls back, fails a snapshot or swallows a leaf exception also prints, on stderr, a CONTEXT line (the last task and its card,
// each side's played set cards in order, the set cards on the boards), each swallowed "Type: message" of that game, and a fault's
// full message and the top of its stack; its G line ends with swallowed=<n> when it swallowed any.
// A game that kills the process (a stack overflow) or hangs it is found again with two settings that change nothing else (the decks
// and seeds stay): SKIP=g,g prints those games as "result=FAULT aborted" without playing them, and GAME=g plays only game g and
// prints each task it decides on stderr ("TRACE g<g> t<turn> <task type>:<card>"), so the last TRACE line names the play it died in,
// and each distinct exception thrown in it, caught or not ("FIRSTCHANCE g<g> <type>: <message>" and its frames as "FIRSTAT g<g>"),
// so an exception the fair AI turned into a fallback, or a snapshot load refused, shows where it was thrown.
// Output: one G line per game, one "C card=<id> decks=<n> drawn=<n> played=<n>" line per card, and the summary line last:
//   S set=<SET> cards=<n> unplayed=<n> games=<n> faults=<n> fallbacks=<n> swallowed=<n> snapshots=<n> snapfail=<n> poolsha=<hex>
// Pass (G4): unplayed=0 faults=0 fallbacks=0 swallowed=0 snapfail=0, and run 1 = run 2 (bp.sh same wildset-<SET>).

string Env(string name) => Environment.GetEnvironmentVariable(name) is string v && v.Length > 0 ? v : null;
string[] List(string name) => Env(name)?.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
string mode = Env("MODE") ?? "wildset";
if (mode == "universe")
{
    var policy = OfflinePoolPolicy.Load();
    foreach (var c in Cards.All.Where(c => CombinedUniverse.Reason(c) is null or CombinedUniverse.Excluded).OrderBy(c => c.AssetId))
        Console.WriteLine($"U card={c.Id} set={WildFormat.SetName((int)c.Set)} standard={(policy.IsStandard(c) ? 1 : 0)}"
            + $" excluded={(CombinedUniverse.IsExcluded(c.Id) ? 1 : 0)}");
    return 0;
}
string setName = Env("SET") ?? throw new Exception("SET is required");
int perCard = Env("GAMES") is string gs ? int.Parse(gs) : 4;
int perDeck = Env("PER_DECK") is string pd ? int.Parse(pd) : 10;
long seedBase = Env("SEED_BASE") is string sb ? long.Parse(sb) : 9300000;
var skipGames = new HashSet<int>((List("SKIP") ?? new string[0]).Select(int.Parse));
int traceGame = Env("GAME") is string tg ? int.Parse(tg) : -1;
if (traceGame >= 0)
{
    var thrown = new HashSet<string>(StringComparer.Ordinal);
    bool inHandler = false;
    AppDomain.CurrentDomain.FirstChanceException += (_, e) =>
    {
        if (inHandler) return;
        inHandler = true;
        try
        {
            var frames = new StackTrace(1, false).GetFrames().Select(f => f.GetMethod()).Where(m => m != null)
                .Select(m => m.DeclaringType?.FullName + "." + m.Name).Take(30).ToList();
            string head = e.Exception.GetType().Name + ": " + e.Exception.Message.Split('\n')[0];
            if (thrown.Add(head + " @ " + string.Join(" < ", frames.Take(4))))
            {
                Console.Error.WriteLine($"  FIRSTCHANCE g{traceGame} {head}");
                foreach (string f in frames) Console.Error.WriteLine($"  FIRSTAT g{traceGame} at {f}");
            }
        }
        finally { inHandler = false; }
    };
}
const int TurnCap = 100;

// The set: a planned Wild set is opened for this process (before anything builds a Wild pool); an always-Wild set (Basic,
// Classic, Hall of Fame, Legacy) needs no override.
var planned = WildFormat.Sets.FirstOrDefault(s => s.Name == setName);
int setId;
if (planned != null) { WildFormat.OverrideOpenedForHarness(new[] { setName }); setId = planned.SetId; }
else
{
    var always = WildFormat.AlwaysWildSets.Where(kv => kv.Value == setName).ToList();
    if (always.Count != 1) throw new Exception("not a planned or always-Wild set: " + setName);
    WildFormat.OverrideOpenedForHarness(new string[0]);
    setId = always[0].Key;
}
string poolSha = planned != null ? WildFormat.PackPoolSha256(WildFormat.PackCards(setName)) : "-";
var setCards = WildFormat.SetCards(setId).Where(LocalCardCatalog.IsWildLegal).ToList();
if (setCards.Count == 0) throw new Exception("no Wild-legal card in " + setName);

var heroes = LocalCoreProgression.Heroes;
CardClass ClassOf(string hero) => LocalDecks.HeroClass(hero);
// The heroes whose decks may hold a card; all of them for a neutral card.
List<string> HeroesFor(Card card) => heroes.Where(h => LocalDecks.IsAllowedInDeck(card, ClassOf(h))).ToList();
bool Neutral(Card card) => HeroesFor(card).Count == heroes.Length;

// The filler: Wild-legal Classic (EXPERT1) cards, then Standard cards, not of the set under test, no Legendary, no sideboard or
// deck-size card, no Death Knight card (runes), ordinal by id.
var setIds = new HashSet<string>(setCards.Select(c => c.Id), StringComparer.Ordinal);
// An Unidentified set card's revealed forms, to the set card.
var revealedFrom = new Dictionary<string, string>(StringComparer.Ordinal);
foreach (var c in setCards)
    if (c.Power?.Trigger?.SingleTask is SabberStoneCore.Tasks.SimpleTasks.ChangeUnidentifiedTask && c.Entourage != null)
        foreach (string form in c.Entourage) revealedFrom[form] = c.Id;
// A remixed set card (a draw trigger in hand that turns it into one of its forms <id>t, <id>t2, ...: the JAM_ cards, combined Wild
// run sweep) counts its forms as it.
foreach (var c in setCards)
    if (c.Power?.Trigger is SabberStoneCore.Triggers.MultiTrigger multi
        && multi.Any(t => t.Type == TriggerType.DRAW && t.TriggerActivation == TriggerActivation.HAND))
        foreach (var form in Cards.All.Where(f => !f.Collectible && System.Text.RegularExpressions.Regex.IsMatch(f.Id, "^" + c.Id + @"t\d*$")))
            revealedFrom[form.Id] = c.Id;
bool Filler(Card c) => c.Collectible && c.Implemented && LocalCardCatalog.IsWildLegal(c) && !setIds.Contains(c.Id) && c.Rarity != Rarity.LEGENDARY
    && (c.Type == CardType.MINION || c.Type == CardType.SPELL) && !DeckbuildingRules.HasSideboard(c.Id) && LocalDecks.DeckSize(new[] { c.Id }) == 30
    && c.Class != CardClass.DEATHKNIGHT;
var classic = Cards.All.Where(c => (int)c.Set == 3 && Filler(c)).OrderBy(c => c.Id, StringComparer.Ordinal).ToList();
var standard = Cards.All.Where(c => (int)c.Set != 3 && LocalCardCatalog.IsStandard(c) && Filler(c)).OrderBy(c => c.Id, StringComparer.Ordinal).ToList();

int deckCount = 0;
// A finished deck: the set cards given, filled to the deck size from the filler list of the hero, starting at an offset of the
// deck's number; every filler card that would break a deck rule is skipped. Null and a reason when the deck fails the checks.
(string[] Ids, string Why) Fill(string hero, IReadOnlyList<string> core)
{
    var cls = ClassOf(hero);
    int n = deckCount++;
    var ids = new List<string>(core);
    int size = LocalDecks.DeckSize(ids);
    foreach (var source in new[] { classic, standard })
    {
        var pool = source.Where(c => LocalDecks.IsAllowedInDeck(c, cls)).ToList();
        for (int i = 0; i < pool.Count && ids.Count < size; i++)
        {
            var c = pool[(n * 7 + i) % pool.Count];
            for (int copy = 0; copy < 2 && ids.Count < size; copy++)
            {
                ids.Add(c.Id);
                if (!LocalCardCatalog.WithinCopyLimits(ids)) { ids.RemoveAt(ids.Count - 1); break; }
            }
        }
    }
    string why = Check(hero, ids);
    return (why == null ? ids.ToArray() : null, why);
}
// The deck-card checks of LocalShop.ValidateDeck(..., format: "Wild"), without the ledger (the harness owns every card).
string Check(string hero, List<string> ids)
{
    var cls = ClassOf(hero);
    if (ids.Count != LocalDecks.DeckSize(ids)) return "size " + ids.Count + " of " + LocalDecks.DeckSize(ids);
    if (ids.GroupBy(id => id).Any(g => g.Count() > (Cards.FromId(g.Key).Rarity == Rarity.LEGENDARY ? 1 : 2))) return "copies";
    if (!LocalCardCatalog.WithinCopyLimits(ids)) return "copies across printings";
    var bad = ids.FirstOrDefault(id => !LocalCardCatalog.IsWildLegal(Cards.FromId(id)) || !LocalDecks.IsAllowedInDeck(Cards.FromId(id), cls));
    if (bad != null) return "card " + bad;
    try { LocalDecks.ValidateRunes(ids.Select(Cards.FromId), cls); DeckbuildingRules.Validate(ids, null, FormatType.FT_WILD); }
    catch (InvalidOperationException e) { return e.Message; }
    return null;
}
bool RunesOk(string hero, IEnumerable<string> ids)
{
    try { LocalDecks.ValidateRunes(ids.Select(Cards.FromId), ClassOf(hero)); return true; } catch (InvalidOperationException) { return false; }
}
IEnumerable<string> Copies(Card c) => Enumerable.Repeat(c.Id, c.Rarity == Rarity.LEGENDARY ? 1 : 2);

// ---- the pilots (p9/c-bosspilot-run RunPilot.Replan: an AutoDeckPlan of the deck, steady pacing, never concedes)
var testBudget = new Budget(6000, 2000, 300, 6, 3, 100, 8, turnSearchSeconds: 6, turnWallSeconds: 8);
(LocalDeck Deck, DeckPlan Plan, NpcProfile Profile) Pilot(string tag, string hero, string[] ids)
{
    var card = Cards.FromId(hero);
    string deckId = "wild-exposure:" + tag;
    var deck = new LocalDeck(deckId, "Wild exposure", hero, "Wild exposure", "Wild exposure", NpcDeckLibrary.StyleFor(DeckArchetype.Midrange),
        new string[0], ids, "wild-exposure");
    var entry = new NpcDeckEntry(deckId, 1, "Wild exposure", card.Class.ToString(), hero, "wild-exposure", "wild-exposure", null,
        new NpcDeckTags(DeckArchetype.Midrange, 3, 1, 0, 3, LadderBand.Bronze, LadderBand.Legend), null,
        ids.GroupBy(id => id, StringComparer.Ordinal).Select(g => new NpcDeckCard(g.Key, g.Count())), new NpcDeckSideboard[0]);
    var plan = AutoDeckPlan.Derive(entry);
    var personality = new Personality(.6, 1.2, .25, .5, new EmoteProfile(0, 30), .5, 0, int.MaxValue);
    var profile = new NpcProfile("wild.exposure." + tag, 1, "Wild exposure", deckId, null, 0, personality, NpcCatalog.All[0].Budget, plan.Id)
        .WithBudget(testBudget);
    return (deck, plan, profile);
}

// ---- the counters
var decksOf = new SortedDictionary<string, int>(StringComparer.Ordinal);
var drawn = new SortedDictionary<string, int>(StringComparer.Ordinal);
var played = new SortedDictionary<string, int>(StringComparer.Ordinal);
foreach (var c in setCards) { decksOf[c.Id] = 0; drawn[c.Id] = 0; played[c.Id] = 0; }
int games = 0, faults = 0, fallbacks = 0, snapshots = 0, snapfail = 0;
void Bump(SortedDictionary<string, int> d, string id) { if (d.ContainsKey(id)) d[id]++; }

// A pending Discover or Choose the side to act must answer: its key (controller, entity and card ids), or null.
string Pending(Game g)
{
    foreach (var p in new[] { g.Player1, g.Player2 })
        if (p.Choice != null && p.Choice.ChoiceType != ChoiceType.MULLIGAN)
            return p.PlayerId + ":" + p.Choice.ChoiceType + ":" + string.Join(",", p.Choice.Choices.Select(id => id + "=" + g.IdEntityDic[id].Card.Id));
    return null;
}

// One game: deck a (player 1) against deck b (player 2). keep: player 1's opening-slot indices, kept in the mulligan.
string Play(int g, string heroA, string[] a, string heroB, string[] b, int[] keep)
{
    var cfg = new GameConfig
    {
        RandomSeed = seedBase + g, Shuffle = true, SkipMulligan = false, History = false, Logging = false, StartPlayer = 1,
        FormatType = FormatType.FT_WILD, PoolFormat = GenerationFormat.Wild,
        Player1HeroClass = ClassOf(heroA), Player1HeroCard = Cards.FromId(heroA), Player1Deck = a.Select(Cards.FromId).ToList(),
        Player2HeroClass = ClassOf(heroB), Player2HeroCard = Cards.FromId(heroB), Player2Deck = b.Select(Cards.FromId).ToList(),
        Player1OpeningSlots = keep
    };
    var pa = Pilot("g" + g + ".a", heroA, a);
    var pb = Pilot("g" + g + ".b", heroB, b);
    var game = new Game(cfg);
    var seen = new HashSet<(int, string)>();
    var origin = new Dictionary<int, string>();
    // The set card a hand entity counts as: its own id, its origin once seen as a set card, or an Unidentified card's.
    string SetCardOf(IPlayable e) => setIds.Contains(e.Card.Id) ? e.Card.Id : origin.TryGetValue(e.Id, out string o) ? o
        : revealedFrom.TryGetValue(e.Card.Id, out string u) ? u : null;
    void Look(Game at)
    {
        foreach (var p in new[] { at.Player1, at.Player2 })
            foreach (var e in p.HandZone)
            {
                string id = SetCardOf(e);
                if (id == null) continue;
                origin[e.Id] = id;
                if (seen.Add((p.PlayerId, id))) Bump(drawn, id);
            }
    }
    game.StartGame();
    // Origins of the opening hands before any turn starts (a card that changes at the start of a turn, such as Shifting Scroll).
    foreach (var p in new[] { game.Player1, game.Player2 })
        foreach (var e in p.HandZone) if (SetCardOf(e) is string first) origin[e.Id] = first;
    var keepIds = new HashSet<string>((keep ?? new int[0]).Select(k => a[k]), StringComparer.Ordinal);
    void Mulligan(Controller who, (LocalDeck Deck, DeckPlan Plan, NpcProfile Profile) p, CardClass opponent, HashSet<string> must)
    {
        var view = new MulliganView(who.Choice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
            false, p.Deck.CardIds, opponent);
        var kept = BotDriver.Mulligan(view, new DeckPlanMulligan(p.Plan)).ToList();
        foreach (int id in who.Choice.Choices) if (must.Contains(SetCardOf(game.IdEntityDic[id]) ?? game.IdEntityDic[id].Card.Id) && !kept.Contains(id)) kept.Add(id);
        game.Process(ChooseTask.Mulligan(who, kept));
    }
    Mulligan(game.Player1, pa, game.Player2.Hero.Card.Class, keepIds);
    Mulligan(game.Player2, pb, game.Player1.Hero.Card.Class, new HashSet<string>());
    game.MainBegin();
    games++;
    Look(game);
    var sideA = new FairSide(game, game.Player1.PlayerId, pa.Deck.Style, new GoldenPilot(pa.Profile, pa.Plan, null, null), pa.Profile, "g" + g + " p1");
    var sideB = new FairSide(game, game.Player2.PlayerId, pb.Deck.Style, new GoldenPilot(pb.Profile, pb.Plan, null, null), pb.Profile, "g" + g + " p2");
    var done = new HashSet<string>(StringComparer.Ordinal);
    int snaps = 0, fails = 0, decisions = 0, fb = 0;
    // For the CONTEXT line: the swallowed leaf exceptions before this game, the last task, each side's played set cards.
    int leafBefore = SearchTelemetry.SwallowedLeafErrors;
    var leafKeysBefore = SearchTelemetry.Details().ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);
    string lastTask = "-";
    var playedBy = new Dictionary<int, List<string>> { [game.Player1.PlayerId] = new List<string>(), [game.Player2.PlayerId] = new List<string>() };
    Exception fault = null;
    string result;
    var sw = Stopwatch.StartNew();
    try
    {
        while (true)
        {
            Game current = game;
            PlayerTask Decide(FairSide side)
            {
                Look(current);
                string key = Pending(current);
                if (key != null && done.Add(key))
                {
                    // Save and load at the pending choice; play goes on with the loaded game.
                    snaps++; snapshots++;
                    Game loaded = null;
                    try { loaded = Game.LoadSnapshot(current.SaveSnapshot()); }
                    catch (Exception e) { Console.Error.WriteLine($"  SNAPFAIL g{g} t{current.Turn}: {e.GetType().Name}: {e.Message.Split('\n')[0]}"); }
                    if (loaded == null || Pending(loaded) != key || loaded.PoolFormat != GenerationFormat.Wild || MatchRandomPool.For(loaded).Format != GenerationFormat.Wild)
                    {
                        fails++; snapfail++;
                        if (loaded != null) Console.Error.WriteLine($"  SNAPFAIL g{g} t{current.Turn}: {key} -> {Pending(loaded)} pool {loaded.PoolFormat}");
                    }
                    else throw new SwapGame(loaded);
                }
                var task = side.Decide();
                lastTask = task == null ? "-" : task.PlayerTaskType + (task.Source != null ? ":" + task.Source.Card.Id : "");
                if (g == traceGame) Console.Error.WriteLine($"  TRACE g{g} t{current.Turn} {lastTask}");
                if (task is PlayCardTask play && play.Source != null && SetCardOf(play.Source) is string playedId)
                {
                    Bump(played, playedId);
                    playedBy[task.Controller.PlayerId].Add(playedId);
                }
                return task;
            }
            try
            {
                PlayGame.Loop(current, TurnCap, () => Decide(sideB), () => Decide(sideA), null, actionLimit: 15 * TurnCap);
                break;
            }
            catch (SwapGame swap)
            {
                decisions += sideA.Decisions + sideB.Decisions; fb += sideA.Fallbacks + sideB.Fallbacks;
                game = swap.Game;
                var na = new FairSide(game, game.Player1.PlayerId, pa.Deck.Style, sideA.Golden, sideA.Profile, "g" + g + " p1") { DecisionIndex = sideA.DecisionIndex };
                var nb = new FairSide(game, game.Player2.PlayerId, pb.Deck.Style, sideB.Golden, sideB.Profile, "g" + g + " p2") { DecisionIndex = sideB.DecisionIndex };
                sideA = na; sideB = nb;
            }
        }
        decisions += sideA.Decisions + sideB.Decisions; fb += sideA.Fallbacks + sideB.Fallbacks;
        result = game.State != State.COMPLETE ? "turn-cap" : game.Player1.PlayState == PlayState.WON ? "p1" : game.Player2.PlayState == PlayState.WON ? "p2" : "tie";
        result = $"result={result} turns={game.Turn} decisions={decisions}";
    }
    catch (Exception e)
    {
        decisions += sideA.Decisions + sideB.Decisions; fb += sideA.Fallbacks + sideB.Fallbacks;
        faults++; result = "result=FAULT " + e.GetType().Name + ": " + e.Message.Split('\n')[0];
        fault = e;
    }
    fallbacks += fb;
    int leaf = SearchTelemetry.SwallowedLeafErrors - leafBefore;
    if (fault != null || fb > 0 || leaf > 0 || fails > 0)
    {
        string Played(Controller p) => string.Join(",", playedBy[p.PlayerId]);
        string Board(Controller p) => string.Join(",", p.BoardZone.Select(m => m.Card.Id).Where(setIds.Contains));
        Console.Error.WriteLine($"  CONTEXT g{g} t{game.Turn} last={lastTask} p1played={Played(game.Player1)} p2played={Played(game.Player2)}"
            + $" p1board={Board(game.Player1)} p2board={Board(game.Player2)}");
        foreach (var kv in SearchTelemetry.Details())
        {
            int n = kv.Value - (leafKeysBefore.TryGetValue(kv.Key, out int before) ? before : 0);
            if (n > 0) Console.Error.WriteLine($"  SWALLOWED g{g} {n} x {kv.Key}");
        }
        if (fault != null)
        {
            foreach (string line in fault.Message.Split('\n').Take(12)) Console.Error.WriteLine($"  FAULTMSG g{g} {line.TrimEnd()}");
            foreach (string line in (fault.StackTrace ?? "").Split('\n').Take(8)) Console.Error.WriteLine($"  FAULTAT g{g} {line.Trim()}");
        }
    }
    return $"{result} fallbacks={fb} snapshots={snaps}{(fails > 0 ? " snapfail=" + fails : "")}{(leaf > 0 ? " swallowed=" + leaf : "")} {sw.ElapsedMilliseconds / 1000.0,6:F1}s";
}

void RunGame(int g, string heroA, string[] a, string heroB, string[] b, int[] keep, string head)
{
    if (traceGame >= 0 && g != traceGame) return;
    if (skipGames.Contains(g))
    {
        faults++;
        Console.WriteLine($"G g={g} seed={seedBase + g} {head} p1={heroA} p2={heroB} result=FAULT aborted: the process died in this game (SKIP)");
        return;
    }
    string line = Play(g, heroA, a, heroB, b, keep);
    Console.WriteLine($"G g={g} seed={seedBase + g} {head} p1={heroA} p2={heroB} {line}");
}
string FillerHero(int i) => heroes[i % heroes.Length];

switch (mode)
{
    case "wildset":
    {
        var only = List("ONLY");
        var stray = only?.FirstOrDefault(id => !setIds.Contains(id));
        if (stray != null) throw new Exception(stray + " is not a Wild-legal card of " + setName);
        var listed = only == null ? setCards : setCards.Where(c => only.Contains(c.Id)).ToList();
        int from = Env("FROM") is string fs ? int.Parse(fs) : 0;
        int count = Env("N") is string ns ? int.Parse(ns) : listed.Count - from;
        var cards = listed.Skip(from).Take(count).ToList();
        foreach (var c in setCards.Except(cards).ToList()) { decksOf.Remove(c.Id); drawn.Remove(c.Id); played.Remove(c.Id); }
        // The k-th deck of each card: its hero.
        var wants = new Dictionary<string, List<int>>(StringComparer.Ordinal);   // hero -> card indices, in card order, k-major
        foreach (string h in heroes) wants[h] = new List<int>();
        for (int k = 0; k < perCard; k++)
            for (int i = 0; i < cards.Count; i++)
            {
                var hs = HeroesFor(cards[i]);
                if (hs.Count == 0) { Console.WriteLine($"C card={cards[i].Id} no class may hold it"); continue; }
                string h = Neutral(cards[i]) ? heroes[(from + i + k) % heroes.Length] : hs[k % hs.Count];
                wants[h].Add(i);
            }
        // Packed per hero: each card into the first open deck of that hero that does not hold it yet and keeps its runes.
        var decks = new List<(string Hero, List<int> Cards)>();
        foreach (string h in heroes)
        {
            var open = new List<List<int>>();
            foreach (int i in wants[h])
            {
                var into = open.FirstOrDefault(d => d.Count < perDeck && !d.Contains(i) && RunesOk(h, d.Append(i).SelectMany(x => Copies(cards[x]))));
                if (into == null) { into = new List<int>(); open.Add(into); }
                into.Add(i);
            }
            foreach (var d in open) decks.Add((h, d));
        }
        var built = new List<(string Hero, string[] Ids)>();
        foreach (var d in decks)
        {
            var (ids, why) = Fill(d.Hero, d.Cards.SelectMany(i => Copies(cards[i])).ToList());
            if (ids == null) { faults++; Console.WriteLine($"G deck={built.Count} hero={d.Hero} result=FAULT deck: {why} ({string.Join(",", d.Cards.Select(i => cards[i].Id))})"); continue; }
            foreach (int i in d.Cards) decksOf[cards[i].Id]++;
            built.Add((d.Hero, ids));
        }
        for (int g = 0; 2 * g < built.Count; g++)
        {
            var a = built[2 * g];
            var b = 2 * g + 1 < built.Count ? built[2 * g + 1] : (Hero: FillerHero(g), Ids: Fill(FillerHero(g), new List<string>()).Ids);
            RunGame(g, a.Hero, a.Ids, b.Hero, b.Ids, null, $"decks={2 * g},{(2 * g + 1 < built.Count ? (2 * g + 1).ToString() : "filler")}");
        }
        break;
    }
    case "wildcard":
    {
        var ids = List("IDS") ?? throw new Exception("MODE=wildcard needs IDS");
        foreach (var c in setCards.Where(c => !ids.Contains(c.Id)).ToList()) { decksOf.Remove(c.Id); drawn.Remove(c.Id); played.Remove(c.Id); }
        int g = 0;
        for (int j = 0; j < ids.Length; j++)
        {
            var card = Cards.FromId(ids[j]);
            if (card == null || !setIds.Contains(card.Id)) throw new Exception(ids[j] + " is not a card of " + setName);
            var hs = HeroesFor(card);
            for (int k = 0; k < perCard; k++, g++)
            {
                string h = Neutral(card) ? heroes[(j + k) % heroes.Length] : hs[k % hs.Count];
                var core = Copies(card).ToList();
                var (a, why) = Fill(h, core);
                string hb = FillerHero(g + 5);
                var b = Fill(hb, new List<string>()).Ids;
                if (a == null || b == null) { faults++; Console.WriteLine($"G g={g} card={card.Id} result=FAULT deck: {why}"); continue; }
                decksOf[card.Id]++;
                RunGame(g, h, a, hb, b, Enumerable.Range(0, core.Count).ToArray(), "card=" + card.Id);
            }
        }
        break;
    }
    default: throw new Exception("unknown MODE " + mode);
}

foreach (var kv in SearchTelemetry.Details()) Console.Error.WriteLine($"SWALLOWED {kv.Value} x {kv.Key}");
foreach (var id in decksOf.Keys) Console.WriteLine($"C card={id} decks={decksOf[id]} drawn={drawn[id]} played={played[id]}");
int unplayed = played.Count(kv => kv.Value == 0);
int swallowed = SearchTelemetry.SwallowedLeafErrors;
Console.WriteLine($"S set={setName} cards={decksOf.Count} unplayed={unplayed} games={games} faults={faults} fallbacks={fallbacks} swallowed={swallowed} snapshots={snapshots} snapfail={snapfail} poolsha={poolSha}");
return unplayed + faults + fallbacks + swallowed + snapfail;

/// <summary>Thrown out of a side's decision to go on with the game loaded from a snapshot.</summary>
internal sealed class SwapGame : Exception
{
    internal readonly Game Game;
    internal SwapGame(Game game) : base("swap") { Game = game; }
}
