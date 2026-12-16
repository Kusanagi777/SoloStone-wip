using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Model;

// c-retail-dal: the retail Dalaran Heist (DALARAN 438, Normal mode 5 and Heroic mode 7) rules, data and saves, headless
// (plan docs/superpowers/plans/2026-12-06-dalaran-heist-retail.md).
//   RD1  the shipped run definition (data/retail-adventures/dal-v1.json + buckets.json "The Dalaran Heist") parses, carries the
//        research values and the owner's rulings of 2026-12-05 (Q1-Q14) and 2026-12-06 (F-1..F-15), and validates against the
//        shared encounters (Task 2)
//   RD2  boss content (Task 3): the data validates with no error, every admission lift is used and needed, and the shared data
//        and the LOOT, GIL and TRL files are byte for byte the branch base's
//   RD3  boss decks per level and mode (Task 4): RetailRun.DrawLevelDeck's sizes, limits, modes, order and repeatability for
//        every boss, mode, level and seeds 1-200, every pool card drawn, the named sizes, and BossDeckFor's Heist branch
//   RD4  chapter and Heroic runs and their match plans (Task 8): NewHeistRun, the boss draw, Health, Mana, px powers, global
//        rules, Bolan's plan, the store round trip and Unplayable
//   RD5  picks, Bolan's reward and the tie retry (Task 9)
//   RD6  Bob's tavern visits in the run (Task 10): when, host, boards, hand, the stored visit, its plan and its result
//   RD7  progress, unlock ladders, anomaly, crowns and rewards (Task 11)
//   RD8  the save-key projection (RetailKeys) and the driver's decisions (RetailDriverRules) of the Heist (Task 15)
var shared = Sched9.Load();
string R(string f) => File.ReadAllText(Path.Combine(VerifyPaths.Data, f));
string dalJson = R("retail-adventures/dal-v1.json"), lootJson = R("retail-adventures/loot-v1.json"), gilJson = R("retail-adventures/gil-v1.json");
string trlJson = R("retail-adventures/trl-v1.json"), bucketsJson = R("dungeon-run/reference/buckets.json");
RetailAdventureData Load() => RetailAdventureData.Parse(dalJson, bucketsJson);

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

// The open owner questions the file carries as provisional entries: plan Open O1 loot.weighting (O2's counter readings and
// chunk 1's O15 / O16 pool sizes were ruled by the owner on 2026-12-06, O6 bolan.missingRoom at the close-out: every summon
// waits for room). Lowered as rulings land.
const int OpenQuestions = 1;
string[] classes = { "DRUID", "HUNTER", "MAGE", "PALADIN", "PRIEST", "ROGUE", "SHAMAN", "WARLOCK", "WARRIOR" };
// Research section 1: the guest heroes (client GUEST_HERO) per class.
var guest = new Dictionary<string, (int Id, string Hero)>
{
    ["MAGE"] = (34, "DALA_Rakanishu"), ["SHAMAN"] = (28, "DALA_Vessina"), ["HUNTER"] = (31, "DALA_Barkeye"), ["PRIEST"] = (35, "DALA_Kriziki"),
    ["ROGUE"] = (29, "DALA_Eudora"), ["WARRIOR"] = (27, "DALA_Chu"), ["DRUID"] = (32, "DALA_Squeamlish"), ["WARLOCK"] = (33, "DALA_Tekahn"),
    ["PALADIN"] = (30, "DALA_George"),
};
// Research section 3: deck 1, 2, 3 and Random per class (client DECK rows), the basic power and the HP1 / HP2 counters.
var decks = new Dictionary<string, int[]>
{
    ["DRUID"] = new[] { 1947, 1948, 1949, 1982 }, ["HUNTER"] = new[] { 1959, 1957, 1958, 1981 }, ["MAGE"] = new[] { 1966, 1965, 1967, 1979 },
    ["PALADIN"] = new[] { 1950, 1951, 1952, 1983 }, ["PRIEST"] = new[] { 1953, 1960, 1961, 1984 }, ["ROGUE"] = new[] { 1963, 1962, 1974, 1985 },
    ["SHAMAN"] = new[] { 1969, 1968, 1970, 1986 }, ["WARLOCK"] = new[] { 1973, 1971, 1972, 1987 }, ["WARRIOR"] = new[] { 1955, 1954, 1956, 1988 },
};
var basic = new Dictionary<string, string>
{
    ["DRUID"] = "HERO_06bp", ["HUNTER"] = "HERO_05bp", ["MAGE"] = "HERO_08bp", ["PALADIN"] = "HERO_04bp", ["PRIEST"] = "HERO_09bp",
    ["ROGUE"] = "HERO_03bp", ["SHAMAN"] = "HERO_02bp", ["WARLOCK"] = "HERO_07bp", ["WARRIOR"] = "HERO_01bp",
};
var unlocks = new Dictionary<string, (int, int, int, int)>
{
    ["DRUID"] = (314, 15, 315, 25), ["HUNTER"] = (316, 15, 317, 50), ["MAGE"] = (318, 25, 319, 25), ["PALADIN"] = (320, 10, 321, 25),
    ["PRIEST"] = (322, 50, 323, 50), ["ROGUE"] = (324, 25, 325, 100), ["SHAMAN"] = (326, 25, 327, 25), ["WARLOCK"] = (328, 25, 329, 50),
    ["WARRIOR"] = (330, 100, 331, 50),
};
// Research section 1: per chapter (wing, twist, Normal / Heroic scenario) and the size of each level's pool.
var chapterRows = new (int Wing, string Twist, int Scenario, int Heroic, int[] Pools)[]
{
    (1664, "DALA_829", 3005, 3328, new[] { 4, 10, 10, 16, 15, 13, 11, 2 }),
    (2213, "DALA_832", 3188, 3329, new[] { 3, 8, 9, 14, 12, 13, 12, 5 }),
    (2214, "DALA_833", 3189, 3330, new[] { 3, 10, 11, 14, 15, 14, 11, 2 }),
    (2215, "DALA_831", 3190, 3331, new[] { 4, 10, 10, 19, 16, 12, 11, 2 }),
    (2216, "DALA_830", 3191, 3332, new[] { 5, 10, 9, 14, 15, 19, 13, 8, 1, 1, 1, 1 }),
};

// The client's DECK rows (data/dungeon-run/reference/client-tables.json DECK_CARD, in nextCardId order).
var deckRows = new Dictionary<int, List<string>>();
using (var doc = JsonDocument.Parse(R("dungeon-run/reference/client-tables.json")))
{
    var rows = doc.RootElement.GetProperty("tables").GetProperty("DECK_CARD").EnumerateArray()
        .Select(r => (Id: r.GetProperty("ID").GetInt32(), Next: r.GetProperty("nextCardId").GetInt32(), Deck: r.GetProperty("deckId").GetInt32(),
            Card: r.GetProperty("cardId_card").GetString()))
        .Where(r => r.Deck >= 1947 && r.Deck <= 1988).ToList();
    foreach (var g in rows.GroupBy(r => r.Deck))
    {
        var byId = g.ToDictionary(r => r.Id);
        var nexts = new HashSet<int>(g.Select(r => r.Next));
        var head = g.Single(r => !nexts.Contains(r.Id));
        var list = new List<string>();
        for (var r = head; ; r = byId[r.Next]) { list.Add(r.Card); if (!byId.ContainsKey(r.Next)) break; }
        deckRows[g.Key] = list;
    }
}

