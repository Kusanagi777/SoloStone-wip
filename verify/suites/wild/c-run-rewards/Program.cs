using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// c-run-rewards: the combined Wild run's run-end reward and one-way unlock sharing (spec
// docs/superpowers/specs/2026-12-13-combined-wild-run-design.md D5 and D8), headless.
//   RR1  the reward table (data/dungeon-run/rewards-v1.json): it parses and validates, holds the spec's nine rows, and a broken
//        table is refused
//   RR2  the pure rule (DungeonRunRewardTable.For): every row, the major bonus, clamping, seed-deterministic pack types, an empty
//        pack-type list
//   RR3  a run's reward (DungeonRun.RewardFor, BossesBeaten): the run's own fight record, scaled to the table for an act run;
//        no reward for an unfinished, typed-seed or fightless run; the clear guard (DungeonRun.RewardOwed)
//   RR4  the mapping (data/dungeon-run/retail-unlocks-v1.json): it validates against the retail data and the combined data, and
//        a broken row is refused
//   RR5  RetailUnlocks.Project for every row: synthetic retail progress at the row's threshold opens its key, one step below
//        does not; an empty save, an empty record and the other mode open nothing
//   RR6  the live source (RetailUnlockSource): a missing file and an unreadable file share nothing (logged once) and are never
//        created or changed; the retail file's bytes and write time are unchanged after the combined rules load, evaluate the
//        shared unlocks and finish a run in a temp profile folder; shared keys open content but are never stored or listed as
//        unlocked by the run
// The profile's receipt and the grant (LocalProfile.GrantDungeonRunReward) are tests/progression's DungeonRunProfileChecks.
var shared = Sched9.Load();
string R(string f) => File.ReadAllText(Path.Combine(VerifyPaths.Data, f));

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

var rewardJson = R("dungeon-run/rewards-v1.json");
// The spec's table (D5), bosses beaten 0 to 8 (8 = the run won).
int[] specGold = { 10, 25, 40, 60, 80, 105, 130, 160, 250 }, specDust = { 0, 10, 25, 40, 60, 85, 110, 140, 200 }, specPacks = { 0, 0, 1, 1, 2, 2, 3, 3, 5 };
string[] packTypes = { "LEGACY", "STANDARD", "1810", "1897", "1414" };

Guard("RR1", () =>
{
    var t = DungeonRunRewardTable.Parse(rewardJson);
    var errors = t.Validate();
    Check("RR1.1 rewards-v1.json validates", errors.Count == 0, Seq(errors));
    Check("RR1.2 the spec's nine rows", t.Rows.Count == 9 && t.Rows.Select(r => r.Bosses).SequenceEqual(Enumerable.Range(0, 9))
        && t.Rows.Select(r => r.Gold).SequenceEqual(specGold) && t.Rows.Select(r => r.Dust).SequenceEqual(specDust)
        && t.Rows.Select(r => r.Packs).SequenceEqual(specPacks), Seq(t.Rows.Select(r => r.Gold + "/" + r.Dust + "/" + r.Packs)));
    Check("RR1.3 the major bonus", t.MajorGold == 25 && t.MajorDust == 25, t.MajorGold + "/" + t.MajorDust);

    var broken = new List<(string Name, Action<DungeonRunRewardTable> Break)>
    {
        ("eight rows", x => x.Rows.RemoveAt(8)),
        ("ten rows", x => x.Rows.Add(new DungeonRunRewardRow { Bosses = 9, Gold = 300, Dust = 300, Packs = 5 })),
        ("rows out of order", x => { var r = x.Rows[3]; x.Rows[3] = x.Rows[4]; x.Rows[4] = r; }),
        ("gold decreases", x => x.Rows[5].Gold = 1),
        ("dust decreases", x => x.Rows[7].Dust = 100),
        ("packs decrease", x => x.Rows[8].Packs = 2),
        ("a negative amount", x => x.Rows[0].Dust = -1),
        ("too many packs", x => x.Rows[8].Packs = DungeonRunRewardTable.MaxPacks + 1),
        ("a negative major bonus", x => x.MajorGold = -5),
    };
    var missed = broken.Where(b => { var x = DungeonRunRewardTable.Parse(rewardJson); b.Break(x); return x.Validate().Count == 0; }).Select(b => b.Name).ToList();
    Check("RR1.4 a broken table is refused (" + broken.Count + " cases)", missed.Count == 0, "accepted: " + Seq(missed));
    bool schemaRefused;
    try { DungeonRunRewardTable.Parse(rewardJson.Replace("\"schemaVersion\": 1", "\"schemaVersion\": 2")); schemaRefused = false; }
    catch (InvalidDataException) { schemaRefused = true; }
    Check("RR1.5 another schema version is refused", schemaRefused);
});

