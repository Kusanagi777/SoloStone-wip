using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SabberStoneCore.CardSets.DungeonRun;

// c-retail-gil: the retail Monster Hunt (The Witchwood, GIL 423) rules, data and saves, headless
// (plan docs/superpowers/plans/2026-12-05-monster-hunt-retail.md).
//   RG1  the shipped run definition (data/retail-adventures/gil-v1.json + buckets.json "Monster Hunt") parses, carries the
//        research values and the owner's rulings of 2026-12-05, and validates against the shared encounters
//   RG2  the wiki boss decks the retail run restores (bossDecks, owner Q2/Q3) and Infinite Toki's lifted cards
//        (admissionLifts): sourced, implemented, admitted for a boss or lifted, deck-legal, the wiki's sizes; Grubb's plan has no
//        Chuck; the combined mode's and the Dungeon Run's data files keep their bytes
//   RG3  run-level restarts (Task 5): Rewind (GILA_911) and Infinite Toki's Alternate Timeline (GILA_BOSS_48t) restage the
//        round under a new match seed, Rewind leaving the passives, Alternate Timeline carrying the hero's damage, once per fight
//        (owner 2026-12-05 O1); a restart the fight could not use is a loss; a save round-trips and a LOOT save is unchanged
//   RG3.1-RG3.19 (Task 7) the run rules: hunters' starts, the boss draw (class pools, round 8, no repeats), Health, Mana,
//        hunter-only offers, boss drops (Open O2 reading), run ends and crowns, the match plan, Darius's Cannon (owner Q8 revised: 1, in the middle)
//   RG4  shared run behaviour (owner 2026-12-05 I1, M5, M7; the Dungeon Run follow-up's code): no Coin, a stored run that no
//        longer builds is deleted (not a loss), one form per boss
//   RG5  the Final Challenge (Task 8): the gate, the attempt and its plan, Hagatha's Mana, the card back once, a loss, the
//        attempt's record in a save; a fresh attempt after a loss (owner O3: unlimited retries); Darius's hero card's Cannon (owner O5)
//   RG6  the GIL save-key projection and driver decisions (Task 11; GIL client map §B-§F): an active Tess run's keys, a boss
//        drop as a titleless crate, the hunters' crowns, the Final Challenge's keys, the entry subscenes, the wing 1650 progress
var shared = Sched9.Load();
string R(string f) => File.ReadAllText(Path.Combine(VerifyPaths.Data, f));
string gilJson = R("retail-adventures/gil-v1.json"), lootJson = R("retail-adventures/loot-v1.json"), bucketsJson = R("dungeon-run/reference/buckets.json");
RetailAdventureData Load() => RetailAdventureData.Parse(gilJson, bucketsJson);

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

// The number of open owner questions the file still carries as provisional entries (plan Open O2, O4; O1 ruled 2026-12-05). Lowered as rulings land.
const int OpenQuestions = 2;
// The data's cards the engine does not script: Task 3 scripted GILA_506t, Task 4 GILA_900p and GILA_900h2, so none is left.
string[] unscripted = { };
string[] hunters = { "ROGUE", "WARRIOR", "HUNTER", "MAGE" };
var nemesis = new Dictionary<string, string>
{
    ["ROGUE"] = "gila_60_shivers", ["WARRIOR"] = "gila_59_godfrey", ["HUNTER"] = "gila_49_glinda", ["MAGE"] = "gila_48_infinite_toki",
};
string[] sharedFinal = { "gila_55_azalina", "gila_39_forlorn_lovers", "gila_24_groddo", "gila_57_raeth", "gila_33_scarecrow" };
// Research section 1: every pool boss's printed Health (its client hero card).
var printed = new Dictionary<string, int>
{
    ["gila_20_mangy_wolf"] = 15, ["gila_65_gobbles"] = 10, ["gila_21_rottooth"] = 15,
    ["gila_45_sthara"] = 40, ["gila_22_willie"] = 25, ["gila_44_sezavo"] = 20, ["gila_31_gnarlroot"] = 30, ["gila_36_griselda"] = 30,
    ["gila_32_niira"] = 25, ["gila_38_cozzlewurt"] = 15, ["gila_66_mute"] = 25,
    ["gila_43_damph"] = 35, ["gila_23_grubb"] = 50, ["gila_29_sazzmi"] = 35, ["gila_37_wharrgarbl"] = 30,
    ["gila_42_baran"] = 30, ["gila_30_gretta"] = 30, ["gila_41_brushwood"] = 60, ["gila_35_chupacabran"] = 30, ["gila_52_pete"] = 40,
    ["gila_51_garrow"] = 40, ["gila_58_grum"] = 40, ["gila_34_havnixx"] = 40, ["gila_25_ivan"] = 25, ["gila_68_rancel"] = 40,
    ["gila_67_hannigul"] = 40, ["gila_63_sephira"] = 40, ["gila_47_shudderwock"] = 50, ["gila_40_splintergraft"] = 40, ["gila_64_winslow"] = 40,
    ["gila_62_gustave"] = 50,
    ["gila_55_azalina"] = 50, ["gila_54_cragtorr"] = 40, ["gila_56_face_collector"] = 60, ["gila_39_forlorn_lovers"] = 70,
    ["gila_26_gnomenapper"] = 40, ["gila_24_groddo"] = 30, ["gila_50_whisperer"] = 25, ["gila_46_vitus"] = 40,
    ["gila_27_experiment_3c"] = 60, ["gila_57_raeth"] = 60, ["gila_33_scarecrow"] = 40,
    ["gila_60_shivers"] = 75, ["gila_59_godfrey"] = 60, ["gila_49_glinda"] = 50, ["gila_48_infinite_toki"] = 60,
};

