using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.CardSets.DungeonRun
{
	/// <summary>
	/// What one Dungeon Run fight needs from the engine. The run layer (plugin) fills it from the run state;
	/// <see cref="DungeonRunSetup"/> turns it into <see cref="GameConfig"/> fields and start-of-match effects.
	/// Player 1 is always the run player, player 2 the boss.
	/// </summary>
	public sealed class RunMatchPlan
	{
		public Card PlayerHero { get; set; }
		/// <summary>Hero power card id (a standard power or a content shell); null keeps the hero's own.</summary>
		public string PlayerHeroPowerId { get; set; }
		/// <summary>Passive treasure content keys, in pick order.</summary>
		public IList<string> PlayerTreasures { get; set; } = new List<string>();
		public List<Card> PlayerDeck { get; set; }
		/// <summary>
		/// The opponent's passive treasure content keys, in pick order (Duels, docs/design/duels.md section 7): each acts for player 2
		/// as a run player's does for player 1 (its opening cards, its match-start change and its player enchantment). Empty for
		/// every other run.
		/// </summary>
		public IList<string> BossTreasures { get; set; } = new List<string>();

		public Card BossHero { get; set; }
		public string BossHeroPowerId { get; set; }
		public int BossHealth { get; set; } = 30;
		public List<Card> BossDeck { get; set; }
		/// <summary>Deckbuilding selections for boss deck cards that need them (e.g. a library deck's Beatrix pick).</summary>
		public IReadOnlyDictionary<string, string[]> BossSideboards { get; set; }
		/// <summary>
		/// Card ids generation never yields in this fight, whoever generates (the run's admission table, Generated scope;
		/// see plugin/DungeonRun/DungeonRunAdmission.cs). Copied into <see cref="GameConfig.ExcludedGeneratedIds"/>.
		/// </summary>
		public IReadOnlyCollection<string> ExcludedGenerated { get; set; }
		/// <summary>
		/// Card ids generation never yields when the boss generates, in addition to <see cref="ExcludedGenerated"/>: cards
		/// the table admits for the run player but whose Generated rejection is a boss AI limit. Copied into
		/// <see cref="GameConfig.Player2ExcludedGeneratedIds"/>.
		/// </summary>
		public IReadOnlyCollection<string> ExcludedGeneratedBoss { get; set; }
		/// <summary>
		/// The run player's generation may yield Secrets (a catalog run, DungeonRunState.CatalogVersion 1 or later): sets
		/// <see cref="GameConfig.Player1ExcludeGeneratedSecrets"/> off. False (a legacy run) keeps it on. The boss side's
		/// generated Secrets stay off either way (<see cref="GameConfig.Player2ExcludeGeneratedSecrets"/>).
		/// </summary>
		public bool PlayerGeneratedSecrets { get; set; }
		/// <summary>
		/// A run of the Wild ruleset (DungeonRunState.Ruleset "wild", combined Wild run design D7): the match's random effects draw
		/// from the Combined pool (<see cref="GenerationFormat.Combined"/>: Standard plus the combined universe), not the frozen legacy
		/// lists. False (every legacy run) keeps <see cref="GameConfig.RunPoolsLegacy"/> on, exactly as before.
		/// </summary>
		public bool CombinedPools { get; set; }

		/// <summary>
		/// An act run's per-card records (phase 5), index-aligned with <see cref="PlayerDeck"/>: each card's persistent
		/// enchantments and opening-hand flag. Null or empty on a legacy run, which then plays exactly as before.
		/// </summary>
		public IList<RunDeckSlot> PlayerDeckSlots { get; set; }
		/// <summary>
		/// Extra Mana Crystals the boss starts with (an act's boss mana curve and its modifiers), clamped to
		/// <see cref="Controller.MaxResources"/>. 0 (every legacy run) changes nothing.
		/// </summary>
		public int BossStartManaBonus { get; set; }
		/// <summary>Extra starting hero Health for the run player beyond the treasures' (tavern Good Food, modifiers); 0 on a legacy run.</summary>
		public int PlayerHealthBonus { get; set; }
		/// <summary>Extra opening-hand cards beyond the treasures' (act modifiers); 0 on a legacy run.</summary>
		public int PlayerOpeningHandBonus { get; set; }
		/// <summary>
		/// The run hero's base Health before treasure and run bonuses (a named hero row's "health", phase 6); null keeps the
		/// portrait's printed Health, as every class row does.
		/// </summary>
		public int? PlayerHeroHealth { get; set; }
		/// <summary>
		/// The run facts card scripts read (RunHelpers); copied into
		/// <see cref="GameConfig.RunContext"/>. Null (every run before phase 6) leaves it unset.
		/// </summary>
		public RunContext RunContext { get; set; }
		/// <summary>
		/// A one-fight bonus a treasure granted last fight (ULDA_504): <see cref="RunNextFight.Mana"/> extra Mana Crystals at the
		/// start, <see cref="RunNextFight.Draws"/> extra opening-hand cards. Null for none.
		/// </summary>
		public RunNextFight NextFight { get; set; }
		/// <summary>
		/// The run player's board shrine (phase 7: a Rumble Run shrine named by the run's starter deck, a scripted one,
		/// <see cref="ShrineRules.IsScripted"/>); null for none, as on every run before phase 7. It lands at Start of Game.
		/// </summary>
		public string PlayerShrine { get; set; }
		/// <summary>How many copies of <see cref="PlayerShrine"/> start on the board: 1, or 2 with TRLA_804 Everlasting Devotion.</summary>
		public int PlayerShrineCopies { get; set; } = 1;
		/// <summary>The run's shrine upgrades (TRLA_801..809 ids), in pick order; empty without a shrine. Not passive treasures.</summary>
		public IList<string> PlayerShrineUpgrades { get; set; } = new List<string>();

		// ---- phase 8: encounters (all null, empty, 0 or false on every run before phase 8, which then plays exactly as before)
		/// <summary>The boss's board shrine (a Rumble Run champion's; a scripted shrine, <see cref="ShrineRules.IsScripted"/>); null for none.</summary>
		public string BossShrine { get; set; }
		/// <summary>
		/// The boss's generation may yield Secrets (an encounter row's "bossGeneratedSecrets": Whirt's Prediction): sets
		/// <see cref="GameConfig.Player2ExcludeGeneratedSecrets"/> off. False keeps the boss side's generated Secrets off.
		/// </summary>
		public bool BossGeneratedSecrets { get; set; }
		/// <summary>Extra opening-hand cards for the boss (0 to <see cref="GameConfig.MaxOpeningHandBonus"/>).</summary>
		public int BossOpeningHandBonus { get; set; }
		/// <summary>
		/// The boss's forms, form 0 first (the row's own hero and power); null or one entry for a boss with no forms. With
		/// <see cref="BossFormStart"/> above 0 the plan's <see cref="BossHero"/>, power, Health and deck are already that form's.
		/// </summary>
		public IList<RunForm> BossForms { get; set; }
		/// <summary>The form the boss starts in (persistent boss damage carried into a later phase); 0 on every other fight.</summary>
		public int BossFormStart { get; set; }
		/// <summary>
		/// The boss's starting hero power's cost, set on its entity after the start (the retail Tombs' Heroic Tekahn: the Normal phase
		/// powers at cost 0, owner 2026-12-07 Q15); null, the default, keeps the card's cost.
		/// </summary>
		public int? BossHeroPowerCost { get; set; }
		/// <summary>Damage the boss starts with (persistent boss damage, ULDA_115's 10); at least 1 Health is always left.</summary>
		public int BossCarriedDamage { get; set; }
		/// <summary>Damage the run hero starts with (ULDA_720 Battle Scars); at least 1 Health is always left.</summary>
		public int PlayerCarriedDamage { get; set; }
		/// <summary>The encounter's start block (boards, weapon, Armor, deck and hand adds), or null.</summary>
		public RunStart Start { get; set; }
		/// <summary>The active global rules (anomalies and twists) as their card ids, in pick order; each lands on both players.</summary>
		public IList<string> GlobalRules { get; set; } = new List<string>();
		/// <summary>
		/// Hero cards the run player is given after the mulligan (Hagatha: the other monster hunters): playing one changes the
		/// hero and power for this match only (the run layer's HeroSwitch state records it; the run's hero is never written).
		/// Each option's <see cref="RunFightHero.Hero"/> is the hero card, its Deck the cards that join the deck when it is
		/// played, its Passives the passive treasures its Battlecry offers.
		/// </summary>
		public IList<RunFightHero> PlayerHeroCards { get; set; } = new List<RunFightHero>();
		/// <summary>
		/// Passive treasures (DungeonRunContent keys) the run player chooses one of at the start of its first turn, after the draw
		/// (the retail Monster Hunt's Final Challenge: Shaw's three; owner 2026-12-05 O6). The pick is attached for this match only
		/// (EncounterRules.AttachPassive), never a run treasure. Empty, the default, offers nothing.
		/// </summary>
		public IList<string> PlayerOpeningPassives { get; set; } = new List<string>();
		/// <summary>
		/// The run stat counters (<see cref="RunCounters.Names"/>) to count for the run player in this fight (the retail Heist's Hero
		/// Power unlocks); <see cref="DungeonRunSetup.HarvestResult"/> puts them in <see cref="RunMatchResult.CounterValues"/>.
		/// Empty, the default, counts nothing and records nothing new.
		/// </summary>
		public IList<string> Counters { get; set; } = new List<string>();
		/// <summary>The run player's relay heroes (the Tombs finale), in the order they enter when the hero before dies.</summary>
		public IList<RunFightHero> PlayerRelay { get; set; } = new List<RunFightHero>();
		/// <summary>
		/// The retail Tombs finale (plan 2026-12-06 Task 4): a dead relay hero is held (Immune, at 1 Health) and replaced at the
		/// start of the run player's next turn by a choice: one of the remaining relay heroes (their hero cards), then one of that
		/// hero's powers among its <see cref="PlayerRelay"/> entries (reading R5). False, the default and the combined mode's,
		/// keeps the relay order of <see cref="PlayerRelay"/>.
		/// </summary>
		public bool RelayChoice { get; set; }
		/// <summary>The same choice (every relay hero, then its powers) before the run player's first mulligan; false by default.</summary>
		public bool RelayChooseFirst { get; set; }
		/// <summary>
		/// A relay hero's entry replaces only the deck and draws until the hand is full (W Tekahn: "the current deck is replaced
		/// ... then the player draws cards until their hand is full"); false, the default, sets the hand aside and draws
		/// <see cref="Actions.EncounterRules.RelayDraw"/>.
		/// </summary>
		public bool RelayDrawToFull { get; set; }
		/// <summary>
		/// Card ids (Tekahn's Soul Pyre, ULDA_BOSS_67p3) whose damage killing the run player's hero ends the fight as a loss even
		/// while relay heroes remain; empty by default.
		/// </summary>
		public IList<string> RelayLossSources { get; set; } = new List<string>();
		/// <summary>The boss is an imported encounter: its deck may hold 10 to 60 cards (NativeMatch's 30-card check is relaxed).</summary>
		public bool EncounterDeck { get; set; }
		/// <summary>The encounter's run id (DungeonRunBoss.Id), for logs and the harvest; null on a custom boss.</summary>
		public string EncounterId { get; set; }
		/// <summary>
		/// The boss is not dealt The Coin (a retail Dungeon Run, research section 6: the player always goes first and nobody gets
		/// the Coin); copied into <see cref="GameConfig.NoCoin"/>. False, as on every combined-mode run, deals it as always.
		/// </summary>
		public bool NoCoin { get; set; }
		/// <summary>
		/// How many Cannons Darius Crowley (GILA_600h) starts the game with (the retail Monster Hunt: 1, owner 2026-12-05 Q8
		/// revised), with no edge mark: the single one stands in the middle of the board (<see cref="Cannons.StartOfGame"/>).
		/// 0, the default and the combined mode's, keeps the hero's own start: two Cannons, one at each edge.
		/// </summary>
		public int PlayerStartCannons { get; set; }

		// ---- step 9: match ends (the defaults on every run before step 9, which then plays exactly as before; the run layer
		// sets them only on a schedule of stamp 4 and above)
		/// <summary>The turn at which the match ends as a turn limit (the match host and the harnesses read it); 100 by default.</summary>
		public int TurnCap { get; set; } = 100;
		/// <summary>
		/// The fight has no turn limit (the retail Plague Lords and Tekahn, W Plague_Lords); <see cref="TurnLimit"/> is then
		/// <see cref="int.MaxValue"/>. False, the default, keeps <see cref="TurnCap"/> and its positive-value check.
		/// </summary>
		public bool NoTurnLimit { get; set; }
		/// <summary>The turn limit the match host applies: <see cref="TurnCap"/>, or none with <see cref="NoTurnLimit"/>.</summary>
		public int TurnLimit => NoTurnLimit ? int.MaxValue : TurnCap;
		/// <summary>
		/// Entering a boss form that has a Health threshold and no Health of its own clamps the boss's maximum Health to the
		/// threshold (step 9 D11, Tekahn on acts-v4t). False keeps every form change as before.
		/// </summary>
		public bool FormRatchet { get; set; }
		/// <summary>
		/// ULDA_111 Hearthstone's cast escapes this fight (step 9 D14). False: the card stays playable as retail has it
		/// (HearthstoneJSON 36393 lists no play requirement), and its cast escapes nothing (the card is spent, the run deck keeps it).
		/// </summary>
		public bool EscapeAllowed { get; set; }
		/// <summary>
		/// The restart sources this fight may still use (step 9 D13: <see cref="RunMatchEnds.Rewind"/> while the run holds it,
		/// <see cref="RunMatchEnds.AlternateTimeline"/> in a boss deck that holds it), each at most once per floor; empty (no
		/// restart) on every run before step 9.
		/// </summary>
		public IList<string> Restarts { get; set; } = new List<string>();

		// ---- the retail Dalaran Heist (plan 2026-12-06 Tasks 6, 7 and 7b; null, empty, 0 or false on every other plan, which
		// then plays exactly as before)
		/// <summary>
		/// Bob's tavern: the match is a tavern visit (<see cref="RunTavern"/>), not a fight; null on every other plan. With it the
		/// plan's boss fields are not read (the host is <see cref="RunTavern.Host"/>).
		/// </summary>
		public RunTavern Tavern { get; set; }
		/// <summary>Commander Bolan's quests (DALA_BOSS_75p A Quest! gives one at his first turn); empty on every other plan.</summary>
		public IList<RunQuest> BossQuests { get; set; } = new List<RunQuest>();
		/// <summary>The boss's hero is Immune all game (Commander Bolan); false on every other plan.</summary>
		public bool BossImmune { get; set; }
		/// <summary>
		/// The run round this match is (1-based; DALA_740 Wondrous Wisdomball's chance is 2% per round, a SoloStone rule); 0,
		/// the default, reads as round 1.
		/// </summary>
		public int Round { get; set; }
	}

	/// <summary>
	/// Bob's tavern as a match (the retail Heist, plan Task 6): the run player's board holds <see cref="PlayerSlots"/>' run deck
	/// cards (with their slot mods), the host's board <see cref="HostMinions"/>, the run player's hand <see cref="Hand"/> (the
	/// tavern cards dealt), <see cref="Gold"/> Mana Crystals that never grow, no mulligan, no draws, no attacks; the run
	/// player's End Turn ends the visit as a game the run player wins (EncounterRules.EndTavernVisit).
	/// </summary>
	public sealed class RunTavern
	{
		/// <summary>The host's hero card (DALA_BOSS_99h Bartender Bob or DALA_BOSS_98h Bartendotron).</summary>
		public Card Host { get; set; }
		/// <summary>The minions on the host's board at the start, in order.</summary>
		public IList<Card> HostMinions { get; set; } = new List<Card>();
		/// <summary>The run deck slots (indices into <see cref="RunMatchPlan.PlayerDeck"/>) whose minions stand on the run player's board.</summary>
		public IList<int> PlayerSlots { get; set; } = new List<int>();
		/// <summary>The tavern cards in the run player's hand, in order.</summary>
		public IList<Card> Hand { get; set; } = new List<Card>();
		/// <summary>The run player's Mana Crystals ("Gold").</summary>
		public int Gold { get; set; } = 2;
		/// <summary>Card ids DALA_912 Brood refills the host's board from (<see cref="HostBoardSize"/> distinct).</summary>
		public IList<string> HostPool { get; set; } = new List<string>();
		/// <summary>Card ids DALA_907 Recruit a Veteran Discovers from (3 distinct offers).</summary>
		public IList<string> LegendaryPool { get; set; } = new List<string>();

		// ---- the retail Tombs of Terror (plan 2026-12-06-tombs-of-terror-retail Task 6). Each default keeps a Heist visit as it was.
		/// <summary>The most host minions placed at the start, and the minions Brood fills the host's board with (VIP Membership: 7).</summary>
		public int HostBoardSize { get; set; } = 4;
		/// <summary>The most run deck minions placed on the run player's board at the start (<see cref="PlayerSlots"/> in order; VIP: 7).</summary>
		public int PlayerBoardSize { get; set; } = 4;
		/// <summary>Silence each host minion as it lands (the combined mode: its Bob draws any minion, auras included); false: as retail.</summary>
		public bool QuietHost { get; set; }
		/// <summary>The run deck slots of the starter cards (ULDA_019 Pack Mule: "your 10 starter cards"); empty: none.</summary>
		public IList<int> StarterSlots { get; set; } = new List<int>();
		/// <summary>The hero powers ULDA_038 Explorer Retraining offers (reading R10: the explorer's unlocked powers but the current one).</summary>
		public IList<string> PowerOptions { get; set; } = new List<string>();
		/// <summary>Bob's Bombastic Decks (ULDA_607 House Special replaces the run deck with one of them).</summary>
		public IList<IList<Card>> BombasticDecks { get; set; } = new List<IList<Card>>();
		/// <summary>
		/// The index into <see cref="BombasticDecks"/> House Special gives; -1 (the default, while owner question Q8 is open) or an
		/// index past the list: House Special cannot be played.
		/// </summary>
		public int HouseSpecialDeck { get; set; } = -1;
		/// <summary>
		/// The Discover pools of the Tombs tavern cards, card ids by pool name: <see cref="PoolMinion"/> (ULDA_601 Hiring
		/// Replacements, ULDA_604 Party of Four's offer), <see cref="PoolSpell"/> (ULDA_602 Study Break), <see cref="PoolWeapon"/>
		/// (ULDA_603 Friendly Smith) and <see cref="PoolTypedMinion"/> (Party of Four's replacements; absent: <see cref="PoolMinion"/>).
		/// </summary>
		public IDictionary<string, IList<string>> DiscoverPools { get; set; } = new Dictionary<string, IList<string>>(StringComparer.Ordinal);
		/// <summary>The run deck slots House Special keeps (its text: "except Twist and Passive cards").</summary>
		public IList<int> KeepSlots { get; set; } = new List<int>();

		/// <summary>The <see cref="DiscoverPools"/> names (uld-v1.json "tavern.discoverPools"; reading R10).</summary>
		public const string PoolMinion = "minion", PoolSpell = "spell", PoolWeapon = "any-class-weapon", PoolTypedMinion = "minion-any";
	}

	/// <summary>One of Commander Bolan's quests (dal-v1.json "bolan.quests"; a SoloStone adaptation table, owner 2026-12-06).</summary>
	public sealed class RunQuest
	{
		/// <summary>The quest's enchantment on the run player (DALA_BOSS_75e1..e5).</summary>
		public string Enchantment { get; set; }
		/// <summary>The quest's kind (murloc, gnoll, bear, turtle, plants); informational.</summary>
		public string Kind { get; set; }
		/// <summary>What is summoned at the start of which of Bolan's turns, counted from the turn the quest was given (1).</summary>
		public IList<RunQuestStep> Schedule { get; set; } = new List<RunQuestStep>();
		/// <summary>The quest completes once each of these was summoned, the last step summoning one is past and none is alive.</summary>
		public IList<string> KillAll { get; set; } = new List<string>();
		/// <summary>The escort (Oasis Snapjaw): its death loses the game; alive at the start of the survival turn completes the quest.</summary>
		public string Escort { get; set; }
		/// <summary>
		/// The run player's turn at whose start a living escort completes the quest, counted as if it landed on Bolan's first
		/// turn (it lands later: the turn moves by as many turns, Open O6).
		/// </summary>
		public int SurviveUntilPlayerTurn { get; set; }
	}

	/// <summary>One summon of a <see cref="RunQuest"/>'s schedule.</summary>
	public sealed class RunQuestStep
	{
		/// <summary>The quest's turn (Bolan's turns since the quest was given, from 1).</summary>
		public int Turn { get; set; }
		/// <summary>The card summoned, or null with <see cref="Pool"/>.</summary>
		public string Card { get; set; }
		/// <summary>"random-murloc": a random collectible Murloc (the run's generation filter applies); null with <see cref="Card"/>.</summary>
		public string Pool { get; set; }
		public int Count { get; set; } = 1;
		/// <summary>The summon lands on the run player's side (the escort); otherwise on Bolan's.</summary>
		public bool PlayerSide { get; set; }
	}

	/// <summary>
	/// The retail Heist's match rules (<see cref="Config.GameConfig.Heist"/>): built once by <see cref="DungeonRunSetup.Configure"/>
	/// and never changed, so every clone shares it; null on every plan without a tavern, quests, an Immune boss or a round.
	/// Actions.EncounterRules (EncounterRules.Tavern.cs, EncounterRules.F18.cs, DungeonRunHeistPassives) reads it; its state is
	/// entity tags.
	/// </summary>
	public sealed class RunHeist
	{
		public RunTavern Tavern { get; }
		public IReadOnlyList<RunQuest> Quests { get; }
		public bool BossImmune { get; }
		/// <summary>The run round (1 or more).</summary>
		public int Round { get; }

		internal RunHeist(RunMatchPlan plan)
		{
			Tavern = plan.Tavern;
			Quests = (plan.BossQuests ?? new List<RunQuest>()).ToArray();
			BossImmune = plan.BossImmune;
			Round = Math.Max(1, plan.Round);
		}

		internal static bool Needed(RunMatchPlan plan) =>
			plan.Tavern != null || (plan.BossQuests?.Count ?? 0) > 0 || plan.BossImmune || plan.Round > 1;
	}

	/// <summary>
	/// Step 9 (lane X): what one run fight may end with besides a win or a loss, built once by
	/// <see cref="DungeonRunSetup.Configure"/> from the plan (<see cref="Config.GameConfig.MatchEnds"/>) and never changed, so
	/// every clone shares it; null on a plan with the step-9 defaults (every run before stamp 4). Actions.EncounterRules
	/// (EncounterRules.S9.cs) reads it: the escape (ULDA_111), the restarts (GILA_911, GILA_BOSS_48t) and the form ratchet.
	/// </summary>
	public sealed class RunMatchEnds
	{
		/// <summary>ULDA_111 Hearthstone: "Start of Game: Draw this. Escape to the Tavern and remove this from your Adventure deck."</summary>
		public const string Hearthstone = "ULDA_111";
		/// <summary>GILA_911 Rewind: "Passive. When your hero dies, restart the game and remove this from your Dungeon Deck."</summary>
		public const string Rewind = "GILA_911";
		/// <summary>GILA_BOSS_48t Alternate Timeline (Infinite Toki): "Start a new game, but your opponent's Health stays the same."</summary>
		public const string AlternateTimeline = "GILA_BOSS_48t";

		/// <summary>ULDA_111 Hearthstone's cast escapes the fight (<see cref="RunMatchPlan.EscapeAllowed"/>); the card is playable either way.</summary>
		public bool EscapeAllowed { get; }
		/// <summary>A boss form with a Health threshold and no Health of its own clamps the boss's maximum Health (<see cref="RunMatchPlan.FormRatchet"/>).</summary>
		public bool FormRatchet { get; }
		/// <summary>The restart sources the fight may use (<see cref="RunMatchPlan.Restarts"/>).</summary>
		public IReadOnlyList<string> Restarts { get; }

		internal RunMatchEnds(RunMatchPlan plan)
		{
			EscapeAllowed = plan.EscapeAllowed;
			FormRatchet = plan.FormRatchet;
			Restarts = (plan.Restarts ?? new List<string>()).Where(r => r != null).Distinct().ToArray();
		}

		/// <summary>The fight may use the restart <paramref name="source"/>.</summary>
		public bool Allows(string source) => source != null && Restarts.Contains(source);

		/// <summary>The plan asks for any of it (false on every plan before step 9: the config field stays null).</summary>
		internal static bool Needed(RunMatchPlan plan) => plan.EscapeAllowed || plan.FormRatchet || (plan.Restarts?.Count ?? 0) > 0;
	}

	/// <summary>One boss form (encounters-v1.json "forms"): who the boss becomes, when, and what changes with it.</summary>
	public sealed class RunForm
	{
		/// <summary>The form's hero card; null keeps the hero entity (a power-only form).</summary>
		public Card Hero { get; set; }
		/// <summary>The form's hero power; null keeps the current power.</summary>
		public Card Power { get; set; }
		/// <summary>The form's maximum Health; 0 keeps the hero's.</summary>
		public int Health { get; set; }
		/// <summary>Enter when the living boss's Health is at or below this (0: not a Health form).</summary>
		public int HealthAtMost { get; set; }
		/// <summary>Enter when the boss dies (instead of losing).</summary>
		public bool OnDeath { get; set; }
		/// <summary>A Health form keeps the Health left (the Plague Lords); otherwise the form starts at full Health.</summary>
		public bool KeepExcess { get; set; }
		/// <summary>The form's deck (the old deck is set aside), or null to keep the deck.</summary>
		public IReadOnlyList<Card> Deck { get; set; }
		/// <summary>Cards drawn after the deck replacement.</summary>
		public int Draw { get; set; }
		/// <summary>
		/// The phase's extras (the retail Plague Lords, W Plague_Lords: Vesh 5, the others 3): put on top of the new deck and drawn
		/// after the swap, only when the form is entered by its Health threshold (never when a fight starts in the form). Empty by
		/// default.
		/// </summary>
		public IReadOnlyList<Card> DrawFirst { get; set; } = new Card[0];
		/// <summary>After the swap the boss draws until its hand holds this many (Tekahn: 9); 0, the default, draws nothing more.</summary>
		public int DrawTo { get; set; }
		/// <summary>
		/// The retail Plague Lord phase rules (W Plague_Lords), false by default: a Health "set" (no damage event, Flex-plosion)
		/// never enters the form, which is checked again at the boss's next damage; entering it keeps the old deck's Surprise!
		/// Murlocs! (ULDA_801t) in the new deck and puts the Corrupted Blood (TRL_541t) copies the boss's draws made this turn into
		/// the new deck after the draws.
		/// </summary>
		public bool HoldOnSet { get; set; }
		/// <summary>The form's hero power cost, set on the new power's entity when the form is entered (Heroic Tekahn, Q15); null keeps the card's.</summary>
		public int? PowerCost { get; set; }
	}

	/// <summary>An encounter's start block (encounters-v1.json "start"); it lands after both mulligans (EncounterRules.ResolveStart).</summary>
	public sealed class RunStart
	{
		private static readonly IReadOnlyList<Card> None = new Card[0];
		public static readonly RunStart Empty = new RunStart();
		public IReadOnlyList<Card> BossBoard { get; set; } = None;
		public IReadOnlyList<Card> PlayerBoard { get; set; } = None;
		public IReadOnlyList<Card> BossDeckAdd { get; set; } = None;
		public IReadOnlyList<Card> PlayerDeckAdd { get; set; } = None;
		public IReadOnlyList<Card> BossHandAdd { get; set; } = None;
		public IReadOnlyList<Card> PlayerHandAdd { get; set; } = None;
		public Card BossWeapon { get; set; }
		public int BossArmor { get; set; }
		public bool IsEmpty => BossBoard.Count + PlayerBoard.Count + BossDeckAdd.Count + PlayerDeckAdd.Count + BossHandAdd.Count
			+ PlayerHandAdd.Count == 0 && BossWeapon == null && BossArmor == 0;
	}

	/// <summary>A hero the run player may become for one fight (a relay hero): portrait, power, Health and its own deck.</summary>
	public sealed class RunFightHero
	{
		public Card Hero { get; set; }
		public Card Power { get; set; }
		public int Health { get; set; }
		public IReadOnlyList<Card> Deck { get; set; } = new Card[0];
		/// <summary>A hero card's passive treasure offer (DungeonRunContent passive treasure keys); empty for a relay hero.</summary>
		public IReadOnlyList<string> Passives { get; set; } = new string[0];
		/// <summary>
		/// Cannons (GILA_601) a hero card summons when played, after its damage (the retail Monster Hunt's Final Challenge: Darius's
		/// card GILA_600h2 summons 1, owner 2026-12-05 O5); 0, the default and the combined mode's, summons none.
		/// </summary>
		public int Cannons { get; set; }
	}

	/// <summary>
	/// The encounter rules of one match (<see cref="GameConfig.Encounter"/>): built once by <see cref="DungeonRunSetup.Configure"/>
	/// from the plan and never changed, so every clone shares it. Actions.EncounterRules reads it; its state is entity tags.
	/// </summary>
	public sealed class RunEncounter
	{
		public string Id { get; }
		public IReadOnlyList<RunForm> BossForms { get; }
		public RunStart Start { get; }
		/// <summary>The hero cards the run player is given after the mulligan, and their options (deck, passives).</summary>
		public IReadOnlyList<Card> PlayerHeroCards { get; }
		public IReadOnlyList<RunFightHero> HeroCardOptions { get; }
		public IReadOnlyList<RunFightHero> PlayerRelay { get; }
		/// <summary>The passives the run player picks one of at its first turn's start (<see cref="RunMatchPlan.PlayerOpeningPassives"/>).</summary>
		public IReadOnlyList<string> PlayerOpeningPassives { get; }
		public IReadOnlyList<string> GlobalRules { get; }
		/// <summary>The retail Tombs relay rules (<see cref="RunMatchPlan.RelayChoice"/> and the three after it).</summary>
		public bool RelayChoice { get; }
		public bool RelayChooseFirst { get; }
		public bool RelayDrawToFull { get; }
		public IReadOnlyList<string> RelayLossSources { get; }
		/// <summary>A boss form keeps the retail Plague Lord phase rules (<see cref="RunForm.HoldOnSet"/>).</summary>
		public bool HoldsOnSet { get; }
		/// <summary>The start block or the hero cards hold something to place after the mulligan.</summary>
		public bool HasStart => (Start != null && !Start.IsEmpty) || PlayerHeroCards.Count > 0 || GlobalRules.Any(DungeonRunGlobalRules.HasStart);

		internal RunEncounter(RunMatchPlan plan)
		{
			Id = plan.EncounterId;
			BossForms = (plan.BossForms ?? new List<RunForm>()).ToArray();
			Start = plan.Start;
			HeroCardOptions = (plan.PlayerHeroCards ?? new List<RunFightHero>()).ToArray();
			PlayerHeroCards = HeroCardOptions.Select(o => o.Hero).ToArray();
			PlayerRelay = (plan.PlayerRelay ?? new List<RunFightHero>()).ToArray();
			PlayerOpeningPassives = (plan.PlayerOpeningPassives ?? new List<string>()).ToArray();
			GlobalRules = (plan.GlobalRules ?? new List<string>()).ToArray();
			RelayChoice = plan.RelayChoice;
			RelayChooseFirst = plan.RelayChooseFirst;
			RelayDrawToFull = plan.RelayDrawToFull;
			RelayLossSources = (plan.RelayLossSources ?? new List<string>()).Where(id => id != null).Distinct().ToArray();
			HoldsOnSet = BossForms.Any(f => f != null && f.HoldOnSet);
		}

		/// <summary>The plan needs encounter rules at all (false on every run before phase 8: the config field stays null).</summary>
		internal static bool Needed(RunMatchPlan plan) =>
			(plan.BossForms?.Count ?? 0) > 1 || plan.Start != null && !plan.Start.IsEmpty || (plan.PlayerHeroCards?.Count ?? 0) > 0
			|| (plan.PlayerRelay?.Count ?? 0) > 0 || (plan.GlobalRules?.Count ?? 0) > 0 || (plan.PlayerOpeningPassives?.Count ?? 0) > 0;
	}

	/// <summary>What a fight leaves for the run layer (Actions.EncounterRules.Harvest; DungeonRun.RecordOutcome's "end").</summary>
	public sealed class RunMatchEnd
	{
		/// <summary>The boss hero's Health at the end (0 when it died): a phased boss's forms share one falling Health total.</summary>
		public int BossRemainingHealth { get; }
		/// <summary>The boss's form index at the end, and how many form changes it made.</summary>
		public int BossForm { get; }
		public int BossFormChanges { get; }
		/// <summary>The run player's current hero's damage at the end.</summary>
		public int PlayerHeroDamage { get; }
		/// <summary>Every hero card the run player's hero was this fight, in order (one entry when the hero never changed).</summary>
		public IReadOnlyList<string> HeroesUsed { get; }
		/// <summary>A script ended the fight with no loss for the run player.</summary>
		public bool NoLoss { get; }
		/// <summary>
		/// Family 24: the damage the fight's ULDA_115 "Gnomebliterator" casts banked for the run's next Plague Lord (10 plus the
		/// cast's Spell Damage each; a cast by either player counts, as a copied or stolen one does in the original).
		/// </summary>
		public int GnomebliteratorDamage { get; }
		/// <summary>Step 9: the run player escaped the fight (ULDA_111 Hearthstone); reported as a win with this mark.</summary>
		public bool Escaped { get; }
		/// <summary>Step 9: the fight asked to be restarted (GILA_911 Rewind, GILA_BOSS_48t); reported as a fault with this mark.</summary>
		public bool Restarted { get; }
		/// <summary>
		/// Step 9: the card that restarted the fight (<see cref="RunMatchEnds.Rewind"/> or <see cref="RunMatchEnds.AlternateTimeline"/>);
		/// null when <see cref="Restarted"/> is false. A restart reported with no source counts as Rewind's.
		/// </summary>
		public string RestartSource { get; }
		/// <summary>Step 9: the game turns the fight took (Game.Turn at its end: both players' turns count), for the restart turn budget; 0 when unknown.</summary>
		public int Turns { get; }
		public RunMatchEnd(int bossRemainingHealth, int bossForm, int bossFormChanges, int playerHeroDamage, IEnumerable<string> heroesUsed, bool noLoss,
			int gnomebliteratorDamage = 0, bool escaped = false, bool restarted = false, string restartSource = null, int turns = 0)
		{
			BossRemainingHealth = bossRemainingHealth; BossForm = bossForm; BossFormChanges = bossFormChanges; PlayerHeroDamage = playerHeroDamage;
			HeroesUsed = (heroesUsed ?? new string[0]).ToArray(); NoLoss = noLoss; GnomebliteratorDamage = gnomebliteratorDamage;
			Escaped = escaped; Restarted = restarted || restartSource != null; RestartSource = Restarted ? restartSource : null;
			Turns = Math.Max(0, turns);
		}
	}

	/// <summary>What an own-deck fact says (Actions.EncounterRules.DeckReplaced, DeckRewritten, DeckTopKnown).</summary>
	public enum RunDeckFactKind { Replaced, Rewritten, TopKnown }

	/// <summary>
	/// One own-deck fact: at history sequence <see cref="HistorySequence"/> the deck of player <see cref="PlayerId"/> became
	/// (Replaced, Rewritten) or is topped by (TopKnown) <see cref="Definitions"/>. Its owner's knowledge only.
	/// </summary>
	public sealed class RunDeckFact
	{
		public int PlayerId { get; }
		public int ControllerId { get; }
		public RunDeckFactKind Kind { get; }
		public long HistorySequence { get; }
		public IReadOnlyList<string> Definitions { get; }
		internal RunDeckFact(int playerId, int controllerId, RunDeckFactKind kind, long sequence, IEnumerable<string> definitions)
		{
			PlayerId = playerId; ControllerId = controllerId; Kind = kind; HistorySequence = sequence;
			Definitions = Array.AsReadOnly((definitions ?? new string[0]).ToArray());
		}
	}

	/// <summary>One run deck card's persistent state (an act run's DungeonRunCard), aligned with <see cref="RunMatchPlan.PlayerDeck"/>.</summary>
	public sealed class RunDeckSlot
	{
		/// <summary>Client enchantment card ids attached to the card's entity at match start, in order (tavern buffs, discounts).</summary>
		public string[] Mods { get; set; } = new string[0];
		/// <summary>The card always starts in the opening hand (<see cref="GameConfig.Player1OpeningSlots"/>).</summary>
		public bool Opening { get; set; }
		/// <summary>Where the card came from (starter, draft, treasure, tavern, copy); informational.</summary>
		public string Origin { get; set; }
	}

	/// <summary>Builds and applies a <see cref="RunMatchPlan"/>.</summary>
	public static class DungeonRunSetup
	{
		/// <summary>Hero power card id for a content key, or the id unchanged when it is already a card id.</summary>
		public static string PowerCardId(string keyOrCardId) =>
			keyOrCardId == null ? null : DungeonRunContent.TryGet(keyOrCardId, out var c) ? c.ShellId : keyOrCardId;

		/// <summary>
		/// The hero power a run plays this fight: <paramref name="power"/> (a content key or card id), or its upgraded form
		/// (<see cref="DungeonRunContent.HeroPowerUpgrades"/>) when one of <paramref name="treasures"/> upgrades the hero power
		/// (LOOTA_802 Justicar's Ring) and the table has an entry for it. A power with no entry is played unchanged.
		/// </summary>
		public static string PlanPower(string power, IEnumerable<string> treasures)
		{
			if (power == null || treasures == null) return power;
			bool upgrades = treasures.Any(key => DungeonRunContent.TryGet(key, out var t) && t.UpgradesHeroPower);
			return upgrades && DungeonRunContent.HeroPowerUpgrades.TryGetValue(power, out string upgraded) ? upgraded : power;
		}

		/// <summary>
		/// The two option card ids a Choose One card offers (the engine's own resolution), or an empty list for a card that is
		/// not Choose One or whose options do not resolve. The run validator checks a Choose One hero power's options with it.
		/// </summary>
		public static IReadOnlyList<string> ChooseOneOptionIds(Card card)
		{
			if (card == null || !card.ChooseOne) return Array.Empty<string>();
			try
			{
				Card[] options = Loader.ChooseOneOptions.Resolve(card);
				return options == null || options.Any(o => o == null) ? Array.Empty<string>() : options.Select(o => o.Id).ToArray();
			}
			catch (Exception) { return Array.Empty<string>(); }
		}

		/// <summary>Fills the run fields of <paramref name="config"/>. Call before constructing the Game.</summary>
		public static void Configure(GameConfig config, RunMatchPlan plan)
		{
			if (plan.PlayerHero == null || (plan.Tavern?.Host ?? plan.BossHero) == null) throw new ArgumentException("Run plan needs both heroes.");
			var treasures = plan.PlayerTreasures.Select(DungeonRunContent.Get).ToList();
			if (treasures.Any(t => t.Kind != RunContentKind.PassiveTreasure))
				throw new ArgumentException("Run plan treasure list holds a non-passive entry.");

			config.StartPlayer = 1; // the run player always goes first (design R9)
			if (plan.NoCoin) config.NoCoin = true;
			// A legacy run keeps generated Secrets off for both sides: its boss's closed Secret prior lists only the run
			// pool's Secrets. A catalog run lets the run player generate Secrets; its boss's prior adds every Secret that
			// generation can yield (DungeonRunAdmission.CatalogSecretPrior). The boss side keeps generated Secrets off (the
			// boss-side lift belongs to the boss and finale encounters; DungeonRunAdmission.BossGeneratedSecretsLift).
			config.Player1ExcludeGeneratedSecrets = !plan.PlayerGeneratedSecrets;
			// Phase 8: an encounter row with "bossGeneratedSecrets" (the validator checks its closed, scripted yield pool) turns
			// the boss side on; every other boss keeps it off.
			config.Player2ExcludeGeneratedSecrets = !plan.BossGeneratedSecrets;
			config.ExcludedGeneratedIds = plan.ExcludedGenerated;
			config.Player2ExcludedGeneratedIds = plan.ExcludedGeneratedBoss;
			// Owner decision "a" (upstream 0.4.0 integration): run generation keeps the frozen Wild legacy lists it was built and
			// tested on (Cards.AllWild and friends, LegacyGenerationV1; run matches are FT_WILD), not upstream's match random
			// pool. Every pool-policy site reads it through Game.LegacyRandomPools or MatchRandomPool.Legacy: the generic random
			// tasks, Discover (Choice included), DeckZone.Fill, GIL_694, Glimmerroot, Madame Lazul, Arcane Keysmith,
			// CastRandomSecret, Renounce Darkness and Build-A-Beast; the client-set recipes that pick a manifest scope by policy
			// (BuildABeast.BeginStorm, TimeTravelPastPools.EternalHoldOffers) read the FormatType again, as before. The offline
			// manifest stays available (OfflineCardPools, PastConflux and the other client recipes draw from it as before the
			// merge). Upstream's card identity rule (#225: a reprint is the same card) still applies to run games where upstream
			// does not gate it on the pool policy, as a rules fix: DeckZone.Fill's and RandomMinionTask's copies-in-deck count
			// (IsSameCardAs), the resurrect pick (Distinct by identity), Glimmerroot's actual cards and decoys, Madame Lazul's
			// deck-card set, Arcane Keysmith's and CastRandomSecret's "not already in play" test (SecretZone.HasSameCard) and
			// Arcane Keysmith's three different Secrets, Secret uniqueness on play, the offline pools' source exclusion and
			// 3-of draw (OfflineCardPools.IsSource, SampleDistinct) and Dark Gift offers. The identity rules upstream gates on the
			// match pool (Discover's dedup and choices, EffectContext.SampleDistinct, the Build-A-Beast part lists,
			// MatchRandomPool.WithoutSource) do not apply here.
			// A Wild-ruleset run (plan.CombinedPools, combined Wild run design D7) instead draws from the Combined match pool, so a
			// Discover can find a card of any era; the run's generation filter applies on top as in a legacy run.
			config.RunPoolsLegacy = !plan.CombinedPools;
			if (plan.CombinedPools) config.PoolFormat = GenerationFormat.Combined;
			// Death Knight decks gain and spend Corpses; the live match already enables them (NativeMatch), and every run
			// match, headless ones included, plays by the same rule.
			config.EnableCorpses = true;
			config.Player1HeroCard = plan.PlayerHero;
			config.Player1HeroClass = plan.PlayerHero.Class;
			config.Player1Deck = plan.PlayerDeck;
			config.Player1HeroPower = PowerCard(plan.PlayerHeroPowerId);
			if (plan.PlayerHeroHealth is int own && own < 1) throw new ArgumentException("Run plan hero Health must be positive.");
			// A named hero's row Health replaces the portrait's; with no bonus and no row Health the hero keeps its own (null).
			int baseHealth = plan.PlayerHeroHealth ?? plan.PlayerHero.Health;
			// LOOTA_800 Potion of Vitality doubles the starting Health: its bonus is the base Health (phase 6 F1, a plan modifier).
			int health = treasures.Sum(t => t.HeroHealthBonus) + plan.PlayerHealthBonus + (treasures.Any(t => t.DoublesHeroHealth) ? baseHealth : 0);
			config.Player1HeroHealth = health > 0 || plan.PlayerHeroHealth != null ? baseHealth + health : (int?)null;
			config.Player1OpeningHandBonus = Math.Min(GameConfig.MaxOpeningHandBonus,
				treasures.Sum(t => t.OpeningHandBonus) + Math.Max(0, plan.PlayerOpeningHandBonus) + (plan.NextFight?.Draws ?? 0));
			config.RunContext = plan.RunContext;
			config.Player1OpeningSlots = OpeningSlots(plan);

			if (plan.PlayerShrine != null && !ShrineRules.IsScripted(plan.PlayerShrine))
				throw new ArgumentException("Run plan shrine " + plan.PlayerShrine + " is not a scripted board shrine.");
			if ((plan.PlayerShrineUpgrades?.Count ?? 0) > 0 && plan.PlayerShrine == null)
				throw new ArgumentException("Run plan shrine upgrades need a shrine.");
			if (plan.PlayerShrineCopies < 1 || plan.PlayerShrineCopies > 2) throw new ArgumentException("Run plan shrine copies must be 1 or 2.");

			config.Player2HeroCard = plan.Tavern?.Host ?? plan.BossHero;
			// The boss is player 2: its AI reads the encounter powers' policies (DungeonRunEncounters.BossWouldUse), the run
			// player's never does.
			config.RunBossPlayerId = 2;
			config.Player2HeroClass = config.Player2HeroCard.Class;
			config.Player2Deck = plan.BossDeck;
			config.Player2HeroPower = PowerCard(plan.BossHeroPowerId);
			config.Player2HeroHealth = plan.BossHealth;
			config.Player2Sideboards = plan.BossSideboards;

			// Phase 8: the encounter rules. Nothing is set for a plan that needs none, so every earlier run's config is unchanged.
			if (plan.BossShrine != null && !ShrineRules.IsScripted(plan.BossShrine))
				throw new ArgumentException("Run plan boss shrine " + plan.BossShrine + " is not a scripted board shrine.");
			if (plan.BossOpeningHandBonus < 0 || plan.BossOpeningHandBonus > GameConfig.MaxOpeningHandBonus)
				throw new ArgumentException("Run plan boss opening-hand bonus must be 0 to " + GameConfig.MaxOpeningHandBonus + ".");
			if (plan.BossOpeningHandBonus > 0) config.Player2OpeningHandBonus = plan.BossOpeningHandBonus;
			var bossTreasures = (plan.BossTreasures ?? new List<string>()).Select(DungeonRunContent.Get).ToList();
			if (bossTreasures.Any(t => t.Kind != RunContentKind.PassiveTreasure))
				throw new ArgumentException("Run plan boss treasure list holds a non-passive entry.");
			int bossOpening = bossTreasures.Sum(t => t.OpeningHandBonus);
			if (bossOpening > 0) config.Player2OpeningHandBonus = Math.Min(GameConfig.MaxOpeningHandBonus, config.Player2OpeningHandBonus + bossOpening);
			int forms = plan.BossForms?.Count ?? 0;
			if (plan.BossFormStart < 0 || plan.BossFormStart > 0 && plan.BossFormStart >= forms)
				throw new ArgumentException("Run plan boss start form " + plan.BossFormStart + " is outside its " + forms + " forms.");
			if (plan.BossCarriedDamage < 0 || plan.PlayerCarriedDamage < 0) throw new ArgumentException("Run plan carried damage must not be negative.");
			foreach (string rule in plan.GlobalRules ?? new List<string>())
				if (!DungeonRunGlobalRules.IsScripted(rule)) throw new ArgumentException("Run plan global rule " + rule + " is not a scripted rule.");
			// Family 05: a rule's extra opening cards go to both players (DALA_859 Gorged), within the engine's cap.
			int ruleCards = DungeonRunGlobalRules.OpeningCards(plan.GlobalRules);
			if (ruleCards > 0)
			{
				config.Player1OpeningHandBonus = Math.Min(GameConfig.MaxOpeningHandBonus, config.Player1OpeningHandBonus + ruleCards);
				config.Player2OpeningHandBonus = Math.Min(GameConfig.MaxOpeningHandBonus, config.Player2OpeningHandBonus + ruleCards);
			}
			// Family 06: a rule that states the opening hand's size (ULDA_715 Bountiful: 9 cards each). The run player goes first
			// (3 cards before the bonus). The boss goes second (4 cards and The Coin): The Coin, which the engine deals before the
			// mulligan, is one of its nine, because a full hand cannot take a mulligan's replacement card. A larger bonus stays.
			// With NoCoin the boss's four cards are all of its base hand.
			int ruleHand = DungeonRunGlobalRules.OpeningHand(plan.GlobalRules);
			if (ruleHand > 0)
			{
				config.Player1OpeningHandBonus = Math.Max(config.Player1OpeningHandBonus, Math.Min(GameConfig.MaxFirstOpeningHandBonus, ruleHand - 3));
				config.Player2OpeningHandBonus = Math.Max(config.Player2OpeningHandBonus, Math.Max(0, Math.Min(GameConfig.MaxOpeningHandBonus, ruleHand - (plan.NoCoin ? 4 : 5))));
			}
			if (RunEncounter.Needed(plan)) config.Encounter = new RunEncounter(plan);
			// Step 9: the escape, the restarts and the form ratchet. Nothing is set for a plan with the defaults (every run before
			// stamp 4), so every earlier run's config is unchanged.
			if (!plan.NoTurnLimit && plan.TurnCap < 1) throw new ArgumentException("Run plan turn cap must be positive.");
			if ((plan.RelayChoice || plan.RelayChooseFirst || plan.RelayDrawToFull || (plan.RelayLossSources?.Count ?? 0) > 0) && (plan.PlayerRelay?.Count ?? 0) == 0)
				throw new ArgumentException("Run plan relay rules need relay heroes.");
			if (RunMatchEnds.Needed(plan)) config.MatchEnds = new RunMatchEnds(plan);
			// The retail Heist: Bob's tavern, Bolan's quests, the run round. Nothing is set for a plan without them.
			if (plan.Tavern != null) ConfigureTavern(config, plan);
			foreach (RunQuest quest in plan.BossQuests ?? new List<RunQuest>())
				if (quest?.Enchantment == null || Cards.FromId(quest.Enchantment) == null || quest.Schedule == null || quest.Schedule.Count == 0)
					throw new ArgumentException("Run plan quest " + quest?.Enchantment + " needs an enchantment and a schedule.");
			if (RunHeist.Needed(plan)) config.Heist = new RunHeist(plan);
		}

		/// <summary>The hero power the tavern host holds when the plan names none: the host never takes a turn and plays nothing.</summary>
		public const string TavernHostPower = "CS2_101";

		// Bob's tavern (plan Task 6): the host is player 2 with no deck and no Coin; neither side takes a mulligan or draws
		// (EncounterRules.BeforeOpeningDeal); the run player's deck zone holds the run deck for Kindle, The Upper Hand and Take
		// a Chance. The run player's opening flags and bonuses are not dealt (no card is drawn).
		private static void ConfigureTavern(GameConfig config, RunMatchPlan plan)
		{
			RunTavern tavern = plan.Tavern;
			if (tavern.Host == null) throw new ArgumentException("Run plan tavern needs a host.");
			if (tavern.Gold < 0 || tavern.Gold > Controller.MaxResources) throw new ArgumentException("Run plan tavern Gold must be 0 to 10.");
			int deck = plan.PlayerDeck?.Count ?? 0;
			if ((tavern.PlayerSlots ?? new List<int>()).Any(s => s < 0 || s >= deck) || tavern.PlayerSlots.Distinct().Count() != tavern.PlayerSlots.Count)
				throw new ArgumentException("Run plan tavern slots must be distinct run deck slots.");
			if ((tavern.PlayerSlots?.Count ?? 0) > 7 || (tavern.HostMinions?.Count ?? 0) > 7 || (tavern.Hand?.Count ?? 0) > 10)
				throw new ArgumentException("Run plan tavern boards hold at most 7 minions and the hand 10 cards.");
			config.SkipMulligan = true;
			config.NoCoin = true;
			config.Player1OpeningSlots = null;
			config.Player1OpeningHandBonus = 0;
			config.Player2OpeningHandBonus = 0;
			config.Player2HeroCard = tavern.Host;
			config.Player2HeroClass = tavern.Host.Class;
			config.Player2Deck = new List<Card>();
			config.Player2HeroPower = PowerCard(plan.BossHeroPowerId ?? TavernHostPower);
			config.Player2HeroHealth = tavern.Host.Health > 0 ? tavern.Host.Health : 30;
			config.Player2Sideboards = null;
		}

		/// <summary>
		/// Applies the player's passive treasures, in pick order. Call after <see cref="Game.StartGame"/> and
		/// before the mulligan completes, so every trigger is live from turn 1.
		/// </summary>
		public static void ApplyAfterStart(Game game, RunMatchPlan plan)
		{
			Controller player = game.Player1;
			if (plan.Tavern != null)
			{
				// Bob's tavern: the deck's slot mods, then the boards and the hand; no treasure, counter, rule or power of a fight.
				ApplyDeckMods(game, plan);
				EncounterRules.SetUpTavern(game, plan);
				return;
			}
			if (plan.Counters != null && plan.Counters.Count > 0) game.SetRunCounters(plan.Counters);
			ApplyDeckMods(game, plan);
			// Commander Bolan is Immune all game (owner 2026-12-06, a SoloStone reading of the working June-2019 design).
			if (plan.BossImmune) game.Player2.Hero[Enums.GameTag.IMMUNE] = 1;
			if (plan.PlayerStartCannons > 0) player[Cannons.StartCountTag] = plan.PlayerStartCannons;
			if (plan.NextFight != null && plan.NextFight.Mana > 0)
				player.BaseMana = Math.Min(player.BaseMana + plan.NextFight.Mana, Controller.MaxResources);
			if (plan.BossStartManaBonus > 0)
			{
				Controller boss = game.Player2;
				boss.BaseMana = Math.Min(boss.BaseMana + plan.BossStartManaBonus, Controller.MaxResources);
			}
			foreach (RunContent treasure in plan.PlayerTreasures.Select(DungeonRunContent.Get))
			{
				treasure.OnMatchStart?.Invoke(player);
				if (treasure.EffectKey == null) continue;
				AttachEffect(player, player.Hero, treasure.EffectKey);
				// A Start of Game treasure (phase 6 F8: DALA_737, 739, 743, 745): its attached player enchantment is a pending Start
				// of Game source, which StartOfGameRules.Resolve runs after both mulligans, as retail does.
				Card shell = Cards.FromId(DungeonRunContent.Get(treasure.EffectKey).ShellId);
				if (StartOfGameRules.HasEffect(shell))
				{
					Enchantment source = player.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == shell.Id);
					if (source != null && source[StartOfGameRules.Pending] == 0) source[StartOfGameRules.Pending] = 1;
				}
			}
			// Phase 7: the shrine upgrades' player enchantments (TRLA_805e), then the board shrine, armed in the set-aside zone as a
			// pending Start of Game source that lands first, after both mulligans (ShrineRules.Arm, ShrineRules.SetupPriority).
			if (plan.PlayerShrine != null)
			{
				DungeonRunShrines.ApplyUpgrades(player, plan.PlayerShrineUpgrades);
				ShrineRules.Arm(player, plan.PlayerShrine, plan.PlayerShrineCopies);
			}
			// Phase 8, in this order: the boss's board shrine (armed like the player's: a pending Start of Game source that lands
			// after both mulligans), the starting powers that need their trigger or aura started, the global rules on both players,
			// then the carried damage and the boss's start form. Nothing here runs on a plan without encounter fields.
			if (plan.BossShrine != null) ShrineRules.Arm(game.Player2, plan.BossShrine, 1);
			EncounterRules.ActivateStartingPowers(game);
			foreach (string rule in plan.GlobalRules ?? new List<string>()) DungeonRunGlobalRules.Apply(game, rule);
			if (plan.BossFormStart > 0 || plan.BossCarriedDamage > 0 || plan.PlayerCarriedDamage > 0)
				EncounterRules.ApplyCarried(game, plan.BossFormStart, plan.BossCarriedDamage, plan.PlayerCarriedDamage);
			if (plan.BossHeroPowerCost.HasValue) game.Player2.Hero.HeroPower.Cost = plan.BossHeroPowerCost.Value;
			// A named run hero with a Start of Game effect (phase 6 F3: Darius Crowley's Cannons, GILA_600h): the hero is marked
			// as a pending Start of Game source, which StartOfGameRules.Resolve runs after both mulligans, as retail does.
			if (DungeonRunContent.TryGet(player.Hero.Card.Id, out RunContent hero) && hero.Kind == RunContentKind.Hero
				&& StartOfGameRules.HasEffect(player.Hero.Card))
				player.Hero[StartOfGameRules.Pending] = 1;
			// Duels: the opponent is a run hero too (its Darius has his Cannons) and has passive treasures of its own.
			if ((plan.BossTreasures?.Count ?? 0) > 0 || DungeonRunContent.DuelsHeroIds.Contains(game.Player2.Hero.Card.Id))
				ApplyBossTreasures(game, plan);
			// The retail Tombs finale: the relay choice before the first mulligan (the opening hand is dealt again from the pick's deck).
			if (plan.RelayChooseFirst) EncounterRules.OfferRelayFirst(game);
		}

		/// <summary>The opponent's passive treasures and named-hero Start of Game (Duels, <see cref="RunMatchPlan.BossTreasures"/>).</summary>
		private static void ApplyBossTreasures(Game game, RunMatchPlan plan)
		{
			Controller boss = game.Player2;
			foreach (RunContent treasure in (plan.BossTreasures ?? new List<string>()).Select(DungeonRunContent.Get))
			{
				treasure.OnMatchStart?.Invoke(boss);
				if (treasure.EffectKey == null) continue;
				AttachEffect(boss, boss.Hero, treasure.EffectKey);
				Card shell = Cards.FromId(DungeonRunContent.Get(treasure.EffectKey).ShellId);
				if (StartOfGameRules.HasEffect(shell))
				{
					Enchantment source = boss.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == shell.Id);
					if (source != null && source[StartOfGameRules.Pending] == 0) source[StartOfGameRules.Pending] = 1;
				}
			}
			if (DungeonRunContent.TryGet(boss.Hero.Card.Id, out RunContent hero) && hero.Kind == RunContentKind.Hero
				&& StartOfGameRules.HasEffect(boss.Hero.Card))
				boss.Hero[StartOfGameRules.Pending] = 1;
		}

		/// <summary>
		/// The plan's opening-flag slot indices (<see cref="RunDeckSlot.Opening"/>), in slot order; null when none is flagged.
		/// </summary>
		public static int[] OpeningSlots(RunMatchPlan plan)
		{
			if (plan.PlayerDeckSlots == null || plan.PlayerDeckSlots.Count == 0) return null;
			if (plan.PlayerDeck == null || plan.PlayerDeckSlots.Count != plan.PlayerDeck.Count)
				throw new ArgumentException("Run plan deck slots must align with the deck.");
			var slots = Enumerable.Range(0, plan.PlayerDeckSlots.Count).Where(i => plan.PlayerDeckSlots[i]?.Opening == true).ToArray();
			return slots.Length == 0 ? null : slots;
		}

		/// <summary>
		/// Attaches each run card's persistent enchantments (<see cref="RunDeckSlot.Mods"/>, in order) to its entity, in
		/// whatever zone it is now (deck or opening hand), found through <see cref="Game.Player1DeckSlotIds"/>. Runs before the
		/// treasures and before the first history send, so the client gets the buffs in the opening batch; a deck card shows
		/// its enchantment when drawn. No slots (a legacy run) changes nothing.
		/// </summary>
		private static void ApplyDeckMods(Game game, RunMatchPlan plan)
		{
			if (plan.PlayerDeckSlots == null || plan.PlayerDeckSlots.Count == 0) return;
			IReadOnlyList<int> ids = game.Player1DeckSlotIds;
			if (ids.Count != plan.PlayerDeckSlots.Count) throw new InvalidOperationException("Run deck slots do not match the game's deck.");
			Controller player = game.Player1;
			for (int i = 0; i < ids.Count; i++)
			{
				string[] mods = plan.PlayerDeckSlots[i]?.Mods;
				if (mods == null || mods.Length == 0) continue;
				IPlayable entity = game.IdEntityDic[ids[i]];
				if (entity == null || entity.Controller != player) continue;
				foreach (string mod in mods)
				{
					Card enchantment = Cards.FromId(mod) ?? throw new ArgumentException("Unknown run deck enchantment " + mod + ".");
					if (enchantment.Power == null) throw new ArgumentException("Run deck enchantment " + mod + " has no engine script.");
					Generic.AddEnchantmentBlock(game, enchantment, player.Hero, entity);
				}
			}
		}

		/// <summary>
		/// Re-applies the cost effects of a card's run deck enchantments (Bob's tavern ids, <see cref="DungeonRunContent.TavernEnchantmentKeys"/>),
		/// in the order they are attached, after <see cref="Model.Zones.HandZone"/> resets its cost on leaving the hand. Those
		/// enchantments stay attached through a mulligan or a shuffle into the deck and keep their stat effects, so their cost
		/// effects must stay too: a bought discount (The Upper Hand, Satiated, Lucky!) or Gossip's +2 lasts the whole match, as
		/// the run's deck view shows. A card with no tavern enchantment (every non-run match) is untouched.
		/// </summary>
		internal static void ReplayDeckCostEnchantments(Playable entity)
		{
			var applied = entity.AppliedEnchantments;
			if (applied == null || applied.Count == 0) return;
			bool changed = false;
			foreach (Enchantment enchantment in applied.ToArray())
			{
				if (!DungeonRunContent.TavernEnchantmentKeys.ContainsKey(enchantment.Card.Id)) continue;
				var effects = enchantment.Card.Power?.Enchant?.Effects;
				if (effects == null) continue;
				foreach (var effect in effects)
					if (effect.Tag == Enums.GameTag.COST) { effect.ApplyTo(entity); changed = true; }
			}
			if (changed && entity.Game.History)
				entity.Game.PowerHistory.Add(Kettle.PowerHistoryBuilder.TagChange(entity.Id, Enums.GameTag.COST, entity.Cost));
		}

		/// <summary>What the finished fight leaves for the run layer (phase 8: Actions.EncounterRules.Harvest), read from the live game.</summary>
		public static RunMatchEnd Harvest(Game game) => EncounterRules.Harvest(game);

		/// <summary>
		/// What the match asks the run to keep (<see cref="Game.RunResult"/>), with the run player's counters
		/// (<see cref="RunMatchResult.CounterValues"/>) when the plan asked for any; null when nothing was asked and nothing is
		/// counted. Read on the authoritative game: a clone's actions never reach it.
		/// </summary>
		public static RunMatchResult HarvestResult(Game game)
		{
			if (game == null) throw new ArgumentNullException(nameof(game));
			if (game.RunCounterNames.Count == 0) return game.RunResult;
			var result = game.RunResult ?? (game.RunResult = new RunMatchResult());
			result.CounterValues = RunCounters.Count(game, game.Player1.Id, game.RunCounterNames);
			return result;
		}

		/// <summary>Attaches an effect to a player for the rest of the game, activating its trigger and aura.</summary>
		public static void AttachEffect(Controller controller, IPlayable source, string effectKey)
		{
			RunContent effect = DungeonRunContent.Get(effectKey);
			if (effect.Kind != RunContentKind.Effect) throw new ArgumentException(effectKey + " is not an effect.");
			Card card = Cards.FromId(effect.ShellId);
			bool fresh = controller.AppliedEnchantments?.Any(e => e.Card.Id == card.Id) != true;
			QuestRules.AddPlayerEffect(controller, source, card.Id);
			if (fresh && card.Power?.Aura != null)
				card.Power.Aura.Activate(controller.AppliedEnchantments.Last(e => e.Card.Id == card.Id));
		}

		private static Card PowerCard(string keyOrCardId) =>
			keyOrCardId == null ? null : Cards.FromId(PowerCardId(keyOrCardId));
	}
}
