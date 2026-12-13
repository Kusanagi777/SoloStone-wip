using System.Xml.Serialization;

// Dungeon Run fights on the strict profile (plugin/LocalProfile.cs, docs/design/dungeon-run.md R12): a run fight's Pending is
// flagged DungeonRun (LocalMatchRecord.NeverSettles), carries no NPC encounter, mode or difficulty stamp (bosses ignore the
// save's NPC difficulty), survives the V15 -> current upgrade with its flag, and is dropped, never booked, by Settle and
// RecoverInterrupted. The run's own state lives in the dungeon-run.xml sidecar, which the profile schema never touches.
// Only the run's END pays (design R13, combined Wild run spec D5): LocalProfile.GrantDungeonRunReward pays gold, dust and packs
// once per run seed with a receipt (LocalProfileData.DungeonRunRewards), refuses a typed seed, and the pack ledger takes every
// type it grants (a Wild type's counters row comes with its first packs).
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
        RunEndReward(dir);
        Console.WriteLine("PASS Dungeon Run profile: run fights carry no NPC difficulty, the V15 upgrade keeps the flag, Settle and recovery drop them;"
            + " the run end pays once per seed with a receipt, a replay and a typed seed pay nothing, the pack ledger takes every granted type");
    }

    private static LocalDungeonRunReward Reward(string seed, int gold, int dust, params string[] packs) =>
        new LocalDungeonRunReward { Seed = seed, Bosses = 5, Majors = 1, Gold = gold, Dust = dust, Packs = packs.ToList() };

    private static int PacksOf(LocalProfile profile, string type) => profile.PackInventory.Where(p => p.PackType == type).Sum(p => p.Count);

    private static void RunEndReward(string dir)
    {
        string path = Path.Combine(dir, "reward.xml");
        const string Seed = "00C0FFEE12345678", Other = "7FFFFFFFFFFFFFFF";
        // Legacy, a Standard type and a planned Wild type: every kind the ledger keeps (FairPackRules.IsKnown).
        string standard = FairPackRules.PackTypes[0], wild = FairPackRules.PlannedWildPackTypes[0];
        using (var profile = new LocalProfile(path))
        {
            profile.PersistNewProfile(new ProfileOptions());
            Check(!File.ReadAllText(path).Contains("DungeonRunRewards") && profile.DungeonRunRewards.Count == 0 && profile.DungeonRunReward(Seed) == null,
                "a save with no run-end reward writes no DungeonRunRewards element");
            int gold = profile.Gold, packs = profile.UnopenedPacks, legacy = PacksOf(profile, FairPackRules.Legacy), standardBefore = PacksOf(profile, standard);
            long dust = profile.DustBalance;
            Check(profile.GrantDungeonRunReward(Reward(Seed, 130, 110, FairPackRules.Legacy, standard, wild, FairPackRules.Legacy), typedSeed: false),
                "the run end pays");
            var receipt = profile.DungeonRunReward(Seed);
            Check(profile.Gold == gold + 130 && profile.DustBalance == dust + 110 && profile.UnopenedPacks == packs + 4
                && PacksOf(profile, FairPackRules.Legacy) == legacy + 2 && PacksOf(profile, standard) == standardBefore + 1 && PacksOf(profile, wild) == 1,
                "gold, dust and each pack are paid in one commit");
            Check(receipt != null && receipt.Gold == 130 && receipt.Dust == 110 && receipt.Bosses == 5 && receipt.Majors == 1 && receipt.Utc != null
                && receipt.Packs.SequenceEqual(new[] { FairPackRules.Legacy, standard, wild, FairPackRules.Legacy }), "the receipt records what was paid");

            // A replayed run end (the same seed: a reload, a second call) pays nothing and commits nothing.
            byte[] paid = File.ReadAllBytes(path);
            Check(!profile.GrantDungeonRunReward(Reward(Seed, 250, 200, FairPackRules.Legacy), typedSeed: false)
                && File.ReadAllBytes(path).SequenceEqual(paid) && profile.Gold == gold + 130, "a replayed run end pays nothing more");
            // A typed seed never pays, nor does a malformed reward; nothing is committed.
            Reject<ArgumentException>(() => profile.GrantDungeonRunReward(Reward(Other, 10, 0), typedSeed: true), "a typed-seed run");
            Reject<ArgumentException>(() => profile.GrantDungeonRunReward(Reward(Other, 10, 0, "NOT_A_PACK_TYPE"), typedSeed: false), "an unknown pack type");
            Reject<ArgumentException>(() => profile.GrantDungeonRunReward(Reward("not-a-seed", 10, 0), typedSeed: false), "a seed that is not a run seed");
            Reject<ArgumentException>(() => profile.GrantDungeonRunReward(Reward(Other, -1, 0), typedSeed: false), "a negative amount");
            Check(File.ReadAllBytes(path).SequenceEqual(paid) && profile.DungeonRunReward(Other) == null, "a refused reward commits nothing");
            // Another run seed pays again, with its own receipt.
            Check(profile.GrantDungeonRunReward(Reward(Other, 10, 0), typedSeed: false) && profile.DungeonRunRewards.Count == 2
                && profile.Gold == gold + 140, "another run pays with its own receipt");
        }
        using (var reloaded = new LocalProfile(path))
            Check(reloaded.DungeonRunRewards.Count == 2 && reloaded.DungeonRunReward(Seed)?.Gold == 130 && PacksOf(reloaded, wild) == 1
                && File.ReadAllText(path).Contains("<DungeonRunRewards>") && !reloaded.GrantDungeonRunReward(Reward(Seed, 1, 1), typedSeed: false),
                "the paid save validates after a reload (the ledger takes the Wild type), keeps its receipts and still refuses a replay");

        // A save with the same run paid twice is refused, and the file is left as it was.
        var twice = Read(path);
        twice.DungeonRunRewards.Add(twice.DungeonRunRewards[0]);
        string duplicate = Path.Combine(dir, "reward-twice.xml");
        Write(duplicate, twice);
        byte[] duplicateBytes = File.ReadAllBytes(duplicate);
        string refused = null;
        try { using var ignored = new LocalProfile(duplicate); } catch (InvalidOperationException e) { refused = e.Message; }
        Check(refused == "Invalid Dungeon Run reward receipt." && File.ReadAllBytes(duplicate).SequenceEqual(duplicateBytes),
            "a save with one run seed paid twice is refused and left as it was");
    }
}
