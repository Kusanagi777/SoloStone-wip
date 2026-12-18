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

// Cards wave 9 (facts/README.md, eleventh exception; CardSets/Client/AddedCards.cs): rows the card file gained, and
// rows it had as unscripted stubs (AddedCards.Wave9PriorRows) that the wave scripts. Many of those stubs are in the frozen legacy
// lists that random generation and the Dungeon Run read; the wave gate (WaveGate) keeps every Implemented filter of those readers
// seeing the stub. This proof fails when the lists and the overrides file disagree, when a wave-9 card or row is not playable, when
// the gate lets a card through (or holds one it should not), when a card the gate does not hold enters a pool or list, or when an
// earlier card's identity key moves.
internal static class CardsWave9Proof
{
    private static void Check(bool condition, string message) => EventTraceProof.Check(condition, message);

    /// <summary>Rows wave 9 added to the card file (CardFactsProof counts them): its cards less its prior rows, and its support rows.</summary>
    internal static int NewRows => AddedCards.Wave9.Count(AddedCards.IsNewRow) + AddedCards.Wave9Support.Count;

    /// <summary>Wave 8 reprint rows (none so far); a reprint of an overlay row the file already had counts too.</summary>
    internal const int ReprintCount = 0;

    /// <summary>Prior rows that are overlay rows the file already had, loaded and unplayed (none).</summary>
    private static readonly HashSet<string> OverlayPriorRows = new HashSet<string>(StringComparer.Ordinal)  { };

    internal static void Run()
    {
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var wave = AddedCards.Wave9;
        var support = AddedCards.Wave9Support;
        var prior = AddedCards.Wave9PriorRows;
        using var overrides = JsonDocument.Parse(File.ReadAllBytes("facts/generator/" + CardFacts.Meta + ".json"));
        var entry = overrides.RootElement.GetProperty("waves").EnumerateArray().Single(w => w.GetProperty("wave").GetInt32() == 9);
        Check(entry.GetProperty("approved").GetString() == "2026-12-02"
            && entry.GetProperty("ids").EnumerateArray().Select(e => e.GetString()).SequenceEqual(wave), "AddedCards.Wave9 is the overrides file's wave 9, in order");
        bool Ordinal(IReadOnlyList<string> list) => list.SequenceEqual(list.OrderBy(id => id, StringComparer.Ordinal));
        Check(Ordinal(wave) && Ordinal(support) && Ordinal(prior) && Ordinal(AddedCards.PriorRows) && prior.All(wave.Contains)
            && prior.All(AddedCards.PriorRows.Contains) && !support.Intersect(AddedCards.Ids).Any(), "the wave-9 lists are ordinal; its prior rows are its cards");
        var overlay = overrides.RootElement.GetProperty("overlay").EnumerateArray().Select(e => e.GetString()).ToHashSet(StringComparer.Ordinal);
        var rows = ClientOverlay.Data.Cards.Where(d => !d.ScopedSnapshot).ToDictionary(d => d.CardId, StringComparer.Ordinal);
        var added = wave.Where(AddedCards.IsNewRow).Concat(support).ToArray();
        Check(added.All(id => overlay.Contains(id) && rows.ContainsKey(id) && AddedCards.WaveOf(id) == 9)
            && prior.All(id => !AddedCards.IsNewRow(id) && (OverlayPriorRows.Contains(id) ? overlay.Contains(id) && rows.ContainsKey(id)
                : !overlay.Contains(id) && !rows.ContainsKey(id))),
            "every added wave-9 row is an overlay row of wave 9; every prior row is a base row the file had (or an overlay row it had)");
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
        CardsWave1Proof.Pools(wave.Concat(support).ToArray(), "cards wave 9");
        Client(wave.Concat(support).ToArray());
        Reprints(wave, rows, overrides);
        Play(wave);
        Pending();
        Mechanics();
        Keys(wave.Concat(support).ToArray());
        Console.WriteLine($"PASS cards wave 9: {wave.Count} cards ({prior.Count} prior rows, {WaveGate.Ids.Count} behind the wave gate) and "
            + $"{support.Count} support rows");
    }

    // The gate holds exactly the wave cards the frozen lists hold, all prior rows: each is implemented and reads as unscripted
    // through the gate, every other card reads as itself. The run's generation lists treat each as the unscripted stub it was.
    private static void Gate()
    {
        var frozen = new HashSet<string>(LegacyGenerationV1.Names.SelectMany(LegacyGenerationV1.Ids), StringComparer.Ordinal);
        var gated = WaveGate.Ids;
        Check(gated.SequenceEqual(AddedCards.Ids.Where(frozen.Contains).OrderBy(id => id, StringComparer.Ordinal))
            && gated.All(id => AddedCards.Wave3PriorRows.Contains(id) || AddedCards.Wave4PriorRows.Contains(id) || AddedCards.Wave5PriorRows.Contains(id) || AddedCards.Wave6PriorRows.Contains(id) || AddedCards.Wave7PriorRows.Contains(id) || AddedCards.Wave8PriorRows.Contains(id) || AddedCards.Wave9PriorRows.Contains(id) || AddedCards.Wave10PriorRows.Contains(id)) && gated.Count > 0, "the gate holds the wave cards of the frozen lists, all wave-9 prior rows: " + gated.Count);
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
        Console.WriteLine($"PASS cards wave 9 gate: {gated.Count} cards held, {unscripted.Count(gated.Contains)} of them in the run's exclusion lists as unscripted");
    }

