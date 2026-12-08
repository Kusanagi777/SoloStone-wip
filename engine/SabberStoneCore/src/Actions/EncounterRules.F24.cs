using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Auras;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.Actions
{
	// Phase 8, family 24 (the Plague Lords and Tekahn): the engine rules their powers need beyond the forms of the model.
	//   LoseHealth                 ULDA_BOSS_39p1 Made of Murlocs ("You are Immune. After a Murloc dies, lose 3 Health"): Health
	//                              lost, not damage taken, so Immune does not stop it; the boss's next form enters at once.
	//   PanicAttacker / EvokePanic ULDA_BOSS_38p1 Evoke Panic ("Force the minion with the lowest Health to attack one of its
	//                              neighbors"): a forced attack inside one row (family 06's ForcedAttack is across rows only).
	//   BringToOne                 ULDA_BOSS_38p3 Murmurs of Mortality ("bring an enemy minion to 1 Health").
	//   TurnReady / HeroDamaged / SetsHealth / SetHealth / EnterFormDeck
	//                              the retail Plague Lord phases (RunForm.HoldOnSet, DrawFirst, DrawTo; plan 2026-12-06 Task 4).
	//   ResolveRelayChoice / OfferRelay / OfferRelayFirst
	//                              the retail Tombs finale relay (RunMatchPlan.RelayChoice, RelayChooseFirst, RelayDrawToFull,
	//                              RelayLossSources).
	// K'zrath's rotation (ULDA_BOSS_38p2) is family 16's EncounterRules.Rotate. All of it reads live board state and entity
	// tags, so clones and AI simulations replay it; the family's private tag (PlagueCount 32659) is declared in the tag table
	// of EncounterRules.cs.
	public static partial class EncounterRules
	{
		// ------------------------------------------------------------------ Health lost, not damage

		/// <summary>
		/// <paramref name="hero"/> loses <paramref name="amount"/> Health (no damage event: Immune, Armor and "when your hero takes
		/// damage" do not apply). A hero brought to 0 dies as from damage. Then the boss's forms are resolved at once (a
		/// "healthAtMost" form enters as soon as its threshold is crossed). Returns the Health actually lost.
		/// </summary>
		public static int LoseHealth(Hero hero, int amount)
		{
			Game g = hero?.Game;
			if (g == null || amount <= 0 || g.State == State.COMPLETE || hero.Health <= 0 || !ReferenceEquals(hero.Controller.Hero, hero)) return 0;
			int lost = System.Math.Min(amount, hero.Health);
			hero.Damage += lost;
			// The retail Plague Lords: Health lost is "damaged by any means" (W Plague_Lords), so a held phase enters.
			if (Of(g)?.HoldsOnSet == true && hero.Controller == g.Player2) hero.Controller[PhaseDamage] = 1;
			if (hero.Health <= 0) hero.ToBeDestroyed = true;
			else ResolveHeroForms(g);
			return lost;
		}

		// ------------------------------------------------------------------ Evoke Panic

		/// <summary>
		/// The minion Evoke Panic forces to attack: among every minion of both rows that can fight (in play, alive, not a
		/// permanent or a dormant minion), those with the lowest Health; one of them by the game RNG (reported as a random event
		/// when there is a choice). Null when no minion can fight. With <paramref name="row"/> (the Heroic ULDA_BOSS_38px1, "an
		/// enemy minion"), only that player's row is searched.
		/// </summary>
		public static Minion PanicAttacker(Game g, Controller row = null)
		{
			var minions = (row != null ? row.BoardZone.AsEnumerable() : g.Player1.BoardZone.Concat(g.Player2.BoardZone)).Where(m => CanFight(m)).ToList();
			if (minions.Count == 0) return null;
			int lowest = minions.Min(m => m.Health);
			var lows = minions.Where(m => m.Health == lowest).OrderBy(m => m.OrderOfPlay).ThenBy(m => m.Id).ToList();
			if (lows.Count == 1) return lows[0];
			g.OnRandomHappened(true);
			return lows[g.Random.Next(lows.Count)];
		}

		/// <summary>The minions next to <paramref name="m"/> in its row that can fight (left first).</summary>
		public static List<Minion> Neighbors(Minion m) =>
			m.Controller.BoardZone.Where(x => x != m && System.Math.Abs(x.ZonePosition - m.ZonePosition) == 1 && CanFight(x))
				.OrderBy(x => x.ZonePosition).ToList();

		/// <summary>
		/// ULDA_BOSS_38p1 Evoke Panic: the lowest-Health minion (<see cref="PanicAttacker"/>) attacks one of its neighbors (by the
		/// game RNG when it has two), whatever its state (Mass Hysteria's rule, as <see cref="ForcedAttack"/>; no attack option of
		/// the turn is spent). A minion with no neighbor that can fight attacks nobody. Returns the defender, or null. With
		/// <paramref name="row"/> the attacker is the lowest-Health minion of that row only (ULDA_BOSS_38px1: "Force an enemy
		/// minion with the lowest Health to attack one of its neighbors", the caster's opponent's row).
		/// </summary>
		public static Minion EvokePanic(Game g, Controller row = null)
		{
			if (g == null || g.State == State.COMPLETE) return null;
			Minion attacker = PanicAttacker(g, row);
			if (attacker == null) return null;
			var neighbors = Neighbors(attacker);
			if (neighbors.Count == 0) return null;
			Minion defender = neighbors[0];
			if (neighbors.Count > 1)
			{
				g.OnRandomHappened(true);
				defender = neighbors[g.Random.Next(neighbors.Count)];
			}
			var before = g.CurrentEventData;
			Generic.AttackBlock.Invoke(attacker.Controller, attacker, defender, true, false);
			attacker.Controller.NumOptionsPlayedThisTurn--;
			g.CurrentEventData = before;
			return defender;
		}

		/// <summary>
		/// Evoke Panic does something: some row (only <paramref name="row"/> when given) holds two neighbors that can fight
		/// (public boards only).
		/// </summary>
		public static bool PanicPossible(Game g, Controller row = null) =>
			(row != null ? new[] { row } : new[] { g.Player1, g.Player2 }).Any(c => c.BoardZone.Any(m => CanFight(m) && Neighbors(m).Count > 0));

		// ------------------------------------------------------------------ bring a minion to 1 Health

		/// <summary>
		/// ULDA_BOSS_38p3 Murmurs of Mortality: one of <paramref name="enemy"/>'s minions above 1 Health (in play, alive, not a
		/// permanent or a dormant minion; by the game RNG) is brought to 1 Health. Health set, not damage dealt: no damage event,
		/// Divine Shield and Immune do not stop it. Returns the minion, or null when none is above 1 Health.
		/// </summary>
		public static Minion BringToOne(Controller enemy)
		{
			Game g = enemy.Game;
			if (g.State == State.COMPLETE) return null;
			var minions = enemy.BoardZone.Where(m => CanFight(m) && m.Health > 1).OrderBy(m => m.ZonePosition).ToList();
			if (minions.Count == 0) return null;
			Minion pick = minions[0];
			if (minions.Count > 1)
			{
				g.OnRandomHappened(true);
				pick = minions[g.Random.Next(minions.Count)];
			}
			pick.Damage += pick.Health - 1;
			return pick;
		}

		// ------------------------------------------------------------------ the retail Plague Lord phases (plan 2026-12-06 Task 4)

		/// <summary>Game.MainReady: a <see cref="RunForm.HoldOnSet"/> encounter notes the turn's first entity id (Corrupted Blood's copies).</summary>
		internal static void TurnReady(Game game)
		{
			if (Of(game)?.HoldsOnSet == true) game[TurnFirstId] = game.PeekNextId;
		}

		/// <summary>
		/// Character.TakeDamage, after a hero took damage (Armor included): the boss's <see cref="PhaseDamage"/> mark (a
		/// <see cref="RunForm.HoldOnSet"/> encounter), and the run player's <see cref="RelayLoss"/> mark when the hit is fatal (an
		/// encounter with <see cref="RunMatchPlan.RelayLossSources"/>). Nothing outside such an encounter. Only the killing blow
		/// records (<paramref name="wasStanding"/>: the hero stood before this hit); a later hit on the dead hero changes nothing.
		/// </summary>
		internal static void HeroDamaged(Hero hero, IEntity source, bool wasStanding = true)
		{
			Game game = hero.Game;
			RunEncounter enc = Of(game);
			if (enc == null) return;
			Controller c = hero.Controller;
			if (!ReferenceEquals(c.Hero, hero)) return;
			if (enc.HoldsOnSet && c == game.Player2) c[PhaseDamage] = 1;
			if (enc.RelayLossSources.Count > 0 && c == game.Player1 && wasStanding && (hero.ToBeDestroyed || hero.Health <= 0))
				c[RelayLoss] = source?.Card != null && enc.RelayLossSources.Contains(source.Card.Id) ? 1 : 0;
		}

		/// <summary>
		/// A Health "set" (no damage event) of the boss in a <see cref="RunForm.HoldOnSet"/> encounter (W Plague_Lords: Flex-plosion
		/// "sets" a Plague Lord's Health, and its phase holds until it is next damaged). Elsewhere false: the caller deals damage.
		/// </summary>
		public static bool SetsHealth(Hero hero) =>
			hero != null && Of(hero.Game)?.HoldsOnSet == true && hero.Controller == hero.Game.Player2 && ReferenceEquals(hero.Controller.Hero, hero);

		/// <summary>Sets <paramref name="hero"/>'s Health to <paramref name="health"/> (at least 1), with no damage event; no form is entered.</summary>
		public static void SetHealth(Hero hero, int health)
		{
			int target = System.Math.Max(1, System.Math.Min(health, hero.BaseHealth));
			hero.Damage = hero.BaseHealth - target;
		}

		/// <summary>
		/// SwapForm's deck: the form's list replaces the boss's deck. A <see cref="RunForm.HoldOnSet"/> form keeps the old deck's
		/// Surprise! Murlocs! (W: "Vesh keeps Surprise! Murlocs!"); a form entered by its threshold puts its extras
		/// (<see cref="RunForm.DrawFirst"/>) on top and draws them, then <see cref="RunForm.Draw"/> more; the boss then draws to
		/// <see cref="RunForm.DrawTo"/>; last, a HoldOnSet form puts the Corrupted Blood copies the boss's draws made this turn into
		/// the new deck (W Plague_Lords: "for each Corrupted Blood drawn until that point, 2 copies will be placed into the new
		/// deck"). A form with none of it replaces the deck and draws as before.
		/// </summary>
		internal static void EnterFormDeck(Controller boss, RunForm form, bool byThreshold)
		{
			IReadOnlyList<Card> extras = byThreshold && form.DrawFirst != null ? form.DrawFirst : new Card[0];
			if (!form.HoldOnSet && extras.Count == 0 && form.DrawTo <= 0)
			{
				ReplaceDeck(boss, form.Deck, form.Draw);
				return;
			}
			Game game = boss.Game;
			int murlocs = 0, bloods = 0;
			if (form.HoldOnSet)
			{
				murlocs = boss.DeckZone.Count(p => p.Card.Id == DungeonRunEncounters.SurpriseMurlocs);
				int first = game[TurnFirstId];
				bloods = boss.DeckZone.Count(p => p.Card.Id == CorruptedBlood && p.Id >= first
					&& game.IdEntityDic.TryGetValue(p[GameTag.DISPLAYED_CREATOR], out IPlayable creator) && creator?.Card.Id == CorruptedBlood);
			}
			var list = form.Deck.Concat(Enumerable.Repeat(Cards.FromId(DungeonRunEncounters.SurpriseMurlocs), murlocs)).ToList();
			ReplaceDeck(boss, list, extras.Count + form.Draw, extras);
			while (form.DrawTo > 0 && boss.HandZone.Count < form.DrawTo && !boss.DeckZone.IsEmpty && game.State != State.COMPLETE) Generic.Draw(boss);
			if (bloods > 0)
			{
				Card blood = Cards.FromId(CorruptedBlood);
				for (int i = 0; i < bloods; i++) Generic.ShuffleIntoDeck(boss, boss.Hero, Entity.FromCard(boss, blood));
				DeckRewritten(boss, boss.DeckZone.Select(p => p.Card.Id).OrderBy(id => id, System.StringComparer.Ordinal));
			}
		}

		/// <summary>TRL_541t Corrupted Blood: "Casts When Drawn. Take 3 damage. After you draw, shuffle two copies of this into your deck."</summary>
		public const string CorruptedBlood = "TRL_541t";

		// ------------------------------------------------------------------ the Tombs finale relay (plan 2026-12-06 Task 4)
		// With RunMatchPlan.RelayChoice the run player's RelayIndex tag is a bit set (bit i: the i-th distinct relay hero has been
		// played), not the combined mode's count; the offered hero and power cards carry RelayPending 1 (never a hero of the fight).

		private static List<string> RelayHeroes(RunEncounter enc) => enc.PlayerRelay.Select(h => h.Hero.Id).Distinct().ToList();

		private static int RelayBit(RunEncounter enc, string heroId)
		{
			int i = RelayHeroes(enc).IndexOf(heroId);
			return i < 0 ? 0 : 1 << i;
		}

		/// <summary>The relay heroes the run player has not played (its current hero excluded), in the plan's order.</summary>
		public static IReadOnlyList<string> RelayRemaining(Controller player)
		{
			RunEncounter enc = Of(player.Game);
			if (enc == null) return new string[0];
			int used = player[RelayIndex];
			var heroes = RelayHeroes(enc);
			return heroes.Where((id, i) => (used & (1 << i)) == 0 && id != player.Hero?.Card.Id).ToList();
		}

		/// <summary>
		/// ResolveHeroForms with <see cref="RunMatchPlan.RelayChoice"/>: a dead run hero whose fatal damage came from a loss source
		/// (Soul Pyre), or with no relay hero left, dies (the fight is lost). Otherwise it is held, standing at 1 Health and Immune,
		/// until the start of the run player's next turn (<see cref="OfferRelay"/>), where its replacement is chosen; one that died on
		/// the run player's own turn ends that turn at once (owner A3).
		/// </summary>
		private static void ResolveRelayChoice(Game game, RunEncounter enc)
		{
			Controller player = game.Player1;
			Hero hero = player.Hero;
			if (player.PlayState == PlayState.CONCEDED || !(hero.ToBeDestroyed || hero.Health <= 0)) return;
			if (player[RelayPending] == 0)
			{
				bool lossSource = player[RelayLoss] != 0;
				player[RelayLoss] = 0;
				if (lossSource) return;
				player[RelayIndex] = player[RelayIndex] | RelayBit(enc, hero.Card.Id);
				if (RelayRemaining(player).Count == 0) return;
				player[RelayPending] = 1;
				// Owner 2026-12-07 A3 (review I2): an explorer that dies on its own turn ends that turn at once; nothing more is played
				// that turn (AutoPlayRules.CompleteTurn, once the action and any open choice are done). A death before the run player's
				// actions (its turn-start triggers and draw) is replaced at that turn start (OfferRelay), as before.
				if (game.CurrentPlayer == player) AutoPlayRules.RequestTurnEnd(player);
			}
			hero.ToBeDestroyed = false;
			hero.Damage = System.Math.Max(0, hero.BaseHealth - 1);
			hero[GameTag.IMMUNE] = 1;
			player.PlayState = PlayState.PLAYING;
		}

		/// <summary>Game.MainStart, after the run player's turn-start draw: a held relay hero's replacement is chosen.</summary>
		internal static void OfferRelay(Game game)
		{
			RunEncounter enc = Of(game);
			if (enc == null || !enc.RelayChoice) return;
			Controller c = game.CurrentPlayer;
			if (c != game.Player1 || c[RelayPending] == 0 || game.State == State.COMPLETE || c.Hero == null) return;
			StartRelayChoice(game, false);
		}

		/// <summary>
		/// DungeonRunSetup.ApplyAfterStart with <see cref="RunMatchPlan.RelayChooseFirst"/>: the run player's mulligan waits; it
		/// chooses a relay hero and a power first, its opening hand is dealt again from that hero's deck, and the mulligan follows.
		/// </summary>
		internal static void OfferRelayFirst(Game game)
		{
			Controller player = game.Player1;
			if (Of(game) == null || player.Choice?.ChoiceType != ChoiceType.MULLIGAN) return;
			player.Choice = null;
			StartRelayChoice(game, true);
		}

		private static void StartRelayChoice(Game game, bool atStart)
		{
			Controller player = game.Player1;
			var offer = new CustomTask((g, owner, s, t, st) => OfferRelayHeroes(g, owner, s, atStart));
			game.TaskQueue.Execute(offer, player, player.Hero, null, historyTrigger: true);
			game.ProcessTasks();
		}

		private static void OfferRelayHeroes(Game g, Controller owner, IEntity source, bool atStart)
		{
			var remaining = RelayRemaining(owner);
			if (remaining.Count == 0) return;
			if (remaining.Count == 1) { OfferRelayPowers(g, owner, source, remaining[0], atStart); return; }
			var pick = new CustomTask((g2, o2, s2, t2, st2) =>
			{
				IPlayable chosen = t2 as IPlayable; // the picked card
				if (chosen != null) OfferRelayPowers(g2, o2, s2, chosen.Card.Id, atStart);
			});
			Offer(g, owner, source, remaining.Select(Cards.FromId).ToArray(), pick);
		}

		private static void OfferRelayPowers(Game g, Controller owner, IEntity source, string heroId, bool atStart)
		{
			var entries = RelayEntries(Of(g), heroId);
			if (entries.Count == 0) return;
			if (entries.Count == 1) { EnterChosenRelayHero(owner, entries[0], atStart); return; }
			var pick = new CustomTask((g2, o2, s2, t2, st2) =>
			{
				IPlayable chosen = t2 as IPlayable; // the picked card (a chained choice's stack holds the earlier picks too)
				RunFightHero entry = chosen == null ? null : RelayEntries(Of(g2), heroId).FirstOrDefault(e => e.Power.Id == chosen.Card.Id);
				if (entry != null) EnterChosenRelayHero(o2, entry, atStart);
			});
			Offer(g, owner, source, entries.Select(e => e.Power).ToArray(), pick);
		}

		// One entry per power of the hero (reading R5: the powers the plan gives it), in the plan's order.
		private static List<RunFightHero> RelayEntries(RunEncounter enc, string heroId) =>
			enc.PlayerRelay.Where(h => h.Hero.Id == heroId && h.Power != null).GroupBy(h => h.Power.Id).Select(x => x.First()).ToList();

		// A choice of `cards` (the existing serializable choice chain); the offered entities are marked so that the harvest never
		// counts an offered hero card as a hero of the fight.
		private static void Offer(Game g, Controller owner, IEntity source, Card[] cards, Tasks.ISimpleTask pick)
		{
			if (!new EffectSystem.EffectContext(g, owner.Id, source.Id).Discover(cards, ChoiceAction.STACK, pick)) return;
			Choice last = owner.Choice;
			while (last.NextChoice != null) last = last.NextChoice;
			foreach (int id in last.Choices) g.IdEntityDic[id][RelayPending] = 1;
		}

		/// <summary>
		/// The chosen relay hero enters: hero and power (its entry's Health, undamaged), the board, the Mana Crystals and the player
		/// enchantments stay. Before the first mulligan the dealt hand is set aside and dealt again from its deck, and the mulligan
		/// follows; with <see cref="RunMatchPlan.RelayDrawToFull"/> only the deck is replaced and the hand is drawn to full;
		/// otherwise the hand is set aside and <see cref="RelayDraw"/> cards are drawn. The deck is the entry's list, shuffled.
		/// </summary>
		private static void EnterChosenRelayHero(Controller player, RunFightHero next, bool atStart)
		{
			Game game = player.Game;
			RunEncounter enc = Of(game);
			player[RelayIndex] = player[RelayIndex] | RelayBit(enc, next.Hero.Id);
			Hero old = player.Hero;
			DeactivatePower(old.HeroPower);
			player.AddHeroAndPower(next.Hero, next.Power);
			Hero hero = player.Hero;
			foreach (IAura aura in game.Auras.ToArray()) Rebind(aura, player, old, hero);
			if (next.Health > 0) hero.BaseHealth = next.Health;
			hero.Damage = 0;
			player.PlayState = PlayState.PLAYING;
			player[RelayPending] = 0;
			if (atStart || !enc.RelayDrawToFull)
			{
				int draw = atStart ? player.HandZone.Count : System.Math.Min(RelayDraw, next.Deck.Count);
				foreach (IPlayable card in player.HandZone.ToArray()) player.SetasideZone.Add(player.HandZone.Remove(card));
				ReplaceDeck(player, next.Deck, draw);
				RunHelpers.BeliefReset(player, RunBeliefZones.HandAndDeck);
			}
			else
			{
				ReplaceDeck(player, next.Deck, 0);
				RunHelpers.BeliefReset(player, RunBeliefZones.Deck);
				while (!player.HandZone.IsFull && !player.DeckZone.IsEmpty && game.State != State.COMPLETE) Generic.Draw(player);
			}
			HeroPower power = hero.HeroPower;
			if (DungeonRunEncounters.NeedsActivation(power.Card.Id)) ActivatePower(power);
			if (!atStart) return;
			// The first mulligan, over the hand dealt again.
			var mulligan = new Choice(player)
			{
				ChoiceType = ChoiceType.MULLIGAN, ChoiceAction = ChoiceAction.HAND, Choices = player.HandZone.Select(p => p.Id).ToList(), SourceId = game.Id,
			};
			if (player.Choice == null) player.Choice = mulligan;
			else
			{
				Choice last = player.Choice;
				while (last.NextChoice != null) last = last.NextChoice;
				last.NextChoice = mulligan;
			}
		}
	}
}
