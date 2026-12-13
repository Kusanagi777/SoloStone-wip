using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

// c-wild-admit: every card of the combined Wild run's universe draftable, chunk C5
// (docs/superpowers/specs/2026-12-13-combined-wild-run-design.md).
//   A  the Wild admission rows (DungeonRunAdmission.Wild.cs): each row a card of the engine, read only by a Wild-ruleset run
//      (Classify(wild: true)); the main table's verdicts of the same cards stay as they were; the regenerated Wild catalog refuses
//      only the named refusals (no unclassified, rune-cost, questline, start-of-game or deck-condition row is left)
//   S  start of game and deck conditions on the run deck through the run setup: Baku the Mooneater (an all-odd run deck upgrades
//      the run's hero power), Genn Greymane (an all-even run deck: the hero power costs 1), each with a control deck that breaks
//      the condition; a Questline in the run deck is in the opening hand and is cast; Prince Malchezaar and C'Thun, the
//      Shattered act at the start of the game
//   P  the four sweep exclusions the sweep could not play (Q49): Carrier, Colossus, Mothership, Spotlight, each played once
//      through the run setup with its cost or condition met
//   R  rune-aware Death Knight drafts: 200 seeded Wild-ruleset Death Knight runs walked to their end, taking rune cards when
//      offered, never hold a deck past 3 runes; the legacy ruleset still offers no rune card; a real game with drafted rune cards
//   G  every admitted Wild row's card is drawn and played by the fair AI in a real run game through the run setup
//      (DungeonRun.BuildPlan -> DungeonRunSetup.Configure / ApplyAfterStart), batches of five in a run deck of its class:
//      0 faults, 0 fallbacks, 0 swallowed. The run player plays at 10 Mana and both heroes have 300 Health, so each batch's
//      cards are drawn and cast within the game; a card the AI did not play is tried again in a later batch.
// C_WILD_ADMIT_LOG=1 turns the engine log on and prints its last 60 lines after a faulted game (stderr).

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
var only = Environment.GetEnvironmentVariable("C_WILD_ADMIT_ONLY") is string o && o.Length > 0 ? o.Split(',') : null;
void Guard(string name, Action body)
{
    if (only != null && !only.Contains(name)) return;
    try { body(); }
    catch (Exception e) { failures++; Console.WriteLine("FAIL " + name + " threw " + e.GetType().Name + ": " + e.Message.Split('\n')[0] + " @ " + (e.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim()); }
}

string root = VerifyPaths.Data;
string R(string f) => File.ReadAllText(Path.Combine(root, f));
var data = DungeonRunData.Parse(R("dungeon-run/run-v1.json"), R("dungeon-run/pool-v1.json"), R("npc/decks-v1.json"),
    R("dungeon-run/catalog-v1.json"), R("dungeon-run/schedule-v1.json"), R("dungeon-run/tavern-v1.json"), R("dungeon-run/encounters-v1.json"),
    R("dungeon-run/decks-wild-v1.json"), R("dungeon-run/catalog-wild-v1.json"));
var run = new DungeonRun(data);
var all = new DungeonRunProfile(); all.Unlocked.AddRange(data.Unlocks.Keys);
var classRows = data.Classes.Where(c => !c.IsHero && !c.IsDual).ToList();
var admitted = DungeonRunAdmission.WildRules.Where(r => r.Admit != AdmitScope.None).SelectMany(r => r.Ids).ToList();

// ============================================================ A. the Wild admission rows
Guard("A", () =>
{
    var rules = DungeonRunAdmission.WildRules;
    var ids = rules.SelectMany(r => r.Ids).ToList();
    Info($"Wild rows: {rules.Count} families, {ids.Count} cards, {admitted.Count} admitted; "
        + string.Join(" ", rules.Select(r => r.Family + "=" + r.Ids.Length + (r.Admit == AdmitScope.None ? "(refused)" : ""))));
    Check("A1 every Wild row names an engine card once, with a reason and a lift", ids.Distinct().Count() == ids.Count
        && ids.All(id => Cards.FromId(id) != null) && rules.All(r => r.Reason.Length > 0 && r.Lift.Length > 0 && r.Family.StartsWith("wild-")));
    var bad = ids.Where(id =>
    {
        var card = Cards.FromId(id);
        var wild = DungeonRunAdmission.Classify(card, id, AdmitScope.Player, null, catalogRun: true, wild: true);
        var rule = DungeonRunAdmission.WildRuleFor(id);
        return !wild.Wild || wild.Family != rule.Family || wild.Admitted != ((rule.Admit & AdmitScope.Player) != 0);
    }).ToList();
    Check("A2 a Wild-ruleset classification reads the Wild row", bad.Count == 0, string.Join(",", bad.Take(10)));
    var leaked = ids.Where(id => DungeonRunAdmission.Classify(Cards.FromId(id), id, AdmitScope.Player, null, catalogRun: true).Wild
        || DungeonRunAdmission.Classify(Cards.FromId(id), id, AdmitScope.Player).Wild).ToList();
    Check("A3 the legacy and catalog-run classifications never read a Wild row", leaked.Count == 0, string.Join(",", leaked.Take(10)));
    var main = ids.Where(id => DungeonRunAdmission.Rules.Any(r => r.Ids.Contains(id))).ToList();
    Info($"cards in both tables (the main row stays for the legacy and catalog runs): {string.Join(",", main)}");
    var wildCatalog = JsonNode.Parse(R("dungeon-run/catalog-wild-v1.json"));
    var refused = wildCatalog["refused"].AsArray().Select(n => (Id: (string)n["id"], Cls: (string)n["class"], Reason: (string)n["reason"])).ToList();
    var reasons = refused.Select(r => r.Reason).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
    Info($"Wild catalog refused rows {refused.Count}: " + string.Join(" ", reasons.Select(x => x + "=" + refused.Count(r => r.Reason == x))));
    var allowed = new[] { "admission:wild-hidden-choice", "admission:wild-run-rule-conflict", "admission:wild-deck-size", "admission:wild-deckbuilding", "validator:first-player" };
    Check("A4 the Wild catalog refuses only by a named Wild refusal (or the first-player validator)", reasons.All(allowed.Contains), string.Join(",", reasons));
    Check("A5 each refused card is a refused Wild row (JAIL_504 is the validator's)", refused.All(r => r.Id == "JAIL_504"
        || DungeonRunAdmission.WildRuleFor(r.Id) is AdmissionRule w && w.Admit == AdmitScope.None && r.Reason == "admission:" + w.Family));
    foreach (var cls in classRows)
        Info($"refused {cls.Id}: {refused.Count(r => r.Cls == cls.Id)} class + {refused.Count(r => r.Cls == "NEUTRAL")} neutral");
});

// ============================================================ shared: a run game through the run setup
var budget = new Budget(1500, 500, 100, 3, 2, 50, 4);
void Walk(DungeonRunState s, Func<List<string>, string> pickCard, Func<DungeonRunState, List<string>, string> pickBundle)
{
    switch (s.Phase)
    {
        case DungeonRunPhase.TreasureDraft: run.PickTreasure(s, s.OpenDraft.Offered[0]); break;
        case DungeonRunPhase.Modifier:
            run.PickModifier(s, s.ModifierOffer.Kind == DungeonRunGlobalRule.KindAnomaly || s.ModifierOffer.Offered.Contains(DungeonRunGlobalRule.None) ? DungeonRunGlobalRule.None : s.ModifierOffer.Offered[0]);
            break;
        case DungeonRunPhase.Tavern: run.LeaveTavern(s); break;
        case DungeonRunPhase.BundleDraft:
            if (s.OpenDraft.Takes == 0) { run.PickBundle(s, pickBundle(s, s.OpenDraft.Offered)); break; }
            string bundle = s.OpenDraft.Choosing ?? pickBundle(s, s.OpenDraft.Offered);
            var left = run.OfferCards(s.OpenDraft, bundle);
            foreach (string kept in s.OpenDraft.Chosen) left.Remove(kept);
            run.PickDraftCard(s, bundle, pickCard(left));
            break;
        default: throw new Exception("walk stopped at " + s.Phase);
    }
}
string First(DungeonRunState s, List<string> offered) => offered[0];
// Walks a new run to its first fight (c-wild-run's walk: first offers, "none" at a modifier node, every bundle card taken).
DungeonRunState ToFight(DungeonRunState s)
{
    for (int guard = 0; guard < 200 && s.Phase != DungeonRunPhase.PreMatch; guard++) Walk(s, l => l[0], First);
    if (s.Phase != DungeonRunPhase.PreMatch) throw new Exception("the walk did not reach a fight");
    return s;
}
DungeonRunStarterDeck WildDeck(string cls) => data.FindDeck(data.Class(cls).WildDecks[0]);
DungeonRunState NewWildRun(DungeonRunStarterDeck deck, long seed)
{
    var row = data.Class(deck.Class);
    return run.NewRun(all, row.Id, deck.Id, row.Powers[0], seed, ruleset: DungeonRunRuleset.Wild);
}
// Replaces the run deck at a fight with ids (the run layer's own unchecked writer, as a draft add), so the match is built from it.
void SetDeck(DungeonRunState s, IEnumerable<string> ids)
{
    s.Cards.Clear(); s.Deck.Clear();
    foreach (var id in ids) DungeonRunDeck.Add(s, id, "draft");
}
(Game Game, RunMatchPlan Plan, DungeonRunBoss Boss, DungeonRunBossPilot Pilot) StartMatch(DungeonRunState s, bool history = true)
{
    var plan = run.BuildPlan(s, all);
    var boss = run.CurrentBoss(s);
    var pilot = DungeonRunBossPilot.Build(boss, plan, data, runClasses: run.MatchClasses(s));
    var cfg = new GameConfig { RandomSeed = run.MatchSeed(s), Shuffle = true, SkipMulligan = false, History = history, Logging = Environment.GetEnvironmentVariable("C_WILD_ADMIT_LOG") == "1", FormatType = FormatType.FT_WILD };
    DungeonRunSetup.Configure(cfg, plan);
    var game = new Game(cfg);
    game.StartGame();
    DungeonRunSetup.ApplyAfterStart(game, plan);
    return (game, plan, boss, pilot);
}
void KeepAll(Game game)
{
    game.Process(ChooseTask.Mulligan(game.Player1, game.Player1.Choice.Choices.ToList()));
    game.Process(ChooseTask.Mulligan(game.Player2, game.Player2.Choice.Choices.ToList()));
    game.MainBegin();
}
// A deck of the run's size: payoff, then the first odd- (or even-) cost non-Legendary cards of the class's Wild catalog entries.
List<string> ParityDeck(string cls, string payoff, bool odd, int size)
{
    var pool = data.WildBundles.Where(b => b.Classes.Contains(cls)).SelectMany(b => b.Cards.Concat(b.Candidates.Select(c => c.Id))).Distinct()
        .Select(Cards.FromId).Where(c => c != null && c.Cost % 2 == (odd ? 1 : 0) && c.Rarity != Rarity.LEGENDARY && c.Id != payoff)
        .OrderBy(c => c.Id, StringComparer.Ordinal).Select(c => c.Id).Take(size - 1).ToList();
    return new[] { payoff }.Concat(pool).ToList();
}
int size = data.Rules.StarterSize;


// ============================================================ S. start of game and deck conditions on the run deck
Guard("S", () =>
{
    // Start of Game resolves after the mulligan, as in retail (the deck triggers' tasks run at MainBegin), so each check reads the
    // game after both sides keep their hands.
    // Baku: the run's power (row.Powers[0], a basic power) is upgraded at the start of the game when every run deck card is odd.
    foreach (bool control in new[] { false, true })
    {
        var s = ToFight(NewWildRun(WildDeck("MAGE"), 9900));
        var deck = ParityDeck("MAGE", "GIL_826", odd: true, size);
        if (control) deck[deck.Count - 1] = ParityDeck("MAGE", "GIL_826", odd: false, size)[1];
        SetDeck(s, deck);
        var (game, plan, _, _) = StartMatch(s);
        KeepAll(game);
        string power = game.Player1.Hero.HeroPower.Card.Id;
        Info($"S Baku {(control ? "control (one even card)" : "all odd")}: run power {plan.PlayerHeroPowerId} -> {power}; deck {string.Join(",", deck)}");
        Check($"S1 Baku the Mooneater, {(control ? "a run deck with one even card keeps the power" : "an all-odd run deck upgrades the run's power at the start")}",
            deck.Count == size && (control ? power == plan.PlayerHeroPowerId : power == Upgraded(plan.PlayerHeroPowerId) && power != plan.PlayerHeroPowerId));
    }
    // Genn: the hero power costs 1 when every run deck card is even.
    foreach (bool control in new[] { false, true })
    {
        var s = ToFight(NewWildRun(WildDeck("WARRIOR"), 9910));
        var deck = ParityDeck("WARRIOR", "GIL_692", odd: false, size);
        if (control) deck[deck.Count - 1] = ParityDeck("WARRIOR", "GIL_692", odd: true, size)[1];
        SetDeck(s, deck);
        var (game, _, _, _) = StartMatch(s);
        KeepAll(game);
        int cost = game.Player1.Hero.HeroPower.Cost;
        Info($"S Genn {(control ? "control (one odd card)" : "all even")}: hero power cost {cost}; deck {string.Join(",", deck)}");
        Check($"S2 Genn Greymane, {(control ? "a run deck with one odd card keeps the cost" : "an all-even run deck makes the hero power cost 1")}",
            deck.Count == size && (control ? cost == 2 : cost == 1));
    }
    // A Questline in the run deck: dealt to the opening hand, cast into the quest zone.
    {
        var s = ToFight(NewWildRun(WildDeck("MAGE"), 9920));
        var deck = WildDeck("MAGE").Cards.Take(size - 1).Concat(new[] { "SW_450" }).ToList();
        SetDeck(s, deck);
        var (game, _, _, _) = StartMatch(s);
        var p1 = game.Player1;
        Check("S3 a Questline in the run deck is in the opening hand", p1.HandZone.Any(e => e.Card.Id == "SW_450") && p1.Choice?.ChoiceType == ChoiceType.MULLIGAN,
            string.Join(",", p1.HandZone.Select(e => e.Card.Id)));
        KeepAll(game);
        p1.BaseMana = 10; p1.UsedMana = 0;
        var quest = p1.HandZone.FirstOrDefault(e => e.Card.Id == "SW_450");
        bool cast = quest != null && game.Process(PlayCardTask.Spell(p1, quest));
        Check("S4 the Questline is cast into the Secret zone (a Questline is not the Quest slot's)", cast && p1.SecretZone.Select(e => e.Card.Id).Contains("SW_450"),
            $"cast {cast} secret zone {string.Join(",", p1.SecretZone.Select(e => e.Card.Id))}");
    }
    // Prince Malchezaar: five legendary minions join the run deck at the start of the game (the cards the same run's fight adds
    // without him, its treasure's, are left out by a control game).
    {
        List<string> Extra(bool prince)
        {
            var s = ToFight(NewWildRun(WildDeck("PALADIN"), 9930));
            var deck = WildDeck("PALADIN").Cards.Take(size - 1).Concat(new[] { prince ? "KAR_096" : WildDeck("PALADIN").Cards[size - 1] }).ToList();
            SetDeck(s, deck);
            var (game, _, _, _) = StartMatch(s);
            KeepAll(game);
            var extra = game.Player1.DeckZone.Concat(game.Player1.HandZone).Where(e => e.Card.Id != "GAME_005").Select(e => e.Card.Id).ToList();
            foreach (var id in deck) extra.Remove(id);
            return extra;
        }
        var control = Extra(false);
        var added = Extra(true);
        foreach (var id in control) added.Remove(id);
        Info($"S Malchezaar added {string.Join(",", added)} (the control game added {string.Join(",", control)})");
        Check("S5 Prince Malchezaar adds five legendary minions to the run deck at the start", added.Count == 5
            && added.Select(Cards.FromId).All(c => c.Rarity == Rarity.LEGENDARY && c.Type == CardType.MINION), string.Join(",", added));
    }
    // C'Thun, the Shattered: breaks into its four pieces, shuffled into the run deck, at the start of the game.
    {
        var s = ToFight(NewWildRun(WildDeck("PRIEST"), 9940));
        var deck = WildDeck("PRIEST").Cards.Take(size - 1).Concat(new[] { "DMF_254" }).ToList();
        SetDeck(s, deck);
        var (game, _, _, _) = StartMatch(s);
        KeepAll(game);
        var p1 = game.Player1;
        int pieces = p1.DeckZone.Concat(p1.HandZone).Count(e => e.Card.Id.StartsWith("DMF_254t"));
        bool whole = p1.DeckZone.Concat(p1.HandZone).Any(e => e.Card.Id == "DMF_254");
        Check("S6 C'Thun, the Shattered breaks into four pieces in the run deck at the start", pieces == 4 && !whole, $"pieces {pieces} whole {whole}");
    }
    // Shenanigans: the opponent's second draw of a turn becomes a Bananas spell that stays its owner's (an engine fix: a card
    // changed to another type in place kept the effect's controller, so the boss held a Bananas it could not play).
    {
        var s = ToFight(NewWildRun(WildDeck("ROGUE"), 9950));
        SetDeck(s, WildDeck("ROGUE").Cards.Take(size - 1).Concat(new[] { "YOP_017" }));
        var (game, _, _, _) = StartMatch(s);
        KeepAll(game);
        var p1 = game.Player1; var p2 = game.Player2;
        p1.BaseMana = 10; p1.UsedMana = 0;
        var secret = Entity.FromCard(p1, Cards.FromId("YOP_017"));
        Generic.AddHandPhase.Invoke(p1, secret); game.DeathProcessingAndAuraUpdate();
        bool cast = game.Process(PlayCardTask.Spell(p1, secret));
        game.Process(EndTurnTask.Any(p1));
        var drawn = Generic.Draw(p2);
        game.DeathProcessingAndAuraUpdate();
        var banana = p2.HandZone.FirstOrDefault(e => e.Card.Id == "EX1_014t");
        p2.UsedMana = 0;
        Check("S7 Shenanigans turns the opponent's second draw into a Bananas its owner can play", cast && banana != null
            && banana.Controller == p2 && banana.IsPlayableByPlayer, $"cast {cast} drew {drawn?.Card.Id} banana {banana?.Controller?.Name}");
    }
});

// ============================================================ P. sweep exclusions proved here (questions Q49)
// The sweep never played these four (their cost or condition is not reached in its games), so each is proved by one game
// through the run setup that meets it: cost set to the run player's 10 Mana, a friendly Divine Shield minion for Spotlight.
// tools/wild_sweep.py PROVEN_ELSEWHERE names this guard for each.
Guard("P", () =>
{
    (Game Game, Controller P1, Controller P2) Fight(string cls, long seed, string id)
    {
        var s = ToFight(NewWildRun(WildDeck(cls), seed));
        SetDeck(s, WildDeck(cls).Cards.Take(size - 1).Concat(new[] { id }));
        var (game, _, _, _) = StartMatch(s);
        KeepAll(game);
        game.Player1.BaseMana = 10; game.Player1.UsedMana = 0;
        return (game, game.Player1, game.Player2);
    }
    IPlayable InHand(Game g, Controller c, string id, int cost)
    {
        var e = Entity.FromCard(c, Cards.FromId(id));
        Generic.AddHandPhase.Invoke(c, e); g.DeathProcessingAndAuraUpdate();
        e.Cost = cost;
        return e;
    }
    int Made(Game g, Controller c, string id) => g.IdEntityDic.Values.Count(e => e.Card.Id == id && e.Controller == c);
    // Carrier: at the end of the run player's turn, four 4/1 Interceptors are summoned and attack.
    {
        var (g, p1, _) = Fight("DRUID", 9960, "SC_756");
        var carrier = InHand(g, p1, "SC_756", 10);
        bool played = g.Process(PlayCardTask.Minion(p1, carrier));
        bool ended = g.Process(EndTurnTask.Any(p1));
        int made = Made(g, p1, "SC_756t");
        Check("P1 Carrier (SC_756) is played and summons four Interceptors at the end of the turn", played && ended && made == 4,
            $"played {played} ended {ended} interceptors {made}");
    }
    // Colossus: deals 1 damage to all enemies twice (no Protoss spell cast this game).
    {
        var (g, p1, p2) = Fight("MAGE", 9961, "SC_758");
        p2.Hero.Armor = 0;
        int before = p2.Hero.Health;
        var colossus = InHand(g, p1, "SC_758", 10);
        bool played = g.Process(PlayCardTask.Minion(p1, colossus));
        int lost = before - p2.Hero.Health;
        Check("P2 Colossus (SC_758) is played and deals 1 damage to all enemies twice", played && lost == 2, $"played {played} hero lost {lost}");
    }
    // Mothership: Battlecry and Deathrattle each give two random Protoss minions.
    {
        var (g, p1, _) = Fight("PRIEST", 9962, "SC_762");
        var mothership = InHand(g, p1, "SC_762", 10);
        int hand = p1.HandZone.Count;
        bool played = g.Process(PlayCardTask.Minion(p1, mothership));
        int battlecry = p1.HandZone.Count - (hand - 1);
        ((Minion)mothership).Destroy(); g.DeathProcessingAndAuraUpdate();
        int deathrattle = p1.HandZone.Count - (hand - 1) - battlecry;
        bool protoss = p1.HandZone.Skip(hand - 1).All(e => e.Card.Type == CardType.MINION);
        Check("P3 Mothership (SC_762) is played and its Battlecry and Deathrattle each give two random minions",
            played && battlecry == 2 && deathrattle == 2 && protoss, $"played {played} battlecry {battlecry} deathrattle {deathrattle}");
    }
    // Spotlight: transforms a friendly Divine Shield minion into a 5/5 Elemental.
    {
        var (g, p1, _) = Fight("PALADIN", 9963, "ETC_320");
        var squire = (Minion)Entity.FromCard(p1, Cards.FromId("EX1_008"));
        Generic.SummonBlock(g, squire, -1, p1.Hero); g.DeathProcessingAndAuraUpdate();
        var spotlight = InHand(g, p1, "ETC_320", 2);
        bool shield = squire.HasDivineShield;
        bool played = g.Process(PlayCardTask.SpellTarget(p1, spotlight, squire));
        bool elemental = p1.BoardZone.Any(m => m.Card.Id == "ETC_320t") && !p1.BoardZone.Any(m => m.Card.Id == "EX1_008");
        Check("P4 Spotlight (ETC_320) is cast on a friendly Divine Shield minion and makes a 5/5 Elemental", shield && played && elemental,
            $"shield {shield} played {played} board {string.Join(",", p1.BoardZone.Select(m => m.Card.Id))}");
    }
});

// ============================================================ R. rune-aware Death Knight drafts
Guard("R", () =>
{
    var dkDecks = data.Class("DEATHKNIGHT").WildDecks.Take(3).Select(data.FindDeck).ToList();
    string Signature(IEnumerable<string> ids) { var r = DungeonRunRuneFit.Needs(ids); return r.Blood + "B" + r.Frost + "F" + r.Unholy + "U"; }
    Info("DK Wild starters' runes: " + string.Join(" ", dkDecks.Select(d => d.Id + "=" + Signature(d.Cards))));
    // Takes the bundle with the most rune cards and a rune card whenever one is offered.
    string RunePick(List<string> left) => left.FirstOrDefault(DungeonRunValidator.HasRuneCost) ?? left[0];
    string RuneBundle(DungeonRunState s, List<string> offered) => offered.OrderByDescending(b => run.OfferCards(s.OpenDraft, b).Count(DungeonRunValidator.HasRuneCost)).First();
    int walks = 0, illegal = 0, runeCards = 0, fights = 0, faulted = 0;
    var signatures = new Dictionary<string, int>(StringComparer.Ordinal);
    DungeonRunState deepest = null;
    for (int i = 0; i < 200; i++)
    {
        var s = NewWildRun(dkDecks[i % dkDecks.Count], 12000 + i);
        try
        {
            for (int guard = 0; guard < 500 && s.Phase != DungeonRunPhase.Victory && s.Phase != DungeonRunPhase.Defeat; guard++)
            {
                if (s.Phase == DungeonRunPhase.PreMatch) { run.BeginMatch(s); run.RecordOutcome(s, all, DungeonRunOutcome.Win); fights++; }
                else Walk(s, RunePick, RuneBundle);
                if (!DungeonRunDeck.RunesLegal(run, s, s.Deck)) { illegal++; Info($"R illegal seed {12000 + i} floor {s.Floor}: {Signature(s.Deck)}"); break; }
            }
        }
        catch (Exception e) { faulted++; Info($"R walk {12000 + i} threw {e.GetType().Name}: {e.Message.Split('\n')[0]}"); }
        walks++;
        int drafted = s.Deck.Count(DungeonRunValidator.HasRuneCost) - dkDecks[i % dkDecks.Count].Cards.Count(DungeonRunValidator.HasRuneCost);
        runeCards += drafted;
        string sig = Signature(s.Deck);
        signatures[sig] = signatures.TryGetValue(sig, out int n) ? n + 1 : 1;
        if (deepest == null && i < 3 && drafted > 0) deepest = s;
    }
    Info($"R {walks} walks, {fights} fights won, {runeCards} rune cards drafted; end-deck runes " + string.Join(" ", signatures.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + "=" + k.Value)));
    Check("R1 200 seeded Death Knight Wild runs never hold a deck past 3 runes", walks == 200 && illegal == 0 && faulted == 0, $"illegal {illegal} faulted {faulted}");
    // Death Knight entries weigh little in Wild offers (the catalog's class weight keeps the legacy share), so rune cards come a
    // few per run; a deck that starts on 3 runes takes only its own rune's cards, the Frost starter (2) a second rune.
    Check("R2 the runs draft rune cards, and a deck mixes runes when its starter leaves room", runeCards >= 100
        && signatures.Keys.Any(k => k.Split('B', 'F', 'U').Count(x => x.Length > 0 && x != "0") >= 2), $"{runeCards} rune cards");
    // The legacy ruleset still offers no rune card.
    int legacyRunes = 0;
    var dkRow = data.Class("DEATHKNIGHT");
    for (int i = 0; i < 20; i++)
    {
        var s = run.NewRun(all, dkRow.Id, dkRow.Decks[0], dkRow.Powers[0], 13000 + i);
        for (int guard = 0; guard < 500 && s.Phase != DungeonRunPhase.Victory && s.Phase != DungeonRunPhase.Defeat; guard++)
        {
            if (s.Phase == DungeonRunPhase.PreMatch) { run.BeginMatch(s); run.RecordOutcome(s, all, DungeonRunOutcome.Win); }
            else
            {
                if (s.Phase == DungeonRunPhase.BundleDraft) legacyRunes += s.OpenDraft.Offered.Sum(b => run.OfferCards(s.OpenDraft, b).Count(DungeonRunValidator.HasRuneCost));
                Walk(s, RunePick, RuneBundle);
            }
        }
    }
    Check("R3 20 legacy Death Knight runs are offered no rune card", legacyRunes == 0, legacyRunes.ToString());
    // A real game with drafted rune cards: a Wild Death Knight run walked to its first fight taking rune cards.
    {
        DungeonRunState s = null;
        for (int seed = 14000; seed < 14050; seed++)
        {
            var t = NewWildRun(dkDecks[seed % dkDecks.Count], seed);
            int starterRunes = dkDecks[seed % dkDecks.Count].Cards.Count(DungeonRunValidator.HasRuneCost);
            for (int guard = 0; guard < 500 && t.Phase != DungeonRunPhase.Victory && t.Phase != DungeonRunPhase.Defeat; guard++)
            {
                if (t.Phase != DungeonRunPhase.PreMatch) { Walk(t, RunePick, RuneBundle); continue; }
                if (t.Deck.Count(DungeonRunValidator.HasRuneCost) > starterRunes) { s = t; break; }
                run.BeginMatch(t); run.RecordOutcome(t, all, DungeonRunOutcome.Win);
            }
            if (s != null) break;
        }
        Check("R4 a Wild Death Knight run reaches a fight with drafted rune cards", s != null);
        if (s != null)
        {
            var runeIds = s.Deck.Where(DungeonRunValidator.HasRuneCost).ToList();
            var (faults, fallbacks, result, played) = Play(s, 14100, new HashSet<string>(runeIds), 0);
            Info($"R game seed {s.Seed} deck runes {Signature(s.Deck)} rune cards {string.Join(",", runeIds)} result {result} played {string.Join(",", played)}");
            Check("R5 the game with drafted rune cards: 0 faults, 0 fallbacks, a rune card played", faults == 0 && fallbacks == 0 && played.Count > 0,
                $"{result} faults {faults} fallbacks {fallbacks}");
        }
    }
});

