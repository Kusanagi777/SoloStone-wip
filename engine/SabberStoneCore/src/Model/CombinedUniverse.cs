using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Identity;

namespace SabberStoneCore.Model.RandomPools
{
    // Not in the closed snapshot schema's namespace list: read-only data and derived lists, never serialized.
    /// <summary>
    /// The combined universe of the Dungeon Run's Wild ruleset (combined Wild run design D1): every collectible, implemented deck
    /// card the wave gate admits (<see cref="WaveGate.Implemented"/>) whose set is one of the Wild format's planned sets, opened or
    /// not, an always-Wild set or today's Standard, and that is neither of an ignored set (the hidden Core copies, the Classic
    /// format's copies) nor on the neverWild list nor on the exclusion list (data/dungeon-run/wild-exclusions-v1.json, embedded:
    /// cards the exposure sweep saw fault, design D6). <see cref="WildFormat"/>'s data decides the sets, so the universe does not
    /// move when the Wild format opens a set. The run layer adds the legacy combined pool's own cards on top (plugin
    /// DungeonRunUniverse): this engine cannot see the run data. Nothing here runs from the <see cref="Cards"/> static initializer.
    /// </summary>
    public static class CombinedUniverse
    {
        public const int ExclusionsSchemaVersion = 1;
        private const string ExclusionsResource = "SabberStoneCore.Resources.WildExclusionsV1.json";

        /// <summary>The <see cref="Reason(Card)"/> codes, each short and stable (tools and tests read them).</summary>
        public const string Missing = "missing", NotDeckCard = "not-deck-card", IgnoredSet = "ignored-set", NeverWild = "never-wild",
            OtherSet = "other-set", WaveGated = "wave-gate", Excluded = "excluded";

        /// <summary>A card the exposure sweep keeps out of the universe, with its reason and evidence.</summary>
        public sealed class Exclusion
        {
            public string CardId { get; }
            public string Reason { get; }
            public string Evidence { get; }
            internal Exclusion(string cardId, string reason, string evidence) { CardId = cardId; Reason = reason; Evidence = evidence; }
        }

        private sealed class ExclusionList
        {
            internal string Hash;
            internal IReadOnlyDictionary<string, Exclusion> ById;
        }

        private static readonly Lazy<ExclusionList> Exclusions = new Lazy<ExclusionList>(() =>
        {
            using (var stream = typeof(CombinedUniverse).Assembly.GetManifestResourceStream(ExclusionsResource))
            {
                if (stream == null) throw new InvalidDataException("Missing Wild exclusion list");
                using (var buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    return ParseExclusions(buffer.ToArray());
                }
            }
        });

        private static readonly Lazy<string> KeyValue = new Lazy<string>(() =>
            "combined-v1:" + WildFormat.Sha256(Encoding.UTF8.GetBytes(WildFormat.Hash + "\n" + Exclusions.Value.Hash + "\n"
                + OfflinePoolPolicy.Load().ActiveMetaId)).Substring(0, 16));

        private static readonly Lazy<IReadOnlyList<Card>> AllCards = new Lazy<IReadOnlyList<Card>>(() =>
            Array.AsReadOnly(Cards.All.Where(Allows).GroupBy(c => c.Identity).Select(g => g.OrderBy(c => c.AssetId).First())
                .OrderBy(c => c.AssetId).ToArray()));

        /// <summary>
        /// Changes whenever the universe can change (the Wild format file, the exclusion list or the active meta): a cache key for
        /// pools built from it, as <see cref="WildFormat.OpenedKey"/> is for the Wild pool.
        /// </summary>
        public static string Key => KeyValue.Value;

        /// <summary>The exclusion list's rows by card id.</summary>
        public static IReadOnlyDictionary<string, Exclusion> ExcludedCards => Exclusions.Value.ById;

        /// <summary>SHA-256 (lowercase hex) of the embedded exclusion list's bytes.</summary>
        public static string ExclusionsHash => Exclusions.Value.Hash;

        public static bool IsExcluded(string id) => id != null && Exclusions.Value.ById.ContainsKey(id);

        public static bool Allows(Card card) => Reason(card) == null;

        public static bool Allows(string id) => Reason(Find(id)) == null;

