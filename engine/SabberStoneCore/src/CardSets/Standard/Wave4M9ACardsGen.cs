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
    /// <summary>Cards wave 4, batch M9: the TID_ cards of Voyage to the Sunken City.</summary>
    public static class Wave4M9ACardsGen
    {
        /// <summary>The private tag of a card of the hand that Immolate lit on fire.</summary>
        private const GameTag OnFire = (GameTag)35901;

        private static bool IsMurlocMinion(IEntity me) => me is Minion m && m.IsRace(Race.MURLOC);
        private static bool IsArcaneCard(Card c) => c.Type == CardType.SPELL && c[GameTag.SPELL_SCHOOL] == 1;

        /// <summary>A spell cast on the minion: this card draws (Myrmidon).</summary>
        private static string NazjarToken(Card spell)
        {
            switch (spell[GameTag.SPELL_SCHOOL]) { case 1: return "TID_709t"; case 2: return "TID_709t2"; case 3: return "TID_709t3"; default: return null; }
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // TID_000 MINION 2/?/3 (Druid, Elemental): at the end of your turn, with unspent Mana, +1/+2 (TID_000e)
            cards.Add("TID_000", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    Condition = new SelfCondition(me => me.Controller.RemainingMana > 0),
                    SingleTask = new AddEnchantmentTask("TID_000e", EntityType.SOURCE)
                }
            }));
            cards.Add("TID_000e", Stats(1, 2));
            // TID_001 SPELL 1 (Druid): 1 damage to an enemy, twice
            cards.Add("TID_001", new CardDef(EnemyTarget9, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) Dmg(source, target as ICharacter, 1);
                })
            }));
            // TID_002 MINION 3/?/3 (Druid, Naga): Battlecry: with a Nature spell cast while holding this, your other minions get +1/+1
            cards.Add("TID_002", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!CastWhileHolding((IPlayable)source, IsNatureCard)) return;
                    EnchantAll(game, "TID_002e", source, controller.BoardZone.Where(m => m.Id != source.Id).ToList());
                })
            }) { Configure = HeldRule(NatureHeld) });
            cards.Add("TID_002e", Stats(1, 1));
            // TID_004 MINION 3/?/3 (Shaman, Murloc): Battlecry: your next two Murlocs cost (2) less (TID_004e on you counts the two)
            cards.Add("TID_004", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Enchant(game, "TID_004e", source, controller, 2))
            }));
            cards.Add("TID_004e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) { Restless = true, Condition = new SelfCondition(IsMurlocMinion) },
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsMurlocMinion),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        int left = e[GameTag.TAG_SCRIPT_DATA_NUM_1] - 1;
                        if (left <= 0) e.Remove(); else e[GameTag.TAG_SCRIPT_DATA_NUM_1] = left;
                    })
                }
            }));
            // TID_005 SPELL 5 (Shaman): summon two 5/4 Water Revenants with Rush (TID_005t); Overload (1) is the card's tag
            cards.Add("TID_005", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) Summon(game, controller, source, "TID_005t", SummonSide.SPELL);
                })
            }));
            cards.Add("TID_005t", new CardDef());
            // TID_074 MINION 3/?/3 (Hunter, Naga): Battlecry: with three spells cast while holding this, deal 5 damage
            cards.Add("TID_074", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (ThreeCasts((IPlayable)source)) Dmg(source, target as ICharacter, 5, false);
                })
            }) { Configure = HeldRule(ThreeCasts, true) });
            // TID_077 MINION 5/?/9 (Paladin, Elemental): Taunt; costs (1) less for each Paladin card you've played this game
            cards.Add("TID_077", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.Plays().Count(f => f.ControllerId == p.Controller.Id
                    && FactCard(f) is Card c && c.Class == CardClass.PALADIN))
            }) { Configure = card => card.ConsumesHistory = true });
            // TID_078 MINION 1/?/2 (Rogue, Elemental): Battlecry: your next Deathrattle minion costs (1) less but dies when played (TID_078e on you)
            cards.Add("TID_078", new CardDef(new Power { PowerTask = new AddEnchantmentTask("TID_078e", EntityType.CONTROLLER) }));
            cards.Add("TID_078e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Restless = true, Condition = SelfCondition.IsDeathrattleMinion },
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.IsDeathrattleMinion,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Enchantment e) e.Remove();
                        if (target is Minion played && played.Zone == controller.BoardZone && !played.ToBeDestroyed) played.Destroy();
                    })
                }
            }));
            cards.Add("TID_078e2", new CardDef());
            // TID_080 MINION 1/?/2 (Rogue, Naga): Stealth; +3 Attack and Immune while attacking (the tag; the Attack through TID_080e2)
            cards.Add("TID_080", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) => TurnEffect(game, source, source, "TID_080e2"))
                }
            }));
            cards.Add("TID_080e2", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(3)),
                Trigger = new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.ENCHANTMENT_TARGET, SingleTask = RemoveEnchantmentTask.Task }
            }));
            // TID_085 MINION 3/?/3 (Priest, Naga): Battlecry: with a Holy spell cast while holding this, restore 6 Health to all friendly characters
            cards.Add("TID_085", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (CastWhileHolding((IPlayable)source, IsHolyCard9)) HealingRules.Heal((IPlayable)source, FriendlyCharacters(controller).ToArray(), 6);
                })
            }) { Configure = HeldRule(HolyHeld) });
            // TID_098 MINION 3/?/3 (Paladin, Naga): after you cast a spell on this minion, draw a card
            cards.Add("TID_098", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY_SPELL_CASTED_ON_THE_OWNER,
                    SingleTask = ComplexTask.DrawCardTask()
                }
            }));
            // TID_704 MINION 2/?/3 (Demon Hunter): after your hero attacks, draw a Fel spell
            cards.Add("TID_704", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = ComplexTask.DrawFromDeck(1, new SelfCondition(IsFel))
                }
            }));
            // TID_706 MINION 3/?/2 (Demon Hunter, Naga): Lifesteal. Battlecry: with a Fel spell cast while holding this, gain Rush
            cards.Add("TID_706", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (CastWhileHolding((IPlayable)source, IsFelCard9)) Enchant(game, "TID_706e", source, source);
                })
            }) { Configure = HeldRule(FelHeld) });
            cards.Add("TID_706e", new CardDef(new Power { Enchant = new Enchant(Effects.Rush) }));
            // TID_707 MINION 2/?/3 (Mage, Elemental): Deathrattle: add two Arcane Mage spells to your hand; they are Temporary
            cards.Add("TID_707", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, CardClass.MAGE, IsArcaneCard);
                    for (int i = 0; i < 2 && pool.Length > 0 && !controller.HandZone.IsFull; i++)
                    {
                        var spell = Entity.FromCard(controller, PickOne(game, pool));
                        TemporaryRules.Make(spell);
                        Generic.AddHandPhase.Invoke(controller, spell);
                    }
                })
            }));
            cards.Add("TID_707e", new CardDef());
            // TID_708 SPELL 3 (Mage): transform a minion into a 4/1 Jellyfish with Spell Damage +2 (TID_708t)
            cards.Add("TID_708", new CardDef(MinionTarget, new Power { PowerTask = new TransformTask("TID_708t", EntityType.TARGET) }));
            cards.Add("TID_708t", new CardDef());
            // TID_709 MINION 5/?/5 (Mage, Naga, Legendary): in the hand, after you cast a Fire, Frost or Arcane spell, this becomes the form of the school
            cards.Add("TID_709", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p is Spell && NazjarToken(p.Card) != null),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target == null || !(source is IPlayable me) || me.Zone != controller.HandZone) return;
                        string id = NazjarToken(target.Card);
                        if (id != null) Generic.ChangeEntityBlock(controller, me, Cards.FromId(id), true);
                    })
                }
            }));
            // TID_709t MINION (Mage): Battlecry: reduce the Cost of the spells in your hand by (1) (TID_709e)
            cards.Add("TID_709t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    EnchantAll(game, "TID_709e", source, controller.HandZone.Where(p => p is Spell).ToList()))
            }));
            cards.Add("TID_709e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) }));
            // TID_709t2 MINION (Mage): Battlecry: deal 5 damage to an enemy minion and 2 to its adjacent minions
            cards.Add("TID_709t2", new CardDef(OptionalEnemyMinion, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion hit)) return;
                    var next = hit.GetAdjacentMinions().ToList();
                    Dmg(source, hit, 5, false);
                    foreach (var m in next) Dmg(source, m, 2, false);
                })
            }));
            // TID_709t3 MINION (Mage): Battlecry: gain 8 Armor
            cards.Add("TID_709t3", new CardDef(new Power { PowerTask = new ArmorTask(8) }));
            // TID_710 MINION 3/?/3 (Rogue, Beast): Battlecry: give all Battlecry minions in your deck +1/+1
            cards.Add("TID_710", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    EnchantAll(game, "TID_710e", source, controller.DeckZone.Where(p => p is Minion && p.Card[GameTag.BATTLECRY] == 1).ToList()))
            }));
            cards.Add("TID_710e", Stats(1, 1));
            // TID_713 MINION 2/?/1 (Rogue, Elemental): after this minion takes exactly 1 damage, destroy it
            cards.Add("TID_713", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventNumber == 1),
                    SingleTask = Cust((game, controller, source, target) => { if (source is Minion m && !m.ToBeDestroyed) m.Destroy(); })
                }
            }));
            // TID_715 SPELL 3 (Warrior): add a random Colossal minion to both players' hands; yours costs (2) less (TID_715e)
            cards.Add("TID_715", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = ColossalPool(source);
                    var mine = AddRandomToHand(game, controller, source, pool);
                    if (mine != null) Enchant(game, "TID_715e", source, mine);
                    AddRandomToHand(game, controller.Opponent, source, pool);
                })
            }));
            cards.Add("TID_715e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) }));
            // TID_717 MINION 4/?/3 (Warlock, Naga): Battlecry: with a Shadow spell cast while holding this, steal 2 Health from a minion
            cards.Add("TID_717", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!CastWhileHolding((IPlayable)source, IsShadowCard9) || !(target is Minion victim)) return;
                    Enchant(game, "TID_717e", source, victim);
                    Enchant(game, "TID_717e2", source, source);
                })
            }) { Configure = HeldRule(ShadowHeld, true) });
            cards.Add("TID_717e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(-2)) }));
            cards.Add("TID_717e2", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) }));
            // TID_718 SPELL 4 (Warlock): light the opponent's hand on fire; in 3 of their turns the cards still in hand are destroyed
            cards.Add("TID_718", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var foe = controller.Opponent;
                    var burning = foe.HandZone.ToList();
                    if (burning.Count == 0) return;
                    foreach (var card in burning) card[OnFire] = 1;
                    Enchant(game, "TID_718e", foe.Hero, foe, 3);
                })
            }));
            cards.Add("TID_718e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        int left = e[GameTag.TAG_SCRIPT_DATA_NUM_1] - 1;
                        if (left > 0) { e[GameTag.TAG_SCRIPT_DATA_NUM_1] = left; return; }
                        foreach (var card in controller.HandZone.Where(p => p[OnFire] == 1).ToList())
                            if (!DrawReplacementRules.DestroyOffboard(card)) controller.GraveyardZone.Add(controller.HandZone.Remove(card));
                        e.Remove();
                    })
                }
            }));
            cards.Add("TID_718e2", new CardDef { Configure = card => card.Power = new Power() });
            // TID_719 MINION 7/?/5 (Warlock, Legendary): Battlecry: your opponent's cards cost Health instead of Mana next turn (TID_719e on them)
            cards.Add("TID_719", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Enchant(game, "TID_719e", controller.Opponent.Hero, controller.Opponent))
            }));
            cards.Add("TID_719e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, new Effect(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1)) { Restless = true, Condition = new SelfCondition(me => true) },
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
            }));
            // TID_920 SPELL 4 (Priest): put an enemy minion on the bottom of your deck
            cards.Add("TID_920", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim) || controller.DeckZone.IsFull) return;
                    new MoveToDeck(EntityType.TARGET).Process(game, controller, source, victim, new TaskStack());
                    ToBottom(controller, victim);
                })
            }));
            // TID_949 SPELL 9 (Paladin): summon a minion from each player's deck; repeat until either side of the battlefield is full
            cards.Add("TID_949", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var foe = controller.Opponent;
                    while (!controller.BoardZone.IsFull && !foe.BoardZone.IsFull)
                    {
                        var mine = PickOne(game, DeckMinions(controller));
                        var theirs = PickOne(game, DeckMinions(foe));
                        if (mine == null && theirs == null) break;
                        if (mine != null) SummonFromDeck(game, controller, source, mine, SummonSide.SPELL);
                        if (theirs != null && !foe.BoardZone.IsFull) SummonFromDeck(game, foe, source, theirs, SummonSide.SPELL);
                    }
                })
            }));
        }
    }
}
