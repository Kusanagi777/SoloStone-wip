using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using EngineCard = SabberStoneCore.Model.Card;

public sealed class FairPackCounters
{
    public int PacksOpened;
    public int PacksSinceLegendary;
    public int PacksSinceEpic;
    public bool FirstLegendaryReceived;
    public FairPackCounters Copy() => (FairPackCounters)MemberwiseClone();
}

public sealed class FairPackDraw
{
    public List<string> CardIds;
    public List<int> Premiums;
    public FairPackCounters After;
}

public static class FairPackRules
{
    public const int RuleVersion = 2;
    public const string Classic = "CLASSIC";
    public const string Wild = "WILD";
    // Use the installed alternate Classic pack art for the legacy inventory stack.
    internal const int LegacyBoosterId = 23;
    public const string Standard = "STANDARD";
    public const string Legacy = "LEGACY";
    // Pack rolls are deterministic and a pending pack is re-generated from its seed and sequence when a profile is validated,
    // so the data behind a rule version must never change silently. ManifestHash pins the embedded eligibility file;
    // SignatureHashV2 pins the set of Signature-capable cards that rule 2 draws from. If either has to change, add a new
    // RuleVersion instead of editing the hash.
    public const string SignatureHashV2 = "123334e1e60aef43b02fc32de5e240c48d017f21ce0bd3ed712cea0a2500aa25";
    public const string ManifestHash = "7ce9533f2bd8ae14d49eec7d392a9224db134bdf592a027da80caf8838dc0611";

    // Calibration v1: per-slot integer weights / 1e9, including hard pity in measured rates.
    internal const int LegendaryWeight = 9505953, EpicWeight = 41688853, RareWeight = 200000000;
    internal const int WeightTotal = 1000000000;
    internal const int GoldenCommonWeight = 15000000, GoldenRareWeight = 20000000,
        GoldenEpicWeight = 50000000, GoldenLegendaryWeight = 120000000, SignatureWeight = 166666667;
    private static readonly Lazy<PackCatalogue> Catalogue = new Lazy<PackCatalogue>(() => {
#if ENGINE_SOURCE
        var policy = OfflinePoolPolicy.Load();
        return LoadCatalogue(policy.ActiveMetaId, policy.PackEligibleSets, policy.NewestSet);
#else
        throw new InvalidOperationException("Fair packs require the source engine's offline pool policy.");
#endif
    });
    public static string MetaHash => Catalogue.Value.MetaHash;
    public static IReadOnlyList<string> PackTypes => ClassicCompatibility.Enabled ? Catalogue.Value.PackTypes : Catalogue.Value.PackTypes.Where(t => t != Classic).ToArray();
    internal static IEnumerable<string> StoredPackTypes => Catalogue.Value.PackTypes.Union(new[] { Classic, Wild });
    internal static bool KnownStoredType(string type) => type == Classic || type == Wild || IsKnown(type);
    public static string NewestSet => Catalogue.Value.NewestSet;
    // A Wild type (every planned set with a pack) stays known whether or not its set is opened, so saves holding its packs load.
    public static bool IsKnown(string packType) => (packType != Classic || ClassicCompatibility.Enabled) && Catalogue.Value.IsKnown(packType)
        || IsWildType(packType);
    public static int CurrentWildPoolVersion => Catalogue.Value.CurrentWildPoolVersion;
    public static IReadOnlyList<string> WildAdmittedIds => Catalogue.Value.WildAdmittedIds;
    public static bool IsWildAdmitted(string cardId) => Catalogue.Value.IsWildAdmitted(cardId);
    internal static bool HasWildPoolVersion(int poolVersion) => Catalogue.Value.HasWildPoolVersion(poolVersion);
    internal static IEnumerable<IReadOnlyList<EngineCard>> HistoricalWildPools(string cardId) => Catalogue.Value.HistoricalWildPools(cardId);

