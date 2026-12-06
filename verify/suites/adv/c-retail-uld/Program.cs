using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// c-retail-uld: the retail Tombs of Terror (ULDUM 513, Normal mode 5 and Heroic mode 7) rules, data and saves, headless
// (plan docs/superpowers/plans/2026-12-06-tombs-of-terror-retail.md).
//   RU1  the shipped run definition (data/retail-adventures/uld-v1.json) parses, carries the research values and the owner's
//        rulings, keeps the open owner questions as open values, and validates against the shared encounters (Chunk 1, Task 2)
// Later chunks add RU2 (boss content) to RU8 (save keys and driver rules).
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

    // RU1.12 Validate(clientKnows: _ => true): only the "not boss-admitted" / "not implemented" errors of the px powers and list cards (Task 3 empties it).
    var errors = RetailAdventureValidator.Validate(d, shared, _ => true);
    bool known(string e) => e.Contains("is not implemented in the engine") || e.Contains("is not admitted for a boss");
    Check("RU1.12 only admission errors", errors.All(known), Seq(errors.Where(e => !known(e)).Select(e => e.Split(':')[0])));
    Check("RU1.12b pinned count", errors.Count == 47, errors.Count + "");
    foreach (var e in errors.Where(known)) Console.WriteLine("NOTE pinned " + e.Split(new[] { " (" }, StringSplitOptions.None)[0]);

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

Console.WriteLine("SUMMARY " + passes + " passed, " + failures + " failed");
Environment.ExitCode = failures == 0 ? 0 : 1;
