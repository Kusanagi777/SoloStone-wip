using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Cards wave 10 (facts/README.md, twelfth exception): the engine rules of the cards whose behaviour the owner supplied on
    /// 2026-12-02, each acting only when one of those cards is in the game: Narain Soothfancy's Fortunes (VAC_420), Sanc'Azel's minion and
    /// Location forms (VAC_923). The scripts are in <c>CardSets/Standard/Wave10CardsGen.cs</c>. No state of its own: what a rule needs is
    /// in entity and game tags.
    /// </summary>
    public static class Wave10Rules
    {
        /// <summary>Entity tag: 1 on a Fortune in the hand (Narain Soothfancy). Game tag <see cref="FortuneGame"/>: 1 once a Fortune exists.</summary>
        public const GameTag Fortune = (GameTag)36020, FortuneGame = (GameTag)36021;

        /// <summary>Entity tag of Sanc'Azel (both forms): the turn its Location form was last used (0: never).</summary>
        public const GameTag SancUsedTurn = (GameTag)36022;

        /// <summary>The wave's private tags (36020 to 36039): NativeMatch never sends them.</summary>
        public static bool IsInternalTag(GameTag tag) => (int)tag >= 36020 && (int)tag <= 36039;

        // ------------------------------------------------------------------------------------------------ Narain Soothfancy
        /// <summary>What an empty deck's Fortune shows (the owner's notes: a Wisp).</summary>
        public const string Wisp = "CS2_231";

        /// <summary>The card a Fortune of the controller is: a copy of the deck's top card, a Wisp for an empty deck, null when the top
        /// card is hidden (a fair view's masked deck: the Fortune keeps what its owner was shown).</summary>
        private static Card FortuneCard(Controller controller)
        {
            if (controller.DeckZone.IsEmpty) return Cards.FromId(Wisp);
            var top = controller.DeckZone.TopCard;
            return top is Unknown ? null : top.Card;
        }

        /// <summary>VAC_420's Battlecry: a Fortune to the hand (a copy of the deck's top card that follows it while held).</summary>
        internal static IPlayable GiveFortune(Controller controller, IEntity source)
        {
            if (controller.HandZone.IsFull) return null;
            var card = FortuneCard(controller) ?? Cards.FromId(Wisp);
            var fortune = Entity.FromCard(controller, card, new EntityData
            {
                [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id, [Fortune] = 1
            });
            controller.Game[FortuneGame] = 1;
            Generic.AddHandPhase.Invoke(controller, fortune);
            return fortune;
        }

        /// <summary>
        /// Game.AuraUpdate (only in a game that had a Fortune): each Fortune in a hand becomes the card its owner's deck now has on top
        /// (a draw, a shuffle, a card put on top), a Wisp when the deck is empty; a Fortune that left the hand is an ordinary card.
        /// A fair view (a projected history) never refreshes them: its deck order is masked, and the Fortune keeps what the real game
        /// showed its owner.
        /// </summary>
        internal static void RefreshFortunes(Game game)
        {
            if (game[FortuneGame] == 0 || game.HistoryFacts.IsProjected) return;
            foreach (var player in new[] { game.Player1, game.Player2 })
            {
                if (!player.HandZone.Any(p => p[Fortune] != 0)) continue;
                var card = FortuneCard(player);
                if (card == null) continue;
                foreach (var held in player.HandZone.ToArray())
                    if (held[Fortune] != 0 && held.Card != card && held.Zone == player.HandZone)
                        Generic.ChangeEntity(player, held, card, removeEnchantments: true);
            }
            foreach (var entity in game.IdEntityDic.Values.ToArray())
                if (entity is IPlayable p && p[Fortune] != 0 && !(p.Zone is HandZone)) p[Fortune] = 0;
        }

        // ------------------------------------------------------------------------------------------------ Sanc'Azel
        public const string SancMinion = "VAC_923", SancLocation = "VAC_923t", SancBuff = "VAC_923e2";

        /// <summary>
        /// VAC_923 "After this attacks, turn into a location": the Location takes the minion's place with Durability = its Health and a
        /// buff of its Attack (script data 1, "+@ Attack"); a Location form already used this turn comes back closed (the owner's notes).
        /// </summary>
        internal static void SancToLocation(Game game, Minion minion)
        {
            var controller = minion.Controller;
            if (minion.Zone != controller.BoardZone || minion.IsDead || minion.ToBeDestroyed || minion.Health <= 0) return;
            int attack = minion.AttackDamage, health = minion.Health, used = minion[SancUsedTurn], position = minion.ZonePosition;
            Generic.RemoveMinionFromGame(minion);
            var location = (BoardObject)Entity.FromCard(controller, Cards.FromId(SancLocation), new EntityData
            {
                [SancUsedTurn] = used
            });
            Generic.PlayLocation(controller, game, location, Math.Min(position, controller.BoardZone.SlotCount), automatic: true);
            if (location.Zone != controller.BoardZone) return;
            location[GameTag.HEALTH] = health;
            location[GameTag.TAG_SCRIPT_DATA_NUM_1] = attack;
            if (used != 0 && used == game.Turn)
            {
                location.IsExhausted = true;
                location[GameTag.EXHAUSTED] = 1; // closed for this turn only (the owner's notes): it opens at the owner's next turn
            }
        }

        /// <summary>
        /// LocationRules.Complete, after a use of VAC_923t has spent its charge: "Turn back into a minion": Attack = the buff, Health = the
        /// Durability left. The last charge destroys the Location (no minion of 0 Health).
        /// </summary>
        internal static void SancToMinion(BoardObject location)
        {
            var controller = location.Controller;
            var game = controller.Game;
            if (location.Zone != controller.BoardZone || location.ToBeDestroyed || location.Durability <= 0) return;
            int attack = location[GameTag.TAG_SCRIPT_DATA_NUM_1], health = location.Durability, position = location.ZonePosition;
            controller.BoardZone.Remove(location);
            if (game.History)
            {
                location[GameTag.ZONE_POSITION] = 0;
                game.PowerHistory.Add(PowerHistoryBuilder.TagChange(location.Id, GameTag.ZONE_POSITION, 0));
                game.PowerHistory.Add(PowerHistoryBuilder.HideEntity(location.Id, Zone.REMOVEDFROMGAME));
            }
            controller.SetasideZone.AddWithoutZoneTag(location);
            location[GameTag.ZONE] = (int)Zone.REMOVEDFROMGAME;
            var minion = (Minion)Entity.FromCard(controller, Cards.FromId(SancMinion), new EntityData
            {
                [SancUsedTurn] = location[SancUsedTurn]
            });
            controller.BoardZone.Add(minion, Math.Min(position, controller.BoardZone.SlotCount));
            minion[GameTag.ATK] = attack;
            minion[GameTag.HEALTH] = health;
        }
    }
}
