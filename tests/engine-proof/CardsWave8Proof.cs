using System.Collections;
using SabberStoneCore.Actions;
using System.Reflection;
using System.Text.Json;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Enums;
using SabberStoneCore.Loader;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;

// Cards wave 8 (facts/README.md, tenth exception; CardSets/Client/AddedCards.cs), added in batches: rows the card file gained, and
// rows it had as unscripted stubs (AddedCards.Wave8PriorRows) that the wave scripts. Many of those stubs are in the frozen legacy
// lists that random generation and the Dungeon Run read; the wave gate (WaveGate) keeps every Implemented filter of those readers
// seeing the stub. This proof fails when the lists and the overrides file disagree, when a wave-8 card or row is not playable, when
// the gate lets a card through (or holds one it should not), when a card the gate does not hold enters a pool or list, or when an
// earlier card's identity key moves.
internal static class CardsWave8Proof
{
    private static void Check(bool condition, string message) => EventTraceProof.Check(condition, message);

    /// <summary>Rows wave 8 added to the card file (CardFactsProof counts them): its cards less its prior rows, and its support rows.</summary>
    internal static int NewRows => AddedCards.Wave8.Count(AddedCards.IsNewRow) + AddedCards.Wave8Support.Count;

    /// <summary>Wave 8 reprint rows (none so far); a reprint of an overlay row the file already had counts too.</summary>
    internal const int ReprintCount = 0;

    /// <summary>Prior rows that are overlay rows the file already had, loaded and unplayed (none).</summary>
    private static readonly HashSet<string> OverlayPriorRows = new HashSet<string>(StringComparer.Ordinal)  { };

    internal static void Run()
    {
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var wave = AddedCards.Wave8;
        var support = AddedCards.Wave8Support;
        var prior = AddedCards.Wave8PriorRows;
        using var overrides = JsonDocument.Parse(File.ReadAllBytes("facts/generator/" + CardFacts.Meta + ".json"));
        var entry = overrides.RootElement.GetProperty("waves").EnumerateArray().Single(w => w.GetProperty("wave").GetInt32() == 8);
        Check(entry.GetProperty("approved").GetString() == "2026-12-02"
            && entry.GetProperty("ids").EnumerateArray().Select(e => e.GetString()).SequenceEqual(wave), "AddedCards.Wave8 is the overrides file's wave 8, in order");
        bool Ordinal(IReadOnlyList<string> list) => list.SequenceEqual(list.OrderBy(id => id, StringComparer.Ordinal));
        Check(Ordinal(wave) && Ordinal(support) && Ordinal(prior) && Ordinal(AddedCards.PriorRows) && prior.All(wave.Contains)
            && prior.All(AddedCards.PriorRows.Contains) && !support.Intersect(AddedCards.Ids).Any(), "the wave-8 lists are ordinal; its prior rows are its cards");
        var overlay = overrides.RootElement.GetProperty("overlay").EnumerateArray().Select(e => e.GetString()).ToHashSet(StringComparer.Ordinal);
        var rows = ClientOverlay.Data.Cards.Where(d => !d.ScopedSnapshot).ToDictionary(d => d.CardId, StringComparer.Ordinal);
        var added = wave.Where(AddedCards.IsNewRow).Concat(support).ToArray();
        Check(added.All(id => overlay.Contains(id) && rows.ContainsKey(id) && AddedCards.WaveOf(id) == 8)
            && prior.All(id => !AddedCards.IsNewRow(id) && (OverlayPriorRows.Contains(id) ? overlay.Contains(id) && rows.ContainsKey(id)
                : !overlay.Contains(id) && !rows.ContainsKey(id))),
            "every added wave-8 row is an overlay row of wave 8; every prior row is a base row the file had (or an overlay row it had)");
        foreach (string id in wave)
        {
            var card = Cards.FromId(id);
            Check(card != null && card.Collectible && card.Implemented && ReferenceEquals(Cards.FromAssetId(card.AssetId), card)
                && CardsWave2Proof.WaveFormatLegal(card) && (!AddedCards.IsNewRow(id) || !Cards.IsFormatLegal(card, FormatType.FT_STANDARD)),
                id + " is a collectible, implemented, Wild-legal card and the first card of its dbf (a prior row keeps the engine's set legality)");
        }
        foreach (string id in support)
        {
            var card = Cards.FromId(id);
            Check(card != null && !card.Collectible && card.Implemented, id + " (support row) is an implemented card that is not collectible");
        }

        Gate();
        CardsWave1Proof.Pools(wave.Concat(support).ToArray(), "cards wave 8");
        Client(wave.Concat(support).ToArray());
        Reprints(wave, rows, overrides);
        Play(wave);
        Pending();
        Mechanics();
        Keys(wave.Concat(support).ToArray());
        Console.WriteLine($"PASS cards wave 8: {wave.Count} cards ({prior.Count} prior rows, {WaveGate.Ids.Count} behind the wave gate) and "
            + $"{support.Count} support rows");
    }

    // The gate holds exactly the wave cards the frozen lists hold, all prior rows: each is implemented and reads as unscripted
    // through the gate, every other card reads as itself. The run's generation lists treat each as the unscripted stub it was.
    private static void Gate()
    {
        var frozen = new HashSet<string>(LegacyGenerationV1.Names.SelectMany(LegacyGenerationV1.Ids), StringComparer.Ordinal);
        var gated = WaveGate.Ids;
        Check(gated.SequenceEqual(AddedCards.Ids.Where(frozen.Contains).OrderBy(id => id, StringComparer.Ordinal))
            && gated.All(id => AddedCards.Wave3PriorRows.Contains(id) || AddedCards.Wave4PriorRows.Contains(id) || AddedCards.Wave5PriorRows.Contains(id) || AddedCards.Wave6PriorRows.Contains(id) || AddedCards.Wave7PriorRows.Contains(id) || AddedCards.Wave8PriorRows.Contains(id) || AddedCards.Wave9PriorRows.Contains(id) || AddedCards.Wave10PriorRows.Contains(id)) && gated.Count > 0, "the gate holds the wave cards of the frozen lists, all wave-8 prior rows: " + gated.Count);
        Check(gated.All(id => Cards.FromId(id).Implemented && !WaveGate.Implemented(Cards.FromId(id)) && WaveGate.Holds(id)),
            "each card the gate holds is implemented and reads as not implemented through the gate");
        var leaks = Cards.All.Where(c => !WaveGate.Holds(c.Id) && WaveGate.Implemented(c) != c.Implemented).Select(c => c.Id).Take(5).ToArray();
        Check(leaks.Length == 0 && !WaveGate.Holds(null) && !WaveGate.Implemented(null), "every other card reads as itself: " + string.Join(",", leaks));
        // The run's generation lists: a held card is in the generated unscripted list unless its text is keywords its tags carry,
        // as before its wave, and so in both kinds of run's exclusion list.
        var unscripted = new HashSet<string>(DungeonRunAdmission.UnscriptedGenerated(), StringComparer.Ordinal);
        var wrong = gated.Where(id => unscripted.Contains(id) == DungeonRunAdmission.PlaysFromTags(Cards.FromId(id))).ToArray();
        Check(wrong.Length == 0, "each held card is a generated unscripted card unless it plays from its tags: " + string.Join(",", wrong));
        foreach (bool catalog in new[] { false, true })
            Check(unscripted.Where(gated.Contains).All(DungeonRunAdmission.GeneratedRejects(catalog).Contains),
                "the held unscripted cards stay in the run's exclusion list (catalog run " + catalog + ")");
        Console.WriteLine($"PASS cards wave 8 gate: {gated.Count} cards held, {unscripted.Count(gated.Contains)} of them in the run's exclusion lists as unscripted");
    }