    // Pinned Assembly-CSharp.dll BoosterDbId enum, carried by the generated policy catalogue. A Wild type's booster is resolved
    // at runtime from the player's client (RegisterRuntimeBoosters); one without a resolved booster throws.
    public static int NativeBoosterId(string packType)
    {
        if (!IsWildType(packType)) return Catalogue.Value.NativeBoosterId(packType);
        if (TryNativeBoosterId(packType, out int id)) return id;
        throw new InvalidOperationException("No booster resolved for Wild pack type " + packType + ".");
    }

    public static bool TryNativeBoosterId(string packType, out int id)
    {
        id = 0;
        if (IsWildType(packType)) {
            var map = runtimeBoosters;
            return map != null && map.TryGetValue(packType, out id);
        }
        if (!Catalogue.Value.IsKnown(packType)) return false;
        id = Catalogue.Value.NativeBoosterId(packType);
        return true;
    }

    // Wild packs (Task W0.4). Planned = every set of the Wild format with pack: true, in release order; Wild = the opened ones.
    // Both are process constants: the opened sets come from the embedded data (plus a harness override set at start).
    private static readonly Lazy<WildTypes> WildSets = new Lazy<WildTypes>(LoadWildTypes);
    public static IReadOnlyList<string> PlannedWildPackTypes => WildSets.Value.Planned;
    public static IReadOnlyList<string> WildPackTypes => WildSets.Value.Opened;
    // [Legacy] + PackTypes + WildPackTypes: every type a native pack stack can show.
    public static IReadOnlyList<string> AllPackTypes => WildSets.Value.All;
    public static bool IsWildType(string packType) => packType != null && WildSets.Value.PlannedSet.Contains(packType);
    // A pack the player can open now: Legacy, a Standard type, or an opened Wild type whose booster this client resolved.
    public static bool IsOpenable(string packType) => packType == Legacy || PackTypes.Contains(packType)
        || (WildPackTypes.Contains(packType) && TryNativeBoosterId(packType, out _));

    private static volatile IReadOnlyDictionary<string, int> runtimeBoosters;
    private static readonly object BoosterLock = new object();
    // Once per process, after the client's booster table loaded: the Wild types whose booster was found (W0.5).
    public static void RegisterRuntimeBoosters(IReadOnlyDictionary<string, int> map)
    {
        if (map == null) throw new ArgumentNullException(nameof(map));
        var copy = new Dictionary<string, int>(StringComparer.Ordinal);
        var reserved = new HashSet<int>(new[] { Legacy }.Concat(PackTypes).Select(type => Catalogue.Value.NativeBoosterId(type)));
        foreach (var pair in map)
        {
            if (!IsWildType(pair.Key)) throw new ArgumentException("Not a planned Wild pack type: " + pair.Key, nameof(map));
            if (pair.Value <= 0 || reserved.Contains(pair.Value) || copy.ContainsValue(pair.Value))
                throw new ArgumentException("Invalid or shared Wild booster id for " + pair.Key, nameof(map));
            copy.Add(pair.Key, pair.Value);
        }
        lock (BoosterLock)
        {
            if (runtimeBoosters != null) throw new InvalidOperationException("Wild boosters were already registered in this process.");
            runtimeBoosters = new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(copy);
        }
    }

    private sealed class WildTypes
    {
        internal IReadOnlyList<string> Planned, Opened, All;
        internal HashSet<string> PlannedSet;
    }

    private static WildTypes LoadWildTypes()
    {
#if ENGINE_SOURCE
        var sets = SabberStoneCore.Model.RandomPools.WildFormat.Sets.Where(set => set.Pack == true).ToArray();
        var planned = sets.Select(set => set.Name).ToArray();
        // A Wild type shares the pack ledger with Standard's: its name must never be a Standard or Legacy type.
        if (planned.Any(type => type == Legacy || type == Standard || Catalogue.Value.IsKnown(type)))
            throw new InvalidOperationException("A Wild pack type collides with a Standard pack type.");
        var opened = sets.Where(set => SabberStoneCore.Model.RandomPools.WildFormat.IsOpened(set.SetId)).Select(set => set.Name).ToArray();
        return new WildTypes { Planned = Array.AsReadOnly(planned), Opened = Array.AsReadOnly(opened),
            All = Array.AsReadOnly(new[] { Legacy }.Concat(PackTypes).Concat(opened).ToArray()),
            PlannedSet = new HashSet<string>(planned, StringComparer.Ordinal) };
#else
        throw new InvalidOperationException("Wild packs require the source engine's Wild format.");
#endif
    }

