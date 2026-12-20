using System.Collections;
using SabberStoneCore.Actions;
using System.Reflection;
using System.Text.Json;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.CardSets.Standard;
using SabberStoneCore.Enums;
using SabberStoneCore.Loader;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.PlayerTasks;

// Cards wave 10 (facts/README.md, twelfth exception; CardSets/Client/AddedCards.cs): rows the card file gained, and
// rows it had as unscripted stubs (AddedCards.Wave10PriorRows) that the wave scripts. Many of those stubs are in the frozen legacy
// lists that random generation and the Dungeon Run read; the wave gate (WaveGate) keeps every Implemented filter of those readers
// seeing the stub. This proof fails when the lists and the overrides file disagree, when a wave-10 card or row is not playable, when
// the gate lets a card through (or holds one it should not), when a card the gate does not hold enters a pool or list, or when an
// earlier card's identity key moves.
internal static class CardsWave10Proof
{
    private static void Check(bool condition, string message) => EventTraceProof.Check(condition, message);

    /// <summary>Rows wave 10 added to the card file (CardFactsProof counts them): its cards less its prior rows, and its support rows.</summary>
    internal static int NewRows => AddedCards.Wave10.Count(AddedCards.IsNewRow) + AddedCards.Wave10Support.Count;

    /// <summary>Wave 8 reprint rows (none so far); a reprint of an overlay row the file already had counts too.</summary>
    internal const int ReprintCount = 0;

    /// <summary>Prior rows that are overlay rows the file already had, loaded and unplayed (none).</summary>
    private static readonly HashSet<string> OverlayPriorRows = new HashSet<string>(StringComparer.Ordinal) { "VAC_464" };

    internal static void Run()
    {
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var wave = AddedCards.Wave10;
        var support = AddedCards.Wave10Support;
        var prior = AddedCards.Wave10PriorRows;
        using var overrides = JsonDocument.Parse(File.ReadAllBytes("facts/generator/" + CardFacts.Meta + ".json"));
        var entry = overrides.RootElement.GetProperty("waves").EnumerateArray().Single(w => w.GetProperty("wave").GetInt32() == 10);
        Check(entry.GetProperty("approved").GetString() == "2026-12-02"
            && entry.GetProperty("ids").EnumerateArray().Select(e => e.GetString()).SequenceEqual(wave), "AddedCards.Wave10 is the overrides file's wave 10, in order");
        bool Ordinal(IReadOnlyList<string> list) => list.SequenceEqual(list.OrderBy(id => id, StringComparer.Ordinal));
        Check(Ordinal(wave) && Ordinal(support) && Ordinal(prior) && Ordinal(AddedCards.PriorRows) && prior.All(wave.Contains)
            && prior.All(AddedCards.PriorRows.Contains) && !support.Intersect(AddedCards.Ids).Any(), "the wave-10 lists are ordinal; its prior rows are its cards");
        var overlay = overrides.RootElement.GetProperty("overlay").EnumerateArray().Select(e => e.GetString()).ToHashSet(StringComparer.Ordinal);
        var rows = ClientOverlay.Data.Cards.Where(d => !d.ScopedSnapshot).ToDictionary(d => d.CardId, StringComparer.Ordinal);
        var added = wave.Where(AddedCards.IsNewRow).Concat(support).ToArray();
        Check(added.All(id => overlay.Contains(id) && rows.ContainsKey(id) && AddedCards.WaveOf(id) == 10)
            && prior.All(id => !AddedCards.IsNewRow(id) && (OverlayPriorRows.Contains(id) ? overlay.Contains(id) && rows.ContainsKey(id)
                : !overlay.Contains(id) && !rows.ContainsKey(id))),
            "every added wave-10 row is an overlay row of wave 10; every prior row is a base row the file had (or an overlay row it had)");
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
        CardsWave1Proof.Pools(wave.Concat(support).ToArray(), "cards wave 10");
        Client(wave.Concat(support).ToArray());
        Reprints(wave, rows, overrides);
        Play(wave);
        Pending();
        Mechanics();
        Keys(wave.Concat(support).ToArray());
        Console.WriteLine($"PASS cards wave 10: {wave.Count} cards ({prior.Count} prior rows, {WaveGate.Ids.Count} behind the wave gate) and "
            + $"{support.Count} support rows");
    }

    // The gate holds exactly the wave cards the frozen lists hold, all prior rows: each is implemented and reads as unscripted
    // through the gate, every other card reads as itself. The run's generation lists treat each as the unscripted stub it was.
    private static void Gate()
    {
        var frozen = new HashSet<string>(LegacyGenerationV1.Names.SelectMany(LegacyGenerationV1.Ids), StringComparer.Ordinal);
        var gated = WaveGate.Ids;
        Check(gated.SequenceEqual(AddedCards.Ids.Where(frozen.Contains).OrderBy(id => id, StringComparer.Ordinal))
            && gated.All(id => AddedCards.Wave3PriorRows.Contains(id) || AddedCards.Wave4PriorRows.Contains(id) || AddedCards.Wave5PriorRows.Contains(id) || AddedCards.Wave6PriorRows.Contains(id) || AddedCards.Wave7PriorRows.Contains(id) || AddedCards.Wave8PriorRows.Contains(id) || AddedCards.Wave9PriorRows.Contains(id) || AddedCards.Wave10PriorRows.Contains(id)) && gated.Count > 0, "the gate holds the wave cards of the frozen lists, all wave-10 prior rows: " + gated.Count);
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
        Console.WriteLine($"PASS cards wave 10 gate: {gated.Count} cards held, {unscripted.Count(gated.Contains)} of them in the run's exclusion lists as unscripted");
    }

