using SabberStoneCore.Model;

namespace SabberStoneCore.CardSets.Client.Sets
{
    internal static class VanShadowform
    {
        internal const int DbfId = 70062;
        internal static void Configure(Card card)
        {
            // EX1_625's hand glow (LegacyPoweredUpRules), the same condition its legacy power checks.
            card.PoweredUpWhen(LegacyPoweredUpRules.InShadowform);
        }
    }
}