// ------------------------------------------------------------ RD1 the run definition
Guard("RD1", () =>
{
    var d = Load();
    Note("dal-v1.json: " + d.Classes.Count + " classes, " + d.Chapters.Count + " chapters, " + d.Rounds.Count + " rounds, " + d.LevelDecks.Count + " level decks, "
        + d.Buckets.Count + " buckets, " + d.TreasurePools.Sum(p => p.Value.Count) + " pool entries, " + d.Sources.Count + " sources, " + d.SourceRefs.Count + " source references");
    var h = d.Heroic;
    Check("RD1.1 identity: DALARAN 438, Normal mode 5 / AdventureData 1169 / card back 168 / keys ..._DALARAN; Heroic mode 7 / 1247 / 169 / ..._DALARAN_HEROIC; encounters of provenance DALA; Heroic gate chapter-normal-won",
        d.Id == "DALARAN" && d.AdventureDbId == 438 && d.ModeId == 5 && d.AdventureDataId == 1169 && d.BossCardBack == 168 && d.EncounterProvenance == "DALA"
            && d.ServerKeyName(5) == "ADVENTURE_DATA_SERVER_DALARAN" && d.ClientKeyName(5) == "ADVENTURE_DATA_CLIENT_DALARAN"
            && h != null && h.ModeId == 7 && h.AdventureDataId == 1247 && h.BossCardBack == 169 && d.IsHeroicMode(7) && !d.IsHeroicMode(5)
            && d.ServerKeyName(7) == "ADVENTURE_DATA_SERVER_DALARAN_HEROIC" && d.ClientKeyName(7) == "ADVENTURE_DATA_CLIENT_DALARAN_HEROIC"
            && h.Gate == RetailAdventureData.GateChapterNormalWon,
        d.ServerKeyName(5) + "/" + d.ClientKeyName(5) + " " + d.ServerKeyName(7) + "/" + d.ClientKeyName(7));
    var loot = RetailAdventureData.Parse(lootJson, bucketsJson);
    Check("RD1.2 nine classes in the client's sort order, each its guest hero (GUEST_HERO 27-35) and loot-v1.json's TAG_CLASS",
        d.Classes.Select(c => c.Class).SequenceEqual(classes)
            && d.Classes.All(c => c.Hero == guest[c.Class].Hero && c.GuestHero == guest[c.Class].Id && c.TagClass == loot.FindClass(c.Class).TagClass),
        string.Join(",", d.Classes.Select(c => c.Class + ":" + c.Hero + ":" + c.GuestHero)));
    var badDecks = new List<string>();
    foreach (var c in d.Classes)
    {
        var want = decks[c.Class];
        if (!c.Decks.Select(x => x.DeckId).SequenceEqual(want) || !c.Decks.Select(x => x.BossWins).SequenceEqual(new[] { 0, 5, 10, 15 })
            || !c.Decks.Select(x => x.Sort).SequenceEqual(new[] { 0, 1, 2, 3 })) badDecks.Add(c.Class + " order");
        for (int i = 0; i < 3; i++)
        {
            var row = deckRows[want[i]].Select(id => id == "CORE_EX1_160" ? "EX1_160" : id == "CORE_WON_096" ? "LOE_023" : id).ToList();
            if (!c.Decks[i].Cards.SequenceEqual(row) || c.Decks[i].Generator != null) badDecks.Add(c.Class + " deck " + want[i]);
        }
        var random = c.Decks[3];
        var g = shared.FindDeck(random.Generator ?? "");
        if (random.Generator != "heist_" + c.Class.ToLowerInvariant() + "_random" || random.Cards.Count != 0 || g == null || !g.IsGenerated)
            badDecks.Add(c.Class + " random");
        if (!c.Starter.SequenceEqual(c.Decks[0].Cards)) badDecks.Add(c.Class + " starter");
        if (c.Decks.Skip(1).Any(x => x.Subkey != c.Decks[1].Subkey || x.Subkey == 0) || c.Decks[0].Subkey != 0) badDecks.Add(c.Class + " subkey");
    }
    var all = d.Classes.SelectMany(c => c.Decks).SelectMany(x => x.Cards).ToList();
    Check("RD1.3 four decks per class in research section 3's order (1947-1988), BossWins 0/5/10/15 on the class's BOSS_WINS subkey, decks 1-3 the client DECK rows with EX1_160 / LOE_023 for the CORE_ copies, the Random deck the shared generator heist_<class>_random",
        badDecks.Count == 0 && all.All(id => !id.StartsWith("CORE_", StringComparison.Ordinal))
            && d.FindClass("DRUID").Decks[1].Cards.Contains("EX1_160") && d.FindClass("WARLOCK").Decks[1].Cards.Contains("LOE_023"),
        string.Join(",", badDecks));
    var badPowers = d.Classes.Where(c =>
    {
        var u = unlocks[c.Class];
        string title = c.Class.Substring(0, 1) + c.Class.Substring(1).ToLowerInvariant();
        string engine = loot.FindClass(c.Class).Power;
        return c.Power != engine || c.ClientPower != basic[c.Class] || c.Powers.Count != 3
            || c.Powers[0].Power != engine || c.Powers[0].ClientPower != basic[c.Class] || c.Powers[0].Subkey != 0 || c.Powers[0].Value != 0
            || c.Powers[1].Power != "DALA_" + title + "_HP1" || c.Powers[1].Subkey != u.Item1 || c.Powers[1].Value != u.Item2 || c.Powers[1].Counter == null
            || c.Powers[2].Power != "DALA_" + title + "_HP2" || c.Powers[2].Subkey != u.Item3 || c.Powers[2].Value != u.Item4 || c.Powers[2].Counter == null;
    }).Select(c => c.Class).ToList();
    Check("RD1.4 powers: the basic power free (subkey 0; the engine's power as loot-v1.json, the client's HERO_xxbp beside it: owner 2026-12-06 O17), DALA_<Class>_HP1 / HP2 on subkeys 314-331 at research section 3's values; 18 counters, each with a reading",
        badPowers.Count == 0 && d.Counters.Count == 18 && d.Classes.SelectMany(c => c.Powers).Where(p => p.Subkey != 0).Select(p => p.Counter).Distinct().Count() == 18
            && d.Counters.Values.All(x => !string.IsNullOrEmpty(x.Reading)),
        string.Join(",", badPowers));

    var dala = shared.Bosses.Where(b => b.IsEncounter && b.Provenance == "DALA").Select(b => b.Id).ToList();
    var inLevels = new HashSet<string>(d.Chapters.SelectMany(c => c.Levels.Values).SelectMany(l => l));
    var badChapters = new List<string>();
    for (int i = 0; i < 5; i++)
    {
        var c = d.ChapterAt(i + 1);
        var w = chapterRows[i];
        if (c == null || c.Wing != w.Wing || c.Twist != w.Twist || c.Scenario != w.Scenario || c.HeroicScenario != w.Heroic || c.Rounds != w.Pools.Length
            || !Enumerable.Range(1, c.Rounds).Select(r => c.Levels[r].Count).SequenceEqual(w.Pools))
            badChapters.Add((i + 1) + ":" + (c == null ? "none" : string.Join("/", c.Levels.OrderBy(l => l.Key).Select(l => l.Value.Count))));
    }
    var v = d.ChapterAt(5);
    var bolanAt = d.Chapters.SelectMany(c => c.Levels.Where(l => l.Value.Contains("dala_75_bolan")).Select(l => c.Chapter + "/" + l.Key)).ToList();
    Check("RD1.5 five chapters (wings 1664, 2213-2216, twists, scenarios, 8 x4 and 12 rounds) with research section 1's level pool sizes; Chapter V rounds 9-12 Norroa, Vargoth, Kalecgos, Khadgar; Bolan only in V/5 and V/6; all 74 DALA encounters in some level",
        d.HasChapters && d.Chapters.Count == 5 && badChapters.Count == 0
            && v.Levels[9].SequenceEqual(new[] { "dala_43_norroa" }) && v.Levels[10].SequenceEqual(new[] { "dala_67_vargoth" })
            && v.Levels[11].SequenceEqual(new[] { "dala_69_kalec" }) && v.Levels[12].SequenceEqual(new[] { "dala_60_khadgar" })
            && bolanAt.SequenceEqual(new[] { "5/5", "5/6" }) && dala.Count == 74 && dala.All(inLevels.Contains) && inLevels.Count == 75,
        string.Join(" ", badChapters) + " bolan " + string.Join(",", bolanAt) + " missing " + string.Join(",", dala.Where(id => !inLevels.Contains(id))));

    var picks = d.Picks.Select(p => p.AfterRound + ":" + p.Kind + ":" + p.Pool).ToList();
    var wantPicks = new[] { "1:passive:passives", "3:treasure:treasures", "5:passive:passives", "7:treasure:treasures",
        "8:treasure:treasures", "9:treasure:treasures", "10:treasure:treasures", "11:treasure:treasures" };
    var treasures = d.TreasurePools["treasures"];
    var passives = d.TreasurePools["passives"];
    Check("RD1.6 Health 10 / +5; boss Health printed; boss Mana +1/+2/+3 in rounds 6/7/8 and +3 in 9-12; the eight picks (passives after 1 and 5, treasures after 3, 7 and 8-11); 29 treasures (card), 29 passives with DALA_740 (owner 2026-12-06); 108 buckets, 12 per class; tie retry reshuffled; offers 3 distinct unowned; uniform draw without repeats",
        d.Health.Start == 10 && d.Health.PerWin == 5 && d.BossHealthRule == RetailAdventureData.HealthPrinted && d.Rounds.Count == 12
            && d.Rounds.Select(r => r.BossManaBonus).SequenceEqual(new[] { 0, 0, 0, 0, 0, 1, 2, 3, 3, 3, 3, 3 }) && d.Rounds.All(r => r.Pool.Count == 0)
            && picks.SequenceEqual(wantPicks) && treasures.Count == 29 && treasures.All(t => t.Card) && passives.Count == 29 && passives.All(t => !t.Card)
            && passives.Any(t => t.Id == "DALA_740") && treasures.Select(t => t.Id).Distinct().Count() == 29 && passives.Select(t => t.Id).Distinct().Count() == 29
            && d.Buckets.Count == 108 && classes.All(c => d.BucketsOf(c).Count() == 12) && d.Tie == RetailAdventureData.TieRetry
            && d.TieDeal == RetailAdventureData.TieDealReshuffle && d.TreasureOffer.Options == 3 && d.TreasureOffer.Distinct && d.TreasureOffer.ExcludeOwned
            && d.Loot.Weighting == RetailAdventureData.WeightingSynergy && d.Loot.DistinctBuckets && d.Loot.Duplicates
            && d.BossDrawWeighting == "uniform" && !d.BossesRepeat,
        string.Join(",", picks));

    int Copies(List<RetailDeckCard> l) => l.Sum(x => x.Count);
    bool Has(string boss, string id, int n, bool heroic = false) =>
        d.LevelDecks.TryGetValue(boss, out var x) && (heroic ? x.Heroic : x.Normal).Where(c => c.Id == id).Sum(c => c.Count) == n;
    bool Same(RetailLevelDeck x) => x.Normal.Select(c => c.Id + "x" + c.Count).OrderBy(s => s, StringComparer.Ordinal)
        .SequenceEqual(x.Heroic.Select(c => c.Id + "x" + c.Count).OrderBy(s => s, StringComparer.Ordinal));
    var same = d.LevelDecks.Where(p => Same(p.Value)).Select(p => p.Key).OrderBy(s => s, StringComparer.Ordinal).ToList();
    var ld = d.LevelDecks;
    var retail = new (string Boss, string Id, int Count, bool Heroic)[]
    {
        ("dala_07_belnaara", "KAR_037", 1, false), ("dala_11_noz", "GVG_088", 2, false), ("dala_11_noz", "GVG_112", 1, false),
        ("dala_28_xurios", "GVG_122", 1, false), ("dala_28_xurios", "ICC_086", 1, false), ("dala_42_pogo", "GVG_016", 2, false),
        ("dala_47_lavanthor", "EX1_614", 1, false), ("dala_57_gallywix", "GVG_016", 2, false), ("dala_64_biggs", "GVG_065", 2, false),
        ("dala_04_kaye", "GVG_077", 1, false), ("dala_04_kaye", "GVG_016", 1, false), ("dala_22_bae_chao", "GVG_016", 1, false),
        ("dala_14_tierra", "BRMA01_3", 1, false), ("dala_34_carousel", "GIL_130", 1, false), ("dala_73_hesutu", "DAL_742", 1, false),
        ("dala_01_chomper", "EX1_160", 1, false), ("dala_31_timothy", "PRO_001", 1, false), ("dala_31_timothy", "KAR_096", 1, false),
        ("dala_66_marei", "EX1_614", 1, true),
    };
    var missingRetail = retail.Where(r => !Has(r.Boss, r.Id, r.Count, r.Heroic)).Select(r => r.Boss + ":" + r.Id).ToList();
    Check("RD1.7 levelDecks: the 74 DALA encounters (not Bolan), 48 lists and 26 pools (Open O13); only Whirt and Wendy the same in both modes; Khadgar 40/40, Kalecgos 40, Norroa 35, Vargoth 35, Timothy 25; Heroic Fountain Golem 29, Sael'orn 27, Anarii 31, Kazamon 31; every research section 2b retail card on its boss",
        ld.Count == 74 && dala.All(ld.ContainsKey) && !ld.ContainsKey("dala_75_bolan")
            && ld.Values.Count(x => x.Kind == RetailAdventureData.DeckList) == 48 && ld.Values.Count(x => x.Kind == RetailAdventureData.DeckPool) == 26
            && same.SequenceEqual(new[] { "dala_16_wendy", "dala_21_whirt" })
            && Copies(ld["dala_60_khadgar"].Normal) == 40 && Copies(ld["dala_60_khadgar"].Heroic) == 40 && Copies(ld["dala_69_kalec"].Normal) == 40
            && Copies(ld["dala_43_norroa"].Normal) == 35 && Copies(ld["dala_67_vargoth"].Normal) == 35 && Copies(ld["dala_31_timothy"].Normal) == 25
            && Copies(ld["dala_26_fountain_golem"].Heroic) == 29 && Copies(ld["dala_61_saelorn"].Heroic) == 27
            && Copies(ld["dala_71_anarii"].Heroic) == 31 && Copies(ld["dala_72_kazamon"].Heroic) == 31
            && ld.Values.Where(x => x.Kind == RetailAdventureData.DeckList).All(x => x.PoolSizes.Count == 0)
            && ld.Values.Where(x => x.Kind == RetailAdventureData.DeckPool).All(x => x.PoolSizes.Count > 0)
            && ld["dala_16_wendy"].PoolSizes[1] == 10 && ld["dala_16_wendy"].PoolSizes[2] == 15 && ld["dala_04_kaye"].PoolSizes[4] == 25
            && ld["dala_02_awilo"].SizeOverrides.Count == 1 && ld["dala_02_awilo"].SizeOverrides[4] == 20 && missingRetail.Count == 0
            && d.LevelSizes.OrderBy(p => p.Key).Select(p => p.Key + ":" + p.Value).SequenceEqual(new[] { "1:10", "2:15", "3:20", "4:25", "5:25" }),
        "same " + string.Join(",", same) + " missing " + string.Join(",", missingRetail));

    var px = h.BossPowers;
    var badPx = px.Where(p => !(shared.Bosses.FirstOrDefault(b => b.Id == p.Key) is DungeonRunBoss b) || b.Power + "x" != p.Value
        || !System.Text.RegularExpressions.Regex.IsMatch(p.Value, @"^DALA_BOSS_\d+px$")).Select(p => p.Key + ":" + p.Value).ToList();
    Check("RD1.8 47 Heroic px powers, each on the boss whose Normal power is DALA_BOSS_NNp",
        px.Count == 47 && px.Values.Distinct().Count() == 47 && badPx.Count == 0, string.Join(",", badPx));

    var t = d.Tavern;
    var zero = new[] { "DALA_902", "DALA_909", "DALA_911", "DALA_912" };
    var needs = new Dictionary<string, string>
    {
        ["DALA_901"] = "host-minion", ["DALA_906"] = "host-minion", ["DALA_902"] = "friendly-minion", ["DALA_905"] = "friendly-minion",
        ["DALA_908"] = "friendly-minion", ["DALA_913"] = "friendly-minion", ["DALA_910"] = "friendly-minion", ["DALA_909"] = "friendly-minion",
        ["DALA_911"] = "deck-spell", ["DALA_914"] = "deck-spell",
    };
    var b0 = d.Bolan;
    string Q(RetailQuest q) => q.Enchantment + "|" + q.Kind + "|" + string.Join(";", q.Schedule.Select(s => s.Turn + ":" + (s.Card ?? s.Pool) + "x" + s.Count + "@" + s.Side))
        + "|" + string.Join(",", q.KillAll) + "|" + q.Escort + "|" + q.SurviveUntilPlayerTurn;
    var wantQuests = new[]
    {
        "DALA_BOSS_75e2|murloc|1:random-murlocx2@boss;2:random-murlocx2@boss;3:random-murlocx2@boss;4:random-murlocx2@boss;5:random-murlocx2@boss;6:UNG_942tx1@boss|UNG_942t||0",
        "DALA_BOSS_75e5|gnoll|1:NEW1_040tx2@boss;2:NEW1_040x1@boss|NEW1_040||0",
        "DALA_BOSS_75e1|bear|1:CS2_125x1@boss;3:TRL_550x1@boss|CS2_125,TRL_550||0",
        "DALA_BOSS_75e3|turtle|1:CS2_119x1@player;2:EX1_534tx1@boss;3:UNG_086x1@boss|EX1_534t,UNG_086|CS2_119|6",
        "DALA_BOSS_75e4|plants|1:UNG_843x1@boss;2:UNG_843x1@boss;3:UNG_843x1@boss;4:UNG_843x1@boss|UNG_843||0",
    };
    var rewards = new[] { "DALA_715", "DALA_701", "DALA_725", "DALA_729", "DALA_718", "DALA_721", "DALA_709", "DALA_703", "DALA_719", "DALA_727", "DALA_722" };
    var bolanRow = d.ExtraEncounters.SingleOrDefault();
    Check("RD1.9 anomaly: the 17 of DALA_850-867 without DALA_857, default DALA_850, rolled at chapter select, modes 5 and 7; tavern after rounds 3 and 5, 2 Gold, 4 cards, boards 4 / 4, scenarios 3236 / 3359, Bob DALA_BOSS_99h (16 names) and Bartendotron DALA_BOSS_98h 1 in 10 MECH (3 names), 40 Health, the 14 cards at the Q6 costs with F-1's needs, flagged; Bolan Immune with the five quests, 3 of the 11 rewards (all treasures), flagged, his retail-only row",
        d.Anomaly.Pool.Count == 17 && !d.Anomaly.Pool.Contains("DALA_857")
            && d.Anomaly.Pool.SequenceEqual(Enumerable.Range(850, 18).Where(n => n != 857).Select(n => "DALA_" + n))
            && d.Anomaly.Default == "DALA_850" && d.Anomaly.Roll == "chapter-select" && d.Anomaly.Modes.SequenceEqual(new[] { 5, 7 })
            && t.AfterRounds.SequenceEqual(new[] { 3, 5 }) && t.Gold == 2 && t.Hand == 4 && t.PlayerBoard == 4 && t.HostBoard == 4
            && t.Scenario == 3236 && t.HeroicScenario == 3359 && t.Flag == RetailAdventureData.FlagSoloStone
            && t.Bob.Hero == "DALA_BOSS_99h" && t.Bob.Health == 40 && t.Bob.Names.Count == 16 && t.Bob.ChanceDenominator == 0
            && t.Bartendotron.Hero == "DALA_BOSS_98h" && t.Bartendotron.Health == 40 && t.Bartendotron.ChanceNumerator == 1
            && t.Bartendotron.ChanceDenominator == 10 && t.Bartendotron.Tribe == "MECH" && t.Bartendotron.Names.Count == 3
            && t.Cards.Select(c => c.Id).SequenceEqual(Enumerable.Range(901, 14).Select(n => "DALA_" + n))
            && t.Cards.All(c => c.Cost == (zero.Contains(c.Id) ? 0 : 1) && c.Needs == (needs.TryGetValue(c.Id, out var nd) ? nd : null))
            && b0.Encounter == "dala_75_bolan" && b0.Immune && b0.Flag == RetailAdventureData.FlagSoloStone && b0.Quests.Select(Q).SequenceEqual(wantQuests)
            && b0.Rewards.SequenceEqual(rewards) && b0.RewardOptions == 3 && b0.Rewards.All(id => treasures.Any(x => x.Id == id))
            && bolanRow != null && bolanRow.Id == "dala_75_bolan" && bolanRow.HeroCard == "DALA_BOSS_75h" && bolanRow.Power == "DALA_BOSS_75p"
            && bolanRow.Deck == null && bolanRow.Provenance == "DALA" && d.Encounter("dala_75_bolan", shared) == bolanRow
            && d.Encounter("dala_21_whirt", shared)?.Id == "dala_21_whirt",
        string.Join(" / ", b0.Quests.Select(Q).Where(q => !wantQuests.Contains(q))));

    var owed = d.Rewards.Owed;
    var ros = owed.Where(o => o.Condition == RetailAdventureData.BossWon).ToList();
    Check("RD1.10 rewards: crowns per chapter; card back 168 Prize of Shadows (Normal) and 169 Got Away with It! (Heroic) on all-chapters-won; owed 5 x 3 Rise of Shadows (boss 5 won, Normal, per chapter), 1 Golden Classic (all chapters, Normal), golden Zayle DAL_800 (owned-all-chapters)",
        d.Rewards.CrownPerChapter && !d.Rewards.CrownPerClass
            && d.Rewards.CardBack.Id == 168 && d.Rewards.CardBack.Name == "Prize of Shadows" && d.Rewards.CardBack.Condition == RetailAdventureData.AllChaptersWon
            && h.CardBack.Id == 169 && h.CardBack.Name == "Got Away with It!" && h.CardBack.Condition == RetailAdventureData.AllChaptersWon
            && owed.Count == 7 && ros.Count == 5 && ros.Select(o => o.Chapter).SequenceEqual(new[] { 1, 2, 3, 4, 5 })
            && ros.All(o => o.Id == "dal-ch" + o.Chapter + "-ros" && o.Kind == "pack" && o.Set == "Rise of Shadows" && o.Count == 3 && o.Round == 5 && o.Mode == 5)
            && owed.Any(o => o.Id == "dal-golden-classic" && o.Set == "Golden Classic" && o.Count == 1 && o.Condition == RetailAdventureData.AllChaptersWon && o.Mode == 5)
            && owed.Any(o => o.Id == "dal-golden-zayle" && o.Kind == "golden-card" && o.Card == "DAL_800" && o.Condition == RetailAdventureData.OwnedAllChapters),
        string.Join(",", owed.Select(o => o.Id)));

    var unresolved = d.SourceRefs.Where(r => r.Value == null || !d.Sources.ContainsKey(r.Value)).Select(r => r.Key + "->" + r.Value).ToList();
    Check("RD1.11 provisional entries equal the open questions (" + OpenQuestions + ": loot.weighting); every source reference resolves to a URL, a client row or an owner ruling",
        d.Provisional.Count == OpenQuestions
            && d.Provisional.Select(p => p.Path).SequenceEqual(new[] { "loot.weighting" })
            && unresolved.Count == 0 && d.Sources.Values.All(RetailAdventureValidator.IsSource),
        string.Join(" | ", d.Provisional.Select(p => p.Path)) + " " + string.Join("; ", unresolved));

    // RD1.13 negatives, each on its own in-memory copy; LOOT, GIL and TRL validate as their own suites pin (no error).
    var bad1 = Load();
    bad1.ChapterAt(2).Levels[3].Add("dala_99_none");
    var e1 = RetailAdventureValidator.Validate(bad1, shared, _ => true);
    Check("RD1.13a a chapter level naming dala_99_none gives an error containing it", e1.Any(e => e.StartsWith("chapter 2 level 3: dala_99_none", StringComparison.Ordinal)),
        string.Join(" | ", e1.Where(e => e.Contains("dala_99"))));
    var bad2 = Load();
    bad2.Tavern.Cards[0].Cost = 2;
    var e2 = RetailAdventureValidator.Validate(bad2, shared, _ => true);
    Check("RD1.13b a tavern card at cost 2 gives an error", e2.Any(e => e == "tavern: DALA_901 costs 2, not 0 or 1"), string.Join(" | ", e2.Where(e => e.StartsWith("tavern"))));
    var others = new[] { ("LOOT", lootJson), ("GIL", gilJson), ("TRL", trlJson) }
        .Select(x => (x.Item1, Errors: RetailAdventureValidator.Validate(RetailAdventureData.Parse(x.Item2, bucketsJson), shared, _ => true))).ToList();
    Check("RD1.13c LOOT, GIL and TRL data parse and validate with no error, and carry none of the chapter keys",
        others.All(x => x.Errors.Count == 0) && new[] { lootJson, gilJson, trlJson }.Select(j => RetailAdventureData.Parse(j, bucketsJson))
            .All(x => !x.HasChapters && x.Heroic == null && x.LevelDecks.Count == 0 && x.Tavern == null && x.Bolan == null && x.Anomaly == null
                && x.ExtraEncounters.Count == 0 && x.Counters.Count == 0 && x.Provenance == null && x.SaveKeys == null
                && x.ServerKeyName(x.ModeId) == "ADVENTURE_DATA_SERVER_" + x.Id && x.ClientKeyName(x.ModeId) == "ADVENTURE_DATA_CLIENT_" + x.Id),
        string.Join(" | ", others.Select(x => x.Item1 + ": " + string.Join("; ", x.Errors.Take(3)))));
});

