using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// The run-end reward (combined Wild run spec D5, design R13): gold, dust and packs for a finished random-seed run, growing with
// how far it got. This file is the pure rule: the table (data/dungeon-run/rewards-v1.json), how many bosses a run counts as beaten
// and the reward it earns, with its pack types drawn from the run seed among the types the caller says can be opened. The plugin
// pays it once per run seed with a receipt on the profile (DungeonRunRuntime.SettleRunReward, LocalProfile.GrantDungeonRunReward);
// nothing here reads or writes a profile.

/// <summary>One row of the reward table: what a run that beat <see cref="Bosses"/> bosses earns.</summary>
internal sealed class DungeonRunRewardRow
{
    internal int Bosses, Gold, Dust, Packs;
}

/// <summary>
/// The run-end reward table (data/dungeon-run/rewards-v1.json): one row per bosses beaten, 0 to <see cref="WinBosses"/> (a won
/// run), and the bonus each major cleared adds. Tuning is data only: <see cref="Validate"/> keeps the shape the rule needs.
/// </summary>
internal sealed class DungeonRunRewardTable
{
    internal const int SchemaVersion = 1;
    /// <summary>The bosses a won run counts as beaten: the table's last row.</summary>
    internal const int WinBosses = 8;
    /// <summary>The most packs one row may give (a sanity bound for hand-tuned data; the pack ledger allows far more).</summary>
    internal const int MaxPacks = 20;

    /// <summary>The rows by bosses beaten: row b is <c>Rows[b]</c>.</summary>
    internal List<DungeonRunRewardRow> Rows = new List<DungeonRunRewardRow>();
    internal int MajorGold, MajorDust;

    /// <summary>Parses rewards-v1.json (NpcWorldJson's parser must be installed). Shape errors throw; value errors are <see cref="Validate"/>'s.</summary>
    internal static DungeonRunRewardTable Parse(string json)
    {
        var root = NpcWorldJson.Object(NpcWorldJson.Parse(json));
        if (NpcWorldJson.Integer(root, "schemaVersion") != SchemaVersion) throw new InvalidDataException("rewards-v1.json: unsupported schemaVersion");
        var table = new DungeonRunRewardTable();
        foreach (object value in NpcWorldJson.List(root, "byBossesBeaten"))
        {
            var row = NpcWorldJson.Object(value);
            table.Rows.Add(new DungeonRunRewardRow
            {
                Bosses = NpcWorldJson.Integer(row, "bosses"), Gold = NpcWorldJson.Integer(row, "gold"),
                Dust = NpcWorldJson.Integer(row, "dust"), Packs = NpcWorldJson.Integer(row, "packs"),
            });
        }
        var major = NpcWorldJson.Object(root.TryGetValue("perMajor", out object m) ? m : throw new InvalidDataException("Missing object: perMajor"));
        table.MajorGold = NpcWorldJson.Integer(major, "gold");
        table.MajorDust = NpcWorldJson.Integer(major, "dust");
        return table;
    }

    /// <summary>
    /// Why the table cannot pay (one line each; empty when it can): exactly <see cref="WinBosses"/> + 1 rows for 0 to
    /// <see cref="WinBosses"/> bosses in order, no negative amount, gold, dust and packs each non-decreasing from row to row, at most
    /// <see cref="MaxPacks"/> packs, and a major bonus of no negative amount.
    /// </summary>
    internal List<string> Validate()
    {
        var errors = new List<string>();
        if (Rows.Count != WinBosses + 1) errors.Add("rewards: " + Rows.Count + " rows, expected " + (WinBosses + 1) + " (bosses 0 to " + WinBosses + ")");
        for (int b = 0; b < Rows.Count; b++)
        {
            var row = Rows[b];
            if (row.Bosses != b) errors.Add("rewards: row " + b + " is for " + row.Bosses + " bosses");
            if (row.Gold < 0 || row.Dust < 0 || row.Packs < 0) errors.Add("rewards: row " + b + " has a negative amount");
            if (row.Packs > MaxPacks) errors.Add("rewards: row " + b + " gives " + row.Packs + " packs, more than " + MaxPacks);
            if (b == 0) continue;
            var before = Rows[b - 1];
            if (row.Gold < before.Gold || row.Dust < before.Dust || row.Packs < before.Packs)
                errors.Add("rewards: row " + b + " pays less than row " + (b - 1) + " (the table must not decrease)");
        }
        if (MajorGold < 0 || MajorDust < 0) errors.Add("rewards: perMajor has a negative amount");
        return errors;
    }

