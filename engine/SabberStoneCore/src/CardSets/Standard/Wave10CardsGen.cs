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
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 10 (CardSets.Client.AddedCards.Wave10): the last cards, whose behaviour the owner supplied (his notes of 2026-12-02 are
    /// the spec), each written from a template the engine already plays; the engine rules are in <see cref="Wave10Rules"/>.
    /// </summary>
    public static class Wave10CardsGen
    {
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
            cards.Add(Wave10Rules.SancBuff, new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0), Effects.Rush) { UseScriptTag = true } }));

            // ---------------------------------------------------------------------------------------- WON_144 Eyestalk of C'Thun
            // MINION 4 1/4 (Neutral): Taunt, Lifesteal. Whenever your C'Thun gains Attack or Health, this does too (wherever it is): the
            // rituals' buffs (RitualTask) and plain buffs on a C'Thun in play (Generic.AddEnchantmentBlock), Wave10Rules.EyestalksGain
            cards.Add(Wave10Rules.Eyestalk, new CardDef());

            // ---------------------------------------------------------------------------------------- GDB_854 Uluu, the Everdrifter
            // MINION 4 5/? (Druid, Beast, Legendary): each turn this is in your hand, gain two random Choose One choices (at the start of its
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