    private static readonly ConcurrentDictionary<string, Pool> WildPools = new ConcurrentDictionary<string, Pool>(StringComparer.Ordinal);

    // A Wild type's pool: WildFormat.PackCards. An opened set's pool must match its pinned hash, because a pending pack is
    // re-generated from its seed; a correction needs a new pack rule version.
    private static Pool WildPool(string type)
    {
        return WildPools.GetOrAdd(type, _ => {
#if ENGINE_SOURCE
            var set = SabberStoneCore.Model.RandomPools.WildFormat.Sets.Single(row => row.Name == type);
            var cards = SabberStoneCore.Model.RandomPools.WildFormat.PackCards(type);
            if (set.PackPoolSha256 != null && SabberStoneCore.Model.RandomPools.WildFormat.PackPoolSha256(cards) != set.PackPoolSha256)
                throw new InvalidOperationException("Wild pack pool hash mismatch: " + type);
            return new Pool(cards);
#else
            throw new InvalidOperationException("Wild packs require the source engine's Wild format.");
#endif
        });
    }

    public static IReadOnlyList<EngineCard> Eligible(string packType, int ruleVersion) => GetPool(packType, ruleVersion).Cards;
    public static IReadOnlyList<EngineCard> Eligible(string packType, int ruleVersion, int poolVersion) => GetPool(packType, ruleVersion, poolVersion).Cards;

    public static FairPackDraw Generate(string packType, int ruleVersion, ulong packSeed, long packSequence,
        FairPackCounters before, Func<string, int> acquired, int poolVersion = 0)
    {
        if (packSequence < 0) throw new ArgumentOutOfRangeException(nameof(packSequence));
        if (before == null) throw new ArgumentNullException(nameof(before));
        if (acquired == null) throw new ArgumentNullException(nameof(acquired));
        if (before.PacksOpened < 0 || before.PacksOpened == int.MaxValue
            || before.PacksSinceLegendary < 0 || before.PacksSinceLegendary > 39 || before.PacksSinceLegendary > before.PacksOpened
            || before.PacksSinceEpic < 0 || before.PacksSinceEpic > 9 || before.PacksSinceEpic > before.PacksOpened
            || (!before.FirstLegendaryReceived && (before.PacksOpened > 9 || before.PacksSinceLegendary != before.PacksOpened))
            || (before.FirstLegendaryReceived && before.PacksSinceLegendary >= before.PacksOpened))
            throw new ArgumentException("Invalid fair-pack counters.", nameof(before));
        Pool pool = GetPool(packType, ruleVersion, poolVersion);
        var rng = new PackRandom(packSeed, packSequence, packType);
        var rarities = new Rarity[5];
        // Roll every rarity before card identity: collection history cannot affect rarity RNG consumption.
        for (int i = 0; i < rarities.Length; i++)
        {
            int roll = rng.Below(WeightTotal);
            rarities[i] = roll < LegendaryWeight ? Rarity.LEGENDARY
                : roll < LegendaryWeight + EpicWeight ? Rarity.EPIC
                : i == 0 || roll < LegendaryWeight + EpicWeight + RareWeight ? Rarity.RARE : Rarity.COMMON;
        }
        if ((before.PacksSinceLegendary == 39 || (!before.FirstLegendaryReceived && before.PacksOpened == 9))
            && !rarities.Contains(Rarity.LEGENDARY)) Guarantee(rarities, Rarity.LEGENDARY);
        if (before.PacksSinceEpic == 9 && !rarities.Contains(Rarity.EPIC)) Guarantee(rarities, Rarity.EPIC);

        var result = new List<string>(5);
        var candidates = new string[pool.MaxRarityCount];
        for (int slot = 0; slot < rarities.Length; slot++)
        {
            Rarity rarity = rarities[slot];
            int cap = rarity == Rarity.LEGENDARY ? 1 : 2, count = 0;
            string[] bucket = pool.ByRarity[rarity];
            foreach (string id in bucket)
            {
                int owned = acquired(id);
                if (owned < 0) throw new ArgumentOutOfRangeException(nameof(acquired), "Acquired count outside playset: " + id);
                // Copies acquired under an older rarity (an epic pair later corrected to legendary) count as a full
                // playset. This only changes draws that used to throw, so existing draws stay identical.
                owned = Math.Min(owned, cap);
                int inPack = 0;
                foreach (string drawn in result) if (drawn == id) inPack++;
                if (owned + inPack < cap) candidates[count++] = id;
            }
            if (count == 0)
            {
                foreach (string id in bucket)
                {
                    int inPack = 0;
                    foreach (string drawn in result) if (drawn == id) inPack++;
                    if (inPack < cap) candidates[count++] = id;
                }
            }
            result.Add(candidates[rng.Below(count)]);
        }
        var after = before.Copy();
        after.PacksOpened++;
        bool legendary = rarities.Contains(Rarity.LEGENDARY), epic = rarities.Contains(Rarity.EPIC);
        after.PacksSinceLegendary = legendary ? 0 : before.PacksSinceLegendary + 1;
        after.PacksSinceEpic = epic ? 0 : before.PacksSinceEpic + 1;
        after.FirstLegendaryReceived |= legendary;
        var premiums = new List<int>(5);
        var quality = new PackRandom(packSeed, packSequence, packType + ":quality-v2");
        for (int slot = 0; slot < result.Count; slot++) {
            int premium = 0;
            if (ruleVersion >= 2) {
                int roll = quality.Below(WeightTotal);
                int golden = rarities[slot] == Rarity.COMMON ? GoldenCommonWeight : rarities[slot] == Rarity.RARE ? GoldenRareWeight
                    : rarities[slot] == Rarity.EPIC ? GoldenEpicWeight : GoldenLegendaryWeight;
                int signature = rarities[slot] == Rarity.LEGENDARY && LocalCardPremium.HasPackSignature(result[slot]) ? SignatureWeight : 0;
                if (roll < signature) premium = 3;
                else if (roll < signature + (long)(WeightTotal - signature) * golden / WeightTotal) premium = 1;
            }
            premiums.Add(premium);
        }
        return new FairPackDraw { CardIds = result, Premiums = premiums, After = after };
    }

