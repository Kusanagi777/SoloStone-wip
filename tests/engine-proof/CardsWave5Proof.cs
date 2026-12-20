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

// Cards wave 5 (facts/README.md, seventh exception; CardSets/Client/AddedCards.cs), added in batches: rows the card file gained, and
// rows it had as unscripted stubs (AddedCards.Wave5PriorRows) that the wave scripts. Many of those stubs are in the frozen legacy
// lists that random generation and the Dungeon Run read; the wave gate (WaveGate) keeps every Implemented filter of those readers
// seeing the stub. This proof fails when the lists and the overrides file disagree, when a wave-5 card or row is not playable, when
// the gate lets a card through (or holds one it should not), when a card the gate does not hold enters a pool or list, or when an
// earlier card's identity key moves.
internal static class CardsWave5Proof
{
    private static void Check(bool condition, string message) => EventTraceProof.Check(condition, message);

    /// <summary>Rows wave 5 added to the card file (CardFactsProof counts them): its cards less its prior rows, and its support rows.</summary>
    internal static int NewRows => AddedCards.Wave5.Count(AddedCards.IsNewRow) + AddedCards.Wave5Support.Count;

    /// <summary>Wave 5 reprint rows: the Core copies of batch H1 (28); a reprint of an overlay row the file already had counts too.</summary>
    internal const int ReprintCount = 28;

    /// <summary>Prior rows that are overlay rows the file already had, loaded and unplayed (none in wave 5 so far).</summary>
    private static readonly HashSet<string> OverlayPriorRows = new HashSet<string>(StringComparer.Ordinal);

    internal static void Run()
    {
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var wave = AddedCards.Wave5;
        var support = AddedCards.Wave5Support;
        var prior = AddedCards.Wave5PriorRows;
        using var overrides = JsonDocument.Parse(File.ReadAllBytes("facts/generator/" + CardFacts.Meta + ".json"));
        var entry = overrides.RootElement.GetProperty("waves").EnumerateArray().Single(w => w.GetProperty("wave").GetInt32() == 5);
        Check(entry.GetProperty("approved").GetString() == "2026-12-01"
            && entry.GetProperty("ids").EnumerateArray().Select(e => e.GetString()).SequenceEqual(wave), "AddedCards.Wave5 is the overrides file's wave 5, in order");
        bool Ordinal(IReadOnlyList<string> list) => list.SequenceEqual(list.OrderBy(id => id, StringComparer.Ordinal));
        Check(Ordinal(wave) && Ordinal(support) && Ordinal(prior) && Ordinal(AddedCards.PriorRows) && prior.All(wave.Contains)
            && prior.All(AddedCards.PriorRows.Contains) && !support.Intersect(AddedCards.Ids).Any(), "the wave-5 lists are ordinal; its prior rows are its cards");
        var overlay = overrides.RootElement.GetProperty("overlay").EnumerateArray().Select(e => e.GetString()).ToHashSet(StringComparer.Ordinal);
        var rows = ClientOverlay.Data.Cards.Where(d => !d.ScopedSnapshot).ToDictionary(d => d.CardId, StringComparer.Ordinal);
        var added = wave.Where(AddedCards.IsNewRow).Concat(support).ToArray();
        Check(added.All(id => overlay.Contains(id) && rows.ContainsKey(id) && AddedCards.WaveOf(id) == 5)
            && prior.All(id => !AddedCards.IsNewRow(id) && (OverlayPriorRows.Contains(id) ? overlay.Contains(id) && rows.ContainsKey(id)
                : !overlay.Contains(id) && !rows.ContainsKey(id))),
            "every added wave-5 row is an overlay row of wave 5; every prior row is a base row the file had (or an overlay row it had)");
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
        CardsWave1Proof.Pools(wave.Concat(support).ToArray(), "cards wave 5");
        Client(wave.Concat(support).ToArray());
        Reprints(wave, rows, overrides);
        Play(wave);
        Pending();
        Mechanics();
        Keys(wave.Concat(support).ToArray());
        Console.WriteLine($"PASS cards wave 5: {wave.Count} cards ({prior.Count} prior rows, {WaveGate.Ids.Count} behind the wave gate) and "
            + $"{support.Count} support rows");
    }

    // The gate holds exactly the wave cards the frozen lists hold, all prior rows: each is implemented and reads as unscripted
    // through the gate, every other card reads as itself. The run's generation lists treat each as the unscripted stub it was.
    private static void Gate()
    {
        var frozen = new HashSet<string>(LegacyGenerationV1.Names.SelectMany(LegacyGenerationV1.Ids), StringComparer.Ordinal);
        var gated = WaveGate.Ids;
        Check(gated.SequenceEqual(AddedCards.Ids.Where(frozen.Contains).OrderBy(id => id, StringComparer.Ordinal))
            && gated.All(id => AddedCards.Wave3PriorRows.Contains(id) || AddedCards.Wave4PriorRows.Contains(id) || AddedCards.Wave5PriorRows.Contains(id) || AddedCards.Wave6PriorRows.Contains(id) || AddedCards.Wave7PriorRows.Contains(id) || AddedCards.Wave8PriorRows.Contains(id) || AddedCards.Wave9PriorRows.Contains(id) || AddedCards.Wave10PriorRows.Contains(id)) && gated.Count > 0, "the gate holds the wave cards of the frozen lists, all wave-5 prior rows: " + gated.Count);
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
        Console.WriteLine($"PASS cards wave 5 gate: {gated.Count} cards held, {unscripted.Count(gated.Contains)} of them in the run's exclusion lists as unscripted");
    }

    // The client's lists: the collection, packs and Arena (LocalCardCatalog.ActivePoolIds), the premium collection and the two
    // sideboard owners hold no wave-5 card.
    private static void Client(IReadOnlyCollection<string> all)
    {
        var active = new HashSet<string>(LocalCardCatalog.ActivePoolIds(), StringComparer.Ordinal);
        Check(!all.Any(active.Contains), "no wave-5 card in the active pool (collection, packs, Arena draft)");
        Check(!all.Any(CardsWave2Proof.PremiumOutsideClassic), "no wave-5 card in the premium collection (Classic printings aside)");
        foreach (string owner in new[] { "JAIL_397", "JAIL_831" })
            Check(!all.Any(id => LocalDecks.SideboardEligible(owner, id)), "no wave-5 card in a sideboard of " + owner);
        Console.WriteLine("PASS cards wave 5 client lists: active pool, premium collection, sideboards");
    }

    // A wave-5 reprint row has its original's whole behaviour and identity; a Choose One reprint with no option rows of its own
    // offers its original's options (ChooseOneOptions).
    private static void Reprints(IReadOnlyList<string> wave, Dictionary<string, ClientOverlay.Definition> rows, JsonDocument overrides)
    {
        var reprintOf = overrides.RootElement.GetProperty("reprintOf").EnumerateObject().Where(p => AddedCards.WaveOf(p.Name) == 5)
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
        Check(count == ReprintCount && reprintOf.Count == ReprintCount, count + " wave-5 reprints, " + reprintOf.Count + " in reprintOf");
        Console.WriteLine($"PASS cards wave 5 reprints: {count} share their originals' behaviour and identity");
    }

