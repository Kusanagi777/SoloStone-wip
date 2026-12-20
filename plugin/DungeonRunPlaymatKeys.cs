using System;
using System.Collections.Generic;
using System.Linq;

// A combined (Fan-made modes) run projected onto the borrowed adventure's server key, so the client's own playmat shows it
// between fights (plan "native in-run screens", phase 1): the run's class, Hero Power, deck list, the bosses beaten, the next
// boss and both Healths, or at a run end the graveyard (a loss) or the run-complete screen (a win). The same subkeys as a
// retail Dungeon Run (RetailKeys.Server, client map docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md §B-§C).
// Phase 2: an open treasure draft (shrine upgrades and teammates too) is the treasure crate, a bundle draft the three loot crates
// (no title card: a combined bundle has none). Phase 4: a keep-N-cards draft is the loot crates (choose a bundle), then the
// treasure crate holding that bundle's cards left (keep one at a time); the act's rule choice (an anomaly or a modifier, with
// "none") is the treasure crate.
// Values go to the client's memory cache only (NativeDungeonRunPicker); nothing here reads or writes a save.
internal static class DungeonRunPlaymatKeys
{
    /// <summary>Whether the playmat shows <paramref name="state"/>: the next fight, the run's end, or a draft it has crates for.</summary>
    internal static bool Shows(DungeonRunState state) =>
        state != null && (state.Phase == DungeonRunPhase.PreMatch || Ended(state.Phase) || DraftShown(state) || TavernShown(state)
            || RuleChoiceShown(state));

    /// <summary>The act's rule choice (an anomaly or a modifier offer, "none" included) of one to three options.</summary>
    internal static bool RuleChoiceShown(DungeonRunState state)
    {
        var offer = state?.Phase == DungeonRunPhase.Modifier ? state.ModifierOffer : null;
        return offer != null && offer.Node == state.Node && offer.Offered.Count >= 1 && offer.Offered.Count <= LootKeys.Length;
    }

    /// <summary>
    /// A keep-N-cards draft's bundle whose cards are being kept: the one the draft stores (a card already kept), else
    /// <paramref name="chosen"/> (the loot crate the player just picked, held by the picker until the first card is kept) when
    /// it is on offer; null while the bundles are shown.
    /// </summary>
    internal static string Keeping(DungeonRunState state, string chosen)
    {
        if (state == null || state.Phase != DungeonRunPhase.BundleDraft) return null;
        var draft = state.OpenDraft;
        if (draft == null || draft.Takes <= 0) return null;
        if (draft.Choosing != null) return draft.Choosing;
        return chosen != null && draft.Offered.Contains(chosen) ? chosen : null;
    }

    /// <summary>The cards of <paramref name="bundle"/> not kept yet (each kept copy removes one), in the offer's order.</summary>
    internal static List<string> KeepLeft(DungeonRun rules, DungeonRunDraft draft, string bundle)
    {
        var left = rules.OfferCards(draft, bundle).ToList();
        foreach (string kept in draft.Chosen) left.Remove(kept);
        return left;
    }

    /// <summary>An open tavern the engine's tavern match can play: Bob is the next "fight" (DungeonRun.TavernMatch.cs).</summary>
    internal static bool TavernShown(DungeonRunState state) => DungeonRunRuntime.Rules?.TavernMatchReady(state) == true;

    /// <summary>A treasure or bundle draft of one to three offers (a keep-N-cards draft too: its bundles hold three cards).</summary>
    internal static bool DraftShown(DungeonRunState state)
    {
        if (state == null || state.Phase != DungeonRunPhase.TreasureDraft && state.Phase != DungeonRunPhase.BundleDraft) return false;
        var draft = state.OpenDraft;
        if (draft == null || draft.Offered.Count < 1 || draft.Offered.Count > LootKeys.Length) return false;
        if (state.Phase == DungeonRunPhase.TreasureDraft) return true;
        return draft.Choosing == null || draft.Takes > 0 && draft.Offered.Contains(draft.Choosing);
    }

    internal static readonly string[] LootKeys = { RetailKeys.LootOptionA, RetailKeys.LootOptionB, RetailKeys.LootOptionC };

    /// <summary>The offer subkeys (and their picks), which a pick rewrites.</summary>
    internal static readonly string[] OfferKeys = { RetailKeys.TreasureOption, RetailKeys.ChosenTreasure, RetailKeys.LootOptionA,
        RetailKeys.LootOptionB, RetailKeys.LootOptionC, RetailKeys.ChosenLoot };

    internal static bool Ended(DungeonRunPhase phase) => phase == DungeonRunPhase.Victory || phase == DungeonRunPhase.Defeat;

