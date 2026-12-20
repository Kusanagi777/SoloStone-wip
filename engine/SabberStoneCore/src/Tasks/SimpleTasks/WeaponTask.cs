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
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	public class WeaponTask : SimpleTask
	{
		private readonly Card _card;
		private readonly bool _op;

		public WeaponTask(string cardId = null, bool opponent = false)
		{
			if (cardId != null)
				_card = Cards.FromId(cardId);

			_op = opponent;
		}

		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			if (_card == null && stack?.Playables.Count != 1) return TaskState.STOP;

			Controller c = _op ? controller.Opponent : controller;

			// Poisoned Blade (AT_034): the owner's Hero Power gives the equipped Blade +1 Attack instead of equipping a weapon.
			// Only a Hero Power as the source; every other WeaponTask (Battlecry, Deathrattle, spell) is untouched.
			// The +1 Attack is applied by the Hero Power activation itself (BasicHeroPowerRules.ApplyPoisonedBlade),
			// so every Hero Power charges the Blade, not only one whose task list reaches this task.
			if (_card != null && source is HeroPower power && power.Controller == c && c.Hero.Weapon?.Card.Id == "AT_034")
				return TaskState.COMPLETE;

			// WON_318 Poisoned Blade: the Hero Power gives the equipped weapon +1 Attack instead of replacing it
			if (!_op && source is HeroPower && c.Hero.Weapon is Weapon held && held.Card.HeroPowerBuffsWeapon && !held.ToBeDestroyed)
			{
				held[SabberStoneCore.Enums.GameTag.ATK] = held[SabberStoneCore.Enums.GameTag.ATK] + 1;
				return TaskState.COMPLETE;
			}
			Weapon weapon = _card != null
				? Entity.FromCard(c, _card) as Weapon
				: stack?.Playables[0] as Weapon;

			if (weapon == null)
				return TaskState.STOP;

			// A weapon picked from a Discover (LOOTA_841 Portable Forge, GILA_510) sits in the set-aside zone: it leaves it as it
			// is equipped, so no hidden zone keeps holding the equipped weapon (a fair view masks the set-aside zone).
			if (weapon.Zone != null && weapon.Zone.Type == SabberStoneCore.Enums.Zone.SETASIDE)
				weapon.Zone.Remove(weapon);

			weapon.Card.Power?.Aura?.Activate(weapon);
			weapon.Card.Power?.Trigger?.Activate(weapon);
			c.Hero.AddWeapon(weapon);

			return TaskState.COMPLETE;
		}
	}
}
