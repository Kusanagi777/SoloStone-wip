using HsSim;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.SimpleTasks;
using static Core2026Proof;

/// <summary>Retail 37.0.2 and 37.2.2 (docs/parity/retail-delta-37.2.2.md): every RetailBalance number on the loaded card and on a live
/// entity, the text switch, and one scenario per behaviour change in a script.</summary>
internal static class RetailBalanceProof
{
    internal static void Run()
    {
        Numbers();
        Texts();
        DarkDeacon();
        CthunQuadrupled();
        UnstablePrototype();
        ElderWordManifest();
        AqirGoliath();
        AqirSwarmer();
        Kazakus();
        MysteriousVisitor();
        BatMask();
        Khelos();
        Reincarnate();
        FinalShowdown();
        ReachEquilibrium();
        Console.WriteLine($"retail-balance: numbers={RetailBalance.Entries.Count}; texts={RetailBalance.TextEntries.Count}; PASS");
    }

    private static void Numbers()
    {
        var entries = RetailBalance.Entries;
        Core2026Proof.Check(entries.Count == 34, "34 number entries");
        Core2026Proof.Check(entries.All(e => e.Date == (e.Patch == RetailBalance.Patch37_0_2 ? "2026-11-03" : "2026-12-10")), "every entry dated by its patch");
        Core2026Proof.Check(entries.Where(e => e.Patch != RetailBalance.Patch37_0_2).Select(e => e.CardId).OrderBy(i => i, StringComparer.Ordinal)
            .SequenceEqual(new[] { "BE_009", "BE_349t", "TIME_713" }), "37.2.2 entries: Mastermind Yogg-Saron, Eyemaul's Elemental, Hooktail");
        Core2026Proof.Check(entries.Select(e => (e.CardId, e.Tag)).Distinct().Count() == entries.Count, "one entry per card and tag");
        foreach (var e in entries)
        {
            var card = Cards.FromId(e.CardId);
            int? value = card.Tags.TryGetValue(e.Tag, out int v) ? v : null;
            Core2026Proof.Check(value == e.After && value != e.Before, $"{e.CardId} {e.Tag} is the retail value");
            switch (e.Tag)
            {
                case GameTag.COST: Core2026Proof.Check(card.Cost == e.After, e.CardId + " Cost property"); break;
                case GameTag.ATK: Core2026Proof.Check(card.ATK == e.After, e.CardId + " ATK property"); break;
                case GameTag.HEALTH: Core2026Proof.Check(card.Health == e.After, e.CardId + " Health property"); break;
                case GameTag.TAUNT: Core2026Proof.Check(card.Taunt == (e.After == 1), e.CardId + " Taunt property"); break;
                case GameTag.QUEST_PROGRESS_TOTAL:
                    Core2026Proof.Check(QuestDefinition.TryGet(card.AssetId, out var quest) && quest.RequiredProgress == e.After, e.CardId + " quest definition total");
                    break;
            }
        }
        var game = Wave2Play.New(); var p = game.Player1;
        foreach (var (id, atk, health) in new[] { ("BE_013t5", 2, 2), ("BE_085t", 2, 4), ("BE_222t", 3, 4), ("BE_349t", 2, 1), ("BE_285", 3, 4),
            ("BE_557", 6, 6), ("BE_722", 5, 4), ("JAIL_321", 4, 3), ("JAIL_444", 6, 3) })
        {
            var m = Summon(p, id);
            Core2026Proof.Check(m.AttackDamage == atk && m.Health == health, $"{id} plays as {atk}/{health}");
            StandardSetsProof.ParkBoard(p);
        }
        foreach (var (id, cost) in new[] { ("BE_009", 10), ("BE_036", 10), ("BE_085t", 3), ("BE_222t", 3), ("BE_553", 1), ("BE_557", 6),
            ("BE_722", 4), ("BE_784", 9), ("CATA_581", 5), ("JAIL_444", 6), ("TIME_030", 7), ("TIME_713", 6) })
            Core2026Proof.Check(Add(p, id).Cost == cost, $"{id} costs {cost} in the hand");
        var spitter = (Weapon)Add(p, "BE_552");
        Core2026Proof.Check(spitter.AttackDamage == 3 && spitter.Durability == 2, "Flamespitter is a 3/2 weapon");
        Core2026Proof.Check(Cards.FromId("BE_285")[GameTag.COST_BLOOD] == 3, "Grafted Knight costs three Blood runes");
        Core2026Proof.Check(Cards.FromId("JAIL_734").Taunt, "Hellraiser keeps the Taunt its 37.0 data already had (only its text changed)");
    }