    private static void Guarantee(Rarity[] rarities, Rarity rarity)
    {
        // Replace a low rarity first; if all five are the other high rarity, four still survive.
        int slot = Array.FindIndex(rarities, r => r == Rarity.COMMON || r == Rarity.RARE);
        rarities[slot < 0 ? 0 : slot] = rarity;
    }

    // Fork Wild packs: a planned Wild set type (IsWildType) draws from its own set pool; upstream's single "WILD" type uses
    // the catalogue's Wild pool versions. A per-set Wild type has no pool version.
    private static Pool GetPool(string packType, int version, int poolVersion = 0)
    {
        if (!IsWildType(packType)) return Catalogue.Value.GetPool(packType, version, poolVersion);
        if (version < 1 || version > RuleVersion) throw new ArgumentOutOfRangeException(nameof(version), "Unknown fair-pack rule version.");
        if (poolVersion != 0) throw new ArgumentOutOfRangeException(nameof(poolVersion), "Wild set pack types require poolVersion 0.");
        return WildPool(packType);
    }

    internal sealed class PackCatalogue
    {
        internal readonly IReadOnlyList<string> PackTypes;
        internal readonly string MetaHash;
        internal readonly string NewestSet;
        internal readonly int CurrentWildPoolVersion;
        internal readonly IReadOnlyList<string> WildAdmittedIds;
        private readonly HashSet<string> wildAdmittedSet;
        private readonly Dictionary<string, Pool> pools;
        private readonly Dictionary<int, Pool> wildPools;
        private readonly Dictionary<string, object> boosters;

