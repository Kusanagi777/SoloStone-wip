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
using static SabberStoneCore.CardSets.Standard.Wave4M16CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H4: the Honorable Kill cards (Actions/HonorableKillRules: the card's HonorableKillTask runs at once when
    /// it deals exactly lethal damage to a minion on its owner's turn; the victim is the task's target). Comments: id, type,
    /// cost, the effect. Also WON_143 Infinite Amalgam (Inspire, Frenzy, Spellburst, Honorable Kill and Overkill).
    /// </summary>
    public static class Wave5H4HonorableCardsGen
    {
        private static Dictionary<PlayReq, int> AnyTarget => Req(PlayReq.REQ_TARGET_TO_PLAY);

        private static CardDef CostsMore(int n) => new CardDef(new Power { Enchant = new Enchant(Effects.AddCost(n)) });

        private static ISimpleTask Summon1Cost() => Cust((game, controller, source, target) =>
        {
            var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 1));
            if (pick != null) Summon(game, controller, source, pick.Id);
        });

        /// <summary>The 2/2 Wolf with Stealth of Direwolf Commander: the data has no row for it, so it is the Wolf token (LOOT_077t) with its stats set.</summary>
        private static void SummonWolf(Game game, Controller controller, IEntity source)
        {
            var wolf = Summon(game, controller, source, "LOOT_077t");
            if (wolf == null) return;
            wolf.AttackDamage = 2;
            wolf.Health = 2;
            wolf.HasStealth = true;
        }

        private static void SpellHonorable(Game game, Controller controller, IEntity source, ICharacter target, int amount)
        {
            if (target != null) Dmg(source, target, amount, true);
        }

        /// <summary>A hand cost aura of the enchantment on the controller that ends once a card of the filter is played (the cost grows).</summary>
        private static CardDef NextCostsMore(int amount, Func<IEntity, bool> filter) => new CardDef(new Power
        {
            Aura = new Aura(AuraType.HAND, Effects.AddCost(amount))
            {
                Restless = true,
                Condition = new SelfCondition(me => filter(me)),
                RemoveTrigger = (TriggerType.PLAY_CARD, new SelfCondition(me => filter(me)))
            }
        });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // AV_121 MINION 1 (Neutral): Honorable Kill: gain +2 Attack
            cards.Add("AV_121", new CardDef(new Power { HonorableKillTask = Cust((game, controller, source, victim) => Enchant(game, "AV_121e", source, source)) }));
            cards.Add("AV_121e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // AV_122 MINION 2 (Neutral): Divine Shield. Honorable Kill: give your other minions Divine Shield
            cards.Add("AV_122", new CardDef(new Power
            {
                HonorableKillTask = Cust((game, controller, source, victim) =>
                {
                    foreach (var m in controller.BoardZone.Where(m => m != source).ToArray()) m.HasDivineShield = true;
                })
            }));
            // AV_123 MINION 2 (Neutral): Stealth. Honorable Kill: your next Hero Power costs (0)
            cards.Add("AV_123", new CardDef(new Power { HonorableKillTask = Cust((game, controller, source, victim) => Enchant(game, "AV_123e", source, controller)) }));
            cards.Add("AV_123e", new CardDef(new Power { Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0)) { RemoveTrigger = (TriggerType.INSPIRE, null) } }));
            // AV_124 MINION 3 (Neutral): Stealth. Honorable Kill: summon a 2/2 Wolf with Stealth
            cards.Add("AV_124", new CardDef(new Power { HonorableKillTask = Cust((game, controller, source, victim) => SummonWolf(game, controller, source)) }));
            // AV_131 MINION 5 (Neutral): Battlecry: deal 3 damage. Honorable Kill: gain +3/+3
            cards.Add("AV_131", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is ICharacter c) Dmg(source, c, 3, false); }),
                HonorableKillTask = Cust((game, controller, source, victim) => Enchant(game, "AV_131e", source, source))
            }));
            cards.Add("AV_131e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) }));
            // AV_132 MINION 8 (Neutral): Rush. Honorable Kill: deal 8 damage to the enemy hero
            cards.Add("AV_132", new CardDef(new Power { HonorableKillTask = Cust((game, controller, source, victim) => Dmg(source, controller.Opponent.Hero, 8, false)) }));
            // AV_143 MINION 4 (Neutral, Legendary): Deathrattle: if this wasn't Honorably Killed, resummon Korrak
            HonorableKillRules.DeclareReader("AV_143");
            cards.Add("AV_143", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    if (!HonorableKillRules.WasHonorablyKilled(source)) Summon(game, controller, source, "AV_143");
                })
            }));
            // AV_209 WEAPON 1 (Demon Hunter): Honorable Kill: deal damage equal to your hero's Attack to the enemy hero
            cards.Add("AV_209", new CardDef(new Power { HonorableKillTask = Cust((game, controller, source, victim) => Dmg(source, controller.Opponent.Hero, controller.Hero.AttackDamage, false)) }));
            // AV_212 SPELL 2 (Mage): deal $2 damage. Honorable Kill: reduce the Cost of spells in your hand by (1)
            cards.Add("AV_212", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => SpellHonorable(game, controller, source, target as ICharacter, 2)),
                HonorableKillTask = Cust((game, controller, source, victim) =>
                {
                    foreach (var spell in controller.HandZone.Where(p => p is Spell).ToArray()) Enchant(game, "AV_212e", source, spell);
                })
            }));
            cards.Add("AV_212e", CostsLess(1));
            // AV_215 MINION 5 (Neutral? Beast): Rush. Honorable Kill: gain Windfury
            cards.Add("AV_215", new CardDef(new Power { HonorableKillTask = new SetGameTagTask(GameTag.WINDFURY, 1, EntityType.SOURCE) }));
            // AV_224 SPELL 4 (Hunter): deal $3 damage to a minion and cast a Secret from your deck. Honorable Kill: cast 2
            cards.Add("AV_224", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Dmg(source, c, 3, true);
                    int count = source[GameTag.TAG_SCRIPT_DATA_NUM_1] == 1 ? 2 : 1;
                    source[GameTag.TAG_SCRIPT_DATA_NUM_1] = 0;
                    for (int i = 0; i < count; i++) Do(ComplexTask.PutSecretFromDeck, game, controller, source);
                }),
                HonorableKillTask = Cust((game, controller, source, victim) => source[GameTag.TAG_SCRIPT_DATA_NUM_1] = 1)
            }));
            // AV_244 WEAPON 2 (Hunter): Honorable Kill: gain +1/+1
            cards.Add("AV_244", new CardDef(new Power { HonorableKillTask = Cust((game, controller, source, victim) => Enchant(game, "AV_244e", source, source)) }));
            cards.Add("AV_244e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1)) }));
            // AV_259 SPELL 2 (Shaman): deal $3 damage. Honorable Kill: your opponent's next spell costs (2) more
            cards.Add("AV_259", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => SpellHonorable(game, controller, source, target as ICharacter, 3)),
                HonorableKillTask = Cust((game, controller, source, victim) => Enchant(game, "AV_259e", controller.Opponent.Hero, controller.Opponent))
            }));
            cards.Add("AV_259e", NextCostsMore(2, me => me is Spell));
            cards.Add("AV_259e2", CostsMore(2));
            // AV_293 MINION 4 (Druid, Legendary): Rush. Your minions have "Honorable Kill: summon a 2/2 Wyvern with Rush" (AV_293e, granted by the aura)
            cards.Add("AV_293", new CardDef(new Power { Aura = new Aura(AuraType.BOARD, "AV_293e") }));
            cards.Add("AV_293e", new CardDef(new Power
            {
                Enchant = new Enchant(Array.Empty<IEffect>()),
                HonorableKillTask = Cust((game, controller, source, victim) => Summon(game, controller, source, "AV_293t"))
            }));
            cards.Add("AV_293t", new CardDef());
            // AV_313 MINION 5 (Warlock? Naga): Battlecry: deal 1 damage to all enemy minions. Honorable Kill: gain the minion's Attack
            cards.Add("AV_313", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.Opponent.BoardZone.ToArray()) Dmg(source, m, 1, false);
                }),
                HonorableKillTask = Cust((game, controller, source, victim) => { if (victim != null) Enchant(game, "AV_313e", source, source, ((ICharacter)victim).AttackDamage); })
            }));
            cards.Add("AV_313e", ScriptAttack);
            // AV_315 SPELL 3 (Priest): deal $3 damage to a minion. Honorable Kill: summon a new 3/3 copy of it
            cards.Add("AV_315", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => SpellHonorable(game, controller, source, target as ICharacter, 3)),
                HonorableKillTask = Cust((game, controller, source, victim) => { if (victim != null) SummonWith(game, controller, source, victim.Card, "AV_315e2"); })
            }));
            cards.Add("AV_315e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(3)) }));
            // AV_340 MINION 8 (Dragon): at the end of your turn, deal 2 damage to all enemies. Honorable Kill: restore #4 Health to your hero
            cards.Add("AV_340", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var e in EnemyCharacters(controller).ToArray()) Dmg(source, e, 2, false);
                    })
                },
                HonorableKillTask = Cust((game, controller, source, victim) => Heal(source, controller.Hero, 4))
            }));
            // AV_402 WEAPON 2 (Rogue): Honorable Kill: get a copy of the top card of your opponent's deck
            cards.Add("AV_402", new CardDef(new Power
            {
                HonorableKillTask = Cust((game, controller, source, victim) =>
                {
                    if (!controller.Opponent.DeckZone.IsEmpty) AddCardToHand(controller, controller.Opponent.DeckZone.TopCard.Card);
                })
            }));
            // AV_565 MINION 4 (Warrior): Rush. Honorable Kill: draw a weapon
            cards.Add("AV_565", new CardDef(new Power { HonorableKillTask = Cust((game, controller, source, victim) => DrawWhere(game, controller, p => p is Weapon)) }));
            // ONY_003 MINION 3 (Neutral): Frenzy and Honorable Kill: draw a card
            cards.Add("ONY_003", new CardDef(new Power { FrenzyTask = new DrawTask(), HonorableKillTask = new DrawTask() }));
            // ONY_010 SPELL 2 (Hunter): deal $2 damage. Honorable Kill: add a Dragonbane Shot to your hand (it costs (1) less)
            cards.Add("ONY_010", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => SpellHonorable(game, controller, source, target as ICharacter, 2)),
                HonorableKillTask = Cust((game, controller, source, victim) =>
                {
                    var copy = AddCardToHand(controller, Cards.FromId("ONY_010"));
                    if (copy != null) Enchant(game, "ONY_010e", source, copy);
                })
            }));
            cards.Add("ONY_010e", CostsLess(1));
            // ONY_014 SPELL 2 (Demon Hunter): deal $1 damage to all minions. Honorable Kill: gain +1 Attack this turn
            cards.Add("ONY_014", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in game.Minions.ToArray()) Dmg(source, m, 1, true);
                }),
                HonorableKillTask = Cust((game, controller, source, victim) => Enchant(game, "ONY_014e", source, controller.Hero))
            }));
            cards.Add("ONY_014e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            // ONY_032 SPELL 2 (Rogue): deal $3 damage. Honorable Kill: Discover a spell from another class
            cards.Add("ONY_032", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => SpellHonorable(game, controller, source, target as ICharacter, 3)),
                HonorableKillTask = Cust((game, controller, source, victim) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, CardClass.INVALID, c => OtherClassCard(controller, c)))))
            }));
            // WON_143 MINION 4 (Neutral, all types): Inspire, Frenzy, Spellburst, Honorable Kill and Overkill: summon a random 1-Cost minion
            cards.Add("WON_143", new CardDef(new Power
            {
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.INSPIRE) { TriggerSource = TriggerSource.FRIENDLY, SingleTask = Summon1Cost() },
                    SpellburstRules.Make(Summon1Cost())),
                FrenzyTask = Summon1Cost(),
                HonorableKillTask = Summon1Cost(),
                OverkillTask = Summon1Cost()
            }));
        }
    }
}