// ------------------------------------------------------------ RG1 the run definition
Guard("RG1", () =>
{
    var d = Load();
    Note("gil-v1.json: " + d.Classes.Count + " classes, " + d.Rounds.Count + " rounds, " + d.Buckets.Count + " buckets, "
        + d.TreasurePools.Sum(p => p.Value.Count) + " treasures, " + d.Sources.Count + " sources, " + d.SourceRefs.Count + " source references");
    Check("RG1.1 identity: GIL, AdventureDbId 423, mode 5, AdventureData 1159, boss card back 131",
        d.Id == "GIL" && d.AdventureDbId == 423 && d.ModeId == 5 && d.AdventureDataId == 1159 && d.BossCardBack == 131);
    Check("RG1.2 the four hunters in the client's sort order (Tess ROGUE 7, Darius WARRIOR 10, Shaw HUNTER 3, Toki MAGE 4) with their heroes, powers and guest heroes",
        d.Classes.Select(c => c.Class).SequenceEqual(hunters) && d.Classes.Select(c => c.TagClass).SequenceEqual(new[] { 7, 10, 3, 4 })
            && d.Classes.Select(c => c.Hero).SequenceEqual(new[] { "GILA_500h3", "GILA_600h", "GILA_400h", "GILA_900h" })
            && d.Classes.Select(c => c.Power).SequenceEqual(new[] { "GILA_500p2", "GILA_600p", "GILA_400p", "GILA_900p" })
            && d.Classes.Select(c => c.GuestHero).SequenceEqual(new[] { 3, 1, 2, 4 })
            && d.Classes.Select(c => c.Name).SequenceEqual(new[] { "Tess Greymane", "Darius Crowley", "Houndmaster Shaw", "Toki, Time-Tinker" }),
        string.Join(",", d.Classes.Select(c => c.Class + ":" + c.Hero + ":" + c.Power + ":" + c.GuestHero)));
    Check("RG1.3 every starter is 10 distinct ids (research section 3); no class has an upgraded power",
        d.Classes.All(c => c.Starter.Count == 10 && c.Starter.Distinct().Count() == 10 && c.UpgradedPower == null)
            && d.FindClass("WARRIOR").Starter.Contains("GILA_604") && d.FindClass("HUNTER").Starter.Contains("GIL_607t"),
        string.Join(",", d.Classes.Select(c => c.Class + ":" + c.Starter.Count)));
    Check("RG1.4 Health 10, +5 per win (45 for the eighth boss)", d.Health.Start == 10 && d.Health.PerWin == 5 && d.Health.Start + 7 * d.Health.PerWin == 45);
    var sizes = hunters.ToDictionary(c => c, c => d.Rounds.Select(r => RetailRun.PoolFor(r, c).Count).ToList());
    Check("RG1.5 eight rounds; for every hunter the pools hold 3 / 8 / 12 / 16 / 16 / 8 / 11 / 6 encounters",
        d.Rounds.Count == 8 && hunters.All(c => sizes[c].SequenceEqual(new[] { 3, 8, 12, 16, 16, 8, 11, 6 })),
        string.Join(" ", hunters.Select(c => c + ":" + string.Join(",", sizes[c]))));
    Check("RG1.6 round 8 is exactly the hunter's nemesis plus the five shared bosses (owner Q1); only round 8 has class pools",
        hunters.All(c => RetailRun.PoolFor(d.Rounds[7], c).OrderBy(x => x).SequenceEqual(sharedFinal.Append(nemesis[c]).OrderBy(x => x)))
            && d.Rounds[7].Pool.SequenceEqual(sharedFinal) && d.Rounds.Take(7).All(r => r.ClassPools.Count == 0));
    var gil = shared.Bosses.Where(b => b.IsEncounter && b.Provenance == "GIL").Select(b => b.Id).ToList();
    var union = d.Rounds.SelectMany(r => r.Pool.Concat(r.ClassPools.Values.SelectMany(p => p))).Distinct().ToList();
    Check("RG1.7 the union of the pools and class pools is the 46 GIL encounters; gila_61_hagatha is in none",
        union.Count == 46 && union.All(gil.Contains) && gil.Count == 47 && !union.Contains("gila_61_hagatha") && gil.Contains("gila_61_hagatha"),
        "union " + union.Count + ", GIL encounters " + gil.Count);
    Check("RG1.8 bossManaBonus is 2 on round 8 only (owner Q10)", d.Rounds.Take(7).All(r => r.BossManaBonus == 0) && d.Rounds[7].BossManaBonus == 2);
    var wrongHealth = union.Where(id => !printed.TryGetValue(id, out int h) || RetailRun.PrintedHealth(shared.Boss(id)) != h)
        .Select(id => id + "=" + RetailRun.PrintedHealth(shared.Boss(id))).ToList();
    Check("RG1.9 boss Health is printed (owner Q2) and equals research section 1 for every pool boss (nemeses 75/60/50/60, Pete 40)",
        d.BossHealthRule == "printed" && d.Rounds.All(r => r.BossHealth == null) && printed.Count == 46 && wrongHealth.Count == 0, string.Join(",", wrongHealth));
    Check("RG1.10 picks are exactly (1,passive) (3,treasure) (5,passive) (7,treasure); offers of 3 distinct, owned excluded (owner Q10)",
        d.Picks.Select(p => p.AfterRound + ":" + p.Kind).SequenceEqual(new[] { "1:passive", "3:treasure", "5:passive", "7:treasure" })
            && d.TreasureOffer.Options == 3 && d.TreasureOffer.Distinct && d.TreasureOffer.ExcludeOwned);
    var passives = d.TreasurePools["passives"];
    var treasures = d.TreasurePools["treasures"];
    string PerClass(List<RetailTreasureEntry> pool) => string.Join(",", hunters.Select(c => pool.Count(t => t.Classes.SequenceEqual(new[] { c }))));
    Check("RG1.11 21 passives (13 general + Tess 2, Darius 3, Shaw 1, Toki 2) and 44 treasures (25 general + 5, 3, 5, 6); every hunter entry names one class",
        passives.Count == 21 && treasures.Count == 44 && passives.Count(t => t.Classes.Count == 0) == 13 && treasures.Count(t => t.Classes.Count == 0) == 25
            && passives.Concat(treasures).All(t => t.Classes.Count <= 1) && PerClass(passives) == "2,3,1,2" && PerClass(treasures) == "5,3,5,6",
        "passives " + passives.Count + " (" + PerClass(passives) + "), treasures " + treasures.Count + " (" + PerClass(treasures) + ")");
    Check("RG1.12 Bandage GILA_506t is the only card entry (no shared run treasure)",
        passives.Concat(treasures).Where(t => t.Card).Select(t => t.Id).SequenceEqual(new[] { "GILA_506t" }) && shared.FindTreasure("GILA_506t") == null);
    var titles = d.Buckets.Where(b => b.Class == "WARRIOR" || b.Class == "MAGE").ToDictionary(b => b.Class + ":" + b.Label, b => b.Title);
    Check("RG1.13 44 buckets, 11 per hunter, every title resolved; Darius and Toki titles by name (both Legends kept apart)",
        d.Buckets.Count == 44 && hunters.All(c => d.BucketsOf(c).Count() == 11) && d.Buckets.All(b => b.Title != null && b.Title.StartsWith("GILA_", StringComparison.Ordinal) && b.Members.Count > 0)
            && d.Loot.Titles.Count == 22 && titles["WARRIOR:Legends"] == "GILA_Darius_08" && titles["MAGE:Legends"] == "GILA_Toki_05"
            && titles["WARRIOR:Berserker"] == "GILA_Darius_01" && titles["MAGE:BOOM!"] == "GILA_Toki_11" && d.Buckets.Select(b => b.Title).Distinct().Count() == 44);
    Check("RG1.14 loot (owner Q10 as DR Q8): 3 distinct crates of 3 cards, duplicates allowed, synergy 1 + 1 per shared card, no neutral crates, no round scaling",
        d.Loot.Offers == 3 && d.Loot.CardsPerBundle == 3 && d.Loot.DistinctBuckets && d.Loot.Duplicates && d.Loot.Weighting == "synergy"
            && d.Loot.SynergyBase == 1 && d.Loot.SynergyPerSharedCard == 1 && !d.Loot.NeutralBuckets && !d.Loot.RoundScaling && d.Loot.BucketSource == "buckets.json#Monster Hunt");
    var drops = new Dictionary<string, string>
    {
        ["gila_23_grubb"] = "GILA_BOSS_23t", ["gila_26_gnomenapper"] = "GILA_BOSS_26t2", ["gila_27_experiment_3c"] = "GILA_BOSS_27t",
        ["gila_29_sazzmi"] = "GILA_BOSS_29t", ["gila_33_scarecrow"] = "GILA_BOSS_33t", ["gila_35_chupacabran"] = "GILA_BOSS_35t",
        ["gila_37_wharrgarbl"] = "GILA_BOSS_37t", ["gila_43_damph"] = "GILA_BOSS_43t", ["gila_57_raeth"] = "GILA_BOSS_57t",
    };
    Check("RG1.15 nine boss drops (research section 5), each sourced to owner Q4",
        d.BossDrops.Count == 9 && drops.All(p => d.BossDrops.TryGetValue(p.Key, out var dr) && dr.Card == p.Value)
            && d.BossDrops.Values.All(dr => d.Sources[dr.Source].StartsWith("owner 2026-12-05 Q4", StringComparison.Ordinal)));
    var fc = d.FinalChallenge;
    Check("RG1.16 the Final Challenge: mode 6, row 1162, Hagatha, Shaw (GILA_400h, GILA_400p) at 20 Health with 12 cards and 3 opening passives",
        fc != null && fc.ModeId == 6 && fc.AdventureDataId == 1162 && fc.Encounter == "gila_61_hagatha" && fc.Hero == "GILA_400h" && fc.Power == "GILA_400p"
            && fc.Health == 20 && fc.Deck.Count == 12 && fc.OpeningPassives.SequenceEqual(new[] { "LOOTA_801", "GILA_415", "GILA_506" })
            && fc.BossManaBonus == 0 && fc.Gate == RetailAdventureData.GateAllClassesWon);
    Check("RG1.17 three hero cards in the order Toki, Darius, Tess, each with 12 cards and 3 passives (research section 7)",
        fc != null && fc.HeroCards.Select(h => h.Hero).SequenceEqual(new[] { "GILA_900h2", "GILA_600h2", "GILA_500h4" })
            && fc.HeroCards.All(h => h.Deck.Count == 12 && h.Passives.Count == 3)
            && fc.HeroCards[0].Passives.SequenceEqual(new[] { "GILA_913", "GILA_813", "LOOTA_825" })
            && fc.HeroCards[1].Passives.SequenceEqual(new[] { "GILA_603", "GILA_607", "GILA_805" })
            && fc.HeroCards[2].Passives.SequenceEqual(new[] { "GILA_513", "GILA_511", "LOOTA_832" }));
    Check("RG1.18 owner rulings: uniform draw, no weights, no repeats, tie a loss, client gate (Q10); no Coin (I1), unbuildable runs trashed (M5)",
        d.BossDrawWeighting == "uniform" && d.Rounds.All(r => r.Weights.Count == 0) && !d.BossesRepeat && d.Tie == "loss" && d.EntryGate == "client"
            && d.RunRules.Coin == RetailAdventureData.CoinNone && d.RunRules.UnbuildableRun == RetailAdventureData.UnbuildableTrash);
    Check("RG1.19 restarts written by Task 5 (owner O1: RG3); bossDecks and admissionLifts filled by Task 3 (RG2)",
        d.Restarts != null && d.BossDecks.Count == 24 && d.AdmissionLifts.Count == 2);
    Check("RG1.20 rewards: a crown per hunter, the Monster Hunter card back 131 for the Final Challenge win, nothing owed (Q10)",
        d.Rewards.CrownPerClass && d.Rewards.CardBack != null && d.Rewards.CardBack.Id == 131 && d.Rewards.CardBack.Name == "Monster Hunter"
            && d.Rewards.CardBack.Condition == RetailAdventureData.ConditionFinalChallengeWon && d.Rewards.Owed.Count == 0);
    var unresolved = d.SourceRefs.Where(r => r.Value == null || !d.Sources.ContainsKey(r.Value)).Select(r => r.Key + "->" + r.Value).ToList();
    var owner = d.Sources.Where(s => s.Value.StartsWith("owner ", StringComparison.Ordinal)).ToList();
    Check("RG1.21 every source reference resolves, every source is a URL, a client row or an owner ruling; the rulings are owner 2026-12-05 but the lifts' 2026-12-04 decision",
        unresolved.Count == 0 && d.Sources.Values.All(RetailAdventureValidator.IsSource) && d.SourceRefs.Count > 30
            && owner.Count == 13 && owner.All(s => s.Value.StartsWith(s.Key == "owner-rejected-encounters" ? "owner 2026-12-04: " : "owner 2026-12-05 ", StringComparison.Ordinal)),
        string.Join("; ", unresolved));
    Check("RG1.22 provisional entries equal the open questions (" + OpenQuestions + ": loot.weighting, bossDrops)",
        d.Provisional.Count == OpenQuestions && d.Provisional.Select(p => p.Path).SequenceEqual(new[] { "loot.weighting", "bossDrops" }),
        string.Join(" | ", d.Provisional.Select(p => p.Path)));
    var errors = RetailAdventureValidator.Validate(d, shared, _ => true);
    Check("RG1.23 Validate with clientKnows = _ => true reports no error (every card is scripted" + (unscripted.Length == 0 ? "" : " but " + string.Join(", ", unscripted)) + ")",
        errors.Count == unscripted.Length && unscripted.All(id => errors.Count(e => e.Contains(id + " ")) == 1),
        string.Join(" | ", errors.Take(12)) + (errors.Count > 12 ? " | ... " + errors.Count : ""));

    // Negative cases, each on its own in-memory copy.
    var bad1 = Load();
    bad1.Rounds[7].ClassPools["ROGUE"] = new List<string> { "gila_99_none" };
    var e1 = RetailAdventureValidator.Validate(bad1, shared, _ => true);
    Check("RG1.24 a class pool naming gila_99_none gives an error containing it", e1.Any(e => e.Contains("gila_99_none")), string.Join(" | ", e1));
    var bad2 = Load();
    bad2.Rounds[7].ClassPools["DRUID"] = new List<string> { "gila_60_shivers" };
    var e2 = RetailAdventureValidator.Validate(bad2, shared, _ => true);
    Check("RG1.25 a class pool for a class the data does not list gives an error naming it", e2.Any(e => e.Contains("DRUID")), string.Join(" | ", e2));
    var bad3 = Load();
    bad3.BossDrops["gila_61_hagatha"] = new RetailBossDrop { Card = "GILA_BOSS_23t", Source = "owner-q4" };
    var e3 = RetailAdventureValidator.Validate(bad3, shared, _ => true);
    Check("RG1.26 a drop for an encounter in no pool gives an error", e3.Any(e => e.Contains("gila_61_hagatha") && e.Contains("not an encounter of any round")), string.Join(" | ", e3));
    var bad4 = Load();
    bad4.FinalChallenge.Encounter = "gila_57_raeth";
    var e4 = RetailAdventureValidator.Validate(bad4, shared, _ => true);
    Check("RG1.27 a Final Challenge encounter that is also a round's gives an error", e4.Any(e => e.Contains("final challenge") && e.Contains("gila_57_raeth")), string.Join(" | ", e4));
    var bad5 = Load();
    bad5.FinalChallenge.Gate = "sometime";
    var e5 = RetailAdventureValidator.Validate(bad5, shared, _ => true);
    Check("RG1.28 an unknown Final Challenge gate gives an error", e5.Any(e => e.Contains("gate") && e.Contains("sometime")), string.Join(" | ", e5));
    string missing = null;
    try { RetailAdventureData.Parse(gilJson.Replace("\"WARRIOR:Legends\"", "\"WARRIOR:Legend\""), bucketsJson); }
    catch (InvalidDataException ex) { missing = ex.Message; }
    Check("RG1.29 a bucket with neither labelCardId nor a title throws naming its label", missing != null && missing.Contains("WARRIOR:Legends"), missing ?? "no throw");
    string coin = null;
    try { RetailAdventureData.Parse(gilJson.Replace("\"coin\": \"none\"", "\"coin\": \"sometimes\""), bucketsJson); }
    catch (InvalidDataException ex) { coin = ex.Message; }
    Check("RG1.30 an unknown runRules.coin throws naming the key", coin != null && coin.Contains("runRules.coin"), coin ?? "no throw");

    // The Dungeon Run's file under the same parser: every new key absent means today's behaviour.
    var loot = RetailAdventureData.Parse(lootJson, bucketsJson);
    Check("RG1.31 loot-v1.json: no class pools, titles, drops, lifts, restarts or final challenge; run rules the shared none and trash (I1, M5); PoolFor is the pool",
        loot.Rounds.All(r => r.ClassPools.Count == 0 && RetailRun.PoolFor(r, "MAGE").SequenceEqual(r.Pool)) && loot.Loot.Titles.Count == 0
            && loot.BossDrops.Count == 0 && loot.AdmissionLifts.Count == 0 && loot.Restarts == null && loot.FinalChallenge == null
            && loot.RunRules.Coin == RetailAdventureData.CoinNone && loot.RunRules.UnbuildableRun == RetailAdventureData.UnbuildableTrash
            && loot.Classes.All(c => c.GuestHero == 0 && c.Name == null));
});