// ------------------------------------------------------------ RD2 boss content (Task 3)
Guard("RD2", () =>
{
    var d = Load();
    var errors = RetailAdventureValidator.Validate(d, shared, _ => true);
    Check("RD2.1 Validate (clientKnows _ => true) reports no error: the 47 px powers and BRMA01_3 scripted, the refused list cards lifted, the pool sizes of owner 2026-12-06 O15 / O16, the basic powers mapped (O17)",
        errors.Count == 0, errors.Count + ": " + string.Join(" | ", errors.Take(8)));

    // Every lift is used (a card of a level deck or a Heroic boss power) and scoped to the boss; the px powers are all lifted;
    // a lift is needed or a px power: without the lifts, the not-admitted errors name exactly the lifted cards that are not px.
    var used = new HashSet<string>(d.LevelDecks.Values.SelectMany(x => x.Normal.Concat(x.Heroic)).Select(x => x.Id).Concat(d.Heroic.BossPowers.Values), StringComparer.Ordinal);
    var lifts = d.AdmissionLifts.Select(l => l.Id).ToList();
    var unused = lifts.Where(id => !used.Contains(id)).ToList();
    var bare = Load();
    bare.AdmissionLifts.Clear();
    var refused = RetailAdventureValidator.Validate(bare, shared, _ => true)
        .Select(e => System.Text.RegularExpressions.Regex.Match(e, @": (\S+) is not admitted for a boss ")).Where(m => m.Success).Select(m => m.Groups[1].Value)
        .Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
    var pxLifts = d.Heroic.BossPowers.Values.OrderBy(x => x, StringComparer.Ordinal).ToList();
    var otherLifts = lifts.Where(id => !pxLifts.Contains(id)).OrderBy(x => x, StringComparer.Ordinal).ToList();
    Check("RD2.2 every admission lift is a boss lift used by a level deck or a Heroic boss power; the 47 px powers are lifted; the other lifts are exactly the list cards the combined mode's table refuses for a boss",
        unused.Count == 0 && d.AdmissionLifts.All(l => l.Scope == RetailAdventureData.LiftBoss) && pxLifts.Count == 47 && pxLifts.All(lifts.Contains)
            && lifts.Distinct().Count() == lifts.Count && refused.Where(id => !pxLifts.Contains(id)).SequenceEqual(otherLifts),
        "unused " + string.Join(",", unused) + "; refused without lifts " + string.Join(",", refused.Where(id => !pxLifts.Contains(id))) + "; lifted " + string.Join(",", otherLifts));

    // encounters-v1.json: the branch base's bytes with Tierra's row holding Dark Iron Bouncer (BRMA01_3, scripted for the retail Heist; combined-mode move, plan 2026-12-06 Task 14).
    // The branch base's bytes (wip/retail-dal 669d3d5), line ends normalized: the combined mode's data and the other retail files.
    var baseHashes = new Dictionary<string, string>
    {
        ["dungeon-run/catalog-v1.json"] = "bb6d82a90fbd5ce890764a249790770b65d90e3bf530923b6c85b74bf1a2474a",
        ["dungeon-run/encounters-v1.json"] = "8d1510c16d249dd146c27bdfa38115954d04b1988d47089620b0bd51fbefa1c1",
        ["dungeon-run/pool-v1.json"] = "a7c7a59a6b39b8344e884306454c93dd7ac092c22e2189a1a0fde8e31c0100d2",
        ["dungeon-run/run-v1.json"] = "06aff301eb5cc86521ccf0e6b223d23f582f4f8a16222343fbf50457c8d11d7a",
        ["dungeon-run/schedule-v1.json"] = "14f12e5026316ed75e625551ce3f280b21f8bbaab7b3dd9a38114851f71b2266", // step 9's known misses (#18, owner 2026-12-16): acts-v4h/v4t draw, act II bundles, stamp-4 mana cap
        ["dungeon-run/tavern-v1.json"] = "82e90c87679c8e306c5e0f491c7401adff5921c53cac39db06cb59028dcf03ae",
        ["retail-adventures/loot-v1.json"] = "9b15b16b634b90130759d19b10f176bf736f4def47a99a6e8105c72c634cd32a",
        ["retail-adventures/gil-v1.json"] = "a315cf8db3bc7399a5a6cb793b2552b2e001dc8868cbc9778071512adde51045",
        ["retail-adventures/trl-v1.json"] = "f2fc8614b4e70a961a1bfc5d533f350cd84dea079d0eb0be91557eb355659d78",
    };
    string Sha(string f)
    {
        var bytes = File.ReadAllBytes(Path.Combine(VerifyPaths.Data, f)).Where(b => b != (byte)'\r').ToArray();
        return string.Concat(System.Security.Cryptography.SHA256.HashData(bytes).Select(b => b.ToString("x2")));
    }
    // Files the combined Wild run added later (2026-12-13) are new data, not changes to the branch base's files.
    var wildAdded = new HashSet<string>(StringComparer.Ordinal) { "dungeon-run/catalog-wild-v1.json", "dungeon-run/content-wild-v1.json", "dungeon-run/decks-wild-v1.json",
        "dungeon-run/meta-recipes-v1.json", "dungeon-run/retail-unlocks-v1.json", "dungeon-run/rewards-v1.json", "dungeon-run/wild-exclusions-v1.json" };
    var files = Directory.GetFiles(Path.Combine(VerifyPaths.Data, "dungeon-run"), "*.json").Select(f => "dungeon-run/" + Path.GetFileName(f)).Where(f => !wildAdded.Contains(f))
        .Concat(new[] { "retail-adventures/loot-v1.json", "retail-adventures/gil-v1.json", "retail-adventures/trl-v1.json" }).OrderBy(f => f, StringComparer.Ordinal).ToList();
    var changed = files.Where(f => !baseHashes.TryGetValue(f, out var want) || Sha(f) != want).ToList();
    Check("RD2.3 data/dungeon-run/*.json, loot-v1.json, gil-v1.json and trl-v1.json are the branch base's bytes (SHA-256; encounters-v1.json: but for Tierra's Dark Iron Bouncer)",
        changed.Count == 0 && files.Count == baseHashes.Count, string.Join(",", changed));
});

// ------------------------------------------------------------ RD3 boss decks per level and mode (Task 4)
Guard("RD3", () =>
{
    var d = Load();
    var rounds = new Dictionary<string, SortedSet<int>>(StringComparer.Ordinal);
    foreach (var ch in d.Chapters)
        foreach (var level in ch.Levels)
            foreach (var id in level.Value)
                (rounds.TryGetValue(id, out var set) ? set : rounds[id] = new SortedSet<int>()).Add(level.Key);
    int Total(List<RetailDeckCard> list) => list.Sum(x => x.Count);
    var bad = new List<string>();
    var missing = new List<string>();
    int decks = 0;
    foreach (var (boss, ld) in d.LevelDecks.OrderBy(x => x.Key, StringComparer.Ordinal))
        foreach (bool heroic in new[] { false, true })
            foreach (int round in rounds[boss])
            {
                var list = heroic ? ld.Heroic : ld.Normal;
                var other = (heroic ? ld.Normal : ld.Heroic).Select(x => x.Id).Except(list.Select(x => x.Id)).ToHashSet(StringComparer.Ordinal);
                bool pool = ld.Kind == RetailAdventureData.DeckPool;
                int want = pool ? (ld.SizeOverrides.TryGetValue(round, out int o) ? o : ld.PoolSizes[round])
                    : d.LevelSizes.TryGetValue(round, out int s) && Total(list) > s ? s : Total(list);
                bool extended = pool && list.Sum(x => RetailRun.PoolLimit(x, extended: false)) < want;
                var seen = new HashSet<string>(StringComparer.Ordinal);
                string at = boss + (heroic ? " Heroic" : " Normal") + " L" + round;
                for (int seed = 1; seed <= 200; seed++)
                {
                    var deck = RetailRun.DrawLevelDeck(ld, d.LevelSizes, heroic, round, seed);
                    decks++;
                    seen.UnionWith(deck);
                    if (deck.Count != want) bad.Add(at + " seed " + seed + ": " + deck.Count + " cards, not " + want);
                    foreach (var g in deck.GroupBy(x => x, StringComparer.Ordinal))
                    {
                        var card = list.FirstOrDefault(x => x.Id == g.Key);
                        int limit = card == null ? 0 : pool ? RetailRun.PoolLimit(card, extended) : card.Count;
                        if (card == null || g.Count() > limit) bad.Add(at + " seed " + seed + ": " + g.Key + " x" + g.Count() + " (limit " + limit + ")");
                        if (other.Contains(g.Key)) bad.Add(at + " seed " + seed + ": " + g.Key + " is the other mode's only");
                    }
                    if (!deck.SequenceEqual(RetailRun.DrawLevelDeck(ld, d.LevelSizes, heroic, round, seed))) bad.Add(at + " seed " + seed + ": not repeatable");
                    var order = list.Select(x => x.Id).ToList();
                    if (!deck.Select(x => order.IndexOf(x)).Zip(deck.Skip(1).Select(x => order.IndexOf(x)), (a, b) => a <= b).All(x => x)) bad.Add(at + " seed " + seed + ": not in list order");
                }
                if (pool && !list.All(x => seen.Contains(x.Id))) missing.Add(at + ": " + string.Join(",", list.Where(x => !seen.Contains(x.Id)).Select(x => x.Id)));
            }
    Check("RD3.1 every boss, both modes, every level, seeds 1-200: the level's size (a list longer than its level size cut to it, else whole; a pool its size), no card above its limit, every card from the mode's list and never the other mode's only, repeatable, in list order",
        bad.Count == 0 && decks > 0, decks + " decks; " + bad.Count + ": " + string.Join(" | ", bad.Take(6)));
    Check("RD3.2 over seeds 1-200 every card of each pool appears in each mode and level", missing.Count == 0, string.Join(" | ", missing.Take(6)));

    int Size(string boss, bool heroic, int round) => RetailRun.DrawLevelDeck(d.LevelDecks[boss], d.LevelSizes, heroic, round, 7).Count;
    Check("RD3.3 Normal Whirt 25 at L4 and 30 at L6; Heroic Anarii 31 at L6, L7 and L8; Wendy 10 at L1 and 15 at L2; Kaye 25 at L4; Awilo 20 at L4 (both modes)",
        Size("dala_21_whirt", false, 4) == 25 && Size("dala_21_whirt", false, 6) == 30 && new[] { 6, 7, 8 }.All(r => Size("dala_71_anarii", true, r) == 31)
            && Size("dala_16_wendy", false, 1) == 10 && Size("dala_16_wendy", false, 2) == 15 && Size("dala_04_kaye", false, 4) == 25
            && Size("dala_02_awilo", false, 4) == 20 && Size("dala_02_awilo", true, 4) == 20,
        $"Whirt {Size("dala_21_whirt", false, 4)}/{Size("dala_21_whirt", false, 6)}, Anarii {Size("dala_71_anarii", true, 6)}, Wendy {Size("dala_16_wendy", false, 1)}/{Size("dala_16_wendy", false, 2)}, Kaye {Size("dala_04_kaye", false, 4)}, Awilo {Size("dala_02_awilo", false, 4)}/{Size("dala_02_awilo", true, 4)}");

    // The run's boss deck: the current boss's level deck in the run's mode, drawn from the run seed (BossDeckStream, the round).
    var rules = new RetailRun(d, new DungeonRun(shared));
    var wrongRun = new List<string>();
    foreach (var (boss, ld) in d.LevelDecks.OrderBy(x => x.Key, StringComparer.Ordinal))
        foreach (bool heroic in new[] { false, true })
        {
            int round = rounds[boss].Min;
            var s = new RetailRunState { Adventure = d.Id, Seed = 41, Wins = round - 1, Heroic = heroic, Bosses = Enumerable.Repeat(boss, 12).ToList() };
            var want = RetailRun.DrawLevelDeck(ld, d.LevelSizes, heroic, round, StableSeed.Derive(41, RetailRun.BossDeckStream, round));
            if (!rules.BossDeckFor(s).SequenceEqual(want)) wrongRun.Add(boss + (heroic ? " Heroic" : " Normal"));
        }
    var bolan = new RetailRunState { Adventure = d.Id, Seed = 41, Wins = 7, Bosses = Enumerable.Repeat(d.Bolan.Encounter, 12).ToList() };
    Check("RD3.4 BossDeckFor gives the current boss's level deck in the run's mode from the run seed's boss-deck stream and round; Bolan's is empty",
        wrongRun.Count == 0 && rules.BossDeckFor(bolan).Count == 0, string.Join(",", wrongRun.Take(6)) + "; Bolan " + rules.BossDeckFor(bolan).Count);
});

// ------------------------------------------------------------ shared helpers of RD4-RD7 (Tasks 8-11)
RetailRun Rules() => new RetailRun(Load(), new DungeonRun(shared));
RetailClass Row(RetailAdventureData d, string cls) => d.FindClass(cls);
string Basic(RetailAdventureData d, string cls) => Row(d, cls).Power;
int Deck1(RetailAdventureData d, string cls) => Row(d, cls).Decks[0].DeckId;
RetailRunState Heist(RetailRun r, string cls = "MAGE", int chapter = 1, bool heroic = false, string anomaly = null, long seed = 7) =>
    r.NewHeistRun(cls, chapter, Deck1(r.Data, cls), Basic(r.Data, cls), heroic, anomaly, seed);
