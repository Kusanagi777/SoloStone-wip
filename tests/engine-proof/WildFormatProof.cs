using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using HsSim;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.RandomPools;
using SabberStoneCore.Tasks.PlayerTasks;

// The Wild format (data/formats/wild-v1.json): the file parses and matches the engine, the legality rule, the Wild pool
// members built from engine cards agree with the catalog, Standard pools did not move, the Wild pool is Standard plus the
// Wild members, and a Wild game saved with a Discover open loads back and plays to the same end.
internal static class WildFormatProof
{
    // StandardPoolText of a Standard game, recorded by this proof on the base commit (before WildFormat existed).
    // Moved by the upstream 0.7.0 merge: upstream's generation ban groups (quests, Fabled, Old Gods, Titans, ...) now filter the
    // match random pools (MatchRandomPools keys them by GenerationBans.Groups). Was 92e2f916437c69caa804827908dbf25058b9b5df3c1fe9b973b80ce5caa50e8e.
    private const string StandardPoolSha256 = "93e0a969a7ae877a7aa776382972247eff3b020b314ad2429a225b124f678037";

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception("wild format: " + message);
    }

    internal static void Run()
    {
        ParsesAndValidates();
        LegalityRule();
        MemberRoundTrip();
        StandardPoolUnchanged();
        WildPool();
        WildSnapshotMidDiscover();
        Console.WriteLine("PASS wild format: ParsesAndValidates, LegalityRule (and the opened child), MemberRoundTrip (typed fields), " +
            "StandardPoolUnchanged, WildPool, WildSnapshotMidDiscover");
    }

    // The first planned pack set, not always Wild, that the data file leaves closed (GVG until W2), and its first card that
    // is no wave card and not in Standard: the opened-set rule is checked on it.
    private static WildFormat.Set ClosedSet() => WildFormat.Sets.First(s => s.Pack == true && !s.Opened && !WildFormat.AlwaysWildSets.ContainsKey(s.SetId));
    private static Card ClosedSample(WildFormat.Set set) => WildFormat.SetCards(set.SetId, ignoreOpened: true)
        .First(c => !AddedCards.Contains(c.Id) && !OfflinePoolPolicy.Load().IsStandard(c));

    // Child process: a closed set treated as opened (OverrideOpenedForHarness), so the opened-set rule is checked in a fresh process.
    internal static void OpenedChild(string[] setNames)
    {
        var set = WildFormat.Sets.Single(s => s.Name == setNames[0]);
        var sample = ClosedSample(set);
        string opened = string.Join(",", WildFormat.Sets.Where(s => s.Opened).Select(s => s.Name).Concat(setNames)
            .Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal));
        Check(!WildFormat.IsWildLegal(sample), "LegalityRule: " + sample.Id + " before the override");
        WildFormat.OverrideOpenedForHarness(setNames);
        Check(WildFormat.IsOpened(set.SetId) && WildFormat.OpenedKey == opened, "LegalityRule: the override opens " + string.Join(",", setNames));
        Check(WildFormat.IsWildLegal(sample), "LegalityRule: " + sample.Id + " is Wild-legal once " + set.Name + " is opened");
        Check(!WildFormat.Lifts(sample), "LegalityRule: " + sample.Id + " is not a wave card");
        Check(Throws(() => WildFormat.OverrideOpenedForHarness(setNames)), "LegalityRule: a second override throws");
        var pool = MatchRandomPool.For(NewGame(GenerationFormat.Wild), PoolDestination.Hand);
        Check(pool.All.Any(c => (int)c.Set == set.SetId), "LegalityRule: the Wild pool holds " + set.Name + " cards once it is opened");
        Console.WriteLine("PASS wild format opened child: " + WildFormat.OpenedKey);
    }

    private static bool Throws(Action action)
    {
        try { action(); return false; }
        catch (InvalidOperationException) { return true; }
    }

    private static Game NewGame(GenerationFormat format = GenerationFormat.Standard, FormatType formatType = FormatType.FT_WILD)
    {
        var config = new GameConfig {
            RandomSeed = 5, StartPlayer = 1, Shuffle = false, SkipMulligan = true, Logging = false, History = true,
            FormatType = formatType, PoolFormat = format, Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.WARRIOR,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_179"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_179"), 30).ToList() };
        var game = new Game(config);
        game.StartGame();
        return game;
    }

    private static readonly CardClass[] Classes = { CardClass.DRUID, CardClass.HUNTER, CardClass.MAGE, CardClass.PALADIN,
        CardClass.PRIEST, CardClass.ROGUE, CardClass.SHAMAN, CardClass.WARLOCK, CardClass.WARRIOR,
        CardClass.DEMONHUNTER, CardClass.DEATHKNIGHT };

    private static void ParsesAndValidates()
    {
        Check(WildFormat.SchemaVersion == 1 && WildFormat.Hash.Length == 64, "ParsesAndValidates: schema 1 and a hash");
        var sets = WildFormat.Sets;
        Check(sets.Count == 38, "ParsesAndValidates: 38 planned sets, got " + sets.Count);
        Check(sets.Select(s => s.Name).Distinct().Count() == sets.Count && sets.Select(s => s.SetId).Distinct().Count() == sets.Count,
            "ParsesAndValidates: unique names and ids");
        var collectibleSets = Cards.All.Where(c => c.Collectible).Select(c => (int)c.Set).ToHashSet();
        foreach (var (id, name) in sets.Select(s => (s.SetId, s.Name)).Concat(WildFormat.AlwaysWildSets.Select(p => (p.Key, p.Value)))
            .Concat(WildFormat.IgnoredSets.Select(p => (p.Key, p.Value))))
        {
            bool named = Enum.IsDefined(typeof(CardSet), id) && Enum.GetNames(typeof(CardSet)).Any(n => n == name && (int)Enum.Parse<CardSet>(n) == id);
            Check(named || collectibleSets.Contains(id), $"ParsesAndValidates: {name} {id} is the engine's (enum or a collectible card of that set)");
        }
        foreach (string id in LocalCardCatalog.QuarantinedIds)
            Check(WildFormat.NeverWild.TryGetValue(id, out string reason) && reason == LocalCardCatalog.QuarantineReasons[id],
                "ParsesAndValidates: neverWild holds quarantined " + id + " with its reason");
        foreach (var set in sets.Where(s => s.Opened && s.Pack == true))
            Check(set.PackPoolSha256 == WildFormat.PackPoolSha256(WildFormat.PackCards(set.Name)), "ParsesAndValidates: pack pool pin of " + set.Name);
        Check(sets.All(s => s.Pack != null || !s.Opened), "ParsesAndValidates: a null pack only on a closed set");
        // Release order and the craft-only rows of the spec (D2), plus LEGACY.
        Check(sets.First().Name == "EXPERT1" && sets.Last().Name == "SPACE", "ParsesAndValidates: release order");
        foreach (string name in new[] { "NAXX", "BRM", "LOE", "KARA", "DEMON_HUNTER_INITIATE", "PATH_OF_ARTHAS", "YEAR_OF_THE_DRAGON", "LEGACY" })
            Check(sets.Single(s => s.Name == name).Pack == false, "ParsesAndValidates: craft only " + name);
        // W1.4 opens W1 sets only (raise the wave with each wave's opening, procedure P5).
        Check(sets.Where(s => s.Opened).All(s => s.Wave <= 1), "ParsesAndValidates: only W1 sets are opened");
        // The closed-schema reader refuses anything else.
        foreach (var (json, why) in new[] {
            ("{\"schemaVersion\":1,\"alwaysWild\":[],\"ignored\":[],\"neverWild\":[],\"sets\":[],\"extra\":1}", "unknown key"),
            ("{\"schemaVersion\":1,\"schemaVersion\":1}", "duplicate key"),
            ("{\"schemaVersion\":\"1\",\"alwaysWild\":[],\"ignored\":[],\"neverWild\":[],\"sets\":[]}", "wrong type"),
            ("{\"schemaVersion\":1,\"alwaysWild\":[],\"ignored\":[],\"neverWild\":[],\"sets\":[{\"name\":\"OG\",\"id\":21,\"wave\":1,\"pack\":null,\"opened\":true,\"exclusions\":[],\"packPoolSha256\":null}]}", "opened with a null pack"),
            ("{\"schemaVersion\":1,\"alwaysWild\":[],\"ignored\":[],\"neverWild\":[],\"sets\":[{\"name\":\"OG\",\"id\":21,\"wave\":1,\"pack\":true,\"opened\":true,\"exclusions\":[],\"packPoolSha256\":null}]}", "opened pack set without its pin"),
            ("{\"schemaVersion\":1,\"alwaysWild\":[],\"ignored\":[],\"neverWild\":[],\"sets\":[{\"name\":\"OG\",\"id\":21,\"wave\":1,\"pack\":true,\"opened\":false,\"exclusions\":[],\"packPoolSha256\":null}]} x", "trailing data") })
            Check(Refused(json), "ParsesAndValidates: refuses " + why);
        Console.WriteLine($"  ParsesAndValidates: {sets.Count} sets, {WildFormat.AlwaysWildSets.Count} always Wild, {WildFormat.IgnoredSets.Count} ignored, " +
            $"{WildFormat.NeverWild.Count} neverWild, file sha256 {WildFormat.Hash}");
    }

    private static bool Refused(string json)
    {
        var parse = typeof(WildFormat).GetMethod("Parse", BindingFlags.NonPublic | BindingFlags.Static);
        try { parse.Invoke(null, new object[] { Encoding.UTF8.GetBytes(json) }); return false; }
        catch (TargetInvocationException e) when (e.InnerException is InvalidDataException) { return true; }
    }

    private static void LegalityRule()
    {
        var policy = OfflinePoolPolicy.Load();
        var standard = OfflinePoolManifest_Standard().First(m => m.Type == "MINION");
        Check(policy.IsStandard(Cards.FromId(standard.CardId)) && WildFormat.IsWildLegal(Cards.FromId(standard.CardId)), "LegalityRule: Standard " + standard.CardId);
        foreach (string id in new[] { "EX1_284", "EX1_028", "CS2_065" })
            Check(WildFormat.IsWildLegal(Cards.FromId(id)), "LegalityRule: " + id + " (HOF, EXPERT1, LEGACY non-wave) is Wild-legal");
        var vanilla = Cards.All.Where(c => (int)c.Set == 1646 && c.Collectible).OrderBy(c => c.AssetId).First();
        var hidden = Cards.All.Where(c => (int)c.Set == 1810 && c.Collectible).OrderBy(c => c.AssetId).First();
        foreach (var card in new[] { ClosedSample(ClosedSet()), Cards.FromId("EX1_154"), vanilla, hidden, Cards.FromId("EX1_614"), Cards.FromId("HERO_01") })
            Check(!WildFormat.IsWildLegal(card), "LegalityRule: " + card.Id + " is not Wild-legal");
        Check(AddedCards.Contains("EX1_154") && !WildFormat.Lifts(Cards.FromId("EX1_154")), "LegalityRule: EX1_154 is a wave card EXPERT1 does not lift yet");
        // Counts for the record: always-Wild wave cards that no planned set can lift, and Standard wave cards.
        var stuck = Cards.All.Where(c => c.Collectible && AddedCards.Contains(c.Id) && WildFormat.AlwaysWildSets.ContainsKey((int)c.Set)
            && !WildFormat.Sets.Any(s => s.SetId == (int)c.Set)).Select(c => c.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        var standardWave = Cards.All.Where(c => c.Collectible && AddedCards.Contains(c.Id) && policy.IsStandard(c)).Count();
        Console.WriteLine($"  LegalityRule: wave cards of an always-Wild set no planned set lifts: {stuck.Length} ({string.Join(",", stuck)}); " +
            $"Standard wave cards (not Wild-legal while their set is not opened): {standardWave}");
        // The first closed pack set opened, in a fresh process (the override is allowed once, before any Wild pool).
        var start = new ProcessStartInfo(Environment.ProcessPath) { RedirectStandardOutput = true, RedirectStandardError = true };
        if (Path.GetFileNameWithoutExtension(Environment.ProcessPath) == "dotnet") start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        start.ArgumentList.Add("--wild-format-opened"); start.ArgumentList.Add(ClosedSet().Name);
        using var child = Process.Start(start);
        var output = child.StandardOutput.ReadToEndAsync(); var error = child.StandardError.ReadToEndAsync();
        if (!child.WaitForExit(300000)) { child.Kill(); throw new Exception("wild format: opened child timed out"); }
        Check(child.ExitCode == 0, "LegalityRule: opened child: " + output.Result + error.Result);
        Console.Write(output.Result);
    }

    private static IReadOnlyList<OfflinePoolPolicy.Member> OfflinePoolManifest_Standard() => NewGame().OfflinePools.Standard;

    private static void MemberRoundTrip()
    {
        var manifest = NewGame().OfflinePools;
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var examples = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        void Miss(string field, string id)
        {
            counts[field] = counts.TryGetValue(field, out int n) ? n + 1 : 1;
            if (!examples.TryGetValue(field, out var list)) examples[field] = list = new List<string>();
            if (list.Count < 6) list.Add(id);
        }
        int compared = 0;
        foreach (var m in manifest.Standard.Concat(manifest.Past))
        {
            var d = OfflinePoolPolicy.Member.FromCard(Cards.FromId(m.CardId), m.Set);
            compared++;
            if (d.Type != m.Type) Miss("Type", m.CardId);
            // The catalog pins the 37.0 numbers; the engine card, and so the derived member, holds the RetailBalance numbers.
            if (d.Cost != RetailBalance.Current(m.CardId, GameTag.COST, m.Cost)) Miss("Cost", m.CardId);
            if (d.Attack != RetailBalance.Current(m.CardId, GameTag.ATK, m.Attack)) Miss("Attack", m.CardId);
            if (d.Health != RetailBalance.Current(m.CardId, GameTag.HEALTH, m.Health)) Miss("Health", m.CardId);
            if (d.Rarity != m.Rarity) Miss("Rarity", m.CardId);
            if (d.SpellSchool != m.SpellSchool) Miss("SpellSchool", m.CardId);
            if (!d.Classes.ToHashSet().SetEquals(m.Classes)) Miss("Classes", m.CardId);
            if (!d.Races.ToHashSet().SetEquals(m.Races)) Miss("Races", m.CardId);
            foreach (var tag in m.Tags)
            {
                // An absent tag reads 0 (Card's indexer and every pool filter), so a catalog tag of value 0 matches its absence.
                d.Tags.TryGetValue(tag.Key, out int value);
                if (value != tag.Value) Miss("Tag" + tag.Key, $"{m.CardId}({tag.Value}/{value})");
            }
            if (d.Scope != "Wild" || d.DbfId != m.DbfId || d.Set != m.Set) Miss("Identity", m.CardId);
        }
        foreach (string field in new[] { "Type", "Cost", "Attack", "Health", "Rarity", "SpellSchool", "Classes", "Races", "Identity" })
            Console.WriteLine($"  MemberRoundTrip {field}: {(counts.TryGetValue(field, out int n) ? n : 0)} mismatches");
        foreach (var pair in counts.Where(p => p.Key.StartsWith("Tag")))
            Console.WriteLine($"  MemberRoundTrip {pair.Key}: {pair.Value} mismatches");
        foreach (var pair in examples) Console.WriteLine($"    {pair.Key} e.g. {string.Join(",", pair.Value)}");
        int tagMisses = counts.Where(p => p.Key.StartsWith("Tag")).Sum(p => p.Value);
        Console.WriteLine($"  MemberRoundTrip: {compared} Standard and Past members compared; {tagMisses} tag values differ (catalog/engine), Open X9");
        // The typed fields every pool filter reads must agree. Tag disagreements are printed above for the owner (Open X9: which
        // source wins for Wild-only members); the Wild members keep the engine's values until that is answered.
        Check(!counts.Keys.Any(k => !k.StartsWith("Tag")), "MemberRoundTrip: derived members differ from the catalog on " +
            string.Join(", ", counts.Where(p => !p.Key.StartsWith("Tag")).Select(p => p.Key + "=" + p.Value)));
    }

    private static IEnumerable<OfflinePoolFilter> Filters(PoolScope scope)
    {
        foreach (var mode in new[] { PoolClassMode.Any, PoolClassMode.ControllerAndNeutral, PoolClassMode.OtherClass })
        {
            yield return new OfflinePoolFilter(scope, mode);
            yield return new OfflinePoolFilter(scope, mode, type: CardType.MINION);
            yield return new OfflinePoolFilter(scope, mode, type: CardType.SPELL);
            yield return new OfflinePoolFilter(scope, mode, rarity: Rarity.LEGENDARY);
        }
    }

    // The Standard pools as text: every destination's MatchRandomPool.All, and OfflineCardPools.Candidates for every scope,
    // class mode, class and a few filters through both the manifest overload and a Standard game.
    private static string StandardPoolText(Game game)
    {
        var text = new StringBuilder();
        foreach (PoolDestination dest in Enum.GetValues(typeof(PoolDestination)))
            text.Append("pool ").Append(dest).Append(' ').AppendLine(string.Join(",", MatchRandomPool.For(game, dest).All.Select(c => c.Id)));
        foreach (PoolScope scope in Enum.GetValues(typeof(PoolScope)))
        foreach (var filter in Filters(scope))
        foreach (var cls in Classes)
        foreach (var dest in new[] { PoolDestination.Hand, PoolDestination.Summon })
        {
            var byManifest = OfflineCardPools.Candidates(game.OfflinePools, cls, filter, 0, dest);
            var byGame = OfflineCardPools.Candidates(game, cls, filter, 0, dest);
            text.Append("cand ").Append(scope).Append(' ').Append(filter.ClassMode).Append(' ').Append(filter.Type?.ToString() ?? "-")
                .Append(' ').Append(filter.Rarity?.ToString() ?? "-").Append(' ').Append(cls).Append(' ').Append(dest).Append(' ')
                .Append(string.Join(",", byManifest.Select(c => c.Id))).Append(" | ").AppendLine(string.Join(",", byGame.Select(c => c.Id)));
        }
        return text.ToString();
    }

    private static string Sha256(string text)
    {
        using var sha = SHA256.Create();
        return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(text)).Select(b => b.ToString("x2")));
    }

    private static void StandardPoolUnchanged()
    {
        string hash = Sha256(StandardPoolText(NewGame()));
        Console.WriteLine("  StandardPoolUnchanged: standard pool text sha256 " + hash);
        Check(hash == StandardPoolSha256, "StandardPoolUnchanged: the Standard pools moved (" + hash + ")");
        // A Wild game built first must not change the Standard answers.
        MatchRandomPool.For(NewGame(GenerationFormat.Wild), PoolDestination.Hand);
        Check(Sha256(StandardPoolText(NewGame())) == StandardPoolSha256, "StandardPoolUnchanged: after a Wild pool was built");
    }

    private static void WildPool()
    {
        var standardGame = NewGame();
        var wildGame = NewGame(GenerationFormat.Wild);
        var manifest = wildGame.OfflinePools;
        var members = WildFormat.WildMembers(manifest);
        Check(ReferenceEquals(members, WildFormat.WildMembers(manifest)), "WildPool: members cached per manifest");
        var standardIds = manifest.Standard.Select(m => m.CardId).ToHashSet();
        Check(members.All(m => !standardIds.Contains(m.CardId) && m.Scope == "Wild"), "WildPool: members are outside Standard");
        Check(members.Select(m => m.DbfId).SequenceEqual(members.Select(m => m.DbfId).OrderBy(d => d)), "WildPool: members ordered by dbfId");
        foreach (var m in members)
        {
            var card = Cards.FromId(m.CardId);
            Check(WildFormat.IsWildLegal(card), "WildPool: member " + m.CardId + " is Wild-legal");
            Check(!AddedCards.Contains(m.CardId), "WildPool: no wave card " + m.CardId);
            Check(WildFormat.AlwaysWildSets.ContainsKey((int)card.Set) || WildFormat.IsOpened((int)card.Set), "WildPool: no card of an unopened set " + m.CardId);
        }
        foreach (PoolDestination dest in Enum.GetValues(typeof(PoolDestination)))
        {
            var standard = MatchRandomPool.For(standardGame, dest);
            var wild = MatchRandomPool.For(wildGame, dest);
            Check(!wild.Legacy && wild.Format == GenerationFormat.Wild, dest + ": Wild pool keyed");
            var ids = wild.All.Select(c => c.Id).ToArray();
            Check(ids.Distinct().Count() == ids.Length, dest + ": no id twice in the Wild pool");
            Check(ids.Take(standard.All.Count).SequenceEqual(standard.All.Select(c => c.Id)), dest + ": the Wild pool starts with the Standard pool");
            var memberIds = members.Select(m => m.CardId).ToHashSet();
            Check(ids.Skip(standard.All.Count).All(memberIds.Contains), dest + ": the rest are Wild members");
            Check(ids.Length > standard.All.Count, dest + ": the Wild pool is larger at W0 (Basic, Classic, Hall of Fame, Legacy)");
            // The pool's own filters drop the same kinds of member as in Standard.
            Check(wild.All.All(c => c.Type != CardType.HERO && (int)c.Type != 39 && c[(GameTag)4754] == 0 && c.Implemented), dest + ": pool filters hold");
            if (dest == PoolDestination.Hand)
                Console.WriteLine($"  WildPool: {members.Count} Wild members, Hand pool Standard {standard.All.Count} -> Wild {ids.Length}");
        }
        // OfflineCardPools: Standard scope in a Wild game is Standard + Wild members; Past is unchanged; Wild is all three.
        // (Candidates applies its own filters, such as no Old God in an ordinary pool, to every member alike.)
        var memberIds2 = members.Select(m => m.CardId).ToHashSet();
        string[] Ids(Game g, PoolScope scope) => OfflineCardPools.Candidates(g, CardClass.MAGE, new OfflinePoolFilter(scope, PoolClassMode.Any), 0, PoolDestination.Hand).Select(c => c.Id).ToArray();
        bool ByDbf(string[] ids) => ids.Select(id => Cards.FromId(id).AssetId).SequenceEqual(ids.Select(id => Cards.FromId(id).AssetId).OrderBy(d => d))
            && ids.Distinct().Count() == ids.Length;
        var wildStandard = Ids(wildGame, PoolScope.Standard);
        var standardStandard = Ids(standardGame, PoolScope.Standard);
        Check(standardStandard.SequenceEqual(OfflineCardPools.Candidates(manifest, CardClass.MAGE, new OfflinePoolFilter(PoolScope.Standard, PoolClassMode.Any), 0, PoolDestination.Hand).Select(c => c.Id)),
            "WildPool: a Standard game's Standard scope is the manifest overload's");
        Check(ByDbf(wildStandard) && !standardStandard.Except(wildStandard).Any() && wildStandard.Except(standardStandard).All(memberIds2.Contains)
            && wildStandard.Length > standardStandard.Length, "WildPool: Standard scope in a Wild game = Standard + Wild members, by dbfId");
        Check(Ids(wildGame, PoolScope.Past).SequenceEqual(Ids(standardGame, PoolScope.Past)), "WildPool: Past scope unchanged");
        var wildAll = Ids(wildGame, PoolScope.Wild);
        var standardAll = Ids(standardGame, PoolScope.Wild);
        Check(ByDbf(wildAll) && !standardAll.Except(wildAll).Any() && wildAll.Except(standardAll).All(memberIds2.Contains)
            && wildAll.Length > standardAll.Length, "WildPool: Wild scope = Standard + Past + Wild members, deduped by dbfId");
        Console.WriteLine($"  WildPool: Standard scope in a Wild game {wildStandard.Length}, Wild scope {wildAll.Length}");
    }

    // A Wild game with Discover cards, saved while a Discover is open and loaded back: the same options, the Wild pool, and
    // both copies played on with the same answers end the same.
    private static void WildSnapshotMidDiscover()
    {
        var config = new GameConfig {
            RandomSeed = 11, StartPlayer = 1, Shuffle = true, SkipMulligan = true, Logging = false, History = true,
            FormatType = FormatType.FT_WILD, PoolFormat = GenerationFormat.Wild,
            Player1HeroClass = CardClass.WARRIOR, Player2HeroClass = CardClass.MAGE,
            // I Know a Guy (Discover a Taunt minion) and Runed Orb (Discover a spell): both draw from the match's pool.
            Player1Deck = Enumerable.Repeat(Cards.FromId("CORE_WON_350"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CORE_BAR_541"), 30).ToList() };
        var game = new Game(config);
        game.StartGame();
        var standardIds = game.OfflinePools.Standard.Select(m => m.CardId).ToHashSet();
        int step = 0, wildOffers = 0;
        while (!Pending(game))
        {
            Check(game.State != State.COMPLETE && step < 200, "WildSnapshotMidDiscover: a Discover opens");
            Act(game, step++);
        }
        var chooser = Pending(game.Player1) ? game.Player1 : game.Player2;
        var options = chooser.Choice.Choices.Select(id => game.IdEntityDic[id].Card.Id).ToArray();
        var loaded = Game.LoadSnapshot(game.SaveSnapshot());
        var loadedChooser = loaded.Player1.Id == chooser.Id ? loaded.Player1 : loaded.Player2;
        Check(loadedChooser.Choice != null && loadedChooser.Choice.Choices.Select(id => loaded.IdEntityDic[id].Card.Id).SequenceEqual(options),
            "WildSnapshotMidDiscover: the loaded game offers the same options " + string.Join(",", options));
        Check(loaded.PoolFormat == GenerationFormat.Wild && MatchRandomPool.For(loaded).Format == GenerationFormat.Wild, "WildSnapshotMidDiscover: the loaded pool is Wild");
        int discovers = 0;
        for (int i = step; game.State != State.COMPLETE; i++)
        {
            Check(i < 20000 && loaded.State != State.COMPLETE, "WildSnapshotMidDiscover: both games end together");
            if (Pending(game))
            {
                discovers++;
                var c = Pending(game.Player1) ? game.Player1 : game.Player2;
                wildOffers += c.Choice.Choices.Count(id => !standardIds.Contains(game.IdEntityDic[id].Card.Id));
            }
            Act(game, i);
            Act(loaded, i);
        }
        Check(loaded.State == State.COMPLETE, "WildSnapshotMidDiscover: the loaded game ends too");
        string a = Canonical.Sha(Canonical.State(game)), b = Canonical.Sha(Canonical.State(loaded));
        Check(a == b, "WildSnapshotMidDiscover: same canonical end state");
        Console.WriteLine($"  WildSnapshotMidDiscover: options {string.Join(",", options)}; {discovers} more Discovers, {wildOffers} Wild-only offers; end {a.Substring(0, 16)}");
        Check(wildOffers > 0, "WildSnapshotMidDiscover: Discover in a Wild game offers Wild-only cards");
    }

    private static bool Pending(Game game) => Pending(game.Player1) || Pending(game.Player2);
    private static bool Pending(Controller c) => c.Choice != null && c.Choice.ChoiceType == ChoiceType.GENERAL;

    // The same deterministic answer in both games: prefer anything but ending the turn, varied by step.
    private static void Act(Game game, int step)
    {
        var legal = Simulation.Legal(game);
        Check(legal.Count > 0, "WildSnapshotMidDiscover: a legal action at step " + step);
        var useful = legal.Where(t => t.PlayerTaskType != PlayerTaskType.END_TURN).ToList();
        var pick = useful.Count > 0 && step % 5 != 4 ? useful[(step * 7) % useful.Count] : legal[(step * 7) % legal.Count];
        Check(Simulation.Process(game, pick), "WildSnapshotMidDiscover: action accepted at step " + step);
    }
}
