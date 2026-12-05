using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// c-retail-trl: the retail Rumble Run (Rastakhan's Rumble, TRL 432) rules, data and saves, headless
// (plan docs/superpowers/plans/2026-12-05-rumble-run-retail.md).
//   RT1  the shipped run definition (data/retail-adventures/trl-v1.json + buckets.json "Rumble Run") parses, carries the
//        research values and the owner's rulings of 2026-12-05 (Q1-Q7), and validates against the shared encounters
//   RT2  the champion deck lists (research section 2, the wiki's lists) and the boss admission of their cards (Task 3)
//   RT3  the champion deck builder: rounds 1-3 drawn by Q3's rules (the Open O1 reading), rounds 4-8 the lists (Task 4)
var shared = Sched9.Load();
string R(string f) => File.ReadAllText(Path.Combine(VerifyPaths.Data, f));
string trlJson = R("retail-adventures/trl-v1.json"), lootJson = R("retail-adventures/loot-v1.json"), gilJson = R("retail-adventures/gil-v1.json");
string bucketsJson = R("dungeon-run/reference/buckets.json");
RetailAdventureData Load() => RetailAdventureData.Parse(trlJson, bucketsJson);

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

// The open owner questions the file carries as provisional entries (plan Open O3 loot.weighting, O1 championDecks.draw).
// Lowered as rulings land.
const int OpenQuestions = 2;
// The client's sort order (as loot-v1.json) and each class's Rikkar guest hero (client GUEST_HERO 15-23).
string[] classes = { "DRUID", "HUNTER", "MAGE", "PALADIN", "PRIEST", "ROGUE", "SHAMAN", "WARLOCK", "WARRIOR" };
var guestHero = new Dictionary<string, int>
{
    ["MAGE"] = 15, ["DRUID"] = 16, ["HUNTER"] = 17, ["PALADIN"] = 18, ["PRIEST"] = 19, ["ROGUE"] = 20, ["WARRIOR"] = 21, ["SHAMAN"] = 22, ["WARLOCK"] = 23,
};
string Title(string cls) => cls.Substring(0, 1) + cls.Substring(1).ToLowerInvariant();
// Research section 1: the 27 shrines, per class low / med / high.
var shrines = new (string Class, string Low, string LowName, string Med, string MedName, string High, string HighName)[]
{
    ("DRUID", "TRLA_116", "Bonds of Balance", "TRLA_115", "Gonk's Mark", "TRLA_112", "Gonk's Armament"),
    ("HUNTER", "TRLA_163", "Halazzi's Guise", "TRLA_162", "Halazzi's Hunt", "TRLA_110", "Halazzi's Trap"),
    ("MAGE", "TRLA_128", "Jan'alai's Flame", "TRLA_108", "Jan'alai's Mantle", "TRLA_129", "Jan'alai's Progeny"),
    ("PALADIN", "TRLA_138", "Shirvallah's Grace", "TRLA_137", "Shirvallah's Vengeance", "TRLA_105", "Shirvallah's Protection"),
    ("PRIEST", "TRLA_146", "Bwonsamdi's Tome", "TRLA_147", "Bwonsamdi's Covenant", "TRLA_114", "Bwonsamdi's Sanctum"),
    ("ROGUE", "TRLA_106", "Bottled Terror", "TRLA_186", "Treasure from Below", "TRLA_187", "Pirate's Mark"),
    ("SHAMAN", "TRLA_155", "Krag'wa's Grace", "TRLA_109", "Krag'wa's Lure", "TRLA_154", "Tribute from the Tides"),
    ("WARLOCK", "TRLA_113", "Blood Pact", "TRLA_178", "Dark Reliquary", "TRLA_179", "Hir'eek's Hunger"),
    ("WARRIOR", "TRLA_171", "Akali's Horn", "TRLA_170", "Akali's War Drum", "TRLA_104", "Akali's Champion"),
};
// The client's DECK rows TRLA_<id>_<Class>_Player (2041-2069, build 254477): each shrine's 10-card starter.
var starters = new Dictionary<string, string[]>
{
    ["TRLA_112"] = new[] { "AT_082", "EX1_154", "GIL_637", "GVG_032", "LOOT_048", "LOOT_051", "OG_051", "TRL_010", "TRL_407", "TRL_535" },
    ["TRLA_115"] = new[] { "CS2_012", "CS2_131", "CS2_172", "EX1_160", "GIL_663", "KAR_300", "LOE_050", "LOOT_117", "OG_249", "TRL_521" },
    ["TRLA_116"] = new[] { "AT_039", "CS2_005", "EX1_160", "EX1_570", "ICC_079", "KAR_300", "TRL_240", "TRL_243", "TRL_407", "TRL_507" },
    ["TRLA_110"] = new[] { "BOT_402", "BRM_013", "CFM_669", "CS2_084", "DS1_185", "EX1_610", "LOOT_222", "NEW1_031", "TRL_347", "TRL_349" },
    ["TRLA_162"] = new[] { "CFM_315", "CS2_084", "DS1_070", "EX1_162", "EX1_531", "EX1_534", "GVG_043", "LOOT_078", "NEW1_031", "TRL_348" },
    ["TRLA_163"] = new[] { "CFM_316", "CS2_119", "CS2_127", "EX1_162", "EX1_539", "FP1_011", "TRL_347", "TRL_348", "TRL_405", "UNG_912" },
    ["TRLA_108"] = new[] { "AT_007", "AT_097", "BOT_413", "CFM_619", "CS2_025", "ICC_069", "KAR_009", "LOOT_101", "TRL_317", "UNG_846" },
    ["TRLA_128"] = new[] { "AT_003", "AT_004", "AT_006", "AT_083", "AT_094", "CS2_029", "GIL_147", "GIL_561", "ICC_092", "UNG_084" },
    ["TRLA_129"] = new[] { "CFM_021", "CS2_024", "CS2_033", "EX1_275", "EX1_283", "GVG_002", "ICC_855", "KAR_036", "TRL_533", "UNG_818" },
    ["TRLA_105"] = new[] { "AT_105", "CFM_753", "CFM_759", "CS2_131", "CS2_189", "GIL_685", "OG_223", "TRL_304", "TRL_514", "TRL_517" },
    ["TRLA_137"] = new[] { "BOT_447", "CS2_097", "EX1_082", "GVG_057", "GVG_090", "ICC_700", "ICC_820", "LOOT_398", "TRL_307", "TRL_543" },
    ["TRLA_138"] = new[] { "AT_074", "CS2_092", "CS2_097", "EX1_008", "EX1_371", "LOOT_088", "OG_223", "TRL_307", "TRL_509", "UNG_953" },
    ["TRLA_114"] = new[] { "BOT_509", "CFM_120", "EX1_556", "ICC_098", "ICC_702", "ICC_802", "LOE_006", "OG_335", "UNG_032", "UNG_037" },
    ["TRLA_146"] = new[] { "CS2_004", "EX1_345", "GVG_082", "ICC_802", "KAR_036", "LOOT_353", "LOOT_534", "NEW1_020", "TRL_131", "TRL_509" },
    ["TRLA_147"] = new[] { "AT_055", "AT_105", "CFM_659", "CS2_117", "CS2_181", "EX1_011", "EX1_621", "GVG_012", "TRL_128", "TRL_407" },
    ["TRLA_106"] = new[] { "AT_029", "CFM_694", "CS2_073", "CS2_146", "CS2_188", "EX1_131", "GIL_534", "GVG_075", "NEW1_016", "TRL_507" },
    ["TRLA_186"] = new[] { "AT_030", "CFM_325", "CFM_630", "CS2_072", "CS2_146", "EX1_126", "EX1_128", "EX1_145", "NEW1_018", "UNG_061" },
    ["TRLA_187"] = new[] { "BOT_087", "CFM_630", "CS2_072", "CS2_075", "CS2_142", "EX1_126", "EX1_129", "KAR_036", "LOE_012", "TRL_312" },
    ["TRLA_109"] = new[] { "BRM_012", "CFM_061", "CS2_168", "EX1_247", "EX1_251", "EX1_258", "EX1_259", "ICC_220", "LOE_046", "UNG_928" },
    ["TRLA_154"] = new[] { "CS2_042", "EX1_259", "GIL_836", "ICC_466", "OG_156", "TRL_012", "TRL_514", "UNG_803", "UNG_809", "UNG_938" },
    ["TRLA_155"] = new[] { "BRM_011", "CFM_310", "CS2_053", "EX1_055", "EX1_248", "GVG_038", "KAR_073", "TRL_351", "TRL_509", "TRL_522" },
    ["TRLA_113"] = new[] { "CS2_065", "EX1_320", "EX1_596", "GIL_191", "GIL_508", "GVG_018", "GVG_045", "KAR_712", "LOOT_043", "TRL_509" },
    ["TRLA_178"] = new[] { "CS2_065", "EX1_306", "EX1_308", "OG_109", "TRL_245", "TRL_247", "TRL_509", "TRL_514", "TRL_551", "UNG_833" },
    ["TRLA_179"] = new[] { "BOT_222", "CFM_900", "CS2_062", "EX1_181", "EX1_319", "EX1_597", "GIL_561", "GIL_693", "NEW1_019", "TRL_407" },
    ["TRLA_104"] = new[] { "BOT_059", "CFM_653", "CS2_106", "EX1_402", "ICC_062", "LOOT_367", "TRL_010", "TRL_323", "TRL_407", "TRL_526" },
    ["TRLA_170"] = new[] { "AT_017", "CS2_106", "GIL_681", "ICC_027", "KAR_062", "LOOT_118", "NEW1_023", "TRL_323", "TRL_362", "TRL_523" },
    ["TRLA_171"] = new[] { "CS2_104", "CS2_108", "EX1_393", "EX1_412", "EX1_603", "EX1_607", "GVG_051", "ICC_467", "OG_218", "OG_312" },
};
var deckIds = new Dictionary<string, int>
{
    ["TRLA_113"] = 2041, ["TRLA_179"] = 2042, ["TRLA_106"] = 2043, ["TRLA_116"] = 2044, ["TRLA_115"] = 2045, ["TRLA_112"] = 2046,
    ["TRLA_162"] = 2047, ["TRLA_163"] = 2048, ["TRLA_110"] = 2049, ["TRLA_129"] = 2050, ["TRLA_128"] = 2051, ["TRLA_108"] = 2052,
    ["TRLA_138"] = 2053, ["TRLA_105"] = 2054, ["TRLA_137"] = 2055, ["TRLA_147"] = 2056, ["TRLA_114"] = 2057, ["TRLA_146"] = 2058,
    ["TRLA_186"] = 2059, ["TRLA_187"] = 2060, ["TRLA_155"] = 2061, ["TRLA_109"] = 2062, ["TRLA_154"] = 2063, ["TRLA_104"] = 2065,
    ["TRLA_171"] = 2066, ["TRLA_170"] = 2067, ["TRLA_178"] = 2069,
};
var champions = new Dictionary<string, string>
{
    ["WARRIOR"] = "trl_200_voone", ["SHAMAN"] = "trl_201_zentimo", ["ROGUE"] = "trl_202_hooktusk", ["PALADIN"] = "trl_203_thekal",
    ["HUNTER"] = "trl_204_zuljin", ["DRUID"] = "trl_205_loti", ["WARLOCK"] = "trl_206_jeklik", ["MAGE"] = "trl_207_malacrass", ["PRIEST"] = "trl_208_talanji",
};
// Research section 4: the six companions per class (TRLA_ numbers).
var companions = new Dictionary<string, int[]>
{
    ["DRUID"] = new[] { 121, 122, 123, 124, 125, 127 }, ["HUNTER"] = new[] { 164, 165, 166, 167, 168, 169 },
    ["MAGE"] = new[] { 130, 131, 132, 133, 134, 135 }, ["PALADIN"] = new[] { 139, 140, 141, 142, 143, 144 },
    ["PRIEST"] = new[] { 148, 149, 150, 151, 152, 153 }, ["ROGUE"] = new[] { 188, 189, 190, 191, 192, 193 },
    ["SHAMAN"] = new[] { 156, 157, 158, 159, 160, 161 }, ["WARLOCK"] = new[] { 180, 181, 182, 183, 184, 185 },
    ["WARRIOR"] = new[] { 172, 173, 174, 175, 176, 177 },
};

