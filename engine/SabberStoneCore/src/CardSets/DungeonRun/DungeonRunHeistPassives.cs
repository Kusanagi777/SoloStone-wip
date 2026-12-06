using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.DungeonRun
{
	public static partial class DungeonRunContent
	{
		// ---------------------------------------------------------------- HeistPassives
		// The Dalaran Heist passive treasures (phase 6, family F8), keyed and shelled by their own client ids, so the treasure
		// picker shows the real card; every name and text is the client's own, word for word (facts/violet-hold-2026-09.json).
		// Each aura or trigger is an Effect attached to the run player at match start (DungeonRunSetup.ApplyAfterStart), on the
		// client's own "<id>e" player enchantment where the client has one, else on a borrowed, unscripted Battlegrounds or
		// Tavern Brawl player-enchantment shell with the treasure's own name and text. The four "At the start of the game"
		// treasures (737, 739, 743, 745) are Start of Game effects declared on their effect shell (StartOfGameRules): the
		// attached enchantment is a pending source that StartOfGameRules.Resolve runs after both mulligans. The rule changes
		// (735 half cost and two plays a turn, 747 no Fatigue) are engine legality and cost checks (RunPlayerRules), so the
		// options list and the bot's own search see them; 748 is the engine's spells-cost-Health rule. DALA_736 Stargazing is
		// GILA_513 Cult of the Wolf's rule (H6 HeroPowerTwice). The treasures are the run player's only (DungeonRunAdmission);
		// no boss deck lists one. Every random choice uses the game RNG; every piece of state is an entity tag or enchantment,
		// so clones and AI simulations replay it. DALA_740 Wondrous Wisdomball follows a SoloStone rule (owner 2026-12-06, not
		// retail): see the Wisdomball section below.

		/// <summary>The 16 Heist passive treasure ids of family F8, in id order.</summary>
		public static readonly IReadOnlyList<string> HeistPassiveIds = new[]
		{
			"DALA_728", "DALA_731", "DALA_733", "DALA_735", "DALA_736", "DALA_737", "DALA_738", "DALA_739", "DALA_740", "DALA_741",
			"DALA_743", "DALA_744", "DALA_745", "DALA_746", "DALA_747", "DALA_748",
		};

		// ---------------------------------------------------------------- DALA_740 Wondrous Wisdomball (a SoloStone rule)
		// "Passive. Occasionally gives helpful advice." The client data states no trigger or chance; the owner's rule (2026-12-06,
		// flagged as SoloStone's, not retail's) takes the 21 trigger -> effect pairs of the wiki's Wondrous Wisdomball page: each
		// trigger event rolls each of its pairs, in pair order, with a chance of 2% times the run round (RunMatchPlan.Round; round
		// 1 outside a run), on the game RNG; at most one Wisdomball effect fires per game turn (EncounterRules.WisdomTurn on the
		// owner's controller). Pair 2 ("you go first") is a no-op: the run player always goes first. The amounts the page leaves
		// open are SoloStone readings from the client's hidden helper cards where they state one (DALA_740ts copies, ts3 three
		// random minions, ts4 a random Legendary, ts5 three random Taunt minions, DALA_740e2 the Ice Block), else the smallest
		// reading: the constants below. Every piece of state is a tag of the owner's controller or of its player enchantment
		// (DALA_740e: TAG_SCRIPT_DATA_NUM_2 the turn its counts belong to, ENT_1 enemy attacks on the hero, ENT_2 enemy summons,
		// NUM_6 the Fatigue it last saw), so clones and AI simulations replay it.

		/// <summary>DALA_740: the chance per trigger event and pair, in percent, per run round.</summary>
		public const int WisdomChancePerRound = 2;
		/// <summary>DALA_740 pair 5 ("only a few cards in hand"): at most this many cards (SoloStone reading).</summary>
		public const int WisdomFewCards = 2;
		/// <summary>DALA_740 pairs 5, 13 and 14: random minions given or summoned (DALA_740ts3 and ts5 state three).</summary>
		public const int WisdomRandomMinions = 3;
		/// <summary>DALA_740 pair 6: extra copies, 2 to 4 (the wiki's pair; DALA_740ts states 2 - 5).</summary>
		public const int WisdomCopiesMin = 2, WisdomCopiesMax = 4;
		/// <summary>DALA_740 pairs 15 and 16 ("multiple" enemy attacks on the hero or enemy summons in one turn): the second one (SoloStone reading).</summary>
		public const int WisdomMultiple = 2;
		/// <summary>DALA_740 pair 19: random cards a Fatigue refill shuffles into the deck.</summary>
		public const int WisdomRefill = 10;
		/// <summary>DALA_740 pair 11: random Treasures a played Treasure shuffles into the deck.</summary>
		public const int WisdomTreasures = 3;

		/// <summary>Proofs only (this thread): the pairs that may roll; null, the default, lets every pair roll.</summary>
		[ThreadStatic] internal static Func<int, bool> WisdomPairFilter;

		/// <summary>DALA_740's chance per roll in this match, in percent: 2% times the run round, at most 100.</summary>
		public static int WisdomChance(Game g) => Math.Min(100, WisdomChancePerRound * Math.Max(1, g?.HeistOrNull?.Round ?? 1));

		/// <summary>DALA_739 Book of Wonders: the card it shuffles (Scroll of Wonder, Casts When Drawn) and how many.</summary>
		public const string ScrollOfWonder = "LOOT_106t";
		public const int BookOfWondersScrolls = 10;
		/// <summary>DALA_745 The Hand of Rafaam: the card the opponent is given (Cursed!) and how many.</summary>
		public const string RafaamCurse = "LOE_007t";
		public const int RafaamCurses = 2;
		/// <summary>DALA_743 Dr. Boom's Remote: how many Boom Bots (<see cref="BoomBot"/>) it summons.</summary>
		public const int RemoteBoomBots = 3;
		/// <summary>DALA_735 Robes of Gaudiness: the cards its owner may play each turn.</summary>
		public const int GaudyPlaysPerTurn = 2;
		/// <summary>DALA_741 Togwaggle's Dice: each card's new Cost is drawn from 0 to this, inclusive.</summary>
		public const int TogwaggleMaxCost = 10;
		/// <summary>DALA_747 Elixir of Vim: the extra cards drawn at the start of each of its owner's turns.</summary>
		public const int VimExtraDraws = 2;
		/// <summary>DALA_746 Elixir of Vigor: the copies shuffled after each minion played, and their Cost.</summary>
		public const int VigorCopies = 2;
		/// <summary>DALA_746's cost enchantment: a borrowed, unscripted client enchantment ("Cost = 1", "Costs (1).").</summary>
		public const string VigorCostShell = "GBL_001e";

		/// <summary>
		/// DALA_738 A Prince's Ring: the Death Knight hero powers a run may get (the Knights of the Frozen Throne Death Knight
		/// heroes' powers), each scripted, clickable and admitted for the run player (DungeonRunValidator checks each one).
		/// Left out: Build-A-Beast (ICC_828p, a crafted Zombeast that is a run-time combined card the client cannot be sent),
		/// Death's Shadow (ICC_827p, a passive power, which a replacement after game start never activates) and Plague Lord
		/// (ICC_832p, a Choose One power the engine does not script).
		/// </summary>
		public const string PrincesRingId = "DALA_738";
		/// <summary>The powers <see cref="PrincesRingId"/> may swap in.</summary>
		public static readonly IReadOnlyList<string> PrincesRingPowers = new[]
		{
			"ICC_481p", "ICC_829p", "ICC_830p", "ICC_831p", "ICC_833h", "ICC_834h",
		};

		/// <summary>DALA_737 Resourcefulness: the weapons its Start of Game effect may equip (scripted, generation pool, ordinal).</summary>
		public static IReadOnlyList<Card> ResourcefulnessWeapons(Controller c, IEntity source)
		{
			using (c.Game.GenerateFor(c))
				return RandomCardTask.GetCardList(source, CardType.WEAPON).Where(card => SabberStoneCore.CardSets.Client.WaveGate.Implemented(card) && card.Type == CardType.WEAPON)
					.GroupBy(card => card.Id, StringComparer.Ordinal).Select(x => x.First()).OrderBy(card => card.Id, StringComparer.Ordinal).ToArray();
		}

		/// <summary>
		/// DALA_737's Start of Game effect: a random weapon of <see cref="ResourcefulnessWeapons"/>, equipped, with +1/+1. Built on
		/// first use: a task that names a card reads the card database, which must not load while this content is built.
		/// </summary>
		private static ISimpleTask ResourcefulnessTask() => ComplexTask.Create(
			new CustomTask((g, c, s, t, stack) =>
			{
				var pool = ResourcefulnessWeapons(c, s);
				stack.Playables = pool.Count == 0 ? Array.Empty<IPlayable>() : new[] { Entity.FromCard(c, pool[g.Random.Next(pool.Count)]) };
				if (pool.Count > 0) g.OnRandomHappened(true);
			}),
			new WeaponTask(),
			new AddEnchantmentTask("DALA_737e", EntityType.WEAPON));

		/// <summary>DALA_738's start: the run hero's power becomes a random one of <see cref="PrincesRingPowers"/> (game RNG).</summary>
		private static void PrincesRing(Controller c)
		{
			string id = PrincesRingPowers[c.Game.Random.Next(PrincesRingPowers.Count)];
			new ReplaceHeroPower(Cards.FromId(id)).Process(c.Game, c, c.Hero, null);
			c.Game.OnRandomHappened(true);
		}

		/// <summary>
		/// DALA_741's end of turn: every card in its owner's hand gets a random Cost from 0 to <see cref="TogwaggleMaxCost"/> (a
		/// set Cost, as a card's printed Cost changes; later discounts and auras still apply), marked with Roll the Dice (DALA_741e2).
		/// </summary>
		private static void RollTheDice(Game g, Controller c, IEntity s)
		{
			Card dice = Cards.FromId("DALA_741e2");
			foreach (IPlayable card in c.HandZone.ToArray())
			{
				card.Cost = g.Random.Next(TogwaggleMaxCost + 1);
				if (card.AppliedEnchantments?.Any(e => e.Card == dice) != true) Generic.AddEnchantmentBlock(g, dice, (IPlayable)s, card);
			}
			if (c.HandZone.Count > 0) g.OnRandomHappened(true);
		}

		/// <summary>
		/// An effect shell whose card is also a Start of Game source: the attached enchantment runs the task <paramref name="task"/>
		/// builds (once, on first use: a task that names a card reads the card database, which must not load while this content is
		/// built).
		/// </summary>
		private static void StartOfGameEffect(string key, string shell, string name, string text, Func<ISimpleTask> task)
		{
			Effect(key, shell, name, text, () => new Power());
			var built = new Lazy<ISimpleTask>(task);
			WithShape(key, card =>
			{
				if (!StartOfGameRules.HasEffect(card))
					StartOfGameRules.Declare(card, source => source.Game.TaskQueue.Enqueue(built.Value, source.Controller, source, null));
			});
		}

		/// <summary>Adds <paramref name="more"/> to a content entry's card shape (run once per card load).</summary>
		private static void WithShape(string key, Action<Card> more)
		{
			RunContent content = Get(key);
			Action<Card> shape = content.Shape;
			content.Shape = card => { shape?.Invoke(card); more(card); };
		}

		private static void HeistPassives()
		{
			// ---------------- effects (the client's names; a null text keeps the client's own, which has none)
			Effect("fx_DALA_728", "DALA_728e", "Recycling Player Enchantment", null,
				() => new Power { Trigger = Trig(TriggerType.DEATH, new ArmorTask(2), TriggerSource.FRIENDLY, SelfCondition.IsMinion) });
			Effect("fx_DALA_731", "DALA_731e", "Rocket Backpacks Player Enchantment", null,
				() => new Power { Aura = new Aura(AuraType.BOARD, new SabberStoneCore.Enchants.Effect(GameTag.RUSH, EffectOperator.SET, 1)) });
			// The left-most card: a restless hand aura, re-checked on every aura update, so the discount moves when that card leaves.
			Effect("fx_DALA_733", "DALA_733e", "Emerald Goggles Player Enchantment", null,
				() => new Power
				{
					Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
					{
						Restless = true,
						Condition = new SelfCondition(p => p.Zone == p.Controller.HandZone && p.ZonePosition == 0),
					}
				});
			// Half cost and the play limit are engine checks keyed by this enchantment (RunPlayerRules): the Cost getter halves
			// (rounded up) its owner's cards in hand, and the play check refuses a third card in a turn.
			Effect("fx_DALA_735", "DALA_735e", "Robes of Gaudiness Player Enchantment", "Your cards cost half, but you can only play two cards each turn.",
				() => new Power());
			WithShape("fx_DALA_735", card => { RunPlayerRules.DeclareHalfCost(card); RunPlayerRules.DeclarePlayLimit(card, GaudyPlaysPerTurn); });
			Effect("fx_DALA_736", "DALA_736e", "Stargazing Player Enchant", null, () => HeroPowerTwice(1));
			StartOfGameEffect("fx_DALA_737", "TB_BaconShop_1P_PlayerE", "Resourcefulness",
				"At the start of the game, equip a random weapon. Give it +1/+1.", ResourcefulnessTask);
			Buff("fx_DALA_737e", "DALA_737e", "E.V.I.L. Upgrade", "+1 Attack and +1 Durability.",
				Effects.Attack_N(1), new SabberStoneCore.Enchants.Effect(GameTag.DURABILITY, EffectOperator.ADD, 1));
			StartOfGameEffect("fx_DALA_739", "TB_BaconShop_8P_PlayerE", "Book of Wonders",
				"At the start of the game, shuffle 10 'Scrolls of Wonder' into your deck.", () => new AddCardTo(ScrollOfWonder, EntityType.DECK, BookOfWondersScrolls));
			Effect("fx_DALA_741", "DALA_741e", "Togwaggle's Dice Player Enchantment", "At the end of your turn, randomize the cost of all cards in your hand.",
				() => new Power { Trigger = Trig(TriggerType.TURN_END, new CustomTask((g, c, s, t, stack) => RollTheDice(g, c, s))) });
			Effect("fx_DALA_741e2", "DALA_741e2", "Roll the Dice", "Cost manipulated by Togwaggle's Dice.", () => new Power());
			StartOfGameEffect("fx_DALA_743", "TB_BaconShop_3ofKindChecke", "Dr. Boom's Remote",
				"At the start of the game, summon three 1/1 Boom Bots.", () => new SummonTask(BoomBot, RemoteBoomBots));
			Effect("fx_DALA_744", "DALA_744e", "Hagatha's Embrace Player Enchantment", "At the start of your turn, give a random minion in your hand +1/+1.",
				() => new Power
				{
					Trigger = Trig(TriggerType.TURN_START, ComplexTask.Create(
						new IncludeTask(EntityType.HAND), new FilterStackTask(SelfCondition.IsMinion), new RandomTask(1, EntityType.STACK),
						new AddEnchantmentTask("DALA_744e2", EntityType.STACK)))
				});
			Buff("fx_DALA_744e2", "DALA_744e2", "Hagatha's Embrace", "+1/+1.", Effects.AttackHealth_N(1));
			StartOfGameEffect("fx_DALA_745", "TB_DeckRecipe_MyDeckID", "The Hand of Rafaam",
				"At the start of the game, give your opponent two 'Cursed!' cards.", () => new AddCardTo(RafaamCurse, EntityType.OP_HAND, RafaamCurses));
			// "Copies of it": the engine's copy rule, shuffled into the owner's deck, each then set to cost (1).
			Effect("fx_DALA_746", "DALA_746e", "Elixir of Vigor Player Enchantment", "After you play a minion, shuffle two copies of it into your deck. They cost (1).",
				() => new Power
				{
					Trigger = Trig(TriggerType.AFTER_PLAY_MINION, ComplexTask.Create(
						new CopyTask(EntityType.TARGET, Zone.DECK, VigorCopies, addToStack: true),
						new AddEnchantmentTask(VigorCostShell, EntityType.STACK)))
				});
			Buff("fx_DALA_746_cost", VigorCostShell, "Cost = 1", "Costs (1).", Effects.SetCost(1));
			Effect("fx_DALA_747", "DALA_747e", "Elixir of Vim Player Enchantment", "Draw 2 additional cards each turn.",
				() => new Power { Trigger = Trig(TriggerType.TURN_START, new DrawTask(VimExtraDraws)) });
			WithShape("fx_DALA_747", RunPlayerRules.DeclareFatigueImmune);
			Effect("fx_DALA_740", "DALA_740e", "Wondrous Wisdomball Player Enchantment", null, () => new Power { Trigger = WisdomTriggers() });
			Effect("fx_DALA_740e2", "DALA_740e2", "Wondrous Wisdomball Ice Block", null, () => new Power
			{
				Enchant = new Enchant(new SabberStoneCore.Enchants.Effect(GameTag.IMMUNE, EffectOperator.SET, 1)),
				// Until the end of the opponent's turn: removed when a turn of its target's opponent ends.
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, stack) =>
					{
						if (s is Enchantment e && g.CurrentPlayer != e.Target.Controller) RemoveEnchantmentTask.Task.Process(g, c, s, t, stack);
					}),
				},
			});
			Effect("fx_DALA_748", "DALA_748e", "Elixir of Vile Player Enchantment", "Your spells cost Health instead of Mana.",
				() => new Power { Aura = new Aura(AuraType.CONTROLLER, new SabberStoneCore.Enchants.Effect(GameTag.SPELLS_COST_HEALTH, EffectOperator.SET, 1)) });

			// ---------------- the treasures (name and text as the client prints them)
			Treasure("DALA_728", "Recycling", "<b>Passive</b>\nAfter a friendly minion dies, gain 2 armor.", effect: "fx_DALA_728", ownShell: true);
			Treasure("DALA_731", "Rocket Backpacks", "<b>Passive</b>\nYour minions have <b>Rush</b>.", effect: "fx_DALA_731", ownShell: true);
			Treasure("DALA_733", "Emerald Goggles", "<b>Passive</b>\nThe left-most card in your hand costs (2) less.", effect: "fx_DALA_733", ownShell: true);
			Treasure("DALA_735", "Robes of Gaudiness", "<b>Passive</b>\nYour cards cost half, but you can only play two cards each turn.",
				effect: "fx_DALA_735", ownShell: true);
			Treasure("DALA_736", "Stargazing", "<b>Passive</b>\nYou can use your Hero Power twice each turn.\nIt costs (1) less.", effect: "fx_DALA_736", ownShell: true);
			Treasure("DALA_737", "Resourcefulness", "<b>Passive</b>\nAt the start of the game, equip a random weapon. Give it +1/+1.",
				effect: "fx_DALA_737", ownShell: true);
			Treasure("DALA_738", "A Prince's Ring", "<b>Passive</b>\nReplace your starting Hero Power with a random Death Knight one.",
				onStart: PrincesRing, ownShell: true);
			Treasure("DALA_739", "Book of Wonders", "<b>Passive</b>\nAt the start of the game, shuffle 10 'Scrolls of Wonder' into your deck.",
				effect: "fx_DALA_739", ownShell: true);
			Treasure("DALA_741", "Togwaggle's Dice", "<b>Passive</b>\nAt the end of your turn, randomize the cost of all cards in your hand.",
				effect: "fx_DALA_741", ownShell: true);
			Treasure("DALA_743", "Dr. Boom's Remote", "<b>Passive</b>\nAt the start of the game, summon three 1/1 Boom Bots.", effect: "fx_DALA_743", ownShell: true);
			Treasure("DALA_744", "Hagatha's Embrace", "<b>Passive</b>\nAt the start of your turn, give a random minion in your hand +1/+1.",
				effect: "fx_DALA_744", ownShell: true);
			Treasure("DALA_745", "The Hand of Rafaam", "<b>Passive</b>\nAt the start of the game, give your opponent two 'Cursed!' cards.",
				effect: "fx_DALA_745", ownShell: true);
			Treasure("DALA_746", "Elixir of Vigor", "<b>Passive</b>\nAfter you play a minion, shuffle two copies of it into your deck. They cost (1).",
				effect: "fx_DALA_746", ownShell: true);
			Treasure("DALA_747", "Elixir of Vim", "<b>Passive</b>\nYou draw an additional two cards each turn. You are <b>Immune</b> to <b>Fatigue</b>.",
				effect: "fx_DALA_747", ownShell: true);
			Treasure("DALA_748", "Elixir of Vile", "<b>Passive</b>\nYour spells cost Health instead of Mana.", effect: "fx_DALA_748", ownShell: true);
			Treasure("DALA_740", "Wondrous Wisdomball", "<b>Passive</b>\nOccasionally gives helpful advice.", effect: "fx_DALA_740",
				onStart: WisdomStart, ownShell: true);
		}

		// ---------------------------------------------------------------- DALA_740 Wondrous Wisdomball: the pairs

		/// <summary>
		/// One roll of pair <paramref name="pair"/> for <paramref name="c"/>'s Wisdomball: false when an effect already fired this
		/// game turn, a proof filters the pair out, or the roll misses; true marks the turn (the effect then fires).
		/// </summary>
		internal static bool Wisdom(Game g, Controller c, int pair)
		{
			if (g == null || g.State == State.COMPLETE || c[EncounterRules.WisdomTurn] == g.Turn + 1) return false;
			if (WisdomPairFilter != null && !WisdomPairFilter(pair)) return false;
			g.OnRandomHappened(true);
			if (g.Random.Next(100) >= WisdomChance(g)) return false;
			c[EncounterRules.WisdomTurn] = g.Turn + 1;
			return true;
		}

		// Pair 1, Start of Game: the opponent starts with more Mana Crystals (a boss's start bonus) -> the owner's are raised to
		// match. Pair 2 (going first) is a no-op.
		private static void WisdomStart(Controller c)
		{
			if (c.Opponent.BaseMana > c.BaseMana && Wisdom(c.Game, c, 1)) c.BaseMana = Math.Min(c.Opponent.BaseMana, Controller.MaxResources);
		}

		// The counts of this turn on the player enchantment (reset when the turn changes).
		private static int WisdomCount(IEntity mark, GameTag counter)
		{
			Game g = mark.Game;
			if (mark[GameTag.TAG_SCRIPT_DATA_NUM_2] != g.Turn)
			{
				mark[GameTag.TAG_SCRIPT_DATA_NUM_2] = g.Turn;
				mark[GameTag.TAG_SCRIPT_DATA_ENT_1] = 0;
				mark[GameTag.TAG_SCRIPT_DATA_ENT_2] = 0;
			}
			return mark[counter] = mark[counter] + 1;
		}

		// A helper token spell (DALA_740ts-ts5) set aside as the visible source of a Wisdomball effect.
		private static IPlayable WisdomSource(Controller c, string helper)
		{
			IPlayable token = Entity.FromCard(c, Cards.FromId(helper));
			c.SetasideZone.Add(token);
			return token;
		}

		private static List<Card> WisdomPool(Game g, Controller c, IEntity source, CardType type = CardType.INVALID, Rarity rarity = Rarity.INVALID, GameTag[] tags = null)
		{
			using (g.GenerateFor(c))
				return RandomCardTask.GetCardList(source, type, rarity: rarity, gameTagFilter: tags)
					.Where(card => SabberStoneCore.CardSets.Client.WaveGate.Implemented(card) && card.Type != CardType.HERO_POWER
						&& card.Type != CardType.ENCHANTMENT && card.Type != CardType.INVALID && (type == CardType.INVALID || card.Type == type)
						&& (rarity == Rarity.INVALID || card.Rarity == rarity))
					.GroupBy(card => card.Id, StringComparer.Ordinal).Select(x => x.First()).OrderBy(card => card.Id, StringComparer.Ordinal).ToList();
		}

		private static Card WisdomPick(Game g, List<Card> pool) => pool.Count == 0 ? null : pool[g.Random.Next(pool.Count)];

		// Pairs 13 and 14: three random Taunt minions (DALA_740ts5) for the owner, as many as fit.
		private static void WisdomTaunts(Game g, Controller c)
		{
			IPlayable source = WisdomSource(c, "DALA_740ts5");
			List<Card> pool = WisdomPool(g, c, source, CardType.MINION, tags: new[] { GameTag.TAUNT });
			for (int i = 0; i < WisdomRandomMinions && !c.BoardZone.IsFull; i++)
			{
				Card card = WisdomPick(g, pool);
				if (card != null) Generic.SummonBlock.Invoke(g, (Minion)Entity.FromCard(c, card), -1, source);
			}
		}

		private static Trigger WisdomTriggers() => new MultiTrigger(
			// Pairs 3 and 5, the start of the owner's turn: draw an extra card; with at most WisdomFewCards in hand, add three
			// random minions (DALA_740ts3).
			new Trigger(TriggerType.TURN_START)
			{
				SingleTask = new CustomTask((g, c, s, t, stack) =>
				{
					if (Wisdom(g, c, 3)) { Generic.Draw(c); return; }
					if (c.HandZone.Count <= WisdomFewCards && Wisdom(g, c, 5))
					{
						IPlayable source = WisdomSource(c, "DALA_740ts3");
						List<Card> pool = WisdomPool(g, c, source, CardType.MINION);
						for (int i = 0; i < WisdomRandomMinions && !c.HandZone.IsFull; i++)
						{
							Card card = WisdomPick(g, pool);
							if (card != null) Generic.AddHandPhase.Invoke(c, Entity.FromCard(c, card));
						}
					}
				}),
			},
			// Pairs 4, 6 and 7, the owner draws: the turn's draw (the MAIN_START step) costs its Mana Crystals (pair 4; the "rarely 1" is not
			// modelled); a drawn minion or spell gets 2-4 extra copies in hand (DALA_740ts) or costs its Mana Crystals.
			new Trigger(TriggerType.DRAW)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				SingleTask = new CustomTask((g, c, s, t, stack) =>
				{
					if (t == null || t.Zone != c.HandZone) return;
					if (g.Step == Step.MAIN_START && g.CurrentPlayer == c && Wisdom(g, c, 4)) { t.Cost = c.BaseMana; return; }
					if (t.Card.Type != CardType.MINION && t.Card.Type != CardType.SPELL) return;
					if (Wisdom(g, c, 6))
					{
						IPlayable source = WisdomSource(c, "DALA_740ts");
						int copies = WisdomCopiesMin + g.Random.Next(WisdomCopiesMax - WisdomCopiesMin + 1);
						for (int i = 0; i < copies && !c.HandZone.IsFull; i++)
						{
							IPlayable copy = Entity.FromCard(c, t.Card);
							copy[GameTag.CREATOR] = source.Id;
							Generic.AddHandPhase.Invoke(c, copy);
						}
						return;
					}
					if (Wisdom(g, c, 7)) t.Cost = c.BaseMana;
				}),
			},
			// Pair 8, the owner plays a minion: it transforms into a random Legendary minion (DALA_740ts4).
			new Trigger(TriggerType.AFTER_PLAY_MINION)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				SingleTask = new CustomTask((g, c, s, t, stack) =>
				{
					if (!(t is Minion m) || m.Zone != c.BoardZone || !Wisdom(g, c, 8)) return;
					Card card = WisdomPick(g, ScriptedLegendaryMinions(g, c, WisdomSource(c, "DALA_740ts4")));
					if (card != null) Generic.TransformBlock.Invoke(c, card, m);
				}),
			},
			// Pair 11, the owner plays a Treasure (a card of the run's treasure pool): three random Treasures are shuffled into its deck.
			new Trigger(TriggerType.AFTER_PLAY_CARD)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				SingleTask = new CustomTask((g, c, s, t, stack) =>
				{
					var pool = RunHelpers.TreasurePool(g);
					if (t == null || !pool.Contains(t.Card.Id) || !Wisdom(g, c, 11)) return;
					for (int i = 0; i < WisdomTreasures; i++)
					{
						Card card = Cards.FromId(pool[g.Random.Next(pool.Count)]);
						if (card != null) Generic.ShuffleIntoDeck(c, s, Entity.FromCard(c, card));
					}
				}),
			},
			// Pairs 9 and 10, the owner casts a spell: it is cast again on a random target, or on the same target (as Kirin Tor
			// Elemental's recast). A recast, a Secret or a Quest is not cast again.
			new Trigger(TriggerType.AFTER_CAST)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				SingleTask = new CustomTask((g, c, s, t, stack) =>
				{
					if (!(t is Spell spell) || RecastRules.IsRecast(spell) || spell.Card.IsSecret || spell.Card.IsQuest) return;
					if (Wisdom(g, c, 9)) { EncounterRules.RecastRandom(spell, s); return; }
					if (!Wisdom(g, c, 10)) return;
					ICharacter target = spell.CardTarget != 0 && g.IdEntityDic.TryGetValue(spell.CardTarget, out var e) ? e as ICharacter : null;
					RecastRules.Recast(spell, target, RecastRules.ChosenOption(spell));
				}),
			},
			// Pair 12, a friendly minion dies: a copy of it is shuffled into the owner's deck.
			new Trigger(TriggerType.DEATH)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				Condition = SelfCondition.IsMinion,
				SingleTask = new CustomTask((g, c, s, t, stack) =>
				{
					if (t != null && Wisdom(g, c, 12)) Generic.ShuffleIntoDeck(c, s, Entity.FromCard(c, t.Card));
				}),
			},
			// Pair 17, the end of the owner's turn: it takes an extra turn (as Time Warp).
			new Trigger(TriggerType.TURN_END)
			{
				SingleTask = new CustomTask((g, c, s, t, stack) =>
				{
					if (g.CurrentPlayer == c && Wisdom(g, c, 17)) new ExtraTurnEffectTask().Process(g, c, s, null, stack ?? new TaskStack());
				}),
			},
			// Pairs 16 and 13, the opponent summons a minion: on its second this turn, every minion is destroyed (pair 16);
			// otherwise three random Taunt minions for the owner (pair 13, DALA_740ts5).
			new Trigger(TriggerType.AFTER_SUMMON)
			{
				TriggerSource = TriggerSource.OP_MINIONS,
				SingleTask = new CustomTask((g, c, s, t, stack) =>
				{
					int n = WisdomCount(s, GameTag.TAG_SCRIPT_DATA_ENT_2);
					if (n == WisdomMultiple && Wisdom(g, c, 16))
					{
						foreach (Minion m in c.BoardZone.Concat(c.Opponent.BoardZone).ToArray()) m.Destroy();
						return;
					}
					if (Wisdom(g, c, 13)) WisdomTaunts(g, c);
				}),
			},
			// Pairs 15 and 14, an enemy minion attacks the owner's hero: on the second this turn, every enemy minion is Frozen
			// (pair 15); otherwise three random Taunt minions for the owner (pair 14).
			new Trigger(TriggerType.ATTACK)
			{
				TriggerSource = TriggerSource.OP_MINIONS,
				SingleTask = new CustomTask((g, c, s, t, stack) =>
				{
					if (g.ProposedDefender != c.Hero.Id) return;
					int n = WisdomCount(s, GameTag.TAG_SCRIPT_DATA_ENT_1);
					if (n == WisdomMultiple && Wisdom(g, c, 15))
					{
						foreach (Minion m in c.Opponent.BoardZone.ToArray()) m.IsFrozen = true;
						return;
					}
					if (Wisdom(g, c, 14)) WisdomTaunts(g, c);
				}),
			},
			// Pairs 19, 20 and 18, the owner's hero takes damage: Fatigue damage (its Fatigue counter rose) refills the deck with ten
			// random cards (19) or resets the Fatigue damage to 1 (20, the next Fatigue deals 1); any damage may be restored (18,
			// the amount just taken).
			new Trigger(TriggerType.TAKE_DAMAGE)
			{
				TriggerSource = TriggerSource.HERO,
				SingleTask = new CustomTask((g, c, s, t, stack) =>
				{
					int amount = g.CurrentEventData?.EventNumber ?? 0;
					bool fatigue = c.Hero.Fatigue > s[GameTag.TAG_SCRIPT_DATA_NUM_6];
					if (fatigue) s[GameTag.TAG_SCRIPT_DATA_NUM_6] = c.Hero.Fatigue;
					if (fatigue && Wisdom(g, c, 19))
					{
						List<Card> pool = WisdomPool(g, c, s);
						for (int i = 0; i < WisdomRefill && !c.DeckZone.IsFull; i++)
						{
							Card card = WisdomPick(g, pool);
							if (card != null) Generic.ShuffleIntoDeck(c, s, Entity.FromCard(c, card));
						}
						return;
					}
					if (fatigue && Wisdom(g, c, 20)) { c.Hero.Fatigue = 0; s[GameTag.TAG_SCRIPT_DATA_NUM_6] = 0; return; }
					if (amount > 0 && c.Hero.Health > 0 && !c.Hero.ToBeDestroyed && Wisdom(g, c, 18)) c.Hero.TakeHeal((IPlayable)s, amount);
				}),
			},
			// Pair 21, lethal damage to the owner's hero: it becomes Immune until the end of the opponent's turn (DALA_740e2, as
			// Ice Block's own Secret).
			new Trigger(TriggerType.PREDAMAGE)
			{
				TriggerSource = TriggerSource.HERO,
				Condition = SelfCondition.IsHeroLethalPreDamaged,
				FastExecution = true,
				SingleTask = new CustomTask((g, c, s, t, stack) =>
				{
					if (Wisdom(g, c, 21)) Generic.AddEnchantmentBlock(g, Cards.FromId("DALA_740e2"), (IPlayable)s, c.Hero);
				}),
			});
	}

	/// <summary>
	/// Run passive rules that the engine's own cost, play and draw checks read (phase 6 F8): each is keyed by a player
	/// enchantment card that a treasure attaches, so the options list, the client's view and every clone (the bot's search
	/// included) see the same rule. Declared once when the card loads (the content's card shape); a game with none of these
	/// enchantments takes one empty-set check per read.
	/// </summary>
	public static partial class RunPlayerRules
	{
		private static readonly HashSet<int> HalfCost = new HashSet<int>();
		private static readonly Dictionary<int, int> PlayLimits = new Dictionary<int, int>();
		private static readonly HashSet<int> FatigueImmune = new HashSet<int>();

		internal static void DeclareHalfCost(Card enchantment) => HalfCost.Add(enchantment.AssetId);
		internal static void DeclarePlayLimit(Card enchantment, int perTurn) => PlayLimits[enchantment.AssetId] = perTurn;
		internal static void DeclareFatigueImmune(Card enchantment) => FatigueImmune.Add(enchantment.AssetId);

		private static bool Holds(Controller c, HashSet<int> set)
		{
			var list = c?.AppliedEnchantments;
			if (set.Count == 0 || list == null || list.Count == 0) return false;
			for (int i = 0; i < list.Count; i++) if (set.Contains(list[i].Card.AssetId)) return true;
			return false;
		}

		/// <summary>DALA_735: a card in its owner's hand costs half, rounded up (the treasure's "Costs half").</summary>
		internal static int AdjustHandCost(IPlayable source, int amount)
		{
			if (amount <= 0 || HalfCost.Count == 0 || source is HeroPower) return amount;
			Controller c = source.Controller;
			if (c == null || source.Zone != c.HandZone || !Holds(c, HalfCost)) return amount;
			return (amount + 1) / 2;
		}

		/// <summary>The cards <paramref name="c"/> may still play this turn under a play limit; null when no limit holds.</summary>
		public static int? PlaysLeft(Controller c)
		{
			var list = c?.AppliedEnchantments;
			if (PlayLimits.Count == 0 || list == null || list.Count == 0) return null;
			int? limit = null;
			for (int i = 0; i < list.Count; i++)
				if (PlayLimits.TryGetValue(list[i].Card.AssetId, out int n)) limit = limit == null ? n : Math.Min(limit.Value, n);
			return limit == null ? (int?)null : Math.Max(0, limit.Value - c.NumCardsPlayedThisTurn);
		}

		/// <summary>DALA_735: a card in hand cannot be played once its owner has played its limit this turn.</summary>
		internal static bool BlocksPlay(IPlayable target) =>
			!(target is HeroPower) && PlaysLeft(target.Controller) == 0;

		/// <summary>DALA_747: drawing from an empty deck deals no Fatigue damage to its owner.</summary>
		public static bool IsFatigueImmune(Controller c) => Holds(c, FatigueImmune);
	}
}