// ------------------------------------------------------------ RG2 the restored boss decks and the lifts
Guard("RG2", () =>
{
    var d = Load();
    // Research section 2 differences 1-5: the 16 extended decks, the 7 substituted ones and Infinite Toki; Face Collector keeps
    // the mirror deck (no entry).
    string[] restored =
    {
        "gila_20_mangy_wolf", "gila_21_rottooth", "gila_22_willie", "gila_23_grubb", "gila_26_gnomenapper", "gila_27_experiment_3c",
        "gila_29_sazzmi", "gila_31_gnarlroot", "gila_32_niira", "gila_35_chupacabran", "gila_36_griselda", "gila_37_wharrgarbl",
        "gila_38_cozzlewurt", "gila_43_damph", "gila_44_sezavo", "gila_45_sthara", "gila_47_shudderwock", "gila_48_infinite_toki",
        "gila_50_whisperer", "gila_58_grum", "gila_60_shivers", "gila_63_sephira", "gila_65_gobbles", "gila_66_mute",
    };
    Check("RG2.1 bossDecks restores exactly the 24 extended and substituted Monster Hunt decks; Face Collector keeps its mirror deck",
        d.BossDecks.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(restored) && !d.BossDecks.ContainsKey("gila_56_face_collector"),
        string.Join(",", d.BossDecks.Keys));
    var lifted = new HashSet<string>(d.AdmissionLifts.Where(l => l.Scope == "boss").Select(l => l.Id));
    foreach (var pair in d.BossDecks.OrderBy(p => p.Key, StringComparer.Ordinal))
    {
        var problems = new List<string>();
        if (string.IsNullOrEmpty(pair.Value.Source) || !d.Sources.TryGetValue(pair.Value.Source, out string src) || !src.StartsWith("https://hearthstone.wiki.gg/wiki/", StringComparison.Ordinal))
            problems.Add("source " + pair.Value.Source);
        foreach (var id in pair.Value.Cards.Distinct())
        {
            SabberStoneCore.Model.Card card = null;
            try { card = SabberStoneCore.Model.Cards.FromId(id); } catch (Exception) { }
            if (card == null) { problems.Add(id + " unknown"); continue; }
            if (!card.Implemented) problems.Add(id + " not implemented");
            var verdict = DungeonRunAdmission.Classify(card, id, AdmitScope.Boss, null, true);
            if (!verdict.Admitted && !lifted.Contains(id)) problems.Add(id + " not admitted for a boss (" + verdict.Reason + ")");
        }
        problems.AddRange(SabberStoneCore.Actions.FabledRules.DeckErrors(pair.Value.Cards));
        int n = pair.Value.Cards.Count;
        if (n < 10 || n > 60) problems.Add(n + " cards");
        Check("RG2.2 " + pair.Key + ": " + n + " cards, wiki-sourced, every card known, implemented, admitted for a boss or lifted, deck-legal", problems.Count == 0, string.Join("; ", problems));
    }
    using var json = System.Text.Json.JsonDocument.Parse(gilJson);
    var raw = json.RootElement;
    int Size(string id) => d.BossDecks[id].Cards.Count;
    int Copies(string id, string card) => d.BossDecks[id].Cards.Count(c => c == card);
    var twenty = restored.Where(id => !new[] { "gila_20_mangy_wolf", "gila_21_rottooth", "gila_65_gobbles", "gila_26_gnomenapper", "gila_27_experiment_3c",
        "gila_47_shudderwock", "gila_48_infinite_toki", "gila_50_whisperer", "gila_58_grum", "gila_60_shivers", "gila_63_sephira" }.Contains(id)).ToList();
    Check("RG2.3 the wiki's sizes (owner Q3): Mangy Wolf and Rottooth 10, Gobbles 12, 13 bosses 20 (Chupacabran with 2 Vampiric Fangs), Gnomenapper 32, Shudderwock 31, Experiment 3C 45 with Deathwing, the other five 30",
        Size("gila_20_mangy_wolf") == 10 && Size("gila_21_rottooth") == 10 && Size("gila_65_gobbles") == 12 && twenty.Count == 13 && twenty.All(id => Size(id) == 20)
            && Copies("gila_35_chupacabran", "GILA_BOSS_35t") == 2 && Size("gila_26_gnomenapper") == 32 && Size("gila_47_shudderwock") == 31
            && Size("gila_27_experiment_3c") == 45 && Copies("gila_27_experiment_3c", "NEW1_030") == 1
            && new[] { "gila_48_infinite_toki", "gila_50_whisperer", "gila_58_grum", "gila_60_shivers", "gila_63_sephira" }.All(id => Size(id) == 30)
            && restored.Where(id => Size(id) != 30).All(id => raw.GetProperty("bossDecks").GetProperty(id).TryGetProperty("sizeSource", out var q) && q.GetString() == "owner-q3")
            && d.Sources["owner-q3"].StartsWith("owner 2026-12-05 Q3: boss decks exactly as the wiki lists them", StringComparison.Ordinal),
        string.Join(",", restored.Select(id => id.Substring(8) + "=" + Size(id))));
    Check("RG2.4 the restored originals: Grubb's and Grum's ogres, Power of the Wild, Wrath, Gnomish Experimenter, Fel Reaver, Wee Spellstopper, Thermaplugg, Tortollan Primalist",
        new[] { "GVG_088", "GVG_065", "GVG_112", "AT_088" }.All(c => Copies("gila_23_grubb", c) >= 1) && Copies("gila_58_grum", "GVG_065") == 2
            && Copies("gila_31_gnarlroot", "EX1_160") >= 1 && Copies("gila_32_niira", "EX1_160") >= 1 && Copies("gila_38_cozzlewurt", "EX1_154") == 2
            && Copies("gila_38_cozzlewurt", "GVG_092") == 1 && Copies("gila_50_whisperer", "EX1_154") == 1 && Copies("gila_63_sephira", "EX1_154") == 2
            && Copies("gila_63_sephira", "EX1_160") == 2 && Copies("gila_60_shivers", "GVG_016") == 2 && Copies("gila_26_gnomenapper", "GVG_122") >= 1
            && Copies("gila_26_gnomenapper", "GVG_116") == 1 && Copies("gila_47_shudderwock", "UNG_088") == 1);
    Check("RG2.5 Infinite Toki's deck holds Alternate Timeline and Enhance-a-matic, both lifted for a boss (owner 2026-12-04: build the previously rejected encounters); no other lift",
        Copies("gila_48_infinite_toki", "GILA_BOSS_48t") == 1 && Copies("gila_48_infinite_toki", "GILA_903") == 1
            && d.AdmissionLifts.Select(l => l.Scope + ":" + l.Id).OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(new[] { "boss:GILA_903", "boss:GILA_BOSS_48t" })
            && d.AdmissionLifts.All(l => d.Sources[l.Source].StartsWith("owner 2026-12-04: build the previously rejected encounters", StringComparison.Ordinal)));
    // Grubb's plan: the restored deck, and no Chuck from the row's start (its combined-mode bossDeckAdd).
    var run = new RetailRun(d, new DungeonRun(shared));
    var s = run.NewRun("WARRIOR", 7);
    s.Bosses[0] = "gila_23_grubb";
    var plan = run.BuildPlan(s);
    Check("RG2.6 Grubb's plan: his wiki deck of 20 and no GILA_BOSS_23t anywhere (deck or start); the combined row still adds it",
        plan.BossDeck.Count == 20 && plan.BossDeck.All(c => c.Id != "GILA_BOSS_23t") && (plan.Start == null || plan.Start.BossDeckAdd.Count == 0)
            && shared.Boss("gila_23_grubb").Start.BossDeckAdd.SequenceEqual(new[] { "GILA_BOSS_23t" }),
        "deck " + plan.BossDeck.Count + ", start adds " + (plan.Start?.BossDeckAdd.Count ?? -1));
    s.Bosses[0] = "gila_56_face_collector";
    var mirror = run.BuildPlan(s);
    Check("RG2.7 an encounter with no bossDecks entry keeps its row's deck (Face Collector: the mirror of the run deck)",
        mirror.BossDeck.Select(c => c.Id).OrderBy(x => x).SequenceEqual(s.Deck.OrderBy(x => x)) || mirror.BossDeck.Select(c => c.Id).SequenceEqual(shared.BossDecks[shared.Boss("gila_56_face_collector").Deck]),
        mirror.BossDeck.Count + " cards");
    // The validator's own checks of a boss deck: a card neither admitted nor lifted, and a deck under 10.
    var bad = Load();
    bad.AdmissionLifts.Clear();
    var e1 = RetailAdventureValidator.Validate(bad, shared, _ => true);
    Check("RG2.8 without the lifts the validator names GILA_BOSS_48t and GILA_903 in Infinite Toki's deck as not admitted",
        e1.Count(e => e.Contains("gila_48_infinite_toki") && e.Contains("not admitted")) == 2, string.Join(" | ", e1.Take(6)));
    var bad2 = Load();
    bad2.BossDecks["gila_20_mangy_wolf"].Cards.RemoveAt(0);
    var e2 = RetailAdventureValidator.Validate(bad2, shared, _ => true);
    Check("RG2.9 a nine-card boss deck gives an error naming its size", e2.Any(e => e.Contains("gila_20_mangy_wolf") && e.Contains("9 cards")), string.Join(" | ", e2.Take(6)));
    string Sha(string rel)
    {
        using var h = System.Security.Cryptography.SHA256.Create();
        return string.Concat(h.ComputeHash(File.ReadAllBytes(Path.Combine(VerifyPaths.Data, rel))).Select(b => b.ToString("x2")));
    }
    // encounters-v1.json: the branch base's bytes with Tierra's row holding Dark Iron Bouncer (BRMA01_3, scripted for the retail Heist; combined-mode move, plan 2026-12-06 Task 14).
    Check("RG2.10 encounters-v1.json, buckets.json and loot-v1.json keep their SHA-256 from the branch base (encounters-v1.json: but for Tierra's Dark Iron Bouncer)",
        Sha("dungeon-run/encounters-v1.json") == "8d1510c16d249dd146c27bdfa38115954d04b1988d47089620b0bd51fbefa1c1"
            && Sha("dungeon-run/reference/buckets.json") == "b3015218a0ea9193af0d9b8b959bd68bd7b4bbeb7a4a750205b985424dd088c6"
            && Sha("retail-adventures/loot-v1.json") == "9b15b16b634b90130759d19b10f176bf736f4def47a99a6e8105c72c634cd32a");
});

