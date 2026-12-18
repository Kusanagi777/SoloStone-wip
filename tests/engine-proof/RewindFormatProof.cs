using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.RandomPools;

/// <summary>Standard rewind (data/formats/rewind-v1.json, RewindFormat): legality at past points, the rewind random pool in
/// a real game, era numbers on deck, played and generated cards, and nothing changed without a point.</summary>
internal static class RewindFormatProof
{
    internal static void Run()
    {
        Data();
        Legality();
        Pool();
        EraStats();
        NoPoint();
        Console.WriteLine($"rewind: points={RewindFormat.Points.Count}; era={RewindFormat.EraEntries.Count}; skippedEraGroups={RewindFormat.SkippedEraGroups}; PASS");
    }

    private static void C(bool condition, string message) => Core2026Proof.Check(condition, message);
    private static RewindFormat.Point P(string id) => RewindFormat.Find(id) ?? throw new Exception("no point " + id);
    private static bool Legal(string cardId, string point) => RewindFormat.IsLegal(Cards.FromId(cardId), point);
    private static Card ByName(string name, Func<Card, bool> where = null) => Cards.All
        .Where(c => c.Collectible && c.Name == name && !c.Id.StartsWith("VAN_", StringComparison.Ordinal) && (where == null || where(c)))
        .OrderBy(c => c.Id, StringComparer.Ordinal).First();

    private static void Data()
    {
        var points = RewindFormat.Points;
        C(points.Count >= 50, "at least 50 rewind points");
        C(points.First().Date == "2016-04-26" && points.Last().Date == "2026-10-20", "points run from 2016-04-26 to 2026-10-20");
        C(points.Select(p => p.Id).Distinct().Count() == points.Count, "point ids unique");
        C(P("2019-04-09").Label == "2019 Rise of Shadows", "2019 Rise of Shadows label");
        C(P("2022-04-12").Core == "2022-hydra" && P("2020-11-17").Core == "classic" && P("2026-10-20").Core == "current", "core kinds");
        C(RewindFormat.EraEntries.Count > 500, "era entries loaded");
    }

