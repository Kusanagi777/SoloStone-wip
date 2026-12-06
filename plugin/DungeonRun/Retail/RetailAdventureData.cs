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
    /// <summary>
    /// The client's id of <see cref="Power"/> ("clientPower", optional; null: the same id): where the client's loadout names a
    /// power the engine has no card for (the Heist's HERO_02bp ... HERO_09bp), the data maps it to the engine's power, as
    /// loot-v1.json's basic powers, and keeps the client's id for the driver.
    /// </summary>
    internal string ClientPower;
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
    /// <summary>
    /// The class's deck choices ("decks", optional; empty: the class plays <see cref="Starter"/>): a chapter adventure's four
    /// client decks, each opened by the class's boss wins.
    /// </summary>
    internal List<RetailClassDeck> Decks = new List<RetailClassDeck>();
    /// <summary>The class's Hero Power choices ("powers", optional; empty: <see cref="Power"/> only), each opened by a counter.</summary>
    internal List<RetailClassPower> Powers = new List<RetailClassPower>();
    internal string Source;
}

/// <summary>
/// One deck a class may start a chapter run with ("classes[].decks[]"): the client's DECK row, its sort order on the playmat,
/// the boss wins of the class that open it (on the client's unlock subkey <see cref="Subkey"/>, 0 when free), its cards, or
/// the shared generator that deals it (a Random deck: <see cref="Cards"/> is empty).
/// </summary>
internal sealed class RetailClassDeck
{
    internal int DeckId, Sort, BossWins, Subkey;
    internal string Name, Generator, Source;
    internal List<string> Cards = new List<string>();
}

/// <summary>
/// One Hero Power a class may start a chapter run with ("classes[].powers[]"): the power, the stat counter that opens it, the
/// client's subkey of that counter (0: always open) and the value it must reach.
/// </summary>
internal sealed class RetailClassPower
{
    /// <summary>The client's id of <see cref="Power"/> ("clientPower", optional; null: the same id; RetailClass.ClientPower).</summary>
    internal string ClientPower;
    internal string Power, Counter, Source;
    internal int Subkey, Value;
}

/// <summary>A mode's save-data key names ("saveKeys": { "server", "client" }).</summary>
internal sealed class RetailSaveKeys
{
    internal string Server, Client, Source;
}

/// <summary>
/// The adventure's Heroic mode ("heroic", optional): its client mode, row, boss card back and save keys, the Heroic boss powers
/// (encounter id -&gt; power), its card-back reward and the gate that opens it per chapter.
/// </summary>
internal sealed class RetailHeroic
{
    internal int ModeId, AdventureDataId, BossCardBack;
    internal RetailSaveKeys SaveKeys;
    internal Dictionary<string, string> BossPowers = new Dictionary<string, string>(StringComparer.Ordinal);
    internal RetailCardBackReward CardBack;
    internal string Gate, Source;
}

/// <summary>
/// One chapter of a chapter adventure ("chapters[]"): its client wing, twist (a global rule), Normal and Heroic scenarios, its
/// number of rounds and per round the encounters its boss is drawn from.
/// </summary>
internal sealed class RetailChapter
{
    internal int Chapter, Wing, Scenario, HeroicScenario, Rounds;
    internal string Name, Twist, Source;
    internal Dictionary<int, List<string>> Levels = new Dictionary<int, List<string>>();
}

/// <summary>
/// One boss's retail deck per level and mode ("levelDecks": encounter id -&gt; object): <see cref="Kind"/> "list" (a quantity
/// list cut to the level's size) or "pool" (<see cref="PoolSizes"/>[round] cards drawn from the possible cards, each up to its
/// count), the Normal and Heroic lists, and per-round sizes that override the rule.
/// </summary>
internal sealed class RetailLevelDeck
{
    internal string Kind, Source;
    internal List<RetailDeckCard> Normal = new List<RetailDeckCard>(), Heroic = new List<RetailDeckCard>();
    internal Dictionary<int, int> PoolSizes = new Dictionary<int, int>();
    internal Dictionary<int, int> SizeOverrides = new Dictionary<int, int>();
}

/// <summary>Anomaly mode ("anomaly", optional): the pool rolled from, the client's default card, when it is rolled and in which modes.</summary>
internal sealed class RetailAnomaly
{
    internal List<string> Pool = new List<string>();
    internal string Default, Roll, Source;
    internal List<int> Modes = new List<int>();
}

/// <summary>A tavern host: hero, Health, the chance it hosts a visit (numerator, denominator; 0/0 for the usual host), its tribe and tavern names.</summary>
internal sealed class RetailTavernHost
{
    internal string Hero, Tribe;
    internal int Health, ChanceNumerator, ChanceDenominator;
    internal List<string> Names = new List<string>();
}

/// <summary>A tavern card: its id, cost in Gold and what it needs at the visit's start to be dealt (null: nothing).</summary>
internal sealed class RetailTavernCard
{
    internal string Id, Needs;
    internal int Cost;
}

