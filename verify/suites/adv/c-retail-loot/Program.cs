using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SabberStoneCore.CardSets.DungeonRun;

// c-retail-loot: the retail Dungeon Run (Kobolds & Catacombs, LOOT 414) rules, data and saves, headless
// (plan docs/superpowers/plans/2026-12-04-dungeon-run-retail.md).
//   RL1  the shipped run definition (data/retail-adventures/loot-v1.json + buckets.json "Dungeon Run") parses, carries the
//        design-pinned values and the owner's rulings of 2026-12-04, and validates against the shared encounters
//   RL2  the authentic boss decks the retail run restores (bossDecks): sourced, engine-known and implemented, admitted for a
//        boss, deck-legal, 10 to 60 cards; the combined mode's encounters-v1.json is untouched
//   RL3  the run rules (RetailRun): class start, boss draw, Health, picks, outcomes, the match plan
//   RL4  progress and rewards (RetailProgressRules), the retail-adventures.xml sidecar (RetailAdventureStore)
//   RL5  the save-key projection (RetailKeys) and the driver's decisions (RetailDriverRules), client map §B-§F
//   RL6  fight routing (RetailDriverRules.FightRoute) and a retail fight writing the retail sidecar only (RetailProgressRules.RecordFight)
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
const int OpenQuestions = 1;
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
    Check("RL1.16 the owner's rulings are recorded as sources \"owner 2026-12-04 ...\" (Q1-Q10 and the Treasure Vault)",
        owner.Count == 11 && owner.Count(s => s.Value.StartsWith("owner 2026-12-04 Q", StringComparison.Ordinal)) == 10
            && owner.Any(s => s.Value.StartsWith("owner 2026-12-04 Treasure Vault", StringComparison.Ordinal)), string.Join(",", owner.Select(s => s.Key)));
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
    var vaultRow = shared.Boss("loot_52_vault");
    vaultRow.Flags.Remove(DungeonRunEncounterData.Room);
    List<string> e6;
    try { e6 = RetailAdventureValidator.Validate(Load(), shared, _ => true); }
    finally { vaultRow.Flags.Add(DungeonRunEncounterData.Room); }
    Check("RL1.27 a room encounter (the Treasure Vault) whose row lacks the room flag gives an error (its deck would be played)",
        e6.Any(e => e.Contains("loot_52_vault") && e.Contains("room")), string.Join(" | ", e6));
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
    Check("RL2.1 bossDecks restores exactly the eleven non-authentic LOOT decks the research lists; the Treasure Vault has none (owner: it plays nothing, a room)",
        d.BossDecks.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(restored) && d.Provisional.All(p => p.Path != "bossDecks.loot_52_vault")
            && d.EncounterRules.TryGetValue("loot_52_vault", out var vaultRule) && vaultRule.Rule == "room" && d.Sources[vaultRule.Source].StartsWith("owner 2026-12-04 Treasure Vault", StringComparison.Ordinal),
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
    // encounters-v1.json: the branch base's bytes with Tierra's row holding Dark Iron Bouncer (BRMA01_3, scripted for the retail Heist; combined-mode move, plan 2026-12-06 Task 14).
    Check("RL2.4 data/dungeon-run/encounters-v1.json keeps its SHA-256 from the branch base but for Tierra's Dark Iron Bouncer (the combined mode's other decks are unchanged)",
        sha == "8d1510c16d249dd146c27bdfa38115954d04b1988d47089620b0bd51fbefa1c1", sha);
});

