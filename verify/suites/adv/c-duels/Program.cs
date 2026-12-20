using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks.PlayerTasks;

// c-duels (docs/design/duels.md): whole Duels runs through the run layer (plugin/DungeonRun/DuelsRun.cs) and the run setup.
//   1. data/duels/duels-v1.json validates (every hero, power and treasure a playable wave-11 card, every theme known).
//   2. A run to 12 wins and a run to 3 losses, and a mixed run: every game is a real engine game through DuelsRun.BuildPlan and
//      DungeonRunSetup (both sides random legal moves; the result recorded is the scripted one), and after each game the
//      offer follows the schedule (passive pool 1 and 2, actives pool 1 and 2, buckets of 3 x 3 cards with no shared card),
//      the deck grows as picked, the passives and actives stay within 2 and 5, the hero and the opponent start at
//      20 + 5 a game (at most 30), the opponent is a roster hero with its own power and signature, its deck is legal (pool cards,
//      a Legendary once, others at most twice) and its record is the player's (its passives and actives as many as the player's).
//   3. The save: a Duels record round-trips through retail-adventures.xml and a save without Duels writes no Duels element.
//   5. The screens (DuelsScreens): a run through the menu's pages, the Build Deck editor's Duels rules, Retire and Back.
//   4. MODE=fair (optional): N games with the fair AI on both sides (the Dungeon Run boss pilot), as c-retail-loot-run.
// Expected: DUELS failed=0.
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

string Env(string name) => Environment.GetEnvironmentVariable(name) is string v && v.Length > 0 ? v : null;
var failures = new List<string>();
void Check(bool ok, string what) { if (!ok) failures.Add(what); }

var data = DuelsData.Parse(File.ReadAllText(Path.Combine(VerifyPaths.Data, "duels", "duels-v1.json")));
var errors = data.Validate();
Check(errors.Count == 0, "duels-v1.json does not validate: " + string.Join(" | ", errors.Take(8)));
Console.WriteLine($"data: {data.Heroes.Count} heroes, {data.Passives.Values.Sum(x => x.Count)} passives, {data.Actives.Values.Sum(x => x.Count)} actives, errors {errors.Count}");
var rules = new DuelsRun(data);
long seedBase = Env("SEED_BASE") is string sb ? long.Parse(sb) : 911000;

// One real engine game of the plan, both sides random legal moves, to the end or 40 turns. Returns the turns played.
int PlayRandom(RunMatchPlan plan, int seed, DuelsRunState s)
{
    var cfg = new GameConfig { RandomSeed = seed, Shuffle = true, SkipMulligan = false, History = false, Logging = false, FormatType = FormatType.FT_WILD };
    DungeonRunSetup.Configure(cfg, plan);
    var game = new Game(cfg);
    game.StartGame();
    DungeonRunSetup.ApplyAfterStart(game, plan);
    Check(game.FirstPlayer == game.Player1, "the player goes first");
    Check(game.Player2.HandZone.Any(p => p.Card.Id == "GAME_005"), "the opponent has The Coin");
    Check(game.Player1.Hero.Health == DuelsRun.Health(data, s.Games) && game.Player2.Hero.Health == DuelsRun.Health(data, s.Games),
        $"both heroes start at {DuelsRun.Health(data, s.Games)} Health (game {s.Games + 1}: {game.Player1.Hero.Health}, {game.Player2.Hero.Health})");
    Check(game.Player1.Hero.Card.Id == s.Hero && game.Player1.Hero.HeroPower.Card.Id == s.Power, "the player is its hero with its power");
    Check(game.Player2.Hero.Card.Id == s.Opponent.Hero && game.Player2.Hero.HeroPower.Card.Id == s.Opponent.Power, "the opponent is its hero with its power");
    game.Process(ChooseTask.Mulligan(game.Player1, new List<int>()));
    game.Process(ChooseTask.Mulligan(game.Player2, new List<int>()));
    game.MainBegin();
    var rnd = new Random(seed);
    for (int step = 0; step < 1500 && game.State == State.RUNNING && game.Turn < 40; step++)
    {
        var chooser = game.Player1.Choice != null ? game.Player1 : game.Player2.Choice != null ? game.Player2 : null;
        if (chooser != null) { game.Process(ChooseTask.Pick(chooser, chooser.Choice.Choices[0])); continue; }
        var pending = game.GetPendingDecisions().FirstOrDefault(d => d.Kind != SabberStoneCore.Model.Decisions.DecisionKind.Options);
        if (pending != null)
        {
            game.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(pending.Id, pending.ControllerId,
                pending.Options.Take(Math.Max(1, pending.MinSelections)).Select(o => o.OptionId).ToArray()), out _);
            continue;
        }
        var options = game.CurrentPlayer.Options();
        var play = options.Where(t => t.PlayerTaskType != PlayerTaskType.END_TURN).ToList();
        var pick = play.Count > 0 && rnd.Next(4) != 0 ? play[rnd.Next(play.Count)] : options.First(t => t.PlayerTaskType == PlayerTaskType.END_TURN);
        game.Process(pick);
    }
    Check(game.State == State.RUNNING || game.State == State.COMPLETE, "the game plays (" + game.State + ")");
    return game.Turn;
}

