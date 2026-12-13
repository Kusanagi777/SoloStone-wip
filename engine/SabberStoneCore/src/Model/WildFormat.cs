using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Enums;

namespace SabberStoneCore.Model.RandomPools
{
    // Not in the closed snapshot schema's namespace list: read-only data and derived lists, never serialized.
    /// <summary>
    /// The Wild format (data/formats/wild-v1.json, embedded): every planned older set in release order, which of them are
    /// opened, and the engine's Wild legality and Wild random pool members derived from it. A card is Wild-legal when it is
    /// collectible and implemented, and it is in today's Standard or its set is always Wild or opened; never when it is a
    /// wave card (<see cref="AddedCards"/>) of a set that is not opened, on the neverWild list, or of an ignored set.
    /// Nothing here runs from the <see cref="Cards"/> static initializer.
    /// </summary>
    public static class WildFormat
    {
        public const int SchemaVersion = 1;
        private const string Resource = "SabberStoneCore.Resources.WildFormatV1.json";

        public sealed class Exclusion
        {
            public string CardId { get; }
            public string Reason { get; }
            public string Source { get; }
            internal Exclusion(string cardId, string reason, string source) { CardId = cardId; Reason = reason; Source = source; }
        }

        /// <summary>
        /// A card a set's pack holds although its <see cref="Card.Set"/> is another set: a card retail moved to an always-Wild
        /// set (Hall of Fame) and back into its own set's packs. The optional "include" rows of a set, each with a source.
        /// </summary>
        public sealed class Inclusion
        {
            public string CardId { get; }
            public string Reason { get; }
            public string Source { get; }
            internal Inclusion(string cardId, string reason, string source) { CardId = cardId; Reason = reason; Source = source; }
        }

        public sealed class Set
        {
            public string Name { get; }
            public int SetId { get; }
            public int Wave { get; }
            /// <summary>True for a set sold as a pack, false for a craft-only set, null while that is an open question.</summary>
            public bool? Pack { get; }
            /// <summary>The data file's flag (a harness override is not included; see <see cref="IsOpened"/>).</summary>
            public bool Opened { get; }
            public string PackPoolSha256 { get; }
            public IReadOnlyList<Exclusion> Exclusions { get; }
            /// <summary>Cards of another (always-Wild) set that this set's pack holds; empty when the row has no "include".</summary>
            public IReadOnlyList<Inclusion> Includes { get; }
            internal Set(string name, int setId, int wave, bool? pack, bool opened, string packPoolSha256, Exclusion[] exclusions,
                Inclusion[] includes)
            {
                Name = name; SetId = setId; Wave = wave; Pack = pack; Opened = opened; PackPoolSha256 = packPoolSha256;
                Exclusions = Array.AsReadOnly(exclusions);
                Includes = Array.AsReadOnly(includes);
            }
        }

        private sealed class Document
        {
            internal string Hash;
            internal IReadOnlyDictionary<int, string> AlwaysWild, Ignored;
            internal IReadOnlyDictionary<string, string> NeverWild;
            internal IReadOnlyList<Set> Sets;
        }

        private static readonly Lazy<Document> Data = new Lazy<Document>(() =>
        {
            using (var stream = typeof(WildFormat).Assembly.GetManifestResourceStream(Resource))
            {
                if (stream == null) throw new InvalidDataException("Missing Wild format data");
                using (var buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    return Parse(buffer.ToArray());
                }
            }
        });

        private static readonly object OverrideLock = new object();
        private static string[] _openedOverride;
        private static bool _poolBuilt;

