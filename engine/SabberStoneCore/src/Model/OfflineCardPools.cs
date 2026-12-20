using SabberStoneCore.Identity;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Model
{
    public static class OfflineCardPools
    {
        private static readonly CardClass[] PlayableClasses = PoolRequirement.PlayableClasses.Select(PoolRequirement.HeroClass).ToArray();
        private static readonly int PlayableClassMask = PlayableClasses.Aggregate(0, (mask, c) => mask | 1 << ((int)c - 1));
        // The key carries the pool format, its data key ("" for Standard and Classic, "wild:" + WildFormat.OpenedKey for Wild,
        // "combined:" + CombinedUniverse.Key for Combined) and the unlocked conditional ban groups, so a Wild pick and a Standard
        // pick of one filter never share a cache entry.
        private static readonly ConcurrentDictionary<(string, GenerationFormat, CardClass, OfflinePoolFilter, int, PoolDestination, bool, int, GenerationBans.Groups, string), IReadOnlyList<Card>> Cache =
            new ConcurrentDictionary<(string, GenerationFormat, CardClass, OfflinePoolFilter, int, PoolDestination, bool, int, GenerationBans.Groups, string), IReadOnlyList<Card>>();

        /// <summary>The playable classes, in the order <see cref="PrintedClassMask"/> reads them.</summary>
        internal static IReadOnlyList<CardClass> PlayableClassList => PlayableClasses;

        public static int PrintedClassMask(Card source)
        {
            if (source == null || source.Class == CardClass.NEUTRAL && source[GameTag.MULTIPLE_CLASSES] == 0 && source.MultiClassGroup == 0)
                return 0;
            int mask = 0;
            foreach (var c in PlayableClasses)
                if (CardClassRules.IsAllowedInDeck(source, c)) mask |= 1 << ((int)c - 1);
            return mask;
        }

        /// <summary>The Standard-format candidates (no game, so no Wild pool).</summary>
        // The unlocked conditional groups come from the acting controller's starting deck (GenerationBans.Unlocked);
        // callers without a controller keep the default: no conditional group unlocked.
        public static IReadOnlyList<Card> Candidates(OfflinePoolManifest manifest, CardClass heroClass,
            OfflinePoolFilter filter, int sourceDbfId, PoolDestination destination = PoolDestination.Hand, int? sourceClassMask = null,
            GenerationBans.Groups unlocked = GenerationBans.Groups.None) =>
            Candidates(manifest, Config.GenerationFormat.Standard, heroClass, filter, sourceDbfId, destination, true, sourceClassMask, unlocked);

        private static IReadOnlyList<Card> Candidates(OfflinePoolManifest manifest, GenerationFormat poolFormat, CardClass heroClass,
            OfflinePoolFilter filter, int sourceDbfId, PoolDestination destination, bool allowDiscoverFallback,
            int? sourceClassMask, GenerationBans.Groups unlocked, RewindFormat.Point rewind = null)
        {
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (!Enum.IsDefined(typeof(PoolDestination), destination)) throw new ArgumentOutOfRangeException(nameof(destination));
            // Runtime definitions may keep another card's class under a neutral generated-token ID.
            int classes = allowDiscoverFallback && filter.DiscoverFallback && filter.ClassMode == PoolClassMode.ControllerAndNeutral
                ? (sourceClassMask ?? PrintedClassMask(Cards.FromAssetId(sourceDbfId))) & PlayableClassMask : 0;
            // A Wild game (GameConfig.PoolFormat) adds WildFormat's members to the Standard and Wild scopes, a Combined game (a
            // Wild-ruleset run match) CombinedUniverse's; Past is unchanged. Classic reads its own manifest like Standard.
            bool wild = poolFormat == GenerationFormat.Wild, combined = poolFormat == GenerationFormat.Combined;
            // Standard rewind (a Standard game with GameConfig.RewindPoint): the point's members replace today's Standard.
            if (poolFormat != GenerationFormat.Standard) rewind = null;
            string formatKey = wild ? "wild:" + RandomPools.WildFormat.OpenedKey : combined ? "combined:" + RandomPools.CombinedUniverse.Key
                : rewind != null ? "rewind:" + rewind.Id : "";
            return Cache.GetOrAdd((manifest.Hash, poolFormat, heroClass, filter, sourceDbfId, destination, allowDiscoverFallback, classes, unlocked, formatKey), _ => {
                int sourceIdentity = Cards.FromAssetId(sourceDbfId)?.Identity ?? sourceDbfId;
                var eligible = (filter.Scope == PoolScope.Past ? manifest.Past
                    : wild ? WildScope(manifest, filter.Scope == PoolScope.Wild)
                    : combined ? CombinedScope(manifest, filter.Scope == PoolScope.Wild)
                    : rewind != null ? (filter.Scope == PoolScope.Wild ? RewindFormat.Members(manifest, rewind).Concat(manifest.Past)
                        .GroupBy(m => m.DbfId).Select(g => g.First()).OrderBy(m => m.DbfId) : RewindFormat.Members(manifest, rewind))
                    : filter.Scope == PoolScope.Wild ? manifest.Standard.Concat(manifest.Past).OrderBy(m => m.DbfId)
                    : (IEnumerable<OfflinePoolPolicy.Member>)manifest.Standard)
                // The source's reprints are the source too (#225).
                .Where(m => !IsSource(m.DbfId, sourceDbfId, sourceIdentity) &&
                    // Colossal bodies may be generated off-board, never selected for a direct summon/transform.
                    // Tag 2247 marks a Colossal body; a Herald Colossal is conditionally banned with every other Herald card.
                    (!m.Tags.TryGetValue(2247, out int colossal) || colossal <= 0 ||
                        destination == PoolDestination.Hand || destination == PoolDestination.Deck)).ToArray();
                var selected = eligible.Where(m => Matches(m, heroClass, filter, unlocked)).ToArray();
                if (selected.Length == 0 && allowDiscoverFallback && filter.DiscoverFallback &&
                    filter.ClassMode == PoolClassMode.ControllerAndNeutral)
                {
                    // Unpinned empty-pool fallback; never fill a nonempty hero pool with source-class cards.
                    selected = eligible.Where(m => PlayableClasses.Any(c => (classes & 1 << ((int)c - 1)) != 0 && Matches(m, c, filter, unlocked))).ToArray();
                }
                return Array.AsReadOnly(selected.Select(OfflinePoolManifest.Definition).ToArray());
            });
        }

        // Standard (and Past, for the Wild scope) plus WildFormat's members, deduped by dbfId (the first, catalog, member
        // wins) and ordered by dbfId.
        private static IEnumerable<OfflinePoolPolicy.Member> WildScope(OfflinePoolManifest manifest, bool withPast)
        {
            var members = withPast ? manifest.Standard.Concat(manifest.Past) : manifest.Standard;
            var seen = new HashSet<int>();
            return members.Concat(RandomPools.WildFormat.WildMembers(manifest)).Where(m => seen.Add(m.DbfId)).OrderBy(m => m.DbfId).ToArray();
        }

        // CombinedUniverse's Standard members (and Past, for the Wild scope, less the exclusion list) plus its extra members,
        // deduped by dbfId (the first, catalog, member wins) and ordered by dbfId.
        private static IEnumerable<OfflinePoolPolicy.Member> CombinedScope(OfflinePoolManifest manifest, bool withPast)
        {
            var members = RandomPools.CombinedUniverse.StandardMembers(manifest);
            if (withPast) members = members.Concat(manifest.Past.Where(m => !RandomPools.CombinedUniverse.IsExcluded(m.CardId)));
            var seen = new HashSet<int>();
            return members.Concat(RandomPools.CombinedUniverse.ExtraMembers(manifest)).Where(m => seen.Add(m.DbfId)).OrderBy(m => m.DbfId).ToArray();
        }

        private static OfflinePoolManifest Manifest(Game game)
        {
            if (game == null) throw new ArgumentNullException(nameof(game));
            if (game.LegacyPoolReplay) throw new InvalidOperationException("Offline pools are unavailable in schema-2 legacy replay mode.");
            return game.OfflinePools ?? throw new InvalidOperationException("Offline pools require StartGame.");
        }

        private static bool IsSource(int dbfId, int sourceDbfId, int sourceIdentity) =>
            dbfId == sourceDbfId || sourceDbfId != 0 && Cards.FromAssetId(dbfId)?.Identity == sourceIdentity;

        // The acting controller unlocks their starting deck's conditional ban groups for the pool (#481); omitted means none.
        public static IReadOnlyList<Card> Candidates(Game game, CardClass heroClass,
            OfflinePoolFilter filter, int sourceDbfId, PoolDestination destination = PoolDestination.Hand, int? sourceClassMask = null,
            Controller controller = null) =>
            ForGame(game, Candidates(Manifest(game), game.PoolFormat, heroClass, filter, sourceDbfId, destination, true, sourceClassMask,
                GenerationBans.Unlocked(controller), RandomPools.MatchRandomPool.Rewind(game)));

        public static Card[] SampleDistinct(Game game, OfflinePoolFilter filter, CardClass heroClass, int sourceDbfId,
            PoolDestination destination = PoolDestination.Hand, int? sourceClassMask = null, Controller controller = null) =>
            SampleDistinct(Manifest(game), game.PoolFormat, game.Random, filter, heroClass, sourceDbfId, destination, sourceClassMask,
                GenerationBans.Unlocked(controller), game.ExcludesGeneratedSecretsNow, game);

        public static Card Pick(Game game, OfflinePoolFilter filter, CardClass heroClass, int sourceDbfId,
            PoolDestination destination = PoolDestination.Hand, Controller controller = null) =>
            Pick(Manifest(game), game.PoolFormat, game.Random, filter, heroClass, sourceDbfId, destination,
                GenerationBans.Unlocked(controller), game.ExcludesGeneratedSecretsNow, game);

        /// <summary>Whether <see cref="Pick(Game, OfflinePoolFilter, CardClass, int, PoolDestination, Controller)"/> would find a card:
        /// the same pool, and no random draw.</summary>
        public static bool CanPick(Game game, OfflinePoolFilter filter, CardClass heroClass, int sourceDbfId,
            PoolDestination destination = PoolDestination.Hand, Controller controller = null) =>
            ForGame(game, Candidates(Manifest(game), game.PoolFormat, heroClass, filter, sourceDbfId, destination, false, null,
                GenerationBans.Unlocked(controller), RandomPools.MatchRandomPool.Rewind(game))).Count > 0;

        // Run games (GameConfig.Player1/Player2ExcludeGeneratedSecrets, per generating controller) never generate Secrets. The filtered list is kept per pool list,
        // and the pool lists are themselves cached, so each filtered pool is built once.
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IReadOnlyList<Card>, IReadOnlyList<Card>> WithoutSecrets =
            new System.Runtime.CompilerServices.ConditionalWeakTable<IReadOnlyList<Card>, IReadOnlyList<Card>>();

        // Run games may also list card ids generation never yields (GameConfig.ExcludedGeneratedIds). With no ids the
        // Secret-only path above is used unchanged; with ids, each filtered pool is kept per pool list and per id set.
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IReadOnlyList<Card>, System.Collections.Concurrent.ConcurrentDictionary<string, IReadOnlyList<Card>>> WithoutListed =
            new System.Runtime.CompilerServices.ConditionalWeakTable<IReadOnlyList<Card>, System.Collections.Concurrent.ConcurrentDictionary<string, IReadOnlyList<Card>>>();

        /// <summary>
        /// <paramref name="pool"/> less what this game's generation filter blocks for the generating controller
        /// (<see cref="Game.BlocksGenerated"/>: a run match's Secrets rule and <see cref="Game.ExcludedGeneratedIds"/>). Step 9
        /// (generation hygiene, D15): the engine's generation pools read from the frozen legacy inputs (LegacyGenerationV1)
        /// and the Cards.cs pools built from them pass through here. Outside a filtered game (selfplay, randplay, every
        /// non-run game) the same list is returned, so the random draws over it do not change; a filtered pool is cached per
        /// pool list and filter key. Order is kept.
        /// </summary>
        internal static IReadOnlyList<Card> ForGame(Game game, IReadOnlyList<Card> pool)
        {
            if (game == null || pool == null || !game.FiltersGenerated) return pool;
            if (!game.FiltersGeneratedIds) return game.ExcludesGeneratedSecretsNow ? NoSecrets(pool) : pool;
            var byKey = WithoutListed.GetValue(pool, _ => new System.Collections.Concurrent.ConcurrentDictionary<string, IReadOnlyList<Card>>(StringComparer.Ordinal));
            return byKey.GetOrAdd(game.GeneratedFilterKey, _ =>
                pool.Any(game.BlocksGenerated) ? Array.AsReadOnly(pool.Where(card => !game.BlocksGenerated(card)).ToArray()) : pool);
        }

        // The array form of a filtered pool, kept per filtered list (itself cached), so a call site that works on arrays gets
        // the same array back on every call.
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IReadOnlyList<Card>, Card[]> AsArrays =
            new System.Runtime.CompilerServices.ConditionalWeakTable<IReadOnlyList<Card>, Card[]>();

        /// <summary><see cref="ForGame(Game, IReadOnlyList{Card})"/> for a call site that holds an array: the same array when nothing is filtered.</summary>
        internal static Card[] ForGame(Game game, Card[] pool)
        {
            if (game == null || pool == null || !game.FiltersGenerated) return pool;
            var filtered = ForGame(game, (IReadOnlyList<Card>)pool);
            return ReferenceEquals(filtered, pool) ? pool : AsArrays.GetValue(filtered, list => list.ToArray());
        }

        /// <summary>
        /// Every card id the engine's frozen legacy generation pools can yield (LegacyGenerationV1: the format, class, cost,
        /// rarity, Beast-part, Lackey, Discover, Potion, Adapt, Un'Goro pack and past-Legendary pools; an entourage is a fixed
        /// list of its source card and is not included). Distinct, ordinal. Public data for the run's generation exclusions (the
        /// plugin's DungeonRunAdmission lists the unscripted ones, step 9 D15) and for checks that enumerate the pools.
        /// </summary>
        public static IReadOnlyList<string> LegacyGeneratedIds() => LegacyIds.Value;

        /// <summary>The pool names behind <see cref="LegacyGeneratedIds"/> (entourages excluded), ordinal.</summary>
        public static IReadOnlyList<string> LegacyPoolNames() => LegacyNames.Value;

        /// <summary>The card ids of one pool of <see cref="LegacyPoolNames"/>, in pool order, duplicates kept.</summary>
        public static IReadOnlyList<string> LegacyPool(string name) => Array.AsReadOnly(LegacyGenerationV1.Ids(name));

        private static readonly Lazy<string[]> LegacyNames = new Lazy<string[]>(() => LegacyGenerationV1.Names
            .Where(n => !n.StartsWith("Entourage/", StringComparison.Ordinal)).OrderBy(n => n, StringComparer.Ordinal).ToArray());

        private static readonly Lazy<string[]> LegacyIds = new Lazy<string[]>(() => LegacyNames.Value
            .SelectMany(LegacyGenerationV1.Ids).Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal).ToArray());

        private static IReadOnlyList<Card> NoSecrets(IReadOnlyList<Card> pool) =>
            WithoutSecrets.GetValue(pool, list => list.Any(card => card.IsSecret) ? Array.AsReadOnly(list.Where(card => !card.IsSecret).ToArray()) : list);

        private static bool Matches(OfflinePoolPolicy.Member m, CardClass heroClass, OfflinePoolFilter f,
            GenerationBans.Groups unlocked, bool admitted = false)
        {
            string hero = ClassName(heroClass);
            bool classMatch = f.ClassMode == PoolClassMode.Any ||
                (f.ClassMode == PoolClassMode.ControllerAndNeutral && (m.Classes.Contains(hero) || m.Classes.Contains("NEUTRAL"))) ||
                (f.ClassMode == PoolClassMode.OtherClass && !m.Classes.Contains(hero) && !m.Classes.Contains("NEUTRAL")) ||
                (f.ClassMode == PoolClassMode.Exact && m.Classes.Contains(ClassName(f.ExactClass.Value)));
            // Cost and Attack as the engine plays them: the catalog pins the 37.0 numbers, RetailBalance changes some since.
            int attack = CardSets.Client.RetailBalance.Current(m.CardId, GameTag.ATK, m.Attack);
            int cost = CardSets.Client.RetailBalance.Current(m.CardId, GameTag.COST, m.Cost);
            bool matches = (!f.ExactAttack.HasValue || attack == f.ExactAttack.Value) &&
                (!f.AttackParity.HasValue || attack % 2 == f.AttackParity.Value) &&
                (!f.CostParity.HasValue || cost % 2 == f.CostParity.Value) &&
                (f.CardIds == null || f.CardIds.Contains(m.CardId)) &&
                classMatch && (!f.Type.HasValue || m.Type == f.Type.Value.ToString()) &&
                (!f.MinCost.HasValue || cost >= f.MinCost.Value) && (!f.MaxCost.HasValue || cost <= f.MaxCost.Value) &&
                (!f.Race.HasValue || IsRace(m, f.Race.Value)) &&
                (!f.MultipleMinionTypes || m.Races.Count > 1 || m.Races.Contains("ALL")) &&
                (!f.SpellSchool.HasValue || School(m.SpellSchool) == f.SpellSchool.Value) &&
                (!f.Rarity.HasValue || m.Rarity == f.Rarity.Value.ToString()) &&
                (!f.Keyword.HasValue || HasKeyword(m, f.Keyword.Value));
            if (!matches) return false;
            // A union branch may bypass a generation ban only if the card matches that branch.
            admitted = admitted || GenerationBans.Allowed(f, m, unlocked);
            return f.AnyOf.Count == 0 ? admitted : f.AnyOf.Any(branch => Matches(m, heroClass, branch, unlocked, admitted));
        }

        private static bool HasKeyword(OfflinePoolPolicy.Member member, GameTag keyword)
        {
            if (member.Tags.TryGetValue((int)keyword, out int value) && value > 0) return true;
            if (keyword == GameTag.IMBUE) return ImbueRules.IsConsumer(Cards.FromId(member.CardId));
            return false;
        }

        // Native class 14 has no named value in the legacy engine enum.
        internal static string ClassName(CardClass value) => (int)value == 14 ? "DEMONHUNTER" : value.ToString();
        private static int School(string school)
        {
            switch (school)
            {
                case "NONE": return 0; case "ARCANE": return 1; case "FIRE": return 2;
                case "FROST": return 3; case "NATURE": return 4; case "HOLY": return 5;
                case "SHADOW": return 6; case "FEL": return 7;
                default: throw new InvalidOperationException("Unknown catalog spell school: " + school);
            }
        }
        private static bool IsRace(OfflinePoolPolicy.Member member, Race race)
        {
            // Same ALL/minion-type semantics as Card.IsRace, using pinned catalog metadata.
            if (race == Race.ALL) return member.Races.Contains("ALL");
            switch (race)
            {
                case Race.DRAENEI: case Race.UNDEAD: case Race.MURLOC: case Race.DEMON:
                case Race.MECHANICAL: case Race.ELEMENTAL: case Race.BEAST: case Race.TOTEM:
                case Race.PIRATE: case Race.DRAGON: case Race.QUILBOAR: case Race.NAGA:
                    return member.Races.Contains("ALL") || member.Races.Contains(race.ToString());
                default: return false;
            }
        }

        internal static Card[] SampleDistinct(OfflinePoolManifest manifest, Util.DeepCloneableRandom random,
            OfflinePoolFilter filter, CardClass heroClass, int sourceDbfId, PoolDestination destination = PoolDestination.Hand,
            int? sourceClassMask = null, GenerationBans.Groups unlocked = GenerationBans.Groups.None, bool noSecrets = false) =>
            SampleDistinct(manifest, GenerationFormat.Standard, random, filter, heroClass, sourceDbfId, destination, sourceClassMask, unlocked, noSecrets, null);

        private static Card[] SampleDistinct(OfflinePoolManifest manifest, GenerationFormat poolFormat, Util.DeepCloneableRandom random,
            OfflinePoolFilter filter, CardClass heroClass, int sourceDbfId, PoolDestination destination, int? sourceClassMask,
            GenerationBans.Groups unlocked, bool noSecrets, Game game)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var candidates = Candidates(manifest, poolFormat, heroClass, filter, sourceDbfId, destination, true, sourceClassMask, unlocked,
                RandomPools.MatchRandomPool.Rewind(game));
            if (game != null) candidates = ForGame(game, candidates);
            else if (noSecrets) candidates = NoSecrets(candidates);
            // Two printings of one card are one choice (#225): a pick that repeats a chosen card is dropped and redrawn, so a pool
            // without reprints consumes exactly the draws it always did.
            if (candidates.Count <= 3) return CardIdentity.Distinct(candidates.ToArray());
            var indices = Enumerable.Range(0, candidates.Count).ToArray();
            var result = new Card[3];
            int live = indices.Length;
            for (int i = 0; i < result.Length; i++)
            {
                if (live - i <= 0) return result.Take(i).ToArray();
                // Existing Game.Random API: Next(bound) consumes exactly one primitive draw.
                int j = i + random.Next(live - i);
                int swap = indices[i]; indices[i] = indices[j]; indices[j] = swap;
                Card pick = candidates[indices[i]];
                bool repeated = false;
                for (int k = 0; k < i; k++) if (result[k].IsSameCardAs(pick)) { repeated = true; break; }
                if (repeated)
                {
                    live--;
                    int tail = indices[live]; indices[live] = indices[i]; indices[i] = tail;
                    i--;
                    continue;
                }
                result[i] = pick;
            }
            return result;
        }

        internal static Card Pick(OfflinePoolManifest manifest, Util.DeepCloneableRandom random,
            OfflinePoolFilter filter, CardClass heroClass, int sourceDbfId, PoolDestination destination = PoolDestination.Hand,
            GenerationBans.Groups unlocked = GenerationBans.Groups.None, bool noSecrets = false) =>
            Pick(manifest, GenerationFormat.Standard, random, filter, heroClass, sourceDbfId, destination, unlocked, noSecrets, null);

        private static Card Pick(OfflinePoolManifest manifest, GenerationFormat poolFormat, Util.DeepCloneableRandom random,
            OfflinePoolFilter filter, CardClass heroClass, int sourceDbfId, PoolDestination destination, GenerationBans.Groups unlocked,
            bool noSecrets, Game game)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var candidates = Candidates(manifest, poolFormat, heroClass, filter, sourceDbfId, destination, false, null, unlocked,
                RandomPools.MatchRandomPool.Rewind(game));
            if (game != null) candidates = ForGame(game, candidates);
            else if (noSecrets) candidates = NoSecrets(candidates);
            return candidates.Count == 0 ? null : candidates[random.Next(candidates.Count)];
        }

        /// <summary>Pick with rejected cards left out first: the same pool and empty-pool fallback setting (off) as Pick, one Next(count) draw.
        /// The pool passes this game's generation filter first (<see cref="ForGame(Game, IReadOnlyList{Card})"/>), as in every other
        /// game overload: the same list outside a run match, so non-run draws do not change.</summary>
        internal static Card Pick(Game game, OfflinePoolFilter filter, CardClass heroClass, int sourceDbfId, PoolDestination destination, Func<Card, bool> exclude,
            Controller controller = null)
        {
            var candidates = ForGame(game, Candidates(Manifest(game), game.PoolFormat, heroClass, filter, sourceDbfId, destination, false, null,
                GenerationBans.Unlocked(controller), RandomPools.MatchRandomPool.Rewind(game))).Where(card => !exclude(card)).ToArray();
            return candidates.Length == 0 ? null : candidates[game.Random.Next(candidates.Length)];
        }
    }
}
