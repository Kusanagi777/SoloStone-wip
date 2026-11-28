using System;
using SabberStoneCore.Model;

namespace SabberStoneCore.CardSets.Client.Sets
{
    /// <summary>
    /// Cards wave 2 (AddedCards.Wave2): what a card's definition (Standard/Wave2*CardsGen) cannot hold. These are Wild cards: they
    /// register through EffectModules' plain Register, never RegisterStandard, so StandardSets.Record (the Standard registry and the
    /// collectible stress corpus) never sees them.
    /// </summary>
    internal static class Wave2Cards
    {
        internal static void Apply(Action<int, string, Action<Card>> register)
        {
            // B1: Classic-format copies.
            register(VanEmperorCobra.DbfId, "VAN_EX1_170", VanEmperorCobra.Configure);
            register(VanMindControlTech.DbfId, "VAN_EX1_085", VanMindControlTech.Configure);
            // B2: Classic-format copies.
            register(VanPatientAssassin.DbfId, "VAN_EX1_522", VanPatientAssassin.Configure);
            register(VanShadowform.DbfId, "VAN_EX1_625", VanShadowform.Configure);
            // B6: the Dormant divers.
            register(Wave2Divers.GangplankDiver, "TSC_007", Wave2Divers.Configure);
            register(Wave2Divers.SlimescaleDiver, "TSC_013", Wave2Divers.Configure);
            register(Wave2Divers.PelicanDiver, "TSC_647", Wave2Divers.Configure);
            // B8: a Deathrattle the rows do not print.
            register(Wave2PrintedDeathrattles.Sesselie, "REV_319", Wave2PrintedDeathrattles.Configure);
            register(Wave2PrintedDeathrattles.CoreSesselie, "CORE_REV_319", Wave2PrintedDeathrattles.Configure);
        }
    }
}
