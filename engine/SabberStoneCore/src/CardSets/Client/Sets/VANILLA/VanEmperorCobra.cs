using SabberStoneCore.Model;

namespace SabberStoneCore.CardSets.Client.Sets
{
    internal static class VanEmperorCobra
    {
        internal const int DbfId = 69874;
        internal static void Configure(Card card)
        {
            // EX1_170's Poisonous: the Classic-format row carries it as tag 1944 (no keyword), which the engine does not read.
            card.SetPrintedPoisonous(true);
        }
    }
}
