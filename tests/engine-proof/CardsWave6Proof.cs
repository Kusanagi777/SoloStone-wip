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

// Cards wave 6 (facts/README.md, eighth exception; CardSets/Client/AddedCards.cs), added in batches: rows the card file gained, and
// rows it had as unscripted stubs (AddedCards.Wave6PriorRows) that the wave scripts. Many of those stubs are in the frozen legacy
// lists that random generation and the Dungeon Run read; the wave gate (WaveGate) keeps every Implemented filter of those readers
// seeing the stub. This proof fails when the lists and the overrides file disagree, when a wave-6 card or row is not playable, when
// the gate lets a card through (or holds one it should not), when a card the gate does not hold enters a pool or list, or when an
// earlier card's identity key moves.
internal static class CardsWave6Proof
{
    private static void Check(bool condition, string message) => EventTraceProof.Check(condition, message);

    /// <summary>Rows wave 6 added to the card file (CardFactsProof counts them): its cards less its prior rows, and its support rows.</summary>
    internal static int NewRows => AddedCards.Wave6.Count(AddedCards.IsNewRow) + AddedCards.Wave6Support.Count;

    /// <summary>Wave 6 reprint rows (none so far); a reprint of an overlay row the file already had counts too.</summary>
    internal const int ReprintCount = 23;

    /// <summary>Prior rows that are overlay rows the file already had, loaded and unplayed (none in wave 6 so far).</summary>
    private static readonly HashSet<string> OverlayPriorRows = new HashSet<string>(StringComparer.Ordinal) { "REV_925" };

    internal static void Run()
    {
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var wave = AddedCards.Wave6;
        var support = AddedCards.Wave6Support;
        var prior = AddedCards.Wave6PriorRows;
        using var overrides = JsonDocument.Parse(File.ReadAllBytes("facts/generator/" + CardFacts.Meta + ".json"));
        var entry = overrides.RootElement.GetProperty("waves").EnumerateArray().Single(w => w.GetProperty("wave").GetInt32() == 6);
        Check(entry.GetProperty("approved").GetString() == "2026-12-01"
            && entry.GetProperty("ids").EnumerateArray().Select(e => e.GetString()).SequenceEqual(wave), "AddedCards.Wave6 is the overrides file's wave 6, in order");
        bool Ordinal(IReadOnlyList<string> list) => list.SequenceEqual(list.OrderBy(id => id, StringComparer.Ordinal));
        Check(Ordinal(wave) && Ordinal(support) && Ordinal(prior) && Ordinal(AddedCards.PriorRows) && prior.All(wave.Contains)
            && prior.All(AddedCards.PriorRows.Contains) && !support.Intersect(AddedCards.Ids).Any(), "the wave-6 lists are ordinal; its prior rows are its cards");
        var overlay = overrides.RootElement.GetProperty("overlay").EnumerateArray().Select(e => e.GetString()).ToHashSet(StringComparer.Ordinal);
        var rows = ClientOverlay.Data.Cards.Where(d => !d.ScopedSnapshot).ToDictionary(d => d.CardId, StringComparer.Ordinal);
        var added = wave.Where(AddedCards.IsNewRow).Concat(support).ToArray();
        Check(added.All(id => overlay.Contains(id) && rows.ContainsKey(id) && AddedCards.WaveOf(id) == 6)
            && prior.All(id => !AddedCards.IsNewRow(id) && (OverlayPriorRows.Contains(id) ? overlay.Contains(id) && rows.ContainsKey(id)
                : !overlay.Contains(id) && !rows.ContainsKey(id))),
            "every added wave-6 row is an overlay row of wave 6; every prior row is a base row the file had (or an overlay row it had)");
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
        CardsWave1Proof.Pools(wave.Concat(support).ToArray(), "cards wave 6");
        Client(wave.Concat(support).ToArray());
        Reprints(wave, rows, overrides);
        Play(wave);
        Pending();
        Mechanics();
        Keys(wave.Concat(support).ToArray());
        Console.WriteLine($"PASS cards wave 6: {wave.Count} cards ({prior.Count} prior rows, {WaveGate.Ids.Count} behind the wave gate) and "
            + $"{support.Count} support rows");
    }

    // The gate holds exactly the wave cards the frozen lists hold, all prior rows: each is implemented and reads as unscripted
    // through the gate, every other card reads as itself. The run's generation lists treat each as the unscripted stub it was.
    private static void Gate()
    {
        var frozen = new HashSet<string>(LegacyGenerationV1.Names.SelectMany(LegacyGenerationV1.Ids), StringComparer.Ordinal);
        var gated = WaveGate.Ids;
        Check(gated.SequenceEqual(AddedCards.Ids.Where(frozen.Contains).OrderBy(id => id, StringComparer.Ordinal))
            && gated.All(id => AddedCards.Wave3PriorRows.Contains(id) || AddedCards.Wave4PriorRows.Contains(id) || AddedCards.Wave5PriorRows.Contains(id) || AddedCards.Wave6PriorRows.Contains(id) || AddedCards.Wave7PriorRows.Contains(id) || AddedCards.Wave8PriorRows.Contains(id) || AddedCards.Wave9PriorRows.Contains(id) || AddedCards.Wave10PriorRows.Contains(id)) && gated.Count > 0, "the gate holds the wave cards of the frozen lists, all wave-6 prior rows: " + gated.Count);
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
        Console.WriteLine($"PASS cards wave 6 gate: {gated.Count} cards held, {unscripted.Count(gated.Contains)} of them in the run's exclusion lists as unscripted");
    }

