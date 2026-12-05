using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Rank-up spells of Forged in the Barrens ("Upgrades when you have 5 / 10 Mana"): while it is in the hand, a Rank 1 spell becomes its
    /// Rank 2 row once its controller has 5 Mana Crystals, and the Rank 2 row becomes Rank 3 at 10 (the same entity changes its card, so the
    /// hand slot and the enchantments stay). Checked when the Mana Crystals change (HistoryFacts.BaseManaChanged) and when a card enters the hand.
    /// </summary>
    public static class RankRules
    {
        // The base ids of the families: id (Rank 1), id + "t" (Rank 2), id + "t2" (Rank 3)
        private static readonly string[] Families =
        {
            "ONY_016", "BAR_034", "BAR_044", "BAR_305", "BAR_314", "BAR_319", "BAR_536", "BAR_842", "BAR_880", "BAR_891", "BAR_914"
        };

        private static readonly Dictionary<string, (string Next, int Mana)> Table = BuildTable();

        private static Dictionary<string, (string Next, int Mana)> BuildTable()
        {
            var table = new Dictionary<string, (string Next, int Mana)>(System.StringComparer.Ordinal);
            foreach (string id in Families)
            {
                table[id] = (id + "t", 5);
                table[id + "t"] = (id + "t2", 10);
            }
            return table;
        }

        /// <summary>The next rank's card id and the Mana Crystals it needs, or null for a card that is no rank below Rank 3.</summary>
        internal static (string Next, int Mana)? NextRank(string cardId) => Table.TryGetValue(cardId, out var next) ? next : ((string, int)?)null;

        [System.ThreadStatic] private static bool _running;

        /// <summary>Upgrades the rank spells of the controller's hand that have the Mana Crystals for it.</summary>
        public static void Refresh(Controller controller)
        {
            if (_running || controller?.HandZone == null) return;
            _running = true;
            try
            {
                bool changed = true;
                while (changed)
                {
                    changed = false;
                    foreach (var card in controller.HandZone.ToArray())
                    {
                        if (!(card is Spell)) continue;
                        var next = NextRank(card.Card.Id);
                        if (next == null || controller.BaseMana < next.Value.Mana) continue;
                        var row = Cards.FromId(next.Value.Next);
                        if (row == null) continue;
                        Generic.ChangeEntityBlock.Invoke(controller, card, row, false);
                        changed = true;
                    }
                }
            }
            finally { _running = false; }
        }
    }
}
