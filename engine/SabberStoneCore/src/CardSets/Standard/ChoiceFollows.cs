using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// The callbacks of choice follow-ups (ChoiceFollowTask), registered while the card definitions are built. The snapshot's
    /// continuation registry keys them by their name, so a game saved while one of these choices is pending can be loaded again.
    /// </summary>
    internal static class ChoiceFollows
    {
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, Action<Game, Controller, IEntity, IPlayable, int[]>> ByKey =
            new Dictionary<string, Action<Game, Controller, IEntity, IPlayable, int[]>>(StringComparer.Ordinal);
        private static int _deckCounter;

        internal static Action<Game, Controller, IEntity, IPlayable, int[]> Register(string key, Action<Game, Controller, IEntity, IPlayable, int[]> after)
        {
            lock (Gate) ByKey[key] = after;
            return after;
        }

        /// <summary>The next key of a Discover-from-deck follow-up (definition order is fixed, so the keys are too).</summary>
        internal static string NextDeckKey() { lock (Gate) return "deck/" + _deckCounter++; }

        internal static KeyValuePair<string, Action<Game, Controller, IEntity, IPlayable, int[]>>[] All()
        {
            lock (Gate) return ByKey.OrderBy(p => p.Key, StringComparer.Ordinal).ToArray();
        }
    }
}
