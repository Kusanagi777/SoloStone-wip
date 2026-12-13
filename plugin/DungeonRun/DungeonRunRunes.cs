using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
// The client assembly has a global Card type that shadows the engine's (see LocalNativeText.cs).
using EngineCard = SabberStoneCore.Model.Card;

/// <summary>
/// Rune-aware drafting for a Wild-ruleset Death Knight run (combined Wild run, chunk C5). Retail's deck rule: a Death Knight deck's
/// runes are the most of each rune type any of its cards needs (SabberStoneCore.Actions.RuneRules.FromCards, the rule Build Deck and
/// DungeonRunDeck.RunesLegal already use), at most 3 in all. A draft offer may hold rune-cost cards only when the run deck plus every
/// card of the offer keeps that rule, so whatever the player keeps of it, the deck stays legal. A Wild run of another class takes
/// no rune-cost card at all (limit 0: rune cards are Death Knight cards, and ULDA_729 Multiclassing opens the Death Knight
/// entries to any run). Null (<see cref="For"/>) for a legacy run, whose catalog holds no rune-cost card: it draws as before.
/// </summary>
internal sealed class DungeonRunRuneFit
{
    /// <summary>Retail's rune limit of a Death Knight deck (RuneRules.IsLegalForClass).</summary>
    internal const int MaxRunes = 3;

    private readonly int blood, frost, unholy, limit;

    private DungeonRunRuneFit(int blood, int frost, int unholy, int limit)
    {
        this.blood = blood; this.frost = frost; this.unholy = unholy; this.limit = limit;
    }

    /// <summary>The rune fit of <paramref name="state"/>'s deck, or null when the run's draws need none (see the class summary).</summary>
    internal static DungeonRunRuneFit For(DungeonRun run, DungeonRunState state)
    {
        if (state.Ruleset != DungeonRunRuleset.Wild) return null;
        // Another class's fit counts only the offer's cards, so a rune card already in its deck never closes its drafts.
        if (run.RunClasses(state).FirstOrDefault() != nameof(CardClass.DEATHKNIGHT)) return new DungeonRunRuneFit(0, 0, 0, 0);
        var deck = Needs(state.Deck);
        return new DungeonRunRuneFit(deck.Blood, deck.Frost, deck.Unholy, MaxRunes);
    }

    /// <summary>The rune needs of <paramref name="ids"/> (component-wise maxima); an unknown card needs none.</summary>
    internal static SabberStoneCore.Actions.RuneRequirements Needs(IEnumerable<string> ids) =>
        SabberStoneCore.Actions.RuneRules.FromCards(ids.Select(Find).Where(c => c != null));

    /// <summary>The deck plus <paramref name="cards"/> keeps the rune limit.</summary>
    internal bool Allows(IEnumerable<string> cards)
    {
        var add = Needs(cards);
        return Math.Max(blood, add.Blood) + Math.Max(frost, add.Frost) + Math.Max(unholy, add.Unholy) <= limit;
    }

    /// <summary>
    /// <paramref name="candidate"/> may join the offer's <paramref name="drawn"/> cards: the deck plus both keeps the limit, and
    /// <paramref name="more"/> further distinct cards of <paramref name="pool"/> can still complete the offer within it.
    /// </summary>
    internal bool Fits(IReadOnlyList<string> drawn, string candidate, int more, IReadOnlyList<string> pool)
    {
        var next = drawn.Concat(new[] { candidate }).ToList();
        return Allows(next) && Completes(next, more, pool.Where(id => id != candidate).ToList());
    }

    /// <summary>A pool entry can be offered: some <paramref name="size"/> of its distinct candidates keep the limit together.</summary>
    internal bool Offers(IReadOnlyList<string> candidates, int size)
    {
        var distinct = candidates.Distinct(StringComparer.Ordinal).ToList();
        return Completes(new List<string>(), Math.Min(size, distinct.Count), distinct);
    }

    // Whether `more` distinct cards of `pool` (none of them in `drawn`) can join `drawn` within the limit (depth at most 3).
    private bool Completes(List<string> drawn, int more, List<string> pool)
    {
        if (more <= 0) return true;
        // Rune-free cards never change the runes: enough of them complete any legal start without a search.
        if (pool.Count(id => !DungeonRunValidator.HasRuneCost(id)) >= more) return Allows(drawn);
        for (int i = 0; i < pool.Count; i++)
        {
            drawn.Add(pool[i]);
            bool ok = Allows(drawn) && Completes(drawn, more - 1, pool.Skip(i + 1).ToList());
            drawn.RemoveAt(drawn.Count - 1);
            if (ok) return true;
        }
        return false;
    }

    private static EngineCard Find(string id)
    {
        try { return id == null ? null : Cards.FromId(id); } catch { return null; }
    }
}
