using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Decisions;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;

// Zentimo (TRL_085) and Spirit of the Dragonhawk (TRL_319) park their neighbour copies with EnqueuePendingTask; the copies rejoin
// the next drain's queue (TaskQueue.ResumePendingTasks). A DecisionSpellTask body (Tribute Dance, Runed Orb, Shadowflame Suffusion,
// Earthen Roar, Flame Shock) runs as a recipe outside the queue and may suspend on a choice, so a pending copy met a null
// CurrentQueue (pairs9-7 case 488, NullReferenceException), an Overload wrap that refuses a recipe (ArgumentException), or the
// player's own suspended recipe (InvalidOperationException). The copies of a decision spell are cast at once, as automatic casts
// (first offer for an ordered selector, random Discover: ResolutionScheduler.RunAutomaticEffect), before the player's cast.
// Retail does not document the order or the copies' own choices (hearthstone.wiki.gg/wiki/Zentimo); Overload is paid once per
// extra target (same page, notes). Plain spells and hero powers keep the pending path: copies after the original. A drain that
// owns no queue (a fresh event no task has opened: Spellbender's summon after Zentimo's trigger) leaves the copies pending (Z9).
internal static class ZentimoPendingCopiesProof
{
    private const string Zentimo = "TRL_085", Dragonhawk = "TRL_319";
    // Cards wave 4 adds two targeted Discover spells written as decision recipes: NX2_008 and TOY_822 (the sweep covers them).
    // Cards wave 8 adds three spells whose second target is a board choice in a decision recipe: ETC_316, TTN_920t7 and TTN_932
    // (the sweep covers them).
    private static readonly string[] DecisionSpells = { "BAR_541", "BE_302", "CATA_554", "CORE_BAR_541", "DINO_414", "ETC_316", "FIR_939", "NX2_008",
        "TOY_822", "TTN_920t7", "TTN_932" };