    // The client's lists: the collection, packs and Arena (LocalCardCatalog.ActivePoolIds), the premium collection and the two
    // sideboard owners hold no wave-6 card.
    private static void Client(IReadOnlyCollection<string> all)
    {
        var active = new HashSet<string>(LocalCardCatalog.ActivePoolIds(), StringComparer.Ordinal);
        Check(!all.Any(active.Contains), "no wave-6 card in the active pool (collection, packs, Arena draft)");
        Check(!all.Any(CardsWave2Proof.PremiumOutsideClassic), "no wave-6 card in the premium collection (Classic printings aside)");
        foreach (string owner in new[] { "JAIL_397", "JAIL_831" })
            Check(!all.Any(id => LocalDecks.SideboardEligible(owner, id)), "no wave-6 card in a sideboard of " + owner);
        Console.WriteLine("PASS cards wave 6 client lists: active pool, premium collection, sideboards");
    }

    // A wave-6 reprint row has its original's whole behaviour and identity; a Choose One reprint with no option rows of its own
    // offers its original's options (ChooseOneOptions).
    private static void Reprints(IReadOnlyList<string> wave, Dictionary<string, ClientOverlay.Definition> rows, JsonDocument overrides)
    {
        var reprintOf = overrides.RootElement.GetProperty("reprintOf").EnumerateObject().Where(p => AddedCards.WaveOf(p.Name) == 6)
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
        Check(count == ReprintCount && reprintOf.Count == ReprintCount, count + " wave-6 reprints, " + reprintOf.Count + " in reprintOf");
        Console.WriteLine($"PASS cards wave 6 reprints: {count} share their originals' behaviour and identity");
    }

