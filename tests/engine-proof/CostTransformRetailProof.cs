using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using static Core2026Proof;

// Retail's rule for a cost-affected random transform (evolve, devolve and revolve effects), from the Transform article
// (https://hearthstone.wiki.gg/wiki/Transform) and its patch history:
// - Patch 16.0.0.37060: such cards "will now always re-roll the minion, even if no minion exists in the target-cost minion pool.
//   The minion will be re-rolled at the nearest possible cost." The floor is 0: "0-cost minions that are transformed into ones
//   that cost less will always transform them into a random 0-cost minion."
// - Patch 32.0.0.217964: "Minions that cost 10 or less mana can no longer be evolved into minions that cost 11 or more mana.
//   Instead, evolve effects for those minions are capped at 10 mana." and "minions that cost 11 or more mana can only transform
//   into minions that cost the same amount as them through evolve and revolve effects".
// - Patch 32.2.0.219846: a minion that costs more than 10, devolved, "will continue devolving until a result is found".
// The engine's rule is Actions.CostTransformRules; every cost-relative random transform reads it. R1-R7 pin the rule itself,
// the other cases one site each (the shared TransformMinionTask: Evolve, Master of Evolution, Devolve; the Dungeon Run
// powers and treasures with their own pools), on a 10-Cost Sea Giant (EX1_586), a 12-Cost Mountain Giant (EX1_105), a 20-Cost
// Molten Giant (EX1_620) and a 0-Cost Wisp (CS2_231). Before the rule each of those stayed as it was or rose above 10.
internal static class CostTransformRetailProof
{
    private const int Seeds = 12;
    private const string SeaGiant = "EX1_586", MountainGiant = "EX1_105", MoltenGiant = "EX1_620", Wisp = "CS2_231", Ysera = "EX1_572";
    private static readonly List<string> Failures = new();

