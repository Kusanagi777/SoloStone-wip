using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Serialization;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.RandomPools;
using EngineCard = SabberStoneCore.Model.Card;

// Duels (offline), docs/design/duels.md: the run's data (data/duels/duels-v1.json), its saved state (an appended element of
// retail-adventures.xml) and its rules (hero, power and signature picks, the starting deck, the offers after each game, buckets,
// the opponent's draft and the match plan). Client-free, so the verify suite drives whole runs headless.

/// <summary>A bucket theme: a filter on cards (kind race, tag, school, type, secret or cost) and its title.</summary>
public sealed class DuelsTheme
{
    public string Name, Kind, Value;

    private static readonly Dictionary<string, int> Schools = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["ARCANE"] = 1, ["FIRE"] = 2, ["FROST"] = 3, ["NATURE"] = 4, ["HOLY"] = 5, ["SHADOW"] = 6, ["FEL"] = 7,
    };

    public bool Matches(EngineCard card)
    {
        switch (Kind)
        {
            case "race": return card.Type == CardType.MINION && card.IsRace((Race)Enum.Parse(typeof(Race), Value));
            case "tag": return card[(GameTag)Enum.Parse(typeof(GameTag), Value)] != 0;
            case "school": return card.Type == CardType.SPELL && card[GameTag.SPELL_SCHOOL] == Schools[Value];
            case "type": return card.Type == (CardType)Enum.Parse(typeof(CardType), Value);
            case "secret": return card.IsSecret;
            case "cost":
                var band = Value.Split('-');
                return card.Cost >= int.Parse(band[0], CultureInfo.InvariantCulture) && card.Cost <= int.Parse(band[1], CultureInfo.InvariantCulture);
            default: throw new InvalidOperationException("Unknown Duels theme kind " + Kind);
        }
    }

    /// <summary>True when the theme's kind and value name something the engine knows.</summary>
    public bool IsValid()
    {
        try
        {
            switch (Kind)
            {
                case "race": return Enum.IsDefined(typeof(Race), Value);
                case "tag": return Enum.IsDefined(typeof(GameTag), Value);
                case "school": return Schools.ContainsKey(Value);
                case "type": return Enum.IsDefined(typeof(CardType), Value);
                case "secret": return true;
                case "cost": var b = Value.Split('-'); return b.Length == 2 && int.Parse(b[0]) <= int.Parse(b[1]);
                default: return false;
            }
        }
        catch (FormatException) { return false; }
    }
}

public sealed class DuelsHero
{
    public string Id;
    public List<string> Classes = new List<string>(), Powers = new List<string>(), Signatures = new List<string>();
    public IReadOnlyList<CardClass> CardClasses => Classes.Select(c => (CardClass)Enum.Parse(typeof(CardClass), c)).ToArray();
}

/// <summary>data/duels/duels-v1.json, parsed.</summary>
public sealed class DuelsData
{
    public const int SchemaVersion = 1;
    public int MaxWins, MaxLosses, HeroOffer, DeckSize, CopyLimit, HealthBase, HealthPerGame, HealthMax, TurnCap, MaxPassives, MaxActives, BucketCount, BucketSize;
    public double UltraRareChance;
    public List<string> Schedule = new List<string>();
    public List<DuelsHero> Heroes = new List<DuelsHero>();
    public Dictionary<string, List<string>> Passives = new Dictionary<string, List<string>>(), Actives = new Dictionary<string, List<string>>();
    public Dictionary<string, DuelsTheme> Themes = new Dictionary<string, DuelsTheme>(StringComparer.Ordinal);
    public Dictionary<string, List<string>> ClassThemes = new Dictionary<string, List<string>>(), PowerThemes = new Dictionary<string, List<string>>();
    public HashSet<int> Sets = new HashSet<int>();
    public HashSet<string> DeckBans = new HashSet<string>(StringComparer.Ordinal), BucketBans = new HashSet<string>(StringComparer.Ordinal);

    public DuelsHero Hero(string id) => Heroes.First(h => h.Id == id);