        internal PackCatalogue(IReadOnlyList<string> types, string newestSet, string metaHash, Dictionary<string, Pool> pools,
            Dictionary<string, object> boosters, Dictionary<int, Pool> wildPools = null, int currentWildPoolVersion = 0)
        {
            PackTypes = types; NewestSet = newestSet; MetaHash = metaHash; this.pools = pools; this.boosters = boosters;
            this.wildPools = wildPools ?? new Dictionary<int, Pool>();
            CurrentWildPoolVersion = currentWildPoolVersion;
            var admitted = currentWildPoolVersion > 0 && this.wildPools.TryGetValue(currentWildPoolVersion, out var latestWild)
                ? latestWild.Cards.Select(c => c.Id).ToArray() : Array.Empty<string>();
            WildAdmittedIds = Array.AsReadOnly(admitted);
            wildAdmittedSet = new HashSet<string>(admitted, StringComparer.Ordinal);
        }

        internal bool IsKnown(string type) => type != null && (type == Legacy || PackTypes.Contains(type));
        internal bool IsWildAdmitted(string cardId) => cardId != null && wildAdmittedSet.Contains(cardId);
        internal bool HasWildPoolVersion(int poolVersion) => wildPools.ContainsKey(poolVersion);
        internal IEnumerable<IReadOnlyList<EngineCard>> HistoricalWildPools(string cardId)
        {
            if (cardId == null) yield break;
            foreach (var pair in wildPools.OrderBy(p => p.Key))
                if (pair.Value.Cards.Any(c => c.Id == cardId))
                    yield return pair.Value.Cards;
        }
        internal int NativeBoosterId(string type)
        {
            if (!IsKnown(type)) throw new ArgumentOutOfRangeException(nameof(type), "Unknown pack type.");
            return type == Legacy ? LegacyBoosterId : Convert.ToInt32(boosters[type]);
        }
        internal IReadOnlyList<EngineCard> Eligible(string type, int version, int poolVersion = 0) => GetPool(type, version, poolVersion).Cards;
        internal Pool GetPool(string type, int version, int poolVersion = 0)
        {
            if (version < 1 || version > RuleVersion) throw new ArgumentOutOfRangeException(nameof(version), "Unknown fair-pack rule version.");
            if (type == Wild)
            {
                int effective = poolVersion == 0 ? CurrentWildPoolVersion : poolVersion;
                if (!wildPools.TryGetValue(effective, out var wildPool))
                    throw new ArgumentOutOfRangeException(nameof(poolVersion), "Unknown Wild fair-pack pool version.");
                return wildPool;
            }
            if (poolVersion != 0) throw new ArgumentOutOfRangeException(nameof(poolVersion), "Non-Wild pack types require poolVersion 0.");
            if (type == null || !pools.ContainsKey(type)) throw new ArgumentOutOfRangeException(nameof(type), "Not a fair-pack type.");
            return pools[type];
        }
    }

    internal sealed class Pool
    {
        internal readonly IReadOnlyList<EngineCard> Cards;
        internal readonly Dictionary<Rarity, string[]> ByRarity;
        internal readonly int MaxRarityCount;
        internal Pool(IEnumerable<EngineCard> cards)
        {
            Cards = Array.AsReadOnly(cards.OrderBy(c => c.Id, StringComparer.Ordinal).ToArray());
            var extras = ActiveMetaExtraCards();
            foreach (var card in Cards)
                // EVENT = 1941 in the pinned client; the engine's older enum has no named value.
                if ((int)card.Set == 1941 || extras.Contains(card.Id))
                    throw new InvalidOperationException("Pack pool contains excluded card: " + card.Id);
            ByRarity = Cards.GroupBy(c => c.Rarity).ToDictionary(g => g.Key, g => g.Select(c => c.Id).ToArray());
            foreach (Rarity r in new[] { Rarity.COMMON, Rarity.RARE, Rarity.EPIC, Rarity.LEGENDARY })
                if (!ByRarity.ContainsKey(r) || ByRarity[r].Length * (r == Rarity.LEGENDARY ? 1 : 2) < 5)
                    throw new InvalidOperationException("Pack manifest cannot fill every rarity without exceeding playset.");
            MaxRarityCount = ByRarity.Values.Max(ids => ids.Length);
        }
    }