void CheckOpponent(DuelsRunState s)
{
    var o = s.Opponent;
    var hero = data.Heroes.FirstOrDefault(h => h.Id == o.Hero);
    Check(hero != null && hero.Powers.Contains(o.Power) && hero.Signatures.Contains(o.Signature), "the opponent is a roster hero with its own power and signature");
    if (hero == null) return;
    var pool = new HashSet<string>(rules.Pool(hero.CardClasses, false, opponent: true).Select(c => c.Id));
    var treasures = new HashSet<string>(data.Actives.Values.SelectMany(x => x).Append(o.Signature));
    var bad = o.Deck.Where(id => !pool.Contains(id) && !treasures.Contains(id)).ToList();
    Check(bad.Count == 0, "the opponent's deck holds cards outside its pool: " + string.Join(",", bad.Take(5)));
    var counts = o.Deck.GroupBy(x => x).Where(g => !treasures.Contains(g.Key)).ToList();
    Check(counts.All(g => g.Count() <= (Cards.FromId(g.Key).Rarity == Rarity.LEGENDARY ? 1 : 2)), "the opponent's deck: a Legendary once, others at most twice");
    Check(o.Passives.Count == s.Passives.Count && o.Passives.Distinct().Count() == o.Passives.Count, $"the opponent has the player's {s.Passives.Count} passives ({o.Passives.Count})");
    int actives = o.Deck.Count(id => data.Actives.Values.Any(p => p.Contains(id)));
    Check(actives == s.Actives.Count, $"the opponent has the player's {s.Actives.Count} actives ({actives})");
    Check(o.Deck.Count == s.Deck.Count, $"the opponent's deck is the player's size ({o.Deck.Count} vs {s.Deck.Count})");
    Check(new[] { "aggro", "midrange", "control" }.Contains(o.Archetype), "the opponent has an archetype");
}

void CheckOffer(DuelsRunState s)
{
    var offer = s.OpenOffer;
    string expected = data.Schedule[s.Games - 1];
    Check(offer != null && offer.Kind == expected && offer.AfterGame == s.Games, $"after game {s.Games}: a {expected} offer ({offer?.Kind})");
    if (offer == null) return;
    Check(offer.Options.Count == 3, $"after game {s.Games}: three options ({offer.Options.Count})");
    if (offer.Kind == "bucket")
    {
        var all = offer.Options.SelectMany(o => o.Cards).ToList();
        Check(offer.Options.All(o => o.Cards.Count == data.BucketSize && !string.IsNullOrEmpty(o.Title)), "buckets of 3 cards, each titled");
        Check(all.Distinct().Count() == all.Count, "the three buckets share no card");
        var pool = new HashSet<string>(rules.Pool(data.Hero(s.Hero).CardClasses, true).Select(c => c.Id));
        Check(all.All(pool.Contains), "bucket cards are pool cards (both ban lists applied)");
        Check(all.All(id => DuelsRun.CanAdd(s.Deck, Cards.FromId(id))), "no bucket card breaks the copy limit");
    }
    else
    {
        bool passive = offer.Kind.StartsWith("passive");
        string poolName = offer.Kind.EndsWith("1") ? "pool1" : "pool2";
        var source = passive ? data.Passives : data.Actives;
        var ids = offer.Options.Select(o => o.Cards.Single()).ToList();
        Check(ids.Distinct().Count() == 3, "three different treasures");
        Check(ids.All(id => source[poolName].Contains(id) || poolName == "pool2" && source["ultra"].Contains(id)), $"the treasures are of {offer.Kind}'s pool");
        Check(!ids.Any(id => (passive ? s.Passives : s.Actives).Contains(id)), "no treasure the player holds");
    }
}

