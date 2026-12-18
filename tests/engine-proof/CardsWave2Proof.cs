using System.Collections;
using System.Reflection;
using System.Text.Json;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Identity;
using SabberStoneCore.Loader;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.src.Loader;

// Cards wave 2 (facts/README.md, fourth exception; CardSets/Client/AddedCards.cs): cards with a script of their own, added in
// batches, with the rows (tokens, Choose One options, enchantments) they need. As in wave 1 the wave makes cards playable and
// changes nothing that existed: this proof fails when a wave-2 card or support row enters a frozen or live pool or list (the
// legacy lists, the class and cost lists, the Demon Hunter and Death Knight lists, the offline pool catalog, the Standard
// registry, the Dungeon Run lists, the client's collection, Arena, sideboards and premium collection), when a Classic-format
// copy takes anything but its original's legacy definition, or when an earlier card's identity or snapshot keys move. Each
// batch's cards are played in their own group proof (CardsWave2B*Proof).
internal static class CardsWave2Proof
{
    // A wave card is Wild-legal; a Classic printing (VAN_, set VANILLA) is Classic-legal instead since the upstream 0.7.0 merge.
    // A wave card in the premium collection, a Classic printing (VAN_, upstream 0.7.0's Classic collection) aside.
    // On upstream's Wild path an admitted Wild card is in the premium collection too.
    internal static bool PremiumOutsideClassic(string id) => !id.StartsWith("VAN_", StringComparison.Ordinal)
        && (LocalDecks.ForkWildPath || !LocalDecks.IsAdmittedWildCard(id)) && LocalClassRewards.IsAvailable(id);
    internal static bool WaveFormatLegal(Card card) => card.Set == CardSet.VANILLA
        ? Cards.IsFormatLegal(card, FormatType.FT_CLASSIC) && !Cards.IsFormatLegal(card, FormatType.FT_WILD)
        : Cards.IsFormatLegal(card, FormatType.FT_WILD);

    private static void Check(bool condition, string message) => EventTraceProof.Check(condition, message);

    /// <summary>
    /// Rows wave 2 added to the card file: its cards and their support rows (CardFactsProof counts them), less the card whose row
    /// the file already had (VAN_EX1_572, AddedCards.PriorRows).
    /// </summary>
    internal static int NewRows => AddedCards.Wave2.Count(AddedCards.IsNewRow) + AddedCards.Wave2Support.Count;

    /// <summary>
    /// Wave 2's reprint rows (reprintOf, Reprints.ApplyAdded): B3's eight hidden Core copies of its own cards (CORE_BT_235,
    /// CORE_BT_271, CORE_BT_514, CORE_CS3_012, CORE_CS3_021, CORE_EX1_194, CORE_EX1_195, CORE_TOY_103), B4's five (CORE_DMF_057,
    /// CORE_DMF_060, CORE_DMF_522, CORE_SCH_158, CORE_SCH_312), B5's five (CORE_BAR_535, CORE_SW_030, CORE_SW_094, CORE_SW_107,
    /// CORE_SW_441), B6's one (CORE_ONY_024) and B7's nine: six copies of its own cards (CORE_RLK_042, LEG_CS3_013, LEG_CS3_017,
    /// LEG_CS3_034, LEG_RLK_125, LEG_RLK_705) and three hidden Core copies of cards the engine already played (CORE_ICC_910,
    /// CORE_LOOT_051, CORE_LOOT_507), whose rows print the original's numbers; and B8's fourteen hidden Core copies of its own Murder
    /// at Castle Nathria cards (CORE_MAW_020, CORE_REV_251, CORE_REV_307, CORE_REV_313, CORE_REV_319, CORE_REV_338, CORE_REV_510,
    /// CORE_REV_511, CORE_REV_517, CORE_REV_837, CORE_REV_838, CORE_REV_845, CORE_REV_930, CORE_REV_952); and B9's one hidden Core copy
    /// of its own Caverns of Time card (CORE_WON_142).
    /// </summary>
    internal const int ReprintCount = 8 + 5 + 5 + 1 + 9 + 14 + 1;

