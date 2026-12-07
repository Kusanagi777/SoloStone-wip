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
    /// <summary>The card of a golden-card reward (the Heist's golden Zayle DAL_800); null, and not written, otherwise.</summary>
    [XmlAttribute] public string Card;
}

/// <summary>A chapter adventure's won runs per chapter and class (a crown per hero per chapter).</summary>
public sealed class RetailChapterCount
{
    [XmlAttribute] public int Chapter;
    [XmlAttribute] public string Class;
    [XmlAttribute] public int Count;
}

/// <summary>The Heist's pre-Play selections on the client's screens (plan Task 15 fills them): hero class, chapter, deck and power.</summary>
public sealed class RetailHeistLoadout
{
    [XmlAttribute] public string Class;
    [XmlAttribute] public int Chapter;
    [XmlAttribute] public int DeckId;
    [XmlAttribute] public string Power;
    /// <summary>The Tombs' signature treasure (its Jr or Sr card); null, and not written, on a Heist loadout.</summary>
    [XmlAttribute] public string Signature;
    public bool ShouldSerializeSignature() => Signature != null;
}

/// <summary>A Plague Lord's stored Health (the Tombs, per chapter: subkey 439 per wing, owner Q3): the chapter and its Health.</summary>
public sealed class RetailPlagueHealth
{
    [XmlAttribute] public int Chapter;
    [XmlAttribute] public int Health;
}

/// <summary>A Plague Lord an explorer defeated (the Tombs' Jr / Sr upgrade counts distinct chapters per explorer).</summary>
public sealed class RetailPlagueWin
{
    [XmlAttribute] public string Explorer;
    [XmlAttribute] public int Chapter;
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
    /// <summary>
    /// A shrine adventure's (Rumble Run) shrine offer for the next run, shrine ids in offer order (owner 2026-12-05 Q4): drawn at
    /// a run's end (<see cref="RetailProgressRules.RecordRunEnd"/>) or, when empty, before the playmat shows it
    /// (<see cref="RetailProgressRules.EnsureShrineOffer"/>); cleared when a run starts.
    /// </summary>
    public List<string> ShrineOffer = new List<string>();
    /// <summary>The offered shrine the player picked: 0 none, else its index + 1.</summary>
    public int ShrineChosen;

    // ---- the retail Dalaran Heist (plan 2026-12-06 Task 11; each at its default on every other record, which keeps its bytes).
    // A Heist record is per mode: the Normal record (mode 5) and the Heroic record (mode 7) never share a member.
    /// <summary>The chapters with a won run, in the order first won.</summary>
    public List<int> ChaptersWon = new List<int>();
    /// <summary>Won runs per chapter and class (a crown per hero per chapter).</summary>
    public List<RetailChapterCount> ChapterWins = new List<RetailChapterCount>();
    /// <summary>The run stat counters (Class = the counter name, Count = its total; plan Open O2 readings, owner 2026-12-06).</summary>
    public List<RetailCount> Counters = new List<RetailCount>();
    /// <summary>Anomaly mode is on for the next run (the toggle above Start).</summary>
    public bool AnomalyOn;
    /// <summary>The anomaly the next run gets while the toggle is on (rolled once, kept until a run starts with it; Open O9).</summary>
    public string AnomalyPreview;
    /// <summary>The client's pre-Play selections (Task 15); null until one is made.</summary>
    public RetailHeistLoadout Loadout;

