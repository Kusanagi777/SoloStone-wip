using System.Collections.Generic;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L6: the older sets' cards that earlier waves left out (Wave6L6ACardsGen, Wave6L6BCardsGen, ...).</summary>
    public static class Wave6L6CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave6L6ACardsGen.AddAll(cards);
            Wave6L6BCardsGen.AddAll(cards);
            Wave6L6CCardsGen.AddAll(cards);
        }
    }
}
