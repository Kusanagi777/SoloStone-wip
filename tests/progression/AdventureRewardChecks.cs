using System.Xml.Serialization;

// Retail Dungeon Run (plan 2026-12-04, Task 9): an adventure's card-back reward (the Candle King, 119) has its own receipt row
// (LocalProfileData.AdventureGrants), granted once, validated on reload, and absent from a save that has none.
internal static class AdventureRewardChecks
{
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); Console.WriteLine("PASS " + message); }

    internal static void Run(string root)
    {
#if ENGINE_SOURCE
        const int CandleKing = 119;
        var serializer = new XmlSerializer(typeof(LocalProfileData));
        LocalProfileData Read(string file) { using var stream = File.OpenRead(file); return (LocalProfileData)serializer.Deserialize(stream)!; }
        void Write(string file, LocalProfileData data) { using var stream = File.Create(file); serializer.Serialize(stream, data); }
        string dir = Path.Combine(root, "adventure-rewards"); Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "profile.xml");

        using (var profile = new LocalProfile(path))
        {
            profile.SelectCardBack(0);
            Check(!File.ReadAllText(path).Contains("AdventureGrants") && profile.AdventureGrants.Count == 0 && !profile.OwnsCardBack(CandleKing),
                "a save with no adventure grant writes no AdventureGrants element and does not own the Candle King");
            Check(profile.GrantAdventureCardBack("LOOT", "candle-king", CandleKing) && profile.OwnsCardBack(CandleKing)
                && profile.AdventureGrants.Count == 1 && profile.AdventureGrants[0].CardBackId == CandleKing && profile.AdventureGrants[0].Utc != null,
                "granting (LOOT, candle-king, 119) returns true and the card back is owned");
            byte[] before = File.ReadAllBytes(path);
            Check(!profile.GrantAdventureCardBack("LOOT", "candle-king", CandleKing) && File.ReadAllBytes(path).SequenceEqual(before),
                "a second grant returns false and the file's bytes are unchanged");
        }
        using (var reloaded = new LocalProfile(path))
            Check(reloaded.OwnsCardBack(CandleKing) && reloaded.AdventureGrants.Count == 1 && File.ReadAllText(path).Contains("<AdventureGrants>"),
                "the granted save validates after a reload and keeps its receipt");

        // Ownership without its receipt is refused, and the corrupt file is left as it was.
        var bare = Read(path);
        bare.AdventureGrants.Clear();
        string corrupt = Path.Combine(dir, "no-receipt.xml");
        Write(corrupt, bare);
        byte[] corruptBytes = File.ReadAllBytes(corrupt);
        string refused = null;
        try { using var ignored = new LocalProfile(corrupt); } catch (InvalidOperationException e) { refused = e.Message; }
        Check(refused == "Ownership differs from purchase receipts." && File.ReadAllBytes(corrupt).SequenceEqual(corruptBytes),
            "a save owning 119 with no grant row still throws \"Ownership differs from purchase receipts.\"");
        var twice = Read(path);
        twice.AdventureGrants.Add(new LocalAdventureGrant { Adventure = "LOOT", Reward = "candle-king", CardBackId = CandleKing, Utc = "u" });
        string duplicate = Path.Combine(dir, "duplicate.xml");
        Write(duplicate, twice);
        refused = null;
        try { using var ignored = new LocalProfile(duplicate); } catch (InvalidOperationException e) { refused = e.Message; }
        Check(refused == "Invalid adventure grant.", "a save with the same adventure reward granted twice is refused");
#endif
    }
}
