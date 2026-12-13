using System.Reflection;
using System.Text;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.RandomPools;

// Wild format Task W0.4: Wild pack types, their pools (WildFormat.PackCards) and the fair-pack rules over them.
static class WildPackChecks
{
    static readonly string[] W1Packs = { "OG", "GANGS", "UNGORO", "ICECROWN", "LOOTAPALOOZA", "GILNEAS" };
    static readonly string[] GilneasHallOfFame = { "GIL_130", "GIL_530", "GIL_692", "GIL_826", "GIL_837", "GIL_838" };
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return true; } catch (TargetInvocationException e) when (e.InnerException is T) { return true; }
        return false;
    }

    internal static void Run()
    {
        WildTypesAtW0();
        WildPools();
        WildIncludes();
        // WildStatistics: in a child process, the W1 pack sets opened (WildFormat.OverrideOpenedForHarness) before anything
        // reads the Wild format.
        var start = new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
        if (Path.GetFileNameWithoutExtension(Environment.ProcessPath) == "dotnet") start.ArgumentList.Add(Assembly.GetEntryAssembly()!.Location);
        start.ArgumentList.Add("--wild-opened");
        using var child = System.Diagnostics.Process.Start(start)!;
        var output = child.StandardOutput.ReadToEndAsync(); var error = child.StandardError.ReadToEndAsync();
        if (!child.WaitForExit(1200000)) { child.Kill(); throw new Exception("WildStatistics: child timed out"); }
        Console.Write(output.Result);
        Check(child.ExitCode == 0, "WildStatistics: child failed: " + output.Result + error.Result);
        Console.WriteLine("PASS Wild pack checks");
    }

    // Every pack set is a known, planned type; the Wild types are the opened pack sets of the data file; none is openable
    // before its booster is registered.
    static void WildTypesAtW0()
    {
        var planned = WildFormat.Sets.Where(set => set.Pack == true).Select(set => set.Name).ToArray();
        var opened = WildFormat.Sets.Where(set => set.Pack == true && set.Opened).Select(set => set.Name).ToArray();
        Check(FairPackRules.PlannedWildPackTypes.SequenceEqual(planned) && planned.Length > 0, "PlannedWildPackTypes: every pack set, in release order");
        Check(FairPackRules.WildPackTypes.SequenceEqual(opened), "WildPackTypes: the opened pack sets, in release order");
        Check(FairPackRules.AllPackTypes.SequenceEqual(new[] { FairPackRules.Legacy }.Concat(FairPackRules.PackTypes).Concat(opened)),
            "AllPackTypes: Legacy, Standard's and the opened Wild types");
        Check(!planned.Contains("LEGACY") && !planned.Contains("NAXX") && !planned.Contains("WONDERS"), "Craft-only and undecided sets are no pack type");
        foreach (string type in planned)
        {
            Check(FairPackRules.IsKnown(type) && FairPackRules.IsWildType(type) && !FairPackRules.IsOpenable(type), "Planned type known, not openable: " + type);
            Check(!FairPackRules.TryNativeBoosterId(type, out int none) && none == 0, "No booster before registration: " + type);
            Check(Throws<InvalidOperationException>(() => FairPackRules.NativeBoosterId(type)), "NativeBoosterId throws without a booster: " + type);
        }
        foreach (string type in FairPackRules.AllPackTypes.Except(opened))
            Check(FairPackRules.IsOpenable(type) && FairPackRules.TryNativeBoosterId(type, out int id) && id == FairPackRules.NativeBoosterId(type),
                "Standard and Legacy types stay openable with their pinned boosters: " + type);
        Check(!FairPackRules.IsWildType(null) && !FairPackRules.IsWildType("og") && !FairPackRules.IsOpenable(null) && !FairPackRules.TryNativeBoosterId("unknown", out _),
            "Exact Wild type identity");
        Check(Throws<ArgumentException>(() => FairPackRules.RegisterRuntimeBoosters(new Dictionary<string, int> { ["STANDARD"] = 5000 })),
            "RegisterRuntimeBoosters refuses a type that is not a planned Wild type");
        Check(Throws<ArgumentException>(() => FairPackRules.RegisterRuntimeBoosters(new Dictionary<string, int> { ["OG"] = FairPackRules.NativeBoosterId("STANDARD") })),
            "RegisterRuntimeBoosters refuses a Standard type's booster");
        Check(Throws<ArgumentException>(() => FairPackRules.RegisterRuntimeBoosters(new Dictionary<string, int> { ["OG"] = 5000, ["GANGS"] = 5000 })),
            "RegisterRuntimeBoosters refuses two types on one booster");
        Check(Throws<ArgumentOutOfRangeException>(() => FairPackRules.Eligible("OG", 3)), "Wild pools have the same rule versions");
        Console.WriteLine($"  WildTypes: {planned.Length} planned pack types, {opened.Length} opened");
    }

    // WildPools: each planned pack set's pool builds and holds only what the spec allows.
    static void WildPools()
    {
        var neverWild = WildFormat.NeverWild;
        var setIds = WildFormat.Sets.ToDictionary(set => set.SetId, set => set.Name);
        var failures = new List<string>();
        foreach (var set in WildFormat.Sets.Where(set => set.Pack == true))
        {
            var cards = WildFormat.PackCards(set.Name);
            var excluded = set.Exclusions.Select(e => e.CardId).ToHashSet(StringComparer.Ordinal);
            var included = set.Includes.Select(e => e.CardId).ToHashSet(StringComparer.Ordinal);
            Check(cards.All(c => (int)c.Set == set.SetId || included.Contains(c.Id)), "WildPools: a card outside the set in " + set.Name);
            Check(cards.All(c => c.Rarity != Rarity.FREE && c.Collectible && c.Implemented), "WildPools: a FREE or uncollectible card in " + set.Name);
            Check(!cards.Any(c => excluded.Contains(c.Id) || neverWild.ContainsKey(c.Id)), "WildPools: an excluded or neverWild card in " + set.Name);
            // A wave card enters only through its own set, which the pack counts as opened (it lifts its wave cards).
            Check(cards.Where(c => AddedCards.Contains(c.Id)).All(c => (int)c.Set == set.SetId), "WildPools: an unlifted wave card in " + set.Name);
            Check(cards.Select(c => c.Id).SequenceEqual(cards.Select(c => c.Id).OrderBy(id => id, StringComparer.Ordinal)), "WildPools: ordinal order " + set.Name);
            var counts = new[] { Rarity.COMMON, Rarity.RARE, Rarity.EPIC, Rarity.LEGENDARY }.Select(r => cards.Count(c => c.Rarity == r)).ToArray();
            string hash = WildFormat.PackPoolSha256(cards);
            try
            {
                var pool = new FairPackRules.Pool(cards);
                Check(counts.Take(3).All(n => n >= 3) && counts[3] >= 5, "WildPools: rarity minimums " + set.Name);
                Check(pool.Cards.Select(c => c.Id).SequenceEqual(FairPackRules.Eligible(set.Name, FairPackRules.RuleVersion).Select(c => c.Id)),
                    "WildPools: Eligible is the PackCards pool " + set.Name);
                Console.WriteLine($"  WildPools: {set.Name} C/R/E/L {string.Join("/", counts)} PackPoolSha256 {hash}");
            }
            catch (InvalidOperationException error)
            {
                failures.Add(set.Name);
                Console.WriteLine($"  WildPools: {set.Name} C/R/E/L {string.Join("/", counts)} does not build: {error.Message}");
            }
        }
        // Every W1 pack set must build now; a later wave's set that does not is reported and blocks only that set's opening.
        Check(!failures.Intersect(W1Packs).Any(), "WildPools: a W1 pack set does not build: " + string.Join(",", failures.Intersect(W1Packs)));
        Console.WriteLine($"  WildPools: {failures.Count} later-wave pack sets do not build yet: {string.Join(",", failures)}");
    }

    // WildIncludes: a pack can hold listed cards of an always-Wild set (GILNEAS' six Hall of Fame cards), data-driven.
    static void WildIncludes()
    {
        var gilneas = WildFormat.Sets.Single(set => set.Name == "GILNEAS");
        var packCards = typeof(WildFormat).GetMethod("PackCards", BindingFlags.Static | BindingFlags.NonPublic, new[] { typeof(WildFormat.Set) })!;
        WildFormat.Set With(WildFormat.Set set, params string[] ids)
        {
            var inclusionCtor = typeof(WildFormat.Inclusion).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single();
            var includes = Array.CreateInstance(typeof(WildFormat.Inclusion), ids.Length);
            for (int i = 0; i < ids.Length; i++) includes.SetValue(inclusionCtor.Invoke(new object[] { ids[i], "test", "test" }), i);
            var setCtor = typeof(WildFormat.Set).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single();
            return (WildFormat.Set)setCtor.Invoke(new object[] { set.Name, set.SetId, set.Wave, set.Pack, set.Opened, set.PackPoolSha256,
                set.Exclusions.ToArray(), includes });
        }
        IReadOnlyList<Card> Pool(WildFormat.Set set) => (IReadOnlyList<Card>)packCards.Invoke(null, new object[] { set })!;

        var plain = Pool(With(gilneas));
        Check(GilneasHallOfFame.All(id => (int)Cards.FromId(id).Set == 4 && !plain.Any(c => c.Id == id)), "WildIncludes: the six are HOF cards, in no pool without an include");
        var with = Pool(With(gilneas, GilneasHallOfFame));
        Check(with.Select(c => c.Id).SequenceEqual(plain.Select(c => c.Id).Concat(GilneasHallOfFame).OrderBy(id => id, StringComparer.Ordinal)),
            "WildIncludes: the six join the pool, ordinal order");
        // Owner ruling W1-2 (2026-12-07): the data file includes the six in GILNEAS' pack, each row with its source.
        Check(gilneas.Includes.Select(e => e.CardId).OrderBy(id => id, StringComparer.Ordinal).SequenceEqual(GilneasHallOfFame)
            && gilneas.Includes.All(e => e.Source.Contains("hearthstone.wiki.gg")), "WildIncludes: GILNEAS lists the six, sourced");
        Check(WildFormat.PackCards("GILNEAS").Select(c => c.Id).SequenceEqual(with.Select(c => c.Id)), "WildIncludes: GILNEAS' pack pool holds the six");
        _ = new FairPackRules.Pool(with);
        Check(WildFormat.PackPoolSha256(with) != WildFormat.PackPoolSha256(plain), "WildIncludes: the pin covers the includes");
        foreach (string bad in new[] { "GIL_820", "NO_SUCH_CARD", "OG_134", "PRO_001", "EX1_614", "CS2_101" })
            Check(Throws<InvalidDataException>(() => Pool(With(gilneas, bad))), "WildIncludes: refuses " + bad);

        // The reader: "include" is optional, needs a pack set, and refuses duplicates, excluded ids and unknown keys.
        var parse = typeof(WildFormat).GetMethod("Parse", BindingFlags.Static | BindingFlags.NonPublic)!;
        string file;
        using (var stream = typeof(WildFormat).Assembly.GetManifestResourceStream("SabberStoneCore.Resources.WildFormatV1.json")!)
        using (var reader = new StreamReader(stream)) file = reader.ReadToEnd();
        string Row(string name) => file.Split('\n').Single(line => line.StartsWith("{\"name\":\"" + name + "\","));
        // The row without the include it already has (GILNEAS), then with the one under test.
        string Bare(string row) => System.Text.RegularExpressions.Regex.Replace(row, ",\"include\":\\[[^\\]]*\\]", "");
        object Parsed(string name, string include) => parse.Invoke(null, new object[] {
            Encoding.UTF8.GetBytes(file.Replace(Row(name), Bare(Row(name)).Replace(",\"packPoolSha256\"", ",\"include\":" + include + ",\"packPoolSha256\""))) })!;
        string Include(params string[] ids) => "[" + string.Join(",", ids.Select(id => "{\"cardId\":\"" + id + "\",\"reason\":\"r\",\"source\":\"s\"}")) + "]";
        var document = Parsed("GILNEAS", Include(GilneasHallOfFame));
        var sets = (IReadOnlyList<WildFormat.Set>)document.GetType().GetField("Sets", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(document)!;
        Check(sets.Single(set => set.Name == "GILNEAS").Includes.Select(i => i.CardId).SequenceEqual(GilneasHallOfFame)
            && sets.Where(set => set.Name != "GILNEAS").All(set => set.Includes.Count == 0), "WildIncludes: the reader reads include rows");
        Check(Throws<InvalidDataException>(() => Parsed("NAXX", Include("GIL_692"))), "WildIncludes: include on a craft-only set refused");
        Check(Throws<InvalidDataException>(() => Parsed("GILNEAS", Include("GIL_692", "GIL_692"))), "WildIncludes: duplicate include refused");
        Check(Throws<InvalidDataException>(() => Parsed("GILNEAS", "[{\"cardId\":\"GIL_692\",\"reason\":\"r\"}]")), "WildIncludes: include without source refused");
        Check(Throws<InvalidDataException>(() => Parsed("GILNEAS", "[{\"cardId\":\"GIL_692\",\"reason\":\"r\",\"source\":\"s\",\"x\":1}]")), "WildIncludes: unknown include key refused");
        Check(Throws<InvalidDataException>(() => Parsed("GILNEAS", "{}")), "WildIncludes: include must be an array");
        Console.WriteLine($"  WildIncludes: GILNEAS with its six Hall of Fame cards {WildFormat.PackPoolSha256(with)}");
    }

    // Child process: the six W1 pack sets opened; 10,000 seeded packs each through Generate.
    internal static void WildStatisticsChild()
    {
        typeof(WildFormat).GetMethod("OverrideOpenedForHarness", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, new object[] { W1Packs });
        Check(FairPackRules.WildPackTypes.SequenceEqual(W1Packs), "WildStatistics: the W1 pack sets are the Wild pack types, in release order");
        Check(FairPackRules.AllPackTypes.SequenceEqual(new[] { FairPackRules.Legacy }.Concat(FairPackRules.PackTypes).Concat(W1Packs)), "WildStatistics: AllPackTypes");
        Check(W1Packs.All(type => !FairPackRules.IsOpenable(type)), "WildStatistics: opened but no booster yet, so not openable");
        FairPackRules.RegisterRuntimeBoosters(new Dictionary<string, int> { ["OG"] = 900001, ["GILNEAS"] = 900002 });
        Check(FairPackRules.IsOpenable("OG") && FairPackRules.NativeBoosterId("GILNEAS") == 900002 && !FairPackRules.IsOpenable("GANGS"),
            "WildStatistics: a registered booster makes an opened type openable");
        Check(Throws<InvalidOperationException>(() => FairPackRules.RegisterRuntimeBoosters(new Dictionary<string, int>())), "WildStatistics: boosters register once");
        foreach (string type in W1Packs)
        {
            var before = new FairPackCounters { PacksOpened = 99, PacksSinceLegendary = 39, PacksSinceEpic = 9, FirstLegendaryReceived = true };
            for (ulong seed = 0; seed < 200; seed++)
            {
                var forced = FairPackRules.Generate(type, FairPackRules.RuleVersion, seed, 99, before, _ => 0);
                Check(forced.CardIds.Any(id => Cards.FromId(id).Rarity == Rarity.LEGENDARY) && forced.CardIds.Any(id => Cards.FromId(id).Rarity == Rarity.EPIC),
                    "WildStatistics: Legendary pity at 40 and Epic pity at 10 " + type);
                var first = new FairPackCounters();
                for (int i = 0; i < 10; i++) first = FairPackRules.Generate(type, FairPackRules.RuleVersion, seed, i, first, _ => 0).After;
                Check(first.FirstLegendaryReceived, "WildStatistics: a Legendary within the first 10 " + type);
            }
            Program.Statistics(type, 10000);
        }
        Console.WriteLine("  WildStatistics: 10,000 packs each for " + string.Join(",", W1Packs));
    }
}