    // Every wave-5 card plays through the Core reprint scenario (boards, targets, follow-up spells, four turns). A card that asks for
    // a choice (Discover, Choose One, Siamat's picks) is played instead in a short match with a Dragon in hand, a Demon and a minion on each
    // side, each Choose One option in turn and the first offer of every choice taken, and the turn ended. Option rows play through
    // their cards.
    private static void Play(IReadOnlyCollection<string> all)
    {
        var errors = new List<string>();
        int chosen = 0;
        foreach (string id in all.Where(id => AddedCards.Wave5.Contains(id)))
        {
            var card = Cards.FromId(id);
            string history;
            try { history = CoreReprintsProof.Scenario(card, 1); } catch (Exception error) { history = "error: " + error.GetBaseException().Message; }
            if (!history.StartsWith("error: ", StringComparison.Ordinal) && !card.ChooseOne) continue;
            foreach (int option in card.ChooseOne ? new[] { 1, 2 } : new[] { 0 })
            {
                try { Choices(id, option); chosen++; }
                catch (Exception error) { errors.Add(id + (option == 0 ? "" : " option " + option) + ": " + error.GetBaseException().Message
                    + (history.StartsWith("error: ", StringComparison.Ordinal) ? " (scenario: " + history + ")" : "")); }
            }
        }
        Check(errors.Count == 0, errors.Count + " wave-5 cards do not play:\n" + string.Join("\n", errors));
        Console.WriteLine($"PASS cards wave 5 play: {AddedCards.Wave5.Count} cards play ({chosen} plays answer a choice)");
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

    // A game can be saved while a wave-5 choice is pending, and the saved game, a clone and the game itself resolve it the same way:
    // the two shared Discover helpers (DiscoverToHand, DiscoverFromDeck) and the follow-ups that carry entity ids (School Teacher
    // TSC_052, Fracking WW_092, Rockets DED_525's chain, the two-round Discover GDB_479).
    private static readonly string[] PendingCards =
    {
        "TTN_845", "TSC_032", "REV_937", // a follow-up that shuffles copies, Okani's secret choice, a Discover that casts
        "TTN_745", "NX2_015",            // Discover of the Overhealed cost and from the deck (both skipped when nothing is asked)
        "DMF_105", "YOP_018",            // Ring Toss (Discover a Secret and cast it), Keywarden Ivory (Discover a Dual Class spell)
        "VAC_336", "VAC_957",            // Maestra (Discover a Hero card from the past), Chillin' Vol'jin (the second minion is a choice; skipped without three minions)
        "ETC_083", "WW_348"              // Demonic Dynamics (two Discovers, the second from a follow-up), Misfire's Quickdraw (three chained target choices)
    };
    private static readonly HashSet<string> NeedsSetup = new HashSet<string>(StringComparer.Ordinal) { "TTN_745", "NX2_015", "VAC_957" };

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
        Console.WriteLine($"PASS cards wave 5 pending choices: {seen} cards saved, loaded and cloned while a choice was pending");
    }

    private static string Outcome(Controller p) => $"{p.HandZone.Count}/{p.BoardZone.Count}/{p.DeckZone.Count}/{p.Opponent.BoardZone.Count}/{p.Opponent.DeckZone.Count}/"
        + $"{p.Hero.Armor}/{p.Opponent.Hero.Health}/{p.Choice?.Choices.Count}/{string.Join(",", p.HandZone.Select(c => c.Card.Id))}";