// A whole run: `results` scripts each game's outcome (W, L, T for a tie); every game is played for real first.
DuelsRunState Run(int mode, long seed, string results, int heroIndex, DuelsRecord record)
{
    var s = rules.Start(mode, seed);
    Check(s.HeroOffer.Count == 3 && s.HeroOffer.Distinct().Count() == 3, "three different heroes offered");
    rules.PickHero(s, s.HeroOffer[heroIndex % 3]);
    var powers = rules.PowerOffer(s); var sigs = rules.SignatureOffer(s);
    Check(powers.Count >= 2 && sigs.Count >= 3, "at least 2 powers and 3 signatures");
    rules.PickPower(s, powers[(int)(seed % powers.Count)]);
    rules.PickSignature(s, sigs[(int)(seed % sigs.Count)]);
    var classes = data.Hero(s.Hero).CardClasses;
    var deck = rules.DraftDeck(classes, new Random((int)seed));
    Check(rules.CheckStartingDeck(s, deck) == null, "the drafted starting deck is legal: " + rules.CheckStartingDeck(s, deck));
    Check(rules.CheckStartingDeck(s, deck.Take(14).Append(deck[0]).ToList()) != null, "a deck with a copy twice is refused");
    rules.SetStartingDeck(s, deck);
    Check(s.Deck.Count == 16 && s.Deck.Last() == s.Signature, "the starting deck is 15 cards and the signature");
    int k = 0;
    foreach (char r in results)
    {
        Check(s.Phase == DuelsPhase.PreMatch, "a game is due (" + s.Phase + ")");
        if (s.Phase != DuelsPhase.PreMatch) break;
        CheckOpponent(s);
        var plan = rules.BuildPlan(s);
        Check(plan.PlayerHeroHealth == DuelsRun.Health(data, s.Games) && plan.BossHealth == plan.PlayerHeroHealth, "plan Health 20 + 5 a game, at most 30");
        Check(plan.PlayerTreasures.SequenceEqual(s.Passives) && plan.BossTreasures.SequenceEqual(s.Opponent.Passives), "plan passives are both sides'");
        Check(plan.PlayerDeck.Count == s.Deck.Count && plan.CombinedPools && plan.TurnCap == data.TurnCap, "plan deck, pools and turn cap");
        try { PlayRandom(plan, DuelsRun.MatchSeed(s), s); }
        catch (Exception e) { failures.Add($"game {s.Games + 1} ({s.Hero} vs {s.Opponent.Hero}): {e.GetBaseException().Message}"); }
        int deckBefore = s.Deck.Count;
        rules.RecordOutcome(s, r == 'W' ? DungeonRunOutcome.Win : r == 'T' ? DungeonRunOutcome.Tie : DungeonRunOutcome.Loss, record);
        if (s.Phase == DuelsPhase.Ended) break;
        CheckOffer(s);
        var offer = s.OpenOffer;
        int pick = k++ % offer.Options.Count;
        rules.Choose(s, pick);
        int grow = offer.Kind.StartsWith("passive") ? 0 : offer.Options[pick].Cards.Count;
        Check(s.Deck.Count == deckBefore + grow, $"the deck grows by the pick ({deckBefore} -> {s.Deck.Count})");
        Check(s.Passives.Count <= data.MaxPassives && s.Actives.Count <= data.MaxActives, "at most 2 passives and 5 actives");
    }
    return s;
}

