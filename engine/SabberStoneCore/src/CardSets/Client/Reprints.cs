using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using SabberStoneCore.Loader;
using SabberStoneCore.Model;

namespace SabberStoneCore.CardSets.Client
{
	/// <summary>Client reprints registered by dbfId; powers are shared with the unchanged legacy module.</summary>
	public static class Reprints
	{
		/// <summary>The card set of the 57 Core 2026 reprints (CORE). Every other reprint is a Wild copy a wave added.</summary>
		internal const int CoreSet = 1637;

		private static readonly Dictionary<int, int> Aliases = new Dictionary<int, int>();
		private static readonly IReadOnlyDictionary<int, int> Registry = new ReadOnlyDictionary<int, int>(Aliases);

		/// <summary>Client dbfId to original module dbfId.</summary>
		public static IReadOnlyDictionary<int, int> ByDbfId
		{
			get { _ = Cards.Count; return Registry; }
		}

		/// <summary>The Core 2026 reprints (set 1637), before the effect modules run, as they always were.</summary>
		internal static void Apply(Dictionary<string, Card> cards)
		{
			foreach (var definition in ClientOverlay.Data.Cards)
			{
				if (definition.OriginalId == null || AddedCards.Contains(definition.CardId)) continue;
				if (definition.Tags["183"] != CoreSet) throw new InvalidDataException("Reprint outside the Core set and every wave: " + definition.CardId);
				Link(cards, definition.CardId, definition.OriginalId, definition.OriginalDbfId).UseBehaviourFrom(cards[definition.OriginalId]);
			}
		}

		/// <summary>
		/// The reprints a wave added (<see cref="AddedCards"/>): Wild copies of a card the engine already plays. They run after the
		/// effect modules and the powered-up conditions, because many originals (the current Core cards) get their behaviour there,
		/// and take all of it: power and targeting (<see cref="Card.UseBehaviourFrom"/>), the flags a module sets (with the engine's
		/// own rule tags on the card, such as <see cref="Actions.CombatRules.Cleave"/>) and the hand glow.
		/// A row the file already had keeps its bytes, so it carries no originalId: its original is in <see cref="AddedCards.PriorRowReprints"/>.
		/// The original is a card from before every wave, or (from wave 2 on) a card of the reprint's own wave or an earlier one
		/// with a definition of its own: never a reprint itself.
		/// </summary>
		internal static void ApplyAdded(Dictionary<string, Card> cards)
		{
			var reprints = new HashSet<string>(AddedCards.PriorRowReprints.Keys, StringComparer.Ordinal);
			foreach (var definition in ClientOverlay.Data.Cards)
				if (definition.OriginalId != null && AddedCards.Contains(definition.CardId)) reprints.Add(definition.CardId);
			foreach (var definition in ClientOverlay.Data.Cards)
			{
				if (definition.OriginalId == null || !AddedCards.Contains(definition.CardId)) continue;
				if (definition.Tags["183"] == CoreSet) throw new InvalidDataException("Added reprint in the Core set: " + definition.CardId);
				Copy(Link(cards, definition.CardId, definition.OriginalId, definition.OriginalDbfId), cards[definition.OriginalId], reprints);
			}
			foreach (var pair in AddedCards.PriorRowReprints)
			{
				if (!cards.TryGetValue(pair.Value, out Card original)) throw new InvalidDataException("Invalid reprint module: " + pair.Key);
				Copy(Link(cards, pair.Key, pair.Value, original.AssetId), original, reprints);
			}
			// Prior rows that play as a Core card with no reprint link (AddedCards.PriorRowCopies): its behaviour, and their own flag
			// for the legacy random pools (the stub's; no pool a wave card could enter reads it).
			foreach (var pair in AddedCards.PriorRowCopies)
			{
				if (!cards.TryGetValue(pair.Key, out Card copy) || !cards.TryGetValue(pair.Value, out Card original)
					|| !AddedCards.PriorRows.Contains(pair.Key) || copy.Name != original.Name || copy.Type != original.Type)
					throw new InvalidDataException("Invalid prior-row copy: " + pair.Key);
				bool exclude = copy.ExcludeFromLegacyRandomPools;
				Copy(copy, original, reprints);
				copy.ExcludeFromLegacyRandomPools = exclude;
			}
		}

		private static Card Link(Dictionary<string, Card> cards, string id, string originalId, int originalDbfId)
		{
			if (!cards.TryGetValue(originalId, out Card original) || original.AssetId != originalDbfId || id == originalId
				|| !cards.TryGetValue(id, out Card reprint))
				throw new InvalidDataException("Invalid reprint module: " + id);
			Aliases.Add(reprint.AssetId, original.AssetId);
			return reprint;
		}

		// Tags at and above this one are the engine's own (rules a module or definition writes on the card), never a facts row's.
		private const int FirstEngineTag = 31000;

		private static void Copy(Card reprint, Card original, HashSet<string> reprints)
		{
			if (!original.Implemented || reprints.Contains(original.Id)
				|| AddedCards.Contains(original.Id) && (AddedCards.WaveOf(original.Id) < 2 || AddedCards.WaveOf(original.Id) > AddedCards.WaveOf(reprint.Id)))
				throw new InvalidDataException("Added reprint of an unimplemented card, a reprint or a card of a later wave: " + reprint.Id);
			reprint.UseBehaviourFrom(original);
			foreach (var tag in original.Tags.Where(t => (int)t.Key >= FirstEngineTag).ToArray()) reprint.Tags[tag.Key] = tag.Value;
			reprint.ExcludeFromLegacyRandomPools = original.ExcludeFromLegacyRandomPools;
			reprint.ConsumesHistory = original.ConsumesHistory;
			reprint.HealthCostCondition = original.HealthCostCondition;
			PoweredUp.Inherit(reprint, original);
			// Infuse (cards wave 5): a reprint Infuses into its original's Infused form.
			if (original.HandProgress != null && original.HandProgress.Mode == SabberStoneCore.Model.HandProgressMode.FriendlyMinionDeaths) reprint.HandProgress = original.HandProgress;
		}
	}
}
