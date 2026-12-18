using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>Submitted selections become controller payloads before any game action.</summary>
    public static class DeckbuildingRules
    {
        public const string Beatrix = "JAIL_397", Underbelly = "JAIL_831";
        /// <summary>ETC_080 E.T.C., Band Manager (cards wave 6): "While building your deck, assemble a band of 3 cards" (any collectible cards).</summary>
        public const string Band = "ETC_080";
        /// <summary>
        /// TOY_330 Zilliax Deluxe 3000 (cards wave 9, the owner's rules): "While building your deck, customize your very own Zilliax Deluxe
        /// 3000!" Its sideboard is two different Modules and one art piece (cosmetic); in the game each Zilliax of the deck is the combined
        /// card (GeneratedDefinitionRules.Zilliax). A deck with a Zilliax that is not customized is refused (Validate).
        /// </summary>
        public const string Zilliax = "TOY_330";
        public static bool HasSideboard(string source) => source == Beatrix || source == Underbelly || source == Band || source == Zilliax;
        public static int SlotCount(string source) => source == Beatrix ? 1 : source == Underbelly || source == Band || source == Zilliax ? 3 : 0;
        public static bool Eligible(string source, Card card, FormatType format)
        {
            if (source == Zilliax)
                return card != null && card.Implemented && (GeneratedDefinitionRules.ZilliaxModules.Contains(card.Id) || GeneratedDefinitionRules.ZilliaxArt.Contains(card.Id));
            if (source == Band)
                // Cards wave 9: Zilliax Deluxe 3000 is on E.T.C.'s blacklist (the owner's rules).
                return card != null && card.Collectible && card.Implemented && card.Type != CardType.HERO_POWER && card.Type != CardType.ENCHANTMENT && card.Id != Zilliax && card.Id != "BOT_914"
                    && (format == FormatType.FT_WILD || format == FormatType.FT_STANDARD && StandardSets.CollectibleIds.Contains(card.Id));
            if (card == null || !card.Collectible || !card.Implemented || card.Type != CardType.MINION) return false;
            if (format != FormatType.FT_WILD && (format != FormatType.FT_STANDARD || !StandardSets.CollectibleIds.Contains(card.Id))) return false;
            if (source == Beatrix) return card.Cost == 2 && CardClassRules.IsAllowedInDeck(card, CardClass.PALADIN);
            int mask = card[GameTag.MULTIPLE_CLASSES];
            return source == Underbelly && (card.Races.Contains(Race.BEAST) || card.Races.Contains(Race.ALL))
                && card.Class != CardClass.HUNTER && card.Class != CardClass.NEUTRAL && card.Class != CardClass.INVALID
                && card.MultiClassGroup == 0 && (mask == 0 || (mask & (mask - 1)) == 0);
        }
        public static void Validate(IEnumerable<string> main, IReadOnlyDictionary<string, string[]> sideboards,
            FormatType format, bool complete = true, bool drafted = false)
        {
            var ids = main.ToArray();
            if (format == FormatType.FT_CLASSIC)
            {
                if (ids.Length > 30 || (complete && ids.Length != 30))
                    throw new InvalidOperationException("Classic decks require 30 main-deck cards.");
                if (sideboards != null && sideboards.Count != 0)
                    throw new InvalidOperationException("Classic decks cannot have sideboards.");
                foreach (var copies in ids.GroupBy(id => id, StringComparer.Ordinal))
                {
                    if (copies.Key == null || !copies.Key.StartsWith("VAN_", StringComparison.Ordinal))
                        throw new InvalidOperationException("Invalid Classic card: " + copies.Key);
                    var card = Cards.FromId(copies.Key);
                    if (!Cards.IsFormatLegal(card, format) || (!drafted && copies.Count() > card.MaxAllowedInDeck))
                        throw new InvalidOperationException("Invalid Classic deck entry: " + copies.Key);
                }
                return;
            }
            foreach (var row in sideboards ?? new Dictionary<string, string[]>())
            {
                if (!HasSideboard(row.Key) || !ids.Contains(row.Key) || row.Value == null || row.Value.Length > SlotCount(row.Key)
                    || row.Value.Any(id => id == null || !Eligible(row.Key, Cards.FromId(id), format)))
                    throw new InvalidOperationException("Invalid deckbuilding sideboard.");
                if (row.Value.GroupBy(id => id).Any(g => g.Count() > (Cards.FromId(g.Key).Rarity == Rarity.LEGENDARY ? 1 : 2)))
                    throw new InvalidOperationException("Sideboard exceeds copy limit.");
                if (row.Key == Beatrix && row.Value.Any(ids.Contains))
                    throw new InvalidOperationException("Beatrix selection cannot also appear in the main deck.");
                if (row.Key == Zilliax && (complete || row.Value.Length == SlotCount(Zilliax))
                    && (row.Value.Count(GeneratedDefinitionRules.ZilliaxModules.Contains) != 2
                        || row.Value.Where(GeneratedDefinitionRules.ZilliaxModules.Contains).Distinct().Count() != 2 || row.Value.Count(GeneratedDefinitionRules.ZilliaxArt.Contains) != 1))
                    throw new InvalidOperationException("A Zilliax needs two different Modules and one art piece.");
            }
            if (complete)
                foreach (string source in ids.Where(HasSideboard).Distinct())
                    if (sideboards == null || !sideboards.TryGetValue(source, out var slots) || slots.Length != SlotCount(source))
                        throw new InvalidOperationException("Missing sideboard selections for " + source);
        }
        internal static void Bind(Controller owner, IReadOnlyDictionary<string, string[]> sideboards, FormatType format, bool drafted)
        {
            Validate(owner.DeckCards.Select(c => c.Id), sideboards, format, drafted: drafted);
            if (format == FormatType.FT_CLASSIC &&
                (!Cards.HeroClasses.Contains(owner.BaseClass) ||
                 owner.DeckCards.Any(card => !CardClassRules.IsAllowedInDeck(card, owner.BaseClass))))
                throw new InvalidOperationException("Invalid class for Classic deck.");
            if (sideboards == null) return;
            foreach (var row in sideboards.OrderBy(row => row.Key, StringComparer.Ordinal))
            {
                if (row.Key == Zilliax) continue; // the deck cards were made combined (DeckCard)
                foreach (string id in row.Value)
                    PayloadRules.StoreCard(owner, Cards.FromId(row.Key).AssetId, Cards.FromId(id), 0);
            }
        }
        /// <summary>
        /// The card a starting deck's entry is made of: a Zilliax becomes the combined card of the art piece and the two Modules of its
        /// sideboard, in the sideboard's order (an invalid or missing selection leaves it as it is: Bind's validation refuses the deck).
        /// </summary>
        internal static Card DeckCard(Card card, IReadOnlyDictionary<string, string[]> sideboards)
        {
            if (card?.Id != Zilliax || sideboards == null || !sideboards.TryGetValue(Zilliax, out var selection) || selection == null) return card;
            var modules = selection.Where(GeneratedDefinitionRules.ZilliaxModules.Contains).Distinct().Select(Cards.FromId).ToArray();
            var art = selection.Where(GeneratedDefinitionRules.ZilliaxArt.Contains).Select(Cards.FromId).ToArray();
            if (modules.Length != 2 || art.Length != 1 || selection.Length != SlotCount(Zilliax)) return card;
            return GeneratedDefinitionRules.Zilliax(art[0], modules[0], modules[1]);
        }
        public static IPlayable[] Remaining(Controller owner, string source) => PayloadRules.Entries(owner, Cards.FromId(source).AssetId);
        internal static void Prepare(Game game)
        {
            foreach (var owner in new[] { game.Player1, game.Player2 })
            {
                var selected = Remaining(owner, Beatrix).SingleOrDefault();
                if (selected == null || selected[PayloadRules.Value] != 0) continue;
                selected[PayloadRules.Value] = 1;
                var creator = owner.DeckZone.First(p => p.Card.Id == Beatrix);
                for (int i = 0; i < 10; i++)
                    Entity.FromCard(owner, selected.Card, new EntityData {
                        [GameTag.CREATOR] = creator.Id, [GameTag.DISPLAYED_CREATOR] = creator.Id
                    }, owner.DeckZone);
            }
        }
        public static void Receive(Controller owner, IPlayable offer)
        {
            if (offer == null) return;
            var slot = Remaining(owner, Underbelly).FirstOrDefault(p => p.Card.Id == offer.Card.Id);
            if (slot == null) return;
            PayloadRules.Remove(slot);
            // A fresh result retains its additive discount through normal hand-entry and overflow policy.
            var result = Entity.FromCard(owner, offer.Card, new EntityData { [GameTag.ZONE] = (int)Zone.HAND,
                [GameTag.CREATOR] = offer[GameTag.CREATOR], [GameTag.DISPLAYED_CREATOR] = offer[GameTag.DISPLAYED_CREATOR] });
            SabberStoneCore.Enchants.Effects.ReduceCost(3).ApplyTo(result);
            result[GameTag.ZONE] = (int)Zone.HAND;
            if (!DrawReplacementRules.RetainOverdraw(owner, result)) Generic.AddHandPhase(owner, result);
        }
    }
}
