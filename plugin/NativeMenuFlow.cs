internal enum NativeHomeControl
{
    Unsupported,
    Traditional,
    Arena,
    Collection,
    OpenPacks,
    Store,
    DungeonRun,
    Modes
}

internal enum NativeMenuTarget
{
    None,
    Picker,
    Arena,
    Collection,
    Pack,
    // The local shop already opened the store (NativeShop fires the STORE press itself): nothing to route or block.
    LocalShop,
    // The Dungeon Run screen, a dialog over the HUB (NativeDungeonRunUI).
    DungeonRun,
    // SoloStone's modes (Dungeon Run, ...) in the client's Modes screen (NativeModesMenu).
    Modes
}

internal static class NativeMenuFlow
{
    internal static NativeMenuTarget HomeRoute(NativeHomeControl control)
    {
        if (control == NativeHomeControl.Arena) return NativeMenuTarget.Arena;
        if (control == NativeHomeControl.Traditional) return NativeMenuTarget.Picker;
        if (control == NativeHomeControl.Collection) return NativeMenuTarget.Collection;
        if (control == NativeHomeControl.OpenPacks) return NativeMenuTarget.Pack;
        if (control == NativeHomeControl.Store) return NativeMenuTarget.LocalShop;
        if (control == NativeHomeControl.DungeonRun) return NativeMenuTarget.DungeonRun;
        if (control == NativeHomeControl.Modes) return NativeMenuTarget.Modes;
        return NativeMenuTarget.None;
    }

    // runBuildLeaving: a Build Deck editor session is leaving CM (design K "Belt"). DungeonRunEditor.ExitAllowed is the same
    // formula, kept as its mirror (the verify suites test it there; this file builds without the Dungeon Run sources).
    internal static bool CollectionExitAllowed(bool loggedIn, bool localActive, bool pickerOrigin, bool runBuildLeaving = false) =>
        loggedIn || localActive && (pickerOrigin || runBuildLeaving);

    internal static bool FatalPackDisconnectReturnsHome(bool replayActive) => !replayActive;
}