var heroic = new DuelsRecord();
var won = Run(DuelsRun.Heroic, seedBase + 1, "WWWWWWWWWWWW", 0, heroic);
Check(won.Phase == DuelsPhase.Ended && won.Wins == 12 && won.Losses == 0 && won.Games == 12, "the 12-win run ends at 12 wins");
Check(won.Passives.Count == 2 && won.Actives.Count == 4 && won.Offers.Count == 11, $"12-0: 2 passives, 4 actives, 11 offers ({won.Passives.Count}, {won.Actives.Count}, {won.Offers.Count})");
Check(heroic.Runs == 1 && heroic.BestWins == 12 && heroic.TwelveWinRuns == 1 && heroic.Last.Single().Wins == 12, "the record holds the 12-win run");
Console.WriteLine($"run 12-0: {won.Hero} with {won.Power}, deck {won.Deck.Count}, offers {string.Join(",", won.Offers.Select(o => o.Kind))}");

var casual = new DuelsRecord();
var lost = Run(DuelsRun.Casual, seedBase + 2, "LLL", 1, casual);
Check(lost.Phase == DuelsPhase.Ended && lost.Losses == 3 && lost.Wins == 0 && lost.Offers.Count == 2, "the 0-3 run ends at 3 losses after two offers");
Check(casual.Runs == 1 && casual.BestWins == 0 && casual.TwelveWinRuns == 0, "the record holds the 0-3 run");

var mixed = Run(DuelsRun.Heroic, seedBase + 3, "WLWTWWWWWWWWWW", 2, heroic);
Check(mixed.Phase == DuelsPhase.Ended && mixed.Wins == 12 && mixed.Losses == 2 && mixed.Games == 14 && mixed.Offers.Count == 13,
    $"the mixed run (a tie a loss) ends 12-2 after 13 offers ({mixed.Wins}-{mixed.Losses}, {mixed.Offers.Count})");
Check(mixed.Passives.Count == 2 && mixed.Actives.Count == 5, "12-2: 2 passives and 5 actives");
Check(heroic.Runs == 2 && heroic.Last.Count == 2, "the Heroic record counts both runs");

// The same seed gives the same run (a restart meets the same opponent and offers).
var again = rules.Start(DuelsRun.Heroic, seedBase + 1);
Check(again.HeroOffer.SequenceEqual(rules.Start(DuelsRun.Heroic, seedBase + 1).HeroOffer), "the hero offer follows the seed");

// The save.
var save = new RetailAdventureSave();
var serializer = new XmlSerializer(typeof(RetailAdventureSave));
string Write(RetailAdventureSave x) { using var w = new StringWriter(); serializer.Serialize(w, x); return w.ToString(); }
Check(!Write(save).Contains("<Duels"), "a save with no Duels run writes no Duels element");
var slot = save.DuelsFor(DuelsRun.Heroic);
slot.Record = heroic;
slot.Run = rules.Start(DuelsRun.Heroic, seedBase + 9);
string xml = Write(save);
var back = (RetailAdventureSave)serializer.Deserialize(new StringReader(xml));
Check(back.Version == 1 && back.Duels.Count == 1 && back.DuelsFor(1).Record.Runs == heroic.Runs && back.DuelsFor(1).Run.HeroOffer.SequenceEqual(slot.Run.HeroOffer),
    "a Duels record round-trips (version stays 1)");
var wonBack = (DuelsRunState)new XmlSerializer(typeof(DuelsRunState)).Deserialize(new StringReader(WriteState(won)));
static string WriteState(DuelsRunState s) { using var w = new StringWriter(); new XmlSerializer(typeof(DuelsRunState)).Serialize(w, s); return w.ToString(); }
Check(wonBack.Deck.SequenceEqual(won.Deck) && wonBack.Offers.Count == won.Offers.Count && wonBack.Phase == won.Phase, "a finished run round-trips");

