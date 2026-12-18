using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Enums;
using SabberStoneCore.Loader;
using SabberStoneCore.Model;
using SabberStoneCore.src.Loader;

// Cards wave 1 (facts/README.md, third exception; CardSets/Client/AddedCards.cs): 665 rows the card file gained and one row it had
// that only became playable. The wave makes cards playable and changes nothing that existed: this proof fails when a wave card
// enters a frozen or live pool (the legacy lists, the Demon Hunter and Death Knight lists the Dungeon Run and its boss Secret pool
// read, the offline pool catalog, the Standard registry), takes a snapshot key or an identity key from an earlier card, or plays
// differently from the card it reprints.
internal static class CardsWave1Proof
{
    internal const int NewRows = 665, ReprintCount = 635, KeywordOnlyCount = 31, CoreReprintCount = 57;

    private static void Check(bool condition, string message) => EventTraceProof.Check(condition, message);

    internal static void Run()
    {
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var wave = AddedCards.Wave1;
        using var overrides = JsonDocument.Parse(File.ReadAllBytes("facts/generator/" + CardFacts.Meta + ".json"));
        var listed = overrides.RootElement.GetProperty("waves").EnumerateArray().Single(w => w.GetProperty("wave").GetInt32() == 1)
            .GetProperty("ids").EnumerateArray().Select(e => e.GetString()).ToArray();
        Check(listed.SequenceEqual(wave), "AddedCards.Wave1 is the overrides file's wave 1, in order");
        var reprintOf = overrides.RootElement.GetProperty("reprintOf").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString(), StringComparer.Ordinal);

        var rows = ClientOverlay.Data.Cards.Where(d => !d.ScopedSnapshot).ToDictionary(d => d.CardId, StringComparer.Ordinal);
        Check(wave.All(rows.ContainsKey) && wave.Count(AddedCards.IsNewRow) == NewRows
            && wave.Where(id => !AddedCards.IsNewRow(id)).SequenceEqual(AddedCards.PriorRowReprints.Keys), "665 new overlay rows and CORE_CS2_231's");
        var originals = wave.ToDictionary(id => id, id => rows[id].OriginalId ?? AddedCards.PriorRowReprints.GetValueOrDefault(id), StringComparer.Ordinal);
        Check(originals.Count(p => p.Value != null) == ReprintCount, "635 reprints");
        // reprintOf also names the later waves' reprints (CardsWave2Proof/CardsWave3Proof.ReprintCount, checked there); wave 1's are
        // exactly its own.
        var reprintOfWave1 = reprintOf.Where(p => AddedCards.WaveOf(p.Key) == 1).ToArray();
        Check(reprintOf.Count == ReprintCount - 1 + CardsWave2Proof.ReprintCount + CardsWave3Proof.ReprintCount + CardsWave4Proof.ReprintCount + CardsWave5Proof.ReprintCount + CardsWave6Proof.ReprintCount + CardsWave7Proof.ReprintCount + CardsWave8Proof.ReprintCount + CardsWave9Proof.ReprintCount + CardsWave10Proof.ReprintCount + DuelsCardsProof.ReprintCount && reprintOfWave1.Length == ReprintCount - 1
            && reprintOfWave1.All(p => originals.GetValueOrDefault(p.Key) == p.Value), "every overlay reprint carries the original reprintOf names");
        var keywordOnly = originals.Where(p => p.Value == null).Select(p => p.Key).ToArray();
        Check(keywordOnly.Length == KeywordOnlyCount && keywordOnly.All(id => CardDefs.Instance.Get.TryGetValue(id, out var def) && def.Power == null),
            "31 keyword-only cards, each an empty CardDef");

