#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
// SabberStone is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
#endregion
using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Actions;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	public class RandomCardTask : SimpleTask
	{
		private readonly CardSet _cardSet;
		private readonly CardType _cardType;
		private readonly GameTag[] _gameTagFilter;
		private readonly bool _opposite;
		private readonly Race _race;
		private readonly Rarity _rarity;

		private readonly EntityType _type;
		private readonly CardClass _cardClass;


		/// <summary>
		/// Choose a random card that fits the criterias.
		/// </summary>
		/// <param name="type">EntityType to choose the random card from.</param>
		/// <param name="opposite">If the card is for the opponent</param>
		public RandomCardTask(EntityType type, bool opposite = false) : this(type, CardType.INVALID, opposite)
		{
		}

		public RandomCardTask(EntityType type, CardType cardType, bool opposite = false)
		{
			_type = type;
			_cardType = cardType;
			_cardSet = CardSet.INVALID;
			_cardClass = CardClass.INVALID;
			_race = Race.INVALID;
			_rarity = Rarity.INVALID;
			_gameTagFilter = null;
			_opposite = opposite;
		}

		/// <summary>
		/// Choose a random card that fits the criterias.
		/// </summary>
		/// <param name="cardType">CardType filter</param>
		/// <param name="cardClass">Cardclass filter</param>
		/// <param name="gameTagFilter">GameTags that must be contained in the card</param>
		/// <param name="opposite">If the card is for the opponent</param>
		public RandomCardTask(CardType cardType, CardClass cardClass, Race race = Race.INVALID,
			Rarity rarity = Rarity.INVALID, GameTag[] gameTagFilter = null, bool opposite = false)
		{
			_type = EntityType.INVALID;
			_cardType = cardType;
			_cardClass = cardClass;
			_cardSet = CardSet.INVALID;
			_race = race;
			_rarity = rarity;
			_gameTagFilter = gameTagFilter;
			_opposite = opposite;
		}

		/// <summary>
		/// Choose a random card that fits the criterias.
		/// </summary>
		/// <param name="cardSet">CardSet to choose the random card from.</param>
		public RandomCardTask(CardSet cardSet)
		{
			_type = EntityType.INVALID;
			_cardType = CardType.INVALID;
			_cardClass = CardClass.INVALID;
			_cardSet = cardSet;
			_gameTagFilter = null;
			_opposite = false;
		}

		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			CardClass cardClass;

			switch (_type)
			{
				case EntityType.HERO:
					cardClass = controller.HeroClass;
					break;
				case EntityType.OP_HERO:
					cardClass = controller.Opponent.HeroClass;
					break;
				case EntityType.INVALID:
					cardClass = _cardClass;
					break;
				default:
					throw new NotImplementedException();
			}


			// A card for the opponent passes both sides' run generation filters (Game.GenerateFor).
			IReadOnlyList<Card> cardsList;
			using (game.GenerateFor(_opposite ? controller.Opponent : null))
				cardsList = GetCardList(source, _cardType, cardClass, _cardSet, _race, _rarity, _gameTagFilter, controller);

			// The match pool can hold no card for a filter (the frozen lists never did, except for DH/DK and run games
			// that filter generation): nothing to generate.
			if (cardsList.Count == 0)
			{
				stack.Playables = Array.Empty<IPlayable>();
				return TaskState.STOP;
			}

			IPlayable randomCard =
				Entity.FromCard(_opposite ? controller.Opponent : controller, cardsList.Choose(game.Random));
			stack.Playables = new []{randomCard};

			game.OnRandomHappened(true);

			return TaskState.COMPLETE;
		}

		public static IReadOnlyList<Card> GetCardList(IEntity source, CardType cardType = CardType.INVALID,
			CardClass cardClass = CardClass.INVALID, CardSet cardSet = CardSet.INVALID, Race race = Race.INVALID,
			Rarity rarity = Rarity.INVALID, GameTag[] gameTagFilter = null, Controller controller = null)
		{
			// Run games never generate a Secret for a side that excludes them (Game.BlocksGenerated) or a listed id
			// (ExcludedGeneratedIds), whichever pool the match draws from: every branch below applies the run filter.
			Game game = source.Game;
			bool filtered = game.FiltersGenerated;
			var pool = Cards.RandomPool(game, PoolDestination.Hand, source, controller);
			if (!pool.Legacy)
			{
				bool startedWithInvoke = InvokeRules.StartedWithInvoke(source.Controller);
				bool startedWithCthun = Wave10Rules.StartedWithCthun(source.Controller);
				// The match's pool: a multi-class card counts for every class it lists, a dual-type minion for both
				// types, and the generated card is never its own source. Both filters keep the pool's order.
				var matches = (cardClass == CardClass.INVALID ? pool.All : pool.ClassOnly(cardClass)).Where(p =>
					(cardType == CardType.INVALID || p.Type == cardType) &&
					(cardSet == CardSet.INVALID || p.Set == cardSet) &&
					(race == Race.INVALID || p.IsRace(race)) &&
					(rarity == Rarity.INVALID || p.Rarity == rarity) &&
					(gameTagFilter == null || Array.TrueForAll(gameTagFilter, gameTag => p.Tags.ContainsKey(gameTag))) &&
					!p.IsUngeneratedQuest && p[GameTag.QUEST] == 0 && !(filtered && game.BlocksGenerated(p))
					// Cards wave 5: Invoke cards only for a player who started with one or a Galakrond (Titans: the pool has none).
					&& InvokeRules.Generatable(p, startedWithInvoke)
					// Cards wave 10: the C'Thun group only for a player who started with one of its cards (the owner's rule).
					&& Wave10Rules.CthunGeneratable(p, startedWithCthun)).ToArray();
				return pool.WithoutSource(matches, source);
			}

			IEnumerable<Card> cards = source.Game.FormatType == FormatType.FT_STANDARD
				? Cards.AllStandard
				: Cards.AllWild;

			// DH/DK format pools is independent of the legacy global random pools and cache.
			if (cardClass == CardClass.DEMONHUNTER || cardClass == CardClass.DEATHKNIGHT)
				return Cards.FormatTypeClassCards(source.Game.FormatType)[cardClass].Where(p =>
					(p.Class == cardClass || cardClass == CardClass.DEATHKNIGHT && p[GameTag.MULTIPLE_CLASSES] != 0) && (cardType == CardType.INVALID || p.Type == cardType) &&
					(cardSet == CardSet.INVALID || p.Set == cardSet) &&
					(race == Race.INVALID || p.IsRace(race)) && (rarity == Rarity.INVALID || p.Rarity == rarity) &&
					(gameTagFilter == null || Array.TrueForAll(gameTagFilter, tag => p.Tags.ContainsKey(tag))) && !p.IsUngeneratedQuest && !(filtered && game.BlocksGenerated(p))).ToArray();

			// Uncached: a source-keyed process cache leaked the first game's format and filters.
			return cards.Where(p =>
				(cardType == CardType.INVALID || p.Type == cardType) &&
				(cardClass == CardClass.INVALID || p.Class == cardClass) &&
				(cardSet == CardSet.INVALID || p.Set == cardSet) &&
				(race == Race.INVALID || p.IsRaceForLegacyRandomPool(race)) &&
				(rarity == Rarity.INVALID || p.Rarity == rarity) &&
				(gameTagFilter == null ||
				 Array.TrueForAll(gameTagFilter, gameTag => p.Tags.ContainsKey(gameTag))) &&
				p[GameTag.QUEST] == 0 && !(filtered && game.BlocksGenerated(p))).ToArray();
		}
	}
}