    public static DuelsData Parse(string json)
    {
        var file = NpcWorldJson.Object(NpcWorldJson.Parse(json));
        if (NpcWorldJson.Integer(file, "schemaVersion") != SchemaVersion) throw new System.IO.InvalidDataException("duels-v1.json: unsupported schemaVersion");
        var run = NpcWorldJson.Object(file["run"]);
        var d = new DuelsData
        {
            MaxWins = NpcWorldJson.Integer(run, "maxWins"), MaxLosses = NpcWorldJson.Integer(run, "maxLosses"), HeroOffer = NpcWorldJson.Integer(run, "heroOffer"),
            DeckSize = NpcWorldJson.Integer(run, "deckSize"), CopyLimit = NpcWorldJson.Integer(run, "copyLimit"), HealthBase = NpcWorldJson.Integer(run, "healthBase"),
            HealthPerGame = NpcWorldJson.Integer(run, "healthPerGame"), HealthMax = NpcWorldJson.Integer(run, "healthMax"), TurnCap = NpcWorldJson.Integer(run, "turnCap"),
            MaxPassives = NpcWorldJson.Integer(run, "maxPassives"), MaxActives = NpcWorldJson.Integer(run, "maxActives"),
            BucketCount = NpcWorldJson.Integer(run, "bucketCount"), BucketSize = NpcWorldJson.Integer(run, "bucketSize"),
            UltraRareChance = NpcWorldJson.Number(run, "ultraRareChance"),
            Schedule = NpcWorldJson.Strings(file, "schedule", true),
        };
        foreach (var row in NpcWorldJson.List(file, "heroes").Cast<object>().Select(NpcWorldJson.Object))
            d.Heroes.Add(new DuelsHero
            {
                Id = NpcWorldJson.Text(row, "id"), Classes = NpcWorldJson.Strings(row, "classes", true),
                Powers = NpcWorldJson.Strings(row, "powers", true), Signatures = NpcWorldJson.Strings(row, "signatures", true),
            });
        foreach (var (key, target) in new[] { ("passives", d.Passives), ("actives", d.Actives) })
        {
            var pools = NpcWorldJson.Object(file[key]);
            foreach (var pool in pools.Keys) target[pool] = NpcWorldJson.Strings(pools, pool, true);
        }
        foreach (var row in NpcWorldJson.List(file, "themes").Cast<object>().Select(NpcWorldJson.Object))
        {
            var theme = new DuelsTheme { Name = NpcWorldJson.Text(row, "name"), Kind = NpcWorldJson.Text(row, "kind"), Value = NpcWorldJson.Text(row, "value", false) ?? "" };
            d.Themes[theme.Name] = theme;
        }
        foreach (var (key, target) in new[] { ("classThemes", d.ClassThemes), ("powerThemes", d.PowerThemes) })
        {
            var map = NpcWorldJson.Object(file[key]);
            foreach (var name in map.Keys) target[name] = NpcWorldJson.Strings(map, name, true);
        }
        foreach (var set in NpcWorldJson.List(file, "sets")) d.Sets.Add(Convert.ToInt32(set, CultureInfo.InvariantCulture));
        var bans = NpcWorldJson.Object(file["bans"]);
        foreach (var name in NpcWorldJson.Strings(bans, "deckbuilding", true)) d.DeckBans.Add(name);
        foreach (var name in NpcWorldJson.Strings(bans, "buckets", true)) d.BucketBans.Add(name);
        return d;
    }

    /// <summary>Problems with the data: each hero, power and treasure a scripted card of the engine, every theme known.</summary>
    public List<string> Validate()
    {
        var errors = new List<string>();
        bool Playable(string id) => Cards.FromId(id) is EngineCard c && c.Implemented && !c.Collectible;
        foreach (var h in Heroes)
        {
            if (!Playable(h.Id)) errors.Add("hero " + h.Id + " is not a playable card");
            if (h.Powers.Count < 2 || h.Signatures.Count < 3) errors.Add("hero " + h.Id + " has fewer than 2 powers or 3 signatures");
            foreach (var id in h.Powers.Concat(h.Signatures)) if (!Playable(id)) errors.Add(h.Id + ": " + id + " is not a playable card");
            foreach (var p in h.Powers) if (!PowerThemes.ContainsKey(p)) errors.Add(p + " has no power themes");
            foreach (var c in h.Classes) if (!Enum.IsDefined(typeof(CardClass), c) || !ClassThemes.ContainsKey(c)) errors.Add(h.Id + ": class " + c + " has no themes");
        }
        foreach (var id in Passives.Values.SelectMany(x => x))
            if (!Playable(id) || !DungeonRunContent.TryGet(id, out var content) || content.Kind != RunContentKind.PassiveTreasure) errors.Add("passive " + id + " is not a passive treasure");
        foreach (var id in Actives.Values.SelectMany(x => x)) if (!Playable(id)) errors.Add("active " + id + " is not a playable card");
        foreach (var t in Themes.Values) if (!t.IsValid()) errors.Add("theme " + t.Name + " is not valid");
        foreach (var name in ClassThemes.Values.Concat(PowerThemes.Values).SelectMany(x => x)) if (!Themes.ContainsKey(name)) errors.Add("unknown theme " + name);
        foreach (var kind in Schedule) if (!new[] { "passive1", "passive2", "active1", "active2", "bucket" }.Contains(kind)) errors.Add("unknown offer " + kind);
        if (Schedule.Count < MaxWins + MaxLosses - 1) errors.Add("the schedule is shorter than a run's offers");
        if (!ClassThemes.ContainsKey("NEUTRAL")) errors.Add("no NEUTRAL themes");
        return errors;
    }
}