// ------------------------------------------------------------ RG3 run-level restarts
Guard("RG3", () =>
{
    var d = Load();
    const string rewind = RunMatchEnds.Rewind, timeline = RunMatchEnds.AlternateTimeline, toki = "gila_48_infinite_toki";
    Check("RG3.20 restarts: Alternate Timeline once per fight (owner 2026-12-05 O1), the card sourced to the wiki's Infinite Toki page; no provisional entry",
        d.Restarts != null && d.Restarts.AlternateTimelinePerFight == 1 && d.Restarts.Source == "owner-o1"
            && d.Sources["owner-o1"].StartsWith("owner 2026-12-05 O1: ", StringComparison.Ordinal)
            && d.SourceRefs.Any(r => r.Key == "restarts.cardSource" && r.Value == "w-infinite-toki")
            && d.Sources["w-infinite-toki"] == "https://hearthstone.wiki.gg/wiki/Infinite_Toki"
            && d.Provisional.All(p => !p.Path.StartsWith("restarts", StringComparison.Ordinal)));
    var run = new RetailRun(d, new DungeonRun(shared));
    RunMatchEnd End(string source, int damage) => new RunMatchEnd(60, 0, 0, damage, new[] { "GILA_900h" }, false, restartSource: source, turns: 12);
    var s = run.NewRun("MAGE", 11);
    s.Bosses[0] = toki;
    s.Passives.Add(rewind);
    int seed0 = RetailRun.MatchSeed(s);
    var plan = run.BuildPlan(s);
    var plain = run.NewRun("MAGE", 11);
    Check("RG3.21 a fight against Infinite Toki while holding Rewind lists both restarts; a fight with neither lists none; the first seed is the round's own",
        plan.Restarts.SequenceEqual(new[] { rewind, timeline }) && run.BuildPlan(plain).Restarts.Count == 0 && plan.PlayerCarriedDamage == 0
            && seed0 == (StableSeed.Derive(11, RetailRun.MatchStream, 1) & int.MaxValue),
        string.Join(",", plan.Restarts) + " / " + string.Join(",", run.BuildPlan(plain).Restarts));
    run.BeginMatch(s);
    var notes = run.RecordOutcome(s, DungeonRunOutcome.Tie, null, End(timeline, 7));
    var p2 = run.BuildPlan(s);
    int seed1 = RetailRun.MatchSeed(s);
    Check("RG3.22 Alternate Timeline restages the round: pre-match, the same boss, index 1, 7 damage carried (the Health kept), a new seed, its one use spent",
        notes.Count == 0 && s.Phase == RetailPhase.PreMatch && s.Wins == 0 && s.LostTo == null && s.RestartIndex == 1 && s.RestartSources == timeline
            && s.CarriedDamage == 7 && p2.PlayerCarriedDamage == 7 && p2.PlayerHeroHealth == plan.PlayerHeroHealth && seed1 != seed0
            && p2.Restarts.SequenceEqual(new[] { rewind }) && s.Passives.Contains(rewind),
        string.Join(",", p2.Restarts) + " carried " + s.CarriedDamage);
    run.BeginMatch(s);
    run.RecordOutcome(s, DungeonRunOutcome.Loss, null, End(rewind, 10));
    var p3 = run.BuildPlan(s);
    Check("RG3.23 Rewind then: Rewind leaves the passives, nothing carried (the fight's start), index 2, another seed, no restart left",
        s.Phase == RetailPhase.PreMatch && !s.Passives.Contains(rewind) && s.CarriedDamage == 0 && p3.PlayerCarriedDamage == 0
            && s.RestartIndex == 2 && s.RestartSources == timeline + "," + rewind && RetailRun.MatchSeed(s) != seed1 && RetailRun.MatchSeed(s) != seed0
            && p3.Restarts.Count == 0 && !p3.PlayerTreasures.Contains(rewind));
    run.BeginMatch(s);
    var refused = run.RecordOutcome(s, DungeonRunOutcome.Tie, null, End(timeline, 3));
    Check("RG3.24 a restart the fight could not use (a second Alternate Timeline) is a loss with a note, and the restart state ends",
        s.Phase == RetailPhase.Lost && s.LostTo == toki && refused.Count == 1 && refused[0].StartsWith("restart refused (" + timeline + ")")
            && s.RestartIndex == 0 && s.RestartSources == null && s.CarriedDamage == 0, string.Join(" | ", refused));
    var w = run.NewRun("MAGE", 11);
    w.Bosses[0] = toki;
    run.BeginMatch(w);
    run.RecordOutcome(w, DungeonRunOutcome.Loss, null, End(timeline, 4));
    run.BeginMatch(w);
    run.RecordOutcome(w, DungeonRunOutcome.Fault, null);
    bool faultKeeps = w.RestartIndex == 1 && w.CarriedDamage == 4 && w.Phase == RetailPhase.PreMatch;
    run.BeginMatch(w);
    run.RecordOutcome(w, DungeonRunOutcome.Win, null);
    Check("RG3.25 a fault restages with the restart kept; a win ends it (the next round starts with none); a concession is never a restart",
        faultKeeps && w.Wins == 1 && w.RestartIndex == 0 && w.RestartSources == null && w.CarriedDamage == 0
            && RetailRun.MatchSeed(w) == (StableSeed.Derive(11, RetailRun.MatchStream, 2) & int.MaxValue)
            && Concedes(run), "fault kept " + faultKeeps + ", wins " + w.Wins + ", index " + w.RestartIndex);
    bool Concedes(RetailRun r)
    {
        var c = r.NewRun("MAGE", 11);
        c.Bosses[0] = toki;
        r.BeginMatch(c);
        r.RecordOutcome(c, DungeonRunOutcome.Concede, null, End(timeline, 2));
        return c.Phase == RetailPhase.Lost && c.RestartIndex == 0;
    }
    // A run saved mid-restart reads back field-equal; a run with no restart writes none of the three attributes (a LOOT save's bytes).
    var mid = run.NewRun("MAGE", 11);
    mid.Bosses[0] = toki;
    run.BeginMatch(mid);
    run.RecordOutcome(mid, DungeonRunOutcome.Tie, null, End(timeline, 6));
    var save = new RetailAdventureSave();
    save.For("GIL", 5).Run = mid;
    string text = RetailAdventureStore.Text(save);
    var serializer = new System.Xml.Serialization.XmlSerializer(typeof(RetailAdventureSave));
    var back = (RetailAdventureSave)serializer.Deserialize(new StringReader(text));
    var b = back.For("GIL", 5).Run;
    Check("RG3.26 a save mid-restart round-trips (index, sources, carried damage); a LOOT run's saved XML has none of the new attributes",
        b != null && b.RestartIndex == 1 && b.RestartSources == timeline && b.CarriedDamage == 6 && RetailAdventureStore.Text(back) == text
            && LootXml().All(x => !x.Contains("RestartIndex") && !x.Contains("RestartSources") && !x.Contains("CarriedDamage")),
        text.Length + " chars");
    IEnumerable<string> LootXml()
    {
        var loot = RetailAdventureData.Parse(lootJson, bucketsJson);
        var lr = new RetailRun(loot, new DungeonRun(shared));
        var ls = lr.NewRun("PRIEST", 9);
        lr.BeginMatch(ls);
        var ss = new RetailAdventureSave();
        ss.For("LOOT", 5).Run = ls;
        yield return RetailAdventureStore.Text(ss);
        lr.RecordOutcome(ls, DungeonRunOutcome.Win, null);
        yield return RetailAdventureStore.Text(ss);
    }
});

