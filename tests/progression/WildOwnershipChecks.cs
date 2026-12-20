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
    // Re-pinned in the upstream 0.7.0 merge for upstream's own crafting rules: playable Hero cards craft (#490), the historical
    // starter list no longer blocks admitted Wild pack cards (#87), Classic cards (the card facts' VAN_ rows included) are
    // craftable, on upstream's Wild path (the owner's default, 2026-12-17). Was e1364bf0....
    const string CraftableSha256 = "ac3c0629f94eb41d99a496b93ad9f3629df488e518cc49de0f8e7a0ab3356c17";

    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static string Sha256(IEnumerable<string> ids) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        string.Concat(ids.Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal).Select(id => id + "\n"))))).ToLowerInvariant();
    static IEnumerable<string> LedgerIds() => ((Lazy<EngineCard[]>)typeof(LocalProfile)
        .GetField("ledgerCards", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!).Value.Select(card => card.Id);

    // The cards of the sets the data file opened (W1.4 on), with their packs' includes (W1-2): they join the ledger and the
    // craftable ids beside Standard's.
    static HashSet<string> DataOpenedIds() => new HashSet<string>(WildFormat.Sets.Where(set => set.Opened)
        .SelectMany(OpenedCards).Select(card => card.Id), StringComparer.Ordinal);
    static IEnumerable<EngineCard> OpenedCards(WildFormat.Set set) => WildFormat.SetCards(set.SetId)
        .Concat(set.Pack == true ? WildFormat.PackCards(set.Name).Where(card => (int)card.Set != set.SetId) : Enumerable.Empty<EngineCard>());

    internal static void StandardLedgerUnchanged()
    {
        var opened = DataOpenedIds();
        var upstreamAdded = new HashSet<string>(LocalDecks.ClassicLedger.Value.Values.Concat(LocalDecks.WildCards.Value)
            .Select(card => card.Id), StringComparer.Ordinal);
        // Only what the fork's own sources did not already put in the ledger.
        upstreamAdded.ExceptWith(LocalCardCatalog.Current.Concat(LocalShop.StandardCollectionCards).Concat(LocalShop.WildCollectionCards).Select(card => card.Id));
        // On upstream's Wild path its admitted Wild catalog is craftable too; the pin covers the rest.
        var upstreamWild = new HashSet<string>(LocalDecks.WildCards.Value.Select(card => card.Id), StringComparer.Ordinal);
        upstreamWild.ExceptWith(LocalCardCatalog.Current.Concat(LocalShop.StandardCollectionCards).Concat(LocalShop.WildCollectionCards).Select(card => card.Id));
        var hashes = new[] {
            ("StandardCollectionCards", Sha256(LocalShop.StandardCollectionCards.Select(card => card.Id)), StandardCollectionSha256),
            // Upstream 0.7.0's Classic ledger and admitted Wild catalog joined the ledger in the merge; the pin covers the rest.
            ("ledgerCards", Sha256(LedgerIds().Where(id => !opened.Contains(id) && !upstreamAdded.Contains(id))), LedgerSha256),
            ("CraftableCardIds", Sha256(LocalCrafting.CraftableCardIds.Where(id => !opened.Contains(id) && !upstreamWild.Contains(id))), CraftableSha256) };
        foreach (var (name, actual, pinned) in hashes) Console.WriteLine("  StandardLedgerUnchanged: " + name + " sha256 " + actual);
        foreach (var (name, actual, pinned) in hashes) Check(actual == pinned, "StandardLedgerUnchanged: " + name + " moved");
    }

    // The no-argument run: Standard is unchanged, a closed set is not ownable, and (in a child process) opened sets are.
    internal static void Run()
    {
        StandardLedgerUnchanged();
        ClosedSetNotOwnable();
        PackIncludesUsable();
        OpenedHeroCardsPremium();
        Child("--wild-opened", "OpenedSetOwnable");
        Child("--wild-gifts", "SetGiftGrantedOnce");
        Console.WriteLine("PASS Wild ownership checks");
    }

    // Review I-1 (owner ruling W1-2): while GILNEAS is opened, its pack's six Hall of Fame includes are collection cards like
    // the set's own: crafted, shown, saved in a Wild deck (also after a reload) and disenchanted.
    static void PackIncludesUsable()
    {
        var gilneas = WildFormat.Sets.Single(set => set.Name == "GILNEAS");
        if (!gilneas.Opened) { Console.WriteLine("  PackIncludesUsable: GILNEAS is not opened in the data file, nothing to check"); return; }
        var includes = gilneas.Includes.Select(row => row.CardId).ToArray();
        var craftable = new HashSet<string>(LocalCrafting.CraftableCardIds, StringComparer.Ordinal);
        Check(includes.Length == 6 && includes.All(id => LocalProfile.KnownLedgerCard(id) && LocalCrafting.TryGetPrice(id, out _, out _)
            && craftable.Contains(id) && LocalCardCatalog.IsWildLegal(Cards.FromId(id))), "PackIncludesUsable: the six are ledger, craftable and Wild-legal");
        const string genn = "GIL_692";
        Check(includes.Contains(genn), "PackIncludesUsable: " + genn + " is an include");
        var serializer = new XmlSerializer(typeof(LocalProfileData));
        string root = Path.Combine(Path.GetTempPath(), "hs-wild-includes-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        try
        {
            string path = Path.Combine(root, "profile.xml");
            using (var profile = new LocalProfile(path)) profile.SelectCardBack(0);
            LocalProfileData data;
            using (var file = File.OpenRead(path)) data = (LocalProfileData)serializer.Deserialize(file)!;
            data.DustBalance = 5000;
            using (var file = File.Create(path)) serializer.Serialize(file, data);
            long deckId;
            using (var profile = new LocalProfile(path))
            {
                Check(new LocalCraftingLedger(profile).CommitBatch(genn, CraftDirection.Craft, 1, 0).Ok && profile.Collection[genn] == 1,
                    "PackIncludesUsable: " + genn + " is crafted");
                Check(NativeUIProjection.NativeCollectiblePool(LocalCrafting.CraftableCardIds).Contains(genn),
                    "PackIncludesUsable: " + genn + " is registered as a native collectible (Normal and Golden)");
                var draft = profile.CreateDraft("Wild HOF", "HERO_08", LocalProfile.WildDeckFormat);
                profile.SaveDraft(draft.Id, draft.Name, draft.Hero, new[] { genn }, draft.SortOrder, format: LocalProfile.WildDeckFormat);
                deckId = draft.Id;
            }
            using (var profile = new LocalProfile(path))
            {
                Check(profile.GetDraft(deckId).Cards.SequenceEqual(new[] { genn }), "PackIncludesUsable: the Wild deck holding " + genn + " reloads");
                Check(new LocalCraftingLedger(profile).CommitBatch(genn, CraftDirection.Disenchant, 1, 1).Ok && profile.Collection.GetValueOrDefault(genn) == 0,
                    "PackIncludesUsable: " + genn + " is disenchanted");
            }
        }
        finally { Directory.Delete(root, true); }
        Console.WriteLine("  PackIncludesUsable: the six GILNEAS includes are crafted, deckable and disenchanted");
    }

    // Review minor 1 (owner answer W1-3): an opened set's hero card is craftable, so its Golden copy is priced too.
    static void OpenedHeroCardsPremium()
    {
        var heroes = LocalShop.WildCollectionCards.Where(card => card.Type == CardType.HERO && card.Rarity != Rarity.FREE).Select(card => card.Id).ToArray();
        if (heroes.Length == 0) { Console.WriteLine("  OpenedHeroCardsPremium: no opened hero card, nothing to check"); return; }
        Check(heroes.All(id => LocalCrafting.TryGetPrice(id, out _, out _) && LocalCrafting.TryGetPrice(id, 1, out _, out int dust) && dust > 0),
            "OpenedHeroCardsPremium: every opened hero card has a Normal and a Golden price");
        Console.WriteLine("  OpenedHeroCardsPremium: " + heroes.Length + " hero cards priced Normal and Golden");
    }

    static void Child(string flag, string name)
    {
        var start = new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
        if (Path.GetFileNameWithoutExtension(Environment.ProcessPath) == "dotnet") start.ArgumentList.Add(Assembly.GetEntryAssembly()!.Location);
        start.ArgumentList.Add(flag);
        using var child = System.Diagnostics.Process.Start(start)!;
        var output = child.StandardOutput.ReadToEndAsync(); var error = child.StandardError.ReadToEndAsync();
        if (!child.WaitForExit(300000)) { child.Kill(); throw new Exception(name + ": child timed out"); }
        Check(child.ExitCode == 0, name + ": child failed: " + output.Result + error.Result);
        Console.Write(output.Result);
    }

    // Child process (--wild-gifts), owner ruling W1-1b: LOOTAPALOOZA opened, so the load-time gift LOOT_357 Marin the Fox x1
    // is granted once per save (its receipt stops a repeat, also after a reload), never past the playset, and it is grant only.
    internal static void SetGiftGrantedOnce()
    {
        typeof(WildFormat).GetMethod("OverrideOpenedForHarness", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, new object[] { new[] { "LOOTAPALOOZA" } });
        const string marin = "LOOT_357";
        Check(LocalProfile.KnownLedgerCard(marin) && LocalCrafting.GetIneligibility(marin) == CraftIneligibility.GrantOnly
            && !LocalCrafting.TryGetPrice(marin, out _, out _) && !LocalCrafting.TryGetPrice(marin, 1, out _, out _)
            && !LocalCrafting.CraftableCardIds.Contains(marin), "SetGiftGrantedOnce: " + marin + " is ownable and grant only");
        var serializer = new XmlSerializer(typeof(LocalProfileData));
        string root = Path.Combine(Path.GetTempPath(), "hs-wild-gifts-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        try
        {
            string path = Path.Combine(root, "profile.xml");
            using (var profile = new LocalProfile(path))
            {
                profile.SelectCardBack(0);
                Check(!profile.Collection.ContainsKey(marin) && profile.WildGifts.Count == 0, "SetGiftGrantedOnce: a plain open grants nothing");
                Check(profile.GrantWildGiftsIfDue(), "SetGiftGrantedOnce: the gift is due once LOOTAPALOOZA is opened");
                Check(profile.Collection[marin] == 1 && !profile.GrantWildGiftsIfDue(), "SetGiftGrantedOnce: one copy, then nothing more");
                var receipt = profile.WildGifts.Single();
                Check(receipt.Id == "wild-lootapalooza-marin" && receipt.Cards.Single() is var row && row.CardId == marin && row.Premium == 0
                    && row.Count == 1 && row.OwnedBefore == 0, "SetGiftGrantedOnce: the receipt");
                Check(!new LocalCraftingLedger(profile).CommitBatch(marin, CraftDirection.Disenchant, 1, 1).Ok && profile.Collection[marin] == 1,
                    "SetGiftGrantedOnce: the gift copy is not disenchanted");
            }
            using (var profile = new LocalProfile(path))
                Check(profile.Collection[marin] == 1 && !profile.GrantWildGiftsIfDue(), "SetGiftGrantedOnce: a reload grants nothing more");

            // A save that already holds its playset gets a zero receipt; a hand-edited receipt is refused.
            LocalProfileData data;
            using (var file = File.OpenRead(path)) data = (LocalProfileData)serializer.Deserialize(file)!;
            var full = LocalProfile.Clone(data);
            full.WildGifts.Clear();
            string fullPath = Path.Combine(root, "full.xml");
            using (var file = File.Create(fullPath)) serializer.Serialize(file, full);
            using (var profile = new LocalProfile(fullPath))
                Check(profile.GrantWildGiftsIfDue() && profile.Collection[marin] == 1 && profile.WildGifts.Single().Cards.Single().Count == 0
                    && profile.WildGifts.Single().Cards.Single().OwnedBefore == 1, "SetGiftGrantedOnce: at the playset the receipt adds 0");
            foreach (var corrupt in new Action<LocalProfileData>[] {
                d => d.WildGifts[0].Cards[0].Count = 2,
                d => d.WildGifts[0].Id = "wild-not-a-gift",
                d => d.WildGifts.Add(LocalProfile.Clone(d.WildGifts[0])),
                d => d.WildGifts[0].Cards[0].Premium = 1 })
            {
                var bad = LocalProfile.Clone(data); corrupt(bad);
                string badPath = Path.Combine(root, "bad.xml");
                using (var file = File.Create(badPath)) serializer.Serialize(file, bad);
                bool refused = false;
                try { using var profile = new LocalProfile(badPath); } catch (InvalidOperationException) { refused = true; }
                Check(refused, "SetGiftGrantedOnce: a hand-edited Wild gift receipt is refused");
            }
        }
        finally { Directory.Delete(root, true); }
        Console.WriteLine("  SetGiftGrantedOnce: LOOT_357 granted once, grant only");
    }

    // A card of the first closed pack set and of the first closed craft-only set (not always Wild): GVG and LOE at W1.
    static void ClosedSetNotOwnable()
    {
        // The fork's closed Wild sets apply on the fork's Wild path only; upstream's Wild (the default since the 0.7.0 merge)
        // makes its whole admitted catalog ownable.
        if (!LocalDecks.ForkWildPath) { Console.WriteLine("  ClosedSetNotOwnable: skipped, upstream's Wild path is on"); return; }
        var opened = DataOpenedIds();
        Check(LocalShop.WildCollectionCards.Select(card => card.Id).ToHashSet(StringComparer.Ordinal).SetEquals(opened),
            "ClosedSetNotOwnable: the Wild collection is the opened sets' cards");
        var closed = new[] { true, false }.Select(pack => WildFormat.Sets.First(set => set.Pack == pack && !set.Opened
            && !WildFormat.AlwaysWildSets.ContainsKey(set.SetId))).ToArray();
        foreach (string id in closed.Select(set => WildFormat.SetCards(set.SetId, ignoreOpened: true)
            .First(card => card.Rarity != Rarity.FREE && card.Type != CardType.HERO).Id))
            Check(LocalCrafting.GetIneligibility(id) == CraftIneligibility.NotInCraftableSets && !LocalCrafting.TryGetPrice(id, out _, out _)
                && !LocalProfile.KnownLedgerCard(id), "ClosedSetNotOwnable: " + id + " is not craftable and not in the ledger");
    }

    // Child process (--wild-opened): OG and NAXX opened before anything reads the Wild format.
    internal static void OpenedSetOwnable()
    {
        // The fork's opened Wild sets apply on the fork's Wild path only (see ClosedSetNotOwnable).
        if (!LocalDecks.ForkWildPath) { Console.WriteLine("  OpenedSetOwnable: skipped, upstream's Wild path is on"); return; }
        typeof(WildFormat).GetMethod("OverrideOpenedForHarness", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, new object[] { new[] { "OG", "NAXX" } });
        // The two sets and any other set the data file opened (W1.4 on).
        var setCards = WildFormat.Sets.Where(set => set.Opened || set.Name == "OG" || set.Name == "NAXX").SelectMany(OpenedCards)
            .GroupBy(card => card.Id, StringComparer.Ordinal).Select(group => group.First()).ToArray();
        Check(setCards.Length > 0 && LocalShop.WildCollectionCards.Select(card => card.Id).OrderBy(id => id, StringComparer.Ordinal)
            .SequenceEqual(setCards.Select(card => card.Id).OrderBy(id => id, StringComparer.Ordinal)), "OpenedSetOwnable: WildCollectionCards are the opened sets' cards");
        var setIds = new HashSet<string>(setCards.Select(card => card.Id), StringComparer.Ordinal);
        Check(setCards.All(card => LocalProfile.KnownLedgerCard(card.Id)), "OpenedSetOwnable: every opened card is a ledger card");
        Check(Sha256(LedgerIds().Where(id => !setIds.Contains(id))) == LedgerSha256, "OpenedSetOwnable: the rest of the ledger is unchanged");
        // OG's first-pack gift cards (owner ruling W1-1b) are grant only, never craftable.
        var gifts = new HashSet<string>(LocalWildGifts.CardIds, StringComparer.Ordinal);
        var added = setCards.Where(card => card.Rarity != Rarity.FREE && !gifts.Contains(card.Id)).Select(card => card.Id).ToArray();
        var craftable = new HashSet<string>(LocalCrafting.CraftableCardIds, StringComparer.Ordinal);
        Check(added.All(craftable.Contains) && Sha256(craftable.Where(id => !setIds.Contains(id))) == CraftableSha256,
            "OpenedSetOwnable: CraftableCardIds grew by exactly the two sets' cards of a rarity other than FREE");
        foreach (string id in new[] { "OG_280", "OG_281" })
            Check(setIds.Contains(id) && !craftable.Contains(id) && LocalCrafting.GetIneligibility(id) == CraftIneligibility.GrantOnly
                && !LocalCrafting.TryGetPrice(id, out _, out _) && !LocalCrafting.TryGetPrice(id, 1, out _, out _),
                "OpenedSetOwnable: the OG gift card " + id + " is owned but neither crafted, disenchanted nor crafted Golden");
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
