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
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H5: the Excavate cards and the Treasures (Actions/ExcavateRules: the counter is the player's, shared by every
    /// Excavate card; the Treasure of each tier and class is chosen there). "If you've Excavated twice" is two or more Excavations.
    /// Comments: id, type, cost, the effect.
    /// </summary>
    public static class Wave5H5ExcavateCardsGen
    {
        private static void Excavate(Game game, Controller controller, IEntity source) => ExcavateRules.Excavate(game, controller, source);

        private static readonly CardType[] AnyTypes = { CardType.MINION, CardType.SPELL, CardType.WEAPON, CardType.LOCATION };

        /// <summary>Cards of the cost from the player's class and Neutral cards (of every card type a player can hold).</summary>
        private static Card[] CostPool(IEntity source, Controller controller, int cost) =>
            AnyTypes.SelectMany(t => PoolOf(source, t, controller.HeroClass, c => c.Cost == cost)
                .Concat(PoolOf(source, t, CardClass.NEUTRAL, c => c.Cost == cost))).GroupBy(c => c.Identity).Select(g => g.First()).ToArray();

        private static Action<Game, Controller, IEntity, IPlayable, int[]> FreeFollow, FragmentFollow, OxFollow;

        private static void Free(Game game, Controller controller, IEntity source, int cost) =>
            DiscoverToHand(game, controller, source, Offer(game, CostPool(source, controller, cost)), FreeFollow);

        private static CardDef FreeDiscover(int cost) => new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Free(game, controller, source, cost)) });

        private static void OxDiscover(Game game, Controller controller, IEntity source, int remaining)
        {
            var offers = Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 8));
            if (offers.Length == 0) return;
            Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
                remaining > 1 ? FollowUp(OxFollow, new[] { remaining - 1 }, false) : null);
        }

        private static CardDef Excavating(Action<Game, Controller, IEntity, IPlayable> before = null, Dictionary<PlayReq, int> reqs = null) =>
            new CardDef(reqs ?? new Dictionary<PlayReq, int>(), new Power
            {
                PowerTask = Cust((game, controller, source, target) => { before?.Invoke(game, controller, source, target); Excavate(game, controller, source); })
            });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            FreeFollow = Follow("WW_001free", (g, c, s, chosen, d) => Enchant(g, "WW_001t14e", s, chosen));
            OxFollow = Follow("WW_001t27", (g, c, s, chosen, d) => OxDiscover(g, c, s, d[0]));
            FragmentFollow = Follow("DEEP_999t3", (g, c, s, chosen, d) =>
            {
                foreach (var card in CardsOf(d))
                    if (chosen == null || card.AssetId != chosen.Card.AssetId) AddCardToHand(c, card);
            });

            // ---- the Treasures
            // DEEP_999t1 SPELL 1 (Common): give a friendly minion +2/+2 (DEEP_999t1e). Deal 2 damage to a random enemy minion
            cards.Add("DEEP_999t1", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m) Enchant(game, "DEEP_999t1e", source, m);
                    var pick = PickOne(game, controller.Opponent.BoardZone.Where(e => !Dead(e) && !e.Untouchable).ToList());
                    if (pick != null) Dmg(source, pick, 2);
                })
            }));
            cards.Add("DEEP_999t1e", PlusPlus(2));
            // DEEP_999t2 MINION 2/1/2 (Rare): at the end of your turn, deal 2 damage to all enemies
            cards.Add("DEEP_999t2", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var e in LivingEnemies(controller)) Dmg(source, e, 2, false);
                    })
                }
            }));
            // DEEP_999t3 SPELL 3 (Epic): discover an Elemental to summon; add the others to your hand
            cards.Add("DEEP_999t3", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var offers = Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.ELEMENTAL)));
                    if (offers.Length == 0) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
                        FollowUp(FragmentFollow, AssetIds(offers), false));
                })
            }));
            // DEEP_999t4 MINION 4/5/5 (Paladin, Legendary): Battlecry: give all other minions in your hand, deck and battlefield +3/+3 (DEEP_999t4e)
            cards.Add("DEEP_999t4", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var all = controller.HandZone.Cast<IPlayable>().Concat(controller.DeckZone).Concat(controller.BoardZone)
                        .Where(p => p is Minion && p != source).ToList();
                    foreach (var p in all) Enchant(game, "DEEP_999t4e", source, p);
                })
            }));
            cards.Add("DEEP_999t4e", PlusPlus(3));
            // DEEP_999t5 MINION 4/5/5 (Shaman, Legendary): Battlecry: transform all your other minions into ones that cost (3) more, keeping their original Costs (DEEP_999t5e)
            cards.Add("DEEP_999t5", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.Where(m => m != source).ToArray())
                    {
                        int original = m.Card.Cost;
                        var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == original + 3));
                        if (pick == null) continue;
                        var changed = Generic.ChangeEntityBlock(controller, m, pick, true);
                        if (changed != null) Enchant(game, "DEEP_999t5e", source, changed, original);
                    }
                })
            }));
            cards.Add("DEEP_999t5e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } }));
            // WW_001t SPELL 1 (Common): Rock: deal 3 damage (the Lost City's own row and script, Rockskipper)
            // WW_001t11 LOCATION 3 (Epic): Ogrefist Boulder: set a minion's stats to 6/7 (WW_001t11e)
            cards.Add("WW_001t11", new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.Minion,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        if (target is Minion m) Enchant(game, "WW_001t11e", source, m);
                    })
                }
            }) { Configure = card => card.Implemented = true });
            cards.Add("WW_001t11e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(6), Effects.SetMaxHealth(7)) }));
            // WW_001t12 SPELL 3 (Epic): Collapse!: deal 3 damage to all enemies
            cards.Add("WW_001t12", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var e in LivingEnemies(controller)) Dmg(source, e, 3);
                })
            }));
            // WW_001t13 MINION 3/3/7 (Epic): Taunt, Reborn, Elusive (the row)
            cards.Add("WW_001t13", new CardDef());
            // WW_001t14 / t3 / t9 SPELL (Epic 3, Common 1, Rare 2): discover a 5- / 2- / 3-Cost card; it costs (0) (WW_001t14e)
            cards.Add("WW_001t14", FreeDiscover(5));
            cards.Add("WW_001t3", FreeDiscover(2));
            cards.Add("WW_001t9", FreeDiscover(3));
            cards.Add("WW_001t14e", CostsZero());
            // WW_001t16 MINION 2/2/4 (Rare): Taunt. Deathrattle: summon a random 2-Cost minion
            cards.Add("WW_001t16", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 2));
                    if (pick != null) Summon(game, controller, source, pick.Id, SummonSide.DEATHRATTLE);
                })
            }));
            // WW_001t17 MINION 3/4/3 (Epic): Rush, Divine Shield, Lifesteal (the row)
            cards.Add("WW_001t17", new CardDef());
            // WW_001t18 SPELL 1 (Common): get two Coins
            cards.Add("WW_001t18", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    AddCardToHand(controller, Cards.FromId("GAME_005"));
                    AddCardToHand(controller, Cards.FromId("GAME_005"));
                })
            }));
            // WW_001t2 SPELL 1 (Common): restore 3 Health. Draw a card
            cards.Add("WW_001t2", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Heal(source, c, 3);
                    Generic.Draw(controller);
                })
            }));
            // WW_001t4 MINION 1/2/3 (Common): Rush (the row)
            cards.Add("WW_001t4", new CardDef());
            // WW_001t5 SPELL 2 (Rare): deal 3 damage to a minion and the enemy hero
            cards.Add("WW_001t5", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m) Dmg(source, m, 3);
                    Dmg(source, controller.Opponent.Hero, 3);
                })
            }));
            // WW_001t7 MINION 2/2/2 (Rare): Battlecry: return an enemy minion to its owner's hand
            cards.Add("WW_001t7", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m && !Dead(m)) Do(new ReturnHandTask(EntityType.TARGET), game, controller, source, m);
                })
            }));
            // WW_001t8 SPELL 2 (Rare): give a minion and its neighbors +1/+2 (WW_001t8e)
            cards.Add("WW_001t8", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    var all = Neighbours(m).Concat(new[] { m }).ToArray();
                    foreach (var x in all) Enchant(game, "WW_001t8e", source, x);
                })
            }));
            cards.Add("WW_001t8e", Stats(1, 2));
            // WW_001t23 MINION 4/5/5 (Rogue, Legendary): Battlecry: get 4 random spells; they cost (1) less for each time you've Excavated (not below 1) (WW_001t23e)
            cards.Add("WW_001t23", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int times = ExcavateRules.Times(controller);
                    var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, c => true);
                    for (int i = 0; i < 4; i++)
                    {
                        var spell = AddRandomToHand(game, controller, source, pool);
                        if (spell != null && spell.Cost > 1) Enchant(game, "WW_001t23e", source, spell, Math.Max(1, spell.Cost - times));
                    }
                })
            }));
            cards.Add("WW_001t23e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } }));
            // WW_001t24 MINION 4/5/5 (Mage, Legendary): Battlecry: get a random Titan. It costs (1)
            cards.Add("WW_001t24", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    // a Titan can't be generated at random, but this effect gives one: the pool is the Titan cards themselves (TitanRules.Pool, wave 5 H7)
                    var titan = AddRandomToHand(game, controller, source, TitanRules.Pool(source));
                    if (titan != null) Enchant(game, "AV_147e", source, titan);
                })
            }));
            // WW_001t25 MINION 4/5/5 (Warlock, Legendary): Battlecry: your hero steals 10 Health from the enemy hero (WW_001t25e / WW_001t25e2)
            cards.Add("WW_001t25", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, "WW_001t25e", source, controller.Opponent.Hero);
                    Enchant(game, "WW_001t25e2", source, controller.Hero);
                })
            }));
            cards.Add("WW_001t25e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(-10)) }));
            cards.Add("WW_001t25e2", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(10)) }));
            // WW_001t26 MINION 4/5/5 (Death Knight, Legendary): Battlecry: resurrect your highest Cost minion; give it +2/+2, Reborn and Lifesteal (WW_001t26e)
            cards.Add("WW_001t26", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var dead = DiedThisGame(game, controller);
                    if (dead.Count == 0) return;
                    int top = dead.Max(c => c.Cost);
                    var pick = PickOne(game, dead.Where(c => c.Cost == top).ToList());
                    var minion = Summon(game, controller, source, pick.Id, SummonSide.RIGHT);
                    if (minion != null) Enchant(game, "WW_001t26e", source, minion);
                })
            }));
            cards.Add("WW_001t26e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2), new Effect(GameTag.REBORN, EffectOperator.SET, 1), Effects.Lifesteal) }));
            // WW_001t27 MINION 4/5/5 (Warrior, Legendary): Battlecry: discover two 8-Cost minions; summon them
            cards.Add("WW_001t27", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => OxDiscover(game, controller, source, 2))
            }));

            // ---- the Excavate cards
            // DEEP_007 MINION 3/2/? (Paladin/Shaman, Murloc, Legendary): Battlecry: if you've Excavated twice, transform all enemy minions into 1/1 Murlocs
            cards.Add("DEEP_007", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!ExcavateRules.Twice(controller)) return;
                    var murloc = Cards.FromId("EX1_506a");
                    foreach (var m in controller.Opponent.BoardZone.ToArray()) Generic.ChangeEntityBlock(controller, m, murloc, true);
                })
            }));
            // DEEP_009 SPELL 4 (Shaman): deal 8 damage to a minion. Excavate a treasure
            cards.Add("DEEP_009", Excavating((game, controller, source, target) => { if (target is Minion m) Dmg(source, m, 8); }, MinionTarget));
            // DEEP_018 SPELL 2 (Paladin/Shaman): give a minion Divine Shield. Excavate a treasure
            cards.Add("DEEP_018", Excavating((game, controller, source, target) => { if (target is Minion m) m.HasDivineShield = true; }, MinionTarget));
            // DEEP_033 MINION 4/3/? (Paladin, Beast, Rare): Battlecry: gain two random Bonus Effects. Excavate a treasure
            cards.Add("DEEP_033", Excavating((game, controller, source, target) => { if (source is Minion m) BonusEffects.GiveRandom(m, (IPlayable)source, 2); }));
            // WW_001 MINION 2/1/? (Neutral): Battlecry: Excavate a treasure
            cards.Add("WW_001", Excavating());
            // WW_002 MINION 5/6/? (Neutral, Mech, Rare): Rush. Battlecry: Excavate a treasure
            cards.Add("WW_002", Excavating());
            // WW_003 MINION 3 (Neutral, Rare): your Excavate, Quickdraw, Tradeable and Legendary cards cost (1) less (WW_003e)
            cards.Add("WW_003", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
                {
                    Condition = new SelfCondition(me => me.Card[(GameTag)3114] == 1 || me.Card[(GameTag)2905] == 1
                        || me.Card[GameTag.TRADEABLE] == 1 || me.Card.Rarity == Rarity.LEGENDARY)
                }
            }));
            cards.Add("WW_003e", CostsLess(1));
            // WW_009 SPELL 2 (Mage): freeze an enemy. Excavate a treasure
            cards.Add("WW_009", Excavating((game, controller, source, target) => { if (target is ICharacter c) c.IsFrozen = true; },
                Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_ENEMY_TARGET)));
            // WW_322 MINION 4/3/? (Death Knight, Naga, Rare): Battlecry: Excavate a treasure. It costs (0)
            cards.Add("WW_322", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var treasure = ExcavateRules.Excavate(game, controller, source);
                    if (treasure != null) Enchant(game, "WW_001t14e", source, treasure);
                })
            }));
            // WW_324 MINION 2/2/? (Death Knight, Naga, Rare): Deathrattle: the next time you Excavate, resummon this (WW_324e)
            cards.Add("WW_324", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, ExcavateRules.PileEnchantmentId, source, controller);
                    controller[ExcavateRules.PilePending]++;
                })
            }));
            cards.Add("WW_324e", Plain());
            // WW_334 SPELL 3 (Warrior): gain 6 Armor. Excavate a treasure
            cards.Add("WW_334", Excavating((game, controller, source, target) => Do(new ArmorTask(6), game, controller, source)));
            // WW_349 MINION 4/7 (Warrior, Epic): Battlecry: start a Brawl! If you've Excavated twice, this always wins
            cards.Add("WW_349", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var all = game.Minions.Where(m => !Dead(m)).ToList();
                    if (all.Count < 2) return;
                    var winner = ExcavateRules.Twice(controller) && source is Minion me ? me : PickOne(game, all);
                    foreach (var m in all.Where(m => m != winner).ToArray()) m.Destroy();
                })
            }));
            // WW_352 SPELL 3 (Death Knight): deal 3 damage. Excavate a treasure
            cards.Add("WW_352", Excavating((game, controller, source, target) => { if (target is ICharacter c) Dmg(source, c, 3); }, AnyTarget));
            // WW_356 MINION 7/7 (Death Knight, Naga, Epic): Taunt. Battlecry: if you've Excavated twice, your next card this turn costs (7) less (WW_356e)
            cards.Add("WW_356", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (ExcavateRules.Twice(controller)) TurnEffect(game, source, controller, "WW_356e"); })
            }));
            cards.Add("WW_356e", NextCostsLess(7, p => true));
            // WW_375 MINION 4/16/16 (Warrior, Beast, Legendary): Rush, Taunt. Dormant for 6 turns; each Excavate awakens it 2 turns sooner
            cards.Add("WW_375", new CardDef { Configure = card => card.Dormant = new DormantDefinition(6, "WW_375e") });
            cards.Add("WW_375e", new CardDef { Configure = card => card.Power = new Power() });
            // WW_378 SPELL 1 (Warlock, Epic): deal 1 damage to a minion. If it dies, Excavate a treasure
            cards.Add("WW_378", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Dmg(source, m, 1);
                    if (Dead(m)) Excavate(game, controller, source);
                })
            }));
            // WW_380 SPELL 2 (Warrior, Rare): destroy a damaged enemy minion. Excavate a treasure
            cards.Add("WW_380", Excavating((game, controller, source, target) => { if (target is Minion m && !Dead(m)) m.Destroy(); },
                Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET, PlayReq.REQ_DAMAGED_TARGET)));
            // WW_412 WEAPON 1/1/3 (Rogue): Deathrattle: Excavate a treasure
            cards.Add("WW_412", new CardDef(new Power { DeathrattleTask = Cust((game, controller, source, target) => Excavate(game, controller, source)) }));
            // WW_413 MINION 3/4/3 (Rogue, Rare): Battlecry: if you've Excavated twice, destroy an enemy minion
            cards.Add("WW_413", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (ExcavateRules.Twice(controller) && target is Minion m && !Dead(m)) m.Destroy();
                })
            }) { Configure = TargetsWhen(c => ExcavateRules.Twice(c)) });
            // WW_417 MINION 4/4/3 (Rogue, Mech, Legendary): Battlecry, Quickdraw and Deathrattle: Excavate a treasure
            cards.Add("WW_417", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Excavate(game, controller, source);
                    if (QuickdrawRules.Active(source)) Excavate(game, controller, source);
                }),
                DeathrattleTask = Cust((game, controller, source, target) => Excavate(game, controller, source))
            }));
            // WW_426 MINION 6/4/? (Mage, Rare): Battlecry: Excavate a treasure. For each card in your hand, deal 1 damage to a random enemy
            cards.Add("WW_426", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Excavate(game, controller, source);
                    int n = controller.HandZone.Count;
                    for (int i = 0; i < n && game.State != State.COMPLETE; i++) DamageRandomEnemy(game, controller, source, 1, false);
                })
            }));
            // WW_432 MINION 4/3/? (Mage, Epic): Battlecry: if you've Excavated twice, cast two random Mage Secrets
            cards.Add("WW_432", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!ExcavateRules.Twice(controller)) return;
                    for (int i = 0; i < 2; i++) CastRandom(game, controller, source, c => c.IsSecret && c.Class == CardClass.MAGE);
                })
            }));
            // WW_437 MINION 7/4/? (Warlock, Legendary): Battlecry: if you've Excavated twice, summon six 3/3 Tram Cars with Rush
            cards.Add("WW_437", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!ExcavateRules.Twice(controller)) return;
                    for (int i = 0; i < 6 && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "WW_437t", SummonSide.RIGHT);
                })
            }));
            cards.Add("WW_437t", new CardDef());
            // WW_442 MINION 4/4/? (Warlock, Demon, Rare): Taunt. Deathrattle: Excavate a treasure
            cards.Add("WW_442", new CardDef(new Power { DeathrattleTask = Cust((game, controller, source, target) => Excavate(game, controller, source)) }));
        }

        private static CardDef CostsZero() => new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) });
    }
}