        /// <summary>SHA-256 (lowercase hex) of the embedded file's bytes.</summary>
        public static string Hash => Data.Value.Hash;
        public static IReadOnlyList<Set> Sets => Data.Value.Sets;
        /// <summary>Sets whose cards are always Wild (set id to name): Basic, Classic, Hall of Fame, Legacy.</summary>
        public static IReadOnlyDictionary<int, string> AlwaysWildSets => Data.Value.AlwaysWild;
        /// <summary>Sets in no format, no pack and not ownable (set id to name).</summary>
        public static IReadOnlyDictionary<int, string> IgnoredSets => Data.Value.Ignored;
        /// <summary>Cards never Wild-legal, with their reasons.</summary>
        public static IReadOnlyDictionary<string, string> NeverWild => Data.Value.NeverWild;

        /// <summary>The opened set names (the file's, plus a harness override), sorted ordinal and comma-joined.</summary>
        public static string OpenedKey => string.Join(",", OpenedNames());

        private static IEnumerable<string> OpenedNames()
        {
            var opened = Sets.Where(s => s.Opened).Select(s => s.Name);
            var extra = _openedOverride;
            if (extra != null) opened = opened.Concat(extra);
            return opened.Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal);
        }

        /// <summary>
        /// Harness only: treats these planned sets as opened too, on top of the file's. Allowed once per process and only before
        /// the first Wild pool is built; anything else throws.
        /// </summary>
        internal static void OverrideOpenedForHarness(IEnumerable<string> setNames)
        {
            if (setNames == null) throw new ArgumentNullException(nameof(setNames));
            var names = setNames.ToArray();
            foreach (var name in names)
                if (!Sets.Any(s => s.Name == name)) throw new ArgumentException("Not a planned Wild set: " + name, nameof(setNames));
            lock (OverrideLock)
            {
                if (_openedOverride != null) throw new InvalidOperationException("The Wild opened sets were already overridden in this process.");
                if (_poolBuilt) throw new InvalidOperationException("A Wild pool was already built in this process.");
                _openedOverride = names.Distinct(StringComparer.Ordinal).ToArray();
            }
        }

        public static bool IsOpened(int setId)
        {
            var set = Sets.FirstOrDefault(s => s.SetId == setId);
            if (set == null) return false;
            var extra = _openedOverride;
            return set.Opened || extra != null && extra.Contains(set.Name);
        }

        public static bool IsWildLegal(Card card)
        {
            if (!DeckCard(card)) return false;
            var data = Data.Value;
            int setId = (int)card.Set;
            if (data.Ignored.ContainsKey(setId) || data.NeverWild.ContainsKey(card.Id)) return false;
            bool opened = IsOpened(setId);
            if (AddedCards.Contains(card.Id) && !opened) return false;
            return opened || data.AlwaysWild.ContainsKey(setId) || OfflinePoolPolicy.Load().IsStandard(card);
        }

        /// <summary>A wave card (<see cref="AddedCards"/>) whose set is opened.</summary>
        public static bool Lifts(Card card) => card != null && AddedCards.Contains(card.Id) && IsOpened((int)card.Set);

        /// <summary>
        /// The set's collectible, implemented cards that are not neverWild, ordered by dbfId. Wave cards only when the set
        /// lifts them (it is opened), or with <paramref name="ignoreOpened"/>.
        /// </summary>
        public static IReadOnlyList<Card> SetCards(int setId, bool ignoreOpened = false)
        {
            var data = Data.Value;
            if (data.Ignored.ContainsKey(setId)) return Array.Empty<Card>();
            bool opened = ignoreOpened || IsOpened(setId);
            return Array.AsReadOnly(Cards.All
                .Where(c => (int)c.Set == setId && DeckCard(c) && !data.NeverWild.ContainsKey(c.Id) && (opened || !AddedCards.Contains(c.Id)))
                .OrderBy(c => c.AssetId).ToArray());
        }

