using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// "Cast When Drawn" given by an effect (cards wave 5). "The next spell you draw is Cast When Drawn" (Surfalopod VAC_443) and
    /// "The next 3 spells you draw are Cast When Drawn" (Sheldras Moontree SW_447) leave enchantments on their controller, one per
    /// spell; the first spells drawn after that (any spell, whichever way it was drawn) take them and are cast as they are drawn, their
    /// targets chosen at random. A spell that is itself Cast When Drawn casts through its own effect and still uses up the enchantment.
    /// A spell that carries the tag through an enchantment (Runic Adornment's copies, TTN_845e) casts when drawn too, once.
    /// </summary>
    public static class CastWhenDrawnRules
    {
        /// <summary>The enchantment rows that grant the next drawn spell(s) the keyword, one use each.</summary>
        internal static bool IsGrant(string cardId) => cardId == "VAC_443e" || cardId == "SW_447e";

        /// <summary>The grants keep an enchantment entity on their controller (the count of uses left is the number of them).</summary>
        internal static bool RetainActor(Model.Card card) => IsGrant(card.Id);

        /// <summary>True when the spell just drawn is to be cast now (and has no effect of its own that casts it).</summary>
        internal static bool Claim(Controller controller, Spell drawn)
        {
            var grant = controller.AppliedEnchantments?.FirstOrDefault(e => IsGrant(e.Card.Id));
            bool granted = grant != null;
            if (granted) grant.Remove();
            if (drawn.Power?.TopdeckTask != null) return false;
            bool byEffect = drawn[GameTag.CASTSWHENDRAWN] != 0 && drawn.Card[GameTag.CASTSWHENDRAWN] == 0
                && drawn.AppliedEnchantments?.Any(e => e.Card.Id == "BE_143t2e") != true;
            return granted || byEffect;
        }
    }
}
