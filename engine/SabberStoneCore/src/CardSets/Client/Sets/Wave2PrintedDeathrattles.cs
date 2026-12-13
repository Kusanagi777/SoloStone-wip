using SabberStoneCore.Model;

namespace SabberStoneCore.CardSets.Client.Sets
{
    /// <summary>
    /// Cards wave 2, B8: Sesselie of the Fae Court (REV_319) and its hidden Core copy (CORE_REV_319, a reprint row) have a Deathrattle
    /// (Wave2NathriaCardsGen), but both rows name it only as a referenced tag, with no DEATHRATTLE tag, so the engine would never run
    /// it (Minion.HasDeathrattle reads the printed flag). As for TIME_TRAVEL's Broxigar demons, the flag is printed here; a reprint
    /// row's behaviour (Reprints.ApplyAdded) does not carry it.
    /// </summary>
    internal static class Wave2PrintedDeathrattles
    {
        internal const int Sesselie = 78383, CoreSesselie = 118083;
        internal static void Configure(Card card) => card.SetPrintedDeathrattle();
    }
}