    internal static void Run()
    {
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var wave = AddedCards.Wave2;
        var support = AddedCards.Wave2Support;
        using var overrides = JsonDocument.Parse(File.ReadAllBytes("facts/generator/" + CardFacts.Meta + ".json"));
        var listed = overrides.RootElement.GetProperty("waves").EnumerateArray().Single(w => w.GetProperty("wave").GetInt32() == 2)
            .GetProperty("ids").EnumerateArray().Select(e => e.GetString()).ToArray();
        Check(listed.SequenceEqual(wave), "AddedCards.Wave2 is the overrides file's wave 2, in order");
        Check(support.SequenceEqual(support.OrderBy(id => id, StringComparer.Ordinal)) && !support.Intersect(AddedCards.Ids).Any(),
            "Wave2Support is ordinal and lists no wave card");
        var overlay = overrides.RootElement.GetProperty("overlay").EnumerateArray().Select(e => e.GetString()).ToHashSet(StringComparer.Ordinal);
        var rows = ClientOverlay.Data.Cards.Where(d => !d.ScopedSnapshot).ToDictionary(d => d.CardId, StringComparer.Ordinal);
        var all = wave.Concat(support).ToArray();
        Check(all.All(id => overlay.Contains(id) && rows.ContainsKey(id) && AddedCards.WaveOf(id) == 2),
            "every wave-2 card and support row is an overlay row of wave 2");
        // Every one is a row wave 2 added, except VAN_EX1_572, an overlay row the file had before (loaded, with no definition): it
        // keeps its row, so it is no reprint row (no originalId), and its keys (AddedCards.PriorRows).
        var prior = all.Where(id => !AddedCards.IsNewRow(id)).ToArray();
        Check(prior.SequenceEqual(new[] { "VAN_EX1_572" }) && prior.All(id => AddedCards.PriorRows.Contains(id) && rows[id].OriginalId == null),
            "wave 2's only prior row is VAN_EX1_572: " + string.Join(",", prior));
        foreach (string id in wave)
        {
            var card = Cards.FromId(id);
            Check(card != null && card.Collectible && card.Implemented && ReferenceEquals(Cards.FromAssetId(card.AssetId), card)
                // Since the upstream 0.7.0 merge a Classic printing (VAN_, set VANILLA) is legal in Classic only, as upstream rules.
                && (card.Set == CardSet.VANILLA ? Cards.IsFormatLegal(card, FormatType.FT_CLASSIC) && !Cards.IsFormatLegal(card, FormatType.FT_WILD)
                    : Cards.IsFormatLegal(card, FormatType.FT_WILD)) && !Cards.IsFormatLegal(card, FormatType.FT_STANDARD),
                id + " is a collectible, implemented card of its format (Wild, or Classic for a VAN_ printing) and the first card of its dbf");
        }
        foreach (string id in support)
        {
            var card = Cards.FromId(id);
            Check(card != null && !card.Collectible && card.Implemented && ReferenceEquals(Cards.FromAssetId(card.AssetId), card),
                id + " (support row) is an implemented card that is not collectible");
            Check(all.Any(other => other != id && Mentions(other, id)), id + " is named by a wave-2 definition");
        }
        Check(!AddedCards.Contains(null) && AddedCards.Ids.Count == AddedCards.Wave1.Count + wave.Count + AddedCards.Wave3.Count + AddedCards.Wave4.Count + AddedCards.Wave5.Count + AddedCards.Wave6.Count + AddedCards.Wave7.Count + AddedCards.Wave8.Count + AddedCards.Wave9.Count + AddedCards.Wave10.Count
            && AddedCards.Ids.All(AddedCards.Contains) && !support.Any(AddedCards.Contains), "AddedCards.Contains covers every wave's cards");

        CardsWave1Proof.Pools(AddedCards.Ids.Concat(support).Concat(AddedCards.Wave3Support).Concat(AddedCards.Wave4Support).Concat(AddedCards.Wave5Support).Concat(AddedCards.Wave6Support).Concat(AddedCards.Wave7Support).Concat(AddedCards.Wave8Support).Concat(AddedCards.Wave9Support).Concat(AddedCards.Wave10Support).ToArray(), "cards waves 1 to 5");
        Client(all);
        Live();
        Modules(wave);
        LegacyCopies(wave);
        Reprints(wave, rows, overrides);
        Keys(all);
        CardsWave2KeysPin.Run();
        Console.WriteLine($"PASS cards wave 2: {wave.Count} cards and {support.Count} support rows in no pool or list, no earlier key; "
            + "Classic-format copies on their originals' legacy definitions");
    }