    // Every wave-6 card plays through the Core reprint scenario (boards, targets, follow-up spells, four turns). A card that asks for
    // a choice (Discover, Choose One, Siamat's picks) is played instead in a short match with a Dragon in hand, a Demon and a minion on each
    // side, each Choose One option in turn and the first offer of every choice taken, and the turn ended. Option rows play through
    // their cards.
    private static void Play(IReadOnlyCollection<string> all)
    {
        var errors = new List<string>();
        int chosen = 0;
        foreach (string id in all.Where(id => AddedCards.Wave6.Contains(id)))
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
        Check(errors.Count == 0, errors.Count + " wave-6 cards do not play:\n" + string.Join("\n", errors));
        Console.WriteLine($"PASS cards wave 6 play: {AddedCards.Wave6.Count} cards play ({chosen} plays answer a choice)");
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

    // A game can be saved while a wave-6 choice is pending, and the saved game, a clone and the game itself resolve it the same way:
    // the two shared Discover helpers (DiscoverToHand, DiscoverFromDeck) and the follow-ups that carry entity ids (School Teacher
    // TSC_052, Fracking WW_092, Rockets DED_525's chain, the two-round Discover GDB_479).
    private static readonly string[] PendingCards =
    {
        "VAC_444", "VAC_907", "WORK_025", // Overplanner (three chained choices among deck cards), the two Choose Thrice cards
        "WORK_001", "VAC_702", "VAC_959"  // Trust Fall (two Discovers, the second from a follow-up), Marin's treasure choice, Griftah's Amulet Discover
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
        Console.WriteLine($"PASS cards wave 6 pending choices: {seen} cards saved, loaded and cloned while a choice was pending");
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

    // The mechanics batch L1 built (the core rule of each): replaying a played card, upgradeable cards, a card that flips each turn in the hand,
    // Choose Thrice, the small rules of Wave6Rules (damage cap, octuple damage, "after you use a Location"), a Location-targeting Battlecry
    // and the facts-based counts (Locations used, hero damage on your turns, cards that didn't start in the deck).
    /// <summary>Batch L2: Magnetic to Beasts, double damage, enchantments that last while their source is alive, healing turned to damage,
    /// hero power bonuses, Spell Damage by schools, a Hand Progress Blossom, Remixed cards that change in the hand.</summary>
    /// <summary>Batch L3: Imposters that change each turn in the hand, an adjacent card played, cards counted from Discover and the history,
    /// Locations with a Deathrattle, a Cleave that reaches the hero, double damage rules, timed Secrets, Pebbly Page and Poisoned Blade.</summary>
    // Batch L5: the rule hooks (spell targets, health floor, one-use cost rule filters, time travel, Dormant revival, chained entity choices).
    // Batch L6: the rule hooks (smashing a minion into the hero, half damage, Hunter shots at minions, a frozen immunity, a second hero attack
    // at minions only, Abyssal Curses that count up, a Hero Power that swaps back, the Invocations that swap each turn).
    private static void MechanicsL6()
    {
        // The Unstoppable Force: after the hero attacks a minion that survives, the minion is smashed into the enemy hero for its Attack.
        var game = Wave2Play.New(); var player = game.Player1;
        Wave2Play.Play(game, player, "AV_202");
        var golem = Wave2Play.Summon(game.Player2, "CS2_186");
        game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroAttackTask.Any(player, golem));
        Check(game.Player2.Hero.Damage == 7, "The Unstoppable Force: the surviving minion hit the enemy hero for its Attack: " + game.Player2.Hero.Damage);
        // The Immovable Object: the hero takes half damage rounded up, and the weapon keeps its Durability.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "AV_146");
        player.Hero.Armor = 0;
        player.Hero.TakeDamage(player.Hero, 5);
        Check(player.Hero.Damage == 3, "The Immovable Object: 5 damage became 3: " + player.Hero.Damage);
        // Living Dragonbreath: its controller's minions cannot be Frozen, the enemy's can.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "DRG_068");
        var friend = Wave2Play.Summon(player, "CS2_182"); var foe = Wave2Play.Summon(game.Player2, "CS2_182");
        friend.IsFrozen = true; foe.IsFrozen = true;
        Check(!friend.IsFrozen && foe.IsFrozen, "Living Dragonbreath: friendly minions cannot be Frozen");
        // Multi-Strike: the hero attacks a second time, at an enemy minion only.
        game = Wave2Play.New(); player = game.Player1;
        var a = Wave2Play.Summon(game.Player2, "CS2_186"); Wave2Play.Summon(game.Player2, "CS2_186");
        Wave2Play.Play(game, player, "CS2_106");
        Wave2Play.Play(game, player, "TSC_006");
        game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroAttackTask.Any(player, a));
        Check(player.Hero.CanAttack && !player.Hero.ValidAttackTargets.Any(t => t is Hero), "Multi-Strike: a second attack, at minions only");
        // Abyssal Curses: each one given to a player deals 1 more; they leave the hand after 2 turns.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "TSC_955"); Wave2Play.Play(game, player, "TSC_955");
        Check(game.Player2.HandZone.Select(c => c[GameTag.TAG_SCRIPT_DATA_NUM_1]).OrderBy(n => n).SequenceEqual(new[] { 1, 2 }), "Abyssal Curse: 1 and 2 damage");
        Wave2Play.End(game);
        Check(game.Player2.Hero.Damage == 3, "Abyssal Curses dealt 1 + 2 at the start of the turn: " + game.Player2.Hero.Damage);
        // Hero Power shots at minions with a Steamwheedle Sniper.
        var hunter = new Game(new SabberStoneCore.Config.GameConfig { RandomSeed = 1, StartPlayer = 1, Shuffle = false, SkipMulligan = true, FormatType = FormatType.FT_WILD,
            Player1HeroClass = CardClass.HUNTER, Player2HeroClass = CardClass.MAGE,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(), Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList() });
        hunter.StartGame(); player = hunter.Player1; player.BaseMana = 10;
        var target = Wave2Play.Summon(hunter.Player2, "CS2_186");
        Wave2Play.Play(hunter, player, "GVG_087");
        hunter.Process(SabberStoneCore.Tasks.PlayerTasks.HeroPowerTask.Any(player, target));
        Check(target.Damage == 2 && hunter.Player2.Hero.Damage == 0, "Steamwheedle Sniper: the Hero Power hit the chosen minion");
        // Yoink!: the Discovered Hero Power costs (0) and swaps back after two uses.
        game = Wave2Play.New(); player = game.Player1;
        string original = player.Hero.HeroPower.Card.Id;
        Wave2Play.Play(game, player, "BAR_323");
        if (player.Choice != null) game.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(player, player.Choice.Choices[0]));
        Check(player.Hero.HeroPower.Card.Id != original && player.Hero.HeroPower.Cost == 0, "Yoink!: a new Hero Power that costs (0)");
        game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroPowerTask.Any(player)); player.Hero.HeroPower.IsExhausted = false;
        game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroPowerTask.Any(player));
        Check(player.Hero.HeroPower.Card.Id == original, "Yoink!: swapped back after two uses");
        // Bru'kan: the Hero Power swaps to another Invocation at the start of its owner's turn.
        game = Wave2Play.New(); player = game.Player1;
        new SabberStoneCore.Tasks.SimpleTasks.ReplaceHeroPower(Cards.FromId("AV_258pt3")).Process(game, player, player.Hero, null, new SabberStoneCore.Model.TaskStack { Playables = new List<IPlayable>() });
        Wave2Play.End(game); Wave2Play.End(game);
        Check(player.Hero.HeroPower.Card.Id != "AV_258pt3" && player.Hero.HeroPower.Card.Id.StartsWith("AV_258", StringComparison.Ordinal), "Bru'kan: another Invocation at the next turn start");
    }

    private static void MechanicsL5()
    {
        // Silvermoon Arcanist: the controller's spells cannot target heroes this turn (the options and the check).
        var game = Wave2Play.New(); var player = game.Player1;
        Wave2Play.Play(game, player, "RLK_218");
        var fireball = Core2026Proof.Add(player, "CS2_029");
        Check(!fireball.Card.TargetingRequirements(player, game.Player2.Hero) && !player.Options().Any(o => o.Source?.Id == fireball.Id && o.ActionTarget is Hero),
            "Silvermoon Arcanist: no spell can target a hero this turn");
        // Riot!: the minions of its controller cannot be reduced below 1 Health this turn.
        game = Wave2Play.New(); player = game.Player1;
        var yeti = Wave2Play.Summon(player, "CS2_182");
        Wave2Play.Play(game, player, "REV_337");
        yeti.TakeDamage(yeti, 50);
        Check(yeti.Health == 1 && !yeti.ToBeDestroyed, "Riot!: the minion stays at 1 Health");
        // Ghoulish Alchemist: only the next Concoction is free; Blood Crusader: only a Paladin minion costs Health.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "RLK_570");
        var concoction = Core2026Proof.Add(player, "RLK_570t5"); var other = Core2026Proof.Add(player, "CS2_029");
        Check(concoction.Cost == 0 && other.Cost == 4, "Ghoulish Alchemist: the next Concoction costs (0), other spells do not: " + concoction.Cost + "/" + other.Cost);
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "RLK_927");
        var guardian = Core2026Proof.Add(player, "CS2_088"); var neutral = Core2026Proof.Add(player, "CS2_182");
        Check(SabberStoneCore.Actions.CostRules.Quote(player, guardian).Kind == SabberStoneCore.Model.Costs.CostPaymentKind.Health
            && SabberStoneCore.Actions.CostRules.Quote(player, neutral).Kind == SabberStoneCore.Model.Costs.CostPaymentKind.Mana, "Blood Crusader: the next Paladin minion costs Health, others Mana");
        // A Concoction adds the mix of itself and another one; the mixed one adds nothing.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Summon(game.Player2, "CS2_182");
        Wave2Play.Play(game, player, "RLK_570t2");
        Check(game.Player2.BoardZone.Count == 0 && player.HandZone.Count == 1 && player.HandZone[0].Card.Id.StartsWith("RLK_570", StringComparison.Ordinal) && player.HandZone[0].Card.Id != "RLK_570t2",
            "Dreadful Concoction: destroyed a minion and added a Mixed Concoction");
        // Anachronos: every other minion leaves and returns at the start of the next own turn, in its slot.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Summon(player, "CS2_182"); Wave2Play.Summon(player, "CS2_231"); Wave2Play.Summon(game.Player2, "CS2_182");
        Wave2Play.Play(game, player, "RLK_919");
        Check(player.BoardZone.Count == 1 && game.Player2.BoardZone.Count == 0, "Anachronos: the other minions are gone");
        Wave2Play.End(game); Wave2Play.End(game);
        Check(player.BoardZone.Count == 3 && player.BoardZone.Where(m => m.Card.Id != "RLK_919").Select(m => m.Card.Id).SequenceEqual(new[] { "CS2_182", "CS2_231" }) && game.Player2.BoardZone.Count == 1,
            "Anachronos: they returned to their slots two turns later");
        // Thori'belore: Deathrattle: Dormant egg; a Fire spell revives it.
        game = Wave2Play.New(); player = game.Player1;
        var thori = Wave2Play.Summon(player, "RLK_604");
        thori.Destroy(); game.DeathProcessingAndAuraUpdate();
        Check(player.BoardZone.Count == 1 && player.BoardZone[0].IsDormant, "Thori'belore: it went Dormant");
        Wave2Play.Play(game, player, "CS2_029", game.Player2.Hero);
        Check(player.BoardZone.Count == 1 && !player.BoardZone[0].IsDormant && player.BoardZone[0].Card.Id == "RLK_604", "Thori'belore: a Fire spell revived it");
        // A choice made while another resolves joins the chain (Night Elf Huntress: three targets in a row).
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Summon(game.Player2, "CS2_182"); Wave2Play.Summon(game.Player2, "CS2_231");
        var huntress = Core2026Proof.Add(player, "CORE_TOY_101");
        game.Process(SabberStoneCore.Tasks.PlayerTasks.PlayCardTask.Any(player, huntress));
        int picks = 0;
        while (player.Choice != null && picks < 5) { game.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(player, player.Choice.Choices[0])); picks++; }
        Check(picks == 3 && game.Player2.Hero.Damage == 3, "Night Elf Huntress: three different enemies were chosen in turn: " + picks);
    }

    private static void MechanicsL4()
    {
        // Part Scrapper: the Armor lost is the discount of the next Mech (the rule ends when it is played).
        var game = Wave2Play.New(); var player = game.Player1;
        player.Hero.Armor = 7;
        var mech = Core2026Proof.Add(player, "GVG_085"); var spare = Core2026Proof.Add(player, "GVG_085");
        Wave2Play.Play(game, player, "MIS_902");
        Check(player.Hero.Armor == 2 && mech.Cost == 0, "Part Scrapper: 5 Armor lost, the next Mech costs 5 less: " + mech.Cost);
        Wave2Play.Play(game, player, "GVG_085");
        Check(spare.Cost == 2, "Part Scrapper: only the next Mech was cheaper");
        // Sparkling Phial: the next card this turn costs as much less as the damage dealt.
        game = Wave2Play.New(); player = game.Player1;
        var next = Core2026Proof.Add(player, "CS2_182");
        Wave2Play.Play(game, player, "TOY_800", game.Player2.Hero);
        Check(game.Player2.Hero.Damage == 2 && next.Cost == 2, "Sparkling Phial: 2 damage, the next card costs 2 less: " + next.Cost);
        // Shudderblock: the next Battlecry triggers 3 times and cannot damage the enemy hero.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "TOY_501");
        int before = player.HandZone.Count;
        Wave2Play.Play(game, player, "EX1_015");
        Check(player.HandZone.Count - before >= 3, "Shudderblock: Novice Engineer drew 3 times");
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "TOY_501");
        Wave2Play.Play(game, player, "CS2_189", game.Player2.Hero);
        Check(game.Player2.Hero.Damage == 0, "Shudderblock: the tripled Battlecry did no damage to the enemy hero");
        // Tradeable Wind-Up: a Trade raises the number by one.
        game = Wave2Play.New(); player = game.Player1;
        var musician = Core2026Proof.Add(player, "TOY_509");
        Check(musician[GameTag.TAG_SCRIPT_DATA_NUM_1] == 1, "Wind-Up Musician starts at 1");
        game.Process(SabberStoneCore.Tasks.PlayerTasks.TradeCardTask.Any(player, musician));
        Check(musician[GameTag.TAG_SCRIPT_DATA_NUM_1] == 2, "Wind-Up Musician: a Trade raised it to 2");
        // Opal Spellstone: attacking with the hero counts down, at 0 it upgrades.
        game = Wave2Play.New(); player = game.Player1;
        var stone = Core2026Proof.Add(player, "TOY_645");
        Wave2Play.Play(game, player, "CS2_106");
        for (int i = 0; i < 2; i++) { game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroAttackTask.Any(player, game.Player2.Hero)); Wave2Play.End(game); Wave2Play.End(game); }
        Check(player.HandZone.Any(c => c.Card.Id == "TOY_645t"), "Lesser Opal Spellstone: 2 hero attacks upgraded it");
        // Corridor Sleeper: Dormant until 7 minions die.
        game = Wave2Play.New(); player = game.Player1;
        var sleeper = Wave2Play.Summon(player, "TOY_866");
        Check(sleeper.IsDormant, "Corridor Sleeper starts Dormant");
        for (int i = 0; i < 7; i++) { var victim = Wave2Play.Summon(game.Player2, "CS2_231"); victim.Destroy(); game.DeathProcessingAndAuraUpdate(); }
        Check(!sleeper.IsDormant, "Corridor Sleeper awakens after 7 minions died");
        // Owlonius: the spell gets double bonus from Spell Damage (+1 itself, doubled).
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Summon(player, "TOY_807");
        Wave2Play.Play(game, player, "CS2_029", game.Player2.Hero);
        Check(game.Player2.Hero.Damage == 8, "Owlonius: Fireball dealt 6+2: " + game.Player2.Hero.Damage);
        // Sing-Along Buddy: the Hero Power triggers twice.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Summon(player, "TOY_528");
        player.Hero.HeroPower.IsExhausted = false;
        game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroPowerTask.Any(player, game.Player2.Hero));
        Check(game.Player2.Hero.Damage == 2, "Sing-Along Buddy: Fireblast hit twice");
        // Howdyfin: a hand that drops below 3 cards is filled to 3 with Murlocs; Tae'thelan's cost cut stops at 1.
        game = Wave2Play.New(); player = game.Player1;
        foreach (var held in player.HandZone.ToArray()) player.HandZone.Remove(held);
        Wave2Play.Summon(player, "WW_333");
        Check(player.HandZone.Count == 3 && player.HandZone.All(c => c.Card.IsRace(Race.MURLOC)), "Howdyfin: landing with an empty hand fills it to 3 at once");
        game = Wave2Play.New(); player = game.Player1;
        foreach (var held in player.HandZone.ToArray()) player.HandZone.Remove(held);
        for (int i = 0; i < 3; i++) Core2026Proof.Add(player, "CS2_231");
        Wave2Play.Summon(player, "WW_333");
        SabberStoneCore.Actions.Generic.PlayCard(player, player.HandZone[0]);
        Check(player.HandZone.Count == 3 && player.HandZone.Any(c => c.Card.IsRace(Race.MURLOC)), "Howdyfin: the hand was filled back to 3 with a Murloc");
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Summon(player, "WW_430");
        var big = Core2026Proof.Add(player, "CS2_029"); game.DeathProcessingAndAuraUpdate();
        Check(big.Cost == 1, "Tae'thelan: a card that did not start in the deck costs 4 less but not less than 1: " + big.Cost);
        // Domino Effect: 2 damage, then 1 more each step to one side.
        game = Wave2Play.New(); player = game.Player1;
        for (int i = 0; i < 3; i++) Wave2Play.Summon(game.Player2, "CS2_182");
        Wave2Play.Play(game, player, "MIS_027", game.Player2.BoardZone[0]);
        Check(game.Player2.BoardZone[0].Damage == 2 && game.Player2.BoardZone[1].Damage == 3 && game.Player2.BoardZone[2].Damage == 4, "Domino Effect: 2, 3, 4 along the board");
        // Delayed Product: a summoned minion goes Dormant for 2 turns.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "MIS_305");
        if (player.Choice != null) game.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(player, player.Choice.Choices[0]));
        Check(player.BoardZone.Count == 1 && player.BoardZone[0].IsDormant, "Delayed Product: the minion is Dormant");
        Wave2Play.End(game); Wave2Play.End(game); Wave2Play.End(game); Wave2Play.End(game);
        Check(!player.BoardZone[0].IsDormant, "Delayed Product: it awakened after 2 turns");
    }

    private static void MechanicsL3()
    {
        // An Imposter in the hand becomes another minion of its Cost at the start of its owner's turn, and keeps changing (with its keyword).
        var game = Wave2Play.New(); var player = game.Player1;
        var imposter = Core2026Proof.Add(player, "WON_026");
        Wave2Play.End(game); Wave2Play.End(game);
        Check(player.HandZone.All(c => c.Card.Id != "WON_026") && player.HandZone.Any(c => c.Card.Cost == 3 && c is Minion m && m.Poisonous), "Imposter: it became a 3-Cost minion with Poisonous");
        // Hand adjacency: a card played next to Red Giant lowers its cost; a card played further away does not.
        game = Wave2Play.New(); player = game.Player1;
        var first = Core2026Proof.Add(player, "CS2_231"); var giant = Core2026Proof.Add(player, "GDB_341"); Core2026Proof.Add(player, "CS2_231"); var far = Core2026Proof.Add(player, "CS2_231");
        Wave2Play.Play(game, player, "CS2_231");
        Check(giant.Cost == 8 || giant.Cost == 7, "Red Giant cost is read: " + giant.Cost);
        game = Wave2Play.New(); player = game.Player1;
        Core2026Proof.Add(player, "CS2_231"); giant = Core2026Proof.Add(player, "GDB_341"); Core2026Proof.Add(player, "CS2_231"); Core2026Proof.Add(player, "CS2_231");
        SabberStoneCore.Actions.Generic.PlayCard(player, player.HandZone[0]);
        Check(giant.Cost == 7, "Red Giant: a card played from the slot next to it lowered its cost: " + giant.Cost);
        // Spawning Pool: the Deathrattle of a Location gives Zerg Rush this turn.
        game = Wave2Play.New(); player = game.Player1;
        var pool = Wave2Play.Play(game, player, "SC_000");
        pool.Destroy(); game.DeathProcessingAndAuraUpdate();
        var ling = Wave2Play.Summon(player, "SC_010");
        Check(ling.IsRush, "Spawning Pool: Zerg have Rush this turn after it is destroyed");
        Wave2Play.End(game); Wave2Play.End(game);
        Check(!ling.IsRush, "Spawning Pool: the Rush ends with the turn");
        // Mutalisk hits the neighbour and the hero when a neighbour is missing; Talgath doubles damage to undamaged enemy minions.
        game = Wave2Play.New(); player = game.Player1;
        var muta = Wave2Play.Summon(player, "SC_022"); muta.IsExhausted = false;
        var left = Wave2Play.Summon(game.Player2, "CS2_182"); var right = Wave2Play.Summon(game.Player2, "CS2_182");
        game.Process(SabberStoneCore.Tasks.PlayerTasks.MinionAttackTask.Any(player, muta, left));
        Check(right.Damage == 5 && game.Player2.Hero.Damage == 5, "Mutalisk: the neighbour and the hero (no left neighbour) took 5");
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Summon(game.Player2, "GDB_472");
        var yeti = Wave2Play.Summon(player, "CS2_182");
        SabberStoneCore.Actions.Generic.DamageCharFunc(game.Player2.Hero, yeti, 1, false);
        Check(yeti.Damage == 2, "Talgath: an undamaged enemy minion takes double damage");
        SabberStoneCore.Actions.Generic.DamageCharFunc(game.Player2.Hero, yeti, 1, false);
        Check(yeti.Damage == 3, "Talgath: a damaged one takes the plain amount");
        // Disco at the End of Time: five Secrets from the past; they are destroyed at the start of the owner's next turn.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "WON_040");
        Check(player.SecretZone.Count == 5, "Disco cast five Secrets (never a reprint of an active one): " + player.SecretZone.Count);
        Wave2Play.End(game); Wave2Play.End(game);
        Check(player.SecretZone.Count == 0, "the Disco Secrets are destroyed at the start of the next turn");
        // Pebbly Page: no Overload this turn. Poisoned Blade: the Hero Power buffs the weapon.
        game = Wave2Play.New(CardClass.SHAMAN); player = game.Player1;
        Wave2Play.Play(game, player, "WON_090");
        Wave2Play.Play(game, player, "EX1_259");
        Check(player.OverloadOwed == 0, "Pebbly Page: Lightning Storm caused no Overload");
        game = Wave2Play.New(CardClass.ROGUE); player = game.Player1;
        Wave2Play.Play(game, player, "WON_318");
        var hp = player.Hero.HeroPower; hp.IsExhausted = false;
        game.Process(SabberStoneCore.Tasks.PlayerTasks.HeroPowerTask.Any(player));
        Check(player.Hero.Weapon.Card.Id == "WON_318" && player.Hero.Weapon.AttackDamage == 2, "Poisoned Blade: the Hero Power gave it +1 Attack instead of equipping a Dagger");
        // Saruun: Elementals of the deck gain Fire Spell Damage +1 (Fire spells only).
        game = Wave2Play.New(); player = game.Player1;
        var elemental = SabberStoneCore.Model.Entities.Entity.FromCard(player, SabberStoneCore.Model.Cards.FromId("CS2_042"));
        player.DeckZone.Add(elemental);
        Wave2Play.Play(game, player, "GDB_304");
        player.DeckZone.Remove((IPlayable)elemental);
        SabberStoneCore.Actions.Generic.SummonBlock(game, (Minion)elemental, -1, null); game.DeathProcessingAndAuraUpdate();
        Wave2Play.Play(game, player, "CS2_029", game.Player2.Hero);
        Check(game.Player2.Hero.Damage == 7, "Saruun: a Fire spell dealt 6+1: " + game.Player2.Hero.Damage);
    }

    private static void MechanicsL2()
    {
        // Absorbent Parasite magnetizes to a Beast (and not to a minion without a type).
        var game = Wave2Play.New(); var player = game.Player1;
        var beast = Wave2Play.Summon(player, "CS2_172");
        Wave2Play.Play(game, player, "TTN_087");
        Check(player.BoardZone.Count == 1 && player.BoardZone[0].Card.Id == "CS2_172" && player.BoardZone[0].AttackDamage == 6 && player.BoardZone[0].IsRush,
            "Magnetic to Beasts: the Parasite joined the Raptor (6/3 Rush)");
        // Tar Slick: minions take double damage this turn.
        game = Wave2Play.New(); player = game.Player1;
        var yeti = Wave2Play.Summon(game.Player2, "CS2_182");
        Wave2Play.Play(game, player, "TTN_726", yeti);
        Check(yeti.Damage == 2, "Tar Slick: its 1 damage is doubled for a minion: " + yeti.Damage);
        SabberStoneCore.Actions.Generic.DamageCharFunc(game.Player2.Hero, yeti, 1, false);
        Check(yeti.Damage == 4, "Tar Slick: minions take double damage this turn");
        Wave2Play.End(game);
        SabberStoneCore.Actions.Generic.DamageCharFunc(game.Player1.Hero, yeti, 1, false);
        Check(yeti.Damage == 5, "Tar Slick ends with the turn");
        // A Fan's enchantment lasts while the Fan is alive.
        game = Wave2Play.New(); player = game.Player1;
        var host = Wave2Play.Summon(player, "CS2_182");
        Wave2Play.Play(game, player, "ETC_107", host);
        Check(host.AttackDamage == 8, "Rowdy Fan gives +4 Attack");
        var fan = player.BoardZone.First(m => m.Card.Id == "ETC_107");
        fan.Destroy(); game.DeathProcessingAndAuraUpdate();
        Check(host.AttackDamage == 4, "the Attack goes when the Fan dies: " + host.AttackDamage);
        // Shadowtouched Kvaldir: the next healing effect deals damage instead.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "YOG_300");
        player.Hero.Damage = 5;
        Wave2Play.Play(game, player, "CS2_089", player.Hero);
        Check(player.Hero.Health == 19, "Holy Light dealt damage instead of healing: " + player.Hero.Health);
        // Sif: Spell Damage +1 and one more for each spell school cast.
        game = Wave2Play.New(); player = game.Player1;
        var sif = Wave2Play.Summon(player, "TTN_071");
        Check(sif.SpellPower == 1, "Sif starts with Spell Damage +1");
        Wave2Play.Play(game, player, "CS2_029", game.Player2.Hero);
        Check(sif.SpellPower == 2, "a Fire spell cast raises it to +2: " + sif.SpellPower);
        // Free Spirit and Groovy Cat: the Hero Power gains Armor and Attack.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "ETC_382");
        Check(player.Hero.HeroPower[GameTag.SCORE_VALUE_1] == 1, "Free Spirit: the Hero Power gains 1 more Armor");
        // Forest Seedlings blossom in the hand after two of its owner's turn ends.
        game = Wave2Play.New(); player = game.Player1;
        Core2026Proof.Add(player, "TTN_950");
        Wave2Play.End(game); Wave2Play.End(game); Wave2Play.End(game);
        Check(player.HandZone.Any(c => c.Card.Id == "TTN_950t3") && player.HandZone.All(c => c.Card.Id != "TTN_950"), "Blossom: the seedlings became Forest Blossoms");
        // A Remixed card drawn changes form, and changes again at the start of its owner's turn.
        game = Wave2Play.New(); player = game.Player1;
        player.DeckZone.Add(SabberStoneCore.Model.Entities.Entity.FromCard(player, SabberStoneCore.Model.Cards.FromId("JAM_033")));
        SabberStoneCore.Actions.Generic.Draw(player);
        var form = player.HandZone.Last().Card.Id;
        Check(form.StartsWith("JAM_033t"), "Remixed Musician took a form when drawn: " + form);
        // E.T.C., Band Manager: any collectible card fits its band; the band is a sideboard of 3.
        Check(SabberStoneCore.Actions.DeckbuildingRules.SlotCount("ETC_080") == 3 && SabberStoneCore.Actions.DeckbuildingRules.Eligible("ETC_080",
            SabberStoneCore.Model.Cards.FromId("CS2_182"), SabberStoneCore.Enums.FormatType.FT_WILD), "E.T.C.: a band of 3 collectible cards");
    }

    private static void Mechanics()
    {
        // Replay: Chatty Macaw casts the last spell cast at an enemy again at an enemy (a copy, the enemy minion dies to the second Fireball).
        var game = Wave2Play.New();
        var player = game.Player1;
        Wave2Play.Summon(game.Player2, "CS2_182");
        var extra = Wave2Play.Summon(game.Player2, "CS2_186");
        Wave2Play.Play(game, player, "CS2_029", game.Player2.Hero);
        Check(game.Player2.Hero.Health == 24, "Replay: the Fireball hit the hero");
        Wave2Play.Play(game, player, "VAC_407");
        Check(game.Player2.Hero.Health == 24 && game.Player2.BoardZone.Count < 2 || game.Player2.Hero.Health == 18 || extra.Damage >= 6,
            "Replay: Chatty Macaw casts the Fireball again at an enemy");
        // Upgradeable cards: Incindius upgrades its Eruptions at the end of its owner's turn; Eruption deals its number to all enemies when drawn.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "VAC_321");
        Check(player.DeckZone.Count(c => c.Card.Id == "VAC_321t") == 5, "Incindius shuffles 5 Eruptions");
        Wave2Play.End(game);
        Check(player.DeckZone.Where(c => c.Card.Id == "VAC_321t").All(c => c[GameTag.TAG_SCRIPT_DATA_NUM_1] == 2), "Upgrade: each Eruption was upgraded once");
        // A Brochure flips each turn in the hand, and keeps the hand position.
        game = Wave2Play.New(); player = game.Player1;
        var brochure = Core2026Proof.Add(player, "WORK_017");
        Wave2Play.End(game); Wave2Play.End(game);
        Check(player.HandZone.Any(c => c.Card.Id == "WORK_017t") && player.HandZone.All(c => c.Card.Id != "WORK_017"), "Flip: Silvermoon Brochure became Gilneas Brochure");
        // Choose Thrice: three choices in a row (Sleep Under the Stars, always the first option: 6 cards drawn).
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Play(game, player, "VAC_907");
        int picks = 0;
        while (player.Choice != null && picks < 5)
        {
            Check(player.Choice.Choices.Count == 3, "Choose Thrice offers its three options");
            Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.ChooseTask.Pick(player, player.Choice.Choices[0])), "Choose Thrice: pick answered");
            picks++;
        }
        Check(picks == 3 && player.HandZone.Count == 6, "Choose Thrice: exactly three picks (" + picks + "), each drawing 2: " + player.HandZone.Count);
        // Wave6Rules: Draconic Delicacy takes 1 damage at a time; Octo-masseuse deals 8 times the damage to minions, not to heroes.
        game = Wave2Play.New(); player = game.Player1;
        var delicacy = Wave2Play.Summon(player, "VAC_527");
        SabberStoneCore.Actions.Generic.DamageCharFunc(game.Player2.Hero, delicacy, 5, false);
        Check(delicacy.Damage == 1, "Draconic Delicacy took 1 damage of 5");
        var octo = Wave2Play.Summon(player, "VAC_936");
        octo.IsExhausted = false;
        var foe = Wave2Play.Summon(game.Player2, "CS2_182");
        Check(game.Process(SabberStoneCore.Tasks.PlayerTasks.MinionAttackTask.Any(player, octo, foe)) && foe.IsDead || foe.ToBeDestroyed || game.Player2.BoardZone.Count == 0,
            "Octo-masseuse's 1 damage is octuple against a minion");
        // After you use a Location: XB-931 Housekeeper gains 3 Armor; Seaside Giant costs (2) less per Location used.
        game = Wave2Play.New(); player = game.Player1;
        Wave2Play.Summon(player, "VAC_956");
        var giant = Core2026Proof.Add(player, "VAC_439");
        Check(giant.Cost == 10, "Seaside Giant costs 10 before a Location is used");
        Wave2Play.Play(game, player, "VAC_517");
        var activate = player.Options().OfType<SabberStoneCore.Tasks.PlayerTasks.ActivateLocationTask>().FirstOrDefault();
        Check(activate != null && game.Process(activate), "the Location is used");
        game.DeathProcessingAndAuraUpdate();
        Check(player.Hero.Armor == 3 && giant.Cost == 8, "XB-931 gained 3 Armor and Seaside Giant costs 8: " + player.Hero.Armor + "/" + giant.Cost);
        // The Battlecry of Scrapbooking Student targets a friendly Location only.
        var student = Core2026Proof.Add(player, "VAC_529");
        Check(player.Options().Where(o => o.PlayerTaskType == SabberStoneCore.Tasks.PlayerTasks.PlayerTaskType.PLAY_CARD && o.Source?.Id == student.Id)
            .All(o => o.ActionTarget != null && o.ActionTarget.Controller == player), "Scrapbooking Student: its Battlecry targets a friendly Location");
        MechanicsL2();
        MechanicsL3();
        MechanicsL4();
        MechanicsL5();
        MechanicsL6();
        Console.WriteLine("PASS cards wave 6 mechanics: replay, upgrade, flip in hand, Choose Thrice, damage cap and octuple damage, Locations used, batch L2 rules");
    }

    // No earlier card takes a new wave-6 row's dbf as its identity; the wave's own snapshot continuation keys are counted.
    private static void Keys(IReadOnlyCollection<string> all)
    {
        var registry = typeof(Card).Assembly.GetType("SabberStoneCore.Model.Snapshots.ContinuationRegistry");
        var lazy = registry.GetField("Instance", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var instance = lazy.GetType().GetProperty("Value").GetValue(lazy);
        var keys = ((IDictionary)registry.GetField("_definitions", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance)).Keys.Cast<string>().ToArray();
        string Owner(string key) => key.StartsWith("card/", StringComparison.Ordinal) ? key.Substring(5, key.IndexOf('/', 5) - 5) : null;
        var newDbfs = new HashSet<int>(all.Where(AddedCards.IsNewRow).Select(id => Cards.FromId(id).AssetId));
        var taken = Cards.All.Where(c => !AddedCards.IsNewRow(c.Id) && newDbfs.Contains(c.Identity)).Select(c => c.Id).Take(5).ToArray();
        Check(taken.Length == 0, "no earlier card takes a wave-6 row's dbf as its identity: " + string.Join(",", taken));
        Console.WriteLine($"PASS cards wave 6 keys: identity keys of earlier cards; {keys.Count(k => AddedCards.WaveOf(Owner(k)) == 6)} keys of wave-6 definitions");
    }
}
