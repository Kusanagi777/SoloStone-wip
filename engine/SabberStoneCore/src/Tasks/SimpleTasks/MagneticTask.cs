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
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.Tasks.SimpleTasks
{
	public class MagneticTask : SimpleTask
	{
		private readonly string _enchantmentId;

		/// <summary>
		/// Magnetizes the source to the Mech on its right with the enchantment row named the source's id plus "e". A reprint row
		/// (<see cref="Reprints"/>, such as CORE_BOT_312) shares its original's power and has no such row of its own, so it
		/// magnetizes with its original's (BOT_312e), the row the reprint's tag 2787 names.
		/// </summary>
		public MagneticTask() { }

		/// <summary>Magnetizes the source with the named enchantment row, for a card whose row is not its id plus "e".</summary>
		public MagneticTask(string enchantmentId)
		{
			_enchantmentId = enchantmentId;
		}

		public override TaskState Process(in Game game, in Controller controller, in IEntity source,
			in IPlayable target,
			in TaskStack stack = null)
		{
			var s = (Minion) source;

			if (s == null || !s.Card.Modular)
			{
				game.Log(LogLevel.ERROR, BlockType.POWER, "Magnetic", $"{source}'s not a Magnetic Minion");
				return TaskState.STOP;
			}

			Minion t;
			int pos = s.ZonePosition;
			if (pos < s.Controller.BoardZone.SlotCount - 1)
				t = s.Controller.BoardZone.HasLocations ? s.Controller.BoardZone.GetSlot(pos + 1) as Minion : s.Controller.BoardZone[pos + 1];
			else
				return TaskState.STOP;

			// TTN_087 Absorbent Parasite (cards wave 6): the row's tag 2859 names a second race the card Magnetizes to (Beasts)
			int extraRace = s.Card[(GameTag)2859];
			if (t == null || !t.IsRace(Race.MECHANICAL) && !(extraRace != 0 && t.IsRace((Race)extraRace)))
				return TaskState.STOP;

			if (game.History)
				s[GameTag.TAG_SCRIPT_DATA_NUM_1] = t.Id;

			Generic.AddEnchantmentBlock(game, Cards.FromId(_enchantmentId ?? BehaviourId(s.Card) + "e"), s, t, s.AttackDamage,
				s.BaseHealth, 0);

			// Aggregate triggers
			if (s.Power.Trigger != null)
			{
				if (t.ActivatedTrigger != null)
				{
					var aggregatedTrigger = new MultiTrigger(t.ActivatedTrigger, s.Power.Trigger);
					t.ActivatedTrigger.Remove();
					t.ActivatedTrigger = null;
					aggregatedTrigger.Activate(t);
				}
				else
				{
					s.Power.Trigger.Activate(t);
				}
			}

			Wave6Rules.AfterMagnetized(controller, t);

			// Tag 871 ??
			// Tag 1037 ??

			// Moves source to Setaside
			s.Controller.SetasideZone.Add(s.Zone.Remove(s));

			return TaskState.COMPLETE;
		}

		// The id of the card whose behaviour this is: a reprint's original, else the card itself.
		private static string BehaviourId(Card card) =>
			Reprints.ByDbfId.TryGetValue(card.AssetId, out int original) ? Cards.FromAssetId(original).Id : card.Id;
	}
}
