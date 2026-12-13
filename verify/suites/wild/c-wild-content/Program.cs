using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

// c-wild-content: the combined Wild run's own content, spec D9 (handoff/combined-wild/content-design.md): content-wild-v1.json
// applied by DungeonRunWildContent, the engine content of DungeonRunWild.cs and the admission rows of DungeonRunAdmission.WildContent.cs.
//   D  the data: 11 ghost bosses (one per class, a full 30-card meta deck, act II-III pool band2, Wild only), 8 treasures, 3
//      tavern options and 2 twists, each Wild only; the data with the file validates
//   A  admission: every ghost deck card is in the universe, scripted and admitted for the boss; each borrowed shell has its row
//      (twists scope Rule); every shell is in a Wild run's generated-card exclusion lists (never generated) and in no legacy list
//   L  Legacy stays byte-identical: whole Legacy runs walked with and without the file save the same XML (boss sequences,
//      twists, treasure offers, tavern offers and buys)
//   O  offers in Wild runs: ghosts only in act II-III fights, Wild twists rolled, Wild treasures offered (weighted by deck
//      mechanics, Grave Shovel only with Corpses), Wild tavern options offered and bought at most once a run
//   X  each treasure's exact effect, state before and after (a control match of the same seed without it)
//   T  each twist's exact effect, the same way
//   V  each tavern option's exact deck change; a Death Knight run is offered no card its runes refuse
//   G  every ghost plays two real run games through the run setup (DungeonRun.BuildPlan -> DungeonRunSetup.Configure /
//      ApplyAfterStart) against a Wild starter, the fair AI on both sides: 0 faults, 0 fallbacks, 0 swallowed
//   P  every treasure and twist plays one such game (a Wild deck that shows it), held in the plan: the same three zeros

static object FromJson(System.Text.Json.JsonElement e)
{
    switch (e.ValueKind)
    {
        case System.Text.Json.JsonValueKind.Object: { var d = new Dictionary<string, object>(); foreach (var p in e.EnumerateObject()) d[p.Name] = FromJson(p.Value); return d; }
        case System.Text.Json.JsonValueKind.Array: { var l = new List<object>(); foreach (var x in e.EnumerateArray()) l.Add(FromJson(x)); return l; }
        case System.Text.Json.JsonValueKind.String: return e.GetString();
        case System.Text.Json.JsonValueKind.Number: return e.TryGetInt64(out long v) ? (object)v : e.GetDouble();
        case System.Text.Json.JsonValueKind.True: return true;
        case System.Text.Json.JsonValueKind.False: return false;
        default: return null;
    }
}
NpcWorldJson.Parser = text => { using var doc = System.Text.Json.JsonDocument.Parse(text); return FromJson(doc.RootElement); };