// Plays the run's current match with the fair AI on both sides; ramp > 0: the run player plays at that Mana and both heroes have
// 300 Health. Returns the faults, fallbacks, the result and which of watch the run player played.
(int Faults, int Fallbacks, string Result, HashSet<string> Played) Play(DungeonRunState s, long tag, HashSet<string> watch, int ramp, HashSet<string> drawn = null,
    Func<string, string> subject = null)
{
    var (game, plan, boss, pilot) = StartMatch(s, history: false);
    var npcProfile = pilot.Profile.WithBudget(budget);
    var golden = new GoldenPilot(npcProfile, pilot.Plan, null, pilot.SecretPrior);
    var pp = RunPilot.Build("wild.admit." + tag, game.Player1.Hero.Card, plan.PlayerDeck.Select(c => c.Id).ToList(), budget);
    var playerGolden = new GoldenPilot(pp.Profile, pp.Plan, null, null);
    run.BeginMatch(s);
    var pchoice = game.Player1.Choice;
    game.Process(ChooseTask.Mulligan(game.Player1, BotDriver.Mulligan(new MulliganView(pchoice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
        false, pp.Deck.CardIds, game.Player2.Hero.Card.Class), new DeckPlanMulligan(pp.Plan)).ToList()));
    var choice = game.Player2.Choice;
    game.Process(ChooseTask.Mulligan(game.Player2, BotDriver.Mulligan(new MulliganView(choice.Choices.Select(id => new MulliganCard(id, game.IdEntityDic[id].Card.Id, game.IdEntityDic[id].Card.Cost)),
        false, pilot.Deck.CardIds, game.Player1.Hero.Card.Class), new DeckPlanMulligan(pilot.Plan)).ToList()));
    game.MainBegin();
    if (ramp > 0)
    {
        game.Player1.BaseMana = ramp;
        foreach (var hero in new[] { game.Player1.Hero, game.Player2.Hero }) { hero.BaseHealth = 300; hero.Damage = 0; }
    }
    var bossSide = new FairSide(game, game.Player2.PlayerId, pilot.Deck.Style, golden, npcProfile, boss.Id);
    var playerSide = new FairSide(game, game.Player1.PlayerId, pp.Deck.Style, playerGolden, pp.Profile, "player " + tag);
    var played = new HashSet<string>(StringComparer.Ordinal);
    playerSide.OnTask = task =>
    {
        string Of(string id) => subject?.Invoke(id) ?? id;
        if (drawn != null) foreach (var e in game.Player1.HandZone) if (watch.Contains(Of(e.Card.Id))) drawn.Add(Of(e.Card.Id));
        if (task is PlayCardTask && task.Source?.Card is Card c && watch.Contains(Of(c.Id))) played.Add(Of(c.Id));
    };
    int faults = 0;
    string result;
    try
    {
        PlayGame.Loop(game, ramp > 0 ? Math.Min(plan.TurnCap, 24) : plan.TurnCap, bossSide.Decide, playerSide.Decide, actionLimit: 1500);
        result = game.State != State.COMPLETE ? "turn-cap" : game.Player2.PlayState == PlayState.WON ? "boss" : game.Player1.PlayState == PlayState.WON ? "player" : "tie";
    }
    catch (Exception ex)
    {
        faults++; result = "FAULT " + ex.GetType().Name + ": " + ex.Message.Split('\n')[0];
        if (game.Logging) foreach (var l in game.Logs.Skip(Math.Max(0, game.Logs.Count - 60))) Console.Error.WriteLine($"LOG {l.BlockType} {l.Location} {l.Text}");
    }
    return (faults, bossSide.Fallbacks + playerSide.Fallbacks, result, played);
}