    // A wave-2 definition (power, Choose One options, entourage) that names the support row. A task written as a lambda names it
    // through what the lambda captured (its closure's fields, e.g. the enchantment id a CustomTask factory took); a suspendable
    // recipe through the steps registered under its key.
    private static bool Mentions(string id, string support)
    {
        var card = Cards.FromId(id);
        if (card.ChooseOne && (support == id + "a" || support == id + "b")) return true;
        if (card.Entourage.Contains(support)) return true;
        // A Dormant card names its condition row in its Dormant definition (B6's divers, TSC_647e), not in its power.
        if (card.Dormant?.ConditionId == support || card.Dormant?.WhileDormantId == support) return true;
        return Reachable(card.Power).Any(o => o is string s && s == support || o is Card c && c.Id == support);
    }

    private static IEnumerable<object> Reachable(object root)
    {
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var queue = new Queue<object>();
        if (root != null) queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var value = queue.Dequeue();
            if (value == null || !seen.Add(value)) continue;
            yield return value;
            var type = value.GetType();
            if (value is Delegate lambda) { if (lambda.Target != null) queue.Enqueue(lambda.Target); continue; }
            // A suspendable recipe (DecisionBattlecryTask, B7's RLK_547) holds its key; its steps are registered under it.
            if (value is SabberStoneCore.Tasks.SuspendableTask recipe) queue.Enqueue(SabberStoneCore.Model.Effects.EffectFrameRecipes.Resolve(recipe.RecipeKey));
            if (value is string || type.IsPrimitive || type.IsEnum) continue;
            if (value is IEnumerable items) { foreach (var item in items) if (item != null) queue.Enqueue(item); continue; }
            if (type.Assembly != typeof(Card).Assembly || value is Card) continue;
            for (var t = type; t != null && t != typeof(object); t = t.BaseType)
                foreach (var field in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (field.GetValue(value) is object child) queue.Enqueue(child);
        }
    }

    // The client's lists: the collection, packs and Arena (LocalCardCatalog.ActivePoolIds), the premium collection
    // (LocalClassRewards) and the two sideboard owners (LocalDecks.SideboardEligible, which the engine rule alone would open
    // to some wave cards).
    private static void Client(IReadOnlyCollection<string> all)
    {
        var active = new HashSet<string>(LocalCardCatalog.ActivePoolIds(), StringComparer.Ordinal);
        Check(!all.Any(active.Contains), "no wave-2 card in the active pool (collection, packs, Arena draft)");
        // A Classic printing (VAN_) is upstream 0.7.0's Classic collection, premium copies included.
        // On upstream's Wild path its admitted Wild cards are in the premium collection too (PremiumOutsideClassic).
        Check(!all.Any(PremiumOutsideClassic), "no wave-2 card in the premium collection (Classic printings and admitted Wild cards aside)");
        foreach (string owner in new[] { "JAIL_397", "JAIL_831" })
            Check(!all.Any(id => LocalDecks.SideboardEligible(owner, id)), "no wave-2 card in a sideboard of " + owner);
        var admitted = AddedCards.Wave2.Where(id => SabberStoneCore.Actions.DeckbuildingRules.Eligible("JAIL_397", Cards.FromId(id), FormatType.FT_WILD)).ToArray();
        Check(admitted.Length > 0, "the sideboard rule alone admits wave-2 cards (the exclusion is what keeps them out)");
        Console.WriteLine($"PASS cards wave 2 client lists: active pool, premium collection, sideboards ({admitted.Length} kept out by the wave rule)");
    }

    // The live lists the run reads drop wave cards by AddedCards.Contains: without that test their rules would admit wave-2 cards,
    // so the pools check above is not passing by accident.
    private static void Live()
    {
        bool Dh(Card c) => c.Collectible && c.Implemented && c.Type != CardType.HERO
            && (c.Class == CardClass.DEMONHUNTER || !c.ExcludeFromLegacyRandomPools && c.Class == CardClass.NEUTRAL && c.MultiClassGroup == 0);
        bool Dk(Card c) => c.Collectible && c.Implemented && c.Type != CardType.HERO
            && SabberStoneCore.Actions.CardClassRules.IsAllowedInDeck(c, CardClass.DEATHKNIGHT)
            && c[GameTag.COST_BLOOD] + c[GameTag.COST_FROST] + c[GameTag.COST_UNHOLY] < 3
            && (c.Class != CardClass.NEUTRAL || c[GameTag.MULTIPLE_CLASSES] != 0 || !c.ExcludeFromLegacyRandomPools && c.MultiClassGroup == 0);
        var dh = AddedCards.Wave2.Select(Cards.FromId).Where(Dh).ToArray();
        var dk = AddedCards.Wave2.Select(Cards.FromId).Where(Dk).ToArray();
        Check(dh.Length > 0 && dk.Length > 0, "the Demon Hunter and Death Knight rules alone admit wave-2 cards");
        Check(Cards.Wild[CardClass.DEATHKNIGHT].SequenceEqual(Cards.All.Where(c => Dk(c) && !AddedCards.Contains(c.Id))),
            "Wild Death Knight list is its rule without the waves");
        Console.WriteLine($"PASS cards wave 2 live lists: the Demon Hunter and Death Knight rules would admit {dh.Length} and {dk.Length} wave-2 cards; the lists hold none");
    }