Guard("RR2", () =>
{
    var t = DungeonRunRewardTable.Parse(rewardJson);
    var rows = new List<string>();
    for (int b = 0; b <= 8; b++)
    {
        var r = t.For(b, 0, 777, packTypes);
        bool ok = r.Bosses == b && r.Majors == 0 && r.Gold == specGold[b] && r.Dust == specDust[b] && r.Packs.Count == specPacks[b]
            && r.PacksWithoutType == 0 && r.Packs.All(packTypes.Contains);
        if (!ok) rows.Add(b + ": " + r.Gold + "/" + r.Dust + "/" + Seq(r.Packs));
    }
    Check("RR2.1 every row pays its gold, dust and packs", rows.Count == 0, Seq(rows));

    var m = Enumerable.Range(0, 9).Select(b => t.For(b, 3, 777, packTypes)).ToList();
    Check("RR2.2 each major adds 25 gold and 25 dust, never a pack",
        m.Select((r, b) => r.Gold == specGold[b] + 75 && r.Dust == specDust[b] + 75 && r.Packs.Count == specPacks[b] && r.Majors == 3).All(x => x),
        Seq(m.Select(r => r.Gold + "/" + r.Dust)));
    var low = t.For(-3, -2, 1, packTypes); var high = t.For(12, 1, 1, packTypes);
    Check("RR2.3 bosses clamp to 0..8, majors to 0 and up", low.Bosses == 0 && low.Gold == 10 && low.Dust == 0 && low.Majors == 0
        && high.Bosses == 8 && high.Gold == 275 && high.Dust == 225 && high.Packs.Count == 5, low.Gold + "/" + high.Gold);

    // Pack types: one per pack from the seed, among the distinct types in ordinal order (the caller's order and repeats change nothing).
    var draws = Enumerable.Range(1, 40).Select(s => t.For(8, 0, s * 1000003L, packTypes)).ToList();
    var again = Enumerable.Range(1, 40).Select(s => t.For(8, 0, s * 1000003L, packTypes.Reverse().Concat(packTypes).ToArray())).ToList();
    Check("RR2.4 pack types: the same seed draws the same types, whatever the list's order or repeats",
        draws.Zip(again, (a, b) => a.Packs.SequenceEqual(b.Packs)).All(x => x));
    var sorted = packTypes.OrderBy(x => x, StringComparer.Ordinal).ToList();
    var expected = Enumerable.Range(0, 5).Select(k => sorted[StableSeed.Index(StableSeed.Derive(1000003L, DungeonRun.RewardStream, k), sorted.Count)]);
    Check("RR2.5 pack k is the ordinal-sorted type at StableSeed.Index(Derive(seed, RewardStream, k))", draws[0].Packs.SequenceEqual(expected),
        Seq(draws[0].Packs));
    Check("RR2.6 pack types vary with the seed and use every type", draws.Select(d => Seq(d.Packs)).Distinct().Count() > 30
        && packTypes.All(p => draws.Any(d => d.Packs.Contains(p))), draws.Select(d => Seq(d.Packs)).Distinct().Count() + " distinct of 40");
    var single = t.For(8, 0, 5, new[] { "LEGACY" });
    Check("RR2.7 one pack type: every pack is it", single.Packs.Count == 5 && single.Packs.All(p => p == "LEGACY"), Seq(single.Packs));

    var none = t.For(8, 1, 5, new string[0]); var nul = t.For(6, 0, 5, null); var blank = t.For(4, 0, 5, new[] { "", null });
    Check("RR2.8 an empty pack-type list: no packs, the due count kept, gold and dust still pay",
        none.Packs.Count == 0 && none.PacksWithoutType == 5 && none.Gold == 275 && none.Dust == 225
        && nul.Packs.Count == 0 && nul.PacksWithoutType == 3 && nul.Gold == 130 && blank.Packs.Count == 0 && blank.PacksWithoutType == 2,
        none.PacksWithoutType + "/" + nul.PacksWithoutType + "/" + blank.PacksWithoutType);
    var zero = t.For(1, 0, 5, new string[0]);
    Check("RR2.9 a row with no packs owes none", zero.Packs.Count == 0 && zero.PacksWithoutType == 0 && zero.Gold == 25);
});