// ------------------------------------------------------------ RT1 the run definition
Guard("RT1", () =>
{
    var d = Load();
    var loot = RetailAdventureData.Parse(lootJson, bucketsJson);
    Note("trl-v1.json: " + d.Classes.Count + " classes, " + d.Shrines.Count + " shrines, " + d.Rounds.Count + " rounds, " + d.Buckets.Count + " buckets, "
        + d.TreasurePools.Sum(p => p.Value.Count) + " pool entries, " + d.Sources.Count + " sources, " + d.SourceRefs.Count + " source references");
    Check("RT1.1 identity: TRL, AdventureDbId 432, mode 5, AdventureData 1168, boss card back 153",
        d.Id == "TRL" && d.AdventureDbId == 432 && d.ModeId == 5 && d.AdventureDataId == 1168 && d.BossCardBack == 153);
    Check("RT1.2 nine classes in the client's sort order, each Rikkar TRLA_209h_<Class> with its guest hero (GUEST_HERO 15-23), no class starter",
        d.Classes.Select(c => c.Class).SequenceEqual(classes) && d.Classes.All(c => c.Hero == "TRLA_209h_" + Title(c.Class) && c.GuestHero == guestHero[c.Class] && c.Starter.Count == 0),
        string.Join(",", d.Classes.Select(c => c.Class + ":" + c.Hero + ":" + c.GuestHero + ":" + c.Starter.Count)));
    Check("RT1.3 every class's power and upgraded power are loot-v1.json's (owner Q7) and its TAG_CLASS too",
        d.Classes.All(c => loot.FindClass(c.Class) is RetailClass l && l.Power == c.Power && l.UpgradedPower == c.UpgradedPower && l.TagClass == c.TagClass && c.UpgradedPower != null),
        string.Join(",", d.Classes.Select(c => c.Class + ":" + c.Power + "/" + c.UpgradedPower)));
    var wantShrines = shrines.SelectMany(x => new[] { (x.Class, "low", x.Low, x.LowName), (x.Class, "med", x.Med, x.MedName), (x.Class, "high", x.High, x.HighName) }).ToList();
    var badShrines = wantShrines.Where(w => !(d.ShrineOf(w.Item3) is RetailShrine s && s.Class == w.Item1 && s.Tier == w.Item2 && s.Name == w.Item4
        && d.ShrineAt(w.Item1, w.Item2) == s)).Select(w => w.Item3).ToList();
    Check("RT1.4 27 shrines, 3 per class, one per tier, with research section 1's ids and names",
        d.Shrines.Count == 27 && classes.All(c => d.ShrinesOf(c).Count() == 3) && badShrines.Count == 0, string.Join(",", badShrines));
    var badStarters = d.Shrines.Where(s => !starters.TryGetValue(s.Id, out var want) || !s.Starter.SequenceEqual(want) || !deckIds.TryGetValue(s.Id, out int deck) || s.StarterDeckId != deck)
        .Select(s => s.Id).ToList();
    Check("RT1.5 every shrine's starter is its client DECK row (2041-2069), 10 cards in the row's order",
        d.Shrines.All(s => s.Starter.Count == 10) && badStarters.Count == 0 && starters.Count == 27, string.Join(",", badStarters));
    var druid = d.ShrinesOf("DRUID").SelectMany(s => s.Starter).ToList();
    Check("RT1.6 the Druid starters hold EX1_154 / EX1_160 as the client rows do; no starter holds a CORE_ id",
        druid.Contains("EX1_154") && druid.Count(id => id == "EX1_160") == 2 && d.Shrines.SelectMany(s => s.Starter).All(id => !id.StartsWith("CORE_", StringComparison.Ordinal)));
    Check("RT1.7 nine champions, one per class (research section 1)",
        d.Champions.Count == 9 && champions.All(p => d.Champions.TryGetValue(p.Key, out string e) && e == p.Value) && champions.All(p => d.ChampionClassOf(p.Value) == p.Key));
    Check("RT1.8 eight rounds, each drawing from the nine champions; uniform, no repeats (Q2)",
        d.Rounds.Count == 8 && d.Rounds.All(r => r.Pool.OrderBy(x => x).SequenceEqual(champions.Values.OrderBy(x => x)) && r.ClassPools.Count == 0 && r.Weights.Count == 0)
            && d.BossDrawWeighting == "uniform" && !d.BossesRepeat);
    Check("RT1.9 Rikkar 20 Health, +5 per win (55 for round 8); boss Health per round 10 x round",
        d.Health.Start == 20 && d.Health.PerWin == 5 && d.Health.Start + 7 * d.Health.PerWin == 55
            && d.BossHealthRule == "per-round" && d.Rounds.Select(r => r.BossHealth).SequenceEqual(Enumerable.Range(1, 8).Select(n => (int?)(10 * n))));
    Check("RT1.10 boss mana bonus 0 in rounds 1-6, 1 in round 7, 2 in round 8 (Q7)",
        d.Rounds.Select(r => r.BossManaBonus).SequenceEqual(new[] { 0, 0, 0, 0, 0, 0, 1, 2 }));
    Check("RT1.11 boss shrine tiers low, low, med, med, med, high, high, high; deck rules low-draw x2, med-draw, med-no-round5, med, high x3 (Q3)",
        d.Rounds.Select(r => r.ShrineTier).SequenceEqual(new[] { "low", "low", "med", "med", "med", "high", "high", "high" })
            && d.Rounds.Select(r => r.DeckRule).SequenceEqual(new[] { "low-draw", "low-draw", "med-draw", "med-no-round5", "med", "high", "high", "high" }),
        string.Join(",", d.Rounds.Select(r => r.ShrineTier + "/" + r.DeckRule)));
    Check("RT1.12 picks exactly (2,treasure,companions) (4,treasure,companions) (6,passive,shrineUpgrades); offers of 3 distinct, owned not excluded (Q6)",
        d.Picks.Select(p => p.AfterRound + ":" + p.Kind + ":" + p.Pool).SequenceEqual(new[] { "2:treasure:companions", "4:treasure:companions", "6:passive:shrineUpgrades" })
            && d.TreasureOffer.Options == 3 && d.TreasureOffer.Distinct && !d.TreasureOffer.ExcludeOwned);
    var comp = d.TreasurePools["companions"];
    var badComp = classes.Where(c => !comp.Where(t => t.Classes.SequenceEqual(new[] { c })).Select(t => t.Id).OrderBy(x => x)
        .SequenceEqual(companions[c].Select(n => "TRLA_" + n).OrderBy(x => x))).ToList();
    Check("RT1.13 54 companions, card entries, 6 per class with one class each (research section 4)",
        comp.Count == 54 && comp.All(t => t.Card && t.Classes.Count == 1 && t.Rounds.Count == 0) && comp.Select(t => t.Id).Distinct().Count() == 54 && badComp.Count == 0,
        string.Join(",", badComp));
    var upgrades = d.TreasurePools["shrineUpgrades"];
    Check("RT1.14 nine shrine upgrades TRLA_801-809, the shared data's table, for every class",
        d.TreasurePools.Count == 2 && upgrades.Select(t => t.Id).SequenceEqual(Enumerable.Range(801, 9).Select(n => "TRLA_" + n))
            && upgrades.All(t => !t.Card && t.Classes.Count == 0) && upgrades.Select(t => t.Id).SequenceEqual(shared.ShrineUpgrades));
    Check("RT1.15 90 buckets, 10 per class; Shaman without Jade Lotus TRLA_Shaman_11 and Mechanized TRLA_Shaman_13; every title a TRLA_<Class>_NN card",
        d.Buckets.Count == 90 && classes.All(c => d.BucketsOf(c).Count() == 10) && d.Buckets.All(b => b.Members.Count > 0 && b.Title.StartsWith("TRLA_" + Title(b.Class) + "_", StringComparison.Ordinal))
            && !d.Buckets.Any(b => b.Title == "TRLA_Shaman_11" || b.Title == "TRLA_Shaman_13") && d.Loot.SkipEmptyBuckets && d.Loot.Titles.Count == 0,
        string.Join(",", classes.Select(c => c + ":" + d.BucketsOf(c).Count())));
    Check("RT1.16 loot (Q5): 3 distinct buckets of 3 cards, duplicates allowed, synergy 1 + 1 per shared card, no neutral buckets, no round scaling",
        d.Loot.Offers == 3 && d.Loot.CardsPerBundle == 3 && d.Loot.DistinctBuckets && d.Loot.Duplicates && d.Loot.Weighting == "synergy"
            && d.Loot.SynergyBase == 1 && d.Loot.SynergyPerSharedCard == 1 && !d.Loot.NeutralBuckets && !d.Loot.RoundScaling && d.Loot.BucketSource == "buckets.json#Rumble Run");
    Check("RT1.17 tie retry (Q1); client entry gate, no Coin, unbuildable runs trashed (Q7)",
        d.Tie == "retry" && d.EntryGate == "client" && d.RunRules.Coin == RetailAdventureData.CoinNone && d.RunRules.UnbuildableRun == RetailAdventureData.UnbuildableTrash);
    Check("RT1.18 rewards: a crown per (shrine) class, the Rumble Runner card back 153 for a won run, nothing owed (Q7)",
        d.Rewards.CrownPerClass && d.Rewards.CardBack != null && d.Rewards.CardBack.Id == 153 && d.Rewards.CardBack.Name == "Rumble Runner"
            && d.Rewards.CardBack.Condition == "run-won" && d.Rewards.Owed.Count == 0);
    Check("RT1.19 shrine offer (Q4): 3 shrines of distinct classes; after a loss the played, a random and the lost-to shrine",
        d.ShrineOffer != null && d.ShrineOffer.Options == 3 && d.ShrineOffer.DistinctClasses && d.ShrineOffer.AfterLoss.SequenceEqual(new[] { "played", "random", "lost-to" }));
    Check("RT1.20 no boss decks, drops, encounter rules, restarts or final challenge; nine champion decks and boss-only lifts (RT2)",
        d.BossDecks.Count == 0 && d.ChampionDecks.Count == 9 && d.AdmissionLifts.Count > 0 && d.AdmissionLifts.All(l => l.Scope == RetailAdventureData.LiftBoss)
            && d.BossDrops.Count == 0 && d.EncounterRules.Count == 0 && d.Restarts == null && d.FinalChallenge == null);
    var unresolved = d.SourceRefs.Where(r => r.Value == null || !d.Sources.ContainsKey(r.Value)).Select(r => r.Key + "->" + r.Value).ToList();
    var owner = d.Sources.Where(s => s.Value.StartsWith("owner ", StringComparison.Ordinal)).ToList();
    // The one earlier ruling: the boss decks restored to the retail lists (owner 2026-12-04, as gil-v1.json's lifts).
    Check("RT1.21 every source reference resolves; every source is a URL, a client row or an owner ruling of 2026-12-05 (the lifts': 2026-12-04's restored boss decks)",
        unresolved.Count == 0 && d.Sources.Values.All(RetailAdventureValidator.IsSource) && d.SourceRefs.Count > 30
            && owner.Count > 0 && owner.All(s => s.Value.StartsWith("owner 2026-12-05 ", StringComparison.Ordinal)
                || s.Key == "owner-rejected-encounters" && s.Value.StartsWith("owner 2026-12-04: ", StringComparison.Ordinal)),
        string.Join("; ", unresolved));
    Check("RT1.22 provisional entries equal the open questions (" + OpenQuestions + ": loot.weighting, championDecks.draw)",
        d.Provisional.Count == OpenQuestions && d.Provisional.Select(p => p.Path).SequenceEqual(new[] { "loot.weighting", "championDecks.draw" }),
        string.Join(" | ", d.Provisional.Select(p => p.Path)));
    var errors = RetailAdventureValidator.Validate(d, shared, _ => true);
    Check("RT1.23 Validate with clientKnows = _ => true reports no error (Task 3 wrote the champion decks and their lifts)",
        errors.Count == 0, string.Join(" | ", errors.Take(12)) + (errors.Count > 12 ? " | ... " + errors.Count : ""));

    // Negative cases, each on its own in-memory copy.
    var bad1 = Load();
    bad1.Shrines[0].Tier = "top";
    var e1 = RetailAdventureValidator.Validate(bad1, shared, _ => true);
    Check("RT1.24 a shrine with tier \"top\" gives an error naming it", e1.Any(e => e.Contains(bad1.Shrines[0].Id) && e.Contains("top")), string.Join(" | ", e1.Take(12)));
    var bad2 = Load();
    bad2.Champions["MAGE"] = "trl_299_none";
    var e2 = RetailAdventureValidator.Validate(bad2, shared, _ => true);
    Check("RT1.25 a champion naming trl_299_none gives an error naming it", e2.Any(e => e.Contains("trl_299_none") && e.Contains("not a TRL encounter")), string.Join(" | ", e2.Take(12)));
    var bad3 = Load();
    bad3.Rounds[2].DeckRule = null;
    var e3 = RetailAdventureValidator.Validate(bad3, shared, _ => true);
    Check("RT1.26 a round of a shrine adventure without a deck rule gives an error", e3.Any(e => e.StartsWith("round 3: deck rule", StringComparison.Ordinal)), string.Join(" | ", e3.Take(12)));
    var bad4 = Load();
    bad4.ShrineOffer.Options = 4;
    var e4 = RetailAdventureValidator.Validate(bad4, shared, _ => true);
    Check("RT1.27 a shrine offer of 4 gives an error", e4.Any(e => e.StartsWith("shrine offer: 4 options", StringComparison.Ordinal)), string.Join(" | ", e4.Take(12)));
    var gil = RetailAdventureData.Parse(gilJson, bucketsJson);
    var le = RetailAdventureValidator.Validate(loot, shared, _ => true);
    var ge = RetailAdventureValidator.Validate(gil, shared, _ => true);
    Check("RT1.28 LOOT and GIL data validate as before (no error) and carry none of the new keys",
        le.Count == 0 && ge.Count == 0 && new[] { loot, gil }.All(x => !x.HasShrines && x.Champions.Count == 0 && x.ChampionDecks.Count == 0 && x.ShrineOffer == null
            && !x.Loot.SkipEmptyBuckets && x.Rounds.All(r => r.ShrineTier == null && r.DeckRule == null)),
        string.Join(" | ", le.Concat(ge).Take(12)));
});

