using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.CardSets.DungeonRun
{
	/// <summary>
	/// The retail Dalaran Heist's run stat counters (the Hero Power unlocks, data/retail-adventures/dal-v1.json "counters";
	/// plan 2026-12-06-dalaran-heist-retail Task 5, owner 2026-12-06 O2): what one side did in a fight, read from the game's
	/// <see cref="HistoryFacts"/>. The four counters no history fact supports (attack-gained, weapons-equipped,
	/// divine-shields-lost, health-restored) read a tally the game keeps only while a run plan asks for counters
	/// (<see cref="RunMatchPlan.Counters"/>), so no other match records anything new (its history and snapshot are unchanged);
	/// mana-overloaded reads the controller's OVERLOAD_THIS_GAME. A clone copies the
	/// tally and keeps counting on its own copy: a simulation never reaches the real game's counts.
	/// </summary>
	public static class RunCounters
	{
		/// <summary>The 18 counter names, in the data's order.</summary>
		public static readonly IReadOnlyList<string> Names = Array.AsReadOnly(new[]
		{
			"choose-one-played", "attack-gained", "secrets-played", "beasts-summoned", "elementals-summoned", "minions-frozen",
			"weapons-equipped", "divine-shields-lost", "health-restored", "spells-cast", "pirates-summoned", "cards-drawn",
			"totems-summoned", "mana-overloaded", "hero-power-used", "demons-summoned", "minions-damaged", "armor-gained",
		});

		/// <summary>The tallied counters (no history fact supports them).</summary>
		internal enum Stat { AttackGained, WeaponsEquipped, DivineShieldsLost, HealthRestored }

		/// <summary>
		/// Each named counter for the side whose controller entity id is <paramref name="controllerId"/> (Controller.Id), over
		/// the whole game so far. An unknown name throws.
		/// </summary>
		public static IReadOnlyDictionary<string, int> Count(Game game, int controllerId, IEnumerable<string> names)
		{
			if (game == null) throw new ArgumentNullException(nameof(game));
			var result = new Dictionary<string, int>(StringComparer.Ordinal);
			if (names == null) return result;
			HistoryQuery q = game.HistoryFacts.Query;
			foreach (string name in names)
				if (!result.ContainsKey(name)) result[name] = One(game, q, controllerId, name);
			return result;
		}

		private static int One(Game game, HistoryQuery q, int me, string name)
		{
			switch (name)
			{
				// Choose One cards and Secrets the side plays (a played card's definition as it was played).
				case "choose-one-played": return q.Plays().Count(f => f.ControllerId == me && Played(f)?.ChooseOne == true);
				case "secrets-played": return q.Plays().Count(f => f.ControllerId == me && Played(f)?.IsSecret == true);
				// Hero Attack from enchantments (the engine's hero Attack gain, HeroAttackRules.Enchanted), each gain's amount.
				case "attack-gained": return game.RunStat(me, Stat.AttackGained);
				case "beasts-summoned": return Summoned(q, me, Race.BEAST);
				case "elementals-summoned": return Summoned(q, me, Race.ELEMENTAL);
				case "pirates-summoned": return Summoned(q, me, Race.PIRATE);
				case "totems-summoned": return Summoned(q, me, Race.TOTEM);
				case "demons-summoned": return Summoned(q, me, Race.DEMON);
				// Minions the side's effects freeze (each freeze that turns Frozen on).
				case "minions-frozen":
					return q.Events<KeywordAppliedFact>().Count(f => f.Keyword == HistoryKeyword.Frozen && f.SourceControllerId == me
						&& game.IdEntityDic.TryGetValue(f.TargetId, out IPlayable e) && e is Minion);
				case "weapons-equipped": return game.RunStat(me, Stat.WeaponsEquipped);
				case "divine-shields-lost": return game.RunStat(me, Stat.DivineShieldsLost);
				case "health-restored": return game.RunStat(me, Stat.HealthRestored);
				// Spells the side casts, each cast once (played, cast by an effect, cast when drawn or repeated).
				case "spells-cast": return q.Casts().Where(f => f.ControllerId == me).Select(f => f.CastId).Distinct().Count();
				case "cards-drawn": return q.HandEntries().Count(f => f.ControllerId == me && (f.EntryKind == HistoryHandEntryKind.Draw || f.EntryKind == HistoryHandEntryKind.TurnStartDraw));
				// The Mana Crystals the side Overloads (the controller's OVERLOAD_THIS_GAME, each Overload's amount).
				case "mana-overloaded": return Side(game, me)?.OverloadThisGame ?? 0;
				case "hero-power-used": return q.Events<PlayerActionFact>().Count(f => f.ControllerId == me && f.Kind == HistoryPlayerActionKind.HeroPower);
				// Damage events on any minion whose source is the side's.
				case "minions-damaged": return q.Damage().Count(f => f.ControllerId == me && f.VictimType == CardType.MINION);
				case "armor-gained":
					return q.ArmorGains().Where(f => f.ControllerId == me && game.IdEntityDic.TryGetValue(f.EntityId, out IPlayable e) && e is Hero).Sum(f => f.Amount);
				default: throw new ArgumentException("Unknown run counter: " + name, nameof(name));
			}
		}

		private static Card Played(CardPlayedFact f) => f.DefinitionKnown ? f.Definition.ReadDefinition() : null;

		private static int Summoned(HistoryQuery q, int me, Race race) =>
			q.Summons().Count(f => f.ControllerId == me && (f.Races.Contains(race) || f.Races.Contains(Race.ALL)));

		private static Controller Side(Game game, int me) =>
			game.Player1.Id == me ? game.Player1 : game.Player2.Id == me ? game.Player2 : null;

		// ------------------------------------------------------------------ the tally (only while a plan asks for counters)

		internal static void Note(Controller side, Stat stat, int amount)
		{
			if (side != null && amount > 0) side.Game.NoteRunStat(side.Id, stat, amount);
		}
	}
}

