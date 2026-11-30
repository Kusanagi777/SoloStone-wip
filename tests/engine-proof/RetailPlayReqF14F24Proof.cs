using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

// The Dungeon Run encounter powers and boss cards of families 14-24 (the Dalaran Heist and Tombs of Terror bosses, Infinite
// Toki's and Lord Godfrey's) are legal exactly when retail allows them: their play requirements are the HearthstoneJSON build
// 36393 playRequirements that act (an untargeted card's REQ_MINION_TARGET / REQ_MINION_OR_ENEMY_HERO are inert and are not
// carried), and nothing else gates them, except Bombardment's reload (DALA_BOSS_70e, a retail rule outside the requirements).
// The old "it would do nothing, so it is not offered" conditions are the encounter boss's AI policy
// (DungeonRunEncounters.BossWouldUse), which only the boss's move choice reads (group retail-play-req pins the mechanism).
// T1: each card's requirements and the absence of any other gate. F14-F24: per family, the states where the old gate refused
// and retail allows (offered; the boss's AI declines), where retail refuses and the old gate allowed (not offered), the target
// sets retail names, and the effects that now hold what the gate held (Vengeful Construct's Health test, Awaken the Flame's
// Golem, Boom Bullets on a full board).
internal static class RetailPlayReqF14F24Proof
{
    private const string Yeti = "CS2_182", Wisp = "CS2_231", Intellect = "CS2_023", Shrine = "TRLA_154", Murloc = "CS2_168", Croc = "CS2_120";
    private static readonly List<string> Failures = new();

    private const PlayReq TTP = PlayReq.REQ_TARGET_TO_PLAY, MINION = PlayReq.REQ_MINION_TARGET, FRIENDLY = PlayReq.REQ_FRIENDLY_TARGET,
        ENEMY = PlayReq.REQ_ENEMY_TARGET, SLOTS = PlayReq.REQ_NUM_MINION_SLOTS, HNF = PlayReq.REQ_HAND_NOT_FULL;

    private static Dictionary<PlayReq, int> MinEnemy(params PlayReq[] more) => V(PlayReq.REQ_MINIMUM_ENEMY_MINIONS, 1, more);
    private static Dictionary<PlayReq, int> MinTotal() => V(PlayReq.REQ_MINIMUM_TOTAL_MINIONS, 1);
    private static Dictionary<PlayReq, int> V(PlayReq valued, int value, params PlayReq[] more)
    {
        var d = R(more);
        d[valued] = value;
        return d;
    }

    // The live 36393 requirements of every card these families convert (value-less ones at 0: the engine ignores their value).
    // Not listed: ULDA_BOSS_02p Mummy Ritual (kept: its gate also leaves out a run shrine's corpse, which the data cannot settle)
    // and DALA_BOSS_70p Bombardment (its reload predicate: case B70).
    private static readonly (string Id, Dictionary<PlayReq, int> Reqs)[] Retail =
    {
        // family 14
        ("DALA_BOSS_03p", R()), ("DALA_BOSS_05p", R()), ("DALA_BOSS_09p", R(PlayReq.REQ_FRIENDLY_MINION_DIED_THIS_TURN, SLOTS)),
        ("DALA_BOSS_12p", MinTotal()), ("DALA_BOSS_13p", MinTotal()), ("DALA_BOSS_03t2", MinTotal()),
        // family 15
        ("DALA_BOSS_22p", R()), ("DALA_BOSS_23p", R()), ("DALA_BOSS_24p", R()), ("DALA_BOSS_27p", R()), ("DALA_BOSS_25t", R(SLOTS)),
        ("DALA_BOSS_30p", R(SLOTS)),
        // family 16
        ("DALA_BOSS_37p", R()), ("DALA_BOSS_38p", R(HNF)), ("DALA_BOSS_38t", R()), ("DALA_BOSS_41p", R()), ("DALA_BOSS_44p", R()),
        // family 17
        ("DALA_BOSS_46p", R(TTP, MINION, FRIENDLY)), ("DALA_BOSS_47p", R()), ("DALA_BOSS_48p", R(TTP, MINION)), ("DALA_BOSS_53p", R(TTP, MINION)),
        ("DALA_BOSS_58p", R(TTP, MINION)), ("DALA_BOSS_59t2", R(TTP, ENEMY)),
        // family 18
        ("DALA_BOSS_61p", R()), ("DALA_BOSS_62p", R()), ("DALA_BOSS_64p", R(TTP, MINION, FRIENDLY)), ("DALA_BOSS_71p", R(SLOTS)),
        ("DALA_BOSS_74p", R(SLOTS)), ("DALA_BOSS_67p", R(HNF)), ("DALA_BOSS_60p", R(SLOTS)),
        // family 19
        ("ULDA_BOSS_01p", R()), ("ULDA_BOSS_04p", R(PlayReq.REQ_MINION_DIED_THIS_GAME)), ("ULDA_BOSS_05p", R(TTP, MINION)), ("ULDA_BOSS_07p", R()),
        ("ULDA_BOSS_10p", R()), ("ULDA_BOSS_12p", R(HNF)), ("ULDA_BOSS_13p", R()), ("ULDA_BOSS_15p", R()),
        // family 20
        ("ULDA_BOSS_23p", R()), ("ULDA_BOSS_24p", R(HNF)), ("ULDA_BOSS_26p", R()), ("ULDA_BOSS_27p", R()), ("ULDA_BOSS_31p", R(TTP, MINION, FRIENDLY)),
        ("ULDA_BOSS_32p", R()), ("ULDA_BOSS_35p", R(TTP, MINION)), ("ULDA_BOSS_36p", MinEnemy()),
        // family 21
        ("ULDA_BOSS_41p", R(HNF)), ("ULDA_BOSS_42p", R(TTP, MINION, ENEMY)), ("ULDA_BOSS_43p", R()), ("ULDA_BOSS_47p", R(TTP, MINION)),
        ("ULDA_BOSS_52p1", R()), ("ULDA_BOSS_53p", R()), ("ULDA_BOSS_55p", R()),
        // family 22
        ("ULDA_BOSS_65p", R()), ("ULDA_BOSS_68p", MinEnemy(TTP, MINION, ENEMY)), ("ULDA_BOSS_70p", R()), ("ULDA_BOSS_71p", R(TTP, MINION)),
        ("ULDA_BOSS_74p", MinEnemy()), ("ULDA_BOSS_76p", MinEnemy()), ("ULDA_BOSS_77p", R()),
        ("ULDA_BOSS_79p", V(PlayReq.REQ_TARGET_WITH_RACE, (int)Race.MECHANICAL, TTP, MINION)),
        // family 23
        ("GILA_BOSS_59p", R(TTP, MINION, ENEMY)), ("GILA_BOSS_48t", R()),
        // family 24
        ("ULDA_BOSS_38p2", R()), ("ULDA_BOSS_38p1", R()), ("ULDA_BOSS_67p1", R()), ("ULDA_BOSS_67t", R(SLOTS)),
        ("ULDA_BOSS_39p2", V(PlayReq.REQ_TARGET_WITH_RACE, (int)Race.MURLOC, TTP, MINION, FRIENDLY)),
    };
    // Requirements whose value the engine reads.
    private static readonly HashSet<PlayReq> Valued = new() { PlayReq.REQ_MINIMUM_ENEMY_MINIONS, PlayReq.REQ_MINIMUM_TOTAL_MINIONS, PlayReq.REQ_TARGET_WITH_RACE };

