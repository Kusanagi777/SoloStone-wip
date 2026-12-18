using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.RandomPools;

namespace SabberStoneCore.Model
{
    // Not in the closed snapshot schema's namespace list: read-only data and derived lists, never serialized. A game carries only
    // its point id (GameConfig.RewindPoint); era printings are ordinary scoped card definitions.
    /// <summary>
    /// Standard rewind (data/formats/rewind-v1.json, embedded; built by tools/rewind/make_rewind.py): every moment Standard
    /// changed from 2016-04-26 to 2026-10-20, each a <see cref="Point"/> with the card sets, mini-sets and core cards legal at
    /// that moment, and dated card numbers (cost, attack, health, durability) for era printings.
    /// <para>Legality (<see cref="IsLegal(Card, Point)"/>): a collectible, implemented deck card, not a Classic-format VAN_ copy
    /// and not on WildFormat's neverWild list, that is in one of the point's sets (a mini-set card, tag 1824, only once its
    /// mini-set is out), or in the point's core: before 2021 Basic and Classic less the cards in the Hall of Fame by that
    /// date (and Classic cards added later), from 2021 that year's Core list, matched by card identity so any printing of a
    /// listed card counts. An event card (set 1941) while the set of its id prefix is legal. Death Knight cards only from 2022-12-06. Nothing changes the active meta, packs or the shop.</para>
    /// <para>A game with <see cref="Config.GameConfig.RewindPoint"/> set and the Standard pool draws its generated cards from
    /// <see cref="Members"/>, and every entity it creates gets the era printing of its card (<see cref="ForGame"/>, called from
    /// Entity.FromCard). Behaviour and text are never rewound: only those four numbers.</para>
    /// </summary>
    public static class RewindFormat
    {
        public const int SchemaVersion = 1;
        private const string Resource = "SabberStoneCore.Resources.RewindFormatV1.json";
        private static readonly GameTag[] EraTags = { GameTag.COST, GameTag.ATK, GameTag.HEALTH, GameTag.DURABILITY };
        private const int Vanilla = 1646, CoreModern = 1637, HallOfFame = 4;

        public sealed class Point
        {
            public string Id { get; }
            public string Label { get; }
            /// <summary>yyyy-MM-dd.</summary>
            public string Date { get; }
            public string Year { get; }
            public string Event { get; }
            /// <summary>The card sets legal at this point, without the core.</summary>
            public IReadOnlyList<int> Sets { get; }
            /// <summary>Parent set ids whose mini-set is out at this point.</summary>
            public IReadOnlyList<int> MiniSets { get; }
            /// <summary>"classic" (Basic + Classic), a core list id such as "2022-hydra", or "current" (CORE_MODERN).</summary>
            public string Core { get; }
            public IReadOnlyList<string> HallOfFameOut { get; }
            public IReadOnlyList<string> HallOfFameIn { get; }
            /// <summary>Data gaps the generator found for this point (empty when none).</summary>
            public IReadOnlyList<string> Flags { get; }
            internal Point(string id, string label, string date, string year, string evt, int[] sets, int[] minis, string core,
                string[] hofOut, string[] hofIn, string[] flags)
            {
                Id = id; Label = label; Date = date; Year = year; Event = evt; Core = core;
                Sets = Array.AsReadOnly(sets); MiniSets = Array.AsReadOnly(minis);
                HallOfFameOut = Array.AsReadOnly(hofOut); HallOfFameIn = Array.AsReadOnly(hofIn); Flags = Array.AsReadOnly(flags);
            }
            public override string ToString() => Label;
        }

        /// <summary>One dated number change: from the research file or from <see cref="RetailBalance"/>.</summary>
        public sealed class EraEntry
        {
            public string CardId { get; }
            public GameTag Tag { get; }
            public string Date { get; }
            public int Before { get; }
            public int After { get; }
            public string Source { get; }
            internal EraEntry(string cardId, GameTag tag, string date, int before, int after, string source)
            { CardId = cardId; Tag = tag; Date = date; Before = before; After = after; Source = source; }
        }

        private sealed class CoreList
        {
            internal string Id;
            internal List<string[]> Cards = new List<string[]>();
            internal List<(string Date, string[] Remove, List<string[]> Add)> Changes = new List<(string, string[], List<string[]>)>();
            internal string[] Unmapped, Flags;
        }

