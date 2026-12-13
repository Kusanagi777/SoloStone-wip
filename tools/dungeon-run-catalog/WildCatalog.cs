// The Wild catalog (combined Wild run design D3): data/dungeon-run/catalog-wild-v1.json, written by the same run as catalog-v1.json.
// It carries every catalog-v1.json entry (same id and members; weight scaled by the rule file's legacy knob) and new pool entries
// built from the rules of data/dungeon-run/reference/wild-buckets.json over the combined universe (DungeonRunUniverse: the engine's
// CombinedUniverse plus the legacy pool). A card is a candidate only when the run layer's own predicate admits it for a Wild run
// (DungeonRunAdmission.Classify with its Wild rows and DungeonRunValidator.PoolCardReason with the universe, catalog lifts); a rune-cost
// card is a Death Knight's only and goes to the rune buckets alone (a clause's "runes"; the draft keeps the deck's runes legal at offer
// time, DungeonRunRuneFit); every refused card is written with its reason. The run fails (exit 2) when a card a class can play and the admission admits
// is in no offerable Wild entry of that class (the coverage check), or when the loaded catalog does not validate.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using EngineCard = SabberStoneCore.Model.Card;

namespace DungeonRunCatalogTool
{
    /// <summary>
    /// One clause of a rule's "match": any criterion present holds (none present: every card), and every filter holds. A Death Knight
    /// rune-cost card matches a clause naming its rune signature in "runes" ("B", "F", "U", "BF", "BU", "FU", "BFU": the rune types it
    /// needs) and no other clause; a clause naming runes matches nothing else.
    /// </summary>
    internal sealed class WildClause
    {
        public HashSet<string> Runes;
        public HashSet<GameTag> Tags, RefTags, NotTags;
        public HashSet<Race> Races;
        public HashSet<int> Schools, Identities;
        public HashSet<CardType> Types, OnlyTypes;
        public HashSet<Rarity> Rarities;
        public List<Regex> Text;
        public int? MinCost, MaxCost;

        /// <summary>The rune types <paramref name="c"/> needs, "" for none ("B", "F", "U" in that order).</summary>
        public static string RuneSignature(EngineCard c) =>
            (c[GameTag.COST_BLOOD] > 0 ? "B" : "") + (c[GameTag.COST_FROST] > 0 ? "F" : "") + (c[GameTag.COST_UNHOLY] > 0 ? "U" : "");

        public bool Matches(EngineCard c, string text)
        {
            string runes = RuneSignature(c);
            if ((Runes != null) != (runes.Length > 0) || Runes != null && !Runes.Contains(runes)) return false;
            bool any = Tags != null || RefTags != null || Races != null || Schools != null || Identities != null || Types != null || Rarities != null || Text != null;
            bool hit = Tags != null && Tags.Any(t => c[t] != 0)
                || RefTags != null && RefTags.Any(t => c.RefTags.TryGetValue(t, out int v) && v != 0)
                || Races != null && c.Races.Any(Races.Contains)
                || Schools != null && Schools.Contains(c[GameTag.SPELL_SCHOOL])
                || Identities != null && Identities.Contains(c.Identity)
                || Types != null && Types.Contains(c.Type)
                || Rarities != null && Rarities.Contains(c.Rarity)
                || Text != null && Text.Any(r => r.IsMatch(text));
            if (any && !hit) return false;
            if (MinCost != null && c.Cost < MinCost) return false;
            if (MaxCost != null && c.Cost > MaxCost) return false;
            if (OnlyTypes != null && !OnlyTypes.Contains(c.Type)) return false;
            if (NotTags != null && NotTags.Any(t => c[t] != 0)) return false;
            return true;
        }
    }

    /// <summary>One bucket rule of wild-buckets.json.</summary>
    internal sealed class WildRule
    {
        public string Id, Label, Broader, Scope = "both";
        public List<string> Themes = new List<string>();
        public bool MixNeutral, Distinct, MergeOnly;
        /// <summary>The fewest cards of an entry of its own (sizes.min unless the rule's "min" is smaller: a build-around such as Odd &amp; Even).</summary>
        public int? Min;
        public List<WildClause> Match = new List<WildClause>();
        public bool Matches(EngineCard c, string text) => Match.Any(m => m.Matches(c, text));
        public bool For(string owner) => owner == WildCatalogStep.Neutral ? Scope != "class" : Scope != "neutral";
    }

    internal static class WildCatalogStep
    {
        internal const string Neutral = "NEUTRAL";
        /// <summary>The provenance adventure of a rule-built entry (DungeonRun.SourceTag shows it as "SoloStone").</summary>
        internal const string WildAdventure = "SoloStone-wild";
        private const string FallbackKey = "\u0001fallback";
        private static readonly string[] ClassOrder =
            { "DEATHKNIGHT", "DEMONHUNTER", "DRUID", "HUNTER", "MAGE", "PALADIN", "PRIEST", "ROGUE", "SHAMAN", "WARLOCK", "WARRIOR" };

