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
	// Combined Wild run, spec D9 (handoff/combined-wild/content-design.md): the Wild ruleset's own content. Eight treasures, two
	// twists and three tavern options; the run layer offers them to Wild-ruleset runs only (data/dungeon-run/content-wild-v1.json,
	// DungeonRunWildContent). Every shell is a borrowed, unscripted Tavern Brawl entity, as the registry requires. The treasures read
	// the engine's own mechanic state: the Jade Golem counter (Entity.JadeGolem), the C'Thun ritual (RitualTask, its set-aside
	// proxy), Corpses (CorpseRules) and the match's random pool (Quests, Legendaries, pack cards).
	public static partial class DungeonRunContent
	{
		/// <summary>The real card-pack odds per card, in permille, by rarity (common, rare, epic, legendary): Pack Rain and the Wild Pack Stall.</summary>
		public static readonly IReadOnlyList<KeyValuePair<Rarity, int>> PackOdds = new[]
		{
			new KeyValuePair<Rarity, int>(Rarity.COMMON, 715), new KeyValuePair<Rarity, int>(Rarity.RARE, 229),
			new KeyValuePair<Rarity, int>(Rarity.EPIC, 44), new KeyValuePair<Rarity, int>(Rarity.LEGENDARY, 12),
		};

		/// <summary>The rarity a pack roll in [0, 1000) lands on (<see cref="PackOdds"/>).</summary>
		public static Rarity PackRarity(int roll)
		{
			foreach (var pair in PackOdds)
			{
				if (roll < pair.Value) return pair.Key;
				roll -= pair.Value;
			}
			return Rarity.COMMON;
		}

		/// <summary>The Armor highlander_charter gives.</summary>
		public const int HighlanderArmor = 5;
		/// <summary>The Jade Golem counter jade_shrine starts at: the first Jade Golem is a 4/4.</summary>
		public const int JadeShrineStart = 3;
		/// <summary>The ritual buff cthun_altar gives the shuffled C'Thun.</summary>
		public const int CthunAltarBuff = 4;
		/// <summary>The Corpses grave_shovel starts with.</summary>
		public const int GraveShovelCorpses = 6;
		/// <summary>The cards Pack Rain gives each player.</summary>
		public const int PackRainCards = 3;

		/// <summary>
		/// The Quests questing_satchel may give <paramref name="c"/>: the scripted Quests (not Questlines, not Sidequests) of its hero's
		/// class in the match's random pool that this game lets its generation yield, ordinal by id.
		/// </summary>
		public static IReadOnlyList<Card> WildQuestCandidates(Controller c)
		{
			Game game = c.Game;
			var pool = Cards.RandomPool(game, PoolDestination.Hand, c.Hero);
			// ClassAndNeutral, not the new-mode ClassOnly: the class filter below is the same, and a legacy-pool game reads it too.
			return pool.ClassAndNeutral(c.HeroClass).Where(card => card != null && card.Class == c.HeroClass && card.Tags.ContainsKey(GameTag.QUEST)
					&& !card.Tags.ContainsKey((GameTag)1725) && SabberStoneCore.CardSets.Client.WaveGate.Implemented(card)
					&& !(game.FiltersGenerated && game.BlocksGenerated(card)))
				.GroupBy(card => card.Id, StringComparer.Ordinal).Select(g => g.First()).OrderBy(card => card.Id, StringComparer.Ordinal).ToList();
		}

		/// <summary>
		/// Scripted cards of <paramref name="rarity"/> (any rarity for INVALID) of <paramref name="c"/>'s hero class or Neutral from the
		/// match's generation pool (run exclusions honoured): Pack Rain's and Format Chaos's pool.
		/// </summary>
		public static IReadOnlyList<Card> WildClassAndNeutral(Controller c, Rarity rarity)
		{
			var source = c.Hero;
			var own = RandomCardTask.GetCardList(source, cardClass: c.HeroClass, rarity: rarity);
			var neutral = c.HeroClass == CardClass.NEUTRAL ? new List<Card>() : RandomCardTask.GetCardList(source, cardClass: CardClass.NEUTRAL, rarity: rarity);
			return own.Concat(neutral).Where(card => card != null && card.Type != CardType.HERO && SabberStoneCore.CardSets.Client.WaveGate.Implemented(card))
				.GroupBy(card => card.Id, StringComparer.Ordinal).Select(g => g.First()).OrderBy(card => card.Id, StringComparer.Ordinal).ToList();
		}

		/// <summary>highlander_charter: the deck and opening hand hold no two cards with the same id.</summary>
		public static bool HighlanderHolds(Controller c)
		{
			var ids = c.DeckZone.Select(p => p.Card.Id).Concat(c.HandZone.Where(p => p.Card.Id != "GAME_005").Select(p => p.Card.Id)).ToList();
			return ids.Count == ids.Distinct(StringComparer.Ordinal).Count();
		}

		private static void HighlanderCharter(Controller c)
		{
			if (!HighlanderHolds(c)) return;
			// The highest-cost minion of the deck (ties: the first in deck order, a fact the run player cannot steer).
			IPlayable best = null;
			foreach (IPlayable p in c.DeckZone)
				if (p is Minion && (best == null || p.Card.Cost > best.Card.Cost)) best = p;
			if (best != null) Generic.Draw(c, best);
			c.Hero.GainArmor(c.Hero, HighlanderArmor);
		}

		private static void QuestingSatchel(Controller c)
		{
			var pool = WildQuestCandidates(c);
			if (pool.Count == 0) return;
			Generic.AddHandPhase(c, Entity.FromCard(c, pool[c.Game.Random.Next(pool.Count)]));
			c.Game.OnRandomHappened(true);
		}

		private static void CthunAltar(Controller c)
		{
			Generic.ShuffleIntoDeck(c, c.Hero, Entity.FromCard(c, Cards.FromId("OG_280")));
			// The engine's C'Thun ritual: the set-aside proxy carries the buff, and the shuffled C'Thun copies it when drawn.
			new RitualTask(CthunAltarBuff).Process(c.Game, c, c.Hero, null);
		}

		private static void PackRain(Game game)
		{
			foreach (Controller c in new[] { game.FirstPlayer, game.FirstPlayer.Opponent })
				// The rule runs outside any task, so the generator is the player whose turn it is: each side's picks pass its
				// own generation filter too (a boss never gets a Secret or a card its AI cannot play), as the encounter rules do.
				using (game.GenerateFor(c))
					for (int i = 0; i < PackRainCards; i++)
					{
						var pool = WildClassAndNeutral(c, PackRarity(game.Random.Next(1000)));
						if (pool.Count == 0) pool = WildClassAndNeutral(c, Rarity.COMMON);
						if (pool.Count == 0) break;
						Generic.AddHandPhase(c, Entity.FromCard(c, pool[game.Random.Next(pool.Count)]));
					}
			game.OnRandomHappened(true);
		}

		private static void FormatChaos(Controller c)
		{
			var pool = WildClassAndNeutral(c, Rarity.LEGENDARY);
			if (pool.Count == 0) return;
			Generic.AddHandPhase(c, Entity.FromCard(c, pool[c.Game.Random.Next(pool.Count)]));
			c.Game.OnRandomHappened(true);
		}

		/// <summary>A global rule shell (<see cref="RunContentKind.Rule"/>): the display card of a run-layer twist; its effect and hooks act in the match.</summary>
		private static void WildRule(string key, string shell, string name, string text, string effectKey, RuleHooks hooks) =>
			Add(new RunContent
			{
				Key = key, Kind = RunContentKind.Rule, ShellId = shell, Name = name, Text = text, EffectKey = effectKey, RuleHooks = hooks,
				Script = () => new CardDef(),
				Shape = card => card.SetPrintedCost(0),
			});

		/// <summary>A tavern option shell (<see cref="RunContentKind.TavernOption"/>): display only; the run layer runs its op.</summary>
		private static void TavernOption(string key, string shell, string name, string text, int cost) =>
			Add(new RunContent
			{
				Key = key, Kind = RunContentKind.TavernOption, ShellId = shell, Name = name, Text = text, Cost = cost,
				Script = () => new CardDef(),
				Shape = card => card.SetPrintedCost(cost),
			});

		private static void WildContent()
		{
			Effect("fx_wild_gemini", "TB_PickYourFate_1_Ench", "Gemini Amulet", "Your Hero Power costs (1) less.",
				() => new Power { Aura = new Aura(AuraType.HEROPOWER, Effects.ReduceCost(1)) });
			Effect("fx_wild_blindfold", "TB_PickYourFate_3_Ench", "Illidari Blindfold", "Your <b>Outcast</b> cards cost (1) less.",
				() => new Power { Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Condition = new SelfCondition(p => p.Card[GameTag.OUTCAST] == 1) } });
			Effect("fx_wild_format_chaos", "TB_PickYourFate_5_Ench", "Format Chaos", "At the start of your turn, add a random Legendary to your hand.",
				() => new Power { Trigger = Trig(TriggerType.TURN_START, Custom(FormatChaos)) });

			Treasure("highlander_charter", "Highlander Charter",
				"<b>Passive</b>\nIf your deck has no duplicates at the start of the game, draw your highest-cost minion and gain 5 Armor.",
				onStart: HighlanderCharter);
			Treasure("questing_satchel", "Questing Satchel", "<b>Passive</b>\nStart the game with a random Quest of your class in your hand.",
				onStart: QuestingSatchel);
			Treasure("jade_shrine", "Jade Shrine", "<b>Passive</b>\nYour Jade Golems start at 4/4.",
				onStart: c => c.JadeGolem = Math.Max(c.JadeGolem, JadeShrineStart));
			Treasure("cthun_altar", "C'Thun's Altar", "<b>Passive</b>\nShuffle C'Thun into your deck. It has +4/+4.", onStart: CthunAltar);
			Treasure("gemini_amulet", "Gemini Amulet", "<b>Passive</b>\nYour Hero Power is upgraded and costs (1) less.",
				effect: "fx_wild_gemini", upgradePower: true);
			Treasure("grave_shovel", "Grave Shovel", "<b>Passive</b>\nStart the game with 6 Corpses.",
				onStart: c => CorpseRules.Gain(c, GraveShovelCorpses));
			Treasure("illidari_blindfold", "Illidari Blindfold", "<b>Passive</b>\nYour <b>Outcast</b> cards cost (1) less.", effect: "fx_wild_blindfold");
			// "Once per turn" (the design) is a deck card here: it shuffles itself back, so it returns at most once per draw (Q line).
			Spell("every_card_grimoire", "TB_014", "Every-Card Grimoire", "<b>Discover</b> a card from any set. Shuffle this into your deck.", 2, HandRoom,
				() => ComplexTask.Create(new DiscoverTask(DiscoverType.ALL),
					Custom(c => Generic.ShuffleIntoDeck(c, c.Hero, Entity.FromCard(c, Cards.FromId("TB_014"))))));

			WildRule("format_chaos", "TB_PickYourFate_5", "Twist - Format Chaos",
				"At the start of each player's turn, that player adds a random Legendary to their hand.", "fx_wild_format_chaos", null);
			WildRule("pack_rain", "TB_PickYourFate_6", "Twist - Pack Rain",
				"Both players start the game with 3 random cards from a card pack of their class.", null, new RuleHooks { OnStart = PackRain });

			TavernOption("wild_pack_stall", "TB_Presents_001", "Wild Pack Stall",
				"Open a 5-card pack of your classes' cards (at least one Rare or better). Keep one.", 1);
			TavernOption("meta_shipment", "TB_SC20_001a", "Meta Shipment", "Add 2 random cards from your class's famous decks to your deck.", 1);
			TavernOption("era_swap", "TB_012", "Era Swap",
				"Transform a card in your deck into a random card of the same class and Cost from another set.", 1);
		}

		/// <summary>The Wild content rule whose display shell is <paramref name="shellId"/>, or null.</summary>
		public static RunContent WildRuleFor(string shellId)
		{
			var content = shellId == null ? null : ForShell(shellId);
			return content != null && content.Kind == RunContentKind.Rule ? content : null;
		}
	}
}