    private static void Legality()
    {
        // 2016 Kraken: Old Gods legal, Naxxramas and GvG not; Classic and Basic legal, Hall of Fame cards still Classic.
        var og = Cards.All.First(c => c.Collectible && (int)c.Set == 21 && c.Implemented);
        C(RewindFormat.IsLegal(og, P("2016-04-26")), "2016: an Old Gods card is legal");
        C(!Legal("FP1_001", "2016-04-26"), "2016: Zombie Chow (Naxxramas) is not legal");
        C(!Cards.All.Any(c => (int)c.Set == 13 && RewindFormat.IsLegal(c, P("2016-04-26"))), "2016: no GvG card is legal");
        C(Legal("CS2_182", "2016-04-26"), "2016: Chillwind Yeti (Basic) is legal");
        // A Fabled companion goes with its Fabled card (deck legality), and never joins the point's random pool.
        C(Legal("TIME_009t1", "2025-11-04") && Legal("TIME_009", "2025-11-04") && !Legal("TIME_009t1", "2025-09-02"),
            "Fabled companion TIME_009t1 legal with TIME_009 (2025-11-04), not before");
        C(RewindFormat.LegalCards(P("2025-11-04")).All(c => c.Collectible), "rewind pools hold collectible cards only");
        C(Legal("EX1_016", "2016-04-26") && !Legal("EX1_016", "2017-04-06"), "Sylvanas: Classic in 2016, Hall of Fame from 2017");
        C(!Legal("CS2_182", "2022-04-12") || ByName("Chillwind Yeti").Identity == Cards.FromId("CS2_182").Identity,
            "Basic printing outside the Core only by identity");
        C(!Cards.All.Any(c => (int)c.Set == 1994 && RewindFormat.IsLegal(c, P("2016-04-26"))), "2016: no Black Empire card");
        C(!Cards.All.Any(c => c.Class == CardClass.DEMONHUNTER && RewindFormat.IsLegal(c, P("2019-12-10"))), "no Demon Hunter card before 2020");

        // 2019 Rise of Shadows: the Hall of Fame cards of that day are out; Witchwood stays, Un'Goro rotated.
        foreach (var id in new[] { "EX1_310", "EX1_161", "EX1_349", "EX1_284", "EX1_620" })
            C(!Legal(id, "2019-04-09"), "2019 Rise of Shadows: Hall of Fame card " + id + " is not legal");
        C(Legal("GIL_692", "2018-04-12") && !Legal("GIL_692", "2019-04-09"), "Genn Greymane: Witchwood in 2018, Hall of Fame in 2019");
        C(Legal("EX1_310", "2018-12-04"), "Doomguard is Classic before 2019-04-09");
        C(Cards.All.Any(c => (int)c.Set == 1130 && RewindFormat.IsLegal(c, P("2019-04-09"))), "2019: Rise of Shadows legal");
        C(!Cards.All.Any(c => (int)c.Set == 27 && RewindFormat.IsLegal(c, P("2019-04-09"))), "2019: Un'Goro rotated");
        C(!Legal("EX1_183", "2019-04-09") && Legal("EX1_183", "2019-08-06"), "a Classic card added 2019-07-01 is legal only from then");
        C(Legal("EX1_116", "2020-01-21") && !Legal("EX1_116", "2020-04-07"), "Leeroy Jenkins: Classic until 2020-04-07");

        // 2022: that year's Core (Hydra), not 2021's; Death Knight from 2022-12-06; mini-sets from their own date.
        var seaGiant = ByName("Sea Giant");
        var cogmaster = ByName("Cogmaster");
        C(RewindFormat.IsLegal(seaGiant, P("2022-04-12")) && !RewindFormat.IsLegal(seaGiant, P("2021-03-30")), "Sea Giant: Core 2022, not Core 2021");
        C(RewindFormat.IsLegal(cogmaster, P("2021-03-30")) && !RewindFormat.IsLegal(cogmaster, P("2022-04-12")), "Cogmaster: Core 2021, not Core 2022");
        var dk = Cards.All.First(c => c.Collectible && c.Class == CardClass.DEATHKNIGHT && (int)c.Set == 1869 && c.Implemented);
        C(!RewindFormat.IsLegal(dk, P("2022-08-02")) && RewindFormat.IsLegal(dk, P("2022-12-06")), "Death Knight cards from 2022-12-06");
        C(!Legal("ONY_001", "2021-12-07") && Legal("ONY_001", "2022-02-15"), "Onyxia's Lair cards from 2022-02-15");
        var av = Cards.All.First(c => c.Collectible && (int)c.Set == 1626 && c[(GameTag)1824] == 0 && c.Implemented);
        C(RewindFormat.IsLegal(av, P("2021-12-07")), "Alterac Valley main set legal on its day");
        C(!Legal("VAN_EX1_016", "2016-04-26"), "Classic-format VAN_ copies never legal");

        // The newest point against today's Standard: report the difference (the core is CORE_MODERN plus identities).
        var latest = P("2026-10-20");
        var policy = OfflinePoolPolicy.Load();
        var deck = Cards.All.Where(c => c.Collectible && c.Implemented && !c.Id.StartsWith("VAN_")).ToArray();
        int onlyRewind = deck.Count(c => RewindFormat.IsLegal(c, latest) && !policy.IsStandard(c));
        int onlyToday = deck.Count(c => !RewindFormat.IsLegal(c, latest) && policy.IsStandard(c) && WildFormat.DeckCard(c));
        Console.WriteLine($"rewind: latest point vs today's Standard: {onlyRewind} only at the point, {onlyToday} only today");
        if (Environment.GetEnvironmentVariable("REWIND_DIFF") == "1")
        {
            foreach (var c in deck.Where(c => !RewindFormat.IsLegal(c, latest) && policy.IsStandard(c) && WildFormat.DeckCard(c))) Console.WriteLine("  today only " + c.Id + " set " + (int)c.Set + " " + c.Name);
            foreach (var g in deck.Where(c => RewindFormat.IsLegal(c, latest) && !policy.IsStandard(c)).GroupBy(c => (int)c.Set)) Console.WriteLine("  point only set " + g.Key + ": " + g.Count() + " e.g. " + g.First().Id);
        }
        foreach (var p in RewindFormat.Points)
            C(RewindFormat.LegalCards(p).Count > 200, p.Id + " has a card pool");
    }

