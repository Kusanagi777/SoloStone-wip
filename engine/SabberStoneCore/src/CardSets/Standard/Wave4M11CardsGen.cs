using System.Collections.Generic;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M11: the hidden Core copies whose originals the engine did not script (the reprints need no script here).</summary>
    public static class Wave4M11CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // CORE_WON_065 MINION 1/1/2 (Priest): after you summon a minion, give it +1 Health (WON_065e)
            cards.Add("CORE_WON_065", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    SingleTask = new AddEnchantmentTask("WON_065e", EntityType.TARGET)
                }
            }));
            cards.Add("WON_065e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(1)) }));
            // TTN_908 SPELL 4 (Paladin, objective): whenever a friendly minion attacks, give it +2/+1 (TTN_908e2); lasts 3 turns (counted at the start of your turns)
            cards.Add("TTN_908", new CardDef
            {
                Configure = card =>
                {
                    ObjectiveRules.Declare(card, 3, null, ownerEnd: false);
                    card.Power.Trigger = new Trigger(TriggerType.ATTACK)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        Condition = SelfCondition.IsMinion,
                        SingleTask = new AddEnchantmentTask("TTN_908e2", EntityType.EVENT_SOURCE)
                    };
                }
            });
            cards.Add("TTN_908e2", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) }));
        }
    }
}
