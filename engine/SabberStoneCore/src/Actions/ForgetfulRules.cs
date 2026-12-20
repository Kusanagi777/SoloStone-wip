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
    /// Forgetful (cards wave 5; the Ogres): "50% chance to attack the wrong enemy" (https://hearthstone.wiki.gg/wiki/Forgetful).
    /// When the character attacks, a coin flip may send the attack to another random enemy character (never the one chosen; Taunt
    /// does not matter; Dormant, Untouchable and dying characters are not hit). It is an on-attack trigger (it runs in the attack
    /// step with Secrets, in the order the cards came into play), so Silence removes it. The coin is flipped only when there is
    /// another enemy to hit. <see cref="Coin"/> is the shared 50% roll of the Ogre-Gang cards.
    /// </summary>
    public static class ForgetfulRules
    {
        /// <summary>The minion's own Forgetful (the wave-5 Ogres).</summary>
        public static Trigger WrongTarget() => Trigger();

        /// <summary>Forgetful for the attacks <paramref name="attacks"/> names (Ogre Warmaul: its hero; Mogor the Ogre: all minions).</summary>
        public static Trigger Trigger(TriggerSource attacks = TriggerSource.SELF) => new Trigger(TriggerType.ATTACK)
        {
            TriggerSource = attacks,
            SingleTask = new CustomTask((game, controller, source, target, stack) => Redirect(game))
        };

        /// <summary>A fair coin that tells the match a random event happened.</summary>
        public static bool Coin(Game game)
        {
            game.OnRandomHappened(true);
            return game.Random.Next(2) == 0;
        }

        private static void Redirect(Game game)
        {
            var attack = game.CurrentEventData;
            if (!(attack?.EventSource is ICharacter attacker) || !(attack.EventTarget is ICharacter original)) return;
            var others = new List<ICharacter>();
            foreach (var m in attacker.Controller.Opponent.BoardZone)
                if (m != original && !m.ToBeDestroyed && !m.IsDead && !m.Untouchable) others.Add(m);
            var hero = attacker.Controller.Opponent.Hero;
            if (hero != original) others.Add(hero);
            if (others.Count == 0 || !Coin(game)) return;
            ICharacter pick = others.Count == 1 ? others[0] : others[game.Random.Next(others.Count)];
            game.ProposedDefender = pick.Id;
            attack.EventTarget = pick;
            attack.ForgetfulRedirected = true;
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