// ------------------------------------------------------------ RG3.1-RG3.19 the run rules (Task 7)
Guard("RG3 rules", () =>
{
    var d = Load();
    var run = new RetailRun(d, new DungeonRun(shared));
    var nemeses = new HashSet<string>(nemesis.Values);
    void Win(RetailRunState s) { run.BeginMatch(s); run.RecordOutcome(s, DungeonRunOutcome.Win, null); }
    void TakeFirst(RetailRunState s)
    {
        if (s.Phase != RetailPhase.Picks) return;
        if (s.PendingTreasure != null) run.PickTreasure(s, 0);
        if (s.PendingLoot.Count > 0) run.PickLoot(s, 0);
    }
    var startBad = hunters.Where(c => { var s = run.NewRun(c, 1); var row = d.FindClass(c);
        return !(s.Deck.SequenceEqual(row.Starter) && s.Hero == row.Hero && s.Power == row.Power && s.Phase == RetailPhase.PreMatch && s.Wins == 0); }).ToList();
    Check("RG3.1 NewRun per hunter: the ten-card starter in order, the hunter's hero and power, pre-match", startBad.Count == 0, string.Join(",", startBad));
    var drawBad = new List<string>();
    var finals = hunters.ToDictionary(c => c, c => new HashSet<string>());
    foreach (var c in hunters)
        for (int seed = 1; seed <= 200; seed++)
        {
            var s = run.NewRun(c, seed);
            if (s.Bosses.Count != 8 || s.Bosses.Select(run.BossOf).Distinct().Count() != 8
                || s.Bosses.Select((b, i) => RetailRun.PoolFor(d.Rounds[i], c).Contains(b)).Any(ok => !ok))
                drawBad.Add(c + "/" + seed + " " + string.Join(",", s.Bosses));
            if (s.Bosses.Any(b => nemeses.Contains(b) && b != nemesis[c])) drawBad.Add(c + "/" + seed + " another hunter's nemesis");
            finals[c].Add(s.Bosses[7]);
        }
    Check("RG3.2 4 hunters x 200 seeds: 8 distinct bosses, each from its round's pool (class pools included), never another hunter's nemesis",
        drawBad.Count == 0, string.Join("; ", drawBad.Take(3)));
    Check("RG3.3 round 8 is drawn from the hunter's nemesis plus the five shared bosses, and each of the six appears for some seed in 1-200 (uniform draw)",
        hunters.All(c => finals[c].SetEquals(sharedFinal.Append(nemesis[c]))),
        string.Join(" ", hunters.Select(c => c + ":" + finals[c].Count)));
    var hp = run.NewRun("ROGUE", 3);
    var curve = new List<int>();
    for (int w = 0; w <= 7; w++) { hp.Wins = w; curve.Add(run.HeroHealth(hp)); }
    Check("RG3.4 hero Health 10, 15, ..., 45 for Wins 0..7", curve.SequenceEqual(new[] { 10, 15, 20, 25, 30, 35, 40, 45 }), string.Join(",", curve));
    var nemesisHealth = hunters.Select(c => { var s = run.NewRun(c, 4); s.Wins = 7; s.Bosses[7] = nemesis[c]; return run.BossHealth(s); }).ToList();
    var early = run.NewRun("ROGUE", 4);
    Check("RG3.5 boss Health is printed in every round: the nemeses 75/60/50/60 in round 8, round 1's boss its own card's",
        nemesisHealth.SequenceEqual(new[] { 75, 60, 50, 60 }) && run.BossHealth(early) == printed[early.Bosses[0]], string.Join(",", nemesisHealth));
    var mana = new List<int>();
    var m = run.NewRun("MAGE", 5);
    for (int w = 0; w <= 7; w++) { m.Wins = w; mana.Add(run.BossManaBonus(m)); }
    Check("RG3.6 BossManaBonus is 2 only in round 8 (owner Q10)", mana.SequenceEqual(new[] { 0, 0, 0, 0, 0, 0, 0, 2 }), string.Join(",", mana));
    // Hunter-only offers: every offer of every pick, 4 hunters x 50 seeds, taking a different offer each time.
    var foreign = new List<string>();
    int seen = 0;
    foreach (var c in hunters)
    {
        var titles = new HashSet<string>(d.BucketsOf(c).Select(b => b.Title));
        for (int seed = 1; seed <= 50; seed++)
        {
            var s = run.NewRun(c, seed);
            int k = 0;
            while (s.Active)
            {
                if (s.Phase == RetailPhase.Picks)
                {
                    foreach (var id in s.PendingTreasure?.Offered ?? new List<string>())
                    {
                        seen++;
                        var e = d.FindTreasureEntry(id);
                        if (e == null || e.Classes.Count > 0 && !e.Classes.Contains(c)) foreign.Add(c + "/" + seed + " " + id);
                    }
                    foreach (var b in s.PendingLoot)
                        if (!b.IsDrop && !titles.Contains(b.Title)) foreign.Add(c + "/" + seed + " crate " + b.Title);
                    if (s.PendingTreasure != null) run.PickTreasure(s, k % s.PendingTreasure.Offered.Count);
                    if (s.PendingLoot.Count > 0) run.PickLoot(s, k % s.PendingLoot.Count);
                    k++;
                    continue;
                }
                Win(s);
            }
        }
    }
    Check("RG3.7 4 hunters x 50 seeds, every pick: treasures and passives are general or the hunter's own, crates the hunter's own (a Tess run never sees Darius, Shaw or Toki)",
        foreign.Count == 0 && seen > 0, seen + " treasure options; " + string.Join("; ", foreign.Take(4)));
    // Boss drops (owner Q4, Open O2 reading): after a win over Sazzmi in round 3, loot offer 3 is her card.
    var dr = run.NewRun("ROGUE", 12);
    dr.Bosses[2] = "gila_29_sazzmi";
    if (dr.Bosses.Take(2).Contains("gila_29_sazzmi")) dr.Bosses[dr.Bosses.IndexOf("gila_29_sazzmi")] = "gila_20_mangy_wolf";
    Win(dr); TakeFirst(dr); Win(dr); TakeFirst(dr); Win(dr);
    Check("RG3.8 a win over Sazzmi in round 3: loot offers 1-2 are crates, offer 3 is [GILA_BOSS_29t] with no title (a drop)",
        dr.Phase == RetailPhase.Picks && dr.PendingLoot.Count == 3 && dr.PendingLoot[2].IsDrop && dr.PendingLoot[2].Cards.SequenceEqual(new[] { "GILA_BOSS_29t" })
            && !dr.PendingLoot[0].IsDrop && !dr.PendingLoot[1].IsDrop,
        string.Join(" | ", dr.PendingLoot.Select(b => (b.Title ?? "drop") + ":" + string.Join(",", b.Cards))));
    var stored = new RetailAdventureSave();
    stored.For("GIL", 5).Run = dr;
    string text = RetailAdventureStore.Text(stored);
    var back = ((RetailAdventureSave)new System.Xml.Serialization.XmlSerializer(typeof(RetailAdventureSave)).Deserialize(new StringReader(text))).For("GIL", 5).Run;
    Check("RG3.9 a restart before the pick (the save read back) shows the same offers, the drop still a drop",
        back.PendingLoot.Count == 3 && back.PendingLoot.Select(b => b.Title + ":" + string.Join(",", b.Cards)).SequenceEqual(dr.PendingLoot.Select(b => b.Title + ":" + string.Join(",", b.Cards)))
            && back.PendingLoot[2].IsDrop && back.PendingTreasure.Offered.SequenceEqual(dr.PendingTreasure.Offered));
    run.PickTreasure(dr, 0);
    int before = dr.Deck.Count(x => x == "GILA_BOSS_29t");
    run.PickLoot(dr, 2);
    Check("RG3.10 picking the drop adds GILA_BOSS_29t to the deck once", before == 0 && dr.Deck.Count(x => x == "GILA_BOSS_29t") == 1 && dr.Phase == RetailPhase.PreMatch);
    var held = run.NewRun("ROGUE", 12);
    held.Bosses[0] = "gila_29_sazzmi";
    if (held.Bosses.Skip(1).Contains("gila_29_sazzmi")) held.Bosses[held.Bosses.LastIndexOf("gila_29_sazzmi")] = "gila_20_mangy_wolf";
    held.Deck.Add("GILA_BOSS_29t");
    Win(held);
    Check("RG3.11 a run that already holds the drop card is offered three crates instead", held.PendingLoot.Count == 3 && held.PendingLoot.All(b => !b.IsDrop));
    var last = run.NewRun("WARRIOR", 13);
    last.Bosses[7] = "gila_57_raeth";
    for (int r = 0; r < 7; r++) { if (last.Bosses[r] == "gila_57_raeth") last.Bosses[r] = "gila_20_mangy_wolf"; }
    for (int r = 0; r < 8; r++) { Win(last); TakeFirst(last); }
    Check("RG3.12 a round-8 boss with a drop (Raeth) opens nothing: the run is won with no offer",
        last.Phase == RetailPhase.Won && last.PendingLoot.Count == 0 && last.PendingTreasure == null && !last.Deck.Contains("GILA_BOSS_57t"));
    RetailPhase EndOf(DungeonRunOutcome o) { var s = run.NewRun("HUNTER", 14); run.BeginMatch(s); run.RecordOutcome(s, o, null); return s.Phase; }
    var tieRun = run.NewRun("HUNTER", 14); run.BeginMatch(tieRun); run.RecordOutcome(tieRun, DungeonRunOutcome.Tie, null);
    Check("RG3.13 a tie, a loss and a concession end the run (owner Q10: a tie is a loss), LostTo the round's boss",
        EndOf(DungeonRunOutcome.Tie) == RetailPhase.Lost && EndOf(DungeonRunOutcome.Loss) == RetailPhase.Lost && EndOf(DungeonRunOutcome.Concede) == RetailPhase.Lost
            && tieRun.LostTo == tieRun.Bosses[0]);
    var rec = new RetailAdventureSave().For("GIL", 5);
    rec.Run = run.NewRun("MAGE", 15);
    var grants = new List<RetailGrant>();
    for (int r = 0; r < 8; r++)
    {
        run.BeginMatch(rec.Run);
        var f = RetailProgressRules.RecordFight(run, rec, DungeonRunOutcome.Win, null, null, null);
        grants.AddRange(f.Grants);
        TakeFirst(rec.Run);
    }
    Check("RG3.14 a won run gives one crown for its hunter, RunWins 1 and 8 boss wins; no card back (that is the Final Challenge's)",
        rec.Run.Phase == RetailPhase.Won && rec.Progress.Crowns.SequenceEqual(new[] { "MAGE" }) && rec.Progress.RunWinsOf("MAGE") == 1
            && rec.Progress.BossWinsOf("MAGE") == 8 && grants.Count == 0 && !rec.Progress.CardBackGranted);
    var lost = new RetailAdventureSave().For("GIL", 5);
    lost.Run = run.NewRun("ROGUE", 16);
    run.BeginMatch(lost.Run);
    RetailProgressRules.RecordFight(run, lost, DungeonRunOutcome.Loss, null, null, null);
    Check("RG3.15 a lost run gives no crown and no run win", lost.Progress.Crowns.Count == 0 && lost.Progress.RunWins.Count == 0);
    var planBad = new List<string>();
    foreach (var c in hunters)
    {
        var s = run.NewRun(c, 17);
        var row = d.FindClass(c);
        var p = run.BuildPlan(s);
        var boss = shared.Boss(s.Bosses[0]);
        if (p.PlayerHero.Id != row.Hero) planBad.Add(c + " hero " + p.PlayerHero.Id);
        if (p.PlayerHeroPowerId != row.Power) planBad.Add(c + " power " + p.PlayerHeroPowerId);
        if (p.PlayerHeroHealth != 10) planBad.Add(c + " Health " + p.PlayerHeroHealth);
        if (!p.PlayerDeck.Select(x => x.Id).SequenceEqual(row.Starter)) planBad.Add(c + " deck");
        if (p.PlayerTreasures.Count != 0) planBad.Add(c + " treasures");
        if (p.BossHero.Id != boss.HeroCard || p.BossHealth != printed[boss.Id] || p.BossStartManaBonus != 0) planBad.Add(c + " boss " + p.BossHero.Id + "/" + p.BossHealth);
        if (!p.BossDeck.Select(x => x.Id).OrderBy(x => x).SequenceEqual(run.BossDeckOf(boss).OrderBy(x => x))) planBad.Add(c + " boss deck");
        if (!p.NoCoin) planBad.Add(c + " coin");
    }
    Check("RG3.16 the round-1 plan per hunter: the hunter's hero and power, Health 10, the starter, no treasures; the boss's card, printed Health, deck, no extra Mana; no Coin",
        planBad.Count == 0, string.Join("; ", planBad));
    var r8 = run.NewRun("WARRIOR", 18);
    r8.Wins = 7;
    var p8 = run.BuildPlan(r8);
    Check("RG3.17 the round-8 plan: Health 45, the boss 2 extra Mana", p8.PlayerHeroHealth == 45 && p8.BossStartManaBonus == 2);
    // Darius starts with one Cannon (owner 2026-12-05 Q8 revised; the combined mode keeps two), in the middle: it carries no
    // edge mark, so a minion played left of it stays there, and Grizzled Reinforcement's (GILA_610) Cannon still takes an edge.
    var ds = run.NewRun("WARRIOR", 19);
    var dp = run.BuildPlan(ds);
    var cfg = new SabberStoneCore.Config.GameConfig { RandomSeed = RetailRun.MatchSeed(ds), Shuffle = true, SkipMulligan = false, History = false, Logging = false,
        FormatType = SabberStoneCore.Enums.FormatType.FT_WILD };
    DungeonRunSetup.Configure(cfg, dp);
    var g = new SabberStoneCore.Model.Game(cfg);
    g.StartGame();
    DungeonRunSetup.ApplyAfterStart(g, dp);
    g.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Mulligan(g.Player1, new List<int>()));
    g.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Mulligan(g.Player2, new List<int>()));
    g.MainBegin();
    var board = g.Player1.BoardZone.Select(x => x.Card.Id).ToList();
    var startCannons = hunters.Select(h => h + "=" + run.BuildPlan(run.NewRun(h, 21)).PlayerStartCannons).ToList();
    bool unmarked = g.Player1.BoardZone.Count == 1 && g.Player1.BoardZone[0][Cannons.EdgeTag] == 0;
    var grizzled = SabberStoneCore.Model.Entities.Entity.FromCard(g.Player1, SabberStoneCore.Model.Cards.FromId("GILA_610"));
    SabberStoneCore.Actions.Generic.AddHandPhase.Invoke(g.Player1, grizzled);
    g.Player1.BaseMana = 10; g.Player1.UsedMana = 0;
    g.Process(SabberStoneCore.Tasks.PlayerTasks.PlayCardTask.Any(g.Player1, grizzled, null, 0));
    var after = g.Player1.BoardZone.Select(x => x.Card.Id + ":" + x[Cannons.EdgeTag]).ToList();
    Check("RG3.18 a Darius game starts with one Cannon (GILA_601) in the middle, with no edge mark (owner Q8 revised, \"the cannon starts in the middle\"; data startCannons 1, plan PlayerStartCannons 1, other hunters 0), and his power Fire!; GILA_610 played left of it stays left of it and its Cannon takes the left edge",
        board.Count == 1 && board[0] == "GILA_601" && unmarked
            && after.SequenceEqual(new[] { "GILA_601:" + Cannons.Left, "GILA_610:0", "GILA_601:0" })
            && d.FindClass("WARRIOR").StartCannons == 1 && dp.PlayerStartCannons == 1
            && startCannons.SequenceEqual(new[] { "ROGUE=0", "WARRIOR=1", "HUNTER=0", "MAGE=0" })
            && g.Player1.Hero.HeroPower.Card.Id == "GILA_600p", string.Join(",", board) + "; " + string.Join(",", after) + "; " + string.Join(",", startCannons));
    var toki = run.NewRun("MAGE", 20);
    var tp = run.BuildPlan(toki);
    Check("RG3.19 a Toki plan: hero GILA_900h with Temporal Loop GILA_900p (no upgrade)",
        tp.PlayerHero.Id == "GILA_900h" && tp.PlayerHeroPowerId == "GILA_900p");
});