RunMatchResult Result(params RunEdit[] edits)
{
    var res = new RunMatchResult();
    foreach (var e in edits) res.Add(e);
    return res;
}
RunEdit Ed(string op, int slot, string card) => new RunEdit(op, slot, card);
// Wins the current boss fight (a tavern visit when one is next: End Turn with no edits) and takes offer 0 of every open pick.
void WinAndPick(RetailRun r, RetailRunState s, RunMatchResult res = null)
{
    r.BeginMatch(s);
    r.RecordOutcome(s, DungeonRunOutcome.Win, res);
    if (s.Phase != RetailPhase.Picks) return;
    if (s.PendingReward != null) r.PickReward(s, 0);
    if (s.PendingTreasure != null) r.PickTreasure(s, 0);
    if (s.PendingLoot.Count > 0) r.PickLoot(s, 0);
}
string Xml(RetailAdventureSave save) => RetailAdventureStore.Text(save);
RetailAdventureSave SaveOf(RetailRunState s, string adventure = "DALARAN", int mode = 5) =>
    new RetailAdventureSave { Adventures = { new RetailAdventureRecord { Adventure = adventure, Mode = mode, Run = s } } };
RetailRunState RoundTrip(RetailRunState s) => RetailAdventureStore.Clone(SaveOf(s)).Adventures[0].Run;

// ------------------------------------------------------------ RD4 chapter and Heroic runs and their match plans (Task 8)
Guard("RD4", () =>
{
    var r = Rules();
    var d = r.Data;
    // RD4.1 every class, chapter and deck: hero, power (each of the class's powers), cards in order, chapter, mode.
    var bad = new List<string>();
    foreach (var cls in classes)
        foreach (var ch in d.Chapters)
            foreach (var deck in Row(d, cls).Decks)
            {
                var s = r.NewHeistRun(cls, ch.Chapter, deck.DeckId, Row(d, cls).Powers[ch.Chapter % Row(d, cls).Powers.Count].Power, false, null, 11);
                string at = cls + " ch" + ch.Chapter + " deck " + deck.DeckId;
                if (s.Hero != Row(d, cls).Hero || s.Power != Row(d, cls).Powers[ch.Chapter % Row(d, cls).Powers.Count].Power || s.Chapter != ch.Chapter || s.Heroic || s.DeckId != deck.DeckId) bad.Add(at + ": hero/power/chapter");
                if (deck.Generator == null ? !s.Deck.SequenceEqual(deck.Cards) : s.Deck.Count != 10 || s.Deck.Distinct().Count() != 10
                    || !s.Deck.SequenceEqual(r.NewHeistRun(cls, ch.Chapter, deck.DeckId, Basic(d, cls), true, null, 11).Deck)) bad.Add(at + ": deck " + string.Join(",", s.Deck));
            }
    bool throws(Action a) { try { a(); return false; } catch (ArgumentException) { return true; } }
    Check("RD4.1 NewHeistRun for every class, chapter, deck and power: the guest hero, the power, deck 1-3's cards in order (Random: 10 distinct, the same in both modes for a seed), the chapter; an unknown deck, power, chapter or anomaly throws",
        bad.Count == 0 && throws(() => r.NewHeistRun("MAGE", 1, 1999, Basic(d, "MAGE"), false, null, 1)) && throws(() => r.NewHeistRun("MAGE", 1, Deck1(d, "MAGE"), "CS2_017", false, null, 1))
            && throws(() => r.NewHeistRun("MAGE", 6, Deck1(d, "MAGE"), Basic(d, "MAGE"), false, null, 1)) && throws(() => r.NewHeistRun("MAGE", 1, Deck1(d, "MAGE"), Basic(d, "MAGE"), false, "DALA_857", 1))
            && r.NewHeistRun("MAGE", 1, Deck1(d, "MAGE"), Row(d, "MAGE").ClientPower ?? Basic(d, "MAGE"), false, null, 1).Power == Basic(d, "MAGE"),
        bad.Count + ": " + string.Join(" | ", bad.Take(4)));

    // RD4.2 the boss draw over seeds 1-500 per chapter.
    var drawBad = new List<string>();
    var seen = new HashSet<string>();
    foreach (var ch in d.Chapters)
        for (int seed = 1; seed <= 500; seed++)
        {
            RetailRunState s;
            try { s = r.NewHeistRun("PRIEST", ch.Chapter, Deck1(d, "PRIEST"), Basic(d, "PRIEST"), false, null, seed); }
            catch (Exception e) { drawBad.Add("ch" + ch.Chapter + " seed " + seed + ": " + e.Message); continue; }
            if (s.Bosses.Count != ch.Rounds) drawBad.Add("ch" + ch.Chapter + " seed " + seed + ": " + s.Bosses.Count + " bosses");
            if (s.Bosses.Select(r.BossOf).Distinct().Count() != s.Bosses.Count) drawBad.Add("ch" + ch.Chapter + " seed " + seed + ": a boss twice");
            for (int i = 0; i < s.Bosses.Count; i++)
            {
                if (!ch.Levels[i + 1].Contains(s.Bosses[i])) drawBad.Add("ch" + ch.Chapter + " seed " + seed + " round " + (i + 1) + ": " + s.Bosses[i]);
                seen.Add(ch.Chapter + "/" + (i + 1) + "/" + s.Bosses[i]);
            }
        }
    var never = d.Chapters.SelectMany(ch => ch.Levels.SelectMany(l => l.Value.Select(id => ch.Chapter + "/" + l.Key + "/" + id))).Where(x => !seen.Contains(x)).ToList();
    var finals = r.NewHeistRun("PRIEST", 5, Deck1(d, "PRIEST"), Basic(d, "PRIEST"), false, null, 3).Bosses.Skip(8).ToList();
    Check("RD4.2 seeds 1-500 x five chapters: 8 bosses (12 in Chapter V), each from its round's level pool, no boss twice; rounds 9-12 Norroa, Vargoth, Kalecgos, Khadgar; every pool boss drawn at each of its levels for some seed",
        drawBad.Count == 0 && never.Count == 0 && finals.SequenceEqual(new[] { "dala_43_norroa", "dala_67_vargoth", "dala_69_kalec", "dala_60_khadgar" }),
        drawBad.Count + ": " + string.Join(" | ", drawBad.Take(3)) + "; never drawn " + never.Count + ": " + string.Join(",", never.Take(8)));

    // RD4.3 / RD4.4 Health and Mana by round.
    var s5 = Heist(r, chapter: 5);
    var health = new List<int>();
    var mana = new List<int>();
    for (int w = 0; w < 12; w++) { s5.Wins = w; health.Add(r.HeroHealth(s5)); mana.Add(r.BossManaBonus(s5)); }
    var s1 = Heist(r, chapter: 1);
    var health1 = Enumerable.Range(0, 8).Select(w => { s1.Wins = w; return r.HeroHealth(s1); }).ToList();
    Check("RD4.3 HeroHealth 10, 15 ... 45 over chapter I's 8 rounds, up to 65 in Chapter V round 12 (owner Q4, Q13); HealthBonus adds",
        health1.SequenceEqual(Enumerable.Range(0, 8).Select(w => 10 + 5 * w)) && health.Last() == 65 && health.SequenceEqual(Enumerable.Range(0, 12).Select(w => 10 + 5 * w))
            && new Func<bool>(() => { s5.HealthBonus = 5; bool ok = r.HeroHealth(s5) == 70; s5.HealthBonus = 0; return ok; })(),
        string.Join(",", health));
    Check("RD4.4 boss Mana bonus 0 in rounds 1-5, 1 / 2 / 3 in rounds 6 / 7 / 8, 3 in rounds 9-12", mana.SequenceEqual(new[] { 0, 0, 0, 0, 0, 1, 2, 3, 3, 3, 3, 3 }), string.Join(",", mana));

    // RD4.5 printed boss Health in both modes.
    int HealthOf(string boss, bool heroic, int round)
    {
        var s = Heist(r, chapter: 5, heroic: heroic);
        s.Bosses[round - 1] = boss;
        s.Wins = round - 1;
        return r.BuildPlan(s).BossHealth;
    }
    // The plan's "Kazamon 40" is not the client's: DALA_BOSS_72h's HEALTH is 30 (CardDefs); The Rat King's 10 is the printed exception.
    Check("RD4.5 boss Health is the printed card in both modes (owner Q1, Q9): Kazamon 30 (DALA_BOSS_72h), The Rat King 10 (DALA_BOSS_30h)",
        HealthOf("dala_72_kazamon", false, 5) == 30 && HealthOf("dala_72_kazamon", true, 5) == 30 && HealthOf("dala_30_rat_king", false, 2) == 10 && HealthOf("dala_30_rat_king", true, 2) == 10,
        $"Kazamon {HealthOf("dala_72_kazamon", false, 5)}/{HealthOf("dala_72_kazamon", true, 5)}, Rat King {HealthOf("dala_30_rat_king", false, 2)}/{HealthOf("dala_30_rat_king", true, 2)}");

    // RD4.6-RD4.8 Heroic plans.
    RunMatchPlan PlanAt(string boss, bool heroic, int round = 1, int chapter = 1, string anomaly = null)
    {
        var s = Heist(r, chapter: chapter, heroic: heroic, anomaly: anomaly);
        s.Bosses[round - 1] = boss;
        s.Wins = round - 1;
        return r.BuildPlan(s);
    }
    var pxBad = new List<string>();
    // Each boss at its first level of the first chapter that has it (a level deck has sizes only for its own levels).
    var firstAt = new Dictionary<string, (int Chapter, int Round)>(StringComparer.Ordinal);
    foreach (var ch in d.Chapters)
        foreach (var level in ch.Levels.OrderBy(x => x.Key))
            foreach (var id in level.Value)
                if (!firstAt.ContainsKey(id)) firstAt[id] = (ch.Chapter, level.Key);
    foreach (var (boss, ld) in d.LevelDecks)
    {
        string normalPower = shared.Bosses.First(b => b.Id == boss).Power;
        var (bc, br) = firstAt[boss];
        var h = PlanAt(boss, true, br, bc);
        var n = PlanAt(boss, false, br, bc);
        var hs = Heist(r, chapter: bc, heroic: true); hs.Bosses[br - 1] = boss; hs.Wins = br - 1;
        bool hasPx = d.Heroic.BossPowers.TryGetValue(boss, out string px);
        if (h.BossHeroPowerId != (hasPx ? px : normalPower)) pxBad.Add(boss + " Heroic power " + h.BossHeroPowerId);
        if (n.BossHeroPowerId != normalPower) pxBad.Add(boss + " Normal power " + n.BossHeroPowerId);
        if (!h.BossDeck.Select(c => c.Id).SequenceEqual(RetailRun.DrawLevelDeck(ld, d.LevelSizes, true, br, StableSeed.Derive(hs.Seed, RetailRun.BossDeckStream, br)))) pxBad.Add(boss + " Heroic deck");
    }
    Check("RD4.6 a Heroic run's plan has the boss's px power and its Heroic level deck (DrawLevelDeck heroic: true)", pxBad.All(x => !x.Contains("Heroic")), string.Join(" | ", pxBad.Take(4)));
    Check("RD4.7 a Normal run's plan never has a px power", pxBad.All(x => !x.Contains("Normal")), string.Join(" | ", pxBad.Take(4)));
    Check("RD4.8 a Heroic boss without a px power (Whirt, Kaye, ...) keeps its Normal power", PlanAt("dala_21_whirt", true, firstAt["dala_21_whirt"].Round, firstAt["dala_21_whirt"].Chapter).BossHeroPowerId == shared.Bosses.First(b => b.Id == "dala_21_whirt").Power);
    var g1 = PlanAt("dala_16_wendy", false).GlobalRules.ToList();
    var g1a = PlanAt("dala_16_wendy", false, anomaly: "DALA_851").GlobalRules.ToList();
    var g5 = PlanAt("dala_16_wendy", false, chapter: 5).GlobalRules.ToList();
    var g5a = PlanAt("dala_16_wendy", false, chapter: 5, anomaly: "DALA_867").GlobalRules.ToList();
    var twists = d.Chapters.Where(c => c.Chapter < 5).Select(c => { var s = Heist(r, chapter: c.Chapter); return string.Join(",", r.BuildPlan(s).GlobalRules) == c.Twist; }).ToList();
    Check("RD4.9 GlobalRules = [the chapter's twist] or [twist, anomaly] (chapters I-IV); Chapter V's DALA_830 The Finale is the run's four extra rounds, no match rule: [] or [anomaly]",
        g1.SequenceEqual(new[] { "DALA_829" }) && g1a.SequenceEqual(new[] { "DALA_829", "DALA_851" }) && g5.Count == 0 && g5a.SequenceEqual(new[] { "DALA_867" }) && twists.All(x => x),
        string.Join(",", g1) + " / " + string.Join(",", g1a) + " / " + string.Join(",", g5) + " / " + string.Join(",", g5a));
    var p1 = PlanAt("dala_16_wendy", false);
    Check("RD4.10 NoCoin; the plan counts the run class's two counters, carries the round and no deck slots without mods",
        p1.NoCoin && p1.Counters.SequenceEqual(Row(d, "MAGE").Powers.Where(p => p.Counter != null).Select(p => p.Counter)) && p1.Round == 1 && p1.PlayerDeckSlots == null,
        string.Join(",", p1.Counters));

    // RD4.11 Bolan's plan.
    var bs = Heist(r, chapter: 5);
    bs.Bosses[4] = d.Bolan.Encounter; bs.Wins = 4;
    var bp = r.BuildPlan(bs);
    var cfg = new SabberStoneCore.Config.GameConfig();
    DungeonRunSetup.Configure(cfg, bp);
    Check("RD4.11 Bolan's plan: DALA_BOSS_75h with A Quest!, empty deck, the five quests of the data, Immune, 30 Health; it configures, and the stored run is playable",
        bp.BossHero.Id == "DALA_BOSS_75h" && bp.BossHeroPowerId == "DALA_BOSS_75p" && bp.BossDeck.Count == 0 && bp.BossQuests.Count == 5 && bp.BossImmune && bp.BossHealth == 30
            && bp.BossQuests.Select(q => q.Enchantment).SequenceEqual(d.Bolan.Quests.Select(q => q.Enchantment)) && bp.BossQuests.Any(q => q.Schedule.Any(x => x.PlayerSide)) && r.Unplayable(bs) == null,
        $"{bp.BossHero.Id} {bp.BossHeroPowerId} deck {bp.BossDeck.Count} quests {bp.BossQuests.Count} immune {bp.BossImmune} health {bp.BossHealth}; {r.Unplayable(bs)}");

    // RD4.12 store round trip; LOOT, GIL and TRL saves carry none of the new members.
    var rt = Heist(r, chapter: 3, heroic: true, anomaly: "DALA_855");
    rt.DeckMods.Add(new RetailDeckMod { Slot = 2, Enchantment = "DALA_908e" });
    rt.DeckMods.Add(new RetailDeckMod { Slot = 2, Enchantment = "DALA_913e" });
    rt.Opening.Add(4);
    rt.HealthBonus = 10;
    var back = RoundTrip(rt);
    string text = Xml(SaveOf(rt));
    var lootRules = new RetailRun(RetailAdventureData.Parse(lootJson, bucketsJson), new DungeonRun(shared));
    var gilRules = new RetailRun(RetailAdventureData.Parse(gilJson, bucketsJson), new DungeonRun(shared));
    var trlRules = new RetailRun(RetailAdventureData.Parse(trlJson, bucketsJson), new DungeonRun(shared));
    var others = new List<string>
    {
        Xml(SaveOf(lootRules.NewRun("MAGE", 5), "LOOT", lootRules.Data.ModeId)), Xml(SaveOf(gilRules.NewRun(gilRules.Data.Classes[0].Class, 5), "GIL", gilRules.Data.ModeId)),
        Xml(SaveOf(trlRules.NewShrineRun(trlRules.Data.Shrines[0].Id, 5), "TRL", trlRules.Data.ModeId)),
    };
    string[] names = { "Chapter=", "Anomaly=", "DeckId=", "<DeckMods", "<Opening", "HealthBonus=", "<PendingReward", "<Tavern", "<TavernsDone", "Heroic=" };
    var leaks = others.SelectMany(x => names.Where(x.Contains)).Distinct().ToList();
    var ps = r.BuildPlan(back);
    Check("RD4.12 a store round trip keeps chapter, Heroic, anomaly, deck id, mods (two on one slot), opening and Health bonus, and the plan's slots carry them (DALA_905e on the opening slot); a LOOT, GIL and TRL run's XML has none of the new members",
        Xml(SaveOf(back)) == text && back.Chapter == 3 && back.Heroic && back.Anomaly == "DALA_855" && back.DeckMods.Count == 2 && back.Opening.SequenceEqual(new[] { 4 }) && back.HealthBonus == 10
            && ps.PlayerDeckSlots[2].Mods.SequenceEqual(new[] { "DALA_908e", "DALA_913e" }) && ps.PlayerDeckSlots[4].Opening && ps.PlayerDeckSlots[4].Mods.Contains("DALA_905e")
            && ps.PlayerHeroHealth == 20 && leaks.Count == 0,
        "leaks " + string.Join(",", leaks));
    var u1 = Heist(r); u1.Chapter = 9;
    var u2 = lootRules.NewRun("MAGE", 5); u2.Heroic = true;
    var u3 = Heist(r); u3.DeckMods.Add(new RetailDeckMod { Slot = u3.Deck.Count, Enchantment = "DALA_908e" });
    Check("RD4.13 Unplayable refuses an unknown chapter, a Heroic run of data without Heroic, a mod on a slot outside the deck; a fresh run of every chapter and mode is playable",
        r.Unplayable(u1) != null && lootRules.Unplayable(u2) != null && r.Unplayable(u3) != null
            && d.Chapters.All(c => r.Unplayable(Heist(r, chapter: c.Chapter)) == null && r.Unplayable(Heist(r, chapter: c.Chapter, heroic: true)) == null),
        r.Unplayable(u1) + " | " + lootRules.Unplayable(u2) + " | " + r.Unplayable(u3));
    // RD4.14 DALA_718 / DALA_719 "this run" records (owner 2026-12-06): a won fight's slot log lines are kept in the run state by
    // the plan's slot and move with their card through the fight's edits (slot 0 removed: slots 3 and 5 become 2 and 4), survive
    // the store and reach the next plan's RunContext; a lost fight keeps none; a damaged record (a slot outside the deck, an
    // unknown card) or a missing one reads empty and the run stays playable; a LOOT run's XML has no such member.
    var w14 = Heist(r);
    var res14 = Result(Ed(RunEdit.OpRemove, 0, null));
    res14.AddLog(3, "CS2_029"); res14.AddLog(3, "CS2_024"); res14.AddLog(5, "CS2_182");
    WinAndPick(r, w14, res14);
    var back14 = RoundTrip(w14);
    var ctx14 = r.BuildPlan(back14).RunContext;
    var lost14 = Heist(r);
    r.BeginMatch(lost14);
    var lres14 = new RunMatchResult(); lres14.AddLog(1, "CS2_029");
    r.RecordOutcome(lost14, DungeonRunOutcome.Loss, lres14);
    var bad14 = Heist(r);
    bad14.SlotLogs.Add(new RetailSlotLog { Slot = bad14.Deck.Count, Card = "CS2_029" });
    bad14.SlotLogs.Add(new RetailSlotLog { Slot = 0, Card = "NOT_A_CARD" });
    var none14 = Heist(r); none14.SlotLogs = null;
    string kept14 = string.Join(",", w14.SlotLogs.Select(l => l.Slot + ":" + l.Card));
    Check("RD4.14 DALA_718 / DALA_719 records: a won fight's slot logs are kept by slot through its edits, round-trip and reach the next plan; a lost fight keeps none; a damaged or missing record reads empty; LOOT's XML has none",
        kept14 == "2:CS2_029,2:CS2_024,4:CS2_182" && Xml(SaveOf(back14)) == Xml(SaveOf(w14))
            && ctx14.SlotLogs.Count == back14.Deck.Count && ctx14.SlotLogs[2].SequenceEqual(new[] { "CS2_029", "CS2_024" }) && ctx14.SlotLogs[4].SequenceEqual(new[] { "CS2_182" })
            && ctx14.SlotLogs.Where((_, i) => i != 2 && i != 4).All(l => l.Count == 0)
            && lost14.Phase == RetailPhase.Lost && lost14.SlotLogs.Count == 0
            && r.BuildPlan(bad14).RunContext.SlotLogs.Count == 0 && r.Unplayable(bad14) == null && r.BuildPlan(none14).RunContext.SlotLogs.Count == 0
            && !Xml(SaveOf(lootRules.NewRun("MAGE", 5), "LOOT", lootRules.Data.ModeId)).Contains("SlotLog"),
        "kept " + kept14 + "; plan " + string.Join("|", ctx14.SlotLogs.Select(l => string.Join("+", l))));
});

