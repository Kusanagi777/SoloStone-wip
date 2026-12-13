using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	/// <summary>
	/// Puts one random minion of exactly this cost and this minion type on the stack ("a random 3-Cost Beast"), from
	/// the match's summon pool, as RandomMinionTask does for cost alone. A snapshot fork type (SnapshotSchema.ForkExtensions).
	/// </summary>
	public class RandomRaceMinionOfCostTask : SimpleTask
	{
		public RandomRaceMinionOfCostTask(int cost, Race race)
		{
			Cost = cost;
			Race = race;
		}

		public int Cost { get; set; }
		public Race Race { get; set; }

		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			var pool = Cards.RandomPool(game, PoolDestination.Summon, source);
			if (!pool.TryMinionsOfCost(Cost, out List<Card> ofCost)) return TaskState.STOP;
			Race race = Race;
			// Retail counts a dual-type minion as both types; the frozen pool reads the primary race only (as RandomMinionTask).
			IReadOnlyList<Card> cardsList = ofCost.Where(p => pool.Legacy ? p.IsRaceForLegacyRandomPool(race) : p.IsRace(race)).ToList();
			cardsList = pool.WithoutSource(cardsList, source);
			cardsList = OfflineCardPools.ForGame(game, cardsList);
			if (cardsList.Count == 0) return TaskState.STOP;

			stack.Playables = new List<IPlayable>
			{
				Entity.FromCard(controller, cardsList.Choose(game.Random))
			};
			game.OnRandomHappened(true);
			return TaskState.COMPLETE;
		}
	}
}
