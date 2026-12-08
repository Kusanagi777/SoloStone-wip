internal static partial class NativeArena
{
    // An Arena match owns the match while its pending record says Arena. After settlement the record is in history and the
    // client is still in GAMEPLAY (results, then the post-game route): the last settled match decides until the scene changes.
    // A debug scenario or Dungeon Run fight never settles (no history row), so the last settled match is the one before it:
    // while such a match is pending or just finished it is never Arena's (no DRAFT post-game route, presence or phase hooks).
    private static bool OwnsArenaMatch()
    {
        var profile = LocalLadder.Profile;
        if (profile == null || LocalLadder.ActiveNeverSettles) return false;
        if (profile.HasPendingMatch) return ArenaRules.IsArena(profile.PendingMode);
        return SceneMgr.IsInitialized() && SceneMgr.Get().GetMode() == SceneMgr.Mode.GAMEPLAY && ArenaRules.IsArena(profile.LastSettledMode);
    }
}
