using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;

// Standard rewind in the plugin (plugin/LocalCardCatalog.cs StandardRewind): the setting cycle, deck legality at a point and
// Off, which matches pass a point, and the AI's deck restricted to cards legal at the point. The data and the engine side:
// tests/engine-proof RewindFormatProof (--rewind-only).
internal static class StandardRewindTests
{
    private static void Check(bool value, string message) { if (!value) throw new Exception("StandardRewind: " + message); }

    public static void Run()
    {
        try
        {
            var ids = StandardRewind.PointIds;
            Check(ids.Count > 40, "points " + ids.Count);
            string first = ids[0], last = ids[ids.Count - 1];

            // The setting: unknown values are Off; the cycle runs Off, every point, Off, both ways.
            Check(StandardRewind.Normalize("Off") == null && StandardRewind.Normalize("1999-01-01") == null
                && StandardRewind.Normalize(" " + first + " ") == first, "normalize");
            Check(StandardRewind.Next(StandardRewind.Off) == first && StandardRewind.Next(first) == ids[1]
                && StandardRewind.Next(last) == StandardRewind.Off, "next forward");
            Check(StandardRewind.Next(StandardRewind.Off, true) == last && StandardRewind.Next(first, true) == StandardRewind.Off
                && StandardRewind.Next("garbage") == first, "next backward");
            Check(StandardRewind.Label("Off") == "Standard Rewind: Off"
                && StandardRewind.Label(first) == "Standard Rewind: " + RewindFormat.Find(first).Label, "label");

            // Off: deck legality is today's Standard and no match gets a point.
            StandardRewind.Apply(StandardRewind.Off);
            Check(RewindFormat.Current == null && StandardRewind.CurrentLabel == StandardRewind.Off, "off");
            var today = Cards.All.Where(c => c.Collectible && c.Class == CardClass.MAGE && c.Type != CardType.HERO
                && c.Rarity != Rarity.LEGENDARY && LocalCardCatalog.IsStandard(c)
                && !SabberStoneCore.Actions.DeckbuildingRules.HasSideboard(c.Id)).OrderBy(c => c.Id, StringComparer.Ordinal).ToList();
            Check(today.Count >= 15, "today's mage cards " + today.Count);
            Check(today.All(StandardRewind.IsStandardDeckCard), "off follows today's Standard");
            Check(StandardRewind.MatchPoint(false, false, false, false, false, false) == null, "off match point");

            // A 2016 point: Fireball (Basic) is legal; today's mage cards (all from sets after 2016) are not.
            int version = StandardRewind.Version;
            StandardRewind.Apply(first);
            Check(StandardRewind.CurrentId == first && StandardRewind.Version == version + 1, "apply bumps version");
            StandardRewind.Apply(first);
            Check(StandardRewind.Version == version + 1, "same point keeps version");
            Check(StandardRewind.IsStandardDeckCardId("CS2_029"), "Fireball legal at " + first);
            Check(!StandardRewind.IsSetStandardNow(1980) && StandardRewind.IsSetStandardNow(3), "set legality at " + first);
            var modern = today.Where(c => !StandardRewind.IsStandardDeckCard(c)).ToList();
            Check(modern.Count >= 15, "modern cards illegal at " + first + ": " + modern.Count);
            var deck = modern.Take(15).SelectMany(c => new[] { c.Id, c.Id }).ToList();
            var refused = LocalCardCatalog.NonStandardDeckIds(deck.Concat(new[] { "CS2_029" }));
            Check(refused.Count == 15 && !refused.Contains("CS2_029"), "non-standard deck ids " + refused.Count);
            Check(!StandardRewind.DeckLegal(deck) && StandardRewind.DeckLegal(new[] { "CS2_029", "CS2_029" }), "deck legal");

            // Which matches pass the point.
            Check(StandardRewind.MatchPoint(false, false, false, false, false, false) == first, "ordinary match point");
            Check(StandardRewind.MatchPoint(true, false, false, false, false, false) == null
                && StandardRewind.MatchPoint(false, true, false, false, false, false) == null
                && StandardRewind.MatchPoint(false, false, true, false, false, false) == null
                && StandardRewind.MatchPoint(false, false, false, true, false, false) == null
                && StandardRewind.MatchPoint(false, false, false, false, true, false) == null
                && StandardRewind.MatchPoint(false, false, false, false, false, true) == null, "excluded matches");

            // The AI's deck: every card legal, 30 cards, the legal card kept, copy rules held, the same seed the same deck.
            var mixed = new List<string>(deck.Take(28)) { "CS2_029", "CS2_029" };
            var a = StandardRewind.RestrictDeck(mixed, CardClass.MAGE, 1234, out int replaced);
            var b = StandardRewind.RestrictDeck(mixed, CardClass.MAGE, 1234, out _);
            Check(a.Count == 30 && replaced == 28, "restricted size " + a.Count + " replaced " + replaced);
            Check(a.SequenceEqual(b), "restrict deterministic");
            Check(a[28] == "CS2_029" && a[29] == "CS2_029", "legal cards kept");
            Check(a.All(StandardRewind.IsStandardDeckCardId), "every restricted card legal");
            foreach (var group in a.Select(Cards.FromId).GroupBy(c => c.Identity))
                Check(group.Count() <= (group.First().Rarity == Rarity.LEGENDARY ? 1 : 2), "copy limit " + group.First().Id);
            Check(a.Select(Cards.FromId).All(c => SabberStoneCore.Actions.CardClassRules.IsAllowedInDeck(c, CardClass.MAGE)),
                "class rules");
            var untouched = StandardRewind.RestrictDeck(new[] { "CS2_029", "CS2_029" }, CardClass.MAGE, 1, out int none);
            Check(none == 0 && untouched.Count == 2, "legal deck unchanged");

            // The latest point: today's mage cards are legal again.
            StandardRewind.Apply(last);
            Check(today.All(StandardRewind.IsStandardDeckCard), "latest point holds today's mage cards");

            StandardRewind.Apply(StandardRewind.Off);
            Check(StandardRewind.RestrictDeck(deck, CardClass.MAGE, 1, out int offReplaced).SequenceEqual(deck) && offReplaced == 0,
                "off leaves the deck");
            Console.WriteLine("PASS standard rewind: points=" + ids.Count + "; restricted " + replaced + " of 30 at " + first);
        }
        finally
        {
            RewindFormat.Current = null;
        }
    }
}
