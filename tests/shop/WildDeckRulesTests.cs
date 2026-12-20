using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using EngineCard = SabberStoneCore.Model.Card;

// Wild format Task W0.2: Wild deck legality in the plugin (LocalCardCatalog.IsWildLegal, LocalShop.ValidateDeck format).
internal static class WildDeckRulesTests
{
    static int assertions;
    // A Neutral Common of the first planned pack set that is not opened (and not always Wild).
    static readonly string ClosedCard = ClosedSetCard();
    static string ClosedSetCard()
    {
        var wild = SabberStoneCore.Model.RandomPools.WildFormat.Sets;
        var set = wild.First(s => s.Pack == true && !s.Opened && !SabberStoneCore.Model.RandomPools.WildFormat.AlwaysWildSets.ContainsKey(s.SetId));
        return SabberStoneCore.Model.RandomPools.WildFormat.PackCards(set.Name).First(card => card.Rarity == Rarity.COMMON && card.Class == CardClass.NEUTRAL).Id;
    }
    static void Check(bool ok, string message) { assertions++; if (!ok) throw new Exception(message); }
    static string Refusal(Action action)
    {
        try { action(); return null; } catch (InvalidOperationException error) { return error.Message; }
    }

    // 30 Classic (EXPERT1) cards the catalogue knows, legal for the class and Wild, none of them Standard.
    static string[] ClassicDeck(CardClass cls)
    {
        var deck = new List<string>();
        foreach (var card in LocalCardCatalog.Current.Where(card => (int)card.Set == 3 && card.Collectible && LocalProfile.KnownLedgerCard(card.Id)
                && LocalCardCatalog.IsWildLegal(card) && !LocalCardCatalog.IsStandard(card) && LocalDecks.IsAllowedInDeck(card, cls))
            .OrderBy(card => card.Id, StringComparer.Ordinal))
            for (int copy = 0; copy < (card.Rarity == Rarity.LEGENDARY ? 1 : 2) && deck.Count < 30; copy++) deck.Add(card.Id);
        Check(deck.Count == 30, "enough Classic cards for a " + cls + " deck");
        return deck.ToArray();
    }

