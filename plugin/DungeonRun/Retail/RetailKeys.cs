using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.CardSets.DungeonRun;

// The projection of a retail run and its progress onto the client's adventure save keys (plan Task 7; client map
// docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md §B-§F; Monster Hunt: the GIL addendum
// docs/superpowers/specs/2026-12-05-monster-hunt-retail-client-map.md, "GIL map"; Rumble Run: the TRL addendum
// docs/superpowers/specs/2026-12-05-rumble-run-retail-client-map.md, "TRL map"), the picks the client's own writes carry, and the
// driver's decisions. Subkeys are named by their GameSaveKeySubkeyId member name: this layer has no client type, and the
// driver parses each name (a name its client lacks aborts the session). Values are written to the client's memory cache
// only (SaveSubkeyToLocalCache); nothing here touches the client's retail save data.

/// <summary>One subkey value: by member name (<see cref="Subkey"/>), or by number (<see cref="Id"/>, a replayed client write).</summary>
internal sealed class RetailKeyValue
{
    internal string Subkey;
    /// <summary>The GameSaveKeySubkeyId value when <see cref="Subkey"/> is null (RetailKeys.Client).</summary>
    internal int Id;
    internal long[] Values;

    public override string ToString() => (Subkey ?? Id.ToString()) + "=" + string.Join(",", Values ?? new long[0]);
}

internal static class RetailKeys
{
    internal const string Prefix = "DUNGEON_CRAWL_";
    internal const string IsRunActive = Prefix + "IS_RUN_ACTIVE", DeckClass = Prefix + "DECK_CLASS",
        SelectedHeroClass = Prefix + "PLAYER_SELECTED_HERO_CLASS", HeroCardDbId = Prefix + "HERO_CARD_DB_ID", HeroPower = Prefix + "HERO_POWER",
        DeckCardList = Prefix + "DECK_CARD_LIST", BossesDefeated = Prefix + "BOSSES_DEFEATED", BossesFought = Prefix + "BOSSES_FOUGHT_LIST",
        NextBossFight = Prefix + "NEXT_BOSS_FIGHT", NextBossHealth = Prefix + "NEXT_BOSS_HEALTH", HeroHealth = Prefix + "HERO_HEALTH",
        TreasureOption = Prefix + "TREASURE_OPTION", LootOptionA = Prefix + "LOOT_OPTION_A", LootOptionB = Prefix + "LOOT_OPTION_B",
        LootOptionC = Prefix + "LOOT_OPTION_C", ChosenTreasure = Prefix + "PLAYER_CHOSEN_TREASURE", ChosenLoot = Prefix + "PLAYER_CHOSEN_LOOT",
        BossLostTo = Prefix + "BOSS_LOST_TO", SeenRunComplete = Prefix + "HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE",
        TotalBossWins = Prefix + "ALL_CLASSES_TOTAL_BOSS_WINS", TotalRunWins = Prefix + "ALL_CLASSES_TOTAL_RUN_WINS",
        ShrineOptions = Prefix + "SHRINE_OPTIONS", ChosenShrine = Prefix + "PLAYER_CHOSEN_SHRINE";

    /// <summary>The pick kinds <see cref="PickFromWrite"/> gives: a passive or treasure offer, a loot offer, a shrine offer (TRL map §B.3).</summary>
    internal const string PickTreasure = "treasure", PickLoot = "loot", PickShrine = "shrine";
    /// <summary>Commander Bolan's reward offer (the Heist, RetailRun.PickReward); Task 15 maps the client's write onto it.</summary>
    internal const string PickReward = "reward";

    /// <summary>Map §E: NEXT_BOSS_FIGHT is read at the wing's sorted unlock index; every slot names the next boss.</summary>
    internal const int NextBossSlots = 8;

    internal static string RunWinsKey(string cls) => Prefix + cls + "_RUN_WINS";
    internal static string BossWinsKey(string cls) => Prefix + cls + "_BOSS_WINS";