    [GroupProof("cost-transform-retail")]
    internal static void Run()
    {
        Failures.Clear();
        Case("R1 an evolve of a minion of 10 or less is capped at 10", () =>
            Verify(CostTransformRules.IntendedCost(9, 1) == 10 && CostTransformRules.IntendedCost(10, 1) == 10 && CostTransformRules.IntendedCost(9, 3) == 10
                && CostTransformRules.IntendedCost(4, 2) == 6, "evolve targets: 9+1, 10+1, 9+3 -> 10; 4+2 -> 6"));
        Case("R2 an evolve or revolve of a minion of 11 or more keeps its Cost", () =>
            Verify(CostTransformRules.IntendedCost(11, 1) == 11 && CostTransformRules.IntendedCost(12, 3) == 12 && CostTransformRules.IntendedCost(20, 0) == 20,
                "11+1 -> 11, 12+3 -> 12, 20+0 -> 20"));
        Case("R3 a devolve never goes below 0", () =>
            Verify(CostTransformRules.IntendedCost(0, -1) == 0 && CostTransformRules.IntendedCost(1, -3) == 0 && CostTransformRules.IntendedCost(5, -1) == 4,
                "0-1 -> 0, 1-3 -> 0, 5-1 -> 4"));
        Case("R4 a devolve of a minion of 11 or more keeps devolving until a Cost has a minion", () =>
            Verify(CostTransformRules.ResolveCost(20, -1, c => c == 12 || c == 25) == 12, "20-1 with minions at 12 and 25 only -> 12"));
        Case("R5 an empty target Cost rerolls at the nearest Cost with a minion, the lower one on a tie", () =>
            Verify(CostTransformRules.ResolveCost(4, 1, c => c == 3 || c == 7) == 3 && CostTransformRules.ResolveCost(4, 1, c => c == 7) == 7
                && CostTransformRules.ResolveCost(13, 1, c => c == 12 || c == 15) == 12, "5 empty: 3 and 7 -> 3; only 7 -> 7; 13 empty: 12 and 15 -> 12"));
        Case("R6 a minion of 10 or less never falls back above 10", () =>
            Verify(CostTransformRules.ResolveCost(10, 1, c => c == 11) == -1 && CostTransformRules.ResolveCost(9, 1, c => c == 8 || c == 11) == 8,
                "10+1 with minions only at 11 -> none; 9+1 with 8 and 11 -> 8"));
        Case("R7 with no minion at any Cost the transform has no Cost", () =>
            Verify(CostTransformRules.ResolveCost(5, 1, c => false) == -1 && CostTransformRules.ResolveCost(15, -1, c => false) == -1, "no candidates -> -1"));

        Case("E1 Evolve (OG_027) turns a 10-Cost Sea Giant into a 10-Cost minion, never an 11", () =>
            Spell("OG_027", SeaGiant, enemy: false, expectCost: 10, mustChange: false));
        Case("E2 Evolve (OG_027) rerolls a 12-Cost Mountain Giant into a 12-Cost minion (the legacy Wild pool: nothing costs 13)", () =>
            Spell("OG_027", MountainGiant, enemy: false, expectCost: 12, mustChange: true, legacy: true));
        Case("E2b Evolve (OG_027) rerolls a 12-Cost Mountain Giant at the nearest Cost with a minion where no minion costs 12 (11 here)", () =>
            Spell("OG_027", MountainGiant, enemy: false, expectCost: -2, mustChange: true));
        Case("E3 Master of Evolution (OG_328) turns a 10-Cost Sea Giant into a 10-Cost minion", () =>
            Battlecry("OG_328", SeaGiant, expectCost: 10));
        Case("E4 Devolve (CFM_696) rerolls a 0-Cost Wisp into a 0-Cost minion", () =>
            Spell("CFM_696", Wisp, enemy: true, expectCost: 0, mustChange: true));
        Case("E5 Devolve (CFM_696) devolves a 20-Cost Molten Giant to the first lower Cost with a minion (12 in the legacy Wild pool)", () =>
            Spell("CFM_696", MoltenGiant, enemy: true, expectCost: -1, mustChange: true, legacy: true));

        if (!ForkRunScriptSkips.Skip("cost-transform-retail D1")) Case("D1 Evolvomancy (LOOTA_BOSS_06p) offers every friendly minion and rerolls a 12-Cost Mountain Giant into a 12-Cost minion", () =>
            DungeonRunPower("LOOTA_BOSS_06p", MountainGiant, 12, offeredOnAny: true, legacy: true));
        if (!ForkRunScriptSkips.Skip("cost-transform-retail D2")) Case("D2 Greater Evolution (LOOTA_BOSS_29p) turns a 9-Cost Ysera into a 10-Cost minion, never a 12", () =>
            DungeonRunPower("LOOTA_BOSS_29p", Ysera, 10, offeredOnAny: true));
        if (!ForkRunScriptSkips.Skip("cost-transform-retail D3")) Case("D3 A New Face (GILA_BOSS_56p) offers every friendly minion and rerolls a 12-Cost Mountain Giant into a 12-Cost minion", () =>
            DungeonRunPower("GILA_BOSS_56p", MountainGiant, 12, offeredOnAny: true, legacy: true));
        if (!ForkRunScriptSkips.Skip("cost-transform-retail D4")) Case("D4 A New Face (GILA_BOSS_56p) turns a 10-Cost Sea Giant into a 10-Cost minion", () =>
            DungeonRunPower("GILA_BOSS_56p", SeaGiant, 10, offeredOnAny: true));
        Case("D5 Evolution (DALA_Shaman_HP1) rerolls a friendly 12-Cost Mountain Giant into a 12-Cost minion", () =>
            DungeonRunPower("DALA_Shaman_HP1", MountainGiant, 12, offeredOnAny: false, legacy: true));
        if (!ForkRunScriptSkips.Skip("cost-transform-retail D6")) Case("D6 Puzzle Box (GILA_910) turns a 9-Cost Ysera into a 10-Cost minion and rerolls a Mountain Giant into a 12-Cost one", PuzzleBox);
        if (Failures.Count != 0)
            throw new Exception($"Cost-affected transforms: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS cost-affected transforms: evolve capped at 10, 11+ keeps its Cost, devolve floors at 0 and keeps devolving above 10, an empty Cost rerolls at the nearest one");
    }