// ------------------------------------------------------------ RD5 picks, Bolan's reward and the tie retry (Task 9)
Guard("RD5", () =>
{
    var r = Rules();
    var d = r.Data;
    var lootAfter = new List<string>();
    var kinds = new List<string>();
    var bad = new List<string>();
    foreach (int chapter in new[] { 1, 5 })
        for (int seed = 1; seed <= 20; seed++)
        {
            var s = Heist(r, cls: classes[seed % 9], chapter: chapter, seed: seed);
            var kind = new List<string>();
            while (s.Active)
            {
                if (s.Tavern != null) { r.BeginMatch(s); r.RecordOutcome(s, DungeonRunOutcome.Win, null); continue; }
                r.BeginMatch(s);
                r.RecordOutcome(s, DungeonRunOutcome.Win, null);
                if (!s.Active) break;
                if (s.PendingLoot.Count != 3) bad.Add(chapter + "/" + seed + " after " + s.Wins + ": " + s.PendingLoot.Count + " loot offers");
                if (s.PendingLoot.Select(b => b.Title).Distinct().Count() != s.PendingLoot.Count || s.PendingLoot.Any(b => b.Cards.Count != 3)
                    || s.PendingLoot.Any(b => d.BucketsOf(s.Class).All(x => x.Title != b.Title))) bad.Add(chapter + "/" + seed + " after " + s.Wins + ": buckets");
                if (s.PendingReward != null) r.PickReward(s, 0);
                kind.Add(s.Wins + ":" + (s.PendingTreasure?.Kind ?? "-"));
                if (s.PendingTreasure != null)
                {
                    var o = s.PendingTreasure.Offered;
                    if (o.Count != 3 || o.Distinct().Count() != 3 || o.Any(id => s.Passives.Contains(id) || s.Treasures.Contains(id))) bad.Add(chapter + "/" + seed + " after " + s.Wins + ": offer " + string.Join(",", o));
                    int deck = s.Deck.Count;
                    string id = o[seed % 3];
                    r.PickTreasure(s, seed % 3);
                    bool card = d.FindTreasureEntry(id).Card;
                    if (card ? s.Deck.Count != deck + 1 || s.Deck.Count(x => x == id) != 1 || !s.Treasures.Contains(id) : !s.Passives.Contains(id) || s.Deck.Count != deck)
                        bad.Add(chapter + "/" + seed + ": " + id + " taken wrong");
                }
                r.PickLoot(s, seed % 3);
            }
            if (s.Phase != RetailPhase.Won) bad.Add(chapter + "/" + seed + ": ended " + s.Phase);
            kinds.Add(chapter + ":" + string.Join(" ", kind));
        }
    string want1 = "1:1:passive 2:- 3:treasure 4:- 5:passive 6:- 7:treasure";
    string want5 = "5:1:passive 2:- 3:treasure 4:- 5:passive 6:- 7:treasure 8:treasure 9:treasure 10:treasure 11:treasure";
    Check("RD5.1 a loot offer after wins 1-7 (Chapter V 1-11), none after the last (the run is won); RD5.2 three distinct buckets of the run class, three cards each",
        bad.All(x => !x.Contains("loot") && !x.Contains("buckets") && !x.Contains("ended")), string.Join(" | ", bad.Take(4)));
    Check("RD5.3 passives after 1 and 5, treasures after 3 and 7, and in Chapter V after 8-11; never after 8 in chapters I-IV",
        kinds.Where(k => k.StartsWith("1:")).All(k => k == want1) && kinds.Where(k => k.StartsWith("5:")).All(k => k == want5), kinds.FirstOrDefault(k => k != want1 && k != want5) ?? "");
    Check("RD5.4 / RD5.6 three distinct unowned options each; a treasure taken joins the deck once, a passive is held", bad.All(x => !x.Contains("offer") && !x.Contains("taken")), string.Join(" | ", bad.Take(4)));
    // RD5.5 Wondrous Wisdomball is in the passive pool (owner 2026-12-06 O5: NO to "stays out"; the plan's "never" is superseded).
    bool offered740 = false, held740 = false;
    for (int seed = 1; seed <= 300 && !held740; seed++)
    {
        var s = Heist(r, seed: seed);
        WinAndPick(r, s);
        var t = d.Picks.First(p => p.AfterRound == 1);
        var o = r.DrawTreasures(s, t);
        if (!o.Contains("DALA_740")) continue;
        offered740 = true;
        var s2 = Heist(r, seed: seed);
        r.BeginMatch(s2); r.RecordOutcome(s2, DungeonRunOutcome.Win, null);
        if (s2.PendingTreasure.Offered.Contains("DALA_740")) { r.PickTreasure(s2, s2.PendingTreasure.Offered.IndexOf("DALA_740")); r.PickLoot(s2, 0); held740 = s2.Passives.Contains("DALA_740") && !s2.Deck.Contains("DALA_740") && r.Unplayable(s2) == null && r.BuildPlan(s2).PlayerTreasures.Contains("DALA_740"); }
    }
    Check("RD5.5 DALA_740 Wondrous Wisdomball is offered as a passive (owner 2026-12-06: in the pool of 29) and, taken, is held as a passive treasure of the plan", offered740 && held740);

    // RD5.7-RD5.10 Bolan.
    RetailRunState AtBolan(int seed, int round = 5)
    {
        var s = Heist(r, cls: "WARRIOR", chapter: 5, seed: seed);
        s.Bosses[round - 1] = d.Bolan.Encounter;
        s.Wins = round - 1;
        return s;
    }
    var rewardBad = new List<string>();
    var rewardSeen = new HashSet<string>();
    for (int seed = 1; seed <= 200; seed++)
    {
        var s = AtBolan(seed);
        r.BeginMatch(s); r.RecordOutcome(s, DungeonRunOutcome.Win, null);
        var o = s.PendingReward?.Offered ?? new List<string>();
        rewardSeen.UnionWith(o);
        if (s.PendingReward?.Kind != "reward" || o.Count != 3 || o.Distinct().Count() != 3 || o.Any(id => !d.Bolan.Rewards.Contains(id))) rewardBad.Add(seed + ": " + string.Join(",", o));
    }
    var owning = AtBolan(3);
    foreach (string id in d.Bolan.Rewards.Take(9)) { owning.Deck.Add(id); owning.Treasures.Add(id); }
    r.BeginMatch(owning); r.RecordOutcome(owning, DungeonRunOutcome.Win, null);
    Check("RD5.7 a won Bolan fight opens PendingReward: 3 distinct of the 11 (each drawn over seeds 1-200), none owned; a run owning 9 of them is offered the other 2",
        rewardBad.Count == 0 && rewardSeen.Count == 11 && owning.PendingReward.Offered.OrderBy(x => x).SequenceEqual(d.Bolan.Rewards.Skip(9).OrderBy(x => x)),
        string.Join(" | ", rewardBad.Take(3)) + "; seen " + rewardSeen.Count + "; owning " + string.Join(",", owning.PendingReward?.Offered ?? new List<string>()));
    var b5 = AtBolan(9);
    r.BeginMatch(b5); r.RecordOutcome(b5, DungeonRunOutcome.Win, null);
    var saved = RoundTrip(b5);
    bool firstRefused = false;
    try { r.PickTreasure(b5, 0); } catch (InvalidOperationException) { firstRefused = true; }
    string reward = b5.PendingReward.Offered[1];
    r.PickReward(b5, 1);
    bool order = firstRefused && b5.Deck.Contains(reward) && b5.Treasures.Contains(reward) && b5.Phase == RetailPhase.Picks && b5.PendingTreasure?.Kind == "passive" && b5.PendingLoot.Count == 3;
    r.PickTreasure(b5, 0); r.PickLoot(b5, 0);
    Check("RD5.8 the reward is picked first (a treasure pick before it is refused), then the round's passive (round 5) and bundle", order && b5.Phase == RetailPhase.PreMatch);
    Check("RD5.9 a store round trip during the reward offer shows the same three", saved.PendingReward != null && saved.PendingReward.Offered.SequenceEqual(AtBolanOffer()) && saved.Phase == RetailPhase.Picks);
    List<string> AtBolanOffer() { var s = AtBolan(9); r.BeginMatch(s); r.RecordOutcome(s, DungeonRunOutcome.Win, null); return s.PendingReward.Offered; }
    var lost = AtBolan(4, 6);
    r.BeginMatch(lost); r.RecordOutcome(lost, DungeonRunOutcome.Loss, null);
    Check("RD5.10 a Turtle-failed Bolan fight (outcome Loss) ends the run, LostTo Bolan, no reward", lost.Phase == RetailPhase.Lost && lost.LostTo == d.Bolan.Encounter && lost.PendingReward == null);

    // RD5.11 / RD5.12 ties in round 12.
    var tie = Heist(r, cls: "ROGUE", chapter: 5, seed: 31);
    tie.Wins = 11;
    var rec = new RetailAdventureRecord { Adventure = "DALARAN", Mode = 5, Run = tie };
    var deckBefore = r.BossDeckFor(tie).ToList();
    int hp = r.HeroHealth(tie);
    var seeds = new List<int> { RetailRun.MatchSeed(tie) };
    bool same = true;
    for (int k = 1; k <= 10; k++)
    {
        r.BeginMatch(tie);
        var f = RetailProgressRules.RecordFight(r, rec, DungeonRunOutcome.Tie, null, null, null);
        same &= tie.Wins == 11 && r.HeroHealth(tie) == hp && r.CurrentBoss(tie) == "dala_60_khadgar" && r.BossDeckFor(tie).SequenceEqual(deckBefore) && tie.Phase == RetailPhase.PreMatch
            && tie.TieIndex == k && !f.RunEnded && f.Grants.Count == 0;
        seeds.Add(RetailRun.MatchSeed(tie));
    }
    Check("RD5.11 a tie in round 12 keeps Wins, Health (65), Khadgar, BossDeckFor (40 cards) and PreMatch, and records nothing", same && deckBefore.Count == 40 && hp == 65
        && rec.Progress.BossWins.Count == 0 && rec.Progress.ChaptersWon.Count == 0 && rec.Progress.Owed.Count == 0, "deck " + deckBefore.Count + ", hp " + hp);
    Check("RD5.12 ten ties in a row are retries, each with a new TieIndex and match seed (reshuffle)", seeds.Distinct().Count() == 11, string.Join(",", seeds));
});

