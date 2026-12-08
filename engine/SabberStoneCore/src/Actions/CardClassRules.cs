using SabberStoneCore.Enums;
using SabberStoneCore.Model;

namespace SabberStoneCore.Actions
{
    /// <summary>Printed deck membership, including modern class masks and historical faction groups.</summary>
    public static class CardClassRules
    {
        /// <summary>
        /// "From another class": a class card of a class other than <paramref name="heroClass"/>. Neutral cards (and cards
        /// with no class) are of no class. Every card's "from another class" check uses this one predicate.
        /// </summary>
        public static bool FromAnotherClass(Card card, CardClass heroClass) =>
            card != null && card.Class != CardClass.NEUTRAL && card.Class != CardClass.INVALID && card.Class != heroClass;

        public static bool IsAllowedInDeck(Card card, CardClass heroClass)
        {
            if (card == null) return false;
            int mask = card[GameTag.MULTIPLE_CLASSES];
            int value = (int)heroClass;
            if (mask != 0) return value > 0 && value <= 32 && (mask & (1 << (value - 1))) != 0;
            switch ((MultiClassGroup)card.MultiClassGroup)
            {
                case MultiClassGroup.GRIMY_GOONS:
                    return heroClass == CardClass.HUNTER || heroClass == CardClass.PALADIN || heroClass == CardClass.WARRIOR;
                case MultiClassGroup.JADE_LOTUS:
                    return heroClass == CardClass.DRUID || heroClass == CardClass.ROGUE || heroClass == CardClass.SHAMAN;
                case MultiClassGroup.KABAL:
                    return heroClass == CardClass.MAGE || heroClass == CardClass.PRIEST || heroClass == CardClass.WARLOCK;
                default: return card.Class == heroClass || card.Class == CardClass.NEUTRAL;
            }
        }
    }
}
