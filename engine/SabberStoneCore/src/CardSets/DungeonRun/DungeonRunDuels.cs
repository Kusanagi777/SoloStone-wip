using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Kettle;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.DungeonRun
{
	public static partial class DungeonRunContent
	{
		// ---------------------------------------------------------------- Duels (cards wave 11, docs/design/duels.md)
		// The Duels heroes, hero powers, signature treasures and passive treasures the offline mode offers, keyed and shelled by
		// their own client ids (PVPDR_*). Names and texts are the client's own (facts/violet-hold-2026-09.json, wave 11). A card
		// whose behaviour is an earlier adventure card's, word for word, is a reprint row (overrides `reprintOf`: Reprints.ApplyAdded
		// gives it that card's behaviour) and has no entry here; the active treasures are all such reprints. Every random choice uses
		// the game RNG and every piece of state is an entity tag or enchantment, so clones and the bot's search replay it.

		/// <summary>The Duels heroes this wave plays, in the order the mode lists them.</summary>
		public static readonly IReadOnlyList<string> DuelsHeroIds = new[]
		{
			"PVPDR_Hero_Mozaki", "PVPDR_Hero_Turalyon", "PVPDR_Hero_Illucia", "PVPDR_Hero_Rattlegore", "PVPDR_Hero_Reno",
			"PVPDR_Hero_Brann", "PVPDR_Hero_Elise", "PVPDR_Hero_Finley", "PVPDR_Hero_Darius",
		};

		/// <summary>Wins at which a Duels "Improves during run" value goes up by one (a SoloStone reading: the client stores none).</summary>
		public static readonly IReadOnlyList<int> DuelsImproveAtWins = new[] { 4, 8 };

		/// <summary>A Duels "Improves during run" value: <paramref name="baseValue"/>, plus one at each of <see cref="DuelsImproveAtWins"/>.</summary>
		public static int DuelsImproved(Game game, int baseValue)
		{
			int wins = RunHelpers.Bosses(game);
			return baseValue + DuelsImproveAtWins.Count(w => wins >= w);
		}

		/// <summary>Reno's Magical Torch (PVPDR_Reno_T3): its first damage (the row's own script data) and the damage each Combo copy adds.</summary>
		public const int DuelsTorchDamage = 4, DuelsTorchStep = 1;
		/// <summary>Scrapmetal Demolitionist: the Armor it gives and the Bomb it shuffles (Boomsday's, the same card text).</summary>
		public const int DuelsDemolitionistArmor = 5;
		public const string DuelsBomb = "BOT_511t";
		/// <summary>The Mana Wyrm Wyrm Bolt summons and the Silver Hand Recruit of Turalyon's cards.</summary>
		public const string DuelsManaWyrm = "NEW1_012", DuelsRecruit = "CS2_101t";
		/// <summary>The "Has Rush." enchantment Su Leadfoot gives (the client's Reaving, as Elise's Machete uses).</summary>
		public const string DuelsRushBuff = "DAL_070e";

		/// <summary>The classes a Duels hero's "from your class" reads: its hero's class and every class of its card's MULTIPLE_CLASSES.</summary>
		public static IReadOnlyList<CardClass> DuelsClasses(Controller c)
		{
			var classes = new List<CardClass> { c.HeroClass };
			int mask = c.Hero?.Card[GameTag.MULTIPLE_CLASSES] ?? 0;
			// Bit b of MULTIPLE_CLASSES is class b + 1 (Brann's 516: bits 2 and 9, Hunter and Warrior).
			for (int bit = 0; bit < 31; bit++)
				if ((mask & (1 << bit)) != 0 && !classes.Contains((CardClass)(bit + 1))) classes.Add((CardClass)(bit + 1));
			return classes;
		}

		/// <summary>The scripted cards of the generation pool <paramref name="c"/> may be given, distinct and ordinal.</summary>
		internal static IReadOnlyList<Card> DuelsPool(Game g, Controller c, IEntity source, CardType type, Func<Card, bool> where)
		{
			using (g.GenerateFor(c))
				return RandomCardTask.GetCardList(source, type)
					.Where(card => SabberStoneCore.CardSets.Client.WaveGate.Implemented(card) && card.Type == type && where(card))
					.GroupBy(card => card.Id, StringComparer.Ordinal).Select(x => x.First()).OrderBy(card => card.Id, StringComparer.Ordinal).ToArray();
		}

		/// <summary>Adds <paramref name="count"/> random cards of <paramref name="pool"/> to the hand, each with <paramref name="buff"/> when set.</summary>
		private static void DuelsGive(Game g, Controller c, IEntity s, IReadOnlyList<Card> pool, int count, string buff)
		{
			for (int i = 0; i < count && pool.Count > 0 && !c.HandZone.IsFull; i++)
			{
				var card = Entity.FromCard(c, pool[g.Random.Next(pool.Count)], new EntityData { [GameTag.DISPLAYED_CREATOR] = s.Id });
				g.OnRandomHappened(true);
				if (!Generic.AddHandPhase(c, card)) continue;
				if (buff != null) Generic.AddEnchantmentBlock(g, Cards.FromId(buff), (IPlayable)s, card);
			}
		}

		private static bool Dying(IPlayable p) => p is Minion m && (m.ToBeDestroyed || m.Zone != m.Controller.BoardZone);

		private static void DuelsContent()
		{
			// ---------------- heroes (health is the run's: Health 20 and +5 a game played, the run plan sets it)
			Hero("PVPDR_Hero_Mozaki", "Mozaki, Master Duelist", "Spells\nDamage\nAlso Spell Damage");
			Hero("PVPDR_Hero_Turalyon", "Turalyon, the Tenured", "Stat Increases\nResurrection\nTo punt is human; to shield, divine.");
			Hero("PVPDR_Hero_Illucia", "Mindrender Illucia", "Resource Generation\nBoard Control\nDirty Rotten Thievery");
			Hero("PVPDR_Hero_Rattlegore", "Rattlegore", "Armor\n<b>Rush</b>\nPain! For value!");
			Hero("PVPDR_Hero_Reno", "Reno Jackson", "");
			Hero("PVPDR_Hero_Brann", "Brann Bronzebeard", "");
			Hero("PVPDR_Hero_Elise", "Elise Starseeker", "");
			Hero("PVPDR_Hero_Finley", "Sir Finley", "");
			Hero("PVPDR_Hero_Darius", "Darius Crowley", "");
			// Darius starts with his two Cannons, one at each edge, as the Monster Hunt's Darius (GILA_600h) does.
			var darius = Get("PVPDR_Hero_Darius");
			var dariusShape = darius.Shape;
			darius.Shape = card =>
			{
				dariusShape?.Invoke(card);
				if (!StartOfGameRules.HasEffect(card)) StartOfGameRules.Declare(card, Cannons.StartOfGame);
			};

			// ---------------- Mozaki (Mage)
			Power("PVPDR_SCH_Magep3", "PVPDR_SCH_Magep3", "Wyrm Bolt", "[x]Deal $1 damage. If this kills a minion, summon a 1/3 Mana Wyrm.", 2,
				AnyTarget, () => new CustomTask((g, c, s, t, stack) =>
				{
					if (t == null) return;
					var ctx = new EffectContext(g, c.Id, s.Id, stack: stack);
					ctx.Damage(t.Id, 1);
					if (t is Minion && Dying(t) && !c.BoardZone.IsFull) ctx.Summon(DuelsManaWyrm);
				}), DuelsManaWyrm);
			Power("PVPDR_DMF_Magep1", "PVPDR_DMF_Magep1", "Secret Studies", "Draw a <b>Secret</b>.", 1, null,
				() => new CustomTask((g, c, s, t, stack) => new EffectContext(g, c.Id, s.Id, stack: stack).DrawWhere(p => p.Card.IsSecret)));
			Power("PVPDR_YOP_MageP1", "PVPDR_YOP_MageP1", "Frost Shards", "[x]Deal $1 damage. Add a 2/1 Ice Shard that <b>Freezes</b> to your hand.", 1,
				AnyTarget, () => ComplexTask.Create(new DamageTask(1, EntityType.TARGET), new AddCardTo("PVPDR_YOP_MageP1m1", EntityType.HAND)),
				"PVPDR_YOP_MageP1m1");
			Active("PVPDR_YOP_MageP1m1", "Ice Shard", "<b>Freeze</b> any character damaged by this minion.", 2,
				() => Def(new Power { Trigger = new Trigger(TriggerType.DEAL_DAMAGE) { TriggerSource = TriggerSource.SELF, SingleTask = ComplexTask.Freeze(EntityType.TARGET) } }));
			Active("PVPDR_SCH_Maget3", "Wand of Dueling", "Your Hero Power deals 1 extra damage. After each use, lose 1 Durability.", 1,
				() => Def(new Power
				{
					Aura = new Aura(AuraType.HERO, new SabberStoneCore.Enchants.Effect(GameTag.HEROPOWER_DAMAGE, EffectOperator.ADD, 1)),
					Trigger = new Trigger(TriggerType.INSPIRE) { TriggerSource = TriggerSource.FRIENDLY, SingleTask = new DamageWeaponTask(false, 1) },
				}));
			Buff("fx_PVPDR_042e", "PVPDR_042e", "Elementary", "Cost reduced by 2", Effects.ReduceCost(2));
			Active("PVPDR_042", "Elemental Learning", "Add three random Elementals to your hand. Reduce their Cost by (2) if you played an Elemental last turn.", 3,
				() => Def(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, stack) => DuelsGive(g, c, s,
						DuelsPool(g, c, s, CardType.MINION, card => card.IsRace(Race.ELEMENTAL)), 3,
						c.NumElementalsPlayedLastTurn > 0 ? "PVPDR_042e" : null)),
				}));
			Active("PVPDR_YOP_MageT3", "Embercaster", "<b><b>Spellburst</b>:</b> Add 3 copies of the spell to your hand.", 5,
				() => Def(new Power
				{
					Trigger = SpellburstRules.Make((g, c, s, t) =>
					{
						if (t == null) return;
						for (int i = 0; i < 3 && !c.HandZone.IsFull; i++)
							Generic.AddHandPhase(c, Entity.FromCard(c, t.Card, new EntityData { [GameTag.DISPLAYED_CREATOR] = s.Id }));
					}),
				}));

			// ---------------- Turalyon (Paladin)
			Power("PVPDR_DMF_Paladinp1", "PVPDR_DMF_Paladinp1", "Bring on Recruits", "Summon a 1/1 Silver Hand Recruit, then add one to your hand.", 2,
				Summon, () => ComplexTask.Create(new SummonTask(DuelsRecruit), new AddCardTo(DuelsRecruit, EntityType.HAND)), DuelsRecruit);
			Buff("fx_PVPDR_YOP_PaladinP1e1", "PVPDR_YOP_PaladinP1e1", "Modest Aspiration", "Stats set to 3/3.", Effects.SetAttackHealth(3));
			Power("PVPDR_YOP_PaladinP1", "PVPDR_YOP_PaladinP1", "Modest Aspirations", "Set a minion's Attack and Health to 3.", 2,
				AnyMinion, () => new AddEnchantmentTask("PVPDR_YOP_PaladinP1e1", EntityType.TARGET));
			Effect("fx_PVPDR_DMF_Paladint1e", "PVPDR_DMF_Paladint1e", "To Arms!", null,
				() => new Power { Aura = new Aura(AuraType.BOARD, "PVPDR_DMF_Paladint1e2") { Condition = new SelfCondition(p => p.Card.IsSameCardAs(Cards.FromId(DuelsRecruit))) } });
			Buff("fx_PVPDR_DMF_Paladint1e2", "PVPDR_DMF_Paladint1e2", "To Arms!", "+2/+2", Effects.AttackHealth_N(2));
			Active("PVPDR_DMF_Paladint1", "Men at Arms", "For the rest of the game, your Silver Hand Recruits have +2/+2.", 5,
				() => Def(new Power { PowerTask = new AddEnchantmentTask("PVPDR_DMF_Paladint1e", EntityType.CONTROLLER) }));
			Buff("fx_PVPDR_DMF_Paladint2e", "PVPDR_DMF_Paladint2e", "Murroar", "Costs (3) less.", Effects.ReduceCost(3));
			Active("PVPDR_DMF_Paladint2", "Drocomurchanicas", "<b>Deathrattle:</b> Draw a Dragon, Murloc, and Mech. They cost (3) less.", 4,
				() => Def(new Power
				{
					DeathrattleTask = new CustomTask((g, c, s, t, stack) =>
					{
						var ctx = new EffectContext(g, c.Id, s.Id, stack: stack);
						foreach (Race race in new[] { Race.DRAGON, Race.MURLOC, Race.MECHANICAL })
						{
							IPlayable drawn = ctx.DrawWhere(p => p is Minion m && m.IsRace(race));
							if (drawn != null && drawn.Zone == c.HandZone) Generic.AddEnchantmentBlock(g, Cards.FromId("PVPDR_DMF_Paladint2e"), (IPlayable)s, drawn);
						}
					}),
				}));
			Active("PVPDR_YOP_WarPalT1", "Su Leadfoot", "After you summon a minion, it gains <b>Divine Shield</b> and <b>Rush</b>.", 3,
				() => Def(new Power
				{
					Trigger = new Trigger(TriggerType.AFTER_SUMMON)
					{
						TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
						SingleTask = ComplexTask.Create(ComplexTask.DivineShield(EntityType.TARGET), new AddEnchantmentTask(DuelsRushBuff, EntityType.TARGET)),
					},
				}));

			// ---------------- Illucia (Priest)
			Power("PVPDR_SCH_Priestp1", "PVPDR_SCH_Priestp1", "Shadow Mend", "[x]Restore #2 Health to a character. If it's still damaged, draw a card.", 2,
				AnyTarget, () => ComplexTask.Create(
					new HealTask(2, EntityType.TARGET),
					new ConditionTask(EntityType.TARGET, new SelfCondition(p => p is ICharacter ch && ch.Damage > 0)),
					new FlagTask(true, new DrawTask())));
			Buff("fx_PVPDR_YOP_PriestP1m1e", "PVPDR_YOP_PriestP1m1e", "Void Drink", "Increased Health.", Effects.Health_N(1));
			Active("PVPDR_YOP_PriestP1m1", "Voidfiend", "At the end of your turn, steal 1 Health from the enemy hero.", 0,
				() => Def(new Power
				{
					Trigger = new Trigger(TriggerType.TURN_END)
					{
						SingleTask = ComplexTask.Create(new DamageTask(1, EntityType.OP_HERO), new AddEnchantmentTask("PVPDR_YOP_PriestP1m1e", EntityType.SOURCE)),
					},
				}));
			Power("PVPDR_YOP_PriestP1", "PVPDR_YOP_PriestP1", "Call of Madness", "[x]Summon a 0/2 Voidfiend. It steals 1 Health from the enemy hero every turn.", 2,
				Summon, () => new SummonTask("PVPDR_YOP_PriestP1m1"), "PVPDR_YOP_PriestP1m1");
			Active("PVPDR_SCH_Priestt1", "Fractured Spirits", "Summon 2 copies of a [x]minion, then <b>Silence</b> it.", 6,
				() => Def(new Power
				{
					PowerTask = ComplexTask.Create(new SummonCopyTask(EntityType.TARGET), new SummonCopyTask(EntityType.TARGET), new SilenceTask(EntityType.TARGET)),
				}, PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET));
			Active("PVPDR_YOP_PriestT1", "Shadow Word: Void", "[x]Destroy a minion and  summon 0/2 Voidfiends equal to half its Health,  rounded up.", 4,
				() => Def(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, stack) =>
					{
						if (!(t is Minion m)) return;
						int count = (m.Health + 1) / 2;
						var ctx = new EffectContext(g, c.Id, s.Id, stack: stack);
						ctx.Destroy(m.Id);
						g.DeathProcessingAndAuraUpdate();
						for (int i = 0; i < count && !c.BoardZone.IsFull; i++) ctx.Summon("PVPDR_YOP_PriestP1m1");
					}),
				}, PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET), null, "PVPDR_YOP_PriestP1m1");
			Buff("fx_PVPDR_YOP_PriestT2e1", "PVPDR_YOP_PriestT2e1", "Heralded Arrival", "Reduced cost.", Effects.ReduceCost(2));
			Active("PVPDR_YOP_PriestT2", "Herald of the Scaled Ones",
				"<b>Taunt</b>. <b>Battlecry:</b> Add @ |4(Dragon, Dragons) to your hand. |4(It costs, They cost) (2) less. <i>(Improves during run)</i>", 4,
				() => Def(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, stack) => DuelsGive(g, c, s,
						DuelsPool(g, c, s, CardType.MINION, card => card.IsRace(Race.DRAGON)), DuelsImproved(g, 1), "PVPDR_YOP_PriestT2e1")),
				}), WithBattlecry);

			// ---------------- Rattlegore (Warrior)
			Buff("fx_PVPDR_SCH_Warriorp1e", "PVPDR_SCH_Warriorp1e", "Glory", "+2 Attack.", Effects.Attack_N(2));
			Power("PVPDR_SCH_Warriorp1", "PVPDR_SCH_Warriorp1", "No Guts, No Glory",
				"[x]Deal 1 damage to a minion. If it survives, give it +2 Attack. If it dies, gain $d2 Armor.", 1, AnyMinion,
				() => new CustomTask((g, c, s, t, stack) =>
				{
					if (!(t is Minion m)) return;
					var ctx = new EffectContext(g, c.Id, s.Id, stack: stack);
					ctx.Damage(m.Id, 1);
					if (Dying(m)) ctx.RunLegacy(new ArmorTask(2));
					else ctx.GiveBuff(m.Id, "PVPDR_SCH_Warriorp1e");
				}));
			Power("PVPDR_DMF_Warriorp1", "PVPDR_DMF_Warriorp1", "Bruising", "[x]Force a friendly minion to attack a random enemy minion.", 0,
				FriendlyMinion, () => new CustomTask((g, c, s, t, stack) =>
				{
					if (!(t is Minion attacker)) return;
					var defenders = c.Opponent.BoardZone.Interactable;
					if (defenders.Length == 0) return;
					var defender = defenders[g.Random.Next(defenders.Length)];
					g.OnRandomHappened(true);
					new EffectContext(g, c.Id, s.Id, stack: stack).RunLegacy(
						ComplexTask.Create(new IncludeTask(EntityType.TARGET), new AttackTask(EntityType.TARGET, EntityType.STACK)), defender.Id);
					_ = attacker;
				}));
			Active("PVPDR_DMF_Warriort1", "Collector's Ire", "Summon a Mech, Pirate, and Dragon from your deck.", 6,
				() => Def(new Power
				{
					PowerTask = ComplexTask.Create(new RecruitTask(1, SelfCondition.IsRace(Race.MECHANICAL)),
						new RecruitTask(1, SelfCondition.IsRace(Race.PIRATE)), new RecruitTask(1, SelfCondition.IsRace(Race.DRAGON))),
				}));
			Active("PVPDR_DMF_Warriort2", "Brewster, the Brutal", "<b>Rush</b> After this minion attacks, summon a minion with <b>Rush</b> from your deck.", 6,
				() => Def(new Power
				{
					Trigger = new Trigger(TriggerType.AFTER_ATTACK)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = new RecruitTask(1, new SelfCondition(p => p.Card.Rush)),
					},
				}));
			Active("PVPDR_YOP_WarriorT1", "Scrapmetal Demolitionist",
				"<b>Battlecry:</b> Gain 5 Armor. Shuffle @ |4(Bomb, Bombs) into your opponent’s deck. <i>(Improves during run)</i>", 6,
				() => Def(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, stack) =>
					{
						new EffectContext(g, c.Id, s.Id, stack: stack).RunLegacy(new ArmorTask(DuelsDemolitionistArmor));
						int bombs = DuelsImproved(g, 1);
						for (int i = 0; i < bombs; i++)
							Generic.ShuffleIntoDeck(c.Opponent, s, Entity.FromCard(c.Opponent, Cards.FromId(DuelsBomb), new EntityData { [GameTag.DISPLAYED_CREATOR] = s.Id }));
					}),
				}), WithBattlecry, DuelsBomb);
			Buff("fx_PVPDR_SCH_Warriort2e1", "PVPDR_SCH_Warriort2e1", "Brutal Inspiration", "+2 Attack.", Effects.Attack_N(2));
			Active("PVPDR_SCH_Warriort2", "Spiked Arms", "After you summon a minion, deal 1 damage to it and give it +2 Attack.", 4,
				() => Def(new Power
				{
					Trigger = new Trigger(TriggerType.AFTER_SUMMON)
					{
						TriggerSource = TriggerSource.MINIONS,
						SingleTask = ComplexTask.Create(new DamageTask(1, EntityType.TARGET), new AddEnchantmentTask("PVPDR_SCH_Warriort2e1", EntityType.TARGET)),
					},
				}));

			// ---------------- Reno (Mage/Rogue): the powers and Lucky Hat are reprints of the Tombs' own
			Active("PVPDR_Reno_T2", "Reno's Crafty Lasso", "After your hero attacks, copy a card from your opponent's hand.", 2,
				() => Def(new Power
				{
					Trigger = new Trigger(TriggerType.AFTER_ATTACK)
					{
						TriggerSource = TriggerSource.HERO,
						SingleTask = new CustomTask((g, c, s, t, stack) =>
						{
							var hand = c.Opponent.HandZone.ToArray();
							if (hand.Length == 0 || c.HandZone.IsFull) return;
							var copied = hand[g.Random.Next(hand.Length)];
							g.OnRandomHappened(true);
							Generic.AddHandPhase(c, Entity.FromCard(c, copied.Card, new EntityData { [GameTag.DISPLAYED_CREATOR] = s.Id }));
						}),
					},
				}));
			Active("PVPDR_Reno_T3", "Reno's Magical Torch",
				"Deal $@ damage. <b>Combo:</b> Shuffle a copy of this card into your deck that deals 1 more damage.", 2,
				() =>
				{
					// The row carries COMBO, so a play with Combo active runs the Combo task: the same task, which reads Combo itself.
					var torchTask = new CustomTask((g, c, s, t, stack) =>
					{
						var torch = (IPlayable)s;
						int amount = torch[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0 ? torch[GameTag.TAG_SCRIPT_DATA_NUM_1] : DuelsTorchDamage;
						bool combo = c.IsComboActive;
						var ctx = new EffectContext(g, c.Id, s.Id, stack: stack);
						if (t is ICharacter) ctx.Damage(t.Id, amount, spellDamage: true);
						if (!combo) return;
						Generic.ShuffleIntoDeck(c, s, Entity.FromCard(c, torch.Card, new EntityData
						{
							[GameTag.TAG_SCRIPT_DATA_NUM_1] = amount + DuelsTorchStep, [GameTag.DISPLAYED_CREATOR] = s.Id,
						}));
					});
					return Def(new Power { PowerTask = torchTask, ComboTask = torchTask }, PlayReq.REQ_TARGET_TO_PLAY);
				}, card => card.Tags[GameTag.TAG_SCRIPT_DATA_NUM_1] = DuelsTorchDamage);

			// ---------------- Brann (Hunter/Warrior): Spread Shot and five treasures are reprints of the Tombs' own
			Power("PVPDR_Brann_HP2", "PVPDR_Brann_HP2", "Well Equipped", "Equip a random weapon from your class and set its Durability to 1.", 2, null,
				() => new CustomTask((g, c, s, t, stack) =>
				{
					var classes = DuelsClasses(c);
					var pool = DuelsPool(g, c, s, CardType.WEAPON, card => classes.Contains(card.Class));
					if (pool.Count == 0) return;
					var weapon = (Weapon)Entity.FromCard(c, pool[g.Random.Next(pool.Count)], new EntityData { [GameTag.DISPLAYED_CREATOR] = s.Id });
					g.OnRandomHappened(true);
					weapon.Durability = 1;
					weapon.Card.Power?.Aura?.Activate(weapon);
					weapon.Card.Power?.Trigger?.Activate(weapon);
					c.Hero.AddWeapon(weapon);
				}));

			// ---------------- Elise (Druid/Priest): Elise's Might offers the Tombs power's own two choices
			// The power itself has no effect of its own (the chosen card's runs), so its definition is empty: an engine card with no
			// power reads as implemented, as a Choose One parent should.
			Add(new RunContent
			{
				Key = "PVPDR_Elise_HP1", Kind = RunContentKind.HeroPower, ShellId = "PVPDR_Elise_HP1", Name = "Elise's Might",
				Text = "<b>Choose One -</b>\n+$a2 Attack this turn;\nor Gain $d2 Armor.", Cost = 2, Tokens = Array.Empty<string>(),
				Script = () => new CardDef(), Shape = card => card.SetPrintedCost(2),
			});
			SabberStoneCore.Loader.ChooseOneOptions.Overrides["PVPDR_Elise_HP1"] = new[] { DefensivePosture, OffensivePosture };

			// ---------------- Darius (Warrior): Fire! and four treasures are reprints of the Monster Hunt's own
			Buff("fx_PVPDR_Darius_P2e", "PVPDR_Darius_P2e", "Power of the Boom", "+1 Attack", Effects.Attack_N(1));
			Power("PVPDR_Darius_P2", "PVPDR_Darius_P2", "Fire Away!", "Fire your Cannons! Give your minions +1 Attack.", 2, null,
				() => ComplexTask.Create(
					new CustomTask((g, c, s, t, stack) => Cannons.Fire(c, s as IPlayable, fromPower: false)),
					new IncludeTask(EntityType.MINIONS), new FilterStackTask(new SelfCondition(p => !Cannons.IsCannon(p))),
					new AddEnchantmentTask("PVPDR_Darius_P2e", EntityType.STACK)));
			Power("PVPDR_Darius_P3", "PVPDR_Darius_P3", "Fire at Thee!", "Fire your Cannons twice!", 2, null,
				() => new CustomTask((g, c, s, t, stack) =>
				{
					Cannons.Fire(c, s as IPlayable, fromPower: false);
					g.DeathProcessingAndAuraUpdate();
					Cannons.Fire(c, s as IPlayable, fromPower: false);
				}));
			Active("PVPDR_Darius_T5", "Deck Swabbie", "At the end of your turn, fire your Cannons!", 2,
				() => Def(new Power
				{
					Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new CustomTask((g, c, s, t, stack) => Cannons.Fire(c, s as IPlayable, fromPower: false)) },
				}));
			Active("PVPDR_Darius_T6", "Draconic Munition", "For the rest of the game, your Cannons deal 1 extra damage.", 1,
				() => Def(new Power { PowerTask = new AddEnchantmentTask(Cannons.DragonfireAmmo, EntityType.CONTROLLER) }));

			DuelsPassives();
		}

		/// <summary>The Duels passive treasures (pool 1, pool 2 and the Ultra Rare ones the mode offers).</summary>
		private static void DuelsPassives()
		{
			// ---------------- player enchantments (the client's own shells) and the buffs they give
			Effect("fx_PVPDR_SCH_Passive11e1", "PVPDR_SCH_Passive11e1", "Rocket Backpacks Player Enchantment", null,
				() => new Power
				{
					Trigger = Trig(TriggerType.AFTER_PLAY_MINION, new AddEnchantmentTask("PVPDR_SCH_Passive11e2", EntityType.TARGET), TriggerSource.FRIENDLY,
						new SelfCondition(p => p.Controller.NumMinionsPlayedThisTurn == 1)),
				});
			Buff("fx_PVPDR_SCH_Passive11e2", "PVPDR_SCH_Passive11e2", "Rocket Backpack", "Has <b>Rush</b>.",
				new SabberStoneCore.Enchants.Effect(GameTag.RUSH, EffectOperator.SET, 1));
			// Crystal Gem: an empty Mana Crystal filled for the turn, at the start of each of its owner's first two turns.
			Effect("fx_PVPDR_SCH_Passive14e1", "PVPDR_SCH_Passive14e1", "Crystal Gem Enchantment", null,
				() => new Power
				{
					Trigger = Trig(TriggerType.TURN_START, new CustomTask((g, c, s, t, stack) =>
					{
						if (c.BaseMana <= 2) Generic.AddTempMana(c, 1);
					})),
				});
			Effect("fx_PVPDR_SCH_Passive17e", "PVPDR_SCH_Passive17e", "Recycling Player Enchantment", null,
				() => new Power { Trigger = Trig(TriggerType.DEATH, new ArmorTask(1), TriggerSource.FRIENDLY, SelfCondition.IsMinion) });
			Effect("fx_PVPDR_SCH_Passive23e", "PVPDR_SCH_Passive23e", "Fireshaper", null,
				() => new Power { Trigger = Trig(TriggerType.AFTER_CAST, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)) });
			Effect("fx_PVPDR_SCH_Passive32e", "PVPDR_SCH_Passive32e", "Sandy Suprise", null,
				() => new Power
				{
					Trigger = Trig(TriggerType.AFTER_PLAY_MINION, new AddEnchantmentTask("PVPDR_SCH_Passive32e2", EntityType.TARGET), TriggerSource.FRIENDLY,
						new SelfCondition(p => p.Card.Cost <= 3)),
				});
			Buff("fx_PVPDR_SCH_Passive32e2", "PVPDR_SCH_Passive32e2", "Shrouded in Sand", "<b>Stealth</b>",
				new SabberStoneCore.Enchants.Effect(GameTag.STEALTH, EffectOperator.SET, 1));
			Effect("fx_PVPDR_SCH_Passive39e", "PVPDR_SCH_Passive39e", "The Floor is Lava", null,
				() => new Power
				{
					Trigger = Trig(TriggerType.AFTER_PLAY_MINION,
						ComplexTask.Create(new DamageTask(1, EntityType.TARGET), new AddEnchantmentTask("PVPDR_SCH_Passive39e2", EntityType.TARGET)),
						TriggerSource.FRIENDLY, new SelfCondition(p => p.Controller.NumMinionsPlayedThisTurn == 1)),
				});
			Buff("fx_PVPDR_SCH_Passive39e2", "PVPDR_SCH_Passive39e2", "Lava Floor", "Increased Attack.", Effects.Attack_N(2));
			Effect("fx_PVPDR_SCH_Passive36e", "PVPDR_SCH_Passive36e", "Starving", null,
				() => new Power
				{
					Trigger = Trig(TriggerType.DEATH, new CustomTask((g, c, s, t, stack) =>
					{
						if (g.CurrentPlayer != c || !(s is Enchantment e) || e[GameTag.TAG_SCRIPT_DATA_NUM_1] == g.Turn) return;
						e[GameTag.TAG_SCRIPT_DATA_NUM_1] = g.Turn;
						Generic.Draw(c);
					}), TriggerSource.FRIENDLY, SelfCondition.IsRace(Race.BEAST)),
				});
			// Battle Stance: +2 Attack for the turn on each of its owner's turn starts (a one-turn buff on the hero).
			Effect("fx_PVPDR_AV_Passive27e1", "PVPDR_AV_Passive27e1", "Battle Stance Enchantment", null,
				() => new Power { Trigger = Trig(TriggerType.TURN_START, new AddEnchantmentTask("PVPDR_AV_Passive27e2", EntityType.HERO)) });
			Effect("fx_PVPDR_AV_Passive27e2", "PVPDR_AV_Passive27e2", "Battle Stance", "+2 Attack.",
				() => new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } }, oneTurn: true);
			Effect("fx_PVPDR_AV_Passive30e1", "PVPDR_AV_Passive30e1", "Ring of Refreshment Enchantment", null,
				() => new Power { Trigger = Trig(TriggerType.AFTER_CAST, new SetGameTagTask(GameTag.EXHAUSTED, 0, EntityType.HERO_POWER)) });
			Effect("fx_PVPDR_AV_Passive23e1", "PVPDR_AV_Passive23e1", "Bronze Signet", null,
				() => new Power
				{
					Trigger = Trig(TriggerType.DRAW, new CustomTask((g, c, s, t, stack) =>
					{
						if (t is Minion drawn && !c.HandZone.IsFull)
							Generic.AddHandPhase(c, Entity.FromCard(c, drawn.Card, new EntityData { [GameTag.DISPLAYED_CREATOR] = s.Id }));
					}), TriggerSource.FRIENDLY),
				});
			Effect("fx_PVPDR_SW_Passive21e", "PVPDR_SW_Passive21e", "Hagatha's Embrace Player Enchantment", null,
				() => new Power
				{
					Trigger = Trig(TriggerType.TURN_START, ComplexTask.Create(
						new IncludeTask(EntityType.HAND), new FilterStackTask(SelfCondition.IsMinion), new RandomTask(2, EntityType.STACK),
						new AddEnchantmentTask("PVPDR_SW_Passive21e2", EntityType.STACK))),
				});
			Buff("fx_PVPDR_SW_Passive21e2", "PVPDR_SW_Passive21e2", "Hagatha's Embrace", "+1/+1.", Effects.AttackHealth_N(1));
			Effect("fx_PVPDR_SW_Passive_09e1", "PVPDR_SW_Passive_09e1", "Disks of Legend Player Enchantment", null,
				() => new Power
				{
					Trigger = Trig(TriggerType.AFTER_PLAY_MINION, new SummonCopyTask(EntityType.TARGET), TriggerSource.FRIENDLY,
						new SelfCondition(p => p.Card.Rarity == Rarity.LEGENDARY)),
				});
			Effect("fx_PVPDR_BAR_Passive28e1", "PVPDR_BAR_Passive28e1", "Band of Bees Player Enchantment", null,
				() => new Power
				{
					Trigger = Trig(TriggerType.AFTER_PLAY_MINION, new AddEnchantmentTask("PVPDR_BAR_Passive28e2", EntityType.TARGET), TriggerSource.FRIENDLY,
						new SelfCondition(p => p.Card.Cost <= 2)),
				});
			Buff("fx_PVPDR_BAR_Passive28e2", "PVPDR_BAR_Passive28e2", "Band of Bees", "<b>Poisonous</b>.",
				new SabberStoneCore.Enchants.Effect(GameTag.POISONOUS, EffectOperator.SET, 1));

			// ---------------- the treasures (name and text as the client prints them)
			Treasure("PVPDR_SCH_Passive08", "Small Pouches", "<b>Passive</b> At the start of the game, draw 1 card.", opening: 1, ownShell: true);
			Treasure("PVPDR_SCH_Passive11", "Rocket Backpacks", "<b>Passive</b> The first minion you play each turn has <b>Rush</b>.",
				effect: "fx_PVPDR_SCH_Passive11e1", ownShell: true);
			Treasure("PVPDR_SCH_Passive14", "Crystal Gem", "<b>Passive</b> On your first two turns, you have 1 extra Mana Crystal.",
				effect: "fx_PVPDR_SCH_Passive14e1", ownShell: true);
			Treasure("PVPDR_SCH_Passive17", "Recycling", "<b>Passive</b> After a friendly minion dies, gain 1 Armor.",
				effect: "fx_PVPDR_SCH_Passive17e", ownShell: true);
			Treasure("PVPDR_SCH_Passive23", "Fireshaper", "<b>Passive</b> After you cast a spell, deal $1 damage to a random enemy.",
				effect: "fx_PVPDR_SCH_Passive23e", ownShell: true);
			Treasure("PVPDR_SCH_Passive32", "Sandy Surprise", "<b>Passive</b> After you play a minion that costs 3 or less, give it <b><b>Stealth</b>.</b>",
				effect: "fx_PVPDR_SCH_Passive32e", ownShell: true);
			Treasure("PVPDR_SCH_Passive39", "The Floor is Lava",
				"<b>Passive</b> After you play your first minion each turn, deal 1 damage to it and give it +2 Attack.",
				effect: "fx_PVPDR_SCH_Passive39e", ownShell: true);
			Treasure("PVPDR_AV_Passive37", "Small Backpacks", "<b>Passive</b> At the start of the game, draw 2 cards.", opening: 2, ownShell: true);
			Treasure("PVPDR_AV_Passive27", "Battle Stance", "<b>Passive</b> Your hero has +2 Attack on your turn.",
				effect: "fx_PVPDR_AV_Passive27e1", ownShell: true);
			Treasure("PVPDR_AV_Passive30", "Ring of Refreshment", "<b>Passive</b> After you cast a spell, refresh your Hero Power.",
				effect: "fx_PVPDR_AV_Passive30e1", ownShell: true);
			Treasure("PVPDR_AV_Passive23", "Bronze Signet", "<b>Passive</b> Whenever you draw a minion, add a copy of it to your hand.",
				effect: "fx_PVPDR_AV_Passive23e1", ownShell: true);
			Treasure("PVPDR_SW_Passive21", "Hagatha's Embrace", "<b>Passive</b> At the start of your turn, give two random minions in your hand +1/+1.",
				effect: "fx_PVPDR_SW_Passive21e", ownShell: true);
			Treasure("PVPDR_SW_Passive_09", "Disks of Legend", "<b>Passive</b> After you play a <b>Legendary</b> minion, summon a copy of it.",
				effect: "fx_PVPDR_SW_Passive_09e1", ownShell: true);
			Treasure("PVPDR_SCH_Passive36", "Starving", "<b>Passive</b> After the first time a friendly Beast dies in your turn, draw a card.",
				effect: "fx_PVPDR_SCH_Passive36e", ownShell: true);
			Treasure("PVPDR_BAR_Passive28", "Band of Bees", "<b>Passive</b> Whenever you play a minion that cost (2) or less, give it <b>Poisonous</b>.",
				effect: "fx_PVPDR_BAR_Passive28e1", ownShell: true);
		}
	}
}