    // Wave-2 effect modules register through EffectModules' Register, never RegisterStandard.
    private static void Modules(IReadOnlyList<string> wave)
    {
        var modules = wave.Concat(AddedCards.Wave2Support).Where(id => EffectModules.ByDbfId.GetValueOrDefault(Cards.FromId(id).AssetId) == id).ToArray();
        Check(modules.Length > 0 && modules.All(id => !StandardSets.CollectibleIds.Contains(id)), "wave-2 modules are outside the Standard registry");
        Console.WriteLine($"PASS cards wave 2 modules: {modules.Length} registered, none in the Standard registry");
    }

    // A Classic-format copy whose definition is its original's (Wave2*CardsGen Legacy): the same power object as the original's
    // legacy definition, read before any module ran, and its play requirements; never the Core 2026 card's.
    private static readonly HashSet<string> ClassicRuleCopies = new HashSet<string> { "VAN_CS2_032", "VAN_DS1_184", "VAN_EX1_085", "VAN_EX1_608", "VAN_EX1_609" };
    private static void LegacyCopies(IReadOnlyList<string> wave)
    {
        var defs = CardDefs.Instance.Get;
        int copies = 0, rebalanced = 0;
        foreach (string id in wave.Where(id => id.StartsWith("VAN_", StringComparison.Ordinal)))
        {
            var card = Cards.FromId(id);
            var original = Cards.FromAssetId(card[(GameTag)858]);
            Check(original != null && original.Name == card.Name && original.Type == card.Type && original.Class == card.Class
                && CardIdentity.Comparer.Equals(card, original), id + " is one card with its original " + original?.Id);
            if (!defs.TryGetValue(original.Id, out var legacy) || legacy.Power == null || !ReferenceEquals(defs[id].Power, legacy.Power)) continue;
            // 37.0 rewrote these originals for Wild, so their copies take the Classic printing's rules (WildCardRebalances).
            if (ClassicRuleCopies.Contains(id)) continue;
            copies++;
            Check(ReferenceEquals(card.Power, legacy.Power), id + " plays the legacy definition of " + original.Id);
            Check((legacy.PlayReqs ?? new Dictionary<PlayReq, int>()).OrderBy(p => p.Key).SequenceEqual(card.PlayRequirements.OrderBy(p => p.Key)),
                id + " has the play requirements of the legacy " + original.Id);
            // Where Core 2026 gave the card a new power (RebalancedCore2026), the copy keeps the old one.
            var core = Cards.All.FirstOrDefault(c => c.Id == "CORE_" + original.Id);
            if (core != null && RebalancedCore2026.ByDbfId.ContainsKey(core.AssetId) && !ReferenceEquals(core.Power, legacy.Power)) rebalanced++;
        }
        Check(copies > 0 && rebalanced > 0, "Classic-format copies on legacy definitions");
        Console.WriteLine($"PASS cards wave 2 legacy copies: {copies} copies share their original's legacy definition ({rebalanced} of them where Core 2026 rebalanced the card)");
    }

