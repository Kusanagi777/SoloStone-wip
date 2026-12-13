using System;
using System.Linq;
using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Dredge: look at the bottom 3 cards of the deck (fewer when the deck has fewer; none: nothing happens, one: no choice is
    /// needed), choose one and put it on top (no shuffle). <see cref="Dredge"/> is the general form (cards wave 5, Voyage to the
    /// Sunken City): the task opens a choice among the real bottom cards and the registered follow-up puts the chosen one on top and
    /// then runs the card's own effect on it. The follow-up is a registered ChoiceFollowTask recipe, so a game can be saved or cloned while
    /// the choice is pending. The older <see cref="Choose"/>/<see cref="PutOnTop"/> pair (The Leviathan) stays as it was.
    /// </summary>
    public static class DredgeRules
    {
        /// <summary>The dredging task of a card. <paramref name="after"/> gets the card put on top (it is on top of the deck); the Dredge is
        /// made by the controller, or by the opponent (Disarming Elemental) when <paramref name="forOpponent"/> is set. Build it while the
        /// definitions are made (the follow-up is registered for the snapshot).</summary>
        public static ISimpleTask Dredge(Action<Game, Controller, IEntity, IPlayable, int[]> after, bool forOpponent = false,
            Func<Game, Controller, IEntity, int[]> capture = null)
        {
            var follow = CardSets.Standard.ChoiceFollows.Register(CardSets.Standard.ChoiceFollows.NextDeckKey(), (g, c, s, chosen, data) =>
            {
                if (chosen != null && chosen.Zone == c.DeckZone) c.DeckZone.PutOnTop(chosen);
                if (chosen != null) after?.Invoke(g, c, s, chosen, data);
            });
            return new CustomTask((g, c, s, t, stack) =>
            {
                var dredger = forOpponent ? c.Opponent : c;
                var bottom = dredger.DeckZone.Take(3).ToList();
                if (bottom.Count == 0) return;
                var data = capture?.Invoke(g, c, s);
                if (bottom.Count == 1)
                {
                    if (after != null) { dredger.DeckZone.PutOnTop(bottom[0]); after(g, dredger, s, bottom[0], data); }
                    return;
                }
                Generic.CreateChoice(dredger, s, ChoiceType.GENERAL, ChoiceAction.STACK, bottom.Select(p => p.Id).ToList());
                dredger.Choice.AfterChooseTask = CardSets.Standard.Wave4M4CardsGen.FollowUp(follow, data);
            });
        }

        public static DiscoverThenContinueTask Choose() => new DiscoverThenContinueTask(Offers, Prepare);
        private static Card[] Offers(Game g, Controller c, IEntity s, TaskStack k) => c.DeckZone.Take(3).Select(p => p.Card).ToArray();
        private static void Prepare(IEntity source, IPlayable offer)
        {
            var c = source.Controller;
            int index = c.Choice.Choices.IndexOf(offer.Id);
            offer[Generic.PrivateDecisionOfferTag] = c.PlayerId;
            offer[DiscoverRealRules.BoundEntity] = c.DeckZone[index].Id;
            DiscoverRealRules.CopyDisplay(offer, c.DeckZone[index]);
        }
        public static ISimpleTask PutOnTop() => new CustomTask((g,c,s,t,k) => {
            var offer = k.Playables.LastOrDefault();
            if (offer != null && g.IdEntityDic.TryGetValue(offer[DiscoverRealRules.BoundEntity], out var real) && real.Zone == c.DeckZone)
                c.DeckZone.PutOnTop(real);
        });
    }
}