Guard("RR3", () =>
{
    var t = DungeonRunRewardTable.Parse(rewardJson);
    var run = new DungeonRun(shared);
    var profile = new DungeonRunProfile();
    var warrior = shared.FindClass("WARRIOR");
    DungeonRunState Fresh(string schedule, long seed = 4242, bool typed = false) =>
        run.NewRun(new DungeonRunProfile(), "WARRIOR", warrior.DefaultDeck, warrior.DefaultPower, seed, typed, schedule,
            run.SignatureOffer(profile, warrior, seed).FirstOrDefault());
    DungeonRunMatchSummary M(DungeonRunOutcome o, bool escaped = false) => new DungeonRunMatchSummary { Outcome = o, Escaped = escaped };
    DungeonRunState Ended(string schedule, DungeonRunPhase phase, params DungeonRunMatchSummary[] matches)
    {
        var s = Fresh(schedule);
        s.Phase = phase;
        s.Matches = matches.ToList();
        return s;
    }

    var legacy = Fresh(DungeonRunSchedules.LegacyId);
    var hall = Fresh("acts-v4h"); var tomb = Fresh("acts-v4t");
    Check("RR3.1 fights: a legacy run's 8, an act run's schedule floors (acts-v4h 19 and acts-v4t 16, each with its finale act)",
        run.FightCount(legacy) == 8 && !legacy.IsActRun && hall.IsActRun && run.FightCount(hall) == run.ScheduleFor(hall).FloorCount
        && run.FightCount(hall) == 19 && run.FightCount(tomb) == 16, run.FightCount(legacy) + "/" + run.FightCount(hall) + "/" + run.FightCount(tomb));

    var legacyBeaten = Enumerable.Range(0, 8).Select(w => run.BossesBeaten(Ended(DungeonRunSchedules.LegacyId, DungeonRunPhase.Defeat,
        Enumerable.Repeat(M(DungeonRunOutcome.Win), w).Append(M(DungeonRunOutcome.Loss)).ToArray()))).ToList();
    Check("RR3.2 a lost legacy run counts its wins as they are", legacyBeaten.SequenceEqual(Enumerable.Range(0, 8)), Seq(legacyBeaten));
    foreach (var (schedule, fights) in new[] { ("acts-v4h", 19), ("acts-v4t", 16) })
    {
        var actBeaten = Enumerable.Range(0, fights).Select(w => run.BossesBeaten(Ended(schedule, DungeonRunPhase.Defeat,
            Enumerable.Repeat(M(DungeonRunOutcome.Win), w).Append(M(DungeonRunOutcome.Concede)).ToArray()))).ToList();
        Check("RR3.3 a lost " + schedule + " run scales its wins to the table (wins x 8 / " + fights + ", at most 7)",
            actBeaten.SequenceEqual(Enumerable.Range(0, fights).Select(w => Math.Min(7, w * 8 / fights))), Seq(actBeaten));
    }
    Check("RR3.4 a won run counts 8", run.BossesBeaten(Ended(null, DungeonRunPhase.Victory, M(DungeonRunOutcome.Win))) == 8
        && run.BossesBeaten(Ended(DungeonRunSchedules.LegacyId, DungeonRunPhase.Victory)) == 8);
    var mixed = Ended(DungeonRunSchedules.LegacyId, DungeonRunPhase.Defeat, M(DungeonRunOutcome.Win), M(DungeonRunOutcome.Fault),
        M(DungeonRunOutcome.Win, escaped: true), M(DungeonRunOutcome.Tie), M(DungeonRunOutcome.Win), M(DungeonRunOutcome.TurnLimit));
    mixed.Floor = 7;
    Check("RR3.5 fights won come from the fight record: an escape, a fault, a tie or a turn limit is no win; the floor is not read",
        DungeonRun.FightsWon(mixed) == 2 && run.BossesBeaten(mixed) == 2, DungeonRun.FightsWon(mixed) + "/" + run.BossesBeaten(mixed));

    var lost = Ended(DungeonRunSchedules.LegacyId, DungeonRunPhase.Defeat, M(DungeonRunOutcome.Win), M(DungeonRunOutcome.Win), M(DungeonRunOutcome.Loss));
    lost.MajorsCleared = 1;
    var reward = run.RewardFor(lost, t, packTypes);
    var direct = t.For(2, 1, lost.Seed, packTypes);
    Check("RR3.6 RewardFor = the table at the run's bosses, its majors and its seed", reward != null && reward.Bosses == 2 && reward.Majors == 1
        && reward.Gold == 65 && reward.Dust == 50 && reward.Packs.SequenceEqual(direct.Packs) && reward.Packs.Count == 1,
        reward == null ? "null" : reward.Gold + "/" + reward.Dust + "/" + Seq(reward.Packs));
    var unfinished = Fresh(DungeonRunSchedules.LegacyId);
    unfinished.Matches.Add(M(DungeonRunOutcome.Win));
    var typed = Ended(DungeonRunSchedules.LegacyId, DungeonRunPhase.Victory, M(DungeonRunOutcome.Win));
    typed.TypedSeed = true;
    var fightless = Ended(DungeonRunSchedules.LegacyId, DungeonRunPhase.Defeat);
    var faultOnly = Ended(DungeonRunSchedules.LegacyId, DungeonRunPhase.Defeat, M(DungeonRunOutcome.Fault));
    Check("RR3.7 no reward: an unfinished run, a typed seed, a run with no fight played (abandoned first) or only faults",
        run.RewardFor(unfinished, t, packTypes) == null && run.RewardFor(typed, t, packTypes) == null
        && run.RewardFor(fightless, t, packTypes) == null && run.RewardFor(faultOnly, t, packTypes) == null);
    var abandonedAfterLoss = Ended(DungeonRunSchedules.LegacyId, DungeonRunPhase.Defeat, M(DungeonRunOutcome.Loss));
    var r0 = run.RewardFor(abandonedAfterLoss, t, packTypes);
    Check("RR3.8 a run that played a fight and won none pays row 0", r0 != null && r0.Bosses == 0 && r0.Gold == 10 && r0.Dust == 0 && r0.Packs.Count == 0);
    // The clear guard (DungeonRunRuntime.ClearFinishedRun and NewRun keep a finished run on the save while this holds).
    Check("RR3.9 a finished run that earns a reward is owed it until its receipt exists; a run that earns none never holds the save",
        run.RewardOwed(lost, t, paid: false) && run.RewardOwed(abandonedAfterLoss, t, paid: false) && !run.RewardOwed(lost, t, paid: true)
        && !run.RewardOwed(typed, t, paid: false) && !run.RewardOwed(fightless, t, paid: false) && !run.RewardOwed(faultOnly, t, paid: false));
});