/// <summary>
/// The tavern visits between rounds ("tavern", optional): after which rounds, the Gold, hand size, the two boards, the hosts,
/// the cards and the client scenarios.
/// </summary>
internal sealed class RetailTavern
{
    internal List<int> AfterRounds = new List<int>();
    internal int Gold, Hand, PlayerBoard, HostBoard, Scenario, HeroicScenario;
    internal RetailTavernHost Bob, Bartendotron;
    internal List<RetailTavernCard> Cards = new List<RetailTavernCard>();
    internal string Flag, Source;
}

/// <summary>One summon of a quest's schedule: on the boss's turn <see cref="Turn"/>, <see cref="Count"/> of a card or a pool, on a side.</summary>
internal sealed class RetailQuestStep
{
    internal int Turn, Count;
    internal string Card, Pool, Side;
}

/// <summary>One of Commander Bolan's quests: its enchantment, kind, summon schedule and how it completes.</summary>
internal sealed class RetailQuest
{
    internal string Enchantment, Kind, Escort;
    internal List<RetailQuestStep> Schedule = new List<RetailQuestStep>();
    internal List<string> KillAll = new List<string>();
    internal int SurviveUntilPlayerTurn;
}

/// <summary>Commander Bolan's fight ("bolan", optional): the encounter, Immune, the quests, the reward treasures and how many are offered.</summary>
internal sealed class RetailBolan
{
    internal string Encounter, Flag, Source;
    internal bool Immune;
    internal List<RetailQuest> Quests = new List<RetailQuest>();
    internal List<string> Rewards = new List<string>();
    internal int RewardOptions;
}

/// <summary>A stat counter that opens a Hero Power ("counters": name -&gt; object): which events it counts.</summary>
internal sealed class RetailCounter
{
    internal string Name, Reading, Source;
}

/// <summary>One round: the encounter pool it draws from, optional draw weights, the boss's start-mana bonus and Health.</summary>
internal sealed class RetailRound
{
    internal int Round;
    /// <summary>
    /// The tier of the boss's shrine this round ("shrineTier", optional: "low", "med" or "high"; null in an adventure without
    /// shrines). A shrine adventure's boss plays its class's shrine of this tier (<see cref="RetailAdventureData.ShrineAt"/>).
    /// </summary>
    internal string ShrineTier;
    /// <summary>
    /// How this round's champion deck is built ("deckRule", optional: <see cref="RetailAdventureData.DeckLowDraw"/>,
    /// <see cref="RetailAdventureData.DeckMedDraw"/>, <see cref="RetailAdventureData.DeckMedNoRound5"/>,
    /// <see cref="RetailAdventureData.DeckMed"/> or <see cref="RetailAdventureData.DeckHigh"/>; null: the encounter's own deck).
    /// </summary>
    internal string DeckRule;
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
    /// <summary>
    /// Whether buckets.json rows with no members are left out ("skipEmptyBuckets", optional, false by default: such a row is
    /// loaded and the validator reports it). Rumble Run: the client's Shaman labels Jade Lotus and Mechanized have no wiki bucket.
    /// </summary>
    internal bool SkipEmptyBuckets;
    internal string Source;
}

/// <summary>
/// One shrine a shrine adventure offers ("shrines", optional): the TRLA_ shrine card, its class and tier, the client's DECK row
/// of its starter and that row's 10 cards (the run's starter deck; the shrine itself starts on the board).
/// </summary>
internal sealed class RetailShrine
{
    internal string Id, Class, Tier, Name, Source;
    internal int StarterDeckId;
    internal List<string> Starter = new List<string>();
}

/// <summary>A card and its number of copies in a champion deck list.</summary>
internal sealed class RetailDeckCard
{
    internal string Id;
    internal int Count = 1;
    /// <summary>The list states the count ({ "id", "count" }); a bare id is one copy the list does not state (a Heist pool's cap rule).</summary>
    internal bool Listed;
}

/// <summary>
/// One champion's retail deck lists ("championDecks": encounter id -&gt; object): the low pool rounds 1-2 draw from
/// (<see cref="LowSizes"/>: round -&gt; deck size), the med list (round 5; round 4 without <see cref="Round5Only"/>; round 3
/// draws <see cref="Round3Size"/> copies of it without <see cref="Round5Only"/> and <see cref="Round3Excluded"/>, one copy of
/// each card when <see cref="Round3Singles"/>) and the high list (rounds 6-8).
/// </summary>
internal sealed class RetailChampionDeck
{
    internal List<string> LowPool = new List<string>();
    internal Dictionary<int, int> LowSizes = new Dictionary<int, int>();
    internal List<RetailDeckCard> Med = new List<RetailDeckCard>();
    internal List<string> Round5Only = new List<string>();
    internal List<string> Round3Excluded = new List<string>();
    internal int Round3Size;
    internal bool Round3Singles;
    internal List<RetailDeckCard> High = new List<RetailDeckCard>();
    internal string Source;
}