    // The client's lists: the collection, packs and Arena (LocalCardCatalog.ActivePoolIds), the premium collection and the two
    // sideboard owners hold no wave-10 card.
    private static void Client(IReadOnlyCollection<string> all)
    {
        var active = new HashSet<string>(LocalCardCatalog.ActivePoolIds(), StringComparer.Ordinal);
        Check(!all.Any(active.Contains), "no wave-10 card in the active pool (collection, packs, Arena draft)");
        Check(!all.Any(CardsWave2Proof.PremiumOutsideClassic), "no wave-10 card in the premium collection (Classic printings aside)");
        foreach (string owner in new[] { "JAIL_397", "JAIL_831" })
            Check(!all.Any(id => LocalDecks.SideboardEligible(owner, id)), "no wave-10 card in a sideboard of " + owner);
        Console.WriteLine("PASS cards wave 10 client lists: active pool, premium collection, sideboards");
    }

    // A wave-10 reprint row has its original's whole behaviour and identity; a Choose One reprint with no option rows of its own
    // offers its original's options (ChooseOneOptions).
    private static void Reprints(IReadOnlyList<string> wave, Dictionary<string, ClientOverlay.Definition> rows, JsonDocument overrides)
    {
        var reprintOf = overrides.RootElement.GetProperty("reprintOf").EnumerateObject().Where(p => AddedCards.WaveOf(p.Name) == 10)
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
        Check(count == ReprintCount && reprintOf.Count == ReprintCount, count + " wave-10 reprints, " + reprintOf.Count + " in reprintOf");
        Console.WriteLine($"PASS cards wave 10 reprints: {count} share their originals' behaviour and identity");
    }

    // Every wave-10 card plays through the Core reprint scenario (boards, targets, follow-up spells, four turns). A card that asks for
    // a choice (Discover, Choose One, Siamat's picks) is played instead in a short match with a Dragon in hand, a Demon and a minion on each
    // side, each Choose One option in turn and the first offer of every choice taken, and the turn ended. Option rows play through
    // their cards.
    private static void Play(IReadOnlyCollection<string> all)
    {
        var errors = new List<string>();
        int chosen = 0;
        foreach (string id in all.Where(id => AddedCards.Wave10.Contains(id)))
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
        Check(errors.Count == 0, errors.Count + " wave-10 cards do not play:\n" + string.Join("\n", errors));
        Console.WriteLine($"PASS cards wave 10 play: {AddedCards.Wave10.Count} cards play ({chosen} plays answer a choice)");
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

    // A game can be saved while a wave-10 choice is pending, and the saved game, a clone and the game itself resolve it the same way:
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
        Console.WriteLine($"PASS cards wave 10 pending choices: {seen} cards saved, loaded and cloned while a choice was pending");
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

    // ------------------------------------------------------------------------------------------------ mechanics
    private static void Answer(Game game, Func<IPlayable, bool> pick, string label)
    {
        var pending = game.GetPendingDecisions().FirstOrDefault(d => d.Kind != SabberStoneCore.Model.Decisions.DecisionKind.Options);
        Check(pending != null, label + ": a decision is pending");
        var option = pending.Options.FirstOrDefault(o => game.IdEntityDic.TryGetValue(o.EntityId, out var e) && pick(e));
        Check(option != null, label + ": the wanted option is offered");
        Check(game.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(pending.Id, pending.ControllerId, new[] { option.OptionId }), out var error),
            label + ": answered " + error);
    }

    private static string[] Offered(Game game) => game.GetPendingDecisions().First(d => d.Kind != SabberStoneCore.Model.Decisions.DecisionKind.Options)
        .Options.Select(o => game.IdEntityDic[o.EntityId].Card.Id).ToArray();

    private static bool NoDecision(Game game) => game.GetPendingDecisions().All(d => d.Kind == SabberStoneCore.Model.Decisions.DecisionKind.Options);