// ------------------------------------------------------------ RL3 the run rules (RetailRun)
Guard("RL3", () =>
{
    var d = Load();
    var run = new RetailRun(d, new DungeonRun(shared));
    var mage = d.FindClass("MAGE");
    var s = run.NewRun("MAGE", 7);
    Check("RL3.1 NewRun(MAGE, 7): the MAGE starter in order, the data's hero and power, PreMatch at 0 wins",
        s.Deck.SequenceEqual(mage.Starter) && s.Hero == mage.Hero && s.Power == mage.Power && s.Class == "MAGE" && s.Adventure == "LOOT"
            && s.Phase == RetailPhase.PreMatch && s.Wins == 0);
    Check("RL3.2 eight bosses, boss r in round r's pool, all distinct (owner Q5: no repeats)",
        s.Bosses.Count == 8 && s.Bosses.Select((b, i) => d.Rounds[i].Pool.Contains(b)).All(x => x) && s.Bosses.Distinct().Count() == 8,
        string.Join(",", s.Bosses));
    var again = run.NewRun("MAGE", 7);
    bool differs = Enumerable.Range(1, 20).Any(k => !run.NewRun("MAGE", k).Bosses.SequenceEqual(s.Bosses));
    Check("RL3.3 the same seed gives the same bosses; some seed of 1-20 differs", again.Bosses.SequenceEqual(s.Bosses) && differs);
    bool threw = false;
    try { run.NewRun("DEMONHUNTER", 7); } catch (ArgumentException) { threw = true; }
    Check("RL3.4 NewRun(DEMONHUNTER) throws ArgumentException", threw);
    var hp = new List<int>(); var mana = new List<int>();
    for (int w = 0; w < 8; w++) { var t = run.NewRun("MAGE", 7); t.Wins = w; hp.Add(run.HeroHealth(t)); mana.Add(run.BossManaBonus(t)); }
    Check("RL3.5 hero Health for wins 0..7 is 15..50 by 5; the boss mana bonus is 2 at wins 7 and 0 before",
        hp.SequenceEqual(new[] { 15, 20, 25, 30, 35, 40, 45, 50 }) && mana.SequenceEqual(new[] { 0, 0, 0, 0, 0, 0, 0, 2 }), string.Join(",", hp) + " / " + string.Join(",", mana));
    var healthBad = new List<string>();
    foreach (var r in d.Rounds)
        foreach (var id in r.Pool)
        {
            var t = run.NewRun("MAGE", 7); t.Wins = r.Round - 1; t.Bosses[r.Round - 1] = id;
            int expect = r.Round == 2 || r.Round == 3 ? 20 : r.Round == 5 ? 40 : shared.Boss(id).Health ?? SabberStoneCore.Model.Cards.FromId(shared.Boss(id).HeroCard).Health;
            if (run.BossHealth(t) != expect || expect <= 0) healthBad.Add(r.Round + ":" + id + "=" + run.BossHealth(t) + "/" + expect);
        }
    Note("RL3 printed boss Health by round: " + string.Join(" | ", d.Rounds.Select(r => r.Round + ": " + string.Join(",", r.Pool.Select(id => id.Substring(5) + "=" + RetailRun.PrintedHealth(shared.Boss(id)))))));
    Check("RL3.6 boss Health per pool boss: rounds 2 and 3 are 20, round 5 is 40 (owner Q3), the other rounds the encounter's printed Health",
        healthBad.Count == 0, string.Join("; ", healthBad.Take(8)));

    // A run walked through its picks.
    var passives = d.TreasurePools["passives"].Select(t => t.Id).ToList();
    var mageBuckets = d.BucketsOf("MAGE").ToDictionary(b => b.Title);
    bool LootOk(RetailRunState x) => x.PendingLoot.Count == 3 && x.PendingLoot.Select(b => b.Title).Distinct().Count() == 3
        && x.PendingLoot.All(b => mageBuckets.ContainsKey(b.Title) && b.Cards.Count == 3 && b.Cards.All(mageBuckets[b.Title].Members.Contains));
    void Win(RetailRunState x, RunMatchResult res = null) { run.BeginMatch(x); run.RecordOutcome(x, DungeonRunOutcome.Win, res); }
    Win(s);
    Check("RL3.7 a round-1 win: Picks with a passive offer of 3 distinct passives",
        s.Phase == RetailPhase.Picks && s.Wins == 1 && s.PendingTreasure?.Kind == "passive" && s.PendingTreasure.Offered.Count == 3
            && s.PendingTreasure.Offered.Distinct().Count() == 3 && s.PendingTreasure.Offered.All(passives.Contains), string.Join(",", s.PendingTreasure?.Offered ?? new List<string>()));
    Check("RL3.8 the same win offers 3 crates with distinct MAGE titles, each card a member of its crate",
        LootOk(s), string.Join(" | ", s.PendingLoot.Select(b => b.Title + ":" + string.Join(",", b.Cards))));
    threw = false;
    try { run.PickLoot(s, 0); } catch (InvalidOperationException) { threw = true; }
    Check("RL3.9 PickLoot before PickTreasure throws InvalidOperationException", threw);
    string passive = s.PendingTreasure.Offered[1];
    threw = false;
    try { run.PickTreasure(s, 3); } catch (ArgumentOutOfRangeException) { threw = true; }
    run.PickTreasure(s, 1);
    Check("RL3.10 PickTreasure(3) throws ArgumentOutOfRangeException; PickTreasure(1) adds Offered[1] to Passives",
        threw && s.Passives.SequenceEqual(new[] { passive }) && s.PendingTreasure == null && s.Phase == RetailPhase.Picks);
    threw = false;
    try { run.PickLoot(s, 3); } catch (ArgumentOutOfRangeException) { threw = true; }
    var bundle = s.PendingLoot[0].Cards.ToList();
    run.PickLoot(s, 0);
    Check("RL3.11 PickLoot(3) throws ArgumentOutOfRangeException; PickLoot(0) adds its 3 cards; the run is PreMatch",
        threw && s.Deck.Count == 13 && s.Deck.Skip(10).SequenceEqual(bundle) && s.Phase == RetailPhase.PreMatch && s.PendingLoot.Count == 0);
    Win(s);
    Check("RL3.12 a round-2 win offers loot only", s.Phase == RetailPhase.Picks && s.PendingTreasure == null && LootOk(s));
    run.PickLoot(s, 2);
    Win(s);
    var offered3 = s.PendingTreasure?.Offered ?? new List<string>();
    Check("RL3.13 a round-3 win offers 3 distinct treasures of the 31, none held",
        s.PendingTreasure?.Kind == "treasure" && offered3.Count == 3 && offered3.Distinct().Count() == 3
            && offered3.All(id => d.TreasurePools["treasures"].Any(t => t.Id == id)) && LootOk(s), string.Join(",", offered3));
    int activeAt = offered3.FindIndex(id => !d.FindTreasureEntry(id).Card && shared.FindTreasure(id)?.Active == true);
    if (activeAt < 0) Note("RL3.14 seed 7 offered no active run treasure at round 3: " + string.Join(",", offered3));
    else
    {
        string id = offered3[activeAt];
        string shell = SabberStoneCore.CardSets.DungeonRun.DungeonRunContent.Get(id).ShellId;
        int before = s.Deck.Count;
        run.PickTreasure(s, activeAt);
        Check("RL3.14 an active treasure adds its run shell to the deck and its id to Treasures",
            s.Deck.Count == before + 1 && s.Deck.Last() == shell && s.Treasures.SequenceEqual(new[] { id }), id + " -> " + shell);
    }
    if (s.PendingTreasure != null) run.PickTreasure(s, 0);
    run.PickLoot(s, 0);
    var held = s.Passives.Concat(s.Treasures).ToList();
    for (int w = 3; w < 7; w++)
    {
        Win(s);
        if (s.PendingTreasure != null)
        {
            if (s.PendingTreasure.Offered.Any(held.Contains)) Check("RL3.15 an offer holds a treasure the run already has", false, string.Join(",", s.PendingTreasure.Offered));
            run.PickTreasure(s, 0);
            held = s.Passives.Concat(s.Treasures).ToList();
        }
        run.PickLoot(s, 0);
    }
    Check("RL3.15 after rounds 5 and 7 a second passive and treasure were offered without anything already held",
        s.Wins == 7 && s.Passives.Count == 2 && s.Passives.Distinct().Count() == 2 && s.Treasures.Count + s.Passives.Count == 4 && s.Phase == RetailPhase.PreMatch,
        "passives " + string.Join(",", s.Passives) + " treasures " + string.Join(",", s.Treasures));
    var plan8 = run.BuildPlan(s);
    Check("RL3.16 the final round's plan: hero Health 50, boss mana bonus 2", plan8.PlayerHeroHealth == 50 && plan8.BossStartManaBonus == 2);
    Win(s);
    Check("RL3.17 a round-8 win: Won with no offers", s.Phase == RetailPhase.Won && s.Wins == 8 && s.PendingTreasure == null && s.PendingLoot.Count == 0);

    // Outcomes other than a win.
    RetailRunState AtRound(int round)
    {
        var x = run.NewRun("MAGE", 11);
        for (int w = 1; w < round; w++)
        {
            Win(x);
            if (x.PendingTreasure != null) run.PickTreasure(x, 0);
            if (x.PendingLoot.Count > 0) run.PickLoot(x, 0);
        }
        return x;
    }
    var lost = AtRound(4);
    run.BeginMatch(lost); run.RecordOutcome(lost, DungeonRunOutcome.Loss, null);
    threw = false;
    try { run.BeginMatch(lost); } catch (InvalidOperationException) { threw = true; }
    Check("RL3.18 a loss at round 4: Lost, LostTo the round-4 boss, BeginMatch then throws",
        lost.Phase == RetailPhase.Lost && lost.LostTo == lost.Bosses[3] && lost.Wins == 3 && threw);
    var ends = new List<string>();
    foreach (var o in new[] { DungeonRunOutcome.Concede, DungeonRunOutcome.TurnLimit, DungeonRunOutcome.Tie })
    {
        var x = AtRound(2);
        run.BeginMatch(x); run.RecordOutcome(x, o, null);
        ends.Add(o + "=" + x.Phase + ":" + x.LostTo);
        if (x.Phase != RetailPhase.Lost || x.LostTo != x.Bosses[1]) ends.Add("BAD");
    }
    Check("RL3.19 concede, turn limit and a tie (owner Q5: a loss) end the run as a loss", d.Tie == "loss" && !ends.Contains("BAD"), string.Join(" ", ends));
    var fault = AtRound(3);
    string bossBefore = run.CurrentBoss(fault);
    int deckBefore = fault.Deck.Count;
    run.BeginMatch(fault); run.RecordOutcome(fault, DungeonRunOutcome.Fault, null);
    Check("RL3.20 a fault restages the round: PreMatch, the same boss, wins and deck", fault.Phase == RetailPhase.PreMatch && run.CurrentBoss(fault) == bossBefore
        && fault.Wins == 2 && fault.Deck.Count == deckBefore && fault.Attempt == 3);
    var add = new SabberStoneCore.CardSets.DungeonRun.RunMatchResult();
    add.Add(new SabberStoneCore.CardSets.DungeonRun.RunEdit(SabberStoneCore.CardSets.DungeonRun.RunEdit.OpAdd, -1, "CS2_029"));
    var won = AtRound(2); int n = won.Deck.Count;
    Win(won, add);
    var lostAdd = AtRound(2); int m = lostAdd.Deck.Count;
    run.BeginMatch(lostAdd); run.RecordOutcome(lostAdd, DungeonRunOutcome.Loss, add);
    Check("RL3.21 a match's deck add applies on a win and is ignored on a loss",
        won.Deck.Count == n + 1 && won.Deck.Last() == "CS2_029" && lostAdd.Deck.Count == m);

    // The Treasure Vault (owner ruling): it plays nothing; seven Coffers in play add treasures (of the 31) to the run deck; at 5
    // Mana its power ends the level in the player's victory. A real engine game from the retail plan.
    var v = AtRound(6); v.Bosses[5] = "loot_52_vault";
    var vplan = run.BuildPlan(v);
    var vcfg = new SabberStoneCore.Config.GameConfig { RandomSeed = 7, Shuffle = true, SkipMulligan = false, History = false, Logging = false, FormatType = SabberStoneCore.Enums.FormatType.FT_WILD };
    DungeonRunSetup.Configure(vcfg, vplan);
    var vg = new SabberStoneCore.Model.Game(vcfg);
    vg.StartGame();
    DungeonRunSetup.ApplyAfterStart(vg, vplan);
    vg.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Mulligan(vg.Player1, new List<int>()));
    vg.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Mulligan(vg.Player2, new List<int>()));
    vg.MainBegin();
    var vboss = vg.Player2;
    int deckAtStart = vboss.DeckZone.Count;
    var coffers = vboss.BoardZone.ToList();
    Check("RL3.29 the Vault's retail plan: 60 Health, seven Treasure Coffers in play, an empty hand, a deck it never draws or plays, the run player first",
        vplan.BossHealth == 60 && vplan.EncounterId == "loot_52_vault" && coffers.Count == 7 && coffers.All(m => m.Card.Id == "LOOTA_BOSS_52t") && vboss.HandZone.Count == 0
            && SabberStoneCore.Actions.EncounterRules.NeverDraws(vboss) && SabberStoneCore.Actions.EncounterRules.PlaysNoCards(vboss) && vg.CurrentPlayer == vg.Player1
            && vplan.RunContext.TreasurePool.Count == 31, coffers.Count + " coffers, pool " + vplan.RunContext.TreasurePool.Count);
    void KillCoffer(SabberStoneCore.Model.Entities.Minion m)
    {
        new SabberStoneCore.Tasks.SimpleTasks.DestroyTask(SabberStoneCore.Tasks.SimpleTasks.EntityType.TARGET).Process(vg, m.Controller, m.Controller.Hero, m, null);
        vg.DeathProcessingAndAuraUpdate();
    }
    KillCoffer(coffers[0]); KillCoffer(coffers[1]);
    int turns = 0;
    while (vg.State != SabberStoneCore.Enums.State.COMPLETE && turns++ < 20) vg.Process(SabberStoneCore.Tasks.PlayerTasks.EndTurnTask.Any(vg.CurrentPlayer));
    var vend = DungeonRunSetup.Harvest(vg);
    var vadds = vg.RunResult?.Edits.Where(e => e.Op == RunEdit.OpAdd).Select(e => e.CardId).ToList() ?? new List<string>();
    Check("RL3.30 at 5 Mana the Vault's power ends the level in the run player's victory (no loss); it drew and played nothing",
        vg.State == SabberStoneCore.Enums.State.COMPLETE && vg.Player1.PlayState == SabberStoneCore.Enums.PlayState.WON && vend.NoLoss && vboss.BaseMana == 5
            && vboss.HandZone.Count == 0 && vboss.DeckZone.Count == deckAtStart && vboss.BoardZone.Count == 5, vg.State + " mana " + vboss.BaseMana + " hand " + vboss.HandZone.Count);
    int vdeck = v.Deck.Count;
    run.BeginMatch(v);
    run.RecordOutcome(v, DungeonRunOutcome.Win, vg.RunResult, vend);
    Check("RL3.31 the two destroyed Coffers' treasures (of the 31) reach the run deck; the round is won and the offers open",
        vadds.Count == 2 && vadds.All(run.TreasurePool().Contains) && v.Deck.Count == vdeck + 2 && v.Deck.Skip(vdeck).SequenceEqual(vadds) && v.Wins == 6
            && v.Phase == RetailPhase.Picks, string.Join(",", vadds));
    // The match plan.
    var p = AtRound(4);
    var plan = run.BuildPlan(p);
    var boss = shared.Boss(run.CurrentBoss(p));
    var expectDeck = d.BossDecks.TryGetValue(boss.Id, out var own) ? own.Cards : shared.BossDecks[boss.Deck];
    Check("RL3.22 BuildPlan: hero Health, boss mana bonus and boss Health from the rules; encounter id; the run deck and passives",
        plan.PlayerHeroHealth == run.HeroHealth(p) && plan.BossStartManaBonus == run.BossManaBonus(p) && plan.BossHealth == run.BossHealth(p)
            && plan.EncounterId == boss.Id && plan.EncounterDeck && plan.PlayerDeck.Select(c => c.Id).SequenceEqual(p.Deck)
            && plan.PlayerTreasures.SequenceEqual(p.Passives) && plan.PlayerHero.Id == mage.Hero && plan.BossHero.Id == boss.HeroCard);
    Check("RL3.23 BuildPlan: the power through Justicar's Ring (PlanPower), the catalog generation lists, player Secrets on",
        plan.PlayerHeroPowerId == SabberStoneCore.CardSets.DungeonRun.DungeonRunSetup.PlanPower(p.Power, p.Passives)
            && plan.ExcludedGenerated.SequenceEqual(DungeonRunAdmission.GeneratedRejects(true)) && plan.PlayerGeneratedSecrets);
    Check("RL3.24 BuildPlan: RunContext bosses defeated = wins, run deck ids = deck, classes = [MAGE]",
        plan.RunContext.BossesDefeated == p.Wins && plan.RunContext.RunDeckIds.SequenceEqual(p.Deck)
            && plan.RunContext.PlayerClasses.SequenceEqual(new[] { SabberStoneCore.Enums.CardClass.MAGE }));
    Check("RL3.25 BuildPlan: the boss deck is the bossDecks override when there is one, else the encounter's",
        plan.BossDeck.Select(c => c.Id).SequenceEqual(expectDeck), boss.Id);
    var withOverride = run.NewRun("MAGE", 7); withOverride.Bosses[0] = "loot_45_bink";
    var withoutOverride = run.NewRun("MAGE", 7); withoutOverride.Bosses[0] = "loot_24_mothergloop";
    var bink = run.BuildPlan(withOverride); var gloop = run.BuildPlan(withoutOverride);
    Check("RL3.26 Bink plays the restored 10-card deck; Mothergloop (no override) its encounters-v1 deck",
        bink.BossDeck.Select(c => c.Id).SequenceEqual(d.BossDecks["loot_45_bink"].Cards)
            && gloop.BossDeck.Select(c => c.Id).SequenceEqual(shared.BossDecks[shared.Boss("loot_24_mothergloop").Deck]));
    var planErrors = new List<string>();
    foreach (var cls in d.Classes)
        foreach (var id in d.Rounds.SelectMany(r => r.Pool).Distinct())
        {
            var x = run.NewRun(cls.Class, 3); x.Bosses[0] = id;
            try { var q = run.BuildPlan(x); if (q.BossDeck.Count < 10 || q.BossDeck.Count > 60) planErrors.Add(cls.Class + "/" + id + " deck " + q.BossDeck.Count); }
            catch (Exception e) { planErrors.Add(cls.Class + "/" + id + ": " + e.Message); }
        }
    Check("RL3.27 BuildPlan builds for every class against every pool boss, boss decks 10 to 60 cards", planErrors.Count == 0, string.Join("; ", planErrors.Take(6)));
    Check("RL3.28 the run's treasure pool (Coffers, owner Q9) is the 31 treasures' deck cards",
        run.TreasurePool().Count == 31, run.TreasurePool().Count + "");
    // Owner Q8 (the provisional reading): a crate weighs 1 + the distinct cards of its pool already in the run deck.
    var wb = d.BucketsOf("MAGE").OrderBy(b => b.Title, StringComparer.Ordinal).ToList();
    var shared2 = wb[0].Members.Distinct(StringComparer.Ordinal).Take(2).ToList();
    var wdeck = new HashSet<string>(mage.Starter.Concat(shared2).Concat(shared2), StringComparer.Ordinal);
    var weights = wb.Select(b => run.LootWeight(wdeck, b)).ToList();
    var expectW = wb.Select(b => 1 + b.Members.Distinct(StringComparer.Ordinal).Count(wdeck.Contains)).ToList();
    Check("RL3.32 loot crate weight (Q8 reading): 1 + the distinct crate cards already in the deck, a doubled copy counting once",
        weights.SequenceEqual(expectW) && weights[0] >= 3 && weights.Min() >= 1, string.Join(",", weights));

    // Owner 2026-12-05 I1 (research section 6 [W-DR]): the player always goes first and nobody gets The Coin. GameConfig.NoCoin
    // and RunMatchPlan.NoCoin default off, so every other game still deals it.
    SabberStoneCore.Model.Game Started(RunMatchPlan pl)
    {
        var cfg = new SabberStoneCore.Config.GameConfig { RandomSeed = 5, Shuffle = true, SkipMulligan = false, History = false, Logging = false,
            FormatType = SabberStoneCore.Enums.FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, pl);
        var g = new SabberStoneCore.Model.Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, pl);
        return g;
    }
    bool HasCoin(SabberStoneCore.Model.Entities.Controller c) => c.HandZone.Any(x => x.Card.Id == "GAME_005") || c.DeckZone.Any(x => x.Card.Id == "GAME_005");
    var coinPlan = run.BuildPlan(run.NewRun("ROGUE", 11));
    var g1 = Started(coinPlan);
    var bossHand = g1.Player2.HandZone.Select(x => x.Id).ToList();
    Check("RL3.33 the retail plan (owner I1): NoCoin; the player first with 3 cards; no Coin in either hand or deck; the boss holds 4 deck cards, all offered in its mulligan",
        coinPlan.NoCoin && g1.FirstPlayer == g1.Player1 && g1.Player1.HandZone.Count == 3 && !HasCoin(g1.Player1) && !HasCoin(g1.Player2)
            && bossHand.Count == 4 && g1.Player2.Choice != null && g1.Player2.Choice.Choices.OrderBy(x => x).SequenceEqual(bossHand.OrderBy(x => x)),
        "boss hand " + string.Join(",", g1.Player2.HandZone.Select(x => x.Card.Id)));
    coinPlan.NoCoin = false;
    var g0 = Started(coinPlan);
    Check("RL3.34 NoCoin is off by default (RunMatchPlan, GameConfig), and off the same plan deals the boss The Coin (5 cards)",
        !new RunMatchPlan().NoCoin && !new SabberStoneCore.Config.GameConfig().NoCoin
            && g0.Player2.HandZone.Count(x => x.Card.Id == "GAME_005") == 1 && g0.Player2.HandZone.Count == 5 && !HasCoin(g0.Player1));

    // Owner 2026-12-05 M7: no repeats are counted per boss, so a boss's rank-1 and rank-2 encounters exclude each other.
    var formPairs = new[] { "loot_04_sturmi/loot_27_sturmi", "loot_05_hamm/loot_28_hamm", "loot_06_blackseed/loot_29_blackseed",
        "loot_11_mogark/loot_30_mogark", "loot_12_candlebeard/loot_31_candlebeard", "loot_19_gutmook/loot_33_gutmook" };
    var sameBoss = d.Rounds.SelectMany(r => r.Pool).Distinct().GroupBy(run.BossOf).Where(gp => gp.Count() > 1)
        .Select(gp => string.Join("/", gp.OrderBy(x => x, StringComparer.Ordinal))).OrderBy(x => x, StringComparer.Ordinal).ToList();
    Check("RL3.35 a boss's forms are one boss (owner M7): exactly the six rank-1/rank-2 pairs share a boss", sameBoss.SequenceEqual(formPairs),
        string.Join(",", sameBoss));
    var formRepeats = new List<string>();
    int formDrawn = 0;
    var firstForms = new HashSet<string>(formPairs.Select(x => x.Split('/')[0]));
    foreach (var cls in d.Classes)
        for (int seed = 1; seed <= 300; seed++)
        {
            var x = run.NewRun(cls.Class, seed);
            if (x.Bosses.Select(run.BossOf).Distinct().Count() != x.Bosses.Count || x.Bosses.Select((b, i) => d.Rounds[i].Pool.Contains(b)).Any(ok => !ok))
                formRepeats.Add(cls.Class + "/" + seed + ": " + string.Join(",", x.Bosses));
            if (x.Bosses.Take(5).Any(firstForms.Contains)) formDrawn++;
        }
    Check("RL3.36 9 classes x 300 seeds: no run holds two forms of one boss, each boss in its round's pool; rank-1 forms drawn in rounds 1-5 in some runs",
        formRepeats.Count == 0 && formDrawn > 0, formRepeats.Count + " repeats, " + formDrawn + " runs with a rank-1 form; " + string.Join("; ", formRepeats.Take(3)));
});