        private sealed class Document
        {
            internal string Hash;
            internal int MiniSetTag;
            internal string DeathKnightFrom;
            internal HashSet<int> ClassicSets;
            internal Dictionary<string, (string Date, int Home)> HallOfFame;
            internal Dictionary<string, string> ClassicRemoved, ClassicAdded;
            internal Dictionary<string, int> EventHome;
            internal Dictionary<string, CoreList> CoreLists;
            internal IReadOnlyList<Point> Points;
            internal Dictionary<(string, GameTag), EraEntry[]> Era;
            internal IReadOnlyList<EraEntry> EraEntries;
            internal int SkippedEra;
        }

        private static readonly Lazy<Document> Data = new Lazy<Document>(() =>
        {
            using (var stream = typeof(RewindFormat).Assembly.GetManifestResourceStream(Resource))
            {
                if (stream == null) throw new InvalidDataException("Missing Standard rewind data");
                using (var buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    return Parse(buffer.ToArray());
                }
            }
        });

        /// <summary>SHA-256 (lowercase hex) of the embedded file.</summary>
        public static string Hash => Data.Value.Hash;
        /// <summary>Every rewind point, oldest first.</summary>
        public static IReadOnlyList<Point> Points => Data.Value.Points;
        /// <summary>Every era number entry the engine applies (research and retail), by card, tag and date.</summary>
        public static IReadOnlyList<EraEntry> EraEntries => Data.Value.EraEntries;
        /// <summary>Card/tag groups left out at load because their last value is not the card's current value.</summary>
        public static int SkippedEraGroups => Data.Value.SkippedEra;

        /// <summary>
        /// The host's chosen point (the plugin's "Standard rewind" setting); null is today's Standard. Read by hosts and data
        /// layers (deck legality, NPC deck choice) through <see cref="IsLegalNow"/>; a game uses only its own
        /// <see cref="Config.GameConfig.RewindPoint"/>, never this.
        /// </summary>
        public static Point Current { get; set; }

        public static Point Find(string id) => id == null ? null : Points.FirstOrDefault(p => p.Id == id);

        /// <summary>The point's core list's names that did not map to an engine card, and its data flags (core lists only).</summary>
        public static IReadOnlyList<string> CoreGaps(Point point)
        {
            if (point == null || !Data.Value.CoreLists.TryGetValue(point.Core, out var list)) return Array.Empty<string>();
            return Array.AsReadOnly(list.Flags.Concat(list.Unmapped).ToArray());
        }

        /// <summary>Standard legality at <see cref="Current"/>; with no point, null (the caller keeps today's rule).</summary>
        public static bool? IsLegalNow(Card card) => Current == null ? (bool?)null : IsLegal(card, Current);

        public static bool IsLegal(Card card, string pointId) =>
            IsLegal(card, Find(pointId) ?? throw new ArgumentException("Unknown rewind point: " + pointId, nameof(pointId)));

        private static readonly ConcurrentDictionary<string, (HashSet<string> Ids, HashSet<int> Identities)> CoreCache =
            new ConcurrentDictionary<string, (HashSet<string>, HashSet<int>)>(StringComparer.Ordinal);

        public static bool IsLegal(Card card, Point point)
        {
            if (point == null) throw new ArgumentNullException(nameof(point));
            // A Fabled companion (not collectible) goes with its Fabled card: a deck that may hold the card holds its bundle.
            string fabled = card == null ? null : SabberStoneCore.Actions.FabledRules.FabledOf(card.Id);
            if (fabled != null) return IsLegal(Cards.FromId(fabled), point);
            if (!WildFormat.DeckCard(card) || card.Id.StartsWith("VAN_", StringComparison.Ordinal) || (int)card.Set == Vanilla
                || WildFormat.NeverWild.ContainsKey(card.Id)) return false;
            var data = Data.Value;
            if (card.Class == CardClass.DEATHKNIGHT && string.CompareOrdinal(point.Date, data.DeathKnightFrom) < 0) return false;
            int set = (int)card.Set;
            if (point.Sets.Contains(set))
                return card[(GameTag)data.MiniSetTag] == 0 || point.MiniSets.Contains(set);
            // An event card (set 1941) while the set of its id prefix is legal.
            if (data.EventHome.TryGetValue(card.Id, out int home)) return point.Sets.Contains(home);
            return InCore(card, point);
        }