    private static void Texts()
    {
        var originals = RetailBalance.TextEntries.ToDictionary(e => e.CardId, e => Cards.FromId(e.CardId).Text);
        try
        {
            Core2026Proof.Check(RetailBalance.TextEntries.Count == 56, "56 text entries");
            Core2026Proof.Check(Cards.FromId("BE_013").Text == RetailBalance.TextEntries.Single(e => e.CardId == "BE_013").Before,
                "Card.Text stays the 37.0 text at load (the client shows its own text)");
            Core2026Proof.Check(RetailBalance.ApplyRetailText("2026-11-02") == 0, "nothing dated before 37.0.2");
            int expected = RetailBalance.TextEntries.Count(e => Cards.FromId(e.CardId).Text != e.After);
            Core2026Proof.Check(expected == 55, "every text but Kobold Illusionist's (the engine already had its retail text) differs");
            Core2026Proof.Check(RetailBalance.ApplyRetailText() == expected && RetailBalance.TextEntries.All(e => Cards.FromId(e.CardId).Text == e.After),
                "ApplyRetailText switches every changed text");
            Core2026Proof.Check(RetailBalance.ApplyRetailText() == 0, "ApplyRetailText is idempotent");
        }
        finally { foreach (var pair in originals) Cards.FromId(pair.Key).Text = pair.Value; }
    }

    private static void DarkDeacon()
    {
        foreach (int shadows in new[] { 0, 1 })
        {
            var g = Wave2Play.New(CardClass.PRIEST); var p = g.Player1;
            var source = Add(p, "BE_012");
            for (int i = 0; i < shadows; i++) Play(g, p, "BE_071");
            Core2026Proof.Check(source[GameTag.TAG_SCRIPT_DATA_NUM_1] == 1 - shadows, "Dark Deacon counts down from one Shadow spell");
            PlayEntity(g, p, source);
            Core2026Proof.Check((p.Choice != null) == (shadows == 1), "37.0.2: one held Shadow spell readies Dark Deacon");
        }
    }

    private static void CthunQuadrupled()
    {
        Core2026Proof.Check(CthunRules.AllAbilitiesMultiplier == 4, "C'Thun's abilities are quadrupled");
        var external = CthunRules.ExternalAbility("proof/retail/external/v1");
        var g = CthunRulesProof.Fixture(); var p = g.Player1; var god = Summon(p, "BE_013");
        foreach (string id in new[] { "BE_013t1", "BE_013t2", "BE_013t3" }) { external.Process(g, p, god, null, new TaskStack()); B16OldGodProof.Pick(g, id); }
        Core2026Proof.Check(p.Opponent.Hero.Damage == 6, "Wrath of C'Thun: six missiles");
        B16OldGodProof.Use(g, god, "BE_013t4");
        Core2026Proof.Check(p.BoardZone.Where(m => m.Card.Id == "BE_013t5").All(m => m.AttackDamage == 2 && m.Health == 2 && m.HasTaunt), "Servants: two 2/2 Taunt Fanatics");
        Core2026Proof.Check(CthunRules.Progress(p) == 15, "all four abilities recorded");
        var a = p.BoardZone.First(m => m.Card.Id == "BE_013t5");
        B16OldGodProof.Use(g, god, "BE_013t2");
        Core2026Proof.Check(a.AttackDamage == 10 && a.Health == 10, "quadrupled Domain gives +8/+8");
        StandardSetsProof.ParkBoard(p);
        var fresh = Summon(p, "BE_013"); B16OldGodProof.Use(g, fresh, "BE_013t4");
        Core2026Proof.Check(p.BoardZone.Where(m => m.Card.Id == "BE_013t5").All(m => m.AttackDamage == 8 && m.Health == 8), "quadrupled Servants: 8/8 Fanatics");
        while (p.BoardZone.Count < 7) Summon(p, "CS2_182");
        var target = Summon(p.Opponent, "CS2_200"); target[GameTag.HEALTH] = 50; p.Hero.Damage = 25;
        B16OldGodProof.Activate(g, fresh); B16OldGodProof.Pick(g, "BE_013t6");
        PoolPilotProof.Resume(g, copy => CoreCostProof.Answer(copy, target.Id));
        Core2026Proof.Check(target.Damage == 20 && p.Hero.Damage == 5, "quadrupled Glare deals twenty with Lifesteal");
        End(g); End(g); StandardSetsProof.ParkBoard(p.Opponent); p.Opponent.Hero.Armor = 100;
        B16OldGodProof.Use(g, fresh, "BE_013t1");
        Core2026Proof.Check(p.Opponent.Hero.Armor == 76, "quadrupled Wrath: twenty-four missiles");
    }