    private static IReadOnlyList<string> ActiveMetaExtraCards()
    {
#if ENGINE_SOURCE
        return OfflinePoolPolicy.Load().ExtraCards;
#else
        throw new InvalidOperationException("Fair packs require the source engine's offline pool policy.");
#endif
    }

    private static byte[] ReadResource(string name)
    {
        using (var stream = typeof(FairPackRules).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("Embedded fair-pack resource missing: " + name))
        using (var output = new MemoryStream()) { stream.CopyTo(output); return output.ToArray(); }
    }

    internal static byte[] WithLf(byte[] bytes)
    {
        var output = new MemoryStream(bytes.Length);
        for (int i = 0; i < bytes.Length; i++)
            if (bytes[i] != (byte)'\r' || i + 1 >= bytes.Length || bytes[i + 1] != (byte)'\n') output.WriteByte(bytes[i]);
        return output.ToArray();
    }

    private static string Hash(byte[] bytes)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
    }

    internal static PackCatalogue LoadCatalogue(string metaId, IEnumerable<string> activeSets, string newestSet)
    {
        LocalCardPremium.Validate();
        // The pin is over the LF file. A build from a CRLF checkout (Git for Windows' default) embeds CRLF: hash the text with
        // LF line endings, so only a real content change fails the check.
        byte[] bytes = WithLf(ReadResource("FairPackEligibilityV1.json"));
        if (Hash(bytes) != ManifestHash) throw new InvalidOperationException("Fair-pack manifest hash mismatch.");
        var root = (Dictionary<string, object>)MiniJSON.Json.Deserialize(Encoding.UTF8.GetString(bytes));
        var sets = (Dictionary<string, object>)root["sets"];
        var boosters = (Dictionary<string, object>)root["boosters"];
        var known = ((List<object>)root["knownSets"]).Cast<string>().ToArray();
        if (Convert.ToInt32(root["ruleVersion"]) != 1 || (string)root["quality"] != "NORMAL"
            || !boosters.ContainsKey(Standard) || known.Distinct(StringComparer.Ordinal).Count() != known.Length
            || known.Any(t => !sets.ContainsKey(t) || !boosters.ContainsKey(t)))
            throw new InvalidOperationException("Fair-pack manifest metadata mismatch.");
        if (string.IsNullOrWhiteSpace(metaId) || metaId.IndexOfAny(new[] { '\r', '\n' }) >= 0 || activeSets == null)
            throw new InvalidOperationException("Fair-pack active meta requires an id and set names.");
        var active = new HashSet<string>(activeSets.Where(t => t != "CORE"), StringComparer.Ordinal);
        if (active.Count == 0) throw new InvalidOperationException("Fair-pack active meta has no expansion sets.");
        foreach (string set in active)
            if (string.IsNullOrEmpty(set) || !sets.ContainsKey(set) || !boosters.ContainsKey(set) || !known.Contains(set))
                throw new InvalidOperationException("Active set missing from pack manifest or policy: " + set);
        if (newestSet == null || !active.Contains(newestSet))
            throw new InvalidOperationException("Fair-pack newestSet must be an active expansion set.");
        var types = Array.AsReadOnly(new[] { Standard }.Concat(known.Where(active.Contains)).ToArray());
        var pools = new Dictionary<string, Pool>(StringComparer.Ordinal);
        foreach (string set in types.Skip(1))
        {
            var entry = (Dictionary<string, object>)sets[set];
            var rows = (List<object>)entry["cards"];
            var cards = new List<EngineCard>();
            foreach (Dictionary<string, object> row in rows)
            {
                string id = (string)row["id"];
                EngineCard card = Cards.FromId(id);
                if (card == null || card.Id != id || !card.Collectible || (int)card.Set != Convert.ToInt32(entry["setId"])
                    || card.Rarity.ToString() != (string)row["rarity"])
                    throw new InvalidOperationException("Pack manifest definition mismatch: " + id);
                cards.Add(card);
            }
            pools.Add(set, new Pool(cards));
        }
        pools.Add(Standard, new Pool(pools.Values.SelectMany(p => p.Cards)));
        // Canonical UTF-8: id LF, comma-separated policy-ordered expansion sets LF, newestSet LF.
        string canonicalMeta = metaId + "\n" + string.Join(",", types.Skip(1)) + "\n" + newestSet + "\n";
        var wildPools = new Dictionary<int, Pool>();
        int currentWildPoolVersion = 0;
        #if ENGINE_SOURCE
        var installed = Cards.All.Where(c => Cards.IsFormatLegal(c, SabberStoneCore.Enums.FormatType.FT_CLASSIC)).ToArray();
        var ledger = installed.Length == 0 ? SabberStoneCore.Loader.InstalledClassicDefinitions.CollectionLedger() : installed;
        var classic = ledger.Where(c => c.Rarity != Rarity.FREE &&
            c.Id != "VAN_NEW1_016" && c.Id != "VAN_EX1_062" && c.Id != "VAN_EX1_112" && c.Id != "VAN_PRO_001").ToArray();
        pools.Add(Classic, new Pool(classic));
        if (installed.Length != 0) {
            boosters[Classic] = 1;
            types = Array.AsReadOnly(types.Concat(new[] { Classic }).ToArray());
        }
        var wildRoot = (Dictionary<string, object>)MiniJSON.Json.Deserialize(Encoding.UTF8.GetString(ReadResource("FairPackWildEligibilityV1.json")));
        if (Convert.ToInt32(wildRoot["schemaVersion"]) != 1)
            throw new InvalidOperationException("Unsupported Wild fair-pack manifest schemaVersion.");
        currentWildPoolVersion = Convert.ToInt32(wildRoot["currentPoolVersion"]);
        int wildBoosterId = Convert.ToInt32(wildRoot["boosterId"]);
        var waves = ((List<object>)wildRoot["waves"]).Cast<Dictionary<string, object>>()
            .OrderBy(w => Convert.ToInt32(w["poolVersion"])).ToArray();
        if (waves.Length == 0 || Convert.ToInt32(waves[waves.Length - 1]["poolVersion"]) != currentWildPoolVersion)
            throw new InvalidOperationException("Wild fair-pack manifest waves mismatch currentPoolVersion.");
        var cumulativeWild = new List<EngineCard>();
        var seenWild = new HashSet<string>(StringComparer.Ordinal);
        int expectedWave = 1;
        foreach (var wave in waves)
        {
            int waveVersion = Convert.ToInt32(wave["poolVersion"]);
            if (waveVersion != expectedWave++)
                throw new InvalidOperationException("Wild fair-pack wave versions must be contiguous from 1.");
            foreach (string id in ((List<object>)wave["cards"]).Cast<string>())
            {
                if (!seenWild.Add(id)) throw new InvalidOperationException("Duplicate Wild fair-pack card: " + id);
                EngineCard card = Cards.FromId(id);
                if (card == null || card.Id != id || !card.Collectible || !card.Implemented
                    || card.Rarity == Rarity.FREE || OfflinePoolPolicy.Load().IsStandard(card)
                    || OfflinePoolPolicy.Load().IsUnreleasedMetaSet((int)card.Set)
                    || id.StartsWith("VAN_", StringComparison.Ordinal))
                    throw new InvalidOperationException("Invalid Wild fair-pack card: " + id);
                cumulativeWild.Add(card);
            }
            wildPools.Add(waveVersion, new Pool(cumulativeWild));
        }
        pools.Add(Wild, wildPools[currentWildPoolVersion]);
        boosters[Wild] = wildBoosterId;
        types = Array.AsReadOnly(types.Concat(new[] { Wild }).ToArray());
#endif
        return new PackCatalogue(types, newestSet, Hash(Encoding.UTF8.GetBytes(canonicalMeta)), pools, boosters, wildPools, currentWildPoolVersion);
    }

    private struct PackRandom
    {
        private ulong state;
        internal PackRandom(ulong seed, long sequence, string type)
        {
            // FNV-1a over ASCII type; SplitMix64 arithmetic is explicitly modulo 2^64.
            ulong hash = 14695981039346656037UL;
            unchecked { foreach (char c in type) { hash ^= c; hash *= 1099511628211UL; }
                state = Avalanche(seed ^ Avalanche(hash ^ Avalanche((ulong)sequence))); }
        }
        private static ulong Avalanche(ulong z)
        {
            unchecked {
                z = (z ^ (z >> 30)) * 0xbf58476d1ce4e5b9UL;
                z = (z ^ (z >> 27)) * 0x94d049bb133111ebUL;
                return z ^ (z >> 31);
            }
        }
        private ulong Next()
        {
            unchecked { return Avalanche(state += 0x9e3779b97f4a7c15UL); }
        }
        internal int Below(int bound)
        {
            if (bound <= 0) throw new InvalidOperationException("Empty pack rarity pool.");
            ulong size = (ulong)bound, threshold = unchecked(0UL - size) % size, value;
            do { value = Next(); } while (value < threshold);
            return (int)(value % size);
        }
    }
}

