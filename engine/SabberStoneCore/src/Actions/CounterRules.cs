using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Counter of a minion (cards wave 5; a countered spell is the old Counterspell rule: the spell carries CANT_PLAY and the play
    /// resolves nothing). A minion played from the hand is placed and its "when played" triggers run, so a Secret or an effect can mark it
    /// countered (CANT_PLAY on the minion, which a minion never carries on its own); after those, the play stops: the minion leaves the
    /// board for the set-aside zone without dying (no Battlecry, no summon or after-play triggers, no Deathrattle), the mana stays spent.
    /// Blademaster Okani (TSC_032) keeps the one thing it counts in its enchantment TSC_032e3's script data (1 minion, 2 spell).
    /// </summary>
    public static class CounterRules
    {
        /// <summary>Counters the minion being played; false when there is nothing to counter.</summary>
        public static bool CounterMinion(Minion minion)
        {
            if (minion == null || minion.Zone?.Type != Zone.PLAY || minion.Card[GameTag.CANT_PLAY] != 0) return false;
            minion[GameTag.CANT_PLAY] = 1;
            return true;
        }

        /// <summary>Counters the spell being cast (as Counterspell does); false when it is not in the middle of a cast.</summary>
        public static bool CounterSpell(Spell spell)
        {
            if (spell == null || spell.IsCountered) return false;
            spell.IsCountered = true;
            return true;
        }

        internal static bool IsCountered(Minion minion) => minion[GameTag.CANT_PLAY] == 1 && minion.Card[GameTag.CANT_PLAY] == 0;

        /// <summary>The countered minion leaves the board (it was never summoned) and stays set aside.</summary>
        internal static void Retire(Controller controller, Minion minion)
        {
            var game = controller.Game;
            minion.Zone.Remove(minion);
            controller.SetasideZone.Add(minion);
            game.DeathProcessingAndAuraUpdate();
        }

        /// <summary>Okani's mark is an enchantment entity (its script data says what it counts).</summary>
        internal static bool RetainActor(Model.Card card) => card.Id == "TSC_032e3";

        private static Enchantment Mark(IEntity okani) => okani.AppliedEnchantments?.FirstOrDefault(e => e.Card.Id == "TSC_032e3");

        /// <summary>What Okani counts: 1 the next minion, 2 the next spell, 0 nothing (not chosen, or already used).</summary>
        public static int OkaniMode(IEntity okani) => Mark(okani)?.ScriptTag1 ?? 0;

        public static void OkaniDone(IEntity okani) => Mark(okani)?.Remove();
    }
}
