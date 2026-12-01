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
using static SabberStoneCore.CardSets.Standard.Wave4M8CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M6CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M13, part A: the DEEP_ cards of Showdown in the Badlands.</summary>
    public static class Wave4M13ACardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Minions(cards);
            Spells(cards);
        }

        private static void Minions(Dictionary<string, CardDef> cards)
        {
            // DEEP_004 MINION 5/5/5 (Mage, Elemental): costs (1) less for each spell you've cast while holding this
            cards.Add("DEEP_004", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => HeldCasts(p).Count(c => c.Type == CardType.SPELL)) }) { Configure = UsesHistory });
            // DEEP_005 MINION 4/6 (Hunter, Elemental): Taunt, Deathrattle: summon two random Deathrattle minions that cost (3) or less
            cards.Add("DEEP_005", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) SummonRandomCost(game, controller, source, c => c.Cost <= 3 && c.Deathrattle, SummonSide.DEATHRATTLE);
                })
            }));
            // DEEP_008 MINION 0/2 (Shaman, Totem): at the end of your turn, gain 2 Armor and draw a card
            cards.Add("DEEP_008", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        controller.Hero.GainArmor((IPlayable)source, 2);
                        Generic.Draw(controller);
                    })
                }
            }));
            // DEEP_020 MINION 2/6 (Warrior, Legendary): if your deck started with no duplicates, your Battlecries trigger twice for the rest of the game (DEEP_020e on you)
            cards.Add("DEEP_020", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsNoDupeInDeck, Cust((game, controller, source, target) => Enchant(game, "DEEP_020e", source, controller)))
            }));
            cards.Add("DEEP_020e", new CardDef(new Power { Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.EXTRA_BATTLECRIES_BASE, EffectOperator.SET, 1)) }));
            // DEEP_023 MINION 2/? (Priest, Elemental): Stealth; at the end of your turn, restore 2 Health to all friendly characters
            cards.Add("DEEP_023", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var ch in FriendlyCharacters(controller)) ch.TakeHeal((IPlayable)source, 2);
                    })
                }
            }));
            // DEEP_035 MINION 4/? (class 12, Elemental): Deathrattle: give each of your minions a random Bonus Effect
            cards.Add("DEEP_035", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.ToArray()) if (m != source && !m.ToBeDestroyed) BonusEffects.GiveRandom(m, (IPlayable)source, 1);
                })
            }));
            // DEEP_036 MINION 7/7 (class 12, Elemental, Legendary): Taunt, Deathrattle: double the stats of all Elementals in your hand and deck (DEEP_036e, script stats)
            cards.Add("DEEP_036", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.Concat(controller.DeckZone).Where(x => x is Minion e && e.Card.IsRace(Race.ELEMENTAL)).ToArray())
                    {
                        var minion = (Minion)p;
                        Enchant(game, "DEEP_036e", source, minion, minion.AttackDamage, minion.Health);
                    }
                })
            }));
            cards.Add("DEEP_036e", ScriptStats);
            // DEEP_037 MINION 5/? (class 12, Legendary): if your deck started with no duplicates, discover an Elemental to summon; add the others to your hand
            var deep037 = Follow("DEEP_037", (g, c, s, chosen, d) =>
            {
                Generic.RemoveFromZone(c, chosen);
                Summon(g, c, s, chosen.Card.Id);
                foreach (var other in CardsOf(d).Where(o => !o.IsSameCardAs(chosen.Card))) AddCardToHand(c, other);
            });
            cards.Add("DEEP_037", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsNoDupeInDeck, Cust((game, controller, source, target) =>
                {
                    var offers = Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, IsElementalCard));
                    DiscoverToHand(game, controller, source, offers, deep037, AssetIds(offers));
                }))
            }));
        }

        private static void Spells(Dictionary<string, CardDef> cards)
        {
            // DEEP_010 SPELL 4 (Warrior): deal 1 damage to all minions, three times; costs (2) less if you cast a spell last turn
            cards.Add("DEEP_010", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.SpellCastLastTurn ? 2 : 0),
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray()) Generic.DamageCharFunc((IPlayable)source, m, 1, true);
                        game.DeathProcessingAndAuraUpdate();
                    }
                })
            }));
            // DEEP_011 SPELL 1 (Warrior): deal 2 damage to a minion; if it survives, give your hero +3 Attack this turn (DEEP_011e)
            cards.Add("DEEP_011", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Generic.DamageCharFunc((IPlayable)source, m, 2, true);
                    if (!Dead(m)) TurnEffect(game, source, controller.Hero, "DEEP_011e");
                })
            }));
            cards.Add("DEEP_011e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true } }));
            // DEEP_014 WEAPON 1/? (Rogue): after your hero attacks, draw a card
            cards.Add("DEEP_014", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) => Generic.Draw(controller))
                }
            }));
            // DEEP_016 WEAPON 3/? (Death Knight): Lifesteal; freezes any character damaged by your hero (Combat: Attack.cs, the weapon's Freeze tag)
            cards.Add("DEEP_016", new CardDef());
            // DEEP_021 SPELL 5 (Priest): return an enemy minion to YOUR hand
            cards.Add("DEEP_021", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m) || m.Zone?.Type != Zone.PLAY) return;
                    var card = m.Card;
                    Generic.RemoveFromZone(m.Controller, m);
                    AddCardToHand(controller, card);
                })
            }));
            // DEEP_025 SPELL 5 (Priest): choose a minion; add a copy to your hand, deck and battlefield
            cards.Add("DEEP_025", new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(new CopyTask(EntityType.TARGET, Zone.HAND), new CopyTask(EntityType.TARGET, Zone.DECK), new SummonCopyTask(EntityType.TARGET))
            }));
            // DEEP_031 SPELL 6 (Warlock): deal 6 damage; summon a random 6-Cost minion; destroy the bottom 6 cards of your deck
            cards.Add("DEEP_031", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, 6, true);
                    SummonRandomCost(game, controller, source, c => c.Cost == 6, SummonSide.SPELL);
                    foreach (var card in BottomCards(controller, 6)) DestroyCard(game, card);
                })
            }));
            // DEEP_032 SPELL 1 (Warlock): freeze a minion and its neighbors; deal damage to your hero equal to the number frozen
            cards.Add("DEEP_032", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    var zone = m.Controller.BoardZone;
                    int at = zone.ToList().IndexOf(m);
                    int frozen = 0;
                    for (int i = Math.Max(0, at - 1); i <= Math.Min(zone.Count - 1, at + 1); i++)
                    {
                        zone[i].IsFrozen = true;
                        frozen++;
                    }
                    Generic.DamageCharFunc((IPlayable)source, controller.Hero, frozen, false);
                })
            }));
        }
    }
}
