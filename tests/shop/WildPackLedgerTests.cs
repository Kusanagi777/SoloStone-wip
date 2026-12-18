using System.Reflection;
using System.Xml.Serialization;
using SabberStoneCore.Enums;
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
    // The planned pack set this test opens and closes: the first one, not always Wild, that the data file leaves closed (GVG
    // once the W1 sets are opened). Its crafted card is a Neutral Common of its pack.
    static readonly string T = WildFormat.Sets.First(s => s.Pack == true && !s.Opened && !WildFormat.AlwaysWildSets.ContainsKey(s.SetId)).Name;
    static readonly string TProduct = LocalShop.WildPackProductId(T);
    static readonly string Crafted = WildFormat.PackCards(T).First(card => card.Rarity == Rarity.COMMON && card.Class == CardClass.NEUTRAL).Id;
    static string[] DataOpened => WildFormat.Sets.Where(s => s.Pack == true && s.Opened).Select(s => s.Name).ToArray();

    internal static void Run(string root)
    {
        WildProductsOnlyWhenOpened();
        string path = Path.Combine(root, "wild-packs.xml");
        using (var p = new LocalProfile(path)) p.SelectCardBack(0);
        var fresh = Read(path);
        // Upstream 0.7.0's fresh save may carry its own optional counter rows (Classic, WILD); none is a fork per-set Wild type.
        Check(fresh.PackCounters.All(row => row.PackType == FairPackRules.Legacy || FairPackRules.PackTypes.Contains(row.PackType))
            && fresh.PackCounters.Any(row => row.PackType == FairPackRules.Legacy)
            && !fresh.PackCounters.Any(row => FairPackRules.IsWildType(row.PackType)),
            "A fresh save has no Wild counters row");
        fresh.GoldBalance = 10000;
        fresh.DustBalance = 1000;
        WelcomeGiftTests.OwnGrantOnly(fresh);
        Write(path, fresh);

        // Bought while the set is opened (a child process with the override).
        Child("buy", path);
        string bought = File.ReadAllText(path);
        using (var p = new LocalProfile(path))
        {
            Check(Packs(p, T) == 3 && p.PackCounters.Any(row => row.PackType == T), "WildPacksSurviveClosedSet: 3 " + T + " packs still counted without the override");
            Check(!FairPackRules.IsOpenable(T), "WildPacksSurviveClosedSet: " + T + " is not openable when closed");
            string refusal = Refusal(() => p.OpenPack(T));
            Check(refusal != null && refusal.Contains(T) && refusal.Contains("cannot be opened now"), "WildPacksSurviveClosedSet: OpenPack(" + T + ") refuses clearly: " + refusal);
            Check(Refusal(() => p.BeginNativePack(T)) == refusal && Refusal(() => p.BeginNativePacks(T, 2)) != null, "WildPacksSurviveClosedSet: native opens refuse too");
            if (p.PackInventory.All(row => row.PackType == T || row.Count == 0))
                Check(Refusal(() => p.OpenPack()) == "No local packs are available.", "WildPacksSurviveClosedSet: the next pack skips a closed Wild type");
            Check(Packs(p, T) == 3, "WildPacksSurviveClosedSet: refusals keep the packs");
            var stacks = NativeUIProjection.ProjectedPackStacks(p.PackInventory.Select(row => (row.PackType, row.Count)).ToArray(), null, 0, false);
            Check(stacks.Sum(stack => stack.count) == p.PackInventory.Where(row => row.PackType != T).Sum(row => row.Count), "WildPacksSurviveClosedSet: no stack for closed " + T + "");
            Check(LocalShop.Default.ReceiptProduct(TProduct).PackType == T, "WildPacksSurviveClosedSet: the purchase receipt stays valid");
        }
        Check(File.ReadAllText(path) == bought, "WildPacksSurviveClosedSet: a refused open writes nothing");

        // A hand-edited ledger: a Wild row without its counters, or one counters row too many, is refused.
        var data = Read(path);
        foreach (var corrupt in new Action<LocalProfileData>[] {
            d => d.PackCounters.RemoveAll(row => row.PackType == T),
            d => d.PackCounters.Add(new LocalPackProgress { PackType = T }),
            d => d.PackCounters.Add(new LocalPackProgress { PackType = "NOT_A_SET" }),
            d => d.PackCounters.RemoveAll(row => row.PackType == FairPackRules.Standard) })
        {
            var bad = LocalProfile.Clone(data); corrupt(bad);
            string badPath = Path.Combine(root, "wild-packs-bad.xml"); Write(badPath, bad);
            Check(Refusal(() => { using var p = new LocalProfile(badPath); }) != null, "Malformed Wild pack ledger accepted");
        }

        // Opened again, with a resolved booster: all three open (the last as a pending native reveal) and reload there.
        Child("open", path);
        // A re-closed set is the fork's Wild path only; upstream's Wild (the default since the 0.7.0 merge) admits its cards.
        if (LocalDecks.ForkWildPath) ReclosedSetKeepsCards(path);
        else Console.WriteLine("  ReclosedSetKeepsCards: skipped, upstream's Wild path is on");

        // Owner ruling W1-1b, on a save of its own: OG's first-pack gift (a child with OG opened and its booster), then the
        // save loads here whether or not the data file has OG opened, with the gift and its receipt kept.
        string giftPath = Path.Combine(root, "wild-og-gift.xml");
        using (var p = new LocalProfile(giftPath)) p.SelectCardBack(0);
        var giftData = Read(giftPath); giftData.GoldBalance = 1000; Write(giftPath, giftData);
        Child("og-gift", giftPath);
        using (var p = new LocalProfile(giftPath))
            Check(p.WildGifts.Single().Id == "wild-og-first-pack" && p.Collection["OG_280"] == 1 && p.Collection["OG_281"] == 2,
                "OgFirstPackGift: the gift and its receipt load in a process without the override");
        Console.WriteLine("PASS Wild pack ledger checks");
    }

    // The set closed again (C3) after the child opened its packs, crafted one of its cards and saved a Wild draft with it: the
    // save still loads, the cards stay owned and shown, and the draft is kept. They are not Wild-legal while it is closed.
    static void ReclosedSetKeepsCards(string path)
    {
        var saved = Read(path);
        var og = WildFormat.PackCards(T).Select(card => card.Id).ToHashSet(StringComparer.Ordinal);
        var ogRows = saved.Collection.Where(row => og.Contains(row.Id) && row.Count > 0).ToArray();
        Check(ogRows.Length >= 5 && saved.Collection.Any(row => row.Id == Crafted && row.Count > 0), "ReclosedSetKeepsCards: the child owns " + T + " cards and the crafted " + Crafted);
        using (var p = new LocalProfile(path))
        {
            Check(ogRows.All(row => p.Collection.TryGetValue(row.Id, out int count) && count == row.Count), "ReclosedSetKeepsCards: " + T + " cards stay owned");
            var stacks = NativeUIProjection.CollectionStacks(p).Select(row => row.Id).ToHashSet(StringComparer.Ordinal);
            Check(ogRows.All(row => stacks.Contains(row.Id)), "ReclosedSetKeepsCards: " + T + " cards are shown in the collection");
            Check(p.CustomDecks.Any(deck => deck.Cards.Contains(Crafted)), "ReclosedSetKeepsCards: the Wild draft holding an " + T + " card is kept");
            Check(!LocalCardCatalog.IsWildLegal(Cards.FromId(Crafted)), "ReclosedSetKeepsCards: a closed set's card is not Wild-legal");
            Check(p.PendingPacks.Single().PackType == T, "ReclosedSetKeepsCards: the pending " + T + " reveal is kept");
        }
        Check(Refusal(() => { using var p = new LocalProfile(path); p.SelectCardBack(0); }) == null, "ReclosedSetKeepsCards: the save writes again");
        // Review C-1: the readers of saved decks (native bootstrap, deck editor, shop and recipe projections, rematch) take the
        // kept draft; starting it is refused with a clear reason, and it is not a playable deck.
        using (var p = new LocalProfile(path))
        {
            foreach (var deck in p.CustomDecks) LocalProfile.LedgerDeck(deck.Name, deck.Hero, deck.Cards, deck.Sideboards, false, stored: true);
            var kept = p.CustomDecks.First(deck => deck.Cards.Contains(Crafted));
            Check(Refusal(() => LocalProfile.LedgerDeck(kept.Name, kept.Hero, kept.Cards, kept.Sideboards, false)) != null,
                "ReclosedSetKeepsCards: saving the kept draft again is refused while " + T + " is closed");
            Check(!p.IsDeckComplete(kept.Id) && Refusal(() => LocalProfile.PlayableDeck(kept.Name, kept.Hero, kept.Cards, kept.Sideboards))
                == LocalProfile.ClosedWildSetDeckMessage, "ReclosedSetKeepsCards: the kept draft cannot start, with a clear reason");
        }
        // A Legend deck snapshot that holds the retained card: the save loads and writes again.
        var legend = Read(path);
        var filler = LocalShop.StandardCollectionCards.Where(card => card.Class == CardClass.NEUTRAL && card.Rarity == Rarity.COMMON
            && card.Type == CardType.MINION).Select(card => card.Id).Distinct().Take(15).ToArray();
        legend.LegendDeck = new LocalLegendDeck { MatchId = Guid.NewGuid().ToString(), DeckName = "Legend " + T, Hero = "HERO_08",
            Cards = filler.SelectMany(id => new[] { id, id }).Take(29).Append(Crafted).ToList() };
        string legendPath = Path.Combine(Path.GetDirectoryName(path)!, "wild-packs-legend.xml");
        Write(legendPath, legend);
        Check(Refusal(() => { using var p = new LocalProfile(legendPath); p.SelectCardBack(0); }) == null,
            "ReclosedSetKeepsCards: a Legend snapshot holding an " + T + " card loads and the save writes again");
        Child("reopened", path);
    }

    static void WildProductsOnlyWhenOpened()
    {
        var shop = LocalShop.Default;
        var opened = DataOpened.Select(LocalShop.WildPackProductId).ToArray();
        Check(shop.WildPackProducts.Select(p => p.Id).SequenceEqual(opened)
            && shop.Products.Where(p => p.Id.StartsWith("pack-wild-", StringComparison.Ordinal)).Select(p => p.Id).SequenceEqual(opened),
            "WildProductsOnlyWhenOpened: a Wild product only for each opened pack set");
        Check(shop.Products.Count(p => p.Kind == "Pack") == FairPackRules.PackTypes.Count + opened.Length, "WildProductsOnlyWhenOpened: Standard's pack products unchanged");
        Check(Refusal(() => shop.Product(TProduct)) == "Unknown shop product.", "WildProductsOnlyWhenOpened: " + TProduct + " is not sold while closed");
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

    // Child process: the set opened (WildFormat.OverrideOpenedForHarness) before anything reads the Wild format.
    internal static void RunChild(string step, string path)
    {
        if (step == "og-gift") { OgFirstPackGift(path); return; }
        typeof(WildFormat).GetMethod("OverrideOpenedForHarness", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, new object[] { new[] { T } });
        var types = FairPackRules.PlannedWildPackTypes.Where(type => type == T || DataOpened.Contains(type)).ToArray();
        Check(FairPackRules.WildPackTypes.SequenceEqual(types), "child: " + T + " joins the data file's opened Wild pack types");
        var shop = LocalShop.Default;
        if (step == "buy")
        {
            var product = shop.Product(TProduct);
            Check(product.Kind == "Pack" && product.Price == LocalEconomy.PackPrice && product.Price == 100 && product.MinQuantity == 1 && product.MaxQuantity == 50
                && product.PackType == T && product.Description == shop.Product("pack-standard").Description,
                "WildProductsOnlyWhenOpened: " + TProduct + " at 100 gold");
            var packs = shop.Products.Where(p => p.Kind == "Pack").Select(p => p.Id).ToList();
            Check(packs.Skip(FairPackRules.PackTypes.Count).SequenceEqual(types.Select(LocalShop.WildPackProductId)) && packs.Count == FairPackRules.PackTypes.Count + types.Length
                && shop.WildPackProducts.Select(p => p.Id).SequenceEqual(types.Select(LocalShop.WildPackProductId)),
                "WildProductsOnlyWhenOpened: one product per opened Wild type after Standard's packs, in release order");
            Check(!FairPackRules.IsOpenable(T), "child: opened " + T + " without a booster is not openable");
            var logged = new List<string>();
            NativeUIProjection.WildPackLog = logged.Add;
            for (int i = 0; i < 2; i++)
                Check(NativeUIProjection.ProjectedPackStacks(new[] { (T, 3) }, null, 0, false).Count == 0, "child: no stack for " + T + " without a booster");
            // Each opened Wild type without a booster is logged once, on the first projection, in release order.
            Check(logged.SequenceEqual(types.Select(type => "WILD_PACK " + type + " not shown: no booster resolved from this client")), "child: logged once per session: " + string.Join("|", logged));
            using (var p = new LocalProfile(path))
            {
                p.Purchase(TProduct, 3, 300, "wild-og-packs");
                Check(Packs(p, T) == 3 && p.PackCounters.Count(row => row.PackType == T) == 1, "child: bought 3 " + T + " packs");
                Check(Refusal(() => p.OpenPack(T))?.Contains("cannot be opened now") == true, "child: no booster, no open");
            }
            using (var p = new LocalProfile(path)) Check(Packs(p, T) == 3, "child: 3 " + T + " packs after a reload");
            // A save that holds only ledger cards never builds the retained index of closed Wild sets (W0.9 review: load time).
            var retained = (Lazy<HashSet<string>>)typeof(LocalProfile).GetField("retainedWildCardIds", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            Check(!retained.IsValueCreated, "child: loading a save of ledger cards leaves the retained Wild index unbuilt");
        }
        else if (step == "open")
        {
            FairPackRules.RegisterRuntimeBoosters(new Dictionary<string, int> { [T] = 900001 });
            Check(FairPackRules.IsOpenable(T), "child: " + T + " openable with a booster");
            var stacks = NativeUIProjection.ProjectedPackStacks(new[] { (T, 3) }, null, 0, false);
            Check(stacks.SequenceEqual(new[] { (900001, 3) }) && NativeUIProjection.PackTypeForBooster(900001) == T, "child: " + T + " stack on its booster");
            var pool = FairPackRules.Eligible(T, FairPackRules.RuleVersion).Select(card => card.Id).ToHashSet(StringComparer.Ordinal);
            using (var p = new LocalProfile(path))
            {
                for (int i = 0; i < 2; i++)
                {
                    var pack = p.OpenPack(T);
                    Check(pack.PackType == T && pack.Cards.Count == 5 && pack.Cards.All(card => pool.Contains(card.Id)), "child: a " + T + " pack of " + T + " cards");
                }
                int owned = p.Collection.TryGetValue(Crafted, out int had) ? had : 0;
                var craft = new LocalCraftingLedger(p).CommitBatch(Crafted, CraftDirection.Craft, 1, owned);
                Check(craft.Ok && p.Collection[Crafted] == owned + 1, "child: crafted " + Crafted + " while " + T + " is opened");
                var draft = p.CreateDraft("Wild " + T + "", "HERO_08", LocalProfile.WildDeckFormat);
                p.SaveDraft(draft.Id, draft.Name, draft.Hero, new[] { Crafted }, draft.SortOrder, format: LocalProfile.WildDeckFormat);
                var pending = p.BeginNativePack(T);
                Check(pending.PackType == T && Packs(p, T) == 0, "child: the third " + T + " pack as a pending reveal");
            }
            using (var p = new LocalProfile(path))
                Check(p.PendingPacks.Single().PackType == T && p.PackCounters.Single(row => row.PackType == T).Counters.PacksOpened == 3,
                    "child: the opened packs survive a reload");
        }
        else if (step == "reopened")
        {
            using var p = new LocalProfile(path);
            Check(p.Collection.TryGetValue(Crafted, out int count) && count > 0 && p.CustomDecks.Any(deck => deck.Cards.Contains(Crafted))
                && LocalCardCatalog.IsWildLegal(Cards.FromId(Crafted)), "ReclosedSetKeepsCards: " + T + " reopened, its cards are owned and Wild-legal again");
        }
        else throw new Exception("Unknown Wild pack child step " + step);
        Console.WriteLine("  Wild pack child " + step + " PASS");
    }

    // Child process (og-gift): OG opened with a booster; two OG packs bought and opened.
    static void OgFirstPackGift(string path)
    {
        typeof(WildFormat).GetMethod("OverrideOpenedForHarness", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, new object[] { new[] { "OG" } });
        FairPackRules.RegisterRuntimeBoosters(new Dictionary<string, int> { ["OG"] = 900003 });
        var pool = FairPackRules.Eligible("OG", FairPackRules.RuleVersion).Select(card => card.Id).ToHashSet(StringComparer.Ordinal);
        using (var p = new LocalProfile(path))
        {
            p.Purchase(LocalShop.WildPackProductId("OG"), 2, 200, "wild-og-gift-packs");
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
        }
        Console.WriteLine("  Wild pack child og-gift PASS");
    }
}
