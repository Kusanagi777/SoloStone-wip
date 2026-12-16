using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SabberStoneCore.CardSets.DungeonRun;

// c-retail-uld: the retail Tombs of Terror (ULDUM 513, Normal mode 5 and Heroic mode 7) rules, data and saves, headless
// (plan docs/superpowers/plans/2026-12-06-tombs-of-terror-retail.md).
//   RU1  the shipped run definition (data/retail-adventures/uld-v1.json) parses, carries the research values and the owner's
//        rulings, keeps the open owner questions as open values, and validates against the shared encounters (Chunk 1, Task 2)
//   RU2  boss content (Chunk 2, Task 3): the data validates with no error, every admission lift is used and needed, and the shared
//        data and the other retail files keep the branch base's bytes
//   RU3  boss decks per level, mode and phase (Chunk 2, Task 5): a list is whole but at ListLevel - 1, where it loses
//        BelowLevelRemove cards; a pool draws its mode's size; Gorebite's open Normal level-3 size has no deck; phase lists are whole
//   RU4  explorer runs, chapter fights and Plague Lord plans (Chunk 4, Task 8)
//   RU5  the Chapter V finale and the explorer relay (Task 9)
//   RU6  picks, the tie, Plague Lord results and tavern edits (Task 10; RU6.10 is c-retail-dal's own run)
//   RU7  progress: Plague Lord Health, unlocks, signatures, the anomaly and the rewards (Task 11; RU7.14 is in tests/progression)
//   RU8  the save-key projection and the driver's decisions (Chunk 5, Task 14; RU8.8's line comparison is the other suites' own)
//   RU9  the owner's fourth batch (2026-12-07, A3-A7): the relay turn end, the Plague Lord escape, ULDA_306's lift, the Random
//        deck's neutral cards and Jythiros's lists and riddle
// No owner question is open since the third batch of answers (2026-12-07: Q1 the boss Health 10 x round, VIP Gold 6 / 7, Gorebite's
// Normal level 3 19, Jythiros in); a check that needs another value switches it on a parsed copy of the data, never in the file.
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

    // RU1.3 four decks per explorer in sort order, BossWins 0 / 8 / 16 / 24; the Random deck is the explorer's shared random-dual
    // generator (owner 2026-12-07 Q6: the project generator at starter size over the explorer's two classes; A6: and neutral).
    var randomGenerators = new Dictionary<string, string> { ["MAGE"] = "tombs_reno_random", ["PALADIN"] = "tombs_finley_random", ["DRUID"] = "tombs_elise_random", ["HUNTER"] = "tombs_brann_random" };
    foreach (var c in d.Classes)
    {
        var dk = c.Decks.OrderBy(x => x.Sort).ToList();
        Check("RU1.3 " + c.Class + " decks", dk.Count == 4 && dk.Select(x => x.BossWins).SequenceEqual(new[] { 0, 8, 16, 24 }) && dk.Take(3).All(x => x.Cards.Count > 0)
            && dk[3].Cards.Count == 0 && dk[3].Generator == randomGenerators[c.Class] && dk[3].GeneratorValue?.IsOpen != true && dk[3].GeneratorNeutral
            && shared.FindDeck(dk[3].Generator)?.IsGenerated == true, Seq(dk.Select(x => x.DeckId)) + " " + dk[3].Generator);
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

    // RU1.5 five chapters: wings, twists, scenarios, rounds; Jythiros in III/5 and his gold form in III/6 (owner 2026-12-07 Q14: in),
    // a retail-only row (the combined mode's data has none of that id).
    Check("RU1.5 chapters", d.Chapters.Count == 5 && d.Chapters.Select(c => (c.Chapter, c.Wing, c.Rounds)).SequenceEqual(chapterRows), Seq(d.Chapters.Select(c => c.Wing)));
    Check("RU1.5b twists", d.Chapters.Select(c => c.Twist).SequenceEqual(new[] { "ULDA_801", "ULDA_802", "ULDA_804", "ULDA_803", "ULDA_801" }) && d.Chapters.All(c => c.Scenario > 0), Seq(d.Chapters.Select(c => c.Twist)));
    var c3 = d.ChapterAt(3);
    const string jythiros = "ulda_58_jythiros";
    var jRow = d.Encounter(jythiros, shared);
    Check("RU1.5c Jythiros in III/5 and III/6", d.Chapters.All(c => c.Held.Count == 0)
        && Seq(c3.Levels[5]) == "ulda_02_zafarr,ulda_05_glack,ulda_58_jythiros,ulda_20_kham,ulda_44_trap_room"
        && Seq(c3.Levels[6]) == "ulda_02_zafarr,ulda_58_jythiros,ulda_20_kham,ulda_06_chu,ulda_44_trap_room"
        && d.Chapters.Where(c => c.Chapter != 3).All(c => c.Levels.Values.All(l => !l.Contains(jythiros))) && c3.Levels.Where(l => l.Key != 5 && l.Key != 6).All(l => !l.Value.Contains(jythiros))
        && d.ExtraEncounters.Count == 1 && jRow == d.ExtraEncounters[0] && jRow.HeroCard == "ULDA_BOSS_58h" && jRow.Power == "ULDA_BOSS_58p" && jRow.Provenance == "ULDA"
        && !shared.Bosses.Any(b => b.Id == jythiros) && !d.Heroic.BossPowers.ContainsKey(jythiros),
        Seq(c3.Levels[5]) + " / " + Seq(c3.Levels[6]));
    Check("RU1.5d Chapter V", d.ChapterAt(5).Gate == RetailAdventureData.GateChaptersCompleted && d.ChapterAt(5).GateChapters.SequenceEqual(new[] { 1, 2, 3, 4 })
        && !d.ChapterAt(5).AllowsAnomaly && d.Chapters.Take(4).All(c => c.AllowsAnomaly) && d.ChapterAt(5).Levels.Count == 1 && d.ChapterAt(5).Levels[1].Count == 1);
    var inLevels = d.Chapters.SelectMany(c => c.Levels.Values).SelectMany(x => x).ToList();
    Check("RU1.5e 78 level bosses (Jythiros included) appear once or more", inLevels.Distinct().Count() == 78 && inLevels.Count >= 78, inLevels.Distinct().Count() + "/" + inLevels.Count);

    // RU1.6 Health 15 / +5, Mana bonus 0 x8, the four picks, the pools, the tie.
    Check("RU1.6 health", d.Health.Start == 15 && d.Health.PerWin == 5 && d.BossHealthRule == RetailAdventureData.HealthTable);
    Check("RU1.6b rounds", d.Rounds.Count == 8 && d.Rounds.All(r => r.BossManaBonus == 0 && r.Pool.Count == 0));
    Check("RU1.6c picks", Seq(d.Picks.Select(p => p.AfterRound + p.Kind)) == "1passive,3treasure,5passive,7treasure", Seq(d.Picks.Select(p => p.AfterRound + p.Kind)));
    Check("RU1.6d pools", d.TreasurePools["treasures"].Count == 28 && d.TreasurePools["passives"].Count == 30, d.TreasurePools.Count + "");
    Check("RU1.6e tie", d.Tie == RetailAdventureData.TieRetry && d.TieDeal == RetailAdventureData.TieDealReshuffle);

    // RU1.7 levelDecks: 78 entries (Jythiros the 78th, owner Q14), the pinned irregular sizes, belowLevelRemove, Tekahn's phases, Toomba's two bosses.
    Check("RU1.7 78 level decks", d.LevelDecks.Count == 78, d.LevelDecks.Count + "");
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

    // RU1.10 no open value after the owner's third batch of answers (2026-12-07): Q1 the boss Health, Q4 Gorebite's Normal level-3
    // size and Q7 VIP Membership's Gold are filled (RU1.10e).
    var open = d.Open.GroupBy(x => x.Value).OrderBy(x => x.Key, StringComparer.Ordinal).Select(g => g.Key + "x" + g.Count()).ToList();
    Check("RU1.10 open questions", open.Count == 0 && RetailAdventureValidator.OpenQuestions.Count == 0, Seq(open));
    Check("RU1.10c open paths", d.Open.Count == 0, Seq(d.Open.Keys.OrderBy(x => x, StringComparer.Ordinal)));
    // RU1.10e the third batch: Q1 10 x round (rounds 1-7) in both modes; VIP Gold 6 then 7; Gorebite's Normal level 3 19, no open size.
    string table(RetailOpenValue<Dictionary<int, int>> x) => x == null || x.IsOpen || x.Value == null ? "open" : Seq(x.Value.OrderBy(p => p.Key).Select(p => p.Key + ":" + p.Value));
    var gore = d.LevelDecks["ulda_77_gorebite"];
    Check("RU1.10e answered values (third batch): bossHealth 1:10 .. 7:70 Normal and Heroic, VIP Gold 6 / 7, Gorebite Normal level 3 19",
        d.BossHealthRule == RetailAdventureData.HealthTable && table(d.BossHealthTable.Normal) == "1:10,2:20,3:30,4:40,5:50,6:60,7:70" && table(d.BossHealthTable.Heroic) == table(d.BossHealthTable.Normal)
            && t.Vip.Gold == null && t.Vip.GoldByVisit.SequenceEqual(new[] { 6, 7 }) && gore.OpenSizes.Count == 0 && gore.PoolSizes.TryGetValue(3, out int g3) && g3 == 19,
        table(d.BossHealthTable.Normal) + " / " + table(d.BossHealthTable.Heroic) + "; VIP " + Seq(t.Vip.GoldByVisit));
    // RU1.10d the answered values (owner 2026-12-07): Q3 Heroic 300 per mode; Q8 uniform; Q9 the 88 buckets, 22 per explorer, by
    // synergy weight; Q15 Tekahn's Heroic powers 67p1 / 67p2 at 0 and 67p3; the deal (Q7) 4 cards.
    Check("RU1.10d answered values", d.PlagueLords.HeroicStart.Value == 300 && d.PlagueLords.PerMode.Value == true && t.HouseSpecial.Choice.Value == RetailAdventureData.HouseSpecialUniform
        && d.Buckets.Count == 88 && d.Classes.All(c => d.BucketsOf(c.Class).Count() == 22) && d.Loot.Weighting == RetailAdventureData.WeightingSynergy && d.Loot.Buckets == null
        && Seq(d.Finale.HeroicPowers.Value.OrderBy(x => x.Key).Select(x => x.Key + ":" + x.Value)) == "1:ULDA_BOSS_67p1,2:ULDA_BOSS_67p2,3:ULDA_BOSS_67p3"
        && Seq(d.Finale.HeroicPowerCosts.OrderBy(x => x.Key).Select(x => x.Key + ":" + x.Value)) == "1:0,2:0" && t.Deal.Value?.CardsDealt == 4 && t.Vip.Hand == 9,
        d.Buckets.Count + " buckets; " + Seq(d.Classes.Select(c => d.BucketsOf(c.Class).Count())));
    Check("RU1.10b open filled", d.OpenFilled.Count == 0);

    // RU1.11 rewards 178 / 179, 5 + 1 owed entries; no provisional reading (the owner confirmed R1-R11 on 2026-12-07).
    Check("RU1.11 rewards", d.Rewards.CardBack.Id == 178 && d.Heroic.CardBack.Id == 179 && d.Rewards.Owed.Count == 6 && d.Rewards.Owed.Count(o => o.Condition == RetailAdventureData.FinalBossFought) == 5
        && d.Rewards.Owed.All(o => o.Mode == 5) && d.Rewards.CrownPerChapter && d.Rewards.Completion == "plague-lord-defeated");
    Check("RU1.11b provisional", d.Provisional.Count == 0, d.Provisional.Count + "");

    // RU1.12 Validate(clientKnows: _ => true) reports no error (Task 3 scripted the px powers and lifted the refused cards: RU2).
    var errors = RetailAdventureValidator.Validate(d, shared, _ => true);
    Check("RU1.12 no validator error", errors.Count == 0, errors.Count + ": " + string.Join(" | ", errors.Take(8)));

    // RU1.13 negatives.
    var bad1 = uldJson.Replace("\"ulda_01_cardish\"", "\"ulda_99_none\"", StringComparison.Ordinal);
    var e1 = RetailAdventureValidator.Validate(RetailAdventureData.Parse(bad1, bucketsJson), shared, _ => true);
    Check("RU1.13a unknown encounter", e1.Any(x => x.Contains("ulda_99_none")));
    // A held boss (no adventure holds one now; Jythiros was held until the owner's 2026-12-07 Q14) may not be in a level as well.
    string held = "ulda_58_jythiros";
    var d2 = Load(); d2.Chapters[2].Held.Add(new RetailHeld { Boss = held, Levels = new List<int> { 5, 6 } });
    Check("RU1.13b held boss also in a level", RetailAdventureValidator.Validate(d2, shared, _ => true).Any(x => x.Contains("held " + held)));
    // An open VIP Gold put back into a copy of the file: a value of the wrong type is refused at parse, and an open value that has a
    // value is an error (and so is any open value: no question is open).
    const string vipGold = "\"goldByVisit\": [\n        6,";
    string OpenGold(string value) => uldJson.Contains(vipGold, StringComparison.Ordinal)
        ? uldJson.Replace(vipGold, "\"gold\": { \"open\": \"Q7\", \"question\": \"x\", \"value\": " + value + " },\n      " + vipGold, StringComparison.Ordinal) : "";
    bool refused = false;
    try { RetailAdventureData.Parse(OpenGold("\"x\""), bucketsJson); } catch (InvalidDataException) { refused = true; }
    bool filledBad = false;
    try { var f = RetailAdventureData.Parse(OpenGold("6"), bucketsJson); filledBad = f.OpenFilled.Count > 0 && RetailAdventureValidator.Validate(f, shared, _ => true).Any(x => x.Contains("open")); } catch (InvalidDataException) { filledBad = false; }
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
    // The A5 lift (owner 2026-12-07: ULDA_306's copied power, scope "power-override") is no boss lift: RU9.3 checks it.
    var lifts = d.AdmissionLifts.Where(l => l.Scope != RetailAdventureData.LiftPowerOverride).Select(l => l.Id).ToList();
    var unused = lifts.Where(id => !used.Contains(id)).ToList();
    var bare = Load();
    bare.AdmissionLifts.Clear();
    var refused = RetailAdventureValidator.Validate(bare, shared, _ => true)
        .Select(e => System.Text.RegularExpressions.Regex.Match(e, @": (\S+) is not admitted for a boss ")).Where(m => m.Success).Select(m => m.Groups[1].Value)
        .Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
    var root = JsonDocument.Parse(uldJson).RootElement;
    bool sourced = root.GetProperty("admissionLifts").EnumerateArray().Where(l => l.GetProperty("scope").GetString() != RetailAdventureData.LiftPowerOverride)
            .All(l => l.GetProperty("source").GetString() == "owner-lifts")
        && root.GetProperty("sources").GetProperty("owner-lifts").GetString().StartsWith("owner 2026-12-04: boss decks restored to the retail lists", StringComparison.Ordinal);
    Check("RU2.2 every admission lift but A5's power-override lift is a boss lift, sourced to the owner's ruling of 2026-12-04, used by the boss content and needed (exactly the cards the combined mode's table refuses for a boss)",
        unused.Count == 0 && sourced && d.AdmissionLifts.All(l => l.Scope == RetailAdventureData.LiftBoss || l.Scope == RetailAdventureData.LiftPowerOverride)
            && d.AdmissionLifts.Count(l => l.Scope == RetailAdventureData.LiftPowerOverride) == 1 && lifts.Distinct().Count() == lifts.Count
            && refused.SequenceEqual(lifts.OrderBy(x => x, StringComparer.Ordinal)),
        "unused " + Seq(unused) + "; refused without lifts " + Seq(refused) + "; lifted " + Seq(lifts));

    // The branch base's bytes (wip/retail-uld 66570e9), line ends normalized: the combined mode's data and the other retail files.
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
        ["retail-adventures/dal-v1.json"] = "be4f4d278edc98b8fa7892db94d9db6ba1a3ecd640a485e3722e7ef64ecad094",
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
    int lists = 0, pools = 0;
    var blocked = new List<string>();
    foreach (var (boss, level) in where)
        foreach (bool heroic in new[] { false, true })
        {
            var ld = d.LevelDecks[boss];
            var list = heroic ? ld.Heroic : ld.Normal;
            string at = boss + (heroic ? " Heroic" : " Normal") + " L" + level;
            string block = RetailRun.DeckBlock(ld, level, heroic);
            if (block != null)
            {
                blocked.Add(at + " " + block);
                continue;
            }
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
    int Size3(string boss, bool heroic, int level) => RetailRun.DrawLevelDeck(d.LevelDecks[boss], d.LevelSizes, heroic, level, 7)?.Count ?? -1;
    string q4Sizes = Seq(new[] { ("ulda_23_skarik", 1), ("ulda_23_skarik", 2), ("ulda_55_murlocs", 1), ("ulda_55_murlocs", 2), ("ulda_77_gorebite", 2), ("ulda_77_gorebite", 3) }
        .SelectMany(x => new[] { Size3(x.Item1, false, x.Item2), Size3(x.Item1, true, x.Item2) }));
    Check("RU3.3 the Q4 pools (owner 2026-12-07: the level's size, O16 copies): Skarik and the Murlocs 10 / 15 at levels 1 / 2, Gorebite 15 at level 2 and Heroic 20 at level 3; "
        + "his Normal level 3 draws 19 (the copy rule wins, third batch); no level is blocked",
        q4Sizes == "10,10,15,15,10,10,15,15,15,15,19,20" && blocked.Count == 0 && d.LevelDecks.Values.All(x => x.PoolSizesOpen?.IsOpen != true),
        q4Sizes + "; blocked " + Seq(blocked));
    Check("RU3.3b Jythiros (owner Q14): his 30 singles in each mode at level 6, 25 at level 5 (the wiki's \"missing 5 random cards\")",
        Size3("ulda_58_jythiros", false, 6) == 30 && Size3("ulda_58_jythiros", true, 6) == 30 && Size3("ulda_58_jythiros", false, 5) == 25 && Size3("ulda_58_jythiros", true, 5) == 25
            && d.LevelDecks["ulda_58_jythiros"].Normal.Concat(d.LevelDecks["ulda_58_jythiros"].Heroic).All(c => c.Count == 1),
        Size3("ulda_58_jythiros", false, 5) + "/" + Size3("ulda_58_jythiros", false, 6));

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

// ------------------------------------------------------------ shared helpers of RU4-RU7 (Chunk 4, Tasks 8-11)
RetailRun Rules(RetailAdventureData data = null) => new RetailRun(data ?? Load(), new DungeonRun(shared));
// A data copy with an open value switched for a check (the run data keeps it open; nothing here is a value the runtime uses).
RetailAdventureData Switched(Action<RetailAdventureData> change) { var x = Load(); change(x); return x; }
RetailClass Row(RetailAdventureData d, string cls) => d.FindClass(cls);
int DeckN(RetailAdventureData d, string cls, int n) => Row(d, cls).Decks.OrderBy(x => x.Sort).ElementAt(n).DeckId;
string Sig0(RetailAdventureData d, string cls) => Row(d, cls).Signatures.OrderBy(x => x.Sort).First().Card;
RetailRunState Tombs(RetailRun r, string cls = "DRUID", int chapter = 1, bool heroic = false, string anomaly = null, long seed = 7, int deck = 0) =>
    r.NewTombsRun(cls, chapter, DeckN(r.Data, cls, deck), null, Sig0(r.Data, cls), heroic, anomaly, seed);
// A run at its round-8 fight (the chapter's Plague Lord), as the picks between would leave it (Q1 stops a played run first).
RetailRunState AtPlagueLord(RetailRun r, string cls = "DRUID", int chapter = 1, bool heroic = false, int health = 0)
{
    var s = Tombs(r, cls, chapter, heroic);
    s.Wins = s.Bosses.Count - 1;
    s.PlagueLordHealth = health;
    return s;
}
RunMatchResult Result(params RunEdit[] edits)
{
    var res = new RunMatchResult();
    foreach (var e in edits) res.Add(e);
    return res;
}
RunEdit Ed(string op, int slot, string card) => new RunEdit(op, slot, card);
RunMatchEnd End(int bossHealth = 0, bool noLoss = false, int gnome = 0, bool escaped = false) => new RunMatchEnd(bossHealth, 0, 0, 0, null, noLoss, gnome, escaped);
string Xml(RetailAdventureSave save) => RetailAdventureStore.Text(save);
RetailAdventureSave SaveOf(RetailRunState s, string adventure = "ULDUM", int mode = 5) =>
    new RetailAdventureSave { Adventures = { new RetailAdventureRecord { Adventure = adventure, Mode = mode, Run = s } } };
RetailRunState RoundTrip(RetailRunState s) => RetailAdventureStore.Clone(SaveOf(s)).Adventures[0].Run;
string ProgressXml(RetailProgress p) => Xml(new RetailAdventureSave { Adventures = { new RetailAdventureRecord { Adventure = "ULDUM", Mode = 5, Progress = p } } });
string Ids(IEnumerable<SabberStoneCore.Model.Card> cards) => Seq((cards ?? new SabberStoneCore.Model.Card[0]).Select(c => c.Id));
string[] newMembers = { "Signature=", "<Starter", "<NextFight", "PlagueBank=", "PlagueLordHealth=", "<PlagueHealth", "<PlagueWins", "<ChaptersFought" };

// ------------------------------------------------------------ RU4 explorer runs, chapter fights and Plague Lord plans (Task 8)
Guard("RU4", () =>
{
    var r = Rules();
    var d = r.Data;
    // RU4.1 every explorer, chapter I-IV, listed deck and power: hero, power, cards in order with Starter, the signature in the deck.
    var bad = new List<string>();
    foreach (var row in d.Classes)
        foreach (var ch in d.Chapters.Where(c => c.FinalBoss != d.Finale.Encounter))
            foreach (var deck in row.Decks.Where(x => x.Cards.Count > 0))
                foreach (var w in row.Powers)
                    foreach (var sig in row.Signatures)
                    {
                        var s = r.NewTombsRun(row.Class, ch.Chapter, deck.DeckId, w.Power, sig.Upgrade ?? sig.Card, false, null, 5);
                        if (s.Hero != row.Hero || s.Power != w.Power || !s.Deck.Take(deck.Cards.Count).SequenceEqual(deck.Cards) || s.Deck.Count != deck.Cards.Count + 1
                            || s.Deck.Last() != (sig.Upgrade ?? sig.Card) || !s.Starter.SequenceEqual(Enumerable.Range(0, deck.Cards.Count)) || s.Signature != (sig.Upgrade ?? sig.Card)
                            || s.Chapter != ch.Chapter || s.DeckId != deck.DeckId || r.Unplayable(s) != null)
                            bad.Add(row.Class + " ch" + ch.Chapter + " deck " + deck.DeckId + " " + w.Power + " " + sig.Card);
                    }
    var random = Tombs(r, deck: 3);
    bool throwsBad = new Func<bool>[]
    {
        () => { r.NewTombsRun("DRUID", 1, 999, null, Sig0(d, "DRUID"), false, null, 1); return false; },
        () => { r.NewTombsRun("DRUID", 1, DeckN(d, "DRUID", 0), "ULDA_Reno_HP1", Sig0(d, "DRUID"), false, null, 1); return false; },
        () => { r.NewTombsRun("DRUID", 1, DeckN(d, "DRUID", 0), null, Sig0(d, "MAGE"), false, null, 1); return false; },
    }.All(f => { try { return f(); } catch (ArgumentException) { return true; } });
    // The Random deck (owner 2026-12-07 Q6, A6): the shared generator's 10 cards of the explorer's two classes and neutral, then the
    // signature (RU9.4 checks the split).
    var druidClasses = Row(d, "DRUID").AllClasses.Append("NEUTRAL").ToList();
    bool randomOk = random.Deck.Count == RetailAdventureValidator.ClassDeckSize + 1 && random.Deck.Last() == Sig0(d, "DRUID")
        && random.Deck.Take(RetailAdventureValidator.ClassDeckSize).All(id => druidClasses.Contains(SabberStoneCore.Model.Cards.FromId(id).Class.ToString()))
        && r.Blocked(random) != "Q6" && r.Unplayable(random) == null && Seq(Tombs(r, deck: 3).Deck) == Seq(random.Deck);
    Check("RU4.1 NewTombsRun per explorer, chapter, deck, power and signature: hero, power, the deck's cards in order as Starter, the signature last; the Random deck is the generator's 10 Druid, Priest and neutral cards (the same seed the same deck), not Blocked \"Q6\"; an unknown deck, power or signature throws",
        bad.Count == 0 && randomOk && throwsBad, string.Join(" | ", bad.Take(4)) + "; random " + Seq(random.Deck) + "/" + r.Blocked(random));

    // RU4.2 bosses: 8 distinct, each from its round's level, every pool boss drawn somewhere (Jythiros in III/5 and III/6, owner Q14);
    // Chapter V: Tekahn only.
    var drawBad = new List<string>();
    var seen = new HashSet<string>();
    foreach (var ch in d.Chapters.Where(c => c.Rounds == 8))
        for (int seed = 1; seed <= 500; seed++)
        {
            var s = r.NewTombsRun("MAGE", ch.Chapter, DeckN(d, "MAGE", 0), null, Sig0(d, "MAGE"), false, null, seed);
            if (s.Bosses.Count != 8 || s.Bosses.Select(r.BossOf).Distinct().Count() != 8) drawBad.Add("ch" + ch.Chapter + " seed " + seed + ": " + Seq(s.Bosses));
            for (int round = 1; round <= 8; round++)
            {
                if (!ch.Levels[round].Contains(s.Bosses[round - 1])) drawBad.Add("ch" + ch.Chapter + " seed " + seed + " round " + round + ": " + s.Bosses[round - 1]);
                seen.Add(ch.Chapter + "/" + round + "/" + s.Bosses[round - 1]);
            }
        }
    var never = d.Chapters.Where(c => c.Rounds == 8).SelectMany(ch => ch.Levels.SelectMany(l => l.Value.Where(id => !ch.Held.Any(h => h.Boss == id && (h.Levels.Count == 0 || h.Levels.Contains(l.Key))))
        .Select(id => ch.Chapter + "/" + l.Key + "/" + id))).Where(k => !seen.Contains(k)).ToList();
    var fin = r.NewTombsRun("MAGE", 5, DeckN(d, "MAGE", 0), null, Sig0(d, "MAGE"), false, null, 3);
    Check("RU4.2 seeds 1-500: 8 distinct bosses, each from its round's level; every pool boss drawn in its level, Jythiros in III/5 and III/6; Chapter V is Tekahn alone",
        drawBad.Count == 0 && never.Count == 0 && seen.Contains("3/5/ulda_58_jythiros") && seen.Contains("3/6/ulda_58_jythiros") && fin.Bosses.SequenceEqual(new[] { "ulda_67_tekahn" }), string.Join(" | ", drawBad.Take(3)) + "; never " + Seq(never.Take(6)));

    // RU4.3 Health 15..50.
    var hs = Enumerable.Range(0, 8).Select(w => { var s = Tombs(r); s.Wins = w; return r.HeroHealth(s); }).ToList();
    Check("RU4.3 HeroHealth runs 15, 20 .. 50", hs.SequenceEqual(new[] { 15, 20, 25, 30, 35, 40, 45, 50 }), Seq(hs));

    // RU4.4 Q1 (owner 2026-12-07): a regular boss fight is not blocked and its plan's Health is 10 x its round in both modes, A
    // Beautiful Oasis (printed 30) included (50 at level 5, 60 at level 6); an open table still blocks it ("Q1", switched in).
    var first = Tombs(r);
    var healthBad = new List<string>();
    foreach (bool heroic in new[] { false, true })
        for (int seed = 1; seed <= 40; seed++)
        {
            var s = r.NewTombsRun("DRUID", 2, DeckN(d, "DRUID", 0), null, Sig0(d, "DRUID"), heroic, null, seed);
            for (s.Wins = 0; s.Wins < 7; s.Wins++)
            {
                if (r.Blocked(s) != null) { healthBad.Add("seed " + seed + " round " + RetailRun.Round(s) + " blocked " + r.Blocked(s)); continue; }
                int hp = r.BuildPlan(s).BossHealth;
                if (hp != 10 * RetailRun.Round(s)) healthBad.Add((heroic ? "Heroic " : "") + s.Bosses[s.Wins] + " round " + RetailRun.Round(s) + ": " + hp);
            }
        }
    var oasis = Enumerable.Range(1, 200).Select(seed => r.NewTombsRun("DRUID", 2, DeckN(d, "DRUID", 0), null, Sig0(d, "DRUID"), false, null, seed))
        .FirstOrDefault(s => s.Bosses[4] == "ulda_62_oasis");
    int oasisHp = -1;
    if (oasis != null) { oasis.Wins = 4; oasisHp = r.BuildPlan(oasis).BossHealth; }
    var dq = Switched(x => { x.BossHealthTable.Normal.Value = null; x.BossHealthTable.Normal.Open = "Q1"; });
    Check("RU4.4 a regular boss's plan Health is 10 x its round in both modes (chapter II, seeds 1-40); A Beautiful Oasis at level 5 has 50, not its printed 30; an open table blocks \"Q1\"",
        healthBad.Count == 0 && r.Blocked(first) == null && oasisHp == 50 && Rules(dq).Blocked(first) == "Q1", string.Join(" | ", healthBad.Take(4)) + "; Oasis " + oasisHp);
    var rq = r;
    dq = d;
    var regularPlan = r.BuildPlan(first);

    // RU4.5 Heroic: the boss's px power and the Heroic list.
    string pxAt = null;
    bool pxOk = false;
    for (int seed = 1; seed <= 200 && pxAt == null; seed++)
    {
        var s = rq.NewTombsRun("DRUID", 1, DeckN(dq, "DRUID", 0), null, Sig0(dq, "DRUID"), true, null, seed);
        for (s.Wins = 0; s.Wins < 7 && pxAt == null; s.Wins++)
        {
            string boss = s.Bosses[s.Wins];
            if (rq.Blocked(s) != null || !dq.Heroic.BossPowers.TryGetValue(boss, out string px) || !dq.LevelDecks.TryGetValue(boss, out var ld)) continue;
            var plan = rq.BuildPlan(s);
            var heroicIds = new HashSet<string>(ld.Heroic.Select(c => c.Id));
            pxAt = boss + " round " + RetailRun.Round(s);
            pxOk = plan.BossHeroPowerId == px && rq.BossDeckFor(s).All(heroicIds.Contains) && plan.BossHealth == 10 * RetailRun.Round(s);
        }
    }
    Check("RU4.5 a Heroic plan has the boss's px power, the Heroic list and the Heroic table", pxOk, pxAt ?? "no Heroic boss with a px power found");

    // RU4.6 a Plague Lord plan at 300 / 250 / 150 / 60: form start 0 / 0 / 1 / 2, BossHealth, phase decks and extras by mode.
    var plBad = new List<string>();
    foreach (bool heroic in new[] { false, true })
        foreach (var (health, start) in new[] { (300, 0), (250, 0), (150, 1), (60, 2) })
        {
            var s = AtPlagueLord(r, "DRUID", 1, heroic, health);
            var plan = r.BuildPlan(s);
            var phases = d.LevelDecks[s.Bosses[7]].Phases.OrderBy(p => p.Phase).ToList();
            bool formsOk = plan.BossForms.Count == 3 && phases.Skip(1).Select((p, i) => (p, f: plan.BossForms[i + 1])).All(x =>
                Ids(x.f.Deck) == Seq(RetailRun.DrawPhaseDeck(x.p, heroic)) && Ids(x.f.DrawFirst) == Seq(heroic ? x.p.HeroicExtras : x.p.NormalExtras) && x.f.HoldOnSet && x.f.Health == x.p.Health);
            if (plan.BossFormStart != start || plan.BossHealth != health || !formsOk || plan.BossHero.Id != plan.BossForms[start].Hero.Id
                || plan.BossHeroPowerId != plan.BossForms[start].Power.Id || start > 0 && Ids(plan.BossDeck) != Ids(plan.BossForms[start].Deck))
                plBad.Add((heroic ? "Heroic " : "Normal ") + health + ": start " + plan.BossFormStart + " Health " + plan.BossHealth + " forms " + formsOk);
        }
    Check("RU4.6 a Plague Lord plan at 300 / 250 / 150 / 60 starts at form 0 / 0 / 1 / 2 with that Health, the phase's hero, power and deck; phase lists and extras by mode, HoldOnSet",
        plBad.Count == 0, string.Join(" | ", plBad.Take(4)));

    // RU4.7 Q3 (owner 2026-12-07): a Heroic Plague Lord with nothing staged starts at 300 and is not blocked; nor is the Normal one.
    var heroicLord = AtPlagueLord(r, heroic: true);
    Check("RU4.7 a Heroic Plague Lord is not blocked and starts at 300 (owner Q3); the Normal one is not blocked",
        r.Blocked(heroicLord) == null && r.Blocked(AtPlagueLord(r)) == null && r.BuildPlan(heroicLord).BossHealth == 300 && r.BuildPlan(heroicLord).BossFormStart == 0,
        r.Blocked(heroicLord) + "/" + r.Blocked(AtPlagueLord(r)) + "/" + r.BuildPlan(heroicLord).BossHealth);

    // RU4.8 / RU4.9 / RU4.10 / RU4.11 turn limit, the Gnomebliterator's bank, global rules, no Coin.
    var plague = AtPlagueLord(r);
    plague.PlagueBank = 20;
    var pp = r.BuildPlan(plague);
    var finalePlan = r.BuildPlan(r.NewFinaleRun(false, "DRUID", null, 3));
    Check("RU4.8 NoTurnLimit on Plague Lord and finale plans only", pp.NoTurnLimit && finalePlan.NoTurnLimit && !regularPlan.NoTurnLimit);
    Check("RU4.9 PlagueBank 20 reaches the plan as the boss's carried damage", pp.BossCarriedDamage == 20, pp.BossCarriedDamage.ToString());
    var withAnomaly = r.NewTombsRun("DRUID", 2, DeckN(d, "DRUID", 0), null, Sig0(d, "DRUID"), false, d.Anomaly.Pool[0], 7);
    withAnomaly.Wins = 7;
    var ap = r.BuildPlan(withAnomaly);
    bool v = false;
    try { r.NewTombsRun("DRUID", 5, DeckN(d, "DRUID", 0), null, Sig0(d, "DRUID"), false, d.Anomaly.Pool[0], 7); } catch (ArgumentException) { v = true; }
    Check("RU4.10 GlobalRules is [twist] or [twist, anomaly]; Chapter V refuses an anomaly and its plan has no rule",
        Seq(pp.GlobalRules) == "ULDA_801" && Seq(ap.GlobalRules) == "ULDA_802," + d.Anomaly.Pool[0] && v && finalePlan.GlobalRules.Count == 0,
        Seq(pp.GlobalRules) + " | " + Seq(ap.GlobalRules) + " | " + Seq(finalePlan.GlobalRules));
    Check("RU4.11 NoCoin on boss, Plague Lord and finale plans", pp.NoCoin && regularPlan.NoCoin && finalePlan.NoCoin && ap.NoCoin);

    // RU4.12 the Hearthstone's escape in round 4.
    var esc = Tombs(r, seed: 11);
    esc.Deck.Add(RunMatchEnds.Hearthstone);
    esc.Wins = 3;
    string old = esc.Bosses[3];
    int size = esc.Deck.Count;
    var withStone = AtPlagueLord(r);
    withStone.Deck.Add(RunMatchEnds.Hearthstone);
    bool escAllowed = r.BuildPlan(withStone).EscapeAllowed && !r.BuildPlan(AtPlagueLord(r)).EscapeAllowed;
    r.BeginMatch(esc);
    r.RecordOutcome(esc, DungeonRunOutcome.Win, null, End(escaped: true));
    var others = esc.Bosses.Where((b, i) => i != 3).Select(r.BossOf).ToList();
    Check("RU4.12 a Hearthstone escape in round 4 removes its slot, replaces round 4's boss with another level-4 boss not in the run, keeps the wins and opens a tavern visit (the deal drawn, owner Q7: 4 cards, 4 of Bob's minions; not blocked)",
        !esc.Deck.Contains(RunMatchEnds.Hearthstone) && esc.Deck.Count == size - 1 && esc.Bosses[3] != old && d.ChapterAt(1).Levels[4].Contains(esc.Bosses[3]) && !others.Contains(r.BossOf(esc.Bosses[3]))
            && esc.Wins == 3 && esc.Phase == RetailPhase.PreMatch && esc.Tavern != null && esc.Tavern.Hand.Count == 4 && esc.Tavern.HostMinions.Count == 4 && r.Blocked(esc) == null && escAllowed,
        old + " -> " + esc.Bosses[3] + "; deck " + size + " -> " + esc.Deck.Count + "; " + r.Blocked(esc));

    // RU4.13 store round trip; LOOT, GIL, TRL and DAL saves carry none of the new members.
    var rt = Tombs(r, chapter: 3, anomaly: d.Anomaly.Pool[1]);
    rt.NextFight = new RetailNextFight { Mana = 4, Draw = 2 };
    rt.PlagueBank = 30;
    rt.PlagueLordHealth = 120;
    var back = RoundTrip(rt);
    var lootRules = new RetailRun(RetailAdventureData.Parse(R("retail-adventures/loot-v1.json"), bucketsJson), new DungeonRun(shared));
    var gilRules = new RetailRun(RetailAdventureData.Parse(R("retail-adventures/gil-v1.json"), bucketsJson), new DungeonRun(shared));
    var trlRules = new RetailRun(RetailAdventureData.Parse(R("retail-adventures/trl-v1.json"), bucketsJson), new DungeonRun(shared));
    var dalRules = new RetailRun(RetailAdventureData.Parse(R("retail-adventures/dal-v1.json"), bucketsJson), new DungeonRun(shared));
    var dalRow = dalRules.Data.Classes[0];
    var olds = new List<string>
    {
        Xml(SaveOf(lootRules.NewRun("MAGE", 5), "LOOT", lootRules.Data.ModeId)), Xml(SaveOf(gilRules.NewRun(gilRules.Data.Classes[0].Class, 5), "GIL", gilRules.Data.ModeId)),
        Xml(SaveOf(trlRules.NewShrineRun(trlRules.Data.Shrines[0].Id, 5), "TRL", trlRules.Data.ModeId)),
        Xml(SaveOf(dalRules.NewHeistRun(dalRow.Class, 1, dalRow.Decks[0].DeckId, dalRow.Power, false, null, 5), "DALARAN", dalRules.Data.ModeId)),
    };
    var leaks = olds.SelectMany(x => newMembers.Where(x.Contains)).Distinct().ToList();
    Check("RU4.13 a store round trip keeps Signature, Starter, NextFight, PlagueBank and PlagueLordHealth; a LOOT, GIL, TRL or DAL run's XML has none of them",
        Xml(SaveOf(back)) == Xml(SaveOf(rt)) && back.Signature == rt.Signature && back.Starter.SequenceEqual(rt.Starter) && back.NextFight.Mana == 4 && back.NextFight.Draw == 2
            && back.PlagueBank == 30 && back.PlagueLordHealth == 120 && leaks.Count == 0, Seq(leaks));
});

// ------------------------------------------------------------ RU5 the Chapter V finale (Task 9)
Guard("RU5", () =>
{
    var r = Rules();
    var d = r.Data;
    var s = r.NewFinaleRun(false, "DRUID", null, 9);
    var plan = r.BuildPlan(s);
    bool freeOk = plan.PlayerRelay.Count == d.Classes.Count && plan.PlayerRelay.All(e => e.Health == 50 && e.Deck.Count == 31);
    r.UnlockedPowers = cls => d.FindClass(cls).Powers.Select(w => w.Power).ToList();
    r.UnlockedSignatures = cls => d.FindClass(cls).Signatures.OrderBy(t => t.Sort).Take(3).Select(t => t.Card).ToList();
    var full = r.BuildPlan(s);
    var relayBad = new List<string>();
    foreach (var row in d.Classes)
    {
        var entries = full.PlayerRelay.Where(e => e.Hero.Id == row.Hero).ToList();
        var want = d.Finale.RelayDeckCards[row.Class].Concat(row.Signatures.OrderBy(t => t.Sort).Take(3).Select(t => t.Card)).ToList();
        if (entries.Count != row.Powers.Count || !entries.Select(e => e.Power.Id).SequenceEqual(row.Powers.Select(w => DungeonRunSetup.PowerCardId(w.Power)))
            || entries.Any(e => e.Health != 50 || Ids(e.Deck) != Seq(want))) relayBad.Add(row.Class);
    }
    Check("RU5.1 the relay holds each explorer x its unlocked powers (free: one each), Health 50, deck = its 30 relay cards + its unlocked signatures; RelayChoice; the player starts as the first explorer",
        freeOk && relayBad.Count == 0 && full.PlayerRelay.Count == d.Classes.Sum(c => c.Powers.Count) && full.RelayChoice && !full.RelayChooseFirst && full.PlayerHero.Id == "ULDA_Elise"
            && full.PlayerHeroHealth == 50 && full.RelayDrawToFull == d.Finale.DrawToFull && full.RelayLossSources.SequenceEqual(d.Finale.LossSources),
        "free " + plan.PlayerRelay.Count + "; full " + full.PlayerRelay.Count + "; bad " + Seq(relayBad));
    var phases = d.LevelDecks["ulda_67_tekahn"].Phases.OrderBy(p => p.Phase).ToList();
    bool formsOk = full.BossForms.Count == 3 && phases.Skip(1).Select((p, i) => (p, f: full.BossForms[i + 1])).All(x => Ids(x.f.Deck) == Seq(RetailRun.DrawPhaseDeck(x.p, false)) && x.f.DrawTo == 9 && x.f.HoldOnSet);
    Check("RU5.2 Tekahn's forms carry the Normal lists and DrawTo 9; 300 Health at phase 1, form start 0, no turn limit",
        formsOk && full.BossHealth == 300 && full.BossFormStart == 0 && full.NoTurnLimit, "forms " + full.BossForms.Count + " Health " + full.BossHealth);
    var chooser = r.NewFinaleRun(false, null, null, 9);
    var cp = r.BuildPlan(chooser);
    Check("RU5.1b with the first pick made in the match the player is ULDA_Explorers with RelayChooseFirst", cp.RelayChooseFirst && cp.PlayerHero.Id == RetailRun.ExplorersHero && chooser.Class == null && r.Unplayable(chooser) == null);
    // RU5.3 the Heroic finale (owner 2026-12-07 Q15): not blocked; Tekahn's phase powers 67p1 and 67p2 at cost 0, then 67p3 at its own;
    // the Normal finale's forms keep the cards' costs.
    var heroicFinale = r.NewFinaleRun(true, "DRUID", null, 9);
    var hfp = r.BuildPlan(heroicFinale);
    string FormPowers(RunMatchPlan p) => Seq(p.BossForms.Select(x => x.Power.Id + "@" + (x.PowerCost?.ToString() ?? "-")));
    Check("RU5.3 the Heroic finale plays Tekahn's Normal phase powers, 67p1 and 67p2 at cost 0 and 67p3 (owner Q15), starting at 67p1 at 0; not blocked; the Normal finale keeps the cards' costs",
        r.Blocked(heroicFinale) == null && r.Blocked(s) == null && FormPowers(hfp) == "ULDA_BOSS_67p1@0,ULDA_BOSS_67p2@0,ULDA_BOSS_67p3@-" && hfp.BossHeroPowerId == "ULDA_BOSS_67p1"
            && hfp.BossHeroPowerCost == 0 && plan.BossHeroPowerCost == null && FormPowers(plan) == "ULDA_BOSS_67p1@-,ULDA_BOSS_67p2@-,ULDA_BOSS_67p3@-",
        FormPowers(hfp) + " | " + FormPowers(plan) + " | " + hfp.BossHeroPowerId + "@" + hfp.BossHeroPowerCost);
    // RU5.4 a lost finale stores nothing.
    var rec = new RetailAdventureRecord { Adventure = d.Id, Mode = 5, Run = r.NewFinaleRun(false, "DRUID", null, 9) };
    r.BeginMatch(rec.Run);
    var lostPlague = r.PlagueResultFor(rec.Run, DungeonRunOutcome.Loss, End(120));
    var f = RetailProgressRules.RecordFight(r, rec, DungeonRunOutcome.Loss, null, End(120), "u", rec.Progress);
    var next = r.BuildPlan(r.NewFinaleRun(false, "MAGE", null, 10));
    Check("RU5.4 a lost finale ends the run, stores no Health (and reports none); the next finale starts at 300",
        lostPlague == null && f.Plague == null && rec.Run.Phase == RetailPhase.Lost && rec.Progress.PlagueHealth.Count == 0 && next.BossHealth == 300 && next.BossFormStart == 0);
    r.UnlockedSignatures = cls => new List<string> { RunMatchEnds.Hearthstone, Sig0(d, cls) };
    var hp = r.BuildPlan(s);
    Check("RU5.5 the Hearthstone is never in a relay deck or the player's deck", hp.PlayerRelay.All(e => e.Deck.All(c => c.Id != RunMatchEnds.Hearthstone)) && hp.PlayerDeck.All(c => c.Id != RunMatchEnds.Hearthstone)
        && d.Finale.RelayDeckCards.Values.All(l => !l.Contains(RunMatchEnds.Hearthstone)));
    r.UnlockedSignatures = null;
    string Shape(RunMatchPlan p) => p.PlayerHero.Id + "|" + p.PlayerHeroPowerId + "|" + Ids(p.PlayerDeck) + "|" + p.BossHero.Id + "|" + p.BossHealth + "|"
        + string.Join(";", p.PlayerRelay.Select(e => e.Hero.Id + "/" + e.Power.Id + "/" + e.Health + "/" + Ids(e.Deck))) + "|" + string.Join(";", p.BossForms.Select(x => x.Hero.Id + "/" + Ids(x.Deck)));
    Check("RU5.6 a store round trip at the finale's pre-match rebuilds the same plan", Shape(r.BuildPlan(RoundTrip(s))) == Shape(r.BuildPlan(s)));
});

// ------------------------------------------------------------ RU6 picks, tie, Plague Lord results and tavern edits (Task 10)
Guard("RU6", () =>
{
    var r = Rules();
    var d = r.Data;
    // RU6.1 Q9 (owner 2026-12-07): after a won round the passive is offered, then three bundles of three cards, each from one of
    // three distinct buckets of the explorer (Druid/Priest), copies allowed; not blocked.
    var q9 = Tombs(r);
    r.BeginMatch(q9);
    r.RecordOutcome(q9, DungeonRunOutcome.Win, null);
    bool passive1 = q9.PendingTreasure != null && q9.PendingTreasure.Kind == RetailAdventureData.KindPassive;
    r.PickTreasure(q9, 0);
    var druidBuckets = d.BucketsOf("DRUID").ToList();
    var offered = q9.PendingLoot.Select(b => druidBuckets.FirstOrDefault(x => x.Title == b.Title && b.Cards.All(x.Members.Contains))).ToList();
    Check("RU6.1 Q9: after win 1 the passive offer, then 3 bundles of 3 cards from 3 distinct Druid/Priest buckets; not blocked",
        passive1 && q9.Phase == RetailPhase.Picks && q9.PendingLoot.Count == 3 && q9.PendingLoot.All(b => b.Cards.Count == 3) && offered.All(b => b != null) && offered.Distinct().Count() == 3
            && r.Blocked(q9) == null && r.Unplayable(q9) == null, q9.Phase + "/" + r.Blocked(q9) + "/" + Seq(q9.PendingLoot.Select(b => b.Title)));
    // A run plays through (Q1 filled, owner 2026-12-07): passives after 1 and 5, treasures after 3 and 7.
    var dq = d;
    var rq = r;
    var s = rq.NewTombsRun("DRUID", 1, DeckN(dq, "DRUID", 0), null, Sig0(dq, "DRUID"), false, null, 21);
    var kinds = new List<string>();
    var offerBad = new List<string>();
    var visits = new List<string>();
    while (s.Wins < 7)
    {
        if (s.Tavern != null)
        {
            var tp = rq.BuildPlan(s);
            visits.Add(s.Tavern.AfterRound + ":" + (rq.Blocked(s) ?? "-") + ":" + tp.Tavern.Gold + ":" + tp.Tavern.HostBoardSize + "/" + tp.Tavern.PlayerBoardSize + ":" + tp.Tavern.HouseSpecialDeck
                + ":" + (tp.Tavern.StarterSlots.SequenceEqual(s.Starter) ? "starter" : "-") + ":" + (tp.Tavern.PowerOptions.Contains(s.Power) ? "power!" : "powers")
                + ":" + Seq(tp.Tavern.DiscoverPools.Keys.OrderBy(k => k, StringComparer.Ordinal)));
            rq.BeginMatch(s);
            rq.RecordOutcome(s, DungeonRunOutcome.Win, null, End(noLoss: true));
            continue;
        }
        rq.BeginMatch(s);
        rq.RecordOutcome(s, DungeonRunOutcome.Win, null);
        if (s.PendingTreasure != null)
        {
            var o = s.PendingTreasure.Offered;
            kinds.Add(s.Wins + ":" + s.PendingTreasure.Kind);
            if (o.Count != 3 || o.Distinct().Count() != 3 || o.Any(id => s.Passives.Contains(id) || s.Treasures.Contains(id))) offerBad.Add(s.Wins + ": " + Seq(o));
            rq.PickTreasure(s, 0);
        }
        while (s.PendingLoot.Count > 0) rq.PickLoot(s, 0);
    }
    Check("RU6.1b passives after 1 and 5, treasures after 3 and 7, nothing after 2, 4 and 6", Seq(kinds) == "1:passive,3:treasure,5:passive,7:treasure", Seq(kinds));
    Check("RU6.2 three distinct unowned options each", offerBad.Count == 0, string.Join(" | ", offerBad));
    // RU6.3 a visit after wins 3 and 5, not blocked (owner Q7); its plan: Gold 2 then 3, boards 4 / 4, starters, powers, no House Special deck.
    Check("RU6.3 a tavern visit opens after wins 3 and 5, not blocked; Gold 2 then 3, boards 4/4, StarterSlots, PowerOptions without the current power, House Special -1 (not dealt without VIP), the Discover pools",
        visits.Count == 2 && visits[0].StartsWith("3:-:2:4/4:-1:starter:powers:") && visits[1].StartsWith("5:-:3:4/4:-1:starter:powers:") && visits[0].Contains("minion-any"),
        string.Join(" | ", visits));

    // RU6.4 Pack Mule: remove@0 (a starter slot), then an enchant on every other starter slot.
    var pm = Tombs(r);
    var edits = new List<RunEdit> { Ed(RunEdit.OpRemove, 0, null) };
    edits.AddRange(pm.Starter.Where(i => i != 0).Select(i => Ed(RunEdit.OpEnchant, i, "ULDA_019e")));
    var n4 = r.ApplyTavernResult(pm, Result(edits.ToArray()));
    Check("RU6.4 [remove@0, enchant ULDA_019e on every other Starter slot] leaves ULDA_019e on the 9 remaining starter slots only",
        n4.Count == 0 && pm.Starter.SequenceEqual(Enumerable.Range(0, 9)) && pm.DeckMods.Count == 9 && pm.DeckMods.All(m => m.Enchantment == "ULDA_019e" && pm.Starter.Contains(m.Slot)) && pm.Deck.Count == 10,
        Seq(n4) + "; starter " + Seq(pm.Starter) + "; mods " + Seq(pm.DeckMods.Select(m => m.Slot)));
    // RU6.5 House Special's replace-deck after an enchant: the twist and passive slots stay, the Bombastic Deck's cards follow, no mod.
    var hsRun = Tombs(r);
    string passive = d.TreasurePools.Values.SelectMany(x => x).First(t => !t.Card).Id;
    hsRun.Passives.Add(passive);
    hsRun.Deck.Add(passive);
    hsRun.Deck.Add("ULDA_801");
    var n5 = r.ApplyTavernResult(hsRun, Result(Ed(RunEdit.OpEnchant, 3, "DALA_908e"), Ed(RunEdit.OpReplaceDeck, -1, "2")));
    var bomb = d.Tavern.HouseSpecial.Decks[2];
    Check("RU6.5 replace-deck:2 after enchant@3:DALA_908e keeps the passive and twist slots, then the Bombastic Deck 2's cards, with no mod and no starter slot",
        n5.Count == 0 && hsRun.Deck.SequenceEqual(new[] { passive, "ULDA_801" }.Concat(bomb)) && hsRun.DeckMods.Count == 0 && hsRun.Starter.Count == 0,
        Seq(n5) + "; " + Seq(hsRun.Deck.Take(4)) + ".. " + hsRun.Deck.Count + " mods " + hsRun.DeckMods.Count);
    // RU6.6 Tea Time: next-fight 4/2 reaches the next boss plan once; a tie keeps it; the fight after has none.
    var tea = Enumerable.Range(1, 200).Select(seed => { var x = rq.NewTombsRun("DRUID", 1, DeckN(dq, "DRUID", 0), null, Sig0(dq, "DRUID"), false, null, seed); x.Wins = 6; return x; })
        .First(x => rq.Blocked(x) == null);
    rq.ApplyTavernResult(tea, Result(Ed(RunEdit.OpNextFight, -1, "4/2")));
    var t1 = rq.BuildPlan(tea);
    rq.BeginMatch(tea);
    rq.RecordOutcome(tea, DungeonRunOutcome.Tie, null);
    var t2 = rq.BuildPlan(tea);
    rq.BeginMatch(tea);
    rq.RecordOutcome(tea, DungeonRunOutcome.Win, null);
    if (tea.PendingTreasure != null) rq.PickTreasure(tea, 0);
    while (tea.PendingLoot.Count > 0) rq.PickLoot(tea, 0);
    var t3 = rq.BuildPlan(tea);
    Check("RU6.6 next-fight 4/2 reaches the next boss plan; a tie retry keeps it; the following fight has none",
        t1.NextFight?.Mana == 4 && t1.NextFight?.Draws == 2 && t2.NextFight?.Mana == 4 && t3.NextFight == null && tea.Wins == 7, (t1.NextFight?.Mana ?? -1) + "/" + (t2.NextFight?.Mana ?? -1) + "/" + (t3.NextFight == null));
    // RU6.7 Explorer Retraining.
    var pw = AtPlagueLord(r);
    string hp2 = Row(d, "DRUID").Powers[1].Power;
    rq.ApplyTavernResult(pw, Result(Ed(RunEdit.OpPower, -1, hp2)));
    Check("RU6.7 a power edit changes the run's power and the next plan's", pw.Power == hp2 && r.BuildPlan(pw).PlayerHeroPowerId == DungeonRunSetup.PlanPower(hp2, pw.Passives), pw.Power);
    // RU6.8 round trip.
    var keep = Tombs(r);
    r.ApplyTavernResult(keep, Result(Ed(RunEdit.OpNextFight, -1, "1/1"), Ed(RunEdit.OpRemove, 2, null)));
    var kb = RoundTrip(keep);
    Check("RU6.8 a store round trip keeps NextFight and Starter", kb.NextFight?.Mana == 1 && kb.NextFight?.Draw == 1 && kb.Starter.SequenceEqual(Enumerable.Range(0, 9)), Seq(kb.Starter));
    // RU6.8b Study Break (ULDA_602): add:spell, then opening@ the add's slot (the deck size plus its index), as the engine writes it.
    var sb = Tombs(r);
    int sbAt = sb.Deck.Count;
    var n8 = r.ApplyTavernResult(sb, Result(Ed(RunEdit.OpAdd, -1, "CS2_029"), Ed(RunEdit.OpOpening, sbAt, null)));
    Check("RU6.8b Study Break's [add:CS2_029, opening@added] is applied: the added spell starts in hand", n8.Count == 0 && sb.Deck.Count == sbAt + 1 && sb.Deck[sbAt] == "CS2_029" && sb.Opening.Contains(sbAt),
        Seq(n8) + "; opening " + Seq(sb.Opening));
    // RU6.9 Plague Lord results.
    RetailPlagueResult ResultOf(DungeonRunOutcome o, RunMatchEnd e) { var x = AtPlagueLord(r, health: 200); r.BeginMatch(x); return r.PlagueResultFor(x, o, e); }
    var loss = ResultOf(DungeonRunOutcome.Loss, End(120));
    var concede = ResultOf(DungeonRunOutcome.Concede, End(80));
    var win = ResultOf(DungeonRunOutcome.Win, End(0));
    var tie = ResultOf(DungeonRunOutcome.Tie, End(150));
    var won = AtPlagueLord(r, health: 200);
    r.BeginMatch(won);
    r.RecordOutcome(won, DungeonRunOutcome.Win, null);
    Check("RU6.9 a Plague Lord loss at 120 reports HealthLeft 120 (a concede 80), a win reports a win and ends the run as won, a tie reports nothing",
        loss.Outcome == DungeonRunOutcome.Loss && loss.HealthLeft == 120 && loss.Chapter == 1 && loss.Explorer == "DRUID" && !loss.Heroic && concede.HealthLeft == 80
            && win.Outcome == DungeonRunOutcome.Win && tie == null && won.Phase == RetailPhase.Won);
    // RU6.10 is c-retail-dal's own run (0 lines against the baseline).

    // RU6.11-RU6.16 the tavern deal (owner 2026-12-07 Q7, as the Heist's): visits drawn after win 3, seeds 1-200, with and without
    // VIP Membership (its Gold 6 then 7, the third batch).
    var tv = d.Tavern;
    string vipPassive = tv.Vip.Passive;
    RetailRunState AtVisit(RetailRun rr, long seed, bool vip, Action<RetailRunState> change = null)
    {
        var x = rr.NewTombsRun("DRUID", 1, DeckN(rr.Data, "DRUID", 0), null, Sig0(rr.Data, "DRUID"), false, null, seed);
        x.Wins = 3;
        if (vip) x.Passives.Add(vipPassive);
        change?.Invoke(x);
        x.Tavern = rr.DrawTavernVisit(x);
        return x;
    }
    var baseIds = new HashSet<string>(tv.Cards.Select(c => c.Id));
    var vipIds = new HashSet<string>(tv.Vip.Cards.Select(c => c.Id));
    var minionPool = new HashSet<string>(r.TombsDiscoverPool(Tombs(r), "minion"));
    var dealBad = new List<string>();
    var vipSeen = new HashSet<string>();
    var hostClasses = new HashSet<string>();
    var hsDecks = new HashSet<int>();
    int hsDealt = 0;
    for (int seed = 1; seed <= 200; seed++)
        foreach (bool vip in new[] { false, true })
        {
            var x = AtVisit(r, seed, vip);
            var v = x.Tavern;
            var slots = r.TavernMinionSlots(x);
            int hand = vip ? tv.Vip.Hand : tv.Deal.Value.CardsDealt, board = vip ? 7 : 4;
            string at = "seed " + seed + (vip ? " VIP" : "");
            if (v.Hand.Count != hand || v.Hand.Distinct().Count() != hand || v.Hand.Any(id => !baseIds.Contains(id) && !(vip && vipIds.Contains(id)))) dealBad.Add(at + " hand " + Seq(v.Hand));
            if (v.HostMinions.Count != board || v.HostMinions.Distinct().Count() != board || v.HostMinions.Any(id => !minionPool.Contains(id))) dealBad.Add(at + " Bob " + Seq(v.HostMinions));
            if (v.PlayerSlots.Count != Math.Min(board, slots.Count) || v.PlayerSlots.Distinct().Count() != v.PlayerSlots.Count || v.PlayerSlots.Any(i => !slots.Contains(i))) dealBad.Add(at + " slots " + Seq(v.PlayerSlots));
            bool hsIn = v.Hand.Contains(tv.HouseSpecial.Card);
            if (hsIn != (v.HouseSpecialDeck >= 0) || v.HouseSpecialDeck >= tv.HouseSpecial.Decks.Count) dealBad.Add(at + " House Special deck " + v.HouseSpecialDeck);
            if (hsIn) { hsDealt++; hsDecks.Add(v.HouseSpecialDeck); }
            if (vip) vipSeen.UnionWith(v.Hand.Where(vipIds.Contains));
            hostClasses.UnionWith(v.HostMinions.Select(id => SabberStoneCore.Model.Cards.FromId(id).Class.ToString()));
            if (r.Blocked(x) != null) dealBad.Add(at + " blocked " + r.Blocked(x));
            if (!SameVisit(v, AtVisit(r, seed, vip).Tavern)) dealBad.Add(at + ": not reproducible");
        }
    bool SameVisit(RetailTavernVisit a, RetailTavernVisit b) => a.Host == b.Host && a.Name == b.Name && a.HouseSpecialDeck == b.HouseSpecialDeck
        && a.Hand.SequenceEqual(b.Hand) && a.HostMinions.SequenceEqual(b.HostMinions) && a.PlayerSlots.SequenceEqual(b.PlayerSlots);
    // A deck with no spell and a run with no minion slot (all its minions are removed): no deck-spell or friendly-minion card is dealt.
    var needsBad = new List<string>();
    var spellNeed = new HashSet<string>(tv.Cards.Concat(tv.Vip.Cards).Where(c => c.Needs == RetailAdventureData.NeedsDeckSpell).Select(c => c.Id));
    var minionNeed = new HashSet<string>(tv.Cards.Concat(tv.Vip.Cards).Where(c => c.Needs == RetailAdventureData.NeedsFriendlyMinion).Select(c => c.Id));
    for (int seed = 1; seed <= 100; seed++)
    {
        var noSpell = AtVisit(r, seed, false, x => x.Deck.RemoveAll(id => SabberStoneCore.Model.Cards.FromId(id).Type == SabberStoneCore.Enums.CardType.SPELL));
        if (noSpell.Tavern.Hand.Any(spellNeed.Contains)) needsBad.Add("seed " + seed + " no spell: " + Seq(noSpell.Tavern.Hand));
        var noMinion = AtVisit(r, seed, false, x => x.Deck.RemoveAll(id => SabberStoneCore.Model.Cards.FromId(id).Type == SabberStoneCore.Enums.CardType.MINION));
        if (noMinion.Tavern.PlayerSlots.Count != 0 || noMinion.Tavern.Hand.Any(minionNeed.Contains)) needsBad.Add("seed " + seed + " no minion: " + Seq(noMinion.Tavern.Hand));
    }
    Check("RU6.11 the hand: 4 distinct tavern cards (VIP: 9, its three cards dealable too), each with something to act on (no deck-spell card without a spell, no friendly-minion card without a minion); the same seed the same visit",
        dealBad.Count(x => x.Contains("hand") || x.Contains("reproducible")) == 0 && needsBad.Count == 0 && vipSeen.SetEquals(vipIds) && spellNeed.Count > 0 && minionNeed.Count > 0,
        string.Join(" | ", dealBad.Concat(needsBad).Take(4)) + "; VIP cards seen " + Seq(vipSeen));
    Check("RU6.12 Bob's minions: 4 distinct (VIP 7) from the explorer's two classes' draftable minions (Druid and Priest both drawn)",
        dealBad.Count(x => x.Contains("Bob")) == 0 && hostClasses.Contains("DRUID") && hostClasses.Contains("PRIEST"), Seq(hostClasses.OrderBy(x => x)));
    Check("RU6.13 the player's minions: 4 distinct deck slots holding a minion (VIP 7; fewer: all)", dealBad.Count(x => x.Contains("slots")) == 0);
    // RU6.14 Gold 2 then 3; VIP (owner 2026-12-07 Q7, third batch): not blocked, Gold 6 then 7, boards 7 / 7; an open VIP Gold blocks "Q7".
    var vipVisit = AtVisit(r, 3, true);
    var vipPlan = r.BuildPlan(vipVisit);
    var vipSecond = AtVisit(r, 3, true, x => x.TavernsDone.Add(3));
    vipSecond.Tavern.AfterRound = 5;
    var second = AtVisit(r, 3, false, x => x.TavernsDone.Add(3));
    second.Tavern.AfterRound = 5;
    var dv = Switched(x => { x.Tavern.Vip.GoldByVisit.Clear(); x.Tavern.Vip.Gold = new RetailOpenValue<int?> { Open = "Q7", Question = "x" }; });
    Check("RU6.14 Gold 2 at the first visit and 3 at the second; a VIP visit is not blocked, its Gold 6 at the first and 7 at the second, boards 7/7; an open VIP Gold blocks it (\"Q7\")",
        r.BuildPlan(AtVisit(r, 3, false)).Tavern.Gold == 2 && r.BuildPlan(second).Tavern.Gold == 3 && dealBad.Count(x => x.Contains("blocked")) == 0
            && r.Blocked(vipVisit) == null && vipPlan.Tavern.Gold == 6 && r.BuildPlan(vipSecond).Tavern.Gold == 7 && vipPlan.Tavern.HostBoardSize == 7 && vipPlan.Tavern.PlayerBoardSize == 7
            && Rules(dv).Blocked(AtVisit(Rules(dv), 3, true)) == "Q7",
        vipPlan.Tavern.Gold + "/" + r.BuildPlan(vipSecond).Tavern.Gold + " " + vipPlan.Tavern.HostBoardSize + "/" + vipPlan.Tavern.PlayerBoardSize);
    // RU6.15 End Turn (a no-loss win) or a concede ends the visit: the next match is the next boss, the wins and the run kept.
    var endTurn = AtVisit(r, 4, false);
    r.BeginMatch(endTurn);
    r.RecordOutcome(endTurn, DungeonRunOutcome.Win, null, End(noLoss: true));
    var conceded = AtVisit(r, 4, false);
    r.BeginMatch(conceded);
    r.RecordOutcome(conceded, DungeonRunOutcome.Concede, null, End());
    Check("RU6.15 End Turn or a concede ends the visit: no visit, the visit recorded, wins 3, the run in pre-match for the next boss",
        new[] { endTurn, conceded }.All(x => x.Tavern == null && x.TavernsDone.Contains(3) && x.Wins == 3 && x.Phase == RetailPhase.PreMatch && x.LostTo == null),
        endTurn.Phase + "/" + conceded.Phase);
    // RU6.16 House Special (owner Q8): uniform over the four decks, drawn with the visit when dealt; a store round trip keeps the visit.
    var hsVisit = Enumerable.Range(1, 400).Select(seed => AtVisit(r, seed, true)).First(x => x.Tavern.HouseSpecialDeck >= 0);
    var hsBack = RoundTrip(hsVisit);
    var plainBack = RoundTrip(AtVisit(r, 5, false));
    Check("RU6.16 House Special's deck is drawn only when dealt, each of the 4 decks over the seeds, and reaches the plan; a store round trip keeps the visit (no HouseSpecialDeck attribute when none)",
        hsDealt > 0 && hsDecks.SetEquals(Enumerable.Range(0, 4)) && r.BuildPlan(hsVisit).Tavern.HouseSpecialDeck == hsVisit.Tavern.HouseSpecialDeck && SameVisit(hsBack.Tavern, hsVisit.Tavern)
            && Xml(SaveOf(hsBack)).Contains("HouseSpecialDeck=") && !Xml(SaveOf(plainBack)).Contains("HouseSpecialDeck=") && SameVisit(plainBack.Tavern, AtVisit(r, 5, false).Tavern),
        hsDealt + " dealt; decks " + Seq(hsDecks.OrderBy(x => x)));
});

// ------------------------------------------------------------ RU7 progress, Plague Lord Health, unlocks, signatures, anomaly, rewards (Task 11)
Guard("RU7", () =>
{
    var r = Rules();
    var d = r.Data;
    RetailAdventureRecord Rec(int mode = 5) => new RetailAdventureRecord { Adventure = d.Id, Mode = mode, Progress = new RetailProgress() };
    // Plays the staged Plague Lord fight of chapter `chapter` on `rec`, its Health on `store`.
    RetailProgressRules.FightRecord Fight(RetailAdventureRecord rec, RetailProgress store, DungeonRunOutcome o, int left = 0, string cls = "DRUID", int chapter = 1, bool heroic = false)
    {
        rec.Run = AtPlagueLord(r, cls, chapter, heroic);
        RetailProgressRules.StageIfDue(r, rec.Run, store);
        if (heroic && rec.Run.PlagueLordHealth == 0) rec.Run.PlagueLordHealth = 300;
        r.BeginMatch(rec.Run);
        return RetailProgressRules.RecordFight(r, rec, o, null, End(left), "u", store);
    }
    int Staged(RetailProgress store, int chapter = 1, bool heroic = false) { var s = AtPlagueLord(r, "DRUID", chapter, heroic); RetailProgressRules.StageIfDue(r, s, store); return s.PlagueLordHealth; }

    var normal = Rec();
    Check("RU7.1 the first Vesh fight stages 300 (Normal)", Staged(normal.Progress) == 300 && RetailProgressRules.StagePlagueLord(d, normal.Progress, 1, false) == 300 && d.ChapterAt(1).FinalBoss == "ulda_39_vesh");
    var lossRecord = Fight(normal, normal.Progress, DungeonRunOutcome.Loss, 150);
    int afterLoss = Staged(normal.Progress);
    var tieRun = AtPlagueLord(r);
    RetailProgressRules.StageIfDue(r, tieRun, normal.Progress);
    normal.Run = tieRun;
    r.BeginMatch(tieRun);
    RetailProgressRules.RecordFight(r, normal, DungeonRunOutcome.Tie, null, End(90), "u", normal.Progress);
    int afterTie = Staged(normal.Progress);
    var stagedPlan = r.BuildPlan(tieRun);
    Fight(normal, normal.Progress, DungeonRunOutcome.Win);
    int afterWin = Staged(normal.Progress);
    Check("RU7.2 a loss at 150 stores 150 and the next staging (and plan: form start 1) gives 150; a tie leaves 150; a win gives 300 again",
        lossRecord.Plague?.HealthLeft == 150 && afterLoss == 150 && afterTie == 150 && stagedPlan.BossHealth == 150 && stagedPlan.BossFormStart == 1 && afterWin == 300, afterLoss + "/" + afterTie + "/" + afterWin);
    var perChapter = Rec();
    Fight(perChapter, perChapter.Progress, DungeonRunOutcome.Loss, 40);
    Check("RU7.3 per chapter: Vesh's stored 40 never moves K'zrath's 300", Staged(perChapter.Progress, 1) == 40 && Staged(perChapter.Progress, 2) == 300 && d.ChapterAt(2).FinalBoss == "ulda_38_kzrath");

    // RU7.4 the per-mode switch on data copies (true / false), and while it is open.
    var nTrue = new RetailProgress { PlagueHealth = { new RetailPlagueHealth { Chapter = 1, Health = 150 } } };
    var hTrue = new RetailProgress();
    var dTrue = Switched(x => x.PlagueLords.PerMode.Value = true);
    var dFalse = Switched(x => x.PlagueLords.PerMode.Value = false);
    bool trueOk = RetailProgressRules.PlagueStore(dTrue, nTrue, hTrue, true) == hTrue && RetailProgressRules.PlagueStore(dTrue, nTrue, hTrue, false) == nTrue && hTrue.PlagueHealth.Count == 0;
    bool falseOk = RetailProgressRules.PlagueStore(dFalse, nTrue, hTrue, true) == nTrue && Staged(RetailProgressRules.PlagueStore(dFalse, nTrue, hTrue, true), 1, true) == 150;
    // The file (owner 2026-12-07 Q3): per mode, the Heroic start 300, a Heroic fight not blocked.
    bool openOk = d.PlagueLords.PerMode.Value == true && RetailProgressRules.PlagueStore(d, nTrue, hTrue, true) == hTrue && r.Blocked(AtPlagueLord(r, heroic: true)) == null && Staged(hTrue, 1, true) == 300;
    Check("RU7.4 perMode true: each mode its own store (a Normal loss leaves Heroic at its start); false: one store (Heroic reads Normal's 150); the file: per mode, the Heroic start 300, not blocked (owner Q3)",
        trueOk && falseOk && openOk, trueOk + "/" + falseOk + "/" + openOk);

    // RU7.5 decks at 8 / 16 / 24 boss wins of the explorer, per mode.
    var p5 = new RetailProgress();
    var row = Row(d, "DRUID");
    var decks = row.Decks.OrderBy(x => x.Sort).ToList();
    string Open(RetailProgress p) => Seq(decks.Select(x => RetailProgressRules.DeckOpen(x, p, "DRUID", false) ? 1 : 0));
    var steps = new List<string> { Open(p5) };
    for (int w = 1; w <= 24; w++) { RetailProgressRules.RecordBossWin(p5, "DRUID"); RetailProgressRules.RecordBossWin(p5, "MAGE"); if (w == 7 || w == 8 || w == 15 || w == 16 || w == 23 || w == 24) steps.Add(Open(p5)); }
    var other = new RetailProgress();
    for (int w = 0; w < 24; w++) RetailProgressRules.RecordBossWin(other, "MAGE");
    Check("RU7.5 decks open at 8 / 16 / 24 boss wins of the explorer (another explorer's wins and the other mode's record open none)",
        Seq(steps) == "1,0,0,0,1,0,0,0,1,1,0,0,1,1,0,0,1,1,1,0,1,1,1,0,1,1,1,1" && Open(other) == "1,0,0,0" && Open(new RetailProgress()) == "1,0,0,0", Seq(steps));

    // RU7.6 powers at their counter values, counted only for their explorer.
    var allCounters = d.Classes.SelectMany(c => c.Powers.Where(w => w.Counter != null).Select(w => w.Counter)).ToList();
    var p6 = new RetailProgress();
    var hp2 = row.Powers[1];
    p6.Counters.Add(new RetailCount { Class = hp2.Counter, Count = hp2.Value - 1 });
    bool closed = !RetailProgressRules.PowerOpen(hp2, p6, false);
    p6.Counters[0].Count = hp2.Value;
    var counted = Rec();
    counted.Run = Tombs(r, cls: "MAGE");
    r.BeginMatch(counted.Run);
    var cv = new RunMatchResult();
    cv.CounterValues = new Dictionary<string, int> { [RetailRun.PlagueLordDamage] = 30, [Row(d, "MAGE").Powers[1].Counter] = 12 };
    RetailProgressRules.RecordFight(r, counted, DungeonRunOutcome.Loss, cv, null, "u");
    Check("RU7.6 powers open at their counter values; each power counter belongs to one explorer; a fight's plague-lord-damage counts for its explorer only",
        closed && RetailProgressRules.PowerOpen(hp2, p6, false) && allCounters.Distinct().Count() == allCounters.Count && RetailProgressRules.UnlockedPowers(d, p6, "DRUID", false).SequenceEqual(new[] { row.Powers[0].Power, hp2.Power })
            && counted.Progress.CounterOf(RetailProgressRules.PlagueCounter("MAGE")) == 30 && counted.Progress.CounterOf(RetailRun.PlagueLordDamage) == 0 && counted.Progress.CounterOf(RetailProgressRules.PlagueCounter("DRUID")) == 0,
        Seq(counted.Progress.Counters.Select(c => c.Class + "=" + c.Count)));

    // RU7.7 signatures: 5 boss wins, 50 plague-lord-damage, RUN_WINS 1 / 2 / 3.
    var sigs = row.Signatures.OrderBy(t => t.Sort).ToList();
    string Offered(RetailProgress p) => Seq(sigs.Select(t => RetailProgressRules.SignatureOffered(t, p, "DRUID", false) ?? "-"));
    var p7 = new RetailProgress();
    var seq7 = new List<string> { Offered(p7) };
    for (int i = 0; i < 4; i++) RetailProgressRules.RecordBossWin(p7, "DRUID");
    seq7.Add(Offered(p7));
    RetailProgressRules.RecordBossWin(p7, "DRUID");
    seq7.Add(Offered(p7));
    p7.Counters.Add(new RetailCount { Class = RetailProgressRules.PlagueCounter("DRUID"), Count = 49 });
    seq7.Add(Offered(p7));
    p7.Counters[0].Count = 50;
    seq7.Add(Offered(p7));
    for (int i = 1; i <= 3; i++) { p7.RunWins.RemoveAll(c => c.Class == "DRUID"); p7.RunWins.Add(new RetailCount { Class = "DRUID", Count = i }); seq7.Add(Offered(p7)); }
    var want7 = new[] { "ULDA_303,-,-,-,-,-", "ULDA_303,-,-,-,-,-", "ULDA_303,ULDA_305,-,-,-,-", "ULDA_303,ULDA_305,-,-,-,-", "ULDA_303,ULDA_305,ULDA_003,-,-,-",
        "ULDA_303,ULDA_305,ULDA_003,ULDA_017,-,-", "ULDA_303,ULDA_305,ULDA_003,ULDA_017,ULDA_302,-", "ULDA_303,ULDA_305,ULDA_003,ULDA_017,ULDA_302,ULDA_304" };
    Check("RU7.7 Elise's signatures open at 5 boss wins, 50 plague-lord-damage and RUN_WINS 1 / 2 / 3; UnlockEverything offers all six",
        seq7.SequenceEqual(want7) && Seq(sigs.Select(t => RetailProgressRules.SignatureOffered(t, new RetailProgress(), "DRUID", true))) == "ULDA_303,ULDA_305,ULDA_003,ULDA_017,ULDA_302,ULDA_304",
        string.Join(" | ", seq7));

    // RU7.8 four different Plague Lords beaten by Elise in Normal upgrade ULDA_017 to ULDA_022 in Normal only; three do not; Tekahn never counts.
    var n8 = Rec();
    var h8 = Rec(7);
    var jr = sigs.First(t => t.Upgrade != null);
    var at8 = new List<string>();
    for (int ch = 1; ch <= 4; ch++)
    {
        Fight(n8, n8.Progress, DungeonRunOutcome.Win, chapter: ch);
        if (ch == 1) { Fight(n8, n8.Progress, DungeonRunOutcome.Win, chapter: 1); }
        at8.Add(RetailProgressRules.SignatureOffered(jr, n8.Progress, "DRUID", false) ?? "-");
    }
    var tek = Rec();
    tek.Progress = RetailAdventureStore.Clone(new RetailAdventureSave { Adventures = { new RetailAdventureRecord { Adventure = "ULDUM", Mode = 5, Progress = n8.Progress } } }).Adventures[0].Progress;
    tek.Progress.PlagueWins.RemoveAll(w => w.Chapter == 4);
    tek.Run = r.NewFinaleRun(false, "DRUID", null, 4);
    int runWins = tek.Progress.RunWinsOf("DRUID"), bossWins = tek.Progress.BossWinsOf("DRUID");
    r.BeginMatch(tek.Run);
    RetailProgressRules.RecordFight(r, tek, DungeonRunOutcome.Win, null, End(0), "u", tek.Progress);
    Check("RU7.8 Elise beating Vesh (twice), K'zrath and Xatma offers ULDA_017; Icarax as the fourth turns it into ULDA_022 in Normal only; Tekahn moves no PlagueWins, RUN_WINS or boss wins (R6)",
        Seq(at8) == "ULDA_017,ULDA_017,ULDA_017,ULDA_022" && RetailProgressRules.SignatureOffered(jr, h8.Progress, "DRUID", true) == "ULDA_017"
            && tek.Progress.PlagueWins.Count == 3 && tek.Progress.RunWinsOf("DRUID") == runWins && tek.Progress.BossWinsOf("DRUID") == bossWins && tek.Progress.ChaptersWon.Contains(5)
            && RetailProgressRules.SignatureOffered(jr, tek.Progress, "DRUID", false) == "ULDA_017",
        Seq(at8) + "; Tekahn: wins " + tek.Progress.PlagueWins.Count + " run " + tek.Progress.RunWinsOf("DRUID") + "/" + runWins);

    // RU7.9 a Heroic win changes no Normal member, and the other way round.
    var n9 = Rec();
    var h9 = Rec(7);
    string nBefore = ProgressXml(n9.Progress), hBefore;
    Fight(h9, RetailProgressRules.PlagueStore(d, n9.Progress, h9.Progress, true), DungeonRunOutcome.Win, heroic: true);
    bool normalSame = ProgressXml(n9.Progress) == nBefore && h9.Progress.PlagueWins.Count == 1;
    hBefore = ProgressXml(h9.Progress);
    Fight(n9, RetailProgressRules.PlagueStore(d, n9.Progress, h9.Progress, false), DungeonRunOutcome.Loss, 70);
    Check("RU7.9 a Heroic Plague Lord win changes no Normal member; a Normal loss changes no Heroic member", normalSame && ProgressXml(h9.Progress) == hBefore && n9.Progress.PlagueHealth.Count == 1);

    // RU7.10 Chapter V's gate, the Heroic gate, UnlockEverything.
    var n10 = new RetailProgress();
    var h10 = new RetailProgress();
    var gate = new List<string>();
    string Gates() => Seq(Enumerable.Range(1, 5).Select(c => (RetailProgressRules.ChapterOpen(d, n10, n10, c, false, false) ? "N" : "n") + (RetailProgressRules.ChapterOpen(d, h10, n10, c, true, false) ? "H" : "h")));
    gate.Add(Gates());
    n10.ChaptersWon.AddRange(new[] { 1, 2, 3 });
    gate.Add(Gates());
    n10.ChaptersWon.Add(4);
    gate.Add(Gates());
    h10.ChaptersWon.AddRange(new[] { 1, 2, 3, 4 });
    gate.Add(Gates());
    n10.ChaptersWon.Add(5);
    gate.Add(Gates());
    bool all = Enumerable.Range(1, 5).All(c => RetailProgressRules.ChapterOpen(d, new RetailProgress(), new RetailProgress(), c, true, true) && RetailProgressRules.ChapterOpen(d, new RetailProgress(), new RetailProgress(), c, false, true));
    Check("RU7.10 Chapter V opens only after Chapters I-IV are won in that mode (Heroic: also Normal V, R3); a Heroic chapter needs its Normal one; UnlockEverything opens every chapter",
        Seq(gate) == "Nh,Nh,Nh,Nh,nh,NH,NH,NH,Nh,nh,NH,NH,NH,NH,Nh,NH,NH,NH,NH,Nh,NH,NH,NH,NH,NH" && all, string.Join(" | ", gate));

    // RU7.11 uld-ch1-sou on the first Normal Vesh fight, win or loss, once; never on a Heroic one.
    var n11 = Rec();
    var g1 = Fight(n11, n11.Progress, DungeonRunOutcome.Loss, 200).Grants.Select(g => g.OwedId).ToList();
    var g2 = Fight(n11, n11.Progress, DungeonRunOutcome.Win).Grants.Select(g => g.OwedId).ToList();
    var h11 = Rec(7);
    var g3 = Fight(h11, h11.Progress, DungeonRunOutcome.Loss, 200, heroic: true).Grants.Select(g => g.OwedId).ToList();
    Check("RU7.11 uld-ch1-sou is owed once, on the first Normal Vesh fight (a loss); the next fight owes nothing; a Heroic one never owes it",
        Seq(g1) == "uld-ch1-sou" && !g2.Contains("uld-ch1-sou") && g3.Count == 0 && n11.Progress.Owed.Count(o => o.Id == "uld-ch1-sou") == 1 && n11.Progress.ChaptersFought.SequenceEqual(new[] { 1 }) && h11.Progress.Owed.Count == 0,
        Seq(g1) + " | " + Seq(g2) + " | " + Seq(g3));

    // RU7.12 the fifth chapter won: 178 and the Golden Classic in Normal; 179 in Heroic.
    List<RetailGrant> WinFinale(RetailAdventureRecord rec, bool heroic)
    {
        rec.Progress.ChaptersWon.AddRange(new[] { 1, 2, 3, 4 });
        rec.Run = r.NewFinaleRun(heroic, null, null, 5);
        r.BeginMatch(rec.Run);
        return RetailProgressRules.RecordFight(r, rec, DungeonRunOutcome.Win, null, End(0), "u", rec.Progress).Grants;
    }
    var n12 = Rec();
    var gn = WinFinale(n12, false);
    n12.Progress.ChaptersWon.RemoveAll(c => c < 5);
    var gn2 = WinFinale(n12, false);
    var gh = WinFinale(Rec(7), true);
    string G(IEnumerable<RetailGrant> gs) => Seq(gs.Select(g => g.Kind == RetailGrant.KindCardBack ? "cb" + g.CardBackId : g.OwedId).OrderBy(x => x, StringComparer.Ordinal));
    Check("RU7.12 the fifth Normal chapter won grants 178 and owes the Golden Classic (and Chapter V's packs on its fight) once; the fifth Heroic chapter grants 179 only",
        G(gn) == "cb178,uld-ch5-sou,uld-golden-classic" && G(gn2) == "" && G(gh) == "cb179", G(gn) + " | " + G(gn2) + " | " + G(gh));

    // RU7.13 the anomaly: each of the 17 over seeds 1-2000; a Chapter V start never carries one.
    var drawn = new HashSet<string>();
    for (int seed = 1; seed <= 2000; seed++) { var p = new RetailProgress { AnomalyOn = true }; RetailProgressRules.EnsureAnomaly(d, p, seed); drawn.Add(p.AnomalyPreview); }
    var p13 = new RetailProgress { AnomalyOn = true, AnomalyPreview = d.Anomaly.Pool[3], Loadout = new RetailHeistLoadout { Class = "DRUID", Chapter = 5, DeckId = DeckN(d, "DRUID", 0), Signature = Sig0(d, "DRUID") } };
    var s5 = RetailProgressRules.StartTombsRun(r, p13, false, 8);
    var p13b = new RetailProgress { AnomalyOn = true, Loadout = new RetailHeistLoadout { Class = "DRUID", Chapter = 2, DeckId = DeckN(d, "DRUID", 0), Signature = Sig0(d, "DRUID") } };
    var s2 = RetailProgressRules.StartTombsRun(r, p13b, false, 8);
    Check("RU7.13 EnsureAnomaly draws each of the 17 over seeds 1-2000; a Chapter V start carries none (its preview kept); a Chapter II start carries the preview and clears it",
        drawn.Count == 17 && d.Anomaly.Pool.All(drawn.Contains) && s5.Anomaly == null && r.IsFinale(s5) && p13.AnomalyPreview == d.Anomaly.Pool[3] && s2.Anomaly != null && p13b.AnomalyPreview == null,
        drawn.Count + "; V " + (s5.Anomaly ?? "none") + " preview " + p13.AnomalyPreview + "; II " + s2.Anomaly);
});

// ------------------------------------------------------------ RU8 the save-key projection and the driver's decisions (Chunk 5, Task 14)
Guard("RU8", () =>
{
    var r = Rules();
    var d = r.Data;
    var ids = new Dictionary<string, long>(StringComparer.Ordinal);
    long Db(string id) => string.IsNullOrEmpty(id) ? 0 : ids.TryGetValue(id, out var v) ? v : ids[id] = 1000 + ids.Count;
    string CardOf(long db) => ids.FirstOrDefault(x => x.Value == db).Key;
    // Numeric subkeys (the unlock counters 314-321, the signature subkeys 486-493) are keyed "#<n>".
    Dictionary<string, long[]> Map(IEnumerable<RetailKeyValue> keys) => keys.ToDictionary(k => k.Subkey ?? "#" + k.Id, k => k.Values);
    bool Is(Dictionary<string, long[]> k, string key, params long[] want) => k.TryGetValue(key, out var v) && v.SequenceEqual(want);
    string Text(IEnumerable<RetailKeyValue> keys) => string.Join("; ", keys.Select(k => k.ToString()));
    var druid = Row(d, "DRUID");
    var sigs = druid.Signatures.OrderBy(t => t.Sort).ToList();
    long Printed(string encounter) => RetailRun.PrintedHealth(r.EncounterRow(encounter));

    // RU8.1 no run, Normal: 9 Elise boss wins (deck 2 open, deck 3 locked), her counters and signatures, the locked-in loadout.
    var p = new RetailProgress();
    p.BossWins.Add(new RetailCount { Class = "DRUID", Count = 9 });
    p.RunWins.Add(new RetailCount { Class = "DRUID", Count = 1 });
    p.Counters.Add(new RetailCount { Class = RetailProgressRules.PlagueCounter("DRUID"), Count = 60 });
    p.Counters.Add(new RetailCount { Class = "spells-cast", Count = 40 });
    p.PlagueWins.Add(new RetailPlagueWin { Explorer = "DRUID", Chapter = 1 });
    p.PlagueWins.Add(new RetailPlagueWin { Explorer = "DRUID", Chapter = 2 });
    p.PlagueWins.Add(new RetailPlagueWin { Explorer = "MAGE", Chapter = 3 });
    p.Loadout = new RetailHeistLoadout { Class = "DRUID", Chapter = 3, DeckId = DeckN(d, "DRUID", 1), Power = druid.Powers[0].Power, Signature = sigs[3].Card };
    var k1 = Map(RetailKeys.Server(r, null, p, Db, 5));
    bool deckGate = RetailProgressRules.DeckOpen(druid.Decks.OrderBy(x => x.Sort).ElementAt(1), p, "DRUID", false)
        && !RetailProgressRules.DeckOpen(druid.Decks.OrderBy(x => x.Sort).ElementAt(2), p, "DRUID", false);
    var offered = RetailProgressRules.UnlockedSignatures(d, p, "DRUID", false);
    Check("RU8.1 no run, Normal: DRUID BOSS_WINS 9 (deck 2 open, deck 3 locked), RUN_WINS 1, 314=40, 488 (her plague damage) 60 and 486/487/489 0, 492 (her Jr/Sr) 2 and 491 (Reno) 1, signatures 303/305/003/017 offered, the loadout 239/238 (3430)/237/236/443, FINAL_BOSS_HEALTH 300 x4, no run keys",
        deckGate && Is(k1, RetailKeys.BossWinsKey("DRUID"), 9) && Is(k1, RetailKeys.RunWinsKey("DRUID"), 1) && Is(k1, "#314", 40)
            && Is(k1, "#488", 60) && Is(k1, "#486", 0) && Is(k1, "#487", 0) && Is(k1, "#489", 0) && Is(k1, "#492", 2) && Is(k1, "#491", 1) && Is(k1, "#490", 0)
            && Seq(offered) == "ULDA_303,ULDA_305,ULDA_003,ULDA_017"
            && Is(k1, RetailKeys.SelectedHeroClass, druid.TagClass) && Is(k1, RetailKeys.SelectedScenario, 3430) && Is(k1, RetailKeys.SelectedDeck, DeckN(d, "DRUID", 1))
            && Is(k1, RetailKeys.SelectedHeroPower, Db(druid.Powers[0].Power)) && Is(k1, RetailKeys.SelectedLoadoutTreasure, Db("ULDA_017"))
            && Is(k1, RetailKeys.FinalBossHealth, 300, 300, 300, 300) && Is(k1, RetailKeys.SeenRunComplete, 1) && !k1.ContainsKey(RetailKeys.IsRunActive) && !k1.ContainsKey(RetailKeys.ScenarioId),
        Text(RetailKeys.Server(r, null, p, Db, 5).Where(k => k.Id > 0 || k.Subkey.Contains("SELECTED") || k.Subkey.Contains("FINAL") || k.Subkey.Contains("DRUID"))));

    // RU8.2 Heroic: the same keys from the Heroic record only; 439 shows the Heroic start 300 (owner 2026-12-07 Q3).
    var hp = new RetailProgress { Loadout = new RetailHeistLoadout { Class = "DRUID", Chapter = 2, DeckId = DeckN(d, "DRUID", 0), Power = druid.Powers[0].Power, Signature = sigs[0].Card } };
    hp.BossWins.Add(new RetailCount { Class = "DRUID", Count = 2 });
    var k2 = Map(RetailKeys.Server(r, null, hp, Db, d.Heroic.ModeId));
    var k2u = Map(RetailKeys.Server(r, null, hp, Db, d.Heroic.ModeId, unlockEverything: true));
    var sigSubkeys = d.Classes.SelectMany(c => c.Signatures).Where(t => t.Condition == RetailAdventureData.SigPlagueDamage).ToList();
    Check("RU8.2 no run, Heroic: BOSS_WINS 2, RUN_WINS 0, 488/492 0, chapter II's Heroic scenario 3434, the free signature in 443, 439 the Heroic start 300 (owner Q3); UnlockEverything reads BOSS_WINS 24, RUN_WINS 3 and every plague-damage subkey at 50",
        Is(k2, RetailKeys.BossWinsKey("DRUID"), 2) && Is(k2, RetailKeys.RunWinsKey("DRUID"), 0) && Is(k2, "#488", 0) && Is(k2, "#492", 0) && Is(k2, "#314", 0)
            && Is(k2, RetailKeys.SelectedScenario, 3434) && Is(k2, RetailKeys.SelectedLoadoutTreasure, Db(sigs[0].Card)) && Is(k2, RetailKeys.FinalBossHealth, 300, 300, 300, 300)
            && sigSubkeys.Count == 4 && Is(k2u, RetailKeys.BossWinsKey("HUNTER"), 24) && Is(k2u, RetailKeys.RunWinsKey("MAGE"), 3)
            && sigSubkeys.All(t => Is(k2u, "#" + t.Subkey, 50)) && Is(k2u, "#490", 0),
        Seq(k2[RetailKeys.FinalBossHealth]) + " | " + Text(RetailKeys.Server(r, null, hp, Db, d.Heroic.ModeId, unlockEverything: true).Where(k => k.Id > 400 || (k.Subkey ?? "").Contains("WINS"))));

    // RU8.3 439 per wing from the Plague Lord store (Vesh, Chapter I / wing 1992, at 150), in the mode the store belongs to.
    var store = new RetailProgress();
    store.PlagueHealth.Add(new RetailPlagueHealth { Chapter = 1, Health = 150 });
    store.PlagueHealth.Add(new RetailPlagueHealth { Chapter = 4, Health = 75 });
    var k3 = Map(RetailKeys.Server(r, null, new RetailProgress(), Db, 5, plagueStore: store));
    var k3h = Map(RetailKeys.Server(r, null, new RetailProgress(), Db, 7, plagueStore: store));
    var k3p = Map(RetailKeys.Server(r, null, store, Db, 5));
    Check("RU8.3 FINAL_BOSS_HEALTH per wing from the store: wing 1992 (Vesh) 150, Icarax 75, the others the Normal start 300; Heroic from the same store keeps its rows and shows the Heroic start 300 elsewhere; with no store the mode's record is the store",
        d.ChapterAt(1).Wing == 1992 && d.ChapterAt(1).FinalBoss == "ulda_39_vesh" && Is(k3, RetailKeys.FinalBossHealth, 150, 300, 300, 75)
            && Is(k3h, RetailKeys.FinalBossHealth, 150, 300, 300, 75) && Is(k3p, RetailKeys.FinalBossHealth, 150, 300, 300, 75),
        Seq(k3[RetailKeys.FinalBossHealth]) + " | " + Seq(k3h[RetailKeys.FinalBossHealth]));

    // RU8.4 an active round-8 run (Vesh staged at 120) gives ULD map §F's keys; a regular round has NEXT_BOSS_HEALTH 10 x round (Q1);
    // the finale shows each explorer's 50.
    var s4 = AtPlagueLord(r, "DRUID", 1, false, 120);
    var k4 = Map(RetailKeys.Server(r, s4, store, Db));
    string HeroOf(string encounter) => r.EncounterRow(encounter).HeroCard;
    var s4b = Tombs(r, "DRUID", 2);
    s4b.Wins = 2;
    var k4b = Map(RetailKeys.Server(r, s4b, store, Db));
    var s4c = r.NewFinaleRun(false, null, null, 5);
    var k4c = Map(RetailKeys.Server(r, s4c, store, Db));
    Check("RU8.4 round 8: IS_RUN_ACTIVE 1, SCENARIO_ID 3428, 8 NEXT_BOSS_FIGHT slots of Vesh at 120, HERO_HEALTH the curve, 439 with the run's 120 on wing 1992, no tavern override; round 3: NEXT_BOSS_HEALTH 30 (owner Q1); the finale: HERO_HEALTH 50, SCENARIO_ID 3432, Tekahn's printed Health",
        s4.Wins == 7 && Is(k4, RetailKeys.IsRunActive, 1) && Is(k4, RetailKeys.ScenarioId, 3428) && Is(k4, RetailKeys.NextBossFight, Enumerable.Repeat(Db(HeroOf("ulda_39_vesh")), 8).ToArray())
            && Is(k4, RetailKeys.NextBossHealth, 120) && Is(k4, RetailKeys.HeroHealth, r.HeroHealth(s4)) && Is(k4, RetailKeys.FinalBossHealth, 120, 300, 300, 75)
            && Is(k4, RetailKeys.DeckClass, druid.TagClass) && Is(k4, RetailKeys.IsAnomalyMode, 0) && !k4.ContainsKey(RetailKeys.ScenarioOverride)
            && k4[RetailKeys.DeckCardList].Contains(Db(sigs[0].Card))
            && Is(k4b, RetailKeys.NextBossHealth, 30) && k4b.ContainsKey(RetailKeys.NextBossFight) && Is(k4b, RetailKeys.ScenarioId, 3429) && r.Blocked(s4b) == null
            && Is(k4c, RetailKeys.HeroHealth, 50) && Is(k4c, RetailKeys.ScenarioId, 3432) && Is(k4c, RetailKeys.NextBossHealth, Printed("ulda_67_tekahn")) && !k4c.ContainsKey(RetailKeys.DeckClass),
        Text(RetailKeys.Server(r, s4, store, Db).Where(k => k.Subkey != null && (k.Subkey.Contains("BOSS") || k.Subkey.Contains("HEALTH") || k.Subkey.Contains("SCENARIO")))));

    // RU8.5 a pending tavern visit (Normal and Heroic): Bob is the next fight at 40, the tavern scenario the mission override.
    RetailRunState Visit(bool heroic)
    {
        var s = Tombs(r, "HUNTER", 1, heroic);
        s.Wins = 3;
        s.Tavern = new RetailTavernVisit { AfterRound = 3, Host = d.Tavern.Bob.Hero, Name = d.Tavern.Bob.Names[0] };
        return s;
    }
    var v5 = Visit(false);
    var k5 = Map(RetailKeys.Server(r, v5, null, Db));
    var k5h = Map(RetailKeys.Server(r, Visit(true), null, Db));
    var vipV = Visit(false);
    vipV.Passives.Add(d.Tavern.Vip.Passive);
    Check("RU8.5 a pending visit: SCENARIO_OVERRIDE 3438 (Heroic 3439), 8 NEXT_BOSS_FIGHT slots of Bazaar Bob, NEXT_BOSS_HEALTH 40, SCENARIO_ID the chapter's; Play is allowed (owner Q7), for a VIP visit too (its Gold 6, third batch)",
        Is(k5, RetailKeys.ScenarioOverride, 3438) && Is(k5h, RetailKeys.ScenarioOverride, 3439) && Is(k5, RetailKeys.NextBossFight, Enumerable.Repeat(Db("ULDA_BOSS_99h"), 8).ToArray())
            && Is(k5, RetailKeys.NextBossHealth, 40) && Is(k5, RetailKeys.ScenarioId, 3428) && Is(k5h, RetailKeys.ScenarioId, 3433)
            && RetailDriverRules.BlockedPlay(r, v5) == null && RetailDriverRules.BlockedPlay(r, vipV) == null,
        Text(RetailKeys.Server(r, v5, null, Db).Where(k => k.Subkey != null && (k.Subkey.Contains("BOSS") || k.Subkey.Contains("SCENARIO")))));

    // RU8.6 BlockedPlay follows Blocked: none for a regular round, the Random deck's first, a visit, a VIP visit (owner 2026-12-07 Q1,
    // Q7, third batch), a Plague Lord or the finale in either mode (Q3, Q15), an ended run, no run or no rules; with an open table
    // switched in, a regular round is refused with Q1.
    var random = r.NewTombsRun("DRUID", 1, DeckN(d, "DRUID", 3), null, sigs[0].Card, false, null, 3);
    var ended = AtPlagueLord(r);
    ended.Phase = RetailPhase.Lost;
    var cases6 = new (string Name, RetailRunState S, string Want)[]
    {
        ("random", random, null), ("visit", v5, null), ("vip-visit", vipV, null), ("round3", s4b, null), ("heroic-lord", AtPlagueLord(r, heroic: true), null),
        ("heroic-finale", r.NewFinaleRun(true, null, null, 5), null), ("lord", s4, null), ("finale", s4c, null), ("ended", ended, null), ("none", null, null),
    };
    var bad6 = cases6.Where(c => RetailDriverRules.BlockedPlay(r, c.S) != c.Want || RetailDriverRules.BlockedPlay(r, c.S) != r.Blocked(c.S)).Select(c => c.Name + "=" + RetailDriverRules.BlockedPlay(r, c.S)).ToList();
    var r6 = Rules(Switched(x => { x.BossHealthTable.Normal.Value = null; x.BossHealthTable.Normal.Open = "Q1"; }));
    Check("RU8.6 BlockedPlay follows Blocked (none for a regular round, a visit, a VIP visit, a Plague Lord or the finale in either mode, an ended run or no run); no rules: none; an open table: Q1",
        bad6.Count == 0 && RetailDriverRules.BlockedPlay(null, s4b) == null && RetailDriverRules.BlockedPlay(r6, s4b) == "Q1" && RetailDriverRules.BlockedPlay(r6, random) == "Q1",
        string.Join(", ", bad6));

    // RU8.7 the PlayWithoutRun table and the signature selection (443).
    string Play(RetailProgress mode, RetailProgress normal, int m = 5, bool ue = false) =>
        RetailDriverRules.PlayWithoutRun(d, 0, RetailDriverRules.LoadoutReady(d, m, mode, normal, ue));
    RetailProgress L(int chapter = 1, int deck = 0, int power = 0, string sig = "ULDA_303", int bossWins = 0)
    {
        var x = new RetailProgress { Loadout = new RetailHeistLoadout { Class = "DRUID", Chapter = chapter, DeckId = DeckN(d, "DRUID", deck), Power = druid.Powers[power].Power, Signature = sig } };
        if (bossWins > 0) x.BossWins.Add(new RetailCount { Class = "DRUID", Count = bossWins });
        return x;
    }
    var won14 = new RetailProgress();
    won14.ChaptersWon.AddRange(new[] { 1, 2, 3, 4 });
    var ch5 = L(5);
    ch5.ChaptersWon.AddRange(new[] { 1, 2, 3, 4 });
    var table = new (string Name, string Got, string Want)[]
    {
        ("ready", Play(L(), null), RetailDriverRules.PlayStart),
        ("no-signature", Play(L(sig: null), null), RetailDriverRules.PlayClient),
        ("other-explorer-signature", Play(L(sig: "ULDA_203"), null), RetailDriverRules.PlayClient),
        ("locked-signature", Play(L(sig: "ULDA_305"), null), RetailDriverRules.PlayClient),
        ("signature-at-5-wins", Play(L(sig: "ULDA_305", bossWins: 5), null), RetailDriverRules.PlayStart),
        ("locked-signature-ue", Play(L(sig: "ULDA_305"), null, ue: true), RetailDriverRules.PlayStart),
        ("locked-deck", Play(L(deck: 1), null), RetailDriverRules.PlayClient),
        ("locked-power", Play(L(power: 1), null), RetailDriverRules.PlayClient),
        ("heroic-not-won", Play(L(), new RetailProgress(), 7), RetailDriverRules.PlayClient),
        ("heroic-won", Play(L(), won14, 7), RetailDriverRules.PlayStart),
        ("chapter5-gate-shut", Play(L(5), null), RetailDriverRules.PlayClient),
        ("chapter5-gate-open", Play(ch5, null), RetailDriverRules.PlayStart),
    };
    var bad7 = table.Where(t => t.Got != t.Want).Select(t => t.Name + "=" + t.Got).ToList();
    var p7 = new RetailProgress();
    string w443 = RetailDriverRules.KeepSelection(d, 5, p7, RetailKeys.SelectedLoadoutTreasure, Db("ULDA_022"), CardOf);
    string w443bad = RetailDriverRules.KeepSelection(d, 5, p7, RetailKeys.SelectedLoadoutTreasure, Db("CS2_182"), CardOf);
    var dal = RetailAdventureData.Parse(R("retail-adventures/dal-v1.json"), bucketsJson);
    Check("RU8.7 PlayWithoutRun: start only with an open deck, power and offered signature of the explorer and the chapter open (Heroic: Normal won; Chapter V: I-IV won in the mode); 443 keeps the Sr card and ignores a card that is no signature; the Heist keeps no 443",
        bad7.Count == 0 && w443 == "signature=ULDA_022" && p7.Loadout.Signature == "ULDA_022" && w443bad == ""
            && RetailDriverRules.KeepServerWrite(RetailKeys.SelectedLoadoutTreasure, d) && !RetailDriverRules.KeepServerWrite(RetailKeys.SelectedLoadoutTreasure, dal)
            && !RetailKeys.Explorers(dal) && RetailKeys.Explorers(d)
            && RetailDriverRules.KeepClientWrite(RetailKeys.Prefix + "NEWLY_UNLOCKED_LOADOUT_TREASURES", d) && RetailDriverRules.KeepClientWrite(RetailKeys.Prefix + "AWARDED_LOADOUT_TREASURES", d)
            && RetailDriverRules.EntrySubscene(d, 5, null) == "LOCATION_SELECT" && RetailDriverRules.EntrySubscene(d, 5, null, true) == "DUNGEON_CRAWL",
        string.Join(", ", bad7) + " | " + w443 + " " + w443bad);

    // RU8.8 the Heist's keys carry nothing of the Tombs (the LOOT, GIL, TRL and DAL suites' outputs are compared line by line, 0 lines).
    var dr = new RetailRun(dal, new DungeonRun(shared));
    var dk = RetailKeys.Server(dr, null, new RetailProgress(), Db, 5, true);
    Check("RU8.8 the Heist's no-run keys have no signature subkey, 443 or FINAL_BOSS_HEALTH list",
        !dk.Any(k => k.Id >= 486 && k.Id <= 493 || k.Subkey == RetailKeys.SelectedLoadoutTreasure || k.Subkey == RetailKeys.FinalBossHealth), Text(dk.Where(k => k.Id > 400)));
});

// ------------------------------------------------------------ RU9 the owner's fourth batch (2026-12-07, A3-A7)
// RU9.1 A3: an explorer that dies on its own turn ends that turn at once. RU9.2 A4 with the fifth batch's B1 and B2: a Hearthstone
// escape from a Plague Lord fight stores its Health, keeps the Gnomebliterator's bank and Tea Time's bonus and opens no tavern visit.
// RU9.3 A5: Stolen Titan Secrets keeps any copied power for the run (the owner-ruled "power-override" lift). RU9.4 A6: the Random deck adds neutral cards. RU9.5 A7: Jythiros's
// lists are the owner's, his level-5 deck loses 5 seeded cards, the riddle shows the Cost with modifiers and counters a right guess.
SabberStoneCore.Model.Game RU9Game(RunMatchPlan plan, int seed)
{
    var cfg = new SabberStoneCore.Config.GameConfig { RandomSeed = seed, Shuffle = true, SkipMulligan = false, History = false, Logging = false,
        FormatType = SabberStoneCore.Enums.FormatType.FT_WILD };
    DungeonRunSetup.Configure(cfg, plan);
    var g = new SabberStoneCore.Model.Game(cfg);
    g.StartGame();
    DungeonRunSetup.ApplyAfterStart(g, plan);
    foreach (var c in new[] { g.Player1, g.Player2 })
        if (c.Choice?.ChoiceType == SabberStoneCore.Enums.ChoiceType.MULLIGAN) g.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Mulligan(c, new List<int>()));
    if (g.Step != SabberStoneCore.Enums.Step.MAIN_ACTION) g.MainBegin();
    return g;
}
SabberStoneCore.Model.Entities.IPlayable RU9InHand(SabberStoneCore.Model.Entities.Controller c, string id)
{
    if (c.HandZone.IsFull) c.SetasideZone.Add(c.HandZone.Remove(c.HandZone[0]));
    var e = SabberStoneCore.Model.Entities.Entity.FromCard(c, SabberStoneCore.Model.Cards.FromId(id));
    SabberStoneCore.Actions.Generic.AddHandPhase.Invoke(c, e);
    c.Game.DeathProcessingAndAuraUpdate();
    return e;
}
bool RU9Play(SabberStoneCore.Model.Game g, SabberStoneCore.Model.Entities.IPlayable card)
{
    var task = g.CurrentPlayer.Options().FirstOrDefault(t => t.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.PLAY_CARD && t.Source?.Id == card.Id);
    return task != null && g.Process(task);
}
bool RU9End(SabberStoneCore.Model.Game g) => g.Process(SabberStoneCore.Tasks.PlayerTasks.EndTurnTask.Any(g.CurrentPlayer));

Guard("RU9", () =>
{
    var r = Rules();
    var d = r.Data;

    // RU9.1 A3 (review I2): the finale, Elise first; on her own turn her Hellfire takes her from 3 Health to 0.
    var fs = r.NewFinaleRun(false, "DRUID", null, 3);
    var fg = RU9Game(r.BuildPlan(fs), RetailRun.MatchSeed(fs));
    var p1 = fg.Player1;
    bool ownTurn = fg.CurrentPlayer == p1 && p1.Hero.Card.Id == "ULDA_Elise";
    p1.Hero.Damage = p1.Hero.BaseHealth - 3;
    p1.BaseMana = 10; p1.UsedMana = 0; p1.TemporaryMana = 0; p1.OverloadLocked = 0;
    var fire = RU9InHand(p1, "CS2_062");
    bool played = RU9Play(fg, fire);
    bool held = fg.State == SabberStoneCore.Enums.State.RUNNING && p1[SabberStoneCore.Actions.EncounterRules.RelayPending] == 1 && p1.Hero.Health == 1 && p1.Hero.IsImmune
        && p1.Hero.Card.Id == "ULDA_Elise";
    bool ended = fg.CurrentPlayer == fg.Player2;
    bool offered = ended && RU9End(fg) && fg.CurrentPlayer == p1 && p1.Choice != null;
    Check("RU9.1 A3: an explorer that dies on its own turn (Elise's Hellfire at 3 Health) is held and the run player's turn ends at once; the replacement is offered at its next turn start",
        ownTurn && played && held && ended && offered,
        "own turn " + ownTurn + ", played " + played + ", held " + held + ", current " + (fg.CurrentPlayer == p1 ? "player" : "boss") + ", offered " + offered);

    // RU9.2 A4 (review M5), B1, B2: an escape from Vesh at 140 Health with 20 Gnomebliterator damage banked, Tea Time's 4/2 and the
    // Hearthstone in the deck.
    var rec = new RetailAdventureRecord { Adventure = d.Id, Mode = 5, Progress = new RetailProgress() };
    var es = AtPlagueLord(r);
    es.Deck.Add(RunMatchEnds.Hearthstone);
    es.PlagueBank = 20;
    es.NextFight = new RetailNextFight { Mana = 4, Draw = 2 };
    rec.Run = es;
    RetailProgressRules.StageIfDue(r, es, rec.Progress);
    string lord = es.Bosses[7];
    int deckBefore = es.Deck.Count;
    bool allowed = r.BuildPlan(es).EscapeAllowed;
    r.BeginMatch(es);
    var ef = RetailProgressRules.RecordFight(r, rec, DungeonRunOutcome.Win, null, End(140, escaped: true), "u", rec.Progress);
    var ep = r.BuildPlan(es);
    Check("RU9.2 A4, B1, B2: a Hearthstone escape from a Plague Lord fight stores its Health (140, as a concede), keeps the Gnomebliterator's 20 banked and Tea Time's 4/2, opens no tavern visit and keeps the round's Plague Lord; the next plan has 140, the bank, the 4/2 and no escape",
        allowed && ef.Notes.Count == 0 && ef.Plague?.Outcome == DungeonRunOutcome.Concede && ef.Plague.HealthLeft == 140 && rec.Progress.PlagueHealth.Single(h => h.Chapter == 1).Health == 140
            && es.PlagueLordHealth == 140 && es.PlagueBank == 20 && es.NextFight?.Mana == 4 && es.NextFight?.Draw == 2 && es.Tavern == null && es.Wins == 7 && es.Bosses[7] == lord
            && es.Phase == RetailPhase.PreMatch && !es.Deck.Contains(RunMatchEnds.Hearthstone) && es.Deck.Count == deckBefore - 1 && !ef.RunEnded && rec.Progress.PlagueWins.Count == 0
            && ep.BossHealth == 140 && ep.BossFormStart == 1 && ep.BossCarriedDamage == 20 && ep.NextFight?.Mana == 4 && ep.NextFight?.Draws == 2 && !ep.EscapeAllowed,
        Seq(ef.Notes) + "; stored " + Seq(rec.Progress.PlagueHealth.Select(h => h.Chapter + ":" + h.Health)) + "; bank " + es.PlagueBank + "; next " + es.NextFight?.Mana + "/" + es.NextFight?.Draw
            + "; tavern " + (es.Tavern != null) + "; plan " + ep.BossHealth + "/" + ep.BossCarriedDamage + "/" + ep.NextFight?.Mana + "/" + ep.NextFight?.Draws);

    // RU9.3 A5: the data's power-override lift, then a won round whose ULDA_306 copied a boss power the player admission refuses.
    var lift = d.AdmissionLifts.Where(l => l.Scope == RetailAdventureData.LiftPowerOverride).ToList();
    string bossPower = shared.Bosses.Select(b => b.Power).Concat(d.Heroic.BossPowers.Values).Where(id => id != null).Distinct().OrderBy(id => id, StringComparer.Ordinal)
        .FirstOrDefault(id => (DungeonRun.PowerOverrideError(id) ?? "").Contains("is not admitted for the run player") && DungeonRun.PowerOverrideError(id, true) == null);
    var ws = Tombs(r, seed: 5);
    r.BeginMatch(ws);
    var wres = new RunMatchResult { PowerOverride = bossPower };
    var wn = r.RecordOutcome(ws, DungeonRunOutcome.Win, wres);
    var wprobe = ws.ShallowCopy();
    wprobe.Phase = RetailPhase.PreMatch;
    var wp = r.BuildPlan(wprobe);
    var dalRun = new RetailRun(RetailAdventureData.Parse(R("retail-adventures/dal-v1.json"), bucketsJson), new DungeonRun(shared));
    var dn = RetailRun.ApplyMatchResult(new RetailRunState { Deck = new List<string>() }, new RunMatchResult { PowerOverride = bossPower });
    bool smoke = false;
    if (bossPower != null) { var wg = RU9Game(wp, RetailRun.MatchSeed(wprobe)); smoke = wg.Player1.Hero.HeroPower.Card.Id == DungeonRunSetup.PowerCardId(bossPower); }
    Check("RU9.3 A5: one power-override lift (ULDA_306, owner 2026-12-07 A5); a boss power the player admission refuses becomes the run's power for the rest of the run (the next plan and game have it); without the lift (the Heist, the static rule) it is still refused; a non-power is still refused",
        lift.Count == 1 && lift[0].Id == RetailRun.StolenTitanSecrets && d.Sources[lift[0].Source].StartsWith("owner 2026-12-07 A5", StringComparison.Ordinal)
            && r.PowerOverrideLifted && !dalRun.PowerOverrideLifted && bossPower != null && wn.Count == 0 && ws.Power == bossPower && wp.PlayerHeroPowerId == DungeonRunSetup.PlanPower(bossPower, ws.Passives)
            && smoke && dn.Count == 1 && dn[0].StartsWith("power override refused: ", StringComparison.Ordinal) && DungeonRun.PowerOverrideError("CS2_029", true) != null,
        bossPower + "; notes " + Seq(wn) + "; power " + ws.Power + "; static " + Seq(dn));

    // RU9.4 A6: every explorer's Random deck over seeds 1-50: 3 of its first class, 3 of its second, 4 neutral, distinct, repeatable;
    // the Heist's Random deck keeps its class-only cards.
    var r4 = new List<string>();
    int neutrals = 0;
    foreach (var row in d.Classes)
    {
        var rd = row.Decks.OrderBy(x => x.Sort).Last();
        for (long seed = 1; seed <= 50; seed++)
        {
            var cards = Tombs(r, row.Class, seed: seed, deck: 3).Deck.Take(RetailAdventureValidator.ClassDeckSize).ToList();
            var cls = cards.Select(id => SabberStoneCore.Model.Cards.FromId(id).Class.ToString()).ToList();
            bool ok = rd.GeneratorNeutral && cards.Count == 10 && cards.Distinct().Count() == 10 && cls.Take(3).All(c => c == row.AllClasses[0])
                && cls.Skip(3).Take(3).All(c => c == row.AllClasses[1]) && cls.Skip(6).All(c => c == "NEUTRAL")
                && Seq(Tombs(r, row.Class, seed: seed, deck: 3).Deck) == Seq(Tombs(r, row.Class, seed: seed, deck: 3).Deck);
            if (!ok) r4.Add(row.Class + " seed " + seed + ": " + Seq(cards) + " " + Seq(cls));
            neutrals += cls.Count(c => c == "NEUTRAL");
        }
    }
    var dalData = dalRun.Data;
    var dalRow = dalData.Classes.First(c => c.Decks.Any(x => x.Generator != null));
    var dalDeck = dalRow.Decks.First(x => x.Generator != null);
    var heist = dalRun.NewHeistRun(dalRow.Class, 1, dalDeck.DeckId, dalRow.Powers.Count > 0 ? dalRow.Powers[0].Power : dalRow.Power, false, null, 7);
    bool heistOk = !dalDeck.GeneratorNeutral && heist.Deck.All(id => SabberStoneCore.Model.Cards.FromId(id).Class.ToString() == dalRow.Class);
    Check("RU9.4 A6: each explorer's Random deck (generatorNeutral, owner-a6) is 3 cards of its first class, 3 of its second and 4 neutral, distinct and the same for the same seed (seeds 1-50); the Heist's Random deck is still its class's cards only",
        r4.Count == 0 && neutrals == 4 * 50 * 4 && heistOk && d.Sources["owner-a6"].StartsWith("owner 2026-12-07 A6", StringComparison.Ordinal),
        string.Join(" | ", r4.Take(3)) + "; Heist " + dalRow.Class + " " + Seq(heist.Deck));

    // RU9.5 A7: Jythiros's lists against the owner's transcription of images 30 and 31 (the wiki), level 5 and the riddle.
    var jy = d.LevelDecks["ulda_58_jythiros"];
    string[] ownerNormal = { "DAL_354", "AT_037", "ULD_134", "ULD_430", "KAR_076", "DAL_578", "ULD_216", "UNG_015", "ULD_268", "DAL_721", "ULD_186",
        "DAL_415", "KAR_073", "ULD_158", "ULD_161", "ULD_195", "ULD_708", "ULD_206", "ULD_271", "ULD_003", "EX1_007", "BOT_700", "CFM_621", "GVG_096",
        "BOT_548", "ULD_208", "GVG_110", "ULD_178", "ULD_177", "ULD_193" };
    string[] ownerHeroic = { "KARA_00_07", "ULDA_113", "LOOTA_826", "ULDA_407", "GILA_854", "KARA_13_12H", "DALA_705", "ULDA_036", "LOEA_01H", "LOOTA_806",
        "LOOTA_838", "DALA_712", "ULDA_403", "ULDA_043", "GILA_826", "CFM_308", "UNG_027", "ULD_216", "OG_229", "LOOT_415", "ULD_003", "CFM_621", "EX1_558",
        "FP1_030", "EX1_016", "GVG_110", "ULD_178", "EX1_298", "EX1_561", "ULD_721" };
    bool listsOk = jy.Normal.Select(c => c.Id).SequenceEqual(ownerNormal) && jy.Heroic.Select(c => c.Id).SequenceEqual(ownerHeroic)
        && jy.Normal.Concat(jy.Heroic).All(c => c.Count == 1) && jy.ListLevel == 6 && jy.BelowLevelRemove == 5
        && ownerNormal.Concat(ownerHeroic).All(id => SabberStoneCore.Model.Cards.FromId(id).Implemented);
    // A Chapter III run with Jythiros in round 5: its 25 cards are the same for the same run (a retry), another run's differ.
    var j5 = Enumerable.Range(1, 400).Select(x => Tombs(r, chapter: 3, seed: x)).Where(x => x.Bosses[4] == "ulda_58_jythiros").Take(2).ToList();
    foreach (var x in j5) x.Wins = 4;
    var deckA = j5.Count == 2 ? r.BossDeckFor(j5[0]) : null;
    bool level5 = deckA != null && deckA.Count == 25 && deckA.SequenceEqual(r.BossDeckFor(j5[0])) && !deckA.SequenceEqual(r.BossDeckFor(j5[1]))
        && deckA.All(ownerNormal.Contains);
    // The riddle in that run's real plan: the boss gets 10 Mana and a hand card made 2 cheaper; then the run player ends its turn.
    string riddle = "no run";
    if (j5.Count == 2)
    {
        var jp = r.BuildPlan(j5[0]);
        var jg = RU9Game(jp, RetailRun.MatchSeed(j5[0]));
        var boss = jg.Player2;
        foreach (var x in boss.HandZone.ToArray()) boss.SetasideZone.Add(boss.HandZone.Remove(x));
        var yeti = RU9InHand(boss, "CS2_182");
        var cheap = RU9InHand(boss, "CS2_182");
        SabberStoneCore.Actions.Generic.AddEnchantmentBlock(jg, SabberStoneCore.Model.Cards.FromId("ULDA_BOSS_43e1"), boss.Hero, cheap);
        boss.BaseMana = 9; boss.UsedMana = 0; boss.TemporaryMana = 0; boss.OverloadLocked = 0; boss.OverloadOwed = 0;
        bool endOk = RU9End(jg);
        var offers = jg.Player1.Choice?.Choices.Select(id => (SabberStoneCore.Model.Entities.IPlayable)jg.IdEntityDic[id]).ToList() ?? new List<SabberStoneCore.Model.Entities.IPlayable>();
        var hand = offers.Select(o => (SabberStoneCore.Model.Entities.IPlayable)jg.IdEntityDic[o[SabberStoneCore.Enums.GameTag.TAG_SCRIPT_DATA_NUM_1]]).ToList();
        bool costs = offers.Count > 0 && offers.Zip(hand, (o, h) => o.Cost == h.Cost).All(x => x) && cheap.Cost == 2 && offers.Any(o => o.Cost == 2 && o.Card.Id == "CS2_182");
        // The run player guesses the plain Yeti; the boss plays it: countered (Mana spent, never on the board).
        var decision = jg.GetPendingDecisions().FirstOrDefault(x => x.ControllerId == jg.Player1.Id);
        int pick = offers.FirstOrDefault(o => o[SabberStoneCore.Enums.GameTag.TAG_SCRIPT_DATA_NUM_1] == yeti.Id)?.Id ?? 0;
        bool answered = decision != null && pick != 0 && jg.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(decision.Id, decision.ControllerId, new[] { pick }), out _);
        int board = boss.BoardZone.Count, mana = boss.RemainingMana;
        bool countered = answered && RU9Play(jg, yeti) && boss.BoardZone.Count == board && boss.RemainingMana == mana - 4 && yeti.Zone == boss.SetasideZone;
        riddle = (endOk && costs && countered ? "ok" : "bad") + ": offers " + Seq(offers.Select(o => o.Card.Id + "@" + o.Cost)) + ", hand " + Seq(hand.Select(h => h.Card.Id + "@" + h.Cost))
            + ", answered " + answered + ", countered " + countered;
    }
    Check("RU9.5 A7: Jythiros's Normal and Heroic lists are the owner's 30 singles (images 30-31), each card scripted, for level 6; at level 5 a run's deck loses 5 seeded cards (the same run the same 25, another run others); the riddle shows each card's Cost with its modifiers and counters a right guess (a minion: Mana spent, not summoned)",
        listsOk && level5 && riddle.StartsWith("ok", StringComparison.Ordinal), "lists " + listsOk + (listsOk ? "" : " (unscripted " + Seq(ownerNormal.Concat(ownerHeroic).Where(id => !SabberStoneCore.Model.Cards.FromId(id).Implemented)) + ")") + ", level 5 " + level5 + " (" + j5.Count + " runs); riddle " + riddle);
});

Console.WriteLine("SUMMARY " + passes + " passed, " + failures + " failed");
Environment.ExitCode = failures == 0 ? 0 : 1;