// ------------------------------------------------------------ RL4 progress, rewards and the sidecar save
Guard("RL4", () =>
{
    var d = Load();
    var run = new RetailRun(d, new DungeonRun(shared));
    RetailRunState Ended(string cls, RetailPhase phase) { var x = run.NewRun(cls, 5); x.Phase = phase; x.Wins = phase == RetailPhase.Won ? 8 : 2; return x; }
    var p = new RetailProgress();
    var g1 = RetailProgressRules.RecordRunEnd(d, p, Ended("MAGE", RetailPhase.Won));
    Check("RL4.1 a won MAGE run: crown MAGE, MAGE run wins 1, nothing granted", p.Crowns.SequenceEqual(new[] { "MAGE" }) && p.RunWinsOf("MAGE") == 1 && g1.Count == 0);
    var g2 = RetailProgressRules.RecordRunEnd(d, p, Ended("MAGE", RetailPhase.Won));
    RetailProgressRules.RecordRunEnd(d, p, Ended("ROGUE", RetailPhase.Lost));
    RetailProgressRules.RecordBossWin(p, "MAGE"); RetailProgressRules.RecordBossWin(p, "MAGE"); RetailProgressRules.RecordBossWin(p, "ROGUE");
    Check("RL4.2 a second won MAGE run keeps one crown with run wins 2; a lost run crowns nothing; boss wins count per class",
        p.Crowns.SequenceEqual(new[] { "MAGE" }) && p.RunWinsOf("MAGE") == 2 && p.RunWinsOf("ROGUE") == 0 && g2.Count == 0
            && p.BossWinsOf("MAGE") == 2 && p.BossWinsOf("ROGUE") == 1);
    var all = new RetailProgress();
    var grants = new List<string>();
    foreach (var c in d.Classes)
    {
        var g = RetailProgressRules.RecordRunEnd(d, all, Ended(c.Class, RetailPhase.Won));
        grants.Add(c.Class + ":" + string.Join("+", g.Select(x => x.Kind + x.CardBackId)));
    }
    var tenth = RetailProgressRules.RecordRunEnd(d, all, Ended("DRUID", RetailPhase.Won));
    Check("RL4.3 won runs with the nine classes: the ninth grants the card back 119 exactly once; a tenth win grants nothing",
        grants.Take(8).All(x => x.EndsWith(":")) && grants[8] == "WARRIOR:cardback119" && all.CardBackGranted && tenth.Count == 0 && all.Crowns.Count == 9,
        string.Join(" ", grants));
    var before = RetailAdventureStore.Text(new RetailAdventureSave { Adventures = { new RetailAdventureRecord { Adventure = "LOOT", Mode = 5, Progress = p } } });
    bool open1 = RetailProgressRules.EntryOpen(false, true), open2 = RetailProgressRules.EntryOpen(false, false), open3 = RetailProgressRules.EntryOpen(true, false);
    var after = RetailAdventureStore.Text(new RetailAdventureSave { Adventures = { new RetailAdventureRecord { Adventure = "LOOT", Mode = 5, Progress = p } } });
    Check("RL4.4 EntryOpen: the switch opens it, the client gate opens it, neither keeps it shut; the switch changes no progress",
        open1 && !open2 && open3 && before == after && !p.CardBackGranted);
    var owedData = Load();
    owedData.Rewards.Owed.Add(new RetailOwedReward { Id = "test-pack", Kind = "pack", Set = "LOOTAPALOOZA", Count = 1, Condition = "run-won" });
    var po = new RetailProgress();
    var o1 = RetailProgressRules.RecordRunEnd(owedData, po, Ended("HUNTER", RetailPhase.Won), "2026-12-04T00:00:00Z");
    var o2 = RetailProgressRules.RecordRunEnd(owedData, po, Ended("HUNTER", RetailPhase.Won), "2026-12-05T00:00:00Z");
    Check("RL4.5 an owed reward is recorded once at its qualifying run end, never again",
        o1.Count == 1 && o1[0].Kind == "owed" && o1[0].OwedId == "test-pack" && o2.Count == 0 && po.Owed.Count == 1 && po.Owed[0].Utc == "2026-12-04T00:00:00Z" && po.Owed[0].Count == 1);

    // The store.
    string root = Path.Combine(Path.GetTempPath(), "c-retail-loot-" + Environment.ProcessId);
    if (Directory.Exists(root)) Directory.Delete(root, true);
    string dirA = Path.Combine(root, "a"), dirB = Path.Combine(root, "b");
    try
    {
        var empty = RetailAdventureStore.Load(dirA);
        Check("RL4.6 a missing file loads an empty save of the current version", empty.Version == 1 && empty.Adventures.Count == 0);
        var x = new RetailAdventureSave();
        var rec = x.For("LOOT", 5);
        var picks = run.NewRun("PRIEST", 9);
        run.BeginMatch(picks); run.RecordOutcome(picks, DungeonRunOutcome.Win, null);
        rec.Run = picks;
        rec.Progress = p;
        rec.Progress.ClientKeys.Add(new RetailKey { Subkey = 167, Values = { 1 } });
        rec.Progress.ClientKeys.Add(new RetailKey { Subkey = 133, Values = { 2, 5 } });
        rec.Progress.Owed.Add(new RetailOwed { Id = "x", Kind = "pack", Set = "LOOT", Count = 2, Utc = "u" });
        RetailAdventureStore.Save(dirA, x);
        var back = RetailAdventureStore.Load(dirA);
        var r2 = back.For("LOOT", 5);
        Check("RL4.7 a run in Picks with a pending passive and loot plus client keys round-trips field-equal",
            picks.Phase == RetailPhase.Picks && picks.PendingTreasure != null && picks.PendingLoot.Count == 3
                && RetailAdventureStore.Text(back) == RetailAdventureStore.Text(x) && back.Adventures.Count == 1
                && r2.Run.PendingTreasure.Offered.SequenceEqual(picks.PendingTreasure.Offered) && r2.Run.PendingLoot[2].Cards.SequenceEqual(picks.PendingLoot[2].Cards)
                && r2.Run.Bosses.SequenceEqual(picks.Bosses) && r2.Run.Deck.SequenceEqual(picks.Deck) && r2.Run.Seed == 9 && r2.Run.Phase == RetailPhase.Picks
                && r2.Progress.ClientKeys[1].Values.SequenceEqual(new long[] { 2, 5 }) && r2.Progress.Crowns.SequenceEqual(p.Crowns));
        var clone = RetailAdventureStore.Clone(x);
        x.For("LOOT", 5).Run = null;
        x.For("GIL", 5);
        RetailAdventureStore.Restore(x, clone);
        Check("RL4.8 Clone and Restore roll a change back exactly", RetailAdventureStore.Text(x) == RetailAdventureStore.Text(back));
        string text = File.ReadAllText(Path.Combine(dirA, RetailAdventureStore.FileName));
        Check("RL4.9 list fields are omitted at their defaults (no empty Passives, Treasures or CardBackGranted)",
            !text.Contains("<Passives") && !text.Contains("<Treasures") && !text.Contains("CardBackGranted") && !text.Contains("<LostTo"));

        // Version 2 on disk: refused, the bytes unchanged.
        var newer = RetailAdventureStore.Text(back).Replace("Version=\"1\"", "Version=\"2\"").Replace("utf-16", "utf-8");
        string fileB = Path.Combine(dirB, RetailAdventureStore.FileName);
        Directory.CreateDirectory(dirB);
        File.WriteAllText(fileB, newer);
        var bytes = File.ReadAllBytes(fileB);
        string refused = null;
        try { RetailAdventureStore.Load(dirB); } catch (InvalidDataException e) { refused = e.Message; }
        Check("RL4.10 version 2 on disk throws InvalidDataException and leaves the file's bytes unchanged",
            newer.Contains("Version=\"2\"") && refused != null && File.ReadAllBytes(fileB).SequenceEqual(bytes), refused ?? "no throw");
        File.Delete(fileB);

        // InMatch on disk resumes at the same round's pre-match.
        var mid = run.NewRun("WARLOCK", 21);
        run.BeginMatch(mid); run.RecordOutcome(mid, DungeonRunOutcome.Win, null);
        if (mid.PendingTreasure != null) run.PickTreasure(mid, 0);
        run.PickLoot(mid, 1);
        string boss = run.CurrentBoss(mid); int health = run.HeroHealth(mid), bossHealth = run.BossHealth(mid);
        run.BeginMatch(mid);
        var y = new RetailAdventureSave(); y.For("LOOT", 5).Run = mid;
        RetailAdventureStore.Save(dirB, y);
        var loaded = RetailAdventureStore.Load(dirB).For("LOOT", 5).Run;
        bool wasInMatch = loaded.Phase == RetailPhase.InMatch;
        run.Resume(loaded);
        Check("RL4.11 a run saved InMatch resumes PreMatch with the same boss, hero Health and boss Health",
            wasInMatch && loaded.Phase == RetailPhase.PreMatch && run.CurrentBoss(loaded) == boss && run.HeroHealth(loaded) == health && run.BossHealth(loaded) == bossHealth);
        Check("RL4.12 two profile directories are independent",
            RetailAdventureStore.Load(dirA).For("LOOT", 5).Run.Class == "PRIEST" && RetailAdventureStore.Load(dirB).For("LOOT", 5).Run.Class == "WARLOCK"
                && !File.Exists(Path.Combine(dirA, RetailAdventureStore.FileName + ".tmp")));

        // Owner 2026-12-05 M5: a stored run that no longer builds is deleted (logged); the player starts fresh; it is not a loss.
        RetailRunState Won(string cls, long seed) { var w = run.NewRun(cls, seed); run.BeginMatch(w); run.RecordOutcome(w, DungeonRunOutcome.Win, null); return w; }
        var vsave = new RetailAdventureSave();
        var keep = run.NewRun("MAGE", 31);
        var badBoss = run.NewRun("MAGE", 32); badBoss.Bosses[0] = "loot_99_none";
        var badCard = Won("HUNTER", 33); badCard.Deck.Add("NOT_A_CARD_X");
        var badLoot = Won("PRIEST", 34); badLoot.PendingLoot[0].Cards[0] = "NOT_A_CARD_Y";
        var badPassive = run.NewRun("DRUID", 35); badPassive.Passives.Add("LOOTA_NOT_A_PASSIVE");
        var lostBad = run.NewRun("ROGUE", 36); run.BeginMatch(lostBad); run.RecordOutcome(lostBad, DungeonRunOutcome.Loss, null); lostBad.Bosses[1] = "loot_99_none";
        var other = run.NewRun("WARLOCK", 37); other.Adventure = "OTHER"; other.Bosses[0] = "loot_99_none";
        vsave.For("LOOT", 5).Run = keep;
        var badRec = vsave.For("LOOT", 6); badRec.Run = badBoss;
        RetailProgressRules.RecordBossWin(badRec.Progress, "MAGE");
        vsave.For("LOOT", 7).Run = badCard; vsave.For("LOOT", 8).Run = badLoot; vsave.For("LOOT", 9).Run = badPassive;
        vsave.For("LOOT", 10).Run = lostBad; vsave.For("OTHER", 5).Run = other;
        var dropped = RetailRun.DropUnplayable(vsave, a => a == "LOOT" ? run : null);
        Check("RL4.13 DropUnplayable deletes exactly the active runs that no longer build (an unknown boss, deck card, loot card, passive), one line each naming the cause",
            dropped.Count == 4 && new[] { 6, 7, 8, 9 }.All(m => vsave.For("LOOT", m).Run == null) && vsave.For("LOOT", 5).Run == keep
                && new[] { "loot_99_none", "NOT_A_CARD_X", "NOT_A_CARD_Y", "LOOTA_NOT_A_PASSIVE" }.All(t => dropped.Any(l => l.Contains(t) && l.Contains("deleted"))),
            string.Join(" | ", dropped));
        badRec.Run = run.NewRun("MAGE", 38);
        Check("RL4.14 a deleted run is not a loss (its record keeps 1 boss win, no run end, no crown); an ended run and another adventure's run are kept; a new run starts on the record and builds",
            badRec.Progress.BossWinsOf("MAGE") == 1 && badRec.Progress.RunWins.Count == 0 && badRec.Progress.Crowns.Count == 0
                && vsave.For("LOOT", 10).Run == lostBad && vsave.For("OTHER", 5).Run == other && run.Unplayable(badRec.Run) == null && run.Unplayable(keep) == null);
        // No false deletion: healthy runs walked through every round (taking offers in turn) build at every step.
        var falseDrops = new List<string>();
        foreach (var cls in d.Classes)
            for (long seed = 1; seed <= 2; seed++)
            {
                var w = run.NewRun(cls.Class, seed);
                int k = 0;
                while (w.Active)
                {
                    string why = run.Unplayable(w);
                    if (why != null) { falseDrops.Add(cls.Class + "/" + seed + " " + w.Phase + " wins " + w.Wins + ": " + why); break; }
                    if (w.Phase == RetailPhase.Picks)
                    {
                        if (w.PendingTreasure != null) run.PickTreasure(w, k % w.PendingTreasure.Offered.Count);
                        if (w.PendingLoot.Count > 0) run.PickLoot(w, k % w.PendingLoot.Count);
                        k++;
                        continue;
                    }
                    run.BeginMatch(w);
                    if (run.Unplayable(w) is string inMatch) { falseDrops.Add(cls.Class + "/" + seed + " InMatch: " + inMatch); break; }
                    run.RecordOutcome(w, DungeonRunOutcome.Win, null);
                }
            }
        Check("RL4.15 no false deletion: 9 classes x 2 seeds walked through eight wins, Unplayable is null at every step", falseDrops.Count == 0,
            string.Join("; ", falseDrops.Take(4)));
    }
    finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
});

