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
using SabberStoneCore.Actions;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	public class AttackTask : SimpleTask
	{
		private readonly EntityType _aType;
		private readonly EntityType _dType;
		internal EntityType DefenderType => _dType;

		public AttackTask(EntityType attacker, EntityType defender)
		{
			_aType = attacker;
			_dType = defender;
		}

		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			var attackers = IncludeTask.GetEntities(_aType, in controller, source, target, stack?.Playables);
			var defenders = IncludeTask.GetEntities(_dType, in controller, source, target, stack?.Playables);
			// Random/automatic casts (CastRandomSpellTask) can resolve without an attacker or defender.
			if (attackers.Count == 0 || defenders.Count == 0) return TaskState.STOP;
			var attacker = (ICharacter) attackers[0];
			var defender = (ICharacter) defenders[0];

			if (defender is Minion dormant && dormant.Untouchable) return TaskState.STOP;
            if (attacker is Minion sleeping && sleeping.Untouchable) return TaskState.STOP;
			// An attacker or defender that is out of play, mortally wounded or pending destroy takes part in no triggered attack:
			// nothing is proposed and no attack trigger fires (CombatRules.CanFight). Checked before the depth limit, so a skipped
			// attack never ends the game.
			if (!CombatRules.CanFight(attacker) || !CombatRules.CanFight(defender)) return TaskState.STOP;

			// The attack resolves inside this event, so a trigger its own combat feeds (Barricade Basher with Armorsmith) nests
			// here without end. Past Game.MaxTriggeredAttackDepth the game ends in a draw; after that no triggered attack runs,
			// which also keeps the unwinding linear when each level queued more than one attack.
			if (game.CycleBudgetExhausted) return TaskState.STOP;
			if (game.TriggeredAttackDepth >= Game.MaxTriggeredAttackDepth)
			{
				game.EndUnsettled($"Triggered attack depth limit={Game.MaxTriggeredAttackDepth}", game.Logging
					? $"{attacker} would start a triggered attack nested {Game.MaxTriggeredAttackDepth} deep; the game ends." : "");
				return TaskState.STOP;
			}

			EventMetaData temp = game.CurrentEventData;
			game.TriggeredAttackDepth++;
			try { Generic.AttackBlock.Invoke(attacker.Controller, attacker, defender, true, false); }
			finally { game.TriggeredAttackDepth--; }
			attacker.Controller.NumOptionsPlayedThisTurn--;
			game.CurrentEventData = temp;

			return TaskState.COMPLETE;
		}
	}
}
