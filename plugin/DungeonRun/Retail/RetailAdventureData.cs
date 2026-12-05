using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// A retail solo adventure's run definition (design 5.2): data/retail-adventures/<adventure>-v1.json plus the adventure's
// loot buckets from data/dungeon-run/reference/buckets.json. Pure data: no client, Unity or profile type, so the verify
// suites compile it alone. Every value object of the file names its source (a key of "sources": a wiki page or Blizzard
// article URL, "client <table> <row>", or "owner <date> ..."); the parser records each reference in SourceRefs and the
// validator checks that every one resolves.

/// <summary>One playable class row: its hero, Hero Power (and the form Justicar's Ring upgrades it to) and fixed starter.</summary>
internal sealed class RetailClass
{
    /// <summary>The engine CardClass name (DRUID, ..., WARRIOR).</summary>
    internal string Class;
    /// <summary>The client's TAG_CLASS number (DUNGEON_CRAWL_DECK_CLASS, PLAYER_SELECTED_HERO_CLASS).</summary>
    internal int TagClass;
    internal string Hero, Power, UpgradedPower;
    /// <summary>The class row's display name ("name", optional: a guest hero's name, e.g. Tess Greymane).</summary>
    internal string Name;
    /// <summary>The client's ADVENTURE_GUEST_HEROES.guestHeroId of this class row ("guestHero", optional; 0 when none).</summary>
    internal int GuestHero;
    internal List<string> Starter = new List<string>();
    /// <summary>
    /// The Cannons the class's hero starts with ("startCannons", optional; 0 keeps the engine's start: Darius's two, one at each
    /// edge). The retail Monster Hunt's Darius: 1, in the middle of the board with no edge mark (owner 2026-12-05 Q8 revised:
    /// "the cannon starts in the middle"); RunMatchPlan.PlayerStartCannons.
    /// </summary>
    internal int StartCannons;
    internal string Source;
}

/// <summary>One round: the encounter pool it draws from, optional draw weights, the boss's start-mana bonus and Health.</summary>
internal sealed class RetailRound
{
    internal int Round;
    internal List<string> Pool = new List<string>();
    /// <summary>
    /// Extra encounters a run of one class adds to <see cref="Pool"/> ("classPools", optional: class -&gt; encounter ids, e.g.
    /// each hunter's Final Nemesis). <see cref="RetailRun.PoolFor"/> is the pool a run of that class draws from.
    /// </summary>
    internal Dictionary<string, List<string>> ClassPools = new Dictionary<string, List<string>>(StringComparer.Ordinal);
    /// <summary>Per-encounter draw weights (absent: uniform). Owner Q1 keeps the field with no weights.</summary>
    internal Dictionary<string, int> Weights = new Dictionary<string, int>(StringComparer.Ordinal);
    internal int BossManaBonus;
    /// <summary>The boss's Health this round, or null for the encounter's printed (client hero card) Health.</summary>
    internal int? BossHealth;
    internal string Source;
}

internal sealed class RetailPick
{
    internal int AfterRound;
    /// <summary>"passive" or "treasure".</summary>
    internal string Kind;
    /// <summary>The key of <see cref="RetailAdventureData.TreasurePools"/> the offer draws from.</summary>
    internal string Pool;
    internal string Source;
}

internal sealed class RetailHealth
{
    internal int Start, PerWin;
    internal string Source;
}

/// <summary>A treasure pool entry. <see cref="Card"/>: an ordinary engine card added to the deck as itself (no run shell).</summary>
internal sealed class RetailTreasureEntry
{
    internal string Id;
    internal bool Card;
    /// <summary>Classes it is offered to (empty: every class).</summary>
    internal List<string> Classes = new List<string>();
    /// <summary>Rounds after which it may be offered (empty: every pick of its pool).</summary>
    internal List<int> Rounds = new List<int>();
}

internal sealed class RetailTreasureOffer
{
    internal int Options = 3;
    internal bool Distinct = true, ExcludeOwned = true;
    internal string Source;
}

