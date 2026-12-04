using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// c-retail-loot: the retail Dungeon Run (Kobolds & Catacombs, LOOT 414) rules, data and saves, headless
// (plan docs/superpowers/plans/2026-12-04-dungeon-run-retail.md).
//   RL1  the shipped run definition (data/retail-adventures/loot-v1.json + buckets.json "Dungeon Run") parses, carries the
//        design-pinned values and the owner's rulings of 2026-12-04, and validates against the shared encounters
//   RL2  the authentic boss decks the retail run restores (bossDecks): sourced, engine-known and implemented, admitted for a
//        boss, deck-legal, 10 to 60 cards; the combined mode's encounters-v1.json is untouched
var shared = Sched9.Load();
string R(string f) => File.ReadAllText(Path.Combine(VerifyPaths.Data, f));
string lootJson = R("retail-adventures/loot-v1.json"), bucketsJson = R("dungeon-run/reference/buckets.json");
RetailAdventureData Load() => RetailAdventureData.Parse(lootJson, bucketsJson);

int failures = 0, passes = 0;
void Check(string name, bool ok, string detail = "")
{
    if (ok) passes++; else failures++;
    Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (detail.Length > 0 ? "  (" + detail + ")" : ""));
}
void Note(string text) => Console.WriteLine("NOTE " + text);
void Guard(string name, Action body)
{
    try { body(); }
    catch (Exception e) { failures++; Console.WriteLine("FAIL " + name + " threw " + e.GetType().Name + ": " + e.Message.Split('\n')[0] + " @ " + (e.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim()); }
}

// The number of open owner questions the file still carries as provisional entries. Lowered as rulings land.
const int OpenQuestions = 2;
string[] nineClasses = { "DRUID", "HUNTER", "MAGE", "PALADIN", "PRIEST", "ROGUE", "SHAMAN", "WARLOCK", "WARRIOR" };

// ------------------------------------------------------------ RL1 the run definition
Guard("RL1", () =>
{
    var d = Load();
    Note("loot-v1.json: " + d.Classes.Count + " classes, " + d.Rounds.Count + " rounds, " + d.Buckets.Count + " buckets, "
        + d.TreasurePools.Sum(p => p.Value.Count) + " treasures, " + d.Sources.Count + " sources, " + d.SourceRefs.Count + " source references");
    Check("RL1.1 identity: LOOT, AdventureDbId 414, mode 5, AdventureData 1158, boss card back 119",
        d.Id == "LOOT" && d.AdventureDbId == 414 && d.ModeId == 5 && d.AdventureDataId == 1158 && d.BossCardBack == 119);
    Check("RL1.2 exactly the nine classes in the client's order (TAG_CLASS 2..10), no DEMONHUNTER or DEATHKNIGHT, every starter 10 ids",
        d.Classes.Select(c => c.Class).SequenceEqual(nineClasses) && d.Classes.Select(c => c.TagClass).SequenceEqual(Enumerable.Range(2, 9))
            && d.FindClass("DEMONHUNTER") == null && d.FindClass("DEATHKNIGHT") == null && d.Classes.All(c => c.Starter.Count == 10),
        string.Join(",", d.Classes.Select(c => c.Class + ":" + c.Starter.Count)));
    Check("RL1.3 each class's power is its basic Hero Power and the upgraded form is the owner's (Q6) Justicar's Ring form",
        d.Classes.All(c => SabberStoneCore.CardSets.DungeonRun.DungeonRunContent.HeroPowerUpgrades.TryGetValue(c.Power, out string up) && up == c.UpgradedPower)
            && d.Classes.Select(c => c.Power).SequenceEqual(new[] { "CS2_017", "DS1h_292", "CS2_034", "CS2_101", "CS1h_001", "CS2_083b", "CS2_049", "CS2_056", "CS2_102" }),
        string.Join(",", d.Classes.Select(c => c.Power + ">" + c.UpgradedPower)));
    Check("RL1.4 Health 15, +5 per win", d.Health.Start == 15 && d.Health.PerWin == 5);
    Check("RL1.5 picks are exactly (1,passive) (3,treasure) (5,passive) (7,treasure)",
        d.Picks.Select(p => p.AfterRound + ":" + p.Kind).SequenceEqual(new[] { "1:passive", "3:treasure", "5:passive", "7:treasure" }));
    Check("RL1.6 eight rounds; round 8's bossManaBonus is 2, rounds 1-7 are 0",
        d.Rounds.Count == 8 && d.Rounds.Take(7).All(r => r.BossManaBonus == 0) && d.Rounds[7].BossManaBonus == 2);
    var loot = shared.Bosses.Where(b => b.IsEncounter && b.Provenance == "LOOT").Select(b => b.Id).ToList();
    var union = d.Rounds.SelectMany(r => r.Pool).Distinct().ToList();
    Check("RL1.7 every pool id is a LOOT encounter; the union of the pools is all 48 LOOT encounters (research section 1)",
        union.All(loot.Contains) && union.Count == 48 && loot.Count == 48, "union " + union.Count + ", LOOT encounters " + loot.Count);
    Check("RL1.8 the round pools: 3 / 7 / 7 (rounds 2 and 3 the same) / 15 / 15 (4 and 5 the same) / 15 (with Tad) / 14 / 5",
        d.Rounds.Select(r => r.Pool.Count).SequenceEqual(new[] { 3, 7, 7, 15, 15, 15, 14, 5 }) && d.Rounds[1].Pool.SequenceEqual(d.Rounds[2].Pool)
            && d.Rounds[3].Pool.SequenceEqual(d.Rounds[4].Pool) && d.Rounds[5].Pool.Contains("loot_22_tad") && d.Rounds[6].Pool.Contains("loot_24_mothergloop")
            && !d.Rounds[6].Pool.Contains("loot_22_tad") && d.Rounds[5].Pool.Contains("loot_36_ixlid") && !d.Rounds[6].Pool.Contains("loot_36_ixlid"),
        string.Join(",", d.Rounds.Select(r => r.Pool.Count)));
    Check("RL1.9 owner rulings: uniform boss draw with no weights (Q1), no repeats (Q5), tie is a loss (Q5), client entry gate (Q5a)",
        d.BossDrawWeighting == "uniform" && d.Rounds.All(r => r.Weights.Count == 0) && !d.BossesRepeat && d.Tie == "loss" && d.EntryGate == "client");
    Check("RL1.10 boss Health (Q3): rounds 2 and 3 are 20, round 5 is 40, rounds 1, 4, 6, 7, 8 printed",
        d.BossHealthRule == "per-round" && d.Rounds.Select(r => r.BossHealth?.ToString() ?? "p").SequenceEqual(new[] { "p", "20", "20", "p", "40", "p", "p", "p" }));
    Check("RL1.11 tie is \"loss\" or \"retry\"", d.Tie == "loss" || d.Tie == "retry");
    Check("RL1.12 treasure pools: 14 passives, 31 treasures; offers of 3 distinct, owned excluded (Q9)",
        d.TreasurePools["passives"].Count == 14 && d.TreasurePools["treasures"].Count == 31 && d.TreasureOffer.Options == 3
            && d.TreasureOffer.Distinct && d.TreasureOffer.ExcludeOwned);
    Check("RL1.13 loot (Q8): 3 distinct crates of 3 cards, duplicates allowed, synergy weight 1 + 1 per shared card, no neutral crates, no round scaling",
        d.Loot.Offers == 3 && d.Loot.CardsPerBundle == 3 && d.Loot.DistinctBuckets && d.Loot.Duplicates && d.Loot.Weighting == "synergy"
            && d.Loot.SynergyBase == 1 && d.Loot.SynergyPerSharedCard == 1 && !d.Loot.NeutralBuckets && !d.Loot.RoundScaling);
    Check("RL1.14 rewards (Q10): a crown per class, the Candle King card back 119 for all classes won, nothing owed",
        d.Rewards.CrownPerClass && d.Rewards.CardBack != null && d.Rewards.CardBack.Id == 119 && d.Rewards.CardBack.Condition == "all-classes-won"
            && d.Rewards.Owed.Count == 0);
    var unresolved = d.SourceRefs.Where(r => r.Value == null || !d.Sources.ContainsKey(r.Value)).Select(r => r.Key + "->" + r.Value).ToList();
    Check("RL1.15 every source reference resolves, and every source is a URL, a client row or an owner ruling",
        unresolved.Count == 0 && d.Sources.Values.All(RetailAdventureValidator.IsSource) && d.SourceRefs.Count > 30, string.Join("; ", unresolved));
    var owner = d.Sources.Where(s => s.Value.StartsWith("owner ", StringComparison.Ordinal)).ToList();
    Check("RL1.16 the owner's rulings are recorded as sources \"owner 2026-12-04 ...\" (Q1-Q10)",
        owner.Count == 10 && owner.All(s => s.Value.StartsWith("owner 2026-12-04 Q", StringComparison.Ordinal)), string.Join(",", owner.Select(s => s.Key)));
    Check("RL1.17 provisional entries equal the open questions (" + OpenQuestions + ")", d.Provisional.Count == OpenQuestions,
        string.Join(" | ", d.Provisional.Select(p => p.Path)));
    Check("RL1.18 the buckets are 108: 12 per class, from buckets.json's \"Dungeon Run\" block, titles LOOTA_<Class>_*",
        d.Buckets.Count == 108 && nineClasses.All(c => d.BucketsOf(c).Count() == 12)
            && d.Buckets.All(b => b.Title.StartsWith("LOOTA_", StringComparison.Ordinal) && b.Members.Count > 0));
    var errors = RetailAdventureValidator.Validate(d, shared, _ => true);
    Check("RL1.20 Validate with clientKnows = _ => true returns no errors", errors.Count == 0, string.Join(" | ", errors.Take(12)) + (errors.Count > 12 ? " | ... " + errors.Count : ""));

    // Negative cases, each on its own in-memory copy.
    var bad1 = Load();
    bad1.Rounds[0].Pool[0] = "loot_99_none";
    var e1 = RetailAdventureValidator.Validate(bad1, shared, _ => true);
    Check("RL1.21 a pool naming loot_99_none gives an error containing \"loot_99_none\"", e1.Any(e => e.Contains("loot_99_none")), string.Join(" | ", e1));
    var bad2 = Load();
    bad2.FindClass("PRIEST").Starter.RemoveAt(3);
    var e2 = RetailAdventureValidator.Validate(bad2, shared, _ => true);
    Check("RL1.22 a 9-card starter gives an error naming the class", e2.Any(e => e.Contains("PRIEST") && e.Contains("9 cards")), string.Join(" | ", e2));
    var bink = shared.Bosses.First(b => b.Id == "loot_45_bink");
    bink.Flags.Add(DungeonRunEncounterData.PersistentDamage);
    List<string> e3;
    try { e3 = RetailAdventureValidator.Validate(Load(), shared, _ => true); }
    finally { bink.Flags.Remove(DungeonRunEncounterData.PersistentDamage); }
    Check("RL1.23 an encounter with flag persistentDamage gives an error", e3.Any(e => e.Contains("loot_45_bink") && e.Contains("persistentDamage")), string.Join(" | ", e3));
    var e4 = RetailAdventureValidator.Validate(Load(), shared, id => id != "LOOTA_Mage_24");
    Check("RL1.24 a bucket title the client does not know gives an error naming it", e4.Any(e => e.Contains("LOOTA_Mage_24") && e.Contains("client")), string.Join(" | ", e4));
    var bad5 = Load();
    bad5.SourceRefs.Add(new KeyValuePair<string, string>("rounds[0]", "nowhere"));
    var e5 = RetailAdventureValidator.Validate(bad5, shared, _ => true);
    Check("RL1.25 an unresolved source key gives an error naming it", e5.Any(e => e.Contains("nowhere")), string.Join(" | ", e5));
    string missing = null;
    try { RetailAdventureData.Parse(lootJson.Replace("\"health\":", "\"hp\":"), bucketsJson); }
    catch (InvalidDataException ex) { missing = ex.Message; }
    Check("RL1.26 Parse of a file without \"health\" throws InvalidDataException naming the key", missing != null && missing.Contains("health"), missing ?? "no throw");
});

// ------------------------------------------------------------ RL2 the restored boss decks
Guard("RL2", () =>
{
    var d = Load();
    string[] restored = { "loot_06_blackseed", "loot_10_graves", "loot_18_giant_rat", "loot_29_blackseed", "loot_36_ixlid", "loot_41_whompwhisker",
        "loot_42_jari", "loot_43_jeeru", "loot_44_wee_whelp", "loot_45_bink", "loot_54_kay" };
    Check("RL2.1 bossDecks restores exactly the eleven non-authentic LOOT decks the research lists (the Vault stays provisional)",
        d.BossDecks.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(restored) && d.Provisional.Any(p => p.Path == "bossDecks.loot_52_vault"),
        string.Join(",", d.BossDecks.Keys));
    foreach (var pair in d.BossDecks.OrderBy(p => p.Key, StringComparer.Ordinal))
    {
        var problems = new List<string>();
        if (string.IsNullOrEmpty(pair.Value.Source) || !d.Sources.TryGetValue(pair.Value.Source, out string src) || !src.StartsWith("https://", StringComparison.Ordinal))
            problems.Add("source " + pair.Value.Source);
        foreach (var id in pair.Value.Cards.Distinct())
        {
            SabberStoneCore.Model.Card card = null;
            try { card = SabberStoneCore.Model.Cards.FromId(id); } catch (Exception) { }
            if (card == null) { problems.Add(id + " unknown"); continue; }
            if (!card.Implemented) problems.Add(id + " not implemented");
            var verdict = DungeonRunAdmission.Classify(card, id, AdmitScope.Boss, null, true);
            if (!verdict.Admitted) problems.Add(id + " not admitted for a boss (" + verdict.Reason + ")");
        }
        problems.AddRange(SabberStoneCore.Actions.FabledRules.DeckErrors(pair.Value.Cards));
        int n = pair.Value.Cards.Count;
        if (n < 10 || n > 60) problems.Add(n + " cards");
        Check("RL2.2 " + pair.Key + ": " + n + " cards, sourced, every card known, implemented, admitted for a boss, deck-legal", problems.Count == 0, string.Join("; ", problems));
    }
    Check("RL2.3 the round-1 decks are exactly 10 distinct cards (owner Q2); the others 30",
        new[] { "loot_18_giant_rat", "loot_44_wee_whelp", "loot_45_bink" }.All(k => d.BossDecks[k].Cards.Count == 10 && d.BossDecks[k].Cards.Distinct().Count() == 10)
            && d.BossDecks.Where(p => !p.Key.StartsWith("loot_18", StringComparison.Ordinal) && !p.Key.StartsWith("loot_44", StringComparison.Ordinal)
                && !p.Key.StartsWith("loot_45", StringComparison.Ordinal)).All(p => p.Value.Cards.Count == 30));
    string sha;
    using (var h = System.Security.Cryptography.SHA256.Create())
        sha = string.Concat(h.ComputeHash(File.ReadAllBytes(Path.Combine(VerifyPaths.Data, "dungeon-run/encounters-v1.json"))).Select(b => b.ToString("x2")));
    Check("RL2.4 data/dungeon-run/encounters-v1.json keeps its SHA-256 from the branch base (the combined mode's decks are unchanged)",
        sha == "5b770bafd935896ec5bd31bc4c133817a11da08257c90e843118ecc29850caf5", sha);
});

Console.WriteLine($"RESULT {passes} passed, {failures} failed");