// ------------------------------------------------------------ RL5 save-key projection and driver decisions (RetailKeys)
Guard("RL5", () =>
{
    var d = Load();
    var run = new RetailRun(d, new DungeonRun(shared));
    var ids = new Dictionary<string, long>(StringComparer.Ordinal);
    long Db(string id) { if (!ids.TryGetValue(id, out long v)) ids[id] = v = 1000 + ids.Count; return v; }
    long[] Dbs(IEnumerable<string> list) => list.Select(Db).ToArray();
    // The client's GameSaveKeySubkeyId names this projection may write (map §B-§F; the client enum, decompiled in Task 1).
    var clientNames = new HashSet<string>(new[] { "IS_RUN_ACTIVE", "DECK_CLASS", "PLAYER_SELECTED_HERO_CLASS", "HERO_POWER", "DECK_CARD_LIST",
        "BOSSES_DEFEATED", "BOSSES_FOUGHT_LIST", "NEXT_BOSS_FIGHT", "NEXT_BOSS_HEALTH", "HERO_HEALTH", "TREASURE_OPTION", "LOOT_OPTION_A",
        "LOOT_OPTION_B", "LOOT_OPTION_C", "BOSS_LOST_TO", "HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE", "ALL_CLASSES_TOTAL_BOSS_WINS", "ALL_CLASSES_TOTAL_RUN_WINS" }
        .Concat(new[] { "PALADIN", "WARRIOR", "DRUID", "ROGUE", "SHAMAN", "PRIEST", "WARLOCK", "HUNTER", "MAGE" }.SelectMany(c => new[] { c + "_BOSS_WINS", c + "_RUN_WINS" }))
        .Select(n => "DUNGEON_CRAWL_" + n));
    Dictionary<string, long[]> Map(IReadOnlyList<RetailKeyValue> keys) => keys.ToDictionary(k => k.Subkey, k => k.Values);
    bool Is(Dictionary<string, long[]> m, string key, params long[] v) => m.TryGetValue("DUNGEON_CRAWL_" + key, out var got) && got.SequenceEqual(v);

    var p = new RetailProgress();
    var s = run.NewRun("MAGE", 7);
    run.BeginMatch(s); run.RecordOutcome(s, DungeonRunOutcome.Win, null); RetailProgressRules.RecordBossWin(p, "MAGE");
    run.PickTreasure(s, 0); run.PickLoot(s, 0);
    run.BeginMatch(s); run.RecordOutcome(s, DungeonRunOutcome.Win, null); RetailProgressRules.RecordBossWin(p, "MAGE");
    var keys = RetailKeys.Server(run, s, p, Db);
    var m = Map(keys);
    string Hero(string encounter) => shared.Boss(encounter).HeroCard;
    var beaten = Dbs(s.Bosses.Take(2).Select(Hero));
    Check("RL5.1 an active run at 2 wins with loot pending: run active, deck class and selected class 4 (Mage), no hero card dbId (map §B.7), its power",
        s.Wins == 2 && s.Phase == RetailPhase.Picks && s.PendingTreasure == null && Is(m, "IS_RUN_ACTIVE", 1) && Is(m, "DECK_CLASS", 4)
            && Is(m, "PLAYER_SELECTED_HERO_CLASS", 4) && !m.Keys.Any(k => k.Contains("HERO_CARD_DB_ID"))
            && Is(m, "HERO_POWER", Db(SabberStoneCore.CardSets.DungeonRun.DungeonRunSetup.PlanPower(s.Power, s.Passives))));
    Check("RL5.2 DECK_CARD_LIST is the run deck then the passive held (map §E)",
        Is(m, "DECK_CARD_LIST", Dbs(s.Deck.Concat(s.Passives))) && s.Passives.Count == 1 && m["DUNGEON_CRAWL_DECK_CARD_LIST"].Length == 14);
    Check("RL5.3 bosses defeated and fought = the first two bosses' hero cards; the next boss eight times; its Health 20 (round 3); hero Health 25",
        Is(m, "BOSSES_DEFEATED", beaten) && Is(m, "BOSSES_FOUGHT_LIST", beaten) && Is(m, "NEXT_BOSS_FIGHT", Enumerable.Repeat(Db(Hero(s.Bosses[2])), 8).ToArray())
            && Is(m, "NEXT_BOSS_HEALTH", 20) && Is(m, "HERO_HEALTH", 25));
    Check("RL5.4 LOOT_OPTION_A/B/C = [title, three cards]; no TREASURE_OPTION, no PLAYER_CHOSEN_*",
        Is(m, "LOOT_OPTION_A", Dbs(new[] { s.PendingLoot[0].Title }.Concat(s.PendingLoot[0].Cards))) && Is(m, "LOOT_OPTION_C", Dbs(new[] { s.PendingLoot[2].Title }.Concat(s.PendingLoot[2].Cards)))
            && !m.ContainsKey("DUNGEON_CRAWL_TREASURE_OPTION") && !m.Keys.Any(k => k.Contains("PLAYER_CHOSEN")));
    run.PickLoot(s, 1);
    var m2 = Map(RetailKeys.Server(run, s, p, Db));
    Check("RL5.5 a run with no pending offer writes no option keys", s.Phase == RetailPhase.PreMatch && !m2.Keys.Any(k => k.Contains("_OPTION")));
    RetailProgressRules.RecordRunEnd(d, p, new RetailRunState { Class = "MAGE", Phase = RetailPhase.Won });
    var m3 = Map(RetailKeys.Server(run, s, p, Db));
    Check("RL5.6 progress keys (map §D): MAGE run wins 1, boss wins 2, other classes 0, the totals",
        Is(m3, "MAGE_RUN_WINS", 1) && Is(m3, "MAGE_BOSS_WINS", 2) && Is(m3, "ROGUE_RUN_WINS", 0) && Is(m3, "ALL_CLASSES_TOTAL_RUN_WINS", 1) && Is(m3, "ALL_CLASSES_TOTAL_BOSS_WINS", 2));
    var treasureRun = run.NewRun("MAGE", 7);
    for (int w = 0; w < 3; w++)
    {
        run.BeginMatch(treasureRun); run.RecordOutcome(treasureRun, DungeonRunOutcome.Win, null);
        if (treasureRun.Wins < 3) { if (treasureRun.PendingTreasure != null) run.PickTreasure(treasureRun, 0); run.PickLoot(treasureRun, 0); }
    }
    var mt = Map(RetailKeys.Server(run, treasureRun, p, Db));
    Check("RL5.7 a pending treasure offer writes TREASURE_OPTION = the three treasure cards",
        Is(mt, "TREASURE_OPTION", Dbs(treasureRun.PendingTreasure.Offered)) && treasureRun.PendingTreasure.Kind == "treasure");
    var lost = run.NewRun("ROGUE", 3);
    run.BeginMatch(lost); run.RecordOutcome(lost, DungeonRunOutcome.Win, null); run.PickTreasure(lost, 0); run.PickLoot(lost, 0);
    run.BeginMatch(lost); run.RecordOutcome(lost, DungeonRunOutcome.Loss, null);
    var ml = Map(RetailKeys.Server(run, lost, p, Db));
    Check("RL5.8 a lost run writes the map §C set: run inactive, one boss defeated, BOSS_LOST_TO its boss's hero, the end screen unseen, no next boss",
        Is(ml, "IS_RUN_ACTIVE", 0) && Is(ml, "BOSSES_DEFEATED", Db(Hero(lost.Bosses[0]))) && Is(ml, "BOSS_LOST_TO", Db(Hero(lost.Bosses[1])))
            && Is(ml, "HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE", 0) && Is(ml, "DECK_CLASS", 7) && ml.ContainsKey("DUNGEON_CRAWL_DECK_CARD_LIST")
            && !ml.ContainsKey("DUNGEON_CRAWL_NEXT_BOSS_FIGHT") && !ml.Keys.Any(k => k.Contains("_OPTION")));
    var mn = Map(RetailKeys.Server(run, null, p, Db));
    Check("RL5.9 no run writes the map §B no-run set: no run active, nothing defeated or lost, the end screen seen, the counters",
        !mn.ContainsKey("DUNGEON_CRAWL_IS_RUN_ACTIVE") && !mn.ContainsKey("DUNGEON_CRAWL_BOSSES_DEFEATED") && !mn.ContainsKey("DUNGEON_CRAWL_BOSS_LOST_TO")
            && Is(mn, "HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE", 1) && Is(mn, "MAGE_RUN_WINS", 1) && !mn.ContainsKey("DUNGEON_CRAWL_NEXT_BOSS_FIGHT"));
    var written = keys.Concat(RetailKeys.Server(run, lost, p, Db)).Concat(RetailKeys.Server(run, null, p, Db)).Concat(RetailKeys.Server(run, treasureRun, p, Db)).Select(k => k.Subkey).Distinct().ToList();
    Check("RL5.10 every subkey the projection writes is a GameSaveKeySubkeyId name of the client (map §B-§F)", written.All(clientNames.Contains),
        string.Join(",", written.Where(n => !clientNames.Contains(n))));
    var pk = new RetailProgress { ClientKeys = { new RetailKey { Subkey = 170, Values = { 1 } }, new RetailKey { Subkey = 161, Values = { 3, 4 } } } };
    var client = RetailKeys.Client(pk);
    Check("RL5.11 the client key replays the kept client writes by number", client.Count == 2 && client[0].Id == 170 && client[0].Subkey == null
        && client[1].Values.SequenceEqual(new long[] { 3, 4 }) && RetailKeys.Client(new RetailProgress()).Count == 0);
    var t1 = RetailKeys.PickFromWrite("DUNGEON_CRAWL_PLAYER_CHOSEN_TREASURE", new long[] { 2 });
    var t2 = RetailKeys.PickFromWrite("DUNGEON_CRAWL_PLAYER_CHOSEN_TREASURE", new long[] { 0 });
    var t3 = RetailKeys.PickFromWrite("DUNGEON_CRAWL_PLAYER_CHOSEN_LOOT", new long[] { 3 });
    var t4 = RetailKeys.PickFromWrite("DUNGEON_CRAWL_DECK_CARD_LIST", new long[] { 3 });
    Check("RL5.12 PickFromWrite: CHOSEN_TREASURE [2] is (treasure, 1); [0] is null; CHOSEN_LOOT [3] is (loot, 2); another subkey is null",
        t1?.Kind == "treasure" && t1?.Index == 1 && t2 == null && t3?.Kind == "loot" && t3?.Index == 2 && t4 == null);
    Check("RL5.13 the kept-write tables: server picks, the run-end dismissal and the hero class kept, the deck list and retire denied; client marks kept",
        RetailDriverRules.KeepServerWrite("DUNGEON_CRAWL_PLAYER_CHOSEN_TREASURE") && RetailDriverRules.KeepServerWrite("DUNGEON_CRAWL_PLAYER_CHOSEN_LOOT")
            && RetailDriverRules.KeepServerWrite("DUNGEON_CRAWL_HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE") && RetailDriverRules.KeepServerWrite("DUNGEON_CRAWL_PLAYER_SELECTED_HERO_CLASS")
            && !RetailDriverRules.KeepServerWrite("DUNGEON_CRAWL_DECK_CARD_LIST") && !RetailDriverRules.KeepServerWrite("DUNGEON_CRAWL_IS_RUN_RETIRED")
            && !RetailDriverRules.KeepServerWrite("DUNGEON_CRAWL_PLAYER_SELECTED_HERO_POWER")
            && RetailDriverRules.KeepClientWrite("DUNGEON_CRAWL_HAS_SEEN_WELCOME_BANNER_VO") && RetailDriverRules.KeepClientWrite("DUNGEON_CRAWL_BOSS_HERO_POWER_TUTORIAL_PROGRESS")
            && RetailDriverRules.KeepClientWrite("NEWLY_UNLOCKED_DECK_CARD_LIST") && !RetailDriverRules.KeepClientWrite("DUNGEON_CRAWL_DECK_CARD_LIST"));
    var phases = Enum.GetValues(typeof(RetailPhase)).Cast<RetailPhase>().ToList();
    Check("RL5.14 after a fight: Picks and PreMatch reopen the playmat, Won and Lost the run end; every abort goes to the HUB keeping the run; the playmat comes first; a profile switch ends an active session",
        RetailDriverRules.AfterOutcome(RetailPhase.Picks) == RetailDriverRules.AfterFight.ReopenPlaymat && RetailDriverRules.AfterOutcome(RetailPhase.PreMatch) == RetailDriverRules.AfterFight.ReopenPlaymat
            && RetailDriverRules.AfterOutcome(RetailPhase.Won) == RetailDriverRules.AfterFight.ReopenRunEnd && RetailDriverRules.AfterOutcome(RetailPhase.Lost) == RetailDriverRules.AfterFight.ReopenRunEnd
            && phases.Select(x => x.ToString()).Concat(new[] { "Requesting", "Entering", "InAdventure", "Leaving", null }).All(x => RetailDriverRules.OnAbort(x) == RetailDriverRules.AbortAction.HubKeepRun)
            && RetailDriverRules.EntrySubscene(null) == "DUNGEON_CRAWL" && RetailDriverRules.EntrySubscene(s) == "DUNGEON_CRAWL"
            && RetailDriverRules.OnProfileChanged(true) && !RetailDriverRules.OnProfileChanged(false));
});