        /// <summary>
        /// Null when <paramref name="card"/> is in the universe, else the first failing check as a stable code: <see cref="Missing"/>,
        /// <see cref="NotDeckCard"/> (not collectible, not implemented, or a hero portrait), <see cref="IgnoredSet"/>,
        /// <see cref="NeverWild"/>, <see cref="OtherSet"/> (a set that is neither planned, always Wild nor Standard),
        /// <see cref="WaveGated"/> (<see cref="WaveGate.Holds"/>) or <see cref="Excluded"/>.
        /// </summary>
        public static string Reason(Card card)
        {
            if (card == null) return Missing;
            if (!WildFormat.DeckCard(card)) return NotDeckCard;
            int setId = (int)card.Set;
            if (WildFormat.IgnoredSets.ContainsKey(setId)) return IgnoredSet;
            if (WildFormat.NeverWild.ContainsKey(card.Id)) return NeverWild;
            if (!WildFormat.Sets.Any(s => s.SetId == setId) && !WildFormat.AlwaysWildSets.ContainsKey(setId)
                && !OfflinePoolPolicy.Load().IsStandard(card))
                return OtherSet;
            if (!WaveGate.Implemented(card)) return WaveGated;
            if (IsExcluded(card.Id)) return Excluded;
            return null;
        }

        /// <summary>
        /// Every card of the universe once per card identity (<see cref="Card.Identity"/>: a reprint and its original are one card,
        /// #225; the lowest dbfId of the group stands for it), ordered by dbfId. <see cref="Allows(Card)"/> admits every print.
        /// </summary>
        public static IReadOnlyList<Card> All => AllCards.Value;

        private static readonly ConditionalWeakTable<OfflinePoolManifest, ConcurrentDictionary<string, IReadOnlyList<OfflinePoolPolicy.Member>>> Extras =
            new ConditionalWeakTable<OfflinePoolManifest, ConcurrentDictionary<string, IReadOnlyList<OfflinePoolPolicy.Member>>>();

        /// <summary>
        /// The combined random pool's members on top of <paramref name="manifest"/>'s Standard members (<see cref="StandardMembers"/>):
        /// the cards of <see cref="All"/> whose identity no Standard member holds, as pool members built from the engine cards
        /// (<see cref="OfflinePoolPolicy.Member.FromCard"/>), ordered by dbfId. As in <see cref="WildFormat.WildMembers"/>, a card of
        /// today's Standard enters only as a Standard member of the manifest. Cached per manifest and <see cref="Key"/>.
        /// </summary>
        public static IReadOnlyList<OfflinePoolPolicy.Member> ExtraMembers(OfflinePoolManifest manifest)
        {
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            var byKey = Extras.GetValue(manifest, _ => new ConcurrentDictionary<string, IReadOnlyList<OfflinePoolPolicy.Member>>(StringComparer.Ordinal));
            return byKey.GetOrAdd(Key, _ =>
            {
                var standard = new HashSet<int>(manifest.Standard.Select(m => CardIdentity.Of(m.DbfId)));
                var policy = OfflinePoolPolicy.Load();
                return Array.AsReadOnly(All.Where(c => !standard.Contains(c.Identity) && !policy.IsStandard(c))
                    .Select(c => OfflinePoolPolicy.Member.FromCard(c, WildFormat.SetName((int)c.Set))).ToArray());
            });
        }

        /// <summary><paramref name="manifest"/>'s Standard members less the exclusion list, in manifest order.</summary>
        public static IEnumerable<OfflinePoolPolicy.Member> StandardMembers(OfflinePoolManifest manifest)
        {
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            return manifest.Standard.Where(m => !IsExcluded(m.CardId));
        }

        private static Card Find(string id)
        {
            if (id == null) return null;
            try { return Cards.FromId(id); } catch (Exception) { return null; }
        }

        // {schemaVersion, generatedBy, cards: [{id, reason, evidence}]}: the closed reader of WildFormat; an unknown or duplicate
        // key, a wrong type, an empty text or a card listed twice throws InvalidDataException.
        private static ExclusionList ParseExclusions(byte[] bytes)
        {
            const string label = "Wild exclusion list";
            var root = WildFormat.ReadObject(bytes, label);
            WildFormat.Keys(root, label, "schemaVersion", "generatedBy", "cards");
            if (WildFormat.Int(root, "schemaVersion") != ExclusionsSchemaVersion) throw new InvalidDataException("Unsupported Wild exclusion list schema");
            WildFormat.Text(root, "generatedBy");
            var byId = new Dictionary<string, Exclusion>(StringComparer.Ordinal);
            foreach (var row in WildFormat.Objects(WildFormat.ArrayOf(root, "cards"), "cards"))
            {
                WildFormat.Keys(row, "cards", "id", "reason", "evidence");
                var exclusion = new Exclusion(WildFormat.Text(row, "id"), WildFormat.Text(row, "reason"), WildFormat.Text(row, "evidence"));
                if (byId.ContainsKey(exclusion.CardId)) throw new InvalidDataException("Duplicate Wild exclusion: " + exclusion.CardId);
                byId.Add(exclusion.CardId, exclusion);
            }
            return new ExclusionList { Hash = WildFormat.Sha256(bytes), ById = new ReadOnlyDictionary<string, Exclusion>(byId) };
        }
    }
}
