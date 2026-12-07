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

/// <summary>
/// One loot offer ("crate"): its title card (the bucket's label) and the cards it adds, in draw order. A boss drop (owner Q4,
/// Open O2 reading) has no title and one card.
/// </summary>
public sealed class RetailBundle
{
    [XmlAttribute] public string Title;
    public List<string> Cards = new List<string>();

    /// <summary>A beaten boss's drop (no title), not a crate.</summary>
    [XmlIgnore] public bool IsDrop => Title == null;
}

/// <summary>One run deck card's enchantment (a Heist tavern buff or discount): the deck slot and the enchantment card id.</summary>
public sealed class RetailDeckMod
{
    [XmlAttribute] public int Slot;
    [XmlAttribute] public string Enchantment;
}

/// <summary>
/// One line of a run deck card's "this run" record (DALA_718 Elistra the Immortal's spells, DALA_719 Soulreaper's Scythe's kills;
/// owner 2026-12-06): the deck slot and the card id, appended after a won fight (RunMatchResult.SlotLogAppends).
/// </summary>
public sealed class RetailSlotLog
{
    [XmlAttribute] public int Slot;
    [XmlAttribute] public string Card;
}

/// <summary>
/// A Heist tavern visit (plan 2026-12-06 Task 10), drawn once after the picks of a won round in "tavern.afterRounds" and stored,
/// so a restart shows the same host, boards and hand: the round it follows, the host's hero card and tavern name, the host's
/// minions, the run deck slots whose minions stand on the player's board, and the tavern cards in hand.
/// </summary>
public sealed class RetailTavernVisit
{
    [XmlAttribute] public int AfterRound;
    [XmlAttribute] public string Host;
    [XmlAttribute] public string Name;
    public List<string> HostMinions = new List<string>();
    public List<int> PlayerSlots = new List<int>();
    public List<string> Hand = new List<string>();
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
    /// <summary>The current fight's restarts so far (Rewind, Alternate Timeline): 0 before the first; the restaged match's seed.</summary>
    [XmlAttribute] public int RestartIndex;
    /// <summary>The restart sources the current fight used, in order, comma-joined (GILA_911, GILA_BOSS_48t); null before the first.</summary>
    [XmlAttribute] public string RestartSources;
    /// <summary>The run hero's damage an Alternate Timeline restart carries into the restaged fight (0 otherwise).</summary>
    [XmlAttribute] public int CarriedDamage;
    /// <summary>A shrine adventure's run (Rumble Run): the shrine it was started with, on the board in every fight; null otherwise.</summary>
    [XmlAttribute] public string Shrine;
    /// <summary>
    /// The current round's retried ties so far (a tie retry whose deal is reshuffled, trl-v1.json tie.deal, Open O5 provisional):
    /// the match seed takes it; 0 before the first tie and once the round is decided.
    /// </summary>
    [XmlAttribute] public int TieIndex;
    /// <summary>A Dalaran Heist run in Heroic mode: its bosses' decks are the Heroic lists (false: Normal, every other adventure).</summary>
    [XmlAttribute] public bool Heroic;

    public bool ShouldSerializePassives() => Passives != null && Passives.Count > 0;
    public bool ShouldSerializeTreasures() => Treasures != null && Treasures.Count > 0;
    public bool ShouldSerializePendingLoot() => PendingLoot != null && PendingLoot.Count > 0;
    // A run with no restart keeps its saved bytes (a LOOT save never has one).
    public bool ShouldSerializeRestartIndex() => RestartIndex != 0;
    public bool ShouldSerializeRestartSources() => !string.IsNullOrEmpty(RestartSources);
    public bool ShouldSerializeCarriedDamage() => CarriedDamage != 0;
    // A LOOT or GIL run never has a shrine or a retried tie: its saved bytes stay as they were.
    public bool ShouldSerializeShrine() => Shrine != null;
    public bool ShouldSerializeTieIndex() => TieIndex != 0;
    // ---- the retail Dalaran Heist (plan 2026-12-06 Tasks 8-10; each at its default on every other run, which then keeps its
    // saved bytes)
    /// <summary>A chapter adventure's run (the Dalaran Heist): its chapter, 1-5; 0 on every other run.</summary>
    [XmlAttribute] public int Chapter;
    /// <summary>The run's anomaly (a global rule card id, owner 2026-12-05 Q8), kept for the run; null for none.</summary>
    [XmlAttribute] public string Anomaly;
    /// <summary>The client DECK row the run started with (a chapter adventure's class deck); 0 on every other run.</summary>
    [XmlAttribute] public int DeckId;
    /// <summary>Run deck card enchantments (tavern buffs and discounts), by deck slot, in the order they were gained.</summary>
    public List<RetailDeckMod> DeckMods = new List<RetailDeckMod>();
    /// <summary>The deck slots whose cards always start in the opening hand (DALA_905 Right Hand Man), ascending.</summary>
    public List<int> Opening = new List<int>();
    /// <summary>Extra starting Health for the rest of the run (DALA_904 Good Food: +5 each).</summary>
    [XmlAttribute] public int HealthBonus;
    /// <summary>Commander Bolan's reward offer after his quest was completed (Kind "reward"), picked before the round's picks.</summary>
    public RetailOffer PendingReward;
    /// <summary>The tavern visit that is the next match (drawn after a won round's picks); null when the next match is a boss.</summary>
    public RetailTavernVisit Tavern;
    /// <summary>The rounds after which a tavern visit was played, in order (each at most once).</summary>
    public List<int> TavernsDone = new List<int>();
    /// <summary>
    /// The run deck cards' "this run" records (DALA_718, DALA_719; owner 2026-12-06), one line per entry, oldest first; a line whose
    /// slot is outside the deck or whose card the engine does not know is ignored (a damaged record reads as empty).
    /// </summary>
    public List<RetailSlotLog> SlotLogs = new List<RetailSlotLog>();

    // A LOOT, GIL or TRL run, or a Normal Heist run, keeps its saved bytes.
    public bool ShouldSerializeHeroic() => Heroic;
    public bool ShouldSerializeChapter() => Chapter != 0;
    public bool ShouldSerializeAnomaly() => Anomaly != null;
    public bool ShouldSerializeDeckId() => DeckId != 0;
    public bool ShouldSerializeDeckMods() => DeckMods != null && DeckMods.Count > 0;
    public bool ShouldSerializeOpening() => Opening != null && Opening.Count > 0;
    public bool ShouldSerializeHealthBonus() => HealthBonus != 0;
    public bool ShouldSerializePendingReward() => PendingReward != null;
    public bool ShouldSerializeTavern() => Tavern != null;
    public bool ShouldSerializeTavernsDone() => TavernsDone != null && TavernsDone.Count > 0;
    public bool ShouldSerializeSlotLogs() => SlotLogs != null && SlotLogs.Count > 0;

    /// <summary>True while the run can still be played (not won or lost).</summary>
    [XmlIgnore] public bool Active => Phase != RetailPhase.Won && Phase != RetailPhase.Lost;

    /// <summary>A copy that shares this run's lists (read-only uses: <see cref="RetailRun.Unplayable"/>).</summary>
    internal RetailRunState ShallowCopy() => (RetailRunState)MemberwiseClone();
}

