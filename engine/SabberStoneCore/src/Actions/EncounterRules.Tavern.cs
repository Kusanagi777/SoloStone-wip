using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.Actions
{
	// The retail Dalaran Heist, Bob's tavern as a match (plan 2026-12-06 Task 6; owner rulings Q6 and "Bob and Bolan follow-up
	// answers"). The run layer states the visit in RunMatchPlan.Tavern; DungeonRunSetup.Configure copies it into
	// GameConfig.Heist (immutable, shared by every clone). The run player goes first with the tavern cards in hand and Gold Mana
	// Crystals; neither side takes a mulligan, draws (RoomNoDraw from before the opening deal) or attacks (RoomNoAttack); the
	// host plays nothing (RoomNoPlay) and never takes a turn: the run player's End Turn ends the visit as a game the run player
	// wins with no loss (EndTavernVisit, before any end-of-turn effect). A concede ends it as a loss; the edits stay in the
	// match result either way. The tavern cards (DungeonRunTavern.cs) report run edits (RunHelpers); the only state is entity
	// tags: the room bits on each controller and TavernSlotTag on each board minion that stands for a run deck slot.
	public static partial class EncounterRules
	{
		/// <summary><see cref="RoomRules"/>: no character of the controller can attack (Bob's tavern).</summary>
		public const int RoomNoAttack = 8;

		/// <summary>No character of <paramref name="c"/> can attack now (Bob's tavern).</summary>
		public static bool NoAttacks(Controller c) => c != null && (c[RoomRules] & RoomNoAttack) != 0;

		private static RunHeist HeistOf(Game game) => game?.HeistOrNull;

		/// <summary>The match is a tavern visit (<see cref="RunMatchPlan.Tavern"/>).</summary>
		public static bool IsTavern(Game game) => HeistOf(game)?.Tavern != null;

		/// <summary>
		/// Game.BeginDraw, before the opening deal: a tavern visit's rooms (both sides draw nothing and attack with nothing, the
		/// host plays nothing) and Commander Bolan's (the boss draws nothing: an empty deck and no Fatigue). Nothing in any other
		/// match.
		/// </summary>
		internal static void BeforeOpeningDeal(Game game)
		{
			RunHeist heist = HeistOf(game);
			if (heist == null) return;
			if (heist.Tavern != null)
			{
				SetRoomRule(game.Player1, RoomNoDraw | RoomNoAttack, true);
				SetRoomRule(game.Player2, RoomNoDraw | RoomNoPlay | RoomNoAttack, true);
			}
			else if (heist.Quests.Count > 0) SetRoomRule(game.Player2, RoomNoDraw, true);
		}

		/// <summary>
		/// Game.MainEnd, first: the run player's End Turn in a tavern visit ends the game as a win with no loss (the host's
		/// hero leaves the table, EndWithNoLoss). True when it ended the game (MainEnd then does nothing else).
		/// </summary>
		internal static bool EndTavernVisit(Game game)
		{
			if (!IsTavern(game) || game.State == State.COMPLETE) return false;
			EndWithNoLoss(game.Player2);
			game.CheckDeadHeroes();
			return true;
		}

		/// <summary>
		/// Match start of a tavern visit (DungeonRunSetup.ApplyAfterStart, after the slot mods): the run player's board (each
		/// minion a new entity of its slot's card, tagged with its slot, with the slot's mods), the host's board, the run
		/// player's hand, and <see cref="RunTavern.Gold"/> Mana Crystals, in one history block.
		/// </summary>
		internal static void SetUpTavern(Game game, RunMatchPlan plan)
		{
			RunTavern tavern = plan.Tavern;
			Controller p = game.Player1, host = game.Player2;
			var setup = new CustomTask((g, c, s, t, stack) =>
			{
				IReadOnlyList<IPlayable> deck = RunHelpers.TavernDeck(g);
				foreach (int slot in tavern.PlayerSlots ?? new List<int>())
				{
					Card card = slot < deck.Count ? deck[slot]?.Card : null;
					if (card == null || card.Type != CardType.MINION || p.BoardZone.IsFull) continue;
					var minion = (Minion)Entity.FromCard(p, card);
					minion[TavernSlotTag] = slot + 1;
					Generic.SummonBlock.Invoke(g, minion, -1, p.Hero);
					string[] mods = plan.PlayerDeckSlots != null && slot < plan.PlayerDeckSlots.Count ? plan.PlayerDeckSlots[slot]?.Mods : null;
					foreach (string mod in mods ?? new string[0])
						if (minion.Zone == p.BoardZone) Generic.AddEnchantmentBlock(g, Cards.FromId(mod), p.Hero, minion);
				}
				foreach (Card card in tavern.HostMinions ?? new List<Card>())
					if (card != null && !host.BoardZone.IsFull) Generic.SummonBlock.Invoke(g, (Minion)Entity.FromCard(host, card), -1, host.Hero);
				foreach (Card card in tavern.Hand ?? new List<Card>())
					if (card != null && !p.HandZone.IsFull) Generic.AddHandPhase.Invoke(p, Entity.FromCard(p, card));
			});
			game.TaskQueue.Execute(setup, p, p.Hero, null, historyTrigger: true);
			game.ProcessTasks();
			p.BaseMana = tavern.Gold;
			p.UsedMana = 0;
			p.TemporaryMana = 0;
			game.DeathProcessingAndAuraUpdate();
		}

		// ------------------------------------------------------------------ the tavern cards' effects (DungeonRunTavern.cs)

		/// <summary>DALA_906 Round of Drinks' and every other enchant's run edit and its buff on the slot's entities now.</summary>
		private static void EnchantSlot(Game g, Controller c, int slot, string enchantment, IPlayable onBoard = null)
		{
			RunHelpers.EditSlot(g, RunEdit.OpEnchant, slot, enchantment);
			Card card = Cards.FromId(enchantment);
			IReadOnlyList<IPlayable> deck = RunHelpers.TavernDeck(g);
			if (slot < deck.Count && deck[slot] != null && deck[slot].Zone == c.DeckZone) Generic.AddEnchantmentBlock(g, card, c.Hero, deck[slot]);
			foreach (Minion m in c.BoardZone.ToArray())
				if (RunHelpers.TavernSlot(m) == slot) Generic.AddEnchantmentBlock(g, card, c.Hero, m);
			if (onBoard != null && RunHelpers.TavernSlot(onBoard) != slot && onBoard.Zone is Model.Zones.BoardZone)
				Generic.AddEnchantmentBlock(g, card, c.Hero, onBoard);
		}

		/// <summary>The run deck slots of the visit no edit of this match removed, in slot order.</summary>
		private static List<int> LiveSlots(Game g, Func<IPlayable, bool> where = null)
		{
			IReadOnlyList<IPlayable> deck = RunHelpers.TavernDeck(g);
			var removed = new HashSet<int>(RunHelpers.RemovedSlots(g));
			return Enumerable.Range(0, deck.Count).Where(i => deck[i] != null && !removed.Contains(i) && (where == null || where(deck[i]))).ToList();
		}

		/// <summary>Up to <paramref name="count"/> distinct items of <paramref name="items"/>, drawn uniformly with the game RNG, in draw order.</summary>
		internal static List<T> Sample<T>(Game g, IReadOnlyList<T> items, int count)
		{
			var left = items.ToList();
			var picked = new List<T>();
			while (picked.Count < count && left.Count > 0)
			{
				int i = g.Random.Next(left.Count);
				picked.Add(left[i]);
				left.RemoveAt(i);
			}
			return picked;
		}

		private static void LeaveBoard(Minion m)
		{
			if (m?.Zone == m?.Controller.BoardZone) m.Controller.SetasideZone.Add(m.Controller.BoardZone.Remove(m));
		}

		/// <summary>DALA_901 Recruit: "Choose an enemy minion. Add it to your Adventure Deck." (the minion stays on the host's board).</summary>
		internal static void TavernRecruit(Game g, Controller c, IEntity target)
		{
			if (target is Minion m && m.Controller != c) RunHelpers.EditAdd(g, m.Card.Id);
		}

		/// <summary>DALA_902 Dismiss: "Choose a friendly minion. Remove it from your Adventure Deck." The minion leaves play.</summary>
		internal static void TavernDismiss(Game g, Controller c, IEntity target)
		{
			int slot = RunHelpers.TavernSlot(target as IPlayable);
			if (slot < 0) return;
			RunHelpers.EditSlot(g, RunEdit.OpRemove, slot, null);
			LeaveBoard(target as Minion);
		}

		/// <summary>
		/// DALA_903 Take a Chance: "Reduce the cost of a random card in your Adventure Deck to (0)." A slot drawn uniformly from
		/// every slot this match did not remove, treasures included (Open O7, provisional reading).
		/// </summary>
		internal static void TavernTakeAChance(Game g, Controller c)
		{
			List<int> live = LiveSlots(g);
			if (live.Count == 0) return;
			EnchantSlot(g, c, live[g.Random.Next(live.Count)], "DALA_903e");
		}

		/// <summary>DALA_904 Good Food: "Increase your starting Health by 5."</summary>
		internal static void TavernGoodFood(Game g) => RunHelpers.AddHealthBonus(g, 5);

		/// <summary>DALA_905 Right Hand Man: "Choose a friendly minion. It always starts in your hand." (DALA_905e marks it now).</summary>
		internal static void TavernRightHandMan(Game g, Controller c, IEntity target)
		{
			int slot = RunHelpers.TavernSlot(target as IPlayable);
			if (slot < 0) return;
			RunHelpers.EditSlot(g, RunEdit.OpOpening, slot, null);
			Generic.AddEnchantmentBlock(g, Cards.FromId("DALA_905e"), c.Hero, (IPlayable)target);
		}

		/// <summary>
		/// DALA_906 Round of Drinks: "Add all enemy minions to your Adventure Deck. They gain +1/+1 for this run." Each is an add
		/// followed by an enchant whose slot is the run deck's size plus the add's index among this match's adds.
		/// </summary>
		internal static void TavernRoundOfDrinks(Game g, Controller c)
		{
			int deckSize = g.Player1DeckSlotIds.Count;
			Card merriment = Cards.FromId("DALA_906e");
			foreach (Minion m in c.Opponent.BoardZone.ToArray())
			{
				int slot = deckSize + RunHelpers.AddCount(g);
				RunHelpers.EditAdd(g, m.Card.Id);
				RunHelpers.EditSlot(g, RunEdit.OpEnchant, slot, "DALA_906e");
				Generic.AddEnchantmentBlock(g, merriment, c.Hero, m);
			}
		}

		/// <summary>DALA_907 Recruit a Veteran: "Discover a Legendary minion. Add it to your Adventure Deck." (3 offers of the visit's pool).</summary>
		internal static void TavernRecruitAVeteran(Game g, Controller c, IEntity source, TaskStack stack)
		{
			var pool = (HeistOf(g)?.Tavern?.LegendaryPool ?? new List<string>()).Distinct().Select(Cards.FromId).Where(card => card != null).ToList();
			List<Card> offers = Sample(g, pool, 3);
			var add = new CustomTask((g2, c2, s2, t2, st2) =>
			{
				IPlayable chosen = st2?.Playables?.FirstOrDefault();
				if (chosen != null) RunHelpers.EditAdd(g2, chosen.Card.Id);
			});
			new EffectContext(g, c.Id, source.Id, stack: stack).Discover(offers.ToArray(), ChoiceAction.STACK, add);
		}

		/// <summary>DALA_908 Tell a Story: "Give a friendly minion +2/+2 for this run."</summary>
		internal static void TavernTellAStory(Game g, Controller c, IEntity target) => EnchantTarget(g, c, target, "DALA_908e");

		/// <summary>DALA_913 Tall Tales: "Choose a friendly minion. It gains +4/+4 but costs (2) more for this run."</summary>
		internal static void TavernTallTales(Game g, Controller c, IEntity target) => EnchantTarget(g, c, target, "DALA_913e");

		private static void EnchantTarget(Game g, Controller c, IEntity target, string enchantment)
		{
			int slot = RunHelpers.TavernSlot(target as IPlayable);
			if (slot >= 0) EnchantSlot(g, c, slot, enchantment, target as IPlayable);
		}

		/// <summary>DALA_909 You're All Fired!: "Remove all friendly minions in play from your Adventure Deck." They leave play.</summary>
		internal static void TavernAllFired(Game g, Controller c)
		{
			foreach (Minion m in c.BoardZone.ToArray())
			{
				int slot = RunHelpers.TavernSlot(m);
				if (slot < 0) continue;
				RunHelpers.EditSlot(g, RunEdit.OpRemove, slot, null);
				LeaveBoard(m);
			}
		}

		/// <summary>
		/// DALA_910 The Gang's All Here!: "Choose a friendly minion. Add three new copies of it to your Adventure Deck." Plain
		/// copies of the slot's card (owner 2026-12-06: no mods).
		/// </summary>
		internal static void TavernGang(Game g, Controller c, IEntity target)
		{
			int slot = RunHelpers.TavernSlot(target as IPlayable);
			if (slot < 0) return;
			IReadOnlyList<IPlayable> deck = RunHelpers.TavernDeck(g);
			string id = slot < deck.Count && deck[slot] != null ? deck[slot].Card.Id : ((IPlayable)target).Card.Id;
			for (int i = 0; i < 3; i++) RunHelpers.EditAdd(g, id);
		}

		/// <summary>
		/// DALA_911 Kindle ("Look at four spells from your Adventure Deck. Choose one to remove.") and DALA_914 The Upper Hand ("Look
		/// at four spells from your deck. Reduce the cost of one by (3) for this run."): up to four distinct spell slots this
		/// match did not remove, drawn uniformly; the offer of each is tagged with its slot, the pick removes or enchants it.
		/// </summary>
		internal static void TavernSpellChoice(Game g, Controller c, IEntity source, TaskStack stack, bool remove)
		{
			IReadOnlyList<IPlayable> deck = RunHelpers.TavernDeck(g);
			List<int> slots = Sample(g, LiveSlots(g, p => p.Card.Type == CardType.SPELL), 4);
			if (slots.Count == 0) return;
			var pick = new CustomTask((g2, c2, s2, t2, st2) =>
			{
				IPlayable chosen = st2?.Playables?.FirstOrDefault();
				int slot = RunHelpers.TavernSlot(chosen);
				if (slot < 0) return;
				if (remove) RunHelpers.EditSlot(g2, RunEdit.OpRemove, slot, null);
				else EnchantSlot(g2, c2, slot, "DALA_914e");
			});
			if (!new EffectContext(g, c.Id, source.Id, stack: stack).Discover(slots.Select(i => deck[i].Card).ToArray(), ChoiceAction.STACK, pick)) return;
			Choice choice = c.Choice;
			while (choice.NextChoice != null) choice = choice.NextChoice;
			for (int i = 0; i < slots.Count && i < choice.Choices.Count; i++) g.IdEntityDic[choice.Choices[i]][TavernSlotTag] = slots[i] + 1;
		}

		/// <summary>DALA_912 Brood: "Fill the tavern with new minions." The host's board is replaced by four distinct minions of the visit's pool.</summary>
		internal static void TavernBrood(Game g, Controller c)
		{
			Controller host = c.Opponent;
			foreach (Minion m in host.BoardZone.ToArray()) LeaveBoard(m);
			var pool = (HeistOf(g)?.Tavern?.HostPool ?? new List<string>()).Distinct().Select(Cards.FromId).Where(card => card != null).ToList();
			foreach (Card card in Sample(g, pool, 4))
				if (!host.BoardZone.IsFull) Generic.SummonBlock.Invoke(g, (Minion)Entity.FromCard(host, card), -1, host.Hero);
		}
	}
}
