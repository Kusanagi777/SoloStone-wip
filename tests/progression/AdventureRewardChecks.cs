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

        // Retail Dalaran Heist (plan 2026-12-06, Task 11, owner Q10 convention): Prize of Shadows (168) for all five chapters won in
        // Normal and Got Away with It! (169) in Heroic, each its own receipt, granted once; the save reloads.
        const int PrizeOfShadows = 168, GotAwayWithIt = 169;
        string heist = Path.Combine(dir, "heist"); Directory.CreateDirectory(heist);
        string heistPath = Path.Combine(heist, "profile.xml");
        using (var profile = new LocalProfile(heistPath))
        {
            profile.SelectCardBack(0);
            Check(profile.GrantAdventureCardBack("DALARAN", "prize-of-shadows", PrizeOfShadows) && profile.GrantAdventureCardBack("DALARAN", "got-away-with-it", GotAwayWithIt)
                && profile.OwnsCardBack(PrizeOfShadows) && profile.OwnsCardBack(GotAwayWithIt) && profile.AdventureGrants.Count == 2,
                "granting (DALARAN, prize-of-shadows, 168) and (DALARAN, got-away-with-it, 169) writes two receipts and owns both card backs");
            byte[] before = File.ReadAllBytes(heistPath);
            Check(!profile.GrantAdventureCardBack("DALARAN", "prize-of-shadows", PrizeOfShadows) && !profile.GrantAdventureCardBack("DALARAN", "got-away-with-it", GotAwayWithIt)
                && File.ReadAllBytes(heistPath).SequenceEqual(before), "a second Heist grant of either returns false and the file's bytes are unchanged");
        }
        using (var reloaded = new LocalProfile(heistPath))
            Check(reloaded.OwnsCardBack(PrizeOfShadows) && reloaded.OwnsCardBack(GotAwayWithIt) && reloaded.AdventureGrants.Count == 2,
                "the Heist save reloads with both receipts and both card backs");

        // Retail Tombs of Terror (plan 2026-12-06-tombs-of-terror-retail, Task 11, RU7.14): Titanic Tasks (178) for all five chapters
        // won in Normal and Tomb Invader (179) in Heroic, each its own receipt, granted once; the save reloads.
        const int TitanicTasks = 178, TombInvader = 179;
        string tombs = Path.Combine(dir, "tombs"); Directory.CreateDirectory(tombs);
        string tombsPath = Path.Combine(tombs, "profile.xml");
        using (var profile = new LocalProfile(tombsPath))
        {
            profile.SelectCardBack(0);
            Check(profile.GrantAdventureCardBack("ULDUM", "titanic-tasks", TitanicTasks) && profile.GrantAdventureCardBack("ULDUM", "tomb-invader", TombInvader)
                && profile.OwnsCardBack(TitanicTasks) && profile.OwnsCardBack(TombInvader) && profile.AdventureGrants.Count == 2,
                "granting (ULDUM, titanic-tasks, 178) and (ULDUM, tomb-invader, 179) writes two receipts and owns both card backs");
            byte[] before = File.ReadAllBytes(tombsPath);
            Check(!profile.GrantAdventureCardBack("ULDUM", "titanic-tasks", TitanicTasks) && !profile.GrantAdventureCardBack("ULDUM", "tomb-invader", TombInvader)
                && File.ReadAllBytes(tombsPath).SequenceEqual(before), "a second Tombs grant of either returns false and the file's bytes are unchanged");
        }
        using (var reloaded = new LocalProfile(tombsPath))
            Check(reloaded.OwnsCardBack(TitanicTasks) && reloaded.OwnsCardBack(TombInvader) && reloaded.AdventureGrants.Count == 2,
                "the Tombs save reloads with both receipts and both card backs");

        // Retail Rumble Run (plan 2026-12-05, Task 7, owner Q7): the Rumble Runner (153) is also the ladder's Diamond card back,
        // so a profile may own it already. The adventure grant then writes its own receipt once and owns 153 once; the save
        // reloads (both receipts explain the one card back).
        const int RumbleRunner = 153;
        string seeded = Path.Combine(dir, "seeded"); Directory.CreateDirectory(seeded);
        string legacy = Path.Combine(seeded, "profile.xml");
        var previousTop = LocalProfile.NpcLegendTopRating;
        var previousNumber = LocalProfile.NpcLegendNumber;
        try
        {
            LocalProfile.NpcLegendTopRating = _ => 1885;
            LocalProfile.NpcLegendNumber = null;
            var slot = ProfileCatalog.Create(legacy, "Seeded Legend", new ProfileOptions { StartLegendOne = true });
            string ladder = ProfileCatalog.ProfilePathForId(legacy, slot.Id);
            var options = ProfileCatalog.OptionsForProfile(legacy, ladder);
            Check(LocalShop.LadderExclusiveCardBacks["Diamond"] == RumbleRunner && Read(ladder).OwnedCardBacks.Count(id => id == RumbleRunner) == 1,
                "a seeded Legend profile owns the ladder's Diamond card back 153 (Rumble Runner) once");
            using (var profile = new LocalProfile(ladder, options))
            {
                Check(profile.GrantAdventureCardBack("TRL", "rumble-runner", RumbleRunner) && profile.OwnsCardBack(RumbleRunner)
                    && profile.AdventureGrants.Count(g => g.Adventure == "TRL" && g.Reward == "rumble-runner" && g.CardBackId == RumbleRunner) == 1,
                    "granting (TRL, rumble-runner, 153) to a profile that owns 153 writes its receipt");
                Check(!profile.GrantAdventureCardBack("TRL", "rumble-runner", RumbleRunner), "a second Rumble Runner grant returns false");
            }
            using (var reloaded = new LocalProfile(ladder, options))
                Check(reloaded.OwnsCardBack(RumbleRunner) && reloaded.AdventureGrants.Count == 1 && Read(ladder).OwnedCardBacks.Count(id => id == RumbleRunner) == 1,
                    "the save reloads without \"Ownership differs from purchase receipts.\", one TRL receipt, 153 owned once");
        }
        finally { LocalProfile.NpcLegendTopRating = previousTop; LocalProfile.NpcLegendNumber = previousNumber; }
#endif
    }
}