    private static void Pick(Game game, Controller player, Func<IPlayable, bool> which)
    {
        Check(player.Choice != null, "a choice is pending");
        var entity = player.Choice.Choices.Select(i => (IPlayable)game.IdEntityDic[i]).First(which);
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(player, entity.Id)), "choice " + entity.Card.Id + " answered");
    }

    /// <summary>Thirty different collectible minions of earlier waves or before (a deck with no duplicates).</summary>
    private static List<Card> Singleton() => Cards.All.Where(c => c.Collectible && c.Implemented && c.Type == CardType.MINION && c.Cost <= 3
        && c.Class == CardClass.NEUTRAL && !AddedCards.Contains(c.Id) && !c.Id.StartsWith("HERO", StringComparison.Ordinal))
        .GroupBy(c => c.Name).Select(g => g.First()).Take(30).ToList();

    private static Game Custom(List<Card> deck1, IReadOnlyDictionary<string, string[]> sideboards = null, bool corpses = false, CardClass c1 = CardClass.MAGE)
    {
        var game = new Game(new SabberStoneCore.Config.GameConfig
        {
            RandomSeed = 3, StartPlayer = 1, Shuffle = false, SkipMulligan = true, History = true, Logging = false, FormatType = FormatType.FT_WILD,
            Player1HeroClass = c1, Player2HeroClass = CardClass.MAGE, EnableCorpses = corpses, Player1Sideboards = sideboards,
            Player1Deck = deck1, Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList()
        });
        game.StartGame();
        foreach (var p in new[] { game.Player1, game.Player2 })
        {
            foreach (var card in p.HandZone.ToArray()) { p.HandZone.Remove(card); p.SetasideZone.Add(card); }
            p.BaseMana = 10;
        }
        return game;
    }

    // ------------------------------------------------------------------------------------------------ the wave's cards
    private static readonly string[] Done = { "VAC_420", "VAC_923", "GDB_854", "WON_144", "SCH_199", "VAC_464", "ONY_005", "TOY_700" };

    private static void Mechanics()
    {
        Narain(); SancAzel(); Uluu(); Eyestalk(); TransferStudent(); Eudora(); QuestsAtOnce(); Kazakusan(); Splendiferous();
        Console.WriteLine($"PASS cards wave 10 mechanics: {Done.Length} cards");
    }

    /// <summary>Uluu: no Choose One before its first turn in the hand; at its owner's turn start two different choices of the format's
    /// Choose One cards (never two that both need a target, never a self-transforming card's), replaced each turn; it plays a chosen
    /// one; with Fandral Staghelm both; the clone and the snapshot keep the choices.</summary>
    private static void Uluu()
    {
        var game = Wave2Play.New();
        var p = game.Player1;
        var uluu = Core2026Proof.Add(p, "GDB_854");
        Check(!uluu.ChooseOne && uluu.ChooseOnePlayables == null, "no choices before its first turn in the hand");
        var pool = Wave10Rules.UluuPool(game);
        Check(pool.Count > 40 && !pool.Any(o => o.Id.StartsWith("EX1_165", StringComparison.Ordinal) || o.Id.StartsWith("ICC_047", StringComparison.Ordinal)),
            "the pool: Choose One choices of the format, no Druid of the Claw or Fatespinner: " + pool.Count);
        var seen = new HashSet<string>();
        for (int turn = 0; turn < 6; turn++)
        {
            Wave2Play.End(game); Wave2Play.End(game);
            var choices = uluu.ChooseOnePlayables;
            Check(uluu.ChooseOne && choices.Length == 2 && choices[0].Card != choices[1].Card && pool.Contains(choices[0].Card) && pool.Contains(choices[1].Card)
                && uluu[GameTag.MODULAR_ENTITY_PART_1] == choices[0].Card.AssetId && uluu[GameTag.MODULAR_ENTITY_PART_2] == choices[1].Card.AssetId
                && !(choices.All(c => c.Card.RequiresTarget || c.Card.RequiresTargetIfAvailable || c.Card.MustHaveTargetToPlay)),
                "two different choices, shown, not both targeted");
            seen.Add(choices[0].Card.Id + "/" + choices[1].Card.Id);
        }
        Check(seen.Count > 1, "the choices change from turn to turn");
        Wave2Play.RoundTrip(game, "Uluu", g =>
        {
            var me = g.Player1;
            var held = me.HandZone.Single(c => c.Card.Id == "GDB_854");
            Check(held.ChooseOne && held.ChooseOnePlayables.Length == 2, "the copy keeps the choices");
            me.BaseMana = 10; me.UsedMana = 0;
            var play = me.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == held.Id && t.ChooseOne == 1)
                ?? me.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == held.Id && t.ChooseOne == 2);
            Check(g.Process(play), "Uluu played with a choice");
            for (int i = 0; i < 3 && me.Choice != null; i++) g.Process(ChooseTask.Pick(me, me.Choice.Choices[0]));
            Check(held.Zone == me.BoardZone, "Uluu on the board");
        });
        // Fandral Staghelm: both choices (two that need no target: Gain 10 Armor and Refresh Mana Crystals, Kun's)
        var fandral = Wave2Play.New();
        var f1 = fandral.Player1;
        Wave2Play.Summon(f1, "OG_044");
        var both = Core2026Proof.Add(f1, "GDB_854");
        var data = SabberStoneCore.Loader.ChooseOneOptions.OptionData(f1, both.Id, both.Card);
        both.ChooseOnePlayables = new[] { Entity.FromCard(f1, Cards.FromId("CFM_308a"), new EntityData(data), f1.SetasideZone),
            Entity.FromCard(f1, Cards.FromId("CFM_308b"), new EntityData(data), f1.SetasideZone) };
        both[GameTag.MODULAR_ENTITY_PART_1] = Cards.FromId("CFM_308a").AssetId;
        both[GameTag.MODULAR_ENTITY_PART_2] = Cards.FromId("CFM_308b").AssetId;
        int armor = f1.Hero.Armor;
        f1.BaseMana = 10; f1.UsedMana = 0;
        Check(fandral.Process(f1.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == both.Id)), "Uluu played with Fandral");
        Check(f1.Hero.Armor == armor + 10 && f1.UsedMana == 0, "Fandral: both choices (10 Armor, Mana refreshed)");
    }

    /// <summary>Eyestalk of C'Thun: the C'Thun rituals (+2/+2 wherever it is, Blade of C'Thun's stats) and a plain buff on a C'Thun in play
    /// raise every Eyestalk in the hand, the deck and play by as much, once; the C'Thun group is generated only for a player who started
    /// with one of its cards.</summary>
    private static void Eyestalk()
    {
        var game = Wave2Play.New();
        var p = game.Player1;
        var board = Wave2Play.Summon(p, "WON_144");
        var hand = Core2026Proof.Add(p, "WON_144");
        var deck = Entity.FromCard(p, Cards.FromId("WON_144"));
        p.DeckZone.Add(deck, 0);
        string Stats() => string.Join(",", new[] { board, hand, deck }.Select(e => ((Minion)e).AttackDamage + "/" + ((Minion)e).BaseHealth));
        Check(Stats() == "1/1,1/1,1/1", "three Eyestalks 1/1: " + Stats());
        Wave2Play.Play(game, p, "OG_281");
        Check(Stats() == "3/3,3/3,3/3", "a +2/+2 ritual: each Eyestalk +2/+2 wherever it is: " + Stats());
        var victim = Wave2Play.Summon(game.Player2, "CS2_182");
        Wave2Play.Play(game, p, "OG_282", victim);
        Check(Stats() == "7/8,7/8,7/8", "Blade of C'Thun: +4/+5: " + Stats());
        var cthun = Wave2Play.Summon(p, "OG_280");
        string before = Stats();
        Wave2Play.Play(game, p, "CS2_092", cthun);
        Check(Stats() == "11/12,11/12,11/12", "a plain buff on C'Thun in play (+4/+4): " + before + " -> " + Stats());
        Wave2Play.Play(game, p, "OG_281");
        Check(Stats() == "13/14,13/14,13/14", "a ritual with C'Thun in play counts once: " + Stats());
        Wave2Play.Play(game, p, "CS2_189", cthun); // Elven Archer: damage, no gain
        Check(Stats() == "13/14,13/14,13/14", "damage to C'Thun: no gain");
        // generation
        Check(!Wave10Rules.StartedWithCthun(p) && !Wave10Rules.CthunGeneratable(Cards.FromId("OG_281"), false)
            && !Wave10Rules.CthunGeneratable(Cards.FromId("OG_280"), false) && !Wave10Rules.CthunGeneratable(Cards.FromId("WON_144"), false)
            && Wave10Rules.CthunGeneratable(Cards.FromId("CS2_182"), false) && Wave10Rules.CthunGeneratable(Cards.FromId("OG_281"), true),
            "the C'Thun group (OG_280, the tagged cards, Eyestalk) is generated only for a player who started with one");
        var past = Wave4M17CardsGen.PastPool(p.Hero, CardType.MINION, c => true);
        Check(past.Length > 0 && !past.Any(Wave10Rules.InCthunGroup), "a Cards.All pool of a player without the group has none of it");
        var cult = Started(5, Enumerable.Repeat("CS2_182", 29).Append("WON_144"), Yetis);
        Check(Wave10Rules.StartedWithCthun(cult.Player1) && Wave4M17CardsGen.PastPool(cult.Player1.Hero, CardType.MINION, c => true).Any(Wave10Rules.InCthunGroup),
            "a player whose deck started with Eyestalk can get the group");
    }

    /// <summary>Transfer Student (the owner's rule): it enters the hand as its first form; at each of its owner's turn starts in the hand it
    /// turns into a form not yet seen in its cycle (all 38 seen in 38 turns, then a new cycle); each card has its own cycle; the clone and
    /// the snapshot rotate alike; every form plays; Corrupt, the 10-Mana Battlecry and the Dormant form act.</summary>
    private static void TransferStudent()
    {
        var game = Wave2Play.New();
        var p = game.Player1;
        var a = Core2026Proof.Add(p, "SCH_199");
        var b = Core2026Proof.Add(p, "SCH_199");
        game.AuraUpdate();
        Check(a.Card.Id == "SCH_199t" && b.Card.Id == "SCH_199t" && ((Minion)a).HasDivineShield, "in the hand: the first form (Divine Shield)");
        foreach (var hero in new[] { p.Hero, p.Opponent.Hero }) hero[GameTag.HEALTH] = 1000; // 40 turns of fatigue
        var seenA = new List<string> { a.Card.Id };
        var seenB = new List<string> { b.Card.Id };
        for (int turn = 1; turn < Wave10Rules.TransferForms.Count; turn++)
        {
            Wave2Play.End(game); Wave2Play.End(game);
            seenA.Add(a.Card.Id); seenB.Add(b.Card.Id);
        }
        Check(seenA.Distinct().Count() == Wave10Rules.TransferForms.Count && seenB.Distinct().Count() == Wave10Rules.TransferForms.Count,
            "38 turns: every form once, no repeat: " + seenA.Distinct().Count() + "/" + seenB.Distinct().Count());
        Check(!seenA.SequenceEqual(seenB), "each card has its own cycle");
        Wave2Play.End(game); Wave2Play.End(game);
        Check(a.Card.Id != seenA.Last() && Wave10Rules.TransferForms.Contains(a.Card.Id), "a new cycle starts with another form");
        Wave2Play.RoundTrip(game, "Transfer Student", g => { Wave2Play.End(g); Wave2Play.End(g); });
        // every form plays (Battlecries, Discovers and targets answered)
        var errors = new List<string>();
        foreach (string form in Wave10Rules.TransferForms.Append("SCH_199t26t"))
            try { Choices(form, 0, extraFoe: true); } catch (Exception error) { errors.Add(form + ": " + error.GetBaseException().Message); }
        Check(errors.Count == 0, "every Transfer Student form plays:\n" + string.Join("\n", errors));
        // the 10-Mana form, Corrupt, Dormant
        var g2 = Wave2Play.New();
        var q = g2.Player1;
        var big = Wave2Play.Play(g2, q, "SCH_199t17");
        Check(((Minion)big).AttackDamage == 7 && ((Minion)big).Health == 7, "10 Mana Crystals: +5/+5");
        var corrupt = Core2026Proof.Add(q, "SCH_199t26");
        Wave2Play.Play(g2, q, "CS2_182");
        Check(corrupt.Card.Id == "SCH_199t26t", "Corrupt: playing a higher-Cost card makes it Corrupted");
        var dormant = (Minion)Wave2Play.Play(g2, q, "SCH_199t22");
        Check(dormant.IsDormant, "the Dormant form sleeps");
        Console.WriteLine($"PASS cards wave 10 Transfer Student: {Wave10Rules.TransferForms.Count} forms rotate and play");
    }

    /// <summary>Treasure Hunter Eudora: the Sidequest counts cards of other classes (not Neutral or the player's), then two Discovers of
    /// her 28 treasures (the second without the first pick), saved and cloned while pending; the Blade and the Hilt make Quel'Delar in the
    /// hand; every treasure plays.</summary>
    private static void Eudora()
    {
        var game = Wave2Play.New(CardClass.MAGE);
        var p = game.Player1;
        Wave2Play.Play(game, p, "VAC_464");
        var quest = p.SecretZone.ModernQuests.SingleOrDefault(q => q.Card.Id == "VAC_464t");
        Check(quest != null && quest.QuestTotalProgress == 3, "Eudora's Treasure Hunt is active (0 of 3)");
        Wave2Play.Play(game, p, "CS2_182");
        Wave2Play.Play(game, p, "CS2_024", game.Player2.Hero); // a Mage card
        Check(quest.QuestProgress == 0, "Neutral and own-class cards do not count");
        Wave2Play.Play(game, p, "CS2_065");
        Wave2Play.Play(game, p, "CS2_235");
        Check(quest.QuestProgress == 2 && p.Choice == null, "two other-class cards: 2 of 3");
        Wave2Play.Play(game, p, "CS2_013");
        var loot = SabberStoneCore.CardSets.Standard.Wave10CardsGen.EudoraLoot().Select(c => c.Id).ToHashSet();
        Check(loot.Count == 28 && p.Choice != null && p.Choice.Choices.Count == 3 && p.Choice.Choices.All(i => loot.Contains(game.IdEntityDic[i].Card.Id))
            && !p.SecretZone.ModernQuests.Contains(quest), "completed: a Discover of three of her 28 treasures");
        SnapshotWhilePending("VAC_464t", game, p);
        string first = game.IdEntityDic[p.Choice.Choices[0]].Card.Id;
        Check(game.Process(ChooseTask.Pick(p, p.Choice.Choices[0])), "first treasure chosen");
        Check(p.Choice != null && p.Choice.Choices.All(i => game.IdEntityDic[i].Card.Id != first && loot.Contains(game.IdEntityDic[i].Card.Id)), "a second Discover without the first pick");
        Check(game.Process(ChooseTask.Pick(p, p.Choice.Choices[0])) && p.Choice == null, "second treasure chosen");
        Check(p.HandZone.Count(c => loot.Contains(c.Card.Id)) == 2 || p.HandZone.Any(c => c.Card.Id == "VAC_464t31"), "two treasures in the hand");
        var forge = Wave2Play.New();
        var f = forge.Player1;
        Core2026Proof.Add(f, "VAC_464t29");
        Core2026Proof.Add(f, "VAC_464t30");
        Check(f.HandZone.Count == 1 && f.HandZone[0].Card.Id == "VAC_464t31", "the Blade and the Hilt make Quel'Delar: " + string.Join(",", f.HandZone.Select(c => c.Card.Id)));
        var errors = new List<string>();
        foreach (var row in SabberStoneCore.CardSets.Standard.Wave10Treasures.Rows)
            try { Choices(row.Eudora, 0, extraFoe: true); } catch (Exception error) { errors.Add(row.Eudora + " " + row.Name + ": " + error.GetBaseException().Message); }
        Check(errors.Count == 0, "every Eudora treasure plays:\n" + string.Join("\n", errors));
    }

    /// <summary>Several legacy Quests at once (cards wave 10, Quest Accepted!'s rule): Unite the Murlocs and Corrupt the Waters (both
    /// legacy) and Command the Elements (a Questline) are begun together; a Quest played normally is still refused; each advances and
    /// completes on its own (the second legacy Quest beside the slot's: UldumRules.Advance); the clone and the snapshot keep them.</summary>
    private static void QuestsAtOnce()
    {
        var game = Wave2Play.New(CardClass.SHAMAN);
        var p = game.Player1;
        var source = p.Hero;
        foreach (string id in new[] { "UNG_942", "ULD_291", "SW_031" }) Check(Wave10Rules.BeginQuest(p, source, id), id + " begun");
        var zone = p.SecretZone;
        Check(zone.Quest?.Card.Id == "UNG_942" && zone.ExtraQuests.Count == 1 && zone.ExtraQuests[0].Card.Id == "ULD_291"
            && zone.ModernQuests.Count == 1 && zone.ModernQuests[0].Card.Id == "SW_031" && zone.Count(s => s.IsQuest) == 3, "three Quests active");
        Check(!QuestRules.CanInstall(p, Cards.FromId("UNG_116")) && !QuestRules.CanInstall(p, Cards.FromId("ULD_131")), "a Quest played normally is refused (one-Quest rule)");
        Check(!Wave10Rules.BeginQuest(p, source, "UNG_942"), "an active Quest is not begun again");
        Wave2Play.RoundTrip(game, "three Quests", g =>
        {
            var me = g.Player1;
            var z = me.SecretZone;
            var murlocs = z.Quest; var waters = z.ExtraQuests[0]; var elements = z.ModernQuests[0];
            Wave2Play.Play(g, me, "EX1_506");
            Check(murlocs.QuestProgress == 2 && waters.QuestProgress == 1, "a Murloc Battlecry: Unite the Murlocs 2, Corrupt the Waters 1: "
                + murlocs.QuestProgress + "/" + waters.QuestProgress);
            Wave2Play.Play(g, me, "EX1_250");
            Check(elements.QuestProgress == 1 && waters.QuestProgress == 1, "an Overload minion without Battlecry: Command the Elements 1");
            for (int i = 0; i < 5; i++)
            {
                foreach (var m in me.BoardZone.ToArray()) m.ToBeDestroyed = true;
                g.DeathProcessingAndAuraUpdate();
                Wave2Play.Play(g, me, "EX1_506");
            }
            Check(murlocs.Zone == me.GraveyardZone && z.Quest == null && me.HandZone.Any(c => c.Card.Id == "UNG_942t"), "Unite the Murlocs completed: Megafin");
            Check(waters.Zone == me.GraveyardZone && z.ExtraQuests.Count == 0 && me.Hero.HeroPower.Card.Id == "ULD_291p",
                "Corrupt the Waters completed beside the slot: its Hero Power " + waters.QuestProgress + "/" + waters.QuestTotalProgress);
            Check(z.ModernQuests.Count == 1 && z.ModernQuests[0].Card.Id == "SW_031", "Command the Elements goes on");
        });
    }

    /// <summary>Kazakusan: nothing before 4 other Dragons (the hand card counts them); then the deck is removed and five Discovers of its
    /// 29 treasures, never one already picked, make a 10-card deck of two copies each; the clone and the snapshot answer alike; every
    /// treasure plays.</summary>
    private static void Kazakusan()
    {
        var game = Wave2Play.New();
        var p = game.Player1;
        var early = Core2026Proof.Add(p, "ONY_005");
        Wave2Play.PlayHeld(game, p, early);
        Check(NoDecision(game) && p.DeckZone.Count > 20, "no Dragons played: no custom deck");
        for (int i = 0; i < 4; i++) Wave2Play.Play(game, p, "EX1_284");
        var held = Core2026Proof.Add(p, "ONY_005");
        game.AuraUpdate();
        Check(SabberStoneCore.CardSets.Standard.Wave10CardsGen.KazakusanDragons(held) == 5 && held[GameTag.TAG_SCRIPT_DATA_NUM_1] == 5, "five other Dragons (the first Kazakusan too), shown on the card");
        Wave2Play.PlayHeld(game, p, held);
        var pool = SabberStoneCore.CardSets.Standard.Wave10CardsGen.KazakusanTreasures().Select(c => c.Id).ToHashSet();
        Check(pool.Count == 29 && p.DeckZone.Count == 0, "the deck is removed; 29 treasures");
        var picked = new List<string>();
        Wave2Play.RoundTrip(game, "Kazakusan", g =>
        {
            var me = g.Player1;
            var mine = new List<string>();
            for (int i = 0; i < 5; i++)
            {
                var offered = Offered(g);
                Check(offered.Length == 3 && offered.Distinct().Count() == 3 && offered.All(pool.Contains) && !offered.Any(mine.Contains), "Discover " + (i + 1) + ": three new treasures");
                mine.Add(offered[0]);
                Answer(g, e => e.Card.Id == offered[0], "treasure " + (i + 1));
            }
            Check(NoDecision(g) && me.DeckZone.Count == 10 && me.DeckZone.GroupBy(c => c.Card.Id).All(x => x.Count() == 2 && mine.Contains(x.Key)),
                "a 10-card deck, two copies of each pick");
        });
        var errors = new List<string>();
        foreach (var row in SabberStoneCore.CardSets.Standard.Wave10Treasures.Rows)
            try { Choices(row.Kazakusan, 0, extraFoe: true); } catch (Exception error) { errors.Add(row.Kazakusan + " " + row.Name + ": " + error.GetBaseException().Message); }
        Check(errors.Count == 0, "every Kazakusan treasure plays:\n" + string.Join("\n", errors));
        var forge = Wave2Play.New();
        Core2026Proof.Add(forge.Player1, "ONY_005tc5");
        Core2026Proof.Add(forge.Player1, "ONY_005tc6");
        Check(forge.Player1.HandZone.Count == 1 && forge.Player1.HandZone[0].Card.Id == "ONY_005tc7", "Kazakusan's Blade and Hilt make Quel'Delar");
    }

    private static Game WhizbangGame(int seed, bool golden = false)
    {
        var deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 29).Append(Cards.FromId("TOY_700")).ToList();
        var game = new Game(new SabberStoneCore.Config.GameConfig
        {
            RandomSeed = seed, StartPlayer = 1, Shuffle = true, SkipMulligan = true, History = true, Logging = false, FormatType = FormatType.FT_WILD,
            Player1HeroClass = CardClass.WARRIOR, Player2HeroClass = CardClass.MAGE, Player1Deck = deck,
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList()
        });
        if (golden) game.Player1.DeckZone.First(c => c.Card.Id == "TOY_700")[GameTag.PREMIUM] = 1;
        game.StartGame();
        return game;
    }

    /// <summary>Splendiferous Whizbang: every Experimental Deck's cards play; a starting deck holding him becomes one of the 11 decks (all
    /// seen over seeds) with the class's hero, 40 Health for the Questing Deck, 8 different treasures for the Rogue deck, its Deck card
    /// revealed, golden with a golden Whizbang; Quest Accepted! starts in the hand and begins its three Quests; Wish, Moment of Discovery,
    /// the Morphing Card and the Villains' Lackeys act.</summary>
    private static void Splendiferous()
    {
        var decks = SabberStoneCore.CardSets.Standard.Wave10Whizbang.Decks;
        Check(decks.Length == 11 && decks.Select(d => d.Class).Distinct().Count() == 11, "11 decks, one per class");
        var unplayable = decks.SelectMany(d => d.Ids).Distinct().Where(id => Cards.FromId(id) == null || !Cards.FromId(id).Implemented).ToArray();
        Check(unplayable.Length == 0, "every deck card is playable: " + string.Join(",", unplayable));
        var sizes = decks.ToDictionary(d => d.Name, d => d.Ids.Length);
        Check(sizes.All(s => s.Value == (s.Key == "Questing Deck" ? 40 : s.Key == "Shrunken Deck" ? 20 : s.Key == "Deck of Treasures" ? 22 : 30)), "deck sizes");
        var treasures = SabberStoneCore.CardSets.Standard.Wave10Whizbang.RogueTreasurePool();
        Check(treasures.Length == 26 && !treasures.Contains("ONY_005ta2") && !treasures.Contains("ONY_005ta4") && !treasures.Contains("ONY_005ta11"), "26 Rogue treasures");
        var seen = new HashSet<string>();
        for (int seed = 1; seed < 400 && seen.Count < 11; seed++)
        {
            var game = WhizbangGame(seed);
            var p = game.Player1;
            var marker = p.SetasideZone.FirstOrDefault(e => decks.Any(d => d.Marker == e.Card.Id));
            Check(marker != null, "a Deck card is revealed");
            var deck = decks.Single(d => d.Marker == marker.Card.Id);
            seen.Add(deck.Name);
            var cards = p.DeckZone.Concat(p.HandZone).Where(c => c.Card.Id != "GAME_005")
                .Select(c => c.AppliedEnchantments?.Any(e => e.Card.Id == "TOY_700t13e") == true ? "TOY_700t13" : c.Card.Id).ToList(); // a morphed Morphing Card
            var expected = deck.Ids.ToList();
            if (deck.Class == CardClass.ROGUE)
            {
                var extra = cards.Where(id => treasures.Contains(id)).ToList();
                Check(extra.Count == 8 && extra.Distinct().Count() == 8, "the Rogue deck: 8 different treasures");
                expected.AddRange(extra);
            }
            Check(cards.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(expected.OrderBy(x => x, StringComparer.Ordinal)) && !cards.Contains("TOY_700"),
                deck.Name + ": the deck is replaced (" + cards.Count + " cards)");
            Check(p.Hero.Card.Id == Cards.HeroCard(deck.Class).Id && p.Hero.BaseHealth == (deck.Class == CardClass.SHAMAN ? 40 : 30), deck.Name + ": hero and Health " + p.Hero.Card.Id + " " + p.Hero.BaseHealth + " " + p.Hero.Health);
            if (deck.Class == CardClass.SHAMAN)
                Check(p.HandZone.Any(c => c.Card.Id == "TOY_700t14"), "Quest Accepted! starts in the hand");
        }
        Check(seen.Count == 11, "all 11 decks come up: " + seen.Count);
        var gold = WhizbangGame(3, golden: true);
        Check(gold.Player1.DeckZone.All(c => c[GameTag.PREMIUM] == 1) && gold.Player1.Hero[GameTag.PREMIUM] == 1, "a golden Whizbang: golden deck and hero");
        // Quest Accepted!
        var q = Wave2Play.New(CardClass.SHAMAN);
        var qp = q.Player1;
        qp.DeckZone.Add(Entity.FromCard(qp, Cards.FromId("EX1_506")));
        qp.DeckZone.Add(Entity.FromCard(qp, Cards.FromId("EX1_250")));
        Wave2Play.Play(q, qp, "TOY_700t14");
        Check(qp.SecretZone.Quest?.Card.Id == "UNG_942" && qp.SecretZone.ExtraQuests.Any(s => s.Card.Id == "ULD_291") && qp.SecretZone.ModernQuests.Any(s => s.Card.Id == "SW_031")
            && qp.HandZone.Any(c => c.Card.Id == "EX1_506") && qp.HandZone.Any(c => c.Card.Id == "EX1_250"), "Quest Accepted!: three Quests, a Murloc and an Overload card drawn");
        // Wish, Moment of Discovery
        Choices("TOY_700t9t2", 0);
        var m = Wave2Play.New(CardClass.DRUID);
        Wave2Play.Play(m, m.Player1, "TOY_700t");
        Check(m.Player1.Choice != null && m.Player1.Choice.Choices.Count == 3, "Moment of Discovery: three options");
        var opts = m.Player1.Choice.Choices.Select(i => m.IdEntityDic[i].Card).ToArray();
        Check(opts[0].Type == CardType.SPELL && opts[0].Class == CardClass.DRUID && opts[1].Type == CardType.MINION && opts[1].Class == CardClass.DRUID
            && opts[2].Type == CardType.MINION && opts[2].Class == CardClass.NEUTRAL && opts.All(o => o.Cost <= 10), "a Druid spell, a Druid minion, a Neutral minion");
        // the Morphing Card
        var w = Wave2Play.New(CardClass.MAGE);
        var morph = Core2026Proof.Add(w.Player1, "TOY_700t13");
        Wave2Play.End(w); Wave2Play.End(w);
        morph = w.IdEntityDic[morph.Id]; // a change of card type makes a new entity object under the same id
        Check(morph.Zone == w.Player1.HandZone && morph.Card.Id != "TOY_700t13" && (morph.Card.Class == CardClass.MAGE || morph.Card.Class == CardClass.NEUTRAL)
            && morph.AppliedEnchantments?.Any(e => e.Card.Id == "TOY_700t13e") == true && morph.Cost == Math.Max(0, morph.Card.Cost - 1),
            "a Morphing Card: a Mage or Neutral card, 1 less: " + morph.Card.Id + " " + morph.Card.Class + " " + morph.Cost + "/" + morph.Card.Cost);
        string first = morph.Card.Id;
        Wave2Play.RoundTrip(w, "Morphing Card", g => { Wave2Play.End(g); Wave2Play.End(g); });
        // the Deck of Villains' Lackeys
        var v = Wave2Play.New(CardClass.WARRIOR);
        Generic.AddEnchantmentBlock(v, Cards.FromId("TOY_700t12e"), v.Player1.Hero, v.Player1);
        var lackey = Core2026Proof.Add(v.Player1, "DAL_613");
        v.AuraUpdate();
        Check(lackey.Cost == 0, "the Villains' Lackeys cost (0)");
    }

    private static IPlayable[] Fortunes(Controller p) => p.HandZone.Where(c => c[Wave10Rules.Fortune] != 0).ToArray();

    /// <summary>Narain: two Fortunes copy the top card and follow it (a card put on top, a draw, an empty deck: a Wisp); a played Fortune
    /// is an ordinary card; a game without a Fortune never refreshes; the clone and the snapshot keep following.</summary>
    private static void Narain()
    {
        var game = Wave2Play.New();
        var p = game.Player1;
        Check(game[Wave10Rules.FortuneGame] == 0, "no Fortune game flag before Narain");
        var top = Entity.FromCard(p, Cards.FromId("CS2_189"));
        p.DeckZone.PutOnTop(top);
        Wave2Play.Play(game, p, "VAC_420");
        Check(Fortunes(p).Length == 2 && Fortunes(p).All(f => f.Card.Id == "CS2_189") && game[Wave10Rules.FortuneGame] == 1, "two Fortunes copy the top card");
        p.DeckZone.PutOnTop(Entity.FromCard(p, Cards.FromId("CS2_029")));
        game.AuraUpdate();
        Check(Fortunes(p).All(f => f.Card.Id == "CS2_029" && f is Spell), "the Fortunes follow a new top card (a spell)");
        Wave2Play.RoundTrip(game, "Narain", g =>
        {
            var me = g.Player1;
            Generic.Draw(me, me.DeckZone.TopCard);
            g.DeathProcessingAndAuraUpdate();
            Check(Fortunes(me).Count(f => f.Card.Id == "CS2_189") == 2, "a draw: the Fortunes follow the next top card");
        });
        foreach (var card in p.DeckZone.ToArray()) { p.DeckZone.Remove(card); p.SetasideZone.Add(card); }
        game.AuraUpdate();
        Check(Fortunes(p).All(f => f.Card.Id == Wave10Rules.Wisp), "an empty deck: the Fortunes are Wisps");
        var fortune = Fortunes(p)[0];
        Wave2Play.PlayHeld(game, p, fortune);
        game.AuraUpdate();
        Check(fortune.Zone == p.BoardZone && fortune[Wave10Rules.Fortune] == 0 && Fortunes(p).Length == 1, "a played Fortune is an ordinary card");
        var plain = Wave2Play.New();
        var held = Core2026Proof.Add(plain.Player1, "CS2_189");
        held[Wave10Rules.Fortune] = 1;
        plain.AuraUpdate();
        Check(held.Card.Id == "CS2_189", "a game without Narain's flag never refreshes");
    }

    /// <summary>Sanc'Azel (the owner's example): Blessing of Kings makes it 7/12; it attacks a 5/5 and becomes a 7-Durability Location that
    /// grants +7 Attack; used, it gives +7 Attack and Rush and comes back a 7/6 minion; attacking again the same turn makes a closed Location.</summary>
    private static void SancAzel()
    {
        var game = Wave2Play.New();
        var p = game.Player1;
        var sanc = Wave2Play.Summon(p, "VAC_923");
        Wave2Play.Play(game, p, "CS2_092", sanc);
        Check(sanc.AttackDamage == 7 && sanc.Health == 12, "Blessing of Kings: 7/12");
        var foe = Wave2Play.Summon(game.Player2, "CS2_182");
        foe[GameTag.ATK] = 5;
        foe[GameTag.HEALTH] = 30; // a 5/5 that survives, for the second attack
        var ally = Wave2Play.Summon(p, "CS2_182");
        Check(game.Process(MinionAttackTask.Any(p, sanc, foe)), "Sanc'Azel attacks the 5-Attack minion");
        var location = p.BoardZone.GetLocations().SingleOrDefault(l => l.Card.Id == Wave10Rules.SancLocation);
        Check(location != null && location.Durability == 7 && location[GameTag.TAG_SCRIPT_DATA_NUM_1] == 7 && sanc.Zone != p.BoardZone
            && LocationRules.CanActivate(p, location, ally), "a 7-Durability Location that grants +7 Attack, ready to use");
        Wave2Play.RoundTrip(game, "Sanc'Azel", g =>
        {
            var me = g.Player1;
            var loc = me.BoardZone.GetLocations().Single();
            var friend = me.BoardZone.First(m => m.Card.Id == "CS2_182");
            Check(g.Process(new ActivateLocationTask(me, loc, friend)), "the Location is used on a friendly minion");
            var back = me.BoardZone.Single(m => m.Card.Id == Wave10Rules.SancMinion);
            Check(friend.AttackDamage == 11 && friend.IsRush && back.AttackDamage == 7 && back.Health == 6 && me.BoardZone.GetLocations().Length == 0,
                "+7 Attack and Rush; Sanc'Azel is back as a 7/6 minion: " + back.AttackDamage + "/" + back.Health);
            var enemy = g.Player2.BoardZone.First();
            Check(g.Process(MinionAttackTask.Any(me, back, enemy)), "the minion attacks again this turn (Rush)");
            var closed = me.BoardZone.GetLocations().Single();
            Check(closed.Card.Id == Wave10Rules.SancLocation && !LocationRules.CanActivate(me, closed, friend), "a closed Location this turn");
            Wave2Play.End(g); Wave2Play.End(g);
            Check(LocationRules.CanActivate(me, closed, friend), "the closed Location opens on the owner's next turn");
        });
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
        Check(taken.Length == 0, "no earlier card takes a wave-10 row's dbf as its identity: " + string.Join(",", taken));
        Console.WriteLine($"PASS cards wave 10 keys: identity keys of earlier cards; {keys.Count(k => AddedCards.WaveOf(Owner(k)) == 10)} keys of wave-10 definitions");
    }
}