    internal static void Run()
    {
        // WildDeckAcceptsClassic
        var mage = ClassicDeck(CardClass.MAGE);
        Check(Refusal(() => LocalShop.ValidateDeck("Classic mage", "HERO_08", mage, null, true, standardOnly: false, format: LocalProfile.WildDeckFormat)) == null,
            "WildDeckAcceptsClassic: a Classic Mage deck is a valid Wild deck");
        Check(Refusal(() => LocalShop.ValidateDeck("Classic mage", "HERO_08", mage, null, true, format: null, standardOnly: true))?.StartsWith("Invalid Standard recipe deck") == true,
            "WildDeckAcceptsClassic: the same deck is not a Standard deck");
        Check(LocalCardCatalog.NonWildIds(mage).Count == 0 && LocalCardCatalog.NonStandardIds(mage).Count > 0, "WildDeckAcceptsClassic: NonWildIds empty");

        // WildDeckRefusesClosedSet: a card of a set that is not opened.
        Check(!LocalCardCatalog.IsWildLegal(Cards.FromId(ClosedCard)), "WildDeckRefusesClosedSet: " + ClosedCard + " is not Wild-legal");
        var closed = mage.Take(29).Append(ClosedCard).ToArray();
        Check(Refusal(() => LocalShop.ValidateDeck("Closed set", "HERO_08", closed, null, true, standardOnly: false, format: LocalProfile.WildDeckFormat))
            ?.StartsWith("Invalid Wild deck") == true, "WildDeckRefusesClosedSet: " + ClosedCard + " is refused");

        // WildDeckRefusesWaveCard: EX1_154 (Wrath) is a wave card of EXPERT1, which does not lift it yet. A Druid deck, so
        // only the Wild rule refuses it.
        Check(!LocalCardCatalog.IsWildLegal(Cards.FromId("EX1_154")), "WildDeckRefusesWaveCard: EX1_154 is not Wild-legal");
        var druid = ClassicDeck(CardClass.DRUID);
        Check(Refusal(() => LocalShop.ValidateDeck("Classic druid", "HERO_06", druid, null, true, standardOnly: false, format: LocalProfile.WildDeckFormat)) == null,
            "WildDeckRefusesWaveCard: the Classic Druid deck is valid");
        var wave = druid.Take(29).Append("EX1_154").ToArray();
        Check(Refusal(() => LocalShop.ValidateDeck("Wave card", "HERO_06", wave, null, true, standardOnly: false, format: LocalProfile.WildDeckFormat))
            ?.StartsWith("Invalid Wild deck") == true, "WildDeckRefusesWaveCard: EX1_154 is refused");

        // NonWildIds: in deck order, each id once; unknown ids count as not Wild.
        Check(LocalCardCatalog.NonWildIds(new[] { ClosedCard, mage[0], "EX1_154", ClosedCard, "NO_SUCH_CARD", "EX1_614", "EX1_154" })
            .SequenceEqual(new[] { ClosedCard, "EX1_154", "NO_SUCH_CARD", "EX1_614" }), "NonWildIds: deck order, each id once");
        Check(LocalCardCatalog.NonWildIds(null).Count == 0, "NonWildIds: null is empty");

        // StandardDeckUnchanged: every shipped recipe validates as before, with or without the format argument.
        var library = RecipeLibrary.LoadText(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "recipes-v1.json")));
        Check(library.Validate().Count == 0, "StandardDeckUnchanged: the recipe library validates");
        int recipes = 0;
        var refused = new List<string>();
        foreach (var recipe in library.Recipes)
        {
            var cards = recipe.Cards.SelectMany(row => Enumerable.Repeat(row.Id, row.Count)).ToArray();
            var boards = recipe.Sideboards.Select(board => new LocalSideboard { Source = board.Owner,
                Cards = board.Cards.SelectMany(row => Enumerable.Repeat(row.Id, row.Count)).ToList() }).ToList();
            string standard = Refusal(() => LocalShop.ValidateDeck(recipe.Name, recipe.Hero, cards, boards, true));
            Check(standard == Refusal(() => LocalShop.ValidateDeck(recipe.Name, recipe.Hero, cards, boards, true, format: null))
                && standard == Refusal(() => LocalShop.ValidateDeck(recipe.Name, recipe.Hero, cards, boards, true, format: LocalProfile.StandardFormat)),
                "StandardDeckUnchanged: the format argument does not change a Standard result: " + recipe.Id);
            if (standard != null) refused.Add(recipe.Id);
            recipes++;
        }
        // The recipes ValidateDeck refused before the format argument existed (the shop sells recipes through RecipeLibrary's
        // own checks, not this direct call). Pinned on this commit from the unchanged default path.
        // Upstream 0.7.0's Classic and Wild recipes (classic-*, wild-*) are refused on this Standard path by design.
        refused.RemoveAll(id => id.StartsWith("classic-", StringComparison.Ordinal) || id.StartsWith("wild-", StringComparison.Ordinal));
        Check(string.Join(",", refused) == "herald-death-knight,tripwire-hunter,dragon-hunter,pure-paladin,medivh-imbue-priest,"
            + "aya-coin-rogue,sneaky-herald-rogue,rafaam-warlock,raza-demon-hunter,spell-demon-hunter,azshara-druid,companion-hunter,"
            + "deios-mother-hunter,azalina-thief-priest,two-bit-rogue,stealth-burn-rogue,ysera-fatigue-rogue,herald-shaman,"
            + "masochist-shaman,elemental-aggro-shaman,logosh-warrior", "StandardDeckUnchanged: ValidateDeck refuses the same recipes: " + string.Join(",", refused));
        CopyLimitAcrossPrintings();
        Console.WriteLine($"PASS {assertions} Wild deck rule checks ({recipes} recipes)");
    }

    // CopyLimitAcrossPrintings (Wild C2): a Core reprint and its original, and a Caverns of Time (WONDERS) reprint and its
    // original, count toward one limit (hearthstone.wiki.gg Core_set and Caverns_of_Time, "Notes").
    static void CopyLimitAcrossPrintings()
    {
        Check(LocalCardCatalog.IsWildLegalId("CS2_029") && LocalCardCatalog.IsWildLegalId("CORE_CS2_029"), "CopyLimitAcrossPrintings: both Fireballs are Wild-legal");
        Check(LocalCardCatalog.WithinCopyLimits(new[] { "CORE_CS2_029", "CS2_029" }), "CopyLimitAcrossPrintings: one Core and one original Fireball");
        Check(!LocalCardCatalog.WithinCopyLimits(new[] { "CORE_CS2_029", "CORE_CS2_029", "CS2_029" }), "CopyLimitAcrossPrintings: three Fireballs across printings");
        Check(!LocalCardCatalog.WithinCopyLimits(new[] { "CS2_029", "CORE_CS2_029", "CS2_029" }), "CopyLimitAcrossPrintings: three Fireballs, original first");
        Check(!LocalCardCatalog.WithinCopyLimits(new[] { "CORE_EX1_559", "EX1_559" }), "CopyLimitAcrossPrintings: one Antonidas across printings");
        // The Caverns of Time reprints share the original's key; the Core reprint of one shares it too.
        Check(LocalCardCatalog.WildCopyKey("WON_341") == LocalCardCatalog.WildCopyKey("AT_001"), "CopyLimitAcrossPrintings: WON_341 is Flame Lance");
        Check(new[] { "CFM_325", "WON_351", "CORE_WON_351" }.Select(LocalCardCatalog.WildCopyKey).Distinct().Count() == 1,
            "CopyLimitAcrossPrintings: Small-Time Buccaneer's three printings share one key");
        // Only Wild-legal ids are joined: WONDERS is not opened, so its reprint and a TGT card are not counted together yet.
        Check(!LocalCardCatalog.IsWildLegalId("WON_341") && LocalCardCatalog.WithinCopyLimits(new[] { "AT_001", "AT_001", "WON_341" }),
            "CopyLimitAcrossPrintings: closed sets are not joined");
        // Standard groups exactly as before.
        var standard = Cards.All.Where(card => card.Collectible && card.Implemented && LocalCardCatalog.IsStandard(card)).Select(card => card.Id).ToArray();
        string Partition(Func<string, string> key) => string.Join(";", standard.GroupBy(key, StringComparer.Ordinal)
            .Select(group => string.Join(",", group.OrderBy(id => id, StringComparer.Ordinal))).OrderBy(text => text, StringComparer.Ordinal));
        Check(standard.Length > 1000 && Partition(LocalCardCatalog.CopyGroup) == Partition(LocalCardCatalog.WildCopyKey),
            "CopyLimitAcrossPrintings: Standard cards group as CopyGroup does");
    }
}