    [GroupProof("zentimo-pending-copies")]
    internal static void Run()
    {
        var failures = new List<string>();
        void Case(string name, Action body)
        {
            try { body(); }
            catch (Exception ex)
            {
                string at = (ex.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim();
                failures.Add($"{name}: {ex.GetType().Name}: {ex.Message} {at}");
            }
        }
        foreach (bool history in new[] { false, true })
        {
            string h = history ? " history" : "";
            Case("Z1 Tribute Dance enemy" + h, () => TributeDance(history, friendly: false, handProgress: false));
            Case("Z2 Tribute Dance friendly" + h, () => TributeDance(history, friendly: true, handProgress: false));
            foreach (string orb in new[] { "BAR_541", "CORE_BAR_541", "FIR_939" })
                Case($"Z3/Z4 {orb}" + h, () => DamageDiscover(history, orb, handProgress: false, listener: false));
            Case("Z5 Earthen Roar" + h, () => EarthenRoar(history));
            Case("Z6 Flame Shock" + h, () => FlameShock(history));
            Case("Z7 Tribute Dance hand progress" + h, () => TributeDance(history, friendly: false, handProgress: true));
            Case("Z7 Runed Orb hand progress" + h, () => DamageDiscover(history, "BAR_541", handProgress: true, listener: false));
            Case("Z8 Runed Orb with an on-damage listener" + h, () => DamageDiscover(history, "BAR_541", handProgress: false, listener: true));
            foreach (var (spell, board) in SpellbenderBoards)
                Case($"Z9 {spell} with Spellbender after Zentimo" + h, () => SpellbenderAfterZentimo(history, spell, board));
            Case("C1 Fireball and Polymorph" + h, () => PlainSpells(history));
            Case("C2 Dragonhawk Fireblast" + h, () => DragonhawkFireblast(history));
        }
        Case("D1 definition pin", DefinitionPin);
        Case("S1 sweep", Sweep);
        if (failures.Count != 0)
            throw new Exception("Zentimo pending copies: " + failures.Count + " failing case(s)\n  " + string.Join("\n  ", failures));
        Console.WriteLine("PASS Zentimo/Dragonhawk pending copies: decision-spell copies (6 cards, hand progress, History on/off), "
            + "Spellbender after Zentimo, plain-spell and hero-power controls, definition pin, sweep");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception("check failed: " + message);
    }

    private static Game NewGame(bool history)
    {
        var game = new Game(new GameConfig { RandomSeed = 3, StartPlayer = 1, Shuffle = false, SkipMulligan = true, History = history,
            Logging = false, Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.WARRIOR,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList() });
        game.StartGame();
        foreach (var pl in new[] { game.Player1, game.Player2 })
        {
            foreach (var c in pl.HandZone.ToArray()) pl.SetasideZone.Add(pl.HandZone.Remove(c));
            pl.BaseMana = 10;
        }
        return game;
    }

    private static Minion Summon(Game game, Controller c, string id)
    {
        var m = (Minion)Entity.FromCard(c, Cards.FromId(id));
        Generic.SummonBlock(game, m, -1, null);
        game.DeathProcessingAndAuraUpdate();
        return m;
    }

    private static string Board(Controller c) => string.Join(" ", c.BoardZone.Select(m => $"{m.Card.Id}:{m.AttackDamage}/{m.Health}"));

    // Board: [aura?, extra?, Wisp, Wisp, Wisp] against [Chillwind Yeti 4/5, River Crocolisk 2/3, Oasis Snapjaw 2/7].
    internal static (Game g, Controller p, Minion[] enemies, Minion[] wisps) Setup(bool history, string aura, string extra = null)
    {
        var g = NewGame(history); var p = g.Player1; var o = g.Player2;
        if (aura != null) Summon(g, p, aura);
        if (extra != null) Summon(g, p, extra);
        var wisps = new[] { Summon(g, p, "CS2_231"), Summon(g, p, "CS2_231"), Summon(g, p, "CS2_231") };
        var enemies = new[] { Summon(g, o, "CS2_182"), Summon(g, o, "CS2_120"), Summon(g, o, "CS2_119") };
        p.BaseMana = 10; p.UsedMana = 0;
        return (g, p, enemies, wisps);
    }

    internal static IPlayable Cast(Game g, Controller p, string spellId, IPlayable target, string handProgress = null)
    {
        var spell = Generic.DrawCard(p, Cards.FromId(spellId));
        if (handProgress != null) Generic.DrawCard(p, Cards.FromId(handProgress));
        p.BaseMana = 10; p.UsedMana = 0;
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == spell.Id && t.Target?.Id == target.Id);
        Check(task != null, spellId + " can target " + target.Card.Id);
        Check(g.Process(task), spellId + " play accepted");
        return spell;
    }

    internal static PendingDecision Pending(Game g) =>
        g.GetPendingDecisions().Where(d => d.Kind != DecisionKind.Options && d.Kind != DecisionKind.Mulligan).ToList() is var l && l.Count == 1 ? l[0] : null;

    private static void AnswerEntity(Game g, int entityId)
    {
        var d = Pending(g);
        Check(d != null, "one pending decision");
        var option = d.Options.FirstOrDefault(o => o.EntityId == entityId);
        Check(option != null, "decision offers " + entityId);
        Check(g.TryAnswer(new DecisionAnswer(d.Id, d.ControllerId, new[] { option.OptionId }), out var error), "answer accepted " + error);
    }

    internal static void AnswerFirst(Game g)
    {
        var d = Pending(g);
        Check(d != null, "one pending decision");
        Check(g.TryAnswer(new DecisionAnswer(d.Id, d.ControllerId, new[] { d.Options[0].OptionId }), out var error), "answer accepted " + error);
    }

    // A snapshot, an exact clone and a reload at the pending decision resume to the same state (PoolPilotProof.Resume with
    // History on; History off has no history list to compare).
    private static void Resume(Game game, Action<Game> action) => Resume(game, true, action);

