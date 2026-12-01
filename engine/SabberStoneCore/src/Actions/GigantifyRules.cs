using System;
using System.Collections.Generic;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Gigantify (cards wave 5; Whizbang's Workshop): when the card is played from the hand, its Gigantic version (a separate card row,
    /// 8 Mana, 8/8, same name, text and types, no enchantments) is added to the hand at the position the played card held, before any
    /// Battlecry or other effect (the wiki's rule; it is not a player action). A card with both Miniaturize and Gigantify gets both. A
    /// Gigantic does not Gigantify again. Called from PlayCard (through <see cref="MiniaturizeRules.OnPlay"/>).
    /// </summary>
    public static class GigantifyRules
    {
        private static readonly Dictionary<string, string> Giants = new Dictionary<string, string>(StringComparer.Ordinal);

        public static void Declare(string id, string gigantic) => Giants[id] = gigantic;

        public static string GigantOf(Card card) => card != null && Giants.TryGetValue(card.Id, out var giant) ? giant : null;

        internal static void OnPlay(Controller controller, IPlayable played, int handPosition)
        {
            if (Giants.TryGetValue(played.Card.Id, out var giant)) MiniaturizeRules.GiveAt(controller, Cards.FromId(giant), handPosition);
        }
    }
}