    /// <summary>
    /// The server key's values (map §B no-run set, the active-run set, §C run-end set, §D counters) of <paramref name="run"/>
    /// (null: no run) under <paramref name="rules"/> (its data, boss heroes and Health curve). <paramref name="dbId"/> turns a
    /// card id into the client's dbId (0 or less: unknown, left out).
    /// </summary>
    internal static IReadOnlyList<RetailKeyValue> Server(RetailRun rules, RetailRunState run, RetailProgress p, Func<string, long> dbId)
    {
        var d = rules.Data;
        var keys = new List<RetailKeyValue>();
        void W(string subkey, IEnumerable<long> values) => keys.Add(new RetailKeyValue { Subkey = subkey, Values = values.ToArray() });
        IEnumerable<long> Ids(IEnumerable<string> ids) => ids.Select(id => id == null ? 0 : dbId(id)).Where(v => v > 0);
        p = p ?? new RetailProgress();

        Counters(d, p, keys);

        if (run == null)
        {
            // §B no-run set: no run, nothing defeated or lost; the latest run end (if any) was seen.
            W(SeenRunComplete, new long[] { 1 });
            ShrineOffer(d, p, keys, dbId);
            return keys;
        }

        var row = d.FindClass(run.Class);
        string HeroOf(string encounter) => rules.Shared.Data.Bosses.FirstOrDefault(b => b.Id == encounter)?.HeroCard;
        var beaten = run.Bosses.Take(Math.Min(run.Wins, run.Bosses.Count)).Select(HeroOf).ToList();
        bool ended = run.Phase == RetailPhase.Won || run.Phase == RetailPhase.Lost;
        W(IsRunActive, new long[] { ended ? 0 : 1 });
        if (row != null)
        {
            W(DeckClass, new long[] { row.TagClass });
            W(SelectedHeroClass, new long[] { row.TagClass });
        }
        long power = dbId(DungeonRunSetup.PlanPower(run.Power, run.Passives) ?? "");
        if (power > 0) W(HeroPower, new[] { power });
        W(DeckCardList, Ids(DeckCards(run)));
        W(BossesDefeated, Ids(beaten));
        W(BossesFought, Ids(beaten));
        if (ended)
        {
            // §C run-end set: the graveyard shows it until the client writes HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE.
            if (run.Phase == RetailPhase.Lost && run.LostTo != null) W(BossLostTo, Ids(new[] { HeroOf(run.LostTo) }));
            W(SeenRunComplete, new long[] { 0 });
            // TRL map §B.5: the next offer (drawn at the run end) is already in place; the graveyard does not read it.
            ShrineOffer(d, p, keys, dbId);
            return keys;
        }
        string next = run.Wins < run.Bosses.Count ? run.Bosses[run.Wins] : null;
        if (next != null)
        {
            long nextHero = Ids(new[] { HeroOf(next) }).FirstOrDefault();
            if (nextHero > 0) W(NextBossFight, Enumerable.Repeat(nextHero, NextBossSlots));
            W(NextBossHealth, new long[] { rules.BossHealth(run) });
        }
        W(HeroHealth, new long[] { rules.HeroHealth(run) });
        // Pending offers only; PLAYER_CHOSEN_* stay unset (0), which is "not picked yet" (map §E).
        if (run.PendingTreasure != null && run.PendingTreasure.Offered.Count > 0) W(TreasureOption, Ids(run.PendingTreasure.Offered));
        string[] lootKeys = { LootOptionA, LootOptionB, LootOptionC };
        for (int i = 0; i < run.PendingLoot.Count && i < lootKeys.Length; i++)
        {
            var bundle = run.PendingLoot[i];
            // GIL map §E: entry 0 is the crate's title card and 0 is "no title"; a boss drop (no title) keeps that slot as 0, or
            // the client would read the drop card as the title and show an empty crate. A titled bundle is written as before.
            W(lootKeys[i], bundle.IsDrop ? new long[] { 0 }.Concat(Ids(bundle.Cards)) : Ids(new[] { bundle.Title }.Concat(bundle.Cards)));
        }
        return keys;
    }

