using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

// The retail Monster Hunt's engine cards (plan docs/superpowers/plans/2026-12-05-monster-hunt-retail.md, Task 3):
// B1 GILA_506t Bandage plays its client text; E1 Enhance-a-matic (GILA_903) cast by the boss (Infinite Toki's restored deck)
// adds one spell of each class the engine lists to the boss's hand; D1-D9 each of the nine boss drops, played by the run player
// in a run fight, resolves its client text for that side without a fault. Group "temporal-loop" (Task 4): TL1-TL7 GILA_900p
// Temporal Loop restores the turn's start (Model/TurnLoop/Game.TurnLoop.cs), TL8 Toki's hero card GILA_900h2 and owner
// O8 (usable from her next turn), TL9 the restore's history (one GAME_RESET block; the client side is live item 6, no transport proof here), TL10
// the run player's first turn (its baseline taken by the top-level MainBegin, as NativeMatch starts a match).
// Group "final-challenge" (Task 8): FC1-FC5 the Final Challenge's engine half (Shaw's opening passives, the three hero cards,
// Darius's card's Cannon (owner O5), Toki's Temporal Loop, Hagatha's Bewitch, the combined mode's Hagatha plan unchanged:
// Darius's card adds no Cannon there).
internal static class MonsterHuntRetailProof
{
    private const string Yeti = "CS2_182", Wisp = "CS2_231", Leper = "EX1_029";
    private static readonly List<string> Failures = new();

    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, message);

    [GroupProof("monster-hunt-retail")]
    internal static void Run()
    {
        Failures.Clear();
        if (!ForkRunScriptSkips.Skip("monster-hunt-retail B1")) Case("B1 Bandage restores every friendly minion to full Health and readies those that attacked; a sleeping minion stays asleep (owner 2026-12-05)", Bandage);
        if (!ForkRunScriptSkips.Skip("monster-hunt-retail E1")) Case("E1 Enhance-a-matic cast by the boss adds one spell of each class the engine lists, in order, to the boss's hand", EnhanceAMatic);
        Case("D1 Chuck: the run player's hand minions are discarded and their Attack hits the boss", Chuck);
        if (!ForkRunScriptSkips.Skip("monster-hunt-retail D2")) Case("D2 Sack of Gnomes fills the run player's board with Gnomes of the project's six", SackOfGnomes);
        Case("D3 Amalgamate destroys both boards and summons the combined Amalgamation for the run player", Amalgamate);
        Case("D4 Enchanting Tune takes the boss's minions for the run player at 1/1", EnchantingTune);
        Case("D5 Scythe: an attack costs no Durability and a kill gives +1 Attack", Scythe);
        Case("D6 Vampiric Fangs destroys a boss minion and restores its Health to the run player's hero", VampiricFangs);
        Case("D7 Murloc Infestation: a run player's minion that dies summons a Murloc for the run player", MurlocInfestation);
        Case("D8 Grave Mistake triggers the run player's Deathrattles twice", GraveMistake);
        Case("D9 Shallow Graves summons minions that died this game for the run player", ShallowGraves);
        if (Failures.Count != 0)
            throw new Exception($"Monster Hunt retail cards: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Monster Hunt retail cards: Bandage, Enhance-a-matic for the boss and the nine boss drops for the run player");
    }

    [GroupProof("temporal-loop")]
    internal static void RunTemporalLoop()
    {
        if (ForkRunScriptSkips.Skip("temporal-loop")) return;
        Failures.Clear();
        Case("TL1 the loop restores both boards, hands, deck order, Mana, Health, Armor, Secrets and attack counts of the turn's start", LoopRestores);
        Case("TL2 the turn's drawn card is the same card, and the deck is in the same order", LoopSameDraw);
        Case("TL3 a random effect replayed after the loop can differ (seeds 1-20); the same seed replays the same", LoopRerolls);
        Case("TL4 a second press that turn is not playable, and pressing is not offered to a simulation clone", LoopOncePerTurn);
        Case("TL5 the next turn takes a new baseline and the power is usable again", LoopNextTurn);
        Case("TL6 an end-of-turn effect does not fire on the restore", LoopNoEndOfTurn);
        Case("TL7 an exact clone taken mid-turn restores identically", LoopClone);
        Case("TL8 Toki's hero card: passive Discover, then 3 damage to all minions, +5 Armor, Temporal Loop, 12 cards in; the loop waits for her next turn", TokiHeroCard);
        Case("TL9 the restore writes one GAME_RESET block (the power its source) with a reset entity for every entity; no id is reused", LoopHistory);
        Case("TL10 the run player's first turn takes its baseline at the top-level MainBegin, and the loop restores that turn's start", LoopFirstTurn);
        if (Failures.Count != 0)
            throw new Exception($"Temporal Loop: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Temporal Loop: the turn restart, its once-per-turn use, its reseed, its history and Toki's hero card");
    }

    [GroupProof("final-challenge")]
    internal static void RunFinalChallenge()
    {
        if (ForkRunScriptSkips.Skip("final-challenge")) return;
        Failures.Clear();
        Case("FC1 Shaw's first turn, after its draw, offers Crystal Gem, Lunar Signet and First Aid Kit once and attaches the pick for the match (owner O6)", OpeningPassives);
        Case("FC2 each hero card: its passive first, then 3/5/8 damage to all minions, +5 Armor, its power, its 12 cards; Darius's summons 1 Cannon after the damage (owner O5)", HeroCards);
        Case("FC3 Toki's card gives Temporal Loop at once; it waits for her next turn (owner O8) and then restores that turn's start", TokiInFinal);
        Case("FC4 Hagatha's Bewitch adds a Shaman spell to her hand after she plays a minion", Bewitch);
        Case("FC5 a combined-mode Hagatha plan (no opening passives, two hero cards) offers no choice at the first turn and gives both cards; Darius's card adds no Cannon", CombinedHagatha);
        if (Failures.Count != 0)
            throw new Exception($"Final Challenge: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Final Challenge: Shaw's opening passives, the three hero cards, Temporal Loop, Bewitch and the combined Hagatha plan");
    }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.Message}" + (e is ArgumentException || e is NullReferenceException || e is InvalidOperationException ? " at " + e.StackTrace?.Trim().Split('\n').Take(3).Aggregate((a, b) => a + " / " + b.Trim()) : "")); }
    }

    // ------------------------------------------------------------------ fixture

    // A run fight through the run setup with the retail plan's generation lists: the run player (player 1, Mage) and Infinite
    // Toki (player 2), both decks Yetis; `bossActs` passes the first turn so the boss acts. The actor has 10 Mana and an empty hand.
    internal static Game Fight(bool bossActs = false, int seed = 7, string power = "CS2_034", Action<RunMatchPlan> tweak = null, bool clearHand = true)
    {
        var yetis = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = power, PlayerDeck = yetis,
            BossHero = Cards.FromId("GILA_BOSS_48h"), BossHeroPowerId = "GILA_BOSS_48p", BossHealth = 60, BossDeck = yetis.ToList(),
            EncounterId = "gila_48_infinite_toki", EncounterDeck = true,
            ExcludedGenerated = DungeonRunAdmission.GeneratedRejects(true),
            ExcludedGeneratedBoss = DungeonRunAdmission.GeneratedRejectsBoss(true),
            PlayerGeneratedSecrets = true,
        };
        tweak?.Invoke(plan);
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        if (bossActs) End(g);
        Check(g.CurrentPlayer == (bossActs ? g.Player2 : g.Player1), "fixture: the expected side acts");
        if (clearHand)
            foreach (var p in g.CurrentPlayer.HandZone.ToArray()) g.CurrentPlayer.SetasideZone.Add(g.CurrentPlayer.HandZone.Remove(p));
        return g;
    }

    private static IPlayable InHand(Controller c, string id)
    {
        var e = Entity.FromCard(c, Cards.FromId(id));
        Generic.AddHandPhase.Invoke(c, e);
        c.Game.DeathProcessingAndAuraUpdate();
        return e;
    }

    // ------------------------------------------------------------------ cases

    private static void Bandage()
    {
        var card = Cards.FromId(DungeonRunContent.Bandage);
        Check(card != null && card.Implemented && card.Cost == 2 && card.Type == CardType.SPELL, "Bandage is a scripted 2-Cost spell");
        var g = Fight();
        var p1 = g.Player1;
        var attacked = Summon(p1, Yeti);
        var asleep = Summon(p1, Yeti);
        attacked.Damage = 3;
        asleep.Damage = 2;
        var target = Summon(g.Player2, Wisp);
        Attack(g, attacked, target);
        Check(attacked.IsExhausted && attacked.NumAttacksThisTurn == 1 && asleep.IsExhausted, "setup: one Yeti attacked, the other is asleep");
        int before = attacked.Health;
        Play(g, p1, DungeonRunContent.Bandage);
        Check(attacked.Health == 5 && asleep.Health == 5 && before < 5, "both Yetis are at full Health");
        Check(!attacked.IsExhausted && attacked.NumAttacksThisTurn == 0 && attacked.CanAttack, "the Yeti that attacked may attack again");
        Check(asleep.IsExhausted, "the sleeping Yeti stays asleep");
    }

    private static void EnhanceAMatic()
    {
        var g = Fight(bossActs: true);
        var boss = g.Player2;
        Play(g, boss, "GILA_903");
        var hand = boss.HandZone.ToList();
        var classes = DungeonRunContent.EnhanceAMaticClasses;
        Check(hand.Count == 10 && hand.All(p => p.Card.Type == CardType.SPELL), "ten spells in the boss's hand (" + hand.Count + ")");
        Check(hand.Select(p => p.Card.Class).SequenceEqual(classes.Take(10)), "one spell of each class in the engine's order: "
            + string.Join(",", hand.Select(p => p.Card.Class)));
        Check(g.Player1.HandZone.Count == 0 || g.Player1.HandZone.All(p => p.Card.Id != "GILA_903"), "nothing reaches the run player");
    }

    private static void Chuck()
    {
        var g = Fight();
        var p1 = g.Player1;
        InHand(p1, Yeti);
        InHand(p1, Wisp);
        int health = g.Player2.Hero.Health;
        Play(g, p1, "GILA_BOSS_23t");
        Check(p1.HandZone.Count == 0, "the minions left the hand");
        Check(g.Player2.Hero.Health == health - 5, "the boss took 4 + 1 (" + (health - g.Player2.Hero.Health) + ")");
    }

    private static void SackOfGnomes()
    {
        var g = Fight();
        var p1 = g.Player1;
        Play(g, p1, "GILA_BOSS_26t2");
        Check(p1.BoardZone.IsFull && p1.BoardZone.All(m => DungeonRunEncounters.Gnomes.Contains(m.Card.Id)), "seven Gnomes on the run player's board");
        Check(g.Player2.BoardZone.Count == 0, "none for the boss");
    }

    private static void Amalgamate()
    {
        var g = Fight();
        var p1 = g.Player1;
        Summon(p1, Yeti);
        Summon(g.Player2, Yeti);
        Play(g, p1, "GILA_BOSS_27t");
        Check(g.Player2.BoardZone.Count == 0 && p1.BoardZone.Count == 1, "one minion left, the run player's");
        var m = p1.BoardZone[0];
        Check(m.AttackDamage == 8 && m.Health == 10, "the Amalgamation is 8/10 (" + m.AttackDamage + "/" + m.Health + ")");
    }

    private static void EnchantingTune()
    {
        var g = Fight();
        var p1 = g.Player1;
        Summon(g.Player2, Yeti);
        Summon(g.Player2, Yeti);
        Play(g, p1, "GILA_BOSS_29t");
        Check(g.Player2.BoardZone.Count == 0 && p1.BoardZone.Count == 2 && p1.BoardZone.All(m => m.AttackDamage == 1 && m.Health == 1),
            "both Yetis are the run player's, at 1/1");
    }

    private static void Scythe()
    {
        var g = Fight();
        var p1 = g.Player1;
        Play(g, p1, "GILA_BOSS_33t");
        var weapon = p1.Hero.Weapon;
        Check(weapon != null && weapon.Card.Id == "GILA_BOSS_33t", "the Scythe is equipped");
        int durability = weapon.Durability, attack = weapon.AttackDamage;
        var wisp = Summon(g.Player2, Wisp);
        var task = p1.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == wisp.Id);
        Check(task != null && g.Process(task), "the hero attacks the Wisp");
        Check(wisp.IsDead || wisp.Zone != g.Player2.BoardZone, "the Wisp died");
        Check(p1.Hero.Weapon == weapon && weapon.Durability == durability && weapon.AttackDamage == attack + 1,
            "no Durability lost, +1 Attack (" + weapon.Durability + ", " + weapon.AttackDamage + ")");
    }

    private static void VampiricFangs()
    {
        var g = Fight();
        var p1 = g.Player1;
        p1.Hero.Damage = 10;
        var victim = Summon(g.Player2, Yeti);
        Play(g, p1, "GILA_BOSS_35t", victim);
        Check(g.Player2.BoardZone.Count == 0, "the Yeti is destroyed");
        Check(p1.Hero.Damage == 5, "the run player's hero regained 5 (" + p1.Hero.Damage + " damage left)");
    }

    private static void MurlocInfestation()
    {
        var g = Fight();
        var p1 = g.Player1;
        var yeti = Summon(p1, Yeti);
        Play(g, p1, "GILA_BOSS_37t");
        Kill(g, yeti);
        Check(p1.BoardZone.Count == 1 && p1.BoardZone[0].Card.IsRace(Race.MURLOC), "a Murloc took the Yeti's place on the run player's board");
        Check(g.Player2.BoardZone.Count == 0, "none for the boss");
    }

    private static void GraveMistake()
    {
        var g = Fight();
        var p1 = g.Player1;
        Summon(p1, Leper);
        int health = g.Player2.Hero.Health;
        Play(g, p1, "GILA_BOSS_43t");
        Check(g.Player2.Hero.Health == health - 4, "Leper Gnome's Deathrattle hit the boss twice (" + (health - g.Player2.Hero.Health) + ")");
    }

    private static void ShallowGraves()
    {
        var g = Fight();
        var p1 = g.Player1;
        Kill(g, Summon(p1, Wisp));
        Kill(g, Summon(g.Player2, Yeti));
        Play(g, p1, "GILA_BOSS_57t");
        var ids = p1.BoardZone.Select(m => m.Card.Id).OrderBy(x => x).ToList();
        Check(ids.SequenceEqual(new[] { Yeti, Wisp }.OrderBy(x => x)), "the Wisp and the Yeti return for the run player: " + string.Join(",", ids));
        Check(g.Player2.BoardZone.Count == 0, "none for the boss");
    }
    // ------------------------------------------------------------------ Temporal Loop (Task 4)

    private const string Missiles = "EX1_277", MirrorEntity = "EX1_294", Imp = "EX1_597";

    // The run player holds Temporal Loop. Turn 1 sets the board (a Yeti against two boss Yetis), Arcane Missiles and Mirror
    // Entity in hand and 9 Mana Crystals; both sides end their turns through Process, so the run player's turn 3 starts with its
    // draw and the game takes the turn's baseline after the boss's end-turn action.
    private static Game LoopTurn(int seed = 7, params string[] hand)
    {
        var g = Fight(seed: seed, power: TurnLoopRules.PowerId);
        var p1 = g.Player1;
        Summon(p1, Yeti);
        Summon(g.Player2, Yeti);
        Summon(g.Player2, Yeti);
        foreach (string id in hand.Length == 0 ? new[] { Missiles, MirrorEntity } : hand) InHand(p1, id);
        p1.BaseMana = 9;
        End(g);
        End(g);
        Check(g.CurrentPlayer == p1 && g.Turn == 3, "fixture: the run player's second turn");
        Check(g.TurnLoopBaseline != null && g.TurnLoopBaselineTurn == g.Turn, "fixture: the turn's baseline is taken");
        Check(TurnLoopRules.Usable(p1) && Press(g, dryRun: true), "fixture: Temporal Loop is playable");
        return g;
    }

    private static bool Press(Game g, bool dryRun = false)
    {
        var p = g.CurrentPlayer;
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER);
        if (task == null) return false;
        return dryRun || g.Process(task);
    }

    private static string Describe(Game g)
    {
        string Side(Controller c) =>
            $"hero {c.Hero.Card.Id} {c.Hero.Health}/{c.Hero.BaseHealth} armor {c.Hero.Armor} attacks {c.Hero.NumAttacksThisTurn}; "
            + $"mana {c.BaseMana}/{c.UsedMana}/{c.TemporaryMana}/{c.OverloadLocked}; "
            + "board " + string.Join(",", c.BoardZone.Select(m => $"{m.Id}:{m.Card.Id}:{m.AttackDamage}/{m.Health}:{m.NumAttacksThisTurn}:{(m.IsExhausted ? 1 : 0)}")) + "; "
            + "hand " + string.Join(",", c.HandZone.Select(p => p.Id + ":" + p.Card.Id + ":" + p.Cost)) + "; "
            + "deck " + string.Join(",", c.DeckZone.Select(p => p.Id + ":" + p.Card.Id)) + "; "
            + "secrets " + string.Join(",", c.SecretZone.Select(p => p.Id + ":" + p.Card.Id)) + "; "
            + "graveyard " + string.Join(",", c.GraveyardZone.Select(p => p.Id)) + "; "
            + $"played {c.NumCardsPlayedThisTurn} drawn {c.NumCardsDrawnThisTurn}";
        return $"turn {g.Turn} step {g.Step} current {g.CurrentPlayer.PlayerId}\n  " + Side(g.Player1) + "\n  " + Side(g.Player2);
    }

    private static void LoopRestores()
    {
        var g = LoopTurn();
        var p1 = g.Player1;
        string start = Describe(g);
        var yeti = p1.BoardZone[0];
        Attack(g, yeti, g.Player2.BoardZone[0]);
        PlayEntity(g, p1, p1.HandZone.First(p => p.Card.Id == MirrorEntity));
        Play(g, p1, Missiles);
        p1.Hero.Armor = 4;
        Check(Describe(g) != start && p1.SecretZone.Count == 1, "setup: the turn changed the game (an attack, a Secret, a spell)");
        int mana = p1.RemainingMana;
        Check(Press(g), "Temporal Loop is pressed");
        string after = Describe(g);
        Check(after == start, "the turn's start is restored:\n  was " + start + "\n  now " + after);
        Check(p1 != g.Player1 || g.Player1.Hero.HeroPower.IsExhausted, "the restored power is spent");
        Check(g.Player1.Hero.HeroPower.Card.Id == TurnLoopRules.PowerId && mana >= 0, "the power is still Temporal Loop");
    }

    private static void LoopSameDraw()
    {
        var g = LoopTurn();
        var p1 = g.Player1;
        var drawn = p1.HandZone.Last();
        string deck = string.Join(",", p1.DeckZone.Select(p => p.Id));
        Check(drawn.Card.Id == Yeti && p1.NumCardsDrawnThisTurn == 1, "setup: the turn drew a Yeti");
        Play(g, p1, Missiles);
        PlayEntity(g, p1, drawn);
        Check(Press(g), "Temporal Loop is pressed");
        var q = g.Player1;
        Check(q.HandZone.Last().Id == drawn.Id && q.HandZone.Last().Card.Id == drawn.Card.Id, "the drawn card is back in hand, the same entity");
        Check(string.Join(",", q.DeckZone.Select(p => p.Id)) == deck, "the deck is in the same order (no redraw, no shuffle)");
        Check(q.NumCardsDrawnThisTurn == 1, "one card drawn this turn");
    }

    // Arcane Missiles against two boss Yetis and the boss hero: the damage each of the three takes.
    private static string Missile(Game g)
    {
        var p1 = g.Player1;
        var m = p1.HandZone.First(p => p.Card.Id == Missiles);
        var before = new[] { g.Player2.Hero.Health }.Concat(g.Player2.BoardZone.Select(x => x.Health)).ToArray();
        PlayEntity(g, p1, m);
        var now = new[] { g.Player2.Hero.Health }.Concat(g.Player2.BoardZone.Select(x => x.Health)).ToArray();
        return string.Join(",", before.Zip(now, (a, b) => a - b));
    }

    private static void LoopRerolls()
    {
        int differs = 0;
        var runs = new List<string>();
        for (int seed = 1; seed <= 20; seed++)
        {
            string Once()
            {
                var g = LoopTurn(seed);
                string first = Missile(g);
                Check(Press(g), "Temporal Loop is pressed (seed " + seed + ")");
                Check(g.Player1.HandZone.Any(p => p.Card.Id == Missiles), "the Missiles are back in hand");
                return first + " | " + Missile(g);
            }
            string a = Once(), b = Once();
            Check(a == b, "seed " + seed + " replays the same: " + a + " vs " + b);
            var parts = a.Split(" | ");
            if (parts[0] != parts[1]) differs++;
            runs.Add(a);
        }
        Check(differs > 0, "a re-rolled Arcane Missiles differs for at least one seed of 20: " + string.Join("; ", runs));
    }

    private static void LoopOncePerTurn()
    {
        var g = LoopTurn();
        Check(Press(g), "Temporal Loop is pressed");
        Check(!Press(g, dryRun: true) && !TurnLoopRules.Usable(g.Player1), "a second press that turn is not playable");
        Play(g, g.Player1, Missiles);
        Check(!Press(g, dryRun: true), "nor after another play");
        var g2 = LoopTurn();
        var sim = g2.CloneForSimulation(99);
        Check(sim.TurnLoopBaseline == null && !sim.Player1.Options().Any(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER),
            "a simulation clone (the AI's fair view) has no baseline and offers no press");
    }

    // Every Toki run opens with her turn 1: NativeMatch calls MainBegin at the top level once both mulligans are done.
    private static void LoopFirstTurn()
    {
        var g = Fight(power: TurnLoopRules.PowerId, clearHand: false);
        var p1 = g.Player1;
        Check(g.Turn == 1 && g.CurrentPlayer == p1 && g.TurnLoopBaseline != null && g.TurnLoopBaselineTurn == 1 && TurnLoopRules.Usable(p1)
            && Press(g, dryRun: true), "the first turn has its baseline and Temporal Loop is playable");
        string start = Describe(g);
        Summon(p1, Yeti);
        p1.Hero.Armor = 3;
        Check(Describe(g) != start, "setup: the turn changed the game");
        Check(Press(g), "Temporal Loop is pressed");
        Check(Describe(g) == start, "the first turn's start is restored:\n  was " + start + "\n  now " + Describe(g));
        Check(g.Player1.Hero.HeroPower.IsExhausted && !TurnLoopRules.Usable(g.Player1), "the restored power is spent");
    }

    private static void LoopNextTurn()
    {
        var g = LoopTurn();
        Check(Press(g), "Temporal Loop is pressed");
        int turn = g.Turn;
        End(g);
        Check(g.TurnLoopBaselineTurn == turn, "the boss's turn takes no baseline (the boss does not hold the power)");
        End(g);
        Check(g.Turn == turn + 2 && g.TurnLoopBaselineTurn == g.Turn && TurnLoopRules.Usable(g.Player1) && Press(g, dryRun: true),
            "the run player's next turn takes a new baseline and the power is usable");
        string start = Describe(g);
        Play(g, g.Player1, Missiles);
        Check(Press(g) && Describe(g) == start, "and it restores that turn's start");
    }

    private static void LoopNoEndOfTurn()
    {
        var g = Fight(power: TurnLoopRules.PowerId);
        Summon(g.Player1, Imp);
        InHand(g.Player1, Missiles);
        End(g);
        End(g);
        var imp = g.Player1.BoardZone.First(m => m.Card.Id == Imp);
        int damage = imp.Damage, board = g.Player1.BoardZone.Count;
        Play(g, g.Player1, Missiles);
        Check(Press(g), "Temporal Loop is pressed");
        var restored = g.Player1.BoardZone.First(m => m.Card.Id == Imp);
        Check(restored.Damage == damage && g.Player1.BoardZone.Count == board && g.CurrentPlayer == g.Player1 && g.Step == Step.MAIN_ACTION,
            "Imp Master did not trigger: no damage, no Imp, the run player still acts");
    }

    private static void LoopClone()
    {
        var g = LoopTurn();
        Play(g, g.Player1, Missiles);
        var clone = g.CloneExact(history: true);
        Check(clone.TurnLoopBaseline == g.TurnLoopBaseline && clone.TurnLoopBaselineTurn == g.TurnLoopBaselineTurn, "the clone shares the baseline");
        Check(Press(g) && Press(clone), "both press Temporal Loop");
        Check(Describe(g) == Describe(clone), "the clone restores identically:\n  " + Describe(g) + "\n  " + Describe(clone));
        Check(Missile(g) == Missile(clone), "and re-rolls identically");
    }

    private static void LoopHistory()
    {
        var g = LoopTurn();
        Play(g, g.Player1, Missiles);
        int maxId = g.IdEntityDic.Select(p => p.Key).Max();
        int from = g.PowerHistory.Full.Count;
        int power = g.Player1.Hero.HeroPower.Id;
        Check(Press(g), "Temporal Loop is pressed");
        var added = g.PowerHistory.Full.Skip(from).ToList();
        var resets = added.Select((e, i) => (e, i)).Where(x => x.e is SabberStoneCore.Kettle.PowerHistoryBlockStart b && b.BlockType == BlockType.GAME_RESET).ToList();
        Check(resets.Count == 1, "one GAME_RESET block (" + resets.Count + ")");
        int at = resets[0].i;
        var start = (SabberStoneCore.Kettle.PowerHistoryBlockStart)added[at];
        Check(start.Source == power, "its source is the power");
        Check(added[at + 1] is SabberStoneCore.Kettle.PowerHistoryResetGame reset && reset.SourceIsRewind, "a reset payload NativeMatch accepts (as Rewind's)");
        int end = added.FindIndex(at + 2, e => e is SabberStoneCore.Kettle.PowerHistoryBlockEnd);
        var fulls = added.Skip(at + 2).Take(end - at - 2).ToList();
        Check(end > at && fulls.All(e => e is SabberStoneCore.Kettle.PowerHistoryFullEntity), "one complete snapshot block");
        var ids = fulls.Cast<SabberStoneCore.Kettle.PowerHistoryFullEntity>().Select(f => f.Entity.Id).ToList();
        Check(ids.SequenceEqual(g.IdEntityDic.Select(p => p.Key).OrderBy(x => x)), "a reset entity for every entity, in id order");
        Play(g, g.Player1, Wisp);
        Check(g.IdEntityDic.Select(p => p.Key).Max() > maxId, "a new entity after the restore takes an id never used before (" + g.IdEntityDic.Select(p => p.Key).Max() + " > " + maxId + ")");
    }

    private static void TokiHeroCard()
    {
        var hunterDeck = Enumerable.Repeat(Cards.FromId(Wisp), 12).ToList();
        var g = Fight(power: "CS2_034", clearHand: false, tweak: plan => plan.PlayerHeroCards = new List<RunFightHero>
        {
            new RunFightHero { Hero = Cards.FromId("GILA_900h2"), Deck = hunterDeck, Passives = new[] { "GILA_603", "GILA_607", "GILA_805" } },
        });
        var p = g.Player1;
        var toki = p.HandZone.FirstOrDefault(c => c.Card.Id == "GILA_900h2");
        Check(Cards.FromId("GILA_900h2").Implemented && toki != null, "Toki's card is scripted and in the run player's hand");
        Check(!TurnLoopRules.Usable(p) && g.TurnLoopBaseline == null, "no baseline while the power is the Mage's (O8: BaselineForHeroCards = " + TurnLoopRules.BaselineForHeroCards + ")");
        var mine = Summon(p, Yeti);
        var theirs = Summon(g.Player2, Yeti);
        int deck = p.DeckZone.Count;
        p.BaseMana = 10; p.UsedMana = 0;
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == toki.Id);
        Check(task != null && g.Process(task), "Toki's card is played");
        var choice = p.Choice;
        Check(choice != null && choice.Choices.Select(id => g.IdEntityDic[id].Card.Id).OrderBy(x => x).SequenceEqual(new[] { "GILA_603", "GILA_607", "GILA_805" })
            && mine.Health == 5 && theirs.Health == 5, "its Battlecry first offers the three passives, before any damage");
        var decision = g.GetPendingDecisions().Single(d => d.ControllerId == p.Id);
        int pick = choice.Choices.First(id => g.IdEntityDic[id].Card.Id == "GILA_607");
        Check(g.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(decision.Id, decision.ControllerId, new[] { pick }), out _), "the pick is accepted");
        Check(mine.Health == 2 && theirs.Health == 2, "then 3 damage to all minions (" + mine.Health + ", " + theirs.Health + ")");
        Check(p.Hero.Card.Id == "GILA_900h2" && p.Hero.Armor == 5 && p.Hero.HeroPower.Card.Id == TurnLoopRules.PowerId, "Toki with +5 Armor and Temporal Loop");
        Check(p.DeckZone.Count == deck + 12 && p.DeckZone.Count(c => c.Card.Id == Wisp) == 12, "her 12 cards are shuffled in");
        Check(!TurnLoopRules.Usable(p) && !Press(g, dryRun: true), "O8: the power is not usable on the turn the card is played");
        End(g);
        End(g);
        Check(g.CurrentPlayer == p && TurnLoopRules.Usable(p) && Press(g, dryRun: true), "it is usable from her next turn");
    }

    // ------------------------------------------------------------------ the Final Challenge (Task 8)

    private const string Croc = "CS2_120", Bloodfen = "CS2_172", Golem = "CS2_186";
    private static readonly string[] ShawPassives = { "LOOTA_801", "GILA_415", "GILA_506" };

    // The Final Challenge's plan as RetailFinalChallenge.BuildPlan writes it (the data's values; decks of plain minions): Shaw at
    // 20 Health with 12 Yetis, Hagatha (100, Bewitch, 2 extra Mana, 40 Yetis), the three hero cards (Toki 12 Wisps, Darius 12
    // River Crocolisks and his Cannon (owner O5), Tess 12 Bloodfen Raptors), Shaw's opening passives, no Coin. Played to the start of
