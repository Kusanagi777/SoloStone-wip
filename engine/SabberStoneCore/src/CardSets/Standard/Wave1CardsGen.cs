using System.Collections.Generic;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// The keyword-only cards of cards wave 1 (CardSets.Client.AddedCards): every effect is a keyword the engine plays from the
    /// card's own tags (Card's tag switch; Elusive from tag 1211 on an overlay row), so each needs only an empty definition, as
    /// the vanilla minions of CoreCardsGen have. Comments: id, type, cost/attack/health, the keyword tags the row carries.
    /// </summary>
    public static class Wave1CardsGen
    {
        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // BT_423 MINION 4/3/5: TAUNT, LIFESTEAL
            cards.Add("BT_423", new CardDef());
            // CORE_BT_423 MINION 4/3/5: TAUNT, LIFESTEAL
            cards.Add("CORE_BT_423", new CardDef());
            // CORE_CS3_030 MINION 4/5/4: RUSH
            cards.Add("CORE_CS3_030", new CardDef());
            // CS3_030 MINION 4/5/4: RUSH
            cards.Add("CS3_030", new CardDef());
            // CS3_037 MINION 1/2/1: RUSH
            cards.Add("CS3_037", new CardDef());
            // DEEP_006 MINION 6/2/8: TAUNT, DIVINE_SHIELD, LIFESTEAL, ELUSIVE
            cards.Add("DEEP_006", new CardDef());
            // DMF_044 MINION 2/5/1: TAUNT
            cards.Add("DMF_044", new CardDef());
            // DMF_059 MINION 9/10/10: TAUNT, RUSH
            cards.Add("DMF_059", new CardDef());
            // DMF_114 MINION 2/1/5: TAUNT
            cards.Add("DMF_114", new CardDef());
            // DMF_190 MINION 4/3/5: WINDFURY
            cards.Add("DMF_190", new CardDef());
            // ETC_357 MINION 4/3/3: WINDFURY, TAUNT, DIVINE_SHIELD, RUSH
            cards.Add("ETC_357", new CardDef());
            // GDB_452 MINION 6/4/8: TAUNT, DIVINE_SHIELD, LIFESTEAL
            cards.Add("GDB_452", new CardDef());
            // JAM_007 MINION 4/3/1: DIVINE_SHIELD, REBORN
            cards.Add("JAM_007", new CardDef());
            // LEG_CS3_037 MINION 1/2/1: RUSH
            cards.Add("LEG_CS3_037", new CardDef());
            // MIS_306 MINION 5/10/10: OVERLOAD, RUSH
            cards.Add("MIS_306", new CardDef());
            // RLK_602 MINION 6/4/8: TAUNT, RUSH, ELUSIVE
            cards.Add("RLK_602", new CardDef());
            // SCH_137 MINION 1/1/4: no text
            cards.Add("SCH_137", new CardDef());
            // SCH_143 MINION 4/5/1: DIVINE_SHIELD
            cards.Add("SCH_143", new CardDef());
            // SCH_145 MINION 0/1/1: no text
            cards.Add("SCH_145", new CardDef());
            // SCH_310 MINION 1/1/3: SPELLPOWER
            cards.Add("SCH_310", new CardDef());
            // SCH_712 MINION 6/4/9: LIFESTEAL
            cards.Add("SCH_712", new CardDef());
            // SW_055 MINION 3/3/3: RUSH, TRADEABLE
            cards.Add("SW_055", new CardDef());
            // TSC_053 MINION 2/2/3: SPELLPOWER
            cards.Add("TSC_053", new CardDef());
            // TSC_065 MINION 1/4/3: CANT_ATTACK
            cards.Add("TSC_065", new CardDef());
            // TTN_710 MINION 0/0/3: no text
            cards.Add("TTN_710", new CardDef());
            // TTN_931 MINION 4/7/7: TAUNT, CANT_ATTACK
            cards.Add("TTN_931", new CardDef());
            // WC_037 WEAPON 4/1/2: POISONOUS
            cards.Add("WC_037", new CardDef());
            // WW_376 MINION 2/5/1: POISONOUS
            cards.Add("WW_376", new CardDef());
            // WW_382 MINION 9/4/16: OVERLOAD, LIFESTEAL, RUSH, MEGA_WINDFURY
            cards.Add("WW_382", new CardDef());
            // YOD_003 MINION 7/6/8: TAUNT, REBORN, ELUSIVE
            cards.Add("YOD_003", new CardDef());
            // YOP_031 MINION 2/1/4: WINDFURY, RUSH
            cards.Add("YOP_031", new CardDef());
        }
    }
}