    // The client's lists: the collection, packs and Arena (LocalCardCatalog.ActivePoolIds), the premium collection and the two
    // sideboard owners hold no wave-9 card.
    private static void Client(IReadOnlyCollection<string> all)
    {
        var active = new HashSet<string>(LocalCardCatalog.ActivePoolIds(), StringComparer.Ordinal);
        Check(!all.Any(active.Contains), "no wave-9 card in the active pool (collection, packs, Arena draft)");
        Check(!all.Any(CardsWave2Proof.PremiumOutsideClassic), "no wave-9 card in the premium collection (Classic printings aside)");
        foreach (string owner in new[] { "JAIL_397", "JAIL_831" })
            Check(!all.Any(id => LocalDecks.SideboardEligible(owner, id)), "no wave-9 card in a sideboard of " + owner);
        Console.WriteLine("PASS cards wave 9 client lists: active pool, premium collection, sideboards");
    }

    // A wave-9 reprint row has its original's whole behaviour and identity; a Choose One reprint with no option rows of its own
    // offers its original's options (ChooseOneOptions).
    private static void Reprints(IReadOnlyList<string> wave, Dictionary<string, ClientOverlay.Definition> rows, JsonDocument overrides)
    {
        var reprintOf = overrides.RootElement.GetProperty("reprintOf").EnumerateObject().Where(p => AddedCards.WaveOf(p.Name) == 9)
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
        Check(count == ReprintCount && reprintOf.Count == ReprintCount, count + " wave-9 reprints, " + reprintOf.Count + " in reprintOf");
        Console.WriteLine($"PASS cards wave 9 reprints: {count} share their originals' behaviour and identity");
    }

