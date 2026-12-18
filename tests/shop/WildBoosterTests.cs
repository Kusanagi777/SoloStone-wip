// Task W0.5: runtime booster resolution (Review Focus 3) and a shop that skips a pack it cannot show.
static class WildBoosterTests
{
    internal static void Run(Action<bool, string> check)
    {
        ResolveEdgeRows(check);
        NativeBundleHarness.RunSkipsBrokenPack(check);
    }

    private static BoosterRow Row(int id, int? set, string art = "store") => new BoosterRow { Id = id, CardSetId = set, StorePrefab = art };

    private static void Expect(Action<bool, string> check, string name, IEnumerable<BoosterRow> rows, (string, int)[] planned, int[] reserved,
        params (string Set, int? Booster, string Status)[] expected)
    {
        var actual = BoosterResolution.Resolve(rows, planned, new HashSet<int>(reserved));
        check(actual.SequenceEqual(expected), "ResolveEdgeRows " + name + ": " + string.Join("; ", actual.Select(BoosterResolution.LogLine)));
    }

    private static void ResolveEdgeRows(Action<bool, string> check)
    {
        var one = new[] { ("OG", 21) };
        var none = Array.Empty<int>();
        Expect(check, "matching row with art", new[] { Row(500, 21) }, one, none, ("OG", 500, "found"));
        Expect(check, "row without art", new[] { Row(500, 21, "") }, one, none, ("OG", 500, "no store art"));
        Expect(check, "row with null art", new[] { Row(500, 21, null) }, one, none, ("OG", 500, "no store art"));
        Expect(check, "no row", new[] { Row(501, 99) }, one, none, ("OG", null, "no booster"));
        Expect(check, "empty table", Array.Empty<BoosterRow>(), one, none, ("OG", null, "no booster"));
        Expect(check, "rows with no set id", new[] { Row(500, null), Row(501, null) }, new[] { ("OG", 21), ("GANGS", 25) }, none,
            ("OG", null, "no set link"), ("GANGS", null, "no set link"));
        Expect(check, "reserved id", new[] { Row(1, 21) }, one, new[] { 1, 1100 }, ("OG", 1, "duplicate booster"));
        Expect(check, "Standard id", new[] { Row(1100, 21) }, one, new[] { 1, 1100 }, ("OG", 1100, "duplicate booster"));
        Expect(check, "two planned sets on one row", new[] { Row(500, 21) }, new[] { ("OG", 21), ("GANGS", 21) }, none,
            ("OG", 500, "shared booster"), ("GANGS", 500, "shared booster"));
        Expect(check, "two rows with one id", new[] { Row(500, 21), Row(500, 25) }, new[] { ("OG", 21), ("GANGS", 25) }, none,
            ("OG", 500, "shared booster"), ("GANGS", 500, "shared booster"));
        // Provisional choice (report): a set named by several rows takes the lowest unreserved id, preferring store art.
        Expect(check, "reserved row passed over", new[] { Row(1, 21), Row(600, 21) }, one, new[] { 1 }, ("OG", 600, "found"));
        Expect(check, "row with art preferred", new[] { Row(500, 21, ""), Row(600, 21) }, one, none, ("OG", 600, "found"));
        Expect(check, "lowest id first", new[] { Row(700, 21), Row(600, 21) }, one, none, ("OG", 600, "found"));
        Expect(check, "planned order, one entry each",
            new[] { Row(900, 30), Row(800, 25), Row(1, 21), Row(700, 31, "") },
            new[] { ("ICECROWN", 31), ("OG", 21), ("UNGORO", 27), ("GANGS", 25), ("LOOTAPALOOZA", 30) }, new[] { 1 },
            ("ICECROWN", 700, "no store art"), ("OG", 1, "duplicate booster"), ("UNGORO", null, "no booster"),
            ("GANGS", 800, "found"), ("LOOTAPALOOZA", 900, "found"));

        var resolved = BoosterResolution.Resolve(new[] { Row(800, 25), Row(500, 21, "") }, new[] { ("OG", 21), ("GANGS", 25), ("UNGORO", 27) }, new HashSet<int>());
        var map = BoosterResolution.FoundMap(resolved);
        check(map.Count == 1 && map["GANGS"] == 800, "only found boosters are registered");
        check(resolved.Select(BoosterResolution.LogLine).SequenceEqual(new[] {
            "WILD_PACK OG booster=500 no store art", "WILD_PACK GANGS booster=800 found", "WILD_PACK UNGORO booster=- no booster" }),
            "one WILD_PACK log line per planned set");

        // The real planned list against a fake client that has one booster with art per planned set: every set is found,
        // and the reserved ids are Legacy's and every Standard type's.
        var sets = SabberStoneCore.Model.RandomPools.WildFormat.Sets;
        var planned = FairPackRules.PlannedWildPackTypes.Select(name => (name, sets.Single(set => set.Name == name).SetId)).ToArray();
        var reserved = new HashSet<int>(new[] { FairPackRules.Legacy }.Concat(FairPackRules.PackTypes).Select(FairPackRules.NativeBoosterId));
        // Upstream 0.7.0's pack types (Classic, WILD) may share a booster id with Legacy, so the count is not checked.
        check(reserved.Contains(1) && FairPackRules.PackTypes.All(t => reserved.Contains(FairPackRules.NativeBoosterId(t))), "reserved = Legacy (1) and every Standard type's booster");
        var real = BoosterResolution.Resolve(planned.Select((set, i) => Row(90000 + i, set.Item2)), planned, reserved);
        check(real.Select(entry => entry.Set).SequenceEqual(FairPackRules.PlannedWildPackTypes) && real.All(entry => entry.Status == "found")
            && BoosterResolution.FoundMap(real).Count == planned.Length, "every planned Wild pack set resolves from a complete client");
    }
}

