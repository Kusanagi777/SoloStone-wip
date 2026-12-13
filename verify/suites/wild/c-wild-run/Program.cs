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
using SabberStoneCore.Model.RandomPools;
using SabberStoneCore.Tasks.PlayerTasks;

// c-wild-run: the combined Wild run, chunk C1 (docs/superpowers/specs/2026-12-13-combined-wild-run-design.md D1, D2, D4, D7).
//   L  legacy default: DungeonRun.NewRun without a ruleset is Legacy; its save carries no Ruleset attribute and loads back Legacy;
//      its plan keeps the frozen legacy pools (RunMatchPlan.CombinedPools false, GameConfig.RunPoolsLegacy true)
//   W  the Wild ruleset round-trips: the state, and the archive entry an abandoned run leaves (Ruleset="wild"); the configuration
//      names parse (DungeonRunRulesets.Parse: unknown and empty are Wild)
//   U  the universe: CombinedUniverse and the run layer's DungeonRunUniverse (plus the legacy pool), counts per set and per class
//      (pinned by the baseline), the key, the exclusion list (chunk C6's exposure sweep, design D6: every row out of both universes
//      with a known reason, and the rows of data/dungeon-run/reference/wild-sweep-v1.txt), one card per identity in All
//   A  Allows: a GvG, a TGT, a LoE card outside the legacy pool and a Standard card in; a hidden Core copy, a Classic-format copy and
//      a never-Wild card out; a legacy pool card the engine rule leaves out (a hidden Core copy) is in the run universe
//   V  legality per ruleset: a card the legacy checks refuse passes the Wild ones (PoolCardReason, DungeonRunDeck.AddError; the
//      legacy checks already admit GvG, TGT and LoE through the active meta's policy, V1b);
//      decks-wild-v1.json loads and validates; a class row's wildDecks of Wild-only starters validates, feeds the picker (catalog)
//      and starts a Wild run, never a legacy one; broken wildDecks rows fail by name
//   B  Build Deck candidates per ruleset (DungeonRunBuild.CardReason, the runtime's BuildCandidates predicate): the Wild list holds
//      the legacy one (but the never-Wild cards) and more
//   G  a real run game through the run setup (DungeonRun.BuildPlan -> DungeonRunSetup.Configure / ApplyAfterStart), the fair AI on
//      both sides: the run player casts Discover cards on its first turn; in a Wild run the offers come from the Combined pool and at
//      least one is outside the legacy pool, in a legacy run the frozen pools answer; 0 faults, 0 fallbacks, 0 swallowed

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
var only = Environment.GetEnvironmentVariable("C_WILD_RUN_ONLY") is string o && o.Length > 0 ? o.Split(',') : null;
void Guard(string name, Action body)
{
    if (only != null && !only.Contains(name)) return;
    try { body(); }
    catch (Exception e) { failures++; Console.WriteLine("FAIL " + name + " threw " + e.GetType().Name + ": " + e.Message.Split('\n')[0] + " @ " + (e.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim()); }
}

string root = VerifyPaths.Data;
string R(string f) => File.ReadAllText(Path.Combine(root, f));
DungeonRunData Load(string runJson = null, string wildDecks = null) => DungeonRunData.Parse(runJson ?? R("dungeon-run/run-v1.json"), R("dungeon-run/pool-v1.json"),
    R("npc/decks-v1.json"), R("dungeon-run/catalog-v1.json"), R("dungeon-run/schedule-v1.json"), R("dungeon-run/tavern-v1.json"),
    R("dungeon-run/encounters-v1.json"), wildDecks ?? R("dungeon-run/decks-wild-v1.json"));
var data = Load();
var run = new DungeonRun(data);
var all = new DungeonRunProfile(); all.Unlocked.AddRange(data.Unlocks.Keys);
var policy = OfflinePoolPolicy.Load();
var universe = run.UniverseFor(DungeonRunRuleset.Wild);
var legacyPool = new HashSet<string>(data.LegacyPoolCards(), StringComparer.Ordinal);
var xml = new System.Xml.Serialization.XmlSerializer(typeof(DungeonRunSave));
string Xml(DungeonRunSave save) { using var w = new StringWriter(); xml.Serialize(w, save); return w.ToString(); }
DungeonRunSave FromXml(string text) { using var r = new StringReader(text); return (DungeonRunSave)xml.Deserialize(r); }
string SetOf(Card c) => WildFormat.SetName((int)c.Set);
var mage = data.Class("MAGE");
const long Seed = 9400;
DungeonRunState NewRun(DungeonRunRuleset? ruleset, DungeonRun r = null, string deck = null, long seed = Seed)
{
    r ??= run;
    var row = r.Data.Class("MAGE");
    return ruleset == null
        ? r.NewRun(all, row.Id, deck ?? row.Decks[0], row.Powers[0], seed)
        : r.NewRun(all, row.Id, deck ?? row.Decks[0], row.Powers[0], seed, ruleset: ruleset.Value);
}
// Walks a new run to its first fight (pairs9's walk: first offers, "none" at a modifier node, every bundle card taken).
DungeonRunState ToFight(DungeonRunState s, DungeonRun r = null)
{
    r ??= run;
    for (int guard = 0; guard < 200 && s.Phase != DungeonRunPhase.PreMatch; guard++)
    {
        switch (s.Phase)
        {
            case DungeonRunPhase.TreasureDraft: r.PickTreasure(s, s.OpenDraft.Offered[0]); break;
            case DungeonRunPhase.Modifier:
                r.PickModifier(s, s.ModifierOffer.Kind == DungeonRunGlobalRule.KindAnomaly || s.ModifierOffer.Offered.Contains(DungeonRunGlobalRule.None) ? DungeonRunGlobalRule.None : s.ModifierOffer.Offered[0]);
                break;
            case DungeonRunPhase.Tavern: r.LeaveTavern(s); break;
            case DungeonRunPhase.BundleDraft:
                if (s.OpenDraft.Takes == 0) { r.PickBundle(s, s.OpenDraft.Offered[0]); break; }
                string bundle = s.OpenDraft.Choosing ?? s.OpenDraft.Offered[0];
                var left = r.OfferCards(s.OpenDraft, bundle);
                foreach (string kept in s.OpenDraft.Chosen) left.Remove(kept);
                r.PickDraftCard(s, bundle, left[0]);
                break;
            default: throw new Exception("walk stopped at " + s.Phase);
        }
    }
    if (s.Phase != DungeonRunPhase.PreMatch) throw new Exception("the walk did not reach a fight");
    return s;
}
// The first card of the universe in a set, outside the legacy pool (dbfId order).
Card FirstOutsideLegacy(string set) => CombinedUniverse.All.FirstOrDefault(c => SetOf(c) == set && !legacyPool.Contains(c.Id));

// ============================================================ L. legacy default
Guard("L", () =>
{
    var s = NewRun(null);
    Check("L1 NewRun without a ruleset is Legacy", s.Ruleset == DungeonRunRuleset.Legacy);
    var save = new DungeonRunSave { Active = s };
    string text = Xml(save);
    Check("L2 a legacy save writes no Ruleset attribute", !text.Contains("Ruleset="));
    Check("L3 a legacy save loads back Legacy", FromXml(text).Active.Ruleset == DungeonRunRuleset.Legacy);
    var plan = run.BuildPlan(ToFight(s), all);
    var cfg = new GameConfig { RandomSeed = 7, FormatType = FormatType.FT_WILD };
    DungeonRunSetup.Configure(cfg, plan);
    Check("L4 a legacy plan keeps the frozen pools", !plan.CombinedPools && cfg.RunPoolsLegacy && cfg.PoolFormat != GenerationFormat.Combined,
        $"combined {plan.CombinedPools} legacy {cfg.RunPoolsLegacy} format {cfg.PoolFormat}");
    Check("L5 NewRun's ruleset Legacy equals the default", Xml(new DungeonRunSave { Active = NewRun(DungeonRunRuleset.Legacy) }) == text);
});

// ============================================================ W. the Wild ruleset round-trips
Guard("W", () =>
{
    var s = NewRun(DungeonRunRuleset.Wild);
    Check("W1 NewRun stamps Wild", s.Ruleset == DungeonRunRuleset.Wild);
    var profile = new DungeonRunProfile(); profile.Unlocked.AddRange(data.Unlocks.Keys);
    string text = Xml(new DungeonRunSave { Profile = profile, Active = s });
    Check("W2 a Wild save writes Ruleset=\"wild\"", text.Contains("Ruleset=\"wild\""));
    var back = FromXml(text);
    Check("W3 a Wild save loads back Wild", back.Active.Ruleset == DungeonRunRuleset.Wild);
    Check("W4 the reloaded save writes the same bytes", Xml(back) == text);
    run.Abandon(back.Active, back.Profile);
    var entry = back.Profile.Archive.LastOrDefault();
    Check("W5 the archive entry carries Wild", entry?.Ruleset == DungeonRunRuleset.Wild);
    string archived = Xml(back);
    Check("W6 the archive entry round-trips", archived.Contains("Ruleset=\"wild\"") && FromXml(archived).Profile.Archive.Last().Ruleset == DungeonRunRuleset.Wild);
    var legacy = new DungeonRunProfile();
    run.Abandon(NewRun(null), legacy);
    Check("W7 a legacy archive entry writes no Ruleset", legacy.Archive.Count == 1 && !Xml(new DungeonRunSave { Profile = legacy }).Contains("Ruleset="));
    bool known;
    Check("W8 \"legacy\" parses Legacy", DungeonRunRulesets.Parse(" Legacy ", out known) == DungeonRunRuleset.Legacy && known);
    Check("W9 \"wild\" parses Wild", DungeonRunRulesets.Parse("wild", out known) == DungeonRunRuleset.Wild && known);
    Check("W10 an unknown value is Wild, flagged", DungeonRunRulesets.Parse("standard", out known) == DungeonRunRuleset.Wild && !known);
    Check("W11 an empty value is Wild, flagged", DungeonRunRulesets.Parse("", out known) == DungeonRunRuleset.Wild && !known
        && DungeonRunRulesets.Parse(null, out known) == DungeonRunRuleset.Wild && !known);
    Check("W12 the names", DungeonRunRulesets.Name(DungeonRunRuleset.Wild) == "wild" && DungeonRunRulesets.Name(DungeonRunRuleset.Legacy) == "legacy");
});

// ============================================================ U. the universe
Guard("U", () =>
{
    var engine = CombinedUniverse.All;
    var runAll = universe.All;
    Info($"universe key {CombinedUniverse.Key} exclusions {CombinedUniverse.ExcludedCards.Count} engine {engine.Count} run {runAll.Count} legacy pool {legacyPool.Count}");
    foreach (var g in engine.GroupBy(SetOf).OrderBy(g => g.Min(c => c.AssetId)))
        Info($"set {g.Key} {g.Count()}");
    foreach (var g in runAll.GroupBy(c => c.Class).OrderBy(g => g.Key.ToString(), StringComparer.Ordinal))
        Info($"class {g.Key} {g.Count()}");
    foreach (var g in runAll.GroupBy(c => c.Type).OrderBy(g => g.Key.ToString(), StringComparer.Ordinal))
        Info($"type {g.Key} {g.Count()}");
    var excluded = CombinedUniverse.ExcludedCards.Values.OrderBy(x => x.CardId, StringComparer.Ordinal).ToList();
    foreach (var g in excluded.GroupBy(x => x.Reason).OrderBy(g => g.Key, StringComparer.Ordinal))
        Info($"excluded {g.Key} {g.Count()}");
    Check("U1 every excluded card is out of both universes, with a sweep reason and evidence", excluded.All(x =>
            new[] { "fault", "fallback", "swallowed", "unplayable" }.Contains(x.Reason) && x.Evidence.Length > 0
            && CombinedUniverse.Reason(Cards.FromId(x.CardId)) == CombinedUniverse.Excluded && !universe.Allows(x.CardId)),
        string.Join(",", excluded.Where(x => universe.Allows(x.CardId)).Select(x => x.CardId).Take(5)));
    var sweepRows = R("dungeon-run/reference/wild-sweep-v1.txt").Split('\n').Where(l => l.StartsWith("X "))
        .Select(l => l.Split(' ')[1]).OrderBy(id => id, StringComparer.Ordinal).ToList();
    Check("U1b the exclusion list is the sweep summary's", sweepRows.SequenceEqual(excluded.Select(x => x.CardId)),
        $"{sweepRows.Count} rows, {excluded.Count} excluded");
    Check("U2 All holds one card per identity", engine.Select(c => c.Identity).Distinct().Count() == engine.Count
        && runAll.Select(c => c.Identity).Distinct().Count() == runAll.Count);
    Check("U3 All is ordered by dbfId", engine.Zip(engine.Skip(1), (a, b) => a.AssetId < b.AssetId).All(x => x));
    Check("U4 every engine card is in the run universe", engine.All(universe.Allows));
    var extra = runAll.Where(c => !CombinedUniverse.Allows(c)).Select(c => c.Id).ToList();
    Info("run-only (legacy pool) " + string.Join(",", extra));
    Check("U5 the run universe adds only legacy pool cards", extra.All(legacyPool.Contains));
    Check("U6 every legacy pool card is in the run universe", legacyPool.All(universe.Allows),
        string.Join(",", legacyPool.Where(id => !universe.Allows(id)).Take(5)));
    Check("U7 the universe is wider than the Wild format", engine.Count > engine.Count(WildFormat.IsWildLegal));
    Check("U8 the key is stable", CombinedUniverse.Key == CombinedUniverse.Key && CombinedUniverse.Key.StartsWith("combined-v1:"));
    Check("U9 every member is a collectible deck card", engine.All(c => c.Collectible && c.Implemented));
});

// ============================================================ A. Allows
Guard("A", () =>
{
    foreach (string set in new[] { "GVG", "TGT", "LOE" })
    {
        var c = FirstOutsideLegacy(set);
        Check($"A1 a {set} card outside the legacy pool is in", c != null && CombinedUniverse.Allows(c) && CombinedUniverse.Allows(c.Id) && universe.Allows(c), c?.Id ?? "none");
    }
    var standard = CombinedUniverse.All.FirstOrDefault(c => !WildFormat.Sets.Any(s => s.SetId == (int)c.Set) && !WildFormat.AlwaysWildSets.ContainsKey((int)c.Set));
    Check("A2 a Standard card is in", standard != null && CombinedUniverse.Allows(standard), standard == null ? "none" : standard.Id + " " + SetOf(standard));
    var hidden = Cards.All.Where(c => c.Collectible && WildFormat.IgnoredSets.TryGetValue((int)c.Set, out string n) && n == "CORE_HIDDEN" && !legacyPool.Contains(c.Id))
        .OrderBy(c => c.AssetId).FirstOrDefault();
    Check("A3 a hidden Core copy is out", hidden != null && !CombinedUniverse.Allows(hidden) && CombinedUniverse.Reason(hidden) == CombinedUniverse.IgnoredSet && !universe.Allows(hidden),
        hidden?.Id ?? "none");
    var vanilla = Cards.All.Where(c => c.Collectible && WildFormat.IgnoredSets.TryGetValue((int)c.Set, out string n) && n == "VANILLA").OrderBy(c => c.AssetId).FirstOrDefault();
    Check("A4 a Classic-format copy is out", vanilla != null && !CombinedUniverse.Allows(vanilla) && !universe.Allows(vanilla), vanilla?.Id ?? "none");
    Check("A5 a never-Wild card is out", CombinedUniverse.Reason(Cards.FromId("EX1_188")) == CombinedUniverse.NeverWild && !universe.Allows("EX1_188"));
    Check("A6 a legacy pool card the engine rule leaves out stays in the run universe",
        legacyPool.Contains("CORE_FP1_011") && !CombinedUniverse.Allows("CORE_FP1_011") && universe.Allows("CORE_FP1_011"));
    Check("A7 an unknown id is missing", CombinedUniverse.Reason((Card)null) == CombinedUniverse.Missing && !CombinedUniverse.Allows("NOT_A_CARD") && !universe.Allows("NOT_A_CARD"));
    Check("A8 a non-collectible card is out", CombinedUniverse.Reason(Cards.FromId("CS2_034")) == CombinedUniverse.NotDeckCard);
    Check("A9 every print of an identity answers alike", CombinedUniverse.All.Take(400).All(c =>
        Cards.All.Where(p => p.Identity == c.Identity && p.Collectible && !WildFormat.IgnoredSets.ContainsKey((int)p.Set)).All(CombinedUniverse.Allows)));
});

// ============================================================ V. legality per ruleset
// The first MAGE or neutral card (dbfId order) the legacy checks refuse and the Wild checks admit. The legacy checks admit every
// card of the active meta's policy, which already holds GvG, TGT and LoE (V1b): what Legacy refuses is the sets after it.
string gvg = null;
Guard("V", () =>
{
    var classes = mage.ClassSet;
    gvg = CombinedUniverse.All.Where(c => c.Class == CardClass.MAGE || c.Class == CardClass.NEUTRAL)
        .Select(c => c.Id).FirstOrDefault(id => DungeonRunValidator.PoolCardReason(id, classes, false, policy, catalogRun: true) != null
            && DungeonRunValidator.PoolCardReason(id, classes, false, policy, catalogRun: true, universe: universe) == null);
    Check("V1 a card the legacy checks refuse passes the Wild ones", gvg != null,
        gvg == null ? "none" : gvg + " " + SetOf(Cards.FromId(gvg)) + " legacy " + DungeonRunValidator.PoolCardReason(gvg, classes, false, policy, catalogRun: true));
    var oldSets = new[] { "GVG", "TGT", "LOE" }.Select(FirstOutsideLegacy).ToList();
    Check("V1b a GvG, TGT and LoE card outside the legacy pool passes both rulesets (the active meta holds them)",
        oldSets.All(c => c != null && DungeonRunValidator.PoolCardReason(c.Id, new[] { c.Class.ToString() }, false, policy, catalogRun: true) == null
            && DungeonRunValidator.PoolCardReason(c.Id, new[] { c.Class.ToString() }, false, policy, catalogRun: true, universe: universe) == null),
        string.Join(",", oldSets.Select(c => c?.Id ?? "none")));
    var wildState = NewRun(DungeonRunRuleset.Wild);
    var legacyState = NewRun(null);
    string legacyAdd = DungeonRunDeck.AddError(run, legacyState, gvg, false, out string legacyMessage);
    string wildAdd = DungeonRunDeck.AddError(run, wildState, gvg, false, out _);
    Check("V2 a run add (tavern, treasure, shrine) of it: legacy refuses, Wild takes it", legacyAdd != null && wildAdd == null, legacyAdd + " / " + (wildAdd ?? "ok"));
    string vanillaId = Cards.All.Where(c => c.Collectible && c.Class == CardClass.NEUTRAL && WildFormat.IgnoredSets.TryGetValue((int)c.Set, out string n) && n == "VANILLA")
        .OrderBy(c => c.AssetId).Select(c => c.Id).First();
    Check("V3 a Wild run refuses a Classic-format copy", DungeonRunDeck.AddError(run, wildState, vanillaId, false, out _) != null
        && DungeonRunValidator.PoolCardReason(vanillaId, classes, false, policy, catalogRun: true, universe: universe) == DungeonRunUniverse.Code);
    Check("V4 the Wild checks keep the others (sideboard)", DungeonRunValidator.PoolCardReason("ETC_080", new[] { "NEUTRAL", "MAGE" }, false, policy, catalogRun: true, universe: universe) is string sb && sb != null);
    Check("V5 the shipped data validates (decks-wild-v1.json loaded)", DungeonRunValidator.Validate(data, null).Count == 0,
        string.Join(" | ", DungeonRunValidator.Validate(data, null).Take(3)));

    // A class row with Wild ruleset decks: three fixed starters of Wild-only cards (cards the legacy checks refuse), then the
    // row's build deck.
    int size = data.Rules.StarterSize;
    var wildOnly = CombinedUniverse.All.Where(c => (c.Class == CardClass.MAGE || c.Class == CardClass.NEUTRAL)
            && c.Rarity != Rarity.LEGENDARY && DungeonRunValidator.PoolCardReason(c.Id, classes, false, policy, catalogRun: true) != null
            && DungeonRunValidator.PoolCardReason(c.Id, classes, false, policy, catalogRun: true, universe: universe) == null
            && !DungeonRunValidator.HasRuneCost(c.Id))
        .Select(c => c.Id).Take(size).ToList();
    string build = mage.BuildDeck(data).Id;
    string unlock(int i) => data.FindDeck(mage.Decks[i]).Unlock;
    string Deck(string id, int i, IEnumerable<string> cards) => new JsonObject
    {
        ["id"] = id, ["class"] = "MAGE", ["name"] = "Wild " + i, ["description"] = "A Wild ruleset test deck.",
        ["unlock"] = unlock(i), ["treasureTags"] = new JsonArray("spells"), ["cards"] = new JsonArray(cards.Select(x => (JsonNode)x).ToArray()),
    }.ToJsonString();
    string Decks(params string[] rows) => "{\"schemaVersion\":1,\"starterDecks\":[" + string.Join(",", rows) + "]}";
    string RunWith(params string[] wildDecks)
    {
        var node = JsonNode.Parse(R("dungeon-run/run-v1.json"));
        var row = node["classes"].AsArray().First(c => (string)c["id"] == "MAGE");
        row["wildDecks"] = new JsonArray(wildDecks.Select(x => (JsonNode)x).ToArray());
        return node.ToJsonString();
    }
    string fine = Decks(Deck("wild_mage_a", 0, wildOnly), Deck("wild_mage_b", 1, wildOnly), Deck("wild_mage_c", 2, wildOnly));
    var wd = Load(RunWith("wild_mage_a", "wild_mage_b", "wild_mage_c", build), fine);
    var errors = DungeonRunValidator.Validate(wd, null);
    Check("V6 a wildDecks row of Wild-only starters validates", wildOnly.Count == size && errors.Count == 0,
        $"{wildOnly.Count} cards; " + string.Join(" | ", errors.Take(3)));
    var wrun = new DungeonRun(wd);
    var wildPicker = DungeonRunCatalog.Decks(wrun, all, "MAGE", DungeonRunRuleset.Wild).Select(d => d.Id).ToList();
    var legacyPicker = DungeonRunCatalog.Decks(wrun, all, "MAGE").Select(d => d.Id).ToList();
    Check("V7 the Wild picker shows the wildDecks, the legacy picker the decks", wildPicker.SequenceEqual(wd.Class("MAGE").WildDecks)
        && legacyPicker.SequenceEqual(wd.Class("MAGE").Decks), string.Join(",", wildPicker) + " / " + string.Join(",", legacyPicker));
    var classRow = DungeonRunCatalog.Classes(wrun, all, null, DungeonRunRuleset.Wild).First(c => c.Id == "MAGE");
    Check("V8 the Wild class row's default deck and counts", classRow.DefaultDeckId == "wild_mage_a" && classRow.DeckCount == 4 && classRow.DecksUnlocked == 4);
    var locked = new DungeonRunProfile();
    Check("V9 a Wild deck opens on the unlock of the legacy deck at its position",
        wrun.AvailableDecks(wd.Class("MAGE"), locked, DungeonRunRuleset.Wild).Select(d => d.Id).SequenceEqual(new[] { "wild_mage_a", build })
        && wrun.AvailableDecks(wd.Class("MAGE"), locked).Select(d => d.Id).SequenceEqual(new[] { mage.Decks[0], build }));
    var ws = NewRun(DungeonRunRuleset.Wild, wrun, "wild_mage_a");
    Check("V10 a Wild run starts on a Wild deck", ws.StarterDeck == "wild_mage_a" && wildOnly.All(id => ws.Deck.Contains(id)));
    bool refused = false;
    try { NewRun(null, wrun, "wild_mage_a"); } catch (InvalidOperationException) { refused = true; }
    Check("V11 a legacy run refuses a Wild deck", refused);
    refused = false;
    try { NewRun(DungeonRunRuleset.Wild, wrun, mage.Decks[1]); } catch (InvalidOperationException) { refused = true; }
    Check("V12 a Wild run of a row with wildDecks refuses its legacy decks", refused);
    Check("V13 the legacy pool is unchanged by Wild decks", new HashSet<string>(wd.LegacyPoolCards(), StringComparer.Ordinal).SetEquals(legacyPool));

    bool Fails(string runJson, string decksJson, string needle, out string seen)
    {
        var errs = DungeonRunValidator.Validate(Load(runJson, decksJson), null);
        seen = string.Join(" | ", errs.Take(2));
        return errs.Any(e => e.Contains(needle));
    }
    var bad = wildOnly.Take(size - 1).Append(vanillaId);
    Check("V14 a Wild starter with a Classic-format copy fails",
        Fails(RunWith("wild_mage_a", "wild_mage_b", "wild_mage_c", build), Decks(Deck("wild_mage_a", 0, bad), Deck("wild_mage_b", 1, wildOnly), Deck("wild_mage_c", 2, wildOnly)),
            "not in the combined universe", out string seen), seen);
    Check("V15 wildDecks without the build deck fails",
        Fails(RunWith("wild_mage_a", "wild_mage_b", "wild_mage_c"), fine, "build deck", out seen), seen);
    Check("V16 a Wild deck on the wrong unlock fails",
        Fails(RunWith("wild_mage_b", "wild_mage_a", "wild_mage_c", build), fine, "needs unlock", out seen), seen);
    Check("V17 a Wild deck listed in decks fails",
        Fails(RunWith("wild_mage_a", "wild_mage_b", "wild_mage_c", build).Replace("\"mage_survey\"", "\"wild_mage_c\""), fine, "listed in decks", out seen), seen);
    Check("V18 a legacy deck in wildDecks fails",
        Fails(RunWith("wild_mage_a", "wild_mage_b", mage.Decks[2], build), fine, "not a Wild ruleset starter", out seen), seen);
});

// ============================================================ B. Build Deck candidates per ruleset
Guard("B", () =>
{
    foreach (string id in new[] { "MAGE", "WARRIOR" })
    {
        var row = data.Class(id);
        var collectible = Cards.All.Where(c => c?.Id != null && c.Collectible).ToList();
        var legacy = collectible.Where(c => DungeonRunBuild.CardReason(c.Id, row.ClassSet, policy) == null).Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
        var wild = collectible.Where(c => DungeonRunBuild.CardReason(c.Id, row.ClassSet, policy, universe) == null).Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
        Info($"build {id} legacy {legacy.Count} wild {wild.Count}");
        foreach (var g in wild.Except(legacy).Select(Cards.FromId).GroupBy(SetOf).OrderBy(g => g.Min(c => c.AssetId)))
            Info($"build {id} wild-only {g.Key} {g.Count()}");
        foreach (var g in legacy.Except(wild).Select(Cards.FromId).GroupBy(c => universe.Reason(c)).OrderBy(g => g.Key, StringComparer.Ordinal))
            Info($"build {id} legacy-only {g.Key} {string.Join(",", g.Select(c => c.Id).OrderBy(x => x, StringComparer.Ordinal))}");
        Check($"B1 {id}: the Wild candidates differ from the legacy ones", !legacy.SetEquals(wild));
        // The one card the Wild list drops: a never-Wild card the active meta admits (wild-v1.json neverWild, EX1_188).
        Check($"B2 {id}: the Wild candidates hold every legacy one but the never-Wild cards", legacy.Except(wild).All(c => universe.Reason(c) == CombinedUniverse.NeverWild),
            string.Join(",", legacy.Except(wild).Take(5)));
        Check($"B3 {id}: the Wild candidates are universe cards", wild.All(universe.Allows));
        if (id == "MAGE" && gvg != null) Check("B4 the V1 card is a Wild candidate only", wild.Contains(gvg) && !legacy.Contains(gvg));
    }
});

// ============================================================ G. real run games through the run setup
var budget = new Budget(1500, 500, 100, 3, 2, 50, 4);
// The Discover cards the run player casts on its first turn: a spell, a Taunt minion, a spell, a three-class card (dbfId order of
// their sets: Ungoro, Ungoro, LoE, Gangs).
string[] discovers = { "UNG_941", "UNG_072", "LOE_003", "CFM_649" };
(List<string> Offers, string Line) Game1(DungeonRunRuleset ruleset)
{
    var s = ToFight(NewRun(ruleset));
    var plan = run.BuildPlan(s, all);
    var boss = run.CurrentBoss(s);
    var pilot = DungeonRunBossPilot.Build(boss, plan, data, runClasses: run.MatchClasses(s));
    var npcProfile = pilot.Profile.WithBudget(budget);
    var golden = new GoldenPilot(npcProfile, pilot.Plan, null, pilot.SecretPrior);
    var cfg = new GameConfig { RandomSeed = run.MatchSeed(s), Shuffle = true, SkipMulligan = false, History = false, Logging = false, FormatType = FormatType.FT_WILD };
    DungeonRunSetup.Configure(cfg, plan);
    var game = new Game(cfg);
    game.StartGame();
    DungeonRunSetup.ApplyAfterStart(game, plan);
    var pp = RunPilot.Build("wild." + ruleset, game.Player1.Hero.Card, plan.PlayerDeck.Select(c => c.Id).ToList(), budget);
    var playerGolden = new GoldenPilot(pp.Profile, pp.Plan, null, null);
    run.BeginMatch(s);
    var pchoice = game.Player1.Choice;
    game.Process(ChooseTask.Mulligan(game.Player1, BotDriver.Mulligan(new MulliganView(pchoice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
        false, pp.Deck.CardIds, game.Player2.Hero.Card.Class), new DeckPlanMulligan(pp.Plan)).ToList()));
    var choice = game.Player2.Choice;
    game.Process(ChooseTask.Mulligan(game.Player2, BotDriver.Mulligan(new MulliganView(choice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
        false, pilot.Deck.CardIds, game.Player1.Hero.Card.Class), new DeckPlanMulligan(pilot.Plan)).ToList()));
    game.MainBegin();
    string tag = ruleset == DungeonRunRuleset.Wild ? "G1" : "G2";
    bool combined = ruleset == DungeonRunRuleset.Wild;
    Check($"{tag}a the plan's pools", plan.CombinedPools == combined && cfg.RunPoolsLegacy == !combined && game.LegacyRandomPools == !combined
        && (game.PoolFormat == GenerationFormat.Combined) == combined && (MatchRandomPool.For(game).Format == GenerationFormat.Combined) == combined,
        $"combined {plan.CombinedPools} runPoolsLegacy {cfg.RunPoolsLegacy} format {game.PoolFormat}");
    Check($"{tag}a2 the plan's generation lists are the ruleset's", plan.ExcludedGenerated.SequenceEqual(DungeonRunAdmission.GeneratedRejects(s.IsCatalogRun, combined))
        && plan.ExcludedGeneratedBoss.SequenceEqual(DungeonRunAdmission.GeneratedRejectsBoss(s.IsCatalogRun, combined)));
    // The run player's first turn: each Discover card is put in hand at full mana and cast; its offers are recorded and the first
    // taken; then the turn's own mana is back and the fair AI plays the rest of the game.
    var offers = new List<string>();
    var p1 = game.Player1;
    int baseMana = p1.BaseMana;
    foreach (string id in discovers)
    {
        while (p1.HandZone.Count >= 9) { var old = p1.HandZone[0]; p1.HandZone.Remove(old); p1.SetasideZone.Add(old); }
        p1.BaseMana = 10; p1.UsedMana = 0; p1.OverloadLocked = 0; p1.OverloadOwed = 0;
        var e = Entity.FromCard(p1, Cards.FromId(id));
        Generic.AddHandPhase.Invoke(p1, e); game.DeathProcessingAndAuraUpdate();
        var play = p1.Options().OfType<PlayCardTask>().FirstOrDefault(t => t.Source == e);
        if (play == null || !game.Process(play) || p1.Choice == null) { Check($"{tag}b {id} discovers", false, "no Discover opened"); continue; }
        var picked = p1.Choice.Choices.Select(x => game.IdEntityDic[x].Card).ToList();
        offers.AddRange(picked.Select(c => c.Id));
        Info($"{tag} {ruleset} {id} offers " + string.Join(",", picked.Select(c => c.Id + "/" + SetOf(c))));
        var decision = game.GetPendingDecisions().Single(d => d.ControllerId == p1.Id);
        game.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(decision.Id, decision.ControllerId, new[] { p1.Choice.Choices[0] }), out _);
    }
    // The turn goes on at its own mana, unspent.
    p1.BaseMana = baseMana; p1.UsedMana = 0;
    var bossSide = new FairSide(game, game.Player2.PlayerId, pilot.Deck.Style, golden, npcProfile, boss.Id);
    var playerSide = new FairSide(game, game.Player1.PlayerId, pp.Deck.Style, playerGolden, pp.Profile, "player " + boss.Id);
    int faults = 0;
    string result;
    try
    {
        PlayGame.Loop(game, plan.TurnCap, bossSide.Decide, playerSide.Decide, actionLimit: 1500);
        result = game.State != State.COMPLETE ? "turn-cap" : game.Player2.PlayState == PlayState.WON ? "boss" : game.Player1.PlayState == PlayState.WON ? "player" : "tie";
    }
    catch (Exception ex) { faults++; result = "FAULT " + ex.GetType().Name + ": " + ex.Message.Split('\n')[0]; }
    int fallbacks = bossSide.Fallbacks + playerSide.Fallbacks;
    Check($"{tag}c the game ends with 0 faults and 0 fallbacks", faults == 0 && fallbacks == 0, $"{result} faults {faults} fallbacks {fallbacks}");
    return (offers, $"{ruleset}: boss {boss.Id} result {result} turns {game.Turn} decisions {bossSide.Decisions + playerSide.Decisions}");
}
Guard("G", () =>
{
    foreach (string id in discovers) Check("G0 " + id + " is a universe card the engine plays", Cards.FromId(id)?.Implemented == true && universe.Allows(id));
    var (wildOffers, wildLine) = Game1(DungeonRunRuleset.Wild);
    var outside = wildOffers.Where(id => !legacyPool.Contains(id)).ToList();
    Check("G1d a Wild run's Discover offers a card outside the legacy pool", outside.Count > 0, string.Join(",", outside.Take(6)));
    var legacySets = new HashSet<string>(legacyPool.Select(id => SetOf(Cards.FromId(id))), StringComparer.Ordinal);
    var newSets = wildOffers.Select(Cards.FromId).Where(c => !legacySets.Contains(SetOf(c))).Select(c => c.Id + "/" + SetOf(c)).ToList();
    Check("G1f a Wild run's Discover offers a card of a set the legacy pool never had", newSets.Count > 0, string.Join(",", newSets.Take(6)));
    Check("G1e every Wild offer is a Combined pool card", wildOffers.All(id => CombinedUniverse.Allows(id) || !Cards.FromId(id).Collectible || legacyPool.Contains(id)));
    var (legacyOffers, legacyLine) = Game1(DungeonRunRuleset.Legacy);
    Check("G2d the legacy run's offers differ from the Wild run's", !legacyOffers.SequenceEqual(wildOffers));
    Check("G2e the legacy run's offers are from the frozen pools: no set the legacy pool never had",
        legacyOffers.All(id => legacySets.Contains(SetOf(Cards.FromId(id)))), string.Join(",", legacyOffers.Where(id => !legacySets.Contains(SetOf(Cards.FromId(id))))));
    Console.Error.WriteLine("GAME " + wildLine);
    Console.Error.WriteLine("GAME " + legacyLine);
    Check("G3 0 swallowed leaf exceptions", SearchTelemetry.SwallowedLeafErrors == 0, SearchTelemetry.SwallowedLeafErrors.ToString());
    foreach (var kv in SearchTelemetry.Details()) Console.Error.WriteLine($"SWALLOWED {kv.Value} x {kv.Key}");
});

Console.WriteLine($"SUMMARY c-wild-run: {passes} passed, {failures} failed");
return failures;

/// <summary>
/// The run player's fair pilot: p9/c-bosspilot-run's RunPilot.Build, the same AI as the boss's from the run deck (AutoDeckPlan),
/// a personality that never concedes. Repeated here (a few lines) rather than linked: that file also carries its run walk and
/// step-9 shims.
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