// ---------------------------------------------------------------- the mapping
var adventures = new Dictionary<string, RetailAdventureData>(StringComparer.Ordinal);
foreach (string file in new[] { "loot", "gil", "trl", "dal", "uld" })
{
    var d = RetailAdventureData.Parse(R("retail-adventures/" + file + "-v1.json"), R("dungeon-run/reference/buckets.json"));
    adventures[d.Id] = d;
}
var unlockJson = R("dungeon-run/retail-unlocks-v1.json");
var table = RetailUnlockTable.Parse(unlockJson);

Guard("RR4", () =>
{
    var errors = RetailUnlocks.Validate(table, adventures, shared);
    Check("RR4.1 retail-unlocks-v1.json validates against the five retail adventures and the combined data", errors.Count == 0,
        errors.Count + ": " + Seq(errors.Take(8)));
    var keyed = table.Rows.Where(r => r.Key != null).ToList();
    Check("RR4.2 " + table.Rows.Count + " rows, " + keyed.Count + " keyed over " + keyed.Select(r => r.Key).Distinct().Count() + " keys; every adventure has rows",
        adventures.Keys.All(a => keyed.Any(r => r.Adventure == a)) && keyed.All(r => RetailUnlocks.Keyed.Contains(r.Predicate))
        && table.Rows.Where(r => r.Key == null).All(r => !string.IsNullOrWhiteSpace(r.Reason)));

    RetailUnlockRow Copy(RetailUnlockRow r) => new RetailUnlockRow
    {
        Adventure = r.Adventure, Mode = r.Mode, Predicate = r.Predicate, Class = r.Class, Deck = r.Deck, Power = r.Power,
        Signature = r.Signature, Id = r.Id, Chapter = r.Chapter, Value = r.Value, Key = r.Key, Reason = r.Reason,
    };
    RetailUnlockRow First(string adventure, string predicate, bool key = true) => table.Rows.First(r => r.Adventure == adventure && r.Predicate == predicate && (r.Key != null) == key);
    var broken = new List<(string Name, Func<RetailUnlockTable, RetailUnlockTable> Break)>();
    RetailUnlockTable With(Func<RetailUnlockRow, bool> pick, Action<RetailUnlockRow> change)
    {
        var x = new RetailUnlockTable();
        foreach (var r in table.Rows) { var c = Copy(r); if (pick(r)) change(c); x.Rows.Add(c); }
        return x;
    }
    var loot = First("LOOT", RetailUnlocks.Crown); var dalDeck = First("DALARAN", RetailUnlocks.DeckOpen); var uldSig = First("ULDUM", RetailUnlocks.SignatureOffered);
    var dalPower = First("DALARAN", RetailUnlocks.PowerOpen); var uldUp = First("ULDUM", RetailUnlocks.SignatureUpgraded); var free = First("DALARAN", RetailUnlocks.DeckOpen, false);
    var cases = new List<(string Name, RetailUnlockTable Table)>
    {
        ("a key that is no combined unlock", With(r => r == loot, r => r.Key = "mage_nope")),
        ("a crown key of another class's row", With(r => r == loot, r => r.Key = loot.Class == "MAGE" ? "rogue_win" : "mage_win")),
        ("an unknown adventure", With(r => r == loot, r => r.Adventure = "BRM")),
        ("an unknown predicate", With(r => r == loot, r => r.Predicate = "bossWins")),
        ("a mode the adventure lacks", With(r => r == dalDeck, r => r.Mode = 6)),
        ("a deck the class lacks", With(r => r == dalDeck, r => r.Deck = 999999)),
        ("a deck key of another row", With(r => r == dalDeck, r => r.Key = "mage_floor3")),
        ("a free deck given a key", With(r => r == free, r => r.Key = dalDeck.Key)),
        ("a power key that is not the power's unlock", With(r => r == dalPower, r => r.Key = dalDeck.Key)),
        ("a signature key that is not the treasure's unlock", With(r => r == uldSig, r => r.Key = dalDeck.Key)),
        ("an upgrade key that is not the treasure's upgrade unlock", With(r => r == uldUp, r => r.Key = uldSig.Key)),
        ("a keyless row with no reason", With(r => r.Predicate == RetailUnlocks.CardBack, r => r.Reason = null)),
        ("a milestone given a key", With(r => r.Predicate == RetailUnlocks.ChapterWon, r => r.Key = dalDeck.Key)),
        ("a missing deck row", new RetailUnlockTable { Rows = table.Rows.Where(r => r != dalDeck).ToList() }),
        ("a missing signature row", new RetailUnlockTable { Rows = table.Rows.Where(r => r != uldSig).ToList() }),
        ("a missing run-win row (GIL)", new RetailUnlockTable { Rows = table.Rows.Where(r => !(r.Adventure == "GIL" && r.Predicate == RetailUnlocks.RunWins && r.Class == table.Rows.First(x => x.Adventure == "GIL" && x.Predicate == RetailUnlocks.RunWins).Class)).ToList() }),
    };
    var accepted = cases.Where(c => RetailUnlocks.Validate(c.Table, adventures, shared).Count == 0).Select(c => c.Name).ToList();
    Check("RR4.3 a broken mapping is refused (" + cases.Count + " cases)", accepted.Count == 0, "accepted: " + Seq(accepted));
    bool schemaRefused;
    try { RetailUnlockTable.Parse(unlockJson.Replace("\"schemaVersion\": 1", "\"schemaVersion\": 2")); schemaRefused = false; }
    catch (InvalidDataException) { schemaRefused = true; }
    Check("RR4.4 another schema version is refused", schemaRefused);
});

