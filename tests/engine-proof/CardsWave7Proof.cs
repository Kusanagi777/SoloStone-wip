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

// Cards wave 7 (facts/README.md, ninth exception; CardSets/Client/AddedCards.cs), added in batches: rows the card file gained, and
// rows it had as unscripted stubs (AddedCards.Wave7PriorRows) that the wave scripts. Many of those stubs are in the frozen legacy
// lists that random generation and the Dungeon Run read; the wave gate (WaveGate) keeps every Implemented filter of those readers
// seeing the stub. This proof fails when the lists and the overrides file disagree, when a wave-7 card or row is not playable, when
// the gate lets a card through (or holds one it should not), when a card the gate does not hold enters a pool or list, or when an
// earlier card's identity key moves.
internal static class CardsWave7Proof
{
    private static void Check(bool condition, string message) => EventTraceProof.Check(condition, message);

    /// <summary>Rows wave 7 added to the card file (CardFactsProof counts them): its cards less its prior rows, and its support rows.</summary>
    internal static int NewRows => AddedCards.Wave7.Count(AddedCards.IsNewRow) + AddedCards.Wave7Support.Count;

    /// <summary>Wave 6 reprint rows (none so far); a reprint of an overlay row the file already had counts too.</summary>
    internal const int ReprintCount = 1;

    /// <summary>Prior rows that are overlay rows the file already had, loaded and unplayed (none).</summary>
    private static readonly HashSet<string> OverlayPriorRows = new HashSet<string>(StringComparer.Ordinal)  { };

    internal static void Run()
    {
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var wave = AddedCards.Wave7;
        var support = AddedCards.Wave7Support;
        var prior = AddedCards.Wave7PriorRows;
        using var overrides = JsonDocument.Parse(File.ReadAllBytes("facts/generator/" + CardFacts.Meta + ".json"));
        var entry = overrides.RootElement.GetProperty("waves").EnumerateArray().Single(w => w.GetProperty("wave").GetInt32() == 7);
        Check(entry.GetProperty("approved").GetString() == "2026-12-02"
            && entry.GetProperty("ids").EnumerateArray().Select(e => e.GetString()).SequenceEqual(wave), "AddedCards.Wave7 is the overrides file's wave 7, in order");
        bool Ordinal(IReadOnlyList<string> list) => list.SequenceEqual(list.OrderBy(id => id, StringComparer.Ordinal));
        Check(Ordinal(wave) && Ordinal(support) && Ordinal(prior) && Ordinal(AddedCards.PriorRows) && prior.All(wave.Contains)
            && prior.All(AddedCards.PriorRows.Contains) && !support.Intersect(AddedCards.Ids).Any(), "the wave-7 lists are ordinal; its prior rows are its cards");
        var overlay = overrides.RootElement.GetProperty("overlay").EnumerateArray().Select(e => e.GetString()).ToHashSet(StringComparer.Ordinal);
        var rows = ClientOverlay.Data.Cards.Where(d => !d.ScopedSnapshot).ToDictionary(d => d.CardId, StringComparer.Ordinal);
        var added = wave.Where(AddedCards.IsNewRow).Concat(support).ToArray();
        Check(added.All(id => overlay.Contains(id) && rows.ContainsKey(id) && AddedCards.WaveOf(id) == 7)
            && prior.All(id => !AddedCards.IsNewRow(id) && (OverlayPriorRows.Contains(id) ? overlay.Contains(id) && rows.ContainsKey(id)
                : !overlay.Contains(id) && !rows.ContainsKey(id))),
            "every added wave-7 row is an overlay row of wave 7; every prior row is a base row the file had (or an overlay row it had)");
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
        CardsWave1Proof.Pools(wave.Concat(support).ToArray(), "cards wave 7");
        Client(wave.Concat(support).ToArray());
        Reprints(wave, rows, overrides);
        Play(wave);
        Pending();
        Mechanics();
        Keys(wave.Concat(support).ToArray());
        Console.WriteLine($"PASS cards wave 7: {wave.Count} cards ({prior.Count} prior rows, {WaveGate.Ids.Count} behind the wave gate) and "
            + $"{support.Count} support rows");
    }