    // TRL map §B.1: a shrine adventure's offer (SHRINE_OPTIONS, the shrines' dbIds in offer order) and the pick
    // (PLAYER_CHOSEN_SHRINE, index + 1; 0 none). Nothing when the profile holds no offer: an empty SHRINE_OPTIONS would leave the
    // playmat empty (TRL map §B.2), and a missing one shows the client's fallback; the runtime draws the offer first
    // (RetailProgressRules.EnsureShrineOffer). Nothing for an adventure without shrines (LOOT, GIL).
    private static void ShrineOffer(RetailAdventureData d, RetailProgress p, List<RetailKeyValue> keys, Func<string, long> dbId)
    {
        if (!d.HasShrines || p.ShrineOffer == null || p.ShrineOffer.Count == 0) return;
        keys.Add(new RetailKeyValue { Subkey = ShrineOptions, Values = p.ShrineOffer.Select(id => dbId(id ?? "")).ToArray() });
        keys.Add(new RetailKeyValue { Subkey = ChosenShrine, Values = new long[] { p.ShrineChosen } });
    }

    // §D (GIL map §D.1): per-class counters (the class tray's and the adventurer picker's crowns, the playmat's kill counter) and
    // the totals nothing reads in this build.
    private static void Counters(RetailAdventureData d, RetailProgress p, List<RetailKeyValue> keys)
    {
        void W(string subkey, long value) => keys.Add(new RetailKeyValue { Subkey = subkey, Values = new[] { value } });
        foreach (var c in d.Classes)
        {
            W(BossWinsKey(c.Class), p.BossWinsOf(c.Class));
            W(RunWinsKey(c.Class), p.RunWinsOf(c.Class));
        }
        W(TotalBossWins, p.BossWins.Sum(c => c.Count));
        W(TotalRunWins, p.RunWins.Sum(c => c.Count));
    }

    /// <summary>
    /// The server key's values for a Final Challenge session (GIL map §F.6): the Final Challenge's subscene reads no save key, and
    /// the key is the mode-5 run's too (31/43), so only the shared progress counters of the mode-5 record
    /// (<paramref name="runProgress"/>) are written: no run, deck, offer or run-end subkey of either mode.
    /// </summary>
    internal static IReadOnlyList<RetailKeyValue> FinalChallenge(RetailFinalChallenge fc, RetailProgress runProgress)
    {
        var keys = new List<RetailKeyValue>();
        Counters(fc.Run.Data, runProgress ?? new RetailProgress(), keys);
        return keys;
    }

    /// <summary>
    /// The run deck as the playmat lists it (map §E): the deck in order (an active treasure's run shell shown as its treasure
    /// card), then a shrine run's shrine (TRL map §D.2: as the client's own no-run list, DECK row then shrine), then the
    /// passives held.
    /// </summary>
    internal static IEnumerable<string> DeckCards(RetailRunState run)
    {
        foreach (var id in run.Deck)
        {
            var content = id == null ? null : DungeonRunContent.ForShell(id);
            yield return content != null && run.Treasures.Contains(content.Key) ? content.Key : id;
        }
        if (run.Shrine != null) yield return run.Shrine;
        foreach (var id in run.Passives) yield return id;
    }

    /// <summary>The client key's values: the client's own kept writes, replayed by number.</summary>
    internal static IReadOnlyList<RetailKeyValue> Client(RetailProgress p) =>
        (p?.ClientKeys ?? new List<RetailKey>()).Select(k => new RetailKeyValue { Id = k.Subkey, Values = (k.Values ?? new List<long>()).ToArray() }).ToList();

    /// <summary>
    /// The pick a client write carries: PLAYER_CHOSEN_TREASURE / PLAYER_CHOSEN_LOOT / PLAYER_CHOSEN_SHRINE with a value n &gt; 0
    /// is offer n - 1 ("treasure", "loot" or "shrine"); anything else is null.
    /// </summary>
    internal static (string Kind, int Index)? PickFromWrite(string subkey, long[] values)
    {
        string kind = subkey == ChosenTreasure ? PickTreasure : subkey == ChosenLoot ? PickLoot : subkey == ChosenShrine ? PickShrine : null;
        if (kind == null || values == null || values.Length == 0 || values[0] <= 0 || values[0] > int.MaxValue) return null;
        return (kind, (int)values[0] - 1);
    }
}

