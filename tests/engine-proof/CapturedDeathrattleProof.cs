using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using static Core2026Proof;

// A copied Deathrattle (Unearthed Raptor LOE_019 / LOE_019e, Mok'Nathal Lion BT_212 / BT_212e, Seeping Oozeling LOOT_520 /
// LOOT_520e) keeps the target's printed card (Enchantment.CapturedCard) and, when it resolves, runs that card's printed
// Deathrattle (ActivateCapturedDeathrattleTask). The copiers check the target's HasDeathrattle flag, which a granted Deathrattle
// sets too: Corpse Raiser (ICC_257, "Deathrattle: Resummon this minion") on a vanilla Jade Golem makes the golem a legal Raptor
// target although its card has no Power at all. The copied Deathrattle then dereferenced the null Power and threw
// NullReferenceException (GetCapturedCardTask.cs), which ended the game: Voodoomaster Vex's Raptor on his Corpse Raiser'd Jade
// Golem in a w2 enc08 run (loot_38_vex vs GILA_600h). A captured card with no Power now takes the branch a captured card with
// a Power but no Deathrattle already took: the copy does nothing. (Retail copies the granted Deathrattle as well, so the copy
// would resummon the Raptor; the engine copies only printed Deathrattles, before and after this fix.)
internal static class CapturedDeathrattleProof
{
    private static readonly string[] Vanilla = { "CFM_712_t03", "CS2_182" }; // Jade Golem token, Chillwind Yeti
    private static readonly List<string> Failures = new();

