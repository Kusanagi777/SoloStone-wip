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
using static SabberStoneCore.CardSets.Standard.Wave4M7PathCardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H4: the Frenzy cards (Actions/FrenzyRules: the card's FrenzyTask runs the first time the minion survives
    /// damage; the damage is the event number) and the Forgetful Ogres (Actions/ForgetfulRules: an Attack trigger of the minion).
    /// Comments: id, type, cost, the effect.
    /// </summary>
    public static class Wave5H4FrenzyCardsGen
    {
        private static ISimpleTask Frenzy(Action<Game, Controller, IEntity> body) => Cust((game, controller, source, target) => body(game, controller, source));

        private static void DamageOtherMinions(Game game, IEntity source, int amount)
        {
            foreach (var m in game.Minions.Where(m => m != source).ToArray()) Dmg(source, m, amount, false);
        }

        private static CardDef Ogre() => new CardDef(new Power { Trigger = ForgetfulRules.WrongTarget() });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // BAR_020 MINION 5 (Neutral): Frenzy: attack a random enemy
            cards.Add("BAR_020", new CardDef(new Power
            {
                FrenzyTask = Frenzy((game, controller, source) =>
                    AttackRandomEnemy(game, controller, source as Minion, new TaskStack { Playables = new List<IPlayable>() }))
            }));
            // BAR_021 MINION 5 (Neutral): Taunt. Frenzy: gain Armor equal to the damage taken
            cards.Add("BAR_021", new CardDef(new Power
            {
                FrenzyTask = Frenzy((game, controller, source) =>
                {
                    int taken = game.CurrentEventData?.EventNumber ?? 0;
                    if (taken > 0) Do(new ArmorTask(taken), game, controller, source);
                })
            }));
            // BAR_022 MINION 2 (Neutral): Frenzy: add a random spell from your class to your hand
            cards.Add("BAR_022", new CardDef(new Power
            {
                FrenzyTask = Frenzy((game, controller, source) =>
                    AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, controller.HeroClass, c => !c.IsUngeneratedQuest)))
            }));
            // BAR_024 MINION 2 (Neutral, Beast): Frenzy: deal 3 damage to the enemy hero
            cards.Add("BAR_024", new CardDef(new Power { FrenzyTask = Frenzy((game, controller, source) => Dmg(source, controller.Opponent.Hero, 3, false)) }));
            // BAR_025 MINION 3 (Neutral): Divine Shield. Frenzy: gain Divine Shield
            cards.Add("BAR_025", new CardDef(new Power { FrenzyTask = Frenzy((game, controller, source) => { if (source is Minion m) m.HasDivineShield = true; }) }));
            // BAR_031 MINION 1 (Hunter, Beast): Frenzy: shuffle a Sunscale Raptor into your deck with permanent +2/+1 (on top of the buffs the Raptor has)
            cards.Add("BAR_031", new CardDef(new Power
            {
                FrenzyTask = Frenzy((game, controller, source) =>
                {
                    var copy = Entity.FromCard(controller, source.Card);
                    int attack = source[GameTag.TAG_SCRIPT_DATA_NUM_1] + 2, health = source[GameTag.TAG_SCRIPT_DATA_NUM_2] + 1;
                    if (!Generic.ShuffleIntoDeck(controller, source, copy)) return;
                    copy[GameTag.TAG_SCRIPT_DATA_NUM_1] = attack;
                    copy[GameTag.TAG_SCRIPT_DATA_NUM_2] = health;
                    Enchant(game, "SCH_182e", source, copy, attack, health);
                })
            }));
            // BAR_070 MINION 4 (Neutral): Frenzy: summon another Gruntled Patron
            cards.Add("BAR_070", new CardDef(new Power { FrenzyTask = Frenzy((game, controller, source) => Summon(game, controller, source, source.Card.Id)) }));
            // BAR_071 MINION 6 (Neutral): Frenzy: destroy a random enemy minion
            cards.Add("BAR_071", new CardDef(new Power
            {
                FrenzyTask = Frenzy((game, controller, source) =>
                {
                    var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                    pick?.Destroy();
                })
            }));
            // BAR_073 MINION 5 (Neutral): Frenzy: give your other minions +2/+2
            cards.Add("BAR_073", new CardDef(new Power
            {
                FrenzyTask = Frenzy((game, controller, source) =>
                {
                    foreach (var m in controller.BoardZone.Where(m => m != source).ToArray()) Enchant(game, "BAR_073e", source, m);
                })
            }));
            cards.Add("BAR_073e", PlusPlus(2));
            // BAR_078 MINION 4 (Neutral, Legendary): Rush. Frenzy: deal damage equal to this minion's Attack to all enemy minions
            cards.Add("BAR_078", new CardDef(new Power
            {
                FrenzyTask = Frenzy((game, controller, source) =>
                {
                    int attack = ((ICharacter)source).AttackDamage;
                    foreach (var m in controller.Opponent.BoardZone.ToArray()) Dmg(source, m, attack, false);
                })
            }));
            // BAR_320 MINION 3 (Rogue, Mech): Frenzy: reduce the Cost of the cards in your hand by (1)
            cards.Add("BAR_320", new CardDef(new Power
            {
                FrenzyTask = Frenzy((game, controller, source) =>
                {
                    foreach (var p in controller.HandZone.ToArray()) Enchant(game, "BAR_320e", source, p);
                })
            }));
            cards.Add("BAR_320e", CostsLess(1));
            // BAR_334 MINION 7 (Warrior, Legendary): Battlecry: resurrect 2 friendly Frenzy minions. Deal 1 damage to all other minions
            cards.Add("BAR_334", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Resurrect(game, controller, source, c => c.Power?.FrenzyTask != null, 2);
                    DamageOtherMinions(game, source, 1);
                })
            }));
            // BAR_538 MINION 7 (Druid, Beast): Rush. Frenzy: transform into a 6/7 Kodo with Taunt
            cards.Add("BAR_538", new CardDef(new Power { FrenzyTask = new TransformTask("BAR_538t", EntityType.SOURCE) }));
            cards.Add("BAR_538t", new CardDef());
            // BAR_840 MINION 4 (Warrior): Battlecry and Frenzy: deal 1 damage to all other minions
            cards.Add("BAR_840", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DamageOtherMinions(game, source, 1)),
                FrenzyTask = Frenzy((game, controller, source) => DamageOtherMinions(game, source, 1))
            }));
            // BAR_843 MINION 1 (Warrior): Frenzy: gain +1 Attack for each damaged character (BAR_896e, script data)
            cards.Add("BAR_843", new CardDef(new Power
            {
                FrenzyTask = Frenzy((game, controller, source) =>
                {
                    int damaged = game.Minions.Count(m => m.Damage > 0) + (game.Player1.Hero.Damage > 0 ? 1 : 0) + (game.Player2.Hero.Damage > 0 ? 1 : 0);
                    if (damaged > 0) Enchant(game, "BAR_896e", source, source, damaged);
                })
            }));
            cards.Add("BAR_896e", ScriptAttack);
            // BAR_896 MINION 5 (Warrior, Pirate): Rush. Frenzy: draw a card
            cards.Add("BAR_896", new CardDef(new Power { FrenzyTask = new DrawTask() }));
            // WC_008 MINION 4 (Hunter): Frenzy: summon four 1/1 Hyenas with Rush (BAR_035t)
            cards.Add("WC_008", new CardDef(new Power
            {
                FrenzyTask = Frenzy((game, controller, source) =>
                {
                    for (int i = 0; i < 4 && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "BAR_035t");
                })
            }));
            // WC_026 MINION 6 (Warrior, Beast, Legendary): Frenzy: gain 8 Armor. Deathrattle: equip a 2/5 Turtle Spike
            cards.Add("WC_026", new CardDef(new Power
            {
                FrenzyTask = new ArmorTask(8),
                DeathrattleTask = new WeaponTask("WC_026t")
            }));
            cards.Add("WC_026t", new CardDef());

            // The Forgetful Ogres: 50% chance to attack the wrong enemy (an Attack trigger of the minion)
            // GVG_065 MINION 3 (Neutral), AT_088 MINION 6 (Neutral), DMF_068 MINION 5 (Neutral): 50% chance to attack the wrong enemy
            cards.Add("GVG_065", Ogre());
            cards.Add("AT_088", Ogre());
            cards.Add("DMF_068", Ogre());
            // GVG_066 MINION 4 (Shaman): Windfury, Overload (1). 50% chance to attack the wrong enemy
            cards.Add("GVG_066", Ogre());
            // GVG_088 MINION 5 (Rogue): Stealth. 50% chance to attack the wrong enemy
            cards.Add("GVG_088", Ogre());
            // WW_418 MINION 3 (Neutral): Rush. 50% chance to attack the wrong enemy
            cards.Add("WW_418", Ogre());
            // WW_419 MINION 4 (Neutral): Rush. 50% chance to give your hero +3 Attack this turn instead of attacking (WW_419e)
            cards.Add("WW_419", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Minion me) || !ForgetfulRules.Coin(game)) return;
                        Enchant(game, "WW_419e", source, controller.Hero);
                        ForgetfulRules.CancelAttack(me);
                    })
                }
            }));
            cards.Add("WW_419e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) }));
            // WW_420 MINION 5 (Neutral): Rush. Whenever this attacks, gain Divine Shield (50% chance to gain Lifesteal instead)
            cards.Add("WW_420", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Minion me)) return;
                        if (ForgetfulRules.Coin(game)) Do(new SetGameTagTask(GameTag.LIFESTEAL, 1, EntityType.SOURCE), game, controller, source);
                        else me.HasDivineShield = true;
                    })
                }
            }));
        }
    }
}