// ------------------------------------------------------------ RD6 tavern visits in the run (Task 10)
Guard("RD6", () =>
{
    var r = Rules();
    var d = r.Data;
    var t = d.Tavern;
    // RD6.1 when visits open.
    var bad = new List<string>();
    for (int seed = 1; seed <= 30; seed++)
    {
        var s = Heist(r, cls: classes[seed % 9], chapter: seed % 5 + 1, seed: seed);
        var at = new List<int>();
        while (s.Active)
        {
            if (s.Tavern != null)
            {
                if (s.Phase != RetailPhase.PreMatch || s.PendingLoot.Count > 0 || s.PendingTreasure != null) bad.Add(seed + ": a visit before the picks");
                at.Add(s.Tavern.AfterRound);
                if (s.Tavern.AfterRound != s.Wins) bad.Add(seed + ": visit " + s.Tavern.AfterRound + " at " + s.Wins);
                r.BeginMatch(s); r.RecordOutcome(s, DungeonRunOutcome.Win, null);
                if (s.Tavern != null) bad.Add(seed + ": a second visit after " + s.Wins);
                continue;
            }
            WinAndPick(r, s);
        }
        if (!at.SequenceEqual(new[] { 3, 5 }) || !s.TavernsDone.SequenceEqual(new[] { 3, 5 })) bad.Add(seed + ": visits after " + string.Join(",", at));
    }
    Check("RD6.1 a visit opens after wins 3 and 5, once each, after the round's picks (PreMatch, no offer open), never after other rounds", bad.Count == 0, string.Join(" | ", bad.Take(4)));

    // RD6.2 Bartendotron's rate.
    RetailRunState After(int wins, long seed, string cls = "HUNTER")
    {
        var s = Heist(r, cls: cls, seed: seed);
        s.Wins = wins;
        return s;
    }
    int tron3 = 0, tron5 = 0, both = 0;
    const int N = 5000;
    var poolBad = new List<string>();
    var hostPool = new HashSet<string>(r.TavernHostPool(After(3, 1)));
    var mechs = new HashSet<string>(r.MechPool());
    for (int seed = 1; seed <= N; seed++)
    {
        var s = After(3, seed);
        var v3 = r.DrawTavernVisit(s);
        s.Wins = 5;
        var v5 = r.DrawTavernVisit(s);
        bool a = v3.Host == t.Bartendotron.Hero, b = v5.Host == t.Bartendotron.Hero;
        tron3 += a ? 1 : 0; tron5 += b ? 1 : 0; both += a && b ? 1 : 0;
        foreach (var (v, rare) in new[] { (v3, a), (v5, b) })
        {
            if (v.HostMinions.Count != 4 || v.HostMinions.Distinct().Count() != 4) poolBad.Add(seed + ": host minions " + string.Join(",", v.HostMinions));
            if (rare ? v.HostMinions.Any(id => !mechs.Contains(id) || !Cards.FromId(id).IsRace(SabberStoneCore.Enums.Race.MECHANICAL)) : v.HostMinions.Any(id => !hostPool.Contains(id)))
                poolBad.Add(seed + ": " + v.Host + " minions " + string.Join(",", v.HostMinions));
            if (!(rare ? t.Bartendotron : t.Bob).Names.Contains(v.Name)) poolBad.Add(seed + ": name " + v.Name);
        }
    }
    double p3 = (double)tron3 / N, p5 = (double)tron5 / N;
    Check("RD6.2 Bartendotron hosts within 10% +- 1.5% of visits after round 3 and after round 5 (seeds 1-5000), rolled per visit (both visits his for some seed)",
        Math.Abs(p3 - 0.1) <= 0.015 && Math.Abs(p5 - 0.1) <= 0.015 && both > 0, $"{p3:F4} / {p5:F4}, both {both}");
    var bobPool = r.TavernHostPool(After(3, 1));
    Check("RD6.3 Bob's 4 distinct minions of the class pool (the combined tavern's minion pool, all minions, no cost cap), Bartendotron's 4 distinct Mechs; the names are the host's",
        poolBad.Count == 0 && bobPool.Count >= 4 && bobPool.All(id => Cards.FromId(id).Type == SabberStoneCore.Enums.CardType.MINION) && mechs.Count >= 4 && bobPool.Any(id => Cards.FromId(id).Cost > 6),
        string.Join(" | ", poolBad.Take(3)) + "; pool " + bobPool.Count + ", mechs " + mechs.Count);

    // RD6.4 / RD6.5 the player's slots and the hand.
    var slotBad = new List<string>();
    var needs = t.Cards.ToDictionary(c => c.Id, c => c.Needs);
    for (int seed = 1; seed <= 300; seed++)
    {
        var s = After(3, seed, classes[seed % 9]);
        string treasure = d.TreasurePools["treasures"].First(x => x.Card).Id;
        s.Deck.Add(treasure); s.Treasures.Add(treasure);
        var v = r.DrawTavernVisit(s);
        var minionSlots = Enumerable.Range(0, s.Deck.Count).Where(i => Cards.FromId(s.Deck[i]).Type == SabberStoneCore.Enums.CardType.MINION && s.Deck[i] != treasure).ToList();
        if (v.PlayerSlots.Count != Math.Min(4, minionSlots.Count) || v.PlayerSlots.Distinct().Count() != v.PlayerSlots.Count || v.PlayerSlots.Any(i => !minionSlots.Contains(i)))
            slotBad.Add(seed + ": slots " + string.Join(",", v.PlayerSlots));
        if (v.Hand.Count != 4 || v.Hand.Distinct().Count() != 4 || v.Hand.Any(id => !needs.ContainsKey(id))) slotBad.Add(seed + ": hand " + string.Join(",", v.Hand));
    }
    var few = After(3, 5); few.Deck = new List<string> { "CS2_182", "CS2_029", "CS2_179", "CS2_024" };
    var vf = r.DrawTavernVisit(few);
    var none = After(3, 5); none.Deck = new List<string> { "CS2_029", "CS2_024", "CS2_023" };
    var noSpell = After(3, 5); noSpell.Deck = new List<string> { "CS2_182", "CS2_179", "CS2_120", "CS2_172", "CS2_186" };
    bool noneOk = Enumerable.Range(1, 50).All(k => { none.Seed = k; var v = r.DrawTavernVisit(none); return v.PlayerSlots.Count == 0 && v.Hand.All(id => needs[id] != "friendly-minion"); });
    bool noSpellOk = Enumerable.Range(1, 50).All(k => { noSpell.Seed = k; var v = r.DrawTavernVisit(noSpell); return v.Hand.All(id => id != "DALA_911" && id != "DALA_914"); });
    Check("RD6.4 the player's 4 distinct minion slots, never a treasure's; fewer minions: all of them; none: no friendly-minion card in the hand",
        slotBad.All(x => !x.Contains("slots")) && vf.PlayerSlots.OrderBy(x => x).SequenceEqual(new[] { 0, 2 }) && noneOk, string.Join(" | ", slotBad.Take(3)) + "; few " + string.Join(",", vf.PlayerSlots));
    Check("RD6.5 the hand is 4 distinct tavern cards; a deck with no spell never gets Kindle or The Upper Hand (F-1)", slotBad.All(x => !x.Contains("hand")) && noSpellOk);

    // RD6.6 the stored visit and its plan.
    var sv = Heist(r, cls: "PALADIN", seed: 77);
    for (int w = 0; w < 3; w++) WinAndPick(r, sv);
    var visit = sv.Tavern;
    var back = RoundTrip(sv);
    var plan = r.BuildPlan(back);
    var cfg = new SabberStoneCore.Config.GameConfig { RandomSeed = 5, Shuffle = false, History = false, Logging = false, FormatType = SabberStoneCore.Enums.FormatType.FT_WILD };
    DungeonRunSetup.Configure(cfg, plan);
    var game = new SabberStoneCore.Model.Game(cfg);
    game.StartGame();
    DungeonRunSetup.ApplyAfterStart(game, plan);
    Check("RD6.6 a store round trip keeps the visit (host, name, boards, hand); its plan is the tavern's and starts a game with both boards, the hand and 2 Gold, no Coin",
        visit != null && Xml(SaveOf(back)) == Xml(SaveOf(sv)) && plan.Tavern != null && plan.Tavern.Host.Id == visit.Host && plan.GlobalRules.Count == 0 && plan.Counters.Count == 0 && plan.PlayerTreasures.Count == 0
            && game.Player1.BoardZone.Count == visit.PlayerSlots.Count && game.Player2.BoardZone.Count == visit.HostMinions.Count && game.Player1.HandZone.Count == visit.Hand.Count
            && game.Player1.BaseMana == t.Gold && game.Player1.HandZone.All(x => x.Card.Id != "GAME_005") && r.Unplayable(back) == null,
        $"visit {visit?.Host} {visit?.Name}; boards {game.Player1.BoardZone.Count}/{game.Player2.BoardZone.Count} hand {game.Player1.HandZone.Count} mana {game.Player1.BaseMana}");

    // RD6.7-RD6.10 the visit's result.
    RetailRunState AtVisit(long seed = 77)
    {
        var s = Heist(r, cls: "PALADIN", seed: seed);
        for (int w = 0; w < 3; w++) WinAndPick(r, s);
        return s;
    }
    var a7 = AtVisit();
    var deck0 = a7.Deck.ToList();
    r.BeginMatch(a7);
    r.RecordOutcome(a7, DungeonRunOutcome.Win, Result(Ed(RunEdit.OpEnchant, 3, "DALA_908e"), Ed(RunEdit.OpRemove, 1, null), Ed(RunEdit.OpAdd, -1, "CS2_182"), Ed(RunEdit.OpAdd, -1, "CS2_200")));
    var want = deck0.Where((x, i) => i != 1).Concat(new[] { "CS2_182", "CS2_200" }).ToList();
    Check("RD6.7 [enchant@3:DALA_908e, remove@1, add:X, add:Y]: the buffed card moves to slot 2 with its mod, X and Y plain at the end; the visit is done",
        a7.Deck.SequenceEqual(want) && a7.DeckMods.Count == 1 && a7.DeckMods[0].Slot == 2 && a7.DeckMods[0].Enchantment == "DALA_908e" && a7.Tavern == null && a7.TavernsDone.SequenceEqual(new[] { 3 })
            && a7.Phase == RetailPhase.PreMatch && a7.Wins == 3,
        string.Join(",", a7.DeckMods.Select(m => m.Slot + ":" + m.Enchantment)));
    var a8 = AtVisit();
    int hp8 = r.HeroHealth(a8);
    var food = Result(); food.HealthBonus = 5;
    r.BeginMatch(a8); r.RecordOutcome(a8, DungeonRunOutcome.Win, food);
    int hpNext = r.HeroHealth(a8);
    WinAndPick(r, a8);
    Check("RD6.8 Good Food: HeroHealth +5 for the rest of the run (the next fight and later)", hpNext == hp8 + 5 && r.HeroHealth(a8) == hp8 + 10 && a8.HealthBonus == 5, $"{hp8} -> {hpNext} -> {r.HeroHealth(a8)}");
    var a9 = AtVisit();
    int n9 = a9.Deck.Count;
    r.BeginMatch(a9);
    r.RecordOutcome(a9, DungeonRunOutcome.Win, Result(Ed(RunEdit.OpAdd, -1, "CS2_182"), Ed(RunEdit.OpEnchant, n9, "DALA_906e"), Ed(RunEdit.OpOpening, 0, null), Ed(RunEdit.OpEnchant, 0, "DALA_913e")));
    var bossPlan = r.BuildPlan(a9);
    Check("RD6.9 the next boss plan's PlayerDeckSlots carry the mods (Round of Drinks' enchant on its add) and the opening flag with its marker",
        bossPlan.Tavern == null && bossPlan.PlayerDeckSlots.Count == a9.Deck.Count && bossPlan.PlayerDeckSlots[n9].Mods.SequenceEqual(new[] { "DALA_906e" })
            && bossPlan.PlayerDeckSlots[0].Opening && bossPlan.PlayerDeckSlots[0].Mods.SequenceEqual(new[] { "DALA_913e", "DALA_905e" }) && r.Unplayable(a9) == null,
        string.Join(" ", bossPlan.PlayerDeckSlots?.Select((x, i) => i + ":" + string.Join("+", x.Mods)) ?? new string[0]));
    var a10 = AtVisit();
    int n10 = a10.Deck.Count;
    r.BeginMatch(a10); r.RecordOutcome(a10, DungeonRunOutcome.Concede, Result(Ed(RunEdit.OpAdd, -1, "CS2_182")));
    var f10 = AtVisit();
    var fv = f10.Tavern;
    r.BeginMatch(f10); r.RecordOutcome(f10, DungeonRunOutcome.Fault, Result(Ed(RunEdit.OpAdd, -1, "CS2_182")));
    Check("RD6.10 a concede keeps the purchases and ends the visit; a fault keeps the visit (the same one) and changes nothing",
        a10.Deck.Count == n10 + 1 && a10.Tavern == null && f10.Tavern == fv && f10.Deck.Count == n10 && f10.Phase == RetailPhase.PreMatch && f10.TavernsDone.Count == 0);
    var a11 = AtVisit();
    var rec = new RetailAdventureRecord { Adventure = "DALARAN", Mode = 5, Run = a11 };
    var counted = Result(); counted.CounterValues = new Dictionary<string, int> { ["spells-cast"] = 3 };
    r.BeginMatch(a11);
    var fr = RetailProgressRules.RecordFight(r, rec, DungeonRunOutcome.Win, counted, null, null);
    Check("RD6.11 the visit records no boss win, crown, counter or grant", rec.Progress.BossWins.Count == 0 && rec.Progress.Counters.Count == 0 && fr.Grants.Count == 0 && a11.Wins == 3 && !fr.RunEnded);
});