    private static void UnstablePrototype()
    {
        var g = Wave2Play.New(); var p = g.Player1;
        var held = (Minion)Add(p, "CS2_182");
        Kill(g, Summon(p, "BE_207"));
        Core2026Proof.Check(held.AttackDamage == 5 && held.Health == 5, "37.0.2: Unstable Prototype gives +1 Attack only");
    }

    private static void ElderWordManifest()
    {
        var g = Wave2Play.New(CardClass.PRIEST); var p = g.Player1;
        Play(g, p, "BE_222");
        var wings = p.BoardZone.Where(m => m.Card.Id == "BE_222t").ToArray();
        Core2026Proof.Check(wings.Length == 2 && wings.All(m => m.AttackDamage == 3 && m.Health == 4 && m.HasLifeSteal), "37.0.2: two 3/4 Lifesteal Voidwings");
    }

    private static void AqirGoliath()
    {
        var g = Wave2Play.New(CardClass.ROGUE); var p = g.Player1;
        Play(g, p, "BE_721");
        Core2026Proof.Check(p.HandZone.Count == 2, "37.0.2: Aqir Goliath draws two cards");
    }

    private static void AqirSwarmer()
    {
        var g = Wave2Play.New(CardClass.ROGUE); var p = g.Player1;
        Kill(g, Summon(p, "BE_722"));
        Core2026Proof.Check(p.HandZone.Count == 2 && p.HandZone.All(c => c.Card.Id.StartsWith("BE_720t") && c.Cost == 0 && c.Card.Cost == 1),
            "37.0.2: Aqir Swarmer's two Larvae cost (0)");
        Core2026Proof.Check(Canonical.State(g) == Canonical.State(g.CloneExact(history: true)), "the (0) survives a clone");
        var loaded = Game.LoadSnapshotWithPools(g.SaveSnapshot(), g.OfflinePools);
        Core2026Proof.Check(loaded.Player1.HandZone.All(c => c.Cost == 0), "the (0) survives a snapshot");
        StandardSetsProof.ParkBoard(p);
        foreach (var c in p.HandZone.ToArray()) { p.HandZone.Remove(c); p.SetasideZone.Add(c); }
        Play(g, p, "BE_720");
        Core2026Proof.Check(p.HandZone.Count == 1 && p.HandZone[0].Cost == 1, "Broodchamber Tunneler's Larva still costs (1)");
    }

    private static void Kazakus()
    {
        var g = Wave2Play.New(CardClass.WARLOCK); var p = g.Player1;
        for (int i = 0; i < 3; i++) Add(p.Opponent, "CS2_182");
        Play(g, p, "CAP_405t3");
        Core2026Proof.Check(p.Opponent.HandZone.Count == 2 && p.HandZone.Count == 1, "37.0.2: Sentenced for Smuggling steals one card");
        var held = (Minion)p.HandZone[0]; var board = Summon(p, "CS2_182");
        Play(g, p, "CAP_405t5");
        Core2026Proof.Check(held.AttackDamage == 6 && held.Health == 7 && board.AttackDamage == 6 && board.Health == 7, "37.0.2: Spurious Shiv gives +2/+2");
        StandardSetsProof.ParkBoard(p);
        Play(g, p, "CAP_405t6");
        Core2026Proof.Check(p.BoardZone.Count == 3 && p.BoardZone.All(m => m.Card.Cost == 2), "37.0.2: Criminal Contract summons three 2-Cost minions");
    }

    private static void MysteriousVisitor()
    {
        Core2026Proof.Check(Cards.FromId("CORE_REV_246").Power == Cards.FromId("REV_246").Power, "the Core copy plays as REV_246");
        var g = Wave2Play.New(CardClass.PRIEST); var p = g.Player1;
        var card = Add(p, "CS2_182");
        Generic.AddEnchantmentBlock(g, Cards.FromId("REV_246e2"), p.Hero, card);
        Core2026Proof.Check(card.Cost == 2, "37.0.2: Mind Read reduces the Cost by (2)");
    }