    /// <summary>
    /// The server subkeys for <paramref name="state"/>. <paramref name="tagClass"/> is the playmat's class (the run row's tray
    /// class), <paramref name="powerCard"/> the client card of the run's Hero Power (null: left out), <paramref name="heroHealth"/>
    /// the run hero's starting Health this fight, <paramref name="dbId"/> an engine or client card id to the client's dbId (0 or
    /// less: unknown, left out). Throws when the phase is not one the playmat shows.
    /// </summary>
    internal static IReadOnlyList<RetailKeyValue> Server(DungeonRun rules, DungeonRunState state, long tagClass, string powerCard, int heroHealth,
        Func<string, long> dbId, Func<int, long> lootTitle = null, DungeonRunProfile profile = null, string keepChosen = null)
    {
        if (rules == null) throw new ArgumentNullException(nameof(rules));
        if (state == null) throw new ArgumentNullException(nameof(state));
        if (!Shows(state)) throw new InvalidOperationException("The playmat does not show a run in phase " + state.Phase + ".");
        var keys = new List<RetailKeyValue>();
        void W(string subkey, IEnumerable<long> values) => keys.Add(new RetailKeyValue { Subkey = subkey, Values = values.ToArray() });
        IEnumerable<long> Ids(IEnumerable<string> ids) => ids.Select(id => string.IsNullOrEmpty(id) ? 0 : dbId(id)).Where(v => v > 0);
        string HeroOf(string bossId) => bossId == null ? null : rules.Data.Bosses.FirstOrDefault(b => b.Id == bossId)?.HeroCard;

        bool ended = Ended(state.Phase), drafting = DraftShown(state), choosingRule = RuleChoiceShown(state);
        bool tavern = !drafting && !choosingRule && TavernShown(state);
        // A draft follows the won floor's fight (Floor is not advanced until the picks are done). A rule choice opens the act,
        // before its first fight: Floor is that fight's.
        int fought = Math.Max(0, Math.Min(drafting ? state.Floor : state.Floor - 1, state.BossSequence.Count));
        if (ended && state.Phase == DungeonRunPhase.Victory) fought = state.BossSequence.Count;
        // The playmat lays out RetailKeys.NextBossSlots boss slots (Blackrock Crash's one wing has 8 bosses, a combined run up to
        // 16 floors): only the latest beaten bosses that fit before the next boss's slot are listed (phase 3 revisits the counter).
        var beaten = state.BossSequence.Take(fought).Select(HeroOf).ToList();
        int room = ended ? RetailKeys.NextBossSlots : RetailKeys.NextBossSlots - 1;
        if (beaten.Count > room) beaten = beaten.Skip(beaten.Count - room).ToList();

        W(RetailKeys.IsRunActive, new long[] { ended ? 0 : 1 });
        if (tagClass > 0)
        {
            W(RetailKeys.DeckClass, new[] { tagClass });
            W(RetailKeys.SelectedHeroClass, new[] { tagClass });
        }
        long power = string.IsNullOrEmpty(powerCard) ? 0 : dbId(powerCard);
        if (power > 0) W(RetailKeys.HeroPower, new[] { power });
        W(RetailKeys.DeckCardList, Ids(DeckCards(state)));
        W(RetailKeys.BossesDefeated, Ids(beaten));
        W(RetailKeys.BossesFought, Ids(beaten));
        // The kill counter (DAL map §D: SetUpBossKillCounter reads the class's BOSS_WINS / RUN_WINS, or the all-class totals):
        // every Fan-made run's bosses beaten and runs won, this run's beaten bosses included, under the playmat's class and the totals.
        long bossWins = fought + (profile?.Archive ?? new List<DungeonRunArchiveEntry>()).Sum(a => (long)Math.Max(0, a.Won ? a.FloorReached : a.FloorReached - 1));
        long runWins = (profile?.Heroes ?? new List<DungeonRunHeroStats>()).Sum(h => (long)h.Wins);
        if (tagClass > 0)
        {
            // Only the classes with progress subkeys (DAL map §D); the engine's DEMONHUNTER is the client's DEMON_HUNTER.
            string cls = ((SabberStoneCore.Enums.CardClass)tagClass).ToString();
            if (cls == "DEMONHUNTER") cls = "DEMON_HUNTER";
            if (CounterClasses.Contains(cls))
            {
                W(RetailKeys.BossWinsKey(cls), new[] { bossWins });
                W(RetailKeys.RunWinsKey(cls), new[] { runWins });
            }
        }
        W(RetailKeys.TotalBossWins, new[] { bossWins });
        W(RetailKeys.TotalRunWins, new[] { runWins });
        if (ended)
        {
            // §C run-end set: the graveyard (or the run-complete screen) shows until the client writes HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE.
            if (state.Phase == DungeonRunPhase.Defeat && state.Floor >= 1 && state.Floor <= state.BossSequence.Count)
                W(RetailKeys.BossLostTo, Ids(new[] { HeroOf(state.BossSequence[state.Floor - 1]) }));
            W(RetailKeys.SeenRunComplete, new long[] { 0 });
            return keys;
        }
        int nextFloor = drafting ? state.Floor + 1 : state.Floor;
        long next = tavern ? Ids(new[] { DungeonRun.TavernHostCard }).FirstOrDefault()
            : nextFloor >= 1 && nextFloor <= state.BossSequence.Count ? Ids(new[] { HeroOf(state.BossSequence[nextFloor - 1]) }).FirstOrDefault() : 0;
        if (next > 0) W(RetailKeys.NextBossFight, Enumerable.Repeat(next, RetailKeys.NextBossSlots));
        // The next fight's Health is known only at its pre-match (a draft's pick rewrites the keys once the run gets there); a
        // tavern visit shows Bob's (and a rule choice none: the rule it takes can change it).
        if (tavern) W(RetailKeys.NextBossHealth, new long[] { DungeonRun.TavernHostHealth });
        else if (!drafting && !choosingRule) W(RetailKeys.NextBossHealth, new long[] { rules.BossHealth(state) });
        if (heroHealth > 0) W(RetailKeys.HeroHealth, new long[] { heroHealth });
        // The offers: only the open draft's, every other offer key empty and every pick 0 ("not picked yet", map §E).
        var draft = drafting ? state.OpenDraft : null;
        var treasureOffer = TreasureCrate(rules, state, keepChosen);
        bool treasure = treasureOffer != null, loot = draft != null && !treasure;
        var treasureIds = new List<long>();
        if (treasure)
        {
            // The client's pick is an index into this list: every offer must be a card the client knows, or none is shown.
            treasureIds = treasureOffer.Select(id => string.IsNullOrEmpty(id) ? 0 : dbId(id)).ToList();
            if (treasureIds.Any(v => v <= 0))
                throw new InvalidOperationException("an offered treasure has no client card: " + string.Join(",", treasureOffer.Where(id => dbId(id ?? "") <= 0)));
        }
        W(RetailKeys.TreasureOption, treasureIds);
        W(RetailKeys.ChosenTreasure, new long[] { 0 });
        for (int i = 0; i < LootKeys.Length; i++)
        {
            // GIL map §E: entry 0 is the crate's title card, 0 for none (a combined bundle has none of its own: the caller lends one,
            // named after the bundle).
            bool offered = loot && i < draft.Offered.Count;
            long title = offered && lootTitle != null ? Math.Max(0, lootTitle(i)) : 0;
            W(LootKeys[i], offered ? new long[] { title }.Concat(Ids(rules.OfferCards(draft, draft.Offered[i]))) : Enumerable.Empty<long>());
        }
        W(RetailKeys.ChosenLoot, new long[] { 0 });
        return keys;
    }

