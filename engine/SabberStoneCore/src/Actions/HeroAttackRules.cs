using System.Linq;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// "After your hero gains Attack" (cards wave 4, batch M5: SW_436 Wickerclaw). The gains it counts: a weapon equipped on its owner's
    /// turn, and an enchantment with a positive Attack effect on the hero or on its equipped weapon on its owner's turn (Claw, Rawr!, a
    /// weapon buff). Each is one gain and gives every awake Wickerclaw of that controller +2 Attack (SW_436e).
    /// </summary>
    public static class HeroAttackRules
    {
        internal static void Gained(Controller controller)
        {
            if (controller == null) return;
            foreach (var minion in controller.BoardZone.Where(m => m.Card.Id == "SW_436" && !m.IsSilenced && !m.IsDormant && !m.ToBeDestroyed).ToArray())
                Generic.AddEnchantmentBlock(controller.Game, Cards.FromId("SW_436e"), minion, minion);
        }

        /// <summary>A weapon was equipped: a gain when it brings Attack on its owner's turn.</summary>
        internal static void Equipped(Hero hero, Weapon weapon)
        {
            if (weapon != null && weapon.AttackDamage > 0 && hero.Game.CurrentPlayer == hero.Controller) Gained(hero.Controller);
        }

        /// <summary>An enchantment row was put on the target: a gain when it adds Attack to the hero or its equipped weapon.</summary>
        internal static void Enchanted(Card enchantment, IEntity target, int num1)
        {
            Controller owner = target is Hero hero ? hero.Controller : target is Weapon weapon && weapon.Controller?.Hero?.Weapon == weapon ? weapon.Controller : null;
            if (owner == null || owner.Game.CurrentPlayer != owner || enchantment.Power?.Enchant == null) return;
            var enchant = enchantment.Power.Enchant;
            if (enchant.Effects.Any(e => e.Tag == GameTag.ATK && e.Operator == EffectOperator.ADD && (enchant.UseScriptTag ? num1 > 0 : e.Value > 0))) Gained(owner);
            // Cards wave 5 (H7): "Gain Attack with your hero" (Lost in the Park) counts the Attack the hero's enchantments add.
            if (target is Hero self)
            {
                int amount = enchant.Effects.Where(e => e.Tag == GameTag.ATK && e.Operator == EffectOperator.ADD).Sum(e => enchant.UseScriptTag ? num1 : e.Value);
                if (amount > 0) QuestlineRules.HeroAttackGained(self, amount);
                if (amount > 0) Wave9Rules.HeroAttackGained(self, amount);
                if (amount > 0) CardSets.DungeonRun.RunCounters.Note(self.Controller, CardSets.DungeonRun.RunCounters.Stat.AttackGained, amount);
            }
        }
    }
}
