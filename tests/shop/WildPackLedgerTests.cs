using System.Reflection;
using System.Xml.Serialization;
using SabberStoneCore.Model;
using SabberStoneCore.Model.RandomPools;

// Wild format Task W0.4: Wild pack products and the pack ledger. WildPacksSurviveClosedSet (Review Focus 1): packs of a Wild
// set that cannot be opened now stay counted, are neither shown nor opened, and nothing throws; once open again they open.
internal static class WildPackLedgerTests
{
    static readonly XmlSerializer serializer = new XmlSerializer(typeof(LocalProfileData));
    static LocalProfileData Read(string path) { using var file = File.OpenRead(path); return (LocalProfileData)serializer.Deserialize(file)!; }
    static void Write(string path, LocalProfileData data) { using var file = File.Create(path); serializer.Serialize(file, data); }
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static string Refusal(Action action)
    {
        try { action(); return null; } catch (InvalidOperationException error) { return error.Message; }
    }
    static int Packs(LocalProfile profile, string type) => profile.PackInventory.SingleOrDefault(row => row.PackType == type)?.Count ?? 0;
    const string OgProduct = "pack-wild-og";

    internal static void Run(string root)
    {
        WildProductsOnlyWhenOpened();
        string path = Path.Combine(root, "wild-packs.xml");
        using (var p = new LocalProfile(path)) p.SelectCardBack(0);
        var fresh = Read(path);
        Check(fresh.PackCounters.Select(row => row.PackType).SequenceEqual(new[] { FairPackRules.Legacy }.Concat(FairPackRules.PackTypes)),
            "A fresh save has no Wild counters row");
        fresh.GoldBalance = 10000;
        fresh.DustBalance = 1000;
        WelcomeGiftTests.OwnGrantOnly(fresh);
        Write(path, fresh);

        // Bought while OG is opened (a child process with the override).
        Child("buy", path);
        string bought = File.ReadAllText(path);
        using (var p = new LocalProfile(path))
        {
            Check(Packs(p, "OG") == 3 && p.PackCounters.Any(row => row.PackType == "OG"), "WildPacksSurviveClosedSet: 3 OG packs still counted without the override");
            Check(!FairPackRules.IsOpenable("OG"), "WildPacksSurviveClosedSet: OG is not openable when closed");
            string refusal = Refusal(() => p.OpenPack("OG"));
            Check(refusal != null && refusal.Contains("OG") && refusal.Contains("cannot be opened now"), "WildPacksSurviveClosedSet: OpenPack(OG) refuses clearly: " + refusal);
            Check(Refusal(() => p.BeginNativePack("OG")) == refusal && Refusal(() => p.BeginNativePacks("OG", 2)) != null, "WildPacksSurviveClosedSet: native opens refuse too");
            if (p.PackInventory.All(row => row.PackType == "OG" || row.Count == 0))
                Check(Refusal(() => p.OpenPack()) == "No local packs are available.", "WildPacksSurviveClosedSet: the next pack skips a closed Wild type");
            Check(Packs(p, "OG") == 3, "WildPacksSurviveClosedSet: refusals keep the packs");
            var stacks = NativeUIProjection.ProjectedPackStacks(p.PackInventory.Select(row => (row.PackType, row.Count)).ToArray(), null, 0, false);
            Check(stacks.Sum(stack => stack.count) == p.PackInventory.Where(row => row.PackType != "OG").Sum(row => row.Count), "WildPacksSurviveClosedSet: no stack for closed OG");
            Check(LocalShop.Default.ReceiptProduct(OgProduct).PackType == "OG", "WildPacksSurviveClosedSet: the purchase receipt stays valid");
        }
        Check(File.ReadAllText(path) == bought, "WildPacksSurviveClosedSet: a refused open writes nothing");

        // A hand-edited ledger: a Wild row without its counters, or one counters row too many, is refused.
        var data = Read(path);
        foreach (var corrupt in new Action<LocalProfileData>[] {
            d => d.PackCounters.RemoveAll(row => row.PackType == "OG"),
            d => d.PackCounters.Add(new LocalPackProgress { PackType = "OG" }),
            d => d.PackCounters.Add(new LocalPackProgress { PackType = "NOT_A_SET" }),
            d => d.PackCounters.RemoveAll(row => row.PackType == FairPackRules.Standard) })
        {
            var bad = LocalProfile.Clone(data); corrupt(bad);
            string badPath = Path.Combine(root, "wild-packs-bad.xml"); Write(badPath, bad);
            Check(Refusal(() => { using var p = new LocalProfile(badPath); }) != null, "Malformed Wild pack ledger accepted");
        }

        // Opened again, with a resolved booster: all three open (the last as a pending native reveal) and reload there.
        Child("open", path);
        ReclosedSetKeepsCards(path);
        Console.WriteLine("PASS Wild pack ledger checks");
    }

