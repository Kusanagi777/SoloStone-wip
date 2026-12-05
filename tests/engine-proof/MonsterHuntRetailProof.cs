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
// in a run fight, resolves its client text for that side without a fault.
internal static class MonsterHuntRetailProof
{
    private const string Yeti = "CS2_182", Wisp = "CS2_231", Leper = "EX1_029";
    private static readonly List<string> Failures = new();

    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, message);

    [GroupProof("monster-hunt-retail")]
    internal static void Run()
    {
        Failures.Clear();
        Case("B1 Bandage restores every friendly minion to full Health and readies those that attacked; a sleeping minion stays asleep", Bandage);
        Case("E1 Enhance-a-matic cast by the boss adds one spell of each class the engine lists, in order, to the boss's hand", EnhanceAMatic);
        Case("D1 Chuck: the run player's hand minions are discarded and their Attack hits the boss", Chuck);
        Case("D2 Sack of Gnomes fills the run player's board with Gnomes of the project's six", SackOfGnomes);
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

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.Message}"); }
    }

    // ------------------------------------------------------------------ fixture

    // A run fight through the run setup with the retail plan's generation lists: the run player (player 1, Mage) and Infinite
    // Toki (player 2), both decks Yetis; `bossActs` passes the first turn so the boss acts. The actor has 10 Mana and an empty hand.
    internal static Game Fight(bool bossActs = false, int seed = 7)
    {
        var yetis = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = yetis,
            BossHero = Cards.FromId("GILA_BOSS_48h"), BossHeroPowerId = "GILA_BOSS_48p", BossHealth = 60, BossDeck = yetis.ToList(),
            EncounterId = "gila_48_infinite_toki", EncounterDeck = true,
            ExcludedGenerated = DungeonRunAdmission.GeneratedRejects(true),
            ExcludedGeneratedBoss = DungeonRunAdmission.GeneratedRejectsBoss(true),
            PlayerGeneratedSecrets = true,
        };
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
}