    /// <summary>
    /// What the treasure crate offers for <paramref name="state"/>, in the client's pick order (its index is the pick): a treasure
    /// draft's offers, a keep-N draft's cards left of the bundle being kept, or a rule choice's options ("none" included); null
    /// when the treasure crate is not shown (the loot crates, or no offer).
    /// </summary>
    internal static IReadOnlyList<string> TreasureCrate(DungeonRun rules, DungeonRunState state, string keepChosen)
    {
        if (RuleChoiceShown(state)) return state.ModifierOffer.Offered;
        if (!DraftShown(state)) return null;
        if (state.Phase == DungeonRunPhase.TreasureDraft) return state.OpenDraft.Offered;
        string keeping = Keeping(state, keepChosen);
        return keeping == null ? null : KeepLeft(rules, state.OpenDraft, keeping);
    }

    private static readonly HashSet<string> CounterClasses = new HashSet<string>(StringComparer.Ordinal)
        { "PALADIN", "WARRIOR", "DRUID", "ROGUE", "SHAMAN", "PRIEST", "WARLOCK", "HUNTER", "MAGE", "DEMON_HUNTER" };

    /// <summary>The playmat's deck list: the run deck, then its treasures (each id the client does not know is left out by the caller).</summary>
    internal static IEnumerable<string> DeckCards(DungeonRunState state) =>
        state.Deck.Concat(state.Treasures ?? new List<string>()).Concat(state.ActiveTreasures ?? new List<string>());
}