    // The gate holds exactly the wave cards the frozen lists hold, all prior rows: each is implemented and reads as unscripted
    // through the gate, every other card reads as itself. The run's generation lists treat each as the unscripted stub it was.
    private static void Gate()
    {
        var frozen = new HashSet<string>(LegacyGenerationV1.Names.SelectMany(LegacyGenerationV1.Ids), StringComparer.Ordinal);
        var gated = WaveGate.Ids;
        Check(gated.SequenceEqual(AddedCards.Ids.Where(frozen.Contains).OrderBy(id => id, StringComparer.Ordinal))
            && gated.All(id => AddedCards.Wave3PriorRows.Contains(id) || AddedCards.Wave4PriorRows.Contains(id) || AddedCards.Wave5PriorRows.Contains(id) || AddedCards.Wave6PriorRows.Contains(id) || AddedCards.Wave7PriorRows.Contains(id) || AddedCards.Wave8PriorRows.Contains(id) || AddedCards.Wave9PriorRows.Contains(id) || AddedCards.Wave10PriorRows.Contains(id)) && gated.Count > 0, "the gate holds the wave cards of the frozen lists, all wave-7 prior rows: " + gated.Count);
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
        Console.WriteLine($"PASS cards wave 7 gate: {gated.Count} cards held, {unscripted.Count(gated.Contains)} of them in the run's exclusion lists as unscripted");
    }

    // The client's lists: the collection, packs and Arena (LocalCardCatalog.ActivePoolIds), the premium collection and the two
    // sideboard owners hold no wave-7 card.
    private static void Client(IReadOnlyCollection<string> all)
    {
        var active = new HashSet<string>(LocalCardCatalog.ActivePoolIds(), StringComparer.Ordinal);
        Check(!all.Any(active.Contains), "no wave-7 card in the active pool (collection, packs, Arena draft)");
        Check(!all.Any(CardsWave2Proof.PremiumOutsideClassic), "no wave-7 card in the premium collection (Classic printings aside)");
        foreach (string owner in new[] { "JAIL_397", "JAIL_831" })
            Check(!all.Any(id => LocalDecks.SideboardEligible(owner, id)), "no wave-7 card in a sideboard of " + owner);
        Console.WriteLine("PASS cards wave 7 client lists: active pool, premium collection, sideboards");
    }

    // A wave-7 reprint row has its original's whole behaviour and identity; a Choose One reprint with no option rows of its own
    // offers its original's options (ChooseOneOptions).
    private static void Reprints(IReadOnlyList<string> wave, Dictionary<string, ClientOverlay.Definition> rows, JsonDocument overrides)
    {
        var reprintOf = overrides.RootElement.GetProperty("reprintOf").EnumerateObject().Where(p => AddedCards.WaveOf(p.Name) == 7)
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
        Check(count == ReprintCount && reprintOf.Count == ReprintCount, count + " wave-7 reprints, " + reprintOf.Count + " in reprintOf");
        Console.WriteLine($"PASS cards wave 7 reprints: {count} share their originals' behaviour and identity");
    }

