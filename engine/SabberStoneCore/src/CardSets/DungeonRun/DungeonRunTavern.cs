using System;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.DungeonRun
{
	// The retail Dalaran Heist, Bob's tavern (plan 2026-12-06 Task 6): the 14 tavern cards DALA_901-914, registered with family
	// 18 (the Heist's encounters; the registry has family slots 01-25 only). They are spells the run player plays in a tavern
	// visit (RunMatchPlan.Tavern); each reports run edits through RunHelpers, and a buff also lands on the board entity at once.
	// Their Costs and texts are the client's (0: Dismiss, You're All Fired!, Kindle, Brood; 1: the other ten, as the owner's
	// screenshot). A targeted card's play requirements are the engine's reading of its text ("Choose an enemy minion" /
	// "Choose a friendly minion"): a minion target of that side. The effects are in Actions/EncounterRules.Tavern.cs.
	public static partial class DungeonRunEncounters
	{
		/// <summary>The tavern cards (DALA_901-914), in id order.</summary>
		public static readonly string[] TavernCards =
		{
			"DALA_901", "DALA_902", "DALA_903", "DALA_904", "DALA_905", "DALA_906", "DALA_907",
			"DALA_908", "DALA_909", "DALA_910", "DALA_911", "DALA_912", "DALA_913", "DALA_914",
		};

		private static void Tavern()
		{
			var enemy = new[] { PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET };
			var friendly = new[] { PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET };
			TavernCard("DALA_901", enemy, (g, c, s, t, st) => EncounterRules.TavernRecruit(g, c, t));
			TavernCard("DALA_902", friendly, (g, c, s, t, st) => EncounterRules.TavernDismiss(g, c, t));
			TavernCard("DALA_903", null, (g, c, s, t, st) => EncounterRules.TavernTakeAChance(g, c));
			TavernCard("DALA_904", null, (g, c, s, t, st) => EncounterRules.TavernGoodFood(g));
			TavernCard("DALA_905", friendly, (g, c, s, t, st) => EncounterRules.TavernRightHandMan(g, c, t));
			TavernCard("DALA_906", null, (g, c, s, t, st) => EncounterRules.TavernRoundOfDrinks(g, c));
			TavernCard("DALA_907", null, (g, c, s, t, st) => EncounterRules.TavernRecruitAVeteran(g, c, s, st));
			TavernCard("DALA_908", friendly, (g, c, s, t, st) => EncounterRules.TavernTellAStory(g, c, t));
			TavernCard("DALA_909", null, (g, c, s, t, st) => EncounterRules.TavernAllFired(g, c));
			TavernCard("DALA_910", friendly, (g, c, s, t, st) => EncounterRules.TavernGang(g, c, t));
			TavernCard("DALA_911", null, (g, c, s, t, st) => EncounterRules.TavernSpellChoice(g, c, s, st, remove: true));
			TavernCard("DALA_912", null, (g, c, s, t, st) => EncounterRules.TavernBrood(g, c));
			TavernCard("DALA_913", friendly, (g, c, s, t, st) => EncounterRules.TavernTallTales(g, c, t));
			TavernCard("DALA_914", null, (g, c, s, t, st) => EncounterRules.TavernSpellChoice(g, c, s, st, remove: false));
		}

		private static void TavernCard(string id, PlayReq[] reqs, Action<Game, Controller, IEntity, IPlayable, TaskStack> effect) =>
			Add(id, EncounterCardKind.BossCard, () =>
			{
				var power = new Enchants.Power { PowerTask = new CustomTask((g, c, s, t, st) => effect(g, c, s, t, st)) };
				return reqs == null ? new CardDef(power) : new CardDef(Reqs(reqs), power);
			});
	}
}
