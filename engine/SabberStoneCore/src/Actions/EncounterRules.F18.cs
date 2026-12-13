using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.Actions
{
	// Phase 8, family 18 (Dalaran Heist bosses E and the Heist finale): the engine rules three of its powers need.
	//   ShortTurnSeconds     a player's short turn timer (the client's TIMEOUT tag): Nozdormu the Eternal's 15 seconds and
	//                        Magistrix Norroa's Kaironomaly, "Your opponent has 25 seconds to take their turn". NativeMatch reads
	//                        it for the human's and the NPC's turn clock; the engine itself has no clock.
	//   PreventsSelfDamage   Kazamon Steelskin's Steelskin, "You can't damage yourself" (tag SelfDamageImmune on the hero power,
	//                        in the tag table of EncounterRules.cs), read by Character.TakeDamage.
	//   SwapLeftmostWithDeck Marei Loom's Next..., "Swap the left-most card in each player's hand with one in their deck".
	// All of it reads live state or one private card tag, so clones and AI simulations replay it.
	public static partial class EncounterRules
	{
		/// <summary>Kaironomaly (DALA_BOSS_43p): the run player's turn timer, in seconds.</summary>
		public const int KaironomalySeconds = 25;

		/// <summary>The client's ordinary turn timer of a middle-game turn (Game.StartGame sets TIMEOUT 75); a timer below <see cref="ShortTurnBelow"/> is a short one.</summary>
		public const int ShortTurnBelow = 45;

		/// <summary>
		/// The short turn timer <paramref name="c"/> plays under, in seconds, or 0 for the ordinary clock: its own TIMEOUT tag
		/// (the base value an effect wrote, without controller auras) when it is below <see cref="ShortTurnBelow"/> (Nozdormu the
		/// Eternal: 15; Kaironomaly: 25), else 0. A TIMEOUT aura (classic Nozdormu, EX1_560: SET -55) is not read: it never shortened
		/// a turn in NativeMatch and must neither make one short nor cancel Kaironomaly's. NativeMatch ends a turn whose short timer
		/// ran out, whether or not the player's own Turn Timer option is on (as it did for 15 alone).
		/// </summary>
		public static int ShortTurnSeconds(Controller c)
		{
			if (c == null) return 0;
			int t = c[GameTag.TIMEOUT] - c.ControllerAuraEffects[GameTag.TIMEOUT];
			return t > 0 && t < ShortTurnBelow ? t : 0;
		}

		/// <summary>
		/// Kaironomaly at the start of <paramref name="opponent"/>'s turn: its timer becomes <see cref="KaironomalySeconds"/>
		/// unless a shorter one holds already (Nozdormu the Eternal's 15 stays 15).
		/// </summary>
		public static void ShortenTurn(Controller opponent, int seconds)
		{
			if (opponent == null || seconds <= 0) return;
			int current = ShortTurnSeconds(opponent);
			if (current > 0 && current <= seconds) return;
			opponent.TimeOut = seconds;
		}

		/// <summary>
		/// Character.TakeDamage, for a hit on a hero, before its other damage rules: the hit is prevented when the hero's own
		/// hero power carries <see cref="SelfDamageImmune"/> and <paramref name="source"/> is controlled by the hero's controller
		/// (Kazamon Steelskin's Steelskin, "You can't damage yourself"). Nothing is dealt: no damage, no Armor lost, no damage
		/// event. Fatigue is the game's rule, not a source of the player's (the engine deals it with the hero itself as the
		/// source): it still hurts.
		/// </summary>
		public static bool PreventsSelfDamage(Hero hero, IPlayable source)
		{
			if (hero == null || source == null || source == hero || source.Controller != hero.Controller) return false;
			HeroPower power = hero.HeroPower;
			return power != null && power[SelfDamageImmune] > 0;
		}

		/// <summary>
		/// Marei Loom's Next... for one player <paramref name="c"/>: with a card in hand and one in deck, a random card of the
		/// deck (the game RNG, picked first) leaves it, the left-most hand card is shuffled into the deck (as a card returned
		/// to a deck, it loses its hand enchantments; an Echo copy stops being one), and the deck card takes the left-most hand slot. The player sees the
		/// new card (its hand entry is the ordinary one); what the opponent believed about the player's hand and deck is reset
		/// (RunHelpers.BeliefReset), so a fair search never learns a hidden card it did not see. False when nothing moved.
		/// </summary>
		public static bool SwapLeftmostWithDeck(Controller c, IEntity source)
		{
			Game g = c.Game;
			if (g.State == State.COMPLETE || c.HandZone.Count == 0 || c.DeckZone.Count == 0) return false;
			IPlayable pick = c.DeckZone[g.Random.Next(c.DeckZone.Count)];
			g.OnRandomHappened(true);
			IPlayable left = c.HandZone[0];
			IPlayable taken = c.DeckZone.Remove(pick);
			c.HandZone.ShrinkHold++;
			IPlayable back = c.HandZone.Remove(left);
			back.Reset();
			// An Echo copy (a ghostly card, removed from the hand at the end of the turn) that goes into the deck is an ordinary
			// card there: it leaves the game's ghostly list, which names hand cards only.
			g.GhostlyCards.Remove(back.Id);
			Generic.ShuffleIntoDeck(c, source, back);
			using (g.Facts.HandEntry(taken, HistoryHandEntryKind.Other, Zone.DECK))
			{
				if (g.History)
				{
					var show = PowerHistoryBuilder.ShowEntity(taken);
					if (show.Entity.Tags[GameTag.ZONE] == (int)Zone.DECK) show.Entity.Tags[GameTag.ZONE] = (int)Zone.HAND;
					g.PowerHistory.Add(show);
				}
				c.HandZone.Add(taken, 0);
			}
			c.HandZone.ShrinkHold--;
			RunHelpers.BeliefReset(c, RunBeliefZones.HandAndDeck);
			return true;
		}

		// ------------------------------------------------------------------ Commander Bolan's quests (the retail Heist, plan Task 7)
		// The run layer states the quests in RunMatchPlan.BossQuests (dal-v1.json "bolan.quests", a SoloStone adaptation table,
		// owner 2026-12-06: the June-2019 working design). A Quest! (DALA_BOSS_75p) is cast by rule on Bolan's first turn and gives
		// one quest drawn uniformly (game RNG) as its enchantment on the run player (QuestStart on it: the Bolan turn it was given).
		// At the start of each of Bolan's turns every active quest's steps for that quest turn summon (a minion a quest summons
		// carries QuestOf). O6 (owner 2026-12-06, revised at the close-out): a summon with no room waits and lands at the start of
		// Bolan's next turn with a free space, nothing is skipped: the escort (QuestEscortPending; its survival turn counts from
		// when it lands, QuestEscortTurn) and every Bolan-side summon (QuestBossPending, a kill target included, so its quest stays
		// winnable; a waiting random Murloc is drawn when it lands). Waiting summons land before the turn's own steps. After every death
		// pass (ResolveHeroForms, also at each turn start): the escort's death loses the game (EndWithLoss); a quest whose KillAll
		// cards were each summoned, whose last such step has run (TAG_SCRIPT_DATA_NUM_2 on its enchantment: the last quest turn
		// whose steps ran) and of which none is alive, or whose living escort reached its
		// survival turn, completes: EndWithNoLoss(Bolan). Several quests may be active; the first completion ends the game once.

		/// <summary>The run player's turn number (the run player goes first: game turn 2k-1 is its turn k).</summary>
		private static int RunPlayerTurn(Game g) => (g.Turn + 1) / 2;

		/// <summary>A Quest! casts by rule: the plan has quests, the power was not used yet and no quest is active.</summary>
		public static bool QuestToGive(Controller c)
		{
			RunHeist heist = HeistOf(c?.Game);
			return heist != null && heist.Quests.Count > 0 && DungeonRunEncounters.AutoCasts(c.Hero?.HeroPower) == 0 && ActiveQuests(c.Game).Count == 0;
		}

		/// <summary>A Quest!'s effect: one of the plan's quests, drawn uniformly with the game RNG, given to the run player.</summary>
		internal static void GiveRandomQuest(Game g, IEntity source)
		{
			RunHeist heist = HeistOf(g);
			if (heist == null || heist.Quests.Count == 0) return;
			GiveQuest(g, g.Random.Next(heist.Quests.Count), source);
		}

		/// <summary>
		/// Gives the run player the plan's quest <paramref name="index"/> (once: a quest already active is not given again). In
		/// Bolan's turn its first steps summon at once; given in the run player's turn, it starts at Bolan's next turn.
		/// </summary>
		public static void GiveQuest(Game g, int index, IEntity source = null)
		{
			RunHeist heist = HeistOf(g);
			if (heist == null || index < 0 || index >= heist.Quests.Count || g.State == State.COMPLETE) return;
			RunQuest quest = heist.Quests[index];
			Controller player = g.Player1;
			if (player.AppliedEnchantments?.Any(e => e.Card.Id == quest.Enchantment) == true) return;
			QuestRules.AddPlayerEffect(player, source as IPlayable ?? g.Player2.Hero, quest.Enchantment);
			Enchantment mark = player.AppliedEnchantments.Last(e => e.Card.Id == quest.Enchantment);
			bool bolansTurn = g.CurrentPlayer == g.Player2;
			mark[QuestStart] = bolansTurn ? g.Turn / 2 : (g.Turn + 1) / 2;
			if (bolansTurn) QuestSteps(g, index, mark, 1);
		}

		/// <summary>The active quests: (index in the plan, its enchantment on the run player), in the order they were given.</summary>
		public static IReadOnlyList<KeyValuePair<int, Enchantment>> ActiveQuests(Game g)
		{
			RunHeist heist = HeistOf(g);
			var active = new List<KeyValuePair<int, Enchantment>>();
			if (heist == null || heist.Quests.Count == 0 || g.Player1.AppliedEnchantments == null) return active;
			foreach (Enchantment e in g.Player1.AppliedEnchantments)
			{
				if (e[QuestStart] == 0) continue;
				for (int i = 0; i < heist.Quests.Count; i++)
					if (heist.Quests[i].Enchantment == e.Card.Id) { active.Add(new KeyValuePair<int, Enchantment>(i, e)); break; }
			}
			return active;
		}

		/// <summary>
		/// Game.MainStart, after the turn-start draw and before Bolan's rule cast: at the start of Bolan's turn every quest given
		/// on an earlier Bolan turn summons its steps for this quest turn (a quest given now summons from A Quest!).
		/// </summary>
		internal static void QuestTurnStart(Game game)
		{
			RunHeist heist = HeistOf(game);
			if (heist == null || heist.Quests.Count == 0 || game.State == State.COMPLETE || game.CurrentPlayer != game.Player2) return;
			int bolan = game.Turn / 2;
			var due = ActiveQuests(game).Where(q => q.Value[QuestStart] < bolan).ToList();
			if (due.Count == 0) return;
			var steps = new CustomTask((g, c, s, t, stack) =>
			{
				foreach (var q in due) QuestSteps(g, q.Key, q.Value, bolan - q.Value[QuestStart] + 1);
			});
			game.TaskQueue.Execute(steps, game.Player2, game.Player2.Hero, null, historyTrigger: true);
			game.ProcessTasks();
		}

		private static readonly Lazy<Card[]> CollectibleMurlocs = new Lazy<Card[]>(() => Cards.All
			.Where(c => c.Collectible && c.Type == CardType.MINION && (c.Races.Contains(Race.MURLOC) || c.Races.Contains(Race.ALL)))
			.OrderBy(c => c.Id, System.StringComparer.Ordinal).ToArray());

		/// <summary>"random-murloc": a collectible Murloc the run's generation filter lets Bolan summon (scripted, not excluded), or null.</summary>
		private static Card RandomMurloc(Game g, Controller boss)
		{
			Card[] pool;
			using (g.GenerateFor(boss))
				pool = CollectibleMurlocs.Value.Where(c => CardSets.Client.WaveGate.Implemented(c) && !g.BlocksGenerated(c)).ToArray();
			return pool.Length == 0 ? null : pool[g.Random.Next(pool.Length)];
		}

		// One quest turn's summons (and a waiting escort first). Runs inside a task.
		private static void QuestSteps(Game g, int index, Enchantment mark, int questTurn)
		{
			RunQuest quest = HeistOf(g).Quests[index];
			Controller boss = g.Player2, player = g.Player1;
			mark[GameTag.TAG_SCRIPT_DATA_NUM_2] = questTurn; // the last quest turn whose steps ran
			if (mark[QuestEscortPending] != 0 && !player.BoardZone.IsFull)
				QuestSummon(g, index, mark, Cards.FromId(quest.Escort), player, escort: true);
			// O6: Bolan-side summons that waited for room land first, in step order, while his board has room.
			for (int i = 0; i < quest.Schedule.Count && mark[QuestBossPending] != 0; i++)
				while (BossPending(mark, i) > 0 && !boss.BoardZone.IsFull)
				{
					SetBossPending(mark, i, BossPending(mark, i) - 1);
					if (StepCard(g, quest.Schedule[i], boss) is Card waiting) QuestSummon(g, index, mark, waiting, boss, escort: false);
				}
			for (int i = 0; i < quest.Schedule.Count; i++)
			{
				RunQuestStep step = quest.Schedule[i];
				if (step.Turn != questTurn) continue;
				for (int n = 0; n < Math.Max(1, step.Count); n++)
				{
					Controller side = step.PlayerSide ? player : boss;
					if (side.BoardZone.IsFull)
					{
						// O6: no summon is skipped; it waits for room (the escort, the data's only run-player-side summon, or Bolan's).
						if (step.PlayerSide) { if (quest.Escort != null && step.Card == quest.Escort) mark[QuestEscortPending] = 1; }
						else SetBossPending(mark, i, BossPending(mark, i) + 1);
						continue;
					}
					Card card = StepCard(g, step, boss);
					if (card == null) continue;
					bool escort = step.PlayerSide && quest.Escort != null && card.Id == quest.Escort;
					QuestSummon(g, index, mark, card, side, escort);
				}
			}
		}

		// A step's card: its fixed card, or a random Murloc drawn now (null when the pool is empty).
		private static Card StepCard(Game g, RunQuestStep step, Controller boss) =>
			step.Card != null ? Cards.FromId(step.Card) : step.Pool == "random-murloc" ? RandomMurloc(g, boss) : null;

		private static int BossPending(Enchantment mark, int step) => (mark[QuestBossPending] >> (3 * step)) & 7;

		private static void SetBossPending(Enchantment mark, int step, int count) =>
			mark[QuestBossPending] = (mark[QuestBossPending] & ~(7 << (3 * step))) | (Math.Min(7, Math.Max(0, count)) << (3 * step));

		private static void QuestSummon(Game g, int index, Enchantment mark, Card card, Controller side, bool escort)
		{
			RunQuest quest = HeistOf(g).Quests[index];
			var minion = (Minion)Entity.FromCard(side, card);
			minion[QuestOf] = index + 1;
			Generic.SummonBlock.Invoke(g, minion, -1, g.Player2.Hero);
			int kill = quest.KillAll.IndexOf(card.Id);
			if (kill >= 0) mark[QuestSummoned] = mark[QuestSummoned] | (1 << kill);
			if (escort)
			{
				mark[QuestEscort] = minion.Id;
				mark[QuestEscortTurn] = g.Turn / 2;
				mark[QuestEscortPending] = 0;
			}
		}

		/// <summary>
		/// The death pass's quest check (ResolveHeroForms): an escort's death loses the game, else the first quest that is
		/// complete ends it with no loss for the run player. Nothing in a match without quests.
		/// </summary>
		internal static void ResolveQuests(Game game)
		{
			RunHeist heist = HeistOf(game);
			if (heist == null || heist.Quests.Count == 0 || game.State == State.COMPLETE) return;
			if (game.Player1.Hero.ToBeDestroyed || game.Player2.Hero.ToBeDestroyed) return;
			var active = ActiveQuests(game);
			foreach (var q in active)
			{
				int escort = q.Value[QuestEscort];
				if (escort == 0 || !game.IdEntityDic.TryGetValue(escort, out IPlayable e)) continue;
				if (e.Zone == e.Controller.GraveyardZone) { EndWithLoss(game.Player1); return; }
			}
			foreach (var q in active)
				if (QuestComplete(game, heist.Quests[q.Key], q.Key, q.Value)) { EndWithNoLoss(game.Player2); return; }
		}

		private static bool QuestComplete(Game g, RunQuest quest, int index, Enchantment mark)
		{
			if (quest.KillAll.Count > 0)
			{
				int all = (1 << quest.KillAll.Count) - 1;
				int last = quest.Schedule.Where(s => s.Card != null && quest.KillAll.Contains(s.Card)).Select(s => s.Turn).DefaultIfEmpty(1).Max();
				bool past = mark[GameTag.TAG_SCRIPT_DATA_NUM_2] >= last;
				bool alive = g.Player1.BoardZone.Concat(g.Player2.BoardZone)
					.Any(m => m[QuestOf] == index + 1 && quest.KillAll.Contains(m.Card.Id) && !m.ToBeDestroyed && m.Health > 0);
				// O6: a kill target still waiting for room (a fourth Voraxx) has yet to land and be killed.
				bool waiting = Enumerable.Range(0, quest.Schedule.Count)
					.Any(i => BossPending(mark, i) > 0 && quest.Schedule[i].Card != null && quest.KillAll.Contains(quest.Schedule[i].Card));
				if ((mark[QuestSummoned] & all) == all && past && !alive && !waiting) return true;
			}
			if (quest.Escort != null && quest.SurviveUntilPlayerTurn > 0 && mark[QuestEscort] != 0 && g.CurrentPlayer == g.Player1
				&& g.IdEntityDic.TryGetValue(mark[QuestEscort], out IPlayable escort) && escort.Zone == escort.Controller.BoardZone)
			{
				// Counted as if the escort landed on Bolan's first turn: it landed on Bolan turn L, so the survival turn moves by L - 1.
				if (RunPlayerTurn(g) >= mark[QuestEscortTurn] + quest.SurviveUntilPlayerTurn - 1) return true;
			}
			return false;
		}

		/// <summary>
		/// A script ends the fight as a loss for <paramref name="losing"/> (the escort's death: "it's all over"): its hero leaves
		/// the table as a hero that is destroyed. Nothing once the game is over.
		/// </summary>
		public static void EndWithLoss(Controller losing)
		{
			if (losing.Game.State == State.COMPLETE) return;
			losing.Hero.ToBeDestroyed = true;
		}
	}
}
