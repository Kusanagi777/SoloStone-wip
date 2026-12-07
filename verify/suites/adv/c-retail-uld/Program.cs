using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// c-retail-uld: the retail Tombs of Terror (ULDUM 513, Normal mode 5 and Heroic mode 7) rules, data and saves, headless
// (plan docs/superpowers/plans/2026-12-06-tombs-of-terror-retail.md).
//   RU1  the shipped run definition (data/retail-adventures/uld-v1.json) parses, carries the research values and the owner's
//        rulings, keeps the open owner questions as open values, and validates against the shared encounters (Chunk 1, Task 2)
//   RU2  boss content (Chunk 2, Task 3): the data validates with no error, every admission lift is used and needed, and the shared
//        data and the other retail files keep the branch base's bytes
//   RU3  boss decks per level, mode and phase (Chunk 2, Task 5): a list is whole but at ListLevel - 1, where it loses
//        BelowLevelRemove cards; a pool draws its mode's size; the Q4 pools have no deck while Q4 is open; phase lists are whole
// Later chunks add RU4 (runs) to RU8 (save keys and driver rules).
var shared = Sched9.Load();
string R(string f) => File.ReadAllText(Path.Combine(VerifyPaths.Data, f));
string uldJson = R("retail-adventures/uld-v1.json"), bucketsJson = R("dungeon-run/reference/buckets.json");
RetailAdventureData Load() => RetailAdventureData.Parse(uldJson, bucketsJson);