public enum DuelsPhase { PickHero, PickPower, PickSignature, BuildDeck, PreMatch, Offer, Ended }

/// <summary>One offer option: a treasure (one card) or a bucket (its title and three cards).</summary>
public sealed class DuelsOption
{
    [XmlAttribute] public string Title;
    public List<string> Cards = new List<string>();
}

public sealed class DuelsOffer
{
    /// <summary>passive1, passive2, active1, active2 or bucket (data `schedule`).</summary>
    [XmlAttribute] public string Kind;
    /// <summary>The game the offer follows (1 = the run's first game).</summary>
    [XmlAttribute] public int AfterGame;
    public List<DuelsOption> Options = new List<DuelsOption>();
    /// <summary>The option taken, or -1 while the offer is open.</summary>
    [XmlAttribute] public int Picked = -1;
}

/// <summary>The next game's opponent: a Duels hero with its picks and its drafted deck, on the player's record.</summary>
public sealed class DuelsOpponent
{
    [XmlAttribute] public string Hero;
    [XmlAttribute] public string Power;
    [XmlAttribute] public string Signature;
    [XmlAttribute] public string Archetype;
    public List<string> Deck = new List<string>();
    public List<string> Passives = new List<string>();
}

public sealed class DuelsRunState
{
    [XmlAttribute] public int Mode;
    [XmlAttribute] public long Seed;
    [XmlAttribute] public DuelsPhase Phase;
    [XmlAttribute] public string Hero;
    [XmlAttribute] public string Power;
    [XmlAttribute] public string Signature;
    [XmlAttribute] public int Wins;
    [XmlAttribute] public int Losses;
    public List<string> HeroOffer = new List<string>();
    public List<string> Deck = new List<string>();
    public List<string> Passives = new List<string>();
    public List<string> Actives = new List<string>();
    public List<DuelsOffer> Offers = new List<DuelsOffer>();
    public DuelsOpponent Opponent;

    public int Games => Wins + Losses;
    public DuelsOffer OpenOffer => Offers.LastOrDefault(o => o.Picked < 0);
}

public sealed class DuelsResult
{
    [XmlAttribute] public string Hero;
    [XmlAttribute] public int Wins;
    [XmlAttribute] public int Losses;
}

/// <summary>A mode's record (design 8): runs finished, best wins, 12-win runs, the last 10 results.</summary>
public sealed class DuelsRecord
{
    [XmlAttribute] public int Runs;
    [XmlAttribute] public int BestWins;
    [XmlAttribute] public int TwelveWinRuns;
    public List<DuelsResult> Last = new List<DuelsResult>();
}

/// <summary>One Duels mode (1 Heroic, 2 Casual) in retail-adventures.xml: its run in progress (null when none) and record.</summary>
public sealed class DuelsModeRecord
{
    [XmlAttribute] public int Mode;
    public DuelsRunState Run;
    public DuelsRecord Record = new DuelsRecord();
}

/// <summary>The Duels rules over <see cref="DuelsData"/>.</summary>
public sealed class DuelsRun
{
    public const int Heroic = 1, Casual = 2;
    public const int LastResults = 10;
    public readonly DuelsData Data;
    private readonly Func<EngineCard, IReadOnlyList<CardClass>, bool, bool> _admit;

    /// <param name="admit">Extra admission for a pool card (card, the hero's classes, opponent side); null admits by
    /// <see cref="DungeonRunAdmission"/> (Player scope for the run player, Boss scope for the opponent, a catalog Wild run).</param>
    public DuelsRun(DuelsData data, Func<EngineCard, IReadOnlyList<CardClass>, bool, bool> admit = null)
    {
        Data = data;
        _admit = admit ?? ((card, classes, opponent) =>
            DungeonRunAdmission.Classify(card, card.Id, opponent ? AdmitScope.Boss : AdmitScope.Player, catalogRun: true, wild: true).Admitted);
    }