// ------------------------------------------------------------ RL6 fight routing and the retail sidecar alone (Review Focus 4)
Guard("RL6", () =>
{
    var d = Load();
    var run = new RetailRun(d, new DungeonRun(shared));
    Check("RL6.1 a retail fight returns to the adventure, a combined fight to the run hub",
        RetailDriverRules.FightRoute("retail") == "adventure" && RetailDriverRules.FightRoute("combined") == "run-hub");
    string root = Path.Combine(Path.GetTempPath(), "c-retail-loot-rl6-" + Environment.ProcessId);
    if (Directory.Exists(root)) Directory.Delete(root, true);
    try
    {
        Directory.CreateDirectory(root);
        string combined = Path.Combine(root, "dungeon-run.xml");
        File.WriteAllText(combined, "<?xml version=\"1.0\"?>\n<DungeonRunSave Version=\"3\"><Active Class=\"MAGE\" /></DungeonRunSave>\n");
        var before = File.ReadAllBytes(combined);
        var save = new RetailAdventureSave();
        var rec = save.For("LOOT", 5);
        rec.Run = run.NewRun("MAGE", 11);
        RetailAdventureStore.Save(root, save);
        // A won fight, its picks, a won fight, its pick, then a loss: every outcome commits the retail sidecar only.
        var grants = new List<RetailGrant>();
        run.BeginMatch(rec.Run); grants.AddRange(RetailProgressRules.RecordFight(run, rec, DungeonRunOutcome.Win, null, null, "u").Grants);
        RetailAdventureStore.Save(root, save);
        if (rec.Run.PendingTreasure != null) run.PickTreasure(rec.Run, 0);
        run.PickLoot(rec.Run, 0);
        run.BeginMatch(rec.Run); grants.AddRange(RetailProgressRules.RecordFight(run, rec, DungeonRunOutcome.Win, null, null, "u").Grants);
        run.PickLoot(rec.Run, 2);
        run.BeginMatch(rec.Run); grants.AddRange(RetailProgressRules.RecordFight(run, rec, DungeonRunOutcome.Loss, null, null, "u").Grants);
        RetailAdventureStore.Save(root, save);
        var files = Directory.GetFiles(root).Select(Path.GetFileName).OrderBy(f => f, StringComparer.Ordinal).ToList();
        Check("RL6.2 retail outcomes write retail-adventures.xml only: dungeon-run.xml keeps its bytes, no other file appears",
            File.ReadAllBytes(combined).SequenceEqual(before) && files.SequenceEqual(new[] { "dungeon-run.xml", RetailAdventureStore.FileName }),
            string.Join(",", files));
        var back = RetailAdventureStore.Load(root).For("LOOT", 5);
        Check("RL6.3 RecordFight counts a boss win per win and the run end once: two MAGE boss wins, no run win, lost to round 3's boss, nothing granted",
            back.Progress.BossWinsOf("MAGE") == 2 && back.Progress.RunWinsOf("MAGE") == 0 && back.Run.Phase == RetailPhase.Lost
                && back.Run.LostTo == back.Run.Bosses[2] && grants.Count == 0);
        var f = run.NewRun("ROGUE", 5);
        var frec = new RetailAdventureRecord { Adventure = "LOOT", Mode = 5, Run = f };
        run.BeginMatch(f);
        var fr = RetailProgressRules.RecordFight(run, frec, DungeonRunOutcome.Fault, null, null, "u");
        Check("RL6.4 a fault restages the round with no progress change", f.Phase == RetailPhase.PreMatch && frec.Progress.BossWins.Count == 0 && fr.Grants.Count == 0);
        var w = run.NewRun("PRIEST", 3);
        var wrec = new RetailAdventureRecord { Adventure = "LOOT", Mode = 5, Run = w };
        for (int i = 0; i < 8; i++)
        {
            run.BeginMatch(w); RetailProgressRules.RecordFight(run, wrec, DungeonRunOutcome.Win, null, null, "u");
            if (w.PendingTreasure != null) run.PickTreasure(w, 0);
            if (w.PendingLoot.Count > 0) run.PickLoot(w, 0);
        }
        bool refused = false;
        try { run.BeginMatch(w); } catch (InvalidOperationException) { refused = true; }
        Check("RL6.5 an eight-win run is Won: PRIEST crowned once, eight boss wins, one run win, and no further match starts",
            w.Phase == RetailPhase.Won && wrec.Progress.Crowns.SequenceEqual(new[] { "PRIEST" }) && wrec.Progress.BossWinsOf("PRIEST") == 8
                && wrec.Progress.RunWinsOf("PRIEST") == 1 && refused);
        // A fight's outcome arriving twice (a retried record, a replayed finish): the second is refused and changes nothing.
        var twice = new RetailAdventureSave();
        var trec = twice.For("LOOT", 5);
        trec.Run = run.NewRun("WARLOCK", 9);
        run.BeginMatch(trec.Run); RetailProgressRules.RecordFight(run, trec, DungeonRunOutcome.Win, null, null, "u");
        string afterFirst = RetailAdventureStore.Text(twice);
        bool second = false;
        try { RetailProgressRules.RecordFight(run, trec, DungeonRunOutcome.Win, null, null, "u"); } catch (InvalidOperationException) { second = true; }
        Check("RL6.6 a second outcome for the same fight is refused: one boss win, the run and progress unchanged",
            second && RetailAdventureStore.Text(twice) == afterFirst && trec.Progress.BossWinsOf("WARLOCK") == 1 && trec.Run.Wins == 1);
    }
    finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
});

Console.WriteLine($"RESULT {passes} passed, {failures} failed");
