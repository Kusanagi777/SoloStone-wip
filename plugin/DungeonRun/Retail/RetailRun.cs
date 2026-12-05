using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Model;
// The client assembly has a global Card type that shadows the engine's (see LocalNativeText.cs).
using EngineCard = SabberStoneCore.Model.Card;

// A retail solo adventure's run (design 5.2, plan Task 5): the class's starter and Hero Power, a boss per round drawn from the
// round's pool, hero Health from the data's curve, passive / treasure and loot offers after a won round, a loss (or a tie,
// owner Q5) ending the run, and the match plan of the current round. Pure: no client, Unity or profile type. Every random
// choice derives from the run seed through StableSeed and is stored in the state, so a restart shows the same boss and the
// same offers.

/// <summary>Where a retail run is. Members are appended only: the enum is serialized.</summary>
public enum RetailPhase { PreMatch, InMatch, Picks, Won, Lost }

/// <summary>An open passive or treasure offer: its kind ("passive" or "treasure") and the offered ids, in draw order.</summary>
public sealed class RetailOffer
{
    [XmlAttribute] public string Kind;
    public List<string> Offered = new List<string>();
}

/// <summary>One loot offer ("crate"): its title card (the bucket's label) and the cards it adds, in draw order.</summary>
public sealed class RetailBundle
{
    [XmlAttribute] public string Title;
    public List<string> Cards = new List<string>();
}

/// <summary>One retail run (XmlSerializer-ready; list fields are omitted when empty).</summary>
public sealed class RetailRunState
{
    [XmlAttribute] public string Adventure;
    [XmlAttribute] public string Class;
    [XmlAttribute] public string Hero;
    [XmlAttribute] public string Power;
    /// <summary>The encounter the run was lost to (null until a loss).</summary>
    [XmlAttribute] public string LostTo;
    [XmlAttribute] public long Seed;
    /// <summary>Rounds won; the current round is Wins + 1.</summary>
    [XmlAttribute] public int Wins;
    /// <summary>Matches begun in the run (a fault's restage counts again).</summary>
    [XmlAttribute] public int Attempt;
    [XmlAttribute] public RetailPhase Phase;
    /// <summary>The run deck: the starter, then each pick's cards and active treasures, in order.</summary>
    public List<string> Deck = new List<string>();
    /// <summary>Passive treasures held (run content keys), in pick order: the plan's PlayerTreasures.</summary>
    public List<string> Passives = new List<string>();
    /// <summary>Treasures taken into the deck (run content keys, or card ids of a "card" entry), in pick order.</summary>
    public List<string> Treasures = new List<string>();
    /// <summary>The run's bosses: one encounter id per round, in round order.</summary>
    public List<string> Bosses = new List<string>();
    public RetailOffer PendingTreasure;
    public List<RetailBundle> PendingLoot = new List<RetailBundle>();

    public bool ShouldSerializePassives() => Passives != null && Passives.Count > 0;
    public bool ShouldSerializeTreasures() => Treasures != null && Treasures.Count > 0;
    public bool ShouldSerializePendingLoot() => PendingLoot != null && PendingLoot.Count > 0;

    /// <summary>True while the run can still be played (not won or lost).</summary>
    [XmlIgnore] public bool Active => Phase != RetailPhase.Won && Phase != RetailPhase.Lost;

    /// <summary>A copy that shares this run's lists (read-only uses: <see cref="RetailRun.Unplayable"/>).</summary>
    internal RetailRunState ShallowCopy() => (RetailRunState)MemberwiseClone();
}

internal sealed class RetailRun
{
    // StableSeed streams (plan Task 5): boss draw (round), treasure offer (wins), loot offer (wins * 16 + slot); the match seed
    // (round) is this layer's own.
    internal const long BossStream = 1, TreasureStream = 2, LootStream = 3, MatchStream = 4;

    internal RetailAdventureData Data { get; }
    internal DungeonRun Shared { get; }

    internal RetailRun(RetailAdventureData data, DungeonRun shared)
    {
        Data = data ?? throw new ArgumentNullException(nameof(data));
        Shared = shared ?? throw new ArgumentNullException(nameof(shared));
    }

    // ------------------------------------------------------------------ a new run