    private static Random Rng(DuelsRunState s, params long[] parts) => new Random(StableSeed.Derive(s.Seed, parts));

    // ------------------------------------------------------------------ the card pool

    private readonly Dictionary<string, EngineCard[]> _pools = new Dictionary<string, EngineCard[]>(StringComparer.Ordinal);

    /// <summary>The cards a deck of these classes may hold (design 3 and 6), ordinal by id; <paramref name="bucket"/> also
    /// applies the bucket ban list.</summary>
    public IReadOnlyList<EngineCard> Pool(IReadOnlyList<CardClass> classes, bool bucket, bool opponent = false)
    {
        string key = string.Join(",", classes) + "|" + bucket + "|" + opponent;
        if (_pools.TryGetValue(key, out var cached)) return cached;
        var pool = Cards.All.Where(c => c.Collectible && c.Implemented && c.Type != CardType.HERO && Data.Sets.Contains((int)c.Set)
                && WildFormat.IsWildLegal(c) && (c.Class == CardClass.NEUTRAL || classes.Contains(c.Class))
                && !Data.DeckBans.Contains(c.Name) && !(bucket && Data.BucketBans.Contains(c.Name)) && _admit(c, classes, opponent))
            .GroupBy(c => c.Id, StringComparer.Ordinal).Select(g => g.First()).OrderBy(c => c.Id, StringComparer.Ordinal).ToArray();
        _pools[key] = pool;
        return pool;
    }

    /// <summary>The bucket ban list as card ids, kept out of a Duels game's random generation (design 6).</summary>
    public IReadOnlyCollection<string> GenerationBans() =>
        Cards.All.Where(c => Data.BucketBans.Contains(c.Name)).Select(c => c.Id).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();

    public static int RarityWeight(EngineCard c) => c.Rarity == Rarity.LEGENDARY ? 1 : c.Rarity == Rarity.EPIC ? 2 : c.Rarity == Rarity.RARE ? 3 : 4;

    /// <summary>True when one more copy of <paramref name="card"/> keeps the deck legal: one Legendary, two of any other card.</summary>
    public static bool CanAdd(IEnumerable<string> deck, EngineCard card) =>
        deck.Count(id => id == card.Id) < (card.Rarity == Rarity.LEGENDARY ? 1 : 2);

    // ------------------------------------------------------------------ the run start

    public DuelsRunState Start(int mode, long seed)
    {
        if (mode != Heroic && mode != Casual) throw new ArgumentException("Duels mode is 1 (Heroic) or 2 (Casual).");
        var s = new DuelsRunState { Mode = mode, Seed = seed, Phase = DuelsPhase.PickHero };
        var rng = Rng(s, 1);
        s.HeroOffer = Data.Heroes.Select(h => h.Id).OrderBy(_ => rng.Next()).Take(Math.Min(Data.HeroOffer, Data.Heroes.Count)).ToList();
        return s;
    }

    public void PickHero(DuelsRunState s, string hero)
    {
        Expect(s, DuelsPhase.PickHero);
        if (!s.HeroOffer.Contains(hero)) throw new ArgumentException(hero + " is not offered.");
        s.Hero = hero; s.Phase = DuelsPhase.PickPower;
    }

    public IReadOnlyList<string> PowerOffer(DuelsRunState s) => Data.Hero(s.Hero).Powers;
    public IReadOnlyList<string> SignatureOffer(DuelsRunState s) => Data.Hero(s.Hero).Signatures;

    public void PickPower(DuelsRunState s, string power)
    {
        Expect(s, DuelsPhase.PickPower);
        if (!PowerOffer(s).Contains(power)) throw new ArgumentException(power + " is not offered.");
        s.Power = power; s.Phase = DuelsPhase.PickSignature;
    }

    public void PickSignature(DuelsRunState s, string signature)
    {
        Expect(s, DuelsPhase.PickSignature);
        if (!SignatureOffer(s).Contains(signature)) throw new ArgumentException(signature + " is not offered.");
        s.Signature = signature; s.Phase = DuelsPhase.BuildDeck;
    }