// ------------------------------------------------------------ RG4 shared run behaviour (I1, M5, M7)
Guard("RG4", () =>
{
    var d = Load();
    var run = new RetailRun(d, new DungeonRun(shared));
    var lootRun = new RetailRun(RetailAdventureData.Parse(lootJson, bucketsJson), new DungeonRun(shared));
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
    var plan = run.BuildPlan(run.NewRun("HUNTER", 21));
    Check("RG4.1 a GIL plan has NoCoin; so has a LOOT plan (I1 holds for every retail run: one implementation)",
        plan.NoCoin && lootRun.BuildPlan(lootRun.NewRun("MAGE", 21)).NoCoin);
    var g1 = Started(plan);
    Check("RG4.2 a GIL game with NoCoin: the player first with 3 cards, no Coin in any hand or deck, the boss's 4 cards all its own",
        g1.FirstPlayer == g1.Player1 && g1.Player1.HandZone.Count == 3 && !HasCoin(g1.Player1) && !HasCoin(g1.Player2) && g1.Player2.HandZone.Count == 4,
        "boss hand " + string.Join(",", g1.Player2.HandZone.Select(x => x.Card.Id)));
    plan.NoCoin = false;
    var g0 = Started(plan);
    Check("RG4.3 the same plan with NoCoin off deals the boss The Coin (today's opening for every other game)",
        g0.Player2.HandZone.Count(x => x.Card.Id == "GAME_005") == 1 && !HasCoin(g0.Player1));

    // M5: a stored run that no longer builds is deleted; nothing is counted; the other records stay.
    var save = new RetailAdventureSave();
    var bad = run.NewRun("ROGUE", 22);
    bad.Bosses[2] = "gila_99_none";
    var badRec = save.For("GIL", 5);
    badRec.Run = bad;
    RetailProgressRules.RecordBossWin(badRec.Progress, "WARRIOR");
    var lootState = lootRun.NewRun("PRIEST", 23);
    var lootRec = save.For("LOOT", 5);
    lootRec.Run = lootState;
    string lootBefore = RetailAdventureStore.Text(new RetailAdventureSave { Adventures = { lootRec } });
    string why = run.Unplayable(bad);
    var dropped = RetailRun.DropUnplayable(save, a => a == "GIL" ? run : a == "LOOT" ? lootRun : null);
    Check("RG4.4 a GIL run naming gila_99_none gives a reason naming it and is deleted (one line)",
        why != null && why.Contains("gila_99_none") && dropped.Count == 1 && dropped[0].StartsWith("GIL mode 5", StringComparison.Ordinal)
            && dropped[0].Contains("gila_99_none") && badRec.Run == null, why + " | " + string.Join(" | ", dropped));
    Check("RG4.5 no loss, crown or count is recorded for it (the record keeps its one boss win, no run win, no crown)",
        badRec.Progress.BossWinsOf("WARRIOR") == 1 && badRec.Progress.BossWins.Count == 1 && badRec.Progress.RunWins.Count == 0 && badRec.Progress.Crowns.Count == 0);
    Check("RG4.6 the LOOT record in the same save is untouched",
        lootRec.Run == lootState && RetailAdventureStore.Text(new RetailAdventureSave { Adventures = { lootRec } }) == lootBefore);
    var gilEnc = shared.Bosses.Where(b => b.IsEncounter && b.Provenance == "GIL").ToList();
    string Base(string hero) { var m = System.Text.RegularExpressions.Regex.Match(hero ?? "", "^(GILA_BOSS_\\d+)"); return m.Success ? m.Groups[1].Value : hero; }
    Check("RG4.7 no two GIL encounters share a boss (BossOf and their hero cards' base ids all differ): M7 needs no GIL data",
        gilEnc.Count == 47 && gilEnc.Select(b => run.BossOf(b.Id)).Distinct().Count() == 47 && gilEnc.Select(b => Base(b.HeroCard)).Distinct().Count() == 47,
        string.Join(",", gilEnc.GroupBy(b => Base(b.HeroCard)).Where(gp => gp.Count() > 1).Select(gp => gp.Key)));
    // No false deletion: healthy runs of every hunter walked through eight wins (offers taken in turn) build at every step.
    var falseDrops = new List<string>();
    foreach (var cls in hunters)
        for (long seed = 1; seed <= 2; seed++)
        {
            var w = run.NewRun(cls, seed);
            int k = 0;
            while (w.Active)
            {
                string reason = run.Unplayable(w);
                if (reason != null) { falseDrops.Add(cls + "/" + seed + " " + w.Phase + " wins " + w.Wins + ": " + reason); break; }
                if (w.Phase == RetailPhase.Picks)
                {
                    if (w.PendingTreasure != null) run.PickTreasure(w, k % w.PendingTreasure.Offered.Count);
                    if (w.PendingLoot.Count > 0) run.PickLoot(w, k % w.PendingLoot.Count);
                    k++;
                    continue;
                }
                run.BeginMatch(w);
                run.RecordOutcome(w, DungeonRunOutcome.Win, null);
            }
        }
    Check("RG4.8 no false deletion: 4 hunters x 2 seeds walked through eight wins, Unplayable is null at every step", falseDrops.Count == 0,
        string.Join("; ", falseDrops.Take(4)));
});