    private static void Resume(Game game, bool exactClone, Action<Game> action)
    {
        if (game.History && exactClone) { PoolPilotProof.Resume(game, action); return; }
        byte[] before = game.SaveSnapshot();
        var loaded = Game.LoadSnapshotWithPools(before, game.OfflinePools);
        var others = exactClone ? new[] { game.CloneExact(), loaded } : new[] { loaded };
        foreach (var other in others) action(other);
        Check(before.SequenceEqual(game.SaveSnapshot()), "clone/load isolation");
        action(game);
        foreach (var other in others)
            Check(HsSim.Canonical.State(game) == HsSim.Canonical.State(other) && game.Random.CaptureState().Equals(other.Random.CaptureState()),
                "resumed state and RNG agree");
    }

    private static int Progress(Controller p, string id) => p.HandZone.Single(c => c.Card.Id == id)[GameTag.TAG_SCRIPT_DATA_NUM_1];

    // Z1/Z2/Z7: the copies transform each neighbour into the first offered minion (the lowest entity id other than itself: Zentimo);
    // the player's own second pick then transforms the original target.
    private static void TributeDance(bool history, bool friendly, bool handProgress)
    {
        var (g, p, e, w) = Setup(history, Zentimo);
        var zentimo = p.BoardZone[0];
        var target = friendly ? w[1] : e[1];
        Cast(g, p, "DINO_414", target, handProgress ? "JAIL_801" : null);
        var side = friendly ? p : p.Opponent;
        Check(Board(side) == (friendly ? "TRL_085:1/3 TRL_085:1/3 CS2_231:1/1 TRL_085:1/3" : "TRL_085:1/3 CS2_120:2/3 TRL_085:1/3"),
            "both neighbours transformed into the first offer before the player's pick: " + Board(side));
        var d = Pending(g);
        Check(d != null && d.Kind == DecisionKind.SuspendedEffect && g.SpellCompletion != null, "the original's second pick is pending");
        Check(!d.Options.Any(o => o.EntityId == target.Id) && d.Options.Any(o => o.EntityId == zentimo.Id), "the pick offers a different minion");
        int pick = friendly ? e[0].Id : w[0].Id;
        string picked = friendly ? "CS2_182" : "CS2_231";
        Resume(g, next => {
            AnswerEntity(next, pick);
            Check(next.IdEntityDic[target.Id].Card.Id == picked, "the original target is transformed into the player's pick");
            Check(next.SpellCompletion == null && next.TaskQueue.IsQuiescent && !next.Resolution.HasSuspendedEffect, "cast finished, queue quiescent");
        });
        if (handProgress)
        {
            var (g0, p0, e0, w0) = Setup(history, null);
            Cast(g0, p0, "DINO_414", friendly ? w0[1] : e0[1], "JAIL_801");
            AnswerFirst(g0);
            Check(Progress(p, "JAIL_801") == Progress(p0, "JAIL_801"),
                "the copies are not casts: hand progress advances once, as without Zentimo");
        }
    }

