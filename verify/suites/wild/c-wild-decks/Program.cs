using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

// c-wild-decks: the combined Wild run's 33 starter decks and its meta recipe book, chunk C3
// (docs/superpowers/specs/2026-12-13-combined-wild-run-design.md G3, D4).
//   D  the decks: every class row lists three Wild ruleset starters (wild_<class>_<slug>) and its build deck; each starter holds
//      StarterSize cards, at most 2 copies, 1 of a Legendary, at most 2 cards costing 6 or more, no hero card, its display card
//      first; the shipped data validates (the Wild ruleset's card legality and the player admission); broken shapes fail by name,
//      a wildDecks map (decks-wild-v1.json, not run-v1.json: that is a hashed input of catalog-v1.json) naming no row is refused
//   P  the picker in the Wild ruleset: each class row shows its 3 Wild decks and Build Deck (4 options, the native feed's pouch
//      count, as in the legacy ruleset, whose decks do not move), deck 2 on <row>_floor3, deck 3 on <row>_floor5, each option's
//      first card its display card; without decks-wild-v1.json the rows hold no Wild decks
//   R  the meta recipe book (meta-recipes-v1.json): one recipe per archetype, three per class, every one usable and silent;
//      each seeded deck's swaps (its cards outside its recipe) are listed; a broken recipe is set aside with a note and never
//      fails the run data
//   T  admission inputs: the legacy Secret priors are those of the data without Wild decks; a treasure scoped to a Wild deck
//      counts for its class
//   Q  the Quest Mage start: Open the Waygate is in the run player's opening hand through the run setup, and six spells that did
//      not start in the deck complete it (Time Warp in hand)
//   G  every starter plays two real run games through the run setup (DungeonRun.BuildPlan -> DungeonRunSetup.Configure /
//      ApplyAfterStart) against its run's first (act 1) boss, the fair AI on both sides: 0 faults, 0 fallbacks, 0 swallowed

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