    // OG closed again (C3) after the child opened its packs, crafted one of its cards and saved a Wild draft with it: the
    // save still loads, the cards stay owned and shown, and the draft is kept. They are not Wild-legal while OG is closed.
    static void ReclosedSetKeepsCards(string path)
    {
        var saved = Read(path);
        var og = WildFormat.PackCards("OG").Select(card => card.Id).ToHashSet(StringComparer.Ordinal);
        var ogRows = saved.Collection.Where(row => og.Contains(row.Id) && row.Count > 0).ToArray();
        Check(ogRows.Length >= 5 && saved.Collection.Any(row => row.Id == CraftedOg && row.Count > 0), "ReclosedSetKeepsCards: the child owns OG cards and the crafted " + CraftedOg);
        using (var p = new LocalProfile(path))
        {
            Check(ogRows.All(row => p.Collection.TryGetValue(row.Id, out int count) && count == row.Count), "ReclosedSetKeepsCards: OG cards stay owned");
            var stacks = NativeUIProjection.CollectionStacks(p).Select(row => row.Id).ToHashSet(StringComparer.Ordinal);
            Check(ogRows.All(row => stacks.Contains(row.Id)), "ReclosedSetKeepsCards: OG cards are shown in the collection");
            Check(p.CustomDecks.Any(deck => deck.Cards.Contains(CraftedOg)), "ReclosedSetKeepsCards: the Wild draft holding an OG card is kept");
            Check(!LocalCardCatalog.IsWildLegal(Cards.FromId(CraftedOg)), "ReclosedSetKeepsCards: a closed set's card is not Wild-legal");
            Check(p.PendingPacks.Single().PackType == "OG", "ReclosedSetKeepsCards: the pending OG reveal is kept");
            Check(p.WildGifts.Single().Id == "wild-og-first-pack" && p.Collection["OG_280"] == 1 && p.Collection["OG_281"] == 2,
                "ReclosedSetKeepsCards: the OG gift and its receipt are kept");
        }
        Check(Refusal(() => { using var p = new LocalProfile(path); p.SelectCardBack(0); }) == null, "ReclosedSetKeepsCards: the save writes again");
        Child("reopened", path);
    }
    const string CraftedOg = "OG_151";

    static void WildProductsOnlyWhenOpened()
    {
        var shop = LocalShop.Default;
        Check(shop.WildPackProducts.Count == 0 && !shop.Products.Any(p => p.Id.StartsWith("pack-wild-", StringComparison.Ordinal)),
            "WildProductsOnlyWhenOpened: no Wild product at W0");
        Check(shop.Products.Count(p => p.Kind == "Pack") == FairPackRules.PackTypes.Count, "WildProductsOnlyWhenOpened: Standard's pack products unchanged");
        Check(Refusal(() => shop.Product(OgProduct)) == "Unknown shop product.", "WildProductsOnlyWhenOpened: pack-wild-og is not sold at W0");
        Check(Refusal(() => shop.ReceiptProduct("pack-wild-nope")) == "Unknown shop product.", "WildProductsOnlyWhenOpened: unknown Wild product id");
        Check(FairPackRules.PlannedWildPackTypes.All(type => shop.ReceiptProduct(LocalShop.WildPackProductId(type)).PackType == type),
            "WildProductsOnlyWhenOpened: every planned Wild type keeps a receipt product");
        Check(LocalShop.WildPackProductId("THE_BARRENS") == "pack-wild-the-barrens", "WildProductsOnlyWhenOpened: product id form");
    }