    // Z3/Z4/Z7/Z8: each copy deals 2 and makes its Discover automatically; the player's own Discover is pending after them.
    private static void DamageDiscover(bool history, string id, bool handProgress, bool listener)
    {
        var (g, p, e, w) = Setup(history, Zentimo, listener ? "EX1_604" : null);
        Cast(g, p, id, e[1], handProgress ? "JAIL_801" : null);
        Check(Board(p.Opponent) == "CS2_182:4/3 CS2_120:2/1 CS2_119:2/5", "the target and both neighbours took 2: " + Board(p.Opponent));
        int held = handProgress ? 1 : 0;
        var d = Pending(g);
        Check(d != null && d.Kind == DecisionKind.SuspendedEffect, "the player's Discover is pending");
        if (listener)
        {
            // The one combination that did not throw before the fix (the listener's trigger created the TakeDamage event's queue).
            // Snapshot reload only: CloneExact at a suspended decision drops OngoingEnchant stacks that no aura update has
            // applied yet (Frothing's +1s), with or without Zentimo, on the engine before this fix too; a separate defect.
            int frothing = p.BoardZone.Single(m => m.Card.Id == "EX1_604").Id;
            Resume(g, exactClone: false, next => {
                AnswerFirst(next);
                Check(((Minion)next.IdEntityDic[frothing]).AttackDamage == 2 + 3, "Frothing Berserker counts the three hits: "
                    + ((Minion)next.IdEntityDic[frothing]).AttackDamage);
                Check(next.SpellCompletion == null && next.TaskQueue.IsQuiescent, "cast finished, queue quiescent");
            });
            return;
        }
        Check(p.HandZone.Count == held + 2, "two automatic Discover picks before the player's: hand " + p.HandZone.Count);
        Resume(g, next => {
            AnswerFirst(next);
            Check(next.Player1.HandZone.Count == held + 3, "the player's Discover delivers a third card");
            Check(next.SpellCompletion == null && next.TaskQueue.IsQuiescent && !next.Resolution.HasSuspendedEffect, "cast finished, queue quiescent");
        });
        if (handProgress)
        {
            var (g0, p0, e0, _) = Setup(history, null);
            Cast(g0, p0, id, e0[1], "JAIL_801");
            AnswerFirst(g0);
            Check(Progress(p, "JAIL_801") == Progress(p0, "JAIL_801"), "the copies are not casts: hand progress advances once, as without Zentimo");
        }
    }

    // Z5: no Dragon in hand, so no choice: all three enemies end at 1 Health.
    private static void EarthenRoar(bool history)
    {
        var (g, p, e, _) = Setup(history, Zentimo);
        Cast(g, p, "CATA_554", e[1]);
        Check(Pending(g) == null && g.SpellCompletion == null && g.TaskQueue.IsQuiescent, "no decision, cast finished");
        Check(Board(p.Opponent) == "CS2_182:4/1 CS2_120:2/1 CS2_119:2/1", "all three enemies at 1 Health: " + Board(p.Opponent));
    }

    // Z6: each copy hits its neighbour and the first offered other enemy (the enemy hero); the player picks the hero too.
    // Overload is paid once for the original and once per extra target.
    private static void FlameShock(bool history)
    {
        var (g, p, e, _) = Setup(history, Zentimo);
        Cast(g, p, "BE_302", e[1]);
        Check(Board(p.Opponent) == "CS2_182:4/3 CS2_120:2/1 CS2_119:2/5", "the target and both neighbours took 2: " + Board(p.Opponent));
        var d = Pending(g);
        Check(d != null && d.Kind == DecisionKind.SuspendedEffect && !d.Options.Any(o => o.EntityId == e[1].Id), "the second enemy is pending");
        int hero = p.Opponent.Hero.Id;
        Check(p.Opponent.Hero.Damage == 4, "each copy's second hit went to the first offer, the enemy hero: " + p.Opponent.Hero.Damage);
        Resume(g, next => {
            AnswerEntity(next, hero);
            Check(next.Player2.Hero.Damage == 6 && next.Player1.OverloadOwed == 3, "hero 6 damage, Overload 3: "
                + next.Player2.Hero.Damage + " " + next.Player1.OverloadOwed);
            Check(next.SpellCompletion == null && next.TaskQueue.IsQuiescent, "cast finished, queue quiescent");
        });
    }

    // Z9: Spellbender (tt_010) triggers in the same TARGET event after Zentimo's trigger has parked a plain spell's copies. Its
    // summon drains (Summon.cs AfterSummonTrigger) in a fresh event with no queue; the copies wait for a drain that owns a queue
    // (the spell body's) instead of being enqueued onto none (NullReferenceException in TaskQueue.ResumePendingTasks). The board
    // is the one from the opposite order, where Spellbender was played before Zentimo arrived and nothing is pending yet.
    private static readonly (string spell, string board)[] SpellbenderBoards = {
        ("CS2_029", "CS2_120:2/3 CS2_119:2/1"),
        ("CS2_022", "CS2_tk1:1/1 CS2_120:2/3 CS2_tk1:1/1 CS2_tk1:1/1"),
        ("CS2_008", "CS2_182:4/4 CS2_120:2/3 CS2_119:2/6 tt_010a:1/2"),
    };

