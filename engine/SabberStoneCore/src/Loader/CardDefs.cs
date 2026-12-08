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
using System.Collections.Generic;
using SabberStoneCore.CardSets;
using SabberStoneCore.CardSets.Standard;

namespace SabberStoneCore.src.Loader
{
	///// <summary>
	///// Interface for instances which support delayed removal.
	///// This interface is used to remove <see cref="OldEnchant"/>s after various
	///// effects were calculated.
	///// </summary>
	///// <seealso cref="Game.LazyRemoves"/>
	//public interface ILazyRemove
	//{
	//	/// <summary>Initiates removal of the implemented type.
	//	/// The instance will remove itself from the game.
	//	/// </summary>
	//	void Remove();
	//}

	internal class CardDefs
	{
		private static CardDefs _instance;

		/// <summary>
		/// Contains all defined powers.
		/// The index is the CARDID of the card which powers are defined.
		/// </summary>
		private readonly Dictionary<string, CardDef> _cardDefsDic;

		/// <summary>
		/// Private constructor as per Singleton pattern.
		/// </summary>
		private CardDefs()
		{
			_cardDefsDic = new Dictionary<string, CardDef>();

			// Standard
			CoreCardsGen.AddAll(_cardDefsDic);
			Expert1CardsGen.AddAll(_cardDefsDic);

			GilneasCardsGen.AddAll(_cardDefsDic);
			BoomsdayCardsGen.AddAll(_cardDefsDic);
			TrollCardsGen.AddAll(_cardDefsDic);
			DalaranCardsGen.AddAll(_cardDefsDic);
			UldumCardsGen.AddAll(_cardDefsDic);
			DragonsCardsGen.AddAll(_cardDefsDic);

			// Rest
			NaxxCardsGen.AddAll(_cardDefsDic);
			GvgCardsGen.AddAll(_cardDefsDic);
			BrmCardsGen.AddAll(_cardDefsDic);
			TgtCardsGen.AddAll(_cardDefsDic);
			LoeCardsGen.AddAll(_cardDefsDic);
			GangsCardsGen.AddAll(_cardDefsDic);
			KaraCardsGen.AddAll(_cardDefsDic);
			OgCardsGen.AddAll(_cardDefsDic);
			UngoroCardsGen.AddAll(_cardDefsDic);
			IcecrownCardsGen.AddAll(_cardDefsDic);
			LootapaloozaCardsGen.AddAll(_cardDefsDic);

			HofCardsGen.AddAll(_cardDefsDic);
			StandardProofCardsGen.AddAll(_cardDefsDic);
			// Cards wave 1: keyword-only cards (CardSets.Client.AddedCards).
			Wave1CardsGen.AddAll(_cardDefsDic);
			// Cards wave 2 (CardSets.Client.AddedCards.Wave2): after every set above, whose legacy definitions a VAN_ copy reads.
			Wave2ClassicACardsGen.AddAll(_cardDefsDic);
			Wave2ClassicBCardsGen.AddAll(_cardDefsDic);
			Wave2OutlandCardsGen.AddAll(_cardDefsDic);
			Wave2ScholomanceCardsGen.AddAll(_cardDefsDic);
			Wave2DarkmoonCardsGen.AddAll(_cardDefsDic);
			Wave2BarrensCardsGen.AddAll(_cardDefsDic);
			Wave2StormwindCardsGen.AddAll(_cardDefsDic);
			Wave2AlteracCardsGen.AddAll(_cardDefsDic);
			Wave2SunkenCityCardsGen.AddAll(_cardDefsDic);
			Wave2LichKingCardsGen.AddAll(_cardDefsDic);
			Wave2NathriaCardsGen.AddAll(_cardDefsDic);
			Wave2FestivalCardsGen.AddAll(_cardDefsDic);
			Wave2TitansCardsGen.AddAll(_cardDefsDic);
			Wave2BadlandsCardsGen.AddAll(_cardDefsDic);
			Wave2WorkshopCardsGen.AddAll(_cardDefsDic);
			Wave2PerilsCardsGen.AddAll(_cardDefsDic);
			Wave2SpaceCardsGen.AddAll(_cardDefsDic);
			// Cards wave 3 (CardSets.Client.AddedCards.Wave3): the rows the wave added; its prior rows are filled where their set is.
			Wave3CardsGen.AddAll(_cardDefsDic);
			Wave3Chunk2CardsGen.AddAll(_cardDefsDic);
			Wave3Chunk4CardsGen.AddAll(_cardDefsDic);
			// Cards wave 4 (CardSets.Client.AddedCards.Wave4), batch M1: its stubs are scripted in Wave4M1CardsGen, which also adds its new rows.
			Wave4M1CardsGen.AddAll(_cardDefsDic);
			// Cards wave 4, batch M2: Ashes of Outland, Demon Hunter Initiate and Scholomance Academy cards.
			Wave4M2CardsGen.AddAll(_cardDefsDic);
			// Cards wave 4, batch M3: Darkmoon Faire, Legacy and Classic-format copies, gift and event cards.
			Wave4M3CardsGen.AddAll(_cardDefsDic);
			// Cards wave 4, batch M4: Forged in the Barrens, its mini-set and an event card.
			Wave4M4CardsGen.AddAll(_cardDefsDic);
			// Cards wave 4, batch M5: United in Stormwind.
			Wave4M5CardsGen.AddAll(_cardDefsDic);
			// Cards wave 4, batch M6: Fractured in Alterac Valley and Onyxia's Lair.
			Wave4M6CardsGen.AddAll(_cardDefsDic);
			// Cards wave 4, batch M7: March of the Lich King and Path of Arthas.
			Wave4M7CardsGen.AddAll(_cardDefsDic);
			Wave4M8CardsGen.AddAll(_cardDefsDic);
			// Cards wave 4, batch M9: Voyage to the Sunken City.
			Wave4M9CardsGen.AddAll(_cardDefsDic);
			// Cards wave 4, batch M11: hidden Core copies.
			Wave4M11CardsGen.AddAll(_cardDefsDic);
			Wave4M12CardsGen.AddAll(_cardDefsDic);
			Wave4M13CardsGen.AddAll(_cardDefsDic);
			Wave4M14CardsGen.AddAll(_cardDefsDic);
			Wave4M15CardsGen.AddAll(_cardDefsDic);
			Wave4M16CardsGen.AddAll(_cardDefsDic);
			Wave4M17CardsGen.AddAll(_cardDefsDic);
			// Cards wave 5, batch H1: Infuse, Overheal, Manathirst, Counter and Cast When Drawn cards.
			Wave5H1CardsGen.AddAll(_cardDefsDic);
			Wave5H2SpellburstCardsGen.AddAll(_cardDefsDic);
			Wave5H2CorruptCardsGen.AddAll(_cardDefsDic);
			Wave5H3StarshipCardsGen.AddAll(_cardDefsDic);
			Wave5H4HonorableCardsGen.AddAll(_cardDefsDic);
			Wave5H4FrenzyCardsGen.AddAll(_cardDefsDic);
			Wave5H4TouristCardsGen.AddAll(_cardDefsDic);
			Wave5H5FinaleCardsGen.AddAll(_cardDefsDic);
			Wave5H5ExcavateCardsGen.AddAll(_cardDefsDic);
			Wave5H5QuickdrawCardsGen.AddAll(_cardDefsDic);
			Wave5H6DredgeCardsGen.AddAll(_cardDefsDic);
			Wave5H6ForgeCardsGen.AddAll(_cardDefsDic);
			Wave5H6WhizbangCardsGen.AddAll(_cardDefsDic);
			Wave5H7InvokeCardsGen.AddAll(_cardDefsDic);
			Wave5H7QuestCardsGen.AddAll(_cardDefsDic);
			Wave5H7TitanCardsGen.AddAll(_cardDefsDic);
			Wave6L1CardsGen.AddAll(_cardDefsDic);
			Wave6L2CardsGen.AddAll(_cardDefsDic);
			Wave6L3CardsGen.AddAll(_cardDefsDic);
			Wave6L4CardsGen.AddAll(_cardDefsDic);
			Wave6L5CardsGen.AddAll(_cardDefsDic);
			Wave6L6CardsGen.AddAll(_cardDefsDic);
			Wave7CardsGen.AddAll(_cardDefsDic);
			Wave8X1CardsGen.AddAll(_cardDefsDic);
			Wave8X2CardsGen.AddAll(_cardDefsDic);
			Wave8X3CardsGen.AddAll(_cardDefsDic);
			Wave9CardsGen.AddAll(_cardDefsDic);
			Wave10CardsGen.AddAll(_cardDefsDic);
			DormantCardsGen.AddAll(_cardDefsDic);

			// Dungeon Run mode: boss powers, boss passives, treasure enchantments (docs/design/dungeon-run.md).
			CardSets.DungeonRun.DungeonRunCardsGen.AddAll(_cardDefsDic);


		}

		/// <summary>
		/// Use the Singleton pattern to provide the same powers to each requester.
		/// </summary>
		public static CardDefs Instance => _instance ?? (_instance = new CardDefs());

		/// <summary>
		/// 
		/// </summary>
		/// <returns></returns>
		public IReadOnlyDictionary<string, CardDef> Get => _cardDefsDic;
	}
}