// Synthetic retail progress for a keyed row: at its threshold (below = false) or one step below it (below = true).
RetailAdventureSave Synthetic(RetailUnlockRow row, bool below)
{
    var d = adventures[row.Adventure];
    var save = new RetailAdventureSave();
    var p = save.For(row.Adventure, row.Mode).Progress;
    var cls = d.FindClass(row.Class);
    void Count(List<RetailCount> list, string name, int n) { if (n > 0) list.Add(new RetailCount { Class = name, Count = n }); }
    switch (row.Predicate)
    {
        case RetailUnlocks.Crown:
            // Below: another class's crown.
            if (!below) p.Crowns.Add(row.Class);
            else p.Crowns.Add(d.Classes.First(c => c.Class != row.Class).Class);
            break;
        case RetailUnlocks.RunWins: Count(p.RunWins, row.Class, row.Value - (below ? 1 : 0)); break;
        case RetailUnlocks.CrownedClasses: p.Crowns.AddRange(d.Classes.Take(row.Value - (below ? 1 : 0)).Select(c => c.Class)); break;
        case RetailUnlocks.DeckOpen: Count(p.BossWins, row.Class, cls.Decks.First(x => x.DeckId == row.Deck).BossWins - (below ? 1 : 0)); break;
        case RetailUnlocks.PowerOpen:
            var w = cls.Powers.First(x => x.Power == row.Power);
            Count(p.Counters, w.Counter, w.Value - (below ? 1 : 0));
            break;
        case RetailUnlocks.SignatureOffered:
        case RetailUnlocks.SignatureUpgraded:
            var t = cls.Signatures.First(x => x.Card == row.Signature);
            int open = t.Value - (below && row.Predicate == RetailUnlocks.SignatureOffered ? 1 : 0);
            if (t.Condition == RetailAdventureData.SigBossWins) Count(p.BossWins, row.Class, open);
            else if (t.Condition == RetailAdventureData.SigRunWins) Count(p.RunWins, row.Class, open);
            else if (t.Condition == RetailAdventureData.SigPlagueDamage) Count(p.Counters, RetailProgressRules.PlagueCounter(row.Class), open);
            if (row.Predicate == RetailUnlocks.SignatureUpgraded)
                for (int c = 1; c <= t.UpgradeValue - (below ? 1 : 0); c++) p.PlagueWins.Add(new RetailPlagueWin { Explorer = row.Class, Chapter = c });
            break;
    }
    return save;
}