    private static void SpellbenderAfterZentimo(bool history, string spellId, string expected)
    {
        foreach (bool zentimoFirst in new[] { true, false })
        {
            var g = NewGame(history); var p = g.Player1; var o = g.Player2;
            void Mine() { Summon(g, p, Zentimo); Summon(g, p, "CS2_231"); }
            if (zentimoFirst) Mine();
            Check(g.Process(EndTurnTask.Any(p)), "P1 ends the turn");
            foreach (var c in o.HandZone.ToArray()) o.SetasideZone.Add(o.HandZone.Remove(c));
            var bender = Generic.DrawCard(o, Cards.FromId("tt_010"));
            o.BaseMana = 10; o.UsedMana = 0;
            var play = o.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == bender.Id);
            Check(play != null && g.Process(play) && o.SecretZone.Count == 1, "P2 plays Spellbender");
            Check(g.Process(EndTurnTask.Any(o)), "P2 ends the turn");
            foreach (var c in p.HandZone.ToArray()) p.SetasideZone.Add(p.HandZone.Remove(c));
            if (!zentimoFirst) Mine();
            var e = new[] { Summon(g, o, "CS2_182"), Summon(g, o, "CS2_120"), Summon(g, o, "CS2_119") };
            Cast(g, p, spellId, e[1]);
            string order = zentimoFirst ? "Zentimo first" : "Spellbender first";
            Check(o.SecretZone.Count == 0, order + ": Spellbender triggered");
            Check(Board(o) == expected, order + ": the spell went to Spellbender's minion and the copies to the neighbours: " + Board(o));
            Check(g.TaskQueue.IsQuiescent, order + ": queue quiescent");
        }
    }

    // C1: a plain spell keeps the pending path (copies after the original) and is unchanged by the fix.
    private static void PlainSpells(bool history)
    {
        var (g, p, e, _) = Setup(history, Zentimo);
        Cast(g, p, "CS2_029", e[1]);
        Check(Board(p.Opponent) == "CS2_119:2/1" && g.TaskQueue.IsQuiescent, "Fireball hits the target and both neighbours: " + Board(p.Opponent));
        (g, p, e, _) = Setup(history, Zentimo);
        Cast(g, p, "CS2_022", e[1]);
        Check(Board(p.Opponent) == "CS2_tk1:1/1 CS2_tk1:1/1 CS2_tk1:1/1" && g.TaskQueue.IsQuiescent, "Polymorph transforms all three: " + Board(p.Opponent));
    }

    // C2: Spirit of the Dragonhawk (a hero power body is never a recipe) is unchanged by the fix.
    private static void DragonhawkFireblast(bool history)
    {
        foreach (bool friendly in new[] { false, true })
        {
            var (g, p, e, w) = Setup(history, Dragonhawk);
            new ReplaceHeroPower(Cards.FromId("CS2_034")).Process(g, p, p.Hero, null);
            p.BaseMana = 10; p.UsedMana = 0;
            var target = friendly ? w[1] : e[1];
            var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER && t.Target?.Id == target.Id);
            Check(task != null && g.Process(task), "Fireblast accepted");
            Check(friendly ? Board(p) == "TRL_319:0/3" : Board(p.Opponent) == "CS2_182:4/4 CS2_120:2/2 CS2_119:2/6",
                "Fireblast hits the target and both neighbours: " + Board(p) + " | " + Board(p.Opponent));
            Check(g.TaskQueue.IsQuiescent, "queue quiescent");
        }
    }

    // D1: the cards that reach the new branch. A new targeted DecisionSpellTask card needs a case above; a hero power with a
    // DecisionSpellTask body would let Spirit of the Dragonhawk reach it.
    private static void DefinitionPin()
    {
        var targeted = Cards.All.Where(c => c.Implemented && c.TargetingType != TargetingType.None && c.Power?.PowerTask is DecisionSpellTask)
            .Select(c => c.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        Check(targeted.SequenceEqual(DecisionSpells), "targeted decision spells: " + string.Join(",", targeted));
        var powers = Cards.All.Where(c => c.Type == CardType.HERO_POWER && c.Power?.PowerTask is DecisionSpellTask).Select(c => c.Id).ToArray();
        Check(powers.Length == 0, "no hero power has a decision-spell body: " + string.Join(",", powers));
        // EnqueuePendingTask's Choose Both branch still parks both option bodies pending, so an option body that is a recipe
        // would bring back the null-queue crash there (a single chosen option reaches the new branch). Pin that no Choose One
        // option is a recipe (options as Entity.FromCard builds them: ChooseOneOptions.Resolve, Wardruid Loti's four).
        var optionCards = Cards.All.Where(c => c.Implemented && c.ChooseOne)
            .SelectMany(c => (c.Id == "TRL_343" ? new[] { "TRL_343at1", "TRL_343ct1", "TRL_343dt1", "TRL_343bt1" }.Select(Cards.FromId)
                : SabberStoneCore.Loader.ChooseOneOptions.Resolve(c)).Select(o => (parent: c.Id, option: o)))
            .ToArray();
        Check(optionCards.Length > 100 && optionCards.All(x => x.option != null), "Choose One options resolve: " + optionCards.Length);
        var options = optionCards.Where(x => x.option.Power?.PowerTask is DecisionSpellTask).Select(x => x.parent + ">" + x.option.Id).ToArray();
        Check(options.Length == 0, "no Choose One option has a decision-spell body: " + string.Join(",", options));
    }

    // S1: every implemented targeted spell with Zentimo on the middle enemy and the middle friendly minion, and every implemented
    // targeted hero power with Spirit of the Dragonhawk; every decision answered with its first option, a snapshot at each.
    private static void Sweep()
    {
        var bad = new List<string>();
        foreach (bool zen in new[] { true, false })
        foreach (var card in Cards.All.Where(c => c.Implemented && c.Type == (zen ? CardType.SPELL : CardType.HERO_POWER)
                     && c.TargetingType != TargetingType.None).OrderBy(c => c.Id, StringComparer.Ordinal))
        foreach (bool friendly in new[] { false, true })
        {
            var (g, p, e, w) = Setup(false, zen ? Zentimo : Dragonhawk);
            var middle = friendly ? w[1] : e[1];
            PlayerTask task;
            if (zen)
            {
                var spell = Generic.DrawCard(p, card);
                p.BaseMana = 10; p.UsedMana = 0;
                task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == spell.Id && t.Target?.Id == middle.Id);
            }
            else
            {
                new ReplaceHeroPower(card).Process(g, p, p.Hero, null);
                p.BaseMana = 10; p.UsedMana = 0;
                task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER && t.Target?.Id == middle.Id);
            }
            if (task == null) continue;
            string where = $"{card.Id} {(friendly ? "friendly" : "enemy")}";
            try
            {
                g.Process(task);
                for (int i = 0; i < 8; i++)
                {
                    var pending = g.GetPendingDecisions().Where(d => d.Kind != DecisionKind.Options && d.Kind != DecisionKind.Mulligan).ToList();
                    if (pending.Count == 0) break;
                    g.SaveSnapshot();
                    var d = pending[0];
                    if (!g.TryAnswer(new DecisionAnswer(d.Id, d.ControllerId, new[] { d.Options[0].OptionId }), out var error))
                    { bad.Add(where + ": answer refused " + error); break; }
                }
                if (!g.TaskQueue.IsQuiescent) bad.Add(where + ": queue not quiescent");
            }
            catch (Exception ex) { bad.Add($"{where}: {ex.GetType().Name} {(ex.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim()}"); }
        }
        Check(bad.Count == 0, bad.Count + " sweep failure(s):\n    " + string.Join("\n    ", bad));
    }
}