// ------------------------------------------------------------ RG5 the Final Challenge (Task 8)
Guard("RG5", () =>
{
    var d = Load();
    var run = new RetailRun(d, new DungeonRun(shared));
    var fc = new RetailFinalChallenge(run);
    RetailProgress Won(params string[] classes)
    {
        var p = new RetailProgress();
        foreach (var c in classes)
        {
            var w = run.NewRun(c, 30);
            w.Phase = RetailPhase.Won;
            w.Wins = 8;
            RetailProgressRules.RecordRunEnd(d, p, w);
        }
        return p;
    }
    var three = Won("ROGUE", "WARRIOR", "HUNTER");
    var four = Won("ROGUE", "WARRIOR", "HUNTER", "MAGE");
    var text3 = RetailAdventureStore.Text(new RetailAdventureSave { Adventures = { new RetailAdventureRecord { Adventure = "GIL", Mode = 5, Progress = three } } });
    bool open = RetailProgressRules.EntryOpen(fc.GateMet(three), true);
    var after3 = RetailAdventureStore.Text(new RetailAdventureSave { Adventures = { new RetailAdventureRecord { Adventure = "GIL", Mode = 5, Progress = three } } });
    Check("RG5.1 the gate (owner Q7): three hunters won is closed, four open; EntryOpen with the switch is open and changes no field",
        !fc.GateMet(three) && fc.GateMet(four) && !fc.GateMet(new RetailProgress()) && open && !RetailProgressRules.EntryOpen(fc.GateMet(three), false) && text3 == after3);
    var a = fc.NewAttempt(41);
    var plan = fc.BuildPlan(a);
    var heroCards = plan.PlayerHeroCards.Select(h => h.Hero.Id).ToList();
    Check("RG5.2 the attempt and its plan: Shaw (GILA_400h, GILA_400p, HUNTER) at 20 Health with his 12 cards, no treasures; Hagatha; three hero cards Toki, Darius, Tess with 12 cards and 3 passives each (none skipped); Shaw's three opening passives; no Coin",
        a.Class == "HUNTER" && a.Bosses.SequenceEqual(new[] { "gila_61_hagatha" }) && a.Phase == RetailPhase.PreMatch
            && plan.PlayerHero.Id == "GILA_400h" && plan.PlayerHeroPowerId == "GILA_400p" && plan.PlayerHeroHealth == 20 && plan.PlayerDeck.Count == 12
            && plan.PlayerDeck.Select(c => c.Id).SequenceEqual(d.FinalChallenge.Deck) && plan.PlayerTreasures.Count == 0
            && plan.BossHero.Id == "GILA_BOSS_61h" && plan.BossHealth == 100 && plan.BossDeck.Count == 40 && plan.EncounterId == "gila_61_hagatha"
            && heroCards.SequenceEqual(new[] { "GILA_900h2", "GILA_600h2", "GILA_500h4" }) && plan.PlayerHeroCards.All(h => h.Deck.Count == 12 && h.Passives.Count == 3)
            && plan.PlayerOpeningPassives.SequenceEqual(new[] { "LOOTA_801", "GILA_415", "GILA_506" }) && plan.NoCoin,
        string.Join(",", heroCards) + "; Health " + plan.PlayerHeroHealth + "; boss deck " + plan.BossDeck.Count);
    // Owner 2026-12-05 O5: Darius's hero card adds his Cannon (1); the other hero cards add none.
    var cannons = plan.PlayerHeroCards.Select(h => h.Hero.Id + "=" + h.Cannons).ToList();
    var fcGame = FinalGame(plan);
    var darius = fcGame.Player1.HandZone.First(x => x.Card.Id == "GILA_600h2");
    fcGame.Player1.BaseMana = 10;
    fcGame.Player1.UsedMana = 0;
    fcGame.Player1.TemporaryMana = 0;
    fcGame.Process(SabberStoneCore.Tasks.PlayerTasks.PlayCardTask.Any(fcGame.Player1, darius));
    if (fcGame.Player1.Choice != null)
        fcGame.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(fcGame.Player1, fcGame.Player1.Choice.Choices[0]));
    var fcBoard = fcGame.Player1.BoardZone.Select(x => x.Card.Id).ToList();
    Check("RG5.2b Darius's hero card (owner O5): the plan's option summons 1 Cannon, the others none; played in the attempt's game it leaves one Cannon (GILA_601) and Fire!",
        cannons.SequenceEqual(new[] { "GILA_900h2=0", "GILA_600h2=1", "GILA_500h4=0" }) && d.FinalChallenge.HeroCards.Single(h => h.Hero == "GILA_600h2").Cannons == 1
            && fcGame.Player1.Hero.Card.Id == "GILA_600h2" && fcBoard.Count(x => x == "GILA_601") == 1 && fcGame.Player1.Hero.HeroPower.Card.Id == "GILA_600p",
        string.Join(",", cannons) + "; board " + string.Join(",", fcBoard) + "; hero " + fcGame.Player1.Hero.Card.Id);
    // The attempt's game at the run player's first turn, its opening passive choice answered with its first option.
    SabberStoneCore.Model.Game FinalGame(RunMatchPlan pl)
    {
        var cfg = new SabberStoneCore.Config.GameConfig { RandomSeed = 3, Shuffle = true, SkipMulligan = false, History = false, Logging = false,
            FormatType = SabberStoneCore.Enums.FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, pl);
        var g = new SabberStoneCore.Model.Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, pl);
        g.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        if (g.Player1.Choice != null) g.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(g.Player1, g.Player1.Choice.Choices[0]));
        return g;
    }
    int BossMana(RunMatchPlan pl)
    {
        var cfg = new SabberStoneCore.Config.GameConfig { RandomSeed = 3, Shuffle = true, SkipMulligan = false, History = false, Logging = false,
            FormatType = SabberStoneCore.Enums.FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, pl);
        var g = new SabberStoneCore.Model.Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, pl);
        g.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        // The run player's first turn may open a choice (the opening passives): answer it with its first option.
        if (g.Player1.Choice != null) g.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(g.Player1, g.Player1.Choice.Choices[0]));
        g.Process(SabberStoneCore.Tasks.PlayerTasks.EndTurnTask.Any(g.Player1));
        return g.CurrentPlayer == g.Player2 ? g.Player2.BaseMana : -1;
    }
    var r8 = run.NewRun("HUNTER", 42);
    r8.Wins = 7;
    var r8plan = run.BuildPlan(r8);
    int hagMana = BossMana(plan), r8Mana = BossMana(r8plan);
    Check("RG5.3 Hagatha's first turn has the Mana of a round-8 run boss (2 extra, not 4): BossStartManaBonus 2",
        plan.BossStartManaBonus == 2 && r8plan.BossStartManaBonus == 2 && hagMana == r8Mana && hagMana == 3, "Hagatha " + hagMana + ", round 8 " + r8Mana);
    var fcp = new RetailProgress();
    var g1 = RetailProgressRules.RecordFinalChallengeEnd(d, fcp, true);
    var g2 = RetailProgressRules.RecordFinalChallengeEnd(d, fcp, true);
    var runP = new RetailProgress();
    var wonRun = run.NewRun("MAGE", 43); wonRun.Phase = RetailPhase.Won; wonRun.Wins = 8;
    var g3 = RetailProgressRules.RecordRunEnd(d, four, wonRun);
    Check("RG5.4 a win grants the Monster Hunter card back 131 once; a second win nothing; a mode-5 run end never (even with all four won)",
        g1.Count == 1 && g1[0].Kind == RetailGrant.KindCardBack && g1[0].CardBackId == 131 && fcp.CardBackGranted && g2.Count == 0 && g3.Count == 0 && !four.CardBackGranted);
    var lossP = new RetailProgress();
    string beforeLoss = RetailAdventureStore.Text(new RetailAdventureSave { Adventures = { new RetailAdventureRecord { Adventure = "GIL", Mode = 6, Progress = lossP } } });
    var lossGrants = RetailProgressRules.RecordFinalChallengeEnd(d, lossP, false);
    Check("RG5.5 a loss grants nothing and leaves the attempt's progress and the gate as they were",
        lossGrants.Count == 0 && beforeLoss == RetailAdventureStore.Text(new RetailAdventureSave { Adventures = { new RetailAdventureRecord { Adventure = "GIL", Mode = 6, Progress = lossP } } })
            && fc.GateMet(four));
    RetailPhase Outcome(DungeonRunOutcome o, RunMatchEnd end = null) { var s = fc.NewAttempt(44); run.BeginMatch(s); fc.RecordOutcome(s, o, null, end); return s.Phase; }
    var lost = fc.NewAttempt(45); run.BeginMatch(lost); fc.RecordOutcome(lost, DungeonRunOutcome.Loss, null);
    var again = fc.NewAttempt(46);
    // A restart reaches the record as a fault (LocalLadder.FinishDungeonRun): it loses the attempt, never restages it.
    var restartEnd = new RunMatchEnd(100, 0, 0, 0, new[] { "GILA_400h" }, false, restartSource: RunMatchEnds.Rewind, turns: 3);
    Check("RG5.6 an attempt: a win is Won, a loss, tie, concession or restart Lost (LostTo Hagatha), a fault pre-match; after a loss a fresh attempt builds (owner O3: unlimited retries)",
        Outcome(DungeonRunOutcome.Win) == RetailPhase.Won && Outcome(DungeonRunOutcome.Loss) == RetailPhase.Lost && Outcome(DungeonRunOutcome.Tie) == RetailPhase.Lost
            && Outcome(DungeonRunOutcome.Concede) == RetailPhase.Lost && Outcome(DungeonRunOutcome.Fault) == RetailPhase.PreMatch
            && Outcome(DungeonRunOutcome.Fault, restartEnd) == RetailPhase.Lost
            && lost.LostTo == "gila_61_hagatha" && fc.Unplayable(again) == null && fc.BuildPlan(again).PlayerDeck.Count == 12);
    var save = new RetailAdventureSave();
    save.For("GIL", 5).Run = run.NewRun("ROGUE", 47);
    var fcRec = save.For("GIL", 6);
    fcRec.Run = fc.NewAttempt(48);
    var badSave = new RetailAdventureSave();
    var bad = fc.NewAttempt(49);
    bad.Deck.Add("NOT_A_CARD_Z");
    badSave.For("GIL", 6).Run = bad;
    var kept = RetailRun.DropUnplayable(save, x => x == "GIL" ? run : null);
    var droppedBad = RetailRun.DropUnplayable(badSave, x => x == "GIL" ? run : null);
    string text = RetailAdventureStore.Text(save);
    var back = (RetailAdventureSave)new System.Xml.Serialization.XmlSerializer(typeof(RetailAdventureSave)).Deserialize(new StringReader(text));
    Check("RG5.7 the attempt lives in the (GIL, 6) record beside the mode-5 run: a healthy attempt is kept, an unbuildable one deleted (M5); both round-trip a save",
        kept.Count == 0 && save.For("GIL", 6).Run != null && save.For("GIL", 5).Run != null && droppedBad.Count == 1 && droppedBad[0].StartsWith("GIL mode 6", StringComparison.Ordinal)
            && droppedBad[0].Contains("NOT_A_CARD_Z") && back.For("GIL", 6).Run.Bosses.SequenceEqual(new[] { "gila_61_hagatha" }) && back.For("GIL", 5).Run.Class == "ROGUE",
        string.Join(" | ", kept.Concat(droppedBad)));
});

