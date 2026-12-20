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
using SabberStoneCore.Actions;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	public class TransformMinionTask : SimpleTask
	{
		public TransformMinionTask(EntityType type, int costChange)
		{
			Type = type;
			CostChange = costChange;
		}

		public EntityType Type { get; set; }
		public int CostChange { get; set; }

		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			//System.Collections.Generic.IEnumerable<Card> cards = game.FormatType == FormatType.FT_STANDARD ? Cards.AllStandard : Cards.AllWild;
			var pool = Cards.RandomPool(game, PoolDestination.Transform, source, controller);
			Game g = game;
			IEntity s = source;
			// The pool never rolls the effect's own source (modern rule); legacy keeps the frozen bucket.
			// A run match never transforms into a card its generation filter blocks (step 9, generation hygiene).
			IReadOnlyList<Card> Minions(int cost) => pool.TryMinionsOfCost(cost, out List<Card> bucket)
				? OfflineCardPools.ForGame(g, pool.WithoutSource(bucket, s)) : System.Array.Empty<Card>();
			foreach (IPlayable p in IncludeTask.GetEntities(Type, in controller, source, target, stack?.Playables))
			{
				// Retail's cost-affected transform (CostTransformRules): an evolve is capped at 10, a minion of 11 or more keeps
				// its Cost, a devolve stops at 0, and a Cost with no minion rerolls at the nearest Cost that has one.
				// TierCost (upstream #192): board transforms read the printed Cost, scaled 1/2/4 for a Herald Soldier.
				int cost = CostTransformRules.ResolveCost(p is Minion minion ? HeraldRules.TierCost(minion) : p.Card.Cost, CostChange, c => Minions(c).Count > 0);
				if (cost < 0) continue;
				//Generic.TransformBlock.Invoke(p.Controller, minions.RandomElement(game.Random), p as Minion);
				Generic.ChangeEntityBlock(controller, p, Minions(cost).RandomElement(game.Random), true);
			}

			game.OnRandomHappened(true);

			return TaskState.COMPLETE;
		}
	}
}
