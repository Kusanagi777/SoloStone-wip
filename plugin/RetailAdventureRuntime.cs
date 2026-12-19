using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using SabberStoneCore.CardSets.DungeonRun;
using UnityEngine;

/// <summary>
/// Plugin host for the retail solo adventures (plan Task 10; design 5.1-5.4): each adventure's embedded data, checked at load
/// against the shared Dungeon Run encounters and the client (an adventure the client cannot show is unavailable, with its
/// reasons); the active profile's retail-adventures.xml sidecar (a run left mid-match resumes at its pre-match); the run API
/// the native driver calls (new run, picks, the client's kept writes, the fight); and the fight's outcome, recorded before the
/// flagged Pending is dropped (as the combined mode's). A retail fight never touches dungeon-run.xml, never opens the combined
/// run hub and never raises its fight-closed event. Log lines are LogWarning lines prefixed RETAIL_ADVENTURE.
/// </summary>
internal static class RetailAdventureRuntime
{
    /// <summary>The adventures this build carries: adventure id (the client's AdventureDbId member name) -> embedded data.</summary>
    private static readonly Dictionary<string, string> Resources = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["LOOT"] = "SoloStone.Retail.loot-v1.json",
        ["GIL"] = "SoloStone.Retail.gil-v1.json",
        // Rumble Run (plan docs/superpowers/plans/2026-12-05-rumble-run-retail.md Task 11; TRL client map
        // docs/superpowers/specs/2026-12-05-rumble-run-retail-client-map.md).
        ["TRL"] = "SoloStone.Retail.trl-v1.json",
        // The Dalaran Heist, Normal (mode 5) and Heroic (mode 7) (plan docs/superpowers/plans/2026-12-06-dalaran-heist-retail.md
        // Task 16; DAL client map docs/superpowers/specs/2026-12-06-dalaran-heist-retail-client-map.md).
        ["DALARAN"] = "SoloStone.Retail.dal-v1.json",
        // Tombs of Terror, Normal (mode 5) and Heroic (mode 7) (plan docs/superpowers/plans/2026-12-06-tombs-of-terror-retail.md
        // Task 15; ULD client map docs/superpowers/specs/2026-12-06-tombs-of-terror-retail-client-map.md).
        ["ULDUM"] = "SoloStone.Retail.uld-v1.json",
    };
    internal const string BucketsResource = "SoloStone.Retail.buckets.json";

    /// <summary>[Adventures] UnlockEverything (OfflineProbe): opens every retail adventure; grants and changes nothing.</summary>
    internal static ConfigEntry<bool> UnlockEverything;
    internal static bool UnlockEverythingOn => UnlockEverything != null && UnlockEverything.Value;

    internal static Action<string> Log = message => Debug.LogWarning("RETAIL_ADVENTURE " + message);

    private static readonly object Gate = new object();
    private static Dictionary<string, RetailRun> rules;
    private static Dictionary<string, List<string>> disabled;
    private static RetailAdventureSave save;
    private static string loadedDirectory;

    // ------------------------------------------------------------------ data

    /// <summary>The adventure ids this build carries.</summary>
    internal static IEnumerable<string> Adventures => Resources.Keys;

    /// <summary>The adventure's rules, or null when it is unavailable (see <see cref="DisabledReasons"/>) or unknown.</summary>
    internal static RetailRun Rules(string adventure)
    {
        EnsureLoaded();
        lock (Gate) return adventure != null && rules != null && rules.TryGetValue(adventure, out var run) ? run : null;
    }

    /// <summary>Why the adventure is unavailable, one line per failed check; empty when available.</summary>
    internal static IReadOnlyList<string> DisabledReasons(string adventure)
    {
        EnsureLoaded();
        lock (Gate)
        {
            if (adventure == null || !Resources.ContainsKey(adventure)) return new[] { "this build carries no adventure " + (adventure ?? "(none)") };
            if (disabled == null) return new[] { "the client has not finished loading" };
            return disabled.TryGetValue(adventure, out var reasons) ? reasons : new List<string>();
        }
    }

    /// <summary>True when at least one retail adventure is available (the HUB's Modes face opens Solo Adventures).</summary>
    internal static bool AnyAvailable => Adventures.Any(a => Rules(a) != null);

    private static void EnsureLoaded()
    {
        lock (Gate)
        {
            if (disabled != null) return;
            // As DungeonRunRuntime: before the bridge is ready every client answer is "no"; report not-ready without caching it.
            if (!ClientBridge.Ready) return;
            var shared = DungeonRunRuntime.Rules;
            var loadedRules = new Dictionary<string, RetailRun>(StringComparer.Ordinal);
            var reasons = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var entry in Resources)
            {
                var errors = new List<string>();
                try
                {
                    if (shared == null)
                        errors.Add("the shared Dungeon Run data is unavailable: " + string.Join("; ", DungeonRunRuntime.DisabledReasons.Take(3)));
                    else
                    {
                        var data = RetailAdventureData.Parse(Read(entry.Value), Read(BucketsResource));
                        if (data.Id != entry.Key) errors.Add("the data file names adventure " + data.Id + ", expected " + entry.Key);
                        // Matches send engine ids through NativeMatch.TransportCardId, so check the id the client is sent.
                        errors.AddRange(RetailAdventureValidator.Validate(data, shared.Data, id => ClientBridge.ClientKnowsCard(NativeMatch.TransportCardId(id))));
                        if (!ClientBridge.NativeCardBackKnown(data.BossCardBack)) errors.Add("boss card back " + data.BossCardBack + " is unknown to the client");
                        if (data.Rewards?.CardBack != null && !ClientBridge.NativeCardBackKnown(data.Rewards.CardBack.Id))
                            errors.Add("reward card back " + data.Rewards.CardBack.Id + " is unknown to the client");
                        // The Heist's Heroic mode: its own boss card back (169) and reward card back (DAL map §J).
                        if (data.Heroic != null && !ClientBridge.NativeCardBackKnown(data.Heroic.BossCardBack))
                            errors.Add("Heroic boss card back " + data.Heroic.BossCardBack + " is unknown to the client");
                        if (data.Heroic?.CardBack != null && !ClientBridge.NativeCardBackKnown(data.Heroic.CardBack.Id))
                            errors.Add("Heroic reward card back " + data.Heroic.CardBack.Id + " is unknown to the client");
                        if (errors.Count == 0) loadedRules[entry.Key] = new RetailRun(data, shared);
                    }
                }
                catch (Exception failure) { errors.Add("data failed to load: " + failure.GetType().Name + ": " + failure.Message); }
                reasons[entry.Key] = errors;
                foreach (string reason in errors.Take(20)) Log?.Invoke(entry.Key + " disabled: " + reason);
                if (errors.Count > 20) Log?.Invoke(entry.Key + " disabled: ...and " + (errors.Count - 20) + " more");
                if (errors.Count == 0) Log?.Invoke(entry.Key + " ready: " + loadedRules[entry.Key].Data.Classes.Count + " classes, "
                    + loadedRules[entry.Key].Data.Rounds.Count + " rounds");
            }
            rules = loadedRules;
            disabled = reasons;
        }
    }

    private static string Read(string resourceName)
    {
        using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new InvalidDataException("Missing embedded resource: " + resourceName))
        using (var reader = new StreamReader(stream))
            return reader.ReadToEnd();
    }

    // ------------------------------------------------------------------ one-way unlock sharing (combined Wild run spec D8)

    /// <summary>The retail-to-combined unlock table (generated by tools/retail_unlocks.py; RetailUnlocks).</summary>
    internal const string UnlocksResource = "SoloStone.DungeonRun.retail-unlocks-v1.json";
    private static readonly object UnlockGate = new object();
    private static RetailUnlockSource unlockSource;
    private static bool unlockSourceBuilt;

    /// <summary>
    /// DungeonRunRuntime.SharedUnlocksSource: the combined unlock keys the retail progress in <paramref name="profileDirectory"/>
    /// opens (RetailUnlockSource: retail-adventures.xml read only, never written or created; re-read when it changed). The table and
    /// every adventure's data are parsed once from the embedded files, independently of whether the client can show an adventure,
    /// and checked against the combined <paramref name="combined"/> data (RetailUnlocks.Validate); a table that fails shares nothing.
    /// The [Adventures] UnlockEverything switch is not progress and opens nothing here.
    /// </summary>
    internal static IReadOnlyCollection<string> CombinedUnlocks(string profileDirectory, DungeonRunData combined)
    {
        RetailUnlockSource source;
        lock (UnlockGate)
        {
            if (!unlockSourceBuilt && combined != null) { unlockSourceBuilt = true; unlockSource = BuildUnlockSource(combined); }
            source = unlockSource;
        }
        return source?.Current(profileDirectory) ?? new HashSet<string>(StringComparer.Ordinal);
    }

    private static RetailUnlockSource BuildUnlockSource(DungeonRunData combined)
    {
        Action<string> log = line => Log?.Invoke("combined unlocks: " + line);
        try
        {
            var adventures = new Dictionary<string, RetailAdventureData>(StringComparer.Ordinal);
            foreach (string resource in Resources.Values)
            {
                var data = RetailAdventureData.Parse(Read(resource), Read(BucketsResource));
                adventures[data.Id] = data;
            }
            var table = RetailUnlockTable.Parse(Read(UnlocksResource));
            var errors = RetailUnlocks.Validate(table, adventures, combined);
            foreach (string error in errors.Take(20)) log(error);
            if (errors.Count > 0) { log("the table failed " + errors.Count + " checks: no retail unlock is shared"); return null; }
            log(table.Rows.Count + " rows over " + adventures.Count + " adventures");
            return new RetailUnlockSource(table, adventures, log);
        }
        catch (Exception failure) { log("the table failed to load (" + failure.GetType().Name + ": " + failure.Message + "): no retail unlock is shared"); return null; }
    }

    // ------------------------------------------------------------------ save (retail-adventures.xml)

    private static RetailAdventureSave Save
    {
        get
        {
            lock (Gate)
            {
                string directory = LocalLadder.Profile?.DirectoryPath;
                if (directory == null) return null;
                if (save == null || directory != loadedDirectory)
                {
                    save = null;
                    var loaded = RetailAdventureStore.Load(directory);
                    // A run saved mid-match resumes at that round's pre-match (Review Focus 1), unless its fight is staged now.
                    if (!InRetailMatch)
                        foreach (var record in loaded.Adventures.Where(r => r.Run != null && r.Run.Phase == RetailPhase.InMatch))
                        {
                            record.Run.Phase = RetailPhase.PreMatch;
                            Log?.Invoke(record.Adventure + " run resumed at round " + RetailRun.Round(record.Run) + " pre-match");
                        }
                    save = loaded; loadedDirectory = directory; runsChecked = false;
                }
                DropUnplayableRuns();
                return save;
            }
        }
    }

    // Whether the save in memory had its stored runs checked against the loaded rules (DropUnplayableRuns).
    private static bool runsChecked;

    /// <summary>
    /// Once per loaded save, as soon as the rules are loaded: a stored run that no longer builds is deleted and the player starts
    /// fresh, not counted as a loss (owner 2026-12-05, review M5). Committed at once; a failed commit is logged (memory has no
    /// run, and the next change writes the file). Not while a fight is staged (its run built a moment ago).
    /// </summary>
    private static void DropUnplayableRuns()
    {
        lock (Gate)
        {
            if (runsChecked || save == null || InRetailMatch) return;
            EnsureLoaded();
            if (disabled == null) return;
            runsChecked = true;
            var dropped = RetailRun.DropUnplayable(save, Rules);
            foreach (string line in dropped) Log?.Invoke(line);
            if (dropped.Count == 0) return;
            try { RetailAdventureStore.Save(loadedDirectory, save); }
            catch (Exception failure) { Log?.Invoke("retail-adventures.xml commit failed after deleting a run: " + failure.Message); }
        }
    }

    /// <summary>
    /// The active profile's record of (<paramref name="adventure"/>, <paramref name="mode"/>), created in memory when missing;
    /// null with no profile open. Reloaded when the profile changes.
    /// </summary>
    internal static RetailAdventureRecord Record(string adventure, int mode)
    {
        lock (Gate)
        {
            var loaded = Save;
            if (loaded == null) return null;
            var record = loaded.Adventures.FirstOrDefault(a => a.Adventure == adventure && a.Mode == mode);
            return record ?? new RetailAdventureRecord { Adventure = adventure, Mode = mode };
        }
    }

    /// <summary>
    /// Duels (HANDOFF 3.18): the mode's record in the save in memory (its run and record), or an empty one when the save holds
    /// none; null with no profile open. Read only: DuelsRuntime changes it through <see cref="Mutate"/> (one file, one writer).
    /// </summary>
    internal static DuelsModeRecord DuelsRecord(int mode)
    {
        lock (Gate)
        {
            var loaded = Save;
            if (loaded == null) return null;
            return loaded.Duels?.FirstOrDefault(d => d.Mode == mode) ?? new DuelsModeRecord { Mode = mode };
        }
    }

    /// <summary>The directory of the save in memory (the profile it belongs to), or null.</summary>
    internal static string LoadedDirectory { get { lock (Gate) return loadedDirectory; } }

    /// <summary>Applies a change and commits it; on any throw (the commit included) the save goes back to its copy.</summary>
    internal static void Mutate(Action<RetailAdventureSave> change)
    {
        lock (Gate)
        {
            var loaded = Save ?? throw new InvalidOperationException("No profile is open.");
            var snapshot = RetailAdventureStore.Clone(loaded);
            try
            {
                change(loaded);
                RetailAdventureStore.Save(loadedDirectory, loaded);
            }
            catch
            {
                RetailAdventureStore.Restore(loaded, snapshot);
                throw;
            }
        }
    }

    /// <summary>
    /// A run left InMatch with no fight staged (a record that failed every attempt, a stage that never started): restaged at
    /// its pre-match, as a load would.
    /// </summary>
    internal static void RestageStale(string adventure, int mode)
    {
        if (InRetailMatch || LocalLadder.Screen != "Menu" || LocalLadder.Profile?.HasPendingMatch != false) return;
        var record = Record(adventure, mode);
        if (record?.Run == null || record.Run.Phase != RetailPhase.InMatch) return;
        Mutate(s => { var r = s.For(adventure, mode); if (r.Run?.Phase == RetailPhase.InMatch) r.Run.Phase = RetailPhase.PreMatch; });
        Log?.Invoke(adventure + " stale fight restaged at round " + RetailRun.Round(record.Run));
    }

    // ------------------------------------------------------------------ run API (NativeAdventureDriver)

    /// <summary>
    /// Starts and commits a run of <paramref name="cls"/> (the data's class name) on a random seed. A finished run still on
    /// the record (its end screen not dismissed) is replaced: its end was already recorded. Null on success, else the refusal.
    /// </summary>
    internal static string NewRun(string adventure, int mode, string cls)
    {
        var run = Rules(adventure);
        if (run == null) return "This adventure is unavailable.";
        // A shrine adventure (Rumble Run) starts its runs from the picked shrine (StartFight, TRL map §C.3), never from a class
        // tray or adventurer picker: such a run would hold no shrine and no starter.
        if (run.Data.HasShrines) return "Choose a shrine first.";
        // A chapter adventure (the Heist) starts its runs from the locked-in loadout (StartFight, DAL map §B-§D).
        if (run.Data.HasChapters) return "Choose a chapter, a deck and a Hero Power first.";
        try
        {
            var record = Record(adventure, mode);
            if (record == null) return "No profile is open.";
            if (record.Run != null && record.Run.Active) return "A run is already in progress.";
            long seed = DungeonRunRuntime.RandomSeed();
            RetailRunState state = null;
            Mutate(s => { state = run.NewRun(cls, seed); s.For(adventure, mode).Run = state; });
            Log?.Invoke(adventure + " new run class=" + state.Class + " seed=" + seed + " bosses=" + string.Join(",", state.Bosses));
            return null;
        }
        catch (ArgumentException refusal) { return refusal.Message; }
        catch (InvalidOperationException refusal) { return refusal.Message; }
        catch (Exception failure) { return "The run could not start: " + failure.Message; }
    }

    /// <summary>
    /// Takes offer <paramref name="index"/> of the open "treasure" (passive or treasure) or "loot" offer, committed; "shrine" (TRL map
    /// §B.3) picks offered shrine <paramref name="index"/> on the record's progress while no run is in progress.
    /// </summary>
    internal static void Pick(string adventure, int mode, string kind, int index)
    {
        var run = Rules(adventure) ?? throw new InvalidOperationException("This adventure is unavailable.");
        Mutate(s =>
        {
            var record = s.For(adventure, mode);
            if (kind == RetailKeys.PickShrine)
            {
                if (!run.Data.HasShrines) throw new InvalidOperationException("The adventure " + adventure + " has no shrines.");
                if (record.Run != null && record.Run.Active) throw new InvalidOperationException("A run is already in progress.");
                RetailProgressRules.ChooseShrine(record.Progress, index);
                return;
            }
            var state = record.Run ?? throw new InvalidOperationException("No run in progress.");
            if (kind == RetailKeys.PickReward) run.PickReward(state, index);
            else if (kind == RetailKeys.PickTreasure) run.PickTreasure(state, index);
            else if (kind == RetailKeys.PickLoot) run.PickLoot(state, index);
            else throw new ArgumentException("Unknown pick kind " + kind + ".");
        });
        Log?.Invoke(adventure + " pick " + kind + " " + index + (kind == RetailKeys.PickShrine
            ? " -> " + RetailProgressRules.ChosenShrine(Record(adventure, mode)?.Progress) : ""));
    }

    /// <summary>
    /// A shrine adventure's offer for the next run (owner Q4): when the record holds none (the first run, a run trashed as
    /// unbuildable), three random shrines are drawn on a random seed and committed (RetailProgressRules.EnsureShrineOffer), before
    /// the driver writes the no-run keys (TRL map §B.1). Nothing for an adventure without shrines, or while a run is in progress.
    /// </summary>
    internal static void EnsureShrineOffer(string adventure, int mode)
    {
        var run = Rules(adventure);
        if (run?.Data.ShrineOffer == null) return;
        var record = Record(adventure, mode);
        if (record == null || record.Run != null && record.Run.Active || record.Progress?.ShrineOffer?.Count > 0) return;
        long seed = DungeonRunRuntime.RandomSeed();
        Mutate(s =>
        {
            var r = s.For(adventure, mode);
            if (r.Run == null || !r.Run.Active) RetailProgressRules.EnsureShrineOffer(run.Data, r.Progress, seed);
        });
        Log?.Invoke(adventure + " shrine offer drawn seed=" + seed + ": " + string.Join(",", Record(adventure, mode)?.Progress?.ShrineOffer ?? new List<string>()));
    }

    // ------------------------------------------------------------------ the Heist's loadout (DAL map §B-§E)

    /// <summary>
    /// A chapter adventure with no run in progress: the anomaly preview the chapter book shows (DAL map §E.3, subkey 392), drawn on a
    /// random seed and committed when the record holds none, before the driver writes the no-run keys. The client saves its toggle
    /// (246) only at lock-in, so the preview is drawn whatever the stored toggle says (Open O9, provisional: it is kept until a run
    /// with the toggle on uses it). Nothing for any other adventure.
    /// </summary>
    internal static void EnsureAnomalyPreview(string adventure, int mode)
    {
        var run = Rules(adventure);
        if (run?.Data.HasChapters != true || run.Data.Anomaly == null) return;
        var record = Record(adventure, mode);
        if (record == null || record.Run != null && record.Run.Active || record.Progress?.AnomalyPreview != null) return;
        long seed = DungeonRunRuntime.RandomSeed();
        Mutate(s =>
        {
            var r = s.For(adventure, mode);
            if (r.Run != null && r.Run.Active) return;
            if (r.Progress == null) r.Progress = new RetailProgress();
            bool on = r.Progress.AnomalyOn;
            r.Progress.AnomalyOn = true;
            try { RetailProgressRules.EnsureAnomaly(run.Data, r.Progress, seed); }
            finally { r.Progress.AnomalyOn = on; }
        });
        Log?.Invoke(adventure + "/" + mode + " anomaly preview drawn seed=" + seed + ": " + Record(adventure, mode)?.Progress?.AnomalyPreview);
    }

    /// <summary>
    /// Keeps one of a chapter adventure's lock-in writes (RetailDriverRules.KeepSelection: 239, 238, 237, 236, 246) on the mode's
    /// record, committed; returns what changed ("" for nothing). <paramref name="cardIdOf"/> names a Hero Power's dbId.
    /// </summary>
    internal static string KeepSelection(string adventure, int mode, string subkey, long value, Func<long, string> cardIdOf)
    {
        var run = Rules(adventure);
        if (run?.Data.HasChapters != true) return "";
        string changed = "";
        Mutate(s =>
        {
            var r = s.For(adventure, mode);
            if (r.Progress == null) r.Progress = new RetailProgress();
            changed = RetailDriverRules.KeepSelection(run.Data, mode, r.Progress, subkey, value, cardIdOf);
        });
        if (changed.Length > 0) Log?.Invoke(adventure + "/" + mode + " loadout " + changed);
        return changed;
    }

    /// <summary>The Normal record's progress of a chapter adventure (the Heroic gate reads it), or null.</summary>
    internal static RetailProgress NormalProgress(string adventure)
    {
        var run = Rules(adventure);
        return run == null ? null : Record(adventure, run.Data.ModeId)?.Progress;
    }

    /// <summary>The Heroic record's progress of a chapter adventure, or null.</summary>
    internal static RetailProgress HeroicProgress(string adventure)
    {
        var run = Rules(adventure);
        return run?.Data.Heroic == null ? null : Record(adventure, run.Data.Heroic.ModeId)?.Progress;
    }

    /// <summary>Whether the mode's locked-in loadout starts a run (RetailDriverRules.LoadoutReady; Heroic reads the Normal record's chapters).</summary>
    internal static bool LoadoutReady(string adventure, int mode)
    {
        var run = Rules(adventure);
        if (run?.Data.HasChapters != true) return false;
        return RetailDriverRules.LoadoutReady(run.Data, mode, Record(adventure, mode)?.Progress, NormalProgress(adventure), UnlockEverythingOn);
    }

    /// <summary>
    /// Whether chapter <paramref name="chapter"/> of an explorer adventure (Tombs of Terror) is open in <paramref name="mode"/>
    /// (RetailProgressRules.ChapterOpen: Heroic needs the Normal chapter won, Chapter V its chapters-completed gate on the mode's own
    /// record, Q11 / reading R3); for any other adventure the Heroic gate alone (as the Heist).
    /// </summary>
    internal static bool ChapterOpen(string adventure, int mode, int chapter)
    {
        var d = Rules(adventure)?.Data;
        if (d == null || !d.HasChapters) return false;
        bool heroic = d.IsHeroicMode(mode);
        if (!RetailKeys.Explorers(d)) return !heroic || RetailProgressRules.HeroicChapterOpen(NormalProgress(adventure), chapter, UnlockEverythingOn);
        return RetailProgressRules.ChapterOpen(d, Record(adventure, mode)?.Progress, NormalProgress(adventure), chapter, heroic, UnlockEverythingOn);
    }

    /// <summary>
    /// The Plague Lord store a session of (<paramref name="adventure"/>, <paramref name="mode"/>) reads (RetailProgressRules.PlagueStore:
    /// the mode's own record, or the Normal record when plagueLords.perMode is false; ULD map §F.2), or null for an adventure
    /// without Plague Lords. Read only: a record not yet in the save reads as empty.
    /// </summary>
    internal static RetailProgress PlagueStore(string adventure, int mode)
    {
        var d = Rules(adventure)?.Data;
        if (d?.PlagueLords == null) return null;
        return Record(adventure, StoreMode(d, d.IsHeroicMode(mode)))?.Progress;
    }

    // The mode whose record holds a run's Plague Lord Health (RetailProgressRules.PlagueStore decides; the two stand-ins only name it).
    private static int StoreMode(RetailAdventureData d, bool heroicRun)
    {
        var normal = new RetailProgress();
        var heroic = new RetailProgress();
        return d.Heroic != null && ReferenceEquals(RetailProgressRules.PlagueStore(d, normal, heroic, heroicRun), heroic) ? d.Heroic.ModeId : d.ModeId;
    }

    // The Plague Lord store of a run in save s (made when absent); null for an adventure without Plague Lords.
    private static RetailProgress PlagueStoreIn(RetailAdventureSave s, string adventure, RetailAdventureData d, bool heroicRun) =>
        d.PlagueLords == null ? null : s.For(adventure, StoreMode(d, heroicRun)).Progress;

    /// <summary>
    /// Whether the Heroic mode of a chapter adventure opens (DAL map §A.2: a Heroic chapter needs its wing at progress 2): a chapter
    /// won in Normal, or [Adventures] UnlockEverything. False for an adventure without a Heroic mode.
    /// </summary>
    internal static bool HeroicOpen(string adventure)
    {
        var run = Rules(adventure);
        if (run?.Data.Heroic == null || !run.Data.HasChapters) return false;
        var normal = NormalProgress(adventure);
        return run.Data.Chapters.Any(c => RetailProgressRules.HeroicChapterOpen(normal, c.Chapter, UnlockEverythingOn));
    }

    /// <summary>The adventure's save key names of every mode it carries (the Heist's Heroic mode has its own pair, DAL map facts).</summary>
    internal static IEnumerable<string> KeyNames(string adventure)
    {
        var d = Rules(adventure)?.Data;
        var names = new List<string> { "ADVENTURE_DATA_SERVER_" + adventure, "ADVENTURE_DATA_CLIENT_" + adventure };
        if (d != null)
            foreach (int mode in new[] { d.ModeId, d.Heroic?.ModeId ?? d.ModeId })
            {
                names.Add(d.ServerKeyName(mode));
                names.Add(d.ClientKeyName(mode));
            }
        return names.Distinct(StringComparer.Ordinal);
    }

    /// <summary>
    /// Keeps one of the client's own client-key writes (map §F: seen flags), replayed on every later visit. The client key is
    /// the adventure's, shared by its modes (GIL: 43 for modes 5 and 6), so the writes live on the record of the data's run mode.
    /// </summary>
    internal static void KeepClientWrite(string adventure, int mode, int subkey, long[] values)
    {
        mode = RunMode(adventure, mode);
        Mutate(s =>
        {
            var keys = s.For(adventure, mode).Progress.ClientKeys;
            var row = keys.FirstOrDefault(k => k.Subkey == subkey);
            if (row == null) keys.Add(row = new RetailKey { Subkey = subkey });
            row.Values = (values ?? new long[0]).ToList();
        });
    }

    /// <summary>
    /// The client dismissed the run end (map §C.4: HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE on the server key): the ended run's
    /// record is cleared (its end was recorded when the fight ended). False when there was no ended run.
    /// </summary>
    internal static bool ClearEndedRun(string adventure, int mode)
    {
        var record = Record(adventure, mode);
        if (record?.Run == null || record.Run.Active) return false;
        Mutate(s => { var r = s.For(adventure, mode); if (r.Run != null && !r.Run.Active) r.Run = null; });
        Log?.Invoke(adventure + " run end seen: the run record is cleared");
        return true;
    }

    // ------------------------------------------------------------------ the Final Challenge (mode 6 of Monster Hunt)

    /// <summary>The adventure's Final Challenge when <paramref name="mode"/> is its mode (GIL map §F), else null.</summary>
    internal static RetailFinalChallenge FinalChallenge(string adventure, int mode)
    {
        var run = Rules(adventure);
        return run?.Data.FinalChallenge != null && run.Data.FinalChallenge.ModeId == mode ? new RetailFinalChallenge(run) : null;
    }

    /// <summary>
    /// The record mode that holds the adventure's run, progress and client writes: the data's own mode (GIL's Final Challenge shares
    /// the run mode's client key); the Heist's Heroic mode has its own record and client key (DAL map facts: keys 344 / 345).
    /// </summary>
    internal static int RunMode(string adventure, int mode)
    {
        var d = Rules(adventure)?.Data;
        if (d == null) return mode;
        return d.IsHeroicMode(mode) ? mode : d.ModeId;
    }

    /// <summary>
    /// Whether the adventure's Final Challenge opens: its gate on the run record's progress (owner Q7: a won run with every
    /// hunter), or [Adventures] UnlockEverything (RetailProgressRules.EntryOpen). False when the adventure has none.
    /// </summary>
    internal static bool FinalChallengeOpen(string adventure)
    {
        var run = Rules(adventure);
        if (run?.Data.FinalChallenge == null) return false;
        return RetailProgressRules.EntryOpen(new RetailFinalChallenge(run).GateMet(Record(adventure, run.Data.ModeId)?.Progress), UnlockEverythingOn);
    }

    /// <summary>The Final Challenge was won on this profile (its card back granted: RecordFinalChallengeEnd keeps no win count).</summary>
    internal static bool FinalChallengeWon(string adventure)
    {
        var fc = Rules(adventure)?.Data.FinalChallenge;
        return fc != null && Record(adventure, fc.ModeId)?.Progress?.CardBackGranted == true;
    }

    // ------------------------------------------------------------------ the fight

    private static readonly object FightGate = new object();
    // The adventure and mode of the fight staged now (set by PrepareFight, cleared on its outcome or a refusal).
    private static string fightAdventure;
    private static int fightMode;
    private static bool inMatch, returnToAdventure;
    private static string reopenAdventure;
    private static int reopenMode;
    private static readonly List<RetailGrant> pendingRewards = new List<RetailGrant>();

    /// <summary>What LocalLadder.StartRetailRun stages: the plan, the boss, the seed and the boss card back.</summary>
    internal sealed class StagedFight
    {
        internal RunMatchPlan Plan;
        internal DungeonRunBossPilot Boss;
        internal int Seed, DeckMax;
        internal int? BossCardBack;
        // The client mission the match reports (NativeMatch.RunMissionId): a Heist tavern visit's scenario, else 0.
        internal int MissionId;
        internal Action OnStaged;
    }

    // A new run an open owner question stops at once: the Mutate that made it rolls back, so no run is stored.
    private sealed class BlockedRunException : Exception { internal BlockedRunException(string question) : base(question) { } }

    // The refusal of a Play an open owner question stops (plan Task 15): logged as "blocked: owner question Qn".
    private static string BlockedRefusal(string adventure, int mode, string question, RetailRunState s)
    {
        Log?.Invoke("blocked: owner question " + question + " (" + adventure + "/" + mode + (s == null ? "" : " chapter " + s.Chapter + " round "
            + (s.Bosses == null || s.Bosses.Count == 0 ? 0 : RetailRun.Round(s)) + " phase " + s.Phase) + ")");
        return "This fight waits for an owner ruling (" + question + "); the run is kept.";
    }

    /// <summary>
    /// Starts the current round's fight of (<paramref name="adventure"/>, <paramref name="mode"/>): null, or why not (nothing
    /// changed then). <paramref name="finale"/>: the chapter book's Play on Chapter V of an explorer adventure (ULD map §C.4: the
    /// client goes straight to FindGame), which starts the finale with its first explorer picked in the match.
    /// </summary>
    internal static string StartFight(string adventure, int mode, bool finale = false)
    {
        var fc = FinalChallenge(adventure, mode);
        if (fc != null)
        {
            // The Final Challenge's attempt (owner Q7 gate; owner O3, unlimited retries: after a loss the next Play starts a fresh
            // attempt). A refusal below leaves a fresh attempt at its pre-match, which the next Play reuses.
            if (!FinalChallengeOpen(adventure)) return "The Final Challenge is locked: win a Monster Hunt run with each hunter first.";
            try
            {
                var record = Record(adventure, mode) ?? throw new InvalidOperationException("No profile is open.");
                if (record.Run == null || !record.Run.Active)
                {
                    long seed = DungeonRunRuntime.RandomSeed();
                    Mutate(s => s.For(adventure, mode).Run = fc.NewAttempt(seed));
                    Log?.Invoke(adventure + " final challenge: new attempt seed=" + seed);
                }
            }
            catch (Exception failure) { return "The Final Challenge could not start: " + failure.Message; }
        }
        else if (Rules(adventure)?.Data.HasShrines == true)
        {
            // A shrine adventure (TRL map §C.3): Play with no run and a picked shrine starts that shrine's run (the offer and the pick
            // are cleared, RetailProgressRules.StartShrineRun), then its round 1 below. A refusal below leaves the new run at its
            // pre-match, which the next Play reuses.
            try
            {
                var rules = Rules(adventure);
                var record = Record(adventure, mode) ?? throw new InvalidOperationException("No profile is open.");
                if (record.Run == null)
                {
                    if (RetailProgressRules.ChosenShrine(record.Progress) == null) return "Choose a shrine first.";
                    long seed = DungeonRunRuntime.RandomSeed();
                    RetailRunState state = null;
                    Mutate(s => { var r = s.For(adventure, mode); state = RetailProgressRules.StartShrineRun(rules, r.Progress, seed); r.Run = state; });
                    Log?.Invoke(adventure + " new run shrine=" + state.Shrine + " class=" + state.Class + " seed=" + seed + " bosses=" + string.Join(",", state.Bosses));
                }
            }
            catch (Exception failure) { return "The run could not start: " + failure.Message; }
        }
        else if (RetailKeys.Explorers(Rules(adventure)?.Data))
        {
            // Tombs of Terror (ULD map §C-§H): Play with no run and a complete loadout starts its run (RetailProgressRules.StartTombsRun:
            // the explorer, chapter, deck, power, signature and anomaly, its Plague Lord staged from the store); the book's Play on
            // Chapter V starts the finale (RetailRun.NewFinaleRun, the first explorer picked in the match). A new run an open owner
            // question stops is not kept (the loadout and the preview stay); a kept run it stops is refused with the question.
            try
            {
                var rules = Rules(adventure);
                var d = rules.Data;
                var record = Record(adventure, mode) ?? throw new InvalidOperationException("No profile is open.");
                bool heroic = d.IsHeroicMode(mode);
                if (record.Run == null)
                {
                    if (finale)
                    {
                        var fin = d.Finale == null ? null : d.Chapters.FirstOrDefault(c => c.FinalBoss == d.Finale.Encounter);
                        if (fin == null) return "This adventure has no finale.";
                        if (!ChapterOpen(adventure, mode, fin.Chapter))
                            return heroic && !RetailProgressRules.HeroicChapterOpen(NormalProgress(adventure), fin.Chapter, UnlockEverythingOn)
                                ? "This Heroic chapter is locked: win it in Normal first."
                                : "Chapter " + fin.Chapter + " is locked: win Chapters " + string.Join(", ", fin.GateChapters) + " first.";
                    }
                    else if (!LoadoutReady(adventure, mode))
                    {
                        var l = record.Progress?.Loadout;
                        return l != null && l.Chapter > 0 && !ChapterOpen(adventure, mode, l.Chapter)
                            ? (heroic && !RetailProgressRules.HeroicChapterOpen(NormalProgress(adventure), l.Chapter, UnlockEverythingOn)
                                ? "This Heroic chapter is locked: win it in Normal first." : "This chapter is locked: win the chapters before it first.")
                            : "Choose a chapter, an explorer, an unlocked deck, Hero Power and signature treasure first.";
                    }
                    long seed = DungeonRunRuntime.RandomSeed();
                    RetailRunState state = null;
                    try
                    {
                        Mutate(s =>
                        {
                            var r = s.For(adventure, mode);
                            var store = PlagueStoreIn(s, adventure, d, heroic);
                            state = finale ? rules.NewFinaleRun(heroic, null, null, seed) : RetailProgressRules.StartTombsRun(rules, r.Progress, heroic, seed, store);
                            string question = RetailDriverRules.BlockedPlay(rules, state);
                            if (question != null) throw new BlockedRunException(question);
                            if (!finale) r.Progress.Loadout = null;
                            r.Run = state;
                        });
                    }
                    catch (BlockedRunException blocked) { return BlockedRefusal(adventure, mode, blocked.Message, state); }
                    Log?.Invoke(adventure + "/" + mode + " new run " + (finale ? "finale (first explorer picked in the match)" : "explorer=" + state.Class + " chapter=" + state.Chapter
                        + " deck=" + state.DeckId + " power=" + state.Power + " signature=" + state.Signature + " anomaly=" + (state.Anomaly ?? "none"))
                        + " seed=" + seed + " bosses=" + string.Join(",", state.Bosses) + (state.PlagueLordHealth > 0 ? " plagueLordHealth=" + state.PlagueLordHealth : ""));
                }
                else if (!record.Run.Active) return "This run has ended.";
                else
                {
                    string question = RetailDriverRules.BlockedPlay(rules, record.Run);
                    if (question != null) return BlockedRefusal(adventure, mode, question, record.Run);
                    // Round 8's pre-match: the Plague Lord's Health from the store as it is now (RetailProgressRules.StageIfDue).
                    if (record.Run.Phase == RetailPhase.PreMatch && record.Run.Tavern == null && rules.IsPlagueLord(rules.CurrentBoss(record.Run)))
                        Mutate(s =>
                        {
                            var r = s.For(adventure, mode);
                            RetailProgressRules.StageIfDue(rules, r.Run, PlagueStoreIn(s, adventure, d, r.Run.Heroic));
                        });
                }
            }
            catch (Exception failure) { return "The run could not start: " + failure.Message; }
        }
        else if (Rules(adventure)?.Data.HasChapters == true)
        {
            // A chapter adventure (the Heist, DAL map §B-§D): Play with no run and a complete loadout starts its run
            // (RetailProgressRules.StartHeistRun: the chapter, deck, power and anomaly), then round 1 below. The loadout is cleared
            // with it, so the visit after the run opens the chapter book again (DAL map §B.2). A refusal below leaves the new run at
            // its pre-match, which the next Play reuses.
            try
            {
                var rules = Rules(adventure);
                var record = Record(adventure, mode) ?? throw new InvalidOperationException("No profile is open.");
                if (record.Run == null)
                {
                    if (!LoadoutReady(adventure, mode))
                        return rules.Data.IsHeroicMode(mode) && record.Progress?.Loadout != null
                            && !RetailProgressRules.HeroicChapterOpen(NormalProgress(adventure), record.Progress.Loadout.Chapter, UnlockEverythingOn)
                            ? "This Heroic chapter is locked: win it in Normal first."
                            : "Choose a chapter, an unlocked deck and an unlocked Hero Power first.";
                    long seed = DungeonRunRuntime.RandomSeed();
                    bool heroic = rules.Data.IsHeroicMode(mode);
                    RetailRunState state = null;
                    Mutate(s =>
                    {
                        var r = s.For(adventure, mode);
                        state = RetailProgressRules.StartHeistRun(rules, r.Progress, heroic, seed);
                        r.Progress.Loadout = null;
                        r.Run = state;
                    });
                    Log?.Invoke(adventure + "/" + mode + " new run class=" + state.Class + " chapter=" + state.Chapter + " deck=" + state.DeckId
                        + " power=" + state.Power + " anomaly=" + (state.Anomaly ?? "none") + " seed=" + seed + " bosses=" + string.Join(",", state.Bosses));
                }
                else if (!record.Run.Active) return "This run has ended.";
            }
            catch (Exception failure) { return "The run could not start: " + failure.Message; }
        }
        lock (FightGate) { fightAdventure = adventure; fightMode = mode; }
        string refusal = LocalLadder.StartRetailRun();
        if (refusal != null) Log?.Invoke(adventure + " fight refused: " + refusal);
        return refusal;
    }

    /// <summary>LocalLadder.StartRetailRun: the staged fight's plan and what to do once it is staged. Throws a refusal.</summary>
    internal static StagedFight PrepareFight()
    {
        string adventure; int mode;
        lock (FightGate) { adventure = fightAdventure; mode = fightMode; }
        var run = Rules(adventure) ?? throw new InvalidOperationException("This adventure is unavailable: "
            + string.Join("; ", DisabledReasons(adventure).Take(3)));
        var state = Record(adventure, mode)?.Run ?? throw new InvalidOperationException("No run in progress.");
        if (state.Phase != RetailPhase.PreMatch) throw new InvalidOperationException("The run is not ready for a fight (" + state.Phase + ").");
        var fc = FinalChallenge(adventure, mode);
        // A Heist tavern visit (RetailRun.BuildPlan routes it to BuildTavernPlan; DAL map §G): the host stands in for the boss.
        var tavern = fc == null ? state.Tavern : null;
        if (RetailKeys.Explorers(run.Data))
        {
            // Tombs of Terror: the finale's relay entries and Explorer Retraining's options read the mode's unlocked powers, the relay
            // decks the offered signatures (RetailRun.UnlockedPowers / UnlockedSignatures, the Jr / Sr upgrade applied).
            var progress = Record(adventure, mode)?.Progress;
            bool ue = UnlockEverythingOn;
            run.UnlockedPowers = cls => RetailProgressRules.UnlockedPowers(run.Data, progress, cls, ue);
            run.UnlockedSignatures = cls => RetailProgressRules.UnlockedSignatures(run.Data, progress, cls, ue);
        }
        var plan = fc != null ? fc.BuildPlan(state) : run.BuildPlan(state);
        var boss = fc != null ? run.Shared.Data.Boss(fc.Data.Encounter) : tavern != null ? TavernHost(tavern, run.Data) : run.CurrentBossRow(state);
        // A dual-class explorer's run plays both classes (Reno: Mage and Rogue); the finale's first explorer is picked in the match.
        var runClasses = state.Class == null ? null : run.Data.FindClass(state.Class)?.AllClasses ?? new[] { state.Class };
        var pilot = DungeonRunBossPilot.Build(boss, plan, run.Shared.Data, runClasses: runClasses);
        int seed = RetailRun.MatchSeed(state);
        // Retail has no run-deck cap: the match takes the deck as it is (10 at the start).
        int deckMax = Math.Max(DungeonRun.LegacyDeckMax, state.Deck.Count);
        var names = new Dictionary<string, string>(StringComparer.Ordinal) { [boss.HeroCard] = boss.Name };
        foreach (var form in boss.Forms.Where(f => f.Hero != null)) names[form.Hero] = boss.Name;
        return new StagedFight
        {
            // GIL map §G.2: the Final Challenge's row (1162) has no boss card back, so its fight sends none.
            // The Heist's Heroic mode sends its own boss card back (169, DAL map §J); a tavern visit reports its scenario as the
            // client mission (3236 / 3359, DAL map §G.2: the client's DALA_Tavern, no end screen).
            Plan = plan, Boss = pilot, Seed = seed, DeckMax = deckMax,
            BossCardBack = fc != null ? (int?)null : state.Heroic && run.Data.Heroic != null ? run.Data.Heroic.BossCardBack : run.Data.BossCardBack,
            MissionId = tavern != null && run.Data.Tavern != null ? (state.Heroic ? run.Data.Tavern.HeroicScenario : run.Data.Tavern.Scenario) : 0,
            OnStaged = () =>
            {
                // Only once the fight is staged: a refusal before leaves the run at pre-match with nothing to undo. The match is
                // staged now, so a failed commit is logged, not thrown (as the combined mode): memory says InMatch, and a restart
                // resumes the round's pre-match either way.
                lock (FightGate) inMatch = true;
                try
                {
                    lock (Gate)
                    {
                        run.BeginMatch(Save.For(adventure, mode).Run);
                        RetailAdventureStore.Save(loadedDirectory, save);
                    }
                }
                catch (Exception failure) { Log?.Invoke(adventure + " commit failed at fight start: " + failure.Message); }
                DungeonRunRuntime.BeginMatchNames(names);
                Log?.Invoke(adventure + (tavern != null ? " tavern visit after round " + tavern.AfterRound + " host=" + tavern.Host + " (" + tavern.Name + ")" : "")
                    + " fight round=" + RetailRun.Round(state) + " boss=" + boss.Id + " seed=" + seed + " attempt=" + state.Attempt
                    + " heroHealth=" + plan.PlayerHeroHealth + " bossHealth=" + plan.BossHealth + " manaBonus=" + plan.BossStartManaBonus
                    + " deck=" + state.Deck.Count + " passives=" + state.Passives.Count);
            },
        };
    }

    // A tavern visit's host as the match's boss row (DungeonRunBossPilot): no deck, the control style (he takes no turn); the
    // adventure's provenance (the Heist DALA, the Tombs ULDA).
    private static DungeonRunBoss TavernHost(RetailTavernVisit visit, RetailAdventureData d)
    {
        string name;
        try { name = SabberStoneCore.Model.Cards.FromId(visit.Host)?.Name; } catch (Exception) { name = null; }
        return new DungeonRunBoss { Id = "tavern_" + visit.Host, Name = name ?? visit.Name ?? visit.Host, HeroCard = visit.Host, Archetype = "control", Provenance = d.Provenance ?? "DALA" };
    }

    /// <summary>A fight that was not staged, or whose record failed every attempt: the match names end; nothing is recorded.</summary>
    internal static void FightNotStarted()
    {
        lock (FightGate) inMatch = false;
        DungeonRunRuntime.EndMatch();
    }

    /// <summary>A retail fight is staged or being played (its outcome not yet recorded).</summary>
    internal static bool InRetailMatch { get { lock (FightGate) return inMatch; } }

    /// <summary>
    /// Records the staged fight's outcome and commits the sidecar (before the flagged Pending is dropped, as the combined mode).
    /// A won round counts a boss win; a run end counts the run and grants its rewards once (the card back through the profile's
    /// receipt, owed rewards on the record); what was granted is queued for the driver (<see cref="TakePendingRewards"/>).
    /// </summary>
    internal static void RecordFightOutcome(DungeonRunOutcome outcome, RunMatchResult result, RunMatchEnd end)
    {
        string adventure; int mode;
        lock (FightGate) { adventure = fightAdventure; mode = fightMode; }
        var run = Rules(adventure) ?? throw new InvalidOperationException("This adventure is unavailable.");
        var fc = FinalChallenge(adventure, mode);
        RetailProgressRules.FightRecord fight = null;
        RetailRunState state = null;
        Mutate(s =>
        {
            var record = s.For(adventure, mode);
            state = record.Run ?? throw new InvalidOperationException("No run in progress.");
            if (state.Phase != RetailPhase.InMatch) throw new InvalidOperationException("The run is not in a fight.");
            if (fc == null)
            {
                // Tombs of Terror: a Plague Lord fight's end goes to the Plague Lord store, and the next one is staged (ULD map §F.2).
                fight = RetailProgressRules.RecordFight(run, record, outcome, result, end, DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                    RetailKeys.Explorers(run.Data) ? PlagueStoreIn(s, adventure, run.Data, state.Heroic) : null);
                return;
            }
            // The Final Challenge (Task 8): the attempt's outcome, and on a win the card back once (its own record's progress).
            if (record.Progress == null) record.Progress = new RetailProgress();
            fc.RecordOutcome(state, outcome, result, end);
            fight = new RetailProgressRules.FightRecord { RunEnded = !state.Active };
            if (state.Phase == RetailPhase.Won) fight.Grants.AddRange(RetailProgressRules.RecordFinalChallengeEnd(run.Data, record.Progress, true));
        });
        FightNotStarted();
        foreach (string note in fight.Notes) Log?.Invoke(adventure + " match result: " + note);
        Log?.Invoke(adventure + " fight recorded: " + outcome + " -> " + state.Phase + " wins=" + state.Wins
            + (state.Phase == RetailPhase.Lost ? " lostTo=" + state.LostTo : ""));
        GrantRewards(adventure, mode, run, fight.Grants);
    }

    // The card back goes to the profile through its receipt (granted once per adventure reward, whatever the sidecar says), so a
    // failure between the two commits is healed on the next run end or visit (EnsureGranted).
    private static void GrantRewards(string adventure, int mode, RetailRun run, IEnumerable<RetailGrant> grants)
    {
        foreach (var grant in grants)
        {
            if (grant.Kind == RetailGrant.KindCardBack)
            {
                bool granted = false;
                try { granted = LocalLadder.Profile?.GrantAdventureCardBack(adventure, RewardKey(run, grant.CardBackId), grant.CardBackId) == true; }
                catch (Exception failure) { Log?.Invoke(adventure + " card back " + grant.CardBackId + " grant failed (retried on the next visit): " + failure.Message); }
                Log?.Invoke(adventure + " card back " + grant.CardBackId + (granted ? " granted" : " already owned through its receipt"));
                if (granted) lock (FightGate) pendingRewards.Add(grant);
            }
            else
            {
                Log?.Invoke(adventure + " owed reward recorded: " + grant.OwedId);
                lock (FightGate) pendingRewards.Add(grant);
            }
        }
    }

    /// <summary>
    /// The sidecar says the card back was granted but the profile has no receipt row (a failure between the two commits): grant
    /// it now. Called on each driver visit.
    /// </summary>
    /// <returns>True when a reward was queued now (the driver shows it on this visit).</returns>
    internal static bool EnsureGranted(string adventure, int mode)
    {
        var run = Rules(adventure);
        var record = Record(adventure, mode);
        bool queued = false;
        // A chapter adventure (the Heist): the owed rewards whose condition is met on entry (golden Zayle for owning every chapter,
        // Open O10, provisional), once each on the Normal record.
        if (run?.Data.HasChapters == true && record != null && !run.Data.IsHeroicMode(mode))
        {
            var owed = new List<RetailGrant>();
            Mutate(s =>
            {
                var r = s.For(adventure, mode);
                if (r.Progress == null) r.Progress = new RetailProgress();
                owed.AddRange(RetailProgressRules.EnsureGranted(run.Data, r.Progress, DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)));
            });
            if (owed.Count > 0) { GrantRewards(adventure, mode, run, owed); queued = true; }
            record = Record(adventure, mode);
        }
        // The mode's card back: the Heist's Heroic mode has its own (169); every other mode the data's reward card back.
        var back = run?.Data.IsHeroicMode(mode) == true ? run.Data.Heroic.CardBack : run?.Data.Rewards?.CardBack;
        var profile = LocalLadder.Profile;
        if (back == null || record?.Progress?.CardBackGranted != true || profile == null) return queued;
        string reward = RewardKey(run, back.Id);
        if (profile.AdventureGrants.Any(g => g.Adventure == adventure && g.Reward == reward)) return queued;
        GrantRewards(adventure, mode, run, new[] { new RetailGrant { Kind = RetailGrant.KindCardBack, CardBackId = back.Id } });
        return true;
    }

    // The profile receipt's reward name: the card back's name as a key ("Candle King" -> "candle-king"; RetailDriverRules.RewardKey),
    // the Heist's Heroic card back by its own name.
    private static string RewardKey(RetailRun run, int cardBackId)
    {
        var back = run.Data.Heroic?.CardBack != null && run.Data.Heroic.CardBack.Id == cardBackId ? run.Data.Heroic.CardBack : run.Data.Rewards.CardBack;
        return RetailDriverRules.RewardKey(back?.Name);
    }

    /// <summary>LocalLadder.FinishDungeonRun, once the fight is closed: route the result to the HUB and re-enter the adventure.</summary>
    internal static void FightClosed()
    {
        lock (FightGate)
        {
            returnToAdventure = true;
            reopenAdventure = fightAdventure;
            reopenMode = fightMode;
        }
    }

    /// <summary>One-shot (NativeUIProbe's finished-match route): the next route goes to the HUB, not the deck picker.</summary>
    internal static bool TakeReturnToAdventure() { lock (FightGate) { bool value = returnToAdventure; returnToAdventure = false; return value; } }

    /// <summary>One-shot (the driver, at a stable HUB): the adventure to re-enter after a fight, or null.</summary>
    internal static bool TakeReopen(out string adventure, out int mode)
    {
        lock (FightGate)
        {
            adventure = reopenAdventure; mode = reopenMode;
            reopenAdventure = null;
            return adventure != null;
        }
    }

    internal static bool ReopenPending { get { lock (FightGate) return reopenAdventure != null; } }

    /// <summary>The rewards granted since the last call (the driver presents them after the run end is dismissed).</summary>
    internal static List<RetailGrant> TakePendingRewards()
    {
        lock (FightGate)
        {
            var taken = new List<RetailGrant>(pendingRewards);
            pendingRewards.Clear();
            return taken;
        }
    }
}