namespace SabberStoneCore.Model
{
	using SabberStoneCore.CardSets.DungeonRun;

	public partial class Game
	{
		// Not part of the snapshot schema (like RunResult): the run layer reads the live game at its end.
		[NonSerialized]
		private string[] _runCounterNames;
		[NonSerialized]
		private Dictionary<long, int> _runStats;

		/// <summary>The counters this match's run plan asks for (<see cref="RunMatchPlan.Counters"/>); empty when none.</summary>
		public IReadOnlyList<string> RunCounterNames => _runCounterNames ?? (IReadOnlyList<string>)Array.Empty<string>();

		internal void SetRunCounters(IEnumerable<string> names)
		{
			var list = names?.Distinct(StringComparer.Ordinal).ToArray() ?? Array.Empty<string>();
			foreach (string n in list)
				if (!RunCounters.Names.Contains(n)) throw new ArgumentException("Unknown run counter: " + n);
			_runCounterNames = list.Length == 0 ? null : list;
			_runStats = list.Length == 0 ? null : new Dictionary<long, int>();
		}

		internal void NoteRunStat(int controllerId, RunCounters.Stat stat, int amount)
		{
			if (_runStats == null) return;
			long key = ((long)controllerId << 8) | (long)stat;
			_runStats.TryGetValue(key, out int v);
			_runStats[key] = Actions.DamageArithmetic.Add(v, amount);
		}

		internal int RunStat(int controllerId, RunCounters.Stat stat) =>
			_runStats != null && _runStats.TryGetValue(((long)controllerId << 8) | (long)stat, out int v) ? v : 0;

		// The copy constructor's share of the counters: the clone counts on its own copy.
		private void CopyRunCounters(Game game)
		{
			_runCounterNames = game._runCounterNames;
			_runStats = game._runStats == null ? null : new Dictionary<long, int>(game._runStats);
		}
	}
}
