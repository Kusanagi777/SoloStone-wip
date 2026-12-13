using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Infuse (cards wave 5): "Infuse (N): after N friendly minions die while this is in your hand, it gets an upgrade." The upgrade is
    /// a separate card row (the Infused form) that replaces the card in your hand, keeping its buffs. A card with the keyword declares a
    /// <see cref="HandProgressDefinition"/> in mode <see cref="HandProgressMode.FriendlyMinionDeaths"/> (the counter is the card's
    /// TAG_SCRIPT_DATA_NUM_1, the Infuse number the row carries, and it counts down on the entity), so it shares the hand-progress entry,
    /// copy and snapshot rules with the Spellstone-like cards. Every friendly minion that dies counts, whichever way it died. Afterlife
    /// Attendant (MAW_031): while it is on its owner's board, the Infuse cards in the owner's deck count the deaths too (their progress
    /// is kept when they are drawn). Endlessly Infuse (Sire Denathrius) infuses into itself again and again; Sinfueled Golem counts the
    /// Attack of the minions that Infused it.
    /// </summary>
    public static class InfuseRules
    {
        /// <summary>Set (to 1) on a deck card whose Infuse counter went down in the deck: drawing it keeps that progress.</summary>
        internal const GameTag DeckProgress = (GameTag)31430;

        public static bool IsInternalTag(GameTag tag) => tag == DeckProgress;

        /// <summary>The declaration of an Infuse card: its Infused form and the Infuse number (the row's TAG_SCRIPT_DATA_NUM_1).</summary>
        public static Action<Card> Declare(string infusedId, int count) =>
            card => card.HandProgress = new HandProgressDefinition(infusedId, count, HandProgressMode.FriendlyMinionDeaths);

        private static bool Infuses(IPlayable card) => card?.Card.HandProgress?.Mode == HandProgressMode.FriendlyMinionDeaths;

        /// <summary>Sinfueled Golem keeps the Attack of the minions that Infused it in TAG_SCRIPT_DATA_NUM_2 while in the hand.</summary>
        private static bool CountsAttack(IPlayable card) => card.Card.HandProgress.TargetId == "REV_843t";

        /// <summary>Endlessly Infuse: the Infused form is the card itself, and each infusion adds 1 to its number in TAG_SCRIPT_DATA_NUM_2.</summary>
        private static bool IsEndless(IPlayable card) => Cards.FromId(card.Card.HandProgress.TargetId)?.HandProgress?.TargetId == card.Card.HandProgress.TargetId;

        internal static bool KeepDeckProgress(IPlayable card)
        {
            if (!Infuses(card) || card[DeckProgress] == 0) return false;
            card[DeckProgress] = 0;
            card.NativeTags.Remove(DeckProgress);
            return true;
        }

        private static bool AttendantOnBoard(Controller owner)
        {
            var attendant = Cards.FromId("MAW_031");
            return attendant != null && owner.BoardZone.Any(m => m.Card.IsSameCardAs(attendant) && !m.IsSilenced && !m.IsDormant && !m.Untouchable);
        }

        /// <summary>A friendly minion died (its controller's graveyard has it): every Infuse card in the hand, and in the deck while Afterlife Attendant is out, counts it.</summary>
        internal static void OnMinionDied(Minion dead)
        {
            var owner = dead.Controller;
            int attack = Math.Max(0, dead.AttackDamage);
            foreach (var card in owner.HandZone.ToArray())
            {
                if (!Infuses(card) || card.Zone != owner.HandZone || !Counts(card, dead)) continue;
                Count(card, attack, inDeck: false);
            }
            if (owner.DeckZone.IsEmpty || !AttendantOnBoard(owner)) return;
            foreach (var card in owner.DeckZone.ToArray())
                if (Infuses(card) && card.Zone == owner.DeckZone && Counts(card, dead)) Count(card, attack, inDeck: true);
        }

        /// <summary>"Infuse (N Beasts)": only the minions of that Race count (Totemic Evidence, Shadehound, All Fel Breaks Loose).</summary>
        private static readonly System.Collections.Generic.Dictionary<string, Race> RaceOf = new System.Collections.Generic.Dictionary<string, Race>(StringComparer.Ordinal)
        { ["MAW_003t"] = Race.TOTEM, ["MAW_009t"] = Race.BEAST, ["MAW_012t"] = Race.DEMON };

        private static bool Counts(IPlayable card, Minion dead) =>
            !RaceOf.TryGetValue(card.Card.HandProgress.TargetId, out var race) || dead.IsRace(race);

        private static void Count(IPlayable card, int attack, bool inDeck)
        {
            int remaining = card[GameTag.TAG_SCRIPT_DATA_NUM_1];
            if (remaining <= 0) return;
            if (CountsAttack(card)) card[GameTag.TAG_SCRIPT_DATA_NUM_2] = DamageArithmetic.Add(card[GameTag.TAG_SCRIPT_DATA_NUM_2], attack);
            card[GameTag.TAG_SCRIPT_DATA_NUM_1] = remaining - 1;
            if (inDeck) card[DeckProgress] = 1;
            if (remaining > 1) return;
            Upgrade(card, inDeck);
        }

        private static void Upgrade(IPlayable card, bool inDeck)
        {
            var definition = card.Card.HandProgress;
            int previous = card[GameTag.TAG_SCRIPT_DATA_NUM_2];
            bool endless = IsEndless(card);
            IPlayable result;
            if (inDeck)
            {
                // The Infused form takes the deck card's place, its counter (if it Infuses again) starting over.
                var target = Cards.FromId(definition.TargetId);
                result = Generic.ChangeEntityBlock(card.Controller, card, target, false);
                result.NativeTags.Remove(DeckProgress);
                result[GameTag.TAG_SCRIPT_DATA_NUM_1] = target[GameTag.TAG_SCRIPT_DATA_NUM_1];
            }
            else result = HandProgressRules.Upgrade(card);
            if (result == null) return;
            if (endless) result[GameTag.TAG_SCRIPT_DATA_NUM_2] = Math.Max(previous, result.Card[GameTag.TAG_SCRIPT_DATA_NUM_2]) + 1;
            else if (definition.TargetId == "REV_843t" && previous > 0)
                Generic.AddEnchantmentBlock(result.Game, Cards.FromId("REV_843e"), result, result, previous, previous);
        }
    }
}
