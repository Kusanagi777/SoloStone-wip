using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Enums;
using SabberStoneCore.Actions;

namespace SabberStoneCore.Loader
{
    internal static class ChooseOneOptions
    {
        internal static readonly Dictionary<string, string[]> Overrides = new Dictionary<string, string[]>(StringComparer.Ordinal);
        internal static EntityData OptionData(Controller controller, int parentId, Card parent)
        {
            var data = new EntityData { [GameTag.CREATOR] = parentId, [GameTag.PARENT_CARD] = parentId };
            if (parent.Id == "JAIL_EVENT_100t" && parent[GameTag.MODULAR_ENTITY_PART_1] != 0)
                parent = Cards.FromAssetId(parent[GameTag.MODULAR_ENTITY_PART_1]);
            if (EitherSideRules.Supports(parent)) data[Generic.PrivateDecisionOfferTag] = controller.PlayerId;
            switch (parent.Id)
            {
                case "CORE_AT_037": case "CORE_EX1_154": case "CORE_EX1_160": case "CORE_OG_047":
                case "CORE_ONY_018": case "CORE_TSC_650": case "Core_LOE_115":
                // Cards wave 3: the Wild copies of these Core cards (and the prior rows that play as them) offer them the same way.
                case "ONY_018": case "TSC_650": case "EX1_154": case "EX1_160": case "VAN_EX1_154": case "VAN_EX1_160":
                // Cards wave 9: Rhythm and Roots chooses Secretly
                case "ETC_387":
                    data[Generic.PrivateDecisionOfferTag] = controller.PlayerId;
                    break;
            }
            return data;
        }

        internal static IPlayable[] Create(Controller controller, IPlayable parent, bool linkParent, bool legacySharedTags = false)
        {
            var definitions = Resolve(parent.Card);
            var branches = new IPlayable[definitions.Length];
            var sharedTags = linkParent && legacySharedTags ? OptionData(controller, parent.Id, parent.Card) : null;
            for (int i = 0; i < definitions.Length; i++)
                branches[i] = Entity.FromCard(controller, definitions[i],
                    linkParent ? sharedTags ?? OptionData(controller, parent.Id, parent.Card) : null, controller.SetasideZone);
            return branches;
        }