    /// <summary>Why the starting deck is not legal (design 3), or null: 15 different pool cards, each owned when
    /// <paramref name="owned"/> is given.</summary>
    public string CheckStartingDeck(DuelsRunState s, IReadOnlyList<string> ids, Func<string, bool> owned = null)
    {
        if (ids == null || ids.Count != Data.DeckSize) return "the deck needs " + Data.DeckSize + " cards";
        if (ids.Distinct(StringComparer.Ordinal).Count() != ids.Count) return "one copy of each card";
        var pool = new HashSet<string>(Pool(Data.Hero(s.Hero).CardClasses, false).Select(c => c.Id), StringComparer.Ordinal);
        var bad = ids.FirstOrDefault(id => !pool.Contains(id));
        if (bad != null) return bad + " is not in the Duels pool for this hero";
        if (owned != null && ids.FirstOrDefault(id => !owned(id)) is string missing) return missing + " is not in the collection";
        return null;
    }

    public void SetStartingDeck(DuelsRunState s, IReadOnlyList<string> ids, Func<string, bool> owned = null)
    {
        Expect(s, DuelsPhase.BuildDeck);
        string problem = CheckStartingDeck(s, ids, owned);
        if (problem != null) throw new ArgumentException(problem);
        s.Deck = ids.Concat(new[] { s.Signature }).ToList();
        s.Phase = DuelsPhase.PreMatch;
        s.Opponent = MakeOpponent(s);
    }

    /// <summary>One step back through the run's setup (power to hero, signature to power, deck to signature); false at any
    /// other phase, where nothing changes. The hero offer stays (it follows the seed).</summary>
    public bool StepBack(DuelsRunState s)
    {
        switch (s.Phase)
        {
            case DuelsPhase.PickPower: s.Hero = null; s.Phase = DuelsPhase.PickHero; return true;
            case DuelsPhase.PickSignature: s.Power = null; s.Phase = DuelsPhase.PickPower; return true;
            case DuelsPhase.BuildDeck: s.Signature = null; s.Phase = DuelsPhase.PickSignature; return true;
            default: return false;
        }
    }

    /// <summary>Retires the run (the playmat's Retire): a run with a game played ends with its record as it stands and counts
    /// like any finished run; a run with none is dropped uncounted. True when the run counted.</summary>
    public bool Retire(DuelsRunState s, DuelsRecord record)
    {
        if (s.Phase == DuelsPhase.Ended) return false;
        bool counted = s.Games > 0;
        s.Phase = DuelsPhase.Ended;
        s.Opponent = null;
        if (counted) Count(s, record);
        return counted;
    }

    private void Count(DuelsRunState s, DuelsRecord record)
    {
        if (record == null) return;
        record.Runs++;
        record.BestWins = Math.Max(record.BestWins, s.Wins);
        if (s.Wins >= Data.MaxWins) record.TwelveWinRuns++;
        record.Last.Add(new DuelsResult { Hero = s.Hero, Wins = s.Wins, Losses = s.Losses });
        while (record.Last.Count > LastResults) record.Last.RemoveAt(0);
    }

    /// <summary>The pool cards of the run's hero the player owns (<paramref name="owned"/> by engine id), as the Build Deck editor's
    /// candidates: one per engine id, owned 1 (the copy limit), ordered by Cost, name and id.</summary>
    internal IReadOnlyList<RunBuildCard> EditorCandidates(DuelsRunState s, Func<string, bool> owned, Func<string, string> clientId,
        Func<string, string> copyGroup)
    {
        return Pool(Data.Hero(s.Hero).CardClasses, false).Where(c => owned(c.Id)).Select(c => new RunBuildCard
        {
            Id = c.Id, ClientId = clientId?.Invoke(c.Id) ?? c.Id, Name = c.Name, Cost = c.Cost, Legendary = c.Rarity == Rarity.LEGENDARY,
            Owned = 1, CopyGroup = copyGroup?.Invoke(c.Id) ?? c.Id,
        }).OrderBy(c => c.Cost).ThenBy(c => c.Name, StringComparer.Ordinal).ThenBy(c => c.Id, StringComparer.Ordinal).ToList();
    }