int failures = 0, passes = 0;
void Check(string name, bool ok, string detail = "")
{
    if (ok) passes++; else failures++;
    Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (detail.Length > 0 ? "  (" + detail + ")" : ""));
}
void Info(string line) => Console.WriteLine("INFO " + line);
var only = Environment.GetEnvironmentVariable("C_WILD_CONTENT_ONLY") is string o && o.Length > 0 ? o.Split(',') : null;
void Guard(string name, Action body)
{
    if (only != null && !only.Contains(name)) return;
    try { body(); }
    catch (Exception e)
    {
        failures++;
        var inner = e;
        while (inner.InnerException != null) inner = inner.InnerException;
        Console.WriteLine("FAIL " + name + " threw " + inner.GetType().Name + ": " + inner.Message.Split('\n')[0] + " @ " + (inner.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim());
    }
}

string root = VerifyPaths.Data;
string R(string f) => File.ReadAllText(Path.Combine(root, f));
DungeonRunData Load(bool wildContent)
{
    var d = DungeonRunData.Parse(R("dungeon-run/run-v1.json"), R("dungeon-run/pool-v1.json"), R("npc/decks-v1.json"),
        R("dungeon-run/catalog-v1.json"), R("dungeon-run/schedule-v1.json"), R("dungeon-run/tavern-v1.json"), R("dungeon-run/encounters-v1.json"),
        R("dungeon-run/decks-wild-v1.json"), R("dungeon-run/catalog-wild-v1.json"));
    if (wildContent) DungeonRunWildContent.Apply(d, R("dungeon-run/content-wild-v1.json"));
    d.MetaRecipes = DungeonRunMetaRecipes.Parse(R("dungeon-run/meta-recipes-v1.json"));
    return d;
}
var data = Load(true);
var run = new DungeonRun(data);
var all = new DungeonRunProfile(); all.Unlocked.AddRange(data.Unlocks.Keys);
var classRows = data.Classes.Where(c => !c.IsHero && !c.IsDual).ToList();
var wildDecks = classRows.SelectMany(c => c.WildDecks.Take(c.WildDecks.Count - 1)).Select(data.FindDeck).ToList();
var ghosts = data.Bosses.Where(b => b.WildOnly).ToList();
var xml = new System.Xml.Serialization.XmlSerializer(typeof(DungeonRunSave));
string Xml(DungeonRunState s) { using var w = new StringWriter(); xml.Serialize(w, new DungeonRunSave { Active = s }); return w.ToString(); }
var budget = new Budget(1500, 500, 100, 3, 2, 50, 4);
string[] TreasureKeys = { "highlander_charter", "questing_satchel", "jade_shrine", "cthun_altar", "gemini_amulet", "grave_shovel", "illidari_blindfold", "every_card_grimoire" };
string[] TavernKeys = { "wild_pack_stall", "meta_shipment", "era_swap" };
string[] RuleKeys = { "format_chaos", "pack_rain" };
string Shell(string key) => DungeonRunContent.Get(key).ShellId;

DungeonRunState ToFight(DungeonRun r, DungeonRunState s)
{
    for (int guard = 0; guard < 200 && s.Phase != DungeonRunPhase.PreMatch; guard++)
    {
        switch (s.Phase)
        {
            case DungeonRunPhase.TreasureDraft: r.PickTreasure(s, s.OpenDraft.Offered[0]); break;
            case DungeonRunPhase.Modifier:
                r.PickModifier(s, s.ModifierOffer.Kind == DungeonRunGlobalRule.KindAnomaly || s.ModifierOffer.Offered.Contains(DungeonRunGlobalRule.None) ? DungeonRunGlobalRule.None : s.ModifierOffer.Offered[0]);
                break;
            case DungeonRunPhase.Tavern: r.LeaveTavern(s); break;
            case DungeonRunPhase.BundleDraft:
                if (s.OpenDraft.Takes == 0) { r.PickBundle(s, s.OpenDraft.Offered[0]); break; }
                string bundle = s.OpenDraft.Choosing ?? s.OpenDraft.Offered[0];
                var left = r.OfferCards(s.OpenDraft, bundle);
                foreach (string kept in s.OpenDraft.Chosen) left.Remove(kept);
                r.PickDraftCard(s, bundle, left[0]);
                break;
            default: throw new Exception("walk stopped at " + s.Phase);
        }
    }
    if (s.Phase != DungeonRunPhase.PreMatch) throw new Exception("the walk did not reach a fight");
    return s;
}
// A whole run, every fight won: first offers, "none" at a modifier node; at a tavern each offer is bought in order where it can
// be (its first choice taken). observe sees each fight and each tavern.
void Walk(DungeonRun r, DungeonRunState s, Action<DungeonRunState> atFight = null, Action<DungeonRunState> atTavern = null)
{
    for (int guard = 0; guard < 3000 && !s.Finished; guard++)
    {
        switch (s.Phase)
        {
            case DungeonRunPhase.PreMatch:
                atFight?.Invoke(s);
                r.BeginMatch(s);
                r.RecordOutcome(s, all, DungeonRunOutcome.Win);
                break;
            case DungeonRunPhase.Tavern:
                atTavern?.Invoke(s);
                foreach (string offer in s.Tavern.Offers.ToList())
                {
                    if (!DungeonRunTavernNode.Buy(r, s, offer).Ok) continue;
                    // An option can ask more than once (a multi-step pick): take the first choice each time, else cancel.
                    for (int step = 0; s.Tavern.Pending != null; step++)
                        if (step >= 4 || s.Tavern.Pending.Candidates.Count == 0 || !DungeonRunTavernNode.Choose(r, s, s.Tavern.Pending.Candidates[0]).Ok)
                            DungeonRunTavernNode.Back(s);
                }
                r.LeaveTavern(s);
                break;
            default: ToFight(r, s); break;
        }
    }
    if (!s.Finished) throw new Exception("the walk did not finish the run");
}
DungeonRunState NewWildRun(DungeonRunStarterDeck deck, long seed, DungeonRun r = null)
{
    r ??= run;
    var row = r.Data.Class(deck.Class);
    return r.NewRun(all, row.Id, deck.Id, row.Powers[0], seed, ruleset: DungeonRunRuleset.Wild);
}
// startPlayer: 1 as in every run match (DungeonRunSetup.Configure); 2 only where a check needs the boss to go first.
(Game Game, RunMatchPlan Plan, DungeonRunBoss Boss, DungeonRunBossPilot Pilot) StartMatch(DungeonRunState s, int startPlayer = 1)
{
    var plan = run.BuildPlan(s, all);
    var boss = run.CurrentBoss(s);
    var pilot = DungeonRunBossPilot.Build(boss, plan, data, runClasses: run.MatchClasses(s));
    var cfg = new GameConfig { RandomSeed = run.MatchSeed(s), Shuffle = true, SkipMulligan = false, History = false, Logging = false, FormatType = FormatType.FT_WILD };
    DungeonRunSetup.Configure(cfg, plan);
    cfg.StartPlayer = startPlayer;
    var game = new Game(cfg);
    game.StartGame();
    DungeonRunSetup.ApplyAfterStart(game, plan);
    return (game, plan, boss, pilot);
}
void KeepAll(Game game)
{
    game.Process(ChooseTask.Mulligan(game.Player1, game.Player1.Choice.Choices.ToList()));
    game.Process(ChooseTask.Mulligan(game.Player2, game.Player2.Choice.Choices.ToList()));
}
// The cards of a that b lacks (multiset, by id).
List<string> Extra(IEnumerable<string> a, IEnumerable<string> b)
{
    var rest = b.ToList();
    var extra = new List<string>();
    foreach (string id in a) { if (!rest.Remove(id)) extra.Add(id); }
    return extra;
}
List<string> Hand(Controller c) => c.HandZone.Select(p => p.Card.Id).ToList();
DungeonRunStarterDeck StarterOf(string cls) => wildDecks.First(d => d.Class == cls);

// ============================================================ D. the data
Guard("D", () =>
{
    var errors = DungeonRunValidator.Validate(data, null);
    Check("D1 the data with content-wild-v1.json validates", errors.Count == 0, string.Join(" | ", errors.Take(5)));
    var classes = ghosts.Select(g => Cards.FromId(g.HeroCard).Class.ToString()).OrderBy(x => x, StringComparer.Ordinal).ToList();
    Check("D2 eleven ghosts, one per class", ghosts.Count == 11 && classes.Distinct().Count() == 11
        && classRows.Select(c => c.Id).OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(classes), string.Join(",", classes));
    foreach (var g in ghosts)
    {
        var deck = data.BossDecks[g.Deck];
        Info($"ghost {g.Id} \"{g.Name}\" hero {g.HeroCard} power {g.Power} deck {deck.Count}");
        Check($"D3 {g.Id}: a full 30-card deck, pool band2, Wild only, a 'Ghost of' name with its era", deck.Count == 30 && g.Pools.SequenceEqual(new[] { "band2" })
            && g.WildOnly && !g.IsEncounter && g.Name.StartsWith("Ghost of ", StringComparison.Ordinal) && g.Name.EndsWith(")", StringComparison.Ordinal));
        Check($"D4 {g.Id}: the upgraded basic power of its class, a portrait no player hero has",
            DungeonRunContent.HeroPowerUpgrades.Values.Contains(g.Power) && !data.Classes.Any(c => c.HeroCard == g.HeroCard), g.Power + " " + g.HeroCard);
    }
    Check("D5 the eight treasures are Wild only, one active", TreasureKeys.All(k => data.FindTreasure(k)?.WildOnly == true)
        && data.Treasures.Count(t => t.WildOnly) == 8 && data.Treasures.Count(t => t.WildOnly && t.Active) == 1);
    Check("D6 the three tavern options are Wild only, on their shells", TavernKeys.All(k => data.Tavern.Option(Shell(k))?.WildOnly == true)
        && data.Tavern.Options.Count(x => x.WildOnly) == 3);
    Check("D7 the two twists are Wild only, scripted, in every act pool of acts-v4h and acts-v4t", RuleKeys.All(k => data.Schedules.Rule(Shell(k))?.WildOnly == true
        && DungeonRunGlobalRules.IsScripted(Shell(k))) && new[] { "acts-v4h", "acts-v4t" }.All(id => data.Schedules.Find(id).Acts.Where(a => !a.IsFinale)
            .All(a => a.WildTwistPool.Count == 2)));
    Check("D8 the encounters' scripted rule list is unchanged by the content rules", !DungeonRunGlobalRules.Scripted.Contains(Shell("format_chaos")));
    // The validator keeps every ghost deck card and every Wild starter card inside the Wild run universe, so neither may hold a card
    // of the exclusion list (wild-exclusions-v1.json): one excluded card put into a fresh copy of each is refused.
    var excluded = SabberStoneCore.Model.RandomPools.CombinedUniverse.ExcludedCards.Keys.OrderBy(x => x, StringComparer.Ordinal).ToList();
    var onList = ghosts.SelectMany(g => data.BossDecks[g.Deck]).Concat(wildDecks.SelectMany(d => d.Cards)).Where(excluded.Contains).Distinct().ToList();
    var tampered = Load(true);
    var ghost0 = tampered.Bosses.First(b => b.WildOnly);
    var starter0 = tampered.FindDeck(wildDecks[0].Id);
    tampered.BossDecks[ghost0.Deck][0] = excluded[0];
    starter0.Cards[0] = excluded[0];
    var guard = DungeonRunValidator.Validate(tampered, null).Where(e => e.Contains("not in the combined universe: excluded")).ToList();
    Check("D10 no ghost deck card and no Wild starter card is on the exclusion list, and the validator refuses one there",
        onList.Count == 0 && excluded.Count > 0 && guard.Any(e => e.Contains("boss " + ghost0.Id)) && guard.Any(e => e.Contains(starter0.Id)),
        "on the list: " + string.Join(",", onList) + "; refusals: " + string.Join(" | ", guard.Take(3)));
    var legacy = Load(false);
    Check("D9 without the file nothing is Wild only", !legacy.Bosses.Any(b => b.WildOnly) && !legacy.Treasures.Any(t => t.WildOnly)
        && !legacy.Tavern.Options.Any(x => x.WildOnly) && !legacy.Schedules.Rules.Any(x => x.WildOnly));
});

// ============================================================ A. admission
Guard("A", () =>
{
    var universe = run.UniverseFor(DungeonRunRuleset.Wild);
    foreach (var g in ghosts)
    {
        var bad = data.BossDecks[g.Deck].Distinct().Where(id =>
        {
            var card = Cards.FromId(id);
            return !DungeonRunAdmission.Classify(card, id, AdmitScope.Boss, null, true).Admitted || !universe.Allows(card)
                || !SabberStoneCore.CardSets.Client.WaveGate.Implemented(card);
        }).ToList();
        Check($"A1 {g.Id}: every deck card is in the universe, scripted and admitted for the boss", bad.Count == 0, string.Join(",", bad));
    }
    Check("A2 the twists' shells admit scope Rule", RuleKeys.All(k => DungeonRunAdmission.RuleFor(Shell(k))?.Family == "wild-global-rule"
        && DungeonRunAdmission.Classify(Cards.FromId(Shell(k)), Shell(k), AdmitScope.Rule, null, true).Admitted));
    var playerShells = new[] { "fx_wild_gemini", "fx_wild_blindfold", "fx_wild_format_chaos", "every_card_grimoire" }.Concat(TavernKeys).Select(Shell).ToList();
    Check("A3 each treasure, effect and tavern shell has its player row", playerShells.All(id => DungeonRunAdmission.RuleFor(id)?.Family == "wild-run-content"
        && DungeonRunAdmission.Classify(Cards.FromId(id), id, AdmitScope.Player, null, true).Admitted), string.Join(",", playerShells));
    // Every shell is in a Wild-ruleset run's generated-card exclusion lists (a rule shell in both sides' list, a player shell in the
    // boss side's), as every listed id is, and none is collectible, so no generation pool held it. The legacy and catalog lists leave
    // the content rows out, so they stay what they were before them (c-admission's note and c-gen-9 U7 pin their sizes).
    var shells = playerShells.Concat(RuleKeys.Select(Shell)).ToList();
    bool listedInWild = new[] { false, true }.All(cat =>
        RuleKeys.Select(Shell).All(id => DungeonRunAdmission.GeneratedRejects(cat, true).Contains(id))
        && playerShells.All(id => DungeonRunAdmission.GeneratedRejectsBoss(cat, true).Contains(id)));
    bool absentElsewhere = new[] { false, true }.All(cat =>
        !shells.Any(id => DungeonRunAdmission.GeneratedRejects(cat, false).Contains(id) || DungeonRunAdmission.GeneratedRejectsBoss(cat, false).Contains(id)));
    Check("A4 every Wild shell is in a Wild run's generated-card exclusion lists, in no legacy or catalog run's list, and is not collectible",
        listedInWild && absentElsewhere && shells.All(id => !Cards.FromId(id).Collectible));
    Check("A5 the treasures are admitted for the run player", TreasureKeys.All(k => DungeonRunAdmission.Classify(null, k, AdmitScope.Player, null, true).Admitted));
});

// ============================================================ L. Legacy is byte-identical
Guard("L", () =>
{
    var plain = new DungeonRun(Load(false));
    int runs = 0, same = 0;
    foreach (var row in classRows)
        for (int k = 0; k < 2; k++)
        {
            long seed = 9900 + 10 * classRows.IndexOf(row) + k;
            var a = plain.NewRun(all, row.Id, row.Decks[0], row.Powers[0], seed);
            var b = run.NewRun(all, row.Id, row.Decks[0], row.Powers[0], seed);
            bool start = Xml(a) == Xml(b);
            Walk(plain, a); Walk(run, b);
            runs++;
            bool ok = start && Xml(a) == Xml(b);
            if (ok) same++;
            Check($"L1 {row.Id} seed {seed}: a whole Legacy run saves the same with and without the Wild content", ok);
        }
    Check("L2 22 Legacy runs identical", runs == 22 && same == 22, same + "/" + runs);
    // A Legacy run with the file meets no Wild row anywhere.
    var s = run.NewRun(all, "MAGE", data.Class("MAGE").Decks[0], data.Class("MAGE").Powers[0], 9950);
    bool wildSeen = false;
    Walk(run, s, f => wildSeen |= run.CurrentBoss(f).WildOnly, t => wildSeen |= t.Tavern.Offers.Any(id => data.Tavern.Option(id).WildOnly));
    Check("L3 a Legacy run with the file meets no Wild boss, twist, treasure or tavern option", !wildSeen && !s.ActiveRules.Any(r => data.Schedules.Rule(r.Id)?.WildOnly == true)
        && !s.Drafts.Where(d => d.Kind == "treasure").SelectMany(d => d.Offered).Any(id => data.FindTreasure(id)?.WildOnly == true) && s.WildTavernBuys.Count == 0
        && !Xml(s).Contains("WildTavernBuys"));
});

// ============================================================ O. offers in Wild runs
Guard("O", () =>
{
    var ghostActs = new Dictionary<string, int>(StringComparer.Ordinal);
    int ghostFights = 0, wrongAct = 0, wildTwists = 0, wildTreasureOffers = 0, runsWithBuys = 0, repeatBuys = 0;
    var tavernOffered = new HashSet<string>(StringComparer.Ordinal);
    var twistsSeen = new HashSet<string>(StringComparer.Ordinal);
    var treasuresSeen = new HashSet<string>(StringComparer.Ordinal);
    for (int i = 0; i < wildDecks.Count; i++)
        for (int k = 0; k < 2; k++)
        {
            var s = NewWildRun(wildDecks[i], 9600 + 10 * i + k);
            foreach (var r in s.ActiveRules.Where(r => data.Schedules.Rule(r.Id)?.WildOnly == true)) { wildTwists++; twistsSeen.Add(r.Id); }
            Walk(run, s, f =>
            {
                var boss = run.CurrentBoss(f);
                if (!boss.WildOnly) return;
                ghostFights++;
                int act = run.CurrentNode(f).Act;
                ghostActs[boss.Id] = act;
                if (act < 2 || act > 3) wrongAct++;
            }, t => { foreach (string id in t.Tavern.Offers.Where(id => data.Tavern.Option(id).WildOnly)) tavernOffered.Add(id); });
            foreach (string id in s.Drafts.Where(d => d.Kind == "treasure").SelectMany(d => d.Offered).Where(id => data.FindTreasure(id)?.WildOnly == true))
            { wildTreasureOffers++; treasuresSeen.Add(id); }
            if (s.WildTavernBuys.Count > 0) runsWithBuys++;
            if (s.WildTavernBuys.Count != s.WildTavernBuys.Distinct().Count()) repeatBuys++;
        }
    Info($"wild runs {wildDecks.Count * 2}: ghost fights {ghostFights} ({ghostActs.Count} ghosts), wild twists {wildTwists} ({string.Join(",", twistsSeen.OrderBy(x => x, StringComparer.Ordinal))}), "
        + $"wild treasure offers {wildTreasureOffers} ({treasuresSeen.Count} treasures), tavern options offered {string.Join(",", tavernOffered.OrderBy(x => x, StringComparer.Ordinal))}, runs with wild buys {runsWithBuys}");
    Check("O1 ghosts are drawn by Wild runs, only in act II and III fights", ghostFights > 0 && wrongAct == 0, $"{ghostFights} fights, {wrongAct} outside acts II-III");
    Check("O2 both Wild twists are rolled by Wild runs", twistsSeen.Count == 2, string.Join(",", twistsSeen));
    Check("O3 Wild treasures are offered to Wild runs", wildTreasureOffers > 0 && treasuresSeen.Count >= 4, $"{wildTreasureOffers} offers of {treasuresSeen.Count}");
    Check("O4 every Wild tavern option is offered, and bought at most once a run", tavernOffered.Count == 3 && runsWithBuys > 0 && repeatBuys == 0,
        $"{tavernOffered.Count} offered, {runsWithBuys} runs bought, {repeatBuys} repeats");
    // Affinity: the deck's Wild mechanics are treasure tags of a Wild run (and only of a Wild run).
    var jade = NewWildRun(data.FindDeck("wild_druid_jade") ?? StarterOf("DRUID"), 9690);
    var tags = run.TreasureAffinityTags(jade, data.Class("DRUID"));
    Info("druid jade mechanics " + string.Join(",", DungeonRunWildContent.DeckMechanics(DungeonRunWildContent.DeckOf(jade)).OrderBy(x => x, StringComparer.Ordinal)));
    Check("O5 a Jade deck's Wild run holds the jade tag, so Jade Shrine is weighted up", tags.Contains("jade") && data.FindTreasure("jade_shrine").Tags.Contains("jade"));
    var dk = NewWildRun(StarterOf("DEATHKNIGHT"), 9691);
    var mage = NewWildRun(StarterOf("MAGE"), 9692);
    var shovel = data.FindTreasure("grave_shovel");
    Check("O6 Grave Shovel is offerable to a Death Knight Wild run, not to a Mage run without Corpse cards, never to a Legacy run",
        DungeonRun.TreasureOfferedOn(shovel, dk) && !DungeonRun.TreasureOfferedOn(shovel, mage)
        && !DungeonRun.TreasureOfferedOn(data.FindTreasure("jade_shrine"), run.NewRun(all, "DRUID", data.Class("DRUID").Decks[0], data.Class("DRUID").Powers[0], 9693)));
});

// ============================================================ X. treasures, exact effects
Guard("X", () =>
{
    (Game Game, RunMatchPlan Plan) Match(string cls, string treasure, Action<DungeonRunState> edit = null, long seed = 9700)
    {
        var s = ToFight(run, NewWildRun(StarterOf(cls), seed));
        edit?.Invoke(s);
        if (treasure != null) s.Treasures.Add(treasure);
        var m = StartMatch(s);
        return (m.Game, m.Plan);
    }
    // Highlander Charter: duplicates removed from the run deck, then compared with the same deck without the treasure.
    void Distinct(DungeonRunState s)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        // Test setup only (no deck edit rule is under test); Deck mirrors Cards as DungeonRunDeck.Commit keeps it.
        // A duplicate becomes the next unused scripted Warrior or Neutral spell (ordinal by id), so the deck keeps its size.
        var fill = Cards.All.Where(c => c != null && c.Collectible && c.Type == CardType.SPELL && (c.Class == CardClass.WARRIOR || c.Class == CardClass.NEUTRAL)
            && SabberStoneCore.CardSets.Client.WaveGate.Implemented(c) && !s.Cards.Any(x => x.Id == c.Id)).Select(c => c.Id).OrderBy(x => x, StringComparer.Ordinal).ToList();
        int next = 0;
        foreach (var c in s.Cards) if (!seen.Add(c.Id)) { c.Id = fill[next++]; seen.Add(c.Id); }
        s.Deck = s.Cards.Select(c => c.Id).ToList();
    }
    var hc = Match("WARRIOR", "highlander_charter", Distinct).Game; var hc0 = Match("WARRIOR", null, Distinct).Game;
    var drawn = Extra(Hand(hc.Player1), Hand(hc0.Player1));
    int deckTop = hc.Player1.DeckZone.Where(p => p is Minion).Select(p => p.Card.Cost).DefaultIfEmpty(0).Max();
    Check("X1 Highlander Charter, a deck with no duplicates: the highest-cost minion drawn and 5 Armor", hc0.Player1.Hero.Armor == 0 && hc.Player1.Hero.Armor == 5
        && drawn.Count == 1 && Cards.FromId(drawn[0]).Type == CardType.MINION && Cards.FromId(drawn[0]).Cost >= deckTop, $"armor {hc.Player1.Hero.Armor} drawn {string.Join(",", drawn)} top {deckTop} dupes {string.Join(",", hc.Player1.DeckZone.Select(p => p.Card.Id).Concat(hc.Player1.HandZone.Select(p => p.Card.Id)).GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key))}");
    var hd = Match("WARRIOR", "highlander_charter").Game; var hd0 = Match("WARRIOR", null).Game;
    Check("X2 Highlander Charter with duplicates does nothing", hd.Player1.Hero.Armor == 0 && Extra(Hand(hd.Player1), Hand(hd0.Player1)).Count == 0
        && !DungeonRunContent.HighlanderHolds(hd.Player1));
    var qs = Match("MAGE", "questing_satchel").Game; var qs0 = Match("MAGE", null).Game;
    var quest = Extra(Hand(qs.Player1), Hand(qs0.Player1));
    Check("X3 Questing Satchel: one Mage Quest added to the opening hand", quest.Count == 1 && Cards.FromId(quest[0]).Tags.ContainsKey(GameTag.QUEST)
        && Cards.FromId(quest[0]).Class == CardClass.MAGE && DungeonRunContent.WildQuestCandidates(qs.Player1).Any(c => c.Id == quest[0]), string.Join(",", quest));
    Info("quest candidates MAGE " + string.Join(",", DungeonRunContent.WildQuestCandidates(qs.Player1).Select(c => c.Id)));
    var js = Match("SHAMAN", "jade_shrine").Game; var js0 = Match("SHAMAN", null).Game;
    Check("X4 Jade Shrine: the Jade counter starts at 3 (the first Jade Golem is 4/4)", js0.Player1.JadeGolem == 0 && js.Player1.JadeGolem == 3);
    var ca = Match("PRIEST", "cthun_altar").Game; var ca0 = Match("PRIEST", null).Game;
    ca.AuraUpdate();
    var proxy = ca.Player1.SeenCthun ? ca.IdEntityDic[ca.Player1.ProxyCthun] as Minion : null;
    Check("X5 C'Thun's Altar: C'Thun shuffled into the deck, the ritual at +4/+4 (the proxy 10/10)",
        ca.Player1.DeckZone.Count(p => p.Card.Id == "OG_280") == ca0.Player1.DeckZone.Count(p => p.Card.Id == "OG_280") + 1
        && ca.Player1.DeckZone.Count == ca0.Player1.DeckZone.Count + 1 && proxy != null && proxy.AttackDamage == 10 && proxy.Health == 10,
        proxy == null ? "no proxy" : proxy.AttackDamage + "/" + proxy.Health);
    var (ga, gaPlan) = Match("MAGE", "gemini_amulet"); var ga0 = Match("MAGE", null).Game;
    ga.AuraUpdate();
    Check("X6 Gemini Amulet: the Hero Power upgraded and costs (1) less", ga0.Player1.Hero.HeroPower.Card.Id == "CS2_034" && gaPlan.PlayerHeroPowerId == "AT_132_MAGE"
        && ga.Player1.Hero.HeroPower.Card.Id == "AT_132_MAGE" && ga.Player1.Hero.HeroPower.Cost == 1, ga.Player1.Hero.HeroPower.Card.Id + " cost " + ga.Player1.Hero.HeroPower.Cost);
    var gs = Match("DEATHKNIGHT", "grave_shovel").Game; var gs0 = Match("DEATHKNIGHT", null).Game;
    Check("X7 Grave Shovel: 6 Corpses at the start", CorpseRules.Available(gs0.Player1) == 0 && CorpseRules.Available(gs.Player1) == 6);
    var ib = Match("DEMONHUNTER", "illidari_blindfold").Game; var ib0 = Match("DEMONHUNTER", null).Game;
    var outcast = Cards.All.Where(c => c != null && c.Collectible && c[GameTag.OUTCAST] == 1 && c.Cost >= 2 && SabberStoneCore.CardSets.Client.WaveGate.Implemented(c))
        .OrderBy(c => c.Id, StringComparer.Ordinal).First();
    var plainCard = Cards.FromId("CS2_182");
    int Cost(Game g, Card c) { var e = Entity.FromCard(g.Player1, c); Generic.AddHandPhase(g.Player1, e); g.AuraUpdate(); return e.Cost; }
    int blind = Cost(ib, outcast), blind0 = Cost(ib0, outcast), other = Cost(ib, plainCard);
    Check("X8 Illidari Blindfold: an Outcast card costs (1) less, another card does not", blind == outcast.Cost - 1 && blind0 == outcast.Cost && other == plainCard.Cost,
        $"{outcast.Id} {blind}/{blind0} of {outcast.Cost}, {plainCard.Id} {other}");
    // Every-Card Grimoire: played from the hand, it Discovers a card of any set and shuffles itself back into the deck.
    var gr = Match("MAGE", null).Game;
    KeepAll(gr); gr.MainBegin();
    var p1 = gr.Player1;
    var book = Entity.FromCard(p1, Cards.FromId(Shell("every_card_grimoire")));
    Generic.AddHandPhase(p1, book);
    p1.BaseMana = 10; p1.UsedMana = 0;
    int hand = p1.HandZone.Count, deckBooks = p1.DeckZone.Count(p => p.Card.Id == Shell("every_card_grimoire"));
    gr.Process(PlayCardTask.Spell(p1, book));
    var choice = p1.Choice;
    bool discover = choice != null && choice.Choices.Count == 3;
    if (discover) gr.Process(ChooseTask.Pick(p1, choice.Choices[0]));
    Check("X9 Every-Card Grimoire: costs 2, Discovers one of three cards and shuffles itself back", discover && p1.UsedMana == 2 && p1.HandZone.Count == hand
        && p1.DeckZone.Count(p => p.Card.Id == Shell("every_card_grimoire")) == deckBooks + 1, $"choices {choice?.Choices.Count} mana {p1.UsedMana} hand {p1.HandZone.Count}/{hand}");
});

