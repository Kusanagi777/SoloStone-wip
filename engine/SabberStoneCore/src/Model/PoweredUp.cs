using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Model
{
    /// <summary>Read-only hand conditions shared with card effects, keyed by definition identity.</summary>
    public static class PoweredUp
    {
        private const GameTag KindredTag = (GameTag)4028;
        private static readonly Dictionary<string, Func<IPlayable, bool>> Conditions =
            new Dictionary<string, Func<IPlayable, bool>>(StringComparer.Ordinal);

        internal static void Register(Card card, Func<IPlayable, bool> condition)
        {
            if (condition == null) throw new ArgumentNullException(nameof(condition));
            if (!condition.Method.IsStatic || condition.Target != null || condition.GetInvocationList().Length != 1)
                throw new ArgumentException("Powered-up conditions require a pure static method recipe.", nameof(condition));
            if (Conditions.ContainsKey(card.Id))
                throw new ArgumentException("Duplicate powered-up condition.", nameof(card));
            Conditions.Add(card.Id, condition);
        }

        /// <summary>Drops a card's condition, for a module that re-scripts the card (EffectModules.RegisterReplacing).</summary>
        internal static void Forget(Card card) => Conditions.Remove(card.Id);

        /// <summary>A reprint a wave added glows when its original does (CardSets.Client.Reprints.ApplyAdded).</summary>
        internal static void Inherit(Card reprint, Card original)
        {
            if (Conditions.TryGetValue(original.Id, out var condition)) Register(reprint, condition);
        }

        /// <summary>A Classic copy (Loader.ClassicMatchCatalog.Bind) glows when its original does. Bind runs after the wave
        /// reprints (Reprints.ApplyAdded), so a card that already inherited the condition keeps it.</summary>
        internal static void CopyFrom(Card original, Card copy)
        {
            if (Conditions.TryGetValue(original.Id, out var condition) && !Conditions.ContainsKey(copy.Id))
                Register(copy, condition);
        }
        public static bool HasCondition(Card card) => Conditions.ContainsKey(card.Id)
            || card[GameTag.OUTCAST] == 1 || card[KindredTag] == 1
            || card.Id == "CATA_470t1" && GeneratedDefinitionRules.Parts(card).Any(HasCondition);

        public static bool IsMet(IPlayable entity)
        {
            if (entity.Game.State != State.RUNNING || entity.Zone != entity.Controller.HandZone) return false;
            return (Conditions.TryGetValue(entity.Card.Id, out var condition) && condition(entity))
                || (entity.Card.Id == "CATA_470t1" && GeneratedDefinitionRules.Parts(entity.Card)
                    .Any(part => Conditions.TryGetValue(part.Id, out var inherited) && inherited(entity)))
                || OutcastRules.AtEdge(entity)
                || (entity.Card[KindredTag] == 1 && entity.Controller.HasKindredMatch(entity.Card));
        }

        public static IReadOnlyCollection<string> RegisteredIds
        {
            get { _ = Cards.Count; return Array.AsReadOnly(Conditions.Keys.OrderBy(id => id, StringComparer.Ordinal).ToArray()); }
        }
    }
}