    /// <summary>
    /// The reward of a run that beat <paramref name="bosses"/> bosses (clamped to 0..<see cref="WinBosses"/>) and cleared
    /// <paramref name="majors"/> majors: the row's gold and dust plus the major bonus per major, and the row's packs, each pack's type
    /// drawn from <paramref name="seed"/> (<see cref="DungeonRun.RewardStream"/>, component the pack's index) among
    /// <paramref name="packTypes"/> (distinct, in ordinal order, so the caller's order never changes the draw). With no pack type the
    /// reward has no packs (<see cref="RunReward.PacksWithoutType"/> counts what was due).
    /// </summary>
    internal RunReward For(int bosses, int majors, long seed, IEnumerable<string> packTypes)
    {
        int b = Math.Max(0, Math.Min(WinBosses, bosses));
        int m = Math.Max(0, majors);
        var row = Rows[b];
        var types = (packTypes ?? Enumerable.Empty<string>()).Where(t => !string.IsNullOrEmpty(t)).Distinct(StringComparer.Ordinal)
            .OrderBy(t => t, StringComparer.Ordinal).ToList();
        var reward = new RunReward
        {
            Bosses = b, Majors = m,
            Gold = checked(row.Gold + m * MajorGold), Dust = checked(row.Dust + m * MajorDust),
        };
        if (types.Count == 0) reward.PacksWithoutType = row.Packs;
        else
            for (int k = 0; k < row.Packs; k++)
                reward.Packs.Add(types[StableSeed.Index(StableSeed.Derive(seed, DungeonRun.RewardStream, k), types.Count)]);
        return reward;
    }
}

/// <summary>What a finished run earns (<see cref="DungeonRun.RewardFor"/>): gold, dust and one pack type per pack.</summary>
internal sealed class RunReward
{
    /// <summary>The bosses the reward counts (0 to <see cref="DungeonRunRewardTable.WinBosses"/>) and the majors it added a bonus for.</summary>
    internal int Bosses, Majors;
    internal int Gold, Dust;
    /// <summary>One pack type per pack, in draw order.</summary>
    internal List<string> Packs = new List<string>();
    /// <summary>Packs the row gave that could not be paid: no pack type could be opened (the gold and dust still pay).</summary>
    internal int PacksWithoutType;
}

internal sealed partial class DungeonRun
{
    /// <summary>RNG stream of the run-end reward's pack types (component: the pack's index). Far from the run's own streams (1-17).</summary>
    internal const long RewardStream = 30;

    /// <summary>
    /// The fights the run won, from its own fight record (<see cref="DungeonRunState.Matches"/>): every Win, a script's no-loss
    /// ending included, except an escape (ULDA_111 Hearthstone: no kill credit). Faults and restarts are not wins; the run's
    /// Floor is never read.
    /// </summary>
    internal static int FightsWon(DungeonRunState state) =>
        state?.Matches?.Count(m => m != null && m.Outcome == DungeonRunOutcome.Win && !m.Escaped) ?? 0;

    /// <summary>The boss fights a run of <paramref name="state"/>'s shape holds: a legacy run's final floor, an act run's schedule floors (its finale included).</summary>
    internal int FightCount(DungeonRunState state) => state.IsActRun ? ScheduleFor(state).FloorCount : Rules.FinalFloor;

    /// <summary>
    /// The bosses the reward table counts for a finished run (0 to <see cref="DungeonRunRewardTable.WinBosses"/>): a won run counts
    /// all of them; any other its fights won (<see cref="FightsWon"/>) scaled to the table's eight, so an act run's fights (16 or 19,
    /// its finale act included) and a legacy run's eight climb the same table (a legacy run counts its wins as they are), never
    /// reaching the win's row. A run whose schedule this build cannot place counts its wins unscaled.
    /// </summary>
    internal int BossesBeaten(DungeonRunState state)
    {
        const int win = DungeonRunRewardTable.WinBosses;
        if (state.Phase == DungeonRunPhase.Victory) return win;
        int won = FightsWon(state), fights;
        try { fights = FightCount(state); } catch (InvalidDataException) { fights = win; }
        if (fights <= 0) fights = win;
        return Math.Min(win - 1, (int)((long)won * win / fights));
    }

    /// <summary>
    /// The reward a finished run earns (spec D5), or null when it earns none: an unfinished run, a typed-seed run (as for stats, a
    /// typed seed can be replayed at will), or a run that ended without a fight played (abandoned before its first fight). The
    /// bosses come from <see cref="BossesBeaten"/>, the majors from the run's own <see cref="DungeonRunState.MajorsCleared"/>, the pack
    /// types from <paramref name="openablePackTypes"/> (the plugin passes the types the player can open now).
    /// </summary>
    internal RunReward RewardFor(DungeonRunState state, DungeonRunRewardTable table, IEnumerable<string> openablePackTypes)
    {
        if (state == null || table == null || !state.Finished || state.TypedSeed) return null;
        if (!state.Matches.Any(m => m != null && m.Outcome != DungeonRunOutcome.Fault)) return null;
        return table.For(BossesBeaten(state), state.MajorsCleared, state.Seed, openablePackTypes);
    }

    /// <summary>
    /// True when a finished run still owes its reward: it earns one (<see cref="RewardFor"/>) and the profile holds no receipt for
    /// its seed (<paramref name="paid"/> false). Such a run stays on the save, so a settle point can pay it later (spec D5); nothing
    /// may clear or replace it before then.
    /// </summary>
    internal bool RewardOwed(DungeonRunState state, DungeonRunRewardTable table, bool paid) =>
        !paid && RewardFor(state, table, Array.Empty<string>()) != null;
}