// ============================================================ T. twists, exact effects
Guard("T", () =>
{
    (Game Game, RunMatchPlan Plan) Match(string rule, string cls = "MAGE", long seed = 9800, int startPlayer = 1)
    {
        var s = ToFight(run, NewWildRun(StarterOf(cls), seed));
        s.ActiveRules.RemoveAll(r => r.Kind != null);
        if (rule != null) s.ActiveRules.Add(new DungeonRunRule { Id = rule, Act = run.CurrentNode(s).Act, FromNode = -1, Kind = DungeonRunGlobalRule.KindTwist });
        var m = StartMatch(s, startPlayer);
        KeepAll(m.Game);
        m.Game.MainBegin();
        return (m.Game, m.Plan);
    }
    var (fc, fcPlan) = Match(Shell("format_chaos")); var fc0 = Match(null).Game;
    var legendary = Extra(Hand(fc.Player1), Hand(fc0.Player1));
    Check("T1 Format Chaos: in the plan, and the first player's turn start adds one Legendary of its class or Neutral", fcPlan.GlobalRules.Contains(Shell("format_chaos"))
        && legendary.Count == 1 && Cards.FromId(legendary[0]).Rarity == Rarity.LEGENDARY && new[] { CardClass.MAGE, CardClass.NEUTRAL }.Contains(Cards.FromId(legendary[0]).Class)
        && DungeonRunGlobalRules.IsActive(fc.Player2, Shell("format_chaos")), string.Join(",", legendary));
    var (pr, prPlan) = Match(Shell("pack_rain")); var pr0 = Match(null).Game;
    var p1Pack = Extra(Hand(pr.Player1), Hand(pr0.Player1)); var p2Pack = Extra(Hand(pr.Player2), Hand(pr0.Player2));
    var bossClass = pr.Player2.HeroClass;
    Check("T2 Pack Rain: each player starts with 3 extra cards of their class or Neutral", prPlan.GlobalRules.Contains(Shell("pack_rain")) && p1Pack.Count == 3 && p2Pack.Count == 3
        && p1Pack.All(id => new[] { CardClass.MAGE, CardClass.NEUTRAL }.Contains(Cards.FromId(id).Class))
        && p2Pack.All(id => new[] { bossClass, CardClass.NEUTRAL }.Contains(Cards.FromId(id).Class)), string.Join(",", p1Pack) + " / " + string.Join(",", p2Pack));
    Check("T3 the pack odds are the real ones", DungeonRunContent.PackRarity(0) == Rarity.COMMON && DungeonRunContent.PackRarity(714) == Rarity.COMMON
        && DungeonRunContent.PackRarity(715) == Rarity.RARE && DungeonRunContent.PackRarity(943) == Rarity.RARE && DungeonRunContent.PackRarity(944) == Rarity.EPIC
        && DungeonRunContent.PackRarity(987) == Rarity.EPIC && DungeonRunContent.PackRarity(988) == Rarity.LEGENDARY && DungeonRunContent.PackRarity(999) == Rarity.LEGENDARY);
    // Pack Rain runs outside any task, so the engine's generator is the player whose turn it is; each side's picks pass its own
    // generation filter too (Game.GenerateFor). In a catalog run the run player may generate Secrets and the boss may not, so the
    // boss's three cards are never a Secret or a card of its own exclusion list (GeneratedRejectsBoss), whoever goes first; the
    // pools are checked directly as well, with the unscoped pool's offending cards counted to show the check has teeth.
    var bad = new List<string>();
    int matches = 0, bossCards = 0, unscopedOffenders = 0;
    var rarities = new[] { Rarity.COMMON, Rarity.RARE, Rarity.EPIC, Rarity.LEGENDARY };
    foreach (int first in new[] { 1, 2 })
        for (int k = 0; k < classRows.Count * 2; k++)
        {
            string cls = classRows[k % classRows.Count].Id;
            var (g, plan) = Match(Shell("pack_rain"), cls, 9900 + k, first);
            var g0 = Match(null, cls, 9900 + k, first).Game;
            var bossList = new HashSet<string>(plan.ExcludedGeneratedBoss ?? Array.Empty<string>(), StringComparer.Ordinal);
            bool Offends(Card c) => c.IsSecret || bossList.Contains(c.Id);
            if (!plan.PlayerGeneratedSecrets || plan.BossGeneratedSecrets || g.FirstPlayer.PlayerId != first) bad.Add($"{cls}/{first}: not a catalog run's split or wrong first player");
            var bossPack = Extra(Hand(g.Player2), Hand(g0.Player2));
            // At least Pack Rain's three: with the boss first, its hand can also differ from the control game's by a draw or the Coin
            // (INFO lines below list such matches).
            matches++; bossCards += bossPack.Count;
            if (bossPack.Count < 3) bad.Add($"{cls}/{first}: {bossPack.Count} extra boss cards");
            if (bossPack.Count > 3) Info($"Pack Rain {cls}/{first}: {bossPack.Count} extra boss cards ({string.Join(",", bossPack)})");
            bad.AddRange(bossPack.Where(id => Offends(Cards.FromId(id))).Select(id => $"{cls}/{first}: {id} in the boss's hand"));
            foreach (var rarity in rarities)
            {
                using (g.GenerateFor(g.Player2))
                    bad.AddRange(DungeonRunContent.WildClassAndNeutral(g.Player2, rarity).Where(Offends).Select(c => $"{cls}/{first}: {c.Id} in the boss's {rarity} pool"));
                unscopedOffenders += DungeonRunContent.WildClassAndNeutral(g.Player2, rarity).Count(Offends);
            }
        }
    Info($"Pack Rain filter: {matches} matches, {bossCards} boss cards, {unscopedOffenders} offending cards in the boss's pools read without its filter");
    Check("T5 Pack Rain in a catalog run: the boss's cards and pools hold no Secret and no GeneratedRejectsBoss id, either player first",
        bad.Count == 0 && matches == classRows.Count * 4, string.Join(", ", bad.Take(5)));
    var rain = data.Schedules.Rule(Shell("pack_rain"));
    Check("T4 Pack Rain never shares an act with the hand-size rules", rain.IncompatibleModifiers.Contains("mod_open_road") && rain.IncompatibleRules.Contains("ULDA_715")
        && rain.IncompatibleRules.Contains("DALA_859") && rain.IncompatibleFlags.Contains("handAdd") && rain.ExclusionEntries.All(rain.ExclusionReasons.ContainsKey));
});