// 5. The screens (plugin/DungeonRun/DuelsScreens.cs, HANDOFF 3.18): a whole run through the menu's pages and rows, as NativeDuelsUI
//    walks it, on an in-memory save; the Build Deck editor's Duels rules; Retire and Back.
{
    var slots = new RetailAdventureSave();
    var view = new DuelsView();
    long nextSeed = seedBase + 500;
    var host = new DuelsHost { Name = id => Cards.FromId(id)?.Name ?? id, Text = id => Cards.FromId(id)?.Text, Owned = id => true, EditorAvailable = true, NewSeed = () => nextSeed++ };
    DuelsPage Page() => DuelsScreens.Compose(rules, slots.DuelsFor, view, host);
    DuelsRow Find(string prefix) => Page().Rows.FirstOrDefault(r => r.Id.StartsWith(prefix, StringComparison.Ordinal) && r.Enabled);
    DuelsEffect Press(string prefix)
    {
        var row = Find(prefix);
        Check(row != null, "screens: a row " + prefix + " on " + Page().Header + " (" + string.Join(",", Page().Rows.Select(r => r.Id)) + ")");
        return row == null ? DuelsEffect.Refresh : DuelsScreens.Apply(rules, slots.DuelsFor, view, row, host);
    }
    var first = Page();
    Check(first.Rows.Count(r => r.Command == DuelsCommand.Mode) == 2 && first.Rows.Any(r => r.Command == DuelsCommand.Close), "screens: the mode choice lists Heroic, Casual and Close");
    Press("duels.mode.1");
    var run = slots.DuelsFor(1).Run;
    Check(run != null && run.Phase == DuelsPhase.PickHero && Page().Rows.Count(r => r.Command == DuelsCommand.Hero) == 3, "screens: Heroic starts a run on three heroes");
    Press("duels.hero.");
    Check(run.Phase == DuelsPhase.PickPower && Page().Rows.Count(r => r.Command == DuelsCommand.Power) == rules.PowerOffer(run).Count, "screens: the hero's powers");
    Press("duels.back");
    Check(run.Phase == DuelsPhase.PickHero && run.Hero == null, "screens: Back from the powers returns to the heroes");
    Press("duels.hero."); Press("duels.power."); Press("duels.signature.");
    Check(run.Phase == DuelsPhase.BuildDeck && Find("duels.editor") != null && Find("duels.suggest") != null, "screens: the deck step offers the editor and a suggested deck");
    Check(Press("duels.editor") == DuelsEffect.OpenEditor, "screens: Build the deck opens the editor");
    // The editor's candidates and rules: owned pool cards, one copy each, 15 cards.
    var candidates = rules.EditorCandidates(run, id => true, null, null);
    var cards = new DungeonRunEditor.EditorCards(candidates);
    Check(candidates.Count >= 15 && candidates.All(c => c.Owned == 1), "editor: the candidates are pool cards at one copy each");
    var slotsList = candidates.Take(3).Select(c => c.Id).ToList();
    Check(DuelsEditorRules.AddCode(cards, slotsList, candidates[3].Id, 15).Code == null, "editor: a new pool card adds");
    Check(DuelsEditorRules.AddCode(cards, slotsList, candidates[0].Id, 15).Code?.StartsWith("duels-copy") == true, "editor: a second copy is refused");
    string outside = Cards.All.First(c => c.Collectible && c.Type == CardType.MINION && !candidates.Any(x => x.Id == c.Id)).Id;
    Check(DuelsEditorRules.AddCode(cards, slotsList, outside, 15).Code?.StartsWith("duels-pool") == true, "editor: a card outside the pool is refused");
    Check(DuelsEditorRules.AddCode(cards, candidates.Take(15).Select(c => c.Id).ToList(), candidates[15].Id, 15).Code == "size", "editor: a 16th card is refused");
    Check(NativeDungeonRunText.BuildAddRefusal("Wisp", "duels-copy x").Contains("one copy"), "editor: the copy refusal in words");
    Check(DuelsEditorRules.DoneReasons(cards, candidates.Take(15).Select(c => c.Id).ToList(), 15).Count == 0, "editor: 15 different candidates are ready");
    var twice = candidates.Take(14).Select(c => c.Id).Append(candidates[0].Id).ToList();
    Check(DuelsEditorRules.DoneReasons(cards, twice, 15).Any(r => r.StartsWith("duels-copy")), "editor: a copy twice is not ready");
    Check(DuelsEditorRules.DoneReasons(cards, candidates.Take(9).Select(c => c.Id).ToList(), 15).Contains("size 9 of 15"), "editor: 9 cards are not ready");
    Check(rules.CheckStartingDeck(run, candidates.Take(15).Select(c => c.Id).ToList()) == null, "editor: a Done list starts the run");
    // A collection too small for the hero: no deck can be built or suggested.
    var poor = new DuelsHost { Name = host.Name, Text = host.Text, Owned = id => false, EditorAvailable = true, NewSeed = host.NewSeed };
    var poorPage = DuelsScreens.Compose(rules, slots.DuelsFor, view, poor);
    Check(poorPage.Rows.Where(r => r.Command == DuelsCommand.Editor || r.Command == DuelsCommand.Suggest).All(r => !r.Enabled) && poorPage.Lines.Any(l => l.Contains("Your collection holds 0")),
        "screens: a collection without 15 pool cards cannot build");
    Press("duels.suggest");
    Check(run.Phase == DuelsPhase.PreMatch && run.Deck.Count == 16 && run.Deck.Distinct().Count() == 16, "screens: the suggested deck starts the run (15 different cards and the signature)");
    Check(Page().Lines.Any(l => l.StartsWith("Next opponent: ")) && Find("duels.fight") != null, "screens: the next game shows its opponent and Play");
    Check(Press("duels.fight") == DuelsEffect.Fight, "screens: Play starts the game");
    Press("duels.deck");
    Check(Page().Lines.Any(l => l.StartsWith("Deck: 16 cards")) && Find("duels.deck.next") != null, "screens: the deck list pages");
    Press("duels.deck.next"); Press("duels.back");
    Check(!view.Deck && run.Phase == DuelsPhase.PreMatch, "screens: Back leaves the deck list");
    // Games as the host records them (LocalLadder -> DuelsRuntime.RecordFightOutcome), offers taken on the offer page.
    string outcomes = "WLWWLL";
    foreach (char r in outcomes)
    {
        rules.RecordOutcome(run, r == 'W' ? DungeonRunOutcome.Win : DungeonRunOutcome.Loss, slots.DuelsFor(1).Record);
        if (run.Phase == DuelsPhase.Ended) break;
        var offer = run.OpenOffer;
        var page = Page();
        Check(page.Rows.Count(x => x.Command == DuelsCommand.Take) == offer.Options.Count && page.Lines.Any(l => l.Contains("After game " + run.Games)),
            "screens: the offer after game " + run.Games + " lists its " + offer.Options.Count + " options");
        if (offer.Kind == "bucket") Check(page.Rows.Where(x => x.Command == DuelsCommand.Take).Select(x => x.Label).SequenceEqual(offer.Options.Select(o => o.Title)), "screens: buckets by their titles");
        Press("duels.take.");
        Check(run.Phase == DuelsPhase.PreMatch && offer.Picked == 0, "screens: taking an offer meets the next opponent");
    }
    Check(run.Phase == DuelsPhase.Ended && run.Losses == 3 && slots.DuelsFor(1).Record.Runs == 1, "screens: the third loss ends the run (" + run.Wins + "-" + run.Losses + ")");
    Check(Page().Rows.Select(r => r.Command).SequenceEqual(new[] { DuelsCommand.NewRun, DuelsCommand.Finish }) && Page().Lines.Any(l => l.Contains("finished 3-3")),
        "screens: the end page shows the record, New run and Done");
    Press("duels.finish");
    Check(slots.DuelsFor(1).Run == null && view.Mode == 0 && Page().Lines.Any(l => l.StartsWith("Heroic: Runs 1, best 3 wins")), "screens: Done clears the run; the mode choice shows the record");
    // Retire: before a game it is dropped uncounted, after one it counts.
    Press("duels.mode.2");
    var casualRun = slots.DuelsFor(2).Run;
    Press("duels.retire"); Press("duels.retire.yes");
    Check(slots.DuelsFor(2).Run == null && slots.DuelsFor(2).Record.Runs == 0 && view.Mode == 0, "screens: Retire before a game drops the run uncounted");
    Press("duels.mode.2"); Press("duels.hero."); Press("duels.power."); Press("duels.signature."); Press("duels.suggest");
    casualRun = slots.DuelsFor(2).Run;
    rules.RecordOutcome(casualRun, DungeonRunOutcome.Win, slots.DuelsFor(2).Record);
    Press("duels.retire");
    Check(Page().Lines.Any(l => l.Contains("1-0")), "screens: the Retire question names the record");
    Press("duels.retire.no");
    Check(casualRun.Phase == DuelsPhase.Offer, "screens: Keep playing keeps the run");
    Press("duels.retire"); Press("duels.retire.yes");
    Check(casualRun.Phase == DuelsPhase.Ended && slots.DuelsFor(2).Record.Runs == 1 && slots.DuelsFor(2).Record.Last.Single().Wins == 1, "screens: Retire after a game counts the run at 1-0");
    Check(DuelsScreens.EscapeRow(new DuelsView()).Command == DuelsCommand.Close && DuelsScreens.EscapeRow(view).Command == DuelsCommand.Back, "screens: Escape closes the mode choice, else steps back");
    // The save round-trips the menu's run.
    var xmlScreens = Write(slots);
    var backScreens = (RetailAdventureSave)serializer.Deserialize(new StringReader(xmlScreens));
    Check(backScreens.DuelsFor(1).Record.Runs == 1 && backScreens.DuelsFor(2).Run.Phase == DuelsPhase.Ended, "screens: the records round-trip");
    Console.WriteLine($"screens: {failures.Count} failures so far");
}

