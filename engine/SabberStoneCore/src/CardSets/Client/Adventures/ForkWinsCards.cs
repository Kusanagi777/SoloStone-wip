using System;
using System.Collections.Generic;

namespace SabberStoneCore.CardSets.Client.Adventures
{
    /// <summary>Owner decision 2026-12-19: upstream's Dungeon Run and Monster Hunt scripts replace the fork's (2026-12-17), except
    /// on these cards, where the fork's own script wins again. They are the cards whose verify checks (boss powers' client play
    /// requirements, George and Karl's Tag Team, the treasures' auras, the Monster Hunt heroes' run Health, ...) failed under
    /// upstream's script, plus the other cards of the same boss or treasure, which interplay with them. Upstream keeps the rest.</summary>
    internal static class ForkWinsCards
    {
        internal static readonly HashSet<string> Ids = new HashSet<string>(StringComparer.Ordinal)
        {
            "GILA_400h", "GILA_400p", "GILA_400t", "GILA_401", "GILA_410", "GILA_500h3", "GILA_500h4", "GILA_500p2",
            "GILA_500p2t", "GILA_500t", "GILA_500t2", "GILA_500t3", "GILA_509", "GILA_510", "GILA_513", "GILA_513e", "GILA_600h",
            "GILA_600h2", "GILA_600p", "GILA_601", "GILA_604", "GILA_604e2", "GILA_610", "GILA_611", "GILA_612", "GILA_804",
            "GILA_804e", "GILA_820", "GILA_821a", "GILA_821b", "GILA_821c", "GILA_900h", "GILA_900h2", "GILA_900p", "GILA_903",
            "GILA_904", "GILA_906", "GILA_913", "GILA_913e", "GILA_BOSS_25p", "GILA_BOSS_26h", "GILA_BOSS_26p", "GILA_BOSS_26t",
            "GILA_BOSS_26t2", "GILA_BOSS_27h", "GILA_BOSS_27p", "GILA_BOSS_27t", "GILA_BOSS_27t2", "GILA_BOSS_29e",
            "GILA_BOSS_29h", "GILA_BOSS_29p", "GILA_BOSS_29t", "GILA_BOSS_30h", "GILA_BOSS_30p", "GILA_BOSS_31h", "GILA_BOSS_31p",
            "GILA_BOSS_35e2", "GILA_BOSS_35h", "GILA_BOSS_35p", "GILA_BOSS_35t", "GILA_BOSS_36h", "GILA_BOSS_36p",
            "GILA_BOSS_39h", "GILA_BOSS_39p", "GILA_BOSS_45h", "GILA_BOSS_45p", "GILA_BOSS_46e", "GILA_BOSS_46h", "GILA_BOSS_46p",
            "GILA_BOSS_48e", "GILA_BOSS_48e2", "GILA_BOSS_48h", "GILA_BOSS_48p", "GILA_BOSS_48t", "GILA_BOSS_49h",
            "GILA_BOSS_49p", "GILA_BOSS_49t", "GILA_BOSS_49t2", "GILA_BOSS_50h", "GILA_BOSS_50p", "GILA_BOSS_52e",
            "GILA_BOSS_52e2", "GILA_BOSS_52h", "GILA_BOSS_52h2", "GILA_BOSS_52p", "GILA_BOSS_52p2", "GILA_BOSS_56h",
            "GILA_BOSS_56p", "GILA_BOSS_57h", "GILA_BOSS_57p", "GILA_BOSS_57t", "GILA_BOSS_58e", "GILA_BOSS_58h", "GILA_BOSS_58p",
            "GILA_BOSS_59h", "GILA_BOSS_59p", "GILA_BOSS_61h", "GILA_BOSS_61t", "GILA_BOSS_61t3", "GILA_BOSS_61te",
            "GILA_BOSS_64h", "GILA_BOSS_64p", "GILA_BOSS_65h", "GILA_BOSS_65p", "GILA_BOSS_66h", "GILA_BOSS_66p", "GILA_BOSS_67e",
            "GILA_BOSS_67h", "GILA_BOSS_67p", "LOOTA_102", "LOOTA_103", "LOOTA_105", "LOOTA_107", "LOOTA_109", "LOOTA_109e",
            "LOOTA_802", "LOOTA_802e", "LOOTA_803", "LOOTA_803e", "LOOTA_805", "LOOTA_812", "LOOTA_812e", "LOOTA_813",
            "LOOTA_817", "LOOTA_818", "LOOTA_818e", "LOOTA_820", "LOOTA_820e", "LOOTA_823", "LOOTA_824", "LOOTA_824e",
            "LOOTA_825", "LOOTA_825e", "LOOTA_829", "LOOTA_830", "LOOTA_831", "LOOTA_831e", "LOOTA_839", "LOOTA_841", "LOOTA_842",
            "LOOTA_842a", "LOOTA_842b", "LOOTA_842be", "LOOTA_BOSS_06h", "LOOTA_BOSS_06p", "LOOTA_BOSS_09h", "LOOTA_BOSS_09p",
            "LOOTA_BOSS_110", "LOOTA_BOSS_12e", "LOOTA_BOSS_12h", "LOOTA_BOSS_12p", "LOOTA_BOSS_15h", "LOOTA_BOSS_15p",
            "LOOTA_BOSS_21h", "LOOTA_BOSS_21p", "LOOTA_BOSS_22h", "LOOTA_BOSS_22p", "LOOTA_BOSS_22t", "LOOTA_BOSS_23h",
            "LOOTA_BOSS_23p", "LOOTA_BOSS_25h", "LOOTA_BOSS_25p", "LOOTA_BOSS_26h", "LOOTA_BOSS_26p2", "LOOTA_BOSS_26p3",
            "LOOTA_BOSS_26p4", "LOOTA_BOSS_26p5", "LOOTA_BOSS_26p6", "LOOTA_BOSS_26p7", "LOOTA_BOSS_26p8", "LOOTA_BOSS_27h",
            "LOOTA_BOSS_27p", "LOOTA_BOSS_29h", "LOOTA_BOSS_29p", "LOOTA_BOSS_31h", "LOOTA_BOSS_31p", "LOOTA_BOSS_32h",
            "LOOTA_BOSS_33h", "LOOTA_BOSS_33p", "LOOTA_BOSS_35h", "LOOTA_BOSS_35p", "LOOTA_BOSS_36p", "LOOTA_BOSS_40h",
            "LOOTA_BOSS_40p", "LOOTA_BOSS_40pe", "LOOTA_BOSS_41p", "LOOTA_BOSS_50h", "LOOTA_BOSS_50p", "LOOTA_BOSS_50t",
            "LOOTA_BOSS_52h", "LOOTA_BOSS_52p", "LOOTA_BOSS_52t", "LOOTA_BOSS_54h", "LOOTA_BOSS_54p", "LOOTA_BOSS_99h",
            "LOOTA_BOSS_99p", "LOOTA_BOSS_99t"
        };
    }
}
