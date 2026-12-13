using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// What a Trade triggers (cards wave 4, batch M5, United in Stormwind). "After you Trade this" effects are keyed on the card id of
    /// the traded card; the traded card is already shuffled into the deck and its replacement drawn when they run. A card that takes the
    /// replacement draw over (Auctioneer Jaxon) is asked first.
    /// </summary>
    public static class TradeRules
    {
        private static readonly Dictionary<string, Action<Controller, IPlayable>> AfterTrade = new Dictionary<string, Action<Controller, IPlayable>>();

        /// <summary>Declares the effect of "After you Trade this" for a card id.</summary>
        public static void Declare(string cardId, Action<Controller, IPlayable> effect) => AfterTrade[cardId] = effect;

        /// <summary>The card in the deck's place of Auctioneer Jaxon: the hook that may offer a Discover instead of the draw (true when it did).</summary>
        public static Func<Controller, IPlayable, bool> ReplaceDraw;

        internal static bool DrawReplaced(Controller controller, IPlayable traded) => ReplaceDraw != null && ReplaceDraw(controller, traded);

        internal static void Traded(Controller controller, IPlayable traded)
        {
            if (AfterTrade.TryGetValue(traded.Card.Id, out var effect)) effect(controller, traded);
        }
    }
}