// ============================================================ V. tavern options, exact deck changes
Guard("V", () =>
{
    DungeonRunState AtTavern(string cls, long seed)
    {
        var s = NewWildRun(StarterOf(cls), seed);
        for (int guard = 0; guard < 3000 && s.Phase != DungeonRunPhase.Tavern; guard++)
        {
            if (s.Finished) throw new Exception("no tavern");
            if (s.Phase == DungeonRunPhase.PreMatch) { run.BeginMatch(s); run.RecordOutcome(s, all, DungeonRunOutcome.Win); }
            else ToFight(run, s);
        }
        s.Tavern.Gold = 10;
        s.Tavern.Offers = TavernKeys.Select(Shell).ToList();
        return s;
    }
    var universe = run.UniverseFor(DungeonRunRuleset.Wild);
    var s = AtTavern("PALADIN", 9850);
    int size = s.Cards.Count;
    var buy = DungeonRunTavernNode.Buy(run, s, Shell("wild_pack_stall"));
    var pack = s.Tavern.Pending?.Candidates ?? new List<string>();
    Info("pack " + string.Join(",", pack));
    Check("V1 Wild Pack Stall: five different cards of the run's class or Neutral, in the universe, at least one Rare or better", buy.Ok && pack.Count == 5 && pack.Distinct().Count() == 5
        && pack.All(id => universe.Allows(id) && new[] { CardClass.PALADIN, CardClass.NEUTRAL }.Contains(Cards.FromId(id).Class))
        && pack.Any(id => Cards.FromId(id).Rarity != Rarity.COMMON && Cards.FromId(id).Rarity != Rarity.FREE));
    var kept = pack.LastOrDefault();
    var chose = kept == null ? buy : DungeonRunTavernNode.Choose(run, s, kept);
    Check("V2 Wild Pack Stall keeps one card, once a run", chose.Ok && s.Cards.Count == size + 1 && s.Cards.Last().Id == kept
        && s.WildTavernBuys.SequenceEqual(new[] { Shell("wild_pack_stall") }) && !DungeonRunTavernNode.Applicable(run, s, data.Tavern.Option(Shell("wild_pack_stall"))));
    var recipeCards = data.MetaRecipes.For("PALADIN").SelectMany(r => r.Cards).Select(c => c.Id).ToHashSet();
    size = s.Cards.Count;
    int gold = s.Tavern.Gold;
    var ship = DungeonRunTavernNode.Buy(run, s, Shell("meta_shipment"));
    var shipped = s.Cards.Skip(size).Select(c => c.Id).ToList();
    Check("V3 Meta Shipment adds two cards of the class's meta recipes for its cost", ship.Ok && shipped.Count == 2 && shipped.All(recipeCards.Contains) && s.Tavern.Gold == gold - 1,
        string.Join(",", shipped));
    var era = DungeonRunTavernNode.Buy(run, s, Shell("era_swap"));
    var picks = s.Tavern.Pending?.Candidates ?? new List<string>();
    int uid = picks.Count > 0 ? int.Parse(picks[0]) : 0;
    var before = DungeonRunDeck.Find(s, uid)?.Id;
    var swapped = picks.Count > 0 ? DungeonRunTavernNode.Choose(run, s, picks[0]) : era;
    var after = s.Cards.FirstOrDefault(c => c.Uid == uid)?.Id ?? s.Cards.Last().Id;
    Card b = before == null ? null : Cards.FromId(before), a = Cards.FromId(after);
    Check("V4 Era Swap turns a picked card into one of the same class and Cost from another set", era.Ok && picks.Count >= 1 && picks.Count <= 3 && swapped.Ok
        && b != null && a.Id != b.Id && a.Class == b.Class && a.Cost == b.Cost && a.Set != b.Set && universe.Allows(a), $"{before} -> {after}");
    Check("V5 each Wild option bought once is bought out for the run", s.WildTavernBuys.Count == 3 && TavernKeys.All(k => !DungeonRunTavernNode.Applicable(run, s, data.Tavern.Option(Shell(k)))));
    // A Death Knight run's deck fixes its runes: no Wild option offers a card DungeonRunDeck.Commit would refuse for them (ErrRunes).
    var dk = AtTavern("DEATHKNIGHT", 9852);
    var dkDeck = dk.Cards.Select(c => c.Id).ToList();
    bool Legal(IEnumerable<string> deck) => DungeonRunDeck.RunesLegal(run, dk, deck);
    var refusedRunes = universe.All.Where(c => c.Collectible && c.Class == CardClass.DEATHKNIGHT && DungeonRunValidator.HasRuneCost(c.Id)
        && !Legal(dkDeck.Append(c.Id))).Select(c => c.Id).Distinct().ToList();
    var packOffers = new[] { Rarity.COMMON, Rarity.RARE, Rarity.EPIC, Rarity.LEGENDARY }.SelectMany(r => DungeonRunWildContent.PackPool(run, dk, r)).ToList();
    var metaOffers = DungeonRunWildContent.MetaPool(run, dk);
    var badOffers = packOffers.Concat(metaOffers).Where(id => !Legal(dkDeck.Append(id))).Select(id => "add " + id).ToList();
    foreach (var c in dk.Cards)
        badOffers.AddRange(DungeonRunWildContent.EraTargets(run, dk, c.Uid, c.Id)
            .Where(id => !Legal(dk.Cards.Where(x => x.Uid != c.Uid).Select(x => x.Id).Append(id))).Select(id => c.Id + "->" + id));
    var dkShip = DungeonRunTavernNode.Buy(run, dk, Shell("meta_shipment"));
    var dkRunes = DungeonRunRuneFit.Needs(dkDeck);
    Info($"Death Knight runes B{dkRunes.Blood} F{dkRunes.Frost} U{dkRunes.Unholy}: {refusedRunes.Count} universe rune cards the deck refuses, {packOffers.Count(DungeonRunValidator.HasRuneCost)} rune cards in its packs, "
        + $"{metaOffers.Count(DungeonRunValidator.HasRuneCost)} in its meta pool");
    Check("V7 a Death Knight run's Wild Pack Stall, Meta Shipment and Era Swap offer no card its runes refuse, and the shipment buys",
        refusedRunes.Count > 0 && badOffers.Count == 0 && dkShip.Ok, string.Join(", ", badOffers.Take(5)) + (dkShip.Ok ? "" : " shipment: " + dkShip.Message));
    Check("V6 a Legacy run is never offered a Wild option", !DungeonRunTavernNode.Applicable(run, run.NewRun(all, "PALADIN", data.Class("PALADIN").Decks[0], data.Class("PALADIN").Powers[0], 9851),
        data.Tavern.Option(Shell("meta_shipment"))));
});

