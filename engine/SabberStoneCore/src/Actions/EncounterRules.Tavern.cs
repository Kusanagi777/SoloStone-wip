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
				int placed = 0;
				foreach (int slot in tavern.PlayerSlots ?? new List<int>())
				{
					Card card = slot < deck.Count ? deck[slot]?.Card : null;
					if (card == null || card.Type != CardType.MINION || p.BoardZone.IsFull || placed >= tavern.PlayerBoardSize) continue;
					placed++;
					var minion = (Minion)Entity.FromCard(p, card);
					minion[TavernSlotTag] = slot + 1;
					Generic.SummonBlock.Invoke(g, minion, -1, p.Hero);
					string[] mods = plan.PlayerDeckSlots != null && slot < plan.PlayerDeckSlots.Count ? plan.PlayerDeckSlots[slot]?.Mods : null;
					foreach (string mod in mods ?? new string[0])
						if (minion.Zone == p.BoardZone) Generic.AddEnchantmentBlock(g, Cards.FromId(mod), p.Hero, minion);
				}
				foreach (Card card in (tavern.HostMinions ?? new List<Card>()).Take(Math.Max(0, tavern.HostBoardSize)))
					if (card != null && !host.BoardZone.IsFull) SummonHost(g, host, card, tavern);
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

		/// <summary>
		/// The run deck slots of the visit no edit of this match removed, in slot order; after a House Special (a replace-deck edit)
		/// only its kept slots (<see cref="RunTavern.KeepSlots"/>).
		/// </summary>
		private static List<int> LiveSlots(Game g, Func<IPlayable, bool> where = null)
		{
			IReadOnlyList<IPlayable> deck = RunHelpers.TavernDeck(g);
			var removed = new HashSet<int>(RunHelpers.RemovedSlots(g));
			bool replaced = g.RunResult?.Edits.Any(e => e.Op == RunEdit.OpReplaceDeck) == true;
			var kept = new HashSet<int>(HeistOf(g)?.Tavern?.KeepSlots ?? new List<int>());
			return Enumerable.Range(0, deck.Count).Where(i => deck[i] != null && !removed.Contains(i) && (!replaced || kept.Contains(i))
				&& (where == null || where(deck[i]))).ToList();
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

		/// <summary>
		/// DALA_912 Brood: "Fill the tavern with new minions." The host's board is replaced by <see cref="RunTavern.HostBoardSize"/>
		/// (4 by default) distinct minions of the visit's pool.
		/// </summary>
		internal static void TavernBrood(Game g, Controller c)
		{
			Controller host = c.Opponent;
			foreach (Minion m in host.BoardZone.ToArray()) LeaveBoard(m);
			var pool = (HeistOf(g)?.Tavern?.HostPool ?? new List<string>()).Distinct().Select(Cards.FromId).Where(card => card != null).ToList();
			foreach (Card card in Sample(g, pool, HeistOf(g)?.Tavern?.HostBoardSize ?? 4))
				if (!host.BoardZone.IsFull) SummonHost(g, host, card, HeistOf(g)?.Tavern);
		}

		/// <summary>One host minion onto the host's board; with <see cref="RunTavern.QuietHost"/> it is silenced at once, so its auras
		/// and triggers (VAC_440 Customs Enforcer's "cost (2) more") never touch the run player's tavern cards.</summary>
		private static void SummonHost(Game g, Controller host, Card card, RunTavern tavern)
		{
			var minion = (Minion)Entity.FromCard(host, card);
			Generic.SummonBlock.Invoke(g, minion, -1, host.Hero);
			if (tavern?.QuietHost == true && minion.Zone == host.BoardZone) minion.Silence();
		}

		// ------------------------------------------------------------------ the retail Tombs of Terror's tavern cards (plan Task 6)
		// Bazaar Bob's new cards (ULDA_601-608, ULDA_038) and the VIP cards (ULDA_504, ULDA_024, ULDA_607); ULDA_911 Kindle and
		// ULDA_912 Recruit run DALA_911's and DALA_901's effects. Pack Mule, Upgraded Pack Mule and Tea Time are also run treasures
		// of the combined mode: their scripts take these effects only in a tavern visit (IsTavern). Each reports run edits; a buff
		// also lands on the board entity at once. The readings are the plan's R10.

		private static RunTavern TavernOf(Game g) => HeistOf(g)?.Tavern;

		/// <summary>The cards of the visit's Discover pool <paramref name="name"/> (<see cref="RunTavern.DiscoverPools"/>), distinct, in pool order.</summary>
		private static List<Card> Pool(Game g, string name)
		{
			IList<string> ids = null;
			TavernOf(g)?.DiscoverPools?.TryGetValue(name, out ids);
			return (ids ?? new List<string>()).Distinct().Select(Cards.FromId).Where(card => card != null).ToList();
		}

		/// <summary>The run deck slot an add of this match lands in: the deck size plus the index of the add among this match's adds.</summary>
		private static int NextAddSlot(Game g) => g.Player1DeckSlotIds.Count + RunHelpers.AddCount(g);

		/// <summary>A Discover of up to three distinct <paramref name="pool"/> cards; <paramref name="pick"/> gets the chosen card. False when there is none.</summary>
		private static bool DiscoverFrom(Game g, Controller c, IEntity source, TaskStack stack, IReadOnlyList<Card> pool, Action<Game, Controller, Card> pick)
		{
			List<Card> offers = Sample(g, pool, 3);
			if (offers.Count == 0) return false;
			var task = new CustomTask((g2, c2, s2, t2, st2) =>
			{
				IPlayable chosen = st2?.Playables?.FirstOrDefault();
				if (chosen != null) pick(g2, c2, chosen.Card);
			});
			return new EffectContext(g, c.Id, source.Id, stack: stack).Discover(offers.ToArray(), ChoiceAction.STACK, task);
		}

		/// <summary>
		/// ULDA_601 Hiring Replacements: "Choose a friendly minion. Discover a minion to replace it in your Adventure Deck." The
		/// slot is removed (the minion leaves play) and the discovered minion added: remove@slot, add:minion. Nothing when the
		/// visit's minion pool is empty.
		/// </summary>
		internal static void TavernHiringReplacements(Game g, Controller c, IEntity source, IEntity target, TaskStack stack)
		{
			int slot = RunHelpers.TavernSlot(target as IPlayable);
			List<Card> pool = Pool(g, RunTavern.PoolMinion);
			if (slot < 0 || pool.Count == 0) return;
			RunHelpers.EditSlot(g, RunEdit.OpRemove, slot, null);
			LeaveBoard(target as Minion);
			DiscoverFrom(g, c, source, stack, pool, (g2, c2, card) => RunHelpers.EditAdd(g2, card.Id));
		}

		/// <summary>The minion type Party of Four reads (reading R10): the card's first race; INVALID when it has none.</summary>
		private static Race TypeOf(Card card) => card.Races.FirstOrDefault(r => r != Race.INVALID);

		/// <summary>A minion of type <paramref name="type"/> (Amalgams, Race ALL, are of every type).</summary>
		private static bool OfType(Card card, Race type) =>
			type != Race.INVALID && (card.Races.Contains(type) || card.Races.Contains(Race.ALL) || (type == Race.ALL && TypeOf(card) != Race.INVALID));

		/// <summary>Party of Four's replacements: <see cref="RunTavern.PoolTypedMinion"/>, or the minion pool when the visit gives none.</summary>
		private static List<Card> PartyPool(Game g)
		{
			List<Card> typed = Pool(g, RunTavern.PoolTypedMinion);
			return (typed.Count > 0 ? typed : Pool(g, RunTavern.PoolMinion)).Where(card => card.Type == CardType.MINION).ToList();
		}

		/// <summary>
		/// ULDA_604 Party of Four: "Discover a minion. Replace enemy minions with minions of that type." The offers are minions of
		/// the minion pool with a type that has replacements (a minion with no type is not offered); each host minion is replaced by
		/// one of that type, distinct while the type has enough, drawn uniformly. The host's board only, once; no run edit.
		/// </summary>
		internal static void TavernPartyOfFour(Game g, Controller c, IEntity source, TaskStack stack)
		{
			List<Card> replacements = PartyPool(g);
			List<Card> offers = Pool(g, RunTavern.PoolMinion).Where(card => card.Type == CardType.MINION && TypeOf(card) != Race.INVALID
				&& replacements.Any(r => OfType(r, TypeOf(card)))).ToList();
			DiscoverFrom(g, c, source, stack, offers, (g2, c2, chosen) =>
			{
				Controller host = c2.Opponent;
				Minion[] old = host.BoardZone.ToArray();
				List<Card> typed = PartyPool(g2).Where(r => OfType(r, TypeOf(chosen))).ToList();
				if (typed.Count == 0) return;
				foreach (Minion m in old) LeaveBoard(m);
				List<Card> picks = Sample(g2, typed, old.Length);
				while (picks.Count < old.Length) picks.Add(typed[g2.Random.Next(typed.Count)]);
				foreach (Card card in picks)
					if (!host.BoardZone.IsFull) Generic.SummonBlock.Invoke(g2, (Minion)Entity.FromCard(host, card), -1, host.Hero);
			});
		}

		/// <summary>
		/// ULDA_605 Fast Food: "Add all enemy minions to your Adventure Deck. They cost (1) less." Each is an add followed by an
		/// enchant ULDA_605e on its added slot (as DALA_906 Round of Drinks), and the enchantment lands on the host's minion now.
		/// </summary>
		internal static void TavernFastFood(Game g, Controller c)
		{
			Card satiated = Cards.FromId("ULDA_605e");
			foreach (Minion m in c.Opponent.BoardZone.ToArray())
			{
				int slot = NextAddSlot(g);
				RunHelpers.EditAdd(g, m.Card.Id);
				RunHelpers.EditSlot(g, RunEdit.OpEnchant, slot, "ULDA_605e");
				Generic.AddEnchantmentBlock(g, satiated, c.Hero, m);
			}
		}

		/// <summary>ULDA_603 Friendly Smith: "Discover a weapon from any class. Add it to your Adventure Deck with +2/+2." add:weapon, enchant@added:ULDA_603e.</summary>
		internal static void TavernFriendlySmith(Game g, Controller c, IEntity source, TaskStack stack) =>
			DiscoverFrom(g, c, source, stack, Pool(g, RunTavern.PoolWeapon).Where(card => card.Type == CardType.WEAPON).ToList(), (g2, c2, card) =>
			{
				int slot = NextAddSlot(g2);
				RunHelpers.EditAdd(g2, card.Id);
				RunHelpers.EditSlot(g2, RunEdit.OpEnchant, slot, "ULDA_603e");
			});

		/// <summary>ULDA_602 Study Break: "Discover a spell. Add it to your Adventure deck. It always starts in your hand." add:spell, opening@added.</summary>
		internal static void TavernStudyBreak(Game g, Controller c, IEntity source, TaskStack stack) =>
			DiscoverFrom(g, c, source, stack, Pool(g, RunTavern.PoolSpell).Where(card => card.Type == CardType.SPELL).ToList(), (g2, c2, card) =>
			{
				int slot = NextAddSlot(g2);
				RunHelpers.EditAdd(g2, card.Id);
				RunHelpers.EditSlot(g2, RunEdit.OpOpening, slot, null);
			});

		/// <summary>ULDA_019 Pack Mule in a tavern: "Reduce the Cost of your 10 starter cards by (1)." ULDA_019e on every live <see cref="RunTavern.StarterSlots"/> slot.</summary>
		internal static void TavernPackMule(Game g, Controller c)
		{
			var starters = new HashSet<int>(TavernOf(g)?.StarterSlots ?? new List<int>());
			foreach (int slot in LiveSlots(g).Where(starters.Contains)) EnchantSlot(g, c, slot, "ULDA_019e");
		}

		/// <summary>ULDA_024 Upgraded Pack Mule in a tavern: "Reduce the Cost of all cards in your deck by (1)." ULDA_024e on every live slot.</summary>
		internal static void TavernUpgradedPackMule(Game g, Controller c)
		{
			foreach (int slot in LiveSlots(g)) EnchantSlot(g, c, slot, "ULDA_024e");
		}

		/// <summary>ULDA_504 Tea Time in a tavern: "Gain 4 Mana Crystals and draw 2 extra cards for the next boss only." A next-fight edit.</summary>
		internal static void TavernTeaTime(Game g, int mana, int draws) => RunHelpers.EditRun(g, RunEdit.NextFight(mana, draws));

		/// <summary>
		/// ULDA_608 Do the Math: "Remove all cards from your Adventure deck that cost (2) or less." Every live slot whose card costs
		/// 2 or less with its run mods and this visit's enchantments (reading R10), in slot order; its board minion leaves play.
		/// </summary>
		internal static void TavernDoTheMath(Game g, Controller c)
		{
			foreach (int slot in LiveSlots(g, p => p.Cost <= 2))
			{
				RunHelpers.EditSlot(g, RunEdit.OpRemove, slot, null);
				foreach (Minion m in c.BoardZone.ToArray())
					if (RunHelpers.TavernSlot(m) == slot) LeaveBoard(m);
			}
		}

		/// <summary>
		/// ULDA_606 Work, Work!: "Remove a friendly minion from your Adventure Deck. Give adjacent minions +2/+2." Its board
		/// neighbours at the time (reading R10) get ULDA_606e: remove@slot, then enchant@left, enchant@right.
		/// </summary>
		internal static void TavernWorkWork(Game g, Controller c, IEntity target)
		{
			int slot = RunHelpers.TavernSlot(target as IPlayable);
			if (slot < 0 || !(target is Minion m) || m.Zone != c.BoardZone) return;
			int pos = m.ZonePosition;
			var neighbours = new[] { pos - 1, pos + 1 }.Where(i => i >= 0 && i < c.BoardZone.Count).Select(i => c.BoardZone[i]).ToList();
			RunHelpers.EditSlot(g, RunEdit.OpRemove, slot, null);
			LeaveBoard(m);
			foreach (Minion n in neighbours)
			{
				int at = RunHelpers.TavernSlot(n);
				if (at >= 0) EnchantSlot(g, c, at, "ULDA_606e", n);
			}
		}

		/// <summary>ULDA_038 Explorer Retraining: "Choose a new starting Hero Power." A choice of <see cref="RunTavern.PowerOptions"/>; the pick is a power edit.</summary>
		internal static void TavernExplorerRetraining(Game g, Controller c, IEntity source, TaskStack stack)
		{
			var options = (TavernOf(g)?.PowerOptions ?? new List<string>()).Distinct().Select(Cards.FromId).Where(card => card != null).ToArray();
			if (options.Length == 0) return;
			var task = new CustomTask((g2, c2, s2, t2, st2) =>
			{
				IPlayable chosen = st2?.Playables?.FirstOrDefault();
				if (chosen != null) RunHelpers.EditRun(g2, new RunEdit(RunEdit.OpPower, -1, chosen.Card.Id));
			});
			new EffectContext(g, c.Id, source.Id, stack: stack).Discover(options, ChoiceAction.STACK, task);
		}

		/// <summary>ULDA_607 House Special: "Replace your Adventure Deck with one of Bob's Bombastic Decks." replace-deck:<see cref="RunTavern.HouseSpecialDeck"/>.</summary>
		internal static void TavernHouseSpecial(Game g, Controller c)
		{
			RunTavern tavern = TavernOf(g);
			if (!HouseSpecialReady(tavern)) return;
			var kept = new HashSet<int>(tavern.KeepSlots ?? new List<int>());
			RunHelpers.EditRun(g, RunEdit.ReplaceDeck(tavern.HouseSpecialDeck));
			// The board minions of replaced slots leave play: no later card of the visit edits a slot the deck no longer has.
			foreach (Minion m in c.BoardZone.ToArray())
				if (RunHelpers.TavernSlot(m) >= 0 && !kept.Contains(RunHelpers.TavernSlot(m))) LeaveBoard(m);
		}

		private static bool HouseSpecialReady(RunTavern tavern) =>
			tavern != null && tavern.HouseSpecialDeck >= 0 && tavern.HouseSpecialDeck < (tavern.BombasticDecks?.Count ?? 0);

		/// <summary>ULDA_607 House Special cannot be played in a visit whose deck choice is open (owner question Q8: HouseSpecialDeck -1).</summary>
		internal static bool TavernBlocksPlay(IPlayable card) =>
			card?.Card.Id == HouseSpecialId && IsTavern(card.Game) && !HouseSpecialReady(TavernOf(card.Game));

		/// <summary>ULDA_607 House Special.</summary>
		public const string HouseSpecialId = "ULDA_607";
	}
}
