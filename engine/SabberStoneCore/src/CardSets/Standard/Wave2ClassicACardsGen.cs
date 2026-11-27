using System.Collections.Generic;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.src.Loader;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 2, batch B1 (CardSets.Client.AddedCards.Wave2): the first half of the Classic-format VAN_ copies. A copy plays
    /// as the Classic card it copies, which is the engine's legacy definition of the original (CoreCardsGen, Expert1CardsGen), not
    /// the Core 2026 card: <see cref="Legacy"/> reads that definition here, while the loader builds its definitions and before any
    /// module (RebalancedCore2026, CorePreparation) re-registers a card. Its numbers (cost, stats, Overload) are the copy's own row.
    /// A copy whose effect has other numbers than the legacy definition, or whose row names a token or enchantment row of its own,
    /// gets a definition of its own, written from that template with only the number or the row changed, and its own tokens and
    /// enchantments (AddedCards.Wave2Support).
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2ClassicACardsGen
    {
        // The original's legacy definition: its power (the same objects, as a reprint shares its original's), play requirements and
        // entourage, without its Configure, which writes the original's own printing (text, numbers, tags) over the loaded row.
        // Every Wave2Classic*CardsGen batch uses it.
        internal static CardDef Legacy(Dictionary<string, CardDef> cards, string originalId)
        {
            CardDef original = cards[originalId];
            return new CardDef(original.Entourage, original.PlayReqs == null ? null : new Dictionary<PlayReq, int>(original.PlayReqs),
                original.Power);
        }

        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // VAN_CS1_112 SPELL 5: legacy CS1_112
            cards.Add("VAN_CS1_112", Legacy(cards, "CS1_112"));
            // VAN_CS1_113 SPELL 10: legacy CS1_113
            cards.Add("VAN_CS1_113", Legacy(cards, "CS1_113"));
            // VAN_CS1_130 SPELL 1: legacy CS1_130
            cards.Add("VAN_CS1_130", Legacy(cards, "CS1_130"));
            // VAN_CS2_009 SPELL 2: CS2_009 with its own enchantment row (the engine's CS2_009e has the same numbers; Core 2026's has others)
            cards.Add("VAN_CS2_009", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("VAN_CS2_009e", EntityType.TARGET)
            }));
            // VAN_CS2_009e ENCHANTMENT: CS2_009e
            cards.Add("VAN_CS2_009e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("VAN_CS2_009e")
            }));
            // VAN_CS2_012 SPELL 4: legacy CS2_012
            cards.Add("VAN_CS2_012", Legacy(cards, "CS2_012"));
            // VAN_CS2_032 SPELL 7: legacy CS2_032
            cards.Add("VAN_CS2_032", Legacy(cards, "CS2_032"));
            // VAN_CS2_038 SPELL 2: legacy CS2_038
            cards.Add("VAN_CS2_038", Legacy(cards, "CS2_038"));
            // VAN_CS2_042 MINION 6/6/5: legacy CS2_042
            cards.Add("VAN_CS2_042", Legacy(cards, "CS2_042"));
            // VAN_CS2_045 SPELL 1: legacy CS2_045
            cards.Add("VAN_CS2_045", Legacy(cards, "CS2_045"));
            // VAN_CS2_062 SPELL 4: legacy CS2_062
            cards.Add("VAN_CS2_062", Legacy(cards, "CS2_062"));
            // VAN_CS2_076 SPELL 5: legacy CS2_076
            cards.Add("VAN_CS2_076", Legacy(cards, "CS2_076"));
            // VAN_CS2_077 SPELL 7: legacy CS2_077
            cards.Add("VAN_CS2_077", Legacy(cards, "CS2_077"));
            // VAN_CS2_084 SPELL 0: legacy CS2_084
            cards.Add("VAN_CS2_084", Legacy(cards, "CS2_084"));
            // VAN_CS2_088 MINION 7/5/6: legacy CS2_088
            cards.Add("VAN_CS2_088", Legacy(cards, "CS2_088"));
            // VAN_CS2_089 SPELL 2: legacy CS2_089
            cards.Add("VAN_CS2_089", Legacy(cards, "CS2_089"));
            // VAN_CS2_093 SPELL 4: legacy CS2_093
            cards.Add("VAN_CS2_093", Legacy(cards, "CS2_093"));
            // VAN_CS2_094 SPELL 4: legacy CS2_094
            cards.Add("VAN_CS2_094", Legacy(cards, "CS2_094"));
            // VAN_CS2_097 WEAPON 4/4/2: legacy CS2_097
            cards.Add("VAN_CS2_097", Legacy(cards, "CS2_097"));
            // VAN_CS2_122 MINION 3/2/2: legacy CS2_122
            cards.Add("VAN_CS2_122", Legacy(cards, "CS2_122"));
            // VAN_CS2_188 MINION 1/2/1: legacy CS2_188
            cards.Add("VAN_CS2_188", Legacy(cards, "CS2_188"));
            // VAN_CS2_203 MINION 2/2/1: legacy CS2_203
            cards.Add("VAN_CS2_203", Legacy(cards, "CS2_203"));
            // VAN_CS2_221 MINION 5/4/6: legacy CS2_221
            cards.Add("VAN_CS2_221", Legacy(cards, "CS2_221"));
            // VAN_CS2_222 MINION 7/6/6: legacy CS2_222
            cards.Add("VAN_CS2_222", Legacy(cards, "CS2_222"));
            // VAN_CS2_233 SPELL 2: CS2_233 with ENEMIES in place of OP_MINIONS
            cards.Add("VAN_CS2_233", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_WEAPON_EQUIPPED, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new GetGameTagTask(GameTag.ATK, EntityType.WEAPON),
                    new DamageNumberTask(EntityType.ENEMIES, true),
                    new DestroyTask(EntityType.WEAPON)),
            }));
            // VAN_DS1_175 MINION 1/1/1: legacy DS1_175
            cards.Add("VAN_DS1_175", Legacy(cards, "DS1_175"));
            // VAN_DS1_184 SPELL 1: legacy DS1_184 (RebalancedCore2026's Tracking is CORE_DS1_184's)
            cards.Add("VAN_DS1_184", Legacy(cards, "DS1_184"));
            // VAN_EX1_002 MINION 6/4/5: legacy EX1_002
            cards.Add("VAN_EX1_002", Legacy(cards, "EX1_002"));
            // VAN_EX1_005 MINION 3/4/2: legacy EX1_005
            cards.Add("VAN_EX1_005", Legacy(cards, "EX1_005"));
            // VAN_EX1_007 MINION 3/1/3: legacy EX1_007
            cards.Add("VAN_EX1_007", Legacy(cards, "EX1_007"));
            // VAN_EX1_009 MINION 1/1/1: legacy EX1_009
            cards.Add("VAN_EX1_009", Legacy(cards, "EX1_009"));
            // VAN_EX1_014 MINION 3/5/5: legacy EX1_014
            cards.Add("VAN_EX1_014", Legacy(cards, "EX1_014"));
            // VAN_EX1_085 MINION 3/3/3: legacy EX1_085; its hand glow is EX1_085's (Client/Sets/Wave2Cards)
            cards.Add("VAN_EX1_085", Legacy(cards, "EX1_085"));
            // VAN_EX1_093 MINION 4/2/3: legacy EX1_093
            cards.Add("VAN_EX1_093", Legacy(cards, "EX1_093"));
            // VAN_EX1_095 MINION 5/4/4: legacy EX1_095
            cards.Add("VAN_EX1_095", Legacy(cards, "EX1_095"));
            // VAN_EX1_103 MINION 3/2/3: EX1_103 with ALLMINIONS_NOSOURCE in place of MINIONS
            cards.Add("VAN_EX1_103", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.ALLMINIONS_NOSOURCE),
                    new FilterStackTask(SelfCondition.IsRace(Race.MURLOC)),
                    new AddEnchantmentTask("EX1_103e", EntityType.STACK))
            }));
            // VAN_EX1_110 MINION 6/4/5: EX1_110 with its own token, the row its tag 1452 names (the engine's EX1_110t has the same numbers;
            // Core 2026's Baine has others)
            cards.Add("VAN_EX1_110", new CardDef(new Power
            {
                DeathrattleTask = new SummonTask("VAN_EX1_110t", SummonSide.DEATHRATTLE)
            }));
            // VAN_EX1_110t MINION 4/4/5: EX1_110t
            cards.Add("VAN_EX1_110t", new CardDef());
            // VAN_EX1_116 MINION 4/6/2: legacy EX1_116
            cards.Add("VAN_EX1_116", Legacy(cards, "EX1_116"));
            // VAN_EX1_129 SPELL 3: legacy EX1_129
            cards.Add("VAN_EX1_129", Legacy(cards, "EX1_129"));
            // VAN_EX1_131 MINION 2/3/2: legacy EX1_131
            cards.Add("VAN_EX1_131", Legacy(cards, "EX1_131"));
            // VAN_EX1_134 MINION 3/3/3: legacy EX1_134
            cards.Add("VAN_EX1_134", Legacy(cards, "EX1_134"));
            // VAN_EX1_145 SPELL 0: EX1_145 with its own enchantment (CorePreparation re-registers EX1_145o)
            cards.Add("VAN_EX1_145", new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("VAN_EX1_145o", EntityType.CONTROLLER)
            }));
            // VAN_EX1_145o ENCHANTMENT: legacy EX1_145o
            cards.Add("VAN_EX1_145o", Legacy(cards, "EX1_145o"));
            // VAN_EX1_158 SPELL 4: legacy EX1_158
            cards.Add("VAN_EX1_158", Legacy(cards, "EX1_158"));
            // VAN_EX1_165 MINION 5/4/4: Choose One between its own options VAN_EX1_165a and VAN_EX1_165b (EX1_165a/b have other
            // numbers); no Choose Both form of its own, so Choose Both plays both options in turn, as for any Choose One card
            cards.Add("VAN_EX1_165", new CardDef());
            // VAN_EX1_165a SPELL: EX1_165a
            cards.Add("VAN_EX1_165a", new CardDef(new Power
            {
                PowerTask = new TransformTask("VAN_EX1_165t1", EntityType.SOURCE)
            }));
            // VAN_EX1_165b SPELL: EX1_165b
            cards.Add("VAN_EX1_165b", new CardDef(new Power
            {
                PowerTask = new TransformTask("VAN_EX1_165t2", EntityType.SOURCE)
            }));
            // VAN_EX1_165t1 MINION 5/4/4: CHARGE
            cards.Add("VAN_EX1_165t1", new CardDef());
            // VAN_EX1_165t2 MINION 5/4/6: TAUNT
            cards.Add("VAN_EX1_165t2", new CardDef());
            // VAN_EX1_169 SPELL 0: EX1_169 with TempManaTask(2)
            cards.Add("VAN_EX1_169", new CardDef(new Power
            {
                PowerTask = new TempManaTask(2)
            }));
            // VAN_EX1_170 MINION 3/2/3: EX1_170 (empty); Poisonous from Client/Sets/Wave2Cards
            cards.Add("VAN_EX1_170", new CardDef());
            // VAN_EX1_248 SPELL 3: EX1_248 with its own token VAN_EX1_tk11 (the row's tag 1452 names it)
            cards.Add("VAN_EX1_248", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_NUM_MINION_SLOTS, 1 } }, new Power
            {
                PowerTask = new EnqueueTask(2, new SummonTask("VAN_EX1_tk11", SummonSide.SPELL))
            }));
            // VAN_EX1_tk11 MINION 2/2/3: TAUNT
            cards.Add("VAN_EX1_tk11", new CardDef());
            // VAN_EX1_249 MINION 7/7/5: legacy EX1_249
            cards.Add("VAN_EX1_249", Legacy(cards, "EX1_249"));
            // VAN_EX1_258 MINION 3/2/4: legacy EX1_258
            cards.Add("VAN_EX1_258", Legacy(cards, "EX1_258"));
            // VAN_EX1_259 SPELL 3: legacy EX1_259
            cards.Add("VAN_EX1_259", Legacy(cards, "EX1_259"));
            // VAN_EX1_275 SPELL 4: legacy EX1_275
            cards.Add("VAN_EX1_275", Legacy(cards, "EX1_275"));
            // VAN_EX1_277 SPELL 1: legacy EX1_277
            cards.Add("VAN_EX1_277", Legacy(cards, "EX1_277"));
        }
    }
}
