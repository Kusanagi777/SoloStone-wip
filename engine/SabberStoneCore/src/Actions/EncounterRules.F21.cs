using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
	// Family 21 (Tombs of Terror bosses C): Jythiros of Questions' Riddle of the Sphinx (ULDA_BOSS_58p, "Passive Hero Power. Guess
	// which card the Boss will play to banish it."), played by the retail Tombs of Terror only (owner 2026-12-07 Q14: Jythiros in;
	// the combined mode still rejects the encounter). The wiki (Jythiros_of_Questions, Notes): the riddle shows the cards in his hand
	// and the card he draws that turn, "considers modify cost effects like Overload or Glyph of Warding", it "does not mean he will
	// necessarily play one of these offered cards", and "if the player makes the right choice and the boss plays the appropriate
	// card, it is immediately countered" (the first encounter to counter every card type).
	//   AskRiddle    right after the boss's turn-start draw (EncounterCard.AfterDraw, the encounter boss only): the run player, who
	//                is not the current player, chooses among set-aside copies of the boss's hand cards it can pay for this turn
	//                (their Cost with every modifier, within its Mana after Overload: the reading of "considers modify cost
	//                effects"); no such card, no riddle. Each copy names the hand card it shows (TAG_SCRIPT_DATA_NUM_1) and shows
	//                that card's Cost with its modifiers (owner 2026-12-07 A7: the effective cost, for the offer and as shown).
	//   RiddleGuess  the hand card guessed this turn, on the power (TAG_SCRIPT_DATA_NUM_1; 0 none). A new riddle clears it, a
	//                counter spends it.
	//   CounterGuessed  Generic.PlayCardBlock, after the payment and before the card's own play: the guessed card, played from
	//                the boss's hand, is countered whatever its type (owner 2026-12-07 A7: "immediately countered"; the Mana stays
	//                spent and nothing of the card resolves), with the engine's counters where it has one: a spell as
	//                Counterspell's (Spell.IsCountered: it resolves nothing), a minion as Counter's (CounterRules: placed, its
	//                "when played" triggers run, then set aside without being summoned). The engine has no counter of a weapon, a
	//                hero or a location: one is countered by leaving the play at once for the set-aside zone, never equipped,
	//                played or placed.
	// The guess is public (both players saw it), so it lives on the boss's power, which clones and AI simulations copy.
	public static partial class EncounterRules
	{
		/// <summary>ULDA_BOSS_58p Riddle of the Sphinx.</summary>
		public const string Riddle = "ULDA_BOSS_58p";

		/// <summary>The id of the boss hand card the run player guessed this turn (0: none), read from <paramref name="boss"/>'s Riddle of the Sphinx.</summary>
		public static int RiddleGuess(Controller boss) =>
			boss?.Hero?.HeroPower is HeroPower p && p.Card.Id == Riddle ? p[GameTag.TAG_SCRIPT_DATA_NUM_1] : 0;

		/// <summary>The boss's hand cards the riddle shows now: those it can pay for this turn, in hand order.</summary>
		public static List<IPlayable> RiddleCards(Controller boss) =>
			boss.HandZone.Where(p => p.Cost <= boss.RemainingMana).ToList();

		/// <summary>
		/// Asks the riddle for <paramref name="boss"/> (its turn, after its draw): clears the last guess and gives the run player a
		/// choice of copies of <see cref="RiddleCards"/>, each naming the card it shows and showing its Cost with its modifiers;
		/// <paramref name="follow"/> records the pick.
		/// </summary>
		internal static void AskRiddle(Game game, Controller boss, HeroPower power, Tasks.ISimpleTask follow)
		{
			power[GameTag.TAG_SCRIPT_DATA_NUM_1] = 0;
			if (game.State == State.COMPLETE) return;
			var shown = RiddleCards(boss);
			if (shown.Count == 0) return;
			Controller guesser = boss.Opponent;
			if (!Generic.CreateChoiceCards.Invoke(guesser, power, null, ChoiceType.GENERAL, ChoiceAction.STACK, shown.Select(p => p.Card).ToArray(), follow)) return;
			Choice choice = guesser.Choice;
			while (choice.NextChoice != null) choice = choice.NextChoice;
			for (int i = 0; i < shown.Count && i < choice.Choices.Count; i++)
			{
				var copy = (IPlayable)game.IdEntityDic[choice.Choices[i]];
				copy[GameTag.TAG_SCRIPT_DATA_NUM_1] = shown[i].Id;
				// Owner A7: the offer shows the Cost the boss would pay (its modifiers included), not the printed one.
				if (copy.Cost != shown[i].Cost) copy.Cost = shown[i].Cost;
			}
		}

		/// <summary>The run player's pick: the hand card the chosen copy shows becomes the guess.</summary>
		internal static void RiddleAnswered(IEntity power, IPlayable chosen)
		{
			if (power is HeroPower p && p.Card.Id == Riddle && chosen != null) p[GameTag.TAG_SCRIPT_DATA_NUM_1] = chosen[GameTag.TAG_SCRIPT_DATA_NUM_1];
		}

		/// <summary>
		/// Counters <paramref name="source"/> when it is the guessed card (Generic.PlayCardBlock, after the payment): true when the
		/// play stops here (a weapon, a hero or a location, set aside), false when the card's own play goes on (not guessed, or a
		/// spell or a minion, whose play then counters it).
		/// </summary>
		internal static bool CounterGuessed(Controller c, IPlayable source, bool playedFromHand)
		{
			if (!playedFromHand || source == null || source.Id == 0 || RiddleGuess(c) != source.Id) return false;
			c.Hero.HeroPower[GameTag.TAG_SCRIPT_DATA_NUM_1] = 0;
			switch (source)
			{
				case Spell spell:
					CounterRules.CounterSpell(spell);
					return false;
				case Minion minion:
					minion[GameTag.CANT_PLAY] = 1;
					return false;
				default:
					c.Game.Log(LogLevel.INFO, BlockType.ACTION, "Riddle", !c.Game.Logging ? "" : $"{source} is countered by Riddle of the Sphinx.");
					c.SetasideZone.Add(source);
					return true;
			}
		}
	}
}
