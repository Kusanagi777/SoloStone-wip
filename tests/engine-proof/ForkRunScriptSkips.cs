using System.Linq;
// Owner decision 2026-12-17 (upstream 0.7.0 merge): upstream's Dungeon Run and Monster Hunt are the default modes and their
// modules script their cards (EffectModules.UpstreamAdventureIds), replacing the fork's run scripts for those cards. The fork's
// proofs of those replaced scripts (its retail rulings on boss powers, Temporal Loop, the Final Challenge) are skipped here, with
// a printed line, until they are ported to upstream's scripts.
internal static class ForkRunScriptSkips
{
    internal static bool Skip(string what)
    {
        Console.WriteLine("SKIP " + what + ": the fork's run script was replaced by upstream's (owner 2026-12-17)");
        return true;
    }

    // Owner decision 2026-12-19: on the cards of CardSets.Client.Adventures.ForkWinsCards the fork's script wins again, so
    // upstream's own checks of those cards are skipped (with a printed line); upstream's checks of its other cards still run.
    internal static bool ForkWins(params string[] ids)
    {
        var hit = ids.Where(id => SabberStoneCore.CardSets.Client.Adventures.ForkWinsCards.Ids.Contains(id)).ToArray();
        if (hit.Length == 0) return false;
        Console.WriteLine("SKIP upstream check of " + string.Join(", ", hit) + ": the fork's script wins on this card (owner 2026-12-19)");
        return true;
    }

    // Upstream 0.7.0 Wild checks on cards the fork already scripted its own way (the fork's script wins for general cards).
    internal static bool SkipWild(string what)
    {
        Console.WriteLine("SKIP " + what + ": the fork's card script differs from upstream's (follow-up)");
        return true;
    }
}