// ------------------------------------------------------------ RG6 the GIL save-key projection and driver decisions (Task 11)
Guard("RG6", () =>
{
    var d = Load();
    var run = new RetailRun(d, new DungeonRun(shared));
    var fc = new RetailFinalChallenge(run);
    // A stand-in for the client's dbIds: distinct and stable per card id within the check.
    var ids = new Dictionary<string, long>(StringComparer.Ordinal);
    long Db(string id) => string.IsNullOrEmpty(id) ? 0 : ids.TryGetValue(id, out var v) ? v : ids[id] = 1000 + ids.Count;
    Dictionary<string, long[]> Map(IEnumerable<RetailKeyValue> keys) => keys.ToDictionary(k => k.Subkey, k => k.Values);
    void Win(RetailRunState s) { run.BeginMatch(s); run.RecordOutcome(s, DungeonRunOutcome.Win, null); }
    void TakeFirst(RetailRunState s)
    {
        if (s.Phase != RetailPhase.Picks) return;
        if (s.PendingTreasure != null) run.PickTreasure(s, 0);
        if (s.PendingLoot.Count > 0) run.PickLoot(s, 0);
    }
    // An active Tess run at Wins 2 whose second boss was Sazzmi: the loot offer's third crate is her drop.
    var tess = run.NewRun("ROGUE", 61);
    if (tess.Bosses[0] == "gila_29_sazzmi") tess.Bosses[0] = "gila_20_mangy_wolf";
    tess.Bosses[1] = "gila_29_sazzmi";
    Win(tess); TakeFirst(tess); Win(tess);
    var p = new RetailProgress();
    RetailProgressRules.RecordBossWin(p, "ROGUE"); RetailProgressRules.RecordBossWin(p, "ROGUE");
    var k = Map(RetailKeys.Server(run, tess, p, Db));
    long[] V(string key) => k.TryGetValue(key, out var v) ? v : null;
    bool Is(string key, params long[] want) => V(key) != null && V(key).SequenceEqual(want);
    Check("RG6.1 the hunter by class (GIL map §B.6): DECK_CLASS and PLAYER_SELECTED_HERO_CLASS are Rogue 7; HERO_CARD_DB_ID is not written",
        tess.Wins == 2 && Is(RetailKeys.DeckClass, 7) && Is(RetailKeys.SelectedHeroClass, 7) && V(RetailKeys.HeroCardDbId) == null);
    Check("RG6.2 HERO_POWER is Tess's Scavenge (GILA_500p2); the run is active",
        Is(RetailKeys.HeroPower, Db("GILA_500p2")) && Is(RetailKeys.IsRunActive, 1));
    Check("RG6.3 Health 20 at two wins (10 + 2 x 5), the next boss's printed Health, NEXT_BOSS_FIGHT in all 8 slots; two bosses defeated",
        Is(RetailKeys.HeroHealth, 20) && Is(RetailKeys.NextBossHealth, printed[tess.Bosses[2]]) && V(RetailKeys.NextBossFight)?.Length == 8
            && V(RetailKeys.BossesDefeated)?.Length == 2, "next " + tess.Bosses[2]);
    var titled = tess.PendingLoot.Take(2).ToList();
    Check("RG6.4 the drop crate (GIL map §E): LOOT_OPTION_C is [0, Sazzmi's card]; A and B lead with their title cards",
        tess.Phase == RetailPhase.Picks && tess.PendingLoot.Count == 3 && tess.PendingLoot[2].IsDrop && Is(RetailKeys.LootOptionC, 0, Db("GILA_BOSS_29t"))
            && Is(RetailKeys.LootOptionA, new[] { Db(titled[0].Title) }.Concat(titled[0].Cards.Select(Db)).ToArray())
            && Is(RetailKeys.LootOptionB, new[] { Db(titled[1].Title) }.Concat(titled[1].Cards.Select(Db)).ToArray())
            && V(RetailKeys.TreasureOption) == null, string.Join(" | ", new[] { RetailKeys.LootOptionA, RetailKeys.LootOptionB, RetailKeys.LootOptionC }
                .Select(x => string.Join(",", V(x) ?? new long[0]))));
    string[] counters = hunters.SelectMany(c => new[] { RetailKeys.BossWinsKey(c), RetailKeys.RunWinsKey(c) }).Concat(new[] { RetailKeys.TotalBossWins, RetailKeys.TotalRunWins }).ToArray();
    var classCounters = k.Keys.Where(x => x.EndsWith("_BOSS_WINS", StringComparison.Ordinal) || x.EndsWith("_RUN_WINS", StringComparison.Ordinal)).ToList();
    Check("RG6.5 the counters (GIL map §D.1): BOSS_WINS/RUN_WINS of Rogue, Warrior, Hunter and Mage and the two totals, no other class; Rogue 2 boss wins",
        classCounters.OrderBy(x => x).SequenceEqual(counters.OrderBy(x => x)) && Is(RetailKeys.BossWinsKey("ROGUE"), 2) && Is(RetailKeys.RunWinsKey("ROGUE"), 0),
        string.Join(",", classCounters));
    // Crowns (GIL map §D.2-§D.3): a crown per hunter is <CLASS>_RUN_WINS > 0; the Hagatha sign needs all four.
    var crowns = new RetailProgress();
    bool AllFour(RetailProgress pr)
    {
        var m = Map(RetailKeys.Server(run, null, pr, Db));
        return hunters.All(c => m[RetailKeys.RunWinsKey(c)][0] > 0);
    }
    var steps = new List<bool>();
    foreach (var c in hunters)
    {
        var w = run.NewRun(c, 62); w.Phase = RetailPhase.Won; w.Wins = 8;
        RetailProgressRules.RecordRunEnd(d, crowns, w);
        steps.Add(AllFour(crowns));
    }
    var mc = Map(RetailKeys.Server(run, null, crowns, Db));
    Check("RG6.6 a won run crowns its hunter (RUN_WINS 1); the all-hunters condition holds only after the fourth (the Hagatha sign) and equals the Final Challenge gate",
        steps.SequenceEqual(new[] { false, false, false, true }) && hunters.All(c => mc[RetailKeys.RunWinsKey(c)].SequenceEqual(new long[] { 1 })) && fc.GateMet(crowns)
            && !fc.GateMet(new RetailProgress()));
    var f = RetailKeys.FinalChallenge(fc, p);
    var fm = Map(f);
    string[] runKeys = { RetailKeys.IsRunActive, RetailKeys.DeckClass, RetailKeys.SelectedHeroClass, RetailKeys.HeroPower, RetailKeys.DeckCardList,
        RetailKeys.BossesDefeated, RetailKeys.BossesFought, RetailKeys.NextBossFight, RetailKeys.NextBossHealth, RetailKeys.HeroHealth, RetailKeys.TreasureOption,
        RetailKeys.LootOptionA, RetailKeys.LootOptionB, RetailKeys.LootOptionC, RetailKeys.BossLostTo, RetailKeys.SeenRunComplete, RetailKeys.HeroCardDbId };
    Check("RG6.7 the Final Challenge's keys (GIL map §F.6): exactly the shared counters from the mode-5 record, no deck, option or run subkey",
        fm.Keys.OrderBy(x => x).SequenceEqual(counters.OrderBy(x => x)) && !runKeys.Any(fm.ContainsKey) && fm[RetailKeys.BossWinsKey("ROGUE")].SequenceEqual(new long[] { 2 }),
        string.Join(",", fm.Keys));
    var lootData = RetailAdventureData.Parse(lootJson, bucketsJson);
    Check("RG6.8 the mode-5 projection holds no key only the Final Challenge writes, and the entry subscenes: GIL 5 the playmat, GIL 6 BONUS_CHALLENGE, LOOT 5 the playmat (LOOT has no mode 6)",
        fm.Keys.All(k.ContainsKey) && RetailDriverRules.EntrySubscene(d, 5, tess) == "DUNGEON_CRAWL" && RetailDriverRules.EntrySubscene(d, 5, null) == "DUNGEON_CRAWL"
            && RetailDriverRules.EntrySubscene(d, 6, null) == "BONUS_CHALLENGE" && RetailDriverRules.EntrySubscene(lootData, 5, null) == "DUNGEON_CRAWL"
            && RetailDriverRules.EntrySubscene(lootData, 6, null) == "DUNGEON_CRAWL" && d.FinalChallenge.ModeId == 6);
    Check("RG6.9 wing 1650 progress (GIL map §F.5): 0 closed, 1 open, 2 after the win (mission 349 requires 1, grants 2)",
        RetailDriverRules.WingProgress(false, false) == 0 && RetailDriverRules.WingProgress(true, false) == 1 && RetailDriverRules.WingProgress(true, true) == 2
            && RetailDriverRules.WingProgress(false, true) == 2);
});

Console.WriteLine($"RESULT {passes} passed, {failures} failed");