    /// <summary>A legal starting deck from the owned pool cards (the menu's "Use a suggested deck"), or null when the collection
    /// holds fewer than 15 of them. One card per copy group, drawn by rarity weight.</summary>
    public List<string> SuggestDeck(DuelsRunState s, Func<string, bool> owned, Random rng, Func<string, string> copyGroup = null)
    {
        var pool = Pool(Data.Hero(s.Hero).CardClasses, false).Where(c => owned(c.Id)).ToList();
        var deck = new List<string>();
        var groups = new HashSet<string>(StringComparer.Ordinal);
        while (deck.Count < Data.DeckSize && pool.Count > 0)
        {
            var card = Weighted(pool, c => RarityWeight(c), rng);
            pool.Remove(card);
            if (groups.Add(copyGroup?.Invoke(card.Id) ?? card.Id)) deck.Add(card.Id);
        }
        return deck.Count == Data.DeckSize ? deck : null;
    }

    /// <summary>A starting deck drafted from the pool (the opponent's draft; also a suggestion for the player).</summary>
    public List<string> DraftDeck(IReadOnlyList<CardClass> classes, Random rng, bool opponent = false)
    {
        var pool = Pool(classes, false, opponent).ToList();
        var deck = new List<string>();
        while (deck.Count < Data.DeckSize && pool.Count > 0)
        {
            var card = Weighted(pool, c => RarityWeight(c), rng);
            deck.Add(card.Id);
            pool.Remove(card);
        }
        return deck;
    }

    private static EngineCard Weighted(IList<EngineCard> cards, Func<EngineCard, double> weight, Random rng)
    {
        double total = cards.Sum(weight), roll = rng.NextDouble() * total;
        foreach (var c in cards) { roll -= weight(c); if (roll < 0) return c; }
        return cards[cards.Count - 1];
    }

    // ------------------------------------------------------------------ a game

    public static int Health(DuelsData data, int gamesPlayed) => Math.Min(data.HealthMax, data.HealthBase + data.HealthPerGame * gamesPlayed);

    /// <summary>The next game's match plan: the player first, the opponent with The Coin, both at the run's Health.</summary>
    public RunMatchPlan BuildPlan(DuelsRunState s)
    {
        Expect(s, DuelsPhase.PreMatch);
        var hero = Data.Hero(s.Hero);
        var o = s.Opponent ?? throw new InvalidOperationException("Duels run has no opponent.");
        var pools = Data.Actives.Values.SelectMany(x => x).ToArray();
        return new RunMatchPlan
        {
            PlayerHero = Cards.FromId(s.Hero), PlayerHeroPowerId = s.Power, PlayerDeck = s.Deck.Select(Cards.FromId).ToList(),
            PlayerTreasures = s.Passives.ToList(), PlayerHeroHealth = Health(Data, s.Games),
            BossHero = Cards.FromId(o.Hero), BossHeroPowerId = o.Power, BossHealth = Health(Data, s.Games),
            BossDeck = o.Deck.Select(Cards.FromId).ToList(), BossTreasures = o.Passives.ToList(),
            CombinedPools = true, ExcludedGenerated = GenerationBans(), ExcludedGeneratedBoss = GenerationBans(), TurnCap = Data.TurnCap,
            RunContext = new RunContext(s.Wins, null, pools, null, null, null, null, hero.CardClasses),
            EncounterId = "duels:" + o.Hero, EncounterDeck = true,
        };
    }

    /// <summary>The opponent as a boss row for <see cref="DungeonRunBossPilot"/> (the fair AI with the deck's archetype).</summary>
    internal DungeonRunBoss OpponentBoss(DuelsRunState s) => new DungeonRunBoss
    {
        Id = "duels." + s.Games + "." + s.Opponent.Hero, Name = Cards.FromId(s.Opponent.Hero).Name, HeroCard = s.Opponent.Hero,
        Power = s.Opponent.Power, Archetype = s.Opponent.Archetype,
    };

    public static int MatchSeed(DuelsRunState s) => StableSeed.Derive(s.Seed, 2, s.Games);

    /// <summary>Records a game's result (a tie or the turn limit is a loss, design 1; a fault replays the game) and opens the
    /// next offer, or ends the run with its record.</summary>
    public void RecordOutcome(DuelsRunState s, DungeonRunOutcome outcome, DuelsRecord record)
    {
        Expect(s, DuelsPhase.PreMatch);
        if (outcome == DungeonRunOutcome.Fault) return;
        if (outcome == DungeonRunOutcome.Win) s.Wins++; else s.Losses++;
        if (s.Wins >= Data.MaxWins || s.Losses >= Data.MaxLosses)
        {
            s.Phase = DuelsPhase.Ended;
            s.Opponent = null;
            Count(s, record);
            return;
        }
        s.Offers.Add(MakeOffer(s, s.Games, s.Deck, s.Passives, s.Actives, Data.Hero(s.Hero), s.Power, Rng(s, 3, s.Games), false));
        s.Phase = DuelsPhase.Offer;
    }