// ------------------------------------------------------------ RT2 the champion deck lists and their boss admission (Task 3)
Guard("RT2", () =>
{
    var d = Load();
    int N(List<RetailDeckCard> l) => l.Sum(c => c.Count);
    var lowSize = new Dictionary<string, int>
    {
        ["trl_200_voone"] = 17, ["trl_201_zentimo"] = 17, ["trl_202_hooktusk"] = 16, ["trl_203_thekal"] = 18, ["trl_204_zuljin"] = 20,
        ["trl_205_loti"] = 17, ["trl_206_jeklik"] = 23, ["trl_207_malacrass"] = 19, ["trl_208_talanji"] = 18,
    };
    var round5 = new Dictionary<string, string[]>
    {
        ["trl_200_voone"] = new[] { "TRLA_173", "TRLA_176" }, ["trl_204_zuljin"] = new[] { "TRLA_165", "TRLA_169" }, ["trl_201_zentimo"] = new[] { "TRLA_159" },
        ["trl_202_hooktusk"] = new[] { "TRLA_193" }, ["trl_203_thekal"] = new[] { "TRLA_143" }, ["trl_205_loti"] = new[] { "TRLA_122" },
        ["trl_206_jeklik"] = new[] { "TRLA_181" }, ["trl_207_malacrass"] = new[] { "TRLA_134" }, ["trl_208_talanji"] = new[] { "TRLA_150" },
    };
    bool Late(string e) => e == "trl_200_voone" || e == "trl_204_zuljin";
    Check("RT2.1 every champion has a championDecks entry with its boss page as source",
        champions.Values.All(e => d.ChampionDecks.TryGetValue(e, out var cd) && cd.Source != null && d.Sources[cd.Source].StartsWith("https://hearthstone.wiki.gg/wiki/", StringComparison.Ordinal))
            && d.ChampionDecks.Count == 9);
    var sizes = champions.Values.Select(e => (e, cd: d.ChampionDecks[e])).ToList();
    Check("RT2.2 med lists 30; without the challenge-5-only cards 28 (Voone, Zul'jin) or 29; high lists 30 (Zul'jin 31)",
        sizes.All(x => N(x.cd.Med) == 30 && N(x.cd.Med.Where(c => !x.cd.Round5Only.Contains(c.Id)).ToList()) == (Late(x.e) ? 28 : 29)
            && N(x.cd.High) == (x.e == "trl_204_zuljin" ? 31 : 30)),
        string.Join(",", sizes.Select(x => x.e + ":" + N(x.cd.Med) + "/" + N(x.cd.Med.Where(c => !x.cd.Round5Only.Contains(c.Id)).ToList()) + "/" + N(x.cd.High))));
    Check("RT2.3 low pools (each card once): Voone 17, Zentimo 17, Hooktusk 16, Thekal 18, Zul'jin 20, Loti 17, Jeklik 23, Malacrass 19, Talanji 18",
        sizes.All(x => x.cd.LowPool.Count == lowSize[x.e] && x.cd.LowPool.Distinct().Count() == x.cd.LowPool.Count),
        string.Join(",", sizes.Select(x => x.e + ":" + x.cd.LowPool.Count)));
    Check("RT2.4 Q3's round rules: sizes 10 / 13 (Hooktusk 15); challenge-5-only cards as research section 2; Jeklik's round 3 without UNG_829; round 3 17 (Voone, Zul'jin 16); Voone and Malacrass singles",
        sizes.All(x => x.cd.LowSizes.Count == 2 && x.cd.LowSizes[1] == 10 && x.cd.LowSizes[2] == (x.e == "trl_202_hooktusk" ? 15 : 13)
            && x.cd.Round5Only.SequenceEqual(round5[x.e]) && x.cd.Round5Only.All(id => x.cd.Med.Any(c => c.Id == id))
            && x.cd.Round3Excluded.SequenceEqual(x.e == "trl_206_jeklik" ? new[] { "UNG_829" } : new string[0])
            && x.cd.Round3Size == (Late(x.e) ? 16 : 17) && x.cd.Round3Singles == (x.e == "trl_200_voone" || x.e == "trl_207_malacrass")));
    // The lists are the wiki's (data/dungeon-run/reference/encounters F13.json, F01.json): each equals the combined mode's
    // variant deck with every substitution undone (the cards it left out back, its fillers out).
    var enc = (IDictionary<string, object>)NpcWorldJson.Parse(R("dungeon-run/encounters-v1.json"));
    var encDecks = (IDictionary<string, object>)enc["decks"];
    var rows = ((System.Collections.IList)enc["encounters"]).Cast<IDictionary<string, object>>().ToDictionary(r => (string)r["id"]);
    var differ = new List<string>();
    Dictionary<string, int> Bag(IEnumerable<string> ids) => ids.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
    bool Same(Dictionary<string, int> a, Dictionary<string, int> b) => a.Count == b.Count && a.All(p => b.TryGetValue(p.Key, out int n) && n == p.Value);
    foreach (var (e, cd) in sizes)
    {
        var variants = ((System.Collections.IList)rows[e]["variants"]).Cast<IDictionary<string, object>>().ToList();
        var ours = new[] { cd.LowPool, cd.Med.SelectMany(c => Enumerable.Repeat(c.Id, c.Count)).ToList(), cd.High.SelectMany(c => Enumerable.Repeat(c.Id, c.Count)).ToList() };
        for (int t = 0; t < 3; t++)
        {
            var deck = (IDictionary<string, object>)variants[t]["deck"];
            var bag = ((System.Collections.IList)encDecks[(string)deck["id"]]).Cast<string>().ToList();
            if (deck.TryGetValue("substitutions", out object subs))
                foreach (IDictionary<string, object> sub in (System.Collections.IList)subs)
                {
                    if (sub.TryGetValue("used", out object used) && used is string u) bag.Remove(u);
                    if (sub.TryGetValue("listed", out object listed) && listed is string l) bag.Add(l);
                }
            if (!Same(Bag(bag), Bag(ours[t]))) differ.Add(e + " " + RetailAdventureData.Tiers[t]);
        }
    }
    Check("RT2.5 every list is its variant deck with the substitutions undone (the wiki-only cards restored, every project filler dropped)", differ.Count == 0, string.Join(",", differ));
    Check("RT2.6 research section 2's restored cards: Voone AT_067 + TRL_532 (low), Zentimo TRL_345 (low, high) + ICC_851, Malacrass TRL_532, Hooktusk TRL_409, Zul'jin BOT_402 x2, Talanji TRLA_148",
        d.ChampionDecks["trl_200_voone"].LowPool.Contains("AT_067") && d.ChampionDecks["trl_200_voone"].LowPool.Contains("TRL_532")
            && d.ChampionDecks["trl_201_zentimo"].LowPool.Contains("TRL_345") && d.ChampionDecks["trl_201_zentimo"].High.Any(c => c.Id == "TRL_345")
            && d.ChampionDecks["trl_201_zentimo"].High.Any(c => c.Id == "ICC_851") && d.ChampionDecks["trl_207_malacrass"].LowPool.Contains("TRL_532")
            && d.ChampionDecks["trl_202_hooktusk"].Med.Any(c => c.Id == "TRL_409") && d.ChampionDecks["trl_204_zuljin"].High.Where(c => c.Id == "BOT_402").Sum(c => c.Count) == 2
            && d.ChampionDecks["trl_208_talanji"].High.Any(c => c.Id == "TRLA_148"));
    var all = d.ChampionDecks.Values.SelectMany(cd => cd.LowPool.Concat(cd.Med.Select(c => c.Id)).Concat(cd.High.Select(c => c.Id))).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
    var lifts = d.AdmissionLifts.Select(l => l.Id).ToList();
    bool Admitted(string id) => DungeonRunAdmission.Classify(SabberStoneCore.Model.Cards.FromId(id), id, AdmitScope.Boss, null, true).Admitted;
    var notOk = all.Where(id => !(SabberStoneCore.Model.Cards.FromId(id) is SabberStoneCore.Model.Card c && c.Implemented) || !Admitted(id) && !lifts.Contains(id)).ToList();
    Check("RT2.7 every card of every list is implemented and admitted for a boss or lifted (" + all.Count + " distinct)", notOk.Count == 0, string.Join(",", notOk));
    var unused = lifts.Where(id => !all.Contains(id) || Admitted(id)).ToList();
    var wantLifts = new[] { 122, 123, 125, 131, 132, 133, 134, 142, 143, 144, 149, 150, 157, 159, 165, 166, 167, 169, 173, 174, 175, 176, 177, 181, 182, 183, 189, 192, 193 }
        .Select(n => "TRLA_" + n).Concat(new[] { "TRLA_148", "ICC_851", "TRL_409", "BOT_402" }).ToList();
    Check("RT2.8 the lifts are the 29 teammates, TRLA_148, ICC_851, TRL_409 and BOT_402, boss scope, owner 2026-12-04; none unused (each in a list and refused without it)",
        lifts.SequenceEqual(wantLifts) && unused.Count == 0 && d.AdmissionLifts.All(l => l.Scope == RetailAdventureData.LiftBoss && l.Source == "owner-rejected-encounters"),
        "unused " + string.Join(",", unused));
    Check("RT2.9 E2: AT_067, TRL_532, TRL_345, EX1_154 and EX1_160 are implemented engine cards",
        new[] { "AT_067", "TRL_532", "TRL_345", "EX1_154", "EX1_160" }.All(id => SabberStoneCore.Model.Cards.FromId(id) is SabberStoneCore.Model.Card c && c.Implemented));
    var errors = RetailAdventureValidator.Validate(d, shared, _ => true);
    Check("RT2.10 Validate returns no error", errors.Count == 0, string.Join(" | ", errors.Take(12)));
    // The combined mode's and the other retail adventures' data stay as the branch base (37575d9) has them.
    var baseSha = new Dictionary<string, string>
    {
        ["dungeon-run/encounters-v1.json"] = "5b770bafd935896ec5bd31bc4c133817a11da08257c90e843118ecc29850caf5",
        ["dungeon-run/reference/buckets.json"] = "b3015218a0ea9193af0d9b8b959bd68bd7b4bbeb7a4a750205b985424dd088c6",
        ["retail-adventures/loot-v1.json"] = "9b15b16b634b90130759d19b10f176bf736f4def47a99a6e8105c72c634cd32a",
        ["retail-adventures/gil-v1.json"] = "a315cf8db3bc7399a5a6cb793b2552b2e001dc8868cbc9778071512adde51045",
    };
    string Sha(string f) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(VerifyPaths.Data, f)))).ToLowerInvariant();
    var moved = baseSha.Where(p => Sha(p.Key) != p.Value).Select(p => p.Key).ToList();
    Check("RT2.11 encounters-v1.json, buckets.json, loot-v1.json and gil-v1.json are byte-identical to the branch base's", moved.Count == 0, string.Join(",", moved));
});

