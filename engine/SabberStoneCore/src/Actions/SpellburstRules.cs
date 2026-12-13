using System;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Spellburst (cards wave 5): "Spellburst: after you cast a spell, do X". The effect is a one-time trigger that lives in play from
    /// the moment the card is played: it fires after the first spell its controller casts (from the hand or by an effect) and is then
    /// removed. A card that returns to its owner's hand and is played again has it again (the trigger is made when the card is played).
    /// Silencing removes it. A card whose text says some spells do not remove it ("Shadow spells don't remove this Spellburst") still does
    /// its effect on them and stays armed (<see cref="Make"/> with <c>keepsFor</c>). The task runs with the spell as its target.
    /// </summary>
    public static class SpellburstRules
    {
        /// <summary>Set (to 1) on the card once its Spellburst was spent without the trigger being removable (the exception schools).</summary>
        public static Trigger Make(ISimpleTask effect) => new Trigger(TriggerType.AFTER_CAST)
        {
            TriggerSource = TriggerSource.FRIENDLY,
            RemoveAfterTriggered = true,
            SingleTask = effect
        };

        public static Trigger Make(Action<Game, Controller, IEntity, IPlayable> body) =>
            Make(new CustomTask((game, controller, source, target, stack) => body(game, controller, source, target)));

        /// <summary>A Spellburst that spells of the school (the spell's SPELL_SCHOOL tag) do not remove: it fires for them and stays.</summary>
        public static Trigger Make(Action<Game, Controller, IEntity, IPlayable> body, int keptSchool) => new Trigger(TriggerType.AFTER_CAST)
        {
            TriggerSource = TriggerSource.FRIENDLY,
            RemoveAfterTriggered = false,
            OwnerCondition = new SabberStoneCore.Conditions.SelfCondition(me => me[Spent] == 0),
            SingleTask = new CustomTask((game, controller, source, target, stack) =>
            {
                if (target == null || target.Card[GameTag.SPELL_SCHOOL] != keptSchool) source[Spent] = 1;
                body(game, controller, source, target);
            })
        };

        internal const GameTag Spent = (GameTag)31451;
        public static bool IsInternalTag(GameTag tag) => tag == Spent;
    }
}
