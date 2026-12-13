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
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M12, part C: the JAM_ cards of Festival of Legends.</summary>
    public static class Wave4M12CCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // JAM_001 MINION 1/1/1 (Mage): at the end of your turn, draw a Secret
            cards.Add("JAM_001", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) => DrawWhere(game, controller, p => p.Card.IsSecret))
                }
            }));
            // JAM_003 SPELL 2 (Hunter): Secret: when your opponent ends their turn with no Mana, summon a random 3-Cost minion
            cards.Add("JAM_003", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    Condition = new SelfCondition(me => me.Game.CurrentPlayer != me.Controller && me.Controller.Opponent.RemainingMana == 0),
                    SingleTask = ComplexTask.Secret(Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 3));
                        if (pick != null) Summon(game, controller, source, pick.Id, SummonSide.SPELL);
                    }))
                }
            }));
            // JAM_004 MINION 3/6/6 (Hunter, Naga): Lifesteal, Rush; also damages the minions next to whomever it attacks
            cards.Add("JAM_004", new CardDef() { Configure = card => card.Tags[CombatRules.Cleave] = 1 });
            // JAM_008 SPELL 2 (Death Knight): destroy your Undead, then resummon them
            cards.Add("JAM_008", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var undead = controller.BoardZone.Where(m => m.Card.IsRace(Race.UNDEAD) && !m.ToBeDestroyed).ToList();
                    if (undead.Count == 0) return;
                    var ids = undead.Select(m => m.Card.Id).ToList();
                    foreach (var m in undead) m.Destroy();
                    game.DeathProcessingAndAuraUpdate();
                    foreach (string id in ids) if (!controller.BoardZone.IsFull && game.State != State.COMPLETE) Summon(game, controller, source, id, SummonSide.SPELL);
                })
            }));
            // JAM_009 LOCATION 2 (Paladin): give your minions Rush (JAM_009e)
            cards.Add("JAM_009", LocationNoTarget((game, controller, source, target) =>
                EnchantAll(game, "JAM_009e", source, controller.BoardZone.Cast<IPlayable>())));
            cards.Add("JAM_009e", new CardDef(new Power { Enchant = new Enchant(Effects.Rush) }));
            // JAM_011 WEAPON 6/3 (Shaman): Windfury; whenever your hero attacks a minion, set its stats to 3/3 (JAM_011e)
            cards.Add("JAM_011", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventTarget is Minion),
                    SingleTask = Cust((game, controller, source, target) => Enchant(game, "JAM_011e", source, game.CurrentEventData.EventTarget))
                }
            }));
            cards.Add("JAM_011e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(3)) }));
            // JAM_014 MINION 4/4/4 (Druid, Beast): Taunt; transform a friendly minion into a copy of this
            cards.Add("JAM_014", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m && m != source) new TransformTask("JAM_014", EntityType.TARGET).Process(game, controller, source, m, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            // JAM_016 MINION 7/4/7 (Demon Hunter, Demon): Taunt, Lifesteal; costs (2) less for each weapon you've equipped this game
            cards.Add("JAM_016", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => 2 * p.Controller.NumWeaponsPlayedThisGame) }));
            // JAM_019 MINION 4/3/4 (Rogue, Legendary): Rush; after your hero attacks, return this to your hand and set its Cost to (1) (JAM_019e)
            cards.Add("JAM_019", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Minion me) || me.Zone != controller.BoardZone) return;
                        Generic.ReturnToHandBlock.Invoke(controller, me);
                        if (me.Zone == controller.HandZone) Enchant(game, "JAM_019e", source, me);
                    })
                }
            }));
            cards.Add("JAM_019e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) }));
            // JAM_022 SPELL 1 (Rogue): silence a minion; Combo: also deal 2 damage to it
            cards.Add("JAM_022", new CardDef(MinionTarget, new Power
            {
                PowerTask = new SilenceTask(EntityType.TARGET),
                ComboTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    m.Silence();
                    Generic.DamageCharFunc((IPlayable)source, m, 2, true);
                })
            }));
            // JAM_023 MINION 4/3/3 (Rogue, Pirate): get a copy of the top card of your opponent's deck
            cards.Add("JAM_023", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!controller.Opponent.DeckZone.IsEmpty) AddCardToHand(controller, controller.Opponent.DeckZone.TopCard.Card);
                })
            }));
            // JAM_026 MINION 2/2/3 (Druid): Choose One: refresh your Hero Power (JAM_026a); or your next one costs (0) (JAM_026b, JAM_026e)
            cards.Add("JAM_026", new CardDef());
            cards.Add("JAM_026a", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => controller.Hero.HeroPower.IsExhausted = false) }));
            cards.Add("JAM_026b", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "JAM_026e", source, controller)) }));
            cards.Add("JAM_026e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0)) { RemoveTrigger = (TriggerType.INSPIRE, null) }
            }));
            // JAM_029 MINION 4/3/6 (Druid): take one of your opponent's empty Mana Crystals
            cards.Add("JAM_029", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var foe = controller.Opponent;
                    if (foe.BaseMana <= 0 || foe.UsedMana <= 0) return;
                    Generic.ChangeManaCrystal.Invoke(foe, -1, false);
                    Generic.ChangeManaCrystal.Invoke(controller, 1, false);
                })
            }));
            // JAM_030 MINION 15/30/15 (Warlock, Legendary): Taunt, Lifesteal; this card's Cost is equal to the amount of cards in your deck
            cards.Add("JAM_030", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => p.Controller.DeckZone.Count, EffectOperator.SET) }));
            // JAM_031 SPELL 3 (Warlock): summon a copy of a minion; each one dies after taking damage (JAM_031e)
            cards.Add("JAM_031", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    var copy = Summon(game, controller, source, m.Card.Id, SummonSide.SPELL);
                    Enchant(game, "JAM_031e", source, m);
                    if (copy != null) Enchant(game, "JAM_031e", source, copy);
                })
            }));
            cards.Add("JAM_031e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.ENCHANTMENT_TARGET,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Enchantment e && e.Target is Minion victim && !victim.ToBeDestroyed) victim.Destroy();
                    })
                }
            }));
            // JAM_032 MINION 3/3/3 (Warlock, Demon): add a random Fire Mage spell and a random Fire Warlock spell to your hand (JAM_032e names the achievement)
            cards.Add("JAM_032", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, CardClass.MAGE, IsFireCard));
                    AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, CardClass.WARLOCK, IsFireCard));
                })
            }));
            cards.Add("JAM_032e", new CardDef());
            // JAM_035 MINION 5/4/4 (class 12): discard a weapon to draw 3 cards
            cards.Add("JAM_035", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var weapon = PickOne(game, controller.HandZone.Where(p => p is Weapon).ToList());
                    if (weapon == null) return;
                    Generic.DiscardBlock.Invoke(controller, weapon);
                    for (int i = 0; i < 3 && game.State != State.COMPLETE; i++) Generic.Draw(controller);
                })
            }));
            // JAM_036 MINION 5/5/5 (class 12, Legendary): draw 5 cards; give any spells drawn to your opponent
            cards.Add("JAM_036", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 5 && game.State != State.COMPLETE; i++)
                    {
                        var drawn = Generic.Draw(controller);
                        if (drawn is Spell && drawn.Zone == controller.HandZone)
                        {
                            Generic.RemoveFromZone(controller, drawn);
                            AddCardToHand(controller.Opponent, drawn.Card);
                        }
                    }
                })
            }));
        }

    }
}