    // The client's lists: the collection, packs and Arena (LocalCardCatalog.ActivePoolIds), the premium collection and the two
    // sideboard owners hold no wave-8 card.
    private static void Client(IReadOnlyCollection<string> all)
    {
        var active = new HashSet<string>(LocalCardCatalog.ActivePoolIds(), StringComparer.Ordinal);
        Check(!all.Any(active.Contains), "no wave-8 card in the active pool (collection, packs, Arena draft)");
        Check(!all.Any(CardsWave2Proof.PremiumOutsideClassic), "no wave-8 card in the premium collection (Classic printings aside)");
        foreach (string owner in new[] { "JAIL_397", "JAIL_831" })
            Check(!all.Any(id => LocalDecks.SideboardEligible(owner, id)), "no wave-8 card in a sideboard of " + owner);
        Console.WriteLine("PASS cards wave 8 client lists: active pool, premium collection, sideboards");
    }

    // A wave-8 reprint row has its original's whole behaviour and identity; a Choose One reprint with no option rows of its own
    // offers its original's options (ChooseOneOptions).
    private static void Reprints(IReadOnlyList<string> wave, Dictionary<string, ClientOverlay.Definition> rows, JsonDocument overrides)
    {
        var reprintOf = overrides.RootElement.GetProperty("reprintOf").EnumerateObject().Where(p => AddedCards.WaveOf(p.Name) == 8)
            .ToDictionary(p => p.Name, p => p.Value.GetString(), StringComparer.Ordinal);
        int count = 0;
        foreach (string id in wave.Where(id => AddedCards.IsNewRow(id) || OverlayPriorRows.Contains(id)))
        {
            string originalId = rows[id].OriginalId;
            Check(originalId == reprintOf.GetValueOrDefault(id), id + ": its row's originalId is the one reprintOf names");
            if (originalId == null) continue;
            count++;
            Card card = Cards.FromId(id), original = Cards.FromId(originalId);
            Check(SabberStoneCore.CardSets.Client.Reprints.ByDbfId.GetValueOrDefault(card.AssetId) == original.AssetId
                && ReferenceEquals(card.Power, original.Power) && card.Identity == original.Identity
                && card.PlayRequirements.OrderBy(t => t.Key).SequenceEqual(original.PlayRequirements.OrderBy(t => t.Key)), id + " reprints " + originalId);
            // A reprint keeps its own row's spell school and race (a Classic-format copy has none where the original has one).
            Check(card[GameTag.SPELL_SCHOOL] == rows[id].Tags.GetValueOrDefault("1635") && card[GameTag.CARDRACE] == rows[id].Tags.GetValueOrDefault("200"),
                id + " keeps its own spell school and race");
            if (card.ChooseOne)
                Check(card[GameTag.CHOOSE_ONE] == 1 && ChooseOneOptions.Resolve(card).Select(c => c?.Id).SequenceEqual(ChooseOneOptions.Resolve(original).Select(c => c?.Id))
                    && ChooseOneOptions.Resolve(card).All(c => c != null && c.Implemented), id + " offers the options of " + originalId);
        }
        Check(count == ReprintCount && reprintOf.Count == ReprintCount, count + " wave-8 reprints, " + reprintOf.Count + " in reprintOf");
        Console.WriteLine($"PASS cards wave 8 reprints: {count} share their originals' behaviour and identity");
    }

    // Every wave-8 card plays through the Core reprint scenario (boards, targets, follow-up spells, four turns). A card that asks for
    // a choice (Discover, Choose One, Siamat's picks) is played instead in a short match with a Dragon in hand, a Demon and a minion on each
    // side, each Choose One option in turn and the first offer of every choice taken, and the turn ended. Option rows play through
    // their cards.
    private static void Play(IReadOnlyCollection<string> all)
    {
        var errors = new List<string>();
        int chosen = 0;
        foreach (string id in all.Where(id => AddedCards.Wave8.Contains(id)))
        {
            var card = Cards.FromId(id);
            string history;
            try { history = CoreReprintsProof.Scenario(card, 1); } catch (Exception error) { history = "error: " + error.GetBaseException().Message; }
            if (!history.StartsWith("error: ", StringComparison.Ordinal) && !card.ChooseOne) continue;
            foreach (int option in card.ChooseOne ? new[] { 1, 2 } : new[] { 0 })
            {
                try { Choices(id, option, extraFoe: true); chosen++; }
                catch (Exception error) { errors.Add(id + (option == 0 ? "" : " option " + option) + ": " + error.GetBaseException().Message
                    + (history.StartsWith("error: ", StringComparison.Ordinal) ? " (scenario: " + history + ")" : "")); }
            }
        }
        Check(errors.Count == 0, errors.Count + " wave-8 cards do not play:\n" + string.Join("\n", errors));
        Console.WriteLine($"PASS cards wave 8 play: {AddedCards.Wave8.Count} cards play ({chosen} plays answer a choice)");
    }