// One real run game through the run setup (DungeonRun.BuildPlan -> DungeonRunSetup.Configure / ApplyAfterStart), the fair AI
// on both sides; beforePlay sees the game after both mulligans. Returns the result ("player", "boss", "tie", "turn-cap" or a FAULT).
string PlayFair(DungeonRunState s, DungeonRunStarterDeck deck, Action<Game, RunMatchPlan> beforePlay, ref int faults, ref int fallbacks, out int turns)
{
    var (game, plan, boss, pilot) = StartMatch(s);
    var npcProfile = pilot.Profile.WithBudget(budget);
    var golden = new GoldenPilot(npcProfile, pilot.Plan, null, pilot.SecretPrior);
    var pp = RunPilot.Build("wild." + deck.Id, game.Player1.Hero.Card, plan.PlayerDeck.Select(c => c.Id).ToList(), budget);
    var playerGolden = new GoldenPilot(pp.Profile, pp.Plan, null, null);
    run.BeginMatch(s);
    var pchoice = game.Player1.Choice;
    game.Process(ChooseTask.Mulligan(game.Player1, BotDriver.Mulligan(new MulliganView(pchoice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
        false, pp.Deck.CardIds, game.Player2.Hero.Card.Class), new DeckPlanMulligan(pp.Plan)).ToList()));
    var choice = game.Player2.Choice;
    game.Process(ChooseTask.Mulligan(game.Player2, BotDriver.Mulligan(new MulliganView(choice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
        false, pilot.Deck.CardIds, game.Player1.Hero.Card.Class), new DeckPlanMulligan(pilot.Plan)).ToList()));
    game.MainBegin();
    beforePlay?.Invoke(game, plan);
    var bossSide = new FairSide(game, game.Player2.PlayerId, pilot.Deck.Style, golden, npcProfile, boss.Id);
    var playerSide = new FairSide(game, game.Player1.PlayerId, pp.Deck.Style, playerGolden, pp.Profile, "player " + deck.Id);
    string result;
    try
    {
        PlayGame.Loop(game, plan.TurnCap, bossSide.Decide, playerSide.Decide, actionLimit: 1500);
        result = game.State != State.COMPLETE ? "turn-cap" : game.Player2.PlayState == PlayState.WON ? "boss" : game.Player1.PlayState == PlayState.WON ? "player" : "tie";
    }
    catch (Exception ex) { faults++; result = "FAULT " + ex.GetType().Name + ": " + ex.Message.Split('\n')[0]; }
    fallbacks += bossSide.Fallbacks + playerSide.Fallbacks;
    turns = game.Turn;
    return result;
}