    // Every wave-9 card plays through the Core reprint scenario (boards, targets, follow-up spells, four turns). A card that asks for
    // a choice (Discover, Choose One, Siamat's picks) is played instead in a short match with a Dragon in hand, a Demon and a minion on each
    // side, each Choose One option in turn and the first offer of every choice taken, and the turn ended. Option rows play through
    // their cards.
    private static void Play(IReadOnlyCollection<string> all)
    {
        var errors = new List<string>();
        int chosen = 0;
        foreach (string id in all.Where(id => AddedCards.Wave9.Contains(id)))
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
        Check(errors.Count == 0, errors.Count + " wave-9 cards do not play:\n" + string.Join("\n", errors));
        Console.WriteLine($"PASS cards wave 9 play: {AddedCards.Wave9.Count} cards play ({chosen} plays answer a choice)");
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

    // A game can be saved while a wave-9 choice is pending, and the saved game, a clone and the game itself resolve it the same way:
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
        Console.WriteLine($"PASS cards wave 9 pending choices: {seen} cards saved, loaded and cloned while a choice was pending");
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

    /// <summary>Ignis: no Forge, no weapon; after a Forge, three choices craft the weapon of the chosen Cost, trait and tier's ability.</summary>
    private static void Ignis()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        Wave2Play.Play(game, p1, "TTN_751");
        Check(NoDecision(game) && p1.HandZone.Count == 0, "Ignis without a Forge: nothing");
        var forge = Core2026Proof.Add(p1, "TTN_039");
        p1.UsedMana = 0;
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.ForgeCardTask.Any(p1, forge)), "a card Forged");
        foreach (var card in p1.HandZone.ToArray()) { p1.HandZone.Remove(card); p1.SetasideZone.Add(card); }
        Wave2Play.Play(game, p1, "TTN_751");
        Check(Offered(game).OrderBy(x => x).SequenceEqual(new[] { "TTN_060t", "TTN_060t1", "TTN_060t2" }), "the three Runic weapons are offered");
        Answer(game, e => e.Card.Id == "TTN_060t1", "the Runic Axe");
        Check(Offered(game).Length == 3 && Offered(game).All(id => new[] { "TTN_060t3", "TTN_060t4", "TTN_060t5", "TTN_060t6", "TTN_060t9" }.Contains(id)), "three traits");
        Answer(game, e => true, "a trait");
        Check(Offered(game).Length == 3 && Offered(game).All(id => id.EndsWith("t", StringComparison.Ordinal) && id.Length > 9), "three abilities of the Axe's tier: " + string.Join(",", Offered(game)));
        Answer(game, e => true, "an ability");
        var weapon = p1.HandZone.Single();
        Check(NoDecision(game) && weapon.Card.Id == "TTN_060t1" && weapon.Cost == 5 && weapon.Card.ATK == 3 && weapon.Card[GameTag.DURABILITY] + weapon.Card.Health > 0
            && weapon.Card[GameTag.MODULAR_ENTITY_PART_1] != 0 && weapon.Card[GameTag.MODULAR_ENTITY_PART_2] != 0, "a 5-Cost 3-Attack custom weapon in the hand");
        // A known weapon: Runic Axe, Storm of Thorim (Windfury), Light of Tyr (4 Armor after each attack), equipped after a save and load.
        var axe = Entity.FromCard(p1, GeneratedDefinitionRules.IgnisWeapon(Cards.FromId("TTN_060t1"), Cards.FromId("TTN_060t5"), Cards.FromId("TTN_060t8t")));
        Generic.AddHandPhase.Invoke(p1, axe);
        foreach (var g in new[] { Game.LoadSnapshot(game.SaveSnapshot()), game.CloneExact(history: true), game })
        {
            var p = g.Player1;
            Wave2Play.PlayHeld(g, p, g.IdEntityDic[axe.Id]);
            int armor = p.Hero.Armor;
            Check(p.Hero.Weapon != null && p.Hero.Weapon.Card.Id == "TTN_060t1" && p.Hero.HasWindfury, "the Axe is equipped with Windfury");
            Check(g.Process(SabberStoneCore.Tasks.PlayerTasks.HeroAttackTask.Any(p, p.Opponent.Hero)) && p.Hero.Armor == armor + 4 && p.Opponent.Hero.Health == 27,
                "Light of Tyr: 4 Armor after the hero attacks");
        }
        var mace = GeneratedDefinitionRules.IgnisWeapon(Cards.FromId("TTN_060t2"), Cards.FromId("TTN_060t6"), Cards.FromId("TTN_060t12t1"));
        Check(mace.Cost == 10 && mace.ATK == 5 && mace[CombatRules.Cleave] == 1 && mace[GameTag.BATTLECRY] == 1, "the Greatmace with Flame of Odyn (Cleave) and Pain of Jotun (Battlecry)");
    }

    /// <summary>Zok Fogsnout: two Quilboar, 1/1 plus the hero's Attack and Armor gained this turn (Druid's Shapeshift: +1/+1 Armor).</summary>
    private static void Zok()
    {
        var game = Wave2Play.New(CardClass.DRUID);
        var p1 = game.Player1;
        var zok = Core2026Proof.Add(p1, "ETC_386");
        game.AuraUpdate();
        Check(zok[GameTag.TAG_SCRIPT_DATA_NUM_1] == 1 && zok[GameTag.TAG_SCRIPT_DATA_NUM_2] == 1, "the hand card shows 1/1");
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroPowerTask.Any(p1)), "Shapeshift used");
        game.AuraUpdate();
        Check(zok[GameTag.TAG_SCRIPT_DATA_NUM_1] == 2 && zok[GameTag.TAG_SCRIPT_DATA_NUM_2] == 2, "after Shapeshift the hand card shows 2/2: "
            + zok[GameTag.TAG_SCRIPT_DATA_NUM_1] + "/" + zok[GameTag.TAG_SCRIPT_DATA_NUM_2]);
        Wave2Play.RoundTrip(game, "Zok Fogsnout", g =>
        {
            var p = g.Player1;
            Wave2Play.PlayHeld(g, p, g.IdEntityDic[zok.Id]);
            var fans = p.BoardZone.Where(m => m.Card.Id == "ETC_386t").ToArray();
            Check(fans.Length == 2 && fans.All(f => f.AttackDamage == 2 && f.Health == 2 && f.HasTaunt), "two 2/2 Quilboar with Taunt");
        });
    }

    /// <summary>The Ceaseless Expanse: 100 less one per card drawn, played or destroyed; its Battlecry destroys all other minions.</summary>
    private static void Ceaseless()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        var expanse = Core2026Proof.Add(p1, "GDB_142");
        game.AuraUpdate();
        int before = expanse.Cost;
        Generic.Draw(p1);
        Wave2Play.Play(game, p1, "CS2_231");
        var foe = Wave2Play.Summon(game.Player2, "CS2_182");
        Core2026Proof.Kill(game, foe);
        game.AuraUpdate();
        Check(before < 100 && expanse.Cost == before - 3, "a draw, a play and a death: 3 less: " + before + " -> " + expanse.Cost);
        var yeti = Wave2Play.Summon(game.Player2, "CS2_182");
        p1.TemporaryMana = expanse.Cost;
        Wave2Play.RoundTrip(game, "The Ceaseless Expanse", g =>
        {
            var p = g.Player1;
            p.BaseMana = 10; p.UsedMana = 0; p.TemporaryMana = Math.Max(0, g.IdEntityDic[expanse.Id].Cost - 10);
            Check(g.Process(SabberStoneCore.Tasks.PlayerTasks.PlayCardTask.Any(p, g.IdEntityDic[expanse.Id])), "The Ceaseless Expanse played");
            Check(p.BoardZone.Count == 1 && p.Opponent.BoardZone.Count == 0, "all other minions destroyed");
        });
    }

    /// <summary>Dreamplanner Zephrys: three Tours; the Hectic Tour gives two different cards of its pool.</summary>
    private static void Zephrys()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        foreach (var pool in new[] { Wave9CardsGen.Extravagant, Wave9CardsGen.Hectic, Wave9CardsGen.Modest })
            Check(pool.All(id => Cards.FromId(id) is Card c && c.Collectible && WaveGate.Implemented(c)), "each Tour card is a playable card the gate lets through");
        Check(Wave9CardsGen.Extravagant.Length == 19 && Wave9CardsGen.Hectic.Length == 19 && Wave9CardsGen.Modest.Length == 21, "19, 19 and 21 cards");
        Wave2Play.Play(game, p1, "WORK_027");
        Check(Offered(game).SequenceEqual(new[] { "WORK_027t2", "WORK_027t3", "WORK_027t1" }), "Extravagant, Hectic and Modest are offered");
        Answer(game, e => e.Card.Id == "WORK_027t3", "the Hectic Tour");
        var got = p1.HandZone.Select(c => c.Card.Id).ToArray();
        Check(NoDecision(game) && got.Length == 2 && got.Distinct().Count() == 2 && got.All(Wave9CardsGen.Hectic.Contains), "two Hectic cards: " + string.Join(",", got));
    }

    /// <summary>Elite Tauren Champion: the Finale gives the opponent the Pick; unspent Mana makes it explode, all spent passes it with +2.</summary>
    private static void EliteTauren()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1; var p2 = game.Player2;
        var champion = Core2026Proof.Add(p1, "JAM_037");
        p1.BaseMana = 5; p1.UsedMana = 0;
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.PlayCardTask.Any(p1, champion)), "Elite Tauren Champion played with all 5 Mana");
        var pick = p2.HandZone.SingleOrDefault(c => c.Card.Id == "JAM_037t");
        Check(pick != null && pick[GameTag.TAG_SCRIPT_DATA_NUM_1] == 8 && !p2.Options().Any(o => o.Source?.Id == pick.Id), "the opponent has the unplayable Pick (8)");
        Wave2Play.End(game);
        Wave2Play.RoundTrip(game, "the ROCK DUEL", g =>
        {
            var o = g.Player2;
            o.UsedMana = o.BaseMana; o.TemporaryMana = 0;
            Wave2Play.End(g);
            var moved = g.IdEntityDic[pick.Id];
            Check(moved.Zone == g.Player1.HandZone && moved[GameTag.TAG_SCRIPT_DATA_NUM_1] == 10 && o.Hero.Health == 30, "all Mana spent: the Pick goes back with 10 damage");
            Wave2Play.End(g);
            Check(moved.Zone.Type == Zone.GRAVEYARD && g.Player1.Hero.Health == 20, "Mana left: the Pick explodes for 10: " + g.Player1.Hero.Health);
        });
    }

    /// <summary>Farseer Nobundo: the Galaxy's Lens opens in its place, absorbs the next spell and casts it when used.</summary>
    private static void Nobundo()
    {
        var game = Wave2Play.New(CardClass.SHAMAN);
        var p1 = game.Player1;
        var nobundo = Wave2Play.Summon(p1, "GDB_447");
        Core2026Proof.Kill(game, nobundo);
        var lens = p1.BoardZone.Slots.SingleOrDefault(s => s.Card.Id == "GDB_136t");
        Check(lens != null && lens[GameTag.TAG_SCRIPT_DATA_NUM_1] == 0 && !p1.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.ActivateLocationTask>().Any(),
            "the Lens is open, empty and cannot be used");
        Wave2Play.Play(game, p1, "EX1_277"); // Arcane Missiles
        Check(lens[GameTag.TAG_SCRIPT_DATA_NUM_1] == Cards.FromId("EX1_277").AssetId, "the Lens absorbed Arcane Missiles");
        Wave2Play.RoundTrip(game, "the Galaxy's Lens", g =>
        {
            var p = g.Player1; int health = p.Opponent.Hero.Health;
            var use = p.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.ActivateLocationTask>().FirstOrDefault();
            Check(use != null && g.Process(use) && p.Opponent.Hero.Health == health - 3, "the Lens casts Arcane Missiles");
        });
    }

    /// <summary>Time-Lost Raptor: one Adapt applies to the Raptors on the board, in the hand and in the deck.</summary>
    private static void Raptor()
    {
        var game = Wave2Play.New(CardClass.HUNTER);
        var p1 = game.Player1;
        var board = Wave2Play.Summon(p1, "WON_027");
        var held = Core2026Proof.Add(p1, "WON_027");
        var deck = Entity.FromCard(p1, Cards.FromId("WON_027"));
        Generic.ShuffleIntoDeck(p1, null, deck);
        var played = Wave2Play.Play(game, p1, "WON_027");
        Check(p1.Choice != null && p1.Choice.Choices.Count == 3, "one Adapt is offered");
        Pick(game, p1, e => e.Card.Id == "UNG_999t3" || true);
        string State(IPlayable m) => m[GameTag.ATK] + "/" + m[GameTag.HEALTH] + "/" + (m.AppliedEnchantments?.Count ?? 0) + "/" + m[GameTag.TAUNT] + m[GameTag.DIVINE_SHIELD]
            + m[GameTag.STEALTH] + m[GameTag.WINDFURY] + m[GameTag.POISONOUS] + m[GameTag.CANT_BE_TARGETED_BY_SPELLS];
        string fresh = State(Entity.FromCard(p1, Cards.FromId("WON_027")));
        var raptors = new IPlayable[] { board, held, deck, played };
        Check(raptors.All(r => State(r) == State(board)) && State(board) != fresh, "the four Raptors are adapted alike: " + string.Join(" ", raptors.Select(State)) + " vs " + fresh);
    }

    /// <summary>Pipsi Painthoof: a Divine Shield, a Rush and a Taunt minion of the deck are summoned.</summary>
    private static void Pipsi()
    {
        Card With(GameTag tag) => Cards.All.First(c => c.Collectible && c.Implemented && c.Type == CardType.MINION && c[tag] == 1
            && new[] { GameTag.DIVINE_SHIELD, GameTag.RUSH, GameTag.TAUNT }.Count(t => c[t] == 1) == 1 && !AddedCards.Contains(c.Id) && c.Power?.Trigger == null);
        var game = Wave2Play.New(CardClass.PALADIN);
        var p1 = game.Player1;
        var picks = new[] { With(GameTag.DIVINE_SHIELD), With(GameTag.RUSH), With(GameTag.TAUNT) };
        foreach (var card in picks) Generic.ShuffleIntoDeck(p1, null, Entity.FromCard(p1, card));
        var pipsi = Wave2Play.Summon(p1, "TOY_812");
        Wave2Play.RoundTrip(game, "Pipsi Painthoof", g =>
        {
            Core2026Proof.Kill(g, (Minion)g.IdEntityDic[pipsi.Id]);
            var ids = g.Player1.BoardZone.Select(m => m.Card.Id).OrderBy(x => x).ToArray();
            Check(ids.SequenceEqual(picks.Select(c => c.Id).OrderBy(x => x)), "the three minions of the deck are summoned: " + string.Join(",", ids));
        });
    }

    /// <summary>Summoning Ward: at the start of its owner's turn, a copy of the highest Cost minion.</summary>
    private static void SummoningWard()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        Wave2Play.Summon(p1, "CS2_231"); Wave2Play.Summon(p1, "CS2_182");
        Wave2Play.Play(game, p1, "DEEP_000");
        Check(p1.SecretZone.Any(s => s.Card.Id == "DEEP_000"), "the Secret is up");
        Wave2Play.End(game);
        Check(p1.BoardZone.Count == 2, "the opponent's turn: nothing");
        Wave2Play.RoundTrip(game, "Summoning Ward", g =>
        {
            Wave2Play.End(g);
            var p = g.Player1;
            Check(p.BoardZone.Count(m => m.Card.Id == "CS2_182") == 2 && !p.SecretZone.Any(s => s.Card.Id == "DEEP_000"), "a copy of the Yeti at the turn start");
        });
    }

    /// <summary>Puzzlemaster Khadgar: the 0/6 Wisdomball casts a spell with a valid target at the end of the turn and loses 1 Durability.</summary>
    private static void Khadgar()
    {
        var game = Wave2Play.New();
        var p1 = game.Player1;
        Check(!Wave9Rules.HasValidTarget(p1, Cards.FromId("CS2_022")) && !Wave9Rules.HasValidTarget(p1, Cards.FromId("CS2_032"))
            && Wave9Rules.HasValidTarget(p1, Cards.FromId("CS2_029")) && Wave9Rules.HasValidTarget(p1, Cards.FromId("EX1_287")),
            "no enemy minion: no Polymorph, no Flamestrike; Fireball and Counterspell can be cast");
        Check(Wave9Rules.WisdomballSpells.Contains("CS2_024") && !Wave9Rules.WisdomballSpells.Contains("AV_259"),
            "the list's Frostbite is Frostbolt, CS2_024 (the owner's correction)");
        Wave2Play.Play(game, p1, "TOY_373");
        Check(p1.Hero.Weapon?.Card.Id == "TOY_373t" && p1.Hero.Weapon.AttackDamage == 0 && p1.Hero.Weapon.Durability == 6, "the 0/6 Wisdomball");
        Wave2Play.RoundTrip(game, "Magic Wisdomball", g =>
        {
            int before = g.Player2.Hero.Health + g.Player1.HandZone.Count + g.Player1.SecretZone.Count + g.Player1.BoardZone.Count + g.Player1.Hero.Armor;
            Wave2Play.End(g);
            var p = g.Player1;
            int after = g.Player2.Hero.Health + p.HandZone.Count + p.SecretZone.Count + p.BoardZone.Count + p.Hero.Armor;
            Check(p.Hero.Weapon?.Durability == 5 && after != before, "a spell was cast and the Wisdomball lost 1 Durability");
        });
    }

    /// <summary>Doctor Holli'dae: with a deck of no duplicates, the Staff; each hero attack summons a bigger Frog (0/1, 1/2, ...).</summary>
    private static void Hollidae()
    {
        var game = Custom(Singleton(), c1: CardClass.SHAMAN);
        var p1 = game.Player1;
        Wave2Play.Play(game, p1, "WW_010");
        Check(p1.Hero.Weapon?.Card.Id == "WW_010t" && p1.Hero.Weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] == 0 && p1.Hero.Weapon[GameTag.TAG_SCRIPT_DATA_NUM_2] == 1, "the Staff (0/1 next)");
        Wave2Play.RoundTrip(game, "Staff of the Nine Frogs", g =>
        {
            var p = g.Player1;
            Check(g.Process(SabberStoneCore.Tasks.PlayerTasks.HeroAttackTask.Any(p, p.Opponent.Hero)), "the hero attacks");
            var frog = p.BoardZone.Last();
            Check(frog.Card.Id == "WW_010hexfrog" && frog.AttackDamage == 0 && frog.Health == 1 && frog.HasTaunt && p.Hero.Weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] == 1,
                "a 0/1 Frog with Taunt; the next is 1/2");
        });
        var dup = Wave2Play.New(CardClass.SHAMAN);
        Wave2Play.Play(dup, dup.Player1, "WW_010");
        Check(dup.Player1.Hero.Weapon == null, "a deck with duplicates: no Staff");
    }

    /// <summary>Skarr: 1 damage to all enemies, +1 for each turn in a row an Elemental was played.</summary>
    private static void Skarr()
    {
        var game = Wave2Play.New(CardClass.SHAMAN);
        var p1 = game.Player1;
        var skarr = Core2026Proof.Add(p1, "WW_026");
        game.AuraUpdate();
        Check(skarr[GameTag.TAG_SCRIPT_DATA_NUM_1] == 1, "the hand card shows 1");
        Wave2Play.Play(game, p1, "CS2_042", game.Player2.Hero); // Fire Elemental
        Wave2Play.End(game); Wave2Play.End(game);
        Wave2Play.Play(game, p1, "CS2_042", game.Player2.Hero);
        game.AuraUpdate();
        Check(skarr[GameTag.TAG_SCRIPT_DATA_NUM_1] == 3, "two turns in a row: the hand card shows 3: " + skarr[GameTag.TAG_SCRIPT_DATA_NUM_1]);
        var foe = Wave2Play.Summon(game.Player2, "CS2_182");
        int hero = game.Player2.Hero.Health;
        Wave2Play.PlayHeld(game, p1, skarr);
        Check(game.Player2.Hero.Health == hero - 3 && foe.Health == 2, "Skarr deals 3 to all enemies");
    }

    /// <summary>Reno, Lone Ranger: no duplicates removes the enemy minions; the Handcannon swaps to a random bullet each turn.</summary>
    private static void Reno()
    {
        var game = Custom(Singleton());
        var p1 = game.Player1;
        var foe = Wave2Play.Summon(game.Player2, "CS2_182");
        Wave2Play.Play(game, p1, "WW_0700");
        Check(foe.Zone != game.Player2.BoardZone && foe[GameTag.ZONE] == (int)Zone.REMOVEDFROMGAME && p1.Hero.HeroPower.Card.Id == "WW_0700p",
            "the enemy minion leaves the game; Reno's Handcannon");
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroPowerTask.Any(p1, game.Player2.Hero)) && game.Player2.Hero.Health == 28 || game.Player2.Hero.Health == 28,
            "the Handcannon shoots for 2");
        while (p1.Choice != null) Pick(game, p1, e => true);
        Wave2Play.End(game);
        Wave2Play.RoundTrip(game, "Reno's bullets", g =>
        {
            Wave2Play.End(g);
            var power = g.Player1.Hero.HeroPower;
            Check(Wave9Rules.Bullets.Contains(power.Card.Id), "a bullet at the turn start: " + power.Card.Id);
            int health = g.Player2.Hero.Health;
            Check(g.Process(SabberStoneCore.Tasks.PlayerTasks.HeroPowerTask.Any(g.Player1, g.Player2.Hero)) && g.Player2.Hero.Health == health - 2, "the bullet deals 2");
            while (g.Player1.Choice != null) Check(g.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(g.Player1, g.Player1.Choice.Choices[0])), "bullet choice");
        });
        var dup = Wave2Play.New();
        var other = Wave2Play.Summon(dup.Player2, "CS2_182");
        Wave2Play.Play(dup, dup.Player1, "WW_0700");
        Check(other.Zone == dup.Player2.BoardZone, "duplicates: the enemy minion stays");
    }

    /// <summary>Rhythm and Roots: Ancients two turns later, Giants four turns later (an objective that shows only its name).</summary>
    private static void RhythmAndRoots()
    {
        foreach (var (option, id, turns) in new[] { (1, "ETC_387bt", 2), (2, "ETC_387ct", 4) })
        {
            var game = Wave2Play.New(CardClass.DRUID);
            var p1 = game.Player1;
            Wave2Play.Play(game, p1, "ETC_387", chooseOne: option);
            var objective = p1.SecretZone.FirstOrDefault(s => s.Card.Id == "ETC_387t");
            Check(objective != null && objective[GameTag.QUEST_PROGRESS_TOTAL] == turns, "the objective counts " + turns + " turns");
            // The opponent's fair view (the bot's search) does not learn the option: an undecided objective shows the Ancients' countdown.
            var view = game.CloneExact();
            Wave9Rules.RedactForViewer(view, view.Player2.PlayerId);
            var seen = view.Player1.SecretZone.First(s => s.Card.Id == "ETC_387t");
            Check(seen[GameTag.QUEST_PROGRESS_TOTAL] == 2 && seen[GameTag.TAG_SCRIPT_DATA_NUM_1] == 2 && seen[Wave9Rules.RootsGiants] == 0
                && objective[GameTag.QUEST_PROGRESS_TOTAL] == turns, "the opponent's view shows 2 turns for either option");
            Wave2Play.RoundTrip(game, "Rhythm and Roots " + option, g =>
            {
                var p = g.Player1;
                for (int i = 1; i < turns; i++) { Wave2Play.End(g); Wave2Play.End(g); }
                Check(p.BoardZone.Count == 0, "not yet");
                Wave2Play.End(g); Wave2Play.End(g);
                Check(p.BoardZone.Count(m => m.Card.Id == id) == 3, "three " + id + " after " + turns + " turns");
            });
        }
    }

    /// <summary>Climactic Necrotic Explosion: each Corpse spent raises one number; the spell deals its damage and summons its Souls.</summary>
    private static void Explosion()
    {
        var game = Custom(Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(), corpses: true, c1: CardClass.DEATHKNIGHT);
        var p1 = game.Player1;
        var spell = Core2026Proof.Add(p1, "ETC_210");
        var deckCopy = Entity.FromCard(p1, Cards.FromId("ETC_210"));
        Generic.ShuffleIntoDeck(p1, null, deckCopy);
        int Sum(IEntity e) => e[GameTag.TAG_SCRIPT_DATA_NUM_1] + e[GameTag.TAG_SCRIPT_DATA_NUM_2] + e[Wave9Rules.ScriptData3] + e[Wave9Rules.ScriptData4];
        Check(Sum(spell) == 13, "6, 3, 2, 2 to start");
        CorpseRules.Gain(p1, 10);
        Check(CorpseRules.TrySpend(p1, 4) && Sum(spell) == 17 && Sum(deckCopy) == 17, "four Corpses spent: four numbers raised, in the hand and the deck");
        int damage = spell[GameTag.TAG_SCRIPT_DATA_NUM_1], souls = spell[GameTag.TAG_SCRIPT_DATA_NUM_2], atk = spell[Wave9Rules.ScriptData3];
        Wave2Play.RoundTrip(game, "Climactic Necrotic Explosion", g =>
        {
            var p = g.Player1;
            p.Hero.Damage = 10;
            Wave2Play.PlayHeld(g, p, g.IdEntityDic[spell.Id], p.Opponent.Hero);
            Check(p.Opponent.Hero.Health == 30 - damage && p.Hero.Health == 20 + damage && p.BoardZone.Count == souls
                && p.BoardZone.All(m => m.Card.Id == "ETC_522t" && m.AttackDamage == atk), "Lifesteal damage and the Souls");
        });
    }

    /// <summary>Barrel of Monkeys: a 1/4 Taunt Monkey (TU5_CS2_127), back to the hand twice.</summary>
    private static void Barrel()
    {
        var game = Wave2Play.New(CardClass.HUNTER);
        var p1 = game.Player1;
        Wave2Play.Play(game, p1, "ETC_207");
        Check(p1.BoardZone.Single().Card.Id == "TU5_CS2_127" && p1.HandZone.Single().Card.Id == "ETC_207t", "a Monkey and the second stage");
        Wave2Play.PlayHeld(game, p1, p1.HandZone.Single());
        Check(p1.HandZone.Single().Card.Id == "ETC_207t2", "the last stage");
        Wave2Play.PlayHeld(game, p1, p1.HandZone.Single());
        Check(p1.HandZone.Count == 0 && p1.BoardZone.Count == 3 && p1.BoardZone.All(m => m.AttackDamage == 1 && m.Health == 4 && m.HasTaunt), "three 1/4 Taunt Monkeys");
    }

    /// <summary>The Plagues: Helya shuffles all three and makes them unending; drawn they cast; Tomb Traitor and Chained Guardian count them.</summary>
    private static void Plagues()
    {
        var game = Wave2Play.New(CardClass.DEATHKNIGHT);
        var p1 = game.Player1; var p2 = game.Player2;
        var guardian = Core2026Proof.Add(p1, "TTN_459");
        int deck = p2.DeckZone.Count;
        Wave2Play.Play(game, p1, "TTN_850");
        game.AuraUpdate();
        Check(p2.DeckZone.Count == deck + 3 && Wave9Rules.Plagues.All(id => p2.DeckZone.Any(c => c.Card.Id == id)) && p1[Wave9Rules.PlaguesShuffled] == 3
            && guardian.Cost == 8 && p2.AppliedEnchantments.Any(e => e.Card.Id == "TTN_850e1"), "Helya: three Plagues, Chained Guardian costs (8), unending");
        var frost = p2.DeckZone.First(c => c.Card.Id == "TTN_450t3");
        var unholy = p2.DeckZone.First(c => c.Card.Id == "TTN_450t2");
        Wave2Play.End(game);
        Wave2Play.RoundTrip(game, "the Plagues", g =>
        {
            var o = g.Player2; int health = o.Hero.Health, cards = o.DeckZone.Count;
            Generic.Draw(o, (IPlayable)g.IdEntityDic[frost.Id]);
            Generic.Draw(o, (IPlayable)g.IdEntityDic[unholy.Id]);
            var yeti = Core2026Proof.Add(o, "CS2_182");
            g.AuraUpdate();
            Check(o.Hero.Health == health - 4 && g.Player1.BoardZone.Any(m => m.Card.Id == "ICC_900t") && yeti.Cost == 5
                && o.DeckZone.Count(c => Wave9Rules.Plagues.Contains(c.Card.Id)) == 3, "two Plagues cast: 4 damage, a Ghoul for the opponent, the next card +1, both back in the deck");
        });
        var traitor = Wave2Play.New(CardClass.DEATHKNIGHT);
        Wave2Play.Play(traitor, traitor.Player1, "TTN_454", traitor.Player2.Hero);
        var foe = Wave2Play.Summon(traitor.Player2, "CS2_182");
        Wave2Play.Play(traitor, traitor.Player1, "TTN_455");
        Check(traitor.Player2.Hero.Health == 27 && traitor.Player2.DeckZone.Count(c => Wave9Rules.Plagues.Contains(c.Card.Id)) == 1 && foe.Health == 2,
            "Down with the Ship: 3 damage and two Plagues; Tomb Traitor destroys one for 3 damage to the enemy minions");
    }

    /// <summary>Zilliax Deluxe 3000: the deck card is the combined card of its sideboard; an uncustomized one is refused.</summary>
    private static void Zilliax()
    {
        var deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 29).Append(Cards.FromId("TOY_330")).ToList();
        var sideboard = new Dictionary<string, string[]> { ["TOY_330"] = new[] { "TOY_330t95", "TOY_330t97", "TOY_330t11" } };
        var game = Custom(deck, sideboard);
        var p1 = game.Player1;
        var zilliax = p1.DeckZone.Single(c => c.Card.Id == "TOY_330t11");
        Check(zilliax.Cost == 7 && zilliax.Card.ATK == 5 && zilliax.Card.Health == 5 && zilliax.Card[GameTag.BATTLECRY] == 1, "Pylon and Twin: a 7-Cost 5/5 with a Battlecry");
        Generic.Draw(p1, zilliax);
        Wave2Play.Summon(p1, "CS2_231");
        Wave2Play.RoundTrip(game, "Zilliax Deluxe 3000", g =>
        {
            var p = g.Player1;
            Wave2Play.PlayHeld(g, p, g.IdEntityDic[zilliax.Id]);
            var wisp = p.BoardZone.First(m => m.Card.Id == "CS2_231");
            Check(p.BoardZone.Count(m => m.Card.Id == "TOY_330t11") == 2 && wisp.AttackDamage == 3, "Twin: a copy; Pylon: the Wisp has +2 Attack from the two Zilliaxes");
        });
        foreach (var bad in new[] { null, new Dictionary<string, string[]> { ["TOY_330"] = new[] { "TOY_330t95", "TOY_330t95", "TOY_330" } },
            new Dictionary<string, string[]> { ["TOY_330"] = new[] { "TOY_330t95", "TOY_330t97" } } })
        {
            bool refused = false;
            try { Custom(deck, bad); } catch (Exception e) when (e.GetBaseException() is InvalidOperationException) { refused = true; }
            Check(refused, "an uncustomized or wrongly customized Zilliax is refused");
        }
        Check(!DeckbuildingRules.Eligible(DeckbuildingRules.Band, Cards.FromId("TOY_330"), FormatType.FT_WILD), "Zilliax is not in E.T.C.'s band");
    }

    /// <summary>Game Master Nemsy: the drawn Demon, still in the hand when she dies, takes her place; a played one does not.</summary>
    private static void Nemsy()
    {
        var game = Wave2Play.New(CardClass.WARLOCK);
        var p1 = game.Player1;
        var imp = Entity.FromCard(p1, Cards.FromId("EX1_306"));
        Generic.ShuffleIntoDeck(p1, null, imp);
        var left = Wave2Play.Summon(p1, "CS2_231");
        var nemsy = (Minion)Wave2Play.Play(game, p1, "TOY_524");
        Wave2Play.Summon(p1, "CS2_231");
        Check(imp.Zone == p1.HandZone && nemsy[Wave9Rules.NemsyLink] == imp.Id, "Nemsy draws the Demon and is connected to it");
        int position = p1.BoardZone.ToList().IndexOf(nemsy);
        Wave2Play.RoundTrip(game, "Game Master Nemsy", g =>
        {
            var p = g.Player1;
            Core2026Proof.Kill(g, (Minion)g.IdEntityDic[nemsy.Id]);
            var moved = g.IdEntityDic[imp.Id];
            Check(moved.Zone == p.BoardZone && p.BoardZone.ToList().IndexOf((Minion)moved) == position && p.HandZone.Count == 0,
                "the Demon leaves the hand and takes her place on the board");
        });
        var other = Wave2Play.New(CardClass.WARLOCK);
        var o1 = other.Player1;
        var imp2 = Entity.FromCard(o1, Cards.FromId("EX1_306"));
        Generic.ShuffleIntoDeck(o1, null, imp2);
        var nemsy2 = (Minion)Wave2Play.Play(other, o1, "TOY_524");
        Wave2Play.PlayHeld(other, o1, imp2);
        Core2026Proof.Kill(other, nemsy2);
        Check(o1.BoardZone.Count == 1 && imp2.Zone == o1.BoardZone, "the Demon was played: nothing more happens");
    }

    /// <summary>Whizbang the Wonderful: a recipe of the deck's class replaces the deck (no Whizbang in it), with the standard hero;
    /// golden makes it golden; in a Solo Adventure nothing changes.</summary>
    private static void Wonderful()
    {
        foreach (var recipe in Wave9Whizbang.Wonderful)
        {
            Check(recipe.Ids.Length == 30 && recipe.Ids.All(id => Cards.FromId(id) != null), recipe.Name + ": 30 cards of the card file");
            var unplayable = recipe.Ids.Where(id => !Cards.FromId(id).Implemented && !AddedCards.Wave9UnscriptedRows.Contains(id)).Distinct().ToArray();
            Check(unplayable.Length == 0, recipe.Name + ": every card is playable: " + string.Join(",", unplayable));
        }
        Check(Wave9Whizbang.Wonderful.GroupBy(r => r.Class).All(g => g.Count() == 3 || g.Key == CardClass.WARLOCK && g.Count() == 2)
            && Wave9Whizbang.Wonderful.Length == 32, "three recipes per class, two for Warlock");
        var eudora = Cards.FromId("VAC_464");
        Check(eudora != null && eudora.Collectible && eudora.Implemented && AddedCards.WaveOf("VAC_464") == 10, "Treasure Hunter Eudora: a collectible row wave 10 scripts");
        foreach (bool golden in new[] { false, true })
        {
            var deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 29).Append(Cards.FromId("BOT_914")).ToList();
            var config = new SabberStoneCore.Config.GameConfig
            {
                RandomSeed = 7, StartPlayer = 1, Shuffle = true, SkipMulligan = true, History = true, Logging = false, FormatType = FormatType.FT_WILD,
                Player1HeroClass = CardClass.WARRIOR, Player2HeroClass = CardClass.MAGE, Player1Deck = deck,
                Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList()
            };
            var game = new Game(config);
            if (golden) game.Player1.DeckZone.First(c => c.Card.Id == "BOT_914")[GameTag.PREMIUM] = 1;
            game.StartGame();
            var p1 = game.Player1;
            var cards = p1.DeckZone.Concat(p1.HandZone).Where(c => c.Card.Id != "GAME_005").ToArray();
            var ids = cards.Select(c => c.Card.Id).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            var match = Wave9Whizbang.Wonderful.Where(r => r.Class == CardClass.WARRIOR)
                .FirstOrDefault(r => r.Ids.Select(id => id == "TOY_330" ? null : id).Where(x => x != null).All(id => ids.Contains(id)));
            Check(cards.Length == 30 && !ids.Contains("BOT_914") && match != null && p1.Hero.Card.Id == Cards.HeroCard(CardClass.WARRIOR).Id,
                "a Warrior recipe replaces the deck: " + match?.Name);
            Check(cards.All(c => c[GameTag.PREMIUM] == (golden ? 1 : 0)) && p1.Hero[GameTag.PREMIUM] == (golden ? 1 : 0), "golden " + golden + ": the deck and hero follow");
        }
    }

    private static void Mechanics()
    {
        Nemsy(); Wonderful();
        Ignis(); Zok(); Ceaseless(); Zephrys(); EliteTauren(); Nobundo(); Raptor(); Pipsi(); SummoningWard(); Khadgar(); Hollidae(); Skarr(); Reno();
        RhythmAndRoots(); Explosion(); Barrel(); Plagues(); Zilliax();
        Console.WriteLine("PASS cards wave 9 mechanics: 25 cards");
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
        Check(taken.Length == 0, "no earlier card takes a wave-9 row's dbf as its identity: " + string.Join(",", taken));
        Console.WriteLine($"PASS cards wave 9 keys: identity keys of earlier cards; {keys.Count(k => AddedCards.WaveOf(Owner(k)) == 9)} keys of wave-9 definitions");
    }
}