    private static Game NewGame(string point, int seed = 1, CardClass cls = CardClass.MAGE, List<Card> deck = null)
    {
        var game = new Game(new GameConfig { RandomSeed = seed, StartPlayer = 1, Shuffle = false, SkipMulligan = true, History = true,
            Logging = false, FormatType = FormatType.FT_WILD, Player1HeroClass = cls, Player2HeroClass = cls, RewindPoint = point,
            Player1Deck = deck ?? Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList() });
        game.StartGame();
        foreach (var p in new[] { game.Player1, game.Player2 })
        {
            foreach (var card in p.HandZone.ToArray()) { p.HandZone.Remove(card); p.SetasideZone.Add(card); }
            p.BaseMana = 10;
        }
        return game;
    }

    private static void Pool()
    {
        var point = P("2016-12-01");
        var game = NewGame(point.Id);
        C(game.RewindPoint == point.Id && game.PoolFormat == GenerationFormat.Standard, "the game carries its point");
        var pool = MatchRandomPool.For(game);
        C(!pool.Legacy && pool.All.Count > 300, "a rewind pool");
        C(pool.All.All(c => RewindFormat.IsLegal(c, point)), "every generatable card is legal at 2016-12-01");
        C(pool.All.Any(c => (int)c.Set == 25) && !pool.All.Any(c => (int)c.Set == 1994 || (int)c.Set == 13), "Gadgetzan in, Black Empire and GvG out");
        var today = MatchRandomPool.For(NewGame(null));
        C(!ReferenceEquals(today, pool) && today.All.Any(c => (int)c.Set == 1994), "a game without a point keeps today's pool");
        var mageSpells = OfflineCardPools.Candidates(game, CardClass.MAGE,
            new OfflinePoolFilter(PoolScope.Standard, PoolClassMode.ControllerAndNeutral, type: CardType.SPELL), 0);
        C(mageSpells.Count > 10 && mageSpells.All(c => RewindFormat.IsLegal(c, point)), "OfflineCardPools candidates follow the point");
        // A real generating card: Babbling Book (KARA) adds a random Mage spell, ten games.
        for (int seed = 1; seed <= 10; seed++)
        {
            var g = NewGame(point.Id, seed);
            var p = g.Player1;
            Wave2Play.Play(g, p, "KAR_009");
            var got = p.HandZone.ToArray();
            C(got.Length == 1 && RewindFormat.IsLegal(Cards.FromId(got[0].Card.Id), point), $"seed {seed}: Babbling Book's spell {got[0].Card.Id} is legal at the point");
        }
    }