    /// <summary>A new run of <paramref name="cls"/> (an engine CardClass name the data lists) on <paramref name="seed"/>.</summary>
    internal RetailRunState NewRun(string cls, long seed)
    {
        var row = Data.FindClass(cls) ?? throw new ArgumentException("The adventure " + Data.Id + " has no class " + (cls ?? "(none)") + ".", nameof(cls));
        var s = new RetailRunState
        {
            Adventure = Data.Id, Class = row.Class, Hero = row.Hero, Power = row.Power, Seed = seed, Phase = RetailPhase.PreMatch,
            Deck = new List<string>(row.Starter),
        };
        // No repeats (owner Q5) count per boss, not per encounter (owner 2026-12-05, review M7): a boss's rank-1 and rank-2
        // encounters (Candlebeard 12/31, ...) exclude each other.
        var drawn = new HashSet<string>(StringComparer.Ordinal);
        foreach (var round in Data.Rounds)
        {
            var candidates = round.Pool.Where(id => Data.BossesRepeat || !drawn.Contains(BossOf(id))).ToList();
            if (candidates.Count == 0) throw new InvalidDataException("Round " + round.Round + " of " + Data.Id + " has no boss left to draw.");
            int seedOf = StableSeed.Derive(seed, BossStream, round.Round);
            s.Bosses.Add(round.Weights.Count == 0 ? candidates[StableSeed.Index(seedOf, candidates.Count)]
                : Weighted(candidates, id => round.Weights.TryGetValue(id, out int w) ? Math.Max(1, w) : 1, seedOf));
            drawn.Add(BossOf(s.Bosses[s.Bosses.Count - 1]));
        }
        return s;
    }

    /// <summary>
    /// The boss an encounter is a form of: its row's name (a boss's rank-1 and rank-2 encounters share it), or the id itself
    /// when the row has none.
    /// </summary>
    internal string BossOf(string encounter)
    {
        string name = Shared.Data.Bosses.FirstOrDefault(b => b.Id == encounter)?.Name;
        return string.IsNullOrEmpty(name) ? encounter : name;
    }

    // ------------------------------------------------------------------ the current round

    /// <summary>The current round (1-based).</summary>
    internal static int Round(RetailRunState s) => Math.Min(s.Wins + 1, s.Bosses.Count);

    internal int HeroHealth(RetailRunState s) => Data.Health.Start + Data.Health.PerWin * s.Wins;

    internal string CurrentBoss(RetailRunState s) => s.Bosses[s.Wins];

    internal DungeonRunBoss CurrentBossRow(RetailRunState s) => Shared.Data.Boss(CurrentBoss(s));

    /// <summary>The current boss's Health: the round's ruled Health (owner Q3), or the encounter's printed Health.</summary>
    internal int BossHealth(RetailRunState s) => Data.RoundAt(Round(s))?.BossHealth ?? PrintedHealth(CurrentBossRow(s));

    /// <summary>
    /// An encounter's printed Health: its row's own "health" when it has one, else its hero card's Health (the client's boss
    /// hero card, research section 6).
    /// </summary>
    internal static int PrintedHealth(DungeonRunBoss boss) => boss.Health ?? Cards.FromId(boss.HeroCard).Health;

    internal int BossManaBonus(RetailRunState s) => Data.RoundAt(Round(s))?.BossManaBonus ?? 0;

    /// <summary>The engine seed of the current round's match; a restaged round keeps it.</summary>
    internal static int MatchSeed(RetailRunState s) => StableSeed.Derive(s.Seed, MatchStream, Round(s)) & int.MaxValue;

    /// <summary>The boss deck of <paramref name="encounter"/>: the adventure's restored deck when it has one, else the encounter's.</summary>
    internal IReadOnlyList<string> BossDeckOf(DungeonRunBoss encounter) =>
        Data.BossDecks.TryGetValue(encounter.Id, out var own) ? own.Cards : Shared.Data.BossDecks[encounter.Deck];

    // ------------------------------------------------------------------ the match plan