// ============================================================ G. every ghost plays two real run games
Guard("G", () =>
{
    int swallowedBefore = SearchTelemetry.SwallowedLeafErrors;
    int games = 0, gameFaults = 0, gameFallbacks = 0;
    var results = new Dictionary<string, int>(StringComparer.Ordinal);
    for (int i = 0; i < ghosts.Count; i++)
    {
        var ghost = ghosts[i];
        for (int g = 0; g < 2; g++)
        {
            long seed = 9500 + 10 * i + g;
            var deck = wildDecks[(3 * i + 4 + g) % wildDecks.Count];
            var s = ToFight(run, NewWildRun(deck, seed));
            s.BossSequence[s.Floor - 1] = ghost.Id;
            int faults = 0, fallbacks = 0;
            string result = PlayFair(s, deck, (game, plan) =>
            {
                if (g == 0)
                    Check($"G0 {ghost.Id}: the plan plays its whole 30-card deck, its hero, its power and its act Health",
                        plan.BossDeck.Count == 30 && game.Player2.Hero.Card.Id == ghost.HeroCard && game.Player2.Hero.HeroPower.Card.Id == ghost.Power
                        && plan.BossHealth == run.BossHealth(s) && game.Player2.Hero.Armor == 0,
                        $"deck {plan.BossDeck.Count} hero {game.Player2.Hero.Card.Id} power {game.Player2.Hero.HeroPower.Card.Id} health {plan.BossHealth} armor {game.Player2.Hero.Armor}");
            }, ref faults, ref fallbacks, out int turns);
            games++; gameFaults += faults; gameFallbacks += fallbacks;
            results[result.StartsWith("FAULT") ? "fault" : result] = results.TryGetValue(result.StartsWith("FAULT") ? "fault" : result, out int n) ? n + 1 : 1;
            Info($"game {ghost.Id} vs {deck.Id} seed {seed} result {result} turns {turns}");
            Check($"G1 {ghost.Id} game {g + 1}: 0 faults and 0 fallbacks", faults == 0 && fallbacks == 0, $"{result} faults {faults} fallbacks {fallbacks}");
        }
    }
    Info($"games {games} " + string.Join(" ", results.OrderBy(r => r.Key, StringComparer.Ordinal).Select(r => r.Key + "=" + r.Value)));
    Check("G2 22 games, 0 faults, 0 fallbacks", games == 22 && gameFaults == 0 && gameFallbacks == 0, $"games {games} faults {gameFaults} fallbacks {gameFallbacks}");
    Check("G3 0 swallowed leaf exceptions", SearchTelemetry.SwallowedLeafErrors == swallowedBefore, (SearchTelemetry.SwallowedLeafErrors - swallowedBefore).ToString());
    foreach (var kv in SearchTelemetry.Details()) Console.Error.WriteLine($"SWALLOWED {kv.Value} x {kv.Key}");
});