    // A wave-2 row that reprints a card (reprintOf, Reprints.ApplyAdded) has its original's whole behaviour, as in wave 1, and plays
    // as it in the Core reprint scenario. Its original may be a card of wave 2 itself (a hidden Core copy of a batch's card): then it
    // is a card with a definition of its own, never a reprint.
    private static void Reprints(IReadOnlyList<string> wave, Dictionary<string, ClientOverlay.Definition> rows, JsonDocument overrides)
    {
        var reprintOf = overrides.RootElement.GetProperty("reprintOf").EnumerateObject().Where(p => AddedCards.WaveOf(p.Name) == 2)
            .ToDictionary(p => p.Name, p => p.Value.GetString(), StringComparer.Ordinal);
        var defs = CardDefs.Instance.Get;
        var failures = new List<string>();
        int count = 0;
        foreach (string id in wave)
        {
            string originalId = rows[id].OriginalId;
            Check(originalId == reprintOf.GetValueOrDefault(id), id + ": its row's originalId is the one reprintOf names");
            if (originalId == null) continue;
            count++;
            Card card = Cards.FromId(id), original = Cards.FromId(originalId);
            Check(SabberStoneCore.CardSets.Client.Reprints.ByDbfId.GetValueOrDefault(card.AssetId) == original.AssetId
                && ReferenceEquals(card.Power, original.Power) && card.Identity == original.Identity, id + " reprints " + originalId);
            Check(!AddedCards.Contains(originalId) || AddedCards.WaveOf(originalId) == 2 && rows[originalId].OriginalId == null
                && defs.ContainsKey(originalId) && !defs.ContainsKey(id), id + ": an original of wave 2 has a definition of its own, the reprint none");
            Check(card.PlayRequirements.OrderBy(t => t.Key).SequenceEqual(original.PlayRequirements.OrderBy(t => t.Key))
                && CardsWave1Proof.EngineTagsOf(original).All(t => card.Tags.GetValueOrDefault(t.Key) == t.Value)
                && PoweredUp.HasCondition(card) == PoweredUp.HasCondition(original), id + " has the targeting, rule tags and glow of " + originalId);
            string expected = CardsWave1Proof.Outcome(original, original);
            string actual = CardsWave1Proof.Outcome(CardsWave1Proof.Renamed(original, card), original);
            if (expected != actual) failures.Add(id + " vs " + originalId + ": " + CoreReprintsProof.Difference(expected, actual));
        }
        Check(count == ReprintCount && reprintOf.Count == ReprintCount, count + " wave-2 reprints, " + reprintOf.Count + " in reprintOf");
        Check(failures.Count == 0, failures.Count + " wave-2 reprints play differently:\n" + string.Join("\n", failures));
        Console.WriteLine($"PASS cards wave 2 reprints: {count} play as their originals");
    }

    // Snapshot continuation keys and identity keys of every earlier card stay theirs. A copy on a legacy definition shares every
    // object with its original, so it has no key of its own; a card with its own definition may (its own conditions).
    private static void Keys(IReadOnlyCollection<string> all)
    {
        var registry = typeof(Card).Assembly.GetType("SabberStoneCore.Model.Snapshots.ContinuationRegistry");
        var lazy = registry.GetField("Instance", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var instance = lazy.GetType().GetProperty("Value").GetValue(lazy);
        var keys = ((IDictionary)registry.GetField("_definitions", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance)).Keys.Cast<string>().ToArray();
        var defs = CardDefs.Instance.Get;
        string Owner(string key) => key.StartsWith("card/", StringComparison.Ordinal) ? key.Substring(5, key.IndexOf('/', 5) - 5) : null;
        var shared = all.Where(id => id.StartsWith("VAN_", StringComparison.Ordinal) && !ClassicRuleCopies.Contains(id) && defs[id].Power != null
            && Cards.FromAssetId(Cards.FromId(id)[(GameTag)858]) is Card o && defs.TryGetValue(o.Id, out var d) && ReferenceEquals(d.Power, defs[id].Power)).ToHashSet();
        // A legacy copy's own keys can only be its card's targeting predicates, which the loader builds for each card from its
        // play requirements; nothing of its power.
        var sharedKeys = keys.Where(k => shared.Contains(Owner(k)) && k.Contains("/<Power>k__BackingField", StringComparison.Ordinal)).Take(5).ToArray();
        Check(keys.Length > 0 && sharedKeys.Length == 0, "no key is in a legacy copy's power: " + string.Join(",", sharedKeys));
        var ownKeys = keys.Count(k => all.Contains(Owner(k)));
        var newDbfs = new HashSet<int>(all.Where(AddedCards.IsNewRow).Select(id => Cards.FromId(id).AssetId));
        var taken = Cards.All.Where(c => !AddedCards.IsNewRow(c.Id) && newDbfs.Contains(c.Identity)).Select(c => c.Id).Take(5).ToArray();
        Check(taken.Length == 0, "no earlier card takes a wave-2 row's dbf as its identity: " + string.Join(",", taken));
        Console.WriteLine($"PASS cards wave 2 keys: identity keys of earlier cards; {ownKeys} keys of wave-2 definitions, none of a legacy copy");
    }
}

// What the batch proofs share: a match, a card play with a target or a Choose One option, and a clone and snapshot round trip.
internal static class Wave2Play
{
    internal static void Check(bool condition, string message) => Core2026Proof.Check(condition, message);