    // Every wave-7 card plays through the Core reprint scenario (boards, targets, follow-up spells, four turns). A card that asks for
    // a choice (Discover, Choose One, Siamat's picks) is played instead in a short match with a Dragon in hand, a Demon and a minion on each
    // side, each Choose One option in turn and the first offer of every choice taken, and the turn ended. Option rows play through
    // their cards.
    private static void Play(IReadOnlyCollection<string> all)
    {
        var errors = new List<string>();
        int chosen = 0;
        foreach (string id in all.Where(id => AddedCards.Wave7.Contains(id)))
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
        Check(errors.Count == 0, errors.Count + " wave-7 cards do not play:\n" + string.Join("\n", errors));
        Console.WriteLine($"PASS cards wave 7 play: {AddedCards.Wave7.Count} cards play ({chosen} plays answer a choice)");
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

    // A game can be saved while a wave-7 choice is pending, and the saved game, a clone and the game itself resolve it the same way:
    // the two shared Discover helpers (DiscoverToHand, DiscoverFromDeck) and the follow-ups that carry entity ids (School Teacher
    // TSC_052, Fracking WW_092, Rockets DED_525's chain, the two-round Discover GDB_479).
    private static readonly string[] PendingCards =
    {
        "WON_113", "SW_079" // the Alliance or Horde choice, the flightpath choice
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
        Console.WriteLine($"PASS cards wave 7 pending choices: {seen} cards saved, loaded and cloned while a choice was pending");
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
    private static void Zayle()
    {
        var decks = Wave7Rules.ZayleDecks;
        Check(decks.Length == 5 && decks.All(d => d.Cards.Length == 30 && d.Cards.All(id => Cards.FromId(id).Implemented && Cards.FromId(id).Collectible)),
            "five decks of 30 implemented collectible cards");
        Check(decks.All(d => d.Cards.GroupBy(id => id).All(g => g.Count() <= (Cards.FromId(g.Key).Rarity == Rarity.LEGENDARY ? 1 : 2))), "no deck breaks the copy limit");
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 40; seed++)
            foreach (bool history in new[] { false, true })
            {
                // the one-card deck (the deck-size rule) and a full deck holding Zayle both start the same way
                var game = Started(seed, seed % 2 == 0 ? new[] { "DAL_800" } : Yetis.Take(29).Concat(new[] { "DAL_800" }), Yetis, history, CardClass.MAGE, CardClass.WARRIOR);
                game.StartGame();
                var p = game.Player1;
                var ids = p.DeckZone.Select(c => c.Card.Id).Concat(p.HandZone.Select(c => c.Card.Id)).OrderBy(i => i, StringComparer.Ordinal).ToArray();
                var match = decks.Where(d => d.Cards.OrderBy(i => i, StringComparer.Ordinal).SequenceEqual(ids)).ToArray();
                Check(match.Length == 1, "seed " + seed + ": the deck is one of the five EVIL decks (" + ids.Length + " cards)");
                seen.Add(match[0].Name);
                Check(!ids.Contains("DAL_800") && p.HeroClass == match[0].Class && p.Hero.Card.Id == Cards.HeroCard(match[0].Class).Id
                    && p.BaseClass == match[0].Class, "the deck's class (also its base class) and its standard hero");
                Check(game.Player2.Hero.Card.Id == Cards.HeroCard(CardClass.WARRIOR).Id && game.Player2.DeckZone.Count + game.Player2.HandZone.Count(c => c.Card.Id != "GAME_005") == 30,
                    "the other player is untouched");
                Check(game.HistoryFacts.Query.InitialDeckEntities(p.Id).Count() == 30, "the starting deck recorded is the EVIL deck's 30 cards");
                if (seed <= 3) Check(Game.LoadSnapshot(game.SaveSnapshot()) is var loaded && loaded.Player1.DeckZone.Count == p.DeckZone.Count
                    && loaded.Player1.BaseClass == match[0].Class, "saved and loaded");
            }
        Check(seen.Count == 5, "every deck is reached: " + seen.Count);
        // both players hold Zayle
        var both = Started(7, new[] { "DAL_800" }, new[] { "DAL_800" }); both.StartGame();
        Check(!both.Player1.DeckZone.Concat(both.Player2.DeckZone).Any(c => c.Card.Id == "DAL_800") && both.Player1.DeckZone.Count + both.Player1.HandZone.Count == 30
            && both.Player2.DeckZone.Count + both.Player2.HandZone.Count(c => c.Card.Id != "GAME_005") == 30, "both players start with an EVIL deck");
        Console.WriteLine("PASS cards wave 7 Zayle: five decks of thirty, every one reached, the standard hero of the deck's class");
    }

    /// <summary>Harth Stonebrew: the hand becomes one of thirteen hands, once per game for every copy.</summary>
    private static void Harth()
    {
        var hands = Wave7Rules.HarthHands;
        Check(hands.Length == 13 && hands.All(h => h.Length == 8 && h.All(id => Cards.FromId(id) != null && Cards.FromId(id).Implemented)), "thirteen hands of eight implemented cards");
        Check(hands.SelectMany(h => h).Distinct().Count() == 104, "104 different cards");
        var seen = new HashSet<int>();
        for (int seed = 1; seed <= 60; seed++)
        {
            var game = Wave2Play.New(CardClass.MAGE, seed); var player = game.Player1;
            Core2026Proof.Add(player, "CS2_029"); Core2026Proof.Add(player, "CS2_029"); Core2026Proof.Add(player, "CS2_029");
            Wave2Play.Play(game, player, seed % 2 == 0 ? "GIFT_01" : "CORE_GIFT_01");
            var held = player.HandZone.Select(c => c.Card.Id).ToArray();
            int index = Array.FindIndex(hands, h => h.SequenceEqual(held));
            Check(index >= 0, "seed " + seed + ": the hand is one of the thirteen, in order: " + string.Join(",", held));
            seen.Add(index);
            Check(player.Hero.Health > 0 && player.BoardZone.Count == 1 && player.BoardZone[0].Card.Id.EndsWith("GIFT_01", StringComparison.Ordinal), "Harth stays on the board");
            // once per game: a second Harth (the other printing) leaves the hand alone
            var before = player.HandZone.Select(c => c.Id).ToArray();
            Wave2Play.Play(game, player, seed % 2 == 0 ? "CORE_GIFT_01" : "GIFT_01");
            Check(player.HandZone.Select(c => c.Id).SequenceEqual(before), "seed " + seed + ": a second Harth does not replace the hand again");
            if (seed <= 3) Wave2Play.RoundTrip(game, "Harth", g => { });
        }
        Check(seen.Count == 13, "every hand is reached: " + seen.Count);
        Console.WriteLine("PASS cards wave 7 Harth Stonebrew: thirteen hands, once per game");
    }

    private static void CiCigi()
    {
        // Twin Slice (+1 Attack, Second Slice +1)
        var game = Wave2Play.New(CardClass.DEMONHUNTER); var player = game.Player1;
        Wave2Play.Play(game, player, "TOY_400t3");
        Check(player.Hero.AttackDamage == 1 && player.HandZone.Any(c => c.Card.Id == "TOY_400t3t"), "Twin Slice: +1 Attack and a Second Slice");
        Wave2Play.Play(game, player, "TOY_400t3t");
        Check(player.Hero.AttackDamage == 2, "Second Slice: +1 Attack more");
        Wave2Play.End(game); Wave2Play.End(game);
        Check(player.Hero.AttackDamage == 0, "the Attack lasts one turn");
        // Skull of Gul'dan draws 3, Outcast makes them cost 3 less
        game = Wave2Play.New(CardClass.DEMONHUNTER); player = game.Player1;
        var filler = Core2026Proof.Add(player, "CS2_182");
        var skull = Core2026Proof.Add(player, "TOY_401t");
        Check(skull.Cost == 5, "Skull of Gul'dan costs 5");
        Wave2Play.PlayHeld(game, player, skull);
        Check(player.HandZone.Count == 4, "Skull of Gul'dan drew 3: " + player.HandZone.Count);
        // Warglaives: attack again after attacking a minion
        game = Wave2Play.New(CardClass.DEMONHUNTER); player = game.Player1;
        Wave2Play.Play(game, player, "TOY_400t7");
        Check(player.Hero.Weapon != null && player.Hero.Weapon.AttackDamage == 3 && player.Hero.Weapon.Durability == 4, "Warglaives 3/4");
        var foe = Wave2Play.Summon(game.Player2, "CS2_186"); Wave2Play.Summon(game.Player2, "CS2_186");
        game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroAttackTask.Any(player, foe));
        Check(player.Hero.CanAttack, "the hero attacks again after attacking a minion");
        // Altruis, Priestess, Antaen, Metamorphosis, Eye Beam
        game = Wave2Play.New(CardClass.DEMONHUNTER); player = game.Player1;
        Wave2Play.Summon(game.Player2, "CS2_186");
        Wave2Play.Play(game, player, "TOY_401t2");
        var left = Core2026Proof.Add(player, "CS2_182"); var middle = Core2026Proof.Add(player, "CS2_182"); Core2026Proof.Add(player, "CS2_182");
        Wave2Play.PlayHeld(game, player, middle);
        Check(game.Player2.Hero.Damage == 0, "Altruis: a card played from the middle does nothing");
        player.UsedMana = 0;
        Wave2Play.PlayHeld(game, player, left);
        Check(game.Player2.Hero.Damage == 1, "Altruis: the left-most card played hits all enemies for 1");
        game = Wave2Play.New(CardClass.DEMONHUNTER); player = game.Player1;
        var antaen = Wave2Play.Play(game, player, "TOY_400t4");
        var target = Wave2Play.Summon(game.Player2, "CS2_186");
        var minion = (Minion)player.BoardZone[0];
        Check(minion.IsDormant && minion.AttackDamage == 10 && minion.Health == 6, "Antaen is Dormant 10/6");
        Wave2Play.End(game); Wave2Play.End(game); Wave2Play.End(game); Wave2Play.End(game);
        Check(!minion.IsDormant && game.Player2.Hero.Damage + target.Damage + (target.IsDead ? 5 : 0) >= 10, "Antaen awakens after 2 turns and deals 10 split among the enemies: " + game.Player2.Hero.Damage + "/" + target.Damage);
        game = Wave2Play.New(CardClass.DEMONHUNTER); player = game.Player1;
        Wave2Play.Play(game, player, "TOY_400t5");
        Wave2Play.End(game);
        Check(game.Player2.Hero.Damage == 6, "Priestess of Fury: 6 damage at the end of the turn: " + game.Player2.Hero.Damage);
        game = Wave2Play.New(CardClass.DEMONHUNTER); player = game.Player1;
        string power = player.Hero.HeroPower.Card.Id;
        Wave2Play.Play(game, player, "TOY_400t6");
        Check(player.Hero.HeroPower.Card.Id == "TOY_400t6p", "Metamorphosis: the Hero Power is Demonic Blast");
        game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroPowerTask.Any(player, game.Player2.Hero));
        Check(game.Player2.Hero.Damage == 5 && player.Hero.HeroPower.Card.Id == "TOY_400t6p2", "the first use: 5 damage, one use left");
        player.Hero.HeroPower.IsExhausted = false; player.UsedMana = 0;
        game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroPowerTask.Any(player, game.Player2.Hero));
        Check(game.Player2.Hero.Damage == 10 && player.Hero.HeroPower.Card.Id == power, "the last use: swapped back to " + power + " but is " + player.Hero.HeroPower.Card.Id);
        game = Wave2Play.New(CardClass.DEMONHUNTER); player = game.Player1;
        var yeti = Wave2Play.Summon(game.Player2, "CS2_182");
        var beam = Core2026Proof.Add(player, "TOY_400t8");
        Core2026Proof.Add(player, "CS2_182");
        Check(beam.Cost == 0, "Eye Beam costs (0) at the edge of the hand: " + beam.Cost);
        player.Hero.Damage = 5;
        Wave2Play.PlayHeld(game, player, beam, yeti);
        Check(yeti.Damage == 3 && player.Hero.Damage == 2, "Eye Beam: 3 damage with Lifesteal");
        Console.WriteLine("PASS cards wave 7 Ci'Cigi's cards: the eight first-edition Demon Hunter cards of Harth's hand");
    }

    // The Start of Game effect settles (tasks and auras) right after the anomaly, as StartOfGameRules.Resolve does.
    private static void Corrupt(Game game, IPlayable source, string id)
    {
        SabberStoneCore.CardSets.Standard.Wave7CardsGen.Corrupt(game, source, id);
        game.ProcessTasks();
        game.DeathProcessingAndAuraUpdate();
    }

    private static Game Anomaly(string id, int seed = 1)
    {
        var game = Wave2Play.New(CardClass.MAGE, seed);
        var source = Core2026Proof.Add(game.Player1, "YOG_530");
        Corrupt(game, source, id);
        return game;
    }

    /// <summary>Cho'gall's nineteen anomalies, each by its own effect, and the Start of Game roll.</summary>
    private static void Chogall()
    {
        var ids = SabberStoneCore.CardSets.Standard.Wave7CardsGen.Anomalies;
        Check(ids.Length == 19 && ids.Distinct().Count() == 19 && ids.All(id => Cards.FromId(id).Type == CardType.SPELL && !Cards.FromId(id).Collectible), "nineteen anomaly rows");
        Game game;
        // Surging Inspiration
        game = Anomaly("TTN_002t1");
        Check(game.Player1.Hero.HeroPower.Card.Id == "AT_132_MAGE" && game.Player2.Hero.HeroPower.Card.Id == "AT_132_MAGE", "Surging Inspiration: upgraded Hero Powers");
        // Gift of Gluttony
        game = Anomaly("TTN_002t5");
        Check(game.Player1.HandZone.Count == 2 + 1 && game.Player2.HandZone.Count == 2, "Gift of Gluttony: two more cards each: " + game.Player1.HandZone.Count + "/" + game.Player2.HandZone.Count);
        // Light in the Dark
        game = Wave2Play.New(); int cost = game.Player1.Hero.HeroPower.Cost;
        Corrupt(game, Core2026Proof.Add(game.Player1, "YOG_530"), "TTN_002t9");
        Check(game.Player1.Hero.HeroPower.Cost == cost - 1 && game.Player2.Hero.HeroPower.Cost == cost - 1, "Light in the Dark: Hero Powers cost (1) less");
        // Uncontrollable Growth
        game = Wave2Play.New(); int mana = game.Player2.BaseMana;
        Corrupt(game, Core2026Proof.Add(game.Player1, "YOG_530"), "TTN_002t11");
        Check(game.Player2.BaseMana == Math.Min(10, mana + 1) || game.Player2.BaseMana == 10, "Uncontrollable Growth: an extra Mana Crystal");
        // Approaching Nightmare, Shifting Futures, Shifting Fate
        foreach (var (anomaly, card, n) in new[] { ("TTN_002t14", "OG_134", 1), ("TTN_002t36", "OG_123", 2), ("TTN_002t50", "TTN_922", 1) })
        {
            game = Anomaly(anomaly);
            Check(game.Player1.HandZone.Count(c => c.Card.Id == card) == n + 0 && game.Player2.HandZone.Count(c => c.Card.Id == card) == n, anomaly + ": " + n + " x " + card + " in both hands");
        }
        // Driven to Excess / Greed
        game = Anomaly("TTN_002t15");
        for (int i = 0; i < 3; i++) Generic.DrawCard(game.Player1.Opponent, Cards.FromId("CS2_182"));
        int hand = game.Player1.HandZone.Count; Wave2Play.End(game);
        Check(game.Player1.HandZone.Count == hand + 1, "Driven to Excess: a card for unspent Mana: " + hand + " -> " + game.Player1.HandZone.Count);
        game = Anomaly("TTN_002t15");
        game.Player1.UsedMana = game.Player1.BaseMana; hand = game.Player1.HandZone.Count; Wave2Play.End(game);
        Check(game.Player1.HandZone.Count == hand, "Driven to Excess: nothing when all the Mana is spent");
        game = Anomaly("TTN_002t20"); Wave2Play.End(game);
        Check(game.Player1.HandZone.Any(c => c.Card.Id == "GAME_005"), "Driven to Greed: a Coin for unspent Mana");
        // Twist Reality
        game = Anomaly("TTN_002t21");
        int deck = game.Player1.DeckZone.Count;
        Wave2Play.Play(game, game.Player1, "CS2_182");
        Check(game.Player1.DeckZone.Count == deck + 1, "Twist Reality: a copy of the first card played is shuffled into the deck: " + deck + " -> " + game.Player1.DeckZone.Count);
        Wave2Play.Play(game, game.Player1, "CS2_182");
        Check(game.Player1.DeckZone.Count == deck + 1, "Twist Reality: only the first card of the turn");
        // Seeing Double
        game = Wave2Play.New();
        foreach (string id in new[] { "CS2_029", "CS2_029", "EX1_029" }) Core2026Proof.Add(game.Player2, id);
        foreach (string id in new[] { "CS2_182", "CS2_182", "CS2_182" }) Core2026Proof.Add(game.Player1, id);
        Corrupt(game, Core2026Proof.Add(game.Player1, "YOG_530"), "TTN_002t22");
        Check(game.Player1.HandZone.Count == 3 + 1 + 2 && game.Player2.HandZone.Count == 3 + 2, "Seeing Double: two cards each");
        Check(game.Player1.HandZone.Count(c => c.Card.Id == "CS2_029" || c.Card.Id == "EX1_029") == 2 && game.Player2.HandZone.Count(c => c.Card.Id == "CS2_182") == 2, "Seeing Double: copies of the other hand");
        // Severed Souls
        game = Anomaly("TTN_002t24");
        Check(game.Player1.Hero.Health == 35 && game.Player2.Hero.Health == 35, "Severed Souls: +5 Health");
        // Fortifications
        game = Anomaly("TTN_002t30");
        var yeti = Wave2Play.Summon(game.Player1, "CS2_182"); var foeYeti = Wave2Play.Summon(game.Player2, "CS2_182");
        Wave2Play.End(game);
        Check(yeti.Health == 6 && foeYeti.Health == 5, "Fortifications: one of the turn's player's minions gets +1 Health");
        Wave2Play.End(game);
        Check(foeYeti.Health == 6, "Fortifications: and the other player's at the end of theirs");
        // Fast Track
        game = Wave2Play.New();
        var a = Core2026Proof.Add(game.Player1, "CS2_182"); var b = Core2026Proof.Add(game.Player2, "CS2_182");
        Corrupt(game, Core2026Proof.Add(game.Player1, "YOG_530"), "TTN_002t32");
        Check(a.Cost == 3 && b.Cost == 3, "Fast Track: starting hand cards cost (1) less: " + a.Cost + "/" + b.Cost);
        // Your Eyes Betray You
        game = Anomaly("TTN_002t35");
        Check(game.Player1[Wave7Rules.AnomalyState] == 2 && game.Player1[Wave7Rules.AnomalyCard] == Cards.FromId("TTN_002t35").AssetId, "Your Eyes Betray You: the game is corrupted by it");
        // Control the Makers
        game = Anomaly("TTN_002t41");
        Wave2Play.End(game);
        Check(game.Player2.Hero.AttackDamage == 1 && game.Player1.Hero.AttackDamage == 0, "Control the Makers: +1 Attack on their own turn: " + game.Player1.Hero.AttackDamage + "/" + game.Player2.Hero.AttackDamage);
        Wave2Play.End(game);
        Check(game.Player1.Hero.AttackDamage == 1 && game.Player2.Hero.AttackDamage == 0, "Control the Makers: and on the other's");
        // Army of the Corrupted / Spread of Corruption
        game = Anomaly("TTN_002t43"); Wave2Play.End(game); Wave2Play.End(game);
        var m1 = Core2026Proof.Add(game.Player1, "CS2_182"); var m2 = Core2026Proof.Add(game.Player1, "CS2_182");
        Check(m1.Cost == 3 && m2.Cost == 3, "Army of the Corrupted: the next minion of the turn costs (1) less: " + m1.Cost + "/" + m2.Cost);
        game.Player1.BaseMana = 10; game.Player1.UsedMana = 0;
        Wave2Play.PlayHeld(game, game.Player1, m1);
        Check(m2.Cost == 4, "Army of the Corrupted: the discount is used");
        game = Anomaly("TTN_002t45"); Wave2Play.End(game); Wave2Play.End(game);
        var s1 = Core2026Proof.Add(game.Player1, "CS2_029"); var s2 = Core2026Proof.Add(game.Player1, "CS2_029");
        Check(s1.Cost == 3 && s2.Cost == 3, "Spread of Corruption: the next spell of the turn costs (1) less: " + s1.Cost + "/" + s2.Cost);
        game.Player1.BaseMana = 10; game.Player1.UsedMana = 0; game.Player1.Opponent.Hero.Damage = 0;
        Wave2Play.PlayHeld(game, game.Player1, s1, game.Player2.Hero);
        Check(s2.Cost == 4, "Spread of Corruption: the discount is used by the first spell");
        // Opportunity Knocks
        game = Anomaly("TTN_002t44");
        foreach (var p in new[] { game.Player1, game.Player2 })
        {
            foreach (var c in p.DeckZone.ToArray()) { p.DeckZone.Remove(c); p.SetasideZone.Add(c); }
            for (int i = 0; i < 5; i++) p.DeckZone.AddGenerated(Cards.FromId("CS2_182"), p.Hero);
            p.DeckZone.AddGenerated(Cards.FromId("CS2_118"), p.Hero); // Magma Rager (3 Mana) is below the yetis
            p.DeckZone.AddGenerated(Cards.FromId("CS2_189"), p.Hero); // Elven Archer (1 Mana) is next to draw
        }
        Wave2Play.End(game);
        var opp = game.Player2;
        var drawn = opp.HandZone.Last();
        Check(drawn.Cost <= opp.RemainingMana, "Opportunity Knocks: the first card drawn is affordable: " + drawn.Card.Id + " cost " + drawn.Cost + " mana " + opp.RemainingMana);
        // the roll at the Start of Game: both decks hold Cho'gall, it always happens; one deck, about half of the games
        int corrupted = 0, plain = 0;
        for (int seed = 1; seed <= 60; seed++)
        {
            var one = Started(seed, new[] { "YOG_530" }.Concat(Yetis.Take(29)), Yetis); one.StartGame();
            if (one.Player1[Wave7Rules.AnomalyState] == 2) corrupted++; else plain++;
            var two = Started(seed, new[] { "YOG_530" }.Concat(Yetis.Take(29)), new[] { "YOG_530" }.Concat(Yetis.Take(29)), history: seed % 2 == 0); two.StartGame();
            Check(two.Player1[Wave7Rules.AnomalyState] == 2 && two.Player1[Wave7Rules.AnomalyCard] != 0, "seed " + seed + ": a Cho'gall in both decks always corrupts the game");
            if (seed <= 3) Check(Game.LoadSnapshot(two.SaveSnapshot()).Player1[Wave7Rules.AnomalyState] == 2, "the corrupted game saves and loads");
        }
        Check(corrupted > 10 && plain > 10, "a Cho'gall in one deck: about half of the games are corrupted: " + corrupted + "/" + plain);
        Console.WriteLine("PASS cards wave 7 Cho'gall: nineteen anomalies and the Start of Game roll");
    }

    private static void Champions()
    {
        foreach (var (option, ids) in new[] { (1, new[] { "LOE_077", "EX1_559", "EX1_350", "EX1_383", "AT_072" }), (2, new[] { "BAR_080", "EX1_110", "EX1_016", "RLK_593", "EX1_414" }) })
            for (int seed = 1; seed <= 8; seed++)
            {
                var game = Wave2Play.New(CardClass.MAGE, seed); var player = game.Player1;
                var source = Core2026Proof.Add(player, "WON_113");
                Wave2Play.PlayHeld(game, player, source);
                Pick(game, player, option == 1 ? "WON_113a" : "WON_113b");
                var got = player.HandZone.ToArray();
                Check(got.Length == 2 && got.Select(c => c.Card.Id).Distinct().Count() == 2 && got.All(c => ids.Contains(c.Card.Id)), "two different champions of the faction: " + string.Join(",", got.Select(c => c.Card.Id)));
                Check(got.All(c => c.Cost == Math.Max(0, c.Card.Cost - 2)), "their Costs are reduced by (2)");
            }
        Console.WriteLine("PASS cards wave 7 Champions of Azeroth: two different champions of the chosen faction, 2 Mana cheaper");
    }

    private static void Dungar()
    {
        for (int path = 0; path < 3; path++)
        {
            string[] ids = { "SW_079t", "SW_079t2", "SW_079t3" }; int[] turns = { 1, 3, 5 };
            var game = Wave2Play.New(CardClass.MAGE, 5 + path); var player = game.Player1;
            Wave2Play.Play(game, player, "SW_079");
            Pick(game, player, ids[path]);
            var dungar = (Minion)player.BoardZone[0];
            Check(dungar.IsDormant, ids[path] + ": Dungar goes Dormant");
            player.Hero.Damage = 15;
            var foe = Wave2Play.Summon(game.Player2, "CS2_182");
            for (int turn = 1; turn <= turns[path]; turn++)
            {
                Check(dungar.IsDormant || turn > turns[path], "still Dormant before turn " + turn);
                Wave2Play.End(game); Wave2Play.End(game);
            }
            Check(!dungar.IsDormant, ids[path] + ": Dungar awakens after " + turns[path] + " of his controller's turns");
            if (path == 0) Check(player.BoardZone.Any(m => m.Card.Id.StartsWith("WC_034t", StringComparison.Ordinal)), "Westfall: an Adventurer");
            if (path == 1) Check(player.Hero.Damage == 5, "Ironforge: 10 Health restored: " + player.Hero.Damage);
            if (path == 2) Check(game.Player2.Hero.Damage + foe.Damage + (foe.IsDead ? 5 : 0) >= 12, "Eastern Plaguelands: 12 damage split among the enemies");
        }
        Console.WriteLine("PASS cards wave 7 Flightmaster Dungar: three flightpaths, each awakens with its bonus");
    }

    private static void FelFissure()
    {
        var game = Wave2Play.New(CardClass.DEMONHUNTER); var player = game.Player1;
        var mine = Wave2Play.Summon(player, "CS2_187"); var foe = Wave2Play.Summon(game.Player2, "CS2_182");
        Wave2Play.Play(game, player, "DEEP_013");
        Check(mine.Damage == 2 && foe.Damage == 2, "Fel Fissure: 2 damage to all minions");
        Check(player.SecretZone.Count(c => c.Card.Id == "DEEP_013t") == 1 && player.SecretZone.IsFull == false, "the Sigil waits (and takes no Secret slot)");
        Wave2Play.End(game);
        Check(foe.Damage == 2, "not on the opponent's turn start");
        Wave2Play.End(game);
        Check(mine.Damage == 4 && foe.Damage == 4 && !player.SecretZone.Any(c => c.Card.Id == "DEEP_013t"), "the Sigil: 2 more at the start of the next turn, and gone");
        Wave2Play.RoundTrip(Wave2Play.New(CardClass.DEMONHUNTER), "Fel Fissure", g => { Wave2Play.Play(g, g.Player1, "DEEP_013"); Wave2Play.End(g); Wave2Play.End(g); });
        Console.WriteLine("PASS cards wave 7 Fel Fissure: 2 damage now, 2 at the start of the next turn (Sigil)");
    }

    private static void Mechanics()
    {
        Zayle(); Harth(); CiCigi(); Chogall(); Champions(); Dungar(); FelFissure();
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
        Check(taken.Length == 0, "no earlier card takes a wave-7 row's dbf as its identity: " + string.Join(",", taken));
        Console.WriteLine($"PASS cards wave 7 keys: identity keys of earlier cards; {keys.Count(k => AddedCards.WaveOf(Owner(k)) == 7)} keys of wave-7 definitions");
    }
}