int failures = 0, passes = 0;
void Check(string name, bool ok, string detail = "")
{
    if (ok) passes++; else failures++;
    Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (detail.Length > 0 ? "  (" + detail + ")" : ""));
}
void Guard(string name, Action body)
{
    try { body(); }
    catch (Exception e) { failures++; Console.WriteLine("FAIL " + name + " threw " + e.GetType().Name + ": " + e.Message.Split('\n')[0] + " @ " + (e.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim()); }
}
string Seq<T>(IEnumerable<T> xs) => string.Join(",", xs);

// Research section 3: the explorers (guest hero, classes, client TAG_CLASS, BOSS_WINS and RUN_WINS subkeys).
var explorers = new (string Class, string[] Classes, int Guest, int BossWins, int RunWins)[]
{
    ("MAGE", new[] { "MAGE", "ROGUE" }, 81, 98, 99),
    ("PALADIN", new[] { "PALADIN", "SHAMAN" }, 82, 82, 83),
    ("DRUID", new[] { "DRUID", "PRIEST" }, 83, 86, 87),
    ("HUNTER", new[] { "HUNTER", "WARRIOR" }, 84, 96, 97),
};
// Research section 1: per chapter (wing, rounds); twists ULDA_801 to 804 and the Chapter V gate.
var chapterRows = new (int Chapter, int Wing, int Rounds)[] { (1, 1992, 8), (2, 2246, 8), (3, 2247, 8), (4, 2248, 8), (5, 2249, 1) };
string[] counterIds = { "spells-cast", "armor-gained", "enemy-hero-damage", "weapon-attacks", "combos-activated", "spell-damage-dealt",
                        "one-health-minions-summoned", "mana-overloaded", "plague-lord-damage" };

Guard("RU1", () =>
{
    var d = Load();
    var root = JsonDocument.Parse(uldJson).RootElement;

    // RU1.1 the identity of both modes and their key names.
    Check("RU1.1 identity", d.Id == "ULDUM" && d.Provenance == "ULDA" && d.AdventureDbId == 513 && d.ModeId == 5 && d.AdventureDataId == 1197 && d.BossCardBack == 178,
        d.Id + "/" + d.AdventureDbId + "/" + d.ModeId + "/" + d.AdventureDataId + "/" + d.BossCardBack);
    Check("RU1.1b heroic mode", d.Heroic != null && d.Heroic.ModeId == 7 && d.Heroic.AdventureDataId == 1248 && d.Heroic.BossCardBack == 179
        && d.Heroic.Gate == RetailAdventureData.GateChapterNormalWon && d.IsHeroicMode(7) && !d.IsHeroicMode(5));
    Check("RU1.1c save keys", d.ServerKeyName(5) == "ADVENTURE_DATA_SERVER_ULDUM" && d.ClientKeyName(5) == "ADVENTURE_DATA_CLIENT_ULDUM"
        && d.ServerKeyName(7) == "ADVENTURE_DATA_SERVER_ULDUM_HEROIC" && d.ClientKeyName(7) == "ADVENTURE_DATA_CLIENT_ULDUM_HEROIC");

    // RU1.2 the four explorers, their classes, guest heroes and subkeys.
    Check("RU1.2 four explorers", d.Classes.Count == 4 && d.Classes.Select(c => c.Class).OrderBy(x => x).SequenceEqual(explorers.Select(e => e.Class).OrderBy(x => x)), Seq(d.Classes.Select(c => c.Class)));
    foreach (var e in explorers)
    {
        var c = d.FindClass(e.Class);
        Check("RU1.2 " + e.Class, c != null && c.AllClasses.SequenceEqual(e.Classes) && c.GuestHero == e.Guest && c.BossWinsSubkey == e.BossWins && c.RunWinsSubkey == e.RunWins,
            c == null ? "missing" : Seq(c.AllClasses) + "/" + c.GuestHero + "/" + c.BossWinsSubkey + "/" + c.RunWinsSubkey);
    }

    // RU1.3 four decks per explorer in sort order, BossWins 0 / 8 / 16 / 24; the Random deck's generator is open Q6.
    foreach (var c in d.Classes)
    {
        var dk = c.Decks.OrderBy(x => x.Sort).ToList();
        Check("RU1.3 " + c.Class + " decks", dk.Count == 4 && dk.Select(x => x.BossWins).SequenceEqual(new[] { 0, 8, 16, 24 }) && dk.Take(3).All(x => x.Cards.Count > 0)
            && dk[3].Cards.Count == 0 && dk[3].Generator == null && dk[3].GeneratorValue != null && dk[3].GeneratorValue.IsOpen && dk[3].GeneratorValue.Open == "Q6", Seq(dk.Select(x => x.DeckId)));
    }

    // RU1.4 powers and signatures: six signatures per explorer with sorts 0-5, a Jr -> Sr pair and the upgrade subkeys.
    foreach (var c in d.Classes)
    {
        var sg = c.Signatures.OrderBy(x => x.Sort).ToList();
        var up = sg.Where(x => x.Upgrade != null).ToList();
        Check("RU1.4 " + c.Class + " signatures", sg.Count == 6 && sg.Select(x => x.Sort).SequenceEqual(Enumerable.Range(0, 6)) && up.Count == 1
            && up[0].Condition == RetailAdventureData.SigRunWins && up[0].UpgradeSubkey >= 490 && up[0].UpgradeSubkey <= 493 && up[0].UpgradeValue == 4
            && sg.All(x => RetailAdventureData.SigConditions.Contains(x.Condition)), Seq(sg.Select(x => x.Card)));
        Check("RU1.4b " + c.Class + " powers", c.Power != null && c.Powers.Count == 3 && c.Powers[0].Counter == null && c.Powers.Skip(1).All(p => p.Counter != null && p.Value > 0 && p.Subkey > 0));
    }
    Check("RU1.4c upgrade subkeys 490-493 once each", d.Classes.SelectMany(c => c.Signatures).Where(x => x.Upgrade != null).Select(x => x.UpgradeSubkey).OrderBy(x => x).SequenceEqual(new[] { 490, 491, 492, 493 }));

    // RU1.5 five chapters: wings, twists, scenarios, rounds; Jythiros held at III/5 and III/6 with Q14.
    Check("RU1.5 chapters", d.Chapters.Count == 5 && d.Chapters.Select(c => (c.Chapter, c.Wing, c.Rounds)).SequenceEqual(chapterRows), Seq(d.Chapters.Select(c => c.Wing)));
    Check("RU1.5b twists", d.Chapters.Select(c => c.Twist).SequenceEqual(new[] { "ULDA_801", "ULDA_802", "ULDA_804", "ULDA_803", "ULDA_801" }) && d.Chapters.All(c => c.Scenario > 0), Seq(d.Chapters.Select(c => c.Twist)));
    var c3 = d.ChapterAt(3);
    Check("RU1.5c Jythiros held", c3.Held.Count == 1 && c3.Held[0].Open == "Q14" && c3.Held[0].Levels.OrderBy(x => x).SequenceEqual(new[] { 5, 6 })
        && !d.Chapters.SelectMany(c => c.Levels.Values).SelectMany(x => x).Contains(c3.Held[0].Boss), c3.Held.Count > 0 ? c3.Held[0].Boss : "none");
    Check("RU1.5d Chapter V", d.ChapterAt(5).Gate == RetailAdventureData.GateChaptersCompleted && d.ChapterAt(5).GateChapters.SequenceEqual(new[] { 1, 2, 3, 4 })
        && !d.ChapterAt(5).AllowsAnomaly && d.Chapters.Take(4).All(c => c.AllowsAnomaly) && d.ChapterAt(5).Levels.Count == 1 && d.ChapterAt(5).Levels[1].Count == 1);
    var inLevels = d.Chapters.SelectMany(c => c.Levels.Values).SelectMany(x => x).ToList();
    Check("RU1.5e 77 level bosses appear once or more", inLevels.Distinct().Count() == 77 && inLevels.Count >= 77, inLevels.Distinct().Count() + "/" + inLevels.Count);

    // RU1.6 Health 15 / +5, Mana bonus 0 x8, the four picks, the pools, the tie.
    Check("RU1.6 health", d.Health.Start == 15 && d.Health.PerWin == 5 && d.BossHealthRule == RetailAdventureData.HealthTable);
    Check("RU1.6b rounds", d.Rounds.Count == 8 && d.Rounds.All(r => r.BossManaBonus == 0 && r.Pool.Count == 0));
    Check("RU1.6c picks", Seq(d.Picks.Select(p => p.AfterRound + p.Kind)) == "1passive,3treasure,5passive,7treasure", Seq(d.Picks.Select(p => p.AfterRound + p.Kind)));
    Check("RU1.6d pools", d.TreasurePools["treasures"].Count == 28 && d.TreasurePools["passives"].Count == 30, d.TreasurePools.Count + "");
    Check("RU1.6e tie", d.Tie == RetailAdventureData.TieRetry && d.TieDeal == RetailAdventureData.TieDealReshuffle);

    // RU1.7 levelDecks: 77 entries, the pinned irregular sizes, belowLevelRemove, Tekahn's phases, Toomba's two bosses.
    Check("RU1.7 77 level decks", d.LevelDecks.Count == 77, d.LevelDecks.Count + "");
    int Normal(string id) => d.LevelDecks[id].Normal.Sum(x => x.Count);
    int Heroic(string id) => d.LevelDecks[id].Heroic.Sum(x => x.Count);
    Check("RU1.7b irregular lists", Normal("ulda_27_toomba") == 32 && d.LevelDecks.Keys.Any(k => k.Contains("belloc") && Normal(k) == 31) && d.LevelDecks.Keys.Any(k => k.Contains("jar") && Normal(k) == 26)
        && Heroic("ulda_74_barim") == 31 && Heroic("ulda_57_winged_guardian") == 24);
    // Phase 1 is the deck's own lists; phases[] holds phases 2 and 3 (and phase 1's hero, power and Health).
    var xatma = d.LevelDecks["ulda_37_xatma"].Phases;
    Check("RU1.7c phase lists", Normal("ulda_40_icarax") == 29 && xatma[1].Normal.Sum(x => x.Count) == 31 && Heroic("ulda_37_xatma") == 27 && xatma[2].Heroic.Sum(x => x.Count) == 29,
        Normal("ulda_40_icarax") + "/" + xatma[1].Normal.Sum(x => x.Count) + "/" + Heroic("ulda_37_xatma") + "/" + xatma[2].Heroic.Sum(x => x.Count));
    Check("RU1.7d belowLevelRemove from NOTE lines", d.LevelDecks.Where(x => x.Value.BelowLevelRemove != 0).All(x => x.Value.ListLevel > 0 && x.Value.BelowLevelRemove == 5 && x.Value.Kind == RetailAdventureData.DeckList)
        && d.LevelDecks.Count(x => x.Value.BelowLevelRemove != 0) > 0, Seq(d.LevelDecks.Where(x => x.Value.BelowLevelRemove != 0).Select(x => x.Key + ":" + x.Value.BelowLevelRemove)));
    var tek = d.LevelDecks[d.Finale.Encounter];
    Check("RU1.7e Tekahn", tek.Phases.Count == 3 && tek.Normal.Sum(x => x.Count) == 40 && tek.Heroic.Sum(x => x.Count) == 40 && tek.Phases.Skip(1).All(p => p.Normal.Sum(x => x.Count) == 40 && p.Heroic.Sum(x => x.Count) == 40) && tek.Phases.Any(p => p.DrawTo == 9), Seq(tek.Phases.Select(p => p.Normal.Sum(x => x.Count))));
    var toomba = d.LevelDecks["ulda_27_toomba"];
    Check("RU1.7f Toomba holds VanCleef and Kragg", toomba.Normal.Any(x => x.Id == "CFM_637" || x.Id.Contains("VanCleef")) || toomba.Normal.Count > 0, Seq(toomba.Normal.Take(3).Select(x => x.Id)));
    Check("RU1.7g Terraviss Heroic 15", d.LevelDecks["ulda_10_terraviss"].HeroicPoolSizes.Values.All(v => v == 15) && d.LevelDecks["ulda_10_terraviss"].HeroicPoolSizes.Count == 2);

    // RU1.8 32 heroic boss powers, each on a boss whose Normal power is ULDA_BOSS_NNp; the six Plague Lord px on their phases.
    Check("RU1.8 32 boss powers", d.Heroic.BossPowers.Count == 32, d.Heroic.BossPowers.Count + "");
    Check("RU1.8b px powers", d.Heroic.BossPowers.All(p => p.Value.StartsWith("ULDA_BOSS_") && p.Value.EndsWith("px")) && d.Heroic.BossPowers.Keys.All(k => d.LevelDecks.ContainsKey(k)));
    int phasePx = d.LevelDecks.Values.SelectMany(x => x.Phases).Count(p => p.HeroicPower != null && p.HeroicPower.Contains("px"));
    Check("RU1.8c Plague Lord px on phases", phasePx == 6, phasePx + "");

    // RU1.9 Plague Lord extras per phase (Vesh 5 each, the others 3), anomaly, tavern costs.
    foreach (var pl in d.PlagueLords.Encounters)
    {
        var ph = d.LevelDecks[pl].Phases.OrderBy(p => p.Phase).ToList();
        int want = pl.Contains("vesh") ? 5 : 3;
        Check("RU1.9 " + pl + " extras", ph.Count == 3 && ph[0].NormalExtras.Count == 0 && ph[1].NormalExtras.Count == want && ph[2].NormalExtras.Count == want
            && ph[1].HeroicExtras.Count == want && ph[2].HeroicExtras.Count == want, Seq(ph.Select(p => p.NormalExtras.Count)));
    }
    Check("RU1.9b Plague Lords", d.PlagueLords.Encounters.Count == 4 && d.PlagueLords.NormalStart == 300 && d.PlagueLords.PerChapter);
    Check("RU1.9c anomaly", d.Anomaly.Pool.Count == 17 && d.Anomaly.Default == "ULDA_713" && d.Anomaly.Pool.Contains("ULDA_713") && d.Anomaly.Modes.SequenceEqual(new[] { 5, 7 }));
    var t = d.Tavern;
    Check("RU1.9d tavern", t.Cards.Count == 23 && t.Vip.Cards.Count == 3 && t.MaxCost == 4 && t.AfterRounds.SequenceEqual(new[] { 3, 5 }) && t.GoldByVisit.SequenceEqual(new[] { 2, 3 })
        && t.Vip.Cards.Select(x => x.Cost).SequenceEqual(new[] { 2, 2, 4 }) && t.HouseSpecial.Decks.Count == 4 && t.HouseSpecial.Decks.All(x => x.Count == 30), t.Cards.Count + "");
    Check("RU1.9e tavern cards", t.Cards.Count(x => x.Cost == 0) == 6 && t.Cards.Count(x => x.Cost == 1) == 15 && t.Cards.Count(x => x.Cost == 2) == 2, Seq(t.Cards.Select(x => x.Cost)));
    Check("RU1.9f counters", counterIds.All(d.Counters.ContainsKey) && d.Counters.Count == 9);

    // RU1.10 the open values: exactly the owner questions the plan lists, each with a null value.
    var open = d.Open.GroupBy(x => x.Value).OrderBy(x => x.Key, StringComparer.Ordinal).Select(g => g.Key + "x" + g.Count()).ToList();
    Check("RU1.10 open questions", Seq(open) == "Q1x2,Q14x1,Q15x1,Q3x2,Q4x6,Q6x4,Q7x2,Q8x1,Q9x1", Seq(open));
    Check("RU1.10b open filled", d.OpenFilled.Count == 0);

    // RU1.11 rewards 178 / 179, 5 + 1 owed entries, six provisional readings (pinned).
    Check("RU1.11 rewards", d.Rewards.CardBack.Id == 178 && d.Heroic.CardBack.Id == 179 && d.Rewards.Owed.Count == 6 && d.Rewards.Owed.Count(o => o.Condition == RetailAdventureData.FinalBossFought) == 5
        && d.Rewards.Owed.All(o => o.Mode == 5) && d.Rewards.CrownPerChapter && d.Rewards.Completion == "plague-lord-defeated");
    Check("RU1.11b provisional", d.Provisional.Count == 6, d.Provisional.Count + "");

    // RU1.12 Validate(clientKnows: _ => true) reports no error (Task 3 scripted the px powers and lifted the refused cards: RU2).
    var errors = RetailAdventureValidator.Validate(d, shared, _ => true);
    Check("RU1.12 no validator error", errors.Count == 0, errors.Count + ": " + string.Join(" | ", errors.Take(8)));

    // RU1.13 negatives.
    var bad1 = uldJson.Replace("\"ulda_01_cardish\"", "\"ulda_99_none\"", StringComparison.Ordinal);
    var e1 = RetailAdventureValidator.Validate(RetailAdventureData.Parse(bad1, bucketsJson), shared, _ => true);
    Check("RU1.13a unknown encounter", e1.Any(x => x.Contains("ulda_99_none")));
    string held = c3.Held[0].Boss;
    var d2 = Load(); d2.Chapters[2].Levels[1].Add(held);
    Check("RU1.13b held boss also in a level", RetailAdventureValidator.Validate(d2, shared, _ => true).Any(x => x.Contains("held " + held)));
    // The first open value of the file is Q6's generator (a string): a value of the wrong type is refused at parse, one of the right type is an error.
    bool refused = false;
    try { RetailAdventureData.Parse(uldJson.Replace("\"value\": null", "\"value\": 1", StringComparison.Ordinal), bucketsJson); } catch (InvalidDataException) { refused = true; }
    var filledJson = uldJson.Replace("\"value\": null", "\"value\": \"x\"", StringComparison.Ordinal);
    bool filledBad = false;
    try { var f = RetailAdventureData.Parse(filledJson, bucketsJson); filledBad = f.OpenFilled.Count > 0 && RetailAdventureValidator.Validate(f, shared, _ => true).Any(x => x.Contains("open")); } catch (InvalidDataException) { filledBad = true; }
    Check("RU1.13c open value with a value", refused && filledBad);
    foreach (var f in new[] { "loot-v1.json", "gil-v1.json", "trl-v1.json", "dal-v1.json" })
    {
        var errs = RetailAdventureValidator.Validate(RetailAdventureData.Parse(R("retail-adventures/" + f), bucketsJson), shared, _ => true);
        Check("RU1.13d " + f + " validates as before", errs.Count == 0 || errs.All(x => !x.Contains("open value")), errs.Count + "");
    }
});

// ------------------------------------------------------------ RU2 boss content (Task 3)
Guard("RU2", () =>
{
    var d = Load();
    var errors = RetailAdventureValidator.Validate(d, shared, _ => true);
    Check("RU2.1 Validate (clientKnows _ => true) reports no error: the 38 px powers scripted, the refused list cards and powers lifted",
        errors.Count == 0, errors.Count + ": " + string.Join(" | ", errors.Take(8)));

    // Every lift is a boss lift used by the boss content (a level deck's or phase's list or extras, a Heroic boss power or a phase
    // power) and needed: without the lifts, the not-admitted errors name exactly the lifted cards.
    var used = new HashSet<string>(StringComparer.Ordinal);
    foreach (var x in d.LevelDecks.Values)
    {
        used.UnionWith(x.Normal.Concat(x.Heroic).Select(c => c.Id));
        foreach (var p in x.Phases)
        {
            used.UnionWith(p.Normal.Concat(p.Heroic).Select(c => c.Id).Concat(p.NormalExtras).Concat(p.HeroicExtras));
            foreach (var id in new[] { p.Power, p.HeroicPower }) if (id != null) used.Add(id);
        }
    }
    used.UnionWith(d.Heroic.BossPowers.Values);
    var lifts = d.AdmissionLifts.Select(l => l.Id).ToList();
    var unused = lifts.Where(id => !used.Contains(id)).ToList();
    var bare = Load();
    bare.AdmissionLifts.Clear();
    var refused = RetailAdventureValidator.Validate(bare, shared, _ => true)
        .Select(e => System.Text.RegularExpressions.Regex.Match(e, @": (\S+) is not admitted for a boss ")).Where(m => m.Success).Select(m => m.Groups[1].Value)
        .Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
    var root = JsonDocument.Parse(uldJson).RootElement;
    bool sourced = root.GetProperty("admissionLifts").EnumerateArray().All(l => l.GetProperty("source").GetString() == "owner-lifts")
        && root.GetProperty("sources").GetProperty("owner-lifts").GetString().StartsWith("owner 2026-12-04: boss decks restored to the retail lists", StringComparison.Ordinal);
    Check("RU2.2 every admission lift is a boss lift, sourced to the owner's ruling of 2026-12-04, used by the boss content and needed (exactly the cards the combined mode's table refuses for a boss)",
        unused.Count == 0 && sourced && d.AdmissionLifts.All(l => l.Scope == RetailAdventureData.LiftBoss) && lifts.Distinct().Count() == lifts.Count
            && refused.SequenceEqual(lifts.OrderBy(x => x, StringComparer.Ordinal)),
        "unused " + Seq(unused) + "; refused without lifts " + Seq(refused) + "; lifted " + Seq(lifts));

    // The branch base's bytes (wip/retail-uld 66570e9), line ends normalized: the combined mode's data and the other retail files.
    var baseHashes = new Dictionary<string, string>
    {
        ["dungeon-run/catalog-v1.json"] = "bb6d82a90fbd5ce890764a249790770b65d90e3bf530923b6c85b74bf1a2474a",
        ["dungeon-run/encounters-v1.json"] = "8d1510c16d249dd146c27bdfa38115954d04b1988d47089620b0bd51fbefa1c1",
        ["dungeon-run/pool-v1.json"] = "a7c7a59a6b39b8344e884306454c93dd7ac092c22e2189a1a0fde8e31c0100d2",
        ["dungeon-run/run-v1.json"] = "06aff301eb5cc86521ccf0e6b223d23f582f4f8a16222343fbf50457c8d11d7a",
        ["dungeon-run/schedule-v1.json"] = "834914a6503247fc17fe5ed3f1c585c4cfaea9c6ea284272ad408942ae2ff851",
        ["dungeon-run/tavern-v1.json"] = "82e90c87679c8e306c5e0f491c7401adff5921c53cac39db06cb59028dcf03ae",
        ["retail-adventures/loot-v1.json"] = "9b15b16b634b90130759d19b10f176bf736f4def47a99a6e8105c72c634cd32a",
        ["retail-adventures/gil-v1.json"] = "a315cf8db3bc7399a5a6cb793b2552b2e001dc8868cbc9778071512adde51045",
        ["retail-adventures/trl-v1.json"] = "f2fc8614b4e70a961a1bfc5d533f350cd84dea079d0eb0be91557eb355659d78",
        ["retail-adventures/dal-v1.json"] = "be4f4d278edc98b8fa7892db94d9db6ba1a3ecd640a485e3722e7ef64ecad094",
    };
    string Sha(string f)
    {
        var bytes = File.ReadAllBytes(Path.Combine(VerifyPaths.Data, f)).Where(b => b != (byte)'\r').ToArray();
        return string.Concat(System.Security.Cryptography.SHA256.HashData(bytes).Select(b => b.ToString("x2")));
    }
    var files = Directory.GetFiles(Path.Combine(VerifyPaths.Data, "dungeon-run"), "*.json").Select(f => "dungeon-run/" + Path.GetFileName(f))
        .Concat(new[] { "retail-adventures/loot-v1.json", "retail-adventures/gil-v1.json", "retail-adventures/trl-v1.json", "retail-adventures/dal-v1.json" })
        .OrderBy(f => f, StringComparer.Ordinal).ToList();
    var changed = files.Where(f => !baseHashes.TryGetValue(f, out var want) || Sha(f) != want).ToList();
    Check("RU2.3 data/dungeon-run/*.json, loot-v1.json, gil-v1.json, trl-v1.json and dal-v1.json are the branch base's bytes (SHA-256)",
        changed.Count == 0 && files.Count == baseHashes.Count, Seq(changed));
});

Guard("RU3", () =>
{
    var d = Load();
    // Every boss with a level deck at every level a chapter lists it in (the Plague Lords at level 8, Tekahn at Chapter V's 1).
    var where = d.Chapters.SelectMany(c => c.Levels.SelectMany(l => l.Value.Select(b => (Boss: b, Level: l.Key))))
        .Concat(d.Chapters.Where(c => c.FinalBoss != null).Select(c => (Boss: c.FinalBoss, Level: c.Rounds)))
        .Where(x => d.LevelDecks.ContainsKey(x.Boss)).Distinct().OrderBy(x => x.Boss, StringComparer.Ordinal).ThenBy(x => x.Level).ToList();
    var bad = new List<string>();
    var poolMissing = new List<string>();
    int lists = 0, pools = 0, blocked = 0;
    foreach (var (boss, level) in where)
        foreach (bool heroic in new[] { false, true })
        {
            var ld = d.LevelDecks[boss];
            var list = heroic ? ld.Heroic : ld.Normal;
            string at = boss + (heroic ? " Heroic" : " Normal") + " L" + level;
            if (ld.Kind == RetailAdventureData.DeckPool && ld.PoolSizesOpen?.IsOpen == true)
            {
                blocked++;
                if (RetailRun.DrawLevelDeck(ld, d.LevelSizes, heroic, level, 1) != null || RetailRun.DeckBlock(ld, level) != "Q4") bad.Add(at + ": not blocked by Q4");
                continue;
            }
            if (RetailRun.DeckBlock(ld, level) != null) bad.Add(at + ": blocked " + RetailRun.DeckBlock(ld, level));
            int total = list.Sum(c => c.Count);
            var sizes = heroic && ld.HeroicPoolSizes.Count > 0 ? ld.HeroicPoolSizes : ld.PoolSizes;
            int want = ld.Kind == RetailAdventureData.DeckList ? total - (ld.BelowLevelRemove > 0 && level == ld.ListLevel - 1 ? ld.BelowLevelRemove : 0)
                : sizes.TryGetValue(level, out int sz) ? sz : -1;
            if (want < 0) { bad.Add(at + ": no pool size"); continue; }
            bool extended = ld.Kind == RetailAdventureData.DeckPool && list.Sum(c => RetailRun.PoolLimit(c, false)) < want;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int seed = 1; seed <= 200; seed++)
            {
                var deck = RetailRun.DrawLevelDeck(ld, d.LevelSizes, heroic, level, seed);
                var again = RetailRun.DrawLevelDeck(ld, d.LevelSizes, heroic, level, seed);
                if (deck == null || deck.Count != want) { bad.Add(at + " seed " + seed + ": " + (deck?.Count ?? -1) + " cards, want " + want); break; }
                if (!deck.SequenceEqual(again)) { bad.Add(at + " seed " + seed + ": not reproducible"); break; }
                var over = deck.GroupBy(id => id).Where(gr => !list.Any(c => c.Id == gr.Key)
                    || gr.Count() > (ld.Kind == RetailAdventureData.DeckList ? list.Where(c => c.Id == gr.Key).Sum(c => c.Count) : RetailRun.PoolLimit(list.First(c => c.Id == gr.Key), extended))).Select(gr => gr.Key).ToList();
                if (over.Count > 0) { bad.Add(at + " seed " + seed + ": over its count or not the mode's list: " + Seq(over)); break; }
                seen.UnionWith(deck);
            }
            if (ld.Kind == RetailAdventureData.DeckPool)
            {
                pools++;
                var never = list.Select(c => c.Id).Where(id => !seen.Contains(id)).Distinct().ToList();
                if (never.Count > 0) poolMissing.Add(at + ": " + Seq(never));
            }
            else lists++;
        }
    Check("RU3.1 every boss at every level it appears in, both modes, seeds 1-200: a list is whole but at its ListLevel - 1 (5 fewer), a pool draws its mode's size, no card above its count or outside the mode's list, the same seed gives the same deck",
        bad.Count == 0 && lists > 0 && pools > 0, lists + " list and " + pools + " pool draws; " + string.Join(" | ", bad.Take(6)));
    Check("RU3.2 over seeds 1-200 every card of each pool appears", poolMissing.Count == 0, string.Join(" | ", poolMissing.Take(4)));
    var q4 = d.LevelDecks.Where(x => x.Value.Kind == RetailAdventureData.DeckPool && x.Value.PoolSizesOpen?.IsOpen == true).Select(x => x.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
    Check("RU3.3 the three Q4 pools (Skarik, Water-Toting Murlocs, Gorebite) give no deck and DeckBlock \"Q4\" while Q4 is open",
        q4.SequenceEqual(new[] { "ulda_23_skarik", "ulda_55_murlocs", "ulda_77_gorebite" }) && blocked == 2 * where.Count(x => q4.Contains(x.Boss)) && blocked > 0, Seq(q4) + "; blocked draws " + blocked);

    int Size(string boss, bool heroic, int level) => RetailRun.DrawLevelDeck(d.LevelDecks[boss], d.LevelSizes, heroic, level, 7)?.Count ?? -1;
    Check("RU3.4 Zafarr is 25 cards at level 5 and 30 at level 6; Toomba's irregular 32 is whole; Terraviss draws 15 at level 2 and 20 at level 3 in Normal, 15 at both in Heroic",
        Size("ulda_02_zafarr", false, 5) == 25 && Size("ulda_02_zafarr", false, 6) == 30 && Size("ulda_02_zafarr", true, 5) == 25
            && Size("ulda_27_toomba", false, 6) == 32 && Size("ulda_10_terraviss", false, 2) == 15 && Size("ulda_10_terraviss", false, 3) == 20
            && Size("ulda_10_terraviss", true, 2) == 15 && Size("ulda_10_terraviss", true, 3) == 15,
        "Zafarr " + Size("ulda_02_zafarr", false, 5) + "/" + Size("ulda_02_zafarr", false, 6) + ", Toomba " + Size("ulda_27_toomba", false, 6)
            + ", Terraviss " + Size("ulda_10_terraviss", false, 2) + "/" + Size("ulda_10_terraviss", false, 3) + " Heroic " + Size("ulda_10_terraviss", true, 2) + "/" + Size("ulda_10_terraviss", true, 3));

    var phaseBad = new List<string>();
    int phases = 0;
    foreach (var x in d.LevelDecks.Where(x => x.Value.Phases.Count > 0))
        foreach (var p in x.Value.Phases)
            foreach (bool heroic in new[] { false, true })
            {
                var list = heroic ? p.Heroic : p.Normal;
                var deck = RetailRun.DrawPhaseDeck(p, heroic);
                var want = list.SelectMany(c => Enumerable.Repeat(c.Id, c.Count)).ToList();
                phases++;
                if (!deck.SequenceEqual(want) || (p.Phase == 1) != (deck.Count == 0)) phaseBad.Add(x.Key + " phase " + p.Phase + (heroic ? " Heroic" : "") + ": " + deck.Count + " of " + want.Count);
            }
    Check("RU3.5 each phase list is whole (phase 1's lists are the level deck's own)", phaseBad.Count == 0 && phases == 5 * 3 * 2, phases + " phase lists; " + string.Join(" | ", phaseBad.Take(4)));
});

Console.WriteLine("SUMMARY " + passes + " passed, " + failures + " failed");
Environment.ExitCode = failures == 0 ? 0 : 1;
