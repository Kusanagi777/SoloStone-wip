using SabberStoneCore.Model;

namespace SabberStoneCore.CardSets.Client.Sets
{
    internal static class VanMindControlTech
    {
        internal const int DbfId = 69840;
        internal static void Configure(Card card)
        {
            // EX1_085's hand glow (LegacyPoweredUpRules), the same condition its legacy power checks.
            card.PoweredUpWhen(LegacyPoweredUpRules.FourEnemyMinions);
        }
    }
}
