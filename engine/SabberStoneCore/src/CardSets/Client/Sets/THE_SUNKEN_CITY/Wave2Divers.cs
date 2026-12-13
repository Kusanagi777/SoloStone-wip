using SabberStoneCore.Actions;
using SabberStoneCore.Model;

namespace SabberStoneCore.CardSets.Client.Sets
{
    /// <summary>
    /// Cards wave 2, batch B6: the Sunken City divers (TSC_007, TSC_013, TSC_647), Dormant for 1 turn. Their definitions are empty
    /// (Standard/Wave2SunkenCityCardsGen); the Dormant definition is set here so that EffectModules validates it. 254477 exports a
    /// condition row only for Pelican Diver (TSC_647e: DORMANT_AWAKEN_CONDITION_ENCHANT, tag 451 = 1); the other two borrow it, as
    /// the owner approved: the engine's behaviour is the same.
    /// </summary>
    internal static class Wave2Divers
    {
        internal const int GangplankDiver = 71695, SlimescaleDiver = 71729, PelicanDiver = 72938;
        internal const string Condition = "TSC_647e";

        // TIME_046 (CyborgPatriarch)'s Dormant definition with 1 turn.
        internal static void Configure(Card card) => card.Dormant = new DormantDefinition(1, Condition);
    }
}
