using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

// c-wild-catalog: the Wild catalog, chunk C2 (docs/superpowers/specs/2026-12-13-combined-wild-run-design.md G2, D3).
//   T  tools/dungeon-run-catalog: two runs give byte-identical catalog-v1.json, catalog-wild-v1.json and report, all three equal the
//      repository's files (not stale), LF and no BOM
//   L  the loader and validator: the Wild catalog loads (9-argument Parse) and validates with 0 errors; every catalog-v1.json
//      entry is in it with its id, members and its weight times weights.legacy; a tampered catalog-v1.json, pool or universe key
//      is refused as stale; without the Wild catalog a Wild run draws from catalog-v1.json
//   S  size rules (wild-buckets.json "sizes"): every rule-built entry is an offerable one-class pool entry with at least min
//      distinct cards (a rule's own "min" where it sets one), at most split unless distinct, a label of at most maxLabel
//      characters, unique within its class
//   C  coverage: every universe card a class can play and the Wild admission admits (its Wild rows first; a rune-cost card in a
//      Death Knight entry only) is in an offerable Wild entry a run of that class is offered; every refused row is refused for
//      its reason; the counts per class equal the catalog's summary; every member of a rule-built entry passes the checks for
//      its class
//   D  the first draft of a Wild run (3 seeds per class, printed) and of a legacy run (legacy offers only v1 entries)
//   W  the offer share of the first draft over 2000 Wild seeds: v1 entries hold at least 25% of the offer slots
//   G  a real Wild run game: two catalog drafts (a rule-built entry taken each time), the fight-3 deck holds the drafted cards and
//      the fair AI on both sides plays it: 0 faults, 0 fallbacks, 0 swallowed, a drafted card reaches play
static object FromJson(JsonElement e)
{
    switch (e.ValueKind)
    {
        case JsonValueKind.Object: { var d = new Dictionary<string, object>(); foreach (var p in e.EnumerateObject()) d[p.Name] = FromJson(p.Value); return d; }
        case JsonValueKind.Array: { var l = new List<object>(); foreach (var x in e.EnumerateArray()) l.Add(FromJson(x)); return l; }
        case JsonValueKind.String: return e.GetString();
        case JsonValueKind.Number: return e.TryGetInt64(out long v) ? (object)v : e.GetDouble();
        case JsonValueKind.True: return true;
        case JsonValueKind.False: return false;
        default: return null;
    }
}
NpcWorldJson.Parser = text => { using var doc = JsonDocument.Parse(text); return FromJson(doc.RootElement); };

