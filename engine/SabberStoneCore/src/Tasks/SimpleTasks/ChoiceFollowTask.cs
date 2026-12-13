using System;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
    /// <summary>
    /// The follow-up of a card's choice (a Discover and the like) as a snapshot recipe: a callback registered at definition time
    /// (CardSets.Standard.ChoiceFollows) plus plain numbers (entity ids, asset ids, counters). The task holds no game entity and no
    /// runtime closure, so a game can be saved while the choice is pending and a cloned game resolves it on its own entities.
    /// </summary>
    public sealed class ChoiceFollowTask : SimpleTask
    {
        private readonly Action<Game, Controller, IEntity, IPlayable, int[]> _after;
        private readonly int[] _data;
        private readonly bool _requireChosen;

        internal ChoiceFollowTask(Action<Game, Controller, IEntity, IPlayable, int[]> after, int[] data, bool requireChosen)
        {
            _after = after ?? throw new ArgumentNullException(nameof(after));
            _data = data;
            _requireChosen = requireChosen;
        }

        public override TaskState Process(in Game game, in Controller controller, in IEntity source, in IPlayable target,
            in TaskStack stack = null)
        {
            using var historyShuffle = game.Facts.Shuffle(controller.Id);
            if (target != null || !_requireChosen) _after(game, controller, source, target, _data);
            return TaskState.COMPLETE;
        }
    }
}