    // The mechanics batch H6 built: Forge (a hand action), Dredge, Miniaturize and Gigantify (the core rule of each).
    private static void H6Mechanics()
    {
        static void SetDeck(Controller p, params string[] bottomToTop)
        {
            foreach (var e in p.DeckZone.ToArray()) p.DeckZone.Remove(e);
            foreach (string id in bottomToTop) p.DeckZone.Add(Entity.FromCard(p, Cards.FromId(id)));
        }
        static IPlayable Play(Game game, Controller player, string id, int mana = 10, IPlayable held = null)
        {
            var source = held ?? Core2026Proof.Add(player, id);
            player.BaseMana = mana; player.UsedMana = 0; player.TemporaryMana = 0;
            var task = player.Options().FirstOrDefault(t => t.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id);
            Check(task != null && game.Process(task), "legal play of " + id);
            return source;
        }
        static SabberStoneCore.Tasks.PlayerTasks.PlayerTask ForgeOf(Controller p, IPlayable card) =>
            p.Options().FirstOrDefault(t => t.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.FORGE_CARD && t.Source?.Id == card.Id);

        // Forge: a hand action for 2 Mana (not a play); the card keeps its place and becomes its Forged row; no Mana, no option.
        var game = Wave2Play.New();
        var player = game.Player1;
        var first = Core2026Proof.Add(player, "CS2_182");
        var crusher = Core2026Proof.Add(player, "TTN_042");
        Core2026Proof.Add(player, "CS2_182");
        player.BaseMana = 1; player.UsedMana = 0;
        Check(ForgeOf(player, crusher) == null, "Forge: with 1 Mana the card cannot be Forged");
        player.BaseMana = 10; player.UsedMana = 0;
        int position = crusher.ZonePosition, cards = player.HandZone.Count;
        var forge = ForgeOf(player, crusher);
        Check(forge != null && ForgeOf(player, first) == null, "Forge: offered for a card with Forge only");
        var clone = game.CloneExact();
        Check(game.Process(forge), "Forge: the action is accepted");
        var forged = player.HandZone[position];
        Check(forged.Card.Id == "TTN_042t" && player.HandZone.Count == cards && player.UsedMana == 2 && ((Minion)forged).AttackDamage == 6
            && ForgeOf(player, forged) == null && player.NumCardsPlayedThisTurn == 0, "Forge: 2 Mana, the same position, the Forged row (6 Attack), never forged again, no card played");
        var cloneCard = clone.Player1.HandZone[position];
        Check(clone.Process(ForgeOf(clone.Player1, cloneCard)) && clone.Player1.HandZone[position].Card.Id == "TTN_042t", "Forge: the action works in a clone");
        // Storm Giant is Forged endlessly: 8, 6, 4 Mana; Melted Maker gets a copy of every Forged card.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Summon(player, "TTN_729");
        var giant = Core2026Proof.Add(player, "TTN_724");
        player.BaseMana = 10; player.UsedMana = 0;
        var costs = new List<int>();
        for (int i = 0; i < 3; i++)
        {
            var task = ForgeOf(player, giant = player.HandZone.First(c => c.Card.Id.StartsWith("TTN_724", StringComparison.Ordinal)));
            Check(task != null && game.Process(task), "Forge: Storm Giant is Forged again");
            costs.Add(player.HandZone.First(c => c.Card.Id.StartsWith("TTN_724", StringComparison.Ordinal)).Cost);
        }
        Check(costs.SequenceEqual(new[] { 6, 4, 2 }) && player.HandZone.Count == 4, "Forge: endlessly, 2 Mana less each time (" + string.Join(",", costs) + "), and Melted Maker's copies");
        // Forged Eulogizer gains the Corpses instead of spending them.
        game = new Game(new SabberStoneCore.Config.GameConfig { RandomSeed = 1, StartPlayer = 1, Shuffle = false, SkipMulligan = true, History = true, Logging = false,
            FormatType = FormatType.FT_WILD, EnableCorpses = true, Player1HeroClass = CardClass.DEATHKNIGHT, Player2HeroClass = CardClass.MAGE,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(), Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList() });
        game.StartGame();
        player = game.Player1;
        foreach (var card in player.HandZone.ToArray()) { player.HandZone.Remove(card); player.SetasideZone.Add(card); }
        var eulogizer = Core2026Proof.Add(player, "TTN_457");
        player.BaseMana = 10; player.UsedMana = 0;
        Check(game.Process(ForgeOf(player, eulogizer)), "Forge: Eulogizer");
        int corpses = CorpseRules.Available(player);
        Play(game, player, null, 10, player.HandZone.First(c => c.Card.Id == "TTN_457t"));
        Check(CorpseRules.Available(player) == corpses + 3, "Forge: the Forged Eulogizer gains 3 Corpses");

        // Dredge: the bottom three cards of the deck are offered; the chosen goes on top (no shuffle); with fewer cards there are fewer
        // offers and none at all with an empty deck; the choice survives a clone and a snapshot.
        game = Wave2Play.New(); player = game.Player1;
        SetDeck(player, "CS2_182", "CS2_172", "EX1_306", "CS2_189", "CS2_168");
        var ids = player.DeckZone.Take(3).Select(c => c.Id).ToList();
        Play(game, player, "TSC_909");
        Check(player.Choice != null && player.Choice.Choices.SequenceEqual(ids), "Dredge: the bottom three cards are offered, bottom first");
        var loaded = Game.LoadSnapshot(game.SaveSnapshot());
        clone = game.CloneExact();
        Check(loaded.Player1.Choice != null && clone.Player1.Choice != null, "Dredge: the choice is pending in a loaded snapshot and a clone");
        foreach (var copy in new[] { game, loaded, clone })
        {
            var p = copy.Player1;
            Check(copy.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(p, ids[1])), "Dredge: the choice is answered");
            Check(p.DeckZone.TopCard.Id == ids[1] && p.DeckZone.Count == 5 && p.Choice == null, "Dredge: the chosen card is on top of the deck (no shuffle)");
        }
        game = Wave2Play.New(); player = game.Player1;
        SetDeck(player, "GVG_085");
        Play(game, player, "TSC_642");
        Check(player.Choice == null && player.HandZone.Any(c => c.Card.Id == "GVG_085") && player.DeckZone.Count == 0, "Dredge: a one-card deck needs no choice (Trench Surveyor draws a Mech)");
        game = Wave2Play.New(); player = game.Player1;
        SetDeck(player);
        Play(game, player, "TSC_909");
        Check(player.Choice == null, "Dredge: an empty deck does nothing");
        // Disarming Elemental: the opponent Dredges and the card gets a Cost of 6.
        game = Wave2Play.New(); player = game.Player1;
        SetDeck(game.Player2, "CS2_182", "CS2_172", "EX1_306", "CS2_189");
        Play(game, player, "TID_700");
        var foeChoice = game.Player2.Choice;
        Check(foeChoice != null && foeChoice.Choices.Count == 3 && player.Choice == null, "Dredge: Disarming Elemental has the opponent choose");
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(game.Player2, foeChoice.Choices[0])) && game.Player2.DeckZone.TopCard.Cost == 6,
            "Dredge: the opponent's card is on top and costs 6");

        // Miniaturize and Gigantify: when played from the hand the Mini (1 Mana, 1/1) / Gigantic (8 Mana, 8/8) row is added at the played
        // card's position; a card put on the board by an effect gives nothing; both for Replicator-inator.
        game = Wave2Play.New(); player = game.Player1;
        Core2026Proof.Add(player, "CS2_182");
        var snowman = Core2026Proof.Add(player, "TOY_340");
        Core2026Proof.Add(player, "CS2_182");
        position = snowman.ZonePosition;
        Play(game, player, null, 10, snowman);
        var mini = player.HandZone[position];
        Check(mini.Card.Id == "TOY_340t1" && mini.Cost == 1 && ((Minion)mini).AttackDamage == 1 && player.HandZone.Count == 3, "Miniaturize: the Mini is added where the played card was, 1 Mana, 1/1");
        Play(game, player, null, 10, mini);
        Check(player.HandZone.All(c => !c.Card.Id.StartsWith("TOY_340", StringComparison.Ordinal)), "Miniaturize: a Mini does not Miniaturize again");
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Summon(player, "TOY_340");
        Check(player.HandZone.Count == 0, "Miniaturize: a summoned card gives no Mini");
        game = Wave2Play.New(); player = game.Player1;
        Play(game, player, "MIS_300");
        var giantCard = player.HandZone.Single();
        Check(giantCard.Card.Id == "MIS_300t" && giantCard.Cost == 8 && ((Minion)giantCard).AttackDamage == 8, "Gigantify: the Gigantic 8/8 is added to the hand");
        game = Wave2Play.New(); player = game.Player1;
        Play(game, player, "MIS_025");
        Check(player.HandZone.Select(c => c.Card.Id).OrderBy(i => i, StringComparer.Ordinal).SequenceEqual(new[] { "MIS_025t", "MIS_025t1" }), "Miniaturize and Gigantify: both versions");
    }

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

    private static void Kill(Game game, Minion minion) { minion.Destroy(); game.DeathProcessingAndAuraUpdate(); }

    // The mechanics batch H1 built: Infuse, Counter of a minion, "Cast When Drawn" given by an effect (the core rule of each, and that the
    // match, a clone and a snapshot load go on alike while an Infuse card is part-way).
    private static void Mechanics()
    {
        // Infuse (3): only friendly minions that die while the card is in the hand count; the Infused form keeps the card's buffs.
        var game = Wave2Play.New();
        var player = game.Player1;
        var held = Core2026Proof.Add(player, "REV_956"); // Priest of the Deceased 2/3 Taunt, Infuse (3): 4/5
        Enchant(game, held);
        Kill(game, Wave2Play.Summon(player, "CS2_182"));
        Kill(game, Wave2Play.Summon(game.Player2, "CS2_182"));
        Check(held.Zone == player.HandZone && held[GameTag.TAG_SCRIPT_DATA_NUM_1] == 2 && held.Card.Id == "REV_956", "Infuse: a friendly death counts, an enemy one does not");
        Wave2Play.RoundTrip(game, "Infuse part-way", g =>
        {
            var friend = Wave2Play.Summon(g.Player1, "CS2_182");
            Kill(g, friend);
            Kill(g, Wave2Play.Summon(g.Player1, "CS2_182"));
        });
        var infused = (Minion)game.IdEntityDic[held.Id];
        Check(infused.Card.Id == "REV_956t" && infused.Zone == player.HandZone && infused.AttackDamage == 6 && infused.Health == 7,
            "Infuse: the third friendly death upgrades the card in the hand (4/5 and the +2/+2 it had): " + infused.Card.Id + " " + infused.AttackDamage + "/" + infused.Health);
        // A Core copy infuses into the original's Infused form; the race-bound Infuse counts only that race (Shadehound: Beasts).
        var core = Core2026Proof.Add(player, "CORE_REV_956");
        var hound = Core2026Proof.Add(player, "MAW_009");
        Kill(game, Wave2Play.Summon(player, "CS2_182"));
        Kill(game, Wave2Play.Summon(player, "CS2_182"));
        Kill(game, Wave2Play.Summon(player, "CS2_182"));
        Check(game.IdEntityDic[core.Id].Card.Id == "REV_956t" && hound[GameTag.TAG_SCRIPT_DATA_NUM_1] == 3 && game.IdEntityDic[hound.Id].Card.Id == "MAW_009",
            "Infuse: a Core copy infuses into the original's form; Shadehound counts Beasts only");
        for (int i = 0; i < 3; i++) Kill(game, Wave2Play.Summon(player, "CS2_172"));
        Check(game.IdEntityDic[hound.Id].Card.Id == "MAW_009t", "Infuse: three Beasts upgrade Shadehound");
        // Afterlife Attendant: Infuse counts in the deck too, and drawing the card keeps the progress.
        game = Wave2Play.New(); player = game.Player1;
        foreach (var card in player.DeckZone.ToArray()) player.DeckZone.Remove(card);
        player.DeckZone.Add(Entity.FromCard(player, Cards.FromId("REV_956")));
        Kill(game, Wave2Play.Summon(player, "CS2_182"));
        Check(player.DeckZone[0][GameTag.TAG_SCRIPT_DATA_NUM_1] == 3, "Infuse: nothing counts in the deck without Afterlife Attendant");
        Wave2Play.Summon(player, "MAW_031");
        Kill(game, Wave2Play.Summon(player, "CS2_182"));
        Generic.Draw(player);
        Check(player.HandZone.Count == 1 && player.HandZone[0].Card.Id == "REV_956" && player.HandZone[0][GameTag.TAG_SCRIPT_DATA_NUM_1] == 2,
            "Infuse: with Afterlife Attendant the deck card counts, and its progress comes into the hand");
        // Counter of a minion: Objection! stops the opponent's minion before it is summoned (no Battlecry, no board), the mana stays spent.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "MAW_006");
        Wave2Play.End(game);
        var opponent = game.Player2;
        Wave2Play.Play(game, opponent, "CS2_182");
        Check(opponent.BoardZone.Count == 0 && player.SecretZone.Count == 0 && opponent.UsedMana == 4, "Counter: the minion is countered and never enters play");
        // Cast When Drawn from an effect: Surfalopod's next drawn spell casts as it is drawn, the one after stays in the hand.
        game = Wave2Play.New(); player = game.Player1;
        foreach (var card in player.DeckZone.ToArray()) player.DeckZone.Remove(card);
        for (int i = 0; i < 2; i++) player.DeckZone.Add(Entity.FromCard(player, Cards.FromId("CS2_029")));
        Wave2Play.Play(game, player, "VAC_443");
        Generic.Draw(player); game.DeathProcessingAndAuraUpdate();
        Check(player.HandZone.Count == 0, "Cast When Drawn: the first spell drawn is cast");
        Generic.Draw(player); game.DeathProcessingAndAuraUpdate();
        Check(player.HandZone.Count == 1 && player.HandZone[0].Card.Id == "CS2_029", "Cast When Drawn: only the next spell is");
        H2Mechanics();
        H3Mechanics();
        H4Mechanics();
        H5Mechanics();
        H6Mechanics();
        H7Mechanics();
        Console.WriteLine("PASS cards wave 5 mechanics: Infuse (hand, race, Core copy, deck with Afterlife Attendant, clone and snapshot), Counter of a minion, Cast When Drawn, Spellburst, Corrupt, Starships (build, accumulate, launch, clone and snapshot), Honorable Kill, Frenzy, Forgetful, Aranna's redirect, Finale, Quickdraw, Excavate (tiers, class Legendary, clone and snapshot), Forge, Dredge (incl. a pending choice in a clone and a snapshot), Miniaturize, Gigantify, Invoke (counter, upgrade at two and four, clone), Sidequests, Questlines (stages, final reward), Titans (abilities, half-used clone and snapshot, Azerite Hawk)");
    }

    // The mechanics batch H7 built: Invoke (the player's counter, the upgrade of the Galakrond card at two and four Invokes, Galakrond's
    // Hero Power as the effect), Sidequests and Questlines (modern quests with a custom reward; a Questline puts its next stage into play,
    // the last stage gives its reward card) and the Titans (the Old Gods' ability action: three abilities once each, then attacks).
    private static void H7Mechanics()
    {
        static void Answer(Game game, int index = 0)
        {
            var pending = game.GetPendingDecisions().FirstOrDefault(d => d.Kind != SabberStoneCore.Model.Decisions.DecisionKind.Options);
            Check(pending != null && game.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(pending.Id, pending.ControllerId,
                new[] { pending.Options.ElementAt(Math.Min(index, pending.Options.Count - 1)).OptionId }), out _), "a pending decision is answered");
        }
        static void UseTitan(Game game, Minion titan, int ability = 0)
        {
            var task = game.CurrentPlayer.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.ActivateOldGodTask>().FirstOrDefault(t => t.Source.Id == titan.Id);
            Check(task != null && game.Process(task), "Titan: the ability action is offered and accepted");
            Answer(game, ability);
            while (game.GetPendingDecisions().Any(d => d.Kind != SabberStoneCore.Model.Decisions.DecisionKind.Options)) Answer(game);
        }
        // Invoke: each Invoke counts; at the second and fourth the Galakrond card in the hand becomes its next row; the Hero Power effect runs.
        var game = Wave2Play.New(CardClass.WARLOCK);
        var player = game.Player1;
        Core2026Proof.Add(player, "DRG_600");
        Wave2Play.Play(game, player, "DRG_303");
        Check(player[GameTag.INVOKE_COUNTER] == 1 && player.BoardZone.Count(m => m.Card.Id == "DRG_238t12t2") == 2
            && player.HandZone.Any(c => c.Card.Id == "DRG_600"), "Invoke: counted, Galakrond's Malice summons two Imps, Galakrond not upgraded yet");
        var clone = game.CloneExact();
        Wave2Play.Play(game, player, "DRG_250");
        Check(player[GameTag.INVOKE_COUNTER] == 2 && player.HandZone.Any(c => c.Card.Id == "DRG_600t2"), "Invoke: the second Invoke upgrades Galakrond");
        Check(clone.Player1[GameTag.INVOKE_COUNTER] == 1 && clone.Player1.HandZone.Any(c => c.Card.Id == "DRG_600"), "Invoke: the clone keeps the counter of its moment");
        Wave2Play.Play(clone, clone.Player1, "DRG_250");
        Check(clone.Player1.HandZone.Any(c => c.Card.Id == "DRG_600t2"), "Invoke: the clone upgrades Galakrond as well");
        Wave2Play.Play(game, player, "DRG_218");
        Check(player[GameTag.INVOKE_COUNTER] == 4 && player.HandZone.Any(c => c.Card.Id == "DRG_600t3"), "Invoke: Invoke twice reaches four, Galakrond is fully upgraded");
        var upgraded = player.HandZone.First(c => c.Card.Id == "DRG_600t3");
        Wave2Play.PlayHeld(game, player, upgraded);
        Check(player.Hero.Card.Id == "DRG_600t3" && player.Hero.Armor == 5 && player.Hero.HeroPower.Card.Id == "DRG_238p3" && player.Hero.Weapon?.Card.Id == "DRG_238ht",
            "Galakrond: the upgraded hero card gives Armor, Galakrond's Malice and the 5/2 Claw");
        game = Wave2Play.New(CardClass.PRIEST);
        Wave2Play.Play(game, game.Player1, "DRG_303");
        Check(game.Player1[GameTag.INVOKE_COUNTER] == 1 && game.Player1.BoardZone.Count == 1, "Invoke: without a Galakrond the Invoke counts and does nothing");

        // Sidequest: five summoned minions complete it, the reward buffs the minions; it is a Secret slot, gone afterwards.
        game = Wave2Play.New(CardClass.PALADIN); player = game.Player1;
        Wave2Play.Play(game, player, "DRG_008");
        Check(player.SecretZone.ModernQuests.Count == 1, "Sidequest: in play");
        for (int i = 0; i < 5; i++) Wave2Play.Summon(player, "CS2_182");
        Check(player.SecretZone.ModernQuests.Count == 0 && player.BoardZone.All(m => m.AttackDamage == 5 && m.Health == 6), "Sidequest: five summons complete it, +1/+1 to the minions");

        // Questline: a stage is replaced by the next one at once, progress is not carried over; the last stage gives its card.
        game = Wave2Play.New(CardClass.WARRIOR); player = game.Player1;
        Wave2Play.Play(game, player, "SW_028");
        Check(player.SecretZone.ModernQuests.Single().Card.Id == "SW_028", "Questline: the first stage is in play");
        for (int i = 0; i < 3; i++) { Wave2Play.Play(game, player, "CS2_146"); foreach (var m in player.BoardZone.ToArray()) { player.BoardZone.Remove(m); player.SetasideZone.Add(m); } }
        Check(player.SecretZone.ModernQuests.Single().Card.Id == "SW_028t" && player.SecretZone.ModernQuests.Single().QuestProgress == 0, "Questline: three Pirates, the second stage is in play at 0");
        for (int i = 0; i < 3; i++) { Wave2Play.Play(game, player, "CS2_146"); foreach (var m in player.BoardZone.ToArray()) { player.BoardZone.Remove(m); player.SetasideZone.Add(m); } }
        Check(player.SecretZone.ModernQuests.Single().Card.Id == "SW_028t2" && game.Player2.Hero.Health == 26, "Questline: the second stage hit the enemy twice for 2");
        var cloneQ = game.CloneExact();
        for (int i = 0; i < 3; i++) { Wave2Play.Play(game, player, "CS2_146"); foreach (var m in player.BoardZone.ToArray()) { player.BoardZone.Remove(m); player.SetasideZone.Add(m); } }
        Check(player.SecretZone.ModernQuests.Count == 0 && player.HandZone.Any(c => c.Card.Id == "SW_028t5"), "Questline: the last stage gives Cap'n Rokara and is gone");
        Check(cloneQ.Player1.SecretZone.ModernQuests.Single().Card.Id == "SW_028t2", "Questline: the clone keeps the stage");

        // Titans: three abilities once each (one a turn without Windfury), then an attack; a half-used Titan is kept by a clone and a snapshot.
        game = Wave2Play.New(CardClass.MAGE); player = game.Player1;
        Wave2Play.Summon(game.Player2, "CS2_182");
        var titan = Wave2Play.Summon(player, "TTN_903");
        Check(!titan.CanAttack && player.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.ActivateOldGodTask>().Any(), "Titan: an action on the turn it arrives, no attack before the abilities are used");
        UseTitan(game, titan, 0);
        Check(titan[(GameTag)32700] == 1 && player.BoardZone.Count(m => m.Card.Id == "TTN_903t4") == 1, "Titan: the ability is used, Eonar's after-effect summons an Ancient");
        Check(!player.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.ActivateOldGodTask>().Any(), "Titan: no second action the same turn");
        var cloneT = game.CloneExact();
        var loadedT = Game.LoadSnapshot(game.SaveSnapshot());
        foreach (var g in new[] { game, cloneT, loadedT })
        {
            Wave2Play.End(g); Wave2Play.End(g);
            var t = g.Player1.BoardZone.First(m => m.Card.Id == "TTN_903");
            Check(t[(GameTag)32700] == 1 && g.Player1.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.ActivateOldGodTask>().Any(x => x.Source.Id == t.Id), "Titan: the half-used state survives a clone and a snapshot");
            UseTitan(g, t, 0); Wave2Play.End(g); Wave2Play.End(g);
            UseTitan(g, t, 0); Wave2Play.End(g); Wave2Play.End(g);
            Check(t[(GameTag)32700] == 7 && t.CanAttack && !g.Player1.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.ActivateOldGodTask>().Any(), "Titan: all three abilities used, the Titan attacks like any minion");
        }
        // Azerite Hawk (Excavate, wave 5 H5): the random Titan is one of the 12.
        game = Wave2Play.New(CardClass.MAGE); player = game.Player1;
        Wave2Play.Play(game, player, "WW_001t24");
        Check(player.HandZone.Count == 1 && TitanRules.IsTitanCard(player.HandZone[0].Card), "Azerite Hawk: gets a random Titan");
        // Retail generation bans (wiki: Titans are never randomly summoned, transformed into, Discovered or generated; Invoke cards and
        // Galakronds only for a player who started with one): no Titan in the match pool or in a "from the past" pool (GDB_857's
        // 10-Cost minions would otherwise offer Eonar); an Invoke card passes only for a player whose starting deck had one.
        Check(!Cards.RandomPool(game).All.Any(TitanRules.IsTitanCard), "Titans: never in the match's random pool");
        Check(!SabberStoneCore.CardSets.Standard.Wave4M17CardsGen.PastPool(player.Hero, CardType.MINION, c => c.Cost == 10).Any(TitanRules.IsTitanCard),
            "Titans: never Discovered from the past (GDB_857)");
        Check(!InvokeRules.StartedWithInvoke(player) && !InvokeRules.Generatable(Cards.FromId("DRG_303"), false)
            && InvokeRules.Generatable(Cards.FromId("DRG_303"), true) && InvokeRules.Generatable(Cards.FromId("CS2_023"), false),
            "Invoke cards: generated only for a player who started with an Invoke card or a Galakrond");
    }

    // The mechanics batch H2 built: Spellburst (a one-time trigger after the controller's first spell cast; the returned card has it again;
    // an excepted school keeps it) and Corrupt (a card in the hand that costs less than a card played is upgraded, buffs kept).
    private static void H2Mechanics()
    {
        var game = Wave2Play.New();
        var player = game.Player1;
        var student = Wave2Play.Summon(player, "SCH_231"); // Intrepid Initiate 1/2: Spellburst: +2 Attack
        var foeStudent = Wave2Play.Summon(game.Player2, "SCH_231");
        Wave2Play.Play(game, player, "CS2_023");
        Check(student.AttackDamage == 3 && foeStudent.AttackDamage == 1, "Spellburst: it fires after the owner's spell, not the opponent's minion");
        Wave2Play.Play(game, player, "CS2_023");
        Check(student.AttackDamage == 3, "Spellburst: it fires once");
        Wave2Play.Play(game, player, "SCH_248", foeStudent);
        Wave2Play.Play(game, player, "CS2_023");
        Check(player.HandZone.Any(c => c.Card.Id == "SCH_248") && player.BoardZone.All(m => m.Card.Id != "SCH_248"), "Spellburst: Pen Flinger returns to the hand");
        var kara = Wave2Play.Summon(player, "GDB_127"); // Spellburst, Shadow spells do not remove it
        int health = kara.Health;
        Wave2Play.Play(game, player, "CS2_057", Wave2Play.Summon(game.Player2, "CS2_182"));
        Wave2Play.Play(game, player, "CS2_023");
        Wave2Play.Play(game, player, "CS2_023");
        Check(kara.Health == health + 4, "Spellburst: a Shadow spell fires the Spellburst but keeps it, the next spell fires it a second time and ends it: " + health + " -> " + kara.Health);
        game = Wave2Play.New(); player = game.Player1;
        var cobra = (Minion)Core2026Proof.Add(player, "DMF_083"); // Dancing Cobra 2: Corrupt: Poisonous
        Enchant(game, cobra);
        var gryphon = Core2026Proof.Add(player, "DMF_064"); // Carousel Gryphon 5
        Wave2Play.Play(game, player, "CS2_186"); // a 7-Cost minion corrupts both
        var cobraAfter = (Minion)game.IdEntityDic[cobra.Id];
        Check(cobraAfter.Card.Id == "DMF_083t" && cobraAfter.Poisonous && cobraAfter.AttackDamage == cobra.Card.ATK + 2 && game.IdEntityDic[gryphon.Id].Card.Id == "DMF_064t",
            "Corrupt: a card costing less than the played card is upgraded in the hand and keeps its buffs: " + cobraAfter.Card.Id + " " + cobraAfter.AttackDamage);
        var before = Core2026Proof.Add(player, "DMF_064");
        Wave2Play.Play(game, player, "CS2_182"); // 4 is not more than 5
        Check(game.IdEntityDic[before.Id].Card.Id == "DMF_064", "Corrupt: a card that costs no more than the Corrupt card does not upgrade it");
    }


    // The mechanics batch H3 built: Starships (StarshipRules). The first Starship Piece that dies builds a Dormant-like Starship that gains the
    // stats and effects of the pieces that die while it is built; a launch (5 Mana, the Old Gods' action) wakes it as a minion with them; the
    // next piece builds a new Starship that carries nothing of the old one. A clone and a snapshot load go on alike while it is being built.
    private static void H3Mechanics()
    {
        var game = Wave2Play.New();
        var player = game.Player1;
        Check(!StarshipRules.IsBuilding(player), "Starship: none is being built before a Piece dies");
        Kill(game, Wave2Play.Summon(player, "GDB_101")); // Dimensional Core 2/2 Divine Shield
        var ship = StarshipRules.Building(player);
        Check(ship != null && ship.IsDormant && ship.AttackDamage == 2 && ship.Health == 2 && StarshipRules.IsBuilding(player), "Starship: the first dying Piece builds a Starship with its stats");
        Kill(game, Wave2Play.Summon(game.Player2, "GDB_101"));
        Check(!StarshipRules.IsBuilding(game.Player2) || game.Player2.BoardZone.Count == 1, "Starship: a Piece of the opponent builds the opponent's own Starship");
        Kill(game, Wave2Play.Summon(player, "GDB_105")); // Shattershard Turret 2/4 Rush, Windfury
        ship = StarshipRules.Building(player);
        Check(ship.AttackDamage == 4 && ship.Health == 6 && StarshipRules.PiecesOf(ship).Count == 2 && !ship.HasDivineShield && !ship.IsRush,
            "Starship: the stats of every Piece add up; the effects wait for the launch: " + ship.AttackDamage + "/" + ship.Health);
        Wave2Play.RoundTrip(game, "Starship being built", g => Check(StarshipRules.PiecesOf(StarshipRules.Building(g.Player1)).Count == 2, "Starship: the pieces survive a clone and a snapshot"));
        var loaded = Game.LoadSnapshot(game.SaveSnapshot());
        var clone = game.CloneExact();
        foreach (var copy in new[] { game, loaded, clone })
        {
            var p = copy.Player1;
            p.BaseMana = 10; p.UsedMana = 0;
            var s = StarshipRules.Building(p);
            Check(StarshipRules.CanLaunch(p, s) && p.Options().Any(o => o is SabberStoneCore.Tasks.PlayerTasks.ActivateOldGodTask && o.Source.Id == s.Id), "Starship: it can be launched for 5 Mana (offered as an option)");
            Check(copy.Process(p.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.ActivateOldGodTask>().First(o => o.Source.Id == s.Id)), "Starship: launch");
            s = (Minion)copy.IdEntityDic[s.Id];
            Check(!s.IsDormant && s.HasDivineShield && s.IsRush && s.HasWindfury && s.AttackDamage == 4 && s.Health == 6 && p.RemainingMana == 5 && !StarshipRules.IsBuilding(p) && StarshipRules.Launched(p) == 1,
                "Starship: launched it is a minion with the stats and effects of its pieces for 5 Mana; none is being built");
        }
        // A new Starship after a launch carries nothing of the old one; "your next launch costs (2) less" lowers the next launch.
        var player2 = game.Player1;
        Kill(game, Wave2Play.Summon(player2, "GDB_100")); // Arkonite Defense Crystal 3/4 Taunt, Deathrattle: gain 4 Armor
        var next = StarshipRules.Building(player2);
        Check(next != null && next.Id != ship.Id && next.AttackDamage == 3 && next.Health == 4 && StarshipRules.PiecesOf(next).Count == 1, "Starship: after a launch the next Piece builds a new Starship");
        StarshipRules.DiscountNextLaunch(player2, 2);
        Check(StarshipRules.NextLaunchCost(player2) == 3, "Starship: a discount lowers the next launch");
        game.Player1.BaseMana = 10; game.Player1.UsedMana = 0;
        Check(game.Process(player2.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.ActivateOldGodTask>().First(o => o.Source.Id == next.Id)) && player2.RemainingMana == 7 && next.HasTaunt,
            "Starship: the discounted launch costs 3");
        Kill(game, next);
        Check(player2.Hero.Armor >= 4, "Starship: a Piece's Deathrattle is the launched Starship's Deathrattle");
    }

    // The mechanics batch H5 built: Finale (played with exactly all the Mana), Quickdraw (played the turn it entered the hand) and Excavate
    // (the player's counter picks the Treasure tier; the counter lives through a clone and a snapshot).
    private static void H5Mechanics()
    {
        static IPlayable PlayWith(Game game, Controller player, string id, int mana, ICharacter target = null, IPlayable held = null)
        {
            var source = held ?? Core2026Proof.Add(player, id);
            player.BaseMana = mana; player.UsedMana = 0; player.TemporaryMana = 0;
            var task = player.Options().FirstOrDefault(t => t.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.PLAY_CARD
                && t.Source?.Id == source.Id && t.Target?.Id == target?.Id);
            Check(task != null && game.Process(task), "legal play of " + id + " with " + mana + " Mana");
            return source;
        }
        // Finale: Audio Medic (2 Mana) gains Lifesteal only when the 2 Mana was all the player had.
        var game = Wave2Play.New();
        PlayWith(game, game.Player1, "ETC_325", 2);
        Check(game.Player1.BoardZone[0].HasLifeSteal, "Finale: played with exactly all the Mana");
        game = Wave2Play.New();
        PlayWith(game, game.Player1, "ETC_325", 3);
        Check(!game.Player1.BoardZone[0].HasLifeSteal, "Finale: not with Mana to spare");
        // Quickdraw: Horseshoe Slinger hits a second minion only in the turn it entered the hand.
        game = Wave2Play.New();
        for (int i = 0; i < 3; i++) Wave2Play.Summon(game.Player2, "CS2_182");
        PlayWith(game, game.Player1, "WW_900", 10);
        Check(game.Player2.BoardZone.Count(m => m.Damage == 2) == 2, "Quickdraw: played the turn it was drawn: two minions are hit");
        game = Wave2Play.New();
        for (int i = 0; i < 3; i++) Wave2Play.Summon(game.Player2, "CS2_182");
        var late = Core2026Proof.Add(game.Player1, "WW_900");
        Wave2Play.End(game); Wave2Play.End(game);
        PlayWith(game, game.Player1, "WW_900", 10, null, late);
        Check(game.Player2.BoardZone.Count(m => m.Damage == 2) == 1, "Quickdraw: held over a turn: one minion is hit");
        // Excavate: Common, Rare, Epic, then the class Legendary (a class without one loops after Epic); the counter is the player's.
        game = Wave2Play.New(CardClass.WARRIOR);
        var costs = new List<int>();
        for (int i = 0; i < 4; i++)
        {
            PlayWith(game, game.Player1, "WW_001", 10);
            costs.Add(game.Player1.HandZone.Last().Cost);
        }
        Check(costs.SequenceEqual(new[] { 1, 2, 3, 4 }) && game.Player1.HandZone.Last().Card.Id == "WW_001t27"
            && SabberStoneCore.Actions.ExcavateRules.Times(game.Player1) == 4, "Excavate: Common, Rare, Epic, class Legendary: " + string.Join(",", costs));
        game = Wave2Play.New(CardClass.DRUID);
        for (int i = 0; i < 4; i++) PlayWith(game, game.Player1, "WW_001", 10);
        Check(game.Player1.HandZone.Last().Cost == 1, "Excavate: a class without a Legendary Treasure starts over after Epic");
        // The counter goes through a clone and a snapshot: the third Excavation is Epic in each.
        game = Wave2Play.New(CardClass.WARRIOR);
        for (int i = 0; i < 2; i++) PlayWith(game, game.Player1, "WW_001", 10);
        var loaded = Game.LoadSnapshot(game.SaveSnapshot());
        var clone = game.CloneExact();
        foreach (var copy in new[] { game, loaded, clone })
        {
            PlayWith(copy, copy.Player1, "WW_001", 10);
            Check(copy.Player1.HandZone.Last().Cost == 3 && SabberStoneCore.Actions.ExcavateRules.Times(copy.Player1) == 3,
                "Excavate: the counter lives in the game, a snapshot and a clone: the third Excavation is Epic");
        }
        // Excavate wakes Slagmaw 2 turns sooner and brings Pile of Bones back.
        game = Wave2Play.New(CardClass.WARRIOR);
        var slag = PlayWith(game, game.Player1, "WW_375", 10);
        var dormant = game.Player1.BoardZone[0];
        Check(dormant.IsDormant && SabberStoneCore.Actions.DormantRules.TurnsRemaining(dormant) == 6, "Slagmaw is Dormant for 6 turns");
        PlayWith(game, game.Player1, "WW_001", 10);
        Check(SabberStoneCore.Actions.DormantRules.TurnsRemaining(dormant) == 4, "Excavate: Slagmaw awakens 2 turns sooner");
        game = Wave2Play.New(CardClass.DEATHKNIGHT);
        var pile = Wave2Play.Summon(game.Player1, "WW_324");
        Kill(game, pile);
        Check(game.Player1.BoardZone.Count == 0, "Pile of Bones dies");
        PlayWith(game, game.Player1, "WW_001", 10);
        Check(game.Player1.BoardZone.Count(m => m.Card.Id == "WW_324") == 1, "Excavate: Pile of Bones is resummoned after the next Excavation");
    }

    private static void Hit(Game game, Controller player, Minion attacker, ICharacter target)
    {
        attacker.IsExhausted = false;
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.MinionAttackTask.Any(player, attacker, target)), "attack accepted");
    }

    // The mechanics batch H4 built: Honorable Kill (exactly lethal damage to a minion on the owner's turn, the effect at once), Frenzy (the first
    // time a minion survives damage), Forgetful (a coin flip sends the attack to another enemy) and Aranna's redirect of hero damage.
    private static void H4Mechanics()
    {
        var game = Wave2Play.New();
        var player = game.Player1;
        var private1 = Wave2Play.Summon(player, "AV_121"); // Gnome Private 1/3: Honorable Kill: +2 Attack
        var wisp = Wave2Play.Summon(game.Player2, "CS2_231"); // 1/1
        Hit(game, player, private1, wisp);
        Check(private1.AttackDamage == 3, "Honorable Kill: the attack that deals exactly the minion's Health triggers it: " + private1.AttackDamage);
        var big = Wave2Play.Summon(game.Player2, "CS2_182"); // 4/5
        big.Damage = 4; // 1 Health left
        var private2 = Wave2Play.Summon(player, "AV_121");
        private2.AttackDamage = 3;
        Hit(game, player, private2, big);
        Check(private2.AttackDamage == 3, "Honorable Kill: overkill (3 damage on 1 Health) does not trigger it");
        var small = Wave2Play.Summon(game.Player2, "CS2_182");
        small.Damage = 2; // 3 Health: exactly the 3 Attack
        var private3 = Wave2Play.Summon(player, "AV_121");
        private3.AttackDamage = 3;
        Hit(game, player, private3, small);
        Check(private3.AttackDamage == 5, "Honorable Kill: 3 damage on 3 Health triggers it again: " + private3.AttackDamage);
        // Korrak resummons itself unless it was Honorably Killed; the opponent's turn never counts.
        game = Wave2Play.New(); player = game.Player1;
        var korrak = Wave2Play.Summon(player, "AV_143"); // 3/5
        korrak.Damage = 2;
        Wave2Play.Play(game, player, "AV_259", korrak); // Frostbite: 3 damage on 3 Health, Honorable Kill
        Check(player.BoardZone.Count == 0, "Honorable Kill: Korrak that was Honorably Killed is not resummoned");
        korrak = Wave2Play.Summon(player, "AV_143");
        korrak.Damage = 3;
        Wave2Play.Play(game, player, "AV_259", korrak); // 3 damage on 2 Health: overkill
        Check(player.BoardZone.Count == 1 && player.BoardZone[0].Card.Id == "AV_143", "Honorable Kill: Korrak that died to overkill is resummoned");
        // Arcane Burst (the hero power) grows through the same rule.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "AV_200");
        var target = Wave2Play.Summon(game.Player2, "CS2_182");
        target.Damage = 3;
        Check(game.Process(player.Options().First(o => o.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.HERO_POWER && o.Target?.Id == target.Id)),
            "Arcane Burst on a 2 Health minion");
        Check(player.Hero.HeroPower[GameTag.TAG_SCRIPT_DATA_NUM_1] == 4, "Honorable Kill: Arcane Burst's damage grows by 2: " + player.Hero.HeroPower[GameTag.TAG_SCRIPT_DATA_NUM_1]);
        // Frenzy: once, only when the minion survives; a Divine Shield that absorbs the hit does not count.
        game = Wave2Play.New(); player = game.Player1;
        var initiate = Wave2Play.Summon(player, "BAR_025"); // Sunwell Initiate: Frenzy: gain Divine Shield
        Check(!initiate.HasDivineShield, "Frenzy: no shield before the damage");
        SabberStoneCore.Actions.Generic.DamageCharFunc(game.Player2.Hero, initiate, 1, false);
        Check(initiate.HasDivineShield, "Frenzy: the first damage the minion survives triggers it");
        initiate.HasDivineShield = false;
        SabberStoneCore.Actions.Generic.DamageCharFunc(game.Player2.Hero, initiate, 1, false);
        Check(!initiate.HasDivineShield, "Frenzy: it triggers only once");
        var peon = Wave2Play.Summon(player, "BAR_022");
        peon.HasDivineShield = true;
        SabberStoneCore.Actions.Generic.DamageCharFunc(game.Player2.Hero, peon, 1, false);
        Check(peon.HasDivineShield == false && peon.Damage == 0 && peon[SabberStoneCore.Actions.FrenzyRules.Spent] == 0, "Frenzy: damage a Divine Shield absorbs does not trigger it");
        int hand = player.HandZone.Count;
        SabberStoneCore.Actions.Generic.DamageCharFunc(game.Player2.Hero, peon, peon.Health, false);
        game.DeathProcessingAndAuraUpdate();
        Check(player.HandZone.Count == hand, "Frenzy: damage that kills the minion does not trigger it");
        // Forgetful: about half the attacks hit another enemy; alone the hero is always hit.
        int wrong = 0;
        for (int seed = 1; seed <= 60; seed++)
        {
            game = Wave2Play.New(seed: seed); player = game.Player1;
            var ogre = Wave2Play.Summon(player, "GVG_065");
            Wave2Play.Summon(game.Player2, "CS2_186");
            Hit(game, player, ogre, game.Player2.Hero);
            if (game.Player2.Hero.Health == 30) wrong++;
        }
        Check(wrong > 15 && wrong < 45, "Forgetful: the Ogre attacks the wrong enemy about half of the time: " + wrong + " of 60");
        game = Wave2Play.New(); player = game.Player1;
        var lone = Wave2Play.Summon(player, "GVG_065");
        Hit(game, player, lone, game.Player2.Hero);
        Check(game.Player2.Hero.Health == 26, "Forgetful: with no other enemy the attack goes where it was aimed");
        // Aranna: damage her owner's hero takes on its owner's turn goes to a random enemy.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Summon(player, "VAC_501");
        SabberStoneCore.Actions.Generic.DamageCharFunc(player.Hero, player.Hero, 5, false);
        Check(player.Hero.Health == 30 && game.Player2.Hero.Health == 25, "Aranna: the damage her owner's hero takes on their turn is redirected to the enemy");
    }

    private static void Enchant(Game game, IPlayable card) =>
        SabberStoneCore.Actions.Generic.AddEnchantmentBlock(game, Cards.FromId("RLK_955e"), card, card);

    // No earlier card takes a new wave-5 row's dbf as its identity; the wave's own snapshot continuation keys are counted.
    private static void Keys(IReadOnlyCollection<string> all)
    {
        var registry = typeof(Card).Assembly.GetType("SabberStoneCore.Model.Snapshots.ContinuationRegistry");
        var lazy = registry.GetField("Instance", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var instance = lazy.GetType().GetProperty("Value").GetValue(lazy);
        var keys = ((IDictionary)registry.GetField("_definitions", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance)).Keys.Cast<string>().ToArray();
        string Owner(string key) => key.StartsWith("card/", StringComparison.Ordinal) ? key.Substring(5, key.IndexOf('/', 5) - 5) : null;
        var newDbfs = new HashSet<int>(all.Where(AddedCards.IsNewRow).Select(id => Cards.FromId(id).AssetId));
        var taken = Cards.All.Where(c => !AddedCards.IsNewRow(c.Id) && newDbfs.Contains(c.Identity)).Select(c => c.Id).Take(5).ToArray();
        Check(taken.Length == 0, "no earlier card takes a wave-5 row's dbf as its identity: " + string.Join(",", taken));
        Console.WriteLine($"PASS cards wave 5 keys: identity keys of earlier cards; {keys.Count(k => AddedCards.WaveOf(Owner(k)) == 5)} keys of wave-5 definitions");
    }
}