Guard("RR5", () =>
{
    var keyed = table.Rows.Where(r => r.Key != null).ToList();
    var atFail = new List<string>(); var belowFail = new List<string>(); var otherModeFail = new List<string>();
    foreach (var row in keyed)
    {
        var at = RetailUnlocks.Project(Synthetic(row, false), table, adventures);
        if (!at.Contains(row.Key)) atFail.Add(row.ToString());
        // One step below: the key stays closed unless another row of the same record opens it on the same progress.
        var belowSave = Synthetic(row, true);
        var below = RetailUnlocks.Project(belowSave, table, adventures);
        var record = belowSave.Adventures[0];
        bool opener = table.Rows.Any(r => r != row && r.Key == row.Key && r.Adventure == row.Adventure && r.Mode == row.Mode
            && RetailUnlocks.Holds(r, adventures[r.Adventure], record.Progress));
        if (below.Contains(row.Key) && !opener) belowFail.Add(row.ToString());
        // The same progress on the adventure's other mode (or on another adventure) opens the key only through a row of that record.
        var moved = Synthetic(row, false);
        var d = adventures[row.Adventure];
        int other = row.Mode == d.ModeId ? d.Heroic?.ModeId ?? 99 : d.ModeId;
        moved.Adventures[0].Mode = other;
        var otherKeys = RetailUnlocks.Project(moved, table, adventures);
        bool otherRow = table.Rows.Any(r => r.Key == row.Key && r.Adventure == row.Adventure && r.Mode == other
            && RetailUnlocks.Holds(r, d, moved.Adventures[0].Progress));
        if (otherKeys.Contains(row.Key) != otherRow) otherModeFail.Add(row.ToString());
    }
    Check("RR5.1 every keyed row (" + keyed.Count + "): progress at its threshold opens its key", atFail.Count == 0, Seq(atFail.Take(6)));
    Check("RR5.2 every keyed row: one step below opens no key of its own", belowFail.Count == 0, Seq(belowFail.Take(6)));
    Check("RR5.3 every keyed row: the same progress on the other mode opens the key only through that mode's own row", otherModeFail.Count == 0, Seq(otherModeFail.Take(6)));

    // The exact projection of a few hand-built saves.
    var none = RetailUnlocks.Project(new RetailAdventureSave(), table, adventures);
    var empties = new RetailAdventureSave();
    foreach (var d in adventures.Values) { empties.For(d.Id, d.ModeId); if (d.Heroic != null) empties.For(d.Id, d.Heroic.ModeId); }
    var emptyKeys = RetailUnlocks.Project(empties, table, adventures);
    Check("RR5.4 no record, or empty records of every mode, open nothing (UnlockEverything is never read)", none.Count == 0 && emptyKeys.Count == 0, Seq(emptyKeys));
    var mage = new RetailAdventureSave();
    mage.For("LOOT", 5).Progress.Crowns.Add("MAGE");
    var mageKeys = RetailUnlocks.Project(mage, table, adventures);
    Check("RR5.5 a LOOT Mage crown opens exactly the Mage row's ladder", mageKeys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(new[] { "mage_floor3", "mage_floor4", "mage_floor5", "mage_win" }), Seq(mageKeys));
    var four = new RetailAdventureSave();
    four.For("GIL", 5).Progress.Crowns.AddRange(adventures["GIL"].Classes.Take(4).Select(c => c.Class));
    var fourKeys = RetailUnlocks.Project(four, table, adventures);
    var gilChallenge = table.Rows.Single(r => r.Adventure == "GIL" && r.Predicate == RetailUnlocks.CrownedClasses).Key;
    Check("RR5.6 four crowned GIL classes open the challenge key (crowns, not run wins, so no ladder)", fourKeys.SetEquals(new[] { gilChallenge }), Seq(fourKeys));
    var all = new RetailAdventureSave();
    foreach (var row in table.Rows.Where(r => r.Key != null))
    {
        var src = Synthetic(row, false).Adventures[0].Progress;
        var p = all.For(row.Adventure, row.Mode).Progress;
        foreach (var c in src.Crowns.Where(c => !p.Crowns.Contains(c))) p.Crowns.Add(c);
        void Max(List<RetailCount> into, List<RetailCount> from)
        {
            foreach (var c in from)
            {
                var e = into.FirstOrDefault(x => x.Class == c.Class);
                if (e == null) into.Add(new RetailCount { Class = c.Class, Count = c.Count }); else e.Count = Math.Max(e.Count, c.Count);
            }
        }
        Max(p.RunWins, src.RunWins); Max(p.BossWins, src.BossWins); Max(p.Counters, src.Counters);
        foreach (var w in src.PlagueWins.Where(w => !p.PlagueWins.Any(x => x.Explorer == w.Explorer && x.Chapter == w.Chapter))) p.PlagueWins.Add(w);
    }
    var allKeys = RetailUnlocks.Project(all, table, adventures);
    var mapped = table.Rows.Where(r => r.Key != null).Select(r => r.Key).ToHashSet(StringComparer.Ordinal);
    Check("RR5.7 every threshold at once opens exactly the mapped keys (" + mapped.Count + ")", allKeys.SetEquals(mapped),
        "missing " + Seq(mapped.Except(allKeys).Take(5)) + "; extra " + Seq(allKeys.Except(mapped).Take(5)));
    var unknownAdventure = new RetailAdventureSave();
    unknownAdventure.For("BRM", 5).Progress.Crowns.Add("MAGE");
    Check("RR5.8 a record of an adventure the mapping lacks opens nothing", RetailUnlocks.Project(unknownAdventure, table, adventures).Count == 0);
});