    private static void EraStats()
    {
        // A research number: the first collectible minion whose era value differs at a point where it is legal.
        RewindFormat.Point at = null; Card card = null; GameTag tag = GameTag.COST; int value = 0;
        foreach (var e in RewindFormat.EraEntries.Where(e => e.Source == "research"))
        {
            var c = Cards.FromId(e.CardId);
            if (c.Type != CardType.MINION || !c.Collectible || !c.Implemented) continue;
            var p = RewindFormat.Points.LastOrDefault(x => string.CompareOrdinal(x.Date, e.Date) < 0 && RewindFormat.IsLegal(c, x));
            if (p == null) continue;
            int? v = RewindFormat.EraValue(c, e.Tag, p);
            if (v == null || v == c.Tags.GetValueOrDefault(e.Tag)) continue;
            at = p; card = c; tag = e.Tag; value = v.Value;
            break;
        }
        C(card != null, "found a rewound minion");
        int Of(IPlayable x) => tag == GameTag.COST ? x.Cost : tag == GameTag.ATK ? ((Minion)x).AttackDamage : ((Minion)x).Health;
        var game = NewGame(at.Id, deck: Enumerable.Repeat(card, 30).ToList());
        var drawn = Generic.Draw(game.Player1);
        C(drawn.Card.Id == card.Id && Of(drawn) == value, $"{card.Id} drawn from the deck at {at.Id}: {tag} {value}");
        var held = Core2026Proof.Add(game.Player1, card.Id);
        C(Of(held) == value, $"{card.Id} added to the hand: {tag} {value}");
        var summoned = Core2026Proof.Summon(game.Player1, card.Id);
        C(Of(summoned) == value, $"{card.Id} summoned: {tag} {value}");
        var clone = game.CloneExact();
        C(Of((IPlayable)clone.IdEntityDic[summoned.Id]) == value, "a search clone keeps the era number");
        C(!ReferenceEquals(summoned.Card, Cards.FromId(card.Id)) && summoned.Card.Id == card.Id, "an era printing of the same id");
        var loaded = Game.LoadSnapshot(game.SaveSnapshot());
        C(loaded.RewindPoint == at.Id && Of((IPlayable)loaded.IdEntityDic[summoned.Id]) == value, "a saved and loaded snapshot keeps the point and the era number");
        Console.WriteLine($"rewind: era check {card.Id} {tag} {value} at {at.Id} (today {card.Tags.GetValueOrDefault(tag)})");

        // A generated token with a retail number: Elder Word: Manifest (BE_222) summons Voidwing (BE_222t), 5/5 in 37.0, 3/4 since 37.0.2.
        var latest = P("2026-10-20");
        var g = NewGame(latest.Id, cls: CardClass.PRIEST);
        Wave2Play.Play(g, g.Player1, "BE_222");
        var wing = g.Player1.BoardZone.FirstOrDefault(m => m.Card.Id == "BE_222t");
        C(wing != null && wing.AttackDamage == 5 && wing.Health == 5 && wing.Cost == 5, "Voidwing summoned at 2026-10-20 is 5/5 for 5");
        var now = NewGame(null, cls: CardClass.PRIEST);
        Wave2Play.Play(now, now.Player1, "BE_222");
        var nowWing = now.Player1.BoardZone.FirstOrDefault(m => m.Card.Id == "BE_222t");
        C(nowWing != null && nowWing.AttackDamage == 3 && nowWing.Health == 4, "Voidwing without a point is 3/4");
        C(Core2026Proof.Add(g.Player1, "TIME_030").Cost == 5 && Core2026Proof.Add(now.Player1, "TIME_030").Cost == 7, "TIME_030 costs 5 at the point, 7 today");
    }

    private static void NoPoint()
    {
        var a = NewGame(null);
        var b = NewGame(null, seed: 2);
        C(a.RewindPoint == null && ReferenceEquals(MatchRandomPool.For(a), MatchRandomPool.For(b)), "games without a point share today's pool");
        var yeti = Core2026Proof.Summon(a.Player1, "BE_222t");
        C(ReferenceEquals(yeti.Card, Cards.FromId("BE_222t")), "no point: the registry card itself");
        C(RewindFormat.ForGame(a, Cards.FromId("BE_222t")) == Cards.FromId("BE_222t"), "no point: ForGame returns the card");
        RewindFormat.Current = null;
        C(RewindFormat.IsLegalNow(Cards.FromId("CS2_182")) == null, "no current point: today's rule");
    }
}