internal sealed class RetailLoot
{
    internal int Offers, CardsPerBundle;
    internal bool DistinctBuckets, Duplicates, NeutralBuckets, RoundScaling;
    internal string BucketSource;
    /// <summary>"uniform" or "synergy" (crate weight = SynergyBase + SynergyPerSharedCard x distinct pool cards in the deck).</summary>
    internal string Weighting;
    internal int SynergyBase, SynergyPerSharedCard;
    /// <summary>
    /// Title cards for buckets whose buckets.json row has no labelCardId ("loot.titles", optional): key "&lt;CLASS&gt;:&lt;label&gt;"
    /// (the engine class name, so two classes' buckets of the same label stay apart) or the plain label.
    /// </summary>
    internal Dictionary<string, string> Titles = new Dictionary<string, string>(StringComparer.Ordinal);
    internal string Source;
}

/// <summary>A loot bucket ("crate"): its title card (the label the playmat shows), its class and its card pool.</summary>
internal sealed class RetailBucket
{
    internal string Title, Class, Label;
    internal List<string> Members = new List<string>();
}

internal sealed class RetailCardBackReward
{
    internal int Id;
    internal string Name, Condition, Source;
}

internal sealed class RetailOwedReward
{
    internal string Id, Kind, Set, Condition;
    internal int Count;
}

internal sealed class RetailRewards
{
    internal bool CrownPerClass;
    internal RetailCardBackReward CardBack;
    internal List<RetailOwedReward> Owed = new List<RetailOwedReward>();
    internal string Source;
}

internal sealed class RetailBossDeck
{
    internal List<string> Cards = new List<string>();
    internal string Source;
}

/// <summary>
/// How one encounter is played in this adventure beyond its shared row (an owner ruling): <see cref="Rule"/> "room" is the
/// engine's room rule (the boss draws and plays no card: the Treasure Vault), which the encounter's row must carry.
/// </summary>
internal sealed class RetailEncounterRule
{
    internal string Rule, Note, Source;
}

/// <summary>A boss's encounter treasure ("bossDrops": encounter id -&gt; card): offered after a win over that boss.</summary>
internal sealed class RetailBossDrop
{
    internal string Card, Source;
}

/// <summary>
/// A card this adventure's retail plans may hold although the combined mode's admission table rejects it ("admissionLifts"):
/// <see cref="Scope"/> "boss" (a boss deck) or "player". Read only by the retail validator and retail plans.
/// </summary>
internal sealed class RetailLift
{
    internal string Id, Scope, Source;
}

/// <summary>Run-level restarts of one fight ("restarts", optional): how often Alternate Timeline may restage a fight.</summary>
internal sealed class RetailRestarts
{
    internal int AlternateTimelinePerFight;
    internal string Source;
}

/// <summary>A hero card the Final Challenge's player holds from the start: the hero, the 12 cards it shuffles in, its passives.</summary>
internal sealed class RetailHeroCard
{
    internal string Hero;
    internal List<string> Deck = new List<string>();
    internal List<string> Passives = new List<string>();
    /// <summary>The Cannons it summons when played ("cannons", optional, 0 by default; Darius's GILA_600h2: 1, owner O5).</summary>
    internal int Cannons;
}

/// <summary>
/// The adventure's single bonus fight ("finalChallenge", optional): its client mode and row, the boss encounter, the player's
/// hero, power, Health, deck and opening passives, the hero cards in hand, the boss's extra Mana and the entry gate.
/// </summary>
internal sealed class RetailFinalChallengeData
{
    internal int ModeId, AdventureDataId, Health, BossManaBonus;
    internal string Encounter, Hero, Power, Gate, Source;
    internal List<string> Deck = new List<string>();
    internal List<string> OpeningPassives = new List<string>();
    internal List<RetailHeroCard> HeroCards = new List<RetailHeroCard>();
}

/// <summary>
/// Run behaviour shared by every retail adventure ("runRules", optional; it records the rulings and their sources):
/// <see cref="Coin"/> "none" (the player goes first, nobody gets The Coin: owner 2026-12-05 I1, RetailRun.BuildPlan's NoCoin);
/// <see cref="UnbuildableRun"/> "trash" (a stored run that no longer builds is deleted and the player starts fresh: owner
/// 2026-12-05 M5, RetailRun.DropUnplayable). One implementation for every retail adventure, so these are the only values
/// and the defaults.
/// </summary>
internal sealed class RetailRunRules
{
    internal string Coin = RetailAdventureData.CoinNone, UnbuildableRun = RetailAdventureData.UnbuildableTrash, Source;
}