        /// <summary>
        /// A planned set's pack pool, whether or not it is opened: its cards as if opened (<see cref="SetCards"/> with every
        /// wave card of the set), minus FREE rarity and the set's exclusions, plus its includes. Ordered ordinal by card id.
        /// An include must be a collectible, implemented, non-FREE deck card of an always-Wild set other than this one, and
        /// neither a wave card nor neverWild, so it is Wild-legal whatever is opened; anything else throws.
        /// </summary>
        public static IReadOnlyList<Card> PackCards(string setName)
        {
            var set = Sets.FirstOrDefault(s => s.Name == setName) ?? throw new ArgumentException("Not a planned Wild set: " + setName, nameof(setName));
            return PackCards(set);
        }

        internal static IReadOnlyList<Card> PackCards(Set set)
        {
            var excluded = new HashSet<string>(set.Exclusions.Select(e => e.CardId), StringComparer.Ordinal);
            var data = Data.Value;
            var included = set.Includes.Select(row =>
            {
                Card card = Cards.All.FirstOrDefault(c => c.Id == row.CardId);
                if (card == null || !DeckCard(card) || card.Rarity == Rarity.FREE || (int)card.Set == set.SetId
                    || !data.AlwaysWild.ContainsKey((int)card.Set) || data.NeverWild.ContainsKey(card.Id) || AddedCards.Contains(card.Id))
                    throw new InvalidDataException("Invalid Wild pack include: " + set.Name + " " + row.CardId);
                return card;
            }).ToArray();
            return Array.AsReadOnly(SetCards(set.SetId, ignoreOpened: true)
                .Where(c => c.Rarity != Rarity.FREE && !excluded.Contains(c.Id))
                .Concat(included)
                .OrderBy(c => c.Id, StringComparer.Ordinal).ToArray());
        }

        /// <summary>SHA-256 (lowercase hex) over "id:RARITY\n" lines, ordinal by card id.</summary>
        public static string PackPoolSha256(IEnumerable<Card> pool)
        {
            if (pool == null) throw new ArgumentNullException(nameof(pool));
            var text = new StringBuilder();
            foreach (var card in pool.OrderBy(c => c.Id, StringComparer.Ordinal))
                text.Append(card.Id).Append(':').Append(card.Rarity.ToString()).Append('\n');
            return Sha256(Encoding.UTF8.GetBytes(text.ToString()));
        }

        private static readonly ConditionalWeakTable<OfflinePoolManifest, ConcurrentDictionary<string, IReadOnlyList<OfflinePoolPolicy.Member>>> Members =
            new ConditionalWeakTable<OfflinePoolManifest, ConcurrentDictionary<string, IReadOnlyList<OfflinePoolPolicy.Member>>>();

        /// <summary>
        /// The Wild-legal cards outside Standard, as pool members built from the engine cards
        /// (<see cref="OfflinePoolPolicy.Member.FromCard"/>), ordered by dbfId. Cached per manifest and <see cref="OpenedKey"/>.
        /// A card of today's Standard enters a Wild pool only as a Standard member of <paramref name="manifest"/>, so a Standard
        /// card the pinned catalog leaves out of generation stays out of Wild generation too.
        /// </summary>
        public static IReadOnlyList<OfflinePoolPolicy.Member> WildMembers(OfflinePoolManifest manifest)
        {
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            lock (OverrideLock) _poolBuilt = true;
            var byKey = Members.GetValue(manifest, _ => new ConcurrentDictionary<string, IReadOnlyList<OfflinePoolPolicy.Member>>(StringComparer.Ordinal));
            return byKey.GetOrAdd(OpenedKey, _ =>
            {
                var standard = new HashSet<int>(manifest.Standard.Select(m => m.DbfId));
                var policy = OfflinePoolPolicy.Load();
                return Array.AsReadOnly(Cards.All.Where(c => !standard.Contains(c.AssetId) && !policy.IsStandard(c) && IsWildLegal(c))
                    .OrderBy(c => c.AssetId).Select(c => OfflinePoolPolicy.Member.FromCard(c, SetName((int)c.Set))).ToArray());
            });
        }