        foreach (string id in wave)
        {
            var card = Cards.FromId(id);
            Check(card != null && card.Collectible && card.Implemented && ReferenceEquals(Cards.FromAssetId(card.AssetId), card),
                id + " is a collectible, implemented card and the first card of its dbf");
        }
        foreach (string id in keywordOnly)
        {
            string history;
            try { history = CoreReprintsProof.Scenario(Cards.FromId(id), 1); } catch (Exception error) { history = "error: " + error.GetBaseException().Message; }
            Check(!history.StartsWith("error: ", StringComparison.Ordinal), id + " plays through the reprint scenario: " + history);
        }
        Pools(wave, "cards wave 1");
        Reprints(originals);
        Keys(wave);
        Play(originals);
        Console.WriteLine($"PASS cards wave 1: {wave.Count} cards ({ReprintCount} reprints, {KeywordOnlyCount} keyword-only) in no pool, no earlier key, each reprint plays as its original");
    }

    // No wave card (of `wave`: one wave's cards, or every wave's with their support rows) is in any list generation or a run reads,
    // except a card the wave gate holds (WaveGate: a frozen list held it as an unscripted stub before its wave; CardsWave3Proof
    // checks that every reader of those lists still sees the stub).
    internal static void Pools(IReadOnlyCollection<string> wave, string label)
    {
        var ids = new HashSet<string>(wave.Where(id => !WaveGate.Holds(id)), StringComparer.Ordinal);
        string Leak(IEnumerable<Card> cards) => string.Join(",", cards.Where(c => c != null && ids.Contains(c.Id)).Select(c => c.Id).Distinct().Take(5));
        foreach (string name in LegacyGenerationV1.Names)
            Check(!LegacyGenerationV1.Ids(name).Any(ids.Contains), "frozen legacy list " + name + " holds no wave card");
        foreach (var lists in new[] { Cards.Standard, Cards.Wild })
            foreach (var (cls, list) in lists)
                Check(Leak(list) == "", "class list " + cls + " holds no wave card: " + Leak(list));
        Check(Leak(Cards.AllStandard.Concat(Cards.AllWild)) == "", "AllStandard and AllWild hold no wave card");
        foreach (var format in new[] { FormatType.FT_STANDARD, FormatType.FT_WILD })
            Check(Leak(Cards.CostMinionCards(format).Values.SelectMany(v => v)) == "", "cost buckets hold no wave card");
        var policy = OfflinePoolPolicy.Load();
        Check(!policy.Members.Any(m => ids.Contains(m.CardId)) && !policy.Dependencies.Any(d => ids.Contains(d.CardId)), "offline pool catalog holds no wave card");
        Check(!StandardSets.CollectibleIds.Any(ids.Contains), "the Standard registry holds no wave card");
        Check(!OfflineCardPools.LegacyGeneratedIds().Any(ids.Contains), "no legacy generation pool yields a wave card");
        // The live Demon Hunter and Death Knight lists are the run's (Dungeon Run class pools and DungeonRunValidator.BossSecretPool):
        // both hold no wave card (above), and the Demon Hunter one is exactly what its rule picks without the waves. Every wave's
        // cards are left out of the rule (AddedCards.Contains), not only this wave's: wave 2's Classic-format neutrals fit it too.
        var dh = Cards.All.Where(c => c.Collectible && c.Implemented && c.Type != CardType.HERO && !AddedCards.Contains(c.Id) &&
            (c.Class == CardClass.DEMONHUNTER || !c.ExcludeFromLegacyRandomPools && c.Class == CardClass.NEUTRAL && c.MultiClassGroup == 0));
        Check(Cards.Wild[CardClass.DEMONHUNTER].SequenceEqual(dh), "Wild Demon Hunter list is its rule without the waves");
        // The run layer: the boss Secret pool of every class and the generation exclusion lists (which a wave card needs no
        // place in: it is in no pool they filter).
        foreach (CardClass cls in Enum.GetValues<CardClass>())
            Check(Leak(DungeonRunValidator.BossSecretPool(cls)) == "", "Dungeon Run boss Secret pool of " + cls + " holds no wave card");
        foreach (bool catalog in new[] { false, true })
            Check(!DungeonRunAdmission.GeneratedRejects(catalog).Concat(DungeonRunAdmission.GeneratedRejectsBoss(catalog)).Any(ids.Contains),
                "Dungeon Run generation lists name no wave card: " + string.Join(",", DungeonRunAdmission.GeneratedRejects(catalog).Concat(DungeonRunAdmission.GeneratedRejectsBoss(catalog)).Where(ids.Contains).Take(10)));
        Console.WriteLine("PASS " + label + " pools: frozen lists, class and cost lists, offline catalog, Standard registry, Dungeon Run lists");
    }

    // Each reprint has its original's whole behaviour; the 57 Core reprints keep theirs.
    private static void Reprints(Dictionary<string, string> originals)
    {
        // The registry also holds the later waves' reprints (CardsWave2Proof/CardsWave3Proof.ReprintCount, checked there).
        Check(SabberStoneCore.CardSets.Client.Reprints.ByDbfId.Count == CoreReprintCount + ReprintCount + CardsWave2Proof.ReprintCount
            + CardsWave3Proof.ReprintCount + CardsWave4Proof.ReprintCount + CardsWave5Proof.ReprintCount + CardsWave6Proof.ReprintCount + CardsWave7Proof.ReprintCount + CardsWave8Proof.ReprintCount + CardsWave9Proof.ReprintCount + CardsWave10Proof.ReprintCount + DuelsCardsProof.ReprintCount, "reprint registry: 57 Core reprints, the wave's 635 and the later waves'");
        int core = 0;
        foreach (var (dbf, originalDbf) in SabberStoneCore.CardSets.Client.Reprints.ByDbfId)
        {
            var card = Cards.FromAssetId(dbf);
            if (AddedCards.Contains(card.Id)) continue;
            core++;
            Check((int)card.Set == 1637 && Cards.IsFormatLegal(card, FormatType.FT_STANDARD), card.Id + " Core reprint: Core set, Standard-legal");
        }
        Check(core == CoreReprintCount, "57 Core reprints outside the wave");
        foreach (var (id, originalId) in originals)
        {
            if (originalId == null) continue;
            Card card = Cards.FromId(id), original = Cards.FromId(originalId);
            Check(SabberStoneCore.CardSets.Client.Reprints.ByDbfId.GetValueOrDefault(card.AssetId) == original.AssetId, id + " registry entry");
            Check((int)card.Set != 1637 && original.Implemented && !AddedCards.Contains(originalId) && card.Name == original.Name
                && card.Type == original.Type && card.Class == original.Class, id + " Wild reprint of the implemented " + originalId + " of its name");
            Check(ReferenceEquals(card.Power, original.Power) && ReferenceEquals(card.TargetingPredicate, original.TargetingPredicate)
                && ReferenceEquals(card.PlayAvailabilityPredicate, original.PlayAvailabilityPredicate)
                && card.PlayRequirements.OrderBy(t => t.Key).SequenceEqual(original.PlayRequirements.OrderBy(t => t.Key))
                && card.Entourage.SequenceEqual(original.Entourage) && card.ExcludeFromLegacyRandomPools == original.ExcludeFromLegacyRandomPools
                && card.ConsumesHistory == original.ConsumesHistory && ReferenceEquals(card.HealthCostCondition, original.HealthCostCondition)
                && PoweredUp.HasCondition(card) == PoweredUp.HasCondition(original), id + " shares the behaviour of " + originalId);
            Check(EngineTagsOf(original).All(t => card.Tags.GetValueOrDefault(t.Key) == t.Value),
                id + " has the engine's rule tags of " + originalId + " (" + string.Join(",", EngineTagsOf(original).Select(t => (int)t.Key)) + ")");
            Check(card.Identity == original.Identity, id + " is one card with " + originalId);
        }
        // The engine's own rule tags a module writes on a card (cleave, ignored Taunt auras, hero damage, kill tracking, captured
        // deaths): the five originals below carry one, and their reprints played without it before the reprint pass copied them.
        var tagged = originals.Where(p => p.Value != null && EngineTagsOf(Cards.FromId(p.Value)).Any()).Select(p => p.Key).OrderBy(id => id, StringComparer.Ordinal);
        Check(tagged.SequenceEqual(new[] { "BT_187", "BT_781", "RLK_086", "SCH_605", "YOD_026" }), "reprints of originals with engine rule tags: " + string.Join(",", tagged));
        // One of them in play: Lake Thresher's cleave hits the minions next to its target.
        var g = Wave2Play.New(); var op = g.Player2;
        var left = Wave2Play.Summon(op, "CS2_186"); var middle = Wave2Play.Summon(op, "CS2_186"); var right = Wave2Play.Summon(op, "CS2_186");
        var thresher = Wave2Play.Summon(g.Player1, "SCH_605");
        Core2026Proof.Attack(g, thresher, middle);
        Check(left.Health == 3 && middle.Health == 3 && right.Health == 3, "SCH_605 also damages the minions next to whomever it attacks");
        Console.WriteLine("PASS cards wave 1 reprints: registry, Core reprints unchanged, each reprint's power, targeting, flags, engine rule tags and identity");
    }

    // Tags at 31000 and above are the engine's own, never a facts row's (Reprints.FirstEngineTag).
    internal static KeyValuePair<GameTag, int>[] EngineTagsOf(Card card) => card.Tags.Where(t => (int)t.Key >= 31000).ToArray();

    // Snapshot continuation keys and identity keys of every earlier card stay theirs.
    private static void Keys(IReadOnlyList<string> wave)
    {
        var registry = typeof(Card).Assembly.GetType("SabberStoneCore.Model.Snapshots.ContinuationRegistry");
        var lazy = registry.GetField("Instance", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var instance = lazy.GetType().GetProperty("Value").GetValue(lazy);
        var keys = ((IDictionary)registry.GetField("_definitions", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance)).Keys.Cast<string>().ToArray();
        var waveKeys = keys.Where(k => wave.Any(id => k.StartsWith("card/" + id + "/", StringComparison.Ordinal))).Take(5).ToArray();
        Check(keys.Length > 0 && waveKeys.Length == 0, "no snapshot continuation key is a wave card's: " + string.Join(",", waveKeys));
        var newDbfs = new HashSet<int>(wave.Where(AddedCards.IsNewRow).Select(id => Cards.FromId(id).AssetId));
        var taken = Cards.All.Where(c => !AddedCards.IsNewRow(c.Id) && newDbfs.Contains(c.Identity)).Select(c => c.Id).Take(5).ToArray();
        Check(taken.Length == 0, "no earlier card takes a new row's dbf as its identity: " + string.Join(",", taken));
        Console.WriteLine("PASS cards wave 1 keys: snapshot continuation keys and identity keys of earlier cards");
    }

    // Plays a sample of 40 reprints (every set, the reprint on an earlier row, originals that glow in hand or take their
    // behaviour from an effect module) beside their originals in the Core reprint scenario (CoreReprintsProof.Scenario: boards,
    // targets, follow-up spells, four turns of attacks) and compares the whole history, the card id normalized:
    // - the reprint's id and behaviour with the original's printed tags: any difference is a rule keyed on the card's id or dbf;
    // - the reprint as printed, when its printing plays like the original's (the same tags but set, rarity and the client's
    //   copy links): the stats and keywords of its own row. A reprint printed with other numbers or keywords (a later balance
    //   change, Taunt added) plays those; that is its own row, and the first comparison already covers its behaviour.
    // The client's visual effects (sub-spells) are left out: some are keyed on the original's id and a reprint shows none.
    // A sampled card whose original the scenario cannot play to the end is replaced by the next one that it can.
    private static void Play(Dictionary<string, string> originals)
    {
        var reprints = originals.Where(p => p.Value != null).OrderBy(p => (int)Cards.FromId(p.Key).Set).ThenBy(p => p.Key, StringComparer.Ordinal).ToArray();
        bool all = Environment.GetEnvironmentVariable("SOLOSTONE_WAVE1_ALL") == "1";
        string dump = Environment.GetEnvironmentVariable("SOLOSTONE_WAVE1_DUMP");
        var wanted = reprints.Select(p => Cards.FromId(p.Key).Set).ToHashSet();
        var expectations = new Dictionary<string, string>(StringComparer.Ordinal);
        string Expected(string originalId) => expectations.TryGetValue(originalId, out var e) ? e : expectations[originalId] = Outcome(Cards.FromId(originalId), Cards.FromId(originalId));
        bool Playable(KeyValuePair<string, string> p) => all || !Expected(p.Value).StartsWith("error: ", StringComparison.Ordinal);
        var sample = all ? reprints.ToList() : reprints.GroupBy(p => Cards.FromId(p.Key).Set).Select(g => g.FirstOrDefault(Playable)).Where(p => p.Key != null)
            .Concat(reprints.Where(p => AddedCards.PriorRowReprints.ContainsKey(p.Key)))
            .Concat(reprints.Where(p => PoweredUp.HasCondition(Cards.FromId(p.Value))).Take(2))
            .Concat(reprints.Where(p => EffectModules.ByDbfId.ContainsKey(Cards.FromId(p.Value).AssetId)).Take(3))
            .Concat(Enumerable.Range(0, reprints.Length).Select(i => reprints[i * 41 % reprints.Length]))
            .Distinct().Where(Playable).Take(40).ToList();
        var failures = new List<string>();
        var asPrinted = 0;
        foreach (var (id, originalId) in sample)
        {
            Card card = Cards.FromId(id), original = Cards.FromId(originalId);
            string expected = Expected(originalId);
            var runs = new List<(string What, Card Card)> { ("with the original's printing", Renamed(original, card)) };
            if (SamePrinting(card, original)) { runs.Add(("as printed", card)); asPrinted++; }
            foreach (var (what, run) in runs)
            {
                string actual = Outcome(run, original);
                if (expected == actual) continue;
                failures.Add(id + " " + what + " vs " + originalId + ": " + CoreReprintsProof.Difference(expected, actual));
                if (dump != null)
                {
                    File.WriteAllText(Path.Combine(dump, id + ".expected"), expected);
                    File.WriteAllText(Path.Combine(dump, id + ".actual"), actual);
                }
            }
        }
        var played = sample.Select(p => p.Key).ToList();
        Check(failures.Count == 0, failures.Count + " reprints play differently:\n" + string.Join("\n", failures));
        Check(all || played.Count == 40 && wanted.All(set => played.Any(id => Cards.FromId(id).Set == set)), "the sample is 40 reprints of every set");
        Console.WriteLine($"PASS cards wave 1 play: {played.Count} reprints across {played.Select(id => Cards.FromId(id).Set).Distinct().Count()} sets "
            + $"play as their originals ({asPrinted} also as printed)");
    }

    // The original's whole definition under the reprint's id and dbf: whatever then plays differently is keyed on the id or dbf.
    internal static Card Renamed(Card original, Card reprint)
    {
        var clone = original.Clone();
        typeof(Card).GetField("<Id>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(clone, reprint.Id);
        typeof(Card).GetField("<AssetId>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(clone, reprint.AssetId);
        return clone;
    }

    // Tags a reprint's printing may differ in without playing differently (the triage's list): set, rarity, the client's copy and
    // collection links, Battlegrounds data and attack visuals.
    private static readonly HashSet<int> PrintOnly = new() { 183, 203, 251, 858, 1043, 1413, 1429, 1440, 1452, 1591, 1592, 1593, 1594, 1623, 2540, 2589, 2731 };

    internal static bool SamePrinting(Card card, Card original)
    {
        bool Same(GameTag tag) => PrintOnly.Contains((int)tag) || card[tag] == original[tag]
            || card.Type == CardType.WEAPON && tag == GameTag.HEALTH && original[tag] == 0 && card[tag] == card[GameTag.DURABILITY];
        return card.Tags.Keys.Concat(original.Tags.Keys).Distinct().All(Same);
    }

    // The scenario's history without the client's visual effects, or the error that stopped it, with the reprint's id normalized.
    internal static string Outcome(Card card, Card original)
    {
        string history;
        try { history = CoreReprintsProof.Scenario(card, 1); }
        catch (Exception error) { history = "error: " + error.GetBaseException().Message; }
        history = string.Join('\n', history.Split('\n').Where(line => !line.StartsWith("{\"type\":\"PowerHistorySubSpell", StringComparison.Ordinal))
            .Select(WithoutPrinting));
        return ReferenceEquals(card, original) ? history : Normalize(history, card, original);
    }

    // An entity's printing tags (PrintOnly) are not compared, wherever an entity's tags are listed (a copy carries its source's),
    // and a tag of value 0 counts as absent (an overlay row lists some zero tags a base row leaves out).
    private static string WithoutPrinting(string line)
    {
        if (!line.StartsWith("{\"type\":\"PowerHistory", StringComparison.Ordinal) || !line.Contains("\"Entity\":", StringComparison.Ordinal)) return line;
        var node = JsonNode.Parse(line);
        switch (node["Entity"]?["Tags"])
        {
            case JsonObject tags:
                foreach (var key in tags.Where(p => PrintOnly.Contains(int.Parse(p.Key)) || p.Value is JsonValue v && v.TryGetValue(out int n) && n == 0)
                    .Select(p => p.Key).ToArray()) tags.Remove(key);
                break;
            case JsonArray list:
                // A copy lists its source's tags in that definition's order, which a base row and an overlay row keep differently.
                var kept = list.Where(p => p?["Key"] == null || !PrintOnly.Contains(p["Key"].GetValue<int>()) && p["Value"]?.GetValue<int>() != 0)
                    .OrderBy(p => p?["Key"]?.GetValue<int>() ?? -1).Select(p => p?.DeepClone()).ToArray();
                list.Clear();
                foreach (var pair in kept) list.Add(pair);
                break;
            default: return line;
        }
        return node.ToJsonString();
    }

    // The reprint's id where it is a whole string (an id inside another id, BT_292e, stays), and on the reprint's own entity the
    // weapon encoding: an overlay row gives a weapon's Durability as tag 45, which the loader copies to 187, so the entity also
    // shows 45; a base row has 187 only.
    private static string Normalize(string history, Card card, Card original) => string.Join('\n', history.Split('\n').Select(line =>
    {
        line = line.Replace("\"" + card.Id + "\"", "\"" + original.Id + "\"", StringComparison.Ordinal);
        if (line.StartsWith("error: ", StringComparison.Ordinal)) return line.Replace(card.Id, original.Id, StringComparison.Ordinal);
        if (!line.StartsWith('{')) return line;
        var node = JsonNode.Parse(line);
        if (node["type"]?.GetValue<string>() is "PowerHistoryFullEntity" or "PowerHistoryShowEntity"
            && node["Entity"]?["Name"]?.GetValue<string>() == original.Id && node["Entity"]["Tags"] is JsonObject tags)
        {
            if (card.Type == CardType.WEAPON && tags["45"] != null && original[GameTag.HEALTH] == 0
                && tags["45"].GetValue<int>() == card[GameTag.DURABILITY]) tags.Remove("45");
            return node.ToJsonString();
        }
        return line;
    }));
}