/// <summary>A value used until the owner rules: its JSON path and the question.</summary>
internal sealed class RetailProvisional
{
    internal string Path, Question;
}

internal sealed class RetailAdventureData
{
    internal const int SchemaVersion = 1;
    internal const string TieLoss = "loss", TieRetry = "retry";
    internal const string KindPassive = "passive", KindTreasure = "treasure";
    internal const string HealthPrinted = "printed", HealthPerRound = "per-round";
    internal const string WeightingUniform = "uniform", WeightingSynergy = "synergy";
    internal const string RuleRoom = "room";
    /// <summary>A card-back condition only the Final Challenge's rule meets (RetailProgressRules.Met never does).</summary>
    internal const string ConditionFinalChallengeWon = "final-challenge-won";
    /// <summary>The Final Challenge gate: a won run with every class of the data.</summary>
    internal const string GateAllClassesWon = "all-classes-won";
    internal const string CoinNone = "none";
    internal const string UnbuildableTrash = "trash";
    internal const string LiftBoss = "boss", LiftPlayer = "player";

    internal string Id;
    internal int AdventureDbId, ModeId, AdventureDataId, BossCardBack;
    internal List<RetailClass> Classes = new List<RetailClass>();
    internal List<RetailRound> Rounds = new List<RetailRound>();
    internal List<RetailPick> Picks = new List<RetailPick>();
    internal RetailHealth Health;
    /// <summary>"printed" (every round's boss has its printed Health) or "per-round" (<see cref="RetailRound.BossHealth"/>).</summary>
    internal string BossHealthRule;
    /// <summary>"uniform" or "weighted" boss draw (owner Q1: uniform).</summary>
    internal string BossDrawWeighting;
    /// <summary>Whether a boss may appear twice in one run (owner Q5: never; counted per boss, not per encounter: RetailRun.BossOf).</summary>
    internal bool BossesRepeat;
    internal Dictionary<string, List<RetailTreasureEntry>> TreasurePools = new Dictionary<string, List<RetailTreasureEntry>>(StringComparer.Ordinal);
    internal RetailTreasureOffer TreasureOffer;
    internal RetailLoot Loot;
    internal List<RetailBucket> Buckets = new List<RetailBucket>();
    /// <summary>"loss" or "retry" (owner Q5: a tie counts as a loss).</summary>
    internal string Tie;
    /// <summary>"client": the client's own entry gate (owner Q5a).</summary>
    internal string EntryGate;
    internal RetailRewards Rewards;
    internal Dictionary<string, RetailBossDeck> BossDecks = new Dictionary<string, RetailBossDeck>(StringComparer.Ordinal);
    /// <summary>Per-encounter rulings ("encounterRules", optional).</summary>
    internal Dictionary<string, RetailEncounterRule> EncounterRules = new Dictionary<string, RetailEncounterRule>(StringComparer.Ordinal);
    /// <summary>Encounter treasures ("bossDrops", optional): encounter id -&gt; the card offered after a win over it.</summary>
    internal Dictionary<string, RetailBossDrop> BossDrops = new Dictionary<string, RetailBossDrop>(StringComparer.Ordinal);
    /// <summary>Admission lifts ("admissionLifts", optional).</summary>
    internal List<RetailLift> AdmissionLifts = new List<RetailLift>();
    /// <summary>Run-level restarts ("restarts"), null when absent.</summary>
    internal RetailRestarts Restarts;
    /// <summary>The bonus fight ("finalChallenge"), null when absent.</summary>
    internal RetailFinalChallengeData FinalChallenge;
    /// <summary>Shared run behaviour ("runRules"); never null (absent: "none" and "trash", the shared rules).</summary>
    internal RetailRunRules RunRules = new RetailRunRules();
    internal List<RetailProvisional> Provisional = new List<RetailProvisional>();
    internal Dictionary<string, string> Sources = new Dictionary<string, string>(StringComparer.Ordinal);
    /// <summary>Every source reference in the file: (JSON path, source key). The validator resolves each.</summary>
    internal List<KeyValuePair<string, string>> SourceRefs = new List<KeyValuePair<string, string>>();

