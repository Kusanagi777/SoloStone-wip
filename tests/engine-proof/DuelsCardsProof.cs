using System.Text.Json;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Loader;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

// Duels (cards wave 11, docs/design/duels.md; CardSets/DungeonRun/DungeonRunDuels.cs): the heroes, hero powers, signature, passive
// and active treasures the offline Duels mode offers. This proof fails when the wave lists and the overrides file disagree, when an
// offered card is not an implemented, uncollectible card, when a reprint row does not play as its original, when an offered hero,
// power or treasure does not play in a real run match, or when one of the scenarios below gives the wrong result.
internal static class DuelsCardsProof
{
    /// <summary>Wave 11's reprint rows (Duels treasures that are reprints of a card): they join the Reprints registry.</summary>
    internal const int ReprintCount = 57;
    private static readonly List<string> Failures = new List<string>();

    private static void Check(bool condition, string message) { if (!condition) Failures.Add(message); }

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add(name + ": " + e.GetBaseException().Message + " at " + (e.GetBaseException().StackTrace ?? "").Trim().Split('\n').FirstOrDefault()); }
    }

    /// <summary>Each offered hero's powers and signature treasures (the run data lists the same, data/duels/duels-v1.json).</summary>
    internal static readonly Dictionary<string, (string[] Powers, string[] Signatures)> Roster = new Dictionary<string, (string[], string[])>
    {
        ["PVPDR_Hero_Mozaki"] = (new[] { "PVPDR_SCH_Magep3", "PVPDR_DMF_Magep1", "PVPDR_YOP_MageP1" }, new[] { "PVPDR_SCH_Maget3", "PVPDR_042", "PVPDR_YOP_MageT3" }),
        ["PVPDR_Hero_Turalyon"] = (new[] { "PVPDR_DMF_Paladinp1", "PVPDR_YOP_PaladinP1" }, new[] { "PVPDR_DMF_Paladint1", "PVPDR_DMF_Paladint2", "PVPDR_YOP_WarPalT1" }),
        ["PVPDR_Hero_Illucia"] = (new[] { "PVPDR_SCH_Priestp1", "PVPDR_YOP_PriestP1" }, new[] { "PVPDR_SCH_Priestt1", "PVPDR_YOP_PriestT1", "PVPDR_YOP_PriestT2" }),
        ["PVPDR_Hero_Rattlegore"] = (new[] { "PVPDR_SCH_Warriorp1", "PVPDR_DMF_Warriorp1" },
            new[] { "PVPDR_DMF_Warriort1", "PVPDR_DMF_Warriort2", "PVPDR_YOP_WarriorT1", "PVPDR_SCH_Warriort2", "PVPDR_YOP_WarPalT1" }),
        ["PVPDR_Hero_Reno"] = (new[] { "PVPDR_Reno_HP1", "PVPDR_Reno_HP2" }, new[] { "PVPDR_Reno_T1", "PVPDR_Reno_T2", "PVPDR_Reno_T3" }),
        ["PVPDR_Hero_Brann"] = (new[] { "PVPDR_Brann_HP1", "PVPDR_Brann_HP2" },
            new[] { "PVPDR_Brann_T1", "PVPDR_Brann_T2", "PVPDR_Brann_T3", "PVPDR_Brann_T5", "PVPDR_Brann_T6" }),
        ["PVPDR_Hero_Elise"] = (new[] { "PVPDR_Elise_HP1", "PVPDR_Elise_HP2" }, new[] { "PVPDR_Elise_T1", "PVPDR_Elise_T2", "PVPDR_Elise_T3" }),
        ["PVPDR_Hero_Finley"] = (new[] { "PVPDR_Finley_HP1", "PVPDR_Finley_HP2" }, new[] { "PVPDR_Finley_T1", "PVPDR_Finley_T2", "PVPDR_Finley_T5" }),
        ["PVPDR_Hero_Darius"] = (new[] { "PVPDR_Darius_P1", "PVPDR_Darius_P2", "PVPDR_Darius_P3" },
            new[] { "PVPDR_Darius_T1", "PVPDR_Darius_T2", "PVPDR_Darius_T3", "PVPDR_Darius_T4", "PVPDR_Darius_T5", "PVPDR_Darius_T6" }),
    };

    private const string Yeti = "CS2_182";

    /// <summary>Rows wave 11 added to the card file (CardFactsProof counts them): all new, none a prior row.</summary>
    internal static int NewRows => AddedCards.Wave11Duels.Count + AddedCards.Wave11Support.Count;

    internal static void Run()
    {
        _ = Cards.Count;
        Lists();
        Reprints();
        foreach (var hero in Roster) Case(hero.Key, () => Hero(hero.Key, hero.Value.Powers, hero.Value.Signatures));
        Case("passives", Passives);
        Case("actives", Actives);
        Case("scenarios", Scenarios);
        Case("matches", Matches);
        EventTraceProof.Check(Failures.Count == 0, Failures.Count + " Duels failures:\n" + string.Join("\n", Failures));
        Console.WriteLine($"PASS Duels cards: {AddedCards.Wave11Duels.Count} cards ({Roster.Count} heroes, {Passive.Length} passives, {ActiveIds.Length} actives) "
            + $"and {AddedCards.Wave11Support.Count} support rows play");
    }

    internal static string[] Passive => AddedCards.Wave11Duels.Where(id => DungeonRunContent.TryGet(id, out var c) && c.Kind == RunContentKind.PassiveTreasure).ToArray();
    internal static string[] ActiveIds => AddedCards.Wave11Duels.Where(id => id.Contains("_Active", StringComparison.Ordinal)).ToArray();

    private static void Lists()
    {
        using var overrides = JsonDocument.Parse(File.ReadAllBytes("facts/generator/" + CardFacts.Meta + ".json"));
        var entry = overrides.RootElement.GetProperty("waves").EnumerateArray().Single(w => w.GetProperty("wave").GetInt32() == 11);
        var ids = entry.GetProperty("ids").EnumerateArray().Select(e => e.GetString()).ToArray();
        bool Ordinal(IReadOnlyList<string> l) => l.SequenceEqual(l.OrderBy(x => x, StringComparer.Ordinal));
        Check(Ordinal(AddedCards.Wave11Duels) && Ordinal(AddedCards.Wave11Support) && ids.SequenceEqual(AddedCards.Wave11Duels)
            && entry.GetProperty("approved").GetString() == "2026-12-18", "wave 11 lists are ordinal and match overrides `waves` entry 11");
        var overlay = new HashSet<string>(overrides.RootElement.GetProperty("overlay").EnumerateArray().Select(e => e.GetString()), StringComparer.Ordinal);
        foreach (var id in AddedCards.Wave11Duels.Concat(AddedCards.Wave11Support))
        {
            var card = Cards.FromId(id);
            Check(overlay.Contains(id) && card != null && !card.Collectible && card.Implemented && AddedCards.WaveOf(id) == 11 && AddedCards.IsNewRow(id),
                id + ": an overlay row of wave 11, implemented and not collectible");
        }
        var offered = Roster.Keys.Concat(Roster.Values.SelectMany(r => r.Powers.Concat(r.Signatures))).Concat(Passive).Concat(ActiveIds).Distinct().ToArray();
        Check(offered.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(AddedCards.Wave11Duels), "every wave-11 card is offered and every offered card is in wave 11: "
            + string.Join(",", AddedCards.Wave11Duels.Except(offered).Concat(offered.Except(AddedCards.Wave11Duels))));
        Check(DungeonRunContent.DuelsHeroIds.OrderBy(x => x).SequenceEqual(Roster.Keys.OrderBy(x => x)), "the engine's hero list is the roster");
        Check(Roster.Values.All(r => r.Powers.Length >= 2 && r.Signatures.Length >= 3), "each hero has at least 2 powers and 3 signature treasures (design 9)");
        Check(!AddedCards.Wave11Duels.Any(id => Cards.All.Where(c => c.Collectible).Any(c => c.Id == id)), "no Duels card in a collection");
        Console.WriteLine("PASS Duels lists: wave 11 matches the overrides file");
    }

    private static void Reprints()
    {
        using var overrides = JsonDocument.Parse(File.ReadAllBytes("facts/generator/" + CardFacts.Meta + ".json"));
        var reprintOf = overrides.RootElement.GetProperty("reprintOf").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString());
        int count = 0;
        foreach (var id in AddedCards.Wave11Duels.Where(reprintOf.ContainsKey))
        {
            var card = Cards.FromId(id); var original = Cards.FromId(reprintOf[id]);
            Check(card.Power == original.Power && SabberStoneCore.CardSets.Client.Reprints.ByDbfId.GetValueOrDefault(card.AssetId) == original.AssetId,
                id + " plays as " + original.Id);
            count++;
        }
        Check(count == ReprintCount, count + " wave-11 reprint rows (" + ReprintCount + " expected)");
        Console.WriteLine($"PASS Duels reprints: {count} share their originals' behaviour");
    }

    // ------------------------------------------------------------------ fixture

    /// <summary>A Duels run match through the run setup: the run player (player 1) as <paramref name="hero"/> with <paramref name="power"/>
    /// and <paramref name="treasures"/>, a Yeti deck holding <paramref name="deckCards"/>; the opponent another Duels hero.</summary>
    internal static Game Start(string hero, string power, IEnumerable<string> treasures = null, IEnumerable<string> deckCards = null, int seed = 11,
        string foeHero = "PVPDR_Hero_Turalyon", string foePower = "PVPDR_DMF_Paladinp1", IEnumerable<string> foeTreasures = null)
    {
        var extra = (deckCards ?? Array.Empty<string>()).ToList();
        var deck = extra.Concat(Enumerable.Repeat(Yeti, Math.Max(0, 15 - extra.Count))).Select(Cards.FromId).ToList();
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId(hero), PlayerHeroPowerId = power, PlayerDeck = deck, PlayerTreasures = (treasures ?? Array.Empty<string>()).ToList(),
            PlayerHeroHealth = 30, BossHero = Cards.FromId(foeHero), BossHeroPowerId = foePower, BossHealth = 30,
            BossDeck = Enumerable.Repeat(Cards.FromId(Yeti), 15).ToList(), CombinedPools = true,
            BossTreasures = (foeTreasures ?? Array.Empty<string>()).ToList(),
        };
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        return g;
    }

    internal static IPlayable InHand(Controller c, string id)
    {
        while (c.HandZone.IsFull) c.SetasideZone.Add(c.HandZone.Remove(c.HandZone[0]));
        var e = Entity.FromCard(c, Cards.FromId(id));
        Generic.AddHandPhase.Invoke(c, e);
        c.Game.DeathProcessingAndAuraUpdate();
        return e;
    }

    internal static Minion OnBoard(Controller c, string id)
    {
        var m = (Minion)Entity.FromCard(c, Cards.FromId(id));
        c.BoardZone.Add(m);
        m.IsExhausted = false;
        c.Game.DeathProcessingAndAuraUpdate();
        return m;
    }

    private static void Mana(Controller c, int cost = 0) { c.BaseMana = 10; c.UsedMana = 0; c.TemporaryMana = Math.Max(0, cost - 10); c.OverloadLocked = 0; c.OverloadOwed = 0; }

    /// <summary>Answers every pending choice or decision with its first offer.</summary>
    internal static void Settle(Game g)
    {
        for (int i = 0; i < 6; i++)
        {
            var pending = g.GetPendingDecisions().FirstOrDefault(d => d.Kind != SabberStoneCore.Model.Decisions.DecisionKind.Options);
            if (pending != null)
            {
                Check(g.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(pending.Id, pending.ControllerId,
                    pending.Options.Take(Math.Max(1, pending.MinSelections)).Select(o => o.OptionId).ToArray()), out var error), "decision answered: " + error);
                continue;
            }
            var chooser = g.Player1.Choice != null ? g.Player1 : g.Player2.Choice != null ? g.Player2 : null;
            if (chooser == null) return;
            Check(g.Process(ChooseTask.Pick(chooser, chooser.Choice.Choices[0])), "choice answered");
        }
    }

    /// <summary>Plays <paramref name="source"/> (a card in hand, or the hero power) with its first legal option, preferring
    /// <paramref name="target"/> and Choose One <paramref name="option"/>; true when a play was legal.</summary>
    internal static bool Use(Game g, IPlayable source, ICharacter target = null, int option = 0)
    {
        var c = source.Controller;
        Mana(c, source.Cost);
        if (source is Minion && c.BoardZone.Count >= 6)
            foreach (var m in c.BoardZone.ToArray().Where(m => !Cannons.IsCannon(m)).Take(c.BoardZone.Count - 4)) c.SetasideZone.Add(c.BoardZone.Remove(m));
        bool power = source is HeroPower;
        var task = c.Options().Where(t => (power ? t.PlayerTaskType == PlayerTaskType.HERO_POWER && (t.Source == null ? source == c.Hero.HeroPower : t.Source.Id == source.Id)
                : t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id)
                && (option == 0 || t.ChooseOne == option))
            .OrderBy(t => target != null && t.Target?.Id == target.Id ? 0 : 1).ThenBy(t => t.Target is Minion m && m.Controller != c ? 0 : 1).FirstOrDefault();
        if (task == null) return false;
        bool ok = g.Process(task);
        Settle(g);
        return ok;
    }

    private static void EndTurn(Game g) { g.Process(EndTurnTask.Any(g.CurrentPlayer)); Settle(g); }

    // ------------------------------------------------------------------ every offer plays

    private static void Hero(string hero, string[] powers, string[] signatures)
    {
        foreach (var power in powers)
        {
            var g = Start(hero, power, deckCards: signatures);
            var me = g.Player1;
            OnBoard(me, Yeti); OnBoard(me, "CS2_172"); var foe = OnBoard(g.Player2, Yeti); OnBoard(g.Player2, "CS2_172");
            me.Hero.Damage = 5; me.BoardZone[0].Damage = 1;
            Check(me.Hero.Card.Id == hero && me.Hero.HeroPower.Card.Id == power, hero + " plays with " + power);
            var p = me.Hero.HeroPower;
            Check(p.Card.Implemented, power + " is implemented");
            if (!p.IsPassiveHeroPower) Check(Use(g, p, foe, p.Card.ChooseOne ? 1 : 0), hero + ": " + power + " is pressed");
            foreach (var sig in signatures)
            {
                if (g.State == State.COMPLETE) break;
                var card = InHand(me, sig);
                Check(Use(g, card, foe), hero + ": " + sig + " is played");
            }
            for (int turn = 0; turn < 4 && g.State != State.COMPLETE; turn++) EndTurn(g);
            Check(g.State != State.INVALID, hero + " with " + power + ": the match goes on");
        }
    }

    private static void Passives()
    {
        foreach (var id in Passive)
        {
            var g = Start("PVPDR_Hero_Brann", "PVPDR_Brann_HP1", new[] { id }, new[] { "CS2_172", "EX1_014", "CS2_029" });
            var me = g.Player1;
            Check(me.AppliedEnchantments?.Any() == true || DungeonRunContent.Get(id).EffectKey == null, id + ": its player enchantment is attached");
            OnBoard(g.Player2, Yeti);
            foreach (var card in new[] { "CS2_172", "EX1_014", "CS2_029", "EX1_561" })
            {
                var e = InHand(me, card);
                Use(g, e, g.Player2.BoardZone.Count > 0 ? g.Player2.BoardZone[0] : g.Player2.Hero);
            }
            for (int turn = 0; turn < 4 && g.State != State.COMPLETE; turn++) EndTurn(g);
            Check(g.State != State.INVALID, id + ": the match goes on");
        }
    }

    private static void Actives()
    {
        foreach (var id in ActiveIds) Case(id, () =>
        {
            var g = Start("PVPDR_Hero_Reno", "PVPDR_Reno_HP1");
            var me = g.Player1;
            OnBoard(me, Yeti); var foe = OnBoard(g.Player2, Yeti); OnBoard(g.Player2, "CS2_172");
            var card = InHand(me, id);
            Check(Use(g, card, foe), id + " is played");
            for (int turn = 0; turn < 2 && g.State != State.COMPLETE; turn++) EndTurn(g);
        });
    }

    // ------------------------------------------------------------------ scenarios

    private static void Scenarios()
    {
        // Wyrm Bolt: a kill summons the 1/3 Mana Wyrm; a survivor does not.
        {
            var g = Start("PVPDR_Hero_Mozaki", "PVPDR_SCH_Magep3");
            var foe = OnBoard(g.Player2, "CS2_168"); // 1/1 Murloc Raider
            Use(g, g.Player1.Hero.HeroPower, foe);
            Check(foe.Zone != g.Player2.BoardZone && g.Player1.BoardZone.Any(m => m.Card.Id == DungeonRunContent.DuelsManaWyrm), "Wyrm Bolt: a kill summons a Mana Wyrm");
        }
        // No Guts, No Glory: a survivor gets +2 Attack; a kill gives 2 Armor.
        {
            var g = Start("PVPDR_Hero_Rattlegore", "PVPDR_SCH_Warriorp1");
            var yeti = OnBoard(g.Player2, Yeti);
            Use(g, g.Player1.Hero.HeroPower, yeti);
            Check(yeti.AttackDamage == 6 && yeti.Health == 4, "No Guts: the Yeti survives at 6/4");
            EndTurn(g); EndTurn(g);
            var raider = OnBoard(g.Player2, "CS2_168");
            int armor = g.Player1.Hero.Armor;
            Use(g, g.Player1.Hero.HeroPower, raider);
            Check(g.Player1.Hero.Armor == armor + 2, "No Guts: a kill gives 2 Armor");
        }
        // Darius: starts with two Cannons; Fire at Thee! fires twice; Draconic Munition adds 1 damage.
        {
            var g = Start("PVPDR_Hero_Darius", "PVPDR_Darius_P3");
            var me = g.Player1;
            Check(Cannons.Of(me).Count == 2, "Darius starts with two Cannons (" + Cannons.Of(me).Count + ")");
            int fired = me[Cannons.FiredTag];
            Use(g, me.Hero.HeroPower);
            Check(me[Cannons.FiredTag] == fired + 2, "Fire at Thee! fires the Cannons twice");
            Use(g, InHand(me, "PVPDR_Darius_T6"));
            Check(me.AppliedEnchantments.Any(e => e.Card.Id == "GILA_605e2"), "Draconic Munition: the Cannons deal 1 extra damage");
        }
        // Men at Arms: Silver Hand Recruits are 3/3.
        {
            var g = Start("PVPDR_Hero_Turalyon", "PVPDR_DMF_Paladinp1");
            Use(g, InHand(g.Player1, "PVPDR_DMF_Paladint1"));
            Use(g, g.Player1.Hero.HeroPower);
            var recruit = g.Player1.BoardZone.FirstOrDefault(m => m.Card.Id == DungeonRunContent.DuelsRecruit);
            Check(recruit != null && recruit.AttackDamage == 3 && recruit.Health == 3 && g.Player1.HandZone.Any(p => p.Card.Id == DungeonRunContent.DuelsRecruit),
                "Bring on Recruits with Men at Arms: a 3/3 Recruit and one in hand");
        }
        // Modest Aspirations sets 3/3.
        {
            var g = Start("PVPDR_Hero_Turalyon", "PVPDR_YOP_PaladinP1");
            var yeti = OnBoard(g.Player2, Yeti);
            Use(g, g.Player1.Hero.HeroPower, yeti);
            Check(yeti.AttackDamage == 3 && yeti.Health == 3, "Modest Aspirations: the Yeti is 3/3");
        }
        // Reno's Magical Torch: 4 damage; with Combo a copy dealing 5 goes into the deck.
        {
            var g = Start("PVPDR_Hero_Reno", "PVPDR_Reno_HP1");
            var me = g.Player1;
            var yeti = OnBoard(g.Player2, Yeti);
            Use(g, InHand(me, "CS2_172"));
            int deck = me.DeckZone.Count;
            Check(Use(g, InHand(me, "PVPDR_Reno_T3"), yeti), "the Torch is played");
            Check(yeti.Health == 1 && me.DeckZone.Count == deck + 1 && me.DeckZone.Any(p => p.Card.Id == "PVPDR_Reno_T3" && p[GameTag.TAG_SCRIPT_DATA_NUM_1] == 5),
                "Reno's Magical Torch: 4 damage and a 5-damage copy shuffled (Combo): health " + yeti.Health + " deck " + deck + "->" + me.DeckZone.Count + " combo " + me.IsComboActive);
        }
        // Scrapmetal Demolitionist: 5 Armor and one Bomb (no wins yet; improves at 4 and 8 wins).
        {
            var g = Start("PVPDR_Hero_Rattlegore", "PVPDR_SCH_Warriorp1");
            int deck = g.Player2.DeckZone.Count;
            Use(g, InHand(g.Player1, "PVPDR_YOP_WarriorT1"));
            Check(g.Player1.Hero.Armor == 5 && g.Player2.DeckZone.Count(p => p.Card.Id == DungeonRunContent.DuelsBomb) == 1 && g.Player2.DeckZone.Count == deck + 1,
                "Scrapmetal Demolitionist: 5 Armor and a Bomb in the opponent's deck");
            Check(DungeonRunContent.DuelsImproved(g, 1) == 1, "Improves during run: base value with no win");
        }
        // Small Pouches: one more opening card. Crystal Gem: an extra Mana Crystal on the first turn.
        {
            int plain = Start("PVPDR_Hero_Brann", "PVPDR_Brann_HP1").Player1.HandZone.Count;
            int pouch = Start("PVPDR_Hero_Brann", "PVPDR_Brann_HP1", new[] { "PVPDR_SCH_Passive08" }).Player1.HandZone.Count;
            Check(pouch == plain + 1, "Small Pouches: one more card in the opening hand (" + plain + " -> " + pouch + ")");
            var g = Start("PVPDR_Hero_Brann", "PVPDR_Brann_HP1", new[] { "PVPDR_SCH_Passive14" });
            Check(g.Player1.RemainingMana == 2, "Crystal Gem: 2 Mana on turn 1 (" + g.Player1.RemainingMana + ")");
        }
        // Well Equipped reads both of Brann's classes; its weapon is at Durability 1.
        {
            var g = Start("PVPDR_Hero_Brann", "PVPDR_Brann_HP2");
            Check(DungeonRunContent.DuelsClasses(g.Player1).SequenceEqual(new[] { CardClass.HUNTER, CardClass.WARRIOR }), "Brann's classes are Hunter and Warrior");
            Use(g, g.Player1.Hero.HeroPower);
            var w = g.Player1.Hero.Weapon;
            Check(w != null && w.Durability == 1 && (w.Card.Class == CardClass.HUNTER || w.Card.Class == CardClass.WARRIOR), "Well Equipped: a Hunter or Warrior weapon at Durability 1");
        }
        // Elise's Might: two choices, the Tombs power's own.
        {
            var g = Start("PVPDR_Hero_Elise", "PVPDR_Elise_HP1");
            int armor = g.Player1.Hero.Armor;
            Check(Use(g, g.Player1.Hero.HeroPower, null, 1) && g.Player1.Hero.Armor == armor + 2, "Elise's Might: the first choice gives 2 Armor");
        }
        // Su Leadfoot: a summoned minion gets Divine Shield and Rush.
        {
            var g = Start("PVPDR_Hero_Rattlegore", "PVPDR_SCH_Warriorp1");
            Use(g, InHand(g.Player1, "PVPDR_YOP_WarPalT1"));
            Use(g, InHand(g.Player1, Yeti));
            var yeti = g.Player1.BoardZone.Last(m => m.Card.Id == Yeti);
            Check(yeti.HasDivineShield && yeti.IsRush, "Su Leadfoot: Divine Shield and Rush");
        }
        // The opponent is a run hero too: its Darius has his Cannons, its passives act for it (RunMatchPlan.BossTreasures).
        {
            int plain = Start("PVPDR_Hero_Brann", "PVPDR_Brann_HP1", foeHero: "PVPDR_Hero_Darius", foePower: "PVPDR_Darius_P1").Player2.HandZone.Count;
            var g = Start("PVPDR_Hero_Brann", "PVPDR_Brann_HP1", foeHero: "PVPDR_Hero_Darius", foePower: "PVPDR_Darius_P1",
                foeTreasures: new[] { "PVPDR_AV_Passive37", "PVPDR_SCH_Passive17" });
            Check(Cannons.Of(g.Player2).Count == 2, "the opponent's Darius starts with two Cannons");
            Check(g.Player2.HandZone.Count == plain + 2, "the opponent's Small Backpacks: two more opening cards (" + plain + " -> " + g.Player2.HandZone.Count + ")");
            Check(g.Player2.AppliedEnchantments?.Any(e => e.Card.Id == "PVPDR_SCH_Passive17e") == true, "the opponent's Recycling is attached to it");
        }
        Console.WriteLine("PASS Duels scenarios");
    }

    // Real matches: each hero against another, both sides with random legal moves, to the end or 30 turns.
    private static void Matches()
    {
        var heroes = Roster.Keys.ToArray();
        for (int i = 0; i < heroes.Length; i++)
        {
            var mine = Roster[heroes[i]]; var foeHero = heroes[(i + 1) % heroes.Length]; var foe = Roster[foeHero];
            var g = Start(heroes[i], mine.Powers[0], new[] { Passive[i % Passive.Length] }, mine.Signatures.Concat(ActiveIds.Skip(i * 3).Take(3)), seed: 100 + i,
                foeHero: foeHero, foePower: foe.Powers[^1]);
            var rnd = new Random(i);
            for (int step = 0; step < 600 && g.State == State.RUNNING && g.Turn < 30; step++)
            {
                Settle(g);
                var options = g.CurrentPlayer.Options();
                var play = options.Where(t => t.PlayerTaskType != PlayerTaskType.END_TURN).ToList();
                var pick = play.Count > 0 && rnd.Next(4) != 0 ? play[rnd.Next(play.Count)] : options.First(t => t.PlayerTaskType == PlayerTaskType.END_TURN);
                g.Process(pick);
            }
            Check(g.State == State.RUNNING || g.State == State.COMPLETE, heroes[i] + " vs " + foeHero + ": the match plays (" + g.State + ")");
        }
        Console.WriteLine($"PASS Duels matches: {heroes.Length} random-move matches play");
    }
}
