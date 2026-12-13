using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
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
	// Phase 8, family 18: Dalaran Heist bosses E and the Heist finale. Twelve encounters with their powers: Sael'orn (Web Grab),
	// Haro Setting-Sun (Darken), Dagg Cruelmight (Bully), Banker Biggs (Invest!), Valdera Highborne (Impervious), Marei Loom
	// (Next...), Lilayell Suntear (Mini Portal), Sky Captain Smiggs (Bombardment), Anarii Duskgrove (Summon Protectors), Kazamon
	// Steelskin (Steelskin), Hesutu Stonewind (Earthmother's Rage) and Kara Stamper (Soul Weave); and the four fixed bosses of the
	// Heist finale: Magistrix Norroa (Kaironomaly), Archmage Vargoth (Arcane Runes), Archmage Kalec (Dragonwrath) and Archmage
	// Khadgar (Summon Elemental, and the Kirin Tor Elemental it summons). The texts are the client's
	// (facts/violet-hold-2026-09.json); what a text leaves open is decided in the row's adaptation notes
	// (reference/encounters/F18.json). Marei Loom's Next... is cast by rule (the wiki's Auto-cast: family 09's AutoCast since the
	// close-out review). A clickable power is legal exactly when retail's play requirements allow it (HearthstoneJSON 36393),
	// also where it would do nothing (Bombardment's reload is retail's too: DALA_BOSS_70e); not pressing it then is the boss's AI
	// policy (DungeonRunEncounters.BossWouldUse), which reads only what is exact in the boss's fair view (boards, heroes, its
	// own hand, zone counts, its own hero power's tags). Every random
	// choice uses the game RNG and is reported as a random event. The only state is entity tags: Bombardment's last shot on the
	// hero power (TAG_SCRIPT_DATA_NUM_1), the run player's TIMEOUT under Kaironomaly, the hero's own Spell Damage under
	// Dragonwrath, and the rules of Actions/EncounterRules.F18.cs (SelfDamageImmune on Steelskin).
	public static partial class DungeonRunEncounters
	{
		/// <summary>DALA_BOSS_62e Darkened, "-2 Attack until next turn" (Darken).</summary>
		public const string Darkened = "DALA_BOSS_62e";
		/// <summary>DALA_BOSS_64e Capital Gains, "+4/+4." (Invest!).</summary>
		public const string CapitalGains = "DALA_BOSS_64e";
		/// <summary>DALA_BOSS_65p Impervious: the most damage the boss's hero takes from one hit.</summary>
		public const int ImperviousCap = 3;
		/// <summary>DALA_BOSS_70p Bombardment: the game turns after a shot before it is legal again (retail's reload, DALA_BOSS_70e; the run player's turn and the boss's next: it fires every other boss turn).</summary>
		public const int BombardmentReload = 4;
		/// <summary>DALA_BOSS_71p Summon Protectors: the 2/2 Treant with Taunt (the wiki's summoned minion: Cenarius's Treant).</summary>
		public const string ProtectorTreant = "EX1_573t";
		/// <summary>DALA_BOSS_73e Earthmother's Rancor, "Windfury" (Earthmother's Rage).</summary>
		public const string EarthmothersRancor = "DALA_BOSS_73e";
		/// <summary>DALA_BOSS_60p Summon Elemental: the Kirin Tor Elemental (2/3, "Your spells cast an additional time.").</summary>
		public const string KirinTorElemental = "DALA_504";

		/// <summary>
		/// DALA_BOSS_67p Arcane Runes, "Add a random Arcane spell to your hand": the wiki's list of the cards the power generates
		/// (Arcane Blast, Arcane Missiles, Arcane Explosion, Arcane Intellect, Greater Arcane Missiles).
		/// </summary>
		public static readonly IReadOnlyList<string> ArcaneRunes = new[] { "AT_004", "EX1_277", "CS2_025", "CS2_023", "CFM_623" };

		/// <summary>The Arcane spells Arcane Runes may add for <paramref name="c"/>: the scripted ones of <see cref="ArcaneRunes"/> the run's generation filter allows.</summary>
		public static IReadOnlyList<Card> ArcaneRunesPool(Game g, Controller c)
		{
			using (g.GenerateFor(c))
				return ArcaneRunes.Select(Cards.FromId).Where(card => card != null && SabberStoneCore.CardSets.Client.WaveGate.Implemented(card) && !g.BlocksGenerated(card)).ToArray();
		}

		/// <summary>DALA_BOSS_70p Bombardment is loaded: never fired, or <see cref="BombardmentReload"/> game turns have passed since its last shot.</summary>
		public static bool BombardmentReady(HeroPower power) =>
			power != null && (power[GameTag.TAG_SCRIPT_DATA_NUM_1] == 0 || power.Game.Turn >= power[GameTag.TAG_SCRIPT_DATA_NUM_1] + BombardmentReload);

		/// <summary>
		/// DALA_BOSS_70p Bombardment's reload for <paramref name="c"/>: the hero power of <paramref name="c"/> on that card (the one
		/// asked about, also when it is not the hero's own power, e.g. a second power) is loaded.
		/// </summary>
		private static bool BombardmentLoaded(Controller c, Card card)
		{
			foreach (HeroPower power in c.HeroPowers)
				if (power.Card == card) return BombardmentReady(power);
			return BombardmentReady(c.Hero?.HeroPower);
		}

		/// <summary>
		/// DALA_BOSS_61p Web Grab, "Your opponent summons a minion from their hand": Dirty Rat's pull. One random minion of the
		/// opponent's hand (the game RNG) leaves it and is summoned to the opponent's board, without its Battlecry; nothing when
		/// that board is full or that hand holds no minion. In a fair view the opponent's hidden cards are no minions, so a
		/// search pulls nothing; the real pull is a public event.
		/// </summary>
		internal static Minion WebGrab(Game g, Controller c, IEntity s)
		{
			Controller op = c.Opponent;
			if (op.BoardZone.IsFull || g.State == State.COMPLETE) return null;
			var minions = op.HandZone.Where(p => p is Minion).ToList();
			if (minions.Count == 0) return null;
			var pulled = (Minion)minions[g.Random.Next(minions.Count)];
			g.OnRandomHappened(true);
			var stack = new TaskStack { Playables = new List<IPlayable> { pulled } };
			new RemoveFromHand(EntityType.STACK).Process(g, c, s, null, stack);
			if (stack.Playables.Count == 0) return null;
			new SummonOpTask().Process(g, c, s, null, stack);
			g.AuraUpdate();
			return pulled.Zone == op.BoardZone ? pulled : null;
		}

		/// <summary>
		/// DALA_BOSS_74p Soul Weave, "Discard a card. Summon a random minion of the same cost": one random card of the owner's
		/// hand is discarded (the engine's discard), then one random scripted minion of any class that costs what the card cost in
		/// hand (the run's generation filter for the owner) is summoned. Nothing is summoned when no minion has that Cost or the
		/// board is full. Returns the discarded card.
		/// </summary>
		internal static IPlayable SoulWeave(Game g, Controller c, IEntity s)
		{
			if (c.HandZone.Count == 0 || g.State == State.COMPLETE) return null;
			IPlayable discarded = c.HandZone[g.Random.Next(c.HandZone.Count)];
			g.OnRandomHappened(true);
			int cost = discarded.Cost;
			Generic.DiscardBlock.Invoke(c, discarded);
			if (g.State == State.COMPLETE || c.BoardZone.IsFull) return discarded;
			SummonRandom(g, c, s, RuleMinions(g, c, s, "cost" + cost, card => card.Cost == cost));
			return discarded;
		}

		/// <summary>
		/// DALA_504 Kirin Tor Elemental's trigger: after its controller casts a spell, a copy is cast again on the same target
		/// (RecastRules, Pirate's Mark's rule). A recast copy never triggers it, and a Secret or a Quest is not cast twice.
		/// </summary>
		private static Trigger ElementalRecast() => new Trigger(TriggerType.AFTER_CAST)
		{
			TriggerSource = TriggerSource.FRIENDLY,
			SingleTask = new CustomTask((g, c, s, t, stack) =>
			{
				if (!(t is Spell spell) || RecastRules.IsRecast(spell) || spell.Card.IsSecret || spell.Card.IsQuest || g.State == State.COMPLETE) return;
				ICharacter target = spell.CardTarget != 0 && g.IdEntityDic.TryGetValue(spell.CardTarget, out var e) ? e as ICharacter : null;
				RecastRules.Recast(spell, target, RecastRules.ChosenOption(spell));
			}),
		};

		// A passive power whose whole rule is a tag the engine reads (Impervious, Steelskin): it is started like any passive.
		private static void TagPassive(string id, GameTag tag, int value) =>
			Add(id, EncounterCardKind.Passive,
				() => new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, stack) => EncounterRules.ActivatePower(s as HeroPower)) }),
				card => card.Tags[tag] = value, activate: true);

		private static void F18()
		{
			var aFriendlyMinion = new[] { PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET };
			Tavern(); // the retail Heist's Bob's tavern cards (DungeonRunTavern.cs)

			// ---------------- Commander Bolan (DALA_BOSS_75h), the retail Heist (plan Task 7)
			// A Quest! (0): "Give your opponent a Quest!" No play requirement. Cast by rule (family 09's AutoCast) on Bolan's first
			// turn when the plan has quests (RunMatchPlan.BossQuests): one drawn uniformly, as its enchantment DALA_BOSS_75e1-e5 on
			// the run player (EncounterRules.F18.cs). With no quests in the plan it does nothing, by rule or by a click.
			AutoCast("DALA_BOSS_75p", EncounterRules.QuestToGive, (g, c, s, stack) => EncounterRules.GiveRandomQuest(g, s));
			foreach (string quest in new[] { "DALA_BOSS_75e1", "DALA_BOSS_75e2", "DALA_BOSS_75e3", "DALA_BOSS_75e4", "DALA_BOSS_75e5" })
				Enchantment(quest, () => new Power());

			// ---------------- Sael'orn (DALA_BOSS_61h)
			// Web Grab (0): "Your opponent summons a minion from their hand." No play requirement (36393); the boss's AI presses it
			// while the opponent's board has room and its hand holds a card (both public).
			Power("DALA_BOSS_61p", null, () => new CustomTask((g, c, s, t, stack) => WebGrab(g, c, s)),
				worth: c => !c.Opponent.BoardZone.IsFull && c.Opponent.HandZone.Count > 0);

			// ---------------- Haro Setting-Sun (DALA_BOSS_62h)
			// Darken (2): "Give all minions -2 Attack until your next turn." Darkened on every minion of both boards; its turn-start
			// trigger is its creator's (the boss's), so it is removed when the boss's next turn starts. No play requirement (36393);
			// the boss's AI presses it only while a minion is on a board.
			Power("DALA_BOSS_62p", null, () => new CustomTask((g, c, s, t, stack) =>
			{
				Card darkened = Cards.FromId(Darkened);
				foreach (Minion m in Touchable(c).Concat(Touchable(c.Opponent)).ToList())
					Generic.AddEnchantmentBlock(g, darkened, (IPlayable)s, m);
			}), worth: c => Touchable(c).Any() || Touchable(c.Opponent).Any());
			Enchantment(Darkened, () => new Power
			{
				Enchant = new Enchant(Effects.Attack_N(-2)),
				Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = RemoveEnchantmentTask.Task, RemoveAfterTriggered = true },
			});

			// ---------------- Dagg Cruelmight (DALA_BOSS_63h)
			// Bully (2): "Deal $2 damage to a damaged minion." Either board; a hero power, so no Spell Damage.
			void Bully(string id, int damage) => Power(id, new[] { PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_DAMAGED_TARGET },
				() => new DamageTask(damage, EntityType.TARGET));
			Bully("DALA_BOSS_63p", 2);

			// ---------------- Banker Biggs (DALA_BOSS_64h)
			// Invest! (4): "Return a friendly minion to your hand. Give it +4/+4." The bounce is the engine's (its enchantments are
			// lost), then Capital Gains in hand. Any friendly minion (36393: TTP, MINION, FRIENDLY; no hand requirement); the boss's
			// AI presses it only while its hand has room (a full hand would destroy the minion).
			Power("DALA_BOSS_64p", aFriendlyMinion, () => new CustomTask((g, c, s, t, stack) =>
			{
				if (!(t is Minion m) || m.Controller != c) return;
				new ReturnHandTask(EntityType.TARGET).Process(g, c, s, m, stack);
				if (m.Zone == c.HandZone) Generic.AddEnchantmentBlock(g, Cards.FromId(CapitalGains), (IPlayable)s, m);
			}), worth: c => !c.HandZone.IsFull);
			Enchantment(CapitalGains, () => new Power { Enchant = new Enchant(Effects.AttackHealth_N(4)) });

			// ---------------- Valdera Highborne (DALA_BOSS_65h)
			// Impervious (passive): "Your hero can only take up to 3 damage at a time." Animated Armor's hero damage cap (the
			// family 02 rule EncounterRules.HeroDamageCap), carried by the hero power.
			TagPassive("DALA_BOSS_65p", EncounterRules.HeroDamageCap, ImperviousCap);

			// ---------------- Marei Loom (DALA_BOSS_66h)
			// Next... (0): "Swap the left-most card in each player's hand with one in their deck." Both players, the boss first
			// (EncounterRules.SwapLeftmostWithDeck). The wiki marks it Auto-cast and the card carries AI_MUST_PLAY (its worth lies in
			// the hidden decks, which the boss's AI cannot evaluate), so it is cast by rule (family 09's AutoCast, the close-out
			// review): at the start of the boss's turn, after the draw, while either player has a card in hand and one in deck (zone counts).
			AutoCast("DALA_BOSS_66p", c => c.HandZone.Count > 0 && c.DeckZone.Count > 0 || c.Opponent.HandZone.Count > 0 && c.Opponent.DeckZone.Count > 0, (g, c, s, stack) =>
			{
				EncounterRules.SwapLeftmostWithDeck(c, s);
				EncounterRules.SwapLeftmostWithDeck(c.Opponent, s);
			});

			// ---------------- Lilayell Suntear (DALA_BOSS_68h)
			// Mini Portal (passive): "After you cast a spell, summon a random 1-cost minion." Any class, behind the run's generation
			// filter for the boss; nothing with a full board.
			void MiniPortal(string id) => Passive(id, () => new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, stack) =>
					{
						if (!(t is Spell) || g.State == State.COMPLETE) return;
						SummonRandom(g, c, s, RuleMinions(g, c, s, "cost1", card => card.Cost == 1));
					}),
				},
			});
			MiniPortal("DALA_BOSS_68p");

			// ---------------- Sky Captain Smiggs (DALA_BOSS_70h)
			// Bombardment (2): "Deal $2 damage to all minions. Takes 2 turns to reload." Both boards, no Spell Damage. No play
			// requirement (36393), but the reload is retail's rule (its player enchantment DALA_BOSS_70e, "Disables Hero Power
			// while reloading"): the shot's turn is kept on the power used, which is legal again BombardmentReload game turns later
			// (the boss's turn after next). That length is the engine's reading of "2 turns" (no data settles it), and the reload
			// holds only this power, not every hero power of its holder as a player enchantment would (the engine's choice, kept;
			// it differs only for a holder of two powers). The boss's AI presses it only while a minion is on a board.
			void Bombardment(string id, int damage, bool enemyOnly)
			{
				IEnumerable<Minion> Hit(Controller c) => enemyOnly ? Touchable(c.Opponent) : Touchable(c).Concat(Touchable(c.Opponent));
				Add(id, EncounterCardKind.Power, () => new CardDef(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, stack) =>
					{
						if (s is HeroPower power) power[GameTag.TAG_SCRIPT_DATA_NUM_1] = g.Turn;
						foreach (Minion m in Hit(c).ToList())
							new DamageTask(damage, EntityType.TARGET).Process(g, c, s, m, stack);
					}),
				}), card => card.PlayAvailabilityPredicate += BombardmentLoaded);
				Policy(id, worth: c => Hit(c).Any());
			}
			Bombardment("DALA_BOSS_70p", 2, enemyOnly: false);

			// ---------------- Anarii Duskgrove (DALA_BOSS_71h)
			// Summon Protectors (2): "Summon a 2/2 Treant with Taunt." It needs a free board slot (36393: REQ_NUM_MINION_SLOTS 1).
			void SummonProtectors(string id, int count) => Power(id, new[] { PlayReq.REQ_NUM_MINION_SLOTS },
				() => count == 1 ? new SummonTask(ProtectorTreant) : ComplexTask.Create(Enumerable.Range(0, count).Select(_ => (ISimpleTask)new SummonTask(ProtectorTreant)).ToArray()));
			SummonProtectors("DALA_BOSS_71p", 1);

			// ---------------- Kazamon Steelskin (DALA_BOSS_72h)
			// Steelskin (passive): "You can't damage yourself." The power's SelfDamageImmune tag (EncounterRules.PreventsSelfDamage).
			TagPassive("DALA_BOSS_72p", EncounterRules.SelfDamageImmune, 1);

			// ---------------- Hesutu Stonewind (DALA_BOSS_73h)
			// Earthmother's Rage (2): "Give a friendly minion Windfury." Earthmother's Rancor.
			Power("DALA_BOSS_73p", aFriendlyMinion, () => new AddEnchantmentTask(EarthmothersRancor, EntityType.TARGET));
			Enchantment(EarthmothersRancor, () => new Power { Enchant = new Enchant(Effects.Windfury) });

			// ---------------- Kara Stamper (DALA_BOSS_74h)
			// Soul Weave (3): "Discard a card. Summon a random minion of the same cost." Needs a free board slot (36393:
			// REQ_NUM_MINION_SLOTS 1); with an empty hand it does nothing, and the boss's AI presses it only while it holds a card.
			void SoulWeavePower(string id) => Power(id, new[] { PlayReq.REQ_NUM_MINION_SLOTS }, () => new CustomTask((g, c, s, t, stack) => SoulWeave(g, c, s)),
				worth: c => c.HandZone.Count > 0);
			SoulWeavePower("DALA_BOSS_74p");

			// ================================================================ the Heist finale
			// ---------------- Magistrix Norroa (DALA_BOSS_43h)
			// Kaironomaly (passive): "Your opponent has 25 seconds to take their turn." At the start of each of the opponent's turns
			// its timer (TIMEOUT, the client's turn clock; NativeMatch enforces a short one) becomes 25 seconds unless it is shorter.
			Passive("DALA_BOSS_43p", () => new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, stack) =>
					{
						if (g.CurrentPlayer == c.Opponent) EncounterRules.ShortenTurn(c.Opponent, EncounterRules.KaironomalySeconds);
					}),
				},
			});

			// ---------------- Archmage Vargoth (DALA_BOSS_67h)
			// Arcane Runes (0): "Add a random Arcane spell to your hand." One of the wiki's five; needs hand room (36393:
			// REQ_HAND_NOT_FULL).
			Power("DALA_BOSS_67p", new[] { PlayReq.REQ_HAND_NOT_FULL }, () => new CustomTask((g, c, s, t, stack) =>
			{
				var pool = ArcaneRunesPool(g, c);
				if (pool.Count == 0 || c.HandZone.IsFull) return;
				g.OnRandomHappened(true);
				Generic.AddHandPhase.Invoke(c, Entity.FromCard(c, pool[g.Random.Next(pool.Count)]));
			}));

			// ---------------- Archmage Kalec (DALA_BOSS_69h)
			// Dragonwrath (2): "Give your Hero Spell Damage +1." The hero's own Spell Damage (the controller's Spell Damage counts
			// it), for the rest of the match, cumulative.
			void Dragonwrath(string id) => Power(id, null, () => new CustomTask((g, c, s, t, stack) =>
			{
				int own = c.Hero.NativeTags.TryGetValue(GameTag.SPELLPOWER, out int v) ? v : 0;
				c.Hero[GameTag.SPELLPOWER] = own + 1;
			}));
			Dragonwrath("DALA_BOSS_69p");

			// ---------------- Archmage Khadgar (DALA_BOSS_60h)
			// Summon Elemental (3): "Summon a 2/3 Elemental. It copies your spells." The Kirin Tor Elemental; a free slot needed
			// (36393: REQ_NUM_MINION_SLOTS 1).
			void SummonElemental(string id) => Power(id, new[] { PlayReq.REQ_NUM_MINION_SLOTS }, () => new SummonTask(KirinTorElemental));
			SummonElemental("DALA_BOSS_60p");
			// Kirin Tor Elemental: "Your spells cast an additional time." (its controller's spells: RecastRules).
			BossCard(KirinTorElemental, () => new CardDef(new Power { Trigger = ElementalRecast() }));

			// ================================================================ Heroic (the px powers; family 14's Heroic note)
			// Summon Elemental (2): the Normal text.
			SummonElemental("DALA_BOSS_60px");
			// Darken (passive): "Your opponent's minions have -1 Attack." An aura on the opponent's board (Darkened, DALA_BOSS_62ex).
			Passive("DALA_BOSS_62px", () => new Power { Aura = new Aura(AuraType.OP_BOARD, "DALA_BOSS_62ex") });
			Enchantment("DALA_BOSS_62ex", () => new Power { Enchant = new Enchant(Effects.Attack_N(-1)) });
			// Bully (2): "Deal 4 damage to a damaged minion."
			Bully("DALA_BOSS_63px", 4);
			// Invest! (2): "Return a friendly minion to your hand, then give it +4/+4 and copy it." The bounce, Capital Gains in hand,
			// then a copy of the buffed card added to the hand (nothing with a full hand); the boss's AI presses it only while its
			// hand has room.
			Power("DALA_BOSS_64px", aFriendlyMinion, () => new CustomTask((g, c, s, t, stack) =>
			{
				if (!(t is Minion m) || m.Controller != c) return;
				new ReturnHandTask(EntityType.TARGET).Process(g, c, s, m, stack);
				if (m.Zone != c.HandZone) return;
				Generic.AddEnchantmentBlock(g, Cards.FromId(CapitalGains), (IPlayable)s, m);
				new CopyTask(EntityType.TARGET, Zone.HAND).Process(g, c, s, m, stack);
			}), worth: c => !c.HandZone.IsFull);
			// Mega Portal (passive): "After you cast a spell, summon a random minion of the same Cost." The Cost the spell had in hand
			// when it was cast (the Summons anomaly's reading, DALA_851); any class, behind the run's generation filter for the boss.
			Passive("DALA_BOSS_68px", () => new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, stack) =>
					{
						if (!(t is Spell spell) || g.State == State.COMPLETE) return;
						int cost = Math.Max(0, spell[GameTag.TAG_LAST_KNOWN_COST_IN_HAND]);
						SummonRandom(g, c, s, RuleMinions(g, c, s, "cost" + cost, card => card.Cost == cost));
					}),
				},
			});
			// Dragonwrath (1): the Normal text.
			Dragonwrath("DALA_BOSS_69px");
			// Bombardment (2): "Deal 3 damage to all enemy minions. Takes 2 turns to reload." The Normal reload.
			Bombardment("DALA_BOSS_70px", 3, enemyOnly: true);
			// Summon Protectors (3): "Summon two 2/2 Treants with Taunt."
			SummonProtectors("DALA_BOSS_71px", 2);
			// Earthmother's Rage (2): "Give a friendly minion Mega-Windfury." (Earthmother's Rancor, DALA_BOSS_73ex)
			Power("DALA_BOSS_73px", aFriendlyMinion, () => new AddEnchantmentTask("DALA_BOSS_73ex", EntityType.TARGET));
			Enchantment("DALA_BOSS_73ex", () => new Power { Enchant = new Enchant(new Effect(GameTag.MEGA_WINDFURY, EffectOperator.SET, 1)) });
			// Soul Weave (0): the Normal text.
			SoulWeavePower("DALA_BOSS_74px");
		}
	}
}