    internal RetailClass FindClass(string cls) => cls == null ? null : Classes.FirstOrDefault(c => c.Class == cls);
    internal RetailRound RoundAt(int round) => Rounds.FirstOrDefault(r => r.Round == round);
    internal IEnumerable<RetailBucket> BucketsOf(string cls) => Buckets.Where(b => b.Class == cls);
    internal RetailTreasureEntry FindTreasureEntry(string id) =>
        id == null ? null : TreasurePools.Values.SelectMany(p => p).FirstOrDefault(t => t.Id == id);

    /// <summary>
    /// Parses the adventure's data file and its bucket file. Throws <see cref="InvalidDataException"/> naming the key at fault.
    /// </summary>
    internal static RetailAdventureData Parse(string json, string bucketsJson)
    {
        var d = new RetailAdventureData();
        var root = Obj(NpcWorldJson.Parse(json), "(root)");
        if (Int(root, "schemaVersion", "") != SchemaVersion) throw Bad("schemaVersion", "unsupported value");
        d.Id = Text(root, "adventure", "");
        d.AdventureDbId = Int(root, "adventureDbId", "");
        d.ModeId = Int(root, "modeId", "");
        d.AdventureDataId = Int(root, "adventureDataId", "");
        d.BossCardBack = Int(root, "bossCardBack", "");
        d.Ref("identity", Text(root, "identitySource", ""));

        int i = 0;
        foreach (var row in Rows(root, "classes", ""))
        {
            string at = "classes[" + i++ + "]";
            var c = new RetailClass
            {
                Class = Text(row, "class", at), TagClass = Int(row, "tagClass", at), Hero = Text(row, "hero", at),
                Power = Text(row, "power", at), UpgradedPower = Text(row, "upgradedPower", at, false),
                Name = Text(row, "name", at, false), GuestHero = Int(row, "guestHero", at, 0),
                Starter = Strings(row, "starter", at), StartCannons = Int(row, "startCannons", at, 0), Source = SourceOf(d, row, at),
            };
            foreach (var key in row.Keys.Where(k => k.EndsWith("Source", StringComparison.Ordinal))) d.Ref(at + "." + key, Text(row, key, at));
            if (d.FindClass(c.Class) != null) throw Bad(at + ".class", "class " + c.Class + " listed twice");
            d.Classes.Add(c);
        }

        var health = Obj(Get(root, "health", ""), "health");
        d.Health = new RetailHealth { Start = Int(health, "start", "health"), PerWin = Int(health, "perWin", "health"), Source = SourceOf(d, health, "health") };

        var bossHealth = Obj(Get(root, "bossHealth", ""), "bossHealth");
        d.BossHealthRule = Text(bossHealth, "rule", "bossHealth");
        SourceOf(d, bossHealth, "bossHealth");
        var perRound = new List<int?>();
        if (d.BossHealthRule == HealthPerRound)
        {
            foreach (object v in List(bossHealth, "rounds", "bossHealth"))
            {
                if (v is string s && s == HealthPrinted) perRound.Add(null);
                else if (v is long n && n > 0 && n <= int.MaxValue) perRound.Add((int)n);
                else throw Bad("bossHealth.rounds[" + perRound.Count + "]", "expected \"printed\" or a positive integer");
            }
        }
        else if (d.BossHealthRule != HealthPrinted) throw Bad("bossHealth.rule", "expected \"printed\" or \"per-round\"");

        i = 0;
        foreach (var row in Rows(root, "rounds", ""))
        {
            string at = "rounds[" + i + "]";
            var r = new RetailRound
            {
                Round = Int(row, "round", at), Pool = Strings(row, "pool", at), BossManaBonus = Int(row, "bossManaBonus", at),
                Source = SourceOf(d, row, at),
            };
            if (r.Round != i + 1) throw Bad(at + ".round", "rounds must be numbered 1, 2, ... in order");
            if (row.TryGetValue("weights", out object w) && w != null)
                foreach (var pair in Obj(w, at + ".weights")) r.Weights[pair.Key] = ToInt(pair.Value, at + ".weights." + pair.Key);
            if (row.TryGetValue("classPools", out object cp) && cp != null)
            {
                var classPools = Obj(cp, at + ".classPools");
                foreach (string cls in classPools.Keys) r.ClassPools[cls] = Strings(classPools, cls, at + ".classPools");
            }
            foreach (var key in row.Keys.Where(k => k.EndsWith("Source", StringComparison.Ordinal))) d.Ref(at + "." + key, Text(row, key, at));
            if (d.BossHealthRule == HealthPerRound)
            {
                if (i >= perRound.Count) throw Bad("bossHealth.rounds", "no entry for round " + r.Round);
                r.BossHealth = perRound[i];
            }
            d.Rounds.Add(r);
            i++;
        }
        if (d.BossHealthRule == HealthPerRound && perRound.Count != d.Rounds.Count) throw Bad("bossHealth.rounds", "one entry per round expected");

        var draw = Obj(Get(root, "bossDraw", ""), "bossDraw");
        d.BossDrawWeighting = Text(draw, "weighting", "bossDraw");
        d.BossesRepeat = NpcWorldJson.Boolean(draw, "repeats");
        SourceOf(d, draw, "bossDraw");
        if (draw.ContainsKey("repeatsSource")) d.Ref("bossDraw.repeatsSource", Text(draw, "repeatsSource", "bossDraw"));

        i = 0;
        foreach (var row in Rows(root, "picks", ""))
        {
            string at = "picks[" + i++ + "]";
            var p = new RetailPick { AfterRound = Int(row, "afterRound", at), Kind = Text(row, "kind", at), Pool = Text(row, "pool", at), Source = SourceOf(d, row, at) };
            if (p.Kind != KindPassive && p.Kind != KindTreasure) throw Bad(at + ".kind", "expected \"passive\" or \"treasure\"");
            d.Picks.Add(p);
        }

        var offer = Obj(Get(root, "treasureOffer", ""), "treasureOffer");
        d.TreasureOffer = new RetailTreasureOffer
        {
            Options = Int(offer, "options", "treasureOffer"), Distinct = NpcWorldJson.Boolean(offer, "distinct"),
            ExcludeOwned = NpcWorldJson.Boolean(offer, "excludeOwned"), Source = SourceOf(d, offer, "treasureOffer"),
        };

        var pools = Obj(Get(root, "treasurePools", ""), "treasurePools");
        SourceOf(d, pools, "treasurePools");
        foreach (var pair in pools)
        {
            if (pair.Key == "source") continue;
            string at = "treasurePools." + pair.Key;
            var entries = new List<RetailTreasureEntry>();
            int k = 0;
            foreach (object item in Arr(pair.Value, at))
            {
                string eat = at + "[" + k++ + "]";
                if (item is string id) { entries.Add(new RetailTreasureEntry { Id = id }); continue; }
                var row = Obj(item, eat);
                var e = new RetailTreasureEntry { Id = Text(row, "id", eat), Card = NpcWorldJson.Boolean(row, "card") };
                if (row.ContainsKey("classes")) e.Classes = Strings(row, "classes", eat);
                if (row.ContainsKey("rounds")) e.Rounds = List(row, "rounds", eat).Cast<object>().Select((v, j) => ToInt(v, eat + ".rounds[" + j + "]")).ToList();
                entries.Add(e);
            }
            d.TreasurePools[pair.Key] = entries;
        }
        foreach (var p in d.Picks)
            if (!d.TreasurePools.ContainsKey(p.Pool)) throw Bad("picks", "pool " + p.Pool + " is not a key of treasurePools");

        var loot = Obj(Get(root, "loot", ""), "loot");
        d.Loot = new RetailLoot
        {
            Offers = Int(loot, "offers", "loot"), CardsPerBundle = Int(loot, "cardsPerBundle", "loot"),
            DistinctBuckets = NpcWorldJson.Boolean(loot, "distinctBuckets"), Duplicates = NpcWorldJson.Boolean(loot, "duplicates"),
            NeutralBuckets = NpcWorldJson.Boolean(loot, "neutralBuckets"), RoundScaling = NpcWorldJson.Boolean(loot, "roundScaling"),
            BucketSource = Text(loot, "bucketSource", "loot"), Weighting = Text(loot, "weighting", "loot"),
            SynergyBase = Int(loot, "synergyBase", "loot", 1), SynergyPerSharedCard = Int(loot, "synergyPerSharedCard", "loot", 0),
            Source = SourceOf(d, loot, "loot"),
        };
        if (loot.ContainsKey("duplicatesSource")) d.Ref("loot.duplicatesSource", Text(loot, "duplicatesSource", "loot"));
        if (loot.TryGetValue("titles", out object titles) && titles != null)
        {
            foreach (var pair in Obj(titles, "loot.titles"))
                d.Loot.Titles[pair.Key] = pair.Value as string ?? throw Bad("loot.titles." + pair.Key, "expected a string");
            d.Ref("loot.titlesSource", Text(loot, "titlesSource", "loot"));
        }
        if (d.Loot.Weighting != WeightingUniform && d.Loot.Weighting != WeightingSynergy) throw Bad("loot.weighting", "expected \"uniform\" or \"synergy\"");

        var tie = Obj(Get(root, "tie", ""), "tie");
        d.Tie = Text(tie, "rule", "tie");
        SourceOf(d, tie, "tie");
        if (d.Tie != TieLoss && d.Tie != TieRetry) throw Bad("tie.rule", "expected \"loss\" or \"retry\"");

        var gate = Obj(Get(root, "entryGate", ""), "entryGate");
        d.EntryGate = Text(gate, "rule", "entryGate");
        SourceOf(d, gate, "entryGate");

        var rewards = Obj(Get(root, "rewards", ""), "rewards");
        d.Rewards = new RetailRewards { CrownPerClass = NpcWorldJson.Boolean(rewards, "crownPerClass"), Source = SourceOf(d, rewards, "rewards") };
        if (rewards.ContainsKey("crownSource")) d.Ref("rewards.crownSource", Text(rewards, "crownSource", "rewards"));
        if (rewards.TryGetValue("cardBack", out object cb) && cb != null)
        {
            var row = Obj(cb, "rewards.cardBack");
            d.Rewards.CardBack = new RetailCardBackReward
            {
                Id = Int(row, "id", "rewards.cardBack"), Name = Text(row, "name", "rewards.cardBack", false),
                Condition = Text(row, "condition", "rewards.cardBack"), Source = SourceOf(d, row, "rewards.cardBack"),
            };
            if (row.ContainsKey("idSource")) d.Ref("rewards.cardBack.idSource", Text(row, "idSource", "rewards.cardBack"));
        }
        i = 0;
        foreach (var row in Rows(rewards, "owed", "rewards"))
        {
            string at = "rewards.owed[" + i++ + "]";
            d.Rewards.Owed.Add(new RetailOwedReward
            {
                Id = Text(row, "id", at), Kind = Text(row, "kind", at), Set = Text(row, "set", at, false),
                Count = Int(row, "count", at), Condition = Text(row, "condition", at),
            });
            SourceOf(d, row, at);
        }

        foreach (var pair in Obj(Get(root, "bossDecks", ""), "bossDecks"))
        {
            string at = "bossDecks." + pair.Key;
            var row = Obj(pair.Value, at);
            d.BossDecks[pair.Key] = new RetailBossDeck { Cards = Strings(row, "cards", at), Source = SourceOf(d, row, at) };
        }

        if (root.TryGetValue("encounterRules", out object rules) && rules != null)
            foreach (var pair in Obj(rules, "encounterRules"))
            {
                string at = "encounterRules." + pair.Key;
                var row = Obj(pair.Value, at);
                d.EncounterRules[pair.Key] = new RetailEncounterRule { Rule = Text(row, "rule", at), Note = Text(row, "note", at, false), Source = SourceOf(d, row, at) };
                if (d.EncounterRules[pair.Key].Rule != RuleRoom) throw Bad(at + ".rule", "expected \"room\"");
            }

        if (root.TryGetValue("bossDrops", out object drops) && drops != null)
            foreach (var pair in Obj(drops, "bossDrops"))
            {
                string at = "bossDrops." + pair.Key;
                var row = Obj(pair.Value, at);
                d.BossDrops[pair.Key] = new RetailBossDrop { Card = Text(row, "card", at), Source = SourceOf(d, row, at) };
            }

        if (root.ContainsKey("admissionLifts"))
        {
            i = 0;
            foreach (var row in Rows(root, "admissionLifts", ""))
            {
                string at = "admissionLifts[" + i++ + "]";
                var lift = new RetailLift { Id = Text(row, "id", at), Scope = Text(row, "scope", at), Source = SourceOf(d, row, at) };
                if (lift.Scope != LiftBoss && lift.Scope != LiftPlayer) throw Bad(at + ".scope", "expected \"boss\" or \"player\"");
                d.AdmissionLifts.Add(lift);
            }
        }

        if (root.TryGetValue("restarts", out object restarts) && restarts != null)
        {
            var row = Obj(restarts, "restarts");
            d.Restarts = new RetailRestarts { AlternateTimelinePerFight = Int(row, "alternateTimelinePerFight", "restarts"), Source = SourceOf(d, row, "restarts") };
            ExtraSources(d, row, "restarts");
        }

        if (root.TryGetValue("finalChallenge", out object fc) && fc != null)
        {
            const string at = "finalChallenge";
            var row = Obj(fc, at);
            var f = new RetailFinalChallengeData
            {
                ModeId = Int(row, "modeId", at), AdventureDataId = Int(row, "adventureDataId", at), Encounter = Text(row, "encounter", at),
                Hero = Text(row, "hero", at), Power = Text(row, "power", at), Health = Int(row, "health", at), Deck = Strings(row, "deck", at),
                OpeningPassives = Strings(row, "openingPassives", at), BossManaBonus = Int(row, "bossManaBonus", at, 0),
                Gate = Text(row, "gate", at), Source = SourceOf(d, row, at),
            };
            ExtraSources(d, row, at);
            i = 0;
            foreach (var card in Rows(row, "heroCards", at))
            {
                string cat = at + ".heroCards[" + i++ + "]";
                f.HeroCards.Add(new RetailHeroCard
                {
                    Hero = Text(card, "hero", cat), Deck = Strings(card, "deck", cat), Passives = Strings(card, "passives", cat),
                    Cannons = Int(card, "cannons", cat, 0),
                });
                ExtraSources(d, card, cat);
            }
            d.FinalChallenge = f;
        }

        if (root.TryGetValue("runRules", out object runRules) && runRules != null)
        {
            var row = Obj(runRules, "runRules");
            d.RunRules = new RetailRunRules
            {
                Coin = Text(row, "coin", "runRules", false) ?? CoinNone,
                UnbuildableRun = Text(row, "unbuildableRun", "runRules", false) ?? UnbuildableTrash,
                Source = SourceOf(d, row, "runRules"),
            };
            ExtraSources(d, row, "runRules");
            // The shared rules hold for every retail adventure (one implementation): the keys can only state them.
            if (d.RunRules.Coin != CoinNone) throw Bad("runRules.coin", "expected \"none\" (owner 2026-12-05 I1, every retail run)");
            if (d.RunRules.UnbuildableRun != UnbuildableTrash)
                throw Bad("runRules.unbuildableRun", "expected \"trash\" (owner 2026-12-05 M5, every retail run)");
        }

        i = 0;
        foreach (var row in Rows(root, "provisional", ""))
        {
            string at = "provisional[" + i++ + "]";
            d.Provisional.Add(new RetailProvisional { Path = Text(row, "path", at), Question = Text(row, "question", at) });
        }

        foreach (var pair in Obj(Get(root, "sources", ""), "sources"))
            d.Sources[pair.Key] = pair.Value as string ?? throw Bad("sources." + pair.Key, "expected a string");

        d.Buckets = ParseBuckets(bucketsJson, d.Loot.BucketSource, d.Loot.Titles);
        return d;
    }

