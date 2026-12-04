// Client-free stand-ins for the private Dungeon Run client types that NativeHomeUI.cs and the extracted NativeCrafting
// hooks name (plugin/NativeDungeonRunUI.cs, NativeDungeonRunEditor.cs, NativeDungeonRunText.cs, NativeAdventureChooser.cs).
// Their defaults are the state without a run: the Fan-made modes and Solo Adventures faces are not live and no Build Deck
// editor session is open, so every upstream check here sees upstream's behaviour.
internal static class NativeDungeonRunUI
{
    internal static bool HomeReady;
}

internal static class NativeAdventureChooser
{
    internal static bool HomeReady;
}

internal static class NativeDungeonRunEditor
{
    internal static bool Active;
    internal static readonly List<Exception> Aborts = new();
    internal static void Abort(Exception error) => Aborts.Add(error);
}

internal static class NativeDungeonRunText
{
    internal const string HomeTooltip = "Dungeon Run stand-in tooltip";
    internal const string EditorCraftingOff = "Dungeon Run stand-in: crafting is off";
}