    // Player 1 to move, no hands, 10 mana; both decks are Chillwind Yetis.
    internal static Game New(CardClass cls = CardClass.MAGE, int seed = 1, CardClass opponent = CardClass.MAGE)
    {
        var game = new Game(new GameConfig { RandomSeed = seed, StartPlayer = 1, Shuffle = false, SkipMulligan = true, History = true,
            Logging = false, FormatType = FormatType.FT_WILD, Player1HeroClass = cls, Player2HeroClass = opponent,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList() });
        game.StartGame();
        foreach (var p in new[] { game.Player1, game.Player2 })
        {
            foreach (var card in p.HandZone.ToArray()) { p.HandZone.Remove(card); p.SetasideZone.Add(card); }
            p.BaseMana = 10;
        }
        return game;
    }

    internal static Minion Summon(Controller player, string id) => Core2026Proof.Summon(player, id);

    // Puts the card in hand and plays it at its current cost (checked), with a target and a Choose One option (1 or 2).
    internal static IPlayable Play(Game game, Controller player, string id, ICharacter target = null, int chooseOne = 0)
    {
        var source = Core2026Proof.Add(player, id);
        PlayHeld(game, player, source, target, chooseOne);
        return source;
    }

    internal static void PlayHeld(Game game, Controller player, IPlayable source, ICharacter target = null, int chooseOne = 0)
    {
        player.BaseMana = 10; player.UsedMana = 0; player.TemporaryMana = 0;
        int cost = source.Cost;
        var task = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id
            && t.Target?.Id == target?.Id && (chooseOne == 0 || t.ChooseOne == chooseOne));
        Check(task != null, "legal play missing: " + source.Card.Id);
        Check(game.Process(task), "legal play rejected: " + source.Card.Id);
        Check(player.UsedMana == cost, source.Card.Id + " cost paid");
    }

    internal static bool CanTarget(Controller player, IPlayable source, ICharacter target) => player.Options().Any(t =>
        t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id && t.Target?.Id == target.Id);

    internal static void End(Game game) => Core2026Proof.End(game);

    // The match, an exact clone and a snapshot load go on with the same step and end in the same state: the card's triggers,
    // auras and enchantments survive both.
    internal static void RoundTrip(Game game, string label, Action<Game> next)
    {
        var copies = new[] { game.CloneExact(history: true), Game.LoadSnapshot(game.SaveSnapshot()) };
        next(game);
        string expected = HsSim.Canonical.State(game);
        foreach (var copy in copies)
        {
            next(copy);
            Check(HsSim.Canonical.State(copy) == expected, label + ": clone and snapshot play on as the match");
        }
    }

    internal static T At<T>(Game game, IEntity entity) where T : class, IEntity => (T)game.IdEntityDic[entity.Id];

    // Runs every case of a batch, each card once, and reports all failures together.
    internal static void Cases(string batch, IEnumerable<string> ids, IReadOnlyList<(string Id, Action Run)> cases)
    {
        var expected = ids.ToArray();
        Check(cases.Select(c => c.Id).OrderBy(id => id, StringComparer.Ordinal).SequenceEqual(expected.OrderBy(id => id, StringComparer.Ordinal)),
            batch + ": one case per card: missing " + string.Join(",", expected.Except(cases.Select(c => c.Id)))
            + "; extra " + string.Join(",", cases.Select(c => c.Id).Except(expected)));
        var failures = new List<string>();
        foreach (var (id, run) in cases)
        {
            try { run(); }
            catch (Exception error) { failures.Add(id + ": " + error.GetBaseException().Message); }
        }
        Check(failures.Count == 0, batch + ": " + failures.Count + " cards fail:\n" + string.Join("\n", failures));
        Console.WriteLine($"PASS {batch}: {cases.Count} cards play their effect");
    }
}