// Mastery uses meta capabilities; pack rule 2 pins their Signature union.
internal static class LocalCardPremium
{
    private static readonly Dictionary<string, Dictionary<string, HashSet<string>>> Metas = Load();
    private static readonly HashSet<string> PackSignatures = new HashSet<string>(SignatureCards, StringComparer.Ordinal);
    internal static IEnumerable<string> SignatureCards => Metas.Values.SelectMany(row => row["signature"]).Distinct(StringComparer.Ordinal);
    static LocalCardPremium() { ValidatePackSignatures(PackSignatures); }
    internal static bool HasPackSignature(string id) => PackSignatures.Contains(id);
    internal static void ValidatePackSignatures(IEnumerable<string> ids)
    {
        string canonical = string.Join("\n", ids.Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal)) + "\n";
        using (var sha = SHA256.Create())
            if (BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(canonical))).Replace("-", "").ToLowerInvariant() != FairPackRules.SignatureHashV2)
                throw new InvalidDataException("Fair-pack rule 2 Signature hash mismatch; a changed set requires a new pack rule version.");
    }
    internal static void Validate() { if (Metas.Count == 0) throw new InvalidDataException("Missing card mastery metas."); }
    internal static bool HasSignature(string id, string meta = null) => Supports(id, "signature", meta);
    internal static bool HasDiamond(string id, string meta) => Supports(id, "diamond", meta);
    private static bool Supports(string id, string quality, string meta)
    {
#if ENGINE_SOURCE
        meta = meta ?? OfflinePoolPolicy.Load().ActiveMetaId;
#else
        meta = meta ?? "violet-hold";
#endif
        if (!Metas.TryGetValue(meta, out var row)) throw new InvalidDataException("Unknown mastery meta.");
        return row[quality].Contains(id);
    }
    private static Dictionary<string, Dictionary<string, HashSet<string>>> Load()
    {
        using (var stream = typeof(LocalCardPremium).Assembly.GetManifestResourceStream("SoloStone.Progression.card-mastery.json")) {
            if (stream == null) throw new InvalidDataException("Missing card mastery data.");
            using (var reader = new StreamReader(stream)) {
                var root = (Dictionary<string, object>)MiniJSON.Json.Deserialize(reader.ReadToEnd());
                if (Convert.ToInt32(root["schemaVersion"]) != 1) throw new InvalidDataException("Unknown card mastery schema.");
                var metas = (Dictionary<string, object>)root["metas"];
                return metas.ToDictionary(pair => pair.Key, pair => {
                    var row = (Dictionary<string, object>)pair.Value;
                    return new[] { "signature", "diamond" }.ToDictionary(quality => quality, quality => {
                        var ids = ((List<object>)row[quality]).Cast<string>().ToArray();
                        if (ids.Any(id => id == null || id.Length == 0 || id.Length > 64
                                || !id.All(c => c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_'))
                            || ids.Distinct(StringComparer.Ordinal).Count() != ids.Length
                            || !ids.SequenceEqual(ids.OrderBy(id => id, StringComparer.Ordinal))) throw new InvalidDataException("Invalid mastery card ids.");
                        return new HashSet<string>(ids, StringComparer.Ordinal);
                    }, StringComparer.Ordinal);
                }, StringComparer.Ordinal);
            }
        }
    }
}