    private static void BatMask()
    {
        var g = Wave2Play.New(CardClass.HUNTER); var p = g.Player1;
        var legend = Summon(p, "EX1_002"); var plain = Summon(p, "CS2_182");
        var mask = Add(p, "DINO_402");
        Core2026Proof.Check(!Wave2Play.CanTarget(p, mask, legend) && Wave2Play.CanTarget(p, mask, plain), "37.0.2: Bat Mask targets only a non-Legendary minion");
        Kill(g, plain);
        Core2026Proof.Check(!p.Options().Any(t => t.Source?.Id == mask.Id), "with only a Legendary minion Bat Mask is unplayable");
    }

    private static void Khelos()
    {
        var g = Wave2Play.New(); var p = g.Player1;
        Kill(g, Summon(p, "DINO_410t5"));
        var khelos = p.BoardZone.Single(m => m.Card.Id == "DINO_410t");
        Core2026Proof.Check(khelos.AttackDamage == 20 && khelos.Health == 20 && !khelos.HasTaunt, "37.0.2: Khelos hatches without Taunt");
    }

    private static void Reincarnate()
    {
        foreach (string id in new[] { "FP1_025", "WON_335" })
        {
            var g = Wave2Play.New(CardClass.SHAMAN); var p = g.Player1;
            var legend = Summon(p.Opponent, "EX1_002"); var plain = Summon(p.Opponent, "CS2_182");
            var spell = Add(p, id);
            Core2026Proof.Check(!Wave2Play.CanTarget(p, spell, legend) && Wave2Play.CanTarget(p, spell, plain), id + ": 37.0.2 only a non-Legendary minion");
        }
    }

    private static void FinalShowdown()
    {
        var g = Wave2Play.New(CardClass.DEMONHUNTER); var p = g.Player1;
        Play(g, p, "SW_039");
        var stage = (Spell)p.SecretZone.ModernQuests.Single();
        Core2026Proof.Check(stage[GameTag.QUEST_PROGRESS_TOTAL] == 5, "37.0.2: Final Showdown needs five draws");
        for (int i = 0; i < 4; i++) Generic.Draw(p);
        Core2026Proof.Check(p.SecretZone.ModernQuests.Single().Card.Id == "SW_039" && stage.QuestProgress == 4, "four draws do not complete it");
        Generic.Draw(p);
        var next = (Spell)p.SecretZone.ModernQuests.Single();
        Core2026Proof.Check(next.Card.Id == "SW_039t" && next[GameTag.QUEST_PROGRESS_TOTAL] == 6, "the fifth completes it; Gain Momentum needs six");
        Core2026Proof.Check(p.HandZone.Count == 5 && p.HandZone.All(c => c.Cost == 3), "the five drawn cards cost (1) less");
        foreach (var c in p.HandZone.ToArray()) { p.HandZone.Remove(c); p.SetasideZone.Add(c); }
        End(g); End(g);
        Core2026Proof.Check(p.HandZone.Count == 1, "the turn's own draw counts");
        for (int i = 0; i < 4; i++) Generic.Draw(p);
        Core2026Proof.Check(p.SecretZone.ModernQuests.Single().Card.Id == "SW_039t", "five draws do not complete Gain Momentum");
        Generic.Draw(p);
        var last = (Spell)p.SecretZone.ModernQuests.Single();
        Core2026Proof.Check(last.Card.Id == "SW_039t3" && last[GameTag.QUEST_PROGRESS_TOTAL] == 6, "the sixth completes it; Close the Portal needs six");
        Core2026Proof.Check(p.HandZone.Count == 6 && p.HandZone.All(c => c.Cost == 2), "all six drawn cards cost (2) less");
    }

    private static void ReachEquilibrium()
    {
        var g = Wave2Play.New(CardClass.PRIEST); var p = g.Player1;
        Play(g, p, "TLC_817");
        var holy = (Spell)p.SecretZone.ModernQuests.Single(q => q.Card.Id == "TLC_817t");
        Core2026Proof.Check(p.SecretZone.ModernQuests.All(q => q[GameTag.QUEST_PROGRESS_TOTAL] == 6), "37.0.2: both quests need six spells");
        for (int i = 0; i < 5; i++) Play(g, p, "EX1_192");
        Core2026Proof.Check(holy.Zone == p.SecretZone && holy.QuestProgress == 5, "five Holy spells do not complete it");
        Play(g, p, "EX1_192");
        Core2026Proof.Check(holy.Zone != p.SecretZone, "the sixth Holy spell completes it");
    }
}