    /// <summary>
    /// The buckets of one adventure block of buckets.json ("buckets.json#&lt;adventure&gt;"): title = the label card id, or, when
    /// the row has none, <paramref name="titles"/>["&lt;CLASS&gt;:&lt;label&gt;"] or [label] (a bucket with neither throws naming
    /// its label); class = the engine class name (upper case); members = the resolved card ids.
    /// </summary>
    internal static List<RetailBucket> ParseBuckets(string bucketsJson, string bucketSource, IReadOnlyDictionary<string, string> titles = null)
    {
        int hash = bucketSource == null ? -1 : bucketSource.IndexOf('#');
        if (hash < 0 || bucketSource.Substring(0, hash) != "buckets.json") throw Bad("loot.bucketSource", "expected \"buckets.json#<adventure>\"");
        string adventure = bucketSource.Substring(hash + 1);
        var root = Obj(NpcWorldJson.Parse(bucketsJson), "buckets.json");
        var block = Rows(root, "adventures", "buckets.json").FirstOrDefault(a => a.TryGetValue("adventure", out object n) && (n as string) == adventure)
            ?? throw Bad("loot.bucketSource", "buckets.json has no adventure \"" + adventure + "\"");
        var result = new List<RetailBucket>();
        int i = 0;
        foreach (var row in Rows(block, "buckets", "buckets.json#" + adventure))
        {
            string at = "buckets.json#" + adventure + ".buckets[" + i++ + "]";
            var b = new RetailBucket
            {
                Title = Text(row, "labelCardId", at, false), Class = Text(row, "class", at).ToUpperInvariant(), Label = Text(row, "label", at, false),
            };
            if (b.Title == null && titles != null && b.Label != null && !titles.TryGetValue(b.Class + ":" + b.Label, out b.Title))
                titles.TryGetValue(b.Label, out b.Title);
            if (b.Title == null) throw Bad(at + ".labelCardId", "missing, and loot.titles has no title for " + b.Class + ":" + (b.Label ?? "(no label)"));
            int k = 0;
            foreach (var m in Rows(row, "members", at))
            {
                string id = Text(m, "cardId", at + ".members[" + k++ + "]", false);
                if (id == null) throw Bad(at + ".members[" + (k - 1) + "]", "unresolved member " + Text(m, "name", at, false));
                b.Members.Add(id);
            }
            result.Add(b);
        }
        return result;
    }