        private static bool InCore(Card card, Point point)
        {
            var data = Data.Value;
            int set = (int)card.Set;
            if (point.Core == "classic")
            {
                if (data.ClassicAdded.TryGetValue(card.Id, out string added)) return string.CompareOrdinal(added, point.Date) <= 0;
                if (data.ClassicSets.Contains(set))
                    return !(data.ClassicRemoved.TryGetValue(card.Id, out string removed) && string.CompareOrdinal(removed, point.Date) <= 0);
                if (set == HallOfFame && data.HallOfFame.TryGetValue(card.Id, out var hof))
                    return string.CompareOrdinal(hof.Date, point.Date) > 0 && (hof.Home == 0 || point.Sets.Contains(hof.Home));
                return false;
            }
            var core = CoreSet(point);
            return core.Ids.Contains(card.Id) || core.Identities.Contains(card.Identity);
        }

        // The ids and identities of the point's core (list years: every printing the list names, after the year's changes up
        // to the point; "current": CORE_MODERN).
        private static (HashSet<string> Ids, HashSet<int> Identities) CoreSet(Point point) => CoreCache.GetOrAdd(point.Id, _ =>
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var group in CoreGroups(point)) foreach (var id in group) ids.Add(id);
            var identities = new HashSet<int>();
            foreach (var id in ids)
            {
                Card card;
                try { card = Cards.FromId(id); } catch (KeyNotFoundException) { continue; }
                identities.Add(card.Identity);
            }
            return (ids, identities);
        });

        // The point's core as groups of printings of one card, preferred printing first.
        private static IEnumerable<string[]> CoreGroups(Point point)
        {
            var data = Data.Value;
            if (point.Core == "current" || !data.CoreLists.TryGetValue(point.Core, out var list) || list.Cards.Count == 0)
                return Cards.All.Where(c => (int)c.Set == CoreModern && c.Collectible).OrderBy(c => c.Id, StringComparer.Ordinal)
                    .Select(c => new[] { c.Id }).ToArray();
            var groups = new List<string[]>(list.Cards);
            foreach (var change in list.Changes)
            {
                if (string.CompareOrdinal(change.Date, point.Date) > 0) continue;
                var removed = new HashSet<string>(change.Remove, StringComparer.Ordinal);
                groups = groups.Where(g => !g.Any(removed.Contains)).Concat(change.Add).ToList();
            }
            return groups;
        }

        /// <summary>Is any card of this set legal at the point (the deck builder's set filters)?</summary>
        public static bool IsSetStandard(int setId, Point point)
        {
            if (point == null) throw new ArgumentNullException(nameof(point));
            if (point.Sets.Contains(setId)) return true;
            if (point.Core == "classic") return Data.Value.ClassicSets.Contains(setId);
            return setId == CoreModern;
        }

        private static readonly ConcurrentDictionary<string, IReadOnlyList<Card>> LegalCache =
            new ConcurrentDictionary<string, IReadOnlyList<Card>>(StringComparer.Ordinal);

        /// <summary>
        /// The point's legal cards, one printing per card identity (a core card's preferred implemented printing first),
        /// ordered by dbfId. The cards a deck may hold are wider (<see cref="IsLegal(Card, Point)"/> accepts every printing).
        /// </summary>
        public static IReadOnlyList<Card> LegalCards(Point point)
        {
            if (point == null) throw new ArgumentNullException(nameof(point));
            return LegalCache.GetOrAdd(point.Id, _ =>
            {
                var chosen = new Dictionary<int, Card>();
                if (point.Core != "classic")
                    foreach (var group in CoreGroups(point))
                        foreach (var id in group)
                        {
                            Card card;
                            try { card = Cards.FromId(id); } catch (KeyNotFoundException) { continue; }
                            if (!IsLegal(card, point) || !Generatable(card)) continue;
                            if (!chosen.ContainsKey(card.Identity)) chosen.Add(card.Identity, card);
                            break;
                        }
                foreach (var card in Cards.All.OrderBy(c => c.AssetId))
                {
                    if (chosen.ContainsKey(card.Identity) || !card.Collectible || !Generatable(card) || !IsLegal(card, point)) continue;
                    // Core printings are chosen above; outside them a card counts once, at its lowest dbfId.
                    if (point.Core != "classic" && !point.Sets.Contains((int)card.Set) && !Data.Value.EventHome.ContainsKey(card.Id)) continue;
                    chosen.Add(card.Identity, card);
                }
                return Array.AsReadOnly(chosen.Values.OrderBy(c => c.AssetId).ToArray());
            });
        }

        // A wave card (AddedCards) of a Wild set that is not opened stays out of generation, like WildFormat's pool, unless
        // today's Standard has it.
        private static bool Generatable(Card card) =>
            !AddedCards.Contains(card.Id) || WildFormat.Lifts(card) || OfflinePoolPolicy.Load().IsStandard(card);

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<OfflinePoolManifest, ConcurrentDictionary<string, IReadOnlyList<OfflinePoolPolicy.Member>>> MemberCache =
            new System.Runtime.CompilerServices.ConditionalWeakTable<OfflinePoolManifest, ConcurrentDictionary<string, IReadOnlyList<OfflinePoolPolicy.Member>>>();

        /// <summary>
        /// The point's random pool members, ordered by dbfId: the manifest's own Standard member when the card is in it and has
        /// no era printing at the point, else a member built from the era printing (so cost filters read era costs).
        /// </summary>
        public static IReadOnlyList<OfflinePoolPolicy.Member> Members(OfflinePoolManifest manifest, Point point)
        {
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (point == null) throw new ArgumentNullException(nameof(point));
            var byPoint = MemberCache.GetValue(manifest, _ => new ConcurrentDictionary<string, IReadOnlyList<OfflinePoolPolicy.Member>>(StringComparer.Ordinal));
            return byPoint.GetOrAdd(point.Id, _ =>
            {
                var standard = new Dictionary<int, OfflinePoolPolicy.Member>();
                foreach (var m in manifest.Standard) if (!standard.ContainsKey(m.DbfId)) standard.Add(m.DbfId, m);
                return Array.AsReadOnly(LegalCards(point).Select(card =>
                {
                    var era = EraCard(point, card);
                    return ReferenceEquals(era, card) && standard.TryGetValue(card.AssetId, out var member) ? member
                        : OfflinePoolPolicy.Member.FromCard(era, WildFormat.SetName((int)card.Set));
                }).ToArray());
            });
        }

        /// <summary>The card's value of an era tag at the point: the Before of its first change dated after the point, else null
        /// (the current value).</summary>
        public static int? EraValue(Card card, GameTag tag, Point point)
        {
            if (card == null || point == null || !Data.Value.Era.TryGetValue((card.Id, tag), out var entries)) return null;
            foreach (var e in entries) if (string.CompareOrdinal(e.Date, point.Date) > 0) return e.Before;
            return null;
        }

        private static readonly ConcurrentDictionary<(string, string), Card> EraCache = new ConcurrentDictionary<(string, string), Card>();

        /// <summary>The card as printed at the point: a scoped copy with the era cost, attack, health and durability, or the card
        /// itself when none differs. One copy per point and card, shared by every game of that point.</summary>
        public static Card EraCard(Point point, Card card)
        {
            if (point == null || card == null) return card;
            var data = Data.Value;
            if (!EraTags.Any(t => data.Era.ContainsKey((card.Id, t)))) return card;
            if (!Cards.IsRegistered(card)) return card;
            return EraCache.GetOrAdd((point.Id, card.Id), _ =>
            {
                Card result = card;
                foreach (var tag in EraTags)
                {
                    int? value = EraValue(card, tag, point);
                    if (value == null || value == (card.Tags.TryGetValue(tag, out int now) ? now : 0)) continue;
                    if (ReferenceEquals(result, card)) result = card.Clone();
                    Set(result, tag, value.Value);
                }
                return result;
            });
        }

        // RetailBalance's setters: the printed property and its tag together.
        private static void Set(Card card, GameTag tag, int value)
        {
            switch (tag)
            {
                case GameTag.COST: card.SetPrintedCost(value); return;
                case GameTag.ATK: card.SetPrintedStats(value, card.Health); return;
                default:
                    card.SetPrintedHealth(value);
                    if (tag == GameTag.DURABILITY || card.Type == CardType.WEAPON) card.Tags[GameTag.DURABILITY] = value;
                    return;
            }
        }

        /// <summary>Entity.FromCard's hook: the era printing of a registry card in a game with a rewind point; any other card
        /// (no point, a generated or scoped printing, a Classic match) unchanged.</summary>
        internal static Card ForGame(Game game, Card card)
        {
            string id = game?.RewindPoint;
            if (id == null || card == null || game.FormatType == FormatType.FT_CLASSIC) return card;
            return EraCard(Find(id), card);
        }

        // Closed-schema reader (WildFormat's): an unknown or duplicate key, or a wrong type, throws InvalidDataException.
        private static Document Parse(byte[] bytes)
        {
            var root = WildFormat.ReadObject(bytes, "Standard rewind file");
            WildFormat.Keys(root, "file", "schemaVersion", "sources", "generatedFrom", "miniSetTag", "deathKnightFrom", "classicCore",
                "eventCards", "coreLists", "points", "eraStats");
            if (WildFormat.Int(root, "schemaVersion") != SchemaVersion) throw new InvalidDataException("Unsupported Standard rewind schema");
            var doc = new Document
            {
                Hash = WildFormat.Sha256(bytes),
                MiniSetTag = WildFormat.Int(root, "miniSetTag"),
                DeathKnightFrom = WildFormat.Text(root, "deathKnightFrom"),
            };
            var classic = Obj(root, "classicCore");
            WildFormat.Keys(classic, "classicCore", "sets", "hallOfFame", "removed", "added");
            doc.ClassicSets = new HashSet<int>(Ints(WildFormat.ArrayOf(classic, "sets")));
            doc.HallOfFame = new Dictionary<string, (string, int)>(StringComparer.Ordinal);
            foreach (var row in WildFormat.Objects(WildFormat.ArrayOf(classic, "hallOfFame"), "hallOfFame"))
            {
                WildFormat.Keys(row, "hallOfFame", "id", "date", "home");
                doc.HallOfFame.Add(WildFormat.Text(row, "id"), (WildFormat.Text(row, "date"), WildFormat.Int(row, "home")));
            }
            doc.ClassicRemoved = Dated(WildFormat.ArrayOf(classic, "removed"), "removed");
            doc.ClassicAdded = Dated(WildFormat.ArrayOf(classic, "added"), "added");
            doc.EventHome = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var row in WildFormat.Objects(WildFormat.ArrayOf(root, "eventCards"), "eventCards"))
            {
                WildFormat.Keys(row, "eventCards", "id", "home");
                doc.EventHome.Add(WildFormat.Text(row, "id"), WildFormat.Int(row, "home"));
            }
            doc.CoreLists = new Dictionary<string, CoreList>(StringComparer.Ordinal);
            foreach (var row in WildFormat.Objects(WildFormat.ArrayOf(root, "coreLists"), "coreLists"))
            {
                WildFormat.Keys(row, "coreLists", "id", "source", "flags", "cards", "unmapped", "changes");
                var list = new CoreList { Id = WildFormat.Text(row, "id"), Flags = Strings(WildFormat.ArrayOf(row, "flags")),
                    Unmapped = Strings(WildFormat.ArrayOf(row, "unmapped")) };
                foreach (var group in WildFormat.ArrayOf(row, "cards")) list.Cards.Add(Strings((List<object>)group));
                foreach (var change in WildFormat.Objects(WildFormat.ArrayOf(row, "changes"), "changes"))
                {
                    WildFormat.Keys(change, "changes", "date", "remove", "add");
                    list.Changes.Add((WildFormat.Text(change, "date"), Strings(WildFormat.ArrayOf(change, "remove")),
                        WildFormat.ArrayOf(change, "add").Select(g => Strings((List<object>)g)).ToList()));
                }
                doc.CoreLists.Add(list.Id, list);
            }
            var points = new List<Point>();
            foreach (var row in WildFormat.Objects(WildFormat.ArrayOf(root, "points"), "points"))
            {
                WildFormat.Keys(row, "points", "id", "label", "date", "year", "event", "sets", "miniSets", "core", "hallOfFameOut",
                    "hallOfFameIn", "flags");
                string core = WildFormat.Text(row, "core");
                if (core != "classic" && core != "current" && !doc.CoreLists.ContainsKey(core))
                    throw new InvalidDataException("Unknown rewind core: " + core);
                points.Add(new Point(WildFormat.Text(row, "id"), WildFormat.Text(row, "label"), WildFormat.Text(row, "date"),
                    WildFormat.Text(row, "year"), WildFormat.Text(row, "event"), Ints(WildFormat.ArrayOf(row, "sets")),
                    Ints(WildFormat.ArrayOf(row, "miniSets")), core, Strings(WildFormat.ArrayOf(row, "hallOfFameOut")),
                    Strings(WildFormat.ArrayOf(row, "hallOfFameIn")), Strings(WildFormat.ArrayOf(row, "flags"))));
            }
            if (points.Count == 0 || points.Select(p => p.Id).Distinct(StringComparer.Ordinal).Count() != points.Count)
                throw new InvalidDataException("Duplicate or missing rewind points");
            for (int i = 1; i < points.Count; i++)
                if (string.CompareOrdinal(points[i - 1].Date, points[i].Date) >= 0) throw new InvalidDataException("Rewind points out of order");
            doc.Points = Array.AsReadOnly(points.ToArray());

            var all = new List<EraEntry>();
            foreach (var row in WildFormat.Objects(WildFormat.ArrayOf(root, "eraStats"), "eraStats"))
            {
                WildFormat.Keys(row, "eraStats", "id", "tag", "date", "before", "after");
                var tag = (GameTag)WildFormat.Int(row, "tag");
                if (!EraTags.Contains(tag)) throw new InvalidDataException("Unsupported era tag: " + tag);
                all.Add(new EraEntry(WildFormat.Text(row, "id"), tag, WildFormat.Text(row, "date"), WildFormat.Int(row, "before"),
                    WildFormat.Int(row, "after"), "research"));
            }
            foreach (var e in RetailBalance.Entries)
                if (EraTags.Contains(e.Tag) && e.Before.HasValue && e.After.HasValue)
                    all.Add(new EraEntry(e.CardId, e.Tag, e.Date, e.Before.Value, e.After.Value, "retail " + e.Patch));
            doc.Era = new Dictionary<(string, GameTag), EraEntry[]>();
            var kept = new List<EraEntry>();
            foreach (var group in all.GroupBy(e => (e.CardId, e.Tag)))
            {
                var entries = group.OrderBy(e => e.Date, StringComparer.Ordinal).ToArray();
                Card card;
                try { card = Cards.FromId(group.Key.CardId); } catch (KeyNotFoundException) { doc.SkippedEra++; continue; }
                int current = card.Tags.TryGetValue(group.Key.Tag, out int v) ? v : 0;
                // The last change must end at the card's current value, or the numbers belong to another printing or patch.
                if (entries[entries.Length - 1].After != current) { doc.SkippedEra++; continue; }
                doc.Era.Add(group.Key, entries);
                kept.AddRange(entries);
            }
            doc.EraEntries = Array.AsReadOnly(kept.OrderBy(e => e.CardId, StringComparer.Ordinal).ThenBy(e => (int)e.Tag)
                .ThenBy(e => e.Date, StringComparer.Ordinal).ToArray());
            return doc;
        }

        private static Dictionary<string, object> Obj(Dictionary<string, object> row, string key) =>
            row[key] as Dictionary<string, object> ?? throw new InvalidDataException("Expected an object for " + key);

        private static Dictionary<string, string> Dated(List<object> rows, string label)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var row in WildFormat.Objects(rows, label))
            {
                WildFormat.Keys(row, label, "id", "date");
                result.Add(WildFormat.Text(row, "id"), WildFormat.Text(row, "date"));
            }
            return result;
        }

        private static int[] Ints(List<object> values) =>
            values.Select(v => v is int i ? i : throw new InvalidDataException("Expected integers")).ToArray();

        private static string[] Strings(List<object> values) =>
            values.Select(v => v as string ?? throw new InvalidDataException("Expected strings")).ToArray();
    }
}
