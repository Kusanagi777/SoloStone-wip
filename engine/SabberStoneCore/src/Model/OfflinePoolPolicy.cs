using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Enums;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.Model
{
    /// <summary>Pinned admission catalog only. Loading does not initialize Cards or consume RNG.</summary>
    public sealed class OfflinePoolPolicy
    {
        private static readonly string[] StandardSets = { "EMERALD_DREAM", "THE_LOST_CITY", "TIME_TRAVEL",
            "CATACLYSM", "ESCAPEFROM_VIOLET_HOLD", "BE", "CORE" };
        private static readonly Lazy<OfflinePoolPolicy> Installed = new Lazy<OfflinePoolPolicy>(() => {
            using (var stream = typeof(OfflinePoolPolicy).Assembly.GetManifestResourceStream("SabberStoneCore.Resources.OfflinePoolCatalog.xml"))
            {
                if (stream == null) throw new InvalidDataException("Missing offline pool catalog");
                return Parse(XDocument.Load(stream));
            }
        });

        public string PolicyVersion { get; }
        public string ClientBuild { get; }
        [field: NonSerialized] public string ActiveMetaId { get; }
        [field: NonSerialized] public IReadOnlyList<Meta> Metas { get; }
        [NonSerialized] private readonly HashSet<int> inactiveSetIds;
        public IReadOnlyList<string> Sets { get; }
        public IReadOnlyList<string> PackEligibleSets => Array.AsReadOnly(Sets.Where(s => s != "CORE").ToArray());
        public IReadOnlyList<string> ExtraCards => Metas.SingleOrDefault(m => m.Id == ActiveMetaId)?.ExtraCards ?? Array.Empty<string>();
        public string NewestSet => Metas.SingleOrDefault(m => m.Id == ActiveMetaId)?.NewestSet;
        public IReadOnlyList<Member> Members { get; }
        public IReadOnlyList<Dependency> Dependencies { get; }
        public IReadOnlyDictionary<string, string> SourceHashes { get; }

        private OfflinePoolPolicy(string version, string build, string[] sets, Member[] members,
            Dependency[] dependencies, Dictionary<string, string> hashes, string activeMetaId, Meta[] metas)
        {
            PolicyVersion = version; ClientBuild = build;
            ActiveMetaId = activeMetaId; Metas = Array.AsReadOnly(metas);
            inactiveSetIds = new HashSet<int>(metas.SelectMany(m => m.SetIds)
                .Where(pair => !sets.Contains(pair.Key)).Select(pair => pair.Value));
            Sets = Array.AsReadOnly(sets); Members = Array.AsReadOnly(members);
            Dependencies = Array.AsReadOnly(dependencies);
            SourceHashes = new ReadOnlyDictionary<string, string>(hashes);
        }

        public static OfflinePoolPolicy Load() => Installed.Value;

        // Historical Classic catalogs remain supported; known future sets never become Past cards.
        public bool AllowsSet(int setId) => !inactiveSetIds.Contains(setId);
        public bool AllowsCard(Card card) => AllowsCard(card, Sets);
        internal bool AllowsCard(Card card, IReadOnlyList<string> sets)
        {
            if (card == null) return false;
            // Pool building asks once per card: the per-meta lookups are hash sets built once, not list scans.
            var meta = ReferenceEquals(sets, Sets) ? StandardMeta : Metas.SingleOrDefault(m => m.Sets.SequenceEqual(sets));
            int set = (int)card.Set;
            if (meta != null && (meta.SetIdValues.Contains(set) || meta.ExtraCardIds.Contains(card.Id)))
                return true;
            if (Metas.Any(m => m.ExtraCardIds.Contains(card.Id) || m.ExtraCardSetIdValues.Contains(set)))
                return meta != null && meta.ExtraCardIds.Contains(card.Id);
            return !(SetNamesById.TryGetValue(set, out var names) && names.Any(name => !sets.Contains(name)));
        }

        // The meta whose sets are this catalog's Sets (null when none). SingleOrDefault still throws on an ambiguous
        // catalog, at every ask, as before: only a found answer is kept.
        // One-element box, published in one write, so a reader on another thread sees either nothing or the answer.
        [NonSerialized] private Meta[] standardMeta;
        private Meta StandardMeta => (standardMeta ?? (standardMeta = new[] { Metas.SingleOrDefault(m => m.Sets.SequenceEqual(Sets)) }))[0];
        // Every meta's set names per set id (a set id can be listed under more than one meta).
        [NonSerialized] private Dictionary<int, string[]> setNamesById;
        private Dictionary<int, string[]> SetNamesById => setNamesById ?? (setNamesById = Metas.SelectMany(m => m.SetIds)
            .GroupBy(pair => pair.Value).ToDictionary(g => g.Key, g => g.Select(pair => pair.Key).ToArray()));
        [NonSerialized] private ILookup<string, Member> membersByCardId;
        private ILookup<string, Member> MembersByCardId => membersByCardId ?? (membersByCardId = Members.ToLookup(m => m.CardId, StringComparer.Ordinal));

        // Standard format (#87): the active meta's own sets and its listed extra cards, nothing else. Unlike AllowsCard,
        // a set that no meta lists (Basic, Classic, Hall of Fame, Vanilla, older expansions) is Wild, as on retail.
        // Deck legality only: game pools keep using AllowsCard.
        public bool IsStandard(Card card)
        {
            var meta = StandardMeta;
            return card != null && meta != null && (meta.SetIdValues.Contains((int)card.Set) || meta.ExtraCardIds.Contains(card.Id));
        }
        public bool IsStandardSet(int setId) => StandardMeta?.SetIdValues.Contains(setId) == true;
        // A set some meta lists but the active one does not yet (a future expansion such as BE): not Wild, just unreleased.
        public bool IsUnreleasedMetaSet(int setId) => inactiveSetIds.Contains(setId);

        public bool IsPackEligible(Card card) => card != null && !Metas.Any(m => m.ExtraCardIds.Contains(card.Id))
            && (Metas.SingleOrDefault(m => m.Id == ActiveMetaId)?.SetIds.Any(p => p.Key != "CORE" && p.Value == (int)card.Set)
                ?? MembersByCardId[card.Id].Any(m => m.Set != "CORE" && Sets.Contains(m.Set)));

        public sealed class Meta
        {
            public string Id { get; }
            public string Label { get; }
            public IReadOnlyList<string> Sets { get; }
            public string NewestSet { get; }
            public IReadOnlyList<string> ExtraCards { get; }
            internal IReadOnlyDictionary<string, int> ExtraCardSetIds { get; }
            internal IReadOnlyDictionary<string, int> SetIds { get; }
            // Hash-set views of SetIds' values, ExtraCards and ExtraCardSetIds' values, for per-card asks.
            internal HashSet<int> SetIdValues { get; }
            internal HashSet<string> ExtraCardIds { get; }
            internal HashSet<int> ExtraCardSetIdValues { get; }
            internal Meta(XElement row)
            {
                Id = Required(row, "id"); Label = Required(row, "label");
                Sets = Strings(row, "Set", "name");
                if (Sets.Count == 0) throw new InvalidDataException("Empty meta sets");
                NewestSet = Required(row, "newestSet");
                if (NewestSet == "CORE" || !Sets.Contains(NewestSet)) throw new InvalidDataException("Invalid meta newestSet");
                ExtraCards = Strings(row, "ExtraCard", "cardId");
                ExtraCardSetIds = new ReadOnlyDictionary<string, int>(row.Elements("ExtraCard")
                    .ToDictionary(e => Required(e, "cardId"), e => Number(e, "setId", 1)));
                if (row.Elements("ExtraCard").Any(e => new[] { "INVALID", "UNKNOWN" }.Contains(Required(e, "set"))
                    || Sets.Contains(Required(e, "set")))) throw new InvalidDataException("Extra card belongs to meta sets or has unresolved set");
                var ids = row.Elements("Set").ToDictionary(e => Required(e, "name"), e => Number(e, "id", 1));
                if (ids.Values.Distinct().Count() != ids.Count) throw new InvalidDataException("Duplicate meta set identity");
                SetIds = new ReadOnlyDictionary<string, int>(ids);
                SetIdValues = new HashSet<int>(ids.Values);
                ExtraCardIds = new HashSet<string>(ExtraCards, StringComparer.Ordinal);
                ExtraCardSetIdValues = new HashSet<int>(ExtraCardSetIds.Values);
            }
        }

        public OfflinePoolManifest BuildManifest()
        {
            ValidateRegistration();
            return new OfflinePoolManifest(this, PolicyVersion, OfflinePoolManifest.CurrentSamplingVersion);
        }

        // Unpinned offline collation; see native-tail/avatar-standard-pack.yaml.
        public static OfflinePoolFilter StandardPackFilter(Rarity rarity, OfflinePoolManifest manifest = null)
        {
            var sets = manifest == null ? Load().PackEligibleSets : manifest.PackEligibleSets;
            return new OfflinePoolFilter(rarity: rarity,
                cardIds: (manifest == null ? Load().Members.Where(m => m.Scope == "Standard") : manifest.Standard)
                    .Where(m => sets.Contains(m.Set)).Select(m => m.CardId));
        }

        public static Card[] OpenStandardPack(Game game, int sourceDbfId)
        {
            var result = new List<Card>(5);
            for (int slot = 0; slot < 5; slot++)
            {
                int roll = game.Random.Next(100);
                Rarity rarity = slot == 0
                    ? roll < 75 ? Rarity.RARE : roll < 95 ? Rarity.EPIC : Rarity.LEGENDARY
                    : roll < 75 ? Rarity.COMMON : roll < 95 ? Rarity.RARE : roll < 99 ? Rarity.EPIC : Rarity.LEGENDARY;
                var card = OfflineCardPools.Pick(game, StandardPackFilter(rarity, game.OfflinePools), CardClass.NEUTRAL, sourceDbfId);
                if (card != null) result.Add(card);
            }
            return result.ToArray();
        }

        public sealed class Dependency
        {
            public int DbfId { get; }
            public string CardId { get; }
            public IReadOnlyList<string> DependencyIds { get; }
            internal Dependency(XElement row)
            {
                DbfId = Number(row, "dbfId", 1); CardId = Required(row, "cardId");
                DependencyIds = Strings(row, "Dependency", "cardId");
            }
        }

        public sealed class Member
        {
            public int DbfId { get; }
            public string CardId { get; }
            public string Scope { get; }
            public string Set { get; }
            public string ProofKey { get; }
            public string RegistrationKind { get; }
            public string Type { get; }
            public int Cost { get; }
            public int Attack { get; }
            public int Health { get; }
            public string Rarity { get; }
            public string SpellSchool { get; }
            public IReadOnlyList<string> Classes { get; }
            public IReadOnlyList<string> Races { get; }
            public IReadOnlyList<string> DependencyIds { get; }
            public IReadOnlyDictionary<int, int> Tags { get; }
            internal Member(Card card, string scope = "Classic")
            {
                CardId = card.Id; DbfId = card.AssetId; Scope = scope;
                Set = scope == "Classic" ? "VANILLA" : card.Set.ToString();
                Type = card.Type.ToString(); Cost = card.Cost; Attack = card.ATK; Health = card.Health;
                Rarity = card.Rarity.ToString();
                SpellSchool = scope == "Classic" ? "NONE" : SpellSchoolName(card[GameTag.SPELL_SCHOOL]);
                if (scope == "Classic")
                    Classes = Array.AsReadOnly(new[] { card.Class.ToString() });
                else if (card.Class == CardClass.NEUTRAL && card[GameTag.MULTIPLE_CLASSES] == 0 && card.MultiClassGroup == 0)
                    Classes = Array.AsReadOnly(new[] { "NEUTRAL" });
                else
                {
                    var classes = PoolRequirement.PlayableClasses.Select(PoolRequirement.HeroClass)
                        .Where(c => Actions.CardClassRules.IsAllowedInDeck(card, c))
                        .Select(OfflineCardPools.ClassName).Distinct(StringComparer.Ordinal).ToArray();
                    Classes = Array.AsReadOnly(classes.Length != 0 ? classes : new[] { OfflineCardPools.ClassName(card.Class) });
                }
                Races = Array.AsReadOnly(card.Races.Select(r => r.ToString()).ToArray());
                Tags = new ReadOnlyDictionary<int, int>(card.Tags.ToDictionary(pair => (int)pair.Key, pair => pair.Value));
                DependencyIds = Array.Empty<string>();
            }
            private static string SpellSchoolName(int school)
            {
                switch (school)
                {
                    case 1: return "ARCANE"; case 2: return "FIRE"; case 3: return "FROST"; case 4: return "NATURE";
                    case 5: return "HOLY"; case 6: return "SHADOW"; case 7: return "FEL";
                    default: return "NONE";
                }
            }
            internal Member(XElement row)
            {
                DbfId = Number(row, "dbfId", 1); CardId = Required(row, "cardId");
                Scope = Required(row, "scope"); Set = Required(row, "set");
                ProofKey = Required(row, "proofKey"); RegistrationKind = Required(row, "registrationKind");
                Type = Required(row, "type"); Cost = Number(row, "cost", 0);
                Attack = Number(row, "attack", 0); Health = Number(row, "health", 0);
                Rarity = Required(row, "rarity"); SpellSchool = Required(row, "spellSchool");
                Classes = Strings(row, "Class", "name"); Races = Strings(row, "Race", "name");
                DependencyIds = Strings(row, "Dependency", "cardId");
                if (Classes.Count == 0) throw new InvalidDataException("Missing export cardClasses: " + CardId);
                var tags = new Dictionary<int, int>();
                foreach (var tag in row.Elements("Tag"))
                {
                    int id = Number(tag, "id", 1);
                    if (tags.ContainsKey(id)) throw new InvalidDataException("Duplicate catalog tag: " + CardId);
                    tags.Add(id, Number(tag, "value", int.MinValue));
                }
                Tags = new ReadOnlyDictionary<int, int>(tags);
            }

            // The fork's Wild member (FromCard); the marker parameter keeps it apart from upstream's Member(Card, string scope).
            private Member(Card card, string setName, bool wildFormat)
            {
                DbfId = card.AssetId; CardId = card.Id; Scope = "Wild"; Set = setName;
                ProofKey = "wild-format"; RegistrationKind = "wild";
                Type = (int)card.Type == 39 ? "LOCATION" : card.Type.ToString();
                Cost = card.Cost; Attack = card[GameTag.ATK]; Health = card[GameTag.HEALTH];
                Rarity = card.Rarity.ToString();
                int school = card[GameTag.SPELL_SCHOOL];
                SpellSchool = school >= 0 && school < SpellSchools.Length ? SpellSchools[school]
                    : throw new InvalidDataException("Unknown spell school " + school + ": " + card.Id);
                int mask = OfflineCardPools.PrintedClassMask(card);
                var classes = OfflineCardPools.PlayableClassList.Where(c => (mask & 1 << ((int)c - 1)) != 0)
                    .Select(OfflineCardPools.ClassName).ToArray();
                Classes = Array.AsReadOnly(classes.Length == 0 ? new[] { "NEUTRAL" } : classes);
                Races = Array.AsReadOnly(card.Races.Select(r => r.ToString()).Distinct(StringComparer.Ordinal).ToArray());
                DependencyIds = Array.AsReadOnly(Array.Empty<string>());
                Tags = new ReadOnlyDictionary<int, int>(card.Tags.Where(p => p.Value != 0).ToDictionary(p => (int)p.Key, p => p.Value));
            }

            private static readonly string[] SpellSchools = { "NONE", "ARCANE", "FIRE", "FROST", "NATURE", "HOLY", "SHADOW", "FEL" };

            /// <summary>
            /// A Wild pool member (Scope "Wild") built from the engine card, with the catalog's spellings: Type, Cost,
            /// Attack, Health, Rarity and SpellSchool; Classes from <see cref="OfflineCardPools.PrintedClassMask"/>, else NEUTRAL;
            /// Races as <see cref="Card.IsRace"/> reads them (ALL kept as the wildcard); every nonzero tag.
            /// </summary>
            internal static Member FromCard(Card card, string setName)
            {
                if (card == null) throw new ArgumentNullException(nameof(card));
                if (string.IsNullOrWhiteSpace(setName)) throw new ArgumentException("Missing set name", nameof(setName));
                return new Member(card, setName, wildFormat: true);
            }
        }

        private static string Required(XElement row, string name)
        {
            string value = (string)row.Attribute(name);
            if (string.IsNullOrWhiteSpace(value)) throw new InvalidDataException("Missing catalog " + name);
            return value;
        }
        private static int Number(XElement row, string name, int minimum)
        {
            if (!int.TryParse(Required(row, name), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) || value < minimum)
                throw new InvalidDataException("Invalid catalog " + name);
            return value;
        }
        private static IReadOnlyList<string> Strings(XElement row, string element, string attribute)
        {
            var values = row.Elements(element).Select(e => Required(e, attribute)).ToArray();
            if (values.Distinct(StringComparer.Ordinal).Count() != values.Length)
                throw new InvalidDataException("Duplicate catalog " + element);
            return Array.AsReadOnly(values);
        }

        internal static OfflinePoolPolicy Parse(XDocument document)
        {
            var root = document.Root;
            if (root == null || root.Name != "OfflinePoolCatalog") throw new InvalidDataException("Invalid offline pool catalog");
            string version = Required(root, "policyVersion"), build = Required(root, "clientBuild");
            if ((version != "offline-standard/1" && version != "offline-standard/2") || build != "37.0.0.254477") throw new InvalidDataException("Unsupported offline pool policy/build");
            if (root.Element("Sets") == null || root.Element("Members") == null || root.Element("Dependencies") == null)
                throw new InvalidDataException("Missing catalog section");
            var sets = Strings(root.Element("Sets"), "Set", "name").ToArray();
            string activeMeta = null;
            var metas = Array.Empty<Meta>();
            if (version == "offline-standard/1")
            {
                // Frozen golden catalogs retain their original seven-set policy and hash.
                if (!sets.SequenceEqual(StandardSets)) throw new InvalidDataException("Offline Standard set order mismatch");
            }
            else
            {
                activeMeta = Required(root, "activeMeta");
                metas = (root.Element("Metas")?.Elements("Meta") ?? Enumerable.Empty<XElement>()).Select(e => new Meta(e)).ToArray();
                if (metas.Select(m => m.Id).Distinct(StringComparer.Ordinal).Count() != metas.Length ||
                    metas.Count(m => m.Id == activeMeta) != 1 || !sets.SequenceEqual(metas.Single(m => m.Id == activeMeta).Sets))
                    throw new InvalidDataException("Invalid active meta or set order");
                var identitiesBySet = metas.SelectMany(m => m.SetIds).GroupBy(p => p.Key);
                if (identitiesBySet.Any(g => g.Select(p => p.Value).Distinct().Count() != 1) ||
                    metas.SelectMany(m => m.SetIds).GroupBy(p => p.Value).Any(g => g.Select(p => p.Key).Distinct().Count() != 1))
                    throw new InvalidDataException("Conflicting meta set identity");
            }
            var knownSets = new HashSet<string>(metas.SelectMany(m => m.Sets), StringComparer.Ordinal);
            var activeExtras = metas.SingleOrDefault(m => m.Id == activeMeta)?.ExtraCards ?? Array.Empty<string>();
            var knownExtras = new HashSet<string>(metas.SelectMany(m => m.ExtraCards), StringComparer.Ordinal);
            var members = root.Element("Members").Elements("Card").Select(e => new Member(e)).ToArray();
            if (members.Length == 0 || members.Select(m => m.CardId).Distinct(StringComparer.Ordinal).Count() != members.Length ||
                members.Select(m => m.DbfId).Distinct().Count() != members.Length)
                throw new InvalidDataException("Duplicate or conflicting catalog members");
            foreach (var member in members)
            {
                if (member.Set == "INVALID" || member.Set == "UNKNOWN" ||
                    member.Scope != (sets.Contains(member.Set) || activeExtras.Contains(member.CardId) ? "Standard" :
                        knownSets.Contains(member.Set) || knownExtras.Contains(member.CardId) ? "Inactive" : "Past"))
                    throw new InvalidDataException("Unresolved or conflicting catalog set/scope: " + member.CardId);
                if (!new[] { "standard-module", "effect-module", "core-reprint", "core-rebalanced", "legacy" }.Contains(member.RegistrationKind))
                    throw new InvalidDataException("Unknown registration kind: " + member.CardId);
            }
            var dependencies = root.Element("Dependencies").Elements("Card").Select(e => new Dependency(e)).ToArray();
            if (dependencies.Select(d => d.CardId).Distinct(StringComparer.Ordinal).Count() != dependencies.Length ||
                dependencies.Select(d => d.DbfId).Distinct().Count() != dependencies.Length)
                throw new InvalidDataException("Duplicate catalog dependency identity");
            var identities = members.ToDictionary(m => m.CardId, m => m.DbfId, StringComparer.Ordinal);
            foreach (var dependency in dependencies)
            {
                if ((identities.TryGetValue(dependency.CardId, out int id) && id != dependency.DbfId) ||
                    identities.Any(pair => pair.Value == dependency.DbfId && pair.Key != dependency.CardId))
                    throw new InvalidDataException("Conflicting catalog dependency identity");
                identities[dependency.CardId] = dependency.DbfId;
            }
            foreach (string id in members.SelectMany(m => m.DependencyIds).Concat(dependencies.SelectMany(d => d.DependencyIds)))
                if (!identities.ContainsKey(id)) throw new InvalidDataException("Missing catalog dependency: " + id);
            var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var source in root.Elements("Source"))
            {
                string name = Required(source, "name"), hash = Required(source, "sha256");
                if (hash.Length != 64 || hash.Any(c => !Uri.IsHexDigit(c)) || hashes.ContainsKey(name))
                    throw new InvalidDataException("Invalid catalog provenance");
                hashes.Add(name, hash);
            }
            if (hashes.Count != 2 || !hashes.ContainsKey("cards.json.gz") || !hashes.ContainsKey("set-overrides.json"))
                throw new InvalidDataException("Missing catalog provenance");
            return new OfflinePoolPolicy(version, build, sets, members, dependencies, hashes, activeMeta, metas);
        }

        /// <summary>Explicit post-Cards-load check. Never called by the Cards static initializer.</summary>
        public void ValidateRegistration()
        {
            var cards = Cards.All.ToDictionary(c => c.Id, StringComparer.Ordinal);
            var standard = new HashSet<string>(CardSets.Client.StandardSets.CollectibleIds, StringComparer.Ordinal);
            bool Registered(Card card) => EffectModules.ByDbfId.ContainsKey(card.AssetId) || Reprints.ByDbfId.ContainsKey(card.AssetId)
                || RebalancedCore2026.ByDbfId.ContainsKey(card.AssetId) || CardDefs.Instance.Get.ContainsKey(card.Id);
            foreach (var member in Members)
            {
                if (!cards.TryGetValue(member.CardId, out var card) || card.AssetId != member.DbfId || !card.Collectible || !card.Implemented || !Registered(card))
                    throw new InvalidDataException("Unregistered/mismatched pool member: " + member.CardId);
                bool kind = member.RegistrationKind == "standard-module" ? standard.Contains(card.Id) && EffectModules.ByDbfId.ContainsKey(card.AssetId) :
                    member.RegistrationKind == "effect-module" ? EffectModules.ByDbfId.ContainsKey(card.AssetId) :
                    member.RegistrationKind == "core-reprint" ? Reprints.ByDbfId.ContainsKey(card.AssetId) :
                    member.RegistrationKind == "core-rebalanced" ? RebalancedCore2026.ByDbfId.ContainsKey(card.AssetId) : CardDefs.Instance.Get.ContainsKey(card.Id);
                if (!kind) throw new InvalidDataException("Pool registration kind mismatch: " + member.CardId);
            }
            foreach (var dependency in Dependencies)
                if (!cards.TryGetValue(dependency.CardId, out var card) || card.AssetId != dependency.DbfId || !Registered(card))
                    throw new InvalidDataException("Unregistered/mismatched pool dependency: " + dependency.CardId);
        }
    }
}