// Optional: games with the fair AI on both sides.
if (Env("MODE") == "fair")
{
    int n = Env("N") is string ns ? int.Parse(ns) : 1;
    var budget = new Budget(3000, 1000, 200, 4, 2, 60, 6, turnSearchSeconds: 4, turnWallSeconds: 6);
    for (int i = 0; i < n; i++)
    {
        var s = rules.Start(DuelsRun.Heroic, seedBase + 100 + i);
        rules.PickHero(s, s.HeroOffer[0]); rules.PickPower(s, rules.PowerOffer(s)[0]); rules.PickSignature(s, rules.SignatureOffer(s)[0]);
        rules.SetStartingDeck(s, rules.DraftDeck(data.Hero(s.Hero).CardClasses, new Random(i)));
        var plan = rules.BuildPlan(s);
        var pilot = DungeonRunBossPilot.Build(rules.OpponentBoss(s), plan, null, runClasses: data.Hero(s.Hero).Classes.ToArray());
        var npc = pilot.Profile.WithBudget(budget);
        var golden = new GoldenPilot(npc, pilot.Plan, null, pilot.SecretPrior);
        var cfg = new GameConfig { RandomSeed = DuelsRun.MatchSeed(s), Shuffle = true, SkipMulligan = true, History = false, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var game = new Game(cfg);
        game.StartGame();
        DungeonRunSetup.ApplyAfterStart(game, plan);
        var pp = RunPilot.Build("duels." + i, game.Player1.Hero.Card, plan.PlayerDeck.Select(c => c.Id).ToList(), budget);
        var playerGolden = new GoldenPilot(pp.Profile, pp.Plan, null, RunPilot.BossSecretPrior(plan));
        var bossSide = new FairSide(game, game.Player2.PlayerId, pilot.Deck.Style, golden, npc, "duels opponent");
        var playerSide = new FairSide(game, game.Player1.PlayerId, pp.Deck.Style, playerGolden, pp.Profile, "duels player");
        try { PlayGame.Loop(game, plan.TurnCap, bossSide.Decide, playerSide.Decide, null, actionLimit: 1500); }
        catch (Exception e) { failures.Add("fair game " + i + ": " + e.GetBaseException().Message); }
        Console.WriteLine($"fair game {i}: {s.Hero} vs {s.Opponent.Hero} ({s.Opponent.Archetype}) {game.State} turn {game.Turn} " +
            $"{(game.Player1.PlayState == PlayState.WON ? "player" : game.Player2.PlayState == PlayState.WON ? "opponent" : "-")} fallbacks {bossSide.Fallbacks}/{playerSide.Fallbacks}");
    }
}

foreach (var f in failures.Distinct().Take(40)) Console.WriteLine("FAIL " + f);
Console.WriteLine($"DUELS failed={failures.Count}");
return failures.Count == 0 ? 0 : 1;
