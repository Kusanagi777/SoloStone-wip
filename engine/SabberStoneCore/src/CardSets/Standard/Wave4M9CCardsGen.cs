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
using static SabberStoneCore.CardSets.Standard.Wave4M6CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M8CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M9: the TSC_ cards of Voyage to the Sunken City, part C (TSC_649 to TSC_959): the Sunken cards and the rest.</summary>
    public static class Wave4M9CCardsGen
    {
        private static bool IsMech(IPlayable p) => p is Minion m && m.IsRace(Race.MECHANICAL);
        private static bool IsMurloc(IPlayable p) => p is Minion m && m.IsRace(Race.MURLOC);
        private static bool IsNaga(IPlayable p) => p is Minion m && m.IsRace(Race.NAGA);
        private static bool IsSwarmer(IPlayable p) => p.Card.Id.StartsWith("TSC_638");

        private static List<Minion> LivingEnemyMinions(Controller controller) => controller.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable && m.Health > 0).ToList();

        /// <summary>Refreshes up to <paramref name="n"/> empty Mana Crystals.</summary>
        private static void Refresh(Controller controller, int n) => controller.UsedMana -= Math.Min(Math.Max(0, n), controller.UsedMana);

        private static int SpellsCastThisTurn(Game game, Controller controller) =>
            game.HistoryFacts.Query.Casts().Count(f => f.ControllerId == controller.Id && f.Turn == game.Turn
                && f.CasterKind == HistoryCastKind.Player && f.Outcome == HistoryCastOutcome.Completed);

        /// <summary>Mana worth of spells played since the minion entered the board (the Dormant condition of Dozing Kelpkeeper).</summary>
        private static int SpellManaSinceSummoned(IPlayable me)
        {
            var q = me.Game.HistoryFacts.Query;
            long since = q.Summons().LastOrDefault(f => f.EntityId == me.Id)?.Sequence ?? 0;
            return q.Plays().Where(f => f.ControllerId == me.Controller.Id && f.Sequence > since && f.CardType == CardType.SPELL).Sum(f => f.PaidCost);
        }

        /// <summary>The secret that copies a dying friendly minion as Dormant for one turn (Emergency Maneuvers).</summary>
        private static CardDef Maneuvers(int copies) => new CardDef(new Power
        {
            Trigger = new Trigger(TriggerType.DEATH)
            {
                TriggerSource = TriggerSource.MINIONS,
                RemoveAfterTriggered = true,
                SingleTask = ComplexTask.Secret(Cust((game, controller, source, target) =>
                {
                    if (target == null) return;
                    for (int i = 0; i < copies && !controller.BoardZone.IsFull; i++)
                    {
                        var copy = Summon(game, controller, source, target.Card.Id, SummonSide.SPELL);
                        if (copy != null) DormantRules.Make(copy, 1, "BT_737e", source);
                    }
                }))
            }
        });

        /// <summary>Take the card from the opponent: a new copy goes to your hand, the original leaves their zone.</summary>
        private static void TakeCard(Game game, Controller controller, IPlayable card)
        {
            var foe = card.Controller;
            var zone = card.Zone;
            zone.Remove(card);
            foe.GraveyardZone.Add(card);
            if (!controller.HandZone.IsFull) Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, card.Card));
        }

        private static CardDef SunkenSummon(string id) => new CardDef(new Power { PowerTask = BottomTask(id) });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // TSC_641 MINION 5/?/5 (Neutral, Naga, Legendary): Battlecry: with three spells cast while holding this, choose an Ancient Relic
            cards.Add("TSC_641", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!ThreeCasts((IPlayable)source)) return;
                    var relics = new[] { "TSC_641ta", "TSC_641tb", "TSC_641tc", "TSC_641td" }.Select(Cards.FromId).ToArray();
                    DiscoverToHand(game, controller, source, relics, discover: false); // "choose", not a Discover (the row has no DISCOVER tag)
                })
            }) { Configure = HeldRule(ThreeCasts) });
            // TSC_641ta SPELL (Neutral, Legendary): in the hand, after you cast a spell, this becomes a copy of it that costs (1) (TSC_641tde... reused as the cost row)
            cards.Add("TSC_641ta", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target == null || !(source is IPlayable me) || me.Zone != controller.HandZone || target.Id == me.Id) return;
                        var changed = Generic.ChangeEntityBlock(controller, me, target.Card, true);
                        if (changed != null) Enchant(game, "TSC_641tde", source, changed);
                    })
                }
            }));
            cards.Add("TSC_641tae", new CardDef());
            // TSC_641tb SPELL 3: add a random Colossal minion to your hand; it costs (1) (TSC_641tde)
            cards.Add("TSC_641tb", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var added = AddRandomToHand(game, controller, source, ColossalPool(source));
                    if (added != null) Enchant(game, "TSC_641tde", source, added);
                })
            }));
            // TSC_641tc WEAPON 2: after you cast a spell, deal 2 damage to the enemy hero and lose 1 Durability
            cards.Add("TSC_641tc", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        Dmg(source, controller.Opponent.Hero, 2, false);
                        LoseDurability(game, controller, source);
                    })
                }
            }));
            // TSC_641td SPELL 1: shuffle 5 random spells into your deck, set their Cost to (1) (TSC_641tde), draw two cards
            cards.Add("TSC_641td", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, c => true);
                    for (int i = 0; i < 5 && pool.Length > 0; i++)
                        controller.DeckZone.AddGenerated(PickOne(game, pool), source, -1, true, false, p => Enchant(game, "TSC_641tde", source, p));
                    Generic.Draw(controller);
                    Generic.Draw(controller);
                })
            }));
            cards.Add("TSC_641tde", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) }));
            // TSC_649 MINION 4/?/5 (Neutral, Legendary): Battlecry: choose a friendly Mech; summon a copy of it with Rush, Windfury and Divine Shield
            var minionMech = Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET, PlayReq.REQ_TARGET_WITH_RACE);
            minionMech[PlayReq.REQ_TARGET_WITH_RACE] = (int)Race.MECHANICAL;
            cards.Add("TSC_649", new CardDef(minionMech, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion original) || controller.BoardZone.IsFull) return;
                    var local = new TaskStack { Playables = new List<IPlayable>() };
                    new SummonCopyTask(EntityType.TARGET, false, true, SummonSide.RIGHT).Process(game, controller, source, original, local);
                    var copy = local.Playables.LastOrDefault();
                    if (copy != null) Enchant(game, "TSC_649e2", source, copy);
                })
            }));
            cards.Add("TSC_649e2", new CardDef(new Power { Enchant = new Enchant(Effects.Rush, Effects.Windfury, new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1)) }));
            // TSC_651 SPELL 3 (Druid): 4 damage to a minion; with a Naga played while holding this, also give your hero +4 Attack this turn
            cards.Add("TSC_651", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Dmg(source, target as ICharacter, 4);
                    if (NagaWhileHolding((IPlayable)source)) TurnEffect(game, source, controller.Hero, "TSC_651e");
                })
            }) { Configure = HeldRule(NagaWhileHolding) });
            cards.Add("TSC_651e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4)) }));
            // TSC_652 MINION 5/?/6 (Druid, Naga): Battlecry: refresh empty Mana Crystals equal to the Cost of the highest Cost spell in your hand
            cards.Add("TSC_652", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var spells = controller.HandZone.Where(p => p is Spell).ToList();
                    if (spells.Count > 0) Refresh(controller, spells.Max(s => s.Cost));
                })
            }));
            // TSC_653 MINION 1/?/2 (Druid, Beast): Deathrattle: add a Bottomfeeder to the bottom of your deck with permanent +2/+2
            cards.Add("TSC_653", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                    controller.DeckZone.AddGenerated(Cards.FromId("TSC_653"), source, 0, false, false, p =>
                    {
                        Effects.Attack_N(2).ApplyTo(p);
                        Effects.Health_N(2).ApplyTo(p);
                    }))
            }));
            // TSC_657 MINION 4/?/1 (Druid, Naga): Rush. Starts Dormant; awakens after you've cast 5 Mana worth of spells
            cards.Add("TSC_657", new CardDef { Configure = card => card.Dormant = new DormantDefinition(null, "TSC_657e",
                awakenCondition: new SelfCondition(me => SpellManaSinceSummoned(me) >= 5)) });
            cards.Add("TSC_657e", new CardDef { Configure = card => card.Power = new Power() });
            // TSC_658 MINION 4/?/7 (Druid, Naga, Legendary): Battlecry: for each spell you've cast while holding this, summon a minion of that spell's Cost
            cards.Add("TSC_658", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var spell in HeldCasts((IPlayable)source))
                    {
                        if (controller.BoardZone.IsFull) break;
                        var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == spell.Cost);
                        if (pool.Length > 0) Summon(game, controller, source, PickOne(game, pool).Id);
                    }
                })
            }));
            // TSC_659 MINION 8/?/9 (Warrior, Beast): Battlecry: attack three different random enemies
            cards.Add("TSC_659", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion me)) return;
                    var attacked = new HashSet<int>();
                    for (int i = 0; i < 3; i++)
                    {
                        if (me.ToBeDestroyed || me.Health <= 0 || me.Zone != controller.BoardZone) break;
                        var pick = PickOne(game, LivingEnemies(controller).Where(e => !attacked.Contains(e.Id)).ToList());
                        if (pick == null) break;
                        attacked.Add(pick.Id);
                        AttackWith(game, controller, me, pick);
                    }
                })
            }));
            // TSC_702 SPELL 5 (Priest): draw 2 minions; swap their Health
            cards.Add("TSC_702", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var a = DrawWhere(game, controller, p => p is Minion) as Minion;
                    var b = DrawWhere(game, controller, p => p is Minion) as Minion;
                    if (a == null || b == null) return;
                    int ha = a.Health, hb = b.Health;
                    Effects.SetMaxHealth(hb).ApplyTo(a);
                    Effects.SetMaxHealth(ha).ApplyTo(b);
                })
            }));
            cards.Add("TSC_702e", new CardDef());
            // TSC_772 SPELL 1 (Shaman): Discover a Fire, Frost or Nature spell; put a 'Sunken Scroll' on the bottom of your deck
            cards.Add("TSC_772", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    DiscoverToHand(game, controller, source, Offer(game, HeroPool(source, controller, CardType.SPELL, c => IsFireCard(c) || IsFrost(c) || IsNatureCard(c))));
                    AddToBottom(game, controller, source, "TSC_772t");
                })
            }));
            // TSC_772t SPELL 1 (Shaman): add a Fire, Frost and Nature spell from your class to your hand
            cards.Add("TSC_772t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (Func<Card, bool> kind in new Func<Card, bool>[] { IsFireCard, IsFrost, IsNatureCard })
                        AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, controller.HeroClass, c => kind(c) && c.Class == controller.HeroClass));
                })
            }));
            // TSC_775 SPELL 4 (Priest): silence a minion and summon a copy of it; put a 'Sunken Ritual' on the bottom of your deck
            cards.Add("TSC_775", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    SilenceAndCopy(game, controller, source, target as Minion, 1);
                    AddToBottom(game, controller, source, "TSC_775t");
                })
            }));
            cards.Add("TSC_775t", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => SilenceAndCopy(game, controller, source, target as Minion, 2))
            }));
            // TSC_776 MINION 3/?/3 (Mage, Mech): Battlecry: put a 'Sunken Sweeper' on the bottom of your deck
            cards.Add("TSC_776", SunkenSummon("TSC_776t"));
            // TSC_776t MINION 3/?/3 (Mage, Mech): Battlecry: add 3 random Mechs to your hand; they cost (1) less
            cards.Add("TSC_776t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.MECHANICAL));
                    for (int i = 0; i < 3; i++)
                    {
                        var added = AddRandomToHand(game, controller, source, pool);
                        if (added != null) Enchant(game, "TSC_055e", source, added);
                    }
                })
            }));
            // TSC_823 MINION 3/?/2 (Neutral, Naga): Battlecry: the next spell you play costs (1) less (TSC_823e)
            cards.Add("TSC_823", new CardDef(new Power { PowerTask = new AddEnchantmentTask("TSC_823e", EntityType.CONTROLLER) }));
            cards.Add("TSC_823e", Wave4M6AlteracBCardsGen.NextCardCostsLess(1, e => e is Spell));
            // TSC_826 MINION 3/?/3 (Neutral, Naga): Battlecry: with a spell cast while holding this, draw a Naga
            cards.Add("TSC_826", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (AnyCast((IPlayable)source)) DrawWhere(game, controller, IsNaga); })
            }) { Configure = HeldRule(AnyCast) });
            // TSC_827 MINION 1/?/2 (Neutral, Naga): after you cast a spell, gain +1 Attack until your next turn (TSC_827e)
            cards.Add("TSC_827", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new AddEnchantmentTask("TSC_827e", EntityType.SOURCE)
                }
            }));
            cards.Add("TSC_827e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1)),
                Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = RemoveEnchantmentTask.Task }
            }));
            // TSC_828 MINION 1/?/1 (Priest, Naga, Legendary): Battlecry: refresh an empty Mana Crystal for each spell you've cast this turn
            cards.Add("TSC_828", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Refresh(controller, SpellsCastThisTurn(game, controller)))
            }));
            // TSC_829 MINION 8/?/8 (Neutral, Naga): costs (1) less for each Mana you've spent on spells this game
            cards.Add("TSC_829", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => ManaSpentOn(p.Controller, c => true)) })
                { Configure = card => card.ConsumesHistory = true });
            // TSC_908 MINION 1/?/1 (Neutral, Murloc, Legendary): Battlecry: swap your hand with the bottom of your deck
            cards.Add("TSC_908", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var hand = controller.HandZone.ToList();
                    var all = controller.DeckZone.ToList();
                    var bottom = all.Take(hand.Count).ToList();
                    foreach (var card in hand) { controller.HandZone.Remove(card); controller.DeckZone.Add(card, 0); }
                    foreach (var card in bottom) { controller.DeckZone.Remove(card); Generic.AddHandPhase.Invoke(controller, card); }
                })
            }));
            // TSC_912 SPELL 5 (Rogue): summon two 3/3 Pirates with Stealth (TSC_912t3); put a 'Sunken Vessel' on the bottom of your deck
            cards.Add("TSC_912", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) Summon(game, controller, source, "TSC_912t3", SummonSide.SPELL);
                    AddToBottom(game, controller, source, "TSC_912t");
                })
            }));
            // TSC_912t SPELL 5: Casts When Drawn: summon two 3/3 Pirates with Stealth (TSC_912t2)
            cards.Add("TSC_912t", new CardDef(new Power
            {
                TopdeckTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) Summon(game, controller, source, "TSC_912t2", SummonSide.SPELL);
                })
            }));
            cards.Add("TSC_912t2", new CardDef());
            cards.Add("TSC_912t3", new CardDef());
            // TSC_913 WEAPON 3/?/2 (Warrior): Deathrattle: put a 'Sunken Trident' on the bottom of your deck
            cards.Add("TSC_913", new CardDef(new Power { DeathrattleTask = BottomTask("TSC_913t") }));
            // TSC_913t WEAPON 3/?/2 (Warrior): after your hero attacks, deal 2 damage to all enemy minions
            cards.Add("TSC_913t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new DamageTask(2, EntityType.OP_MINIONS)
                }
            }));
            // TSC_917 MINION 5/?/9 (Warrior, Naga): Taunt. Battlecry: with a weapon equipped, summon a 5/6 Naga with Rush
            cards.Add("TSC_917", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsWeaponEquiped, new SummonTask("TSC_917t", SummonSide.RIGHT))
            }));
            cards.Add("TSC_917t", new CardDef());
            // TSC_919 MINION 5/?/5 (Neutral): Taunt. Deathrattle: put a 'Sunken Sentinel' on the bottom of your deck
            cards.Add("TSC_919", new CardDef(new Power { DeathrattleTask = BottomTask("TSC_919t") }));
            cards.Add("TSC_919t", new CardDef());
            // TSC_922 MINION 2/?/3 (Shaman, Totem): after you summon a 1-Cost minion, give it +2/+1 (TSC_922e)
            cards.Add("TSC_922", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    Condition = new SelfCondition(me => me.Card.Cost == 1),
                    SingleTask = new AddEnchantmentTask("TSC_922e", EntityType.TARGET)
                }
            }));
            cards.Add("TSC_922e", Stats(2, 1));
            // TSC_923 SPELL 4 (Shaman): give your minions Spell Damage +1 (TSC_923e)
            cards.Add("TSC_923", new CardDef(new Power { PowerTask = new AddEnchantmentTask("TSC_923e", EntityType.MINIONS) }));
            cards.Add("TSC_923e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)) }));
            // TSC_926 MINION 2/?/3 (Neutral, Beast): Battlecry: silence ALL other minions
            cards.Add("TSC_926", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in game.Player1.BoardZone.Concat(game.Player2.BoardZone).Where(m => m.Id != source.Id).ToList()) m.Silence();
                })
            }));
            // TSC_927 SPELL 1 (Druid): give all minions in your hand +1/+1 (TSC_927e); put a 'Sunken Gardens' on the bottom of your deck
            cards.Add("TSC_927", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    EnchantAll(game, "TSC_927e", source, controller.HandZone.Where(p => p is Minion).ToList());
                    AddToBottom(game, controller, source, "TSC_927t");
                })
            }));
            cards.Add("TSC_927e", Stats(1, 1));
            // TSC_927t SPELL 1 (Druid): give +1/+1 to all minions in your hand, deck and battlefield
            cards.Add("TSC_927t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    EnchantAll(game, "TSC_927e", source, controller.HandZone.Concat(controller.DeckZone).Concat(controller.BoardZone).Where(p => p is Minion).ToList()))
            }));
            // TSC_928 MINION 1/?/3 (Neutral, Mech): after you summon another Mech, gain +1/+1 (TSC_928e)
            cards.Add("TSC_928", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    Condition = new SelfCondition(IsMech),
                    SingleTask = new AddEnchantmentTask("TSC_928e", EntityType.SOURCE)
                }
            }));
            cards.Add("TSC_928e", Stats(1, 1));
            // TSC_929 SPELL 2 (Hunter): Secret: when a friendly minion dies, summon a copy of it that is Dormant for 1 turn; TSC_929t: two copies
            cards.Add("TSC_929", Maneuvers(1));
            cards.Add("TSC_929t", Maneuvers(2));
            // TSC_932 SPELL 6 (Rogue): 3 damage to an enemy; summon a 5/5 Shark with Rush (TSC_932t)
            cards.Add("TSC_932", new CardDef(EnemyTarget9, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Dmg(source, target as ICharacter, 3);
                    Summon(game, controller, source, "TSC_932t", SummonSide.SPELL);
                })
            }));
            cards.Add("TSC_932t", new CardDef());
            // TSC_933 MINION 4/?/5 (Rogue, Pirate): Combo: put an enemy minion on the bottom of your opponent's deck
            cards.Add("TSC_933", new CardDef(Req(PlayReq.REQ_TARGET_FOR_COMBO, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                ComboTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim)) return;
                    var owner = victim.Controller;
                    if (owner.DeckZone.IsFull) return;
                    new MoveToDeck(EntityType.TARGET).Process(game, owner, source, victim, new TaskStack());
                    ToBottom(owner, victim);
                })
            }));
            // TSC_934 MINION 7/?/7 (Rogue, Pirate, Legendary): Battlecry: if you've summoned 7 other Pirates this game, plunder the enemy (choose one)
            cards.Add("TSC_934", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int pirates = game.HistoryFacts.Query.Summons().Count(f => f.ControllerId == controller.Id && f.EntityId != source.Id && f.Races.Contains(Race.PIRATE));
                    if (pirates < 7) return;
                    var options = new[] { "TSC_934t", "TSC_934t2", "TSC_934t3" }.Select(Cards.FromId).ToArray();
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.CAST, options, null);
                })
            }) { Configure = HeldRule(SevenPirates) });
            // TSC_934t SPELL: take 5 cards from your opponent's deck
            cards.Add("TSC_934t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 5; i++)
                    {
                        var pick = PickOne(game, controller.Opponent.DeckZone.ToList());
                        if (pick == null) break;
                        TakeCard(game, controller, pick);
                    }
                })
            }));
            // TSC_934t2 SPELL: take 2 cards from your opponent's hand
            cards.Add("TSC_934t2", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var pick = PickOne(game, controller.Opponent.HandZone.ToList());
                        if (pick == null) break;
                        TakeCard(game, controller, pick);
                    }
                })
            }));
            // TSC_934t3 SPELL: take control of your opponent's highest Attack minion
            cards.Add("TSC_934t3", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var minions = LivingEnemyMinions(controller);
                    if (minions.Count == 0 || controller.BoardZone.IsFull) return;
                    int top = minions.Max(m => m.AttackDamage);
                    var pick = PickOne(game, minions.Where(m => m.AttackDamage == top).ToList());
                    new ControlTask(EntityType.TARGET).Process(game, controller, source, pick, new TaskStack());
                })
            }));
            // TSC_936 MINION 4/?/6 (Rogue, Naga): Battlecry: your next spell this turn costs (0) (TSC_936e)
            cards.Add("TSC_936", new CardDef(new Power { PowerTask = new AddEnchantmentTask("TSC_936e", EntityType.CONTROLLER) }));
            cards.Add("TSC_936e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END) { EitherTurn = true, SingleTask = RemoveEnchantmentTask.Task },
                Aura = new Aura(AuraType.HAND, Effects.SetCost(0))
                {
                    Restless = true,
                    Condition = SelfCondition.IsSpell,
                    RemoveTrigger = (TriggerType.PLAY_CARD, SelfCondition.IsSpell)
                }
            }));
            // TSC_939 SPELL 2 (Warrior): destroy your weapon, then draw cards equal to its Attack
            cards.Add("TSC_939", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var weapon = controller.Hero.Weapon;
                    if (weapon == null) return;
                    int attack = weapon.AttackDamage;
                    weapon.Destroy();
                    game.DeathProcessingAndAuraUpdate();
                    for (int i = 0; i < attack; i++) Generic.Draw(controller);
                })
            }));
            // TSC_941 SPELL 2 (Warrior): gain 3 Armor; summon a 2/3 Naga with Taunt (TSC_941t)
            cards.Add("TSC_941", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    new ArmorTask(3).Process(game, controller, source, null, new TaskStack());
                    Summon(game, controller, source, "TSC_941t", SummonSide.SPELL);
                })
            }));
            cards.Add("TSC_941t", new CardDef());
            // TSC_943 MINION 5/?/5 (Warrior, Legendary): Battlecry: give all weapons in your hand, deck and battlefield +1/+1 (TSC_943e)
            cards.Add("TSC_943", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var weapons = controller.HandZone.Concat(controller.DeckZone).Where(p => p is Weapon).ToList();
                    if (controller.Hero.Weapon != null) weapons.Add(controller.Hero.Weapon);
                    EnchantAll(game, "TSC_943e", source, weapons);
                })
            }));
            cards.Add("TSC_943e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1)) }));
            // TSC_944 SPELL 2 (Warrior): replace your deck with minions that cost (5) or more; they cost (5) (TSC_944e)
            cards.Add("TSC_944", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = controller.DeckZone.Count;
                    foreach (var card in controller.DeckZone.ToList()) { controller.DeckZone.Remove(card); controller.SetasideZone.Add(card); }
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost >= 5);
                    for (int i = 0; i < n && pool.Length > 0; i++)
                        controller.DeckZone.AddGenerated(PickOne(game, pool), source, -1, true, false, p => Enchant(game, "TSC_944e", source, p));
                })
            }));
            cards.Add("TSC_944e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(5)) }));
            // TSC_945 MINION 4/?/3 (Hunter, Beast): Rush. Deathrattle: put a 'Sunken Saber' on the bottom of your deck
            cards.Add("TSC_945", new CardDef(new Power { DeathrattleTask = BottomTask("TSC_945t") }));
            // TSC_945t MINION 4/?/3 (Hunter, Beast): Rush. Deathrattle: summon a Beast from your deck
            cards.Add("TSC_945t", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                    SummonFromDeck(game, controller, source, PickOne(game, controller.DeckZone.Where(p => p is Minion m && m.IsRace(Race.BEAST)).ToList()), SummonSide.DEATHRATTLE))
            }));
            // TSC_946 SPELL 1 (Hunter): your spells this turn are Poisonous (TSC_946e on you; Character.PoisonousDamageSource reads the row)
            cards.Add("TSC_946", new CardDef(new Power { PowerTask = new AddEnchantmentTask("TSC_946e", EntityType.CONTROLLER) }));
            cards.Add("TSC_946e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END) { EitherTurn = true, SingleTask = RemoveEnchantmentTask.Task }
            }));
            cards.Add("TSC_946e2", new CardDef());
            // TSC_947 SPELL 3 (Hunter): summon two 2/2 Lionfish (TSC_947t); with a Naga played while holding this, give them +1/+1 (TSC_947e)
            cards.Add("TSC_947", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool fed = NagaWhileHolding((IPlayable)source);
                    for (int i = 0; i < 2; i++)
                    {
                        var fish = Summon(game, controller, source, "TSC_947t", SummonSide.SPELL);
                        if (fish != null && fed) Enchant(game, "TSC_947e", source, fish);
                    }
                })
            }) { Configure = HeldRule(NagaWhileHolding) });
            cards.Add("TSC_947e", Stats(1, 1));
            cards.Add("TSC_947t", new CardDef());
            // TSC_948 SPELL 2 (Mage): draw a card; with a Naga played while holding this, do it again
            cards.Add("TSC_948", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Generic.Draw(controller);
                    if (NagaWhileHolding((IPlayable)source)) Generic.Draw(controller);
                })
            }) { Configure = HeldRule(NagaWhileHolding) });
            // TSC_957 SPELL 2 (Warlock): give all Murlocs in your hand +1/+1; repeat for each Murloc you control
            cards.Add("TSC_957", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int times = 1 + controller.BoardZone.Count(IsMurloc);
                    for (int i = 0; i < times; i++) EnchantAll(game, "TSC_957e", source, controller.HandZone.Where(IsMurloc).ToList());
                })
            }));
            cards.Add("TSC_957e", Stats(1, 1));
        }

        private static void SilenceAndCopy(Game game, Controller controller, IEntity source, Minion victim, int copies)
        {
            if (victim == null) return;
            victim.Silence();
            for (int i = 0; i < copies && !controller.BoardZone.IsFull; i++)
            {
                var copy = Summon(game, controller, source, victim.Card.Id, SummonSide.SPELL);
                copy?.Silence();
            }
        }
    }
}