    public bool ShouldSerializeCrowns() => Crowns != null && Crowns.Count > 0;
    public bool ShouldSerializeRunWins() => RunWins != null && RunWins.Count > 0;
    public bool ShouldSerializeBossWins() => BossWins != null && BossWins.Count > 0;
    public bool ShouldSerializeCardBackGranted() => CardBackGranted;
    public bool ShouldSerializeOwed() => Owed != null && Owed.Count > 0;
    public bool ShouldSerializeClientKeys() => ClientKeys != null && ClientKeys.Count > 0;
    // A LOOT or GIL record never has a shrine offer: its saved bytes stay as they were.
    public bool ShouldSerializeShrineOffer() => ShrineOffer != null && ShrineOffer.Count > 0;
    public bool ShouldSerializeShrineChosen() => ShrineChosen != 0;
    // A LOOT, GIL or TRL record never has a chapter, counter, anomaly or loadout: its saved bytes stay as they were.
    public bool ShouldSerializeChaptersWon() => ChaptersWon != null && ChaptersWon.Count > 0;
    public bool ShouldSerializeChapterWins() => ChapterWins != null && ChapterWins.Count > 0;
    public bool ShouldSerializeCounters() => Counters != null && Counters.Count > 0;
    public bool ShouldSerializeAnomalyOn() => AnomalyOn;
    public bool ShouldSerializeAnomalyPreview() => AnomalyPreview != null;
    public bool ShouldSerializeLoadout() => Loadout != null;

    // ---- the retail Tombs of Terror (plan 2026-12-06-tombs-of-terror-retail Task 11; each at its default on every other record,
    // which keeps its bytes). The loadout is the Heist's (Loadout, with its Signature).
    /// <summary>The Plague Lords' stored Health per chapter (none stored: the mode's start).</summary>
    public List<RetailPlagueHealth> PlagueHealth = new List<RetailPlagueHealth>();
    /// <summary>The Plague Lords each explorer defeated (explorer, chapter), each pair once.</summary>
    public List<RetailPlagueWin> PlagueWins = new List<RetailPlagueWin>();
    /// <summary>The chapters whose final boss was fought (a win or a loss), in the order first fought.</summary>
    public List<int> ChaptersFought = new List<int>();

    public bool ShouldSerializePlagueHealth() => PlagueHealth != null && PlagueHealth.Count > 0;
    public bool ShouldSerializePlagueWins() => PlagueWins != null && PlagueWins.Count > 0;
    public bool ShouldSerializeChaptersFought() => ChaptersFought != null && ChaptersFought.Count > 0;

