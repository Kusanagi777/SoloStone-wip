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
	// The run player's fight-only hero cards (phase 8: Hagatha's monster hunters). The hero and power change is the engine's own
	// hero card play (Generic.PlayHeroCore); this file is the cards' shared Battlecry.
	public static partial class EncounterRules
	{
		/// <summary>The match's hero-card option of <paramref name="heroCardId"/> (its 12 cards and its passives), or null.</summary>
		public static RunFightHero HeroCardOf(Game game, string heroCardId) =>
			Of(game)?.HeroCardOptions.FirstOrDefault(o => o.Hero?.Id == heroCardId);

		/// <summary>
		/// A monster hunter's hero card Battlecry: "Deal <paramref name="damage"/> damage to all minions and choose a Passive
		/// Treasure." The hunter's own cards are shuffled into the deck; the passive is chosen first (a Discover over the card's
		/// passives, <see cref="RunFightHero.Passives"/>), then the damage is dealt. The chosen passive is a player enchantment
		/// for this match only (never a run treasure). With no passive on offer the damage is dealt at once. The option's
		/// <see cref="RunFightHero.Cannons"/> are summoned after the damage.
		/// </summary>
		public static void PlayHunterCard(Game game, Controller c, IPlayable source, int damage, TaskStack stack)
		{
			RunFightHero option = HeroCardOf(game, source.Card.Id);
			if (option != null)
				foreach (Card card in option.Deck) Generic.ShuffleIntoDeck(c, source, Entity.FromCard(c, card));
			ISimpleTask aoe = new DamageTask(damage, EntityType.ALLMINIONS);
			// The option's Cannons (Darius's card in the retail Final Challenge: 1, owner O5) are summoned after the damage.
			int cannons = option?.Cannons ?? 0;
			if (cannons > 0)
				aoe = ComplexTask.Create(aoe, new CustomTask((g, owner, s, t, st) =>
				{
					for (int i = 0; i < cannons; i++) Cannons.SummonExtra(owner, s as IPlayable);
				}));
			Card[] passives = (option?.Passives ?? new string[0]).Select(Cards.FromId).ToArray();
			if (passives.Length > 0)
			{
				var attach = new CustomTask((g, owner, s, t, st) =>
				{
					IPlayable chosen = st?.Playables?.FirstOrDefault();
					if (chosen == null) return;
					AttachPassive(owner, chosen.Card.Id);
					// The passive is in force before the damage is dealt (an aura such as Entrenchment's +2 Health reaches the board now).
					g.AuraUpdate();
				});
				var ctx = new EffectContext(game, c.Id, source.Id, stack: stack);
				if (ctx.Discover(passives, ChoiceAction.STACK, ComplexTask.Create(attach, aoe))) return;
			}
			game.TaskQueue.Enqueue(aoe, c, source, null);
		}

		/// <summary>On the game: 1 once the run player was offered its opening passives (<see cref="OfferOpeningPassives"/>, family 23).</summary>
		public const GameTag OpeningPassivesDone = (GameTag)32658;

		/// <summary>
		/// The start of the run player's first turn, after its draw (Game.MainStart, before a boss's auto-cast power): a Discover
		/// over <see cref="RunEncounter.PlayerOpeningPassives"/> (the Final Challenge: Shaw's three; owner 2026-12-05 O6)
		/// whose pick is attached for this match (<see cref="AttachPassive"/>). Once per match; nothing without opening passives.
		/// </summary>
		internal static void OfferOpeningPassives(Game game)
		{
			RunEncounter enc = Of(game);
			if (enc == null || enc.PlayerOpeningPassives.Count == 0 || game[OpeningPassivesDone] != 0) return;
			Controller c = game.CurrentPlayer;
			if (c != game.Player1 || game.State == State.COMPLETE || c.Hero == null) return;
			game[OpeningPassivesDone] = 1;
			Card[] passives = enc.PlayerOpeningPassives.Select(Cards.FromId).ToArray();
			var offer = new CustomTask((g, owner, s, t, st) =>
			{
				var attach = new CustomTask((g2, owner2, s2, t2, st2) =>
				{
					IPlayable chosen = st2?.Playables?.FirstOrDefault();
					if (chosen == null) return;
					AttachPassive(owner2, chosen.Card.Id);
					g2.AuraUpdate();
				});
				new EffectContext(g, owner.Id, s.Id, stack: st).Discover(passives, ChoiceAction.STACK, attach);
			});
			game.TaskQueue.Execute(offer, c, c.Hero, null, historyTrigger: true);
			game.ProcessTasks();
		}

		/// <summary>
		/// Attaches passive treasure <paramref name="key"/> (a DungeonRunContent passive treasure) to <paramref name="c"/> for the
		/// rest of this match: its one-off start change and its player effect, as DungeonRunSetup.ApplyAfterStart does for a run
		/// treasure. The run's own treasure list is never touched.
		/// </summary>
		public static void AttachPassive(Controller c, string key)
		{
			if (!DungeonRunContent.TryGet(key, out RunContent content) || content.Kind != RunContentKind.PassiveTreasure) return;
			content.OnMatchStart?.Invoke(c);
			if (content.EffectKey != null) DungeonRunSetup.AttachEffect(c, c.Hero, content.EffectKey);
		}
	}
}