// ============================================================ P. every treasure and twist plays a real run game
Guard("P", () =>
{
    int swallowedBefore = SearchTelemetry.SwallowedLeafErrors;
    int games = 0, gameFaults = 0, gameFallbacks = 0, held = 0;
    // (item, the Wild deck that shows it, or a class starter); a twist's item is its rule shell.
    var items = new (string Key, string Deck, string Class, bool Twist)[]
    {
        ("highlander_charter", "wild_mage_reno", "MAGE", false), ("questing_satchel", "wild_mage_quest", "MAGE", false),
        ("jade_shrine", "wild_druid_jade", "DRUID", false), ("cthun_altar", "wild_priest_big", "PRIEST", false),
        ("gemini_amulet", null, "MAGE", false), ("grave_shovel", null, "DEATHKNIGHT", false), ("illidari_blindfold", null, "DEMONHUNTER", false),
        ("every_card_grimoire", null, "MAGE", false), ("format_chaos", null, "WARLOCK", true), ("pack_rain", null, "ROGUE", true),
    };
    for (int i = 0; i < items.Length; i++)
    {
        var item = items[i];
        var deck = (item.Deck == null ? null : data.FindDeck(item.Deck)) ?? StarterOf(item.Class);
        var s = ToFight(run, NewWildRun(deck, 9900 + i));
        s.ActiveRules.RemoveAll(r => r.Kind != null);
        if (item.Twist) s.ActiveRules.Add(new DungeonRunRule { Id = Shell(item.Key), Act = run.CurrentNode(s).Act, FromNode = -1, Kind = DungeonRunGlobalRule.KindTwist });
        else if (data.FindTreasure(item.Key).Active) { s.ActiveTreasures.Add(item.Key); DungeonRunDeck.Add(s, Shell(item.Key), DungeonRunDeck.OriginTreasure); }
        else s.Treasures.Add(item.Key);
        int faults = 0, fallbacks = 0;
        bool inPlan = false;
        string result = PlayFair(s, deck, (game, plan) => inPlan = item.Twist ? plan.GlobalRules.Contains(Shell(item.Key))
            : plan.PlayerTreasures.Contains(item.Key) || plan.PlayerDeck.Any(c => c.Id == Shell(item.Key)), ref faults, ref fallbacks, out int turns);
        games++; gameFaults += faults; gameFallbacks += fallbacks; if (inPlan) held++;
        Info($"game {item.Key} {deck.Id} seed {9900 + i} result {result} turns {turns}");
        Check($"P1 {item.Key}: in the plan, 0 faults and 0 fallbacks", inPlan && faults == 0 && fallbacks == 0, $"{result} faults {faults} fallbacks {fallbacks}");
    }
    Check("P2 10 games, each item in its plan, 0 faults, 0 fallbacks", games == 10 && held == 10 && gameFaults == 0 && gameFallbacks == 0,
        $"games {games} held {held} faults {gameFaults} fallbacks {gameFallbacks}");
    Check("P3 0 swallowed leaf exceptions", SearchTelemetry.SwallowedLeafErrors == swallowedBefore, (SearchTelemetry.SwallowedLeafErrors - swallowedBefore).ToString());
});