// the run player's turn 1.
    internal static Game FinalFight(int seed = 7, bool opening = true, bool allThree = true, int dariusCannons = 1)
    {
        IReadOnlyList<Card> Twelve(string id) => Enumerable.Repeat(Cards.FromId(id), 12).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("GILA_400h"), PlayerHeroPowerId = "GILA_400p", PlayerHeroHealth = 20, PlayerDeck = Twelve(Yeti).ToList(),
            BossHero = Cards.FromId("GILA_BOSS_61h"), BossHeroPowerId = "GIL_504h", BossHealth = 100, BossDeck = Enumerable.Repeat(Cards.FromId(Yeti), 40).ToList(),
            BossStartManaBonus = 2, EncounterId = "gila_61_hagatha", EncounterDeck = true, NoCoin = true,
            ExcludedGenerated = DungeonRunAdmission.GeneratedRejects(true),
            ExcludedGeneratedBoss = DungeonRunAdmission.GeneratedRejectsBoss(true),
            PlayerGeneratedSecrets = true,
        };
        if (allThree) plan.PlayerHeroCards.Add(new RunFightHero { Hero = Cards.FromId("GILA_900h2"), Deck = Twelve(Wisp), Passives = new[] { "GILA_913", "GILA_813", "LOOTA_825" } });
        plan.PlayerHeroCards.Add(new RunFightHero { Hero = Cards.FromId("GILA_600h2"), Deck = Twelve(Croc), Passives = new[] { "GILA_603", "GILA_607", "GILA_805" }, Cannons = dariusCannons });
        plan.PlayerHeroCards.Add(new RunFightHero { Hero = Cards.FromId("GILA_500h4"), Deck = Twelve(Bloodfen), Passives = new[] { "GILA_513", "GILA_511", "LOOTA_832" } });
        if (opening) plan.PlayerOpeningPassives = ShawPassives.ToList();
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        Check(g.CurrentPlayer == g.Player1 && g.Turn == 1, "fixture: the run player's first turn");
        return g;
    }

    private static string[] Offered(Game g, Controller p) => p.Choice == null ? new string[0] : p.Choice.Choices.Select(id => g.IdEntityDic[id].Card.Id).ToArray();

    private static void Answer(Game g, Controller p, string cardId)
    {
        int pick = p.Choice.Choices.First(id => g.IdEntityDic[id].Card.Id == cardId);
        var decision = g.GetPendingDecisions().Single(d => d.ControllerId == p.Id);
        Check(g.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(decision.Id, decision.ControllerId, new[] { pick }), out _), "the pick " + cardId + " is accepted");
    }

    private static void PlayHeroCard(Game g, Controller p, string id)
    {
        p.BaseMana = 10; p.UsedMana = 0; p.TemporaryMana = 0;
        var card = p.HandZone.FirstOrDefault(c => c.Card.Id == id);
        var task = card == null ? null : p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == card.Id);
        Check(task != null && g.Process(task), id + " is played");
    }

    private static void OpeningPassives()
    {
        var g = FinalFight();
        var p = g.Player1;
        Check(Offered(g, p).SequenceEqual(ShawPassives), "the choice offers Shaw's three passives in order: " + string.Join(",", Offered(g, p)));
        Check(p.DeckZone.Count == 8 && p.HandZone.Count == 7 && p.Hero.Card.Id == "GILA_400h" && p.Hero.Health == 20,
            "after the turn's draw (deck 8, hand 3 + 1 + the 3 hero cards = 7): deck " + p.DeckZone.Count + ", hand " + p.HandZone.Count);
        Check(new[] { "GILA_900h2", "GILA_600h2", "GILA_500h4" }.All(id => p.HandZone.Any(c => c.Card.Id == id)), "the three hero cards are in hand");
        Check(g[EncounterRules.OpeningPassivesDone] == 1 && g.Player2.HandZone.All(c => c.Card.Id != "GAME_005"), "offered once; no Coin");
        Answer(g, p, "GILA_506");
        Check(p.Choice == null, "the choice is closed");
        p.Hero.Damage = 5;
        End(g);
        Check(p.Hero.Damage == 3, "First Aid Kit is in force: 2 Health restored at the end of the turn (damage " + p.Hero.Damage + ")");
        End(g);
        Check(g.CurrentPlayer == p && p.Choice == null, "no second offer on the next turn");
    }

    private static void HeroCards()
    {
        var g = FinalFight();
        var p = g.Player1;
        Answer(g, p, "LOOTA_801");
        var steps = new[] { ("GILA_900h2", 3, "GILA_900p", Wisp, "GILA_913"), ("GILA_600h2", 5, "GILA_600p", Croc, "GILA_603"), ("GILA_500h4", 8, "GILA_500p2", Bloodfen, "GILA_513") };
        int armor = p.Hero.Armor;
        foreach (var (hero, damage, power, deckCard, passive) in steps)
        {
            var golem = Summon(g.Player2, Golem);
            int deck = p.DeckZone.Count;
            PlayHeroCard(g, p, hero);
            Check(Offered(g, p).Length == 3 && Offered(g, p).Contains(passive) && golem.Damage == 0, hero + ": its passives are offered before any damage");
            Answer(g, p, passive);
            Check(damage >= 7 ? golem.Zone != g.Player2.BoardZone : golem.Damage == damage, hero + ": " + damage + " damage to all minions");
            Check(p.Hero.Card.Id == hero && p.Hero.HeroPower.Card.Id == power, hero + ": the hero and its power " + power + " (" + p.Hero.HeroPower.Card.Id + ")");
            Check(p.Hero.Armor == armor + 5, hero + ": +5 Armor (" + armor + " -> " + p.Hero.Armor + ")");
            Check(p.DeckZone.Count == deck + 12 && p.DeckZone.Count(c => c.Card.Id == deckCard) == 12, hero + ": its 12 cards are shuffled in");
            if (hero == "GILA_600h2")
            {
                var cannons = p.BoardZone.Where(m => m.Card.Id == Cannons.CannonId).ToList();
                Check(cannons.Count == 1 && cannons[0].Damage == 0 && cannons[0][Cannons.EdgeTag] == Cannons.Left,
                    "O5: Darius's card summons 1 Cannon, after the damage, on the left edge (" + cannons.Count + ")");
            }
            armor = p.Hero.Armor;
            End(g);
            End(g);
        }
    }

    private static void TokiInFinal()
    {
        var g = FinalFight();
        var p = g.Player1;
        Answer(g, p, "GILA_415");
        PlayHeroCard(g, p, "GILA_900h2");
        Answer(g, p, "LOOTA_825");
        Check(p.Hero.HeroPower.Card.Id == TurnLoopRules.PowerId, "Temporal Loop at once");
        Check(!TurnLoopRules.Usable(p) && !Press(g, dryRun: true), "O8: not usable on the turn the card is played");
        End(g);
        End(g);
        Check(g.CurrentPlayer == p && TurnLoopRules.Usable(p) && Press(g, dryRun: true), "usable from her next turn");
        var handIds = p.HandZone.Select(c => c.Card.Id).ToList();
        Summon(p, Yeti);
        Check(Press(g), "the press is accepted");
        p = g.CurrentPlayer;
        Check(p.Hero.Card.Id == "GILA_900h2" && p.BoardZone.Count == 0 && p.HandZone.Select(c => c.Card.Id).SequenceEqual(handIds) && !TurnLoopRules.Usable(p),
            "the turn's start is restored (Toki, the same hand, the summoned Yeti gone) and the loop is spent: hero " + p.Hero.Card.Id + ", board "
            + p.BoardZone.Count + ", hand " + string.Join(",", p.HandZone.Select(c => c.Card.Id)) + " vs " + string.Join(",", handIds) + ", usable " + TurnLoopRules.Usable(p));
    }

    private static void Bewitch()
    {
        var g = FinalFight();
        Answer(g, g.Player1, "GILA_506");
        End(g);
        var boss = g.Player2;
        Check(boss.Hero.HeroPower.Card.Id == "GIL_504h" && boss.BaseMana == 3, "Hagatha with Bewitch and 3 Mana on her first turn (2 extra): " + boss.BaseMana);
        int spells = boss.HandZone.Count(c => c.Card.Type == CardType.SPELL && c.Card.Class == CardClass.SHAMAN);
        Play(g, boss, Yeti);
        Check(boss.HandZone.Count(c => c.Card.Type == CardType.SPELL && c.Card.Class == CardClass.SHAMAN) == spells + 1, "a Shaman spell joins her hand");
    }

    private static void CombinedHagatha()
    {
        var g = FinalFight(opening: false, allThree: false, dariusCannons: 0);
        var p = g.Player1;
        Check(p.Choice == null && g[EncounterRules.OpeningPassivesDone] == 0, "no choice at the first turn");
        Check(p.HandZone.Count(c => c.Card.Type == CardType.HERO) == 2 && p.HandZone.Any(c => c.Card.Id == "GILA_600h2") && p.HandZone.Any(c => c.Card.Id == "GILA_500h4"),
            "Darius's and Tess's cards are in hand");
        PlayHeroCard(g, p, "GILA_600h2");
        Answer(g, p, "GILA_603");
        Check(p.Hero.Card.Id == "GILA_600h2" && p.BoardZone.All(m => m.Card.Id != Cannons.CannonId), "the combined mode: Darius's card adds no Cannon");
    }
}