    internal int RunWinsOf(string cls) => RunWins.FirstOrDefault(c => c.Class == cls)?.Count ?? 0;
    internal int BossWinsOf(string cls) => BossWins.FirstOrDefault(c => c.Class == cls)?.Count ?? 0;
    internal int CounterOf(string name) => Counters.FirstOrDefault(c => c.Class == name)?.Count ?? 0;
    internal int ChapterWinsOf(int chapter, string cls) => ChapterWins.FirstOrDefault(c => c.Chapter == chapter && c.Class == cls)?.Count ?? 0;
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
        /// <summary>A Plague Lord fight's end (RetailRun.PlagueResultFor), for the Health store; null for every other fight and a tie.</summary>
        internal RetailPlagueResult Plague;
    }

    /// <summary>
    /// Records the fight of <paramref name="record"/>'s run (InMatch): the run's outcome (<see cref="RetailRun.RecordOutcome"/>),
    /// a boss win for the class on a won round, and, when the run ended now, its end (<see cref="RecordRunEnd"/>: crown, card
    /// back, owed rewards, each once). The caller commits the record (retail-adventures.xml only).
    /// </summary>
    /// <remarks>
    /// The Tombs (plan Task 11): <paramref name="plagueStore"/> is the record that holds the run's Plague Lord Health
    /// (<see cref="PlagueStore"/>); with it, a Plague Lord fight's end is stored (<see cref="RecordPlagueResult"/>) and the next Plague
    /// Lord is staged (<see cref="StageIfDue"/>). The finale counts no boss win and no counter (reading R6: no single explorer plays
    /// it); the first fight against a chapter's final boss owes its final-boss-fought entries (reading R2).
    /// </remarks>
    internal static FightRecord RecordFight(RetailRun rules, RetailAdventureRecord record, DungeonRunOutcome outcome, RunMatchResult result,
        RunMatchEnd end, string utc, RetailProgress plagueStore = null)
    {
        var s = record?.Run ?? throw new InvalidOperationException("No run in progress.");
        if (record.Progress == null) record.Progress = new RetailProgress();
        int wins = s.Wins;
        // A Heist tavern visit is no boss fight: no boss win, counter or owed reward (plan Task 10, Open O2).
        bool tavern = s.Tavern != null;
        bool finale = !tavern && rules.IsFinale(s);
        string boss = tavern || s.Wins >= s.Bosses.Count ? null : rules.CurrentBoss(s);
        int chapter = s.Chapter;
        var fight = new FightRecord { Plague = rules.PlagueResultFor(s, outcome, end) };
        fight.Notes.AddRange(rules.RecordOutcome(s, outcome, result, end));
        if (s.Wins > wins && !finale) RecordBossWin(record.Progress, s.Class);
        // The run's stat counters (owner 2026-12-06 O2: the run player's side, every boss fight whatever its outcome; a fault
        // restages the match and counts nothing). Only a plan that asked for counters fills them (the Heist's, the Tombs'). The
        // Tombs' plague-lord-damage is the explorer's own (subkeys 486-489).
        if (!tavern && !finale && outcome != DungeonRunOutcome.Fault && result?.CounterValues != null)
            foreach (var counter in result.CounterValues.Where(c => c.Value != 0))
                Add(record.Progress.Counters, counter.Key == RetailRun.PlagueLordDamage && rules.Data.PlagueLords != null ? PlagueCounter(s.Class) : counter.Key, counter.Value);
        // The Tombs: the first fight against the chapter's final boss, win or loss (reading R2), owes its packs, on the mode its entries
        // name (Normal).
        var ch = rules.Data.ChapterAt(chapter);
        if (boss != null && ch?.FinalBoss == boss && outcome != DungeonRunOutcome.Fault && outcome != DungeonRunOutcome.Tie && end?.Restarted != true && end?.Escaped != true)
        {
            if (!record.Progress.ChaptersFought.Contains(chapter)) record.Progress.ChaptersFought.Add(chapter);
            foreach (var owed in rules.Data.Rewards.Owed.Where(o => o.Condition == RetailAdventureData.FinalBossFought && o.Chapter == chapter
                && (o.Mode == 0 || o.Mode == ModeOf(rules.Data, s))))
                fight.Grants.AddRange(Owe(record.Progress, owed, utc));
        }
        if (fight.Plague != null && plagueStore != null) RecordPlagueResult(rules.Data, plagueStore, fight.Plague, record.Progress);
        if (plagueStore != null) StageIfDue(rules, s, plagueStore);
        // A boss won in a chapter's round (owner Q10): the owed entries of that chapter, round and mode, once each.
        if (s.Wins > wins && s.Chapter > 0)
            foreach (var owed in rules.Data.Rewards.Owed.Where(o => o.Condition == RetailAdventureData.BossWon && o.Chapter == s.Chapter && o.Round == s.Wins
                && (o.Mode == 0 || o.Mode == ModeOf(rules.Data, s))))
                fight.Grants.AddRange(Owe(record.Progress, owed, utc));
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
        // The Tombs' finale (reading R6): no explorer's RUN_WINS or crown moves; the chapter is won (R1), and a finale whose first
        // explorer was picked in the match (Class null) counts for no explorer.
        bool finale = d.Finale != null && s.Bosses != null && s.Bosses.Count > 0 && s.Bosses[s.Bosses.Count - 1] == d.Finale.Encounter;
        if (won)
        {
            if (!finale)
            {
                Bump(p.RunWins, s.Class);
                if (d.Rewards.CrownPerClass && !p.Crowns.Contains(s.Class)) p.Crowns.Add(s.Class);
            }
            // A chapter adventure (the Heist, the Tombs): the chapter is won, a crown for the hero on it (crownPerChapter).
            if (s.Chapter > 0)
            {
                if (!p.ChaptersWon.Contains(s.Chapter)) p.ChaptersWon.Add(s.Chapter);
            }
            if (s.Chapter > 0 && s.Class != null)
            {
                var row = p.ChapterWins.FirstOrDefault(c => c.Chapter == s.Chapter && c.Class == s.Class);
                if (row == null) p.ChapterWins.Add(row = new RetailChapterCount { Chapter = s.Chapter, Class = s.Class });
                row.Count++;
            }
        }
        // The mode's card back: a Heroic run's is the Heroic block's (169, owner Q10 convention), on the Heroic record.
        var back = s.Heroic ? d.Heroic?.CardBack : d.Rewards.CardBack;
        if (back != null && !p.CardBackGranted && Met(d, p, back.Condition, won))
        {
            p.CardBackGranted = true;
            grants.Add(new RetailGrant { Kind = RetailGrant.KindCardBack, CardBackId = back.Id });
        }
        int mode = ModeOf(d, s);
        foreach (var owed in d.Rewards.Owed)
        {
            if (p.Owed.Any(o => o.Id == owed.Id) || owed.Mode != 0 && owed.Mode != mode || !Met(d, p, owed.Condition, won)) continue;
            grants.AddRange(Owe(p, owed, utc));
        }
        // A shrine adventure: the next run's shrine offer (owner Q4; after a loss its shape, else three random shrines).
        if (d.ShrineOffer != null)
        {
            p.ShrineOffer = RetailRun.ShrineOfferFor(d, s, s.Seed);
            p.ShrineChosen = 0;
        }
        return grants;
    }

    /// <summary>
    /// A shrine adventure with no stored offer (the first run; a run trashed as unbuildable, owner Q4c): draws three random
    /// shrines (<see cref="RetailRun.ShrineOfferFor"/> with no last run) on <paramref name="seed"/> and stores them; a stored offer
    /// is kept. Nothing for an adventure without a shrine offer.
    /// </summary>
    internal static void EnsureShrineOffer(RetailAdventureData d, RetailProgress p, long seed)
    {
        if (d.ShrineOffer == null || p.ShrineOffer != null && p.ShrineOffer.Count > 0) return;
        p.ShrineOffer = RetailRun.ShrineOfferFor(d, null, seed);
        p.ShrineChosen = 0;
    }

    /// <summary>Picks offered shrine <paramref name="index"/> (the playmat's pick; a later pick replaces it until the run starts).</summary>
    internal static void ChooseShrine(RetailProgress p, int index)
    {
        if (p.ShrineOffer == null || index < 0 || index >= p.ShrineOffer.Count) throw new ArgumentOutOfRangeException(nameof(index));
        p.ShrineChosen = index + 1;
    }

    /// <summary>The picked shrine's id, or null when none is picked.</summary>
    internal static string ChosenShrine(RetailProgress p) =>
        p?.ShrineOffer != null && p.ShrineChosen > 0 && p.ShrineChosen <= p.ShrineOffer.Count ? p.ShrineOffer[p.ShrineChosen - 1] : null;

    /// <summary>
    /// Starts a run with the picked shrine (<see cref="RetailRun.NewShrineRun"/>) on <paramref name="seed"/> and clears the offer and
    /// the pick (a run's end draws the next offer).
    /// </summary>
    internal static RetailRunState StartShrineRun(RetailRun rules, RetailProgress p, long seed)
    {
        string shrine = ChosenShrine(p) ?? throw new InvalidOperationException("No shrine is picked.");
        var s = rules.NewShrineRun(shrine, seed);
        p.ShrineOffer = new List<string>();
        p.ShrineChosen = 0;
        return s;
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

    // A reward condition, checked at a run end (won: this run was won). Unknown conditions are never met; a boss-won entry is
    // owed by RecordFight, an owned-all-chapters entry by EnsureGranted.
    private static bool Met(RetailAdventureData d, RetailProgress p, string condition, bool won)
    {
        switch (condition)
        {
            case AllClassesWon: return won && d.Classes.All(c => p.Crowns.Contains(c.Class) || p.RunWinsOf(c.Class) > 0);
            case RunWon: return won;
            case RetailAdventureData.AllChaptersWon: return won && d.HasChapters && d.Chapters.All(c => p.ChaptersWon.Contains(c.Chapter));
            default: return false;
        }
    }

    // The client mode a run is played in: the Heroic block's for a Heroic run, else the data's.
    private static int ModeOf(RetailAdventureData d, RetailRunState s) => s.Heroic && d.Heroic != null ? d.Heroic.ModeId : d.ModeId;

    // Records an owed reward once; returns its grant, or nothing when it is owed already.
    private static IEnumerable<RetailGrant> Owe(RetailProgress p, RetailOwedReward owed, string utc)
    {
        if (p.Owed.Any(o => o.Id == owed.Id)) return Enumerable.Empty<RetailGrant>();
        p.Owed.Add(new RetailOwed { Id = owed.Id, Kind = owed.Kind, Set = owed.Set, Count = owed.Count, Utc = utc, Card = owed.Card });
        return new[] { new RetailGrant { Kind = RetailGrant.KindOwed, OwedId = owed.Id } };
    }

    private static void Add(List<RetailCount> counts, string name, int amount)
    {
        var row = counts.FirstOrDefault(c => c.Class == name);
        if (row == null) counts.Add(row = new RetailCount { Class = name });
        row.Count += amount;
    }

    // ------------------------------------------------------------------ the Heist (plan Task 11)

    /// <summary>
    /// The owed rewards whose condition is "owned-all-chapters" (golden Zayle, spec 5.4; Open O10, provisional: every chapter is
    /// owned from the start, so the first Heist entry), recorded once on <paramref name="p"/>. Returns what was owed now.
    /// </summary>
    internal static IReadOnlyList<RetailGrant> EnsureGranted(RetailAdventureData d, RetailProgress p, string utc = null)
    {
        var grants = new List<RetailGrant>();
        foreach (var owed in d.Rewards?.Owed ?? new List<RetailOwedReward>())
            if (owed.Condition == RetailAdventureData.OwnedAllChapters) grants.AddRange(Owe(p, owed, utc));
        return grants;
    }

    /// <summary>
    /// Whether Heroic chapter <paramref name="chapter"/> is open (gate chapter-normal-won): the chapter was won in Normal
    /// (<paramref name="normal"/>, the Normal record), or the owner's UnlockEverything switch.
    /// </summary>
    internal static bool HeroicChapterOpen(RetailProgress normal, int chapter, bool unlockEverything) =>
        unlockEverything || normal != null && normal.ChaptersWon.Contains(chapter);

    /// <summary>Whether class deck <paramref name="d"/> is open: the class's boss wins on the mode's record reach its BossWins (or UnlockEverything).</summary>
    internal static bool DeckOpen(RetailClassDeck d, RetailProgress p, string cls, bool unlockEverything) =>
        unlockEverything || d.BossWins <= 0 || p != null && p.BossWinsOf(cls) >= d.BossWins;

    /// <summary>Whether class power <paramref name="w"/> is open: no counter (subkey 0, the basic power), its counter on the mode's record at its value, or UnlockEverything.</summary>
    internal static bool PowerOpen(RetailClassPower w, RetailProgress p, bool unlockEverything) =>
        unlockEverything || w.Subkey == 0 || w.Counter == null || p != null && p.CounterOf(w.Counter) >= w.Value;

    /// <summary>
    /// The anomaly preview (owner Q8; plan Open O9, provisional): with the toggle on and no preview, one anomaly uniform over the
    /// data's pool on <see cref="RetailRun.AnomalyStream"/> of <paramref name="seed"/>; a stored preview is kept (turning the toggle
    /// off and on again does not reroll).
    /// </summary>
    internal static void EnsureAnomaly(RetailAdventureData d, RetailProgress p, long seed)
    {
        if (d.Anomaly == null || d.Anomaly.Pool.Count == 0 || !p.AnomalyOn || p.AnomalyPreview != null) return;
        p.AnomalyPreview = d.Anomaly.Pool[StableSeed.Index(StableSeed.Derive(seed, RetailRun.AnomalyStream, 0), d.Anomaly.Pool.Count)];
    }

    /// <summary>
    /// Starts a Heist run from the loadout on <paramref name="p"/> (the mode's record) on <paramref name="seed"/>: with the toggle on,
    /// the preview's anomaly (rolled now when none is stored), which is then cleared; with the toggle off none, and a stored preview
    /// stays for a later run (Open O9).
    /// </summary>
    internal static RetailRunState StartHeistRun(RetailRun rules, RetailProgress p, bool heroic, long seed)
    {
        var l = p.Loadout ?? throw new InvalidOperationException("No Heist loadout is chosen.");
        string anomaly = null;
        if (p.AnomalyOn)
        {
            EnsureAnomaly(rules.Data, p, seed);
            anomaly = p.AnomalyPreview;
        }
        var s = rules.NewHeistRun(l.Class, l.Chapter, l.DeckId, l.Power, heroic, anomaly, seed);
        if (p.AnomalyOn) p.AnomalyPreview = null;
        return s;
    }

    // ------------------------------------------------------------------ the Tombs of Terror (plan Task 11)

    /// <summary>The counter that holds explorer <paramref name="explorer"/>'s plague-lord-damage (subkeys 486-489: each explorer has its own).</summary>
    internal static string PlagueCounter(string explorer) => RetailRun.PlagueLordDamage + "/" + explorer;

    /// <summary>
    /// The record that holds the run's Plague Lord Health: the mode's own (<paramref name="heroic"/> for a Heroic run) when
    /// plagueLords.perMode is true, the Normal record when it is false. While perMode is open (Q3) it is the mode's own; a Heroic
    /// Plague Lord fight is blocked by Q3 anyway (<see cref="RetailRun.Blocked"/>), so no stand-in is needed.
    /// </summary>
    internal static RetailProgress PlagueStore(RetailAdventureData d, RetailProgress normal, RetailProgress heroic, bool heroicRun)
    {
        if (!heroicRun) return normal;
        return d.PlagueLords?.PerMode?.Value == false ? normal : heroic;
    }

    /// <summary>
    /// The Health chapter <paramref name="chapter"/>'s Plague Lord starts its next fight with: the Health stored on
    /// <paramref name="store"/>, or the mode's start (plagueLords.normalStart; heroicStart, which throws while it is open, Q3).
    /// </summary>
    internal static int StagePlagueLord(RetailAdventureData d, RetailProgress store, int chapter, bool heroic)
    {
        var row = store?.PlagueHealth.FirstOrDefault(h => h.Chapter == chapter);
        if (row != null) return row.Health;
        var pl = d.PlagueLords ?? throw new InvalidOperationException("The adventure " + d.Id + " has no Plague Lords.");
        if (!heroic) return pl.NormalStart;
        return pl.HeroicStart?.Value ?? throw new InvalidOperationException("The Heroic Plague Lord start Health is open (" + pl.HeroicStart?.Open + ").");
    }

    /// <summary>
    /// Records a Plague Lord fight's end on <paramref name="store"/>: a loss or concede stores the Health left; a win stores the mode's
    /// start again and adds (explorer, chapter) to PlagueWins on <paramref name="mode"/> (the mode's own record; null: the store); a
    /// tie never reaches here (reading R8: <see cref="RetailRun.PlagueResultFor"/> reports none).
    /// </summary>
    internal static void RecordPlagueResult(RetailAdventureData d, RetailProgress store, RetailPlagueResult r, RetailProgress mode = null)
    {
        if (store == null || r == null || r.Outcome == DungeonRunOutcome.Tie || r.Outcome == DungeonRunOutcome.Fault) return;
        var row = store.PlagueHealth.FirstOrDefault(h => h.Chapter == r.Chapter);
        if (r.Outcome == DungeonRunOutcome.Win)
        {
            // The start again: with the start known it is stored; with it open (a Heroic start, Q3, which no fight reaches) the row is
            // removed, and staging gives the start once it is answered.
            int? start = r.Heroic ? d.PlagueLords?.HeroicStart?.Value : d.PlagueLords?.NormalStart;
            if (start == null) { if (row != null) store.PlagueHealth.Remove(row); }
            else
            {
                if (row == null) store.PlagueHealth.Add(row = new RetailPlagueHealth { Chapter = r.Chapter });
                row.Health = start.Value;
            }
            var wins = mode ?? store;
            if (r.Explorer != null && !wins.PlagueWins.Any(w => w.Explorer == r.Explorer && w.Chapter == r.Chapter))
                wins.PlagueWins.Add(new RetailPlagueWin { Explorer = r.Explorer, Chapter = r.Chapter });
            return;
        }
        if (row == null) store.PlagueHealth.Add(row = new RetailPlagueHealth { Chapter = r.Chapter });
        row.Health = Math.Max(1, r.HealthLeft);
    }

    /// <summary>
    /// Stages the Plague Lord of <paramref name="s"/>'s next fight: when that fight is a Plague Lord's, the run's PlagueLordHealth is the
    /// Health on <paramref name="store"/> (<see cref="StagePlagueLord"/>); 0 (the start, <see cref="RetailRun.PlagueHealthOf"/>) while
    /// the start is open. Nothing for any other fight or an ended run.
    /// </summary>
    internal static void StageIfDue(RetailRun rules, RetailRunState s, RetailProgress store)
    {
        if (s == null || !s.Active || s.Tavern != null || s.Bosses == null || s.Wins < 0 || s.Wins >= s.Bosses.Count) return;
        if (!rules.IsPlagueLord(s.Bosses[s.Wins]) || rules.IsFinale(s)) return;
        var pl = rules.Data.PlagueLords;
        bool known = !s.Heroic || pl.HeroicStart?.Value != null || store?.PlagueHealth.Any(h => h.Chapter == s.Chapter) == true;
        s.PlagueLordHealth = known ? StagePlagueLord(rules.Data, store, s.Chapter, s.Heroic) : 0;
    }

    /// <summary>
    /// Whether chapter <paramref name="chapter"/> is open in its mode: a Heroic chapter needs its Normal chapter won
    /// (<see cref="HeroicChapterOpen"/>), and a chapter with the chapters-completed gate (Chapter V) needs its listed chapters won on
    /// <paramref name="mode"/>, the mode's own record (Q11, reading R3). UnlockEverything opens every chapter.
    /// </summary>
    internal static bool ChapterOpen(RetailAdventureData d, RetailProgress mode, RetailProgress normal, int chapter, bool heroic, bool unlockEverything)
    {
        if (unlockEverything) return true;
        var ch = d.ChapterAt(chapter);
        if (ch == null) return false;
        if (heroic && !HeroicChapterOpen(normal, chapter, false)) return false;
        if (ch.Gate == RetailAdventureData.GateChaptersCompleted && !ch.GateChapters.All(c => mode != null && mode.ChaptersWon.Contains(c))) return false;
        return true;
    }

    /// <summary>
    /// The card signature treasure <paramref name="t"/> of explorer <paramref name="explorer"/> offers on the mode's record
    /// <paramref name="p"/>: null while it is locked (boss-wins, plague-lord-damage or run-wins below its value; UnlockEverything opens
    /// it); its Sr card (<see cref="RetailLoadoutTreasure.Upgrade"/>) once the explorer has beaten UpgradeValue different Plague Lords
    /// in this mode (PlagueWins; the finale never counts, reading R6), else its card.
    /// </summary>
    internal static string SignatureOffered(RetailLoadoutTreasure t, RetailProgress p, string explorer, bool unlockEverything)
    {
        bool open;
        switch (t.Condition)
        {
            case RetailAdventureData.SigFree: open = true; break;
            case RetailAdventureData.SigBossWins: open = p != null && p.BossWinsOf(explorer) >= t.Value; break;
            case RetailAdventureData.SigPlagueDamage: open = p != null && p.CounterOf(PlagueCounter(explorer)) >= t.Value; break;
            case RetailAdventureData.SigRunWins: open = p != null && p.RunWinsOf(explorer) >= t.Value; break;
            default: open = false; break;
        }
        if (!open && !unlockEverything) return null;
        if (t.Upgrade != null && t.UpgradeValue > 0 && p != null
            && p.PlagueWins.Where(w => w.Explorer == explorer).Select(w => w.Chapter).Distinct().Count() >= t.UpgradeValue) return t.Upgrade;
        return t.Card;
    }

    /// <summary>Explorer <paramref name="explorer"/>'s open powers on the mode's record (<see cref="PowerOpen"/>), for <see cref="RetailRun.UnlockedPowers"/>.</summary>
    internal static IReadOnlyList<string> UnlockedPowers(RetailAdventureData d, RetailProgress p, string explorer, bool unlockEverything)
    {
        var row = d.FindClass(explorer);
        if (row == null) return new List<string>();
        if (row.Powers.Count == 0) return new List<string> { row.Power };
        return row.Powers.Where(w => PowerOpen(w, p, unlockEverything)).Select(w => w.Power).ToList();
    }

    /// <summary>Explorer <paramref name="explorer"/>'s offered signature treasures on the mode's record (<see cref="SignatureOffered"/>), for <see cref="RetailRun.UnlockedSignatures"/>.</summary>
    internal static IReadOnlyList<string> UnlockedSignatures(RetailAdventureData d, RetailProgress p, string explorer, bool unlockEverything) =>
        d.FindClass(explorer)?.Signatures.OrderBy(t => t.Sort).Select(t => SignatureOffered(t, p, explorer, unlockEverything)).Where(c => c != null).ToList()
        ?? new List<string>();

    /// <summary>
    /// Starts a Tombs run from the loadout on <paramref name="p"/> (the mode's record) on <paramref name="seed"/>
    /// (<see cref="RetailRun.NewTombsRun"/>): the anomaly as <see cref="StartHeistRun"/> does, but only in a chapter that allows one
    /// (Chapter V never carries one, and a stored preview stays for a later run); with <paramref name="plagueStore"/> the Plague Lord
    /// of the first fight is staged (<see cref="StageIfDue"/>).
    /// </summary>
    internal static RetailRunState StartTombsRun(RetailRun rules, RetailProgress p, bool heroic, long seed, RetailProgress plagueStore = null)
    {
        var l = p.Loadout ?? throw new InvalidOperationException("No Tombs loadout is chosen.");
        var ch = rules.Data.ChapterAt(l.Chapter) ?? throw new ArgumentException("The adventure " + rules.Data.Id + " has no chapter " + l.Chapter + ".");
        string anomaly = null;
        bool useAnomaly = p.AnomalyOn && ch.AllowsAnomaly;
        if (useAnomaly)
        {
            EnsureAnomaly(rules.Data, p, seed);
            anomaly = p.AnomalyPreview;
        }
        var s = rules.NewTombsRun(l.Class, l.Chapter, l.DeckId, l.Power, l.Signature, heroic, anomaly, seed);
        if (useAnomaly) p.AnomalyPreview = null;
        if (plagueStore != null) StageIfDue(rules, s, plagueStore);
        return s;
    }

    private static void Bump(List<RetailCount> counts, string cls)
    {
        var row = counts.FirstOrDefault(c => c.Class == cls);
        if (row == null) counts.Add(row = new RetailCount { Class = cls });
        row.Count++;
    }
}