Console.WriteLine($"SUMMARY c-wild-content: {passes} passed, {failures} failed");
return failures;

/// <summary>The run player's fair pilot (wild/c-wild-decks' RunPilot, repeated: that file is a top-level program).</summary>
internal static class RunPilot
{
    internal static (LocalDeck Deck, DeckPlan Plan, NpcProfile Profile) Build(string tag, Card hero, IReadOnlyList<string> ids, Budget budget)
    {
        string deckId = "dungeon-player:" + tag;
        var deck = new LocalDeck(deckId, "Run player", hero.Id, "Run player", "Dungeon Run player", NpcDeckLibrary.StyleFor(DeckArchetype.Midrange),
            new string[0], ids.ToArray(), "dungeon-run");
        var entry = new NpcDeckEntry(deckId, 1, "Run player", hero.Class.ToString(), hero.Id, "dungeon-run", "dungeon-run", null,
            new NpcDeckTags(DeckArchetype.Midrange, 3, 1, 0, 3, LadderBand.Bronze, LadderBand.Legend), null,
            ids.GroupBy(id => id, StringComparer.Ordinal).Select(g => new NpcDeckCard(g.Key, g.Count())), new NpcDeckSideboard[0]);
        var plan = AutoDeckPlan.Derive(entry);
        var personality = new Personality(.6, 1.2, .25, .5, new EmoteProfile(0, 30), .5, 0, int.MaxValue);
        var profile = new NpcProfile("dungeon.player." + tag, 1, "Run player", deckId, null, 0, personality, NpcCatalog.All[0].Budget, plan.Id)
            .WithBudget(budget);
        return (deck, plan, profile);
    }
}
