using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.CardSets.DungeonRun;

// The projection of a retail run and its progress onto the client's adventure save keys (plan Task 7; client map
// docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md §B-§F; Monster Hunt: the GIL addendum
// docs/superpowers/specs/2026-12-05-monster-hunt-retail-client-map.md, "GIL map"; Rumble Run: the TRL addendum
// docs/superpowers/specs/2026-12-05-rumble-run-retail-client-map.md, "TRL map"; the Dalaran Heist: "DAL map"
// docs/superpowers/specs/2026-12-06-dalaran-heist-retail-client-map.md; Tombs of Terror: "ULD map"
// docs/superpowers/specs/2026-12-06-tombs-of-terror-retail-client-map.md), the picks the client's own writes carry, and the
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
    // The Dalaran Heist (DAL map docs/superpowers/specs/2026-12-06-dalaran-heist-retail-client-map.md, "DAL map" §B-§I).
    internal const string SelectedHeroPower = Prefix + "PLAYER_SELECTED_HERO_POWER", SelectedDeck = Prefix + "PLAYER_SELECTED_DECK",
        SelectedScenario = Prefix + "PLAYER_SELECTED_SCENARIO_ID", SelectedAnomaly = Prefix + "PLAYER_SELECTED_ANOMALY_MODE",
        ScenarioId = Prefix + "SCENARIO_ID", ScenarioOverride = Prefix + "SCENARIO_OVERRIDE", IsAnomalyMode = Prefix + "IS_ANOMALY_MODE",
        CurrentAnomaly = Prefix + "CURRENT_ANOMALY_MODE_CARD", AnomalyPreview = Prefix + "ANOMALY_MODE_CARD_PREVIEW",
        DeckEnchantmentIndices = Prefix + "DECK_ENCHANTMENT_INDICES", DeckEnchantments = Prefix + "DECK_ENCHANTMENTS",
        FinalBossHealth = Prefix + "FINAL_BOSS_HEALTH";
    // Tombs of Terror (ULD map §D.4): the signature treasure locked in (the card's dbId, the Sr card's when upgraded).
    internal const string SelectedLoadoutTreasure = Prefix + "PLAYER_SELECTED_LOADOUT_TREASURE_ID";

    /// <summary>
    /// Whether <paramref name="d"/> is an explorer adventure (Tombs of Terror): a chapter adventure whose class rows carry signature
    /// treasures (ULD map §D.4). The Heist has none, so DAL's keys and decisions stay as they were.
    /// </summary>
    internal static bool Explorers(RetailAdventureData d) => d != null && d.HasChapters && d.Classes.Any(c => c.Signatures.Count > 0);

    /// <summary>The pick kinds <see cref="PickFromWrite"/> gives: a passive or treasure offer, a loot offer, a shrine offer (TRL map §B.3).</summary>
    internal const string PickTreasure = "treasure", PickLoot = "loot", PickShrine = "shrine";
    /// <summary>Commander Bolan's reward offer (the Heist, RetailRun.PickReward): the client's treasure pick while it is open (DAL map §H).</summary>
    internal const string PickReward = "reward";

    /// <summary>
    /// The pick kind of the playmat's treasure option (OptionType TREASURE) for <paramref name="run"/>: Bolan's reward while it is
    /// open (it is written as the treasure offer, DAL map §H.2, provisional), else the passive or treasure offer.
    /// </summary>
    internal static string TreasurePickKind(RetailRunState run) => run?.PendingReward != null && run.PendingReward.Offered.Count > 0 ? PickReward : PickTreasure;

    /// <summary>Map §E: NEXT_BOSS_FIGHT is read at the wing's sorted unlock index; every slot names the next boss.</summary>
    internal const int NextBossSlots = 8;

    internal static string RunWinsKey(string cls) => Prefix + cls + "_RUN_WINS";
    /// <summary>
    /// DAL map §I.1: the heroes that won a chapter, at the chapter's wing index (HERO_CARD_WING_&lt;n&gt;_WINS). Provisional reading:
    /// the client's sorted wing unlock index of chapter n is n - 1 (wings 1664, 2213-2216 in chapter order).
    /// </summary>
    internal static string HeroCardWingKey(int chapter) => Prefix + "HERO_CARD_WING_" + chapter + "_WINS";
    internal static string BossWinsKey(string cls) => Prefix + cls + "_BOSS_WINS";

    /// <summary>
    /// The server key's values (map §B no-run set, the active-run set, §C run-end set, §D counters) of <paramref name="run"/>
    /// (null: no run) under <paramref name="rules"/> (its data, boss heroes and Health curve). <paramref name="dbId"/> turns a
    /// card id into the client's dbId (0 or less: unknown, left out). A chapter adventure (the Dalaran Heist) also gets DAL map
    /// §B-§I's keys: <paramref name="mode"/> is the session's mode (0: the data's; it picks the Normal or Heroic scenarios of a
    /// no-run session, a run's own mode wins), <paramref name="unlockEverything"/> the owner's switch (the unlock subkeys read
    /// as reached). LOOT, GIL and TRL get the same keys as before whatever the two.
    /// An explorer adventure (Tombs of Terror, <see cref="Explorers"/>) also gets ULD map §D-§F's keys: the signature unlock and
    /// upgrade subkeys (486-493), the locked-in signature (443), the finale's explorer Health and FINAL_BOSS_HEALTH per Plague Lord
    /// wing from <paramref name="plagueStore"/> (RetailProgressRules.PlagueStore; null: <paramref name="p"/>), with or without a run.
    /// </summary>
    internal static IReadOnlyList<RetailKeyValue> Server(RetailRun rules, RetailRunState run, RetailProgress p, Func<string, long> dbId,
        int mode = 0, bool unlockEverything = false, RetailProgress plagueStore = null)
    {
        var d = rules.Data;
        var keys = new List<RetailKeyValue>();
        void W(string subkey, IEnumerable<long> values) => keys.Add(new RetailKeyValue { Subkey = subkey, Values = values.ToArray() });
        IEnumerable<long> Ids(IEnumerable<string> ids) => ids.Select(id => id == null ? 0 : dbId(id)).Where(v => v > 0);
        p = p ?? new RetailProgress();
        bool heroic = run != null ? run.Heroic : d.IsHeroicMode(mode);
        bool explorers = Explorers(d);

        // DAL map §D.1: a chapter adventure's decks open on the class's BOSS_WINS; UnlockEverything reads every deck's count reached.
        // ULD map §D.4: an explorer's run-wins signatures open on its RUN_WINS; UnlockEverything reads the highest reached.
        Counters(d, p, keys, d.HasChapters && unlockEverything ? d.Classes.SelectMany(c => c.Decks).Select(x => x.BossWins).DefaultIfEmpty(0).Max() : 0,
            explorers && unlockEverything ? d.Classes.SelectMany(c => c.Signatures).Where(t => t.Condition == RetailAdventureData.SigRunWins).Select(t => t.Value).DefaultIfEmpty(0).Max() : 0);
        if (d.HasChapters) ChapterProgress(d, p, keys, dbId, unlockEverything);
        if (explorers)
        {
            ExplorerProgress(d, p, keys, unlockEverything);
            PlagueLordHealth(rules, run, heroic, plagueStore ?? p, keys);
        }

        if (run == null)
        {
            // §B no-run set: no run, nothing defeated or lost; the latest run end (if any) was seen.
            W(SeenRunComplete, new long[] { 1 });
            ShrineOffer(d, p, keys, dbId);
            if (d.HasChapters) Selections(d, p, heroic, keys, dbId);
            return keys;
        }

        var row = d.FindClass(run.Class);
        // The Tombs' retail-only row (Jythiros, owner 2026-12-07 Q14) has its hero too; the Heist keeps its keys as they were (its
        // Commander Bolan, a retail-only row, has none here).
        string HeroOf(string encounter) => rules.Shared.Data.Bosses.FirstOrDefault(b => b.Id == encounter)?.HeroCard
            ?? (d.PlagueLords != null ? d.ExtraEncounters.FirstOrDefault(b => b.Id == encounter)?.HeroCard : null);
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
        if (d.HasChapters) ChapterRun(rules, run, heroic, keys, dbId, !explorers);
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
        // A chapter run's slots cover every round of its chapter (Chapter V: 12); the client reads the chapter's wing index.
        int slots = d.HasChapters ? Math.Max(NextBossSlots, rules.RoundsOf(run)) : NextBossSlots;
        var host = run.Tavern != null && d.Tavern != null ? (run.Tavern.Host == d.Tavern.Bartendotron?.Hero ? d.Tavern.Bartendotron : d.Tavern.Bob) : null;
        if (host != null)
        {
            // DAL map §G.1: the tavern visit is the next fight: its scenario as the mission override, its host as the next boss.
            W(ScenarioOverride, new long[] { heroic ? d.Tavern.HeroicScenario : d.Tavern.Scenario });
            long hostHero = Ids(new[] { run.Tavern.Host }).FirstOrDefault();
            if (hostHero > 0) W(NextBossFight, Enumerable.Repeat(hostHero, slots));
            W(NextBossHealth, new long[] { host.Health });
        }
        else if (next != null)
        {
            long nextHero = Ids(new[] { HeroOf(next) }).FirstOrDefault();
            if (nextHero > 0) W(NextBossFight, Enumerable.Repeat(nextHero, slots));
            // An open Health (a Tombs table, Q1; a Heroic Plague Lord start, Q3) has no value: the key is left out, and the driver
            // refuses the fight (RetailRun.Blocked) before any match reads it.
            int? bossHealth = null;
            try { bossHealth = rules.BossHealth(run); }
            catch (System.IO.InvalidDataException) { }
            if (bossHealth != null) W(NextBossHealth, new long[] { bossHealth.Value });
        }
        // ULD map §F.4: the finale's hero is each explorer at its own Health (the relay), not the run curve.
        W(HeroHealth, new long[] { d.Finale != null && rules.IsFinale(run) ? d.Finale.ExplorerHealth : rules.HeroHealth(run) });
        // Pending offers only; PLAYER_CHOSEN_* stay unset (0), which is "not picked yet" (map §E). Bolan's reward is picked first
        // (DAL map §H.2, provisional: shown as the treasure offer), then the round's passive or treasure offer.
        var treasure = TreasurePickKind(run) == PickReward ? run.PendingReward : run.PendingTreasure;
        if (treasure != null && treasure.Offered.Count > 0) W(TreasureOption, Ids(treasure.Offered));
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
    // the totals nothing reads in this build. bossWinsFloor / runWinsFloor: the least BOSS_WINS / RUN_WINS written (DAL and ULD
    // UnlockEverything; 0 otherwise).
    private static void Counters(RetailAdventureData d, RetailProgress p, List<RetailKeyValue> keys, int bossWinsFloor = 0, int runWinsFloor = 0)
    {
        void W(string subkey, long value) => keys.Add(new RetailKeyValue { Subkey = subkey, Values = new[] { value } });
        foreach (var c in d.Classes)
        {
            W(BossWinsKey(c.Class), Math.Max(bossWinsFloor, p.BossWinsOf(c.Class)));
            W(RunWinsKey(c.Class), Math.Max(runWinsFloor, p.RunWinsOf(c.Class)));
        }
        W(TotalBossWins, p.BossWins.Sum(c => c.Count));
        W(TotalRunWins, p.RunWins.Sum(c => c.Count));
    }

    // DAL map §D.2, §I.1 (a chapter adventure, run or not): each class power's unlock subkey (314-331, numeric) at its counter's
    // value on the mode's record (UnlockEverything: at least its unlock value), and per chapter the heroes that won it (crowns).
    private static void ChapterProgress(RetailAdventureData d, RetailProgress p, List<RetailKeyValue> keys, Func<string, long> dbId, bool unlockEverything)
    {
        foreach (var w in d.Classes.SelectMany(c => c.Powers).Where(w => w.Subkey > 0 && w.Counter != null))
            keys.Add(new RetailKeyValue { Id = w.Subkey, Values = new long[] { unlockEverything ? Math.Max(w.Value, p.CounterOf(w.Counter)) : p.CounterOf(w.Counter) } });
        if (d.Rewards == null || !d.Rewards.CrownPerChapter) return;
        foreach (var ch in d.Chapters.Where(c => c.Chapter >= 1 && c.Chapter <= 5))
        {
            var heroes = d.Classes.Where(c => p.ChapterWinsOf(ch.Chapter, c.Class) > 0).Select(c => dbId(c.Hero ?? "")).Where(v => v > 0).ToArray();
            if (heroes.Length > 0) keys.Add(new RetailKeyValue { Subkey = HeroCardWingKey(ch.Chapter), Values = heroes });
        }
    }

    // ULD map §D.4 (an explorer adventure, run or not): each explorer's plague-lord-damage signature subkey (486-489, numeric) at
    // its own counter (RetailProgressRules.PlagueCounter; UnlockEverything: at least the signature's value), and each upgradable
    // signature's upgrade subkey (490-493) at the different Plague Lords the explorer beat in this mode (PlagueWins; the client
    // compares it with upgradeValue, as RetailProgressRules.SignatureOffered does).
    private static void ExplorerProgress(RetailAdventureData d, RetailProgress p, List<RetailKeyValue> keys, bool unlockEverything)
    {
        foreach (var c in d.Classes)
            foreach (var t in c.Signatures.OrderBy(x => x.Sort))
            {
                if (t.Condition == RetailAdventureData.SigPlagueDamage && t.Subkey > 0)
                {
                    long dealt = p.CounterOf(RetailProgressRules.PlagueCounter(c.Class));
                    keys.Add(new RetailKeyValue { Id = t.Subkey, Values = new[] { unlockEverything ? Math.Max(t.Value, dealt) : dealt } });
                }
                if (t.UpgradeSubkey > 0)
                    keys.Add(new RetailKeyValue { Id = t.UpgradeSubkey, Values = new long[] { p.PlagueWins.Where(w => w.Explorer == c.Class).Select(w => w.Chapter).Distinct().Count() } });
            }
    }

    // ULD map §F.2 (an explorer adventure, run or not): FINAL_BOSS_HEALTH, one entry per chapter wing from Chapter I to the last
    // Plague Lord's (index chapter - 1, provisional as DAL map §I.1's wing index): a Plague Lord's chapter shows the run's staged
    // Health for its own chapter and mode, else the Health on store (the Plague Lord store of the session's mode), else the mode's
    // start (Normal 300; the Heroic start while it is open, Q3, is no value), else the boss's printed Health (the client's own
    // default: it clamps the entry to that). A chapter without a Plague Lord shows its last boss's printed Health.
    private static void PlagueLordHealth(RetailRun rules, RetailRunState run, bool heroic, RetailProgress store, List<RetailKeyValue> keys)
    {
        var d = rules.Data;
        if (d.PlagueLords == null) return;
        var lords = d.Chapters.Where(c => c.Chapter >= 1 && rules.IsPlagueLord(c.FinalBoss)).Select(c => c.Chapter).ToList();
        if (lords.Count == 0) return;
        var values = new List<long>();
        for (int chapter = 1; chapter <= lords.Max(); chapter++)
        {
            var ch = d.ChapterAt(chapter);
            var row = ch?.FinalBoss == null ? null : rules.EncounterRow(ch.FinalBoss);
            long printed = row == null ? 0 : RetailRun.PrintedHealth(row);
            if (!lords.Contains(chapter)) { values.Add(printed); continue; }
            int? health = null;
            if (run != null && run.Active && run.Chapter == chapter && run.Heroic == heroic && run.PlagueLordHealth > 0) health = run.PlagueLordHealth;
            health = health ?? store?.PlagueHealth.FirstOrDefault(h => h.Chapter == chapter)?.Health;
            health = health ?? (heroic ? d.PlagueLords.HeroicStart?.Value : d.PlagueLords.NormalStart);
            values.Add(health ?? printed);
        }
        keys.Add(new RetailKeyValue { Subkey = FinalBossHealth, Values = values.ToArray() });
    }

    // DAL map §B.4, §C.3, §D.3, §E (a chapter adventure with no run): the loadout the client locked in (kept from its own writes,
    // RetailDriverRules.KeepSelection) and the anomaly toggle and preview, so a revisit finds them (ValidLoadoutIsLockedIn).
    private static void Selections(RetailAdventureData d, RetailProgress p, bool heroic, List<RetailKeyValue> keys, Func<string, long> dbId)
    {
        void W(string subkey, long value) => keys.Add(new RetailKeyValue { Subkey = subkey, Values = new[] { value } });
        var l = p.Loadout;
        var row = d.FindClass(l?.Class);
        if (row != null) W(SelectedHeroClass, row.TagClass);
        var ch = l == null ? null : d.ChapterAt(l.Chapter);
        if (ch != null) W(SelectedScenario, heroic ? ch.HeroicScenario : ch.Scenario);
        if (l != null && l.DeckId > 0) W(SelectedDeck, l.DeckId);
        if (l?.Power != null)
        {
            var w = row?.Powers.FirstOrDefault(x => x.Power == l.Power || x.ClientPower == l.Power);
            long power = dbId(w?.ClientPower ?? w?.Power ?? l.Power);
            if (power > 0) W(SelectedHeroPower, power);
        }
        // ULD map §D.4: the signature treasure the client locked in (its Jr or Sr card, as written).
        if (l?.Signature != null && Explorers(d))
        {
            long sig = dbId(l.Signature);
            if (sig > 0) W(SelectedLoadoutTreasure, sig);
        }
        if (d.Anomaly != null)
        {
            W(SelectedAnomaly, p.AnomalyOn ? 1 : 0);
            long preview = p.AnomalyPreview == null ? 0 : dbId(p.AnomalyPreview);
            if (preview > 0) W(AnomalyPreview, preview);
        }
    }

    // DAL map §F (a chapter run): its chapter's scenario in its mode, its anomaly, its deck's enchantments (DECK_ENCHANTMENT_INDICES:
    // the 1-based position in DECK_CARD_LIST, DECK_ENCHANTMENTS the enchantment, one pair per mod in the order gained, the opening
    // marker of DALA_905 last on its card) and the chapter's final boss Health (read only by raid-boss wings, DAL map §F.2;
    // finalBossHealth false: an explorer adventure writes its own list, PlagueLordHealth).
    private static void ChapterRun(RetailRun rules, RetailRunState run, bool heroic, List<RetailKeyValue> keys, Func<string, long> dbId, bool finalBossHealth = true)
    {
        var d = rules.Data;
        void W(string subkey, IEnumerable<long> values) => keys.Add(new RetailKeyValue { Subkey = subkey, Values = values.ToArray() });
        var ch = d.ChapterAt(run.Chapter);
        if (ch != null) W(ScenarioId, new long[] { heroic ? ch.HeroicScenario : ch.Scenario });
        long anomaly = run.Anomaly == null ? 0 : dbId(run.Anomaly);
        W(IsAnomalyMode, new long[] { anomaly > 0 ? 1 : 0 });
        if (anomaly > 0) W(CurrentAnomaly, new[] { anomaly });
        var slots = RetailRun.PlanSlots(run);
        if (slots != null)
        {
            // Positions count only the deck entries the client is sent (an unknown card is left out of DECK_CARD_LIST).
            var indices = new List<long>();
            var enchantments = new List<long>();
            int position = 0;
            for (int i = 0; i < run.Deck.Count && i < slots.Count; i++)
            {
                var id = run.Deck[i];
                var content = id == null ? null : DungeonRunContent.ForShell(id);
                if (dbId(content != null && run.Treasures.Contains(content.Key) ? content.Key : id ?? "") <= 0) continue;
                position++;
                foreach (string mod in slots[i].Mods ?? new string[0])
                {
                    long e = dbId(mod ?? "");
                    if (e <= 0) continue;
                    indices.Add(position);
                    enchantments.Add(e);
                }
            }
            if (indices.Count > 0)
            {
                W(DeckEnchantmentIndices, indices);
                W(DeckEnchantments, enchantments);
            }
        }
        string last = run.Bosses.Count > 0 ? run.Bosses[run.Bosses.Count - 1] : null;
        var lastRow = last == null || !finalBossHealth ? null : rules.EncounterRow(last);
        if (lastRow != null) W(FinalBossHealth, new long[] { RetailRun.PrintedHealth(lastRow) });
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
    /// is offer n - 1 ("treasure", "loot" or "shrine"; the treasure pick of a <paramref name="run"/> whose Bolan reward is open
    /// is "reward", DAL map §H); anything else is null.
    /// </summary>
    internal static (string Kind, int Index)? PickFromWrite(string subkey, long[] values, RetailRunState run = null)
    {
        string kind = subkey == ChosenTreasure ? TreasurePickKind(run) : subkey == ChosenLoot ? PickLoot : subkey == ChosenShrine ? PickShrine : null;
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

    // DAL map §B.4, §C.3, §D.3, §E.4: a chapter adventure's lock-in (the chapter, the hero power, the deck, the anomaly toggle; the
    // hero class is kept for every adventure above).
    private static readonly HashSet<string> KeptSelections = new HashSet<string>(StringComparer.Ordinal)
    {
        RetailKeys.SelectedScenario, RetailKeys.SelectedHeroPower, RetailKeys.SelectedDeck, RetailKeys.SelectedAnomaly,
    };

    /// <summary>
    /// The server writes the driver keeps for an adventure <paramref name="d"/>: <see cref="KeepServerWrite(string)"/>'s, and for a
    /// chapter adventure (the Heist) the loadout selections 236-238 and 246 too (into RetailProgress.Loadout / AnomalyOn,
    /// <see cref="KeepSelection"/>). LOOT, GIL and TRL keep exactly what they kept.
    /// </summary>
    internal static bool KeepServerWrite(string subkey, RetailAdventureData d) =>
        KeepServerWrite(subkey) || d != null && d.HasChapters && subkey != null && KeptSelections.Contains(subkey)
        || subkey == RetailKeys.SelectedLoadoutTreasure && RetailKeys.Explorers(d);

    /// <summary>
    /// The client writes the driver keeps for <paramref name="d"/>: the marks of <see cref="KeepClientWrite(string)"/>, and for a
    /// chapter adventure the deck and power award lists (AWARDED_DECKS 340, AWARDED_HERO_POWERS 339: DAL map §D.3, the client's
    /// own "new" notices, DungeonCrawlUtil.CheckForNewlyUnlockedGSDRewardsOfSpecificType).
    /// </summary>
    internal static bool KeepClientWrite(string subkey, RetailAdventureData d) =>
        KeepClientWrite(subkey) || d != null && d.HasChapters && subkey != null && subkey.Contains("_AWARDED_");

    /// <summary>
    /// A chapter adventure's kept selection write (<see cref="KeepServerWrite(string, RetailAdventureData)"/>) applied to the mode's
    /// progress <paramref name="p"/>: the hero class (239, TAG_CLASS -&gt; the data's class), the chapter (238, the chapter whose
    /// scenario in <paramref name="mode"/> it is), the deck (237, the DECK row), the Hero Power (236, a dbId; <paramref name="cardIdOf"/>
    /// names its card) and the anomaly toggle (246). Returns what changed ("" for nothing: a write this adventure does not keep,
    /// or a value it does not know, which leaves the loadout as it was).
    /// </summary>
    internal static string KeepSelection(RetailAdventureData d, int mode, RetailProgress p, string subkey, long value, Func<long, string> cardIdOf)
    {
        if (d == null || !d.HasChapters || p == null || subkey == null) return "";
        bool heroic = d.IsHeroicMode(mode);
        RetailHeistLoadout L() => p.Loadout ?? (p.Loadout = new RetailHeistLoadout());
        if (subkey == RetailKeys.SelectedHeroClass)
        {
            var row = d.Classes.FirstOrDefault(c => c.TagClass == value);
            if (row == null) return "";
            L().Class = row.Class;
            return "class=" + row.Class;
        }
        if (subkey == RetailKeys.SelectedScenario)
        {
            var ch = d.Chapters.FirstOrDefault(c => (heroic ? c.HeroicScenario : c.Scenario) == value);
            if (ch == null) return "";
            L().Chapter = ch.Chapter;
            return "chapter=" + ch.Chapter;
        }
        if (subkey == RetailKeys.SelectedDeck)
        {
            if (value <= 0 || value > int.MaxValue || !d.Classes.Any(c => c.Decks.Any(x => x.DeckId == value))) return "";
            L().DeckId = (int)value;
            return "deck=" + value;
        }
        if (subkey == RetailKeys.SelectedHeroPower)
        {
            string card = value > 0 ? cardIdOf?.Invoke(value) : null;
            var w = card == null ? null : d.Classes.SelectMany(c => c.Powers).FirstOrDefault(x => x.Power == card || x.ClientPower == card);
            if (w == null) return "";
            L().Power = w.Power;
            return "power=" + w.Power;
        }
        if (subkey == RetailKeys.SelectedAnomaly)
        {
            p.AnomalyOn = value > 0;
            return "anomaly=" + (p.AnomalyOn ? "on" : "off");
        }
        if (subkey == RetailKeys.SelectedLoadoutTreasure && RetailKeys.Explorers(d))
        {
            // ULD map §D.4: 443 is the signature's dbId, the Sr card's when upgraded; the loadout keeps the card written.
            string card = value > 0 ? cardIdOf?.Invoke(value) : null;
            if (card == null || !d.Classes.SelectMany(c => c.Signatures).Any(t => t.Card == card || t.Upgrade == card)) return "";
            L().Signature = card;
            return "signature=" + card;
        }
        return "";
    }

    /// <summary>
    /// Whether the chapter adventure's loadout on <paramref name="p"/> (the mode's record) starts a run (plan Task 15): a class of the
    /// data, a chapter, one of the class's decks open (<see cref="RetailProgressRules.DeckOpen"/>), one of its powers open
    /// (<see cref="RetailProgressRules.PowerOpen"/>; a class without power rows plays its own), and in the Heroic mode the chapter's
    /// Heroic open (<see cref="RetailProgressRules.HeroicChapterOpen"/> on the Normal record <paramref name="normal"/>).
    /// An explorer adventure (Tombs of Terror, plan Task 14) also needs a signature of the explorer that is offered
    /// (<see cref="RetailProgressRules.SignatureOffered"/>), and the chapter open in its mode (<see cref="RetailProgressRules.ChapterOpen"/>:
    /// Heroic as above, Chapter V's chapters-completed gate on the mode's record).
    /// </summary>
    internal static bool LoadoutReady(RetailAdventureData d, int mode, RetailProgress p, RetailProgress normal, bool unlockEverything)
    {
        var l = p?.Loadout;
        if (d == null || !d.HasChapters || l == null) return false;
        var row = d.FindClass(l.Class);
        if (row == null || d.ChapterAt(l.Chapter) == null) return false;
        var deck = row.Decks.FirstOrDefault(x => x.DeckId == l.DeckId);
        if (deck == null || !RetailProgressRules.DeckOpen(deck, p, row.Class, unlockEverything)) return false;
        if (row.Powers.Count > 0)
        {
            var w = row.Powers.FirstOrDefault(x => l.Power != null && (x.Power == l.Power || x.ClientPower == l.Power));
            if (w == null || !RetailProgressRules.PowerOpen(w, p, unlockEverything)) return false;
        }
        if (RetailKeys.Explorers(d))
        {
            var sig = row.Signatures.FirstOrDefault(t => l.Signature != null && (t.Card == l.Signature || t.Upgrade == l.Signature));
            if (sig == null || RetailProgressRules.SignatureOffered(sig, p, row.Class, unlockEverything) == null) return false;
            return RetailProgressRules.ChapterOpen(d, p, normal, l.Chapter, d.IsHeroicMode(mode), unlockEverything);
        }
        return !d.IsHeroicMode(mode) || RetailProgressRules.HeroicChapterOpen(normal, l.Chapter, unlockEverything);
    }

    /// <summary>
    /// The open owner question the driver refuses Play with for run <paramref name="s"/> (plan Task 14: it logs
    /// "RETAIL_ADVENTURE blocked: owner question Qn" and starts no match), else null (<see cref="RetailRun.Blocked"/>).
    /// </summary>
    internal static string BlockedPlay(RetailRun rules, RetailRunState s) => rules?.Blocked(s);

    /// <summary>
    /// The chapter wing's progress the driver answers (DAL map §A.2, §C; ADVENTURE_MISSION Normal 389, 391-394 require 1 and grant
    /// 2, Heroic 400-404 require 2 and grant 3): 3 once the chapter was won in Heroic, 2 once won in Normal, else 1 (every chapter
    /// is owned from the start, spec 7); UnlockEverything reads at least 2 (every Heroic chapter open). A wing's progress is one
    /// number for both modes' missions, so <paramref name="mode"/> does not change it (kept for the plan's signature).
    /// </summary>
    internal static int ChapterWingProgress(int chapter, RetailProgress normal, RetailProgress heroic, int mode, bool unlockEverything)
    {
        int progress = heroic != null && heroic.ChaptersWon.Contains(chapter) ? 3 : normal != null && normal.ChaptersWon.Contains(chapter) ? 2 : 1;
        return unlockEverything ? Math.Max(2, progress) : progress;
    }

    /// <summary>The wing progress an adventure mission of <paramref name="heroicMission"/> needs to be played (DAL map §A.2).</summary>
    internal static int ChapterRequires(bool heroicMission) => heroicMission ? 2 : 1;

    /// <summary>The wing progress a won mission of <paramref name="heroicMission"/> grants (a chapter shows as won, DAL map §C.4).</summary>
    internal static int ChapterGrants(bool heroicMission) => heroicMission ? 3 : 2;

    /// <summary>
    /// The profile receipt's reward name of a card back (LocalProfile.GrantAdventureCardBack): its name, lower case, spaces as
    /// hyphens, every other character but a letter, digit or hyphen dropped ("Candle King" -&gt; "candle-king", "Got Away with
    /// It!" -&gt; "got-away-with-it").
    /// </summary>
    internal static string RewardKey(string cardBackName) =>
        new string((cardBackName ?? "card-back").Trim().ToLowerInvariant().Replace(' ', '-').Where(ch => ch >= 'a' && ch <= 'z' || ch >= '0' && ch <= '9' || ch == '-').ToArray());

    internal const string PlayClient = "client", PlayStart = "start", PlayIgnore = "ignore";

    /// <summary>
    /// The playmat's Play with no run (TRL map §C.3): an adventure without shrines lets the client open its hero choice ("client":
    /// the class tray, LOOT map §B.3; the adventurer picker, GIL map §B.1); a shrine adventure skips hero select, so with a picked
    /// shrine (<paramref name="shrineChosen"/> &gt; 0) the driver starts the shrine's run and round 1 ("start"), and with none the
    /// press is ignored ("ignore": the playmat still shows the shrine offer).
    /// </summary>
    /// <remarks>
    /// A chapter adventure (the Heist, DAL map §B.2, §D): the playmat's Play with no run starts the locked-in loadout's run when
    /// <paramref name="loadoutReady"/> (<see cref="LoadoutReady"/>), else the client goes on with its own loadout steps ("client").
    /// </remarks>
    internal static string PlayWithoutRun(RetailAdventureData d, int shrineChosen, bool loadoutReady = false) =>
        d != null && d.HasChapters ? loadoutReady ? PlayStart : PlayClient
        : d == null || !d.HasShrines ? PlayClient : shrineChosen > 0 ? PlayStart : PlayIgnore;

    /// <summary>Map §B: the playmat (DUNGEON_CRAWL) always comes first, with or without a run (row 1158; TRL map §A.4: row 1168 too).</summary>
    internal static string EntrySubscene(RetailRunState run) => "DUNGEON_CRAWL";

    /// <summary>
    /// The subscene a session of (<paramref name="d"/>, <paramref name="mode"/>) enters: the data's Final Challenge mode its
    /// row's BONUS_CHALLENGE (GIL map §A.4, §F.1), any other mode the playmat as <see cref="EntrySubscene(RetailRunState)"/>
    /// (row 1159 neither picks the hero first nor selects a chapter, GIL map §B.1). A chapter adventure (the Heist, rows 1169 and
    /// 1247: SelectChapter 1, PickHeroFirst 1) with no run opens its chapter book (LOCATION_SELECT, DAL map §B.2: the chapter
    /// first, then the hero), or the playmat when a loadout is locked in (<paramref name="loadoutReady"/>, as the client's own
    /// ValidLoadoutIsLockedIn); with a run the playmat.
    /// </summary>
    internal static string EntrySubscene(RetailAdventureData d, int mode, RetailRunState run, bool loadoutReady = false) =>
        d?.FinalChallenge != null && mode == d.FinalChallenge.ModeId ? "BONUS_CHALLENGE"
        : d != null && d.HasChapters && run == null && !loadoutReady ? "LOCATION_SELECT" : EntrySubscene(run);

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
    /// <summary>A Duels game (HANDOFF 3.18): recorded by DuelsRuntime, back to the Duels menu over the HUB.</summary>
    internal const string OwnerDuels = "duels", RouteDuels = "duels";

    /// <summary>
    /// Where a finished run fight returns (plan Task 10, Review Focus 4): a retail fight to its adventure's screens, a Duels game
    /// to the Duels menu, a combined fight (or any other owner) to the combined run hub.
    /// </summary>
    internal static string FightRoute(string owner) => owner == OwnerRetail ? RouteAdventure : owner == OwnerDuels ? RouteDuels : RouteRunHub;
}