// ------------------------------------------------------------ RD7 progress, unlocks, anomaly and rewards (Task 11)
Guard("RD7", () =>
{
    var r = Rules();
    var d = r.Data;
    var save = new RetailAdventureSave();
    var normal = save.For("DALARAN", d.ModeId);
    var heroic = save.For("DALARAN", d.Heroic.ModeId);
    // Plays a whole run of `chapter` on `rec` (every fight won through RecordFight), returning the grants.
    List<RetailGrant> WinRun(RetailAdventureRecord rec, string cls, int chapter, bool isHeroic, long seed, RunMatchResult res = null)
    {
        rec.Run = Heist(r, cls: cls, chapter: chapter, heroic: isHeroic, seed: seed);
        var grants = new List<RetailGrant>();
        while (rec.Run.Active)
        {
            var s = rec.Run;
            if (s.Phase == RetailPhase.Picks)
            {
                if (s.PendingReward != null) r.PickReward(s, 0);
                if (s.PendingTreasure != null) r.PickTreasure(s, 0);
                if (s.PendingLoot.Count > 0) r.PickLoot(s, 0);
                continue;
            }
            r.BeginMatch(s);
            grants.AddRange(RetailProgressRules.RecordFight(r, rec, DungeonRunOutcome.Win, res, null, "u").Grants);
        }
        return grants;
    }
    var g2 = WinRun(normal, "DRUID", 2, false, 5);
    Check("RD7.1 a won Normal chapter-2 run: ChaptersWon [2], ChapterWins (2, DRUID) 1 (the hero's crown on chapter 2), 8 boss wins",
        normal.Progress.ChaptersWon.SequenceEqual(new[] { 2 }) && normal.Progress.ChapterWinsOf(2, "DRUID") == 1 && normal.Progress.BossWinsOf("DRUID") == 8 && normal.Run.Phase == RetailPhase.Won);
    Check("RD7.2 HeroicChapterOpen: chapter 2 open after the Normal win, chapter 3 not; every chapter with UnlockEverything",
        RetailProgressRules.HeroicChapterOpen(normal.Progress, 2, false) && !RetailProgressRules.HeroicChapterOpen(normal.Progress, 3, false)
            && !RetailProgressRules.HeroicChapterOpen(new RetailProgress(), 2, false) && d.Chapters.All(c => RetailProgressRules.HeroicChapterOpen(new RetailProgress(), c.Chapter, true)));
    string normalBefore = Xml(new RetailAdventureSave { Adventures = { normal } });
    var counted = Result(); counted.CounterValues = new Dictionary<string, int> { ["choose-one-played"] = 2, ["attack-gained"] = 3 };
    var gh = WinRun(heroic, "DRUID", 2, true, 6, counted);
    Check("RD7.3 Normal and Heroic records are separate: a Heroic chapter-2 win changes no Normal member and counts on the Heroic record only",
        Xml(new RetailAdventureSave { Adventures = { normal } }) == normalBefore && heroic.Progress.ChaptersWon.SequenceEqual(new[] { 2 }) && heroic.Progress.BossWinsOf("DRUID") == 8
            && heroic.Progress.CounterOf("choose-one-played") == 16 && normal.Progress.Counters.Count == 0 && gh.All(x => x.Kind != RetailGrant.KindOwed));
    var druid = Row(d, "DRUID");
    var p = new RetailProgress();
    var open = new List<string>();
    foreach (int wins in new[] { 0, 4, 5, 9, 10, 14, 15 })
    {
        p.BossWins = new List<RetailCount> { new RetailCount { Class = "DRUID", Count = wins } };
        open.Add(wins + ":" + string.Join("", druid.Decks.Select(x => RetailProgressRules.DeckOpen(x, p, "DRUID", false) ? "1" : "0")));
    }
    Check("RD7.4 decks open at 5 / 10 / 15 boss wins of the class on the mode's record (deck 1 free); all with UnlockEverything",
        string.Join(" ", open) == "0:1000 4:1000 5:1100 9:1100 10:1110 14:1110 15:1111" && druid.Decks.All(x => RetailProgressRules.DeckOpen(x, new RetailProgress(), "DRUID", true))
            && !RetailProgressRules.DeckOpen(druid.Decks[1], p, "HUNTER", false), string.Join(" ", open));
    var hp1 = druid.Powers[1]; var hp2 = druid.Powers[2];
    var pc = new RetailProgress();
    bool closed = !RetailProgressRules.PowerOpen(hp1, pc, false) && !RetailProgressRules.PowerOpen(hp2, pc, false) && RetailProgressRules.PowerOpen(druid.Powers[0], pc, false);
    pc.Counters.Add(new RetailCount { Class = hp1.Counter, Count = hp1.Value - 1 });
    bool below = !RetailProgressRules.PowerOpen(hp1, pc, false);
    pc.Counters[0].Count = hp1.Value;
    var huntPlan = r.BuildPlan(Heist(r, cls: "HUNTER"));
    Check("RD7.5 powers open at their counter values (the basic power always; UnlockEverything all); a run's plan counts only its class's counters",
        closed && below && RetailProgressRules.PowerOpen(hp1, pc, false) && !RetailProgressRules.PowerOpen(hp2, pc, false) && RetailProgressRules.PowerOpen(hp2, new RetailProgress(), true)
            && huntPlan.Counters.SequenceEqual(Row(d, "HUNTER").Powers.Where(x => x.Counter != null).Select(x => x.Counter)) && !huntPlan.Counters.Contains(hp1.Counter),
        string.Join(",", huntPlan.Counters));
    Check("RD7.6 the first Normal win over round 5 of a chapter owes dal-ch<c>-ros once (a second run does not), a Heroic one never",
        g2.Count(x => x.OwedId == "dal-ch2-ros") == 1 && normal.Progress.Owed.Count(o => o.Id == "dal-ch2-ros") == 1 && WinRun(normal, "MAGE", 2, false, 8).All(x => x.OwedId != "dal-ch2-ros")
            && heroic.Progress.Owed.Count == 0, string.Join(",", normal.Progress.Owed.Select(o => o.Id)));
    var all = new List<RetailGrant>();
    foreach (int c in new[] { 1, 3, 4, 5 }) all.AddRange(WinRun(normal, "PRIEST", c, false, 20 + c));
    var allH = new List<RetailGrant>();
    foreach (int c in new[] { 1, 3, 4, 5 }) allH.AddRange(WinRun(heroic, "PRIEST", c, true, 30 + c));
    var again = WinRun(normal, "PRIEST", 1, false, 40);
    Check("RD7.7 the fifth distinct Normal chapter won grants card back 168 and owes the Golden Classic once; the fifth Heroic grants 169 on the Heroic record; neither twice",
        all.Count(x => x.Kind == RetailGrant.KindCardBack && x.CardBackId == 168) == 1 && all.Count(x => x.OwedId == "dal-golden-classic") == 1 && normal.Progress.CardBackGranted
            && allH.Count(x => x.Kind == RetailGrant.KindCardBack && x.CardBackId == 169) == 1 && allH.All(x => x.OwedId != "dal-golden-classic") && heroic.Progress.CardBackGranted
            && again.All(x => x.Kind != RetailGrant.KindCardBack && x.OwedId != "dal-golden-classic") && normal.Progress.ChaptersWon.Count == 5,
        string.Join(",", all.Select(x => x.Kind + ":" + (x.OwedId ?? x.CardBackId.ToString()))));
    var zayle = RetailProgressRules.EnsureGranted(d, normal.Progress, "u");
    Check("RD7.7a golden Zayle (owned-all-chapters, Open O10) is owed once, with its card",
        zayle.Count == 1 && zayle[0].OwedId == "dal-golden-zayle" && normal.Progress.Owed.Single(o => o.Id == "dal-golden-zayle").Card == "DAL_800" && RetailProgressRules.EnsureGranted(d, normal.Progress).Count == 0);

    // RD7.8-RD7.10 the anomaly.
    var drawn = new HashSet<string>();
    for (int seed = 1; seed <= 2000; seed++)
    {
        var pa = new RetailProgress { AnomalyOn = true };
        RetailProgressRules.EnsureAnomaly(d, pa, seed);
        drawn.Add(pa.AnomalyPreview);
    }
    var kept = new RetailProgress { AnomalyOn = true, AnomalyPreview = "DALA_866" };
    RetailProgressRules.EnsureAnomaly(d, kept, 3);
    var off = new RetailProgress();
    RetailProgressRules.EnsureAnomaly(d, off, 3);
    Check("RD7.8 EnsureAnomaly draws each of the 17 over seeds 1-2000, never DALA_857, keeps a stored preview, draws nothing with the toggle off",
        drawn.Count == 17 && !drawn.Contains("DALA_857") && drawn.SetEquals(d.Anomaly.Pool) && kept.AnomalyPreview == "DALA_866" && off.AnomalyPreview == null, drawn.Count + "");
    var loadout = new RetailHeistLoadout { Class = "SHAMAN", Chapter = 4, DeckId = Deck1(d, "SHAMAN"), Power = Row(d, "SHAMAN").Powers[0].ClientPower ?? Basic(d, "SHAMAN") };
    var on = new RetailProgress { AnomalyOn = true, Loadout = loadout };
    RetailProgressRules.EnsureAnomaly(d, on, 12);
    string preview = on.AnomalyPreview;
    var restarted = RetailAdventureStore.Clone(new RetailAdventureSave { Adventures = { new RetailAdventureRecord { Adventure = "DALARAN", Mode = 5, Progress = on } } }).Adventures[0].Progress;
    var run = RetailProgressRules.StartHeistRun(r, restarted, false, 99);
    var offP = new RetailProgress { AnomalyOn = false, AnomalyPreview = "DALA_852", Loadout = loadout };
    var runOff = RetailProgressRules.StartHeistRun(r, offP, false, 99);
    Check("RD7.9 StartHeistRun with the toggle on puts the preview in the run and clears it; with it off the run has none and the preview stays",
        run.Anomaly == preview && restarted.AnomalyPreview == null && run.Chapter == 4 && run.Class == "SHAMAN" && runOff.Anomaly == null && offP.AnomalyPreview == "DALA_852"
            && r.BuildPlan(run).GlobalRules.Last() == preview);
    Check("RD7.10 a restart (store round trip) between the preview and Play keeps the preview and the toggle", restarted.AnomalyOn && preview != null && run.Anomaly == preview);
    var fresh = new RetailAdventureSave { Adventures = { new RetailAdventureRecord { Adventure = "LOOT", Mode = 1, Progress = new RetailProgress { Crowns = { "MAGE" } } } } };
    string freshXml = Xml(fresh);
    Check("RD7.12 a LOOT record's XML has none of the new progress members", new[] { "ChaptersWon", "ChapterWins", "<Counters", "AnomalyOn", "AnomalyPreview", "<Loadout", "Card=" }.All(x => !freshXml.Contains(x)));
});