int failures = 0, passes = 0;
void Check(string name, bool ok, string detail = "")
{
    if (ok) passes++; else failures++;
    Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (detail.Length > 0 ? "  (" + detail + ")" : ""));
}
void Info(string line) => Console.WriteLine("INFO " + line);
var only = Environment.GetEnvironmentVariable("C_WILD_CATALOG_ONLY") is string o && o.Length > 0 ? o.Split(',') : null;
void Guard(string name, Action body)
{
    if (only != null && !only.Contains(name)) return;
    try { body(); }
    catch (Exception e) { failures++; Console.WriteLine("FAIL " + name + " threw " + e.GetType().Name + ": " + e.Message.Split('\n')[0] + " @ " + (e.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim()); }
}

string repo = VerifyPaths.Root;
string root = VerifyPaths.Data;
string R(string f) => File.ReadAllText(Path.Combine(root, f));
string catalogText = R("dungeon-run/catalog-v1.json"), wildText = R("dungeon-run/catalog-wild-v1.json");
DungeonRunData Load(string catalog = null, string wild = null, string pool = null, bool noWild = false) => DungeonRunData.Parse(R("dungeon-run/run-v1.json"),
    pool ?? R("dungeon-run/pool-v1.json"), R("npc/decks-v1.json"), catalog ?? catalogText, R("dungeon-run/schedule-v1.json"), R("dungeon-run/tavern-v1.json"),
    R("dungeon-run/encounters-v1.json"), R("dungeon-run/decks-wild-v1.json"), noWild ? null : wild ?? wildText);
var data = Load();
var run = new DungeonRun(data);
var all = new DungeonRunProfile(); all.Unlocked.AddRange(data.Unlocks.Keys);
string[] classIds = { "DEATHKNIGHT", "DEMONHUNTER", "DRUID", "HUNTER", "MAGE", "PALADIN", "PRIEST", "ROGUE", "SHAMAN", "WARLOCK", "WARRIOR" };
using var rulesDoc = JsonDocument.Parse(R("dungeon-run/reference/wild-buckets.json"));
var sizes = rulesDoc.RootElement.GetProperty("sizes");
var weightsCfg = rulesDoc.RootElement.GetProperty("weights");
var wildOnly = data.WildBundles.Where(data.IsWildOnly).ToList();
string Tag(string entryId) => data.CatalogV1Ids.Contains(entryId) ? "v1" : "wild";

DungeonRunState NewRun(string classId, long seed, DungeonRunRuleset ruleset)
{
    var row = data.Class(classId);
    string deck = row.DecksFor(ruleset).First(d => !data.FindDeck(d).Build);
    return run.NewRun(all, row.Id, deck, row.Powers[0], seed, ruleset: ruleset);
}
// Walks the run on (pairs9's walk: first offers, "none" at a modifier node, a bundle's cards taken in order) until the next catalog
// draft opens (stopAtDraft) or the next fight. pickBundle chooses the entry of a bundle draft.
DungeonRunState Walk(DungeonRunState s, bool stopAtDraft, Func<DungeonRunDraft, string> pickBundle = null)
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
                if (s.OpenDraft.Takes == 0)
                {
                    if (stopAtDraft) return s;
                    run.PickBundle(s, pickBundle?.Invoke(s.OpenDraft) ?? s.OpenDraft.Offered[0]);
                    break;
                }
                string bundle = s.OpenDraft.Choosing ?? s.OpenDraft.Offered[0];
                var left = run.OfferCards(s.OpenDraft, bundle);
                foreach (string kept in s.OpenDraft.Chosen) left.Remove(kept);
                run.PickDraftCard(s, bundle, left[0]);
                break;
            default: throw new Exception("walk stopped at " + s.Phase);
        }
    }
    if (stopAtDraft) throw new Exception("no catalog draft before the fight");
    if (s.Phase != DungeonRunPhase.PreMatch) throw new Exception("the walk did not reach a fight");
    return s;
}
// Records a won fight (no game played) and walks on.
DungeonRunState Win(DungeonRunState s)
{
    run.BeginMatch(s);
    run.RecordOutcome(s, all, DungeonRunOutcome.Win);
    return s;
}
// A run's first catalog draft: the first floor has none, so floor 1 is won and the run walked to the draft that follows.
DungeonRunState FirstDraft(string classId, long seed, DungeonRunRuleset ruleset) => Walk(Win(Walk(NewRun(classId, seed, ruleset), false)), true);

