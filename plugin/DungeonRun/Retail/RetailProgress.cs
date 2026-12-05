using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using SabberStoneCore.CardSets.DungeonRun;

// A retail adventure's progress (design 5.2, plan Task 6): crowns, run and boss wins per class, the card-back reward and any
// owed reward, and the client's own kept save-key writes (seen flags). Pure: the runtime stores it in retail-adventures.xml
// (RetailAdventureStore) and projects it onto the client's save keys (RetailKeys).

/// <summary>A count per class (run wins, boss wins).</summary>
public sealed class RetailCount
{
    [XmlAttribute] public string Class;
    [XmlAttribute] public int Count;
}

/// <summary>A reward the profile cannot open (a pack): recorded once when its condition is met, with when.</summary>
public sealed class RetailOwed
{
    [XmlAttribute] public string Id;
    [XmlAttribute] public string Kind;
    [XmlAttribute] public string Set;
    [XmlAttribute] public int Count;
    [XmlAttribute] public string Utc;
}

/// <summary>One kept client save-key write: the subkey (GameSaveKeySubkeyId value) and its values.</summary>
public sealed class RetailKey
{
    [XmlAttribute] public int Subkey;
    public List<long> Values = new List<long>();
}

public sealed class RetailProgress
{
    /// <summary>Classes with a won run (a crown on the class tray), in the order they were won.</summary>
    public List<string> Crowns = new List<string>();
    public List<RetailCount> RunWins = new List<RetailCount>();
    public List<RetailCount> BossWins = new List<RetailCount>();
    /// <summary>The adventure's card back (Candle King) was granted: never again.</summary>
    public bool CardBackGranted;
    public List<RetailOwed> Owed = new List<RetailOwed>();
    public List<RetailKey> ClientKeys = new List<RetailKey>();

    public bool ShouldSerializeCrowns() => Crowns != null && Crowns.Count > 0;
    public bool ShouldSerializeRunWins() => RunWins != null && RunWins.Count > 0;
    public bool ShouldSerializeBossWins() => BossWins != null && BossWins.Count > 0;
    public bool ShouldSerializeCardBackGranted() => CardBackGranted;
    public bool ShouldSerializeOwed() => Owed != null && Owed.Count > 0;
    public bool ShouldSerializeClientKeys() => ClientKeys != null && ClientKeys.Count > 0;

    internal int RunWinsOf(string cls) => RunWins.FirstOrDefault(c => c.Class == cls)?.Count ?? 0;
    internal int BossWinsOf(string cls) => BossWins.FirstOrDefault(c => c.Class == cls)?.Count ?? 0;
}

/// <summary>What a run end granted: the card back ("cardback", <see cref="CardBackId"/>) or an owed reward ("owed", <see cref="OwedId"/>).</summary>
internal sealed class RetailGrant
{
    internal const string KindCardBack = "cardback", KindOwed = "owed";
    internal string Kind, OwedId;
    internal int CardBackId;
}

internal static class RetailProgressRules
{
    /// <summary>The reward conditions this layer knows: every class has a won run; any won run.</summary>
    internal const string AllClassesWon = "all-classes-won", RunWon = "run-won";

    internal static void RecordBossWin(RetailProgress p, string cls) => Bump(p.BossWins, cls);

    /// <summary>What one recorded fight changed: the refused match-result parts and the rewards granted now.</summary>
    internal sealed class FightRecord
    {
        internal List<string> Notes = new List<string>();
        internal List<RetailGrant> Grants = new List<RetailGrant>();
        internal bool RunEnded;
    }

    /// <summary>
    /// Records the fight of <paramref name="record"/>'s run (InMatch): the run's outcome (<see cref="RetailRun.RecordOutcome"/>),
    /// a boss win for the class on a won round, and, when the run ended now, its end (<see cref="RecordRunEnd"/>: crown, card
    /// back, owed rewards, each once). The caller commits the record (retail-adventures.xml only).
    /// </summary>
    internal static FightRecord RecordFight(RetailRun rules, RetailAdventureRecord record, DungeonRunOutcome outcome, RunMatchResult result,
        RunMatchEnd end, string utc)
    {
        var s = record?.Run ?? throw new InvalidOperationException("No run in progress.");
        if (record.Progress == null) record.Progress = new RetailProgress();
        int wins = s.Wins;
        var fight = new FightRecord();
        fight.Notes.AddRange(rules.RecordOutcome(s, outcome, result, end));
        if (s.Wins > wins) RecordBossWin(record.Progress, s.Class);
        if (!s.Active)
        {
            fight.RunEnded = true;
            fight.Grants.AddRange(RecordRunEnd(rules.Data, record.Progress, s, utc));
        }
        return fight;
    }