        // The planned or always-Wild set's name in this file; a Standard set's name from the active meta.
        internal static string SetName(int setId)
        {
            var data = Data.Value;
            var set = data.Sets.FirstOrDefault(s => s.SetId == setId);
            if (set != null) return set.Name;
            if (data.AlwaysWild.TryGetValue(setId, out string name)) return name;
            return Enum.IsDefined(typeof(CardSet), setId) ? ((CardSet)setId).ToString() : setId.ToString(CultureInfo.InvariantCulture);
        }

        // A collectible, implemented deck card: hero portraits (a HERO card without a cost, such as HERO_01) are not.
        internal static bool DeckCard(Card card) => card != null && card.Collectible && card.Implemented
            && !(card.Type == CardType.HERO && card[GameTag.COST] == 0);

        internal static string Sha256(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
        }

        // Closed-schema reader for this file's keys only: strings (escapes \" and \\ only), integers, true/false/null,
        // arrays and objects. An unknown or duplicate key, or a wrong type, throws InvalidDataException.
        private static Document Parse(byte[] bytes)
        {
            var root = ReadObject(bytes, "Wild format file");
            Keys(root, "file", "schemaVersion", "alwaysWild", "ignored", "neverWild", "sets");
            if (Int(root, "schemaVersion") != SchemaVersion) throw new InvalidDataException("Unsupported Wild format schema");
            var alwaysWild = NamedSets(ArrayOf(root, "alwaysWild"), "alwaysWild");
            var ignored = NamedSets(ArrayOf(root, "ignored"), "ignored");
            var neverWild = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var row in Objects(ArrayOf(root, "neverWild"), "neverWild"))
            {
                Keys(row, "neverWild", "id", "reason");
                string id = Text(row, "id");
                if (neverWild.ContainsKey(id)) throw new InvalidDataException("Duplicate neverWild card: " + id);
                neverWild.Add(id, Text(row, "reason"));
            }
            var sets = new List<Set>();
            foreach (var row in Objects(ArrayOf(root, "sets"), "sets"))
            {
                Keys(row, "sets", new[] { "include" }, "name", "id", "wave", "pack", "opened", "exclusions", "packPoolSha256");
                string name = Text(row, "name");
                int id = Int(row, "id"), wave = Int(row, "wave");
                if (id <= 0 || wave <= 0) throw new InvalidDataException("Invalid Wild set id or wave: " + name);
                bool? pack = row["pack"] == null ? (bool?)null : Bool(row, "pack");
                bool opened = Bool(row, "opened");
                string hash = row["packPoolSha256"] == null ? null : Text(row, "packPoolSha256");
                if (pack == null && opened) throw new InvalidDataException("An opened Wild set needs a pack decision: " + name);
                if (hash != null && (hash.Length != 64 || hash.Any(c => !(c >= '0' && c <= '9' || c >= 'a' && c <= 'f'))))
                    throw new InvalidDataException("Invalid pack pool hash: " + name);
                if (hash != null && pack != true) throw new InvalidDataException("A pack pool hash on a set without a pack: " + name);
                if (opened && pack == true && hash == null) throw new InvalidDataException("An opened pack set needs its pack pool hash: " + name);
                var exclusions = new List<Exclusion>();
                foreach (var e in Objects(ArrayOf(row, "exclusions"), "exclusions"))
                {
                    Keys(e, "exclusions", "cardId", "reason", "source");
                    var exclusion = new Exclusion(Text(e, "cardId"), Text(e, "reason"), Text(e, "source"));
                    if (exclusions.Any(x => x.CardId == exclusion.CardId)) throw new InvalidDataException("Duplicate exclusion: " + exclusion.CardId);
                    exclusions.Add(exclusion);
                }
                var includes = new List<Inclusion>();
                if (row.ContainsKey("include"))
                {
                    if (pack != true) throw new InvalidDataException("A pack include on a set without a pack: " + name);
                    foreach (var e in Objects(ArrayOf(row, "include"), "include"))
                    {
                        Keys(e, "include", "cardId", "reason", "source");
                        var inclusion = new Inclusion(Text(e, "cardId"), Text(e, "reason"), Text(e, "source"));
                        if (includes.Any(x => x.CardId == inclusion.CardId) || exclusions.Any(x => x.CardId == inclusion.CardId))
                            throw new InvalidDataException("Duplicate or excluded include: " + inclusion.CardId);
                        includes.Add(inclusion);
                    }
                }
                sets.Add(new Set(name, id, wave, pack, opened, hash, exclusions.ToArray(), includes.ToArray()));
            }
            if (sets.Count == 0 || sets.Select(s => s.Name).Distinct(StringComparer.Ordinal).Count() != sets.Count ||
                sets.Select(s => s.SetId).Distinct().Count() != sets.Count)
                throw new InvalidDataException("Duplicate or missing Wild sets");
            if (sets.Any(s => ignored.ContainsKey(s.SetId) || ignored.ContainsValue(s.Name)) ||
                alwaysWild.Keys.Any(ignored.ContainsKey) || alwaysWild.Values.Any(ignored.ContainsValue))
                throw new InvalidDataException("An ignored set is also a Wild set");
            foreach (var pair in alwaysWild)
            {
                var planned = sets.FirstOrDefault(s => s.Name == pair.Value || s.SetId == pair.Key);
                if (planned != null && (planned.Name != pair.Value || planned.SetId != pair.Key))
                    throw new InvalidDataException("Conflicting Wild set identity: " + pair.Value);
            }
            return new Document {
                Hash = Sha256(bytes),
                AlwaysWild = new ReadOnlyDictionary<int, string>(alwaysWild),
                Ignored = new ReadOnlyDictionary<int, string>(ignored),
                NeverWild = new ReadOnlyDictionary<string, string>(neverWild),
                Sets = Array.AsReadOnly(sets.ToArray())
            };
        }

        /// <summary>
        /// Reads a data file of the closed schema below (strict UTF-8, one top-level object); <paramref name="label"/> names the
        /// file in the error. Shared with <see cref="CombinedUniverse"/>'s exclusion list.
        /// </summary>
        internal static Dictionary<string, object> ReadObject(byte[] bytes, string label)
        {
            var reader = new Reader(new UTF8Encoding(false, true).GetString(bytes), label);
            var root = reader.Object();
            reader.End();
            return root;
        }

        private static Dictionary<int, string> NamedSets(List<object> rows, string label)
        {
            var result = new Dictionary<int, string>();
            foreach (var row in Objects(rows, label))
            {
                Keys(row, label, "name", "id");
                string name = Text(row, "name");
                int id = Int(row, "id");
                if (id <= 0 || result.ContainsKey(id) || result.ContainsValue(name)) throw new InvalidDataException("Duplicate or invalid " + label + " set: " + name);
                result.Add(id, name);
            }
            return result;
        }

        internal static void Keys(Dictionary<string, object> row, string label, params string[] keys) => Keys(row, label, Array.Empty<string>(), keys);

        // Every required key must be present; an optional key may be.
        private static void Keys(Dictionary<string, object> row, string label, string[] optional, params string[] keys)
        {
            foreach (var key in row.Keys) if (!keys.Contains(key) && !optional.Contains(key)) throw new InvalidDataException("Unknown " + label + " key: " + key);
            foreach (var key in keys) if (!row.ContainsKey(key)) throw new InvalidDataException("Missing " + label + " key: " + key);
        }

        internal static IEnumerable<Dictionary<string, object>> Objects(List<object> rows, string label) =>
            rows.Select(r => r as Dictionary<string, object> ?? throw new InvalidDataException("Expected objects in " + label));

        private static T Value<T>(Dictionary<string, object> row, string key, string type) =>
            row[key] is T value ? value : throw new InvalidDataException("Expected " + type + " for " + key);
        internal static List<object> ArrayOf(Dictionary<string, object> row, string key) => Value<List<object>>(row, key, "an array");
        internal static int Int(Dictionary<string, object> row, string key) => Value<int>(row, key, "an integer");
        private static bool Bool(Dictionary<string, object> row, string key) => Value<bool>(row, key, "true or false");
        internal static string Text(Dictionary<string, object> row, string key)
        {
            string text = Value<string>(row, key, "a string");
            if (string.IsNullOrWhiteSpace(text)) throw new InvalidDataException("Empty " + key);
            return text;
        }

        private sealed class Reader
        {
            private readonly string _json, _label;
            private int _at;
            internal Reader(string json, string label) { _json = json; _label = label; }

            internal void End()
            {
                SkipSpace();
                if (_at != _json.Length) throw Bad("trailing data");
            }

            internal Dictionary<string, object> Object()
            {
                Expect('{');
                var result = new Dictionary<string, object>(StringComparer.Ordinal);
                SkipSpace();
                if (Peek() == '}') { _at++; return result; }
                do
                {
                    SkipSpace();
                    string key = Str();
                    Expect(':');
                    if (result.ContainsKey(key)) throw Bad("duplicate key " + key);
                    result.Add(key, Value());
                } while (Next('}'));
                return result;
            }

            private object Value()
            {
                SkipSpace();
                char c = Peek();
                if (c == '{') return Object();
                if (c == '[')
                {
                    _at++;
                    var list = new List<object>();
                    SkipSpace();
                    if (Peek() == ']') { _at++; return list; }
                    do list.Add(Value()); while (Next(']'));
                    return list;
                }
                if (c == '"') return Str();
                if (Word("true")) return true;
                if (Word("false")) return false;
                if (Word("null")) return null;
                return Int();
            }

            private bool Word(string word)
            {
                if (string.CompareOrdinal(_json, _at, word, 0, word.Length) != 0) return false;
                _at += word.Length;
                return true;
            }

            private bool Next(char close)
            {
                SkipSpace();
                char c = Peek();
                _at++;
                if (c == ',') return true;
                if (c == close) return false;
                throw Bad("expected , or " + close);
            }

            private void Expect(char c)
            {
                SkipSpace();
                if (Peek() != c) throw Bad("expected " + c);
                _at++;
            }

            private char Peek()
            {
                if (_at >= _json.Length) throw Bad("unexpected end");
                return _json[_at];
            }

            private void SkipSpace()
            {
                while (_at < _json.Length && (_json[_at] == ' ' || _json[_at] == '\n' || _json[_at] == '\r' || _json[_at] == '\t')) _at++;
            }

            private int Int()
            {
                bool negative = Peek() == '-';
                if (negative) _at++;
                int start = _at;
                long value = 0;
                while (_at < _json.Length && _json[_at] >= '0' && _json[_at] <= '9')
                {
                    value = value * 10 + (_json[_at++] - '0');
                    if (value > 1L + int.MaxValue) throw Bad("integer out of range");
                }
                if (_at == start) throw Bad("expected a value");
                value = negative ? -value : value;
                if (value > int.MaxValue || value < int.MinValue) throw Bad("integer out of range");
                return (int)value;
            }

            private string Str()
            {
                Expect('"');
                var result = new StringBuilder();
                while (true)
                {
                    char c = Peek();
                    _at++;
                    if (c == '"') return result.ToString();
                    if (c < ' ') throw Bad("control character in string");
                    if (c != '\\') { result.Append(c); continue; }
                    c = Peek();
                    _at++;
                    if (c != '"' && c != '\\') throw Bad("unsupported escape");
                    result.Append(c);
                }
            }

            private InvalidDataException Bad(string message) => new InvalidDataException("Invalid " + _label + " at " + _at + ": " + message);
        }
    }
}
