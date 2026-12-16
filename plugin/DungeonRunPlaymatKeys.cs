using System;
using System.Collections.Generic;
using System.Linq;

// A combined (Fan-made modes) run projected onto the borrowed adventure's server key, so the client's own playmat shows it
// between fights (plan "native in-run screens", phase 1): the run's class, Hero Power, deck list, the bosses beaten, the next
// boss and both Healths, or at a run end the graveyard (a loss) or the run-complete screen (a win). The same subkeys as a
// retail Dungeon Run (RetailKeys.Server, client map docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md §B-§C).
// No offer subkey is written: drafts, the tavern and the act's rule choice stay on the run menu. Values go to the client's
// memory cache only (NativeDungeonRunPicker); nothing here reads or writes a save.
internal static class DungeonRunPlaymatKeys
{
    /// <summary>The run phases the playmat shows: the next fight, or the run's end.</summary>
    internal static bool Shows(DungeonRunPhase phase) =>
        phase == DungeonRunPhase.PreMatch || phase == DungeonRunPhase.Victory || phase == DungeonRunPhase.Defeat;

    internal static bool Ended(DungeonRunPhase phase) => phase == DungeonRunPhase.Victory || phase == DungeonRunPhase.Defeat;

    /// <summary>
    /// The server subkeys for <paramref name="state"/>. <paramref name="tagClass"/> is the playmat's class (the run row's tray
    /// class), <paramref name="powerCard"/> the client card of the run's Hero Power (null: left out), <paramref name="heroHealth"/>
    /// the run hero's starting Health this fight, <paramref name="dbId"/> an engine or client card id to the client's dbId (0 or
    /// less: unknown, left out). Throws when the phase is not one the playmat shows.
    /// </summary>
    internal static IReadOnlyList<RetailKeyValue> Server(DungeonRun rules, DungeonRunState state, long tagClass, string powerCard, int heroHealth,
        Func<string, long> dbId)
    {
        if (rules == null) throw new ArgumentNullException(nameof(rules));
        if (state == null) throw new ArgumentNullException(nameof(state));
        if (!Shows(state.Phase)) throw new InvalidOperationException("The playmat does not show a run in phase " + state.Phase + ".");
        var keys = new List<RetailKeyValue>();
        void W(string subkey, IEnumerable<long> values) => keys.Add(new RetailKeyValue { Subkey = subkey, Values = values.ToArray() });
        IEnumerable<long> Ids(IEnumerable<string> ids) => ids.Select(id => string.IsNullOrEmpty(id) ? 0 : dbId(id)).Where(v => v > 0);
        string HeroOf(string bossId) => bossId == null ? null : rules.Data.Bosses.FirstOrDefault(b => b.Id == bossId)?.HeroCard;

        bool ended = Ended(state.Phase);
        int fought = Math.Max(0, Math.Min(state.Floor - 1, state.BossSequence.Count));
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
        if (ended)
        {
            // §C run-end set: the graveyard (or the run-complete screen) shows until the client writes HAS_SEEN_LATEST_DUNGEON_RUN_COMPLETE.
            if (state.Phase == DungeonRunPhase.Defeat && state.Floor >= 1 && state.Floor <= state.BossSequence.Count)
                W(RetailKeys.BossLostTo, Ids(new[] { HeroOf(state.BossSequence[state.Floor - 1]) }));
            W(RetailKeys.SeenRunComplete, new long[] { 0 });
            return keys;
        }
        long next = Ids(new[] { HeroOf(state.BossSequence[state.Floor - 1]) }).FirstOrDefault();
        if (next > 0) W(RetailKeys.NextBossFight, Enumerable.Repeat(next, RetailKeys.NextBossSlots));
        W(RetailKeys.NextBossHealth, new long[] { rules.BossHealth(state) });
        if (heroHealth > 0) W(RetailKeys.HeroHealth, new long[] { heroHealth });
        return keys;
    }

    /// <summary>The playmat's deck list: the run deck, then its treasures (each id the client does not know is left out by the caller).</summary>
    internal static IEnumerable<string> DeckCards(DungeonRunState state) =>
        state.Deck.Concat(state.Treasures ?? new List<string>()).Concat(state.ActiveTreasures ?? new List<string>());
}
