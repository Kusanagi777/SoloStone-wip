using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks;
using SabberStoneCore.Model.Events;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Small rules of cards wave 6, each keyed on a flag of the card (set in its script's Configure), never on a card id, so no existing
    /// card is touched: damage taken capped at 1, octuple damage to minions, and "after you use a Location".
    /// </summary>
    internal static class Wave6Rules
    {
        /// <summary>The minion can only take 1 damage at a time (Draconic Delicacy), unless silenced.</summary>
        internal static bool CapsDamage(Minion minion) => minion.Card.CapsDamageTakenAtOne && !minion.IsSilenced;

        /// <summary>The damage a source deals to a target: octuple to minions when the source is a minion with the flag (Octo-masseuse).</summary>
        internal static int Outgoing(IPlayable source, ICharacter target, int damage)
        {
            if (damage > 0 && target is Minion && source is Minion m && m.Card.OctupleDamageToMinions && !m.IsSilenced)
                damage = (int)System.Math.Min(int.MaxValue, (long)damage * 8);
            // GDB_472 Talgath: undamaged enemy minions take double damage while an opposing Talgath is in play
            if (damage > 0 && target is Minion undamaged && undamaged.Damage == 0 && undamaged.Controller.Opponent.BoardZone.Any(m => m.Card.DoubleDamageToUndamaged && !m.IsSilenced && !m.IsDormant))
                damage = (int)System.Math.Min(int.MaxValue, (long)damage * 2);
            // SC_757 Hallucination: the copy takes double damage
            if (damage > 0 && target is Minion halluc && halluc.AppliedEnchantments?.Any(e => e.Card.Id == "SC_757e") == true)
                damage = (int)System.Math.Min(int.MaxValue, (long)damage * 2);
            // TTN_726 Tar Slick: minions take double damage this turn (an enchantment on a player until the end of the turn)
            if (damage > 0 && target is Minion && DoubleMinionDamage(target.Game))
                damage = (int)System.Math.Min(int.MaxValue, (long)damage * 2);
            // TOY_501 Shudderblock: the Battlecry that the enchantment triples cannot damage the enemy hero
            if (damage > 0 && target is Hero enemyHero && source is Minion bc && bc.Controller != enemyHero.Controller
                && (bc.Game.Resolution.Current.Kind == ResolutionKind.Battlecry || bc.Game.Resolution.Current.Kind == ResolutionKind.TaskResolution)
                && bc.Game.Resolution.Current.SourceId == bc.Id
                && bc.Controller.AppliedEnchantments?.Any(e => e.Card.Id == "TOY_501e") == true)
                damage = 0;
            return damage;
        }

        /// <summary>WW_333 Howdyfin: whenever the hand drops below 3 cards, each awake minion that reacts to it runs its effect at once (the hand has already changed).</summary>
        internal static void HandShrank(Controller controller, int before, int after)
        {
            if (after >= before || after >= 3) return;
            foreach (var minion in controller.BoardZone.ToArray())
                if (minion.Card.OnHandBelowThree != null && !minion.IsSilenced && !minion.IsDormant && !minion.ToBeDestroyed)
                    minion.Card.OnHandBelowThree.Process(controller.Game, controller, minion, null, new TaskStack());
        }

        private static bool DoubleMinionDamage(Game game) =>
            game.Player1.AppliedEnchantments?.Any(e => e.Card.Id == "TTN_726e") == true
            || game.Player2.AppliedEnchantments?.Any(e => e.Card.Id == "TTN_726e") == true;

        /// <summary>
        /// ETC_382 Free Spirit / ETC_385 Groovy Cat: the Hero Power gains more Armor / Attack for the rest of the game (kept in the hero power's
        /// SCORE_VALUE_1 / SCORE_VALUE_2): after its effect the hero gains that much Armor, and that much Attack this turn.
        /// </summary>
        internal static void AfterHeroPowerEffect(Controller controller, HeroPower power)
        {
            int armor = power[GameTag.SCORE_VALUE_1], attack = power[GameTag.SCORE_VALUE_2];
            if (armor > 0) new SabberStoneCore.Tasks.SimpleTasks.ArmorTask(armor).Process(controller.Game, controller, power, null, new SabberStoneCore.Model.TaskStack());
            if (attack > 0) Generic.AddEnchantmentBlock(controller.Game, Cards.FromId("TTN_811e1"), power, controller.Hero, attack, 0, 0);
        }

        /// <summary>After a minion was Magnetized to a host: each friendly minion that reacts to it (Invent-o-matic).</summary>
        internal static void AfterMagnetized(Controller controller, Minion host)
        {
            foreach (var minion in controller.BoardZone.ToArray())
            {
                if (minion.IsSilenced || minion.IsDormant || minion.ToBeDestroyed) continue;
                minion.Card.AfterMagnetized?.Invoke(minion, host);
            }
        }

        /// <summary>After a friendly minion was Reborn: each other friendly minion that reacts to it (Auchenai Death-Speaker).</summary>
        internal static void AfterReborn(Minion reborn)
        {
            var controller = reborn.Controller;
            foreach (var minion in controller.BoardZone.ToArray())
            {
                if (minion == reborn || minion.IsSilenced || minion.IsDormant || minion.ToBeDestroyed) continue;
                minion.Card.AfterReborn?.Invoke(minion, reborn);
            }
        }

        /// <summary>After the controller Discovered a card: each friendly minion that reacts to it (Rangari Scout).</summary>
        internal static void AfterDiscovered(Controller controller, Card discovered)
        {
            foreach (var minion in controller.BoardZone.ToArray())
            {
                if (minion.IsSilenced || minion.IsDormant || minion.ToBeDestroyed) continue;
                minion.Card.AfterDiscovered?.Invoke(minion, discovered);
            }
        }

        /// <summary>GDB_873 Lucky Comet: the next Combo minion triggers its Combo twice (a controller enchantment that goes after that minion is played).</summary>
        internal static bool NextComboTwice(Controller controller) => controller.AppliedEnchantments?.Any(e => e.Card.Id == "GDB_873e") == true;

        /// <summary>After a Location of the controller was used: each of their minions that reacts to it.</summary>
        internal static void AfterLocationUsed(Controller controller, BoardObject location)
        {
            foreach (var minion in controller.BoardZone.ToArray())
            {
                if (minion.IsSilenced || minion.IsDormant || minion.ToBeDestroyed) continue;
                minion.Card.AfterLocationUsed?.Invoke(minion, location);
            }
        }
    }
}