        private sealed class Band { public string Key, Label; public int Min, Max; }
        private sealed class Era { public int Year; public HashSet<int> Sets; public int From = int.MaxValue, To = int.MinValue; public bool Holds(int set) => Sets?.Contains(set) == true || set >= From && set <= To; }

        // ------------------------------------------------------------------ the rule file
        private static int min, split, maxLabel, legacyWeight, neutralWeight;
        private static double legacyShare;
        private static List<Band> bands;
        private static List<Era> eras;
        private static WildRule fallback;
        private static List<WildRule> rules;

        private static HashSet<T> Set<T>(JsonElement clause, string key, Func<string, T> parse)
        {
            if (!clause.TryGetProperty(key, out var list)) return null;
            return new HashSet<T>(list.EnumerateArray().Select(e => parse(e.ValueKind == JsonValueKind.Number ? e.GetInt32().ToString(CultureInfo.InvariantCulture) : e.GetString())));
        }

        private static T Enum<T>(string name, string what) where T : struct =>
            System.Enum.TryParse(name, false, out T v) && System.Enum.IsDefined(typeof(T), v) ? v : throw new InvalidDataException($"wild-buckets.json: unknown {what} {name}");

        private static void LoadRules(JsonElement root)
        {
            if (root.GetProperty("schemaVersion").GetInt32() != 1) throw new InvalidDataException("wild-buckets.json: unsupported schemaVersion");
            var sizes = root.GetProperty("sizes");
            min = sizes.GetProperty("min").GetInt32(); split = sizes.GetProperty("split").GetInt32(); maxLabel = sizes.GetProperty("maxLabel").GetInt32();
            var w = root.GetProperty("weights");
            legacyWeight = w.GetProperty("legacy").GetInt32(); neutralWeight = w.GetProperty("neutral").GetInt32(); legacyShare = w.GetProperty("legacyShare").GetDouble();
            if (min < 3 || split <= min || legacyWeight < 1 || neutralWeight < 1 || legacyShare <= 0 || legacyShare >= 1) throw new InvalidDataException("wild-buckets.json: bad sizes or weights");
            bands = root.GetProperty("bands").EnumerateArray().Select(b => new Band
            {
                Key = b.GetProperty("key").GetString(), Label = b.GetProperty("label").GetString(), Min = b.GetProperty("min").GetInt32(), Max = b.GetProperty("max").GetInt32(),
            }).ToList();
            eras = root.GetProperty("eras").EnumerateArray().Select(e => new Era
            {
                Year = e.GetProperty("year").GetInt32(),
                Sets = e.TryGetProperty("sets", out var sets) ? new HashSet<int>(sets.EnumerateArray().Select(x => x.GetInt32())) : null,
                From = e.TryGetProperty("fromSet", out var f) ? f.GetInt32() : int.MaxValue,
                To = e.TryGetProperty("toSet", out var t) ? t.GetInt32() : int.MinValue,
            }).ToList();
            var aliases = root.GetProperty("tagAliases").EnumerateObject().ToDictionary(p => p.Name, p => (GameTag)p.Value.GetInt32(), StringComparer.Ordinal);
            GameTag Tag(string name) => aliases.TryGetValue(name, out var t) ? t : Enum<GameTag>(name, "tag");
            var fb = root.GetProperty("fallback");
            fallback = new WildRule { Id = fb.GetProperty("id").GetString(), Label = fb.GetProperty("label").GetString(), MergeOnly = true,
                Themes = fb.GetProperty("themes").EnumerateArray().Select(x => x.GetString()).ToList() };
            rules = new List<WildRule>();
            foreach (var r in root.GetProperty("rules").EnumerateArray())
            {
                var rule = new WildRule
                {
                    Id = r.GetProperty("id").GetString(), Label = r.GetProperty("label").GetString(),
                    Themes = r.GetProperty("themes").EnumerateArray().Select(x => x.GetString()).ToList(),
                    Broader = r.TryGetProperty("broader", out var b) ? b.GetString() : null,
                    Scope = r.TryGetProperty("scope", out var sc) ? sc.GetString() : "both",
                    MixNeutral = r.TryGetProperty("mixNeutral", out var mx) && mx.GetBoolean(),
                    Distinct = r.TryGetProperty("distinct", out var ds) && ds.GetBoolean(),
                    MergeOnly = r.TryGetProperty("mergeOnly", out var mo) && mo.GetBoolean(),
                    Min = r.TryGetProperty("min", out var rmin) ? rmin.GetInt32() : (int?)null,
                };
                if (rule.Min is int ruleMin && (ruleMin < 3 || ruleMin > min)) throw new InvalidDataException($"wild-buckets.json: rule {rule.Id} has min {ruleMin}, expected 3 to sizes.min");
                if (rule.Themes.Count == 0) throw new InvalidDataException($"wild-buckets.json: rule {rule.Id} has no themes");
                if (rule.Scope != "both" && rule.Scope != "class" && rule.Scope != "neutral") throw new InvalidDataException($"wild-buckets.json: rule {rule.Id} has scope {rule.Scope}");
                if (r.TryGetProperty("match", out var match))
                    foreach (var c in match.EnumerateArray())
                    {
                        var clause = new WildClause
                        {
                            Runes = Set(c, "runes", n => new[] { "B", "F", "U", "BF", "BU", "FU", "BFU" }.Contains(n) ? n
                                : throw new InvalidDataException($"wild-buckets.json: rule {rule.Id} names unknown rune signature {n}")),
                            Tags = Set(c, "tags", Tag), RefTags = Set(c, "refTags", Tag), NotTags = Set(c, "notTags", Tag),
                            Races = Set(c, "races", n => Enum<Race>(n, "race")), Types = Set(c, "types", n => Enum<CardType>(n, "type")),
                            OnlyTypes = Set(c, "onlyTypes", n => Enum<CardType>(n, "type")), Rarities = Set(c, "rarities", n => Enum<Rarity>(n, "rarity")),
                            Schools = Set(c, "schools", n => int.Parse(n, CultureInfo.InvariantCulture)),
                            Identities = Set(c, "cards", id => (Cards.FromId(id) ?? throw new InvalidDataException($"wild-buckets.json: rule {rule.Id} names unknown card {id}")).Identity),
                            Text = c.TryGetProperty("text", out var tx) ? tx.EnumerateArray().Select(x => new Regex(x.GetString(), RegexOptions.CultureInvariant)).ToList() : null,
                            MinCost = c.TryGetProperty("minCost", out var mn) ? mn.GetInt32() : (int?)null,
                            MaxCost = c.TryGetProperty("maxCost", out var mxc) ? mxc.GetInt32() : (int?)null,
                        };
                        rule.Match.Add(clause);
                    }
                if (rule.MergeOnly != (rule.Match.Count == 0)) throw new InvalidDataException($"wild-buckets.json: rule {rule.Id} must match cards unless it is mergeOnly");
                rules.Add(rule);
            }
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rule in rules)
            {
                if (!ids.Add(rule.Id) || rule.Id == fallback.Id) throw new InvalidDataException("wild-buckets.json: rule id " + rule.Id + " repeats");
                if (!DungeonRunData.EntryIdPattern.IsMatch(rule.Id) || rule.Id.Contains('.')) throw new InvalidDataException("wild-buckets.json: rule id " + rule.Id + " breaks the id pattern");
            }
            foreach (var rule in rules)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (var r = rule; r.Broader != null; r = rules.FirstOrDefault(x => x.Id == r.Broader) ?? throw new InvalidDataException($"wild-buckets.json: rule {r.Id} names unknown broader {r.Broader}"))
                    if (!seen.Add(r.Id)) throw new InvalidDataException("wild-buckets.json: broader rules loop at " + rule.Id);
            }
        }

        private static int Depth(WildRule rule)
        {
            int n = 0;
            for (var r = rule; r.Broader != null; r = rules.First(x => x.Id == r.Broader)) n++;
            return n;
        }

        // ------------------------------------------------------------------ entries
        private sealed class Piece { public WildRule Rule; public string Owner, BandKey, BandLabel, EraKey, EraLabel; public List<EngineCard> Cards; }

        private static string Text(EngineCard c) => DungeonRunValidator.MatchText(c.Text);
        private static int Year(EngineCard c) => (eras.FirstOrDefault(e => e.Holds((int)c.Set)) ?? throw new InvalidDataException($"wild-buckets.json: no era holds set {(int)c.Set} ({c.Id})")).Year;
        private static Band BandOf(EngineCard c) => bands.FirstOrDefault(b => c.Cost >= b.Min && c.Cost <= b.Max) ?? throw new InvalidDataException($"wild-buckets.json: no band holds cost {c.Cost} ({c.Id})");

        /// <summary>
        /// The pieces of one entry: itself when it is distinct or within sizes.split; else one piece per cost band (a band under sizes.min
        /// joins its smaller neighbour), and a band still over sizes.split splits into consecutive eras, as few as keep each within it
        /// (the largest piece as small as possible; one era per piece at most).
        /// </summary>
        private static IEnumerable<Piece> Split(WildRule rule, string owner, List<EngineCard> cards)
        {
            if (rule.Distinct || cards.Count <= split) { yield return new Piece { Rule = rule, Owner = owner, Cards = cards }; yield break; }
            var groups = bands.Select(b => (Band: b, Cards: cards.Where(c => BandOf(c) == b).ToList())).Where(g => g.Cards.Count > 0).ToList();
            for (int i; groups.Count > 1 && (i = groups.FindIndex(g => g.Cards.Count < min)) >= 0;)
            {
                int j = i == 0 ? 1 : i == groups.Count - 1 ? i - 1 : groups[i - 1].Cards.Count <= groups[i + 1].Cards.Count ? i - 1 : i + 1;
                groups[j].Cards.AddRange(groups[i].Cards);
                // A merged band is named after the band holding more of its cards.
                if (groups[i].Cards.Count > groups[j].Cards.Count - groups[i].Cards.Count) groups[j] = (groups[i].Band, groups[j].Cards);
                groups.RemoveAt(i);
            }
            foreach (var g in groups)
            {
                var bandCards = g.Cards.OrderBy(c => c.AssetId).ToList();
                string bandKey = groups.Count > 1 ? g.Band.Key : null, bandLabel = groups.Count > 1 ? g.Band.Label : null;
                if (bandCards.Count <= split) { yield return new Piece { Rule = rule, Owner = owner, BandKey = bandKey, BandLabel = bandLabel, Cards = bandCards }; continue; }
                var years = eras.Select(e => e.Year).ToList();
                var counts = years.Select(y => bandCards.Count(c => Year(c) == y)).ToList();
                List<int> cuts = null;
                for (int k = (bandCards.Count + split - 1) / split; k <= years.Count; k++)
                {
                    cuts = Partition(counts, k, out int largest);
                    if (largest <= split) break;
                }
                int start = 0;
                var chunks = cuts.Concat(new[] { years.Count }).Select(end => { var ys = years.GetRange(start, end - start); start = end; return ys; })
                    .Select(ys => (Years: ys.Where(y => bandCards.Any(c => Year(c) == y)).ToList(), Cards: bandCards.Where(c => ys.Contains(Year(c))).ToList()))
                    .Where(x => x.Cards.Count > 0).ToList();
                foreach (var chunk in chunks)
                {
                    int a = chunk.Years.First() % 100, b = chunk.Years.Last() % 100;
                    string eraKey = chunks.Count < 2 ? null : a == b ? $"y{a:00}" : $"y{a:00}-{b:00}";
                    string eraLabel = chunks.Count < 2 ? null : a == b ? $"'{a:00}" : $"'{a:00}-{b:00}";
                    yield return new Piece { Rule = rule, Owner = owner, BandKey = bandKey, BandLabel = bandLabel, EraKey = eraKey, EraLabel = eraLabel, Cards = chunk.Cards };
                }
            }
        }

        /// <summary>Cuts <paramref name="counts"/> into <paramref name="k"/> consecutive non-empty runs, the largest sum smallest (earliest cuts on a tie).</summary>
        private static List<int> Partition(List<int> counts, int k, out int largest)
        {
            int n = counts.Count;
            var memo = new Dictionary<(int, int), (int Max, List<int> Cuts)>();
            (int Max, List<int> Cuts) Best(int i, int parts)
            {
                if (memo.TryGetValue((i, parts), out var hit)) return hit;
                (int Max, List<int> Cuts) result;
                if (parts == 1) result = (counts.Skip(i).Sum(), new List<int>());
                else
                {
                    result = (int.MaxValue, null);
                    int head = 0;
                    for (int j = i + 1; j <= n - parts + 1; j++)
                    {
                        head += counts[j - 1];
                        var tail = Best(j, parts - 1);
                        int value = Math.Max(head, tail.Max);
                        if (value < result.Max) result = (value, new[] { j }.Concat(tail.Cuts).ToList());
                    }
                }
                return memo[(i, parts)] = result;
            }
            var best = Best(0, Math.Min(k, n));
            largest = best.Max;
            return best.Cuts;
        }

        private static string OwnerSlug(string owner) => owner.ToLowerInvariant();

        private static string IdOf(Piece p) => string.Join(".", new[] { "wild", OwnerSlug(p.Owner), p.Rule.Id, p.BandKey, p.EraKey }.Where(x => x != null));

        private static string LabelOf(Piece p)
        {
            string label = p.EraLabel != null ? p.Rule.Label + " " + p.EraLabel : p.Owner == Neutral ? "Neutral " + p.Rule.Label : p.Rule.Label;
            return p.BandLabel != null ? label + " (" + p.BandLabel + ")" : label;
        }

        /// <summary>The entries of one owner (a class, or NEUTRAL): rule entries, small ones merged into their broader rule, then the fallback.</summary>
        private static List<Piece> OwnerEntries(string owner, List<EngineCard> pool, List<EngineCard> neutralPool, Dictionary<EngineCard, string> texts)
        {
            var acc = rules.ToDictionary(r => r.Id, r => new HashSet<EngineCard>(), StringComparer.Ordinal);
            acc[FallbackKey] = new HashSet<EngineCard>();
            foreach (var rule in rules.Where(r => !r.MergeOnly && r.For(owner)))
            {
                var own = pool.Where(c => rule.Matches(c, texts[c])).ToList();
                if (own.Count == 0) continue;
                acc[rule.Id].UnionWith(own);
                if (rule.MixNeutral && owner != Neutral) acc[rule.Id].UnionWith(neutralPool.Where(c => rule.Matches(c, texts[c])));
            }
            // Children before their broader rule (deepest first; file order within a depth).
            var order = rules.Select((r, i) => (r, i)).OrderByDescending(x => Depth(x.r)).ThenBy(x => x.i).Select(x => x.r).ToList();
            var built = new List<(WildRule Rule, HashSet<EngineCard> Cards)>();
            foreach (var rule in order)
            {
                var cards = acc[rule.Id];
                if (cards.Count == 0) continue;
                if (cards.Count < (rule.Min ?? min)) { acc[rule.Broader ?? FallbackKey].UnionWith(cards); continue; }
                built.Add((rule, cards));
            }
            var covered = new HashSet<EngineCard>(built.SelectMany(b => b.Cards));
            var rest = new HashSet<EngineCard>(acc[FallbackKey]);
            rest.UnionWith(pool.Where(c => !covered.Contains(c)));
            if (rest.Count >= min || rest.Count > 0 && built.Count == 0) built.Add((fallback, rest));
            else if (rest.Count > 0)
            {
                // Too few for an entry of their own: they join the owner's largest entry, so no card loses its only bucket.
                var largest = built.Where(b => !b.Rule.Distinct).OrderByDescending(b => b.Cards.Count).First();
                largest.Cards.UnionWith(rest);
            }
            return built.SelectMany(b => Split(b.Rule, owner, b.Cards.OrderBy(c => c.AssetId).ToList())).ToList();
        }

        // ------------------------------------------------------------------ the step
        internal sealed class Result
        {
            public string Json, Report;
            public int Errors;
        }

        internal static Result Build(string repo, List<Entry> v1, string v1Json, string runText, string poolText, string npcText, string poolHash)
        {
            string rulesPath = Path.Combine(repo, "data", "dungeon-run", "reference", "wild-buckets.json");
            using (var doc = JsonDocument.Parse(Program.ReadInput("data/dungeon-run/reference/wild-buckets.json", rulesPath))) LoadRules(doc.RootElement);
            var data = DungeonRunData.Parse(runText, poolText, npcText, v1Json);
            var universe = DungeonRunUniverse.Of(data);
            var policy = OfflinePoolPolicy.Load();
            var errors = new List<string>();

            // Each universe card for each owner that may play it: admitted, or refused with the first failing check.
            string Reason(EngineCard c, string owner)
            {
                var classes = new[] { owner };
                var verdict = DungeonRunAdmission.Classify(c, c.Id, AdmitScope.Player, null, catalogRun: true, wild: true);
                if (!verdict.Admitted) return "admission:" + verdict.Family;
                string reason = DungeonRunValidator.PoolCardReason(c.Id, classes, false, policy, catalogRun: true, universe: universe);
                if (reason != null) return "validator:" + reason;
                // A rune-cost card goes to a Death Knight rune bucket; a Wild run's draft offers it only while the deck's runes stay
                // legal (DungeonRunRuneFit). Any other owner never holds one.
                return DungeonRunValidator.HasRuneCost(c.Id) && owner != "DEATHKNIGHT" ? "rune-class" : null;
            }
            var texts = universe.All.ToDictionary(c => c, Text);
            var playable = new Dictionary<string, List<EngineCard>>(StringComparer.Ordinal);
            var refused = new List<(EngineCard Card, string Owner, string Reason)>();
            var admitted = new Dictionary<string, List<EngineCard>>(StringComparer.Ordinal);
            foreach (string owner in ClassOrder.Concat(new[] { Neutral })) { playable[owner] = new List<EngineCard>(); admitted[owner] = new List<EngineCard>(); }
            foreach (var card in universe.All)
            {
                // A neutral card every class may play is NEUTRAL's; any other card (a neutral-coloured multi-class card such as the
                // Gadgetzan tri-class or Scholomance dual cards included) belongs to each class that may play it.
                var classes = ClassOrder.Where(k => SabberStoneCore.Actions.CardClassRules.IsAllowedInDeck(card, System.Enum.Parse<CardClass>(k))).ToArray();
                var owners = card.Class == CardClass.NEUTRAL && classes.Length == ClassOrder.Length ? new[] { Neutral } : classes;
                foreach (string owner in owners)
                {
                    playable[owner].Add(card);
                    string why = Reason(card, owner);
                    if (why == null) admitted[owner].Add(card); else refused.Add((card, owner, why));
                }
            }

            // Entries per owner.
            var pieces = new List<Piece>();
            foreach (string owner in ClassOrder) pieces.AddRange(OwnerEntries(owner, admitted[owner], admitted[Neutral], texts));
            pieces.AddRange(OwnerEntries(Neutral, admitted[Neutral], admitted[Neutral], texts));

            // Weights: catalog-v1.json entries x weights.legacy, NEUTRAL entries weights.neutral, and each class's entries the weight
            // that brings the class's legacy share of the summed weights it can be offered to weights.legacyShare (at least 1).
            bool Eligible(Entry e, string cls) => e.Offerable && (e.Classes.SequenceEqual(new[] { Neutral }) || e.Classes.Contains(cls)) && e.ClassesAll.All(c => c == cls)
                && (e.Mechanic == null || DungeonRunAdmission.MechanicHolds(data, new[] { cls }, e.Mechanic, DungeonRunRuleset.Wild));
            int neutralEntries = pieces.Count(p => p.Owner == Neutral);
            var classWeights = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (string cls in ClassOrder)
            {
                double legacy = v1.Where(e => Eligible(e, cls)).Sum(e => (double)e.Weight * legacyWeight);
                int count = pieces.Count(p => p.Owner == cls);
                double wanted = count == 0 ? 1 : (legacy * (1 - legacyShare) / legacyShare - neutralEntries * neutralWeight) / count;
                classWeights[cls] = (long)Math.Max(1, (int)Math.Round(wanted, MidpointRounding.AwayFromZero));
            }

            var wildEntries = new List<Entry>();
            foreach (var p in pieces)
            {
                var e = new Entry
                {
                    Id = IdOf(p), Label = LabelOf(p), Draw = DungeonRunBundle.KindPool, Legacy = false, Adventure = WildAdventure,
                    Classes = new List<string> { p.Owner }, Themes = p.Rule.Themes.ToList(), ThemeSource = "wild-buckets", Distinct = p.Rule.Distinct,
                    Weight = p.Owner == Neutral ? neutralWeight : (int)(long)classWeights[p.Owner],
                };
                e.LabelKey = DungeonRunData.LabelKeyOf(e.Label);
                e.Members = p.Cards.Select(c => new Member { Id = c.Id, WikiId = c.Id, Name = Program.Name(c.Id) }).ToList();
                e.AvgCost = p.Cards.Average(c => (double)c.Cost);
                e.Provenance.Add(Program.Obj(("adventure", WildAdventure), ("label", e.Label), ("membership", "rule"),
                    ("source", "data/dungeon-run/reference/wild-buckets.json " + (p.Rule == fallback ? "fallback" : "rules[" + p.Rule.Id + "]"))));
                if (e.Label.Length > maxLabel) errors.Add($"{e.Id}: label \"{e.Label}\" is longer than {maxLabel}");
                if (!DungeonRunData.EntryIdPattern.IsMatch(e.Id)) errors.Add($"{e.Id}: breaks the id pattern");
                wildEntries.Add(e);
            }
            foreach (var g in wildEntries.GroupBy(e => e.Id).Where(g => g.Count() > 1)) errors.Add($"{g.Key}: two Wild entries share the id");
            foreach (var g in wildEntries.GroupBy(e => e.Classes[0] + "|" + e.LabelKey).Where(g => g.Count() > 1)) errors.Add($"{g.Key}: two Wild entries of one owner share the label");
            if (v1.Any(e => wildEntries.Any(w => w.Id == e.Id))) errors.Add("a Wild entry takes a catalog-v1.json id");

            var ordered = v1.Where(e => e.Legacy).Concat(v1.Where(e => !e.Legacy).Concat(wildEntries).OrderBy(e => e.Id, StringComparer.Ordinal)).ToList();
            var v1Ids = new HashSet<string>(v1.Select(e => e.Id), StringComparer.Ordinal);
            SortedDictionary<string, object> EntryRow(Entry e)
            {
                var row = Program.EntryJson(e);
                if (v1Ids.Contains(e.Id)) row["weight"] = (long)e.Weight * legacyWeight;
                return row;
            }

            // Cards index: every card of an entry (a fixed entry's cards, an offerable pool entry's members).
            var index = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (var e in ordered)
                foreach (string id in e.Cards.Concat(e.Offerable ? e.Admitted.Select(m => m.Id) : Enumerable.Empty<string>()))
                {
                    if (!index.TryGetValue(id, out var set)) index[id] = set = new SortedSet<string>(StringComparer.Ordinal);
                    set.Add(e.Id);
                }
            var cards = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var kv in index) cards[kv.Key] = Program.Obj(("entries", kv.Value.Cast<object>().ToList()));
            var refusedRows = refused.OrderBy(r => r.Card.AssetId).ThenBy(r => r.Owner, StringComparer.Ordinal)
                .Select(r => (object)Program.Obj(("id", r.Card.Id), ("class", r.Owner), ("reason", r.Reason))).ToList();

            SortedDictionary<string, object> Root(SortedDictionary<string, object> summary) => new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["schemaVersion"] = (long)DungeonRunData.CatalogSchemaVersion,
                ["catalogVersion"] = 1L,
                ["ruleset"] = "wild",
                ["generator"] = "tools/dungeon-run-catalog",
                ["sources"] = new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["catalog"] = DungeonRunData.Sha256Hex(v1Json),
                    ["wildBuckets"] = Program.Inputs["data/dungeon-run/reference/wild-buckets.json"],
                },
                ["catalogV1Hash"] = DungeonRunData.Sha256Hex(v1Json),
                ["poolBundlesHash"] = poolHash,
                ["universeKey"] = SabberStoneCore.Model.RandomPools.CombinedUniverse.Key,
                ["entries"] = ordered.Select(EntryRow).Cast<object>().ToList(),
                ["cards"] = cards,
                ["refused"] = refusedRows,
                ["summary"] = summary,
            };

            // Coverage over the catalog as the run layer loads it: a card is covered for a class when an offerable entry a run of
            // that class alone is offered (DungeonRunBundle.EligibleFor with DungeonRunAdmission.MechanicHolds) holds it.
            var probe = DungeonRunData.Parse(runText, poolText, npcText, v1Json, null, null, null, null, Json.Write(Root(new SortedDictionary<string, object>())) + "\n");
            var coverage = new SortedDictionary<string, object>(StringComparer.Ordinal);
            var uncovered = new List<string>();
            foreach (string cls in ClassOrder)
            {
                var runClasses = new[] { cls };
                bool secret = DungeonRunAdmission.MechanicHolds(probe, runClasses, "secret", DungeonRunRuleset.Wild);
                var offered = new HashSet<int>(probe.WildBundles.Where(b => b.EligibleFor(runClasses, m => m == "secret" && secret))
                    .SelectMany(b => b.IsPool ? b.Candidates.Select(c => c.Id) : b.Cards).Select(id => Cards.FromId(id).Identity));
                var cardsOf = playable[cls].Concat(playable[Neutral]).ToList();
                var ok = admitted[cls].Concat(admitted[Neutral]).ToList();
                var missing = ok.Where(c => !offered.Contains(c.Identity)).ToList();
                uncovered.AddRange(missing.Select(c => cls + ":" + c.Id));
                var byReason = new SortedDictionary<string, object>(StringComparer.Ordinal);
                foreach (var g in refused.Where(r => r.Owner == cls || r.Owner == Neutral).GroupBy(r => r.Reason)) byReason[g.Key] = (long)g.Count();
                coverage[cls] = Program.Obj(("universe", (long)cardsOf.Count), ("admitted", (long)ok.Count), ("covered", (long)(ok.Count - missing.Count)),
                    ("refused", (long)(cardsOf.Count - ok.Count)), ("refusedByReason", byReason));
            }
            foreach (string u in uncovered.Take(40)) errors.Add("coverage: " + u + " is in no offerable Wild entry of its class");
            if (uncovered.Count > 40) errors.Add($"coverage: ...and {uncovered.Count - 40} more uncovered cards");

            var perOwner = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var g in wildEntries.GroupBy(e => e.Classes[0]))
                perOwner[g.Key] = Program.Obj(("entries", (long)g.Count()), ("members", (long)g.Sum(e => e.Members.Count)));
            var refusedByReason = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var g in refused.GroupBy(r => r.Reason)) refusedByReason[g.Key] = (long)g.Count();
            var summary = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["entries"] = (long)ordered.Count,
                ["catalogV1Entries"] = (long)v1.Count,
                ["wildEntries"] = (long)wildEntries.Count,
                ["wildMemberReferences"] = (long)wildEntries.Sum(e => e.Members.Count),
                ["wildDistinctCards"] = (long)wildEntries.SelectMany(e => e.Members).Select(m => m.Id).Distinct().Count(),
                ["smallestWildEntry"] = (long)wildEntries.Min(e => e.Members.Count),
                ["largestWildEntry"] = (long)wildEntries.Max(e => e.Members.Count),
                ["wildEntriesOverSplit"] = (long)wildEntries.Count(e => e.Members.Count > split),
                ["universeCards"] = (long)universe.All.Count,
                ["refusedRows"] = (long)refused.Count,
                ["refusedByReason"] = refusedByReason,
                ["perOwner"] = perOwner,
                ["coverage"] = coverage,
                ["weights"] = Program.Obj(("legacy", (long)legacyWeight), ("neutral", (long)neutralWeight), ("legacyShare", legacyShare), ("class", classWeights)),
            };
            string json = Json.Write(Root(summary)) + "\n";

            // Self-check: the runtime parser and validator accept both catalogs.
            var loaded = DungeonRunData.Parse(runText, poolText, npcText, v1Json, null, null, null, null, json);
            var validation = DungeonRunValidator.Validate(loaded, null);
            errors.AddRange(validation);
            Console.WriteLine($"Wild catalog: {wildEntries.Count} rule-built entries ({wildEntries.Sum(e => e.Members.Count)} member references), "
                + $"{uncovered.Count} uncovered cards, {validation.Count} validation errors, {errors.Count} errors in all");
            foreach (string e in errors.Take(40)) Console.WriteLine("  " + e);
            return new Result { Json = json, Errors = errors.Count, Report = Report(wildEntries, summary, coverage, classWeights, errors) };
        }

        private static string Report(List<Entry> wild, SortedDictionary<string, object> summary, SortedDictionary<string, object> coverage,
            SortedDictionary<string, object> classWeights, List<string> errors)
        {
            var md = new StringBuilder();
            md.Append("\n## Wild catalog\n\n");
            md.Append("`data/dungeon-run/catalog-wild-v1.json` (combined Wild run design D3), written by the same run: what Wild-ruleset runs\n");
            md.Append("draft from (`DungeonRunData.BundlesFor`); legacy runs keep `catalog-v1.json`. It holds every `catalog-v1.json` entry with\n");
            md.Append("its id and members (its weight times `weights.legacy`) and the rule-built entries below, built from\n");
            md.Append("`data/dungeon-run/reference/wild-buckets.json` over the combined universe (`DungeonRunUniverse`: the engine's\n");
            md.Append("`CombinedUniverse` plus the legacy pool, one print per card identity). A card is a candidate when the player admission\n");
            md.Append("(`DungeonRunAdmission.Classify`, catalog run) and `DungeonRunValidator.PoolCardReason` with the universe admit it and it has\n");
            md.Append("no rune cost; every refused card is listed in the catalog's `refused` with its reason. The loader refuses a Wild catalog\n");
            md.Append("whose `catalogV1Hash` or `poolBundlesHash` does not match, and the validator one built for another `universeKey`.\n\n");
            md.Append("How an entry is built. Each rule matches a card when any criterion of one of its `match` clauses holds (tags and\n");
            md.Append("referenced tags by `GameTag`, with `tagAliases` for the keywords the engine enum leaves unnamed; races; spell schools;\n");
            md.Append("card types; rarities; listed cards; card-text patterns only where no tag exists, such as card draw, armor, healing,\n");
            md.Append("AoE and removal) and every filter holds (cost range, `onlyTypes`, `notTags`). Every class gets one entry per rule\n");
            md.Append("from its own cards (dual- and tri-class cards in each of their classes); `mixNeutral` rules (the curated archetypes:\n");
            md.Append("Highlander, Jade Golems, C'Thun, Quests, Big Spells, Elemental Chain, Resurrect, Murloc Lords, Secret Payoffs, Giants,\n");
            md.Append("Enrage) add the matching neutral cards to a class entry that holds a class card. Neutral cards get `Neutral` entries,\n");
            md.Append("offered to every class. An entry under `sizes.min` cards joins its `broader` rule in the same class (Echo into\n");
            md.Append("Keyword Mix, Totem Payoffs into Totems, ...), and finally the fallback (`Staples`), as does every card no entry holds;\n");
            md.Append("a few left over join the owner's largest entry, so no card loses its only bucket. An entry over `sizes.split` cards is\n");
            md.Append("split by cost band (`Cheap` 0-3, `Mid` 4-6, `Big` 7+; a band under `sizes.min` joins its smaller neighbour), and a\n");
            md.Append("band still over it into consecutive release years (`'14-16`), as few as keep each piece within it. Highlander\n");
            md.Append("entries are `distinct` (taken once). Labels stay within `sizes.maxLabel` characters.\n\n");
            md.Append("Weights. `catalog-v1.json` entries weigh `weights.legacy` times their own weight, `Neutral` entries `weights.neutral`,\n");
            md.Append("and each class's entries the weight that brings that class's legacy share of the summed weights it can be offered to\n");
            md.Append("`weights.legacyShare` (at least 1): the share of legacy entries in offers stays near the floor the card counts call\n");
            md.Append("for, and DK and DH, with few legacy entries, still see them. verify `c-wild-catalog` prints the measured share.\n\n");
            md.Append("### Wild counts\n\n| Item | Count |\n|---|---|\n");
            foreach (var p in summary.Where(p => !(p.Value is System.Collections.IDictionary)))
                md.Append($"| {p.Key} | {Convert.ToString(p.Value, CultureInfo.InvariantCulture)} |\n");
            foreach (System.Collections.DictionaryEntry x in Json.Entries((System.Collections.IDictionary)summary["refusedByReason"]))
                md.Append($"| refusedByReason: {x.Key} | {x.Value} |\n");
            md.Append($"| weights: legacy | {legacyWeight} |\n| weights: neutral | {neutralWeight} |\n| weights: legacyShare | {legacyShare.ToString(CultureInfo.InvariantCulture)} |\n");
            md.Append("\n### Coverage per class\n\nUniverse cards a run of the class may hold (its own and the neutral ones), admitted, covered by an offerable Wild\n");
            md.Append("entry it is offered, refused (by reason), and the weight of its rule-built entries.\n\n");
            md.Append("| Class | Universe | Admitted | Covered | Refused | Refused by reason | Class entries | Entry weight |\n|---|---|---|---|---|---|---|---|\n");
            foreach (System.Collections.DictionaryEntry x in Json.Entries(coverage))
            {
                var d = (System.Collections.IDictionary)x.Value;
                string reasons = string.Join(", ", Json.Entries((System.Collections.IDictionary)d["refusedByReason"]).Select(r => $"{r.Key} {r.Value}"));
                md.Append($"| {x.Key} | {d["universe"]} | {d["admitted"]} | {d["covered"]} | {d["refused"]} | {reasons} | {wild.Count(e => e.Classes[0] == (string)x.Key)} | {classWeights[(string)x.Key]} |\n");
            }
            md.Append($"\nNeutral entries: {wild.Count(e => e.Classes[0] == Neutral)}.\n");
            md.Append(errors.Count == 0 ? "\nChecks (coverage, sizes, labels, `DungeonRunValidator.Validate` on both catalogs): no errors.\n"
                : $"\nChecks: {errors.Count} errors.\n\n" + string.Concat(errors.Select(e => "- " + Program.Cell(e) + "\n")));
            md.Append("\n### Wild entries\n\n| Entry | Label | Cards | Weight | Themes |\n|---|---|---|---|---|\n");
            foreach (var e in wild.OrderBy(e => e.Id, StringComparer.Ordinal))
                md.Append($"| `{e.Id}` | {Program.Cell(e.Label)} | {e.Members.Count} | {e.Weight} | {string.Join(", ", e.Themes)} |\n");
            return md.ToString();
        }
    }
}
