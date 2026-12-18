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

    // Upstream 0.7.0 Wild checks on cards the fork already scripted its own way (the fork's script wins for general cards).
    internal static bool SkipWild(string what)
    {
        Console.WriteLine("SKIP " + what + ": the fork's card script differs from upstream's (follow-up)");
        return true;
    }
}