Guard("RR6", () =>
{
    string temp = Path.Combine(Path.GetTempPath(), "c-run-rewards-" + Guid.NewGuid().ToString("N"));
    try
    {
        // A missing file: nothing shared, logged once, never created.
        string emptyDir = Path.Combine(temp, "missing");
        Directory.CreateDirectory(emptyDir);
        var log = new List<string>();
        var source = new RetailUnlockSource(table, adventures, log.Add);
        var first = source.Current(emptyDir); var second = source.Current(emptyDir);
        Check("RR6.1 a missing retail file shares nothing, is logged once and is never created",
            first.Count == 0 && second.Count == 0 && log.Count == 1 && log[0].StartsWith("no retail-adventures.xml", StringComparison.Ordinal)
            && Directory.GetFileSystemEntries(emptyDir).Length == 0, Seq(log));
        Check("RR6.2 no profile folder shares nothing", source.Current(null).Count == 0);

        // Unreadable files (not XML; a newer version): nothing shared, logged once each, the file untouched.
        var stamp = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        foreach (var (name, text) in new[] { ("garbage", "this is not xml <"), ("newer", "<?xml version=\"1.0\"?><RetailAdventures Version=\"99\"><Adventures /></RetailAdventures>") })
        {
            string dir = Path.Combine(temp, name);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, RetailAdventureStore.FileName);
            File.WriteAllText(path, text);
            File.SetLastWriteTimeUtc(path, stamp);
            var bytes = File.ReadAllBytes(path);
            var lines = new List<string>();
            var probe = new RetailUnlockSource(table, adventures, lines.Add);
            var a = probe.Current(dir); var b = probe.Current(dir);
            Check("RR6.3 an unreadable retail file (" + name + ") shares nothing, is logged once and stays as it was",
                a.Count == 0 && b.Count == 0 && lines.Count == 1 && lines[0].Contains("could not be read")
                && File.ReadAllBytes(path).SequenceEqual(bytes) && File.GetLastWriteTimeUtc(path) == stamp
                && Directory.GetFileSystemEntries(dir).Length == 1, Seq(lines.Select(l => l.Split('(')[0])));
        }

        // The combined rules over a real retail save: load, evaluate, start and finish a run, save the combined file.
        string profileDir = Path.Combine(temp, "profile");
        var retail = new RetailAdventureSave();
        retail.For("LOOT", 5).Progress.Crowns.Add("MAGE");
        retail.For("LOOT", 5).Progress.RunWins.Add(new RetailCount { Class = "MAGE", Count = 1 });
        RetailAdventureStore.Save(profileDir, retail);
        string retailPath = Path.Combine(profileDir, RetailAdventureStore.FileName);
        File.SetLastWriteTimeUtc(retailPath, stamp);
        var retailBytes = File.ReadAllBytes(retailPath);

        var lines2 = new List<string>();
        var live = new RetailUnlockSource(table, adventures, lines2.Add);
        var keys = live.Current(profileDir);
        Check("RR6.4 the live source projects the retail save", keys.SetEquals(new[] { "mage_floor3", "mage_floor4", "mage_floor5", "mage_win" })
            && lines2.SequenceEqual(new[] { "retail unlocks shared: 4 keys" }), Seq(keys) + " | " + Seq(lines2));

        var rules = new DungeonRun(shared);
        var profile = new DungeonRunProfile();
        var mage = shared.FindClass("MAGE");
        string gatedPower = mage.Powers.First(p => mage.PowerUnlock(p) == "mage_win");
        var gatedDecks = mage.Decks.Where(id => keys.Contains(shared.FindDeck(id)?.Unlock ?? "")).ToList();
        bool lockedBefore = !rules.AvailablePowers(mage, profile).Contains(gatedPower) && gatedDecks.All(id => !rules.AvailableDecks(mage, profile).Any(x => x.Id == id));
        rules.SharedUnlocks = keys;
        bool openAfter = rules.AvailablePowers(mage, profile).Contains(gatedPower) && gatedDecks.All(id => rules.AvailableDecks(mage, profile).Any(x => x.Id == id));
        Check("RR6.5 shared keys open the Mage row's gated power and decks (" + gatedPower + "; " + Seq(gatedDecks) + ") without touching the profile",
            gatedDecks.Count > 0 && lockedBefore && openAfter && profile.Unlocked.Count == 0, Seq(gatedDecks));

        long seed = 0x5EED0C45L;
        string deck = gatedDecks[0];
        var s = rules.NewRun(profile, "MAGE", deck, gatedPower, seed, false, DungeonRunSchedules.LegacyId, rules.SignatureOffer(profile, mage, seed).FirstOrDefault());
        // Win the first fight, lose the second: the run ends in Defeat on floor 2 (no floor unlock of its own).
        int fight = 0;
        while (!s.Finished)
        {
            if (s.Phase == DungeonRunPhase.PreMatch) { rules.BeginMatch(s); rules.RecordOutcome(s, profile, fight++ == 0 ? DungeonRunOutcome.Win : DungeonRunOutcome.Loss); }
            else if (s.Phase == DungeonRunPhase.TreasureDraft) rules.PickTreasure(s, s.OpenDraft.Offered[0]);
            else if (s.Phase == DungeonRunPhase.BundleDraft) rules.PickBundle(s, s.OpenDraft.Offered[0]);
            else throw new InvalidOperationException("unexpected phase " + s.Phase);
        }
        var stored = new DungeonRunSave { Profile = profile, Active = s };
        DungeonRunStore.Save(profileDir, stored);
        var reloaded = DungeonRunStore.Load(profileDir);
        var reward = rules.RewardFor(s, DungeonRunRewardTable.Parse(rewardJson), packTypes);
        Check("RR6.6 the run with the shared deck and power ends after one win and pays row 1",
            s.Phase == DungeonRunPhase.Defeat && s.StarterDeck == deck && s.Power == gatedPower && reward != null && reward.Bosses == 1 && reward.Gold == 25 && reward.Dust == 10,
            s.Phase + " floor " + s.Floor + " " + (reward == null ? "no reward" : reward.Gold + "/" + reward.Dust));
        Check("RR6.7 shared keys are never stored or listed as unlocked by the run",
            !profile.Unlocked.Intersect(keys).Any() && !reloaded.Profile.Unlocked.Intersect(keys).Any() && !s.UnlockedThisRun.Intersect(keys).Any(),
            "profile " + Seq(profile.Unlocked) + "; run " + Seq(s.UnlockedThisRun));
        var again = live.Current(profileDir);
        var fresh = new RetailUnlockSource(table, adventures, null).Current(profileDir);
        Check("RR6.8 the retail file's bytes and write time are unchanged after the combined rules loaded, evaluated and finished a run",
            File.ReadAllBytes(retailPath).SequenceEqual(retailBytes) && File.GetLastWriteTimeUtc(retailPath) == stamp
            && again.SetEquals(keys) && fresh.SetEquals(keys) && lines2.Count == 1
            && Directory.GetFiles(profileDir).Select(Path.GetFileName).OrderBy(f => f, StringComparer.Ordinal).SequenceEqual(new[] { DungeonRunStore.FileName, RetailAdventureStore.FileName }),
            Seq(Directory.GetFiles(profileDir).Select(Path.GetFileName)));

        // The file changed by the retail mode (another crown, a new write time): the source re-reads it.
        retail.For("LOOT", 5).Progress.Crowns.Add("ROGUE");
        RetailAdventureStore.Save(profileDir, retail);
        File.SetLastWriteTimeUtc(retailPath, stamp.AddDays(1));
        var changed = live.Current(profileDir);
        Check("RR6.9 a changed retail file is read again (live)", changed.IsSupersetOf(keys) && changed.Contains("rogue_win") && changed.Count == 8, Seq(changed));
        rules.SharedUnlocks = null;
        Check("RR6.10 clearing the shared keys locks the content again", !rules.AvailablePowers(mage, profile).Contains(gatedPower) && rules.SharedUnlocks.Count == 0);
    }
    finally
    {
        try { Directory.Delete(temp, true); } catch (IOException) { }
    }
});

Console.WriteLine("SUMMARY " + passes + " passed, " + failures + " failed");
Environment.ExitCode = failures == 0 ? 0 : 1;