internal static class RetailDriverRules
{
    // Map §F: the server-key writes the driver keeps (the picks, the shrine pick of TRL map §B.3, the run-end dismissal, the hero
    // class); every other is denied.
    private static readonly HashSet<string> KeptServer = new HashSet<string>(StringComparer.Ordinal)
    {
        RetailKeys.ChosenTreasure, RetailKeys.ChosenLoot, RetailKeys.SeenRunComplete, RetailKeys.SelectedHeroClass, RetailKeys.ChosenShrine,
    };
    // Map §F client key: the same marks as NativeDungeonRunPicker.ClientSaveMarks.
    private static readonly string[] ClientMarks = { "_HAS_SEEN_", "NEWLY_UNLOCKED", "TUTORIAL" };

    internal static bool KeepServerWrite(string subkey) => subkey != null && KeptServer.Contains(subkey);

    internal static bool KeepClientWrite(string subkey) => subkey != null && ClientMarks.Any(m => subkey.Contains(m));

    internal const string PlayClient = "client", PlayStart = "start", PlayIgnore = "ignore";

    /// <summary>
    /// The playmat's Play with no run (TRL map §C.3): an adventure without shrines lets the client open its hero choice ("client":
    /// the class tray, LOOT map §B.3; the adventurer picker, GIL map §B.1); a shrine adventure skips hero select, so with a picked
    /// shrine (<paramref name="shrineChosen"/> &gt; 0) the driver starts the shrine's run and round 1 ("start"), and with none the
    /// press is ignored ("ignore": the playmat still shows the shrine offer).
    /// </summary>
    internal static string PlayWithoutRun(RetailAdventureData d, int shrineChosen) =>
        d == null || !d.HasShrines ? PlayClient : shrineChosen > 0 ? PlayStart : PlayIgnore;

    /// <summary>Map §B: the playmat (DUNGEON_CRAWL) always comes first, with or without a run (row 1158; TRL map §A.4: row 1168 too).</summary>
    internal static string EntrySubscene(RetailRunState run) => "DUNGEON_CRAWL";

    /// <summary>
    /// The subscene a session of (<paramref name="d"/>, <paramref name="mode"/>) enters: the data's Final Challenge mode its
    /// row's BONUS_CHALLENGE (GIL map §A.4, §F.1), any other mode the playmat as <see cref="EntrySubscene(RetailRunState)"/>
    /// (row 1159 neither picks the hero first nor selects a chapter, GIL map §B.1).
    /// </summary>
    internal static string EntrySubscene(RetailAdventureData d, int mode, RetailRunState run) =>
        d?.FinalChallenge != null && mode == d.FinalChallenge.ModeId ? "BONUS_CHALLENGE" : EntrySubscene(run);

    /// <summary>
    /// The Final Challenge wing's progress the driver answers (GIL map §F.5; mission 349 requires 1 and grants 2): 2 once the
    /// fight was won, 1 while its gate is open, else 0.
    /// </summary>
    internal static int WingProgress(bool gateMet, bool fcWon) => fcWon ? 2 : gateMet ? 1 : 0;

    internal enum AfterFight { ReopenPlaymat, ReopenRunEnd }

    /// <summary>After a fight: a won or lost run reopens on its run end (map §C); any other phase on the playmat.</summary>
    internal static AfterFight AfterOutcome(RetailPhase phase) =>
        phase == RetailPhase.Won || phase == RetailPhase.Lost ? AfterFight.ReopenRunEnd : AfterFight.ReopenPlaymat;

    internal enum AbortAction { HubKeepRun }

    /// <summary>Back, Escape, a failed load or any fault on the driver's path: to the HUB, the run kept, whatever the phase.</summary>
    internal static AbortAction OnAbort(string phase) => AbortAction.HubKeepRun;

    /// <summary>A profile switch ends an active session (true: end it); the run stays in the old profile's file.</summary>
    internal static bool OnProfileChanged(bool active) => active;

    internal const string OwnerCombined = "combined", OwnerRetail = "retail", RouteRunHub = "run-hub", RouteAdventure = "adventure";

    /// <summary>
    /// Where a finished run fight returns (plan Task 10, Review Focus 4): a retail fight to its adventure's screens, a combined
    /// fight (or any other owner) to the combined run hub.
    /// </summary>
    internal static string FightRoute(string owner) => owner == OwnerRetail ? RouteAdventure : RouteRunHub;
}