        internal static Card[] Resolve(Card parent)
        {
            if (parent.Id == "JAIL_EVENT_100t" && parent[GameTag.MODULAR_ENTITY_PART_1] != 0)
                parent = Cards.FromAssetId(parent[GameTag.MODULAR_ENTITY_PART_1]);
            if (Overrides.TryGetValue(parent.Id, out var custom))
                return custom.Select(Cards.FromId).ToArray();
            switch (parent.Id)
            {
                case "TRL_343": return new[] { Cards.FromId("TRL_343at1"), Cards.FromId("TRL_343ct1"), Cards.FromId("TRL_343dt1"), Cards.FromId("TRL_343bt1") };
                case "CORE_AT_037": return new[] { Cards.FromId("AT_037a"), Cards.FromId("AT_037b") };
                case "CORE_EX1_154": return new[] { Cards.FromId("EX1_154a"), Cards.FromId("EX1_154b") };
                case "CORE_EX1_160": case "VAN_EX1_160": return new[] { Cards.FromId("EX1_160a"), Cards.FromId("EX1_160b") };
                case "CORE_OG_047": return new[] { Cards.FromId("OG_047a"), Cards.FromId("OG_047b") };
                case "CORE_ONY_018": case "ONY_018": return new[] { Cards.FromId("ONY_018t"), Cards.FromId("ONY_018t2") };
                case "CORE_TSC_650": case "TSC_650": return new[] { Cards.FromId("TSC_650a"), Cards.FromId("TSC_650d") };
                case "Core_LOE_115": return new[] { Cards.FromId("LOE_115a"), Cards.FromId("LOE_115b") };
                case "EDR_525": return new[] { Cards.FromId("EDR_525A"), Cards.FromId("EDR_525B") };
                case "EDR_570": return new[] { Cards.FromId("EDR_570A"), Cards.FromId("EDR_570B") };
                case "EDR_872": return new[] { Cards.FromId("EDR_872A"), Cards.FromId("EDR_872B") };
                // Cards wave 3: reprint rows (AddedCards.Wave3) with no option rows of their own play their original's options.
                case "CORE_EX1_164": case "VAN_EX1_164": return new[] { Cards.FromId("EX1_164a"), Cards.FromId("EX1_164b") };
                // The Classic-format copies (the VAN_ rows of the Choose One cards) play the legacy originals' options.
                case "VAN_EX1_154": return new[] { Cards.FromId("EX1_154a"), Cards.FromId("EX1_154b") };
                case "VAN_EX1_155": return new[] { Cards.FromId("EX1_155a"), Cards.FromId("EX1_155b") };
                case "VAN_NEW1_007": return new[] { Cards.FromId("NEW1_007a"), Cards.FromId("NEW1_007b") };
                case "CORE_EX1_178": return new[] { Cards.FromId("EX1_178a"), Cards.FromId("EX1_178b") };
                case "CORE_EX1_573": return new[] { Cards.FromId("EX1_573a"), Cards.FromId("EX1_573b") };
                case "CORE_ICC_832": return new[] { Cards.FromId("ICC_832a"), Cards.FromId("ICC_832b") };
                case "WON_302": return new[] { Cards.FromId("OG_202a"), Cards.FromId("OG_202b") };
                case "CORE_EX1_165": return new[] { Cards.FromId("EX1_165a"), Cards.FromId("EX1_165b") };
                case "CORE_ICC_047": return new[] { Cards.FromId("ICC_047a"), Cards.FromId("ICC_047b") };
                case "CORE_ICC_051": return new[] { Cards.FromId("ICC_051a"), Cards.FromId("ICC_051b") };
                // Cards wave 4: Rising Winds and its Twinspell copy
                case "YOD_001": case "YOD_001ts": return new[] { Cards.FromId("YOD_001b"), Cards.FromId("YOD_001c") };
                // Cards wave 4, batch M8: Nightshade Bud offers the minion option first
                case "REV_311": case "CORE_REV_311": return new[] { Cards.FromId("REV_311t2"), Cards.FromId("REV_311t") };
                // Cards wave 4, batch M10: the Core copy of Attorney-at-Maw offers its original's options
                case "CORE_MAW_025": return new[] { Cards.FromId("MAW_025a"), Cards.FromId("MAW_025b") };
                // Cards wave 4, batch M13: Dragon Tales names its options t1 and t2
                case "WW_821": return new[] { Cards.FromId("WW_821t1"), Cards.FromId("WW_821t2") };
                case "CORE_NEW1_008": return new[] { Cards.FromId("NEW1_008a"), Cards.FromId("NEW1_008b") };
                // Cards wave 4, batch M17: Invigorate and Astral Phaser.
                case "WON_014": return new[] { Cards.FromId("WON_014s"), Cards.FromId("WON_014s2") };
                case "GDB_851": return new[] { Cards.FromId("GDB_851a"), Cards.FromId("GDB_851b") };
                // Cards wave 5, batch H6: Chia Drake (and its Mini) lists Spell Damage first, as its text does
                case "TOY_801": case "TOY_801t": return new[] { Cards.FromId("TOY_801b"), Cards.FromId("TOY_801a") };
                // Cards wave 6, batch L6: Nurture (Wildheart Guff's Hero Power) offers Valley Root (draw) first, Ice Blossom (Mana Crystal) second
                case "AV_205p": return new[] { Cards.FromId("AV_205pb"), Cards.FromId("AV_205a") };
                // Cards wave 6, batch L2: Lifebinder's Gift names its options A and B
                case "TTN_955": return new[] { Cards.FromId("TTN_955A"), Cards.FromId("TTN_955B") };
                // Cards wave 9: Rhythm and Roots names its options b (Ancient's Melody) and c (Giant's Dance)
                case "ETC_387": return new[] { Cards.FromId("ETC_387b"), Cards.FromId("ETC_387c") };
                default: return new[] { Cards.FromId(parent.Id + "a"), Cards.FromId(parent.Id + "b") };
            }
        }
    }
}