    /// <summary>Takes option <paramref name="index"/> of the open offer and meets the next opponent.</summary>
    public void Choose(DuelsRunState s, int index)
    {
        Expect(s, DuelsPhase.Offer);
        var offer = s.OpenOffer;
        if (index < 0 || index >= offer.Options.Count) throw new ArgumentException("No option " + index + ".");
        offer.Picked = index;
        Apply(offer.Kind, offer.Options[index], s.Deck, s.Passives, s.Actives);
        s.Phase = DuelsPhase.PreMatch;
        s.Opponent = MakeOpponent(s);
    }

    private static void Apply(string kind, DuelsOption option, List<string> deck, List<string> passives, List<string> actives)
    {
        if (kind.StartsWith("passive", StringComparison.Ordinal)) passives.AddRange(option.Cards);
        else
        {
            deck.AddRange(option.Cards);
            if (kind.StartsWith("active", StringComparison.Ordinal)) actives.AddRange(option.Cards);
        }
    }

    // ------------------------------------------------------------------ offers

    /// <summary>The offer after game <paramref name="afterGame"/> (design 4 and 5).</summary>
    public DuelsOffer MakeOffer(DuelsRunState s, int afterGame, IReadOnlyList<string> deck, IReadOnlyList<string> passives, IReadOnlyList<string> actives,
        DuelsHero hero, string power, Random rng, bool opponent)
    {
        string kind = Data.Schedule[Math.Min(afterGame, Data.Schedule.Count) - 1];
        // The maxima (2 passives, 5 actives) hold by the schedule; past them a bucket is offered instead.
        if (kind.StartsWith("passive", StringComparison.Ordinal) && passives.Count >= Data.MaxPassives
            || kind.StartsWith("active", StringComparison.Ordinal) && actives.Count >= Data.MaxActives) kind = "bucket";
        var offer = new DuelsOffer { Kind = kind, AfterGame = afterGame };
        if (kind == "bucket") offer.Options = Buckets(deck, hero, power, rng, opponent);
        else
        {
            bool passive = kind.StartsWith("passive", StringComparison.Ordinal);
            string pool = kind.EndsWith("1", StringComparison.Ordinal) ? "pool1" : "pool2";
            var source = passive ? Data.Passives : Data.Actives;
            var held = new HashSet<string>(passive ? passives : actives, StringComparer.Ordinal);
            var main = source[pool].Where(id => !held.Contains(id)).OrderBy(_ => rng.Next()).ToList();
            var ultra = (source.TryGetValue("ultra", out var u) ? u : new List<string>()).Where(id => !held.Contains(id)).OrderBy(_ => rng.Next()).ToList();
            var picks = new List<string>();
            for (int i = 0; i < 3; i++)
            {
                bool rare = pool == "pool2" && ultra.Count > 0 && rng.NextDouble() < Data.UltraRareChance;
                var from = rare ? ultra : main.Count > 0 ? main : ultra;
                if (from.Count == 0) break;
                picks.Add(from[0]);
                main.Remove(from[0]); ultra.Remove(from[0]);
            }
            offer.Options = picks.Select(id => new DuelsOption { Title = Cards.FromId(id).Name, Cards = new List<string> { id } }).ToList();
        }
        return offer;
    }