// ============================================================ T. the tool
Guard("T", () =>
{
    string tool = VerifyPaths.Out("tools/dungeon-run-catalog/DungeonRunCatalogTool.dll");
    string scratch = VerifyPaths.Out("tmp/c-wild-catalog-tool-out");
    Directory.CreateDirectory(scratch);
    var outs = new List<(byte[] json, byte[] wild, byte[] md, int exit)>();
    for (int i = 0; i < 2; i++)
    {
        string j = Path.Combine(scratch, $"catalog-{i}.json"), w = Path.Combine(scratch, $"catalog-wild-{i}.json"), m = Path.Combine(scratch, $"catalog-{i}.md");
        var psi = new ProcessStartInfo(Environment.ProcessPath ?? "dotnet", $"\"{tool}\" --out \"{j}\" --out-md \"{m}\" --out-wild \"{w}\"")
            { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        using var p = Process.Start(psi);
        p.StandardOutput.ReadToEnd(); p.StandardError.ReadToEnd();
        p.WaitForExit();
        outs.Add((File.ReadAllBytes(j), File.ReadAllBytes(w), File.ReadAllBytes(m), p.ExitCode));
    }
    byte[] wildBytes = File.ReadAllBytes(Path.Combine(root, "dungeon-run", "catalog-wild-v1.json"));
    byte[] mdBytes = File.ReadAllBytes(Path.Combine(repo, "docs", "design", "dungeon-run-catalog.md"));
    Check("T1 the tool exits 0 both runs (coverage and both self-checks pass)", outs.All(x => x.exit == 0), string.Join(",", outs.Select(x => x.exit)));
    Check("T2 two runs give byte-identical catalog-v1.json, catalog-wild-v1.json and report",
        outs[0].json.SequenceEqual(outs[1].json) && outs[0].wild.SequenceEqual(outs[1].wild) && outs[0].md.SequenceEqual(outs[1].md));
    Check("T3 catalog-v1.json is unchanged: the tool's output is the repository's", outs[0].json.SequenceEqual(Encoding.UTF8.GetBytes(catalogText))
        && outs[0].json.SequenceEqual(File.ReadAllBytes(Path.Combine(root, "dungeon-run", "catalog-v1.json"))));
    Check("T4 catalog-wild-v1.json is the tool's current output (not stale)", outs[0].wild.SequenceEqual(wildBytes));
    Check("T5 the report (Wild catalog section included) is the tool's current output", outs[0].md.SequenceEqual(mdBytes));
    Check("T6 catalog-wild-v1.json: no BOM, LF only", !(wildBytes.Length >= 3 && wildBytes[0] == 0xEF && wildBytes[1] == 0xBB && wildBytes[2] == 0xBF)
        && !wildBytes.Contains((byte)'\r'));
    foreach (var f in Directory.GetFiles(scratch)) File.Delete(f);
});

// ============================================================ L. loader and validator
Guard("L", () =>
{
    var errors = DungeonRunValidator.Validate(data, null);
    Check("L1 the data with the Wild catalog validates", errors.Count == 0, string.Join("; ", errors.Take(5)));
    Info($"Wild catalog: {data.WildBundles.Count} entries ({data.CatalogV1Ids.Count} of catalog-v1.json, {wildOnly.Count} rule-built), universe key {data.WildUniverseKey}");
    int legacyWeight = weightsCfg.GetProperty("legacy").GetInt32();
    var byId = data.WildBundles.ToDictionary(b => b.Id, StringComparer.Ordinal);
    var lost = data.Bundles.Where(b => !byId.TryGetValue(b.Id, out var w) || w.Kind != b.Kind || w.Offerable != b.Offerable
        || !w.Candidates.Select(c => c.Id).SequenceEqual(b.Candidates.Select(c => c.Id)) || !w.Cards.SequenceEqual(b.Cards)
        || w.Weight != b.Weight * legacyWeight).Select(b => b.Id).ToList();
    Check("L2 every catalog-v1.json entry is in the Wild catalog with its id, members and weight x weights.legacy", lost.Count == 0 && data.CatalogV1Ids.SetEquals(data.Bundles.Select(b => b.Id)),
        string.Join(",", lost.Take(5)));
    Check("L3 a legacy run draws from catalog-v1.json, a Wild run from the Wild catalog", ReferenceEquals(data.BundlesFor(DungeonRunRuleset.Legacy), data.Bundles)
        && ReferenceEquals(data.BundlesFor(DungeonRunRuleset.Wild), data.WildBundles));
    var plain = Load(noWild: true);
    Check("L4 without the Wild catalog a Wild run draws from catalog-v1.json", plain.WildBundles == null && ReferenceEquals(plain.BundlesFor(DungeonRunRuleset.Wild), plain.Bundles));
    string Refusal(Func<DungeonRunData> load) { try { load(); return null; } catch (InvalidDataException e) { return e.Message; } }
    string changedCatalog = catalogText.Replace("\"catalogVersion\": 1", "\"catalogVersion\":  1");
    Check("L5 a changed catalog-v1.json makes the Wild catalog stale", changedCatalog != catalogText
        && Refusal(() => Load(catalog: changedCatalog))?.StartsWith(DungeonRunData.StaleWildCatalog) == true, Refusal(() => Load(catalog: changedCatalog)) ?? "loaded");
    var tamperedKey = Load(wild: wildText.Replace(data.WildUniverseKey, data.WildUniverseKey + "x"));
    var keyErrors = DungeonRunValidator.ValidateWildRuleset(tamperedKey);
    var keyMode = DungeonRunValidator.Validate(tamperedKey, null);
    Check("L6 a Wild catalog of another universe key disables the Wild ruleset as stale, and only it (the mode validates)",
        keyErrors.Any(e => e.Contains(DungeonRunData.StaleWildCatalog)) && keyMode.Count == 0 && DungeonRunValidator.ValidateWildRuleset(data).Count == 0,
        string.Join("; ", keyErrors.Concat(keyMode).Take(2)));
    string hash = JsonDocument.Parse(wildText).RootElement.GetProperty("catalogV1Hash").GetString();
    Check("L7 a Wild catalog with another catalogV1Hash is refused as stale",
        Refusal(() => Load(wild: wildText.Replace(hash, new string('0', hash.Length))))?.StartsWith(DungeonRunData.StaleWildCatalog) == true);
    Check("L8 the Wild catalog needs catalog-v1.json", Refusal(() => DungeonRunData.Parse(R("dungeon-run/run-v1.json"), R("dungeon-run/pool-v1.json"), R("npc/decks-v1.json"),
        null, null, null, null, null, wildText)) != null);
});

// ============================================================ S. size rules
Guard("S", () =>
{
    int min = sizes.GetProperty("min").GetInt32(), split = sizes.GetProperty("split").GetInt32(), maxLabel = sizes.GetProperty("maxLabel").GetInt32();
    int Distinct(DungeonRunBundle b) => b.Candidates.Select(c => Cards.FromId(c.Id).Identity).Distinct().Count();
    var shape = wildOnly.Where(b => !b.IsPool || !b.Offerable || b.ClassSet.Count != 1 || b.ClassesAll.Count > 0 || b.Quest != null).Select(b => b.Id).ToList();
    Check("S1 every rule-built entry is an offerable one-class pool entry without requirements or quest", shape.Count == 0, string.Join(",", shape.Take(5)));
    // A rule may set its own smaller minimum ("min", at least 3: the Odd & Even buckets); an entry id is wild.<owner>.<rule>[.<part>].
    var ruleMin = rulesDoc.RootElement.GetProperty("rules").EnumerateArray().Where(r => r.TryGetProperty("min", out _))
        .ToDictionary(r => r.GetProperty("id").GetString(), r => r.GetProperty("min").GetInt32(), StringComparer.Ordinal);
    int MinOf(DungeonRunBundle b) => b.Id.Split('.') is var parts && parts.Length > 2 && ruleMin.TryGetValue(parts[2], out int m) ? m : min;
    var small = wildOnly.Where(b => Distinct(b) < MinOf(b)).Select(b => b.Id + ":" + Distinct(b)).ToList();
    Check($"S2 every rule-built entry has at least {min} distinct cards (or its rule's own min, at least 3)", small.Count == 0
        && ruleMin.Values.All(m => m >= 3 && m <= min), string.Join(",", small.Take(5)));
    var big = wildOnly.Where(b => !b.Distinct && b.Candidates.Count > split).Select(b => b.Id + ":" + b.Candidates.Count).ToList();
    Check($"S3 no rule-built entry but a distinct one has more than {split} cards", big.Count == 0, string.Join(",", big.Take(5)));
    var longLabels = wildOnly.Where(b => string.IsNullOrEmpty(b.Label) || b.Label.Length > maxLabel).Select(b => b.Id + ":" + b.Label).ToList();
    Check($"S4 every rule-built entry's label has 1 to {maxLabel} characters", longLabels.Count == 0, string.Join(",", longLabels.Take(5)));
    var dupLabels = wildOnly.GroupBy(b => b.ClassSet[0] + "/" + b.Label, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
    Check("S5 labels are unique within a class", dupLabels.Count == 0, string.Join(",", dupLabels.Take(5)));
    var dupCards = wildOnly.Where(b => b.Candidates.Select(c => c.Id).Distinct(StringComparer.Ordinal).Count() != b.Candidates.Count).Select(b => b.Id).ToList();
    Check("S6 no rule-built entry lists a card twice", dupCards.Count == 0, string.Join(",", dupCards.Take(5)));
    Info($"rule-built entries {wildOnly.Count}: smallest {wildOnly.Min(b => b.Candidates.Count)}, largest {wildOnly.Max(b => b.Candidates.Count)}, distinct {wildOnly.Count(b => b.Distinct)}, neutral {wildOnly.Count(b => b.IsNeutral)}");
});

// ============================================================ C. coverage
Guard("C", () =>
{
    var universe = DungeonRunUniverse.Of(data);
    var policy = OfflinePoolPolicy.Load();
    string Reason(Card c, string owner)
    {
        // The Wild verdict (the Wild admission rows first); a rune-cost card is a Death Knight rune bucket's (DungeonRunRuneFit).
        var verdict = DungeonRunAdmission.Classify(c, c.Id, AdmitScope.Player, null, catalogRun: true, wild: true);
        if (!verdict.Admitted) return "admission:" + verdict.Family;
        string reason = DungeonRunValidator.PoolCardReason(c.Id, new[] { owner }, false, policy, catalogRun: true, universe: universe);
        if (reason != null) return "validator:" + reason;
        return DungeonRunValidator.HasRuneCost(c.Id) && owner != "DEATHKNIGHT" ? "rune-class" : null;
    }
    var wildRoot = JsonDocument.Parse(wildText).RootElement;
    var coverage = wildRoot.GetProperty("summary").GetProperty("coverage");
    bool allCovered = true, countsMatch = true;
    var allowed = new Dictionary<Card, string[]>();
    foreach (var card in universe.All)
        allowed[card] = classIds.Where(k => CardClassRules.IsAllowedInDeck(card, Enum.Parse<CardClass>(k))).ToArray();
    foreach (string cls in classIds)
    {
        var runClasses = new[] { cls };
        bool secret = DungeonRunAdmission.MechanicHolds(data, runClasses, "secret", DungeonRunRuleset.Wild);
        var offered = new HashSet<int>(data.WildBundles.Where(b => b.EligibleFor(runClasses, m => m == "secret" && secret))
            .SelectMany(b => b.IsPool ? b.Candidates.Select(c => c.Id) : b.Cards).Select(id => Cards.FromId(id).Identity));
        int playable = 0, admitted = 0, covered = 0;
        var missing = new List<string>();
        foreach (var card in universe.All)
        {
            if (!allowed[card].Contains(cls)) continue;
            playable++;
            string owner = card.Class == CardClass.NEUTRAL && allowed[card].Length == classIds.Length ? "NEUTRAL" : cls;
            if (Reason(card, owner) != null) continue;
            admitted++;
            if (offered.Contains(card.Identity)) covered++; else missing.Add(card.Id);
        }
        var row = coverage.GetProperty(cls);
        bool same = row.GetProperty("universe").GetInt32() == playable && row.GetProperty("admitted").GetInt32() == admitted && row.GetProperty("covered").GetInt32() == covered;
        allCovered &= missing.Count == 0; countsMatch &= same;
        Info($"coverage {cls}: universe {playable}, admitted {admitted}, covered {covered}, refused {playable - admitted}" + (missing.Count > 0 ? " missing " + string.Join(",", missing.Take(5)) : ""));
    }
    Check("C1 every admitted universe card a class can play is in an offerable Wild entry of that class", allCovered);
    Check("C2 the counts per class equal the catalog's summary.coverage", countsMatch);
    var wrong = new List<string>();
    int rows = 0;
    var byId = universe.All.ToDictionary(c => c.Id, StringComparer.Ordinal);
    foreach (var r in wildRoot.GetProperty("refused").EnumerateArray())
    {
        rows++;
        string id = r.GetProperty("id").GetString(), owner = r.GetProperty("class").GetString(), reason = r.GetProperty("reason").GetString();
        if (!byId.TryGetValue(id, out var card) || Reason(card, owner) != reason) wrong.Add(id + "/" + owner);
    }
    Check("C3 every refused row is a universe card refused for its reason", wrong.Count == 0 && rows > 0, $"{rows} rows" + (wrong.Count > 0 ? ", wrong " + string.Join(",", wrong.Take(5)) : ""));
    var failing = wildOnly.SelectMany(b => b.Candidates.Where(c => Reason(byId[c.Id], b.ClassSet[0]) != null).Select(c => b.Id + ":" + c.Id)).ToList();
    Check("C4 every member of a rule-built entry passes the admission, validator and rune checks for its class", failing.Count == 0, string.Join(",", failing.Take(5)));
});

// ============================================================ D. first drafts
Guard("D", () =>
{
    bool allWild = true, anyRuleBuilt = true;
    foreach (string cls in classIds)
    {
        bool classRuleBuilt = false;
        for (int k = 0; k < 3; k++)
        {
            long seed = 7100 + k;
            var s = FirstDraft(cls, seed, DungeonRunRuleset.Wild);
            var draft = s.OpenDraft;
            allWild &= draft.Offered.All(id => data.WildBundles.Any(b => b.Id == id));
            classRuleBuilt |= draft.Offered.Any(id => Tag(id) == "wild");
            Console.WriteLine($"DRAFT {cls} seed {seed} floor {s.Floor}: " + string.Join(" | ", draft.Offers.Select(x => $"[{Tag(x.Id)}] {x.Label} ({x.Id}): {string.Join(",", x.Cards)}")));
        }
        anyRuleBuilt &= classRuleBuilt;
    }
    Check("D1 a Wild run's first draft offers Wild catalog entries", allWild);
    Check("D2 every class's three sampled Wild drafts offer a rule-built entry", anyRuleBuilt);
    bool legacyOnly = true;
    int legacyRuns = 0;
    for (int i = 0; i < 110; i++)
    {
        var s = FirstDraft(classIds[i % classIds.Length], 8000 + i, DungeonRunRuleset.Legacy);
        legacyOnly &= s.OpenDraft.Offered.All(id => data.CatalogV1Ids.Contains(id) && data.Bundles.Any(b => b.Id == id));
        legacyRuns++;
    }
    Check("D3 a legacy run's first draft offers only catalog-v1.json entries", legacyOnly, $"{legacyRuns} runs");
});

// ============================================================ W. offer share
Guard("W", () =>
{
    var perClass = classIds.ToDictionary(c => c, c => (v1: 0, wild: 0), StringComparer.Ordinal);
    for (int i = 0; i < 2000; i++)
    {
        string cls = classIds[i % classIds.Length];
        var s = FirstDraft(cls, 20000 + i, DungeonRunRuleset.Wild);
        var t = perClass[cls];
        foreach (string id in s.OpenDraft.Offered) { if (Tag(id) == "v1") t.v1++; else t.wild++; }
        perClass[cls] = t;
    }
    foreach (string cls in classIds)
    {
        var t = perClass[cls];
        Info($"share {cls}: v1 {t.v1} rule-built {t.wild} ({100.0 * t.v1 / Math.Max(1, t.v1 + t.wild):0.0}% v1)");
    }
    int v1 = perClass.Values.Sum(t => t.v1), wild = perClass.Values.Sum(t => t.wild);
    double share = (double)v1 / (v1 + wild);
    Console.WriteLine($"SHARE 2000 Wild first drafts: {v1 + wild} offer slots, v1 {v1} ({100 * share:0.0}%), rule-built {wild} ({100 - 100 * share:0.0}%); target weights.legacyShare {weightsCfg.GetProperty("legacyShare").GetDouble()}");
    Check("W1 v1 entries hold at least 25% of the Wild offer slots", share >= 0.25, $"{100 * share:0.0}%");
    Check("W2 rule-built entries hold at least half of the Wild offer slots", wild * 2 >= v1 + wild, $"{100 - 100 * share:0.0}%");
});

// ============================================================ G. a real Wild run game
Guard("G", () =>
{
    var budget = new Budget(1500, 500, 100, 3, 2, 50, 4);
    var drafted = new List<string>();
    var takenEntries = new List<string>();
    string PickRuleBuilt(DungeonRunDraft d)
    {
        string id = d.Offered.FirstOrDefault(x => Tag(x) == "wild") ?? d.Offered[0];
        takenEntries.Add(id);
        return id;
    }
    // Floors 1 and 2 are won without a game; the drafts after them take a rule-built entry; fight 3 is played.
    var s = Walk(NewRun("MAGE", 9411, DungeonRunRuleset.Wild), false);
    var start = new List<string>(s.Deck);
    s = Walk(Win(Walk(Win(s), false, PickRuleBuilt)), false, PickRuleBuilt);
    foreach (string id in s.Deck) if (!start.Remove(id)) drafted.Add(id);
    Info("G drafted entries " + string.Join(",", takenEntries) + "; cards " + string.Join(",", drafted));
    Check("G1 two catalog drafts, each taking a rule-built entry", takenEntries.Count >= 2 && takenEntries.All(id => Tag(id) == "wild"), string.Join(",", takenEntries));
    var plan = run.BuildPlan(s, all);
    var deckIds = plan.PlayerDeck.Select(c => c.Id).ToList();
    Check("G2 the fight-3 deck holds every drafted card", drafted.Count > 0 && drafted.GroupBy(x => x).All(g => deckIds.Count(x => x == g.Key) >= g.Count()), $"{drafted.Count} drafted, deck {deckIds.Count}");
    var boss = run.CurrentBoss(s);
    var pilot = DungeonRunBossPilot.Build(boss, plan, data, runClasses: run.MatchClasses(s));
    var npcProfile = pilot.Profile.WithBudget(budget);
    var golden = new GoldenPilot(npcProfile, pilot.Plan, null, pilot.SecretPrior);
    var cfg = new GameConfig { RandomSeed = run.MatchSeed(s), Shuffle = true, SkipMulligan = false, History = false, Logging = false, FormatType = FormatType.FT_WILD };
    DungeonRunSetup.Configure(cfg, plan);
    var game = new Game(cfg);
    game.StartGame();
    DungeonRunSetup.ApplyAfterStart(game, plan);
    var pp = RunPilot.Build("wild-catalog", game.Player1.Hero.Card, deckIds, budget);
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
    Check("G3 the game ends with 0 faults and 0 fallbacks", faults == 0 && fallbacks == 0, $"{result} faults {faults} fallbacks {fallbacks}");
    var draftedSet = new HashSet<string>(drafted, StringComparer.Ordinal);
    var played = game.Player1.BoardZone.Cast<IPlayable>().Concat(game.Player1.GraveyardZone).Concat(game.Player1.SecretZone.Cast<IPlayable>())
        .Where(e => draftedSet.Contains(e.Card.Id)).Select(e => e.Card.Id).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
    Check("G4 a drafted card reaches play", played.Count > 0, string.Join(",", played));
    Console.WriteLine($"GAME Wild catalog: boss {boss.Id} result {result} turns {game.Turn} decisions {bossSide.Decisions + playerSide.Decisions}");
    Check("G5 0 swallowed leaf exceptions", SearchTelemetry.SwallowedLeafErrors == 0, SearchTelemetry.SwallowedLeafErrors.ToString());
    foreach (var kv in SearchTelemetry.Details()) Console.Error.WriteLine($"SWALLOWED {kv.Value} x {kv.Key}");
});

Console.WriteLine($"SUMMARY c-wild-catalog: {passes} passed, {failures} failed");
return failures;