    [GroupProof("captured-deathrattle-no-power")]
    internal static void Run()
    {
        Failures.Clear();
        foreach (string host in Vanilla)
        {
            Case($"P0 {host} has no Power", () => Check(Cards.FromId(host).Power == null, host + " Card.Power is null"));
            foreach (string copier in new[] { "LOE_019", "BT_212" })
                Case($"D1 {copier} copies Corpse Raiser'd {host}, then dies", () => CopierDies(host, copier));
            Case($"D2 Feign Death on a Raptor that copied Corpse Raiser'd {host}", () => FeignDeath(host));
            Case($"D3 the Raptor's death after CloneExact and after a snapshot round trip ({host})", () => RoundTrip(host));
            Case($"D4 Brann + Baron Rivendare (Totem of Chaos's doubling): two captures, each Deathrattle twice ({host})", () => Doubled(host));
            Case($"D5 a Faceless copy of such a Raptor dies ({host})", () => FacelessCopy(host));
            Case($"D6 Seeping Oozeling copies a deck {host} given a Deathrattle, then dies", () => Oozeling(host));
        }
        Case("C1 control: a Raptor on Harvest Golem still summons a Damaged Golem", HarvestGolem);
        if (Failures.Count != 0)
            throw new Exception($"Captured Deathrattle: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS captured deathrattle: a copied Deathrattle of a card with no Power (Corpse Raiser'd vanilla minion) does nothing on death, Feign Death, clone, snapshot, doubling, copy and Oozeling; printed Deathrattles still copy");
    }

    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, message);

    private static void Case(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Failures.Add($"{name}: {e.GetType().Name}: {e.Message} {e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}"); }
    }

    private static Game Make()
    {
        var game = new Game(new GameConfig { RandomSeed = 1, StartPlayer = 1, Shuffle = false, SkipMulligan = true,
            History = false, Logging = false, FormatType = FormatType.FT_WILD,
            Player1HeroClass = CardClass.ROGUE, Player2HeroClass = CardClass.MAGE,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList() });
        game.StartGame();
        foreach (var p in new[] { game.Player1, game.Player2 })
        {
            foreach (var card in p.HandZone.ToArray()) { p.HandZone.Remove(card); p.SetasideZone.Add(card); }
            p.BaseMana = 10;
        }
        return game;
    }

    // The board's cards as a sorted multiset (positions are not what this proof is about).
    private static string Board(Controller p) => Sorted(p.BoardZone.Select(m => m.Card.Id));
    private static string Sorted(IEnumerable<string> ids) => string.Join(",", ids.OrderBy(id => id, StringComparer.Ordinal));
    private static string Sorted(string ids) => Sorted(ids.Split(',', StringSplitOptions.RemoveEmptyEntries));

    // The host summoned, Corpse Raiser played on it, then the copier played on it (legal: the granted Deathrattle counts).
    private static (Game G, Minion Host, Minion Copier) Setup(string host, string copier)
    {
        var g = Make(); var p = g.Player1;
        var h = Summon(p, host);
        Play(g, p, "ICC_257", h);
        Check(h.HasDeathrattle, "Corpse Raiser gave the host a Deathrattle");
        var c = (Minion)Play(g, p, copier, h);
        Check(Board(p) == Sorted($"{host},ICC_257,{copier}"), "board after the Battlecry: " + Board(p));
        return (g, h, c);
    }

    private static void Settled(Game g, Minion copier, string board)
    {
        Check(g.State == State.RUNNING, "the game is still running: " + g.State);
        Check(copier.Zone?.Type == Zone.GRAVEYARD, "the copier is in the graveyard: " + copier.Zone?.Type);
        Check(Board(g.Player1) == Sorted(board), $"board {Board(g.Player1)}, expected {board}");
    }

    private static void CopierDies(string host, string copier)
    {
        var (g, _, c) = Setup(host, copier);
        Kill(g, c);
        Settled(g, c, $"{host},ICC_257");
    }

    private static void FeignDeath(string host)
    {
        var (g, _, raptor) = Setup(host, "LOE_019");
        Play(g, g.Player1, "GVG_026");
        Check(g.State == State.RUNNING, "the game is still running: " + g.State);
        Check(raptor.Zone?.Type == Zone.PLAY, "the Raptor is still in play");
        // The host's own granted Resummon resolves (a copy of the host); the Raptor's copy of it does nothing.
        Check(Board(g.Player1) == Sorted($"{host},ICC_257,LOE_019,{host}"), "board after Feign Death: " + Board(g.Player1));
    }

    private static void RoundTrip(string host)
    {
        var (g, _, raptor) = Setup(host, "LOE_019");
        var clone = g.CloneExact();
        var loaded = Game.LoadSnapshot(g.SaveSnapshot());
        foreach (var copy in new[] { clone, loaded })
        {
            var r = (Minion)copy.IdEntityDic[raptor.Id];
            Kill(copy, r);
            Settled(copy, r, $"{host},ICC_257");
        }
    }

    private static void Doubled(string host)
    {
        var g = Make(); var p = g.Player1;
        Summon(p, "LOE_077"); Summon(p, "FP1_031");
        var h = Summon(p, host);
        Play(g, p, "ICC_257", h);
        var raptor = (Minion)Play(g, p, "LOE_019", h);
        Check((raptor.AppliedEnchantments ?? new()).Count(e => e.Card.Id == "LOE_019e" && e.CapturedCard?.Id == host) == 2,
            "two LOE_019e capture the host, as on the enc08 board");
        Kill(g, raptor);
        Settled(g, raptor, $"LOE_077,FP1_031,{host},ICC_257");
    }

    private static void FacelessCopy(string host)
    {
        var (g, _, raptor) = Setup(host, "LOE_019");
        var copy = (Minion)Play(g, g.Player1, "EX1_564", raptor);
        Check(copy.Card.Id == "LOE_019" && (copy.AppliedEnchantments ?? new()).Any(e => e.Card.Id == "LOE_019e" && e.CapturedCard?.Id == host),
            "the Faceless copy carries the capture");
        Kill(g, copy);
        Settled(g, copy, $"{host},ICC_257,LOE_019");
    }

    private static void Oozeling(string host)
    {
        var g = Make(); var p = g.Player1;
        foreach (var card in p.DeckZone.ToArray()) { p.DeckZone.Remove(card); p.SetasideZone.Add(card); }
        var deckHost = Entity.FromCard(p, Cards.FromId(host), null, p.DeckZone);
        Generic.AddEnchantmentBlock(g, Cards.FromId("ICC_257e"), p.Hero, deckHost);
        Check(deckHost.HasDeathrattle, "the deck host has a granted Deathrattle");
        var ooze = (Minion)Play(g, p, "LOOT_520");
        Check((ooze.AppliedEnchantments ?? new()).Any(e => e.Card.Id == "LOOT_520e" && e.CapturedCard?.Id == host), "the Oozeling captured the host");
        Kill(g, ooze);
        Settled(g, ooze, "");
    }

    private static void HarvestGolem()
    {
        var g = Make(); var p = g.Player1;
        var golem = Summon(p, "EX1_556");
        var raptor = (Minion)Play(g, p, "LOE_019", golem);
        Kill(g, raptor);
        Settled(g, raptor, "EX1_556,skele21");
    }
}