internal sealed class RetailRun
{
    // StableSeed streams (plan Task 5): boss draw (round), treasure offer (wins), loot offer (wins * 16 + slot); the match seed
    // (round) is this layer's own; a shrine adventure's champion deck (round: BossDeckFor, derived, never stored); the shrine
    // offer (RetailProgressRules: ShrineOfferFor, the draw).
    internal const long BossStream = 1, TreasureStream = 2, LootStream = 3, MatchStream = 4, BossDeckStream = 5, ShrineStream = 6;
    /// <summary>The Heist's tavern visit draw (the round it follows, then the part: host, name, host minions, player slots, hand).</summary>
    internal const long TavernStream = 7;
    /// <summary>The Heist's anomaly preview (RetailProgressRules.EnsureAnomaly).</summary>
    internal const long AnomalyStream = 8;
    /// <summary>The component of <see cref="TreasureStream"/> Bolan's reward draws use (after the wins), apart from the treasure offer's draws.</summary>
    internal const long RewardDraw = 1000;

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
        // A shrine adventure (Rumble Run, owner 2026-12-05 Q2): the run class's own champion is never drawn; with no repeats the
        // eight rounds are a uniform order of the other eight champions. No champions (LOOT, GIL): nothing is excluded.
        string own = Data.Champions.TryGetValue(row.Class, out string champion) ? champion : null;
        foreach (var round in Data.Rounds)
        {
            var candidates = PoolFor(round, row.Class).Where(id => id != own && (Data.BossesRepeat || !drawn.Contains(BossOf(id)))).ToList();
            if (candidates.Count == 0) throw new InvalidDataException("Round " + round.Round + " of " + Data.Id + " has no boss left to draw.");
            int seedOf = StableSeed.Derive(seed, BossStream, round.Round);
            s.Bosses.Add(round.Weights.Count == 0 ? candidates[StableSeed.Index(seedOf, candidates.Count)]
                : Weighted(candidates, id => round.Weights.TryGetValue(id, out int w) ? Math.Max(1, w) : 1, seedOf));
            drawn.Add(BossOf(s.Bosses[s.Bosses.Count - 1]));
        }
        return s;
    }

    /// <summary>
    /// A new run of a shrine adventure (Rumble Run) on <paramref name="seed"/>: the shrine's class (<see cref="NewRun"/>: Rikkar of
    /// that class, its Hero Power, eight champions of the other classes), the shrine's 10-card starter (its client DECK row) as
    /// the run deck, and the shrine, on the board in every fight.
    /// </summary>
    internal RetailRunState NewShrineRun(string shrine, long seed)
    {
        var row = Data.ShrineOf(shrine) ?? throw new ArgumentException("The adventure " + Data.Id + " has no shrine " + (shrine ?? "(none)") + ".", nameof(shrine));
        var s = NewRun(row.Class, seed);
        s.Deck = new List<string>(row.Starter);
        s.Shrine = row.Id;
        return s;
    }

    /// <summary>
    /// A new Dalaran Heist run (plan 2026-12-06 Task 8): class <paramref name="cls"/>'s guest hero, the power <paramref name="power"/>
    /// (one of the class's powers, by its engine or client id), the cards of deck <paramref name="deckId"/> (a Random deck: the shared
    /// generator, <see cref="DungeonRun.GenerateStarter"/>, with the shared deck row it names, on the run seed), chapter
    /// <paramref name="chapter"/>'s bosses drawn round by round from the round's level pool (owner Q5: uniform, no boss twice,
    /// counted by <see cref="BossOf"/>; stream <see cref="BossStream"/>, the round), the mode and the anomaly (kept for the run).
    /// Throws <see cref="ArgumentException"/> for a class, chapter, deck, power, mode or anomaly the data lacks.
    /// </summary>
    internal RetailRunState NewHeistRun(string cls, int chapter, int deckId, string power, bool heroic, string anomaly, long seed)
    {
        var row = Data.FindClass(cls) ?? throw new ArgumentException("The adventure " + Data.Id + " has no class " + (cls ?? "(none)") + ".", nameof(cls));
        var ch = Data.ChapterAt(chapter) ?? throw new ArgumentException("The adventure " + Data.Id + " has no chapter " + chapter + ".", nameof(chapter));
        if (heroic && Data.Heroic == null) throw new ArgumentException("The adventure " + Data.Id + " has no Heroic mode.", nameof(heroic));
        var deck = row.Decks.FirstOrDefault(d => d.DeckId == deckId)
            ?? throw new ArgumentException("The class " + row.Class + " of " + Data.Id + " has no deck " + deckId + ".", nameof(deckId));
        string playerPower;
        if (row.Powers.Count == 0)
        {
            if (power != null && power != row.Power && power != row.ClientPower) throw new ArgumentException("The class " + row.Class + " has no power " + power + ".", nameof(power));
            playerPower = row.Power;
        }
        else playerPower = (row.Powers.FirstOrDefault(p => power != null && (p.Power == power || p.ClientPower == power))
            ?? throw new ArgumentException("The class " + row.Class + " of " + Data.Id + " has no power " + (power ?? "(none)") + ".", nameof(power))).Power;
        if (anomaly != null && (Data.Anomaly == null || !Data.Anomaly.Pool.Contains(anomaly)))
            throw new ArgumentException("The adventure " + Data.Id + " has no anomaly " + anomaly + ".", nameof(anomaly));
        List<string> cards;
        if (deck.Generator != null)
        {
            var shared = Shared.Data.FindDeck(deck.Generator) ?? throw new ArgumentException("The deck " + deckId + " names no shared generator " + deck.Generator + ".", nameof(deckId));
            var sharedRow = Shared.Data.FindClass(shared.Class) ?? Shared.Data.FindClass(row.Class)
                ?? throw new ArgumentException("The shared deck " + shared.Id + " has no class row.", nameof(deckId));
            cards = Shared.GenerateStarter(sharedRow, shared, seed);
        }
        else cards = new List<string>(deck.Cards);
        var s = new RetailRunState
        {
            Adventure = Data.Id, Class = row.Class, Hero = row.Hero, Power = playerPower, Seed = seed, Phase = RetailPhase.PreMatch,
            Deck = cards, Chapter = chapter, Heroic = heroic, Anomaly = anomaly, DeckId = deckId,
        };
        var drawn = new HashSet<string>(StringComparer.Ordinal);
        for (int round = 1; round <= ch.Rounds; round++)
        {
            if (!ch.Levels.TryGetValue(round, out var level)) throw new InvalidDataException("Chapter " + chapter + " of " + Data.Id + " has no level " + round + ".");
            var candidates = level.Where(id => Data.BossesRepeat || !drawn.Contains(BossOf(id))).ToList();
            if (candidates.Count == 0) throw new InvalidDataException("Chapter " + chapter + " level " + round + " of " + Data.Id + " has no boss left to draw.");
            s.Bosses.Add(candidates[StableSeed.Index(StableSeed.Derive(seed, BossStream, round), candidates.Count)]);
            drawn.Add(BossOf(s.Bosses[s.Bosses.Count - 1]));
        }
        return s;
    }

    /// <summary>The number of rounds of <paramref name="s"/>: its chapter's in a chapter adventure, else the data's.</summary>
    internal int RoundsOf(RetailRunState s) => Data.HasChapters ? Data.ChapterAt(s.Chapter)?.Rounds ?? 0 : Data.Rounds.Count;

    /// <summary>The encounters a run of <paramref name="cls"/> draws round <paramref name="r"/> from: the pool, then the class's extra ones.</summary>
    internal static List<string> PoolFor(RetailRound r, string cls)
    {
        var pool = new List<string>(r.Pool);
        if (cls != null && r.ClassPools.TryGetValue(cls, out var extra)) pool.AddRange(extra);
        return pool;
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

    /// <summary>
    /// The shrine offer after <paramref name="last"/> (owner 2026-12-05 Q4; empty when the data has no shrine offer): a lost (or
    /// conceded) shrine run gives the data's afterLoss shape ([played, random, lost-to]: the shrine played, a uniform shrine of a
    /// class that is neither, and the shrine of the lost-to champion's class at the tier of the round it was lost in); any other
    /// end, or no run (the first run, a trashed run), gives three shrines drawn one by one, each uniform over the shrines whose
    /// class is not yet offered (distinctClasses; else over the shrines not yet offered). Draw k is stream
    /// <see cref="ShrineStream"/>, k of <paramref name="seed"/>.
    /// </summary>
    internal static List<string> ShrineOfferFor(RetailAdventureData d, RetailRunState last, long seed)
    {
        var offer = new List<string>();
        var rule = d.ShrineOffer;
        if (rule == null) return offer;
        RetailShrine played = null, lostTo = null;
        if (last != null && last.Phase == RetailPhase.Lost && rule.AfterLoss.Count > 0)
        {
            played = d.ShrineOf(last.Shrine);
            string cls = d.ChampionClassOf(last.LostTo);
            string tier = last.Bosses != null && last.Bosses.Count > 0 ? d.RoundAt(Round(last))?.ShrineTier : null;
            lostTo = cls == null || tier == null ? null : d.ShrineAt(cls, tier);
        }
        int draw = 0;
        string Random(IEnumerable<RetailShrine> fixedOnes)
        {
            var taken = offer.Where(id => id != null).Select(d.ShrineOf).Concat(fixedOnes).ToList();
            var candidates = d.Shrines.Where(x => rule.DistinctClasses ? taken.All(t => t.Class != x.Class) : taken.All(t => t.Id != x.Id)).ToList();
            if (candidates.Count == 0) throw new InvalidDataException("The shrine offer of " + d.Id + " has no shrine left to draw.");
            return candidates[StableSeed.Index(StableSeed.Derive(seed, ShrineStream, draw++), candidates.Count)].Id;
        }
        if (played != null && lostTo != null)
        {
            // The fixed shrines first, then each random slot over the classes neither holds (offer order is the data's).
            foreach (string slot in rule.AfterLoss)
                offer.Add(slot == RetailAdventureData.OfferPlayed ? played.Id : slot == RetailAdventureData.OfferLostTo ? lostTo.Id : null);
            for (int i = 0; i < offer.Count; i++)
                if (offer[i] == null) offer[i] = Random(new[] { played, lostTo });
            return offer;
        }
        for (int i = 0; i < rule.Options; i++) offer.Add(Random(Enumerable.Empty<RetailShrine>()));
        return offer;
    }

    // ------------------------------------------------------------------ the current round

    /// <summary>The current round (1-based).</summary>
    internal static int Round(RetailRunState s) => Math.Min(s.Wins + 1, s.Bosses.Count);

    /// <summary>The run hero's Health this round: the data's curve, plus the run's Good Food bonus (0 outside the Heist).</summary>
    internal int HeroHealth(RetailRunState s) => Data.Health.Start + Data.Health.PerWin * s.Wins + s.HealthBonus;

    internal string CurrentBoss(RetailRunState s) => s.Bosses[s.Wins];

    /// <summary>The current boss's encounter row: a retail-only row of the data (Commander Bolan), else the shared row.</summary>
    internal DungeonRunBoss CurrentBossRow(RetailRunState s) => EncounterRow(CurrentBoss(s));

    /// <summary>An encounter's row: the data's retail-only row first (none outside the Heist), else the shared row (throws when neither).</summary>
    internal DungeonRunBoss EncounterRow(string id) => Data.ExtraEncounters.FirstOrDefault(b => b.Id == id) ?? Shared.Data.Boss(id);

    /// <summary>Whether <paramref name="encounter"/> is Commander Bolan (the data's "bolan" encounter).</summary>
    internal bool IsBolan(string encounter) => Data.Bolan != null && encounter != null && encounter == Data.Bolan.Encounter;

    /// <summary>The current boss's Health: the round's ruled Health (owner Q3), or the encounter's printed Health.</summary>
    internal int BossHealth(RetailRunState s) => Data.RoundAt(Round(s))?.BossHealth ?? PrintedHealth(CurrentBossRow(s));

    /// <summary>
    /// An encounter's printed Health: its row's own "health" when it has one, else its hero card's Health (the client's boss
    /// hero card, research section 6).
    /// </summary>
    internal static int PrintedHealth(DungeonRunBoss boss) => boss.Health ?? Cards.FromId(boss.HeroCard).Health;

    internal int BossManaBonus(RetailRunState s) => Data.RoundAt(Round(s))?.BossManaBonus ?? 0;

    /// <summary>
    /// The engine seed of the current round's match; a restaged round keeps it. After a restart (Rewind, Alternate Timeline)
    /// the new game deals and draws differently: the seed also takes the restart index.
    /// </summary>
    internal static int MatchSeed(RetailRunState s) =>
        (s.TieIndex != 0 ? StableSeed.Derive(s.Seed, MatchStream, Round(s), s.RestartIndex, s.TieIndex)
            : s.RestartIndex == 0 ? StableSeed.Derive(s.Seed, MatchStream, Round(s)) : StableSeed.Derive(s.Seed, MatchStream, Round(s), s.RestartIndex)) & int.MaxValue;

    /// <summary>
    /// The current boss's board shrine in a shrine adventure (Rumble Run): its class's shrine (<see cref="RetailAdventureData.ChampionClassOf"/>)
    /// of the round's tier (low in rounds 1-2, med in 3-5, high in 6-8); null when the data has no shrines (LOOT, GIL) or none
    /// resolves (<see cref="Unplayable"/> refuses such a run).
    /// </summary>
    internal string BossShrine(RetailRunState s)
    {
        if (!Data.HasShrines) return null;
        string tier = Data.RoundAt(Round(s))?.ShrineTier;
        string cls = Data.ChampionClassOf(CurrentBoss(s));
        return tier == null || cls == null ? null : Data.ShrineAt(cls, tier)?.Id;
    }

    /// <summary>
    /// Whether the passive <paramref name="id"/> of <paramref name="s"/> is a shrine upgrade (TRLA_801-809, the passive after
    /// round 6): a scripted upgrade held by a run that has a shrine. It reaches the plan's PlayerShrineUpgrades, never its
    /// PlayerTreasures.
    /// </summary>
    internal static bool IsShrineUpgrade(RetailRunState s, string id) =>
        s.Shrine != null && id != null && DungeonRunShrines.ScriptedUpgrades.ContainsKey(id);

    /// <summary>The restart sources the current fight used, in order.</summary>
    internal static List<string> RestartSourcesOf(RetailRunState s) =>
        (s.RestartSources ?? "").Split(',').Where(x => x.Length > 0).ToList();

    /// <summary>
    /// The restarts the current fight may still use (the plan's Restarts): GILA_911 Rewind while the run's passives hold it (it
    /// leaves them when used); GILA_BOSS_48t Alternate Timeline while the boss's deck holds it and this fight used it fewer
    /// times than the data's restarts.alternateTimelinePerFight (none without "restarts").
    /// </summary>
    internal List<string> RestartsFor(RetailRunState s)
    {
        var sources = new List<string>();
        if (s.Passives.Contains(RunMatchEnds.Rewind)) sources.Add(RunMatchEnds.Rewind);
        int timelines = Data.Restarts?.AlternateTimelinePerFight ?? 0;
        if (BossDeckFor(s).Contains(RunMatchEnds.AlternateTimeline)
            && RestartSourcesOf(s).Count(x => x == RunMatchEnds.AlternateTimeline) < timelines)
            sources.Add(RunMatchEnds.AlternateTimeline);
        return sources;
    }

    /// <summary>The boss deck of <paramref name="encounter"/>: the adventure's restored deck when it has one, else the encounter's.</summary>
    internal IReadOnlyList<string> BossDeckOf(DungeonRunBoss encounter) =>
        Data.BossDecks.TryGetValue(encounter.Id, out var own) ? own.Cards : Shared.Data.BossDecks[encounter.Deck];

    /// <summary>
    /// The current round's boss deck: a champion's (a shrine adventure: "championDecks") drawn by the round's deck rule from the
    /// run seed (<see cref="BossDeckStream"/>, the round), so a tie's retry and a restart see the same deck; else
    /// <see cref="BossDeckOf"/> (the Dungeon Run and the Monster Hunt, whose rounds name no deck rule).
    /// </summary>
    internal IReadOnlyList<string> BossDeckFor(RetailRunState s)
    {
        int round = Round(s);
        // A chapter adventure (the Dalaran Heist, "levelDecks"): the current boss's deck for its level in the run's mode; Commander
        // Bolan has none (his fight is the Bolan plan's).
        if (Data.LevelDecks.Count > 0)
        {
            string boss = CurrentBoss(s);
            if (Data.Bolan != null && boss == Data.Bolan.Encounter) return Array.Empty<string>();
            if (Data.LevelDecks.TryGetValue(boss, out var level))
                return DrawLevelDeck(level, Data.LevelSizes, s.Heroic, round, StableSeed.Derive(s.Seed, BossDeckStream, round));
        }
        string rule = Data.RoundAt(round)?.DeckRule;
        if (rule != null && Data.ChampionDecks.TryGetValue(CurrentBoss(s), out var lists))
            return DrawChampionDeck(lists, rule, round, StableSeed.Derive(s.Seed, BossDeckStream, round));
        return BossDeckOf(CurrentBossRow(s));
    }

    /// <summary>
    /// A Heist boss's deck for <paramref name="round"/> in its mode (plan 2026-12-06-dalaran-heist-retail Task 4, owner Q2):
    /// a "list": the mode's list with its counts expanded; when <paramref name="levelSizes"/> has the round and the list is
    /// longer, copies are removed uniformly (draw i of <paramref name="seed"/>) down to that size; a round without a size keeps the
    /// whole list (plan O11, binding: owner 2026-12-06 close-out answer 2, boss lists over 30 such as Heroic Anarii's and
    /// Kazamon's 31 and the finales play whole; ruling Q2b's 30 does not cut them). A "pool": SizeOverrides[round], else PoolSizes[round] cards, each drawn uniformly
    /// (draw i of <paramref name="seed"/>) among the pool's cards still under their limit (<see cref="PoolLimit"/>: the listed
    /// count, else 1; up to 2 of a non-Legendary and 1 of a Legendary when those limits hold fewer copies than the size, owner
    /// 2026-12-06 O16). Either way the deck is in list order. Pure: the same lists, mode, round and seed give the same deck.
    /// The retail Tombs (plan 2026-12-06-tombs-of-terror-retail Task 5; no level sizes): a list "for level N" (ListLevel) met at
    /// level N-1 loses BelowLevelRemove cards drawn uniformly (draw i of <paramref name="seed"/>), every other list is whole; a
    /// pool draws its mode's size (HeroicPoolSizes in Heroic when the entry has them), and a pool whose sizes are an open value
    /// (Q4) has no deck: null (<see cref="DeckBlock"/> names the question).
    /// </summary>
    internal static List<string> DrawLevelDeck(RetailLevelDeck d, IReadOnlyDictionary<int, int> levelSizes, bool heroic, int round, int seed)
    {
        var list = heroic ? d.Heroic : d.Normal;
        if (d.Kind == RetailAdventureData.DeckList)
        {
            var deck = list.SelectMany(c => Enumerable.Repeat(c.Id, c.Count)).ToList();
            if (levelSizes != null && levelSizes.TryGetValue(round, out int size))
                for (int i = 0; deck.Count > size; i++)
                    deck.RemoveAt(StableSeed.Index(StableSeed.Derive(seed, i), deck.Count));
            else if (d.BelowLevelRemove > 0 && round == d.ListLevel - 1)
                for (int i = 0; i < d.BelowLevelRemove && deck.Count > 0; i++)
                    deck.RemoveAt(StableSeed.Index(StableSeed.Derive(seed, i), deck.Count));
            return deck;
        }
        if (d.PoolSizesOpen?.IsOpen == true) return null;
        var sizes = heroic && d.HeroicPoolSizes.Count > 0 ? d.HeroicPoolSizes : d.PoolSizes;
        if (!d.SizeOverrides.TryGetValue(round, out int want) && !sizes.TryGetValue(round, out want))
            throw new InvalidDataException("The level deck pool has no size for round " + round + ".");
        bool extended = list.Sum(c => PoolLimit(c, extended: false)) < want;
        var copies = list.ToDictionary(c => c.Id, c => 0, StringComparer.Ordinal);
        for (int i = 0; i < want; i++)
        {
            var open = list.Where(c => copies[c.Id] < PoolLimit(c, extended)).ToList();
            if (open.Count == 0) throw new InvalidDataException("The level deck pool's limits allow fewer than " + want + " cards.");
            copies[open[StableSeed.Index(StableSeed.Derive(seed, i), open.Count)].Id]++;
        }
        return list.SelectMany(c => Enumerable.Repeat(c.Id, copies[c.Id])).ToList();
    }

    /// <summary>
    /// A champion's deck for <paramref name="round"/> by <paramref name="rule"/> (owner 2026-12-05 Q3; the draw of rounds 1-3
    /// is the provisional reading of plan Open O1, trl-v1.json "provisional" championDecks.draw):
    /// low-draw: LowSizes[round] picks, each uniform (draw i of <paramref name="seed"/>) over the low pool's cards still under
    /// their copy limit (2; a Legendary 1), in pool order; med-draw: Round3Size copies drawn uniformly without replacement from
    /// the med list's copies less Round5Only and Round3Excluded (one copy of each card when Round3Singles); med-no-round5: the
    /// med list less Round5Only; med: the med list; high: the high list (counts expanded, list order). Pure: the same lists,
    /// rule, round and seed give the same deck.
    /// </summary>
    internal static List<string> DrawChampionDeck(RetailChampionDeck d, string rule, int round, int seed)
    {
        IEnumerable<string> Expand(IEnumerable<RetailDeckCard> cards) => cards.SelectMany(c => Enumerable.Repeat(c.Id, c.Count));
        switch (rule)
        {
            case RetailAdventureData.DeckLowDraw:
            {
                if (!d.LowSizes.TryGetValue(round, out int size)) throw new InvalidDataException("The champion deck has no low-draw size for round " + round + ".");
                var copies = d.LowPool.ToDictionary(id => id, id => 0, StringComparer.Ordinal);
                int Limit(string id) => Cards.FromId(id).Rarity == SabberStoneCore.Enums.Rarity.LEGENDARY ? 1 : 2;
                var deck = new List<string>();
                for (int i = 0; i < size; i++)
                {
                    var open = d.LowPool.Where(id => copies[id] < Limit(id)).ToList();
                    if (open.Count == 0) throw new InvalidDataException("The low pool's copy limits allow fewer than " + size + " cards.");
                    string pick = open[StableSeed.Index(StableSeed.Derive(seed, i), open.Count)];
                    copies[pick]++;
                    deck.Add(pick);
                }
                return deck;
            }
            case RetailAdventureData.DeckMedDraw:
            {
                var eligible = d.Med.Where(c => !d.Round5Only.Contains(c.Id) && !d.Round3Excluded.Contains(c.Id))
                    .SelectMany(c => Enumerable.Repeat(c.Id, d.Round3Singles ? 1 : c.Count)).ToList();
                if (d.Round3Singles) eligible = eligible.Distinct(StringComparer.Ordinal).ToList();
                if (d.Round3Size > eligible.Count) throw new InvalidDataException("The med list has fewer than " + d.Round3Size + " eligible copies.");
                var deck = new List<string>();
                for (int i = 0; i < d.Round3Size; i++)
                {
                    int at = StableSeed.Index(StableSeed.Derive(seed, i), eligible.Count);
                    deck.Add(eligible[at]);
                    eligible.RemoveAt(at);
                }
                return deck;
            }
            case RetailAdventureData.DeckMedNoRound5: return Expand(d.Med.Where(c => !d.Round5Only.Contains(c.Id))).ToList();
            case RetailAdventureData.DeckMed: return Expand(d.Med).ToList();
            case RetailAdventureData.DeckHigh: return Expand(d.High).ToList();
            default: throw new InvalidDataException("Unknown champion deck rule " + (rule ?? "(none)") + ".");
        }
    }

    /// <summary>
    /// The copies of <paramref name="c"/> a Heist pool boss's deck may hold: its listed count when the pool states one; else one
    /// (owner 2026-12-05 Q2a), or, in a pool with fewer copies than the level's size (<paramref name="extended"/>), up to 2 of a
    /// non-Legendary and 1 of a Legendary (owner 2026-12-06, chunk 1 O16, the Rumble Run Q3 rule).
    /// </summary>
    /// <summary>
    /// A Plague Lord phase's deck (plan 2026-12-06-tombs-of-terror-retail Task 5): the phase's list in the mode, counts expanded,
    /// whole and in list order (phase 1's lists are the level deck's own: empty here).
    /// </summary>
    internal static List<string> DrawPhaseDeck(RetailPhaseDeck p, bool heroic) =>
        (heroic ? p.Heroic : p.Normal).SelectMany(c => Enumerable.Repeat(c.Id, c.Count)).ToList();

    /// <summary>
    /// The open question that keeps <paramref name="d"/> from having a deck at <paramref name="round"/>: the pool sizes' (Q4)
    /// while they are an open value, else null.
    /// </summary>
    internal static string DeckBlock(RetailLevelDeck d, int round) =>
        d.Kind == RetailAdventureData.DeckPool && d.PoolSizesOpen?.IsOpen == true ? d.PoolSizesOpen.Open : null;

    internal static int PoolLimit(RetailDeckCard c, bool extended) =>
        c.Listed ? c.Count : !extended ? 1 : Cards.FromId(c.Id)?.Rarity == SabberStoneCore.Enums.Rarity.LEGENDARY ? 1 : 2;

    // ------------------------------------------------------------------ the match plan

    /// <summary>The current round's match plan (PreMatch only).</summary>
    internal RunMatchPlan BuildPlan(RetailRunState s)
    {
        if (s.Phase != RetailPhase.PreMatch) throw new InvalidOperationException("A match starts only from pre-match (the run is " + s.Phase + ").");
        // A Heist tavern visit is the next match while one is drawn (plan Task 10).
        if (s.Tavern != null) return BuildTavernPlan(s);
        var row = Data.FindClass(s.Class) ?? throw new InvalidDataException("The run's class " + s.Class + " is not a class of " + Data.Id + ".");
        var boss = CurrentBossRow(s);
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId(s.Hero ?? row.Hero),
            PlayerHeroPowerId = DungeonRunSetup.PlanPower(s.Power ?? row.Power, s.Passives),
            PlayerTreasures = s.Passives.Where(id => !IsShrineUpgrade(s, id)).ToList(),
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
            RunContext = new RunContext(s.Wins, PlanSlotLogs(s), TreasurePool(), null, s.Deck, null, null, ClassesOf(s)),
            // Retail (research section 6 [W-DR], owner 2026-12-05 I1): the player always goes first and nobody gets The Coin.
            NoCoin = true,
            // The class's start Cannons (the retail Monster Hunt's Darius: 1 in the middle, owner 2026-12-05 Q8 revised; 0 keeps the
            // engine's two, one at each edge).
            PlayerStartCannons = row.StartCannons,
            // A shrine run (Rumble Run): the run's shrine, two copies with TRLA_804, and the shrine upgrades it holds; both shrines
            // land after both mulligans (the engine's timing; retail shows them during the mulligan: plan Open O2, a known
            // deviation, provisional). None on every other run.
            PlayerShrine = s.Shrine,
            PlayerShrineCopies = s.Shrine != null ? DungeonRunShrines.Copies(s.Passives.Where(id => IsShrineUpgrade(s, id))) : 1,
            PlayerShrineUpgrades = s.Passives.Where(id => IsShrineUpgrade(s, id)).ToList(),
        };
        // A chapter adventure (the Dalaran Heist, plan Task 8; nothing of this on any other run, whose plan stays as it was).
        if (Data.HasChapters)
        {
            var chapter = Data.ChapterAt(s.Chapter) ?? throw new InvalidDataException("The run's chapter " + s.Chapter + " is not a chapter of " + Data.Id + ".");
            // The chapter's twist when it acts in a match (DALA_830 The Finale is the run's four extra rounds, no match rule), then
            // the run's anomaly (owner Q8); both on every boss fight, never in the tavern (Open O8).
            if (chapter.Twist != null && DungeonRunGlobalRules.IsScripted(chapter.Twist)) plan.GlobalRules.Add(chapter.Twist);
            if (s.Anomaly != null) plan.GlobalRules.Add(s.Anomaly);
            // Heroic: the boss's px power where it has one (owner Q9); else its Normal power.
            if (s.Heroic && Data.Heroic != null && Data.Heroic.BossPowers.TryGetValue(boss.Id, out string px)) plan.BossHeroPowerId = px;
            plan.PlayerDeckSlots = PlanSlots(s);
            foreach (string counter in row.Powers.Where(p => p.Counter != null).Select(p => p.Counter).Distinct(StringComparer.Ordinal)) plan.Counters.Add(counter);
            // Wondrous Wisdomball's chance reads the round (a SoloStone rule, owner 2026-12-06).
            plan.Round = Round(s);
            if (IsBolan(boss.Id))
            {
                foreach (var q in Data.Bolan.Quests) plan.BossQuests.Add(QuestOf(q));
                plan.BossImmune = Data.Bolan.Immune;
            }
        }
        // Commander Bolan's row names no deck: no shared deck's sideboards (his deck is empty).
        Shared.ApplyBossFields(boss, plan, BossDeckFor(s), BossShrine(s), true, s.Hero ?? row.Hero, boss.Deck == null ? "" : null);
        // A restored deck is the boss's whole deck: the row's start cards shuffled into the combined mode's deck (Grubb's Chuck,
        // his treasure drop in retail) do not reach it.
        if (plan.Start != null && Data.BossDecks.ContainsKey(boss.Id)) plan.Start.BossDeckAdd = new List<EngineCard>();
        foreach (string source in RestartsFor(s)) plan.Restarts.Add(source);
        // Alternate Timeline: "your opponent's Health stays the same": the run hero's damage of the game it ended.
        if (s.CarriedDamage > 0) plan.PlayerCarriedDamage = Math.Max(0, plan.PlayerCarriedDamage) + s.CarriedDamage;
        return plan;
    }

    /// <summary>
    /// The plan's per-card records (RunMatchPlan.PlayerDeckSlots) of a run with deck mods or opening flags, aligned with the deck:
    /// each slot's enchantments in the order gained, plus the opening marker (DALA_905e) on a flagged card, as the combined mode's
    /// DungeonRunDeck.PlanSlots builds them. Null for a run with neither (every run outside the Heist), which then plays as before.
    /// </summary>
    internal static List<RunDeckSlot> PlanSlots(RetailRunState s)
    {
        if ((s.DeckMods == null || s.DeckMods.Count == 0) && (s.Opening == null || s.Opening.Count == 0)) return null;
        var slots = new List<RunDeckSlot>();
        for (int i = 0; i < s.Deck.Count; i++)
        {
            var mods = (s.DeckMods ?? new List<RetailDeckMod>()).Where(m => m.Slot == i).Select(m => m.Enchantment).ToList();
            bool opening = s.Opening != null && s.Opening.Contains(i);
            if (opening && !mods.Contains(DungeonRunTavernTable.OpeningMarker)) mods.Add(DungeonRunTavernTable.OpeningMarker);
            slots.Add(new RunDeckSlot { Mods = mods.ToArray(), Opening = opening });
        }
        return slots;
    }

    /// <summary>
    /// The run context's slot logs (RunContext.SlotLogs) of a run that keeps card records (DALA_718, DALA_719), aligned with the
    /// deck; a line naming a slot outside the deck or an unknown card is skipped. Null for a run with none (every run outside the
    /// Heist), which then plays as before.
    /// </summary>
    internal static List<List<string>> PlanSlotLogs(RetailRunState s)
    {
        var lines = (s.SlotLogs ?? new List<RetailSlotLog>()).Where(l => l != null && l.Slot >= 0 && l.Slot < s.Deck.Count && l.Card != null && Known(l.Card)).ToList();
        if (lines.Count == 0) return null;
        var logs = s.Deck.Select(_ => new List<string>()).ToList();
        foreach (var l in lines) logs[l.Slot].Add(l.Card);
        return logs;
    }

    /// <summary>One of Bolan's quests as the engine's plan states it.</summary>
    private static RunQuest QuestOf(RetailQuest q) => new RunQuest
    {
        Enchantment = q.Enchantment, Kind = q.Kind, Escort = q.Escort, SurviveUntilPlayerTurn = q.SurviveUntilPlayerTurn,
        KillAll = new List<string>(q.KillAll),
        Schedule = q.Schedule.Select(x => new RunQuestStep
        {
            Turn = x.Turn, Card = x.Card, Pool = x.Pool, Count = x.Count, PlayerSide = x.Side == RetailAdventureData.SidePlayer,
        }).ToList(),
    };

    // ------------------------------------------------------------------ Bob's tavern (the Heist, plan Task 10)

    /// <summary>
    /// The tavern visit after the current win count (owner Q6, F-1..F-8; plan Task 10), drawn on <see cref="TavernStream"/> (the
    /// round it follows, the part, the draw): the host (Bartendotron with the data's chance, rolled for each visit on its own, else
    /// Bob), its tavern name (uniform over the host's names), the host's minions (<see cref="RetailTavern.HostBoard"/> distinct,
    /// uniform: Bob's from <see cref="TavernHostPool"/>, Bartendotron's from <see cref="MechPool"/>), the run player's minions
    /// (<see cref="RetailTavern.PlayerBoard"/> distinct deck slots holding a minion that is no treasure, uniform; fewer: all) and the
    /// hand (<see cref="RetailTavern.Hand"/> distinct tavern cards, uniform over those with something to act on at the visit's
    /// start, F-1; fewer: all).
    /// </summary>
    internal RetailTavernVisit DrawTavernVisit(RetailRunState s)
    {
        var t = Data.Tavern ?? throw new InvalidOperationException("The adventure " + Data.Id + " has no tavern.");
        int after = s.Wins;
        int Seed(long part, long draw = 0) => StableSeed.Derive(s.Seed, TavernStream, after, part, draw);
        var tron = t.Bartendotron;
        bool rare = tron != null && tron.ChanceDenominator > 0 && StableSeed.Index(Seed(0), tron.ChanceDenominator) < tron.ChanceNumerator;
        var host = rare ? tron : t.Bob;
        var visit = new RetailTavernVisit { AfterRound = after, Host = host.Hero };
        if (host.Names.Count > 0) visit.Name = host.Names[StableSeed.Index(Seed(1), host.Names.Count)];
        visit.HostMinions = Sample(rare ? MechPool() : TavernHostPool(s), t.HostBoard, part => Seed(2, part));
        visit.PlayerSlots = Sample(TavernMinionSlots(s), t.PlayerBoard, part => Seed(3, part));
        bool spell = s.Deck.Any(id => CardOf(id)?.Type == SabberStoneCore.Enums.CardType.SPELL);
        var dealable = t.Cards.Where(c => c.Needs == null
            || c.Needs == RetailAdventureData.NeedsHostMinion && visit.HostMinions.Count > 0
            || c.Needs == RetailAdventureData.NeedsFriendlyMinion && visit.PlayerSlots.Count > 0
            || c.Needs == RetailAdventureData.NeedsDeckSpell && spell).Select(c => c.Id).ToList();
        visit.Hand = Sample(dealable, t.Hand, part => Seed(4, part));
        return visit;
    }

    /// <summary>Up to <paramref name="count"/> distinct items of <paramref name="items"/>, each uniform over those left (draw i: <paramref name="seed"/>(i)), in draw order.</summary>
    private static List<T> Sample<T>(IEnumerable<T> items, int count, Func<long, int> seed)
    {
        var left = items.ToList();
        var taken = new List<T>();
        for (int i = 0; i < count && left.Count > 0; i++)
        {
            int at = StableSeed.Index(seed(i), left.Count);
            taken.Add(left[at]);
            left.RemoveAt(at);
        }
        return taken;
    }

    /// <summary>The run deck slots a visit may put on the player's board (F-2..15): minions that are no treasure's card, ascending.</summary>
    internal List<int> TavernMinionSlots(RetailRunState s)
    {
        var treasureCards = new HashSet<string>(s.Treasures.Select(id => DeckCardOf(Data.FindTreasureEntry(id) ?? new RetailTreasureEntry { Id = id })).Where(id => id != null), StringComparer.Ordinal);
        return Enumerable.Range(0, s.Deck.Count).Where(i => CardOf(s.Deck[i])?.Type == SabberStoneCore.Enums.CardType.MINION && !treasureCards.Contains(s.Deck[i])).ToList();
    }

    /// <summary>
    /// Bob's minions and Brood's refill (owner F-2..15, which accepted addendum recommendation 5; this settles plan Open O14): the
    /// shared catalog's draftable minions for the run's class (class and neutral bundles alike, as a run of that class drafts), the
    /// predicate the combined tavern's "minion" Discover pool uses (DungeonRunTavernNode.DiscoverPool, a catalog run of the class
    /// row), with no cost cap. Brood never draws Mech-only, also under Bartendotron.
    /// </summary>
    internal List<string> TavernHostPool(RetailRunState s) => DungeonRunTavernNode.DiscoverPool(Shared, ProbeState(s), "minion");

    /// <summary>Recruit a Veteran's Discover pool: the Legendary minions of the shared catalog's pool (the combined tavern's "legendaryMinion").</summary>
    internal List<string> TavernLegendaryPool(RetailRunState s) => DungeonRunTavernNode.DiscoverPool(Shared, ProbeState(s), "legendaryMinion");

    private List<string> _mechs;

    /// <summary>
    /// Bartendotron's minions (owner F-2..15: "4 distinct Mechs of any class"): every collectible Mech minion a run player may add to
    /// the deck (DungeonRunDeck.AddError with the class waived: the drafted-card checks and the player's admission), ordinal.
    /// </summary>
    internal List<string> MechPool()
    {
        if (_mechs != null) return _mechs;
        var probe = new DungeonRunState { Class = Data.Classes[0].Class, CatalogVersion = Shared.Data.CatalogVersion };
        _mechs = Cards.All.Where(c => c.Collectible && c.Type == SabberStoneCore.Enums.CardType.MINION && c.IsRace(SabberStoneCore.Enums.Race.MECHANICAL))
            .Select(c => c.Id).Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal)
            .Where(id => DungeonRunDeck.AddError(Shared, probe, id, true, out _) == null).ToList();
        return _mechs;
    }

    // The shared rules' view of a Heist run for the catalog pools: a catalog run of the class row with the run's class.
    private DungeonRunState ProbeState(RetailRunState s) => new DungeonRunState { Class = s.Class, CatalogVersion = Shared.Data.CatalogVersion };

    /// <summary>
    /// The tavern visit's match plan (plan Task 10): the visit's host, boards and hand, Gold, Brood's pool (<see cref="TavernHostPool"/>)
    /// and Recruit a Veteran's (<see cref="TavernLegendaryPool"/>); the run player's hero, power, deck and slot mods as a fight's; no
    /// passive treasure, global rule (Open O8), counter or Coin.
    /// </summary>
    internal RunMatchPlan BuildTavernPlan(RetailRunState s)
    {
        var v = s.Tavern ?? throw new InvalidOperationException("No tavern visit is drawn.");
        var t = Data.Tavern ?? throw new InvalidDataException("The adventure " + Data.Id + " has no tavern.");
        var row = Data.FindClass(s.Class) ?? throw new InvalidDataException("The run's class " + s.Class + " is not a class of " + Data.Id + ".");
        return new RunMatchPlan
        {
            PlayerHero = Cards.FromId(s.Hero ?? row.Hero),
            PlayerHeroPowerId = DungeonRunSetup.PlanPower(s.Power ?? row.Power, s.Passives),
            PlayerDeck = s.Deck.Select(Cards.FromId).ToList(),
            PlayerDeckSlots = PlanSlots(s),
            PlayerHeroHealth = HeroHealth(s),
            ExcludedGenerated = DungeonRunAdmission.GeneratedRejects(true),
            ExcludedGeneratedBoss = DungeonRunAdmission.GeneratedRejectsBoss(true),
            PlayerGeneratedSecrets = true,
            NoCoin = true,
            Tavern = new RunTavern
            {
                Host = Cards.FromId(v.Host), HostMinions = v.HostMinions.Select(Cards.FromId).ToList(), PlayerSlots = new List<int>(v.PlayerSlots),
                Hand = v.Hand.Select(Cards.FromId).ToList(), Gold = t.Gold, HostPool = TavernHostPool(s), LegendaryPool = TavernLegendaryPool(s),
            },
        };
    }

    private static EngineCard CardOf(string id)
    {
        try { return id == null ? null : Cards.FromId(id); } catch { return null; }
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
            // A chapter adventure's run names one of its chapters (and Heroic only where the data has it); no other run names one.
            if (Data.HasChapters && Data.ChapterAt(s.Chapter) == null) return "its chapter " + s.Chapter + " is not a chapter of " + Data.Id;
            if (!Data.HasChapters && s.Chapter != 0) return "it names chapter " + s.Chapter + ", which " + Data.Id + " has not";
            if (s.Heroic && Data.Heroic == null) return "it is a Heroic run, which " + Data.Id + " has not";
            if (s.Anomaly != null && (Data.Anomaly == null || !Data.Anomaly.Pool.Contains(s.Anomaly))) return "its anomaly " + s.Anomaly + " is not an anomaly of " + Data.Id;
            int rounds = RoundsOf(s);
            if (s.Bosses == null || s.Bosses.Count != rounds)
                return "it has " + (s.Bosses?.Count ?? 0) + " bosses for " + rounds + " rounds";
            if (s.Wins < 0 || s.Wins >= s.Bosses.Count) return "its " + s.Wins + " wins are outside its " + s.Bosses.Count + " rounds";
            foreach (string id in s.Bosses)
                if (Data.ExtraEncounters.All(b => b.Id != id) && Shared.Data.Bosses.All(b => b.Id != id)) return "its boss " + (id ?? "(none)") + " is not an encounter";
            int deckSize = s.Deck?.Count ?? 0;
            foreach (var mod in s.DeckMods ?? new List<RetailDeckMod>())
                if (mod == null || mod.Slot < 0 || mod.Slot >= deckSize || mod.Enchantment == null || !Known(mod.Enchantment))
                    return "its deck mod " + mod?.Enchantment + " on slot " + mod?.Slot + " is outside its " + deckSize + " cards or no engine card";
            foreach (int slot in s.Opening ?? new List<int>())
                if (slot < 0 || slot >= deckSize) return "its opening slot " + slot + " is outside its " + deckSize + " cards";
            foreach (string id in s.PendingReward?.Offered ?? new List<string>())
                if (id == null || Data.Bolan == null || !Data.Bolan.Rewards.Contains(id)) return "its offered reward " + (id ?? "(none)") + " is not a reward of " + Data.Id;
            // A shrine adventure's run holds one of its scripted shrines and its boss's shrine resolves; no other run holds one.
            if (Data.HasShrines != (s.Shrine != null)) return Data.HasShrines ? "it has no shrine" : "it holds a shrine, which " + Data.Id + " has not";
            if (s.Shrine != null && (Data.ShrineOf(s.Shrine) == null || !SabberStoneCore.Actions.ShrineRules.IsScripted(s.Shrine)))
                return "its shrine " + s.Shrine + " is not a scripted shrine of " + Data.Id;
            if (Data.HasShrines && BossShrine(s) == null) return "the boss " + CurrentBoss(s) + " of round " + Round(s) + " has no shrine";
            foreach (string id in s.Deck ?? new List<string>())
                if (id == null || !Known(id)) return "its deck card " + (id ?? "(none)") + " is not an engine card";
            foreach (string id in s.PendingTreasure?.Offered ?? new List<string>())
            {
                string card = id == null ? null : DeckCardOf(Data.FindTreasureEntry(id) ?? new RetailTreasureEntry { Id = id });
                bool ok = card != null ? Known(card)
                    : id != null && (DungeonRunContent.TryGet(id, out var content) && content.Kind == RunContentKind.PassiveTreasure
                        || s.Shrine != null && DungeonRunShrines.ScriptedUpgrades.ContainsKey(id));
                if (!ok) return "its offered treasure " + (id ?? "(none)") + " is unknown";
            }
            foreach (var bundle in s.PendingLoot ?? new List<RetailBundle>())
                foreach (string id in bundle.Cards)
                    if (id == null || !Known(id)) return "its offered loot card " + (id ?? "(none)") + " is not an engine card";
            // The current round's fight, as PrepareFight builds it (a run in Picks: the next fight with the deck it holds now).
            var probe = s.ShallowCopy();
            probe.Phase = RetailPhase.PreMatch;
            // A stored tavern visit (the Heist): its host, minions, slots and hand, then its plan; the boss fight after it as well.
            if (s.Tavern != null)
            {
                if (Data.Tavern == null) return "it holds a tavern visit, which " + Data.Id + " has not";
                if (s.Tavern.Host != Data.Tavern.Bob?.Hero && s.Tavern.Host != Data.Tavern.Bartendotron?.Hero) return "its tavern host " + s.Tavern.Host + " is not a host of " + Data.Id;
                foreach (string id in s.Tavern.HostMinions.Concat(s.Tavern.Hand))
                    if (id == null || !Known(id)) return "its tavern card " + (id ?? "(none)") + " is not an engine card";
                if (s.Tavern.Hand.Any(id => Data.Tavern.Cards.All(c => c.Id != id))) return "its tavern hand holds a card that is no tavern card";
                if (s.Tavern.PlayerSlots.Any(x => x < 0 || x >= deckSize)) return "a tavern slot is outside its " + deckSize + " cards";
                DungeonRunSetup.Configure(new SabberStoneCore.Config.GameConfig(), BuildTavernPlan(probe));
                probe.Tavern = null;
            }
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
    /// (<paramref name="rulesOf"/> null: disabled or unknown) keep their runs. A record of the adventure's final challenge mode
    /// holds an attempt, checked by <see cref="RetailFinalChallenge.Unplayable"/>. Returns one line per deleted run.
    /// </summary>
    internal static List<string> DropUnplayable(RetailAdventureSave save, Func<string, RetailRun> rulesOf)
    {
        var dropped = new List<string>();
        foreach (var record in save?.Adventures ?? new List<RetailAdventureRecord>())
        {
            if (record.Run == null || !record.Run.Active) continue;
            var rules = rulesOf(record.Adventure);
            var final = rules?.Data.FinalChallenge;
            string why = final != null && record.Mode == final.ModeId ? new RetailFinalChallenge(rules).Unplayable(record.Run) : rules?.Unplayable(record.Run);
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
    /// the data (owner Q5: a loss); a fault restages the round. A restart (RunMatchEnd.Restarted, not a concession) restages the
    /// round under a new match seed (<see cref="RecordRestart"/>). Returns the result parts that were refused.
    /// </summary>
    internal List<string> RecordOutcome(RetailRunState s, DungeonRunOutcome outcome, RunMatchResult result, RunMatchEnd end = null)
    {
        var notes = new List<string>();
        if (s.Phase != RetailPhase.InMatch) throw new InvalidOperationException("No match in progress (the run is " + s.Phase + ").");
        if (s.Tavern != null) return RecordTavern(s, outcome, result, notes);
        if (end != null && end.Restarted && outcome != DungeonRunOutcome.Concede) return RecordRestart(s, end, notes);
        if (end != null && end.NoLoss && outcome != DungeonRunOutcome.Fault) outcome = DungeonRunOutcome.Win;
        if (outcome == DungeonRunOutcome.Fault) { s.Phase = RetailPhase.PreMatch; return notes; }
        // A tie retried (owner 2026-12-05 Q1, Rumble Run): the same boss, round, decks and Health, nothing recorded; a reshuffled
        // deal (tie.deal, plan Open O5, provisional) takes a fresh match seed.
        if (outcome == DungeonRunOutcome.Tie && Data.Tie == RetailAdventureData.TieRetry)
        {
            if (Data.TieDeal == RetailAdventureData.TieDealReshuffle) s.TieIndex++;
            s.Phase = RetailPhase.PreMatch;
            return notes;
        }
        ClearRestart(s);
        if (outcome != DungeonRunOutcome.Win)
        {
            s.LostTo = CurrentBoss(s);
            s.Phase = RetailPhase.Lost;
            return notes;
        }
        notes.AddRange(ApplyMatchResult(s, result));
        // Commander Bolan's quest completed (his fight won): his reward offer comes before the round's picks.
        bool bolan = IsBolan(CurrentBoss(s));
        s.Wins++;
        if (s.Wins >= s.Bosses.Count) { s.Phase = RetailPhase.Won; return notes; }
        OpenOffers(s, bolan);
        return notes;
    }

    /// <summary>
    /// A tavern visit's end (plan Task 10; owner F-2..15): End Turn (a no-loss win), a concede or a turn limit keeps the purchases
    /// (<see cref="ApplyMatchResult"/>: the edits with their mods and opening flags, Good Food's Health) and the next match is the
    /// next boss; a fault restages the same visit. The wins never change and nothing counts as a boss fight.
    /// </summary>
    private List<string> RecordTavern(RetailRunState s, DungeonRunOutcome outcome, RunMatchResult result, List<string> notes)
    {
        s.Phase = RetailPhase.PreMatch;
        if (outcome == DungeonRunOutcome.Fault) return notes;
        notes.AddRange(ApplyMatchResult(s, result));
        s.TavernsDone.Add(s.Tavern.AfterRound);
        s.Tavern = null;
        return notes;
    }

    /// <summary>
    /// A restart: the round is restaged at pre-match under a new match seed (RestartIndex + 1, the source appended). Rewind
    /// (GILA_911) leaves the run's passives and restarts from the fight's start (no carried damage); Alternate Timeline carries
    /// the run hero's damage of the game it ended (<see cref="RetailRunState.CarriedDamage"/>). A restart the fight could not use
    /// (<see cref="RestartsFor"/>) is recorded as a loss, with a note.
    /// </summary>
    private List<string> RecordRestart(RetailRunState s, RunMatchEnd end, List<string> notes)
    {
        string source = end.RestartSource ?? RunMatchEnds.Rewind;
        if (!RestartsFor(s).Contains(source))
        {
            notes.Add("restart refused (" + source + "): this fight has no such restart left (no Rewind held, or no Alternate Timeline in the boss deck or its uses spent); recorded as a loss");
            ClearRestart(s);
            s.LostTo = CurrentBoss(s);
            s.Phase = RetailPhase.Lost;
            return notes;
        }
        if (source == RunMatchEnds.Rewind)
        {
            s.Passives.Remove(RunMatchEnds.Rewind);
            s.CarriedDamage = 0;
        }
        else s.CarriedDamage = Math.Max(0, end.PlayerHeroDamage);
        s.RestartIndex++;
        s.RestartSources = string.IsNullOrEmpty(s.RestartSources) ? source : s.RestartSources + "," + source;
        s.Phase = RetailPhase.PreMatch;
        return notes;
    }

    /// <summary>A decided fight (a win or a loss) ends its restart state; the next round starts with none.</summary>
    private static void ClearRestart(RetailRunState s)
    {
        s.RestartIndex = 0;
        s.RestartSources = null;
        s.CarriedDamage = 0;
        s.TieIndex = 0;
    }

    /// <summary>
    /// A won match's run deck edits (RunMatchResult.Edits: LOOTA_805 / LOOTA_813 adds, a Coffer's treasure), all or none: slot
    /// indices are the plan's deck order (the run deck when the match began). Its slot log lines (DALA_718, DALA_719: the cards'
    /// "this run" records, owner 2026-12-06) are appended first, by the same order, and move with their cards through the edits.
    /// A power override and a next-fight bonus are not part of this adventure and are refused.
    /// </summary>
    internal static List<string> ApplyMatchResult(RetailRunState s, RunMatchResult result)
    {
        var notes = new List<string>();
        if (result == null || result.IsEmpty) return notes;
        // Logs first: their slots are the plan's order, which an edit below can change (as the act run's ApplyMatchResult).
        if (result.SlotLogAppends.Count > 0)
        {
            if (result.SlotLogAppends.Any(l => l.Key < 0 || l.Key >= s.Deck.Count)) notes.Add("slot logs refused: a log names a slot outside the deck");
            else
            {
                s.SlotLogs ??= new List<RetailSlotLog>();
                foreach (var line in result.SlotLogAppends) s.SlotLogs.Add(new RetailSlotLog { Slot = line.Key, Card = line.Value });
            }
        }
        if (result.Edits.Count > 0)
        {
            string refused = ApplyEdits(s, result.Edits);
            if (refused != null) notes.Add("edits refused: " + refused);
        }
        // DALA_904 Good Food (a tavern visit): +5 starting Health for the rest of the run each.
        if (result.HealthBonus != 0) s.HealthBonus += result.HealthBonus;
        if (result.PowerOverride != null) notes.Add("power override refused: not part of this adventure");
        if (result.NextFight != null && !result.NextFight.IsEmpty) notes.Add("next-fight bonus refused: not part of this adventure");
        return notes;
    }

    /// <summary>
    /// Applies a match's run deck edits to <paramref name="s"/>, all or none; returns why they were refused, or null. Slot indices
    /// are the plan's deck order (the run deck when the match began); an enchant may also name an add of the same match (the deck
    /// size plus the add's index, DALA_906 Round of Drinks). The kept cards stay in order with their mods, opening flags and slot
    /// logs (a removed card drops its own; a replaced card drops them, the card changed), then the adds, in order.
    /// </summary>
    internal static string ApplyEdits(RetailRunState s, IReadOnlyList<RunEdit> edits)
    {
        int n = s.Deck.Count;
        var cards = new List<string>(s.Deck);
        var mods = Enumerable.Range(0, n).Select(_ => new List<string>()).ToList();
        foreach (var m in s.DeckMods ?? new List<RetailDeckMod>())
            if (m != null && m.Slot >= 0 && m.Slot < n) mods[m.Slot].Add(m.Enchantment);
        var opening = Enumerable.Range(0, n).Select(i => s.Opening != null && s.Opening.Contains(i)).ToList();
        var logs = Enumerable.Range(0, n).Select(_ => new List<string>()).ToList();
        foreach (var l in s.SlotLogs ?? new List<RetailSlotLog>())
            if (l != null && l.Slot >= 0 && l.Slot < n && l.Card != null) logs[l.Slot].Add(l.Card);
        foreach (var e in edits.Where(e => e.Op == RunEdit.OpAdd))
        {
            cards.Add(e.CardId);
            mods.Add(new List<string>());
            opening.Add(false);
            logs.Add(new List<string>());
        }
        var removed = new bool[cards.Count];
        foreach (var e in edits)
        {
            if (e.CardId != null && !Known(e.CardId)) return e.CardId + " is not an engine card";
            if (e.Op == RunEdit.OpAdd) continue;
            int limit = e.Op == RunEdit.OpEnchant ? cards.Count : n;
            if (e.SlotIndex < 0 || e.SlotIndex >= limit || removed[e.SlotIndex]) return "a match edit names a slot outside the deck";
            switch (e.Op)
            {
                case RunEdit.OpReplace:
                    cards[e.SlotIndex] = e.CardId;
                    mods[e.SlotIndex].Clear();
                    opening[e.SlotIndex] = false;
                    logs[e.SlotIndex].Clear();
                    break;
                case RunEdit.OpEnchant: mods[e.SlotIndex].Add(e.CardId); break;
                case RunEdit.OpOpening: opening[e.SlotIndex] = true; break;
                default: removed[e.SlotIndex] = true; break;
            }
        }
        var deck = new List<string>();
        var deckMods = new List<RetailDeckMod>();
        var openingSlots = new List<int>();
        var slotLogs = new List<RetailSlotLog>();
        for (int i = 0; i < cards.Count; i++)
        {
            if (removed[i]) continue;
            int at = deck.Count;
            deck.Add(cards[i]);
            deckMods.AddRange(mods[i].Select(id => new RetailDeckMod { Slot = at, Enchantment = id }));
            if (opening[i]) openingSlots.Add(at);
            slotLogs.AddRange(logs[i].Select(id => new RetailSlotLog { Slot = at, Card = id }));
        }
        s.Deck = deck;
        s.DeckMods = deckMods;
        s.Opening = openingSlots;
        s.SlotLogs = slotLogs;
        return null;
    }

    private static bool Known(string id)
    {
        try { return Cards.FromId(id) != null; } catch { return false; }
    }

    // ------------------------------------------------------------------ offers and picks

    // After a won round that is not the last: the round's passive or treasure offer (Picks with that round's afterRound) and
    // the loot offer. Both are drawn now and stored, so a restart shows the same options.
    private void OpenOffers(RetailRunState s, bool bolan = false)
    {
        s.PendingTreasure = null;
        s.PendingLoot = new List<RetailBundle>();
        // A won Bolan fight (owner F-2..15): 3 distinct rewards the run does not own, picked first.
        s.PendingReward = null;
        if (bolan)
        {
            var rewards = DrawRewards(s);
            if (rewards.Count > 0) s.PendingReward = new RetailOffer { Kind = KindReward, Offered = rewards };
        }
        var pick = Data.Picks.FirstOrDefault(p => p.AfterRound == s.Wins);
        if (pick != null)
        {
            var offered = DrawTreasures(s, pick);
            if (offered.Count > 0) s.PendingTreasure = new RetailOffer { Kind = pick.Kind, Offered = offered };
        }
        s.PendingLoot = DrawLoot(s);
        // A boss drop (owner Q4; Open O2 reading, provisional): the last loot offer becomes the beaten boss's card.
        string drop = DropOf(s, s.Bosses[s.Wins - 1]);
        if (drop != null && s.PendingLoot.Count > 0) s.PendingLoot[s.PendingLoot.Count - 1] = new RetailBundle { Title = null, Cards = { drop } };
        if (s.PendingReward != null || s.PendingTreasure != null || s.PendingLoot.Count > 0) s.Phase = RetailPhase.Picks;
        else PicksDone(s);
    }

    /// <summary>The kind of Bolan's reward offer (<see cref="RetailRunState.PendingReward"/>).</summary>
    internal const string KindReward = "reward";

    /// <summary>
    /// Bolan's reward offer (owner F-2..15): up to Bolan.RewardOptions distinct entries of Bolan.Rewards the run does not own,
    /// uniform without replacement (stream <see cref="TreasureStream"/>, the wins, <see cref="RewardDraw"/> + the draw).
    /// </summary>
    internal List<string> DrawRewards(RetailRunState s)
    {
        var b = Data.Bolan;
        if (b == null) return new List<string>();
        var candidates = b.Rewards.Where(id => !Owns(s, Data.FindTreasureEntry(id) ?? new RetailTreasureEntry { Id = id, Card = true })).Distinct(StringComparer.Ordinal).ToList();
        return Sample(candidates, b.RewardOptions, k => StableSeed.Derive(s.Seed, TreasureStream, s.Wins, RewardDraw + k));
    }

    /// <summary>
    /// The picks of a won round are done: the next match is set up at pre-match; in a Heist run after a round of "tavern.afterRounds"
    /// that is the round's tavern visit, drawn now and stored (once per round).
    /// </summary>
    private void PicksDone(RetailRunState s)
    {
        s.Phase = RetailPhase.PreMatch;
        var t = Data.Tavern;
        if (t != null && s.Tavern == null && t.AfterRounds.Contains(s.Wins) && !s.TavernsDone.Contains(s.Wins)) s.Tavern = DrawTavernVisit(s);
    }

    /// <summary>Takes Bolan's reward <paramref name="index"/> (before the round's other picks): a treasure joins the deck as a picked one would.</summary>
    internal void PickReward(RetailRunState s, int index)
    {
        if (s.Phase != RetailPhase.Picks || s.PendingReward == null) throw new InvalidOperationException("No reward is on offer.");
        if (index < 0 || index >= s.PendingReward.Offered.Count) throw new ArgumentOutOfRangeException(nameof(index));
        Take(s, s.PendingReward.Offered[index]);
        s.PendingReward = null;
        if (s.PendingTreasure == null && s.PendingLoot.Count == 0) PicksDone(s);
    }

    // A taken treasure or reward: its deck card joins the deck (a treasure), else it is held (a passive).
    private void Take(RetailRunState s, string id)
    {
        var entry = Data.FindTreasureEntry(id) ?? new RetailTreasureEntry { Id = id };
        string card = DeckCardOf(entry);
        if (card != null)
        {
            s.Deck.Add(card);
            s.Treasures.Add(id);
        }
        else s.Passives.Add(id);
    }

    /// <summary>
    /// The drop a win over <paramref name="encounter"/> offers ("bossDrops"), or null: none listed, or the run already holds the
    /// card. Only a won round with a loot pick offers it, so the last round's boss never does.
    /// </summary>
    internal string DropOf(RetailRunState s, string encounter)
    {
        if (encounter == null || !Data.BossDrops.TryGetValue(encounter, out var drop) || drop.Card == null) return null;
        return s.Deck.Contains(drop.Card) ? null : drop.Card;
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
        if (s.PendingReward != null) throw new InvalidOperationException("Bolan's reward is picked first.");
        if (index < 0 || index >= s.PendingTreasure.Offered.Count) throw new ArgumentOutOfRangeException(nameof(index));
        Take(s, s.PendingTreasure.Offered[index]);
        s.PendingTreasure = null;
        if (s.PendingLoot.Count == 0) PicksDone(s);
    }

    /// <summary>Takes loot offer <paramref name="index"/> (after the treasure offer, when one is open): its cards join the deck.</summary>
    internal void PickLoot(RetailRunState s, int index)
    {
        if (s.Phase != RetailPhase.Picks || s.PendingLoot.Count == 0) throw new InvalidOperationException("No loot is on offer.");
        if (s.PendingTreasure != null || s.PendingReward != null) throw new InvalidOperationException("The treasure offer is picked first.");
        if (index < 0 || index >= s.PendingLoot.Count) throw new ArgumentOutOfRangeException(nameof(index));
        s.Deck.AddRange(s.PendingLoot[index].Cards);
        s.PendingLoot = new List<RetailBundle>();
        PicksDone(s);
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