    /// <summary>The current round's match plan (PreMatch only).</summary>
    internal RunMatchPlan BuildPlan(RetailRunState s)
    {
        if (s.Phase != RetailPhase.PreMatch) throw new InvalidOperationException("A match starts only from pre-match (the run is " + s.Phase + ").");
        var row = Data.FindClass(s.Class) ?? throw new InvalidDataException("The run's class " + s.Class + " is not a class of " + Data.Id + ".");
        var boss = CurrentBossRow(s);
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId(s.Hero ?? row.Hero),
            PlayerHeroPowerId = DungeonRunSetup.PlanPower(s.Power ?? row.Power, s.Passives),
            PlayerTreasures = new List<string>(s.Passives),
            PlayerDeck = s.Deck.Select(Cards.FromId).ToList(),
            PlayerHeroHealth = HeroHealth(s),
            BossHero = Cards.FromId(boss.HeroCard),
            BossHeroPowerId = boss.Power,
            BossHealth = BossHealth(s),
            BossStartManaBonus = BossManaBonus(s),
            // The admission lists of a catalog run: the run player may generate Secrets (the boss's prior covers them).
            ExcludedGenerated = DungeonRunAdmission.GeneratedRejects(true),
            ExcludedGeneratedBoss = DungeonRunAdmission.GeneratedRejectsBoss(true),
            PlayerGeneratedSecrets = true,
            RunContext = new RunContext(s.Wins, null, TreasurePool(), null, s.Deck, null, null, ClassesOf(s)),
            // Retail (research section 6 [W-DR], owner 2026-12-05 I1): the player always goes first and nobody gets The Coin.
            NoCoin = true,
        };
        Shared.ApplyBossFields(boss, plan, BossDeckOf(boss), null, true, s.Hero ?? row.Hero);
        return plan;
    }

    // ------------------------------------------------------------------ a stored run that no longer builds

    /// <summary>
    /// Why the stored active run <paramref name="s"/> can no longer be played under these rules (a hand-edited or damaged run,
    /// or a data or engine change that dropped one of its bosses or cards); null when it can, and for an ended run. It checks
    /// the class, the boss list, the open offers and the current round's match plan, built as the fight would build it.
    /// </summary>
    internal string Unplayable(RetailRunState s)
    {
        if (s == null || !s.Active) return null;
        try
        {
            if (s.Adventure != Data.Id) return "it is a run of " + (s.Adventure ?? "(no adventure)") + ", not " + Data.Id;
            if (Data.FindClass(s.Class) == null) return "its class " + (s.Class ?? "(none)") + " is not a class of " + Data.Id;
            if (s.Bosses == null || s.Bosses.Count != Data.Rounds.Count)
                return "it has " + (s.Bosses?.Count ?? 0) + " bosses for " + Data.Rounds.Count + " rounds";
            if (s.Wins < 0 || s.Wins >= s.Bosses.Count) return "its " + s.Wins + " wins are outside its " + s.Bosses.Count + " rounds";
            foreach (string id in s.Bosses)
                if (Shared.Data.Bosses.All(b => b.Id != id)) return "its boss " + (id ?? "(none)") + " is not an encounter";
            foreach (string id in s.Deck ?? new List<string>())
                if (id == null || !Known(id)) return "its deck card " + (id ?? "(none)") + " is not an engine card";
            foreach (string id in s.PendingTreasure?.Offered ?? new List<string>())
            {
                string card = id == null ? null : DeckCardOf(Data.FindTreasureEntry(id) ?? new RetailTreasureEntry { Id = id });
                bool ok = card != null ? Known(card)
                    : id != null && DungeonRunContent.TryGet(id, out var content) && content.Kind == RunContentKind.PassiveTreasure;
                if (!ok) return "its offered treasure " + (id ?? "(none)") + " is unknown";
            }
            foreach (var bundle in s.PendingLoot ?? new List<RetailBundle>())
                foreach (string id in bundle.Cards)
                    if (id == null || !Known(id)) return "its offered loot card " + (id ?? "(none)") + " is not an engine card";
            // The current round's fight, as PrepareFight builds it (a run in Picks: the next fight with the deck it holds now).
            var probe = s.ShallowCopy();
            probe.Phase = RetailPhase.PreMatch;
            var plan = BuildPlan(probe);
            DungeonRunSetup.Configure(new SabberStoneCore.Config.GameConfig(), plan);
            DungeonRunBossPilot.Build(CurrentBossRow(probe), plan, Shared.Data, runClasses: new[] { probe.Class });
            return null;
        }
        catch (Exception failure) { return failure.GetType().Name + ": " + failure.Message; }
    }

    /// <summary>
    /// Deletes every active run of <paramref name="save"/> that no longer builds (owner 2026-12-05, review M5): the record keeps
    /// its progress (nothing is counted, the run is not a loss) and the player starts a new run. Adventures with no rules
    /// (<paramref name="rulesOf"/> null: disabled or unknown) keep their runs. Returns one line per deleted run.
    /// </summary>
    internal static List<string> DropUnplayable(RetailAdventureSave save, Func<string, RetailRun> rulesOf)
    {
        var dropped = new List<string>();
        foreach (var record in save?.Adventures ?? new List<RetailAdventureRecord>())
        {
            if (record.Run == null || !record.Run.Active) continue;
            var rules = rulesOf(record.Adventure);
            string why = rules?.Unplayable(record.Run);
            if (why == null) continue;
            dropped.Add(record.Adventure + " mode " + record.Mode + ": the stored " + record.Run.Class + " run at round "
                + (record.Run.Wins + 1) + " no longer builds and was deleted (" + why + ")");
            record.Run = null;
        }
        return dropped;
    }

    /// <summary>
    /// The treasure ids a match may add to the run deck (RunContext.TreasurePool: the Treasure Vault's Coffers, owner Q9): the
    /// card each "treasure"-kind pool entry puts in the deck (its run shell, or the card itself), scripted ones only, ordinal.
    /// </summary>
    internal List<string> TreasurePool()
    {
        var ids = new List<string>();
        foreach (var pick in Data.Picks.Where(p => p.Kind == RetailAdventureData.KindTreasure).Select(p => p.Pool).Distinct())
            foreach (var entry in Data.TreasurePools[pick])
            {
                string id = DeckCardOf(entry);
                if (id == null) continue;
                EngineCard card;
                try { card = Cards.FromId(id); } catch { card = null; }
                if (card != null && SabberStoneCore.CardSets.Client.WaveGate.Implemented(card)) ids.Add(id);
            }
        return ids.Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal).ToList();
    }

    private static IEnumerable<SabberStoneCore.Enums.CardClass> ClassesOf(RetailRunState s)
    {
        if (Enum.TryParse(s.Class, out SabberStoneCore.Enums.CardClass c) && c != SabberStoneCore.Enums.CardClass.INVALID) yield return c;
    }

    // ------------------------------------------------------------------ match lifecycle

    internal void BeginMatch(RetailRunState s)
    {
        if (s.Phase != RetailPhase.PreMatch) throw new InvalidOperationException("A match starts only from pre-match (the run is " + s.Phase + ").");
        s.Phase = RetailPhase.InMatch;
        s.Attempt++;
    }

    /// <summary>A run loaded mid-match resumes at that round's pre-match: the same boss, deck and Health.</summary>
    internal void Resume(RetailRunState s)
    {
        if (s.Phase == RetailPhase.InMatch) s.Phase = RetailPhase.PreMatch;
    }

    /// <summary>
    /// Records the current match. A win (or a fight a script ended with no loss) applies the match's deck edits, then ends the
    /// run after the last round or opens the round's offers; a loss, concede or turn limit ends the run (LostTo); a tie follows
    /// the data (owner Q5: a loss); a fault restages the round. Returns the result parts that were refused.
    /// </summary>
    internal List<string> RecordOutcome(RetailRunState s, DungeonRunOutcome outcome, RunMatchResult result, RunMatchEnd end = null)
    {
        var notes = new List<string>();
        if (s.Phase != RetailPhase.InMatch) throw new InvalidOperationException("No match in progress (the run is " + s.Phase + ").");
        if (end != null && end.NoLoss && outcome != DungeonRunOutcome.Fault) outcome = DungeonRunOutcome.Win;
        if (outcome == DungeonRunOutcome.Fault) { s.Phase = RetailPhase.PreMatch; return notes; }
        if (outcome == DungeonRunOutcome.Tie && Data.Tie == RetailAdventureData.TieRetry) { s.Phase = RetailPhase.PreMatch; return notes; }
        if (outcome != DungeonRunOutcome.Win)
        {
            s.LostTo = CurrentBoss(s);
            s.Phase = RetailPhase.Lost;
            return notes;
        }
        notes.AddRange(ApplyMatchResult(s, result));
        s.Wins++;
        if (s.Wins >= s.Bosses.Count) { s.Phase = RetailPhase.Won; return notes; }
        OpenOffers(s);
        return notes;
    }

    /// <summary>
    /// A won match's run deck edits (RunMatchResult.Edits: LOOTA_805 / LOOTA_813 adds, a Coffer's treasure), all or none: slot
    /// indices are the plan's deck order (the run deck when the match began). A power override and a next-fight bonus are not
    /// part of this adventure and are refused.
    /// </summary>
    internal static List<string> ApplyMatchResult(RetailRunState s, RunMatchResult result)
    {
        var notes = new List<string>();
        if (result == null || result.IsEmpty) return notes;
        if (result.Edits.Count > 0)
        {
            var slots = new List<string>(s.Deck);
            var adds = new List<string>();
            string refused = null;
            foreach (var e in result.Edits)
            {
                if (e.Op != RunEdit.OpAdd && (e.SlotIndex < 0 || e.SlotIndex >= slots.Count || slots[e.SlotIndex] == null)) { refused = "a match edit names a slot outside the deck"; break; }
                if (e.CardId != null && !Known(e.CardId)) { refused = e.CardId + " is not an engine card"; break; }
                if (e.Op == RunEdit.OpAdd) adds.Add(e.CardId);
                else if (e.Op == RunEdit.OpReplace) slots[e.SlotIndex] = e.CardId;
                else slots[e.SlotIndex] = null;
            }
            if (refused != null) notes.Add("edits refused: " + refused);
            else s.Deck = slots.Where(id => id != null).Concat(adds).ToList();
        }
        if (result.SlotLogAppends.Count > 0) notes.Add("slot logs refused: a retail run keeps no card records");
        if (result.PowerOverride != null) notes.Add("power override refused: not part of this adventure");
        if (result.NextFight != null && !result.NextFight.IsEmpty) notes.Add("next-fight bonus refused: not part of this adventure");
        return notes;
    }

    private static bool Known(string id)
    {
        try { return Cards.FromId(id) != null; } catch { return false; }
    }

    // ------------------------------------------------------------------ offers and picks

    // After a won round that is not the last: the round's passive or treasure offer (Picks with that round's afterRound) and
    // the loot offer. Both are drawn now and stored, so a restart shows the same options.
    private void OpenOffers(RetailRunState s)
    {
        s.PendingTreasure = null;
        s.PendingLoot = new List<RetailBundle>();
        var pick = Data.Picks.FirstOrDefault(p => p.AfterRound == s.Wins);
        if (pick != null)
        {
            var offered = DrawTreasures(s, pick);
            if (offered.Count > 0) s.PendingTreasure = new RetailOffer { Kind = pick.Kind, Offered = offered };
        }
        s.PendingLoot = DrawLoot(s);
        s.Phase = s.PendingTreasure != null || s.PendingLoot.Count > 0 ? RetailPhase.Picks : RetailPhase.PreMatch;
    }

    /// <summary>
    /// The treasure offer after a won round: up to TreasureOffer.Options distinct entries of the pick's pool (owner Q9), each
    /// in the run's class and that round when the entry names classes or rounds, none the run already holds, drawn without
    /// replacement (stream 2, the wins count, then the draw).
    /// </summary>
    internal List<string> DrawTreasures(RetailRunState s, RetailPick pick)
    {
        var candidates = Data.TreasurePools[pick.Pool]
            .Where(t => (t.Classes.Count == 0 || t.Classes.Contains(s.Class)) && (t.Rounds.Count == 0 || t.Rounds.Contains(pick.AfterRound))
                && (!Data.TreasureOffer.ExcludeOwned || !Owns(s, t)))
            .Select(t => t.Id).ToList();
        if (Data.TreasureOffer.Distinct) candidates = candidates.Distinct(StringComparer.Ordinal).ToList();
        var offered = new List<string>();
        for (int k = 0; k < Data.TreasureOffer.Options && candidates.Count > 0; k++)
        {
            int at = StableSeed.Index(StableSeed.Derive(s.Seed, TreasureStream, s.Wins, k), candidates.Count);
            offered.Add(candidates[at]);
            if (Data.TreasureOffer.Distinct) candidates.RemoveAt(at);
        }
        return offered;
    }

    /// <summary>Whether the run holds <paramref name="t"/>: as a passive, a treasure taken, or its deck card (a Coffer's treasure).</summary>
    internal bool Owns(RetailRunState s, RetailTreasureEntry t)
    {
        if (s.Passives.Contains(t.Id) || s.Treasures.Contains(t.Id)) return true;
        string card = DeckCardOf(t);
        return card != null && s.Deck.Contains(card);
    }

    /// <summary>
    /// The card a treasure entry puts in the run deck: the card itself for a "card" entry, the run shell of an active treasure;
    /// null for a passive (it is held, not dealt).
    /// </summary>
    internal string DeckCardOf(RetailTreasureEntry t)
    {
        if (t.Card) return t.Id;
        var treasure = Shared.Data.FindTreasure(t.Id);
        if (treasure == null || !treasure.Active) return null;
        return DungeonRunContent.TryGet(t.Id, out var content) ? content.ShellId : null;
    }

    /// <summary>
    /// The loot offer after a won round (owner Q8): Loot.Offers crates of the run's class (and neutral crates when the data
    /// allows), distinct when DistinctBuckets, each drawn by weight (synergy: SynergyBase + SynergyPerSharedCard x the distinct
    /// pool cards already in the deck; uniform: 1) without replacement; each crate's CardsPerBundle cards drawn uniformly from
    /// its pool, with replacement when Duplicates (stream 3, wins x 16 + slot; draw 0 the crate, draw 1.. the cards).
    /// </summary>
    internal List<RetailBundle> DrawLoot(RetailRunState s)
    {
        var bundles = new List<RetailBundle>();
        var candidates = Data.BucketsOf(s.Class).Concat(Data.Loot.NeutralBuckets ? Data.BucketsOf("NEUTRAL") : Enumerable.Empty<RetailBucket>())
            .Where(b => b.Members.Count > 0).ToList();
        var deck = new HashSet<string>(s.Deck, StringComparer.Ordinal);
        for (int slot = 0; slot < Data.Loot.Offers && candidates.Count > 0; slot++)
        {
            long component = s.Wins * 16L + slot;
            var bucket = Weighted(candidates, b => LootWeight(deck, b), StableSeed.Derive(s.Seed, LootStream, component, 0));
            if (Data.Loot.DistinctBuckets) candidates.Remove(bucket);
            var pool = new List<string>(bucket.Members);
            var bundle = new RetailBundle { Title = bucket.Title };
            for (int c = 0; c < Data.Loot.CardsPerBundle && pool.Count > 0; c++)
            {
                int at = StableSeed.Index(StableSeed.Derive(s.Seed, LootStream, component, c + 1), pool.Count);
                bundle.Cards.Add(pool[at]);
                if (!Data.Loot.Duplicates) pool.RemoveAt(at);
            }
            bundles.Add(bundle);
        }
        return bundles;
    }

    /// <summary>
    /// A crate's draw weight against the run deck <paramref name="deck"/> (owner Q8, provisional reading): synergy gives
    /// SynergyBase + SynergyPerSharedCard x the distinct cards of the crate's pool already in the deck (at least 1); uniform 1.
    /// </summary>
    internal int LootWeight(ISet<string> deck, RetailBucket b) => Data.Loot.Weighting == RetailAdventureData.WeightingSynergy
        ? Math.Max(1, Data.Loot.SynergyBase + Data.Loot.SynergyPerSharedCard * b.Members.Distinct(StringComparer.Ordinal).Count(deck.Contains))
        : 1;

    /// <summary>Takes offer <paramref name="index"/> of the open passive or treasure offer.</summary>
    internal void PickTreasure(RetailRunState s, int index)
    {
        if (s.Phase != RetailPhase.Picks || s.PendingTreasure == null) throw new InvalidOperationException("No treasure is on offer.");
        if (index < 0 || index >= s.PendingTreasure.Offered.Count) throw new ArgumentOutOfRangeException(nameof(index));
        string id = s.PendingTreasure.Offered[index];
        var entry = Data.FindTreasureEntry(id) ?? new RetailTreasureEntry { Id = id };
        string card = DeckCardOf(entry);
        if (card != null)
        {
            s.Deck.Add(card);
            s.Treasures.Add(id);
        }
        else s.Passives.Add(id);
        s.PendingTreasure = null;
        if (s.PendingLoot.Count == 0) s.Phase = RetailPhase.PreMatch;
    }

    /// <summary>Takes loot offer <paramref name="index"/> (after the treasure offer, when one is open): its cards join the deck.</summary>
    internal void PickLoot(RetailRunState s, int index)
    {
        if (s.Phase != RetailPhase.Picks || s.PendingLoot.Count == 0) throw new InvalidOperationException("No loot is on offer.");
        if (s.PendingTreasure != null) throw new InvalidOperationException("The treasure offer is picked first.");
        if (index < 0 || index >= s.PendingLoot.Count) throw new ArgumentOutOfRangeException(nameof(index));
        s.Deck.AddRange(s.PendingLoot[index].Cards);
        s.PendingLoot = new List<RetailBundle>();
        s.Phase = RetailPhase.PreMatch;
    }

    // ------------------------------------------------------------------ seeded helpers

    private static T Weighted<T>(IList<T> items, Func<T, int> weight, int seed)
    {
        int total = items.Sum(weight);
        int roll = StableSeed.Index(seed, total);
        foreach (var item in items)
        {
            roll -= weight(item);
            if (roll < 0) return item;
        }
        return items[items.Count - 1];
    }
}