// ------------------------------------------------------------ RT3 the champion deck builder (Task 4)
Guard("RT3", () =>
{
    var d = Load();
    var run = new RetailRun(d, new DungeonRun(shared));
    bool Legendary(string id) => SabberStoneCore.Model.Cards.FromId(id).Rarity == SabberStoneCore.Enums.Rarity.LEGENDARY;
    int Listed(List<RetailDeckCard> l, string id) => l.Where(c => c.Id == id).Sum(c => c.Count);
    bool SameBag(IEnumerable<string> a, IEnumerable<string> b) => a.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(b.OrderBy(x => x, StringComparer.Ordinal));
    IEnumerable<string> Expand(IEnumerable<RetailDeckCard> l) => l.SelectMany(c => Enumerable.Repeat(c.Id, c.Count));
    // A run state whose current round fights `encounter` (the other rounds' bosses do not matter to the deck).
    RetailRunState At(string encounter, int round, long seed)
    {
        var s = new RetailRunState { Adventure = "TRL", Class = "MAGE", Seed = seed, Wins = round - 1, Phase = RetailPhase.PreMatch };
        for (int r = 1; r <= 8; r++) s.Bosses.Add(encounter);
        return s;
    }
    var bad = new Dictionary<string, List<string>>();
    void Bad(string check, string what) { if (!bad.TryGetValue(check, out var l)) bad[check] = l = new List<string>(); if (l.Count < 6) l.Add(what); }
    foreach (var (cls, e) in champions)
    {
        var cd = d.ChampionDecks[e];
        bool late = e == "trl_200_voone" || e == "trl_204_zuljin";
        var seen = new HashSet<string>();
        for (long seed = 1; seed <= 200; seed++)
        {
            var decks = Enumerable.Range(1, 8).Select(r => run.BossDeckFor(At(e, r, seed)).ToList()).ToList();
            for (int r = 1; r <= 2; r++)
            {
                var deck = decks[r - 1];
                int want = r == 1 ? 10 : e == "trl_202_hooktusk" ? 15 : 13;
                if (deck.Count != want) Bad("size12", e + " r" + r + " s" + seed + ": " + deck.Count);
                if (deck.Any(id => !cd.LowPool.Contains(id))) Bad("pool12", e + " r" + r + " s" + seed);
                if (deck.GroupBy(x => x).Any(g => g.Count() > (Legendary(g.Key) ? 1 : 2))) Bad("limit12", e + " r" + r + " s" + seed);
                seen.UnionWith(deck);
            }
            var r3 = decks[2];
            if (r3.Count != (late ? 16 : 17)) Bad("size3", e + " s" + seed + ": " + r3.Count);
            if (r3.Any(id => cd.Round5Only.Contains(id) || cd.Round3Excluded.Contains(id) || Listed(cd.Med, id) == 0)) Bad("eligible3", e + " s" + seed);
            if (r3.GroupBy(x => x).Any(g => g.Count() > Listed(cd.Med, g.Key))) Bad("count3", e + " s" + seed);
            if (cd.Round3Singles && r3.Distinct().Count() != r3.Count) Bad("singles3", e + " s" + seed);
            if (e == "trl_206_jeklik" && r3.Contains("UNG_829")) Bad("sacrifice3", "s" + seed);
            if (decks[3].Count != (late ? 28 : 29) || decks[3].Any(cd.Round5Only.Contains) || !SameBag(decks[3], Expand(cd.Med.Where(c => !cd.Round5Only.Contains(c.Id))))) Bad("round4", e + " s" + seed);
            if (decks[4].Count != 30 || !SameBag(decks[4], Expand(cd.Med))) Bad("round5", e + " s" + seed);
            for (int r = 6; r <= 8; r++)
                if (decks[r - 1].Count != (e == "trl_204_zuljin" ? 31 : 30) || !decks[r - 1].SequenceEqual(Expand(cd.High))) Bad("high", e + " r" + r + " s" + seed);
            for (int r = 1; r <= 8; r++)
                if (!run.BossDeckFor(At(e, r, seed)).SequenceEqual(decks[r - 1])) Bad("same", e + " r" + r + " s" + seed);
        }
        var missing = cd.LowPool.Where(id => !seen.Contains(id)).ToList();
        if (missing.Count > 0) Bad("coverage", e + ": " + string.Join(",", missing));
    }
    string B(string k) => bad.TryGetValue(k, out var l) ? string.Join("; ", l) : "";
    Check("RT3.1 rounds 1-2 (seeds 1-200): 10 and 13 cards (Hooktusk 15), all from the low pool", !bad.ContainsKey("size12") && !bad.ContainsKey("pool12"), B("size12") + B("pool12"));
    Check("RT3.2 rounds 1-2: no non-Legendary over 2 copies, no Legendary over 1", !bad.ContainsKey("limit12"), B("limit12"));
    Check("RT3.3 round 3: 17 cards (Voone, Zul'jin 16) from the med list, no challenge-5-only card, none over its listed count", !bad.ContainsKey("size3") && !bad.ContainsKey("eligible3") && !bad.ContainsKey("count3"),
        B("size3") + B("eligible3") + B("count3"));
    Check("RT3.4 round 3: Jeklik never holds Lakkari Sacrifice (UNG_829); Voone and Malacrass hold no duplicate", !bad.ContainsKey("sacrifice3") && !bad.ContainsKey("singles3"), B("sacrifice3") + B("singles3"));
    Check("RT3.5 round 4: the med list without its challenge-5-only cards (28 Voone, Zul'jin; 29 the others)", !bad.ContainsKey("round4"), B("round4"));
    Check("RT3.6 round 5: the full med list (30)", !bad.ContainsKey("round5"), B("round5"));
    Check("RT3.7 rounds 6-8: the high list in list order (30, Zul'jin 31), every round", !bad.ContainsKey("high"), B("high"));
    Check("RT3.8 the same seed and round give the same deck", !bad.ContainsKey("same"), B("same"));
    Check("RT3.9 over seeds 1-200 every low-pool card of each champion appears in round 1 or 2", !bad.ContainsKey("coverage"), B("coverage"));
    var a = run.BossDeckFor(At("trl_201_zentimo", 3, 1));
    var other = Enumerable.Range(2, 40).Select(seed => run.BossDeckFor(At("trl_201_zentimo", 3, seed))).ToList();
    Check("RT3.10 the draw follows the seed: round 3 decks differ across seeds", other.Any(x => !x.SequenceEqual(a)));
    // The Dungeon Run and the Monster Hunt name no deck rule: their plans keep BossDeckOf (c-retail-loot / c-retail-gil unchanged).
    var diffs = new List<string>();
    foreach (string json in new[] { lootJson, gilJson })
    {
        var other2 = RetailAdventureData.Parse(json, bucketsJson);
        var orun = new RetailRun(other2, new DungeonRun(shared));
        foreach (var c in other2.Classes)
            for (long seed = 1; seed <= 20; seed++)
            {
                var s = orun.NewRun(c.Class, seed);
                for (int w = 0; w < s.Bosses.Count; w++)
                {
                    s.Wins = w;
                    if (!orun.BossDeckFor(s).SequenceEqual(orun.BossDeckOf(orun.CurrentBossRow(s)))) diffs.Add(other2.Id + " " + c.Class + " s" + seed + " r" + (w + 1));
                }
            }
    }
    Check("RT3.11 every LOOT and GIL round's boss deck is BossDeckOf's (no deck rule there)", diffs.Count == 0, string.Join(",", diffs.Take(6)));
});

Console.WriteLine($"RESULT {passes} passed, {failures} failed");
