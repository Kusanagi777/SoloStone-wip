using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Invoke (cards wave 5, Descent of Dragons): "Invoke Galakrond" counts one Invoke for the player (the INVOKE_COUNTER of the
    /// controller), upgrades the player's Galakrond hero card in the hand and the deck at the second and fourth Invoke (the card
    /// becomes its next row, DRG_6x0 -> DRG_6x0t2 -> DRG_6x0t3) and triggers the effect of Galakrond's Hero Power (a recipe per
    /// Galakrond, declared by the cards). With no Galakrond in the hand, the deck or in play (the hero) the Invoke only counts and
    /// has no effect. The main Galakrond is the first one the player gains (the Galakrond of the player's class among several in the starting
    /// deck, else the first in the hand, then the deck) and stays so even when that card is gone; playing a Galakrond hero card replaces it. "If you've Invoked twice" reads the counter (two or more).
    /// </summary>
    public static class InvokeRules
    {
        private static readonly Dictionary<string, Action<Game, Controller, IEntity>> Effects =
            new Dictionary<string, Action<Game, Controller, IEntity>>(StringComparer.Ordinal);

        /// <summary>Declares the Invoke effect of the Galakrond of the line (the base card id, e.g. DRG_600).</summary>
        public static void DeclareEffect(string baseId, Action<Game, Controller, IEntity> effect) => Effects[baseId] = effect;

        public static bool IsGalakrond(Card card) => card != null && card.Type == CardType.HERO && card[GameTag.GALAKROND_HERO_CARD] != 0;

        /// <summary>The tag the data puts on the Invoke cards and the five Galakronds (3623, unnamed in the data, 22 rows).</summary>
        public const GameTag GenerationGroupTag = (GameTag)3623;

        /// <summary>
        /// True when one of the player's starting deck cards is an Invoke card or a Galakrond. Retail (hearthstone.wiki.gg, Invoke, patch
        /// 31.0.0.210009, 2024-10-29): "Invoke cards and Galakronds can now only be randomly generated if one of them started in the
        /// player's deck."
        /// </summary>
        public static bool StartedWithInvoke(Controller controller) => controller != null && controller.DeckCards.Exists(c => c[GenerationGroupTag] != 0);

        /// <summary>Whether random generation for a player may yield the card (see <see cref="StartedWithInvoke"/>).</summary>
        public static bool Generatable(Card card, bool startedWithInvoke) => startedWithInvoke || card[GenerationGroupTag] == 0;

        /// <summary>The base card id of the card's Galakrond line (DRG_600, DRG_600t2 and DRG_600t3 are one line).</summary>
        public static string Line(Card card) => card.Id.Length >= 7 ? card.Id.Substring(0, 7) : card.Id;

        private static int Level(Card card) => card.Id.EndsWith("t3", StringComparison.Ordinal) ? 3 : card.Id.EndsWith("t2", StringComparison.Ordinal) ? 2 : 1;

        public static int Invokes(Controller controller) => controller[GameTag.INVOKE_COUNTER];

        /// <summary>"If you've Invoked twice".</summary>
        public static bool InvokedTwice(Controller controller) => Invokes(controller) >= 2;

        public static bool IsGalakrondHero(Controller controller) => IsGalakrond(controller.Hero?.Card);

        /// <summary>The line of the player's main Galakrond (null: the player has none).</summary>
        public static string MainLine(Controller controller)
        {
            var hero = controller.Hero?.Card;
            // Playing a Galakrond hero card makes that version the main one.
            if (IsGalakrond(hero)) return Remember(controller, Line(hero));
            // The first Galakrond gained stays the main one for the rest of the game, even when the card is gone.
            var stored = controller[MainTag] != 0 ? Cards.FromAssetId(controller[MainTag]) : null;
            if (stored != null) return stored.Id;
            Card pick = null;
            foreach (var card in controller.HandZone.Concat(controller.DeckZone))
            {
                if (!IsGalakrond(card.Card)) continue;
                if (card.Card.Class == controller.HeroClass) { pick = card.Card; break; }
                pick ??= card.Card;
            }
            return pick == null ? null : Remember(controller, Line(pick));
        }

        private static string Remember(Controller controller, string line)
        {
            var row = Cards.FromId(line);
            if (row != null) controller[MainTag] = row.AssetId;
            return line;
        }

        /// <summary>A card entered the hand: the first Galakrond gained becomes the main one.</summary>
        internal static void OnHandEntered(Controller controller, IPlayable card)
        {
            if (card != null && controller[MainTag] == 0 && IsGalakrond(card.Card)) MainLine(controller);
        }

        /// <summary>The main Galakrond of the player (asset id of its base row); private, set at the first Galakrond gained.</summary>
        internal const GameTag MainTag = (GameTag)31475;
        public static bool IsInternalTag(GameTag tag) => tag == MainTag;

        /// <summary>One Invoke: count it, upgrade the Galakrond cards at the second and fourth, trigger the Invoke effect.</summary>
        public static void Invoke(Game game, Controller controller, IEntity source)
        {
            int count = controller[GameTag.INVOKE_COUNTER] + 1;
            controller[GameTag.INVOKE_COUNTER] = count;
            string line = MainLine(controller);
            if (line == null) return;
            if (count == 2 || count == 4) Upgrade(controller, count == 2 ? 2 : 3);
            if (Effects.TryGetValue(line, out var effect)) effect(game, controller, source);
        }

        private static void Upgrade(Controller controller, int level)
        {
            foreach (var card in controller.HandZone.Concat(controller.DeckZone).Where(c => IsGalakrond(c.Card) && Level(c.Card) < level).ToArray())
            {
                string id = Line(card.Card) + (level == 1 ? "" : "t" + level);
                var target = Cards.FromId(id);
                if (target == null || target.Id == card.Card.Id) continue;
                Generic.ChangeEntityBlock(controller, card, target, false);
            }
        }
    }
}
