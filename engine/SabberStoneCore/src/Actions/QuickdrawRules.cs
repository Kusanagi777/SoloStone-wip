using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Quickdraw (cards wave 5; Showdown in the Badlands): a bonus effect when the card is played from the hand in the same turn
    /// it entered the hand (drawn, created, discovered, returned, stolen). Only cards that carry the keyword are tracked: on entering
    /// the hand they remember the turn (<see cref="Entered"/>); the play decides <see cref="State"/> (1 on). A spell cast by another card
    /// has no Quickdraw. Cards of the starting hand entered in turn 0 and so never have it.
    /// </summary>
    public static class QuickdrawRules
    {
        public const GameTag Entered = (GameTag)31481, State = (GameTag)31482;
        public static bool IsInternalTag(GameTag tag) => tag == Entered || tag == State;

        public static bool HasQuickdraw(Card card) => card[(GameTag)2905] == 1;

        /// <summary>HandZone.Add.</summary>
        internal static void OnHandEntry(IPlayable entity)
        {
            if (!HasQuickdraw(entity.Card)) return;
            // Cards the first player holds before turn 1 (the opening hand and mulligan replacements) count as entering on turn 1.
            var game = entity.Game;
            entity[Entered] = game.Turn == 0 && entity.Controller == game.FirstPlayer ? 1 : game.Turn;
            entity[State] = 0;
        }

        /// <summary>PlayCard, for a card played from the hand.</summary>
        internal static void OnPlay(IPlayable source, bool fromHand)
        {
            if (!HasQuickdraw(source.Card)) return;
            source[State] = fromHand && source[Entered] == source.Game.Turn ? 1 : 0;
        }

        public static bool Active(IEntity source) => source[State] == 1;
    }
}