    private void Ref(string path, string key) => SourceRefs.Add(new KeyValuePair<string, string>(path, key));

    // The row's "<value>Source" keys (beside its "source"), each recorded as a reference.
    private static void ExtraSources(RetailAdventureData d, IDictionary<string, object> row, string at)
    {
        foreach (var key in row.Keys.Where(k => k.EndsWith("Source", StringComparison.Ordinal)).ToList()) d.Ref(at + "." + key, Text(row, key, at));
    }

    private static string SourceOf(RetailAdventureData d, IDictionary<string, object> row, string at)
    {
        string key = Text(row, "source", at);
        d.Ref(at, key);
        return key;
    }

    // ---- JSON helpers that name the key at fault ("retail adventure data: <path>: <problem>")
    private static InvalidDataException Bad(string path, string problem) => new InvalidDataException("retail adventure data: " + path + ": " + problem);
    private static string Join(string at, string key) => at.Length == 0 ? key : at + "." + key;

    private static object Get(IDictionary<string, object> row, string key, string at)
    {
        if (!row.TryGetValue(key, out object v) || v == null) throw Bad(Join(at, key), "missing");
        return v;
    }

    private static IDictionary<string, object> Obj(object v, string at) => v as IDictionary<string, object> ?? throw Bad(at, "expected an object");
    private static IList Arr(object v, string at) => v as IList ?? throw Bad(at, "expected an array");
    private static IList List(IDictionary<string, object> row, string key, string at) => Arr(Get(row, key, at), Join(at, key));

