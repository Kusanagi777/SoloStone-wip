using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.RandomPools;
using SabberStoneCore.Model;
using EngineCard = SabberStoneCore.Model.Card;

// Wild format Task W0.3: opened sets are ownable and craftable; Standard's ledger universe does not move.
internal static class WildOwnershipChecks
{
    // Recorded by this check on the base commit (before WildCollectionCards existed).
    const string StandardCollectionSha256 = "2f56a6dfe446ba366d0c689fe7c849f5fe2f7aadc769af9a7eec0da79dd4e108";
    const string LedgerSha256 = "ae4cfc9c584986844c643e8005f3efc9aa0e83f549549a539ba822dccf87869c";
    const string CraftableSha256 = "e1364bf0af148b79ce17fac85ebfa6dde8e6ed37b8e1c9fa835b3a4a8a16d9f2";

    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static string Sha256(IEnumerable<string> ids) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        string.Concat(ids.Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal).Select(id => id + "\n"))))).ToLowerInvariant();
    static IEnumerable<string> LedgerIds() => ((Lazy<EngineCard[]>)typeof(LocalProfile)
        .GetField("ledgerCards", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!).Value.Select(card => card.Id);

    internal static void StandardLedgerUnchanged()
    {
        var hashes = new[] {
            ("StandardCollectionCards", Sha256(LocalShop.StandardCollectionCards.Select(card => card.Id)), StandardCollectionSha256),
            ("ledgerCards", Sha256(LedgerIds()), LedgerSha256),
            ("CraftableCardIds", Sha256(LocalCrafting.CraftableCardIds), CraftableSha256) };
        foreach (var (name, actual, pinned) in hashes) Console.WriteLine("  StandardLedgerUnchanged: " + name + " sha256 " + actual);
        foreach (var (name, actual, pinned) in hashes) Check(actual == pinned, "StandardLedgerUnchanged: " + name + " moved");
    }

    // The no-argument run: Standard is unchanged, a closed set is not ownable, and (in a child process) opened sets are.
    internal static void Run()
    {
        StandardLedgerUnchanged();
        ClosedSetNotOwnable();
        var start = new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
        if (Path.GetFileNameWithoutExtension(Environment.ProcessPath) == "dotnet") start.ArgumentList.Add(Assembly.GetEntryAssembly()!.Location);
        start.ArgumentList.Add("--wild-opened");
        using var child = System.Diagnostics.Process.Start(start)!;
        var output = child.StandardOutput.ReadToEndAsync(); var error = child.StandardError.ReadToEndAsync();
        if (!child.WaitForExit(300000)) { child.Kill(); throw new Exception("OpenedSetOwnable: child timed out"); }
        Check(child.ExitCode == 0, "OpenedSetOwnable: child failed: " + output.Result + error.Result);
        Console.Write(output.Result);
        Console.WriteLine("PASS Wild ownership checks");
    }

    static void ClosedSetNotOwnable()
    {
        Check(!LocalShop.WildCollectionCards.Any(), "ClosedSetNotOwnable: no set is opened at W0");
        foreach (string id in new[] { "OG_134", "FP1_001" })
            Check(LocalCrafting.GetIneligibility(id) == CraftIneligibility.NotInCraftableSets && !LocalCrafting.TryGetPrice(id, out _, out _)
                && !LocalProfile.KnownLedgerCard(id), "ClosedSetNotOwnable: " + id + " is not craftable and not in the ledger");
    }

    // Child process (--wild-opened): OG and NAXX opened before anything reads the Wild format.
    internal static void OpenedSetOwnable()
    {
        typeof(WildFormat).GetMethod("OverrideOpenedForHarness", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, new object[] { new[] { "OG", "NAXX" } });
        var setCards = new[] { "OG", "NAXX" }.SelectMany(name => WildFormat.SetCards(WildFormat.Sets.Single(set => set.Name == name).SetId)).ToArray();
        Check(setCards.Length > 0 && LocalShop.WildCollectionCards.Select(card => card.Id).OrderBy(id => id, StringComparer.Ordinal)
            .SequenceEqual(setCards.Select(card => card.Id).OrderBy(id => id, StringComparer.Ordinal)), "OpenedSetOwnable: WildCollectionCards are the two sets' cards");
        var setIds = new HashSet<string>(setCards.Select(card => card.Id), StringComparer.Ordinal);
        Check(setCards.All(card => LocalProfile.KnownLedgerCard(card.Id)), "OpenedSetOwnable: every opened card is a ledger card");
        Check(Sha256(LedgerIds().Where(id => !setIds.Contains(id))) == LedgerSha256, "OpenedSetOwnable: the rest of the ledger is unchanged");
        var added = setCards.Where(card => card.Rarity != Rarity.FREE).Select(card => card.Id).ToArray();
        var craftable = new HashSet<string>(LocalCrafting.CraftableCardIds, StringComparer.Ordinal);
        Check(added.All(craftable.Contains) && Sha256(craftable.Where(id => !setIds.Contains(id))) == CraftableSha256,
            "OpenedSetOwnable: CraftableCardIds grew by exactly the two sets' cards of a rarity other than FREE");
        Check(Sha256(LocalShop.StandardCollectionCards.Select(card => card.Id)) == StandardCollectionSha256, "OpenedSetOwnable: Standard collection unchanged");
        foreach (var (id, craft) in new[] { ("OG_134", LocalCrafting.LegendaryCraft), ("FP1_001", LocalCrafting.CommonCraft) })
            Check(LocalCrafting.TryGetPrice(id, out int buy, out _) && buy == craft, "OpenedSetOwnable: " + id + " crafts at " + craft);

        var serializer = new XmlSerializer(typeof(LocalProfileData));
        string root = Path.Combine(Path.GetTempPath(), "hs-wild-ownership-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        try
        {
            string path = Path.Combine(root, "profile.xml");
            using (var profile = new LocalProfile(path)) profile.SelectCardBack(0);
            LocalProfileData data;
            using (var file = File.OpenRead(path)) data = (LocalProfileData)serializer.Deserialize(file)!;
            data.DustBalance = 10000;
            using (var file = File.Create(path)) serializer.Serialize(file, data);
            using (var profile = new LocalProfile(path))
            {
                var ledger = new LocalCraftingLedger(profile);
                Check(ledger.CommitBatch("OG_134", CraftDirection.Craft, 1, 0).Ok && ledger.OwnedCount("OG_134") == 1, "OpenedSetOwnable: crafts OG_134");
                Check(ledger.CommitBatch("FP1_001", CraftDirection.Craft, 2, 0).Ok && ledger.OwnedCount("FP1_001") == 2, "OpenedSetOwnable: crafts two FP1_001");
            }
            using (var profile = new LocalProfile(path))
            {
                var ledger = new LocalCraftingLedger(profile);
                Check(ledger.OwnedCount("OG_134") == 1 && ledger.OwnedCount("FP1_001") == 2, "OpenedSetOwnable: crafted cards survive a reload");
                Check(ledger.CommitBatch("OG_134", CraftDirection.Disenchant, 1, 1).Ok && ledger.OwnedCount("OG_134") == 0
                    && ledger.CommitBatch("FP1_001", CraftDirection.Disenchant, 2, 2).Ok && ledger.OwnedCount("FP1_001") == 0,
                    "OpenedSetOwnable: disenchants them");
            }
        }
        finally { Directory.Delete(root, true); }
        Console.WriteLine($"  OpenedSetOwnable: OG and NAXX opened: {setCards.Length} cards ownable, {added.Length} craftable");
    }
}