    static void Child(string step, string path)
    {
        var start = new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
        if (Path.GetFileNameWithoutExtension(Environment.ProcessPath) == "dotnet") start.ArgumentList.Add(Assembly.GetEntryAssembly()!.Location);
        start.ArgumentList.Add("--wild-packs"); start.ArgumentList.Add(step); start.ArgumentList.Add(path);
        using var child = System.Diagnostics.Process.Start(start)!;
        var output = child.StandardOutput.ReadToEndAsync(); var error = child.StandardError.ReadToEndAsync();
        if (!child.WaitForExit(300000)) { child.Kill(); throw new Exception("Wild pack child timed out: " + step); }
        Check(child.ExitCode == 0, "Wild pack child failed (" + step + "): " + output.Result + error.Result);
        Console.Write(output.Result);
    }

    // Child process: OG opened (WildFormat.OverrideOpenedForHarness) before anything reads the Wild format.
    internal static void RunChild(string step, string path)
    {
        typeof(WildFormat).GetMethod("OverrideOpenedForHarness", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, new object[] { new[] { "OG" } });
        Check(FairPackRules.WildPackTypes.SequenceEqual(new[] { "OG" }), "child: OG is the one Wild pack type");
        var shop = LocalShop.Default;
        if (step == "buy")
        {
            var product = shop.Product(OgProduct);
            Check(product.Kind == "Pack" && product.Price == LocalEconomy.PackPrice && product.Price == 100 && product.MinQuantity == 1 && product.MaxQuantity == 50
                && product.PackType == "OG" && product.Description == shop.Product("pack-standard").Description,
                "WildProductsOnlyWhenOpened: pack-wild-og at 100 gold");
            var ids = shop.Products.Select(p => p.Id).ToList();
            Check(ids.IndexOf(OgProduct) == ids.FindLastIndex(id => shop.Product(id).Kind == "Pack") && shop.Products.Count(p => p.Kind == "Pack") == FairPackRules.PackTypes.Count + 1
                && shop.WildPackProducts.Single().Id == OgProduct, "WildProductsOnlyWhenOpened: one Wild product after Standard's packs");
            Check(!FairPackRules.IsOpenable("OG"), "child: opened OG without a booster is not openable");
            var logged = new List<string>();
            NativeUIProjection.WildPackLog = logged.Add;
            for (int i = 0; i < 2; i++)
                Check(NativeUIProjection.ProjectedPackStacks(new[] { ("OG", 3) }, null, 0, false).Count == 0, "child: no stack for OG without a booster");
            Check(logged.SequenceEqual(new[] { "WILD_PACK OG not shown: no booster resolved from this client" }), "child: logged once per session: " + string.Join("|", logged));
            using (var p = new LocalProfile(path))
            {
                p.Purchase(OgProduct, 3, 300, "wild-og-packs");
                Check(Packs(p, "OG") == 3 && p.PackCounters.Count(row => row.PackType == "OG") == 1, "child: bought 3 OG packs");
                Check(Refusal(() => p.OpenPack("OG"))?.Contains("cannot be opened now") == true, "child: no booster, no open");
            }
            using (var p = new LocalProfile(path)) Check(Packs(p, "OG") == 3, "child: 3 OG packs after a reload");
            // A save that holds only ledger cards never builds the retained index of closed Wild sets (W0.9 review: load time).
            var retained = (Lazy<HashSet<string>>)typeof(LocalProfile).GetField("retainedWildCardIds", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Check(!retained.IsValueCreated, "child: loading a save of ledger cards leaves the retained Wild index unbuilt");
        }
        else if (step == "open")
        {
            FairPackRules.RegisterRuntimeBoosters(new Dictionary<string, int> { ["OG"] = 900001 });
            Check(FairPackRules.IsOpenable("OG"), "child: OG openable with a booster");
            var stacks = NativeUIProjection.ProjectedPackStacks(new[] { ("OG", 3) }, null, 0, false);
            Check(stacks.SequenceEqual(new[] { (900001, 3) }) && NativeUIProjection.PackTypeForBooster(900001) == "OG", "child: OG stack on its booster");
            var pool = FairPackRules.Eligible("OG", FairPackRules.RuleVersion).Select(card => card.Id).ToHashSet(StringComparer.Ordinal);
            using (var p = new LocalProfile(path))
            {
                Check(p.WildGifts.Count == 0 && !p.Collection.ContainsKey("OG_280") && !p.Collection.ContainsKey("OG_281"), "OgFirstPackGift: none before the first OG pack");
                for (int i = 0; i < 2; i++)
                {
                    var pack = p.OpenPack("OG");
                    Check(pack.PackType == "OG" && pack.Cards.Count == 5 && pack.Cards.All(card => pool.Contains(card.Id)), "child: an OG pack of OG cards");
                    // Owner ruling W1-1b: the first OG pack also grants C'Thun x1 and Beckoner of Evil x2, once.
                    var gift = p.WildGifts.Single();
                    Check(gift.Id == "wild-og-first-pack" && p.Collection["OG_280"] == 1 && p.Collection["OG_281"] == 2
                        && gift.Cards.Select(row => row.CardId + ":" + row.Premium + ":" + row.Count + ":" + row.OwnedBefore)
                            .SequenceEqual(new[] { "OG_280:0:1:0", "OG_281:0:2:0" }), "OgFirstPackGift: granted once with the first OG pack (pack " + (i + 1) + ")");
                }
                Check(!pool.Contains("OG_280") && !pool.Contains("OG_281"), "OgFirstPackGift: the gift cards are in no OG pack");
                Check(!new LocalCraftingLedger(p).CommitBatch("OG_280", CraftDirection.Craft, 1, 1).Ok
                    && !new LocalCraftingLedger(p).CommitBatch("OG_281", CraftDirection.Disenchant, 1, 2).Ok
                    && p.Collection["OG_280"] == 1 && p.Collection["OG_281"] == 2, "OgFirstPackGift: the gift cards are neither crafted nor disenchanted");
                Check(NativeUIProjection.IsNativeCollectible("OG_280", p) && NativeUIProjection.IsNativeCollectible("OG_281", p),
                    "OgFirstPackGift: the owned gift cards are native collectibles (shown and deckable)");
                int owned = p.Collection.TryGetValue(CraftedOg, out int had) ? had : 0;
                var craft = new LocalCraftingLedger(p).CommitBatch(CraftedOg, CraftDirection.Craft, 1, owned);
                Check(craft.Ok && p.Collection[CraftedOg] == owned + 1, "child: crafted " + CraftedOg + " while OG is opened");
                var draft = p.CreateDraft("Wild OG", "HERO_08", LocalProfile.WildDeckFormat);
                p.SaveDraft(draft.Id, draft.Name, draft.Hero, new[] { CraftedOg }, draft.SortOrder, format: LocalProfile.WildDeckFormat);
                var pending = p.BeginNativePack("OG");
                Check(pending.PackType == "OG" && Packs(p, "OG") == 0, "child: the third OG pack as a pending reveal");
            }
            using (var p = new LocalProfile(path))
                Check(p.PendingPacks.Single().PackType == "OG" && p.PackCounters.Single(row => row.PackType == "OG").Counters.PacksOpened == 3,
                    "child: the opened packs survive a reload");
        }
        else if (step == "reopened")
        {
            using var p = new LocalProfile(path);
            Check(p.Collection.TryGetValue(CraftedOg, out int count) && count > 0 && p.CustomDecks.Any(deck => deck.Cards.Contains(CraftedOg))
                && LocalCardCatalog.IsWildLegal(Cards.FromId(CraftedOg)), "ReclosedSetKeepsCards: OG reopened, its cards are owned and Wild-legal again");
        }
        else throw new Exception("Unknown Wild pack child step " + step);
        Console.WriteLine("  Wild pack child " + step + " PASS");
    }
}