int failures = 0, passes = 0;
void Check(string name, bool ok, string detail = "")
{
    if (ok) passes++; else failures++;
    Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (detail.Length > 0 ? "  (" + detail + ")" : ""));
}
void Info(string line) => Console.WriteLine("INFO " + line);
var only = Environment.GetEnvironmentVariable("C_WILD_DECKS_ONLY") is string o && o.Length > 0 ? o.Split(',') : null;
void Guard(string name, Action body)
{
    if (only != null && !only.Contains(name)) return;
    try { body(); }
    catch (Exception e) { failures++; Console.WriteLine("FAIL " + name + " threw " + e.GetType().Name + ": " + e.Message.Split('\n')[0] + " @ " + (e.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim()); }
}

string root = VerifyPaths.Data;
string R(string f) => File.ReadAllText(Path.Combine(root, f));
DungeonRunData Load(string runJson = null, string wildDecks = null, string recipes = null)
{
    var d = DungeonRunData.Parse(runJson ?? R("dungeon-run/run-v1.json"), R("dungeon-run/pool-v1.json"), R("npc/decks-v1.json"),
        R("dungeon-run/catalog-v1.json"), R("dungeon-run/schedule-v1.json"), R("dungeon-run/tavern-v1.json"), R("dungeon-run/encounters-v1.json"),
        wildDecks ?? R("dungeon-run/decks-wild-v1.json"));
    d.MetaRecipes = DungeonRunMetaRecipes.Parse(recipes ?? R("dungeon-run/meta-recipes-v1.json"));
    return d;
}
DungeonRunData LoadLegacy() => DungeonRunData.Parse(R("dungeon-run/run-v1.json"), R("dungeon-run/pool-v1.json"), R("npc/decks-v1.json"),
    R("dungeon-run/catalog-v1.json"), R("dungeon-run/schedule-v1.json"), R("dungeon-run/tavern-v1.json"), R("dungeon-run/encounters-v1.json"));
var data = Load();
var run = new DungeonRun(data);
var all = new DungeonRunProfile(); all.Unlocked.AddRange(data.Unlocks.Keys);
var classRows = data.Classes.Where(c => !c.IsHero && !c.IsDual).ToList();
var wildDecks = classRows.SelectMany(c => c.WildDecks.Take(c.WildDecks.Count - 1)).Select(data.FindDeck).ToList();
string Slug(DungeonRunStarterDeck d) => d.Id.Substring(("wild_" + d.Class.ToLowerInvariant() + "_").Length);
int size = data.Rules.StarterSize;

// ============================================================ D. the decks
Guard("D", () =>
{
    Check("D1 eleven class rows, each with three Wild starters and its build deck last", classRows.Count == 11
        && classRows.All(c => c.WildDecks.Count == data.Rules.DeckOptions + 1 && c.WildDecks.Last() == c.BuildDeck(data).Id),
        string.Join(",", classRows.Select(c => c.Id + "=" + c.WildDecks.Count)));
    Check("D2 33 Wild starters, every one a decks-wild-v1.json row of its class named wild_<class>_<slug>",
        wildDecks.Count == 33 && wildDecks.All(d => d != null && d.Wild && d.Id.StartsWith("wild_" + d.Class.ToLowerInvariant() + "_"))
        && data.Decks.Count(d => d.Wild) == 33);
    foreach (var deck in wildDecks)
    {
        var cards = deck.Cards.Select(Cards.FromId).ToList();
        string curve = string.Join("", Enumerable.Range(0, 8).Select(c => cards.Count(x => Math.Min(x.Cost, 7) == c)));
        Info($"deck {deck.Id} \"{deck.Name}\" display {deck.DisplayCard} tags {string.Join("/", deck.TreasureTags)} curve0-7+ {curve} cards {string.Join(",", deck.Cards)}");
        var problems = DungeonRunValidator.WildStarterProblems(deck).ToList();
        Check($"D3 {deck.Id}: {size} cards, the deck rules", deck.Cards.Count == size && problems.Count == 0, string.Join(" | ", problems));
    }
    var errors = DungeonRunValidator.Validate(data, null);
    Check("D4 the shipped data validates (Wild legality and player admission of every starter card)", errors.Count == 0, string.Join(" | ", errors.Distinct().Take(60)));
    Check("D5 the starters use the repository's treasure tags", wildDecks.All(d => d.TreasureTags.Count > 0
        && d.TreasureTags.All(new[] { "minions", "spells", "weapons", "deathrattle", "heropower", "armor" }.Contains)));
    Check("D6 the starters' names and descriptions fit the picker", wildDecks.All(d => d.Name.Length <= DungeonRunValidator.MaxDeckName
        && d.Description.Length <= DungeonRunValidator.MaxDeckDescription) && wildDecks.Select(d => d.Name).Distinct().Count() == 33);
    var legacyPool = new HashSet<string>(data.LegacyPoolCards(), StringComparer.Ordinal);
    var fresh = wildDecks.SelectMany(d => d.Cards).Distinct().Where(id => !legacyPool.Contains(id)).OrderBy(id => id, StringComparer.Ordinal).ToList();
    Info($"starter cards {wildDecks.SelectMany(d => d.Cards).Distinct().Count()} distinct, {fresh.Count} outside the legacy pool");
    Check("D7 the starters reach past the legacy pool", fresh.Count > 0);

    // Each deck rule fails by name (the shape rules are DungeonRunValidator.WildStarterProblems, run by Validate).
    var basis = wildDecks.First(d => d.Id == "wild_mage_secret");
    DungeonRunStarterDeck With(params string[] cards) => new DungeonRunStarterDeck
    {
        Id = basis.Id, Class = basis.Class, Name = basis.Name, Description = basis.Description, Wild = true, DisplayCard = cards[0], Cards = cards.ToList(),
    };
    bool Says(DungeonRunStarterDeck d, string needle, out string seen)
    {
        var p = DungeonRunValidator.WildStarterProblems(d).ToList();
        seen = string.Join(" | ", p);
        return p.Any(x => x.Contains(needle));
    }
    string[] Base() => basis.Cards.ToArray();
    var three = Base(); three[2] = three[0]; three[3] = three[0];
    Check("D8 three copies of a card fail", Says(With(three), "times, at most 2", out string seen), seen);
    var legends = Base(); legends[8] = "EX1_559"; legends[9] = "EX1_559";
    Check("D9 two copies of a Legendary fail", Says(With(legends), "times, at most 1", out seen), seen);
    var big = Base(); big[7] = "CS2_032"; big[8] = "EX1_561"; big[9] = "EX1_559";
    Check("D10 three cards costing 6 or more fail", Says(With(big), "costing 6 or more", out seen), seen);
    var hero = Base(); hero[9] = "ICC_833";
    Check("D11 a hero card fails", Says(With(hero), "hero card", out seen), seen);
    var display = With(Base()); display.DisplayCard = basis.Cards[5];
    Check("D12 a display card not listed first fails", Says(display, "must be the first card", out seen), seen);
    var none = With(Base()); none.DisplayCard = null;
    Check("D13 a starter without a display card fails", Says(none, "needs a displayCard", out seen), seen);
    Check("D14 the shipped starters break none", wildDecks.All(d => !DungeonRunValidator.WildStarterProblems(d).Any()));
    var stray = JsonNode.Parse(R("dungeon-run/decks-wild-v1.json"));
    stray["wildDecks"]["NO_SUCH_ROW"] = new JsonArray("wild_mage_secret");
    bool strayRefused = false;
    try { Load(null, stray.ToJsonString()); } catch (InvalidDataException) { strayRefused = true; }
    Check("D15 a wildDecks map naming no class row is refused", strayRefused);
});

// ============================================================ P. the picker
Guard("P", () =>
{
    var locked = new DungeonRunProfile();
    var legacyData = LoadLegacy();
    Check("P0 without decks-wild-v1.json no row lists Wild decks", legacyData.Classes.All(c => c.WildDecks.Count == 0));
    foreach (var cls in classRows)
    {
        var wild = DungeonRunCatalog.Decks(run, all, cls.Id, DungeonRunRuleset.Wild);
        var legacy = DungeonRunCatalog.Decks(run, all, cls.Id);
        Check($"P1 {cls.Id}: the Wild picker shows its Wild decks and Build Deck, the legacy picker its decks",
            wild.Select(d => d.Id).SequenceEqual(cls.WildDecks) && legacy.Select(d => d.Id).SequenceEqual(cls.Decks)
            && legacy.Select(d => d.Id).SequenceEqual(legacyData.Class(cls.Id).Decks),
            string.Join(",", wild.Select(d => d.Id)));
        Check($"P2 {cls.Id}: four options in both rulesets (the native feed's pouches)", wild.Count == 4 && legacy.Count == 4 && wild.Last().IsBuild);
        string prefix = cls.Id.ToLowerInvariant();
        Check($"P3 {cls.Id}: deck 1 open, deck 2 on {prefix}_floor3, deck 3 on {prefix}_floor5",
            wild[0].UnlockKey == null && wild[0].IsDefault && wild[1].UnlockKey == prefix + "_floor3" && wild[2].UnlockKey == prefix + "_floor5");
        Check($"P4 {cls.Id}: a new profile opens deck 1 and Build Deck only",
            run.AvailableDecks(cls, locked, DungeonRunRuleset.Wild).Select(d => d.Id).SequenceEqual(new[] { cls.WildDecks[0], cls.WildDecks[3] }));
        Check($"P5 {cls.Id}: each fixed option's first card is its display card (the pouch card)",
            wild.Take(3).All(d => d.DisplayCard != null && d.CardIds.Count == size && d.CardIds[0] == d.DisplayCard));
        var row = DungeonRunCatalog.Classes(run, all, null, DungeonRunRuleset.Wild).First(c => c.Id == cls.Id);
        Check($"P6 {cls.Id}: the Wild class row defaults to deck 1", row.DefaultDeckId == cls.WildDecks[0] && row.DeckCount == 4);
    }
    var floor3 = new DungeonRunProfile(); floor3.Unlocked.Add("mage_floor3");
    Check("P7 the class ladder's floor-3 key opens Wild deck 2", run.AvailableDecks(data.Class("MAGE"), floor3, DungeonRunRuleset.Wild).Select(d => d.Id)
        .SequenceEqual(new[] { "wild_mage_secret", "wild_mage_reno", "mage_build" }));
});

// ============================================================ R. the meta recipe book
Guard("R", () =>
{
    var book = data.MetaRecipes;
    var notes = DungeonRunValidator.MetaRecipeNotes(data);
    Check("R1 the shipped book: 33 recipes, three per class row, every one usable and silent", book.Recipes.Count == 33 && notes.Count == 0
        && classRows.All(c => book.For(c.Id).Count() == 3), string.Join(" | ", notes.Take(4)));
    foreach (var recipe in book.Recipes)
    {
        int outside = recipe.Cards.Count(c => c.Outside != null);
        Info($"recipe {recipe.Id} \"{recipe.Archetype}\" {recipe.Size} cards deck {recipe.Deck ?? "none"} outside {outside}"
            + (outside > 0 ? " " + string.Join(",", recipe.Cards.Where(c => c.Outside != null).Select(c => c.Id + "=" + c.Outside)) : ""));
    }
    var seeded = book.Recipes.Where(r => r.Deck != null).ToList();
    Check("R2 every Wild starter but the Quest Mage was cut from one recipe", seeded.Select(r => r.Deck).OrderBy(x => x, StringComparer.Ordinal)
        .SequenceEqual(wildDecks.Select(d => d.Id).Where(id => id != "wild_mage_quest").OrderBy(x => x, StringComparer.Ordinal)));
    Check("R3 a recipe and the deck it seeded are of one class and archetype slug", seeded.All(r => data.FindDeck(r.Deck).Class == r.Class
        && r.Id == "meta_" + r.Class.ToLowerInvariant() + "_" + Slug(data.FindDeck(r.Deck))));
    foreach (var deck in wildDecks)
    {
        var recipe = seeded.FirstOrDefault(r => r.Deck == deck.Id);
        var swaps = recipe == null ? deck.Cards.Distinct().ToList() : deck.Cards.Distinct().Where(id => recipe.Cards.All(c => c.Id != id)).ToList();
        Info($"swaps {deck.Id} from {recipe?.Id ?? "the brief's Quest Mage core"}: {(swaps.Count == 0 ? "none" : string.Join(",", swaps))}");
    }

    string Book(Func<JsonObject, JsonObject> edit)
    {
        var node = JsonNode.Parse(R("dungeon-run/meta-recipes-v1.json")).AsObject();
        var first = node["recipes"].AsArray()[0].AsObject();
        edit(first);
        return node.ToJsonString();
    }
    (List<string> Notes, DungeonRunData Data) Try(string json)
    {
        var d = Load(recipes: json);
        return (DungeonRunValidator.MetaRecipeNotes(d), d);
    }
    var counted = Try(Book(r => { r["cards"].AsArray()[0]["count"] = 3; return r; }));
    Check("R4 a count out of range sets the recipe aside with a note, and the run data still validates",
        counted.Notes.Any(n => n.Contains("has count 3") && n.EndsWith("set aside")) && !counted.Data.MetaRecipes.Recipes[0].Usable
        && counted.Data.MetaRecipes.Recipes.Skip(1).All(r => r.Usable) && DungeonRunValidator.Validate(counted.Data, null).Count == 0,
        string.Join(" | ", counted.Notes.Take(2)));
    var classed = Try(Book(r => { r["class"] = "MAGE_ROGUE"; return r; }));
    Check("R5 a recipe of a row that is no class row is set aside", classed.Notes.Any(n => n.Contains("is no class row")) && !classed.Data.MetaRecipes.Recipes[0].Usable,
        string.Join(" | ", classed.Notes.Take(2)));
    var decked = Try(Book(r => { r["deck"] = "druid_thicket"; return r; }));
    Check("R6 a recipe naming a legacy deck is set aside", decked.Notes.Any(n => n.Contains("no Wild ruleset starter")) && !decked.Data.MetaRecipes.Recipes[0].Usable);
    var offClass = Try(Book(r => { r["cards"].AsArray()[0]["id"] = "CS2_029"; return r; }));
    Check("R7 a card its class cannot play sets the recipe aside", offClass.Notes.Any(n => n.Contains("not playable by DRUID")) && !offClass.Data.MetaRecipes.Recipes[0].Usable);
    var left = Try(Book(r => { r["cards"].AsArray()[0]["id"] = "VAN_EX1_169"; return r; }));
    Check("R8 a card that left the universe is a note only: the recipe stays usable", left.Notes.Count == 1 && left.Notes[0].Contains("left the Wild run universe")
        && left.Data.MetaRecipes.Recipes[0].Usable, string.Join(" | ", left.Notes));
    var gone = Try(Book(r => { r["cards"].AsArray()[0]["id"] = "NOT_A_CARD"; return r; }));
    Check("R9 a card the card data lost is a note only (missing)", gone.Notes.Count == 1 && gone.Notes[0].Contains("(missing)") && gone.Data.MetaRecipes.Recipes[0].Usable,
        string.Join(" | ", gone.Notes));
    var stale = Try(Book(r => { r["cards"].AsArray()[0]["outside"] = "wave-gate"; return r; }));
    Check("R10 a card marked outside but in the universe is a note only", stale.Notes.Count == 1 && stale.Notes[0].Contains("is marked outside")
        && stale.Data.MetaRecipes.Recipes[0].Usable, string.Join(" | ", stale.Notes));
    var small = Try(Book(r => { var cards = r["cards"].AsArray(); while (cards.Count > 5) cards.RemoveAt(cards.Count - 1); return r; }));
    Check("R11 a recipe of too few cards is set aside", small.Notes.Any(n => n.Contains("expected 20 to 40")) && !small.Data.MetaRecipes.Recipes[0].Usable);
    bool refused;
    try { DungeonRunMetaRecipes.Parse(R("dungeon-run/meta-recipes-v1.json").Replace("\"schemaVersion\": 1", "\"schemaVersion\": 2")); refused = false; }
    catch (InvalidDataException) { refused = true; }
    Check("R12 a book of another schema is refused", refused);
    Check("R13 no book, no notes", DungeonRunValidator.MetaRecipeNotes(LoadLegacy()).Count == 0);
});

// ============================================================ T. admission inputs
Guard("T", () =>
{
    var legacyData = LoadLegacy();
    string Prior(IReadOnlyDictionary<string, double> p) => p == null ? "null" : string.Join(",", p.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + "=" + x.Value));
    foreach (var cls in classRows)
    {
        Enum.TryParse(cls.Id, out CardClass cc);
        Check($"T1 {cls.Id}: the legacy Secret priors are those of the data without Wild decks",
            Prior(DungeonRunAdmission.SecretPrior(data, cc)) == Prior(DungeonRunAdmission.SecretPrior(legacyData, cc))
            && Prior(DungeonRunAdmission.CatalogSecretPrior(data, cls.ClassSet)) == Prior(DungeonRunAdmission.CatalogSecretPrior(legacyData, cls.ClassSet)));
    }
    // A treasure scoped to a Wild starter (none ships yet): GILA_501's scope retargeted to wild_mage_secret.
    var node = JsonNode.Parse(R("dungeon-run/run-v1.json"));
    var treasure = node["treasures"].AsArray().First(t => (string)t["id"] == "GILA_501");
    treasure["scope"] = JsonNode.Parse("{\"decks\": [\"wild_mage_secret\"]}");
    var scoped = Load(node.ToJsonString());
    var shell = DungeonRunContent.TryGet("GILA_501", out var content) ? content.ShellId ?? content.Tokens.FirstOrDefault() : null;
    Check("T2 a treasure scoped to a Wild starter counts for its class", shell != null && DungeonRunAdmission.DeckSourceCards(scoped, "MAGE").Contains(shell)
        && !DungeonRunAdmission.DeckSourceCards(data, "MAGE").Contains(shell), shell ?? "no shell");
    Check("T3 the Wild starters' cards stay out of the legacy deck sources", wildDecks.Where(d => d.Class == "MAGE").SelectMany(d => d.Cards)
        .Where(id => !legacyData.Decks.Where(d => d.Class == "MAGE").SelectMany(d => d.Cards).Contains(id)
            && !legacyData.LegacyBundles.Where(b => b.OfferedTo("MAGE")).SelectMany(b => b.Cards).Contains(id))
        .All(id => !DungeonRunAdmission.DeckSourceCards(data, "MAGE").Contains(id)));
});

// ============================================================ shared: a run game through the run setup
var budget = new Budget(1500, 500, 100, 3, 2, 50, 4);
// Walks a new run to its first fight (c-wild-run's walk: first offers, "none" at a modifier node, every bundle card taken).
DungeonRunState ToFight(DungeonRunState s)
{
    for (int guard = 0; guard < 200 && s.Phase != DungeonRunPhase.PreMatch; guard++)
    {
        switch (s.Phase)
        {
            case DungeonRunPhase.TreasureDraft: run.PickTreasure(s, s.OpenDraft.Offered[0]); break;
            case DungeonRunPhase.Modifier:
                run.PickModifier(s, s.ModifierOffer.Kind == DungeonRunGlobalRule.KindAnomaly || s.ModifierOffer.Offered.Contains(DungeonRunGlobalRule.None) ? DungeonRunGlobalRule.None : s.ModifierOffer.Offered[0]);
                break;
            case DungeonRunPhase.Tavern: run.LeaveTavern(s); break;
            case DungeonRunPhase.BundleDraft:
                if (s.OpenDraft.Takes == 0) { run.PickBundle(s, s.OpenDraft.Offered[0]); break; }
                string bundle = s.OpenDraft.Choosing ?? s.OpenDraft.Offered[0];
                var left = run.OfferCards(s.OpenDraft, bundle);
                foreach (string kept in s.OpenDraft.Chosen) left.Remove(kept);
                run.PickDraftCard(s, bundle, left[0]);
                break;
            default: throw new Exception("walk stopped at " + s.Phase);
        }
    }
    if (s.Phase != DungeonRunPhase.PreMatch) throw new Exception("the walk did not reach a fight");
    return s;
}
DungeonRunState NewWildRun(DungeonRunStarterDeck deck, long seed)
{
    var row = data.Class(deck.Class);
    return run.NewRun(all, row.Id, deck.Id, row.Powers[0], seed, ruleset: DungeonRunRuleset.Wild);
}
// Starts the run's current match (Configure, StartGame, ApplyAfterStart) and returns it before the mulligan. Q keeps history on, as
// the live match (NativeMatch): "did not start in your deck" reads the history's frozen starting decks. G plays with it off, as
// c-wild-run's games (the search clones a game with history many times slower).
(Game Game, RunMatchPlan Plan, DungeonRunBoss Boss, DungeonRunBossPilot Pilot) StartMatch(DungeonRunState s, bool history = true)
{
    var plan = run.BuildPlan(s, all);
    var boss = run.CurrentBoss(s);
    var pilot = DungeonRunBossPilot.Build(boss, plan, data, runClasses: run.MatchClasses(s));
    var cfg = new GameConfig { RandomSeed = run.MatchSeed(s), Shuffle = true, SkipMulligan = false, History = history, Logging = false, FormatType = FormatType.FT_WILD };
    DungeonRunSetup.Configure(cfg, plan);
    var game = new Game(cfg);
    game.StartGame();
    DungeonRunSetup.ApplyAfterStart(game, plan);
    return (game, plan, boss, pilot);
}

// ============================================================ Q. the Quest Mage start
Guard("Q", () =>
{
    var deck = data.FindDeck("wild_mage_quest");
    var s = ToFight(NewWildRun(deck, 9700));
    var (game, plan, boss, pilot) = StartMatch(s);
    var p1 = game.Player1;
    Check("Q1 Open the Waygate is in the run player's opening hand", p1.HandZone.Any(e => e.Card.Id == "UNG_028")
        && p1.Choice?.ChoiceType == ChoiceType.MULLIGAN, string.Join(",", p1.HandZone.Select(e => e.Card.Id)));
    // Both sides keep their hands; then the run player casts the Quest and six spells that did not start in its deck (Arcane
    // Intellect: no damage, so the boss lives through them).
    game.Process(ChooseTask.Mulligan(p1, p1.Choice.Choices.ToList()));
    game.Process(ChooseTask.Mulligan(game.Player2, game.Player2.Choice.Choices.ToList()));
    game.MainBegin();
    var quest = p1.HandZone.FirstOrDefault(e => e.Card.Id == "UNG_028");
    p1.BaseMana = 10; p1.UsedMana = 0;
    bool played = quest != null && game.Process(PlayCardTask.Spell(p1, quest));
    Check("Q2 the Quest is cast and stays in play", played && p1.SecretZone.Quest?.Card.Id == "UNG_028");
    int cast = 0;
    for (int i = 0; i < 6 && !p1.HandZone.Any(e => e.Card.Id == "UNG_028t"); i++)
    {
        p1.UsedMana = 0;
        var spell = Entity.FromCard(p1, Cards.FromId("CS2_023"));
        Generic.AddHandPhase.Invoke(p1, spell); game.DeathProcessingAndAuraUpdate();
        if (game.Process(PlayCardTask.Spell(p1, spell))) cast++;
    }
    Info($"Q quest after {cast} generated spells: progress {(quest as Spell)?.QuestProgress}/{(quest as Spell)?.QuestTotalProgress}, quest in {quest?.Zone?.Type}");
    Check("Q3 six generated spells complete it: Time Warp in hand", cast == 6 && p1.HandZone.Any(e => e.Card.Id == "UNG_028t")
        && p1.SecretZone.Quest == null && p1.GraveyardZone.Contains(quest));
});

// ============================================================ G. every starter in real run games
Guard("G", () =>
{
    int swallowedBefore = SearchTelemetry.SwallowedLeafErrors;
    int games = 0, gameFaults = 0, gameFallbacks = 0;
    var results = new Dictionary<string, int>(StringComparer.Ordinal);
    for (int i = 0; i < wildDecks.Count; i++)
    {
        var deck = wildDecks[i];
        for (int g = 0; g < 2; g++)
        {
            long seed = 9800 + 10 * i + g;
            var s = ToFight(NewWildRun(deck, seed));
            var (game, plan, boss, pilot) = StartMatch(s, history: false);
            var npcProfile = pilot.Profile.WithBudget(budget);
            var golden = new GoldenPilot(npcProfile, pilot.Plan, null, pilot.SecretPrior);
            var pp = RunPilot.Build("wild." + deck.Id, game.Player1.Hero.Card, plan.PlayerDeck.Select(c => c.Id).ToList(), budget);
            var playerGolden = new GoldenPilot(pp.Profile, pp.Plan, null, null);
            run.BeginMatch(s);
            var pchoice = game.Player1.Choice;
            game.Process(ChooseTask.Mulligan(game.Player1, BotDriver.Mulligan(new MulliganView(pchoice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
                false, pp.Deck.CardIds, game.Player2.Hero.Card.Class), new DeckPlanMulligan(pp.Plan)).ToList()));
            var choice = game.Player2.Choice;
            game.Process(ChooseTask.Mulligan(game.Player2, BotDriver.Mulligan(new MulliganView(choice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
                false, pilot.Deck.CardIds, game.Player1.Hero.Card.Class), new DeckPlanMulligan(pilot.Plan)).ToList()));
            game.MainBegin();
            var bossSide = new FairSide(game, game.Player2.PlayerId, pilot.Deck.Style, golden, npcProfile, boss.Id);
            var playerSide = new FairSide(game, game.Player1.PlayerId, pp.Deck.Style, playerGolden, pp.Profile, "player " + deck.Id);
            int faults = 0;
            string result;
            try
            {
                PlayGame.Loop(game, plan.TurnCap, bossSide.Decide, playerSide.Decide, actionLimit: 1500);
                result = game.State != State.COMPLETE ? "turn-cap" : game.Player2.PlayState == PlayState.WON ? "boss" : game.Player1.PlayState == PlayState.WON ? "player" : "tie";
            }
            catch (Exception ex) { faults++; result = "FAULT " + ex.GetType().Name + ": " + ex.Message.Split('\n')[0]; }
            int fallbacks = bossSide.Fallbacks + playerSide.Fallbacks;
            games++; gameFaults += faults; gameFallbacks += fallbacks;
            results[result.StartsWith("FAULT") ? "fault" : result] = results.TryGetValue(result.StartsWith("FAULT") ? "fault" : result, out int n) ? n + 1 : 1;
            Info($"game {deck.Id} seed {seed} boss {boss.Id} result {result} turns {game.Turn}");
            Check($"G1 {deck.Id} game {g + 1}: 0 faults and 0 fallbacks", faults == 0 && fallbacks == 0, $"{result} faults {faults} fallbacks {fallbacks}");
        }
    }
    Info($"games {games} " + string.Join(" ", results.OrderBy(r => r.Key, StringComparer.Ordinal).Select(r => r.Key + "=" + r.Value)));
    Check("G2 66 games, 0 faults, 0 fallbacks", games == 66 && gameFaults == 0 && gameFallbacks == 0, $"games {games} faults {gameFaults} fallbacks {gameFallbacks}");
    Check("G3 0 swallowed leaf exceptions", SearchTelemetry.SwallowedLeafErrors == swallowedBefore, (SearchTelemetry.SwallowedLeafErrors - swallowedBefore).ToString());
    foreach (var kv in SearchTelemetry.Details()) Console.Error.WriteLine($"SWALLOWED {kv.Value} x {kv.Key}");
});

Console.WriteLine($"SUMMARY c-wild-decks: {passes} passed, {failures} failed");
return failures;

/// <summary>
/// The run player's fair pilot: wild/c-wild-run's RunPilot (p9/c-bosspilot-run's RunPilot.Build), the same AI as the boss's from
/// the run deck (AutoDeckPlan), a personality that never concedes. Repeated (a few lines) rather than linked: that file is a
/// top-level program.
/// </summary>
internal static class RunPilot
{
    internal static (LocalDeck Deck, DeckPlan Plan, NpcProfile Profile) Build(string tag, Card hero, IReadOnlyList<string> ids, Budget budget)
    {
        string deckId = "dungeon-player:" + tag;
        var deck = new LocalDeck(deckId, "Run player", hero.Id, "Run player", "Dungeon Run player", NpcDeckLibrary.StyleFor(DeckArchetype.Midrange),
            new string[0], ids.ToArray(), "dungeon-run");
        var entry = new NpcDeckEntry(deckId, 1, "Run player", hero.Class.ToString(), hero.Id, "dungeon-run", "dungeon-run", null,
            new NpcDeckTags(DeckArchetype.Midrange, 3, 1, 0, 3, LadderBand.Bronze, LadderBand.Legend), null,
            ids.GroupBy(id => id, StringComparer.Ordinal).Select(g => new NpcDeckCard(g.Key, g.Count())), new NpcDeckSideboard[0]);
        var plan = AutoDeckPlan.Derive(entry);
        var personality = new Personality(.6, 1.2, .25, .5, new EmoteProfile(0, 30), .5, 0, int.MaxValue);
        var profile = new NpcProfile("dungeon.player." + tag, 1, "Run player", deckId, null, 0, personality, NpcCatalog.All[0].Budget, plan.Id)
            .WithBudget(budget);
        return (deck, plan, profile);
    }
}
