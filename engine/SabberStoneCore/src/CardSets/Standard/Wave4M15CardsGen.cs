using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M6CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M15: Whizbang's Workshop (MIS_ and TOY_ cards; Wave4M15ACardsGen: minions and weapons, Wave4M15BCardsGen: spells and
    /// Locations; this file holds their shared pieces). Left out: Dormant cards (Dormant is wired to fixed card ids), Tradeable upgrades, deck
    /// building (Zilliax, Whizbang), spellstones, and the cards with a dynamic cost reduction or an unspecified number.
    /// </summary>
    public static class Wave4M15CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M15ACardsGen.AddAll(cards);
            Wave4M15BCardsGen.AddAll(cards);
        }

        internal static void MakeTemporary(IPlayable card)
        {
            if (card != null) TemporaryRules.Make(card);
        }

        /// <summary>Target requirements: a friendly minion of a race.</summary>
        internal static Dictionary<PlayReq, int> FriendlyRaceTarget(Race race)
        {
            var req = Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET, PlayReq.REQ_TARGET_WITH_RACE);
            req[PlayReq.REQ_TARGET_WITH_RACE] = (int)race;
            return req;
        }

        /// <summary>Draws the chosen card of a Discover from the deck (the first copy of it).</summary>
        internal static IPlayable DrawChosen(Controller controller, IPlayable chosen)
        {
            foreach (var copy in controller.DeckZone.Where(p => p.Card.IsSameCardAs(chosen.Card)).Take(1).ToArray())
            {
                int index = controller.DeckZone.ToList().IndexOf(copy);
                if (index >= 0) return Generic.Draw(controller, index);
            }
            return null;
        }

        /// <summary>Summons a minion of the hand (or deck) as the same entity.</summary>
        internal static Minion SummonFromHand(Game game, Controller controller, IEntity source, IPlayable minion, SummonSide side = SummonSide.RIGHT)
        {
            if (minion == null || minion.Zone != controller.HandZone || controller.BoardZone.IsFull) return null;
            Generic.RemoveFromZone(controller, minion);
            var stack = new TaskStack { Playables = new List<IPlayable> { minion } };
            new SummonTask(side, removeFromStack: true).Process(game, controller, source, null, stack);
            return minion as Minion;
        }

        internal static bool DeckHasNoMinions(Controller controller) => !controller.DeckZone.Any(p => p is Minion);

        internal static IEnumerable<Card> PlayedMinionCards(Game game, Controller controller) =>
            game.HistoryFacts.Query.Plays().Where(f => f.ControllerId == controller.Id && f.CardType == CardType.MINION)
                .Select(f => Cards.FromAssetId(f.DbfId)).Where(c => c != null);
    }
}