    /// <summary>
    /// Records the end of <paramref name="s"/> (Won or Lost): a won run counts for its class and crowns it; then the card back
    /// (once, when its condition is met) and each owed reward (once each). Returns what was granted now. <paramref name="utc"/>
    /// stamps an owed reward (the runtime passes the clock; this layer reads none).
    /// </summary>
    internal static IReadOnlyList<RetailGrant> RecordRunEnd(RetailAdventureData d, RetailProgress p, RetailRunState s, string utc = null)
    {
        var grants = new List<RetailGrant>();
        if (s == null || s.Phase != RetailPhase.Won && s.Phase != RetailPhase.Lost) throw new InvalidOperationException("The run has not ended.");
        bool won = s.Phase == RetailPhase.Won;
        if (won)
        {
            Bump(p.RunWins, s.Class);
            if (d.Rewards.CrownPerClass && !p.Crowns.Contains(s.Class)) p.Crowns.Add(s.Class);
        }
        var back = d.Rewards.CardBack;
        if (back != null && !p.CardBackGranted && Met(d, p, back.Condition, won))
        {
            p.CardBackGranted = true;
            grants.Add(new RetailGrant { Kind = RetailGrant.KindCardBack, CardBackId = back.Id });
        }
        foreach (var owed in d.Rewards.Owed)
        {
            if (p.Owed.Any(o => o.Id == owed.Id) || !Met(d, p, owed.Condition, won)) continue;
            p.Owed.Add(new RetailOwed { Id = owed.Id, Kind = owed.Kind, Set = owed.Set, Count = owed.Count, Utc = utc });
            grants.Add(new RetailGrant { Kind = RetailGrant.KindOwed, OwedId = owed.Id });
        }
        return grants;
    }

    /// <summary>
    /// Records the end of a final challenge attempt on the final challenge's own record <paramref name="fc"/> (Monster Hunt: the
    /// record of (GIL, 6)): a win grants the card back whose condition is "final-challenge-won" once (CardBackGranted), then
    /// nothing; a loss changes nothing (owner Q10: no packs owed). Returns what was granted now.
    /// </summary>
    internal static IReadOnlyList<RetailGrant> RecordFinalChallengeEnd(RetailAdventureData d, RetailProgress fc, bool won)
    {
        var grants = new List<RetailGrant>();
        var back = d.Rewards?.CardBack;
        if (!won || fc == null || back == null || back.Condition != RetailAdventureData.ConditionFinalChallengeWon || fc.CardBackGranted) return grants;
        fc.CardBackGranted = true;
        grants.Add(new RetailGrant { Kind = RetailGrant.KindCardBack, CardBackId = back.Id });
        return grants;
    }

    /// <summary>
    /// Whether the adventure opens: the client's own gate (owner Q5a), or the owner's UnlockEverything switch. The switch
    /// changes no progress (it grants nothing).
    /// </summary>
    internal static bool EntryOpen(bool clientGateMet, bool unlockEverything) => clientGateMet || unlockEverything;

    // A reward condition, checked at a run end (won: this run was won). Unknown conditions are never met.
    private static bool Met(RetailAdventureData d, RetailProgress p, string condition, bool won)
    {
        switch (condition)
        {
            case AllClassesWon: return won && d.Classes.All(c => p.Crowns.Contains(c.Class) || p.RunWinsOf(c.Class) > 0);
            case RunWon: return won;
            default: return false;
        }
    }

    private static void Bump(List<RetailCount> counts, string cls)
    {
        var row = counts.FirstOrDefault(c => c.Class == cls);
        if (row == null) counts.Add(row = new RetailCount { Class = cls });
        row.Count++;
    }
}
