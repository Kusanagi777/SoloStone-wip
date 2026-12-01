using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Forgetful (cards wave 5; the Ogres): "50% chance to attack the wrong enemy." When the minion attacks, a coin flip may send the
    /// attack to another random enemy character (never the one chosen; Taunt does not matter; Stealthed, Immune, Dormant and dying
    /// characters are not hit). It is an Attack trigger of the minion, so Silence removes it. The coin is flipped only when there is
    /// another enemy to hit. <see cref="Coin"/> is the shared 50% roll of the Ogre-Gang cards.
    /// </summary>
    public static class ForgetfulRules
    {
        public static Trigger WrongTarget() => new Trigger(TriggerType.ATTACK)
        {
            TriggerSource = TriggerSource.SELF,
            SingleTask = new CustomTask((game, controller, source, target, stack) => Redirect(game, source))
        };

        /// <summary>A fair coin that tells the match a random event happened.</summary>
        public static bool Coin(Game game)
        {
            game.OnRandomHappened(true);
            return game.Random.Next(2) == 0;
        }

        private static void Redirect(Game game, IEntity source)
        {
            if (!(source is Minion attacker) || !(game.CurrentEventData?.EventTarget is ICharacter original)) return;
            var others = new List<ICharacter>();
            foreach (var m in attacker.Controller.Opponent.BoardZone)
                if (m != original && !m.ToBeDestroyed && !m.IsDead && !m.Untouchable && !m.HasStealth && !m.IsImmune) others.Add(m);
            var hero = attacker.Controller.Opponent.Hero;
            if (hero != original && !hero.IsImmune) others.Add(hero);
            if (others.Count == 0 || !Coin(game)) return;
            ICharacter pick = others.Count == 1 ? others[0] : others[game.Random.Next(others.Count)];
            game.ProposedDefender = pick.Id;
            game.CurrentEventData.EventTarget = pick;
        }

        /// <summary>The attack of the minion ends here (it still counts as an attack this turn): Ogre-Gang Rider's "instead of attacking".</summary>
        public static void CancelAttack(Minion attacker)
        {
            attacker[DeathContextRules.CancelAttack] = 1;
            attacker.NumAttacksThisTurn++;
            if (attacker.NumAttacksThisTurn >= CombatRules.AttackLimit(attacker)) attacker.IsExhausted = true;
        }
    }
}