/// <summary>
/// The shrine offer before a run ("shrineOffer", optional): <see cref="Options"/> shrines, of distinct classes when
/// <see cref="DistinctClasses"/>; after a lost run the offer is <see cref="AfterLoss"/> in that order ("played", "random",
/// "lost-to"; empty: a random offer after every run).
/// </summary>
internal sealed class RetailShrineOffer
{
    internal int Options;
    internal bool DistinctClasses;
    internal List<string> AfterLoss = new List<string>();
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
    /// <summary>The card of a golden-card reward ("card", optional).</summary>
    internal string Card;
    internal int Count;
    /// <summary>The chapter, round and mode the condition is met in ("chapter", "round", "mode", optional; 0 = any).</summary>
    internal int Chapter, Round, Mode;
}

internal sealed class RetailRewards
{
    internal bool CrownPerClass;
    /// <summary>A crown per hero per chapter ("crownPerChapter", optional).</summary>
    internal bool CrownPerChapter;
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
    /// <summary>A tie retry's deal ("tie.deal", optional): the round's match seed again ("same", the default) or a fresh one.</summary>
    internal const string TieDealSame = "same", TieDealReshuffle = "reshuffle";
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
    /// <summary>A shrine's tier, and a round's boss shrine tier (a shrine adventure: rounds 1-2 low, 3-5 med, 6-8 high).</summary>
    internal const string TierLow = "low", TierMed = "med", TierHigh = "high";
    internal static readonly string[] Tiers = { TierLow, TierMed, TierHigh };
    /// <summary>A round's champion deck rule (<see cref="RetailRound.DeckRule"/>).</summary>
    internal const string DeckLowDraw = "low-draw", DeckMedDraw = "med-draw", DeckMedNoRound5 = "med-no-round5", DeckMed = "med", DeckHigh = "high";
    internal static readonly string[] DeckRules = { DeckLowDraw, DeckMedDraw, DeckMedNoRound5, DeckMed, DeckHigh };
    /// <summary>The entries of <see cref="RetailShrineOffer.AfterLoss"/>.</summary>
    internal const string OfferPlayed = "played", OfferRandom = "random", OfferLostTo = "lost-to";
    /// <summary>The Heroic gate: Heroic chapter N opens once chapter N is won in Normal.</summary>
    internal const string GateChapterNormalWon = "chapter-normal-won";
    /// <summary>A level deck's kind (<see cref="RetailLevelDeck.Kind"/>).</summary>
    internal const string DeckList = "list", DeckPool = "pool";
    /// <summary>What a tavern card needs at the visit's start to be dealt (<see cref="RetailTavernCard.Needs"/>).</summary>
    internal const string NeedsHostMinion = "host-minion", NeedsFriendlyMinion = "friendly-minion", NeedsDeckSpell = "deck-spell";
    /// <summary>An owed reward's chapter conditions (<see cref="RetailOwedReward.Condition"/>).</summary>
    internal const string BossWon = "boss-won", AllChaptersWon = "all-chapters-won", OwnedAllChapters = "owned-all-chapters";
    /// <summary>A quest step's side and its random pool.</summary>
    internal const string SideBoss = "boss", SidePlayer = "player", PoolRandomMurloc = "random-murloc";
    /// <summary>The value of a "flag" key: a rule the owner made a SoloStone rule (no retail source).</summary>
    internal const string FlagSoloStone = "soloStone";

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
    /// <summary>A retried tie's deal: "same" (absent: the round's match seed again) or "reshuffle" (a fresh match seed).</summary>
    internal string TieDeal = TieDealSame;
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
    /// <summary>The shrines of a shrine adventure ("shrines", optional; empty: no shrines, the class rows carry the starters).</summary>
    internal List<RetailShrine> Shrines = new List<RetailShrine>();
    /// <summary>Class -&gt; the encounter that is that class's champion ("champions", optional).</summary>
    internal Dictionary<string, string> Champions = new Dictionary<string, string>(StringComparer.Ordinal);
    /// <summary>Encounter id -&gt; the champion's retail deck lists ("championDecks", optional).</summary>
    internal Dictionary<string, RetailChampionDeck> ChampionDecks = new Dictionary<string, RetailChampionDeck>(StringComparer.Ordinal);
    /// <summary>The shrine offer ("shrineOffer"), null when absent.</summary>
    internal RetailShrineOffer ShrineOffer;
    /// <summary>
    /// The provenance of the shared encounters this adventure draws ("provenance", optional; absent: <see cref="Id"/>). The
    /// Dalaran Heist's id is the client's AdventureDbId member DALARAN, its encounters' provenance DALA.
    /// </summary>
    internal string Provenance;
    /// <summary>The mode's save keys ("saveKeys", optional; absent: ADVENTURE_DATA_SERVER_&lt;Id&gt; / _CLIENT_&lt;Id&gt;).</summary>
    internal RetailSaveKeys SaveKeys;
    /// <summary>The Heroic mode ("heroic"), null when absent.</summary>
    internal RetailHeroic Heroic;
    /// <summary>The chapters of a chapter adventure ("chapters", optional; empty: the rounds carry the pools).</summary>
    internal List<RetailChapter> Chapters = new List<RetailChapter>();
    /// <summary>A list boss's deck size per round ("levelSizes", optional): round -&gt; size.</summary>
    internal Dictionary<int, int> LevelSizes = new Dictionary<int, int>();
    /// <summary>Per-level boss decks ("levelDecks", optional): encounter id -&gt; the Normal and Heroic lists.</summary>
    internal Dictionary<string, RetailLevelDeck> LevelDecks = new Dictionary<string, RetailLevelDeck>(StringComparer.Ordinal);
    /// <summary>Anomaly mode ("anomaly"), null when absent.</summary>
    internal RetailAnomaly Anomaly;
    /// <summary>The tavern visits ("tavern"), null when absent.</summary>
    internal RetailTavern Tavern;
    /// <summary>Commander Bolan's fight ("bolan"), null when absent.</summary>
    internal RetailBolan Bolan;
    /// <summary>The stat counters that open Hero Powers ("counters", optional): name -&gt; reading.</summary>
    internal Dictionary<string, RetailCounter> Counters = new Dictionary<string, RetailCounter>(StringComparer.Ordinal);
    /// <summary>Retail-only encounter rows ("extraEncounters", optional; encounters-v1.json's row format).</summary>
    internal List<DungeonRunBoss> ExtraEncounters = new List<DungeonRunBoss>();
    internal List<RetailProvisional> Provisional = new List<RetailProvisional>();
    internal Dictionary<string, string> Sources = new Dictionary<string, string>(StringComparer.Ordinal);
    /// <summary>Every source reference in the file: (JSON path, source key). The validator resolves each.</summary>
    internal List<KeyValuePair<string, string>> SourceRefs = new List<KeyValuePair<string, string>>();