// ============================================================ G. every admitted Wild row's card in real run games
Guard("G", () =>
{
    int swallowedBefore = SearchTelemetry.SwallowedLeafErrors;
    // Each card plays for its own class; a neutral card for the class rows in turn.
    int turn = 0;
    var owner = new Dictionary<string, string>(StringComparer.Ordinal);
    foreach (var id in admitted.OrderBy(x => x, StringComparer.Ordinal))
    {
        var card = Cards.FromId(id);
        owner[id] = card.Class != CardClass.NEUTRAL && classRows.Any(c => c.Id == card.Class.ToString()) ? card.Class.ToString() : classRows[turn++ % classRows.Count].Id;
    }
    // A card that breaks into pieces at the start of the game is never in the hand itself: its pieces are drawn and played
    // for it (CATA_EVENT_110 Dragon Soul, Shattered: Essences CATA_EVENT_110t1..t6). C'Thun, the Shattered reassembles itself.
    var pieces = new Dictionary<string, string>(StringComparer.Ordinal) { ["CATA_EVENT_110"] = "CATA_EVENT_110t" };
    string Subject(string id) => pieces.FirstOrDefault(p => id.StartsWith(p.Value, StringComparison.Ordinal) && id.Length > p.Value.Length).Key ?? id;
    var left = new List<string>(owner.Keys.OrderBy(x => x, StringComparer.Ordinal));
    var played = new HashSet<string>(StringComparer.Ordinal);
    var drawn = new HashSet<string>(StringComparer.Ordinal);
    int games = 0, faults = 0, fallbacks = 0;
    for (int pass = 0; pass < 4 && left.Count > 0; pass++)
    {
        var batches = left.GroupBy(id => owner[id]).OrderBy(g => g.Key, StringComparer.Ordinal)
            .SelectMany(g => g.Select((id, i) => (id, i)).GroupBy(x => x.i / 5, x => x.id).Select(b => (Cls: g.Key, Ids: b.ToList()))).ToList();
        foreach (var batch in batches)
        {
            long seed = 20000 + 1000 * pass + games;
            var starter = WildDeck(batch.Cls);
            var s = ToFight(NewWildRun(starter, seed));
            var filler = starter.Cards.Where(id => !batch.Ids.Contains(id)).Take(Math.Max(0, size - batch.Ids.Count));
            SetDeck(s, batch.Ids.Concat(filler));
            var (f, fb, result, got) = Play(s, seed, new HashSet<string>(batch.Ids), 10, drawn, Subject);
            games++; faults += f; fallbacks += fb;
            played.UnionWith(got);
            Info($"game {games} pass {pass + 1} {batch.Cls} seed {seed} cards {string.Join(",", batch.Ids)} result {result} played {string.Join(",", batch.Ids.Where(got.Contains))}");
            Check($"G1 game {games} ({batch.Cls}: {string.Join(",", batch.Ids)}): 0 faults and 0 fallbacks", f == 0 && fb == 0, $"{result} faults {f} fallbacks {fb}");
        }
        left = left.Where(id => !played.Contains(id)).ToList();
    }
    Info($"games {games}, cards {owner.Count}, played {played.Count}, drawn {drawn.Count}; not played: {(left.Count == 0 ? "none" : string.Join(",", left))}");
    Check("G2 every admitted Wild row's card is drawn and played by the fair AI", left.Count == 0 && owner.Keys.All(drawn.Contains), string.Join(",", left));
    Check("G3 0 faults, 0 fallbacks", faults == 0 && fallbacks == 0, $"games {games} faults {faults} fallbacks {fallbacks}");
    Check("G4 0 swallowed leaf exceptions", SearchTelemetry.SwallowedLeafErrors == swallowedBefore, (SearchTelemetry.SwallowedLeafErrors - swallowedBefore).ToString());
    foreach (var kv in SearchTelemetry.Details()) Console.Error.WriteLine($"SWALLOWED {kv.Value} x {kv.Key}");
});

Console.WriteLine($"SUMMARY c-wild-admit: {passes} passed, {failures} failed");
return failures;

static string Upgraded(string power) =>
    SabberStoneCore.CardSets.DungeonRun.DungeonRunContent.HeroPowerUpgrades.TryGetValue(power, out var up) ? up : power;

/// <summary>
/// The run player's fair pilot: wild/c-wild-decks' RunPilot (p9/c-bosspilot-run's RunPilot.Build), the same AI as the boss's from
/// the run deck (AutoDeckPlan), a personality that never concedes. Repeated (a few lines) rather than linked: that file is a
/// top-level program.
/// </summary>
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