    private static void Choices(string id, int option, Action<Game, Controller> atChoice = null, bool extraFoe = false)
    {
        var game = Wave2Play.New();
        var player = game.Player1;
        Wave2Play.Summon(player, "CS2_182");
        Wave2Play.Summon(player, "CS2_172"); // a Beast: Fresh Scent (YOD_005) needs one to target
        Wave2Play.Summon(player, "EX1_306"); // a Demon: Soul Split (BT_488) needs one to target
        Wave2Play.Summon(player, "RLK_070t"); // an Undead: Dark Transformation (RLK_057) needs one to target
        Wave2Play.Summon(player, "CS2_101t"); // a Silver Hand Recruit: Promotion (REV_842) needs one to target
        Wave2Play.Summon(player, "GVG_085"); // a Divine Shield Mech: Spotlight (ETC_320), Wreck'em and Deck'em (TOY_603)
        player.BoardZone[0].Damage = 1; // a damaged minion: Shield of Honor (SCH_524)
        var foe = Wave2Play.Summon(game.Player2, "CS2_182");
        foe.Damage = 1; // a damaged enemy minion: Blast Charge (WW_380)
        if (extraFoe) Wave2Play.Summon(game.Player2, "CS2_182");
        Core2026Proof.Add(player, "EX1_043");
        var source = Core2026Proof.Add(player, id);
        player.BaseMana = 10; player.UsedMana = 0;
        player.TemporaryMana = Math.Max(0, Cards.FromId(id).Cost - 10); // a card above 10 Mana (Ur'zul Giant)
        var task = player.Options().Where(t => t.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.PLAY_CARD
            && t.Source?.Id == source.Id && (option == 0 || t.ChooseOne == option)).OrderBy(t => t.Target?.Id == foe.Id ? 0 : 1).FirstOrDefault();
        Check(task != null && game.Process(task), "legal play of " + id);
        bool snapshotted = false;
        for (int i = 0; i < 4; i++)
        {
            if (atChoice != null && !snapshotted && player.Choice != null) { snapshotted = true; atChoice(game, player); }
            // A decision battlecry (a suspended effect) is answered through the decision interface, a classic choice by ChooseTask;
            // the turn's own options are always pending.
            var pending = game.GetPendingDecisions().FirstOrDefault(d => d.Kind != SabberStoneCore.Model.Decisions.DecisionKind.Options);
            if (pending != null)
                Check(game.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(pending.Id, pending.ControllerId,
                    pending.Options.Take(Math.Max(1, pending.MinSelections)).Select(o => o.OptionId).ToArray()), out var error), "decision answered: " + error);
            else if (player.Choice != null)
                Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(player, player.Choice.Choices[0])), "choice answered");
            else break;
        }
        Check(player.Choice == null && game.GetPendingDecisions().All(d => d.Kind == SabberStoneCore.Model.Decisions.DecisionKind.Options), "no choice left: " + player.Choice?.ChoiceType + " "
            + string.Join(",", game.GetPendingDecisions().Select(d => d.Kind + "/" + d.ControllerId + "/" + d.Options.Count)));
        Wave2Play.End(game);
    }

    // A game can be saved while a wave-8 choice is pending, and the saved game, a clone and the game itself resolve it the same way:
    // the two shared Discover helpers (DiscoverToHand, DiscoverFromDeck) and the follow-ups that carry entity ids (School Teacher
    // TSC_052, Fracking WW_092, Rockets DED_525's chain, the two-round Discover GDB_479).
    private static readonly string[] PendingCards =
    {
    };
    private static readonly HashSet<string> NeedsSetup = new HashSet<string>(StringComparer.Ordinal);

    private static void Pending()
    {
        int seen = 0;
        foreach (string id in PendingCards)
        {
            bool pending = false;
            try
            {
                Choices(id, 0, (game, player) => { pending = true; SnapshotWhilePending(id, game, player); }, extraFoe: true);
            }
            catch (Exception error) { Check(false, id + " pending-choice snapshot: " + error.GetBaseException().Message); }
            Check(pending || NeedsSetup.Contains(id), id + " asks a choice in the proof's setup");
            if (pending) seen++;
        }
        Console.WriteLine($"PASS cards wave 8 pending choices: {seen} cards saved, loaded and cloned while a choice was pending");
    }

    private static string Outcome(Controller p) => $"{p.HandZone.Count}/{p.BoardZone.Count}/{p.DeckZone.Count}/{p.Opponent.BoardZone.Count}/{p.Opponent.DeckZone.Count}/"
        + $"{p.Hero.Armor}/{p.Opponent.Hero.Health}/{p.Choice?.Choices.Count}/{string.Join(",", p.HandZone.Select(c => c.Card.Id))}";

    private static void SnapshotWhilePending(string id, Game game, Controller player)
    {
        byte[] before = game.SaveSnapshot(); // refused for a follow-up the snapshot cannot name
        var loaded = Game.LoadSnapshot(before);
        var clone = game.CloneExact();
        Check(loaded.Player1.Choice != null && clone.Player1.Choice != null && loaded.Player1.Choice.Choices.SequenceEqual(player.Choice.Choices),
            id + ": the choice is pending in the loaded game and the clone");
        string loadedOutcome = null, cloneOutcome = null;
        foreach (var copy in new[] { loaded, clone })
        {
            var p = copy.Player1;
            Check(copy.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(p, p.Choice.Choices[0])), id + ": the choice is answered");
            if (copy == loaded) loadedOutcome = Outcome(p); else cloneOutcome = Outcome(p);
        }
        Check(loadedOutcome == cloneOutcome, id + ": the loaded game and the clone resolve the choice alike: " + loadedOutcome + " vs " + cloneOutcome);
        Check(before.SequenceEqual(game.SaveSnapshot()), id + ": answering a copy leaves the original game untouched");
    }


    private static void Pick(Game game, Controller player, string id)
    {
        Check(player.Choice != null, "a choice is pending");
        var entity = player.Choice.Choices.Select(i => game.IdEntityDic[i]).First(e => e.Card.Id == id);
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(player, entity.Id)), "choice " + id + " answered");
    }

    private static Game Started(int seed, IEnumerable<string> deck1, IEnumerable<string> deck2, bool history = false, CardClass c1 = CardClass.MAGE, CardClass c2 = CardClass.MAGE) =>
        new Game(new SabberStoneCore.Config.GameConfig
        {
            RandomSeed = seed, StartPlayer = 1, Shuffle = false, SkipMulligan = true, History = history, Logging = false, FormatType = FormatType.FT_WILD,
            Player1HeroClass = c1, Player2HeroClass = c2,
            Player1Deck = deck1.Select(Cards.FromId).ToList(), Player2Deck = deck2.Select(Cards.FromId).ToList()
        });

    private static readonly string[] Yetis = Enumerable.Repeat("CS2_182", 30).ToArray();

    /// <summary>Zayle: a player holding him starts with one of the five EVIL decks and its class's standard hero.</summary>
    // ------------------------------------------------------------------------------------------------ mechanics (batch X1)
    /// <summary>Answers the pending decision (not the turn's options) with the first option the filter accepts.</summary>
    private static void Answer(Game game, Func<IPlayable, bool> pick, string label)
    {
        var pending = game.GetPendingDecisions().FirstOrDefault(d => d.Kind != SabberStoneCore.Model.Decisions.DecisionKind.Options);
        Check(pending != null, label + ": a decision is pending");
        var option = pending.Options.FirstOrDefault(o => game.IdEntityDic.TryGetValue(o.EntityId, out var e) && pick(e));
        Check(option != null, label + ": the wanted option is offered");
        Check(game.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(pending.Id, pending.ControllerId, new[] { option.OptionId }), out var error),
            label + ": answered " + error);
    }

    private static bool NoDecision(Game game) => game.GetPendingDecisions().All(d => d.Kind == SabberStoneCore.Model.Decisions.DecisionKind.Options);

    /// <summary>Razorscale: cards in both hands cost at least (2) while it is in play; a dearer card keeps its Cost; Silence ends it.</summary>
    private static void Razorscale()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1; var p2 = game.Player2;
        var coin = Core2026Proof.Add(p1, "GAME_005"); var wisp = Core2026Proof.Add(p2, "CS2_231"); var yeti = Core2026Proof.Add(p1, "CS2_182");
        Check(coin.Cost == 0 && wisp.Cost == 0, "before Razorscale: The Coin and Wisp cost (0)");
        // The client reads COST tags: the floor's start and end are published (Wave8Rules.PublishCostFloor).
        int mark = game.PowerHistory.Full.Count;
        int Shown(IPlayable card) => game.PowerHistory.Full.Skip(mark).OfType<SabberStoneCore.Kettle.PowerHistoryTagChange>()
            .LastOrDefault(t => t.EntityId == card.Id && t.Tag == GameTag.COST)?.Value ?? -1;
        var razor = Wave2Play.Summon(p1, "TTN_924");
        game.AuraUpdate();
        Check(coin.Cost == 2 && wisp.Cost == 2 && yeti.Cost == 4, "Razorscale: The Coin and the opponent's Wisp cost (2), a Yeti (4): " + coin.Cost + "/" + wisp.Cost + "/" + yeti.Cost);
        Check(Shown(coin) == 2 && Shown(wisp) == 2 && Shown(yeti) == -1, "the client is told The Coin and the Wisp cost (2), the Yeti nothing");
        var later = Core2026Proof.Add(p1, "CS2_231"); game.AuraUpdate();
        Check(later.Cost == 2 && Shown(later) == 2, "a card drawn while Razorscale is in play costs (2), and the client is told");
        var copies = new[] { game.CloneExact(history: true), Game.LoadSnapshot(game.SaveSnapshot()) };
        Check(copies.All(g => g.IdEntityDic[coin.Id].Cost == 2), "the floor survives a clone and a snapshot");
        Wave2Play.Play(game, p1, "CS2_203", razor); // Ironbeak Owl: Silence
        game.AuraUpdate();
        Check(coin.Cost == 0 && wisp.Cost == 0 && Shown(coin) == 0 && Shown(wisp) == 0, "silenced Razorscale: (0) again, and the client is told");
    }

    /// <summary>Chaotic Consumption: the friendly target and the chosen enemy minion are destroyed; it needs an enemy minion.</summary>
    private static void ChaoticConsumption()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        var mine = Wave2Play.Summon(p1, "CS2_182");
        var spell = Core2026Proof.Add(p1, "TTN_932");
        Check(!Wave2Play.CanTarget(p1, spell, mine), "no enemy minion: Chaotic Consumption cannot be played");
        var foe1 = Wave2Play.Summon(game.Player2, "CS2_182"); var foe2 = Wave2Play.Summon(game.Player2, "CS2_172");
        Check(!Wave2Play.CanTarget(p1, spell, foe1), "the first target is friendly");
        Wave2Play.PlayHeld(game, p1, spell, mine);
        Answer(game, e => e.Id == foe2.Id, "Chaotic Consumption");
        Check(mine.Zone.Type == Zone.GRAVEYARD && foe2.Zone.Type == Zone.GRAVEYARD && foe1.Zone.Type == Zone.PLAY && NoDecision(game),
            "Chaotic Consumption destroys the friendly minion and the chosen enemy minion");
    }

    /// <summary>Fight Over Me: the first chosen enemy minion attacks the second; a copy of each that died goes to the hand.</summary>
    private static void FightOverMe()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        var yeti = Wave2Play.Summon(game.Player2, "CS2_182"); // 4/5
        var raptor = Wave2Play.Summon(game.Player2, "CS2_172"); // 3/2
        var spell = Core2026Proof.Add(p1, "ETC_316");
        Wave2Play.PlayHeld(game, p1, spell, yeti);
        // The saved game, a clone and the game resolve the pending pick alike.
        var loaded = Game.LoadSnapshot(game.SaveSnapshot());
        foreach (var g in new[] { game, loaded })
        {
            Answer(g, e => e.Id == raptor.Id, "Fight Over Me");
            var p = g.Player1;
            Check(g.IdEntityDic[raptor.Id].Zone.Type == Zone.GRAVEYARD && g.IdEntityDic[yeti.Id] is Minion y && y.Zone.Type == Zone.PLAY && y.Health == 2
                && p.HandZone.Count == 1 && p.HandZone[0].Card.Id == "CS2_172", "Fight Over Me: the Yeti attacks the Raptor, the Raptor dies and its copy is added");
        }
        var lone = Wave2Play.New();
        var single = Wave2Play.Summon(lone.Player2, "CS2_182");
        var held = Core2026Proof.Add(lone.Player1, "ETC_316");
        Check(!Wave2Play.CanTarget(lone.Player1, held, single), "one enemy minion: Fight Over Me cannot be played");
    }

    /// <summary>Starlight Whelp: a card of the starting hand (recorded after the mulligan) is added; without a whelp in a deck nothing is recorded.</summary>
    private static void StarlightWhelp()
    {
        var deck = Enumerable.Repeat("CS2_172", 26).Concat(new[] { "TTN_718", "CS2_231", "CS2_182", "CS2_120" }).ToArray();
        var game = Started(5, deck, Yetis);
        game.StartGame();
        var opening = TurnQueueRules.StartingHand(game.Player1).Select(c => c.Id).ToArray();
        Check(opening.Length == 3, "the starting hand of player 1 is recorded: " + opening.Length);
        Check(TurnQueueRules.StartingHand(game.Player2).Length == 5, "and of player 2 (with The Coin): " + TurnQueueRules.StartingHand(game.Player2).Length);
        var p1 = game.Player1;
        int before = p1.HandZone.Count;
        var whelp = Core2026Proof.Add(p1, "TTN_718");
        p1.BaseMana = 10; p1.UsedMana = 0;
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.PlayCardTask.Any(p1, whelp)), "Starlight Whelp played");
        Check(p1.HandZone.Count == before + 1 && opening.Contains(p1.HandZone.Last().Card.Id), "Starlight Whelp adds a card of the starting hand");
        var plain = Started(5, Yetis, Yetis);
        plain.StartGame();
        Check(TurnQueueRules.StartingHand(plain.Player1).Length == 0, "no Starlight Whelp in a deck: no starting hand is recorded");
    }

    /// <summary>Kologarn: an attacked minion goes to its controller's hand (no combat), is remembered through a play and a return
    /// to the hand, and goes back to the opponent's hand when Kologarn dies.</summary>
    private static void Kologarn()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1; var p2 = game.Player2;
        var kolo = Wave2Play.Summon(p1, "TTN_330");
        var foe = Wave2Play.Summon(p2, "CS2_182");
        Core2026Proof.Attack(game, kolo, foe);
        Check(kolo.Health == 10 && foe.Zone == p1.HandZone && foe.Controller == p1 && foe[Wave8Rules.StolenBy] == kolo.Id,
            "Kologarn: the attacked Yeti is in Kologarn's controller's hand, no damage dealt");
        Wave2Play.PlayHeld(game, p1, foe);
        Check(foe.Zone == p1.BoardZone && foe[Wave8Rules.StolenBy] == kolo.Id, "played, the stolen Yeti is still remembered");
        Generic.ReturnToHandBlock.Invoke(p1, (Minion)foe);
        Check(foe.Zone == p1.HandZone && foe[Wave8Rules.StolenBy] == kolo.Id, "returned to the hand, it is still remembered");
        var own = Core2026Proof.Add(p1, "CS2_172");
        var copies = new[] { game.CloneExact(history: true), Game.LoadSnapshot(game.SaveSnapshot()) };
        foreach (var g in new[] { game }.Concat(copies))
        {
            Core2026Proof.Kill(g, (Minion)g.IdEntityDic[kolo.Id]);
            var moved = g.IdEntityDic[foe.Id];
            Check(moved.Zone == g.Player2.HandZone && moved.Controller == g.Player2 && moved[Wave8Rules.StolenBy] == 0
                && g.IdEntityDic[own.Id].Zone == g.Player1.HandZone, "Kologarn's Deathrattle moves the stolen Yeti to the opponent's hand, and only it");
        }
    }

    /// <summary>Mixologist: two picks among the nine 1-Cost ingredients make Mixologist's Special with both effects.</summary>
    private static void Mixologist()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        Wave2Play.Play(game, p1, "VAC_523");
        Answer(game, e => true, "Mixologist first pick");
        Answer(game, e => true, "Mixologist second pick");
        Check(NoDecision(game) && p1.HandZone.Count == 1 && p1.HandZone[0].Card.Id == "VAC_523t" && p1.HandZone[0].Card.Cost == 1
            && p1.HandZone[0].Card[GameTag.MODULAR_ENTITY_PART_1] != 0 && p1.HandZone[0].Card[GameTag.MODULAR_ENTITY_PART_2] != 0, "Mixologist's Special in the hand with two ingredients");
        // A known pair: Stonescale Oil (4 Armor) and Kingsblood (draw a card), played after a save and load.
        var made = Entity.FromCard(p1, GeneratedDefinitionRules.Potion(Cards.FromId("CFM_621t3"), Cards.FromId("CFM_621t8"), "VAC_523t"));
        Generic.AddHandPhase.Invoke(p1, made);
        foreach (var g in new[] { game, Game.LoadSnapshot(game.SaveSnapshot()), game.CloneExact(history: true) })
        {
            var p = g.Player1; int hand = p.HandZone.Count, deck = p.DeckZone.Count, armor = p.Hero.Armor;
            Wave2Play.PlayHeld(g, p, g.IdEntityDic[made.Id]);
            Check(p.Hero.Armor == armor + 4 && p.DeckZone.Count == deck - 1, "the potion gains 4 Armor and draws a card");
        }
        var heart = Entity.FromCard(p1, GeneratedDefinitionRules.Potion(Cards.FromId("CFM_621t2"), Cards.FromId("CFM_621t3"), "VAC_523t"));
        Check(heart.Card.MustHaveTargetToPlay || heart.Card.PlayRequirements.ContainsKey(PlayReq.REQ_TARGET_TO_PLAY), "a Heart of Fire potion needs a target");
    }

    /// <summary>Kazakus, Golem Shaper: with no 4-Cost card in the deck, a Golem of the chosen Cost, keyword and effect goes to the hand.</summary>
    private static void GolemShaper()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        Wave2Play.Play(game, p1, "BAR_079");
        Check(NoDecision(game) && p1.HandZone.Count == 0, "Yetis (4-Cost) in the deck: no Golem");
        foreach (var card in p1.DeckZone.ToArray()) { p1.DeckZone.Remove(card); p1.SetasideZone.Add(card); }
        for (int i = 0; i < 5; i++) Generic.ShuffleIntoDeck(p1, null, Entity.FromCard(p1, Cards.FromId("CS2_172")));
        Wave2Play.Play(game, p1, "BAR_079");
        Answer(game, e => e.Card.Id == "BAR_079_m3", "Golem Cost");
        Answer(game, e => true, "Golem keyword");
        var effects = game.GetPendingDecisions().First(d => d.Kind != SabberStoneCore.Model.Decisions.DecisionKind.Options).Options
            .Select(o => game.IdEntityDic[o.EntityId].Card.Id).ToArray();
        Check(effects.Length == 3 && effects.All(id => new[] { "bar_079t10c", "BAR_079t11", "BAR_079t12c", "BAR_079t13c", "BAR_079t14c", "BAR_079t15c" }.Contains(id)),
            "the third choice offers three effects of the Superior Golem: " + string.Join(",", effects));
        Answer(game, e => true, "Golem effect");
        Check(NoDecision(game) && p1.HandZone.Count == 1, "a Golem in the hand");
        var golem = p1.HandZone[0];
        Check(golem.Card.Id == "BAR_079_m3" && golem.Card.ATK == 10 && golem.Card.Health == 10 && golem.Cost == 10
            && new[] { GameTag.RUSH, GameTag.TAUNT, GameTag.DIVINE_SHIELD, GameTag.LIFESTEAL, GameTag.STEALTH, GameTag.POISONOUS }.Count(t => golem.Card[t] != 0) == 1,
            "the Superior Golem: 10 Mana 10/10 with one keyword");
        // A known Golem: Lesser, Taunt, Firebloom (3 damage to a random enemy minion), played after a save and load.
        var lesser = Entity.FromCard(p1, GeneratedDefinitionRules.Golem(Cards.FromId("BAR_079_m1"), Cards.FromId("BAR_079t5"), Cards.FromId("BAR_079t13")));
        Generic.AddHandPhase.Invoke(p1, lesser);
        var foe = Wave2Play.Summon(game.Player2, "CS2_182");
        foreach (var g in new[] { Game.LoadSnapshot(game.SaveSnapshot()), game.CloneExact(history: true), game })
        {
            var p = g.Player1;
            Wave2Play.PlayHeld(g, p, g.IdEntityDic[lesser.Id]);
            var m = (Minion)g.IdEntityDic[lesser.Id];
            Check(m.Zone == p.BoardZone && m.HasTaunt && m.AttackDamage == 1 && ((Minion)g.IdEntityDic[foe.Id]).Health == 2,
                "the Lesser Golem: a 1/1 Taunt whose Battlecry deals 3 damage to the enemy Yeti");
        }
        var mage = Entity.FromCard(p1, GeneratedDefinitionRules.Golem(Cards.FromId("BAR_079_m2"), Cards.FromId("BAR_079t9"), Cards.FromId("BAR_079t14b")));
        Check(mage.Card.SpellPower == 2 && mage.Card[GameTag.POISONOUS] == 1 && mage.Card[GameTag.BATTLECRY] == 0, "Mageroyal: Spell Damage +2, no Battlecry");
    }

    // ------------------------------------------------------------------------------------------------ mechanics (batch X2)
    /// <summary>Celestial Aura: the only minion is set to 10/10 once (damage kept), loses it with a second minion, gets it again
    /// when alone again, and loses it when the Aura ends after three of its owner's turns.</summary>
    private static void CelestialAura()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        var yeti = Wave2Play.Summon(p1, "CS2_182");
        yeti.Damage = 2;
        Wave2Play.Play(game, p1, "GDB_140");
        bool Marked(Minion m) => m.AppliedEnchantments != null && m.AppliedEnchantments.Any(e => e.Card.Id == Wave8Rules.Celestial);
        Check(yeti.AttackDamage == 10 && yeti.BaseHealth == 10 && yeti.Health == 8 && Marked(yeti), "Celestial Aura: the damaged Yeti is a 10/8 of 10 Health: "
            + yeti.AttackDamage + "/" + yeti.Health);
        var copies = new[] { game.CloneExact(history: true), Game.LoadSnapshot(game.SaveSnapshot()) };
        var raptor = Wave2Play.Summon(p1, "CS2_172");
        game.AuraUpdate();
        Check(yeti.AttackDamage == 4 && yeti.BaseHealth == 5 && yeti.Health == 3 && !Marked(yeti), "a second minion: the Yeti is a damaged 4/5 again");
        foreach (var g in copies)
        {
            var y = (Minion)g.IdEntityDic[yeti.Id];
            Check(y.AttackDamage == 10 && y.Health == 8 && g.Player1[Wave8Rules.CelestialTarget] == yeti.Id, "the 10/10 survives a clone and a snapshot");
            Wave2Play.Summon(g.Player1, "CS2_172"); g.AuraUpdate();
            Check(y.AttackDamage == 4 && y.Health == 3, "a copy reverts the Yeti alike");
        }
        Core2026Proof.Kill(game, raptor);
        Check(yeti.AttackDamage == 10 && yeti.Health == 8, "alone again: 10/10 again");
        Generic.AddEnchantmentBlock(game, Cards.FromId("CS2_087e"), yeti, yeti); // Blessing of Might: +3 Attack
        var wisp = Wave2Play.Summon(p1, "CS2_231"); game.AuraUpdate();
        Check(yeti.AttackDamage == 7 && yeti.Health == 3, "a buff after the set stays when the 10/10 ends: " + yeti.AttackDamage);
        Core2026Proof.Kill(game, wisp);
        for (int i = 0; i < 4; i++) Wave2Play.End(game);
        Check(yeti.AttackDamage == 10, "alone again, the Yeti is set to 10/10 again (over the buff); two turns later the Aura still holds: " + yeti.AttackDamage);
        Wave2Play.End(game); // the third end of its owner's turn
        game.AuraUpdate();
        Check(yeti.AttackDamage == 7 && !Marked(yeti) && p1[Wave8Rules.CelestialTarget] == 0, "the Aura ends after three turns: the Yeti is no longer 10/10");
    }

    /// <summary>Pro Gamer: your pick stays on the Pro Gamer; at the start of the opponent's turn the opponent picks, the winner
    /// draws two cards, a tie does nothing; a Pro Gamer that left play asks nothing.</summary>
    private static void ProGamer()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1; var p2 = game.Player2;
        var gamer = Wave2Play.Play(game, p1, "MIS_916");
        Answer(game, e => e.Card.Id == "MIS_916a", "Pro Gamer: Rock");
        var mark = gamer.AppliedEnchantments?.FirstOrDefault(e => e.Card.Id == Wave8Rules.RoshamboMark);
        Check(mark != null && mark[GameTag.TAG_SCRIPT_DATA_NUM_1] == 1 && NoDecision(game), "Pro Gamer keeps Rock");
        Wave2Play.End(game);
        Check(p2.Choice != null && p2.Choice.Choices.Select(id => game.IdEntityDic[id].Card.Id).SequenceEqual(Wave8Rules.Roshambo), "the opponent chooses at the start of the turn");
        var copies = new[] { game.CloneExact(history: true), Game.LoadSnapshot(game.SaveSnapshot()) };
        void Choose(Game g, string id, string label)
        {
            var p = g.Player2;
            int h1 = g.Player1.HandZone.Count, h2 = p.HandZone.Count;
            Pick(g, p, id);
            int win = id == "MIS_916c" ? 1 : id == "MIS_916b" ? 2 : 0;
            Check(g.Player1.HandZone.Count == h1 + (win == 1 ? 2 : 0) && p.HandZone.Count == h2 + (win == 2 ? 2 : 0) && p.Choice == null
                && !g.IdEntityDic[gamer.Id].AppliedEnchantments.Any(e => e.Card.Id == Wave8Rules.RoshamboMark), label);
        }
        Choose(game, "MIS_916c", "Rock beats Scissors: the Pro Gamer player draws two");
        Choose(copies[0], "MIS_916b", "Paper beats Rock: the opponent draws two (a clone)");
        Choose(copies[1], "MIS_916a", "Rock against Rock: nothing (a snapshot)");
        var gone = Wave2Play.New();
        var dead = Wave2Play.Play(gone, gone.Player1, "MIS_916");
        Answer(gone, e => e.Card.Id == "MIS_916b", "Pro Gamer: Paper");
        Core2026Proof.Kill(gone, (Minion)dead);
        Wave2Play.End(gone);
        Check(gone.Player2.Choice == null, "the Pro Gamer died before the opponent's turn: no game");
    }

    /// <summary>Grunty: four random Murlocs are summoned and each, left to right, attacks the enemy minion the player picks.</summary>
    private static void Grunty()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        var ogres = Enumerable.Range(0, 3).Select(_ => Wave2Play.Summon(game.Player2, "CS2_200")).ToArray(); // 6/7
        var grunty = Wave2Play.Play(game, p1, "SC_013");
        var murlocs = p1.BoardZone.Where(m => m.Id != grunty.Id).ToArray();
        Check(murlocs.Length == 4 && murlocs.All(m => m.Card.IsRace(Race.MURLOC)) && p1.Choice != null
            && p1.Choice.Choices.OrderBy(i => i).SequenceEqual(ogres.Select(o => o.Id).OrderBy(i => i)), "Grunty summons four Murlocs and asks for an enemy minion");
        Wave2Play.RoundTrip(game, "Grunty's picks", g =>
        {
            int picks = 0;
            while (g.Player1.Choice != null && picks < 8)
            {
                Check(g.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(g.Player1, g.Player1.Choice.Choices.Last())), "Grunty pick");
                picks++;
            }
            Check(picks <= 4 && murlocs.All(m => g.IdEntityDic[m.Id] is Minion x && (x.Zone.Type == Zone.GRAVEYARD || x.NumAttacksThisTurn > 0)),
                "each Murloc attacked a picked enemy minion: " + picks + " picks");
        });
    }

    /// <summary>Repackage: all minions leave the game (no Deathrattle) into a box shuffled into the opponent's deck; playing the box
    /// adds them to its player's hand, in order.</summary>
    private static void Repackage()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1; var p2 = game.Player2;
        var yeti = Wave2Play.Summon(p1, "CS2_182"); var raptor = Wave2Play.Summon(p1, "CS2_172"); var egg = Wave2Play.Summon(p2, "FP1_007");
        Generic.AddEnchantmentBlock(game, Cards.FromId("CS2_087e"), yeti, yeti);
        int deck = p2.DeckZone.Count;
        Wave2Play.Play(game, p1, "TOY_879");
        var box = p2.DeckZone.FirstOrDefault(c => c.Card.Id == "TOY_879t");
        Check(p1.BoardZone.Count == 0 && p2.BoardZone.Count == 0 && p2.DeckZone.Count == deck + 1 && box != null && box[GameTag.TAG_SCRIPT_DATA_NUM_1] == 3
            && egg[Wave8Rules.BoxedIn] == box.Id, "Repackage: three minions in the box, no Deathrattle, the box in the opponent's deck");
        Wave2Play.End(game);
        Wave2Play.RoundTrip(game, "Repackaged Box", g =>
        {
            var p = g.Player2;
            var held = g.IdEntityDic[box.Id];
            if (held.Zone != p.HandZone) held = Generic.Draw(p, held);
            Wave2Play.PlayHeld(g, p, held);
            var added = p.HandZone.Skip(p.HandZone.Count - 3).Select(c => c.Card.Id).ToArray();
            Check(added.SequenceEqual(new[] { "CS2_182", "CS2_172", "FP1_007" }) && p.HandZone.All(c => c.Controller == p)
                && ((Minion)g.IdEntityDic[yeti.Id]).AttackDamage == 4 && g.IdEntityDic[yeti.Id][Wave8Rules.BoxedIn] == 0,
                "the box adds the three minions, reset, to its player's hand in order: " + string.Join(",", added));
        });
    }

    /// <summary>Fool's Gold: a Golden Pirate and a Golden Elemental, each of a class other than the hero's.</summary>
    private static void FoolsGold()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        Wave2Play.Play(game, p1, "DEEP_022");
        var got = p1.HandZone.ToArray();
        Check(got.Length == 2 && got[0].Card.IsRace(Race.PIRATE) && got[1].Card.IsRace(Race.ELEMENTAL)
            && got.All(c => c[GameTag.PREMIUM] == 1 && c.Card.Class != CardClass.MAGE && c.Card.Class != CardClass.NEUTRAL),
            "Fool's Gold: a Golden Pirate and Elemental of other classes: " + string.Join(",", got.Select(c => c.Card.Id)));
    }

    /// <summary>Kil'jaeden: the deck is removed (not destroyed) for 30 random Demons that refill after each phase (other cards
    /// leave), gain +2/+2 at the end of each of the player's turns, and are not replaced by another Kil'jaeden.</summary>
    private static void Kiljaeden()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        var yetis = p1.DeckZone.ToArray();
        Wave2Play.Play(game, p1, "GDB_145");
        bool Portal(Controller p) => p.DeckZone.Count == Wave8Rules.PortalSize
            && p.DeckZone.All(c => c[Wave8Rules.PortalDemon] == 1 && c.Card.IsRace(Race.DEMON) && c.Card.Id != "GDB_145");
        Check(Portal(p1) && yetis.All(y => y.Zone == p1.SetasideZone && y[GameTag.ZONE] == (int)Zone.REMOVEDFROMGAME) && p1[Wave8Rules.PortalBonus] == 1,
            "Kil'jaeden: the Yetis leave the game, the deck is 30 Demons of the portal");
        Generic.Draw(p1); Generic.Draw(p1);
        Generic.ShuffleIntoDeck(p1, p1.Hero, Entity.FromCard(p1, Cards.FromId("CS2_182")));
        Check(p1.DeckZone.Count == 29, "two draws and a shuffle: 29 cards until the phase ends");
        game.DeathProcessingAndAuraUpdate();
        Check(Portal(p1), "the phase ends: the portal is 30 Demons again, the shuffled Yeti gone");
        var deck = p1.DeckZone.Select(c => c.Id).ToArray();
        Wave2Play.Play(game, p1, "GDB_145");
        Check(p1.DeckZone.Select(c => c.Id).SequenceEqual(deck) && p1[Wave8Rules.PortalBonus] == 1, "another Kil'jaeden changes nothing");
        Wave2Play.End(game);
        Check(p1[Wave8Rules.PortalBonus] == 3 && p1.DeckZone.All(c => ((Minion)c).AttackDamage == c.Card.ATK + 2 && ((Minion)c).BaseHealth == c.Card.Health + 2),
            "the end of the player's turn: the portal's Demons gain +2/+2");
        Wave2Play.End(game);
        var drawn = p1.HandZone.Last();
        Check(drawn[Wave8Rules.PortalDemon] == 1 && ((Minion)drawn).AttackDamage == drawn.Card.ATK + 2 && Portal(p1)
            && p1.DeckZone.All(c => ((Minion)c).AttackDamage == c.Card.ATK + 2), "the turn's draw is a +2/+2 Demon; the new ones come with the gain");
        Wave2Play.RoundTrip(game, "Kil'jaeden's portal", g => { Generic.Draw(g.Player1); g.DeathProcessingAndAuraUpdate(); Wave2Play.End(g); });
    }

    private static void Mechanics()
    {
        Razorscale(); ChaoticConsumption(); FightOverMe(); StarlightWhelp(); Kologarn(); Mixologist(); GolemShaper();
        Console.WriteLine("PASS cards wave 8 mechanics (X1): Razorscale, Chaotic Consumption, Fight Over Me, Starlight Whelp, Kologarn, Mixologist, Kazakus Golem Shaper");
        CelestialAura(); ProGamer(); Grunty(); Repackage(); FoolsGold(); Kiljaeden();
        Console.WriteLine("PASS cards wave 8 mechanics (X2): Celestial Aura, Pro Gamer, Grunty, Repackage, Fool's Gold, Kil'jaeden");
        ResortValet(); HeadlessHorseman(); Stitchensew(); Mimiron(); LifesavingAura(); Barrelbrim();
        Console.WriteLine("PASS cards wave 8 mechanics (X3): Resort Valet, The Headless Horseman, Dr. Stitchensew, Mimiron, Lifesaving Aura, Sheriff Barrelbrim");
    }

    // ------------------------------------------------------------------------------------------------ mechanics (batch X3)
    private static void AnswerFirst(Game game)
    {
        var d = game.GetPendingDecisions().First(x => x.Kind != SabberStoneCore.Model.Decisions.DecisionKind.Options);
        Check(game.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(d.Id, d.ControllerId, new[] { d.Options[0].OptionId }), out var error), "answered " + error);
    }

    private static IPlayable[] Offered(Game game, Controller p) => p.Choice.Choices.Select(id => (IPlayable)game.IdEntityDic[id]).ToArray();

    /// <summary>Resort Valet: a Discover of cards of the match meta's newest set (of the class or Neutral).</summary>
    private static void ResortValet()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        Wave2Play.Play(game, p1, "VAC_432");
        Check(p1.Choice != null && Offered(game, p1).Length == 3 && Offered(game, p1).All(c => (int)c.Card.Set == game.OfflinePools.NewestSetId
            && (c.Card.Class == CardClass.MAGE || c.Card.Class == CardClass.NEUTRAL)), "Resort Valet offers three cards of the newest set: "
            + string.Join(",", Offered(game, p1).Select(c => c.Card.Id + "/" + c.Card.Set)) + " vs " + game.OfflinePools.NewestSetId);
        int hand = p1.HandZone.Count;
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(p1, p1.Choice.Choices[0])) && p1.HandZone.Count == hand + 1, "the pick goes to the hand");
    }

    /// <summary>The Headless Horseman: the enemy minion with the most Attack dies, the Head goes into the deck; drawn, it casts and
    /// upgrades Pulsing Pumpkins (3 damage, then a Discover of an Undead).</summary>
    private static void HeadlessHorseman()
    {
        var game = Wave2Play.New(CardClass.DEATHKNIGHT);
        var p1 = game.Player1; var p2 = game.Player2;
        var yeti = Wave2Play.Summon(p2, "CS2_182"); var raptor = Wave2Play.Summon(p2, "CS2_172");
        int deck = p1.DeckZone.Count;
        Wave2Play.Play(game, p1, "TOY_829");
        var head = p1.DeckZone.SingleOrDefault(c => c.Card.Id == "TOY_829t");
        Check(yeti.Zone != p2.BoardZone && raptor.Zone == p2.BoardZone && head != null && p1.DeckZone.Count == deck + 1
            && p1.Hero.HeroPower.Card.Id == "TOY_829hp3" && p1.Hero.Armor == 5, "the Horseman destroys the Yeti (4 Attack), shuffles the Head; Pulsing Pumpkins");
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroPowerTask.Any(p1, p2.Hero)) && p2.Hero.Health == 27 && p1.Choice == null,
            "the first Pulsing Pumpkins deals 3 damage, no Discover");
        Wave2Play.End(game); Wave2Play.End(game);
        Wave2Play.RoundTrip(game, "Horseman's Head", g => Generic.Draw(g.Player1, (IPlayable)g.IdEntityDic[head.Id]));
        Check(head.Zone != p1.HandZone && p1.Hero.HeroPower.Card.Id == "TOY_829hp", "the Head casts when drawn: the Hero Power is the upgraded one");
        p1.Hero.HeroPower.IsExhausted = false;
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroPowerTask.Any(p1, p2.Hero)) && p1.Choice != null
            && Offered(game, p1).All(c => c.Card.IsRace(Race.UNDEAD)), "the upgraded Pulsing Pumpkins Discovers an Undead");
    }

    /// <summary>Dr. Stitchensew: three Discovers (5, 3, 1 Cost) stitched to it; each death in the chain summons the next.</summary>
    private static void Stitchensew()
    {
        var game = Wave2Play.New(CardClass.DEATHKNIGHT);
        var p1 = game.Player1;
        var doctor = (Minion)Wave2Play.Play(game, p1, "TOY_830");
        var picks = new List<Card>();
        for (int i = 0; i < 3; i++)
        {
            var pending = game.GetPendingDecisions().First(d => d.Kind != SabberStoneCore.Model.Decisions.DecisionKind.Options);
            picks.Add(game.IdEntityDic[pending.Options[0].EntityId].Card);
            Check(p1.Choice != null && p1.Choice.HistoryDiscoverId != 0, "Stitchensew pick " + i + " is a Discover of the history");
            if (i == 1) Wave2Play.RoundTrip(game, "Stitchensew's pending Discover", g => AnswerFirst(g));
            else Answer(game, e => e.Id == pending.Options[0].EntityId, "Stitchensew pick " + i);
        }
        Check(NoDecision(game) && picks.Select(c => c.Cost).SequenceEqual(new[] { 5, 3, 1 }), "three Discovers: a 5, a 3 and a 1-Cost minion");
        Enchantment Stitched(Minion m) => m.AppliedEnchantments?.SingleOrDefault(e => e.Card.Id == "TOY_830e");
        var mark = Stitched(doctor);
        Check(mark != null && mark[GameTag.TAG_SCRIPT_DATA_NUM_1] == picks[0].AssetId && mark[GameTag.TAG_SCRIPT_DATA_NUM_2] == picks[1].AssetId
            && mark[Wave8Rules.StitchLast] == picks[2].AssetId, "Stitched Toys holds the chain on Dr. Stitchensew");
        Minion Next(Minion dying, Card expected)
        {
            Core2026Proof.Kill(game, dying);
            var next = p1.BoardZone.SingleOrDefault(m => m.Card.Id == expected.Id && m != dying);
            Check(next != null, "the death summons " + expected.Id);
            return next;
        }
        var five = Next(doctor, picks[0]);
        Check(Stitched(five)?[GameTag.TAG_SCRIPT_DATA_NUM_1] == picks[1].AssetId, "the 5-Cost minion carries the 3-Cost one");
        Wave2Play.RoundTrip(game, "Stitchensew's chain", g => Core2026Proof.Kill(g, (Minion)g.IdEntityDic[five.Id]));
        var three = p1.BoardZone.Single(m => m.Card.Id == picks[1].Id);
        Check(Stitched(three)?[GameTag.TAG_SCRIPT_DATA_NUM_1] == picks[2].AssetId && Stitched(three)[GameTag.TAG_SCRIPT_DATA_NUM_2] == 0, "the 3-Cost minion carries the 1-Cost one");
        var one = Next(three, picks[2]);
        Check(Stitched(one) == null, "the 1-Cost minion ends the chain");
    }

    /// <summary>Mimiron: a Gadget after each Mech played; Coolant, Switch, Cloakfield, Horn, Rewinder and Blades do what they say.</summary>
    private static void Mimiron()
    {
        var game = Wave2Play.New(CardClass.ROGUE);
        var p1 = game.Player1; var p2 = game.Player2;
        Wave2Play.Play(game, p1, "TTN_920");
        Check(p1.HandZone.Count == 0, "Mimiron does not react to itself");
        Wave2Play.Play(game, p1, "GVG_085");
        Check(p1.HandZone.Count == 1 && Wave8X3Gadgets.Contains(p1.HandZone[0].Card.Id), "a Mech played: a Gadget");
        Wave2Play.Play(game, p1, "CS2_172");
        Check(p1.HandZone.Count == 1, "a Beast played: nothing");
        foreach (var card in p1.HandZone.ToArray()) { p1.HandZone.Remove(card); p1.SetasideZone.Add(card); }
        // Coolant: the next card this turn costs (2) less
        Wave2Play.Play(game, p1, "TTN_920t5");
        var yetiCard = Core2026Proof.Add(p1, "CS2_182");
        Check(yetiCard.Cost == 2, "Coolant: the next card costs (2) less: " + yetiCard.Cost);
        // Switch: the play target and the chosen minion swap stats
        var yeti = Wave2Play.Summon(p2, "CS2_182"); var wisp = Wave2Play.Summon(p2, "CS2_231");
        p1.HandZone.Remove(yetiCard); p1.SetasideZone.Add(yetiCard);
        Wave2Play.Play(game, p1, "TTN_920t7", yeti);
        Wave2Play.RoundTrip(game, "Switch's pending second minion", g => Answer(g, e => e.Id == wisp.Id, "Switch's second minion"));
        Check(yeti.AttackDamage == 1 && yeti.Health == 1 && wisp.AttackDamage == 4 && wisp.Health == 5, "Switch: the Yeti and the Wisp swap stats");
        // Cloakfield: +3 Attack and Stealth until your next turn
        var raptor = p1.BoardZone.First(m => m.Card.Id == "CS2_172");
        Wave2Play.Play(game, p1, "TTN_920t6", raptor);
        Check(raptor.AttackDamage == 6 && raptor.HasStealth, "Cloakfield: +3 Attack and Stealth");
        Wave2Play.End(game);
        Check(raptor.HasStealth, "Stealth holds through the opponent's turn");
        Wave2Play.End(game);
        Check(!raptor.HasStealth && raptor.AttackDamage == 6, "Stealth ends at your next turn, the Attack stays");
        // Horn, Rewinder, Blades
        Wave2Play.Play(game, p1, "TTN_920t8", raptor);
        Check(raptor.HasTaunt && raptor.HasDivineShield, "Horn: Taunt and Divine Shield");
        Wave2Play.Play(game, p1, "TTN_920t9", yeti);
        Check(yeti.Zone == p2.HandZone, "Rewinder: the Yeti returns to its owner's hand");
        Wave2Play.Play(game, p1, "TTN_920t10", p2.Hero);
        Check(p2.Hero.Health == 27, "Blades: 3 damage");
    }
    private static readonly string[] Wave8X3Gadgets = { "TTN_920t5", "TTN_920t10", "TTN_920t6", "TTN_920t8", "TTN_920t9", "TTN_920t7" };

    /// <summary>Lifesaving Aura: a Sunscreen at each of your three turn ends, the turn it is cast first; then it is gone.</summary>
    private static void LifesavingAura()
    {
        var game = Wave2Play.New(CardClass.PALADIN);
        var p1 = game.Player1;
        Wave2Play.Play(game, p1, "VAC_922");
        int Sunscreens() => p1.HandZone.Count(c => c.Card.Id == "VAC_917t");
        Wave2Play.End(game);
        Check(Sunscreens() == 1, "the first Sunscreen at the end of the turn it is cast");
        Wave2Play.RoundTrip(game, "Lifesaving Aura", g => { Wave2Play.End(g); Wave2Play.End(g); });
        Check(Sunscreens() == 2 && AuraSpellRules.HasActive(p1), "the second Sunscreen at the next turn end");
        Wave2Play.End(game); Wave2Play.End(game);
        Check(Sunscreens() == 3 && !AuraSpellRules.HasActive(p1), "three Sunscreens, then the Aura is gone: " + Sunscreens());
    }

    /// <summary>Sheriff Barrelbrim: at 20 Health or less the Badlands Jail opens to his right; it makes a minion Dormant for 3 turns.</summary>
    private static void Barrelbrim()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1; var p2 = game.Player2;
        Wave2Play.Play(game, p1, "WW_359");
        Check(p1.BoardZone.Count == 1, "30 Health: no Jail");
        p1.Hero.Damage = 10;
        var sheriff = (Minion)Wave2Play.Play(game, p1, "WW_359");
        var slots = p1.BoardZone.Slots;
        var jail = slots.SingleOrDefault(e => e.Card.Id == "WW_359t");
        Check(jail != null && slots.ToList().IndexOf(jail) == slots.ToList().IndexOf(sheriff) + 1 && jail.Card.Type == CardType.LOCATION,
            "20 Health: the Jail opens to his right: " + string.Join(",", slots.Select(s => s.Card.Id)));
        var yeti = Wave2Play.Summon(p2, "CS2_182");
        var use = p1.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.ActivateLocationTask>().FirstOrDefault(o => o.ActionTarget?.Id == yeti.Id);
        Check(use != null && game.Process(use) && yeti.IsDormant, "the Jail makes the enemy Yeti Dormant");
        Wave2Play.RoundTrip(game, "Badlands Jail", g => { for (int i = 0; i < 4; i++) Wave2Play.End(g); });
        Check(yeti.IsDormant, "two of its owner's turns later the Yeti still sleeps");
        Wave2Play.End(game); Wave2Play.End(game);
        Check(!yeti.IsDormant && yeti.Zone == p2.BoardZone, "the third turn start of its owner wakes it");
    }

    private static void Keys(IReadOnlyCollection<string> all)
    {
        var registry = typeof(Card).Assembly.GetType("SabberStoneCore.Model.Snapshots.ContinuationRegistry");
        var lazy = registry.GetField("Instance", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var instance = lazy.GetType().GetProperty("Value").GetValue(lazy);
        var keys = ((IDictionary)registry.GetField("_definitions", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance)).Keys.Cast<string>().ToArray();
        string Owner(string key) => key.StartsWith("card/", StringComparison.Ordinal) ? key.Substring(5, key.IndexOf('/', 5) - 5) : null;
        var newDbfs = new HashSet<int>(all.Where(AddedCards.IsNewRow).Select(id => Cards.FromId(id).AssetId));
        var taken = Cards.All.Where(c => !AddedCards.IsNewRow(c.Id) && newDbfs.Contains(c.Identity)).Select(c => c.Id).Take(5).ToArray();
        Check(taken.Length == 0, "no earlier card takes a wave-8 row's dbf as its identity: " + string.Join(",", taken));
        Console.WriteLine($"PASS cards wave 8 keys: identity keys of earlier cards; {keys.Count(k => AddedCards.WaveOf(Owner(k)) == 8)} keys of wave-8 definitions");
    }
}