// ------------------------------------------------------------ RD8 the save-key projection and the driver's decisions (Task 15)
Guard("RD8", () =>
{
    var r = Rules();
    var d = r.Data;
    var ids = new Dictionary<string, long>(StringComparer.Ordinal);
    long Db(string id) => string.IsNullOrEmpty(id) ? 0 : ids.TryGetValue(id, out var v) ? v : ids[id] = 1000 + ids.Count;
    string CardOf(long db) => ids.FirstOrDefault(x => x.Value == db).Key;
    // Numeric subkeys (the unlock counters 314-331) are keyed "#<n>".
    Dictionary<string, long[]> Map(IEnumerable<RetailKeyValue> keys) => keys.ToDictionary(k => k.Subkey ?? "#" + k.Id, k => k.Values);
    bool Is(Dictionary<string, long[]> k, string key, params long[] want) => k.TryGetValue(key, out var v) && v.SequenceEqual(want);
    string Text(IEnumerable<RetailKeyValue> keys) => string.Join("; ", keys.Select(k => k.ToString()));
    var mage = Row(d, "MAGE");

    // RD8.1 / RD8.2 no run: the unlock counters, the crowns and the locked-in loadout, per mode.
    var p = new RetailProgress { AnomalyOn = true, AnomalyPreview = "DALA_853" };
    p.BossWins.Add(new RetailCount { Class = "MAGE", Count = 7 });
    p.Counters.Add(new RetailCount { Class = mage.Powers[1].Counter, Count = 30 });
    p.Counters.Add(new RetailCount { Class = mage.Powers[2].Counter, Count = 3 });
    p.ChapterWins.Add(new RetailChapterCount { Chapter = 2, Class = "MAGE", Count = 1 });
    p.ChapterWins.Add(new RetailChapterCount { Chapter = 2, Class = "DRUID", Count = 2 });
    p.Loadout = new RetailHeistLoadout { Class = "MAGE", Chapter = 3, DeckId = mage.Decks[1].DeckId, Power = mage.Powers[1].Power };
    var k1 = Map(RetailKeys.Server(r, null, p, Db, 5));
    bool deckGate = RetailProgressRules.DeckOpen(mage.Decks[1], p, "MAGE", false) && !RetailProgressRules.DeckOpen(mage.Decks[2], p, "MAGE", false);
    Check("RD8.1 no run, Normal: MAGE BOSS_WINS 7 (deck 2 open, deck 3 locked), the power subkeys at their counters (318=30, 319=3, the rest 0), crowns on HERO_CARD_WING_2 (Squeamlish, Rakanishu in class order), the loadout 239/238/237/236 (chapter III's Normal scenario 3189), anomaly 246=1 and preview 392",
        deckGate && Is(k1, RetailKeys.BossWinsKey("MAGE"), 7) && Is(k1, "#318", 30) && Is(k1, "#319", 3) && Is(k1, "#314", 0) && Is(k1, "#331", 0)
            && Is(k1, RetailKeys.HeroCardWingKey(2), Db("DALA_Squeamlish"), Db("DALA_Rakanishu")) && !k1.ContainsKey(RetailKeys.HeroCardWingKey(1))
            && Is(k1, RetailKeys.SelectedHeroClass, mage.TagClass) && Is(k1, RetailKeys.SelectedScenario, 3189) && Is(k1, RetailKeys.SelectedDeck, mage.Decks[1].DeckId)
            && Is(k1, RetailKeys.SelectedHeroPower, Db(mage.Powers[1].Power)) && Is(k1, RetailKeys.SelectedAnomaly, 1) && Is(k1, RetailKeys.AnomalyPreview, Db("DALA_853"))
            && Is(k1, RetailKeys.SeenRunComplete, 1) && !k1.ContainsKey(RetailKeys.IsRunActive) && !k1.ContainsKey(RetailKeys.ScenarioId),
        Text(RetailKeys.Server(r, null, p, Db, 5).Where(k => k.Id > 0 || k.Subkey.Contains("SELECTED") || k.Subkey.Contains("WING"))));
    var hp = new RetailProgress { Loadout = new RetailHeistLoadout { Class = "MAGE", Chapter = 3, DeckId = mage.Decks[0].DeckId, Power = mage.Powers[0].ClientPower } };
    hp.BossWins.Add(new RetailCount { Class = "MAGE", Count = 2 });
    var k2 = Map(RetailKeys.Server(r, null, hp, Db, d.Heroic.ModeId));
    var k2u = Map(RetailKeys.Server(r, null, hp, Db, d.Heroic.ModeId, unlockEverything: true));
    Check("RD8.2 no run, Heroic: the same keys from the Heroic record only (BOSS_WINS 2, counters 0, no crown), chapter III's Heroic scenario 3330, the basic power as the client's HERO_08bp; UnlockEverything reads BOSS_WINS 15 and every power subkey at its value",
        Is(k2, RetailKeys.BossWinsKey("MAGE"), 2) && Is(k2, "#318", 0) && Is(k2, RetailKeys.SelectedScenario, 3330) && Is(k2, RetailKeys.SelectedHeroPower, Db("HERO_08bp"))
            && !k2.Keys.Any(x => x.Contains("_WING_")) && Is(k2, RetailKeys.SelectedAnomaly, 0) && !k2.ContainsKey(RetailKeys.AnomalyPreview)
            && Is(k2u, RetailKeys.BossWinsKey("MAGE"), 15) && Is(k2u, RetailKeys.BossWinsKey("DRUID"), 15)
            && d.Classes.SelectMany(c => c.Powers).Where(w => w.Subkey > 0).All(w => Is(k2u, "#" + w.Subkey, w.Value)));

    // RD8.3 an active Chapter V run at round 10 (with an anomaly).
    var s3 = Heist(r, cls: "MAGE", chapter: 5, anomaly: "DALA_851", seed: 11);
    for (int guard = 0; s3.Wins < 9 && s3.Active && guard < 40; guard++) WinAndPick(r, s3);
    var k3 = Map(RetailKeys.Server(r, s3, new RetailProgress(), Db));
    string HeroOf(string encounter) => r.EncounterRow(encounter).HeroCard;
    Check("RD8.3 Chapter V round 10: HERO_HEALTH 55, 12 NEXT_BOSS_FIGHT slots of the round's boss (Vargoth) and its printed Health, SCENARIO_ID 3191, IS_ANOMALY_MODE 1 with CURRENT_ANOMALY_MODE_CARD, FINAL_BOSS_HEALTH Khadgar's printed Health, no tavern override",
        s3.Wins == 9 && s3.Phase == RetailPhase.PreMatch && Is(k3, RetailKeys.HeroHealth, 55) && Is(k3, RetailKeys.NextBossFight, Enumerable.Repeat(Db(HeroOf(s3.Bosses[9])), 12).ToArray())
            && s3.Bosses[9] == "dala_67_vargoth" && Is(k3, RetailKeys.NextBossHealth, r.BossHealth(s3)) && Is(k3, RetailKeys.ScenarioId, 3191)
            && Is(k3, RetailKeys.IsAnomalyMode, 1) && Is(k3, RetailKeys.CurrentAnomaly, Db("DALA_851"))
            && Is(k3, RetailKeys.FinalBossHealth, RetailRun.PrintedHealth(r.EncounterRow("dala_60_khadgar"))) && !k3.ContainsKey(RetailKeys.ScenarioOverride)
            && Is(k3, RetailKeys.BossesDefeated, s3.Bosses.Take(9).Select(HeroOf).Select(Db).ToArray()) && Is(k3, RetailKeys.IsRunActive, 1),
        s3.Wins + " " + s3.Phase + " " + string.Join(",", s3.Bosses));

    // RD8.4 a run with deck mods: 368 / 369 pair each mod with the 1-based position of its card in DECK_CARD_LIST.
    RetailRunState AtVisit(string cls = "PALADIN", bool heroic = false, long seed = 77)
    {
        var s = Heist(r, cls: cls, heroic: heroic, seed: seed);
        for (int w = 0; w < 3; w++) WinAndPick(r, s);
        return s;
    }
    var s4 = AtVisit();
    int n4 = s4.Deck.Count;
    r.BeginMatch(s4);
    r.RecordOutcome(s4, DungeonRunOutcome.Win, Result(Ed(RunEdit.OpEnchant, 3, "DALA_908e"), Ed(RunEdit.OpAdd, -1, "CS2_182"), Ed(RunEdit.OpEnchant, n4, "DALA_906e"),
        Ed(RunEdit.OpEnchant, 3, "DALA_913e"), Ed(RunEdit.OpOpening, 0, null)));
    var k4 = Map(RetailKeys.Server(r, s4, new RetailProgress(), Db));
    var want368 = new List<long>(); var want369 = new List<long>();
    var slots4 = RetailRun.PlanSlots(s4);
    for (int i = 0; i < slots4.Count; i++) foreach (var m in slots4[i].Mods) { want368.Add(i + 1); want369.Add(Db(m)); }
    Check("RD8.4 deck mods: DECK_ENCHANTMENT_INDICES / DECK_ENCHANTMENTS name each mod's card by its position (two on slot 3 in the order gained, Round of Drinks on the added card, Right Hand Man's marker on slot 0)",
        want368.Count == 4 && Is(k4, RetailKeys.DeckEnchantmentIndices, want368.ToArray()) && Is(k4, RetailKeys.DeckEnchantments, want369.ToArray())
            && want369.Contains(Db("DALA_905e")) && want368.Count(x => x == 4) == 2 && want368.Contains(n4 + 1) && k4[RetailKeys.DeckCardList].Length == s4.Deck.Count + s4.Passives.Count
            && !Map(RetailKeys.Server(r, Heist(r), new RetailProgress(), Db)).ContainsKey(RetailKeys.DeckEnchantmentIndices),
        string.Join(",", want368) + " / " + string.Join(",", k4.TryGetValue(RetailKeys.DeckEnchantmentIndices, out var got) ? got : new long[0]));

    // RD8.5 a pending tavern visit: the tavern's scenario as the override and its host as the next boss.
    var s5 = AtVisit();
    var k5 = Map(RetailKeys.Server(r, s5, new RetailProgress(), Db));
    var s5h = AtVisit(heroic: true);
    var k5h = Map(RetailKeys.Server(r, s5h, new RetailProgress(), Db));
    var host5 = s5.Tavern.Host == d.Tavern.Bob.Hero ? d.Tavern.Bob : d.Tavern.Bartendotron;
    Check("RD8.5 a pending tavern visit: SCENARIO_OVERRIDE 3236 (Heroic 3359), NEXT_BOSS_FIGHT the host (8 slots) at its 40 Health; the round's boss stays undefeated",
        s5.Tavern != null && Is(k5, RetailKeys.ScenarioOverride, 3236) && Is(k5, RetailKeys.NextBossFight, Enumerable.Repeat(Db(s5.Tavern.Host), 8).ToArray())
            && Is(k5, RetailKeys.NextBossHealth, 40) && host5.Health == 40 && s5h.Tavern != null && Is(k5h, RetailKeys.ScenarioOverride, 3359)
            && Is(k5, RetailKeys.BossesDefeated, s5.Bosses.Take(3).Select(HeroOf).Select(Db).ToArray()) && Is(k5, RetailKeys.ScenarioId, 3005) && Is(k5h, RetailKeys.ScenarioId, 3328));

    // RD8.6 a pending Bolan reward: the treasure offer, and the client's treasure pick maps to the reward.
    var s6 = Heist(r, cls: "WARRIOR", chapter: 5, seed: 4);
    s6.Bosses[4] = d.Bolan.Encounter; s6.Wins = 4;
    r.BeginMatch(s6); r.RecordOutcome(s6, DungeonRunOutcome.Win, null);
    var k6 = Map(RetailKeys.Server(r, s6, new RetailProgress(), Db));
    var pick6 = RetailKeys.PickFromWrite(RetailKeys.ChosenTreasure, new long[] { 2 }, s6);
    var reward = s6.PendingReward.Offered.ToList();
    r.PickReward(s6, 1);
    var k6b = Map(RetailKeys.Server(r, s6, new RetailProgress(), Db));
    var pick6b = RetailKeys.PickFromWrite(RetailKeys.ChosenTreasure, new long[] { 1 }, s6);
    Check("RD8.6 a pending Bolan reward is the TREASURE_OPTION (DAL map §H, provisional); CHOSEN_TREASURE [2] is (reward, 1); once picked the round's passive offer follows as (treasure, n)",
        reward.Count == 3 && Is(k6, RetailKeys.TreasureOption, reward.Select(Db).ToArray()) && pick6 == ("reward", 1) && RetailKeys.TreasurePickKind(s6) == RetailKeys.PickTreasure
            && s6.PendingTreasure != null && Is(k6b, RetailKeys.TreasureOption, s6.PendingTreasure.Offered.Select(Db).ToArray()) && pick6b == ("treasure", 0)
            && RetailKeys.PickFromWrite(RetailKeys.ChosenTreasure, new long[] { 2 }) == ("treasure", 1));

    // RD8.7 PlayWithoutRun, EntrySubscene, the kept selections and LoadoutReady.
    var lootData = RetailAdventureData.Parse(lootJson, bucketsJson);
    var gilData = RetailAdventureData.Parse(gilJson, bucketsJson);
    var trlData = RetailAdventureData.Parse(trlJson, bucketsJson);
    var run7 = Heist(r);
    bool play = RetailDriverRules.PlayWithoutRun(d, 0) == "client" && RetailDriverRules.PlayWithoutRun(d, 0, true) == "start" && RetailDriverRules.PlayWithoutRun(d, 2, false) == "client"
        && RetailDriverRules.PlayWithoutRun(lootData, 0, true) == "client" && RetailDriverRules.PlayWithoutRun(gilData, 0) == "client"
        && RetailDriverRules.PlayWithoutRun(trlData, 0, true) == "ignore" && RetailDriverRules.PlayWithoutRun(trlData, 1) == "start";
    bool entry = RetailDriverRules.EntrySubscene(d, 5, null) == "LOCATION_SELECT" && RetailDriverRules.EntrySubscene(d, 7, null) == "LOCATION_SELECT"
        && RetailDriverRules.EntrySubscene(d, 5, null, true) == "DUNGEON_CRAWL" && RetailDriverRules.EntrySubscene(d, 7, run7) == "DUNGEON_CRAWL"
        && RetailDriverRules.EntrySubscene(lootData, 1, null) == "DUNGEON_CRAWL" && RetailDriverRules.EntrySubscene(trlData, 5, null) == "DUNGEON_CRAWL"
        && RetailDriverRules.EntrySubscene(gilData, 6, null) == "BONUS_CHALLENGE";
    string[] selections = { RetailKeys.SelectedScenario, RetailKeys.SelectedHeroPower, RetailKeys.SelectedDeck, RetailKeys.SelectedAnomaly };
    bool kept = selections.All(x => RetailDriverRules.KeepServerWrite(x, d) && !RetailDriverRules.KeepServerWrite(x, lootData) && !RetailDriverRules.KeepServerWrite(x, trlData) && !RetailDriverRules.KeepServerWrite(x))
        && RetailDriverRules.KeepServerWrite(RetailKeys.SelectedHeroClass, d) && RetailDriverRules.KeepServerWrite(RetailKeys.ChosenTreasure, d)
        && !RetailDriverRules.KeepServerWrite(RetailKeys.DeckCardList, d) && !RetailDriverRules.KeepServerWrite(RetailKeys.ScenarioOverride, d)
        && RetailDriverRules.KeepClientWrite("DUNGEON_CRAWL_AWARDED_DECKS", d) && !RetailDriverRules.KeepClientWrite("DUNGEON_CRAWL_AWARDED_DECKS", lootData)
        && RetailDriverRules.KeepClientWrite("DAL_DUNGEON_HAS_SEEN_TAVERN_MAGE_VO", d);
    var lp = new RetailProgress();
    Db("HERO_08bp"); Db(mage.Powers[2].Power);
    var applied = new List<string>
    {
        RetailDriverRules.KeepSelection(d, 5, lp, RetailKeys.SelectedHeroClass, mage.TagClass, CardOf),
        RetailDriverRules.KeepSelection(d, 5, lp, RetailKeys.SelectedScenario, 3190, CardOf),
        RetailDriverRules.KeepSelection(d, 5, lp, RetailKeys.SelectedDeck, mage.Decks[0].DeckId, CardOf),
        RetailDriverRules.KeepSelection(d, 5, lp, RetailKeys.SelectedHeroPower, Db("HERO_08bp"), CardOf),
        RetailDriverRules.KeepSelection(d, 5, lp, RetailKeys.SelectedAnomaly, 1, CardOf),
        RetailDriverRules.KeepSelection(d, 5, lp, RetailKeys.SelectedScenario, 3330, CardOf),
        RetailDriverRules.KeepSelection(lootData, 1, lp, RetailKeys.SelectedDeck, 5, CardOf),
    };
    bool selectionOk = string.Join("|", applied) == "class=MAGE|chapter=4|deck=" + mage.Decks[0].DeckId + "|power=" + mage.Power + "|anomaly=on||"
        && lp.Loadout.Chapter == 4 && lp.AnomalyOn;
    var hl = new RetailProgress();
    RetailDriverRules.KeepSelection(d, 7, hl, RetailKeys.SelectedScenario, 3330, CardOf);
    var normalWon = new RetailProgress { ChaptersWon = { 4 } };
    bool ready = RetailDriverRules.LoadoutReady(d, 5, lp, null, false) && !RetailDriverRules.LoadoutReady(d, 7, lp, null, false)
        && RetailDriverRules.LoadoutReady(d, 7, lp, normalWon, false) && RetailDriverRules.LoadoutReady(d, 7, lp, null, true) && hl.Loadout.Chapter == 3
        && !RetailDriverRules.LoadoutReady(d, 5, new RetailProgress(), null, true) && !RetailDriverRules.LoadoutReady(lootData, 1, lp, null, true);
    lp.Loadout.DeckId = mage.Decks[2].DeckId;
    bool deckLocked = !RetailDriverRules.LoadoutReady(d, 5, lp, null, false) && RetailDriverRules.LoadoutReady(d, 5, lp, null, true);
    lp.Loadout.DeckId = mage.Decks[0].DeckId; lp.Loadout.Power = mage.Powers[2].Power;
    bool powerLocked = !RetailDriverRules.LoadoutReady(d, 5, lp, null, false) && RetailDriverRules.LoadoutReady(d, 5, lp, null, true);
    lp.Loadout.Power = Row(d, "DRUID").Powers[1].Power;
    bool otherClass = !RetailDriverRules.LoadoutReady(d, 5, lp, null, true);
    Check("RD8.7 PlayWithoutRun: the Heist 'start' with a ready loadout, else 'client' (LOOT, GIL, TRL unchanged); EntrySubscene: the Heist's chapter book LOCATION_SELECT with no run (the playmat once a loadout is locked in or a run exists); the kept selections 236-238 / 246 (the Heist only) and AWARDED_ client writes; KeepSelection maps each write; LoadoutReady needs an open deck, an open power of the class and in Heroic the chapter's Heroic gate",
        play && entry && kept && selectionOk && ready && deckLocked && powerLocked && otherClass,
        $"play={play} entry={entry} kept={kept} sel={selectionOk}:{string.Join("|", applied)} ready={ready} deck={deckLocked} power={powerLocked} other={otherClass}");

    // RD8.8 ChapterWingProgress.
    var n8 = new RetailProgress { ChaptersWon = { 2, 3 } };
    var h8 = new RetailProgress { ChaptersWon = { 3 } };
    string table = string.Join(" ", d.Chapters.Select(c => c.Chapter + ":" + RetailDriverRules.ChapterWingProgress(c.Chapter, n8, h8, 5, false) + RetailDriverRules.ChapterWingProgress(c.Chapter, n8, h8, 7, true)
        + RetailDriverRules.ChapterWingProgress(c.Chapter, null, null, 7, false)));
    Check("RD8.8 ChapterWingProgress: 1 owned, 2 won in Normal, 3 won in Heroic (UnlockEverything at least 2); a Normal mission needs 1 and grants 2, a Heroic one needs 2 and grants 3",
        table == "1:121 2:221 3:331 4:121 5:121" && RetailDriverRules.ChapterRequires(false) == 1 && RetailDriverRules.ChapterRequires(true) == 2
            && RetailDriverRules.ChapterGrants(false) == 2 && RetailDriverRules.ChapterGrants(true) == 3, table);

    // RD8.9 LOOT, GIL and TRL: the same keys whatever the new arguments; the card-back receipt names.
    var same = new List<string>();
    foreach (var (name, data, cls) in new[] { ("LOOT", lootData, "MAGE"), ("GIL", gilData, lootData.Classes.Count > 0 ? gilData.Classes[0].Class : null), ("TRL", trlData, (string)null) })
    {
        var rr = new RetailRun(data, new DungeonRun(shared));
        var pp = new RetailProgress { Crowns = { "MAGE" }, AnomalyOn = true, Loadout = new RetailHeistLoadout { Class = "MAGE", Chapter = 1 } };
        pp.BossWins.Add(new RetailCount { Class = "MAGE", Count = 3 });
        string plain = Text(RetailKeys.Server(rr, null, pp, Db)), wide = Text(RetailKeys.Server(rr, null, pp, Db, 7, true));
        if (plain != wide) same.Add(name + " no run");
        if (cls != null)
        {
            var rs = rr.NewRun(cls, 5);
            if (Text(RetailKeys.Server(rr, rs, pp, Db)) != Text(RetailKeys.Server(rr, rs, pp, Db, 7, true))) same.Add(name + " run");
        }
    }
    Check("RD8.9 LOOT, GIL and TRL keys are the same with a mode and UnlockEverything (no chapter key); card-back receipts 'candle-king', 'prize-of-shadows', 'got-away-with-it'",
        same.Count == 0 && RetailDriverRules.RewardKey("Candle King") == "candle-king" && RetailDriverRules.RewardKey(d.Rewards.CardBack.Name) == "prize-of-shadows"
            && RetailDriverRules.RewardKey(d.Heroic.CardBack.Name) == "got-away-with-it" && RetailDriverRules.RewardKey("Rumble Runner") == "rumble-runner",
        string.Join(",", same));
});

Console.WriteLine($"RESULT {passes} passed, {failures} failed");
