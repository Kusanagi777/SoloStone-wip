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
                && Cards.IsFormatLegal(card, FormatType.FT_WILD) && (!AddedCards.IsNewRow(id) || !Cards.IsFormatLegal(card, FormatType.FT_STANDARD)),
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
            && gated.All(id => AddedCards.Wave3PriorRows.Contains(id) || AddedCards.Wave4PriorRows.Contains(id) || AddedCards.Wave5PriorRows.Contains(id) || AddedCards.Wave6PriorRows.Contains(id) || AddedCards.Wave7PriorRows.Contains(id) || AddedCards.Wave8PriorRows.Contains(id)) && gated.Count > 0, "the gate holds the wave cards of the frozen lists, all wave-8 prior rows: " + gated.Count);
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
        Check(!all.Any(LocalClassRewards.IsAvailable), "no wave-8 card in the premium collection");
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
        var razor = Wave2Play.Summon(p1, "TTN_924");
        game.AuraUpdate();
        Check(coin.Cost == 2 && wisp.Cost == 2 && yeti.Cost == 4, "Razorscale: The Coin and the opponent's Wisp cost (2), a Yeti (4): " + coin.Cost + "/" + wisp.Cost + "/" + yeti.Cost);
        var later = Core2026Proof.Add(p1, "CS2_231"); game.AuraUpdate();
        Check(later.Cost == 2, "a card drawn while Razorscale is in play costs (2)");
        var copies = new[] { game.CloneExact(history: true), Game.LoadSnapshot(game.SaveSnapshot()) };
        Check(copies.All(g => g.IdEntityDic[coin.Id].Cost == 2), "the floor survives a clone and a snapshot");
        Wave2Play.Play(game, p1, "CS2_203", razor); // Ironbeak Owl: Silence
        game.AuraUpdate();
        Check(coin.Cost == 0 && wisp.Cost == 0, "silenced Razorscale: (0) again");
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

    private static void Mechanics()
    {
        Razorscale(); ChaoticConsumption(); FightOverMe(); StarlightWhelp(); Kologarn(); Mixologist(); GolemShaper();
        Console.WriteLine("PASS cards wave 8 mechanics (X1): Razorscale, Chaotic Consumption, Fight Over Me, Starlight Whelp, Kologarn, Mixologist, Kazakus Golem Shaper");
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
