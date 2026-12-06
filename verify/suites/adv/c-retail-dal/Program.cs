using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// c-retail-dal: the retail Dalaran Heist (DALARAN 438, Normal mode 5 and Heroic mode 7) rules, data and saves, headless
// (plan docs/superpowers/plans/2026-12-06-dalaran-heist-retail.md).
//   RD1  the shipped run definition (data/retail-adventures/dal-v1.json + buckets.json "The Dalaran Heist") parses, carries the
//        research values and the owner's rulings of 2026-12-05 (Q1-Q14) and 2026-12-06 (F-1..F-15), and validates against the
//        shared encounters (Task 2)
//   RD2  boss content (Task 3): the data validates with no error, every admission lift is used and needed, and the shared data
//        and the LOOT, GIL and TRL files are byte for byte the branch base's
//   RD3  boss decks per level and mode (Task 4): RetailRun.DrawLevelDeck's sizes, limits, modes, order and repeatability for
//        every boss, mode, level and seeds 1-200, every pool card drawn, the named sizes, and BossDeckFor's Heist branch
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

// The open owner questions the file carries as provisional entries: plan Open O1 loot.weighting and O6 bolan.missingRoom
// (O2's counter readings and chunk 1's O15 / O16 pool sizes were ruled by the owner on 2026-12-06). Lowered as rulings land.
const int OpenQuestions = 2;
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
    Check("RD1.11 provisional entries equal the open questions (" + OpenQuestions + ": loot.weighting, bolan.missingRoom); every source reference resolves to a URL, a client row or an owner ruling",
        d.Provisional.Count == OpenQuestions
            && d.Provisional.Select(p => p.Path).SequenceEqual(new[] { "loot.weighting", "bolan.missingRoom" })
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

    // The branch base's bytes (wip/retail-dal 669d3d5), line ends normalized: the combined mode's data and the other retail files.
    var baseHashes = new Dictionary<string, string>
    {
        ["dungeon-run/catalog-v1.json"] = "bb6d82a90fbd5ce890764a249790770b65d90e3bf530923b6c85b74bf1a2474a",
        ["dungeon-run/encounters-v1.json"] = "5b770bafd935896ec5bd31bc4c133817a11da08257c90e843118ecc29850caf5",
        ["dungeon-run/pool-v1.json"] = "a7c7a59a6b39b8344e884306454c93dd7ac092c22e2189a1a0fde8e31c0100d2",
        ["dungeon-run/run-v1.json"] = "06aff301eb5cc86521ccf0e6b223d23f582f4f8a16222343fbf50457c8d11d7a",
        ["dungeon-run/schedule-v1.json"] = "834914a6503247fc17fe5ed3f1c585c4cfaea9c6ea284272ad408942ae2ff851",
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
    var files = Directory.GetFiles(Path.Combine(VerifyPaths.Data, "dungeon-run"), "*.json").Select(f => "dungeon-run/" + Path.GetFileName(f))
        .Concat(new[] { "retail-adventures/loot-v1.json", "retail-adventures/gil-v1.json", "retail-adventures/trl-v1.json" }).OrderBy(f => f, StringComparer.Ordinal).ToList();
    var changed = files.Where(f => !baseHashes.TryGetValue(f, out var want) || Sha(f) != want).ToList();
    Check("RD2.3 data/dungeon-run/*.json, loot-v1.json, gil-v1.json and trl-v1.json are the branch base's bytes (SHA-256)",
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

Console.WriteLine($"RESULT {passes} passed, {failures} failed");
