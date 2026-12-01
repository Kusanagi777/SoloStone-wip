using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Tourist (cards wave 5; Perils in Paradise) is a deck-building effect only (a card of another class may be put in a deck; one
    /// Tourist per deck): the engine has no class check of deck contents to extend, so the keyword has no in-game rule and the deck
    /// rule is left to the owner. This file holds the one rule a Tourist's text needs inside Character.TakeDamage:
    /// VAC_501 Aranna, Thrill Seeker redirects the damage her owner's hero takes on that player's turn to a random enemy.
    /// </summary>
    public static class TouristRules
    {
        private const GameTag Redirecting = (GameTag)31472;
        public static bool IsInternalTag(GameTag tag) => tag == Redirecting;

        /// <summary>The random enemy character a hit on <paramref name="hero"/> goes to instead (Aranna on its owner's board, the owner's turn); else null.</summary>
        internal static ICharacter AranaRedirect(Hero hero)
        {
            var c = hero.Controller;
            var game = c?.Game;
            if (game == null || game.CurrentPlayer != c || hero != c.Hero || game.State == State.COMPLETE) return null;
            if (game.NativeTags.TryGetValue(Redirecting, out int busy) && busy != 0) return null;
            if (!c.BoardZone.Any(m => m.Card.Id == "VAC_501" && !m.IsSilenced && DeathContextRules.Active(m))) return null;
            var enemies = new List<ICharacter>();
            foreach (var m in c.Opponent.BoardZone)
                if (!m.ToBeDestroyed && !m.IsDead && !m.Untouchable) enemies.Add(m);
            enemies.Add(c.Opponent.Hero);
            if (enemies.Count == 1) return enemies[0];
            game.OnRandomHappened(true);
            return enemies[game.Random.Next(enemies.Count)];
        }

        internal static int Redirect(ICharacter enemy, IPlayable source, int damage)
        {
            var game = enemy.Game;
            game.NativeTags[Redirecting] = 1;
            try { return enemy.TakeDamage(source, damage, combat: false, outgoingApplied: true); }
            finally { game.NativeTags.Remove(Redirecting); }
        }
    }
}