partial class NativeBundleHarness
{
    // ShopSkipsBrokenPack: a pack whose booster has no store art (or no record) is excluded with its reason; the rest stay offered.
    // An opened Wild set's pack is offered only once the client's booster table resolved its booster. No client runs in this
    // suite, so every seed leaves out each opened Wild pack with this line; checks of other exclusions skip it.
    internal static bool UnresolvedWildPack(string line) => FairPackRules.WildPackTypes.Any(type => !FairPackRules.TryNativeBoosterId(type, out _)
        && line.StartsWith("WILD_PACK " + type + " not shown: " + LocalShop.WildPackProductId(type) + ": ", StringComparison.Ordinal));

    internal static void RunSkipsBrokenPack(Action<bool, string> check)
    {
        try
        {
            var baseline = new List<string>();
            NativeShopPurchase.Seed(NativeEntryValid, line => { if (!UnresolvedWildPack(line)) baseline.Add(line); });
            check(baseline.Count == 0, "every product passes native admission with complete doubles: " + string.Join("; ", baseline));
            var all = NativeShopPurchase.Products.Select(p => p.Id).ToArray();
            var packs = NativeShopPurchase.Products.Where(p => p.Kind == "Pack").ToArray();
            check(packs.Length == FairPackRules.PackTypes.Count, "the Standard pack products are offered");
            foreach (var pack in packs)
                foreach (var missingRecord in new[] { false, true })
                {
                    int booster = FairPackRules.NativeBoosterId(pack.PackType);
                    (missingRecord ? GameDbf.Booster.Missing : GameDbf.Booster.NoStoreArt).Add(booster);
                    var excluded = new List<string>();
                    NativeShopPurchase.Seed(NativeEntryValid, line => { if (!UnresolvedWildPack(line)) excluded.Add(line); });
                    GameDbf.Booster.Missing.Clear(); GameDbf.Booster.NoStoreArt.Clear();
                    string what = pack.Id + (missingRecord ? " without booster record" : " without store art");
                    check(excluded.SequenceEqual(new[] { "WILD_PACK " + pack.PackType + " not shown: " + pack.Id + ": booster " + booster + " store asset reference missing" }),
                        "ShopSkipsBrokenPack " + what + " excluded with its reason: " + string.Join("; ", excluded));
                    check(NativeShopPurchase.Products.Select(p => p.Id).SequenceEqual(all.Where(id => id != pack.Id)),
                        "ShopSkipsBrokenPack " + what + ": every other product still offered");
                }
        }
        finally
        {
            GameDbf.Booster.Missing.Clear(); GameDbf.Booster.NoStoreArt.Clear();
            NativeShopPurchase.Seed(null, null);
        }
    }
}
