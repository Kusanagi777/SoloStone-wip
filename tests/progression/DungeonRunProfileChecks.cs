using System.Xml.Serialization;

// Dungeon Run fights on the strict profile (plugin/LocalProfile.cs, docs/design/dungeon-run.md R12): a run fight's Pending is
// flagged DungeonRun (LocalMatchRecord.NeverSettles), carries no NPC encounter, mode or difficulty stamp (bosses ignore the
// save's NPC difficulty), survives the V15 -> current upgrade with its flag, and is dropped, never booked, by Settle and
// RecoverInterrupted. The run's own state lives in the dungeon-run.xml sidecar, which the profile schema never touches.
internal static class DungeonRunProfileChecks
{
    private static readonly XmlSerializer Xml = new XmlSerializer(typeof(LocalProfileData));
    private static void Check(bool ok, string message) { if (!ok) throw new Exception("Dungeon Run profile: " + message); }
    private static void Reject<T>(Action action, string message) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new Exception("Dungeon Run profile: expected " + typeof(T).Name + ": " + message);
    }
    private static LocalProfileData Read(string path) { using var input = File.OpenRead(path); return (LocalProfileData)Xml.Deserialize(input)!; }
    private static void Write(string path, LocalProfileData data) { using var output = File.Create(path); Xml.Serialize(output, data); }

    internal static void Run(string root)
    {
        string dir = Path.Combine(root, "dungeon-run-profile"); Directory.CreateDirectory(dir);

        // A run fight never takes the save's NPC difficulty, even with one left armed, and refuses an NPC, mode or placement.
        string fight = Path.Combine(dir, "fight.xml");
        using (var profile = new LocalProfile(fight))
        {
            profile.PersistNewProfile(new ProfileOptions());
            Check(profile.NpcDifficulty == "medium" && !profile.PendingNeverSettles, "a new save is Medium with nothing pending");
            profile.ArmDungeonRun();
            Reject<ArgumentException>(() => profile.Begin("dungeon-run", "boss-deck", 21, null, null, null, CasualRules.Mode), "a run fight in Casual mode");
            Check(!profile.HasPendingMatch, "a refused run fight commits nothing");
            profile.ArmDungeonRun();
            Reject<ArgumentException>(() => profile.Begin("dungeon-run", "boss-deck", 22, "npc.a", "npc-dragon-warrior", 1200), "a run fight against a world NPC");
            Check(!profile.HasPendingMatch, "a refused run encounter commits nothing");
            profile.ArmDungeonRun();
            profile.ArmNpcDifficulty("easy");
            var record = profile.Begin("dungeon-run", "boss-deck", 23);
            Check(record.DungeonRun && record.NeverSettles && record.NpcDifficulty == null && record.NpcId == null && record.Mode == null
                && record.PlacementOpponent == null && record.Pet == null, "a run fight is flagged and carries no encounter, difficulty, mode, placement or pet");
            Check(profile.PendingNeverSettles && profile.Pending.DungeonRun, "the pending record reads as NeverSettles");
        }
        string text = File.ReadAllText(fight);
        Check(text.Contains("<DungeonRun>true</DungeonRun>") && !text.Contains("<NpcDifficulty>easy"), "the flag is written; no difficulty stamp");

        // A mid-fight save written at V15 upgrades to the current version with the flag (one-way, with a byte-exact backup).
        var legacy = Read(fight);
        legacy.Version = 15;
        Write(fight, legacy);
        byte[] original = File.ReadAllBytes(fight);
        int settledBefore = legacy.Matches.Count;
        using (var profile = new LocalProfile(fight))
        {
            Check(profile.HasPendingMatch && profile.Pending.DungeonRun && profile.PendingNeverSettles, "V15 upgrade keeps the run fight's pending flag");
        }
        var upgraded = Read(fight);
        Check(upgraded.Version == LocalProfile.SaveVersion && upgraded.Pending?.DungeonRun == true
            && File.ReadAllText(fight).Contains("<DungeonRun>true</DungeonRun>"), "the upgraded file is current and still flags the fight");
        Check(original.SequenceEqual(File.ReadAllBytes(fight + ".v15.bak")), "byte-exact V15 backup");

        // Recovery (a crash mid-fight) drops it: no history row, no Abandoned ladder loss.
        using (var profile = new LocalProfile(fight))
        {
            int stars = profile.Stars;
            profile.RecoverInterrupted();
            Check(!profile.HasPendingMatch && !profile.PendingNeverSettles && profile.History.Count == settledBefore && profile.Stars == stars,
                "RecoverInterrupted drops the run fight without a trace");
        }

        // Settle drops a run fight the same way.
        using (var profile = new LocalProfile(fight))
        {
            profile.ArmDungeonRun();
            var record = profile.Begin("dungeon-run", "boss-deck", 24);
            profile.Settle(record.Id, "Won", 7, false);
            Check(!profile.HasPendingMatch && profile.History.Count == settledBefore && profile.HasPendingRewardPresentation == false,
                "Settle drops the run fight: no history row and no reward to present");
        }
        Console.WriteLine("PASS Dungeon Run profile: run fights carry no NPC difficulty, the V15 upgrade keeps the flag, Settle and recovery drop them");
    }
}
