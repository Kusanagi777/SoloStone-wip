using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Enchants;
using SabberStoneCore.Model.Effects;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 10 (CardSets.Client.AddedCards.Wave10): the last cards, whose behaviour the owner supplied (his notes of 2026-12-02 are
    /// the spec), each written from a template the engine already plays; the engine rules are in <see cref="Wave10Rules"/>.
    /// </summary>
    public static class Wave10CardsGen
    {
        // ------------------------------------------------------------------------------------------------ Transfer Student
        /// <summary>The owner's rotation (Wave10Rules.StudentRotates): every form turns at the start of its owner's turn in the hand.</summary>
        private static Trigger Rotation() => new Trigger(TriggerType.TURN_START)
        {
            TriggerActivation = TriggerActivation.HAND,
            SingleTask = Cust((game, controller, source, target) => Wave10Rules.StudentRotates(game, (IPlayable)source))
        };

        /// <summary>A Transfer Student form: its own power, with the rotation added to its trigger.</summary>
        private static CardDef Student(Power power = null, Dictionary<PlayReq, int> reqs = null, Action<Card> configure = null)
        {
            power ??= new Power();
            power.Trigger = power.Trigger == null ? Rotation() : new MultiTrigger(Rotation(), power.Trigger);
            var def = reqs == null ? new CardDef(power) : new CardDef(reqs, power);
            def.Configure = card => { card.Implemented = true; configure?.Invoke(card); };
            return def;
        }

        private static CardDef GiveOne(Func<Game, Controller, IEntity, Card[]> pool) =>
            Student(new Power { PowerTask = Cust((game, controller, source, target) => AddRandomToHand(game, controller, source, pool(game, controller, source))) });

        private static CardDef DiscoverFrom(string formId) => Student(new Power
        {
            PowerTask = Cust((game, controller, source, target) =>
            {
                var sets = Wave10Rules.DiscoverSets(formId);
                DiscoverToHand(game, controller, source, Offer(game, Wave10Rules.AllPool(source, c => sets.Contains(c[GameTag.CARD_SET])
                    && (c.Class == controller.HeroClass || c.Class == CardClass.NEUTRAL))));
            })
        });

        /// <summary>A form's fixed list (Portals, Plagues, Ranked spells): a specific pool, generated in any format (as Lackeys).</summary>
        private static Card[] Ids(IEnumerable<string> ids, IEntity source) => ids.Select(Cards.FromId)
            .Where(c => c != null && c.Implemented).ToArray();

        private static void AddStudents(Dictionary<string, CardDef> cards)
        {
            // SCH_199 MINION 2 2/2 (Neutral): "This has different effects based on which game board you're on." The owner's rule (not retail):
            // entering a hand it takes its first form (SCH_199t, Wave10Rules.RefreshStudents); at the start of each of its owner's turns in the
            // hand it turns into a random form not yet seen in its cycle (Wave10Rules.StudentRotates)
            cards.Add(Wave10Rules.TransferBase, new CardDef(new Power
            {
                HandEntryTask = Cust((game, controller, source, target) => Wave10Rules.StudentEntered((IPlayable)source)),
                Trigger = Rotation()
            }));
            var friendlyMinion = Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET);
            cards.Add("SCH_199t", Student());                                     // Divine Shield (row tag)
            cards.Add("SCH_199t2", Student(new Power { PowerTask = new DamageTask(2, EntityType.TARGET) }, Req(PlayReq.REQ_TARGET_IF_AVAILABLE)));
            cards.Add("SCH_199t3", Student(new Power { PowerTask = new AddEnchantmentTask("SCH_199t3e", EntityType.TARGET) }, friendlyMinion));
            cards.Add("SCH_199t3e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) }));
            cards.Add("SCH_199t4", Student());                                    // Stealth, Poisonous (row tags)
            cards.Add("SCH_199t5", Student(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                    AddRandomToHand(game, controller, source, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Deathrattle)))
            }));
            var spareParts = new[] { "PART_001", "PART_002", "PART_003", "PART_004", "PART_005", "PART_006", "PART_007" };
            var sparePart = Cust((game, controller, source, target) => AddRandomToHand(game, controller, source, spareParts.Select(Cards.FromId).ToArray()));
            cards.Add("SCH_199t6", Student(new Power { PowerTask = sparePart, DeathrattleTask = sparePart }));
            cards.Add("SCH_199t7", Student(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, controller.HandZone.ToList());
                        if (pick != null) Enchant(game, "SCH_199t7e", source, pick);
                    })
                }
            }));
            cards.Add("SCH_199t7e", CostsLess(2));
            cards.Add("SCH_199t8", Student(new Power { Trigger = new Trigger(TriggerType.INSPIRE) { SingleTask = new DrawTask(1) } }));
            cards.Add("SCH_199t9", Student(new Power { PowerTask = new DiscoverTask(DiscoverType.BASIC_HEROPOWERS) }));
            cards.Add("SCH_199t10", Student(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int mana = Math.Max(0, controller.RemainingMana);
                    controller.UsedMana += mana;
                    Wave4M13CardsGen.SummonRandomCost(game, controller, source, c => c.Cost == mana, SummonSide.RIGHT);
                })
            }));
            cards.Add("SCH_199t11", GiveOne((game, controller, source) => Ids(Wave10Rules.KarazhanPortals, source)));
            cards.Add("SCH_199t12", Student(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Minion && p != source).ToList());
                    if (pick != null) Enchant(game, "SCH_199t12e", source, pick);
                })
            }));
            cards.Add("SCH_199t12e", PlusPlus(2));
            cards.Add("SCH_199t13", Student(new Power { PowerTask = new AdaptTask(EntityType.SOURCE) }));
            var lichKing = new[] { "ICC_314t1", "ICC_314t2", "ICC_314t3", "ICC_314t4", "ICC_314t5", "ICC_314t6", "ICC_314t7", "ICC_314t8" };
            cards.Add("SCH_199t14", Student(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) => AddRandomToHand(game, controller, source, lichKing.Select(Cards.FromId).ToArray()))
            }));
            cards.Add("SCH_199t15", Student(new Power { PowerTask = new RecruitTask(1, SelfCondition.IsMinion, new SelfCondition(p => p.Cost <= 2)) }));
            cards.Add("SCH_199t16", Student());                                   // Echo, Rush (row tags)
            cards.Add("SCH_199t17", Student(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (controller.BaseMana >= 10) Enchant(game, "SCH_199t17e", source, source); })
            }));
            cards.Add("SCH_199t17e", PlusPlus(5));
            cards.Add("SCH_199t18", Student(new Power { OverkillTask = new DrawTask(1) }));
            cards.Add("SCH_199t19", Student(new Power { PowerTask = new AddLackeyTask(1) }));
            cards.Add("SCH_199t20", Student());                                   // Reborn (row tag)
            cards.Add("SCH_199t21", Student(new Power { PowerTask = new DiscoverTask(DiscoverType.DRAGON) }));
            cards.Add("SCH_199t22", Student(configure: card => card.Dormant = new DormantDefinition(2, "BT_737e",
                onAwaken: Cust((game, controller, source, target) =>
                {
                    var foes = controller.Opponent.BoardZone.Where(m => !m.IsDead && !m.ToBeDestroyed && !m.Untouchable && !m.IsDormant).ToList();
                    for (int i = 0; i < 2 && foes.Count > 0; i++)
                    {
                        var pick = PickOne(game, foes);
                        foes.Remove(pick);
                        Generic.DamageCharFunc((IPlayable)source, pick, 3, false);
                    }
                }))));
            cards.Add("SCH_199t23", GiveOne((game, controller, source) => Wave10Rules.AllPool(source, Wave10Rules.IsDualClass)));
            cards.Add("SCH_199t24", GiveOne((game, controller, source) => PoolOf(source, CardType.WEAPON, CardClass.INVALID, c => true)));
            cards.Add("SCH_199t25", GiveOne((game, controller, source) => Ids(Wave10Rules.UldumPlagues, source)));
            cards.Add("SCH_199t26", Student(configure: card => CorruptRules.Declare("SCH_199t26", "SCH_199t26t")));
            cards.Add("SCH_199t26t", Student());                                  // Corrupted: +2/+2 (the row's stats)
            cards.Add("SCH_199t27", GiveOne((game, controller, source) => Ids(Wave10Rules.RankedSpells, source)));
            cards.Add("SCH_199t28", Student(new Power { PowerTask = new SetGameTagTask(GameTag.DIVINE_SHIELD, 1, EntityType.TARGET) }, friendlyMinion));
            cards.Add("SCH_199t29", Student(new Power
            {
                PowerTask = new DamageTask(1, EntityType.TARGET),
                HonorableKillTask = Cust((game, controller, source, target) => Enchant(game, "SCH_199t29e", source, source))
            }, Req(PlayReq.REQ_TARGET_IF_AVAILABLE)));
            cards.Add("SCH_199t29e", PlusPlus(1));
            foreach (string id in new[] { "SCH_199t30", "SCH_199t31", "SCH_199t32", "SCH_199t33", "SCH_199t34", "SCH_199t35", "SCH_199t36", "SCH_199t37", "SCH_199t38" })
                cards.Add(id, DiscoverFrom(id));
        }

        // ------------------------------------------------------------------------------------------------ Treasure Hunter Eudora
        /// <summary>Eudora's loot: her 28 treasure rows (Quel'Delar is assembled from its Blade and Hilt, not Discovered).</summary>
        internal static Card[] EudoraLoot() => Wave10Treasures.Rows.Where(r => r.Name != "Quel'Delar").Select(r => Cards.FromId(r.Eudora)).ToArray();

        private static Action<Game, Controller, IEntity, IPlayable, int[]> EudoraSecond;

        /// <summary>"Discover two amazing pieces of loot": two Discovers of her treasures, the second without the first's pick.</summary>
        private static void EudoraReward(Spell quest) =>
            DiscoverToHand(quest.Game, quest.Controller, quest, Offer(quest.Game, EudoraLoot()), EudoraSecond);

        // ------------------------------------------------------------------------------------------------ Kazakusan
        /// <summary>Kazakusan's treasures: the 29 rows of its pool (ONY_005ta*, tb*, tc*; lookup's list, Quel'Delar included).</summary>
        internal static Card[] KazakusanTreasures() => Wave10Treasures.Rows.Select(r => Cards.FromId(r.Kazakusan)).ToArray();

        /// <summary>"If you played 4 other Dragons this game": the Dragons its owner played, this card not counted (the hand card shows it).</summary>
        internal static int KazakusanDragons(IPlayable p) => p.Game.HistoryFacts.Query.Plays()
            .Count(f => f.ControllerId == p.Controller.Id && f.EntityId != p.Id && f.Races.Contains(Race.DRAGON));

        /// <summary>Each Discover offers three different treasures not already picked (the owner's simplest reading).</summary>
        private static Card[] KazakusanOffer(Game game, Controller controller, IEntity source, TaskStack stack)
        {
            var picked = new HashSet<string>((stack.Playables ?? new List<IPlayable>()).Select(p => p.Card.Id), StringComparer.Ordinal);
            return Offer(game, KazakusanTreasures().Where(c => !picked.Contains(c.Id)));
        }

        /// <summary>The deck is removed (set aside, out of the game) before the custom deck is crafted.</summary>
        private static void RemoveDeck(Controller controller)
        {
            foreach (var card in controller.DeckZone.ToArray())
            {
                controller.DeckZone.Remove(card);
                controller.SetasideZone.Add(card);
                card[GameTag.ZONE] = (int)Zone.REMOVEDFROMGAME;
            }
        }

        private static void ShuffleTwo(Game game, Controller controller, IEntity source, IPlayable target, TaskStack stack)
        {
            var pick = stack.Playables?.LastOrDefault()?.Card;
            if (pick == null) return;
            for (int i = 0; i < 2; i++)
                Generic.ShuffleIntoDeck(controller, source, Entity.FromCard(controller, pick, new EntityData
                {
                    [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
                }));
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ---------------------------------------------------------------------------------------- VAC_420 Narain Soothfancy
            // MINION 4 4/4 (Priest, Legendary): Battlecry: get two Fortunes that are copies of the top card of your deck; each follows the
            // top card while held, a Wisp for an empty deck (the owner's notes; Wave10Rules.RefreshFortunes)
            cards.Add("VAC_420", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) Wave10Rules.GiveFortune(controller, source);
                })
            }));

            // ---------------------------------------------------------------------------------------- VAC_923 Sanc'Azel
            // MINION 5 3/8 (Paladin, Elemental, Legendary): Rush. After this attacks, turn into a Location (VAC_923t: Durability = its Health,
            // "+@ Attack" = its Attack; the owner's notes)
            cards.Add(Wave10Rules.SancMinion, new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) => { if (source is Minion me) Wave10Rules.SancToLocation(game, me); })
                }
            }));
            // VAC_923t LOCATION 5: give a friendly minion +@ Attack and Rush (VAC_923e2), then turn back into a minion (Attack = the buff,
            // Health = the Durability left: LocationRules.Complete calls Wave10Rules.SancToMinion)
            cards.Add(Wave10Rules.SancLocation, new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.Minion,
                    TargetCondition = (c, t) => t != null && t.Controller == c,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[Wave10Rules.SancUsedTurn] = game.Turn;
                        if (target is Minion minion) Enchant(game, Wave10Rules.SancBuff, source, minion, source[GameTag.TAG_SCRIPT_DATA_NUM_1], 1);
                    })
                }
            }) { Configure = card => card.Implemented = true });
            AddStudents(cards);
            cards.Add(Wave10Rules.SancBuff, new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0), Effects.Rush) { UseScriptTag = true } }));

            // ---------------------------------------------------------------------------------------- VAC_464 Treasure Hunter Eudora
            // MINION 4 4/5 (Rogue, Pirate, Legendary): Battlecry: go on the Sidequest Eudora's Treasure Hunt (VAC_464t: play 3 cards from other
            // classes; reward: Discover two amazing pieces of loot, her 28 treasures VAC_464t*, Wave10Treasures)
            EudoraSecond = Follow("wave10/VAC_464t/second", (game, controller, source, chosen, data) =>
                DiscoverToHand(game, controller, source, Offer(game, EudoraLoot().Where(c => chosen == null || c.Id != chosen.Card.Id))));
            cards.Add("VAC_464", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var quest = (Spell)Entity.FromCard(controller, Cards.FromId("VAC_464t"), new EntityData
                    {
                        [GameTag.ZONE] = (int)Zone.SECRET, [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
                    });
                    if (!QuestRules.Install(quest)) controller.SetasideZone.Add(quest);
                })
            }));
            cards.Add("VAC_464t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (source is Spell quest && target != null && target.Id != quest.Id && Wave10Rules.FromOtherClass(target.Card, controller))
                            QuestRules.Advance(quest);
                    })
                }
            }) { Configure = card => { card.Implemented = true; QuestlineRules.Declare(EudoraReward)(card); } });
            Wave10Treasures.AddHelpers(cards);
            Wave10Treasures.Add(cards, kazakusan: false);

            // ---------------------------------------------------------------------------------------- ONY_005 Kazakusan
            // MINION 8 8/8 (Neutral, Dragon, Legendary): Battlecry: if you played 4 other Dragons this game, craft a custom deck of Treasures:
            // the deck is removed, then five Discovers of its treasures, two copies of each pick shuffled in (a 10-card deck; the owner's notes)
            var kazakusanSteps = new List<ISimpleTask>
            {
                EffectContext.Task(ctx =>
                {
                    bool ready = false;
                    ctx.RunLegacy(new CustomTask((g, c, s, t, stack) => ready = KazakusanDragons((IPlayable)s) >= 4));
                    return ready ? TaskState.COMPLETE : TaskState.STOP;
                }),
                new CustomTask((g, c, s, t, stack) => RemoveDeck(c))
            };
            for (int i = 0; i < 5; i++) { kazakusanSteps.Add(new DiscoverThenContinueTask(KazakusanOffer)); kazakusanSteps.Add(new CustomTask(ShuffleTwo)); }
            cards.Add("ONY_005", new CardDef(new Power { PowerTask = new DecisionBattlecryTask("wave10/ONY_005/v1", kazakusanSteps.ToArray()) })
            {
                Configure = card => { card.ConsumesHistory = true; card.HistoryDisplay(GameTag.TAG_SCRIPT_DATA_NUM_1, KazakusanDragons); }
            });
            Wave10Treasures.Add(cards, kazakusan: true);
            Wave10Whizbang.AddAll(cards);

            // ---------------------------------------------------------------------------------------- WON_144 Eyestalk of C'Thun
            // MINION 4 1/1 (Neutral): Taunt, Lifesteal. Whenever your C'Thun gains Attack or Health, this does too (wherever it is): the
            // rituals' buffs (RitualTask) and plain buffs on a C'Thun in play (Generic.AddEnchantmentBlock), Wave10Rules.EyestalksGain
            cards.Add(Wave10Rules.Eyestalk, new CardDef());

            // ---------------------------------------------------------------------------------------- GDB_854 Uluu, the Everdrifter
            // MINION 4 5/4 (Druid, Beast, Legendary): each turn this is in your hand, gain two random Choose One choices (at the start of its
            // owner's turn: Wave10Rules.UluuShift; the owner's notes); before its first choices it has no Choose One effect
            cards.Add("GDB_854", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    SingleTask = Cust((game, controller, source, target) => Wave10Rules.UluuShift(game, (IPlayable)source))
                }
            }));
        }
    }
}