    private static Dictionary<PlayReq, int> R(params PlayReq[] reqs) => reqs.ToDictionary(r => r, r => 0);

    [GroupProof("retail-play-req-f14-f24")]
    internal static void Run()
    {
        Failures.Clear();
        Case("T1 each card carries exactly its live 36393 requirements and no other gate (no shape, no target predicate)", Requirements);
        Case("F14a Prestidigitation and Mana Echoes are offered where they do nothing; the AI declines", Family14NoOps);
        Case("F14b Repeat History needs a friendly minion that died this turn and a board slot", RepeatHistory);
        Case("F14c Forbidden Love, Slice and Dice and Bunnifitronus need a minion on a board (a dormant one counts); the AI declines a dormant-only board", Family14Minimum);
        Case("F15 Shhh!, Sharkbite, Ar'ha's Call and Masterpiece! are offered where they do nothing; A Tale of Kings and Hoard of Toys need a slot", Family15);
        Case("F16 Tales of Fortune, Summon Companion and Dark Tidings are offered where they do nothing; Portal Party needs hand room; PARTY PORTAL! has no slot requirement (the AI declines it on a full board)", Family16);
        Case("F17a Protective Bubble may aim at a shielded minion, To The Void at a run shrine, Blast Powder at a coated minion; the AI does not", Family17Targets);
        Case("F17b Boogie Woogie aims at any minion (the AI at its own); Lava Belch is offered on a full board; Fruit Slasher needs an enemy target", Family17Reqs);
        Case("F18a Web Grab, Darken and Invest! are offered where they do nothing; Soul Weave needs only a slot; Summon Protectors, Arcane Runes and Summon Elemental keep theirs", Family18);
        Case("B70 Bombardment: offered with no minion (the AI declines); its reload (DALA_BOSS_70e) still holds it for the next boss turn", Bombardment);
        Case("F19a Boom Bullets is offered on a full board and buffs the other Goblin Bombs there; the AI declines it there when only the run player's Bombs would gain", BoomBullets);
        Case("F19b Belch needs a minion that died this game, no slot; Venomous Stinger may aim at a stung minion", Family19Reqs);
        Case("F19c Druid of the Rat, Well Equipped, Snakeshot and Puffertrooper are offered where they do nothing; Brick by Brick needs hand room", Family19NoOps);
        Case("F20a Hatching Time, Gatling Wand, \"Retired\" Treasure Hunter and Whispering Sentinel are offered where they do nothing; Corrupted Oasis needs hand room", Family20NoOps);
        Case("F20b Pillaged Relics aims at friendly minions only; Madness Incarnate needs an enemy minion (a dormant one counts)", Family20Reqs);
        Case("F20c Vengeful Construct may aim at any minion; the effect destroys only one with 2 or less Health, the AI aims only there", VengefulConstruct);
        Case("F21a Running Wild, Spoil the Ending, Lich's Phylactery, E.V.I.L. Conscription and Fish Food are offered where they do nothing", Family21NoOps);
        Case("F21b Sand Shapin' and What's in the Jar? may aim at a run shrine and are offered with a full deck / board; the AI does neither", Family21Targets);
        Case("F22a Ogre-Sized Thief, Lord of the Sun and Snapping Jaw are offered where they do nothing; Lord of Life may aim at an undamaged minion", Family22NoOps);
        Case("F22b \"Upgraded\" Fauna, Burst of Light and Noble Champion need an enemy minion (a dormant one counts); the AI declines a useless press", Family22MinEnemy);
        Case("F23 Pistol Barrage aims at enemy minions only; Alternate Timeline is playable where the match lists no restart (its cast does nothing; the AI declines)", Family23);
        Case("F24a Systematic Betrayal and Evoke Panic are offered where they do nothing; The Final Plague?! needs a slot", Family24);
        Case("F24b Awaken the Flame is untargeted: it finds the Sanctum Golem itself, does nothing without one, and the AI presses it only with one", AwakenTheFlame);
        Case("F24c Ashes Anew aims at a friendly Murloc only (REQ_TARGET_WITH_RACE 14, no target predicate) and turns it into a Scaly Golem", AshesAnew);
        if (Failures.Count != 0)
            throw new Exception($"Retail play requirements F14-F24: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS retail play requirements F14-F24: the encounter powers and boss cards of families 14-24 are legal as retail has them; the old gates are the boss AI's policy");
    }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.Message}"); }
    }

    private static void Verify(bool condition, string message) => Core2026Proof.Check(condition, message);

    // ------------------------------------------------------------------ fixtures

    // A Dungeon Run fight through the run setup: the run player (player 1) and the boss (player 2, holding `power`), both decks
    // Yetis; the boss to act with 10 Mana and an empty hand.
    private static Game Fight(string power, string shrine = null, int seed = 7)
    {
        var yetis = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = yetis,
            BossHero = Cards.FromId("LOOTA_BOSS_35h"), BossHeroPowerId = power, BossHealth = 30, BossDeck = yetis.ToList(),
            EncounterId = "proof", EncounterDeck = true,
        };
        if (shrine != null) plan.PlayerShrine = shrine;
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        End(g);
        Verify(g.CurrentPlayer == g.Player2 && g.Player2.Hero.HeroPower.Card.Id == power, "fixture: the boss acts with " + power);
        Clear(g.Player2);
        Mana(g.Player2);
        return g;
    }

    private static void Mana(Controller c) { c.BaseMana = 10; c.UsedMana = 0; }
    private static void Clear(Controller c) { foreach (var p in c.HandZone.ToArray()) c.SetasideZone.Add(c.HandZone.Remove(p)); }
    private static void EmptyDeck(Controller c) { foreach (var p in c.DeckZone.ToArray()) c.SetasideZone.Add(c.DeckZone.Remove(p)); }
    private static void FillDeck(Controller c) { while (!c.DeckZone.IsFull) c.DeckZone.Add(Entity.FromCard(c, Cards.FromId(Yeti))); }
    private static IPlayable Hand(Controller c, string id)
    {
        var e = Entity.FromCard(c, Cards.FromId(id));
        Generic.AddHandPhase.Invoke(c, e);
        c.Game.DeathProcessingAndAuraUpdate();
        return e;
    }
    private static void FillHand(Controller c, string id = Yeti) { while (!c.HandZone.IsFull) Hand(c, id); }
    private static void FillBoard(Controller c, string id = Yeti) { while (!c.BoardZone.IsFull) Summon(c, id); }
    private static Minion Dormant(Controller c, string id = Yeti)
    {
        var m = Summon(c, id);
        m[GameTag.DORMANT] = 1;
        Verify(m.Untouchable, "fixture: a dormant minion");
        return m;
    }

    private static List<PlayerTask> Powers(Controller c) => c.Options().Where(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER).ToList();
    private static List<IPlayable> Targets(Controller c) => Powers(c).Select(t => t.ActionTarget).Where(t => t != null).ToList();
    private static List<PlayerTask> PlaysOf(Controller c, IPlayable card) =>
        c.Options().Where(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source == card).ToList();
    private static bool Plays(Controller c, IPlayable card) => PlaysOf(c, card).Count > 0;

    // Retail allows the press, and it would do nothing: the engine offers it, the boss's AI declines every use.
    private static void OfferedDeclined(Game g, string what)
    {
        var uses = Powers(g.Player2);
        Verify(uses.Count > 0, what + ": not offered (retail allows it)");
        Verify(!uses.Any(DungeonRunEncounters.BossWouldUse), what + ": the boss's AI would press it");
    }

    private static void OfferedUsed(Game g, string what)
    {
        var uses = Powers(g.Player2);
        Verify(uses.Count > 0 && uses.Any(DungeonRunEncounters.BossWouldUse), what + $": offered {uses.Count}, the boss's AI declines it");
    }

    private static void NotOffered(Game g, string what) => Verify(Powers(g.Player2).Count == 0, what + ": offered (retail refuses it)");

    private static bool AimsAt(Game g, IPlayable target) =>
        Powers(g.Player2).Where(t => t.ActionTarget == target).Any(DungeonRunEncounters.BossWouldUse);

    // The press is legal and paid, and (where the AI declines it) it changes nothing on the boards.
    private static void PressPaid(Game g, PlayerTask use, string what)
    {
        int used = g.Player2.UsedMana;
        Verify(g.Process(use) && g.Player2.UsedMana > used, what + ": the press was refused or not paid");
    }

    // ------------------------------------------------------------------ T1

    private static void Requirements()
    {
        var wrong = new List<string>();
        foreach (var (id, reqs) in Retail)
        {
            var card = Cards.FromId(id);
            var have = card.PlayRequirements;
            bool same = have.Count == reqs.Count && reqs.All(r => have.TryGetValue(r.Key, out int v) && (!Valued.Contains(r.Key) || v == r.Value));
            if (!same) wrong.Add($"{id} has {{{string.Join(",", have.Select(r => r.Key + "=" + r.Value))}}}");
            if (card.SourceTargetingPredicate != null) wrong.Add(id + " has a target predicate");
            if (DungeonRunEncounters.Find(id)?.Shape != null) wrong.Add(id + " has a shape (an availability gate)");
        }
        Verify(wrong.Count == 0, string.Join("; ", wrong));
    }

    // ------------------------------------------------------------------ family 14

    private static void Family14NoOps()
    {
        var presto = Fight("DALA_BOSS_03p");
        OfferedUsed(presto, "Prestidigitation with hand room");
        FillHand(presto.Player2);
        OfferedDeclined(presto, "Prestidigitation with a full hand");

        var echoes = Fight("DALA_BOSS_05p");
        OfferedDeclined(echoes, "Mana Echoes before any spell was cast");
        PressPaid(echoes, Powers(echoes.Player2)[0], "Mana Echoes with nothing to echo");
        Mana(echoes.Player2);
        var intellect = Hand(echoes.Player2, Intellect);
        Verify(echoes.Process(PlaysOf(echoes.Player2, intellect)[0]), "fixture: the boss casts Arcane Intellect");
        Mana(echoes.Player2);
        echoes.Player2.Hero.HeroPower.IsExhausted = false;
        OfferedUsed(echoes, "Mana Echoes after Arcane Intellect");
    }

    private static void RepeatHistory()
    {
        var g = Fight("DALA_BOSS_09p");
        Kill(g, Summon(g.Player1, Yeti));
        NotOffered(g, "Repeat History after only an enemy minion died");
        Kill(g, Summon(g.Player2, Yeti));
        OfferedUsed(g, "Repeat History after a friendly minion died this turn");
        FillBoard(g.Player2);
        NotOffered(g, "Repeat History on a full board");
        var later = Fight("DALA_BOSS_09p");
        Kill(later, Summon(later.Player2, Yeti));
        End(later); End(later);
        Mana(later.Player2);
        NotOffered(later, "Repeat History the turn after its friendly minion died");
    }

    private static void Family14Minimum()
    {
        foreach (string power in new[] { "DALA_BOSS_12p", "DALA_BOSS_13p" })
        {
            var g = Fight(power);
            NotOffered(g, power + " with no minion");
            Dormant(g.Player1);
            OfferedDeclined(g, power + " with only a dormant minion");
            Summon(g.Player1, Yeti);
            OfferedUsed(g, power + " with a minion");
        }
        var bunny = Fight("DALA_BOSS_03p");
        var feat = Hand(bunny.Player2, "DALA_BOSS_03t2");
        Verify(!Plays(bunny.Player2, feat), "Bunnifitronus is playable with no minion on a board");
        Summon(bunny.Player1, Yeti);
        Verify(Plays(bunny.Player2, feat), "Bunnifitronus is not playable with a minion on a board");
    }

    // ------------------------------------------------------------------ family 15

    private static void Family15()
    {
        var shhh = Fight("DALA_BOSS_22p");
        OfferedDeclined(shhh, "Shhh! with no minion");
        Summon(shhh.Player1, Yeti);
        OfferedUsed(shhh, "Shhh! with a minion");

        var shark = Fight("DALA_BOSS_23p");
        var yeti = Summon(shark.Player1, Yeti);
        OfferedDeclined(shark, "Sharkbite with no damaged minion");
        yeti.Damage = 1;
        OfferedUsed(shark, "Sharkbite with a damaged minion");

        var arha = Fight("DALA_BOSS_24p");
        OfferedUsed(arha, "Ar'ha's Call with none waiting");
        PressPaid(arha, Powers(arha.Player2)[0], "Ar'ha's Call");
        End(arha); End(arha);
        Mana(arha.Player2);
        Verify(arha.Player2.AppliedEnchantments.Any(e => e.Card.Id == DungeonRunEncounters.ArhasCall), "fixture: Ar'ha's Call waiting");
        OfferedDeclined(arha, "Ar'ha's Call with one already waiting");
        PressPaid(arha, Powers(arha.Player2)[0], "Ar'ha's Call again");
        Verify(arha.Player2.AppliedEnchantments.Count(e => e.Card.Id == DungeonRunEncounters.ArhasCall) == 1
            && arha.Player2[GameTag.EXTRA_BATTLECRIES_ADDITIONAL] == 1, "a second Ar'ha's Call changed the waiting call (the engine keeps one resolution)");

        var rasil = Fight("DALA_BOSS_27p");
        OfferedUsed(rasil, "Masterpiece! with room");
        FillBoard(rasil.Player2);
        OfferedDeclined(rasil, "Masterpiece! on a full board");

        var rat = Fight("DALA_BOSS_30p");
        OfferedUsed(rat, "A Tale of Kings with room");
        FillBoard(rat.Player2);
        NotOffered(rat, "A Tale of Kings on a full board");

        var hoard = Fight("DALA_BOSS_25p");
        var toys = Hand(hoard.Player2, "DALA_BOSS_25t");
        Verify(Plays(hoard.Player2, toys), "Hoard of Toys is not playable with room");
        FillBoard(hoard.Player2);
        Verify(!Plays(hoard.Player2, toys), "Hoard of Toys is playable on a full board");
    }

    // ------------------------------------------------------------------ family 16

    private static void Family16()
    {
        var toomba = Fight("DALA_BOSS_37p");
        OfferedUsed(toomba, "Tales of Fortune with deck room");
        FillDeck(toomba.Player2);
        OfferedDeclined(toomba, "Tales of Fortune with a full deck");

        var ungan = Fight("DALA_BOSS_41p");
        OfferedUsed(ungan, "Summon Companion with room");
        FillBoard(ungan.Player2);
        OfferedDeclined(ungan, "Summon Companion on a full board");

        var erekem = Fight("DALA_BOSS_44p");
        OfferedUsed(erekem, "Dark Tidings with a deck");
        EmptyDeck(erekem.Player2);
        OfferedDeclined(erekem, "Dark Tidings with an empty deck");

        var tipsi = Fight("DALA_BOSS_38p");
        OfferedUsed(tipsi, "Portal Party with hand room");
        FillHand(tipsi.Player2);
        NotOffered(tipsi, "Portal Party with a full hand");
        Clear(tipsi.Player2);
        var portal = Hand(tipsi.Player2, "DALA_BOSS_38t");
        Verify(PlaysOf(tipsi.Player2, portal).Any(DungeonRunEncounters.BossWouldUse), "PARTY PORTAL! with room: not playable, or the AI declines it");
        FillBoard(tipsi.Player2);
        var plays = PlaysOf(tipsi.Player2, portal);
        Verify(plays.Count > 0, "PARTY PORTAL! is not playable on a full board (36393: its MINION target is inert, no slot requirement)");
        Verify(!plays.Any(DungeonRunEncounters.BossWouldUse), "the boss's AI plays PARTY PORTAL! on a full board");
    }

    // ------------------------------------------------------------------ family 17

    private static void Family17Targets()
    {
        var bubble = Fight("DALA_BOSS_46p");
        var plain = Summon(bubble.Player2, Yeti);
        var shielded = Summon(bubble.Player2, Yeti);
        shielded.HasDivineShield = true;
        Verify(Targets(bubble.Player2).Contains(shielded) && Targets(bubble.Player2).Contains(plain), "Protective Bubble cannot aim at a shielded minion");
        Verify(AimsAt(bubble, plain) && !AimsAt(bubble, shielded), "the boss's AI aims Protective Bubble at the shielded minion, or not at the other");

        var voidg = Fight("DALA_BOSS_48p", shrine: Shrine);
        var shrine = ShrineRules.Of(voidg.Player1).FirstOrDefault();
        Verify(shrine != null && !shrine.IsDormant, "fixture: the run player's awake shrine");
        var theirs = Summon(voidg.Player1, Yeti);
        Verify(Targets(voidg.Player2).Contains(shrine) && Targets(voidg.Player2).Contains(theirs), "To The Void cannot aim at the run shrine");
        Verify(AimsAt(voidg, theirs) && !AimsAt(voidg, shrine), "the boss's AI aims To The Void at the shrine, or not at the Yeti");
        PressPaid(voidg, Powers(voidg.Player2).First(t => t.ActionTarget == shrine), "To The Void on the shrine");
        Verify(shrine.Zone == voidg.Player1.BoardZone, "To The Void took the run shrine");

        var flark = Fight("DALA_BOSS_58p");
        var coated = Summon(flark.Player1, Yeti);
        var bare = Summon(flark.Player1, Yeti);
        PressPaid(flark, Powers(flark.Player2).First(t => t.ActionTarget == coated), "Blast Powder");
        End(flark); End(flark);
        Mana(flark.Player2);
        Verify(Targets(flark.Player2).Contains(coated) && Targets(flark.Player2).Contains(bare), "Blast Powder cannot aim at a coated minion");
        Verify(AimsAt(flark, bare) && !AimsAt(flark, coated), "the boss's AI aims Blast Powder at the coated minion, or not at the other");
    }

    private static void Family17Reqs()
    {
        var deryl = Fight("DALA_BOSS_53p");
        var own = Summon(deryl.Player2, Yeti);
        var theirs = Summon(deryl.Player1, Yeti);
        Verify(Targets(deryl.Player2).Contains(own) && Targets(deryl.Player2).Contains(theirs), "Boogie Woogie cannot aim at an enemy minion (36393: no friendly requirement)");
        Verify(AimsAt(deryl, own) && !AimsAt(deryl, theirs), "the boss's AI aims Boogie Woogie at an enemy minion, or not at its own");

        var lava = Fight("DALA_BOSS_47p");
        OfferedUsed(lava, "Lava Belch with room");
        FillBoard(lava.Player2);
        OfferedDeclined(lava, "Lava Belch on a full board");
        PressPaid(lava, Powers(lava.Player2)[0], "Lava Belch on a full board");
        Verify(lava.Player2.BoardZone.All(m => m.Card.Id == Yeti), "Lava Belch summoned on a full board");

        var goya = Fight("DALA_BOSS_58p");
        var mine = Summon(goya.Player2, Yeti);
        var slasher = Hand(goya.Player2, "DALA_BOSS_59t2");
        var aims = PlaysOf(goya.Player2, slasher).Select(t => t.ActionTarget).Distinct().ToList();
        Verify(aims.Count == 1 && aims[0] == goya.Player1.Hero, "Fruit Slasher's targets are not the enemy hero alone: " + aims.Count);
        var foe = Summon(goya.Player1, Yeti);
        aims = PlaysOf(goya.Player2, slasher).Select(t => t.ActionTarget).Distinct().ToList();
        Verify(aims.Contains(foe) && !aims.Contains(mine) && !aims.Contains(null), "Fruit Slasher aims at a friendly minion or plays with no target");
    }

    // ------------------------------------------------------------------ family 18

    private static void Family18()
    {
        var web = Fight("DALA_BOSS_61p");
        Clear(web.Player1);
        OfferedDeclined(web, "Web Grab with the run player's hand empty");
        Hand(web.Player1, Yeti);
        OfferedUsed(web, "Web Grab with a minion in the run player's hand");
        FillBoard(web.Player1);
        OfferedDeclined(web, "Web Grab with the run player's board full");

        var darken = Fight("DALA_BOSS_62p");
        OfferedDeclined(darken, "Darken with no minion");
        Summon(darken.Player1, Yeti);
        OfferedUsed(darken, "Darken with a minion");

        var invest = Fight("DALA_BOSS_64p");
        Summon(invest.Player2, Yeti);
        OfferedUsed(invest, "Invest! with hand room");
        FillHand(invest.Player2);
        OfferedDeclined(invest, "Invest! with a full hand");

        var weave = Fight("DALA_BOSS_74p");
        OfferedDeclined(weave, "Soul Weave with an empty hand");
        Hand(weave.Player2, Yeti);
        OfferedUsed(weave, "Soul Weave with a card in hand");
        FillBoard(weave.Player2);
        NotOffered(weave, "Soul Weave on a full board");

        foreach (string power in new[] { "DALA_BOSS_71p", "DALA_BOSS_60p" })
        {
            var g = Fight(power);
            OfferedUsed(g, power + " with room");
            FillBoard(g.Player2);
            NotOffered(g, power + " on a full board");
        }
        var runes = Fight("DALA_BOSS_67p");
        OfferedUsed(runes, "Arcane Runes with hand room");
        FillHand(runes.Player2);
        NotOffered(runes, "Arcane Runes with a full hand");
    }

    private static void Bombardment()
    {
        var g = Fight("DALA_BOSS_70p");
        OfferedDeclined(g, "Bombardment with no minion");
        var yeti = Summon(g.Player1, Yeti);
        OfferedUsed(g, "Bombardment with a minion");
        PressPaid(g, Powers(g.Player2)[0], "Bombardment");
        Verify(yeti.Damage == 2, "Bombardment did not hit the Yeti");
        End(g); End(g);
        Mana(g.Player2);
        NotOffered(g, "Bombardment the boss's turn after its shot (reloading)");
        End(g); End(g);
        Mana(g.Player2);
        OfferedUsed(g, "Bombardment two boss turns after its shot");
    }

    // ------------------------------------------------------------------ family 19

    private static void BoomBullets()
    {
        var g = Fight("ULDA_BOSS_01p");
        OfferedUsed(g, "Boom Bullets with room");
        FillBoard(g.Player2, DungeonRunEncounters.TombsA.GoblinBomb);
        OfferedUsed(g, "Boom Bullets on a full board of Goblin Bombs");
        var bombs = g.Player2.BoardZone.ToList();
        int attack = bombs[0].AttackDamage;
        PressPaid(g, Powers(g.Player2)[0], "Boom Bullets on a full board");
        Verify(g.Player2.BoardZone.Count == bombs.Count && bombs.All(b => b.AttackDamage == attack + 1), "Boom Bullets on a full board did not give the other Goblin Bombs +1 Attack");

        var yetis = Fight("ULDA_BOSS_01p");
        FillBoard(yetis.Player2);
        OfferedDeclined(yetis, "Boom Bullets on a full board with no Goblin Bomb");
        // On a full board the press summons nothing; with Goblin Bombs only on the run player's board it would only give them
        // Attack: the effect acts (retail allows the press), the boss's AI declines it.
        var theirs = Summon(yetis.Player1, DungeonRunEncounters.TombsA.GoblinBomb);
        OfferedDeclined(yetis, "Boom Bullets on a full board with Goblin Bombs only on the run player's board");
        int before = theirs.AttackDamage;
        PressPaid(yetis, Powers(yetis.Player2)[0], "Boom Bullets on a full board with an enemy Goblin Bomb");
        Verify(theirs.AttackDamage == before + 1, "Boom Bullets did not give the run player's Goblin Bomb +1 Attack (\"all other Goblin Bombs\")");
        var room = Fight("ULDA_BOSS_01p");
        Summon(room.Player1, DungeonRunEncounters.TombsA.GoblinBomb);
        OfferedUsed(room, "Boom Bullets with room and an enemy Goblin Bomb (it summons a Bomb)");
    }

    private static void Family19Reqs()
    {
        var nash = Fight("ULDA_BOSS_04p");
        NotOffered(nash, "Belch before any minion died");
        Kill(nash, Summon(nash.Player1, Yeti));
        OfferedUsed(nash, "Belch after an enemy minion died");
        FillBoard(nash.Player2);
        OfferedDeclined(nash, "Belch on a full board (36393: no slot requirement)");

        var glack = Fight("ULDA_BOSS_05p");
        var stung = Summon(glack.Player1, Yeti);
        var fresh = Summon(glack.Player1, Yeti);
        PressPaid(glack, Powers(glack.Player2).First(t => t.ActionTarget == stung), "Venomous Stinger");
        End(glack); End(glack);
        Mana(glack.Player2);
        Verify(DungeonRunEncounters.TombsA.Stung(stung), "fixture: a stung Yeti");
        Verify(Targets(glack.Player2).Contains(stung) && Targets(glack.Player2).Contains(fresh), "Venomous Stinger cannot aim at a stung minion");
        Verify(AimsAt(glack, fresh) && !AimsAt(glack, stung), "the boss's AI aims Venomous Stinger at the stung minion, or not at the other");
    }

    private static void Family19NoOps()
    {
        var rat = Fight("ULDA_BOSS_07p");
        Summon(rat.Player1, Yeti);
        OfferedDeclined(rat, "Druid of the Rat with no own minion");
        Summon(rat.Player2, Yeti);
        OfferedUsed(rat, "Druid of the Rat with an own minion");

        var terra = Fight("ULDA_BOSS_10p");
        OfferedUsed(terra, "Well Equipped with hand room");
        FillHand(terra.Player2);
        OfferedDeclined(terra, "Well Equipped with a full hand");

        var snake = Fight("ULDA_BOSS_13p");
        OfferedUsed(snake, "Snakeshot with room");
        FillBoard(snake.Player2);
        OfferedDeclined(snake, "Snakeshot on a full board");

        var herring = Fight("ULDA_BOSS_15p");
        Summon(herring.Player2, Yeti);
        OfferedDeclined(herring, "Puffertrooper with no Murloc");
        Summon(herring.Player2, Murloc);
        OfferedUsed(herring, "Puffertrooper with a Murloc");

        var brick = Fight("ULDA_BOSS_12p");
        OfferedUsed(brick, "Brick by Brick with hand room");
        FillHand(brick.Player2);
        NotOffered(brick, "Brick by Brick with a full hand");
    }

    // ------------------------------------------------------------------ family 20

    private static void Family20NoOps()
    {
        var skarik = Fight("ULDA_BOSS_23p");
        Hand(skarik.Player2, Yeti);
        OfferedDeclined(skarik, "Hatching Time with no Beast in hand");
        Hand(skarik.Player2, Croc);
        OfferedUsed(skarik, "Hatching Time with a Beast in hand");

        var thudd = Fight("ULDA_BOSS_26p");
        Summon(thudd.Player2, Yeti);
        OfferedDeclined(thudd, "Gatling Wand with no enemy minion");
        Summon(thudd.Player1, Yeti);
        OfferedUsed(thudd, "Gatling Wand with an enemy minion");

        var toomba = Fight("ULDA_BOSS_27p");
        Clear(toomba.Player1);
        OfferedDeclined(toomba, "\"Retired\" Treasure Hunter with the run player's hand empty");
        Hand(toomba.Player1, Yeti);
        OfferedUsed(toomba, "\"Retired\" Treasure Hunter with a card in the run player's hand");
        FillHand(toomba.Player2);
        OfferedDeclined(toomba, "\"Retired\" Treasure Hunter with a full hand");

        var edra = Fight("ULDA_BOSS_32p");
        OfferedUsed(edra, "Whispering Sentinel with room");
        FillBoard(edra.Player2);
        OfferedDeclined(edra, "Whispering Sentinel on a full board");

        var oasis = Fight("ULDA_BOSS_24p");
        OfferedUsed(oasis, "Corrupted Oasis with hand room");
        FillHand(oasis.Player2);
        NotOffered(oasis, "Corrupted Oasis with a full hand");
    }

    private static void Family20Reqs()
    {
        var drasar = Fight("ULDA_BOSS_31p");
        var own = Summon(drasar.Player2, Yeti);
        Summon(drasar.Player1, Yeti);
        Verify(Targets(drasar.Player2).Count == 1 && Targets(drasar.Player2)[0] == own, "Pillaged Relics aims at an enemy minion");

        var kasa = Fight("ULDA_BOSS_36p");
        Summon(kasa.Player2, Yeti);
        NotOffered(kasa, "Madness Incarnate with only the boss's own minion");
        Dormant(kasa.Player1);
        OfferedDeclined(kasa, "Madness Incarnate with only a dormant enemy minion");
        Summon(kasa.Player1, Yeti);
        OfferedUsed(kasa, "Madness Incarnate with an enemy minion");
    }

    private static void VengefulConstruct()
    {
        var g = Fight("ULDA_BOSS_35p");
        var big = Summon(g.Player1, Yeti);
        var small = Summon(g.Player2, Wisp);
        Verify(Targets(g.Player2).Contains(big) && Targets(g.Player2).Contains(small), "Vengeful Construct cannot aim at a minion with more than 2 Health (36393 names no Health requirement)");
        Verify(AimsAt(g, small) && !AimsAt(g, big), "the boss's AI aims Vengeful Construct at the 5-Health Yeti, or not at the Wisp");
        PressPaid(g, Powers(g.Player2).First(t => t.ActionTarget == big), "Vengeful Construct on the Yeti");
        Verify(big.Zone == g.Player1.BoardZone && !big.ToBeDestroyed, "Vengeful Construct destroyed a minion with more than 2 Health");
        var h = Fight("ULDA_BOSS_35p");
        var wisp = Summon(h.Player1, Wisp);
        PressPaid(h, Powers(h.Player2).First(t => t.ActionTarget == wisp), "Vengeful Construct on the Wisp");
        Verify(wisp.Zone != h.Player1.BoardZone, "Vengeful Construct did not destroy the Wisp");
    }

    // ------------------------------------------------------------------ family 21

    private static void Family21NoOps()
    {
        var alda = Fight("ULDA_BOSS_41p");
        OfferedUsed(alda, "Running Wild with a deck");
        EmptyDeck(alda.Player2);
        OfferedDeclined(alda, "Running Wild with an empty deck");
        FillHand(alda.Player2);
        NotOffered(alda, "Running Wild with a full hand");

        var jolene = Fight("ULDA_BOSS_43p");
        Clear(jolene.Player1);
        OfferedDeclined(jolene, "Spoil the Ending with the run player's hand empty");
        Hand(jolene.Player1, Intellect);
        OfferedUsed(jolene, "Spoil the Ending with a card in the run player's hand");

        var lich = Fight(DungeonRunEncounters.TombsC.Phylactery);
        OfferedDeclined(lich, "Lich's Phylactery with an undamaged hero");
        lich.Player2.Hero.Damage = 5;
        OfferedUsed(lich, "Lich's Phylactery with a damaged hero");

        var maru = Fight("ULDA_BOSS_53p");
        OfferedUsed(maru, "E.V.I.L. Conscription with hand room");
        FillHand(maru.Player2);
        OfferedDeclined(maru, "E.V.I.L. Conscription with a full hand");

        var fish = Fight("ULDA_BOSS_55p");
        Summon(fish.Player1, Yeti);
        OfferedDeclined(fish, "Fish Food with no Murloc");
        Summon(fish.Player1, Murloc);
        OfferedUsed(fish, "Fish Food with a Murloc");
    }

    private static void Family21Targets()
    {
        var rhogi = Fight("ULDA_BOSS_42p", shrine: Shrine);
        var shrine = ShrineRules.Of(rhogi.Player1).FirstOrDefault();
        Verify(shrine != null && !shrine.IsDormant, "fixture: the run player's awake shrine");
        var theirs = Summon(rhogi.Player1, Yeti);
        Verify(Targets(rhogi.Player2).Contains(shrine) && Targets(rhogi.Player2).Contains(theirs), "Sand Shapin' cannot aim at the run shrine");
        Verify(AimsAt(rhogi, theirs) && !AimsAt(rhogi, shrine), "the boss's AI aims Sand Shapin' at the shrine, or not at the Yeti");
        FillDeck(rhogi.Player2);
        OfferedDeclined(rhogi, "Sand Shapin' with a full deck");

        var jar = Fight("ULDA_BOSS_47p", shrine: Shrine);
        var jarShrine = ShrineRules.Of(jar.Player1).FirstOrDefault();
        var yeti = Summon(jar.Player1, Yeti);
        Verify(Targets(jar.Player2).Contains(jarShrine) && Targets(jar.Player2).Contains(yeti), "What's in the Jar? cannot aim at the run shrine");
        Verify(AimsAt(jar, yeti) && !AimsAt(jar, jarShrine), "the boss's AI aims What's in the Jar? at the shrine, or not at the Yeti");
        FillBoard(jar.Player2);
        Verify(Targets(jar.Player2).Contains(yeti), "What's in the Jar? is not offered on a full board (36393: no slot requirement)");
        OfferedDeclined(jar, "What's in the Jar? on a full board");
    }

    // ------------------------------------------------------------------ family 22

    private static void Family22NoOps()
    {
        var thrud = Fight("ULDA_BOSS_65p");
        OfferedUsed(thrud, "Ogre-Sized Thief with a card in the run player's deck");
        EmptyDeck(thrud.Player1);
        OfferedDeclined(thrud, "Ogre-Sized Thief with the run player's deck empty");

        var rajh = Fight("ULDA_BOSS_70p");
        Hand(rajh.Player2, Yeti);
        OfferedDeclined(rajh, "Lord of the Sun with no spell in hand");
        Hand(rajh.Player2, Intellect);
        OfferedUsed(rajh, "Lord of the Sun with a spell in hand");

        var gore = Fight("ULDA_BOSS_77p");
        OfferedDeclined(gore, "Snapping Jaw with no hero Attack");

        var ammunae = Fight("ULDA_BOSS_71p");
        var whole = Summon(ammunae.Player2, Yeti);
        var hurt = Summon(ammunae.Player2, Yeti);
        hurt.Damage = 2;
        Verify(Targets(ammunae.Player2).Contains(whole) && Targets(ammunae.Player2).Contains(hurt), "Lord of Life cannot aim at an undamaged minion");
        Verify(AimsAt(ammunae, hurt) && !AimsAt(ammunae, whole), "the boss's AI aims Lord of Life at an undamaged minion, or not at the damaged one");
    }

    private static void Family22MinEnemy()
    {
        var wasp = Fight("ULDA_BOSS_68p");
        Summon(wasp.Player2, Croc);
        NotOffered(wasp, "\"Upgraded\" Fauna with no enemy minion");
        var foe = Summon(wasp.Player1, Yeti);
        OfferedUsed(wasp, "\"Upgraded\" Fauna with a Beast and an enemy minion");
        var dull = Fight("ULDA_BOSS_68p");
        var foe2 = Summon(dull.Player1, Yeti);
        Summon(dull.Player2, Yeti);
        Verify(Targets(dull.Player2).SequenceEqual(new IPlayable[] { foe2 }), "\"Upgraded\" Fauna's targets are not the enemy minion");
        OfferedDeclined(dull, "\"Upgraded\" Fauna with no Beast");
        Verify(foe != null, "fixture");

        foreach (string power in new[] { "ULDA_BOSS_74p", "ULDA_BOSS_76p" })
        {
            var g = Fight(power);
            Summon(g.Player2, Yeti);
            NotOffered(g, power + " with no enemy minion");
            Dormant(g.Player1);
            OfferedDeclined(g, power + " with only a dormant enemy minion");
            Summon(g.Player1, Yeti);
            OfferedUsed(g, power + " with an enemy minion");
        }
    }

    // ------------------------------------------------------------------ family 23

    private static void Family23()
    {
        var godfrey = Fight("GILA_BOSS_59p");
        Summon(godfrey.Player2, Yeti);
        var theirs = Summon(godfrey.Player1, Yeti);
        Verify(Targets(godfrey.Player2).Count == 1 && Targets(godfrey.Player2)[0] == theirs, "Pistol Barrage aims at the boss's own minion");

        var toki = Fight("GILA_BOSS_48p");
        var timeline = Hand(toki.Player2, RunMatchEnds.AlternateTimeline);
        var plays = PlaysOf(toki.Player2, timeline);
        Verify(plays.Count > 0, "Alternate Timeline is not playable (36393: no requirement)");
        Verify(!plays.Any(DungeonRunEncounters.BossWouldUse), "the boss's AI plays Alternate Timeline where the match lists no restart");
        Verify(toki.Process(plays[0]) && toki.State != State.COMPLETE && toki[EncounterRules.Restart] == 0, "Alternate Timeline's cast restarted a match that lists no restart");
    }

    // ------------------------------------------------------------------ family 24

    private static void Family24()
    {
        var kz = Fight("ULDA_BOSS_38p2");
        OfferedDeclined(kz, "Systematic Betrayal with no minion");
        Summon(kz.Player1, Yeti);
        OfferedUsed(kz, "Systematic Betrayal with a minion");

        var panic = Fight("ULDA_BOSS_38p1");
        Summon(panic.Player1, Yeti);
        OfferedDeclined(panic, "Evoke Panic with no neighbours");
        Summon(panic.Player1, Yeti);
        OfferedUsed(panic, "Evoke Panic with two neighbours");

        var plague = Fight("ULDA_BOSS_67p2");
        var card = Hand(plague.Player2, "ULDA_BOSS_67t");
        Verify(Plays(plague.Player2, card), "The Final Plague?! is not playable with room");
        FillBoard(plague.Player2);
        Verify(!Plays(plague.Player2, card), "The Final Plague?! is playable on a full board");
    }

    private static void AwakenTheFlame()
    {
        var g = Fight("ULDA_BOSS_67p1");
        Summon(g.Player2, Yeti);
        OfferedDeclined(g, "Awaken the Flame with no Sanctum Golem");
        Verify(Powers(g.Player2).All(t => t.ActionTarget == null), "Awaken the Flame is targeted");
        PressPaid(g, Powers(g.Player2)[0], "Awaken the Flame with no Sanctum Golem");
        Verify(g.Player2.BoardZone.All(m => m.Card.Id == Yeti), "Awaken the Flame changed a minion that is not a Sanctum Golem");

        var h = Fight("ULDA_BOSS_67p1");
        Summon(h.Player2, DungeonRunEncounters.SanctumGolem);
        OfferedUsed(h, "Awaken the Flame with a Sanctum Golem");
        Verify(Powers(h.Player2).All(t => t.ActionTarget == null), "Awaken the Flame is targeted");
        PressPaid(h, Powers(h.Player2)[0], "Awaken the Flame");
        Verify(h.Player2.BoardZone.Count == 1 && h.Player2.BoardZone[0].Card.Id == DungeonRunEncounters.EnflamedGolem, "Awaken the Flame did not enflame the Sanctum Golem");
    }

    // ------------------------------------------------------------------ Ashes Anew (an audit KEEP, not a spec row)

    private static void AshesAnew()
    {
        var g = Fight("ULDA_BOSS_39p2");
        NotOffered(g, "Ashes Anew with no minion");
        Summon(g.Player2, Yeti);
        Summon(g.Player1, Murloc);
        NotOffered(g, "Ashes Anew with no friendly Murloc (a friendly Yeti, an enemy Murloc)");
        var murloc = Summon(g.Player2, Murloc);
        var targets = Targets(g.Player2);
        Verify(targets.Count == 1 && targets[0] == murloc, "Ashes Anew aims at " + string.Join(",", targets.Select(t => t.Card.Id)) + ", not the friendly Murloc alone");
        Verify(Powers(g.Player2).All(DungeonRunEncounters.BossWouldUse), "the boss's AI declines Ashes Anew on its Murloc");
        Verify(g.Process(Powers(g.Player2).Single()), "Ashes Anew (0) was refused");
        Verify(murloc.Zone != g.Player2.BoardZone && g.Player2.BoardZone.Count(m => m.Card.Id == DungeonRunEncounters.ScalyGolem) == 1,
            "Ashes Anew did not destroy the Murloc and summon a Scaly Golem");
    }
}