    private static void Verify(bool condition, string message) => Core2026Proof.Check(condition, message);

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.Message}"); }
    }

    // legacy: the frozen Wild lists every Dungeon Run match plays with (GameConfig.RunPoolsLegacy), which hold 12-Cost minions.
    private static Game Fixture(int seed, bool legacy = false)
    {
        var g = new Game(new GameConfig { RandomSeed = seed, StartPlayer = 1, Shuffle = false, SkipMulligan = true, History = false, RunPoolsLegacy = legacy,
            Logging = false, FormatType = FormatType.FT_WILD, Player1HeroClass = CardClass.SHAMAN, Player2HeroClass = CardClass.MAGE,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList() });
        g.StartGame();
        foreach (var p in new[] { g.Player1, g.Player2 })
        {
            foreach (var c in p.HandZone.ToArray()) p.SetasideZone.Add(p.HandZone.Remove(c));
            p.BaseMana = 10;
        }
        return g;
    }

    private static bool Has(Game g, IEntity source, int cost) =>
        Cards.RandomPool(g, PoolDestination.Transform, source).TryMinionsOfCost(cost, out var bucket) && bucket.Count > 0;

    // The first Cost below 19 with a minion in this game's transform pool (Patch 32.2's devolve of a 20-Cost minion).
    private static int DevolvedMolten(Game g, IEntity source)
    {
        for (int c = 19; c >= 0; c--)
            if (Has(g, source, c)) return c;
        return -1;
    }

    // The nearest Cost to 12 with a minion in this game's transform pool, the lower one first (Patch 16.0's reroll).
    private static int NearestTwelve(Game g, IEntity source)
    {
        for (int d = 0; d <= 12; d++)
        {
            if (Has(g, source, 12 - d)) return 12 - d;
            if (Has(g, source, 12 + d)) return 12 + d;
        }
        return -1;
    }

    // Each seed: the minion on the caster's (or the enemy's) board, the spell cast, the minion's Cost read back.
    // expectCost -1: DevolvedMolten; -2: NearestTwelve.
    private static void Spell(string spell, string minion, bool enemy, int expectCost, bool mustChange, bool legacy = false)
    {
        var results = new List<string>();
        for (int seed = 1; seed <= Seeds; seed++)
        {
            var g = Fixture(seed, legacy); var p = g.Player1;
            var m = Summon(enemy ? p.Opponent : p, minion);
            var source = Play(g, p, spell);
            int expected = expectCost >= 0 ? expectCost : expectCost == -1 ? DevolvedMolten(g, source) : NearestTwelve(g, source);
            if (expectCost == -2) Verify(expected != 12 && expected >= 0, "this pool holds no 12-Cost minion (the case is the nearest-Cost reroll)");
            var after = (enemy ? p.Opponent : p).BoardZone.Single();
            Verify(after.Card.Cost == expected && after.Card.Type == CardType.MINION, $"seed {seed}: {minion} became {after.Card.Id} ({after.Card.Cost}), expected Cost {expected}");
            results.Add(after.Card.Id);
        }
        Verify(!mustChange || results.Any(id => id != minion), $"never rerolled: {string.Join(",", results)}");
    }

    private static void Battlecry(string card, string minion, int expectCost)
    {
        for (int seed = 1; seed <= Seeds; seed++)
        {
            var g = Fixture(seed); var p = g.Player1;
            var m = Summon(p, minion);
            Play(g, p, card, m);
            var after = p.BoardZone.Single(x => x.Id == m.Id);
            Verify(after.Card.Cost == expectCost, $"seed {seed}: {minion} became {after.Card.Id} ({after.Card.Cost}), expected Cost {expectCost}");
        }
    }

    // The power's own task on the minion (the boss's powers act on either board; Evolution on a friendly minion).
    private static void DungeonRunPower(string power, string minion, int expectCost, bool offeredOnAny, bool legacy = false)
    {
        var card = Cards.FromId(power);
        Verify(card != null && card.Power?.PowerTask != null, power + " is scripted");
        var results = new List<string>();
        for (int seed = 1; seed <= Seeds; seed++)
        {
            var g = Fixture(seed, legacy); var p = g.Player1;
            var m = Summon(p, minion);
            var source = Entity.FromCard(p, card, zone: p.SetasideZone);
            card.Power.PowerTask.Process(g, p, source, m);
            g.DeathProcessingAndAuraUpdate();
            var after = p.BoardZone.Single();
            Verify(after.Card.Cost == expectCost, $"seed {seed}: {minion} became {after.Card.Id} ({after.Card.Cost}), expected Cost {expectCost}");
            results.Add(after.Card.Id);
        }
        Verify(results.Any(id => id != minion), $"never rerolled: {string.Join(",", results)}");
        // Retail's play requirements (36393) name a friendly minion target and nothing else: no predicate narrows them.
        if (offeredOnAny) Verify(card.SourceTargetingPredicate == null && card.PlayRequirements.ContainsKey(PlayReq.REQ_FRIENDLY_TARGET),
            power + " offers every friendly minion (no target predicate)");
    }

    private static void PuzzleBox()
    {
        var card = Cards.FromId("GILA_910");
        Verify(card != null && card.Power?.PowerTask != null, "GILA_910 is scripted");
        var rerolled = new List<string>();
        for (int seed = 1; seed <= Seeds; seed++)
        {
            var g = Fixture(seed, legacy: true); var p = g.Player1;
            Summon(p, Ysera); Summon(p.Opponent, MountainGiant);
            var source = Entity.FromCard(p, card, zone: p.SetasideZone);
            card.Power.PowerTask.Process(g, p, source, null);
            g.DeathProcessingAndAuraUpdate();
            Verify(p.BoardZone.Single().Card.Cost == 10 && p.Opponent.BoardZone.Single().Card.Cost == 12,
                $"seed {seed}: {p.BoardZone.Single().Card.Id} ({p.BoardZone.Single().Card.Cost}), {p.Opponent.BoardZone.Single().Card.Id} ({p.Opponent.BoardZone.Single().Card.Cost})");
            rerolled.Add(p.Opponent.BoardZone.Single().Card.Id);
        }
        Verify(rerolled.Any(id => id != MountainGiant), $"the Mountain Giant never rerolled: {string.Join(",", rerolled)}");
    }
}