    internal RetailClass FindClass(string cls) => cls == null ? null : Classes.FirstOrDefault(c => c.Class == cls);
    internal RetailRound RoundAt(int round) => Rounds.FirstOrDefault(r => r.Round == round);
    internal IEnumerable<RetailBucket> BucketsOf(string cls) => Buckets.Where(b => b.Class == cls);
    internal RetailTreasureEntry FindTreasureEntry(string id) =>
        id == null ? null : TreasurePools.Values.SelectMany(p => p).FirstOrDefault(t => t.Id == id);
    /// <summary>Whether the adventure is played with shrines (it lists any).</summary>
    internal bool HasShrines => Shrines.Count > 0;
    internal RetailShrine ShrineOf(string id) => id == null ? null : Shrines.FirstOrDefault(x => x.Id == id);
    internal IEnumerable<RetailShrine> ShrinesOf(string cls) => Shrines.Where(x => x.Class == cls);
    internal RetailShrine ShrineAt(string cls, string tier) => Shrines.FirstOrDefault(x => x.Class == cls && x.Tier == tier);
    /// <summary>The class whose champion the encounter is, or null.</summary>
    internal string ChampionClassOf(string encounter) =>
        encounter == null ? null : Champions.Where(p => p.Value == encounter).Select(p => p.Key).FirstOrDefault();
    /// <summary>The provenance of this adventure's shared encounters.</summary>
    internal string EncounterProvenance => Provenance ?? Id;
    /// <summary>Whether the adventure is played in chapters (it lists any).</summary>
    internal bool HasChapters => Chapters.Count > 0;
    internal RetailChapter ChapterAt(int n) => Chapters.FirstOrDefault(c => c.Chapter == n);
    /// <summary>Whether <paramref name="mode"/> is the Heroic mode's.</summary>
    internal bool IsHeroicMode(int mode) => Heroic != null && Heroic.ModeId == mode;
    /// <summary>The mode's server save key name: the Heroic block's for its mode, else <see cref="SaveKeys"/> or the default.</summary>
    internal string ServerKeyName(int mode) =>
        IsHeroicMode(mode) && Heroic.SaveKeys?.Server != null ? Heroic.SaveKeys.Server : SaveKeys?.Server ?? "ADVENTURE_DATA_SERVER_" + Id;
    /// <summary>The mode's client save key name (as <see cref="ServerKeyName"/>).</summary>
    internal string ClientKeyName(int mode) =>
        IsHeroicMode(mode) && Heroic.SaveKeys?.Client != null ? Heroic.SaveKeys.Client : SaveKeys?.Client ?? "ADVENTURE_DATA_CLIENT_" + Id;
    /// <summary>An encounter of this adventure: a retail-only row first, else the shared row; null when neither has it.</summary>
    internal DungeonRunBoss Encounter(string id, DungeonRunData shared) =>
        id == null ? null : ExtraEncounters.FirstOrDefault(b => b.Id == id) ?? shared?.Bosses.FirstOrDefault(b => b.Id == id && b.IsEncounter);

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
                Power = Text(row, "power", at), UpgradedPower = Text(row, "upgradedPower", at, false), ClientPower = Text(row, "clientPower", at, false),
                Name = Text(row, "name", at, false), GuestHero = Int(row, "guestHero", at, 0),
                Starter = Strings(row, "starter", at), StartCannons = Int(row, "startCannons", at, 0), Source = SourceOf(d, row, at),
            };
            foreach (var key in row.Keys.Where(k => k.EndsWith("Source", StringComparison.Ordinal))) d.Ref(at + "." + key, Text(row, key, at));
            if (row.ContainsKey("decks"))
            {
                int k = 0;
                foreach (var deck in Rows(row, "decks", at))
                {
                    string dat = at + ".decks[" + k++ + "]";
                    c.Decks.Add(new RetailClassDeck
                    {
                        DeckId = Int(deck, "deckId", dat), Sort = Int(deck, "sort", dat), BossWins = Int(deck, "bossWins", dat, 0),
                        Subkey = Int(deck, "subkey", dat, 0), Name = Text(deck, "name", dat, false), Generator = Text(deck, "generator", dat, false),
                        Cards = Strings(deck, "cards", dat), Source = SourceOf(d, deck, dat),
                    });
                    ExtraSources(d, deck, dat);
                }
            }
            if (row.ContainsKey("powers"))
            {
                int k = 0;
                foreach (var power in Rows(row, "powers", at))
                {
                    string pat = at + ".powers[" + k++ + "]";
                    c.Powers.Add(new RetailClassPower
                    {
                        Power = Text(power, "power", pat), ClientPower = Text(power, "clientPower", pat, false),
                        Counter = Text(power, "counter", pat, false), Subkey = Int(power, "subkey", pat, 0),
                        Value = Int(power, "value", pat, 0), Source = SourceOf(d, power, pat),
                    });
                    ExtraSources(d, power, pat);
                }
            }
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
                ShrineTier = Text(row, "shrineTier", at, false), DeckRule = Text(row, "deckRule", at, false), Source = SourceOf(d, row, at),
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
            SkipEmptyBuckets = NpcWorldJson.Boolean(loot, "skipEmptyBuckets"), Source = SourceOf(d, loot, "loot"),
        };
        if (loot.ContainsKey("skipEmptyBucketsSource")) d.Ref("loot.skipEmptyBucketsSource", Text(loot, "skipEmptyBucketsSource", "loot"));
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
        d.TieDeal = Text(tie, "deal", "tie", false) ?? TieDealSame;
        if (d.TieDeal != TieDealSame && d.TieDeal != TieDealReshuffle) throw Bad("tie.deal", "expected \"same\" or \"reshuffle\"");
        if (d.TieDeal != TieDealSame && d.Tie != TieRetry) throw Bad("tie.deal", "a reshuffled deal needs the rule \"retry\"");
        if (tie.ContainsKey("deal")) d.Ref("tie.dealSource", Text(tie, "dealSource", "tie"));

        var gate = Obj(Get(root, "entryGate", ""), "entryGate");
        d.EntryGate = Text(gate, "rule", "entryGate");
        SourceOf(d, gate, "entryGate");

        var rewards = Obj(Get(root, "rewards", ""), "rewards");
        d.Rewards = new RetailRewards
        {
            CrownPerClass = NpcWorldJson.Boolean(rewards, "crownPerClass"), CrownPerChapter = NpcWorldJson.Boolean(rewards, "crownPerChapter"),
            Source = SourceOf(d, rewards, "rewards"),
        };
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
                Count = Int(row, "count", at), Condition = Text(row, "condition", at), Card = Text(row, "card", at, false),
                Chapter = Int(row, "chapter", at, 0), Round = Int(row, "round", at, 0), Mode = Int(row, "mode", at, 0),
            });
            SourceOf(d, row, at);
            if (row.Keys.Any(k => k.EndsWith("Source", StringComparison.Ordinal))) ExtraSources(d, row, at);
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

        if (root.TryGetValue("shrines", out object shrines) && shrines != null)
        {
            i = 0;
            foreach (var row in Rows(root, "shrines", ""))
            {
                string at = "shrines[" + i++ + "]";
                var x = new RetailShrine
                {
                    Id = Text(row, "id", at), Class = Text(row, "class", at), Tier = Text(row, "tier", at), Name = Text(row, "name", at, false),
                    StarterDeckId = Int(row, "starterDeckId", at), Starter = Strings(row, "starter", at), Source = SourceOf(d, row, at),
                };
                ExtraSources(d, row, at);
                if (d.ShrineOf(x.Id) != null) throw Bad(at + ".id", "shrine " + x.Id + " listed twice");
                d.Shrines.Add(x);
            }
        }

        if (root.TryGetValue("champions", out object champions) && champions != null)
        {
            var row = Obj(champions, "champions");
            SourceOf(d, row, "champions");
            foreach (var pair in row)
            {
                if (pair.Key == "source") continue;
                d.Champions[pair.Key] = pair.Value as string ?? throw Bad("champions." + pair.Key, "expected a string");
            }
        }

        if (root.TryGetValue("championDecks", out object championDecks) && championDecks != null)
            foreach (var pair in Obj(championDecks, "championDecks"))
            {
                string at = "championDecks." + pair.Key;
                var row = Obj(pair.Value, at);
                var cd = new RetailChampionDeck
                {
                    LowPool = Strings(row, "lowPool", at), Med = DeckCards(row, "med", at), High = DeckCards(row, "high", at),
                    Round5Only = row.ContainsKey("round5Only") ? Strings(row, "round5Only", at) : new List<string>(),
                    Round3Excluded = row.ContainsKey("round3Excluded") ? Strings(row, "round3Excluded", at) : new List<string>(),
                    Round3Size = Int(row, "round3Size", at, 0), Round3Singles = NpcWorldJson.Boolean(row, "round3Singles"),
                    Source = SourceOf(d, row, at),
                };
                foreach (var size in Obj(Get(row, "lowSizes", at), at + ".lowSizes"))
                {
                    if (!int.TryParse(size.Key, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int round))
                        throw Bad(at + ".lowSizes." + size.Key, "expected a round number as the key");
                    cd.LowSizes[round] = ToInt(size.Value, at + ".lowSizes." + size.Key);
                }
                ExtraSources(d, row, at);
                d.ChampionDecks[pair.Key] = cd;
            }

        if (root.TryGetValue("shrineOffer", out object shrineOffer) && shrineOffer != null)
        {
            var row = Obj(shrineOffer, "shrineOffer");
            d.ShrineOffer = new RetailShrineOffer
            {
                Options = Int(row, "options", "shrineOffer"), DistinctClasses = NpcWorldJson.Boolean(row, "distinctClasses"),
                AfterLoss = row.ContainsKey("afterLoss") ? Strings(row, "afterLoss", "shrineOffer") : new List<string>(),
                Source = SourceOf(d, row, "shrineOffer"),
            };
            ExtraSources(d, row, "shrineOffer");
        }

        ParseChapterKeys(d, root);

        i = 0;
        foreach (var row in Rows(root, "provisional", ""))
        {
            string at = "provisional[" + i++ + "]";
            d.Provisional.Add(new RetailProvisional { Path = Text(row, "path", at), Question = Text(row, "question", at) });
        }

        foreach (var pair in Obj(Get(root, "sources", ""), "sources"))
            d.Sources[pair.Key] = pair.Value as string ?? throw Bad("sources." + pair.Key, "expected a string");

        d.Buckets = ParseBuckets(bucketsJson, d.Loot.BucketSource, d.Loot.Titles, d.Loot.SkipEmptyBuckets);
        return d;
    }

    // The keys of a chapter adventure with a Heroic mode (the Dalaran Heist). Every key is optional: an adventure without them
    // parses to exactly what it did before.
    private static void ParseChapterKeys(RetailAdventureData d, IDictionary<string, object> root)
    {
        d.Provenance = Text(root, "provenance", "", false);
        if (root.TryGetValue("saveKeys", out object sk) && sk != null) d.SaveKeys = SaveKeysOf(d, Obj(sk, "saveKeys"), "saveKeys");

        if (root.TryGetValue("heroic", out object heroic) && heroic != null)
        {
            const string at = "heroic";
            var row = Obj(heroic, at);
            var h = new RetailHeroic
            {
                ModeId = Int(row, "modeId", at), AdventureDataId = Int(row, "adventureDataId", at), BossCardBack = Int(row, "bossCardBack", at),
                Gate = Text(row, "gate", at), Source = SourceOf(d, row, at),
            };
            ExtraSources(d, row, at);
            if (row.TryGetValue("saveKeys", out object hsk) && hsk != null) h.SaveKeys = SaveKeysOf(d, Obj(hsk, at + ".saveKeys"), at + ".saveKeys");
            if (row.TryGetValue("bossPowers", out object bp) && bp != null)
                foreach (var pair in Obj(bp, at + ".bossPowers"))
                {
                    if (pair.Key == "source") { d.Ref(at + ".bossPowers", pair.Value as string); continue; }
                    h.BossPowers[pair.Key] = pair.Value as string ?? throw Bad(at + ".bossPowers." + pair.Key, "expected a string");
                }
            if (row.TryGetValue("cardBack", out object cb) && cb != null)
            {
                var back = Obj(cb, at + ".cardBack");
                h.CardBack = new RetailCardBackReward
                {
                    Id = Int(back, "id", at + ".cardBack"), Name = Text(back, "name", at + ".cardBack", false),
                    Condition = Text(back, "condition", at + ".cardBack"), Source = SourceOf(d, back, at + ".cardBack"),
                };
                ExtraSources(d, back, at + ".cardBack");
            }
            if (h.Gate != GateChapterNormalWon) throw Bad(at + ".gate", "expected \"" + GateChapterNormalWon + "\"");
            d.Heroic = h;
        }

        if (root.TryGetValue("chapters", out object chapters) && chapters != null)
        {
            int i = 0;
            foreach (var row in Rows(root, "chapters", ""))
            {
                string at = "chapters[" + i++ + "]";
                var c = new RetailChapter
                {
                    Chapter = Int(row, "chapter", at), Name = Text(row, "name", at, false), Wing = Int(row, "wing", at), Twist = Text(row, "twist", at),
                    Scenario = Int(row, "scenario", at), HeroicScenario = Int(row, "heroicScenario", at, 0), Rounds = Int(row, "rounds", at),
                    Source = SourceOf(d, row, at),
                };
                ExtraSources(d, row, at);
                foreach (var pair in Obj(Get(row, "levels", at), at + ".levels"))
                {
                    int round = RoundKey(pair.Key, at + ".levels");
                    c.Levels[round] = Arr(pair.Value, at + ".levels." + pair.Key).Cast<object>()
                        .Select((v, k) => v as string ?? throw Bad(at + ".levels." + pair.Key + "[" + k + "]", "expected a string")).ToList();
                }
                if (d.ChapterAt(c.Chapter) != null) throw Bad(at + ".chapter", "chapter " + c.Chapter + " listed twice");
                d.Chapters.Add(c);
            }
        }

        if (root.TryGetValue("levelSizes", out object levelSizes) && levelSizes != null)
            foreach (var pair in Obj(levelSizes, "levelSizes"))
            {
                if (pair.Key == "source") { d.Ref("levelSizes", pair.Value as string); continue; }
                d.LevelSizes[RoundKey(pair.Key, "levelSizes")] = ToInt(pair.Value, "levelSizes." + pair.Key);
            }

        if (root.TryGetValue("levelDecks", out object levelDecks) && levelDecks != null)
            foreach (var pair in Obj(levelDecks, "levelDecks"))
            {
                string at = "levelDecks." + pair.Key;
                var row = Obj(pair.Value, at);
                var ld = new RetailLevelDeck
                {
                    Kind = Text(row, "kind", at), Normal = DeckCards(row, "normal", at), Heroic = DeckCards(row, "heroic", at), Source = SourceOf(d, row, at),
                };
                if (ld.Kind != DeckList && ld.Kind != DeckPool) throw Bad(at + ".kind", "expected \"list\" or \"pool\"");
                if (row.TryGetValue("poolSizes", out object ps) && ps != null) ld.PoolSizes = IntMap(ps, at + ".poolSizes");
                if (row.TryGetValue("sizeOverrides", out object so) && so != null) ld.SizeOverrides = IntMap(so, at + ".sizeOverrides");
                ExtraSources(d, row, at);
                d.LevelDecks[pair.Key] = ld;
            }

        if (root.TryGetValue("anomaly", out object anomaly) && anomaly != null)
        {
            const string at = "anomaly";
            var row = Obj(anomaly, at);
            d.Anomaly = new RetailAnomaly
            {
                Pool = Strings(row, "pool", at), Default = Text(row, "default", at), Roll = Text(row, "roll", at), Modes = Ints(row, "modes", at),
                Source = SourceOf(d, row, at),
            };
            ExtraSources(d, row, at);
        }

        if (root.TryGetValue("tavern", out object tavern) && tavern != null)
        {
            const string at = "tavern";
            var row = Obj(tavern, at);
            var t = new RetailTavern
            {
                AfterRounds = Ints(row, "afterRounds", at), Gold = Int(row, "gold", at), Hand = Int(row, "hand", at),
                PlayerBoard = Int(row, "playerBoard", at), HostBoard = Int(row, "hostBoard", at), Scenario = Int(row, "scenario", at),
                HeroicScenario = Int(row, "heroicScenario", at, 0), Flag = Text(row, "flag", at, false), Source = SourceOf(d, row, at),
                Bob = HostOf(Obj(Get(row, "bob", at), at + ".bob"), at + ".bob"),
                Bartendotron = row.TryGetValue("bartendotron", out object bt) && bt != null ? HostOf(Obj(bt, at + ".bartendotron"), at + ".bartendotron") : null,
            };
            ExtraSources(d, row, at);
            int k = 0;
            foreach (var card in Rows(row, "cards", at))
            {
                string cat = at + ".cards[" + k++ + "]";
                var tc = new RetailTavernCard { Id = Text(card, "id", cat), Cost = Int(card, "cost", cat), Needs = Text(card, "needs", cat, false) };
                if (tc.Needs != null && tc.Needs != NeedsHostMinion && tc.Needs != NeedsFriendlyMinion && tc.Needs != NeedsDeckSpell)
                    throw Bad(cat + ".needs", "expected \"" + NeedsHostMinion + "\", \"" + NeedsFriendlyMinion + "\" or \"" + NeedsDeckSpell + "\"");
                t.Cards.Add(tc);
            }
            d.Tavern = t;
        }

        if (root.TryGetValue("bolan", out object bolan) && bolan != null)
        {
            const string at = "bolan";
            var row = Obj(bolan, at);
            var b = new RetailBolan
            {
                Encounter = Text(row, "encounter", at), Immune = NpcWorldJson.Boolean(row, "immune"), Rewards = Strings(row, "rewards", at),
                RewardOptions = Int(row, "rewardOptions", at), Flag = Text(row, "flag", at, false), Source = SourceOf(d, row, at),
            };
            ExtraSources(d, row, at);
            int k = 0;
            foreach (var quest in Rows(row, "quests", at))
            {
                string qat = at + ".quests[" + k++ + "]";
                var q = new RetailQuest
                {
                    Enchantment = Text(quest, "enchantment", qat), Kind = Text(quest, "kind", qat), Escort = Text(quest, "escort", qat, false),
                    KillAll = quest.ContainsKey("killAll") ? Strings(quest, "killAll", qat) : new List<string>(),
                    SurviveUntilPlayerTurn = Int(quest, "surviveUntilPlayerTurn", qat, 0),
                };
                int s = 0;
                foreach (var step in Rows(quest, "schedule", qat))
                {
                    string sat = qat + ".schedule[" + s++ + "]";
                    var st = new RetailQuestStep
                    {
                        Turn = Int(step, "turn", sat), Card = Text(step, "card", sat, false), Pool = Text(step, "pool", sat, false),
                        Count = Int(step, "count", sat, 1), Side = Text(step, "side", sat, false) ?? SideBoss,
                    };
                    if ((st.Card == null) == (st.Pool == null)) throw Bad(sat, "expected exactly one of \"card\" and \"pool\"");
                    if (st.Pool != null && st.Pool != PoolRandomMurloc) throw Bad(sat + ".pool", "expected \"" + PoolRandomMurloc + "\"");
                    if (st.Side != SideBoss && st.Side != SidePlayer) throw Bad(sat + ".side", "expected \"boss\" or \"player\"");
                    q.Schedule.Add(st);
                }
                b.Quests.Add(q);
            }
            d.Bolan = b;
        }

        if (root.TryGetValue("counters", out object counters) && counters != null)
            foreach (var pair in Obj(counters, "counters"))
            {
                string at = "counters." + pair.Key;
                var row = Obj(pair.Value, at);
                d.Counters[pair.Key] = new RetailCounter { Name = pair.Key, Reading = Text(row, "reading", at), Source = SourceOf(d, row, at) };
                ExtraSources(d, row, at);
            }

        if (root.TryGetValue("extraEncounters", out object extra) && extra != null)
        {
            int i = 0;
            foreach (var row in Rows(root, "extraEncounters", ""))
            {
                string at = "extraEncounters[" + i++ + "]";
                DungeonRunBoss boss;
                try { boss = DungeonRunEncounterData.ParseExtraRow(row); }
                catch (Exception e) when (!(e is InvalidDataException)) { throw Bad(at, e.Message); }
                SourceOf(d, row, at);
                if (d.ExtraEncounters.Any(b => b.Id == boss.Id)) throw Bad(at + ".id", "encounter " + boss.Id + " listed twice");
                d.ExtraEncounters.Add(boss);
            }
        }
    }

    private static RetailSaveKeys SaveKeysOf(RetailAdventureData d, IDictionary<string, object> row, string at)
    {
        var keys = new RetailSaveKeys { Server = Text(row, "server", at), Client = Text(row, "client", at), Source = SourceOf(d, row, at) };
        ExtraSources(d, row, at);
        return keys;
    }

    private static RetailTavernHost HostOf(IDictionary<string, object> row, string at)
    {
        var host = new RetailTavernHost
        {
            Hero = Text(row, "hero", at), Health = Int(row, "health", at), Tribe = Text(row, "tribe", at, false),
            Names = row.ContainsKey("names") ? Strings(row, "names", at) : new List<string>(),
        };
        if (row.ContainsKey("chance"))
        {
            var chance = Ints(row, "chance", at);
            if (chance.Count != 2 || chance[0] < 0 || chance[1] <= 0 || chance[0] > chance[1]) throw Bad(at + ".chance", "expected [numerator, denominator]");
            host.ChanceNumerator = chance[0];
            host.ChanceDenominator = chance[1];
        }
        return host;
    }

    private static int RoundKey(string key, string at)
    {
        if (!int.TryParse(key, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int round))
            throw Bad(at + "." + key, "expected a round number as the key");
        return round;
    }

    private static Dictionary<int, int> IntMap(object v, string at)
    {
        var result = new Dictionary<int, int>();
        foreach (var pair in Obj(v, at)) result[RoundKey(pair.Key, at)] = ToInt(pair.Value, at + "." + pair.Key);
        return result;
    }

    private static List<int> Ints(IDictionary<string, object> row, string key, string at) =>
        List(row, key, at).Cast<object>().Select((v, j) => ToInt(v, Join(at, key) + "[" + j + "]")).ToList();

    /// <summary>
    /// The buckets of one adventure block of buckets.json ("buckets.json#&lt;adventure&gt;"): title = the label card id, or, when
    /// the row has none, <paramref name="titles"/>["&lt;CLASS&gt;:&lt;label&gt;"] or [label] (a bucket with neither throws naming
    /// its label); class = the engine class name (upper case); members = the resolved card ids. With
    /// <paramref name="skipEmpty"/> a row with no members is left out.
    /// </summary>
    internal static List<RetailBucket> ParseBuckets(string bucketsJson, string bucketSource, IReadOnlyDictionary<string, string> titles = null, bool skipEmpty = false)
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
            if (skipEmpty && List(row, "members", at).Count == 0) continue;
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

    // A deck list: each item an id (one copy) or { "id", "count" }.
    private static List<RetailDeckCard> DeckCards(IDictionary<string, object> row, string key, string at)
    {
        var result = new List<RetailDeckCard>();
        int i = 0;
        foreach (object item in List(row, key, at))
        {
            string iat = Join(at, key) + "[" + i++ + "]";
            if (item is string id) { result.Add(new RetailDeckCard { Id = id }); continue; }
            var card = Obj(item, iat);
            result.Add(new RetailDeckCard { Id = Text(card, "id", iat), Count = Int(card, "count", iat, 1), Listed = card.ContainsKey("count") });
        }
        return result;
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