    private static IEnumerable<IDictionary<string, object>> Rows(IDictionary<string, object> row, string key, string at)
    {
        if (!row.TryGetValue(key, out object v) || v == null) throw Bad(Join(at, key), "missing");
        int i = 0;
        foreach (object item in Arr(v, Join(at, key))) yield return Obj(item, Join(at, key) + "[" + i++ + "]");
    }

    private static string Text(IDictionary<string, object> row, string key, string at, bool required = true)
    {
        if (!row.TryGetValue(key, out object v) || v == null)
        {
            if (required) throw Bad(Join(at, key), "missing");
            return null;
        }
        return v as string ?? throw Bad(Join(at, key), "expected a string");
    }

    private static int ToInt(object v, string at)
    {
        if (v is long n && n >= int.MinValue && n <= int.MaxValue) return (int)n;
        throw Bad(at, "expected an integer");
    }

    private static int Int(IDictionary<string, object> row, string key, string at, int? fallback = null)
    {
        if (!row.TryGetValue(key, out object v) || v == null)
        {
            if (fallback.HasValue) return fallback.Value;
            throw Bad(Join(at, key), "missing");
        }
        return ToInt(v, Join(at, key));
    }

    private static List<string> Strings(IDictionary<string, object> row, string key, string at)
    {
        var result = new List<string>();
        int i = 0;
        foreach (object item in List(row, key, at))
            result.Add(item as string ?? throw Bad(Join(at, key) + "[" + i + "]", "expected a string"));
        return result;
    }

}