    /// <summary>The themes of a hero and power with their weights: the class lists and NEUTRAL at 1, the power's at 2.</summary>
    public List<(DuelsTheme Theme, int Weight)> ThemesFor(DuelsHero hero, string power)
    {
        var weights = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var name in hero.Classes.Concat(new[] { "NEUTRAL" }).SelectMany(c => Data.ClassThemes.TryGetValue(c, out var l) ? l : new List<string>()))
            weights[name] = Math.Max(weights.TryGetValue(name, out int w) ? w : 0, 1);
        if (power != null && Data.PowerThemes.TryGetValue(power, out var favoured)) foreach (var name in favoured) weights[name] = 2;
        return weights.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => (Data.Themes[p.Key], p.Value)).ToList();
    }

    /// <summary>Three buckets: two designer buckets (weighted themes) on the sides, the smart bucket in the middle.</summary>
    public List<DuelsOption> Buckets(IReadOnlyList<string> deck, DuelsHero hero, string power, Random rng, bool opponent)
    {
        var pool = Pool(hero.CardClasses, true, opponent).Where(c => CanAdd(deck, c)).ToList();
        var themes = ThemesFor(hero, power).Where(t => pool.Count(t.Theme.Matches) >= Data.BucketSize).ToList();
        var used = new HashSet<string>(StringComparer.Ordinal);
        DuelsTheme PickDesigner()
        {
            var left = themes.Where(t => !used.Contains(t.Theme.Name)).ToList();
            if (left.Count == 0) return null;
            int total = left.Sum(t => t.Weight), roll = rng.Next(total);
            foreach (var t in left) { roll -= t.Weight; if (roll < 0) return t.Theme; }
            return left[left.Count - 1].Theme;
        }
        var first = PickDesigner(); if (first != null) used.Add(first.Name);
        var second = PickDesigner(); if (second != null) used.Add(second.Name);
        // The smart bucket's theme: the one the deck matches most, not a designer theme; ties by the seeded order.
        var deckCards = deck.Select(Cards.FromId).Where(c => c != null).ToList();
        var smart = themes.Where(t => !used.Contains(t.Theme.Name)).Select(t => t.Theme).OrderBy(_ => rng.Next()).ToList()
            .OrderByDescending(t => deckCards.Count(t.Matches)).FirstOrDefault();
        var taken = new HashSet<string>(StringComparer.Ordinal);
        DuelsOption Fill(DuelsTheme theme, bool curve)
        {
            var from = pool.Where(c => !taken.Contains(c.Id) && (theme == null || theme.Matches(c))).ToList();
            if (from.Count < Data.BucketSize) { theme = null; from = pool.Where(c => !taken.Contains(c.Id)).ToList(); }
            var option = new DuelsOption { Title = theme?.Name ?? "Assorted" };
            for (int i = 0; i < Data.BucketSize && from.Count > 0; i++)
            {
                var card = Weighted(from, c => RarityWeight(c) * (curve ? CurveWeight(deckCards, c) : 1.0), rng);
                option.Cards.Add(card.Id); taken.Add(card.Id); from.Remove(card);
            }
            return option;
        }
        var a = Fill(first, false); var middle = Fill(smart, true); var b = Fill(second, false);
        return new List<DuelsOption> { a, middle, b };
    }

    /// <summary>The smart bucket's curve weight: higher for a Cost band (1 to 7+) below its even share of the deck.</summary>
    public static double CurveWeight(IReadOnlyList<EngineCard> deck, EngineCard card)
    {
        int Band(EngineCard c) => Math.Max(1, Math.Min(7, c.Cost));
        double share = deck.Count == 0 ? 0 : deck.Count(c => Band(c) == Band(card)) / (double)deck.Count;
        return 1.0 + Math.Max(0, 1.0 / 7 - share) * 7;
    }

    // ------------------------------------------------------------------ the opponent

    /// <summary>The next game's opponent (design 7): a uniform hero, power and signature, a drafted deck and one simulated
    /// offer per game it has played (the player's record), the smart bucket and a uniform treasure of each.</summary>
    public DuelsOpponent MakeOpponent(DuelsRunState s)
    {
        var rng = Rng(s, 4, s.Games);
        var hero = Data.Heroes[rng.Next(Data.Heroes.Count)];
        var o = new DuelsOpponent { Hero = hero.Id, Power = hero.Powers[rng.Next(hero.Powers.Count)], Signature = hero.Signatures[rng.Next(hero.Signatures.Count)] };
        o.Deck = DraftDeck(hero.CardClasses, rng, opponent: true);
        o.Deck.Add(o.Signature);
        var actives = new List<string>();
        for (int game = 1; game <= s.Games; game++)
        {
            var offer = MakeOffer(s, game, o.Deck, o.Passives, actives, hero, o.Power, rng, true);
            if (offer.Options.Count == 0) continue;
            int pick = offer.Kind == "bucket" ? 1 : rng.Next(offer.Options.Count);
            Apply(offer.Kind, offer.Options[Math.Min(pick, offer.Options.Count - 1)], o.Deck, o.Passives, actives);
        }
        double avg = o.Deck.Select(Cards.FromId).Average(c => c.Cost);
        o.Archetype = avg < 3.2 ? "aggro" : avg < 4.2 ? "midrange" : "control";
        return o;
    }

    private static void Expect(DuelsRunState s, DuelsPhase phase)
    {
        if (s.Phase != phase) throw new InvalidOperationException("Duels run is at " + s.Phase + ", not " + phase + ".");
    }
}
