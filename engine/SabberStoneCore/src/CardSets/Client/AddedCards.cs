using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using SabberStoneCore.Model;

namespace SabberStoneCore.CardSets.Client
{
    /// <summary>
    /// Cards an owner-approved wave added to the shipped card file (facts/README.md; the same ids as "waves" in
    /// facts/generator/&lt;meta&gt;.json, which the engine-proof suite compares). Wave 1 (2026-11-27): 634 Wild reprints of cards
    /// the engine already plays (Reprints.ApplyAdded gives each its original's behaviour), 31 keyword-only cards
    /// (Wave1CardsGen, an empty CardDef each) and one overlay row the file already had, unplayed (CORE_CS2_231). Wave 2
    /// (2026-11-27, in batches): cards with a script of their own, written from the engine's templates (Wave2*CardsGen, and
    /// Sets/Wave2Cards for what a definition cannot hold); a Classic-format VAN_ copy takes its original's legacy definition, not
    /// the Core 2026 one; a hidden Core or Legacy copy that plays as a wave-2 card or as a card the engine already plays is a
    /// reprint row of it (Reprints.ApplyAdded, after the original's own definition). The tokens, options and enchantments such a
    /// card needs are rows of the wave too (<see cref="Wave2Support"/>), never in a wave list: nobody puts them in a deck.
    /// The cards are playable, not offered: nothing that existed before a wave changes with it. They stay out of the live
    /// Demon Hunter and Death Knight lists (Cards.Wild/Standard, read by the Dungeon Run and its boss Secret pool), the AI's
    /// Secret fallback, the client set projection, and are visited last for the snapshot continuation keys; no card of waves 1
    /// and 2 is in the frozen legacy lists (LegacyGenerationV1) or the offline pool catalog. Wave 3 (2026-11-30, in chunks): the
    /// remaining trivial and easy cards, among them unscripted stubs the frozen lists hold (rows the file already had,
    /// <see cref="Wave3PriorRows"/>); those are behind the wave gate (<see cref="WaveGate"/>): every Implemented filter of
    /// random generation and of the Dungeon Run reads them as the stubs they were, so no draw moves.
    /// Wave 4 (2026-11-30, in batches): the medium cards, existing mechanics under new effect wording, scripted from the engine's tasks
    /// (Wave4*CardsGen; its stubs the frozen lists hold are behind the gate as wave 3's are).
    /// Every rule that keeps a wave out asks <see cref="Contains"/>, which covers every wave.
    /// </summary>
    public static class AddedCards
    {
        /// <summary>Wave 1, ordinal.</summary>
        public static IReadOnlyList<string> Wave1 { get; } = Array.AsReadOnly(new[]
        {
            "AV_107", "AV_337", "BAR_310", "BAR_311", "BAR_313", "BAR_541", "BAR_801", "BAR_812",
            "BAR_878", "BT_035", "BT_072", "BT_120", "BT_187", "BT_201", "BT_292", "BT_321",
            "BT_351", "BT_416", "BT_423", "BT_480", "BT_491", "BT_493", "BT_510", "BT_701",
            "BT_781", "BT_801", "BT_921", "CORE_AT_003", "CORE_AT_008", "CORE_AT_029", "CORE_AT_047", "CORE_AT_061",
            "CORE_AT_092", "CORE_AT_132", "CORE_BOT_020", "CORE_BOT_021", "CORE_BOT_083", "CORE_BOT_103", "CORE_BOT_104", "CORE_BOT_312",
            "CORE_BOT_420", "CORE_BOT_453", "CORE_BOT_533", "CORE_BOT_548", "CORE_BOT_563", "CORE_BRM_006", "CORE_BT_423", "CORE_CFM_061",
            "CORE_CFM_120", "CORE_CFM_751", "CORE_CS2_012", "CORE_CS2_013", "CORE_CS2_033", "CORE_CS2_039", "CORE_CS2_045", "CORE_CS2_046",
            "CORE_CS2_064", "CORE_CS2_065", "CORE_CS2_075", "CORE_CS2_077", "CORE_CS2_080", "CORE_CS2_088", "CORE_CS2_092", "CORE_CS2_106",
            "CORE_CS2_117", "CORE_CS2_120", "CORE_CS2_142", "CORE_CS2_146", "CORE_CS2_181", "CORE_CS2_182", "CORE_CS2_203", "CORE_CS2_231",
            "CORE_CS2_234", "CORE_CS2_235", "CORE_CS3_030", "CORE_DAL_086", "CORE_DAL_371", "CORE_DAL_416", "CORE_DAL_422", "CORE_DAL_609",
            "CORE_DAL_729", "CORE_EX1_004", "CORE_EX1_008", "CORE_EX1_016", "CORE_EX1_017", "CORE_EX1_046", "CORE_EX1_049", "CORE_EX1_050",
            "CORE_EX1_066", "CORE_EX1_085", "CORE_EX1_093", "CORE_EX1_095", "CORE_EX1_105", "CORE_EX1_116", "CORE_EX1_124", "CORE_EX1_130",
            "CORE_EX1_144", "CORE_EX1_158", "CORE_EX1_186", "CORE_EX1_187", "CORE_EX1_188", "CORE_EX1_190", "CORE_EX1_249", "CORE_EX1_275",
            "CORE_EX1_279", "CORE_EX1_284", "CORE_EX1_294", "CORE_EX1_298", "CORE_EX1_304", "CORE_EX1_316", "CORE_EX1_335", "CORE_EX1_382",
            "CORE_EX1_399", "CORE_EX1_400", "CORE_EX1_402", "CORE_EX1_407", "CORE_EX1_410", "CORE_EX1_411", "CORE_EX1_522", "CORE_EX1_531",
            "CORE_EX1_534", "CORE_EX1_539", "CORE_EX1_543", "CORE_EX1_554", "CORE_EX1_564", "CORE_EX1_565", "CORE_EX1_567", "CORE_EX1_571",
            "CORE_EX1_575", "CORE_EX1_581", "CORE_EX1_586", "CORE_EX1_603", "CORE_EX1_617", "CORE_EX1_620", "CORE_EX1_622", "CORE_EX1_623",
            "CORE_FB_Champs_LOOT_080", "CORE_FP1_007", "CORE_FP1_020", "CORE_FP1_022", "CORE_FP1_030", "CORE_FP1_031", "CORE_GIL_124", "CORE_GIL_191",
            "CORE_GIL_547", "CORE_GIL_580", "CORE_GIL_598", "CORE_GIL_600", "CORE_GIL_650", "CORE_GIL_672", "CORE_GIL_692", "CORE_GIL_801",
            "CORE_GIL_826", "CORE_GIL_828", "CORE_GVG_008", "CORE_GVG_013", "CORE_GVG_021", "CORE_GVG_044", "CORE_GVG_053", "CORE_GVG_076",
            "CORE_GVG_109", "CORE_GVG_110", "CORE_GVG_121", "CORE_ICC_018", "CORE_ICC_019", "CORE_ICC_021", "CORE_ICC_023", "CORE_ICC_025",
            "CORE_ICC_026", "CORE_ICC_027", "CORE_ICC_028", "CORE_ICC_029", "CORE_ICC_031", "CORE_ICC_032", "CORE_ICC_034", "CORE_ICC_039",
            "CORE_ICC_041", "CORE_ICC_049", "CORE_ICC_050", "CORE_ICC_052", "CORE_ICC_054", "CORE_ICC_056", "CORE_ICC_058", "CORE_ICC_062",
            "CORE_ICC_064", "CORE_ICC_065", "CORE_ICC_067", "CORE_ICC_068", "CORE_ICC_069", "CORE_ICC_071", "CORE_ICC_075", "CORE_ICC_078",
            "CORE_ICC_079", "CORE_ICC_081", "CORE_ICC_082", "CORE_ICC_083", "CORE_ICC_085", "CORE_ICC_086", "CORE_ICC_088", "CORE_ICC_089",
            "CORE_ICC_090", "CORE_ICC_091", "CORE_ICC_092", "CORE_ICC_093", "CORE_ICC_094", "CORE_ICC_096", "CORE_ICC_097", "CORE_ICC_098",
            "CORE_ICC_099", "CORE_ICC_200", "CORE_ICC_201", "CORE_ICC_204", "CORE_ICC_206", "CORE_ICC_207", "CORE_ICC_212", "CORE_ICC_213",
            "CORE_ICC_215", "CORE_ICC_218", "CORE_ICC_220", "CORE_ICC_221", "CORE_ICC_233", "CORE_ICC_235", "CORE_ICC_236", "CORE_ICC_238",
            "CORE_ICC_240", "CORE_ICC_243", "CORE_ICC_244", "CORE_ICC_245", "CORE_ICC_252", "CORE_ICC_257", "CORE_ICC_281", "CORE_ICC_289",
            "CORE_ICC_405", "CORE_ICC_408", "CORE_ICC_415", "CORE_ICC_419", "CORE_ICC_450", "CORE_ICC_467", "CORE_ICC_468", "CORE_ICC_469",
            "CORE_ICC_481", "CORE_ICC_700", "CORE_ICC_701", "CORE_ICC_702", "CORE_ICC_705", "CORE_ICC_706", "CORE_ICC_801", "CORE_ICC_802",
            "CORE_ICC_807", "CORE_ICC_808", "CORE_ICC_809", "CORE_ICC_810", "CORE_ICC_811", "CORE_ICC_812", "CORE_ICC_820", "CORE_ICC_823",
            "CORE_ICC_825", "CORE_ICC_827", "CORE_ICC_828", "CORE_ICC_829", "CORE_ICC_830", "CORE_ICC_831", "CORE_ICC_833", "CORE_ICC_834",
            "CORE_ICC_835", "CORE_ICC_836", "CORE_ICC_837", "CORE_ICC_838", "CORE_ICC_841", "CORE_ICC_850", "CORE_ICC_851", "CORE_ICC_852",
            "CORE_ICC_853", "CORE_ICC_855", "CORE_ICC_858", "CORE_ICC_900", "CORE_ICC_902", "CORE_ICC_903", "CORE_ICC_904", "CORE_ICC_905",
            "CORE_ICC_911", "CORE_ICC_912", "CORE_ICC_913", "CORE_KAR_004", "CORE_KAR_006", "CORE_KAR_009", "CORE_KAR_063", "CORE_KAR_065",
            "CORE_KAR_073", "CORE_KAR_300", "CORE_LOEA10_3", "CORE_LOE_003", "CORE_LOE_011", "CORE_LOE_012", "CORE_LOE_050", "CORE_LOE_077",
            "CORE_LOE_079", "CORE_LOOT_026", "CORE_LOOT_043", "CORE_LOOT_079", "CORE_LOOT_124", "CORE_LOOT_125", "CORE_LOOT_193", "CORE_LOOT_211",
            "CORE_LOOT_222", "CORE_LOOT_231", "CORE_LOOT_516", "CORE_NEW1_010", "CORE_NEW1_026", "CORE_OG_028", "CORE_OG_070", "CORE_OG_109",
            "CORE_OG_229", "CORE_OG_241", "CORE_OG_254", "CORE_OG_273", "CORE_OG_330", "CORE_TRL_124", "CORE_TRL_243", "CORE_TRL_252",
            "CORE_TRL_315", "CORE_TRL_339", "CORE_TRL_348", "CORE_ULD_177", "CORE_ULD_195", "CORE_ULD_209", "CORE_ULD_258", "CORE_ULD_707",
            "CORE_UNG_018", "CORE_UNG_020", "CORE_UNG_108", "CORE_UNG_800", "CORE_UNG_813", "CORE_UNG_844", "CORE_UNG_941", "CORE_UNG_963",
            "CORE_VAN_EX1_561", "CORE_tt_004", "CS3_030", "CS3_037", "Core_CS2_008", "Core_UNG_019", "Core_UNG_211", "DEEP_006",
            "DMF_044", "DMF_059", "DMF_067", "DMF_114", "DMF_190", "DMF_511", "ETC_111", "ETC_357",
            "ETC_523", "EX1_193", "EX1_197", "EX1_198", "GDB_452", "JAM_007", "LEG_CS3_037", "LEG_RLK_067",
            "MIS_306", "NX2_028", "ONY_022", "REV_023", "REV_946", "REV_990", "RLK_062", "RLK_063",
            "RLK_083", "RLK_086", "RLK_087", "RLK_116", "RLK_118", "RLK_121", "RLK_505", "RLK_506",
            "RLK_567", "RLK_602", "RLK_657", "RLK_706", "RLK_712", "RLK_745", "RLK_814", "SCH_137",
            "SCH_143", "SCH_145", "SCH_181", "SCH_310", "SCH_512", "SCH_605", "SCH_712", "SCH_713",
            "SCH_717", "SW_047", "SW_055", "SW_066", "SW_068", "SW_072", "SW_088", "SW_108",
            "SW_429", "SW_439", "SW_442", "TID_931", "TSC_053", "TSC_065", "TSC_076", "TTN_710",
            "TTN_843", "TTN_866", "TTN_931", "VAN_CS1_042", "VAN_CS1_069", "VAN_CS1_129", "VAN_CS2_005", "VAN_CS2_011",
            "VAN_CS2_027", "VAN_CS2_046", "VAN_CS2_053", "VAN_CS2_059", "VAN_CS2_064", "VAN_CS2_065", "VAN_CS2_072", "VAN_CS2_073",
            "VAN_CS2_075", "VAN_CS2_091", "VAN_CS2_104", "VAN_CS2_105", "VAN_CS2_106", "VAN_CS2_108", "VAN_CS2_112", "VAN_CS2_114",
            "VAN_CS2_117", "VAN_CS2_119", "VAN_CS2_120", "VAN_CS2_121", "VAN_CS2_124", "VAN_CS2_125", "VAN_CS2_127", "VAN_CS2_131",
            "VAN_CS2_141", "VAN_CS2_142", "VAN_CS2_146", "VAN_CS2_147", "VAN_CS2_150", "VAN_CS2_151", "VAN_CS2_155", "VAN_CS2_161",
            "VAN_CS2_162", "VAN_CS2_168", "VAN_CS2_169", "VAN_CS2_171", "VAN_CS2_172", "VAN_CS2_173", "VAN_CS2_179", "VAN_CS2_181",
            "VAN_CS2_182", "VAN_CS2_186", "VAN_CS2_187", "VAN_CS2_189", "VAN_CS2_196", "VAN_CS2_197", "VAN_CS2_200", "VAN_CS2_201",
            "VAN_CS2_213", "VAN_CS2_226", "VAN_CS2_227", "VAN_CS2_232", "VAN_CS2_235", "VAN_CS2_237", "VAN_DS1_070", "VAN_DS1_178",
            "VAN_DS1_183", "VAN_DS1_188", "VAN_EX1_004", "VAN_EX1_006", "VAN_EX1_008", "VAN_EX1_010", "VAN_EX1_011", "VAN_EX1_015",
            "VAN_EX1_017", "VAN_EX1_019", "VAN_EX1_020", "VAN_EX1_021", "VAN_EX1_023", "VAN_EX1_025", "VAN_EX1_028", "VAN_EX1_029",
            "VAN_EX1_032", "VAN_EX1_033", "VAN_EX1_043", "VAN_EX1_044", "VAN_EX1_045", "VAN_EX1_046", "VAN_EX1_048", "VAN_EX1_049",
            "VAN_EX1_050", "VAN_EX1_055", "VAN_EX1_057", "VAN_EX1_058", "VAN_EX1_062", "VAN_EX1_066", "VAN_EX1_067", "VAN_EX1_076",
            "VAN_EX1_080", "VAN_EX1_082", "VAN_EX1_083", "VAN_EX1_089", "VAN_EX1_091", "VAN_EX1_096", "VAN_EX1_100", "VAN_EX1_102",
            "VAN_EX1_124", "VAN_EX1_126", "VAN_EX1_130", "VAN_EX1_133", "VAN_EX1_137", "VAN_EX1_162", "VAN_EX1_244", "VAN_EX1_247",
            "VAN_EX1_274", "VAN_EX1_278", "VAN_EX1_301", "VAN_EX1_306", "VAN_EX1_313", "VAN_EX1_315", "VAN_EX1_341", "VAN_EX1_360",
            "VAN_EX1_366", "VAN_EX1_392", "VAN_EX1_396", "VAN_EX1_398", "VAN_EX1_400", "VAN_EX1_402", "VAN_EX1_407", "VAN_EX1_408",
            "VAN_EX1_409", "VAN_EX1_410", "VAN_EX1_411", "VAN_EX1_506", "VAN_EX1_531", "VAN_EX1_533", "VAN_EX1_538", "VAN_EX1_539",
            "VAN_EX1_543", "VAN_EX1_544", "VAN_EX1_554", "VAN_EX1_556", "VAN_EX1_557", "VAN_EX1_558", "VAN_EX1_560", "VAN_EX1_561",
            "VAN_EX1_562", "VAN_EX1_564", "VAN_EX1_565", "VAN_EX1_567", "VAN_EX1_570", "VAN_EX1_575", "VAN_EX1_578", "VAN_EX1_581",
            "VAN_EX1_582", "VAN_EX1_583", "VAN_EX1_584", "VAN_EX1_586", "VAN_EX1_590", "VAN_EX1_593", "VAN_EX1_597", "VAN_EX1_604",
            "VAN_EX1_607", "VAN_EX1_612", "VAN_EX1_616", "VAN_EX1_617", "VAN_NEW1_004", "VAN_NEW1_005", "VAN_NEW1_011", "VAN_NEW1_012",
            "VAN_NEW1_016", "VAN_NEW1_017", "VAN_NEW1_018", "VAN_NEW1_019", "VAN_NEW1_022", "VAN_NEW1_023", "VAN_NEW1_024", "VAN_NEW1_025",
            "VAN_NEW1_026", "VAN_NEW1_027", "VAN_NEW1_029", "VAN_NEW1_036", "VAN_NEW1_037", "VAN_NEW1_038", "VAN_NEW1_040", "VAN_NEW1_041",
            "VAN_tt_010", "WC_037", "WC_042", "WC_701", "WON_010", "WON_012", "WON_022", "WON_023",
            "WON_031", "WON_037", "WON_045", "WON_046", "WON_048", "WON_049", "WON_061", "WON_062",
            "WON_067", "WON_073", "WON_075", "WON_081", "WON_083", "WON_084", "WON_086", "WON_096",
            "WON_098", "WON_100", "WON_108", "WON_111", "WON_118", "WON_127", "WON_128", "WON_130",
            "WON_131", "WON_133", "WON_134", "WON_136", "WON_137", "WON_141", "WON_145", "WON_303",
            "WON_305", "WON_306", "WON_307", "WON_308", "WON_310", "WON_311", "WON_312", "WON_313",
            "WON_315", "WON_321", "WON_324", "WON_325", "WON_326", "WON_328", "WON_330", "WON_331",
            "WON_332", "WON_334", "WON_335", "WON_337", "WON_338", "WON_339", "WON_340", "WON_347",
            "WON_351", "WON_366", "WW_329", "WW_376", "WW_382", "YOD_003", "YOD_026", "YOP_001",
            "YOP_031", "YOP_034",
        });

        /// <summary>Wave 2, ordinal (the batches add to it; collectible cards only).</summary>
        public static IReadOnlyList<string> Wave2 { get; } = Array.AsReadOnly(new[]
        {
            "AV_102", "AV_130", "AV_133", "AV_134", "AV_201", "AV_213", "AV_218", "AV_238",
            "AV_261", "AV_266", "AV_285", "AV_291", "AV_298", "AV_308", "AV_309", "AV_325",
            "AV_335", "AV_704", "BAR_026", "BAR_027", "BAR_032", "BAR_045", "BAR_061", "BAR_064",
            "BAR_065", "BAR_069", "BAR_082", "BAR_309", "BAR_533", "BAR_534", "BAR_535", "BAR_537",
            "BAR_745", "BAR_750", "BAR_844", "BAR_881", "BAR_910", "BT_100", "BT_101", "BT_124",
            "BT_131", "BT_142", "BT_160", "BT_202", "BT_205", "BT_212", "BT_213", "BT_233",
            "BT_235", "BT_252", "BT_253", "BT_257", "BT_262", "BT_271", "BT_481", "BT_487",
            "BT_512", "BT_514", "BT_714", "BT_715", "BT_716", "BT_720", "BT_722", "BT_723",
            "BT_727", "BT_729", "BT_732", "BT_734", "BT_740", "BT_814", "CORE_BAR_535", "CORE_BT_235",
            "CORE_BT_271", "CORE_BT_514", "CORE_CS3_012", "CORE_CS3_021", "CORE_DMF_057", "CORE_DMF_060", "CORE_DMF_522", "CORE_EX1_194",
            "CORE_EX1_195", "CORE_ICC_466", "CORE_ICC_910", "CORE_LOOT_051", "CORE_LOOT_507", "CORE_MAW_020", "CORE_ONY_024", "CORE_REV_251",
            "CORE_REV_307", "CORE_REV_313", "CORE_REV_319", "CORE_REV_338", "CORE_REV_510", "CORE_REV_511", "CORE_REV_517", "CORE_REV_837",
            "CORE_REV_838", "CORE_REV_845", "CORE_REV_930", "CORE_REV_952", "CORE_RLK_042", "CORE_SCH_158", "CORE_SCH_312", "CORE_SW_030",
            "CORE_SW_094", "CORE_SW_107", "CORE_SW_441", "CORE_TOY_103", "CORE_WON_142", "CS3_012", "CS3_013", "CS3_017",
            "CS3_021", "CS3_034", "DED_521", "DEEP_003", "DEEP_030", "DEEP_034", "DMF_056", "DMF_057",
            "DMF_060", "DMF_062", "DMF_066", "DMF_070", "DMF_071", "DMF_091", "DMF_103", "DMF_110",
            "DMF_119", "DMF_122", "DMF_189", "DMF_191", "DMF_195", "DMF_227", "DMF_519", "DMF_522",
            "DMF_530", "DMF_531", "DMF_532", "DMF_702", "DMF_704", "DMF_732", "ETC_072", "ETC_081",
            "ETC_086", "ETC_105", "ETC_326", "ETC_328", "ETC_379", "ETC_410", "ETC_418", "EX1_194",
            "EX1_195", "GDB_320", "GDB_457", "GDB_864", "GDB_875", "GDB_877", "GDB_883", "GDB_902",
            "JAM_002", "JAM_005", "JAM_006", "JAM_013", "JAM_021", "JAM_027", "JAM_028", "JAM_034",
            "LEG_CS3_013", "LEG_CS3_017", "LEG_CS3_034", "LEG_RLK_125", "LEG_RLK_705", "MAW_020", "MAW_028", "MIS_100",
            "MIS_314", "MIS_705", "MIS_903", "NX2_009", "NX2_012", "NX2_024", "NX2_050", "ONY_007",
            "ONY_011", "ONY_019", "ONY_024", "ONY_025", "ONY_035", "REV_251", "REV_307", "REV_313",
            "REV_319", "REV_338", "REV_510", "REV_511", "REV_517", "REV_837", "REV_838", "REV_845",
            "REV_930", "REV_952", "RLK_029", "RLK_042", "RLK_104", "RLK_119", "RLK_125", "RLK_207",
            "RLK_512", "RLK_532", "RLK_535", "RLK_539", "RLK_547", "RLK_550", "RLK_551", "RLK_573",
            "RLK_590", "RLK_705", "RLK_818", "RLK_821", "RLK_825", "RLK_910", "RLK_915", "RLK_916",
            "RLK_918", "RLK_921", "RLK_922", "RLK_926", "SCH_133", "SCH_138", "SCH_158", "SCH_233",
            "SCH_237", "SCH_244", "SCH_245", "SCH_270", "SCH_300", "SCH_301", "SCH_312", "SCH_333",
            "SCH_350", "SCH_427", "SCH_525", "SCH_526", "SCH_535", "SCH_623", "SCH_705", "SCH_711",
            "SW_006", "SW_030", "SW_040", "SW_046", "SW_054", "SW_059", "SW_062", "SW_063",
            "SW_067", "SW_071", "SW_086", "SW_090", "SW_093", "SW_094", "SW_107", "SW_314",
            "SW_315", "SW_321", "SW_412", "SW_437", "SW_441", "SW_452", "TID_075", "TID_716",
            "TOY_000", "TOY_006", "TOY_028", "TOY_103", "TOY_356", "TOY_381", "TOY_500", "TOY_503",
            "TOY_514", "TOY_516", "TOY_517", "TOY_605", "TOY_606", "TOY_642", "TOY_644", "TOY_646",
            "TOY_670", "TOY_714", "TOY_808", "TOY_877", "TOY_883", "TOY_895", "TOY_908", "TSC_001",
            "TSC_002", "TSC_007", "TSC_013", "TSC_647", "TSC_935", "TSC_938", "TSC_952", "TSC_960",
            "TSC_963", "TTN_080", "TTN_456", "TTN_466", "TTN_467", "TTN_700", "TTN_754", "TTN_832",
            "TTN_835", "TTN_854", "VAC_327", "VAC_330", "VAC_430", "VAC_436", "VAC_460", "VAC_512",
            "VAC_915", "VAC_934", "VAC_958", "VAN_CS1_112", "VAN_CS1_113", "VAN_CS1_130", "VAN_CS2_009", "VAN_CS2_012",
            "VAN_CS2_029", "VAN_CS2_032", "VAN_CS2_038", "VAN_CS2_042", "VAN_CS2_045", "VAN_CS2_062", "VAN_CS2_076", "VAN_CS2_077",
            "VAN_CS2_084", "VAN_CS2_088", "VAN_CS2_089", "VAN_CS2_093", "VAN_CS2_094", "VAN_CS2_097", "VAN_CS2_122", "VAN_CS2_188",
            "VAN_CS2_203", "VAN_CS2_221", "VAN_CS2_222", "VAN_CS2_233", "VAN_DS1_175", "VAN_DS1_184", "VAN_EX1_002", "VAN_EX1_005",
            "VAN_EX1_007", "VAN_EX1_009", "VAN_EX1_014", "VAN_EX1_085", "VAN_EX1_093", "VAN_EX1_095", "VAN_EX1_103", "VAN_EX1_110",
            "VAN_EX1_116", "VAN_EX1_129", "VAN_EX1_131", "VAN_EX1_134", "VAN_EX1_145", "VAN_EX1_158", "VAN_EX1_165", "VAN_EX1_169",
            "VAN_EX1_170", "VAN_EX1_248", "VAN_EX1_249", "VAN_EX1_258", "VAN_EX1_259", "VAN_EX1_275", "VAN_EX1_277", "VAN_EX1_284",
            "VAN_EX1_289", "VAN_EX1_294", "VAN_EX1_304", "VAN_EX1_308", "VAN_EX1_309", "VAN_EX1_310", "VAN_EX1_312", "VAN_EX1_319",
            "VAN_EX1_323", "VAN_EX1_334", "VAN_EX1_335", "VAN_EX1_339", "VAN_EX1_354", "VAN_EX1_362", "VAN_EX1_365", "VAN_EX1_383",
            "VAN_EX1_384", "VAN_EX1_390", "VAN_EX1_391", "VAN_EX1_393", "VAN_EX1_399", "VAN_EX1_412", "VAN_EX1_414", "VAN_EX1_507",
            "VAN_EX1_508", "VAN_EX1_509", "VAN_EX1_522", "VAN_EX1_534", "VAN_EX1_536", "VAN_EX1_549", "VAN_EX1_559", "VAN_EX1_571",
            "VAN_EX1_572", "VAN_EX1_573", "VAN_EX1_603", "VAN_EX1_606", "VAN_EX1_608", "VAN_EX1_609", "VAN_EX1_613", "VAN_EX1_614",
            "VAN_EX1_620", "VAN_EX1_622", "VAN_EX1_623", "VAN_EX1_625", "VAN_NEW1_003", "VAN_NEW1_008", "VAN_NEW1_014", "VAN_NEW1_020",
            "VAN_NEW1_021", "VAN_tt_004", "WC_004", "WC_032", "WC_040", "WON_052", "WON_142", "WORK_005",
            "WORK_009", "WORK_010", "WW_080", "WW_300", "WW_336", "WW_351", "WW_366", "WW_391",
            "WW_406", "WW_410", "WW_423", "WW_427", "WW_435", "WW_807", "WW_818", "WW_820",
            "WW_826", "YOD_008", "YOD_016", "YOD_018", "YOD_020", "YOD_043", "YOG_403", "YOP_002",
            "YOP_022", "YOP_026", "YOP_027", "YOP_030", "YOP_033",
        });

        /// <summary>
        /// The rows wave 2 added for its cards' tokens, Choose One options and enchantments, ordinal: not collectible, so in no wave
        /// list, but as new to every keyed table as the cards (<see cref="IsNewRow"/>).
        /// </summary>
        public static IReadOnlyList<string> Wave2Support { get; } = Array.AsReadOnly(new[]
        {
            "AV_130e", "AV_201e", "AV_218t", "AV_261e", "AV_309t", "AV_335e", "BAR_045e", "BAR_061e",
            "BAR_064e", "BAR_533t", "BAR_534e", "BAR_881e", "BT_101e", "BT_124e", "BT_131e", "BT_142e",
            "BT_160e", "BT_160t", "BT_202e", "BT_205e", "BT_212e", "BT_213e", "BT_253e", "BT_257e",
            "BT_262e", "BT_512e", "BT_715e", "BT_716e", "BT_720e", "BT_814e", "CS3_012e", "CS3_017e",
            "DMF_056e", "DMF_057o", "DMF_061t2", "DMF_071e", "DMF_091e2", "DMF_119e", "DMF_189e", "DMF_530e",
            "DMF_531e", "DMF_702e", "ETC_105e", "ETC_379e", "ETC_379e2", "ETC_379t", "ETC_410e", "EX1_194e",
            "EX1_195e", "GDB_457e1", "GDB_875e", "GDB_877e", "JAM_006e", "JAM_013e", "JAM_027a", "JAM_027ae",
            "JAM_027b", "JAM_027be", "JAM_034e", "MAW_028e2", "MIS_100e", "MIS_100e1", "NX2_012e", "ONY_019e",
            "ONY_025e", "REV_313e", "REV_319e", "REV_336t2", "REV_338e", "REV_930e", "RLK_025o", "RLK_207e",
            "RLK_547e", "RLK_550e", "RLK_550e2", "RLK_705t", "RLK_910e", "RLK_916e", "RLK_918e", "RLK_918e2",
            "RLK_922e", "SCH_138e", "SCH_138e2", "SCH_158e", "SCH_233e", "SCH_237e", "SCH_270e", "SCH_300e",
            "SCH_301e", "SCH_312e", "SCH_333e", "SCH_526e", "SCH_705t", "SW_054e", "SW_059e", "SW_063e",
            "SW_071e", "SW_086e", "SW_093e", "SW_315e", "SW_321e", "SW_437e", "TOY_028e", "TOY_877e1",
            "TOY_895e", "TSC_647e", "TTN_080e1", "TTN_700e1", "TTN_754e", "TTN_854e", "VAC_327e", "VAC_915e",
            "VAN_CS2_009e", "VAN_EX1_110t", "VAN_EX1_145o", "VAN_EX1_165a", "VAN_EX1_165b", "VAN_EX1_165t1", "VAN_EX1_165t2", "VAN_EX1_507e",
            "VAN_EX1_573a", "VAN_EX1_573b", "VAN_EX1_tk11", "VAN_EX1_tk9b", "VAN_NEW1_008a", "VAN_NEW1_008b", "VAN_TU4e_002t", "WC_004t",
            "WON_142e", "WORK_005e", "WW_351e", "WW_423e", "WW_435e", "WW_807e", "WW_818e", "YOD_018e",
            "YOP_022e", "YOP_026e",
        });

        /// <summary>Wave 3, ordinal (the chunks add to it; collectible cards only; the same ids as overrides `waves` entry 3).</summary>
        public static IReadOnlyList<string> Wave3 { get; } = Array.AsReadOnly(new[]
        {
            "AV_400", "AV_661", "BAR_048", "BT_156", "BT_258", "CORE_AT_011", "CORE_AT_021", "CORE_AT_053",
            "CORE_AT_075", "CORE_BOT_568", "CORE_CFM_605", "CORE_CFM_606", "CORE_CS2_089", "CORE_CS2_097", "CORE_DAL_721", "CORE_DRG_026",
            "CORE_DRG_226", "CORE_DRG_229", "CORE_EX1_084", "CORE_EX1_164", "CORE_EX1_165", "CORE_EX1_178", "CORE_EX1_248", "CORE_EX1_258",
            "CORE_EX1_573", "CORE_EX1_625", "CORE_GIL_653", "CORE_GIL_663", "CORE_GIL_667", "CORE_ICC_047", "CORE_ICC_051", "CORE_ICC_314",
            "CORE_ICC_832", "CORE_ICC_849", "CORE_ICC_854", "CORE_ICC_856", "CORE_KAR_036", "CORE_KAR_076", "CORE_LOE_076", "CORE_LOOT_204",
            "CORE_NEW1_008", "CORE_UNG_034", "CORE_UNG_817", "CORE_UNG_833", "CORE_VAN_EX1_572", "DEEP_026", "DRG_010", "DRG_020",
            "DRG_023", "DRG_024", "DRG_026", "DRG_061", "DRG_065", "DRG_066", "DRG_067", "DRG_070",
            "DRG_073", "DRG_079", "DRG_081", "DRG_084", "DRG_102", "DRG_106", "DRG_107", "DRG_206",
            "DRG_211", "DRG_213", "DRG_215", "DRG_216", "DRG_226", "DRG_229", "DRG_239", "DRG_256",
            "DRG_301", "DRG_309", "DRG_310", "DRG_312", "DRG_313", "DRG_403", "DRG_500", "ETC_717",
            "EX1_154", "EX1_160", "GVG_112", "GVG_122", "JAM_020", "LOE_023", "ONY_018", "REV_308",
            "SW_033", "SW_061", "TRL_345", "TRL_532", "TSC_650", "ULD_133", "ULD_165", "ULD_168",
            "ULD_171", "ULD_178", "ULD_183", "ULD_184", "ULD_190", "ULD_191", "ULD_193", "ULD_271",
            "ULD_272", "ULD_280", "ULD_450", "ULD_723", "VAN_CS2_003", "VAN_CS2_004", "VAN_CS2_007", "VAN_CS2_008",
            "VAN_CS2_013", "VAN_CS2_022", "VAN_CS2_023", "VAN_CS2_024", "VAN_CS2_025", "VAN_CS2_026", "VAN_CS2_028", "VAN_CS2_031",
            "VAN_CS2_033", "VAN_CS2_037", "VAN_CS2_039", "VAN_CS2_041", "VAN_CS2_057", "VAN_CS2_061", "VAN_CS2_063", "VAN_CS2_074",
            "VAN_CS2_080", "VAN_CS2_087", "VAN_CS2_092", "VAN_CS2_103", "VAN_CS2_118", "VAN_CS2_231", "VAN_CS2_234", "VAN_CS2_236",
            "VAN_DS1_055", "VAN_DS1_185", "VAN_DS1_233", "VAN_EX1_001", "VAN_EX1_012", "VAN_EX1_016", "VAN_EX1_059", "VAN_EX1_084",
            "VAN_EX1_097", "VAN_EX1_105", "VAN_EX1_112", "VAN_EX1_128", "VAN_EX1_132", "VAN_EX1_136", "VAN_EX1_144", "VAN_EX1_154",
            "VAN_EX1_155", "VAN_EX1_160", "VAN_EX1_161", "VAN_EX1_164", "VAN_EX1_166", "VAN_EX1_173", "VAN_EX1_178", "VAN_EX1_238",
            "VAN_EX1_241", "VAN_EX1_243", "VAN_EX1_245", "VAN_EX1_246", "VAN_EX1_250", "VAN_EX1_251", "VAN_EX1_279", "VAN_EX1_283",
            "VAN_EX1_287", "VAN_EX1_295", "VAN_EX1_298", "VAN_EX1_302", "VAN_EX1_303", "VAN_EX1_316", "VAN_EX1_317", "VAN_EX1_320",
            "VAN_EX1_332", "VAN_EX1_345", "VAN_EX1_349", "VAN_EX1_350", "VAN_EX1_355", "VAN_EX1_363", "VAN_EX1_371", "VAN_EX1_379",
            "VAN_EX1_382", "VAN_EX1_405", "VAN_EX1_537", "VAN_EX1_563", "VAN_EX1_577", "VAN_EX1_587", "VAN_EX1_591", "VAN_EX1_594",
            "VAN_EX1_595", "VAN_EX1_596", "VAN_EX1_610", "VAN_EX1_611", "VAN_EX1_619", "VAN_EX1_621", "VAN_EX1_624", "VAN_EX1_626",
            "VAN_NEW1_007", "VAN_NEW1_010", "VAN_NEW1_030", "VAN_NEW1_031", "WON_003", "WON_009", "WON_011", "WON_018",
            "WON_021", "WON_024", "WON_025", "WON_029", "WON_033", "WON_035", "WON_036", "WON_038",
            "WON_056", "WON_057", "WON_058", "WON_063", "WON_070", "WON_071", "WON_076", "WON_082",
            "WON_085", "WON_093", "WON_095", "WON_097", "WON_099", "WON_105", "WON_110", "WON_114",
            "WON_117", "WON_124", "WON_125", "WON_135", "WON_162", "WON_300", "WON_302", "WON_304",
            "WON_309", "WON_314", "WON_316", "WON_320", "WON_322", "WON_323", "WON_329", "WON_333",
            "WON_336", "WON_341", "WON_342", "WON_344", "WON_350", "WON_365", "WW_374", "YOG_082",
            "YOP_021",
        });

        /// <summary>
        /// The rows wave 3 added for its cards' Choose One options, tokens and enchantments, ordinal (as <see cref="Wave2Support"/>).
        /// A row the file already had that a wave-3 card names (an enchantment stub such as ULD_183e) gains its definition with the
        /// card and is no row of the wave.
        /// </summary>
        public static IReadOnlyList<string> Wave3Support { get; } = Array.AsReadOnly(new[]
        {
            "AV_661e2", "BT_737e", "ETC_717e", "ETC_717t", "ETC_717te", "VAN_CS2_103e2", "VAN_EX1_166a", "VAN_EX1_166b",
            "VAN_EX1_178a", "VAN_EX1_178b", "WON_009e", "WON_011e", "WON_056e", "WON_076t", "WON_093e", "WON_099e",
            "WON_105e", "WON_110e", "WON_117e", "WON_344e", "YOG_082e",
        });

        /// <summary>
        /// The wave-3 cards whose rows the file already had (unscripted stubs until their wave), ordinal: rows, identity keys and
        /// (having had no callback) continuation keys stay what they were (<see cref="PriorRows"/>).
        /// </summary>
        public static IReadOnlyList<string> Wave3PriorRows { get; } = Array.AsReadOnly(new[]
        {
            "CORE_VAN_EX1_572", "DRG_010", "DRG_020", "DRG_023", "DRG_024", "DRG_026", "DRG_061", "DRG_065",
            "DRG_066", "DRG_067", "DRG_070", "DRG_073", "DRG_079", "DRG_081", "DRG_084", "DRG_102",
            "DRG_106", "DRG_107", "DRG_206", "DRG_211", "DRG_213", "DRG_215", "DRG_216", "DRG_226",
            "DRG_229", "DRG_239", "DRG_256", "DRG_301", "DRG_309", "DRG_310", "DRG_312", "DRG_313",
            "DRG_403", "DRG_500", "EX1_154", "EX1_160", "GVG_112", "GVG_122", "LOE_023", "TRL_345",
            "TRL_532", "ULD_133", "ULD_165", "ULD_168", "ULD_171", "ULD_178", "ULD_183", "ULD_184",
            "ULD_190", "ULD_191", "ULD_193", "ULD_271", "ULD_272", "ULD_280", "ULD_450", "ULD_723",
        });

        /// <summary>
        /// Wave 4 (2026-11-30, in batches), ordinal: Descent of Dragons, Saviors of Uldum and Year of the Dragon cards and a few older
        /// ones with effect wording the engine had no card for, scripted from the engine's tasks (Wave4M1CardsGen; batches M2, M3 and M4 add
        /// Outland, Scholomance, Darkmoon Faire, Legacy and Forged in the Barrens cards in their own files; the lists below are one sorted list). Same ids as overrides `waves` entry 4. Collectible cards only.
        /// </summary>
        public static IReadOnlyList<string> Wave4 { get; } = Array.AsReadOnly(new string[]
        {
            // M1 BEGIN
            "AT_067", "AV_100", "AV_101", "AV_108", "AV_109", "AV_112", "AV_114", "AV_116",
            "AV_118", "AV_119", "AV_125", "AV_126", "AV_127", "AV_128", "AV_129", "AV_135",
            "AV_136", "AV_137", "AV_138", "AV_139", "AV_141t", "AV_142t", "AV_145", "AV_147",
            "AV_200", "AV_203", "AV_207", "AV_210", "AV_211", "AV_219", "AV_222", "AV_223",
            "AV_226", "AV_250", "AV_251", "AV_255", "AV_256", "AV_257", "AV_260", "AV_262",
            "AV_264", "AV_265", "AV_267", "AV_268", "AV_269", "AV_277", "AV_281", "AV_282",
            "AV_284", "AV_286", "AV_290", "AV_292", "AV_294", "AV_295", "AV_296", "AV_312",
            "AV_316", "AV_317", "AV_321", "AV_322", "AV_323", "AV_324", "AV_326", "AV_328",
            "AV_329", "AV_330", "AV_331", "AV_333", "AV_334", "AV_336", "AV_338", "AV_339",
            "AV_341", "AV_342", "AV_343", "AV_344", "AV_345", "AV_360", "AV_401", "AV_403",
            "AV_601", "AV_657", "AV_660", "AV_664", "AV_710", "AV_711", "BAR_030", "BAR_033",
            "BAR_034", "BAR_035", "BAR_037", "BAR_038", "BAR_040", "BAR_041", "BAR_042", "BAR_043",
            "BAR_044", "BAR_060", "BAR_062", "BAR_063", "BAR_072", "BAR_074", "BAR_075", "BAR_076",
            "BAR_077", "BAR_080", "BAR_081", "BAR_305", "BAR_306", "BAR_307", "BAR_308", "BAR_312",
            "BAR_314", "BAR_315", "BAR_316", "BAR_317", "BAR_318", "BAR_319", "BAR_321", "BAR_322",
            "BAR_324", "BAR_325", "BAR_326", "BAR_327", "BAR_328", "BAR_329", "BAR_330", "BAR_333",
            "BAR_430", "BAR_536", "BAR_539", "BAR_540", "BAR_542", "BAR_544", "BAR_545", "BAR_546",
            "BAR_547", "BAR_549", "BAR_550", "BAR_551", "BAR_552", "BAR_705", "BAR_720", "BAR_721",
            "BAR_735", "BAR_743", "BAR_744", "BAR_748", "BAR_751", "BAR_841", "BAR_842", "BAR_845",
            "BAR_846", "BAR_847", "BAR_848", "BAR_854", "BAR_860", "BAR_871", "BAR_873", "BAR_875",
            "BAR_876", "BAR_879", "BAR_880", "BAR_888", "BAR_890", "BAR_891", "BAR_902", "BAR_911",
            "BAR_912", "BAR_913", "BAR_914", "BAR_915", "BAR_916", "BAR_917", "BAR_918", "BAR_919",
            "BE_EVENT_103", "BG31_BOB", "BT_002", "BT_003", "BT_004", "BT_006", "BT_008", "BT_009",
            "BT_010", "BT_011", "BT_014", "BT_018", "BT_019", "BT_020", "BT_021", "BT_022",
            "BT_024", "BT_025", "BT_026", "BT_028", "BT_036", "BT_042", "BT_102", "BT_106",
            "BT_109", "BT_110", "BT_113", "BT_114", "BT_115", "BT_117", "BT_121", "BT_123",
            "BT_126", "BT_127", "BT_128", "BT_129", "BT_130", "BT_132", "BT_133", "BT_134",
            "BT_135", "BT_136", "BT_138", "BT_140", "BT_155", "BT_159", "BT_163", "BT_173",
            "BT_175", "BT_188", "BT_190", "BT_196", "BT_197", "BT_198", "BT_199", "BT_203",
            "BT_210", "BT_211", "BT_214", "BT_230", "BT_249", "BT_254", "BT_255", "BT_256",
            "BT_291", "BT_300", "BT_301", "BT_302", "BT_304", "BT_305", "BT_306", "BT_307",
            "BT_309", "BT_323", "BT_334", "BT_341", "BT_352", "BT_354", "BT_355", "BT_407",
            "BT_427", "BT_429", "BT_430", "BT_486", "BT_488", "BT_490", "BT_495", "BT_496",
            "BT_509", "BT_601", "BT_702", "BT_703", "BT_707", "BT_709", "BT_710", "BT_711",
            "BT_713", "BT_717", "BT_721", "BT_724", "BT_726", "BT_728", "BT_730", "BT_731",
            "BT_733", "BT_735", "BT_737", "BT_752", "BT_753", "BT_761", "BT_850", "BT_922",
            "BT_934", "BT_937", "CORE_AV_226", "CORE_AV_328", "CORE_BAR_330", "CORE_BAR_551", "CORE_BT_018", "CORE_BT_036",
            "CORE_BT_115", "CORE_BT_117", "CORE_BT_134", "CORE_BT_188", "CORE_BT_304", "CORE_BT_323", "CORE_BT_334", "CORE_BT_355",
            "CORE_BT_427", "CORE_BT_429", "CORE_BT_430", "CORE_BT_707", "CORE_BT_922", "CORE_CS3_002", "CORE_CS3_003", "CORE_CS3_005",
            "CORE_CS3_008", "CORE_CS3_009", "CORE_CS3_016", "CORE_CS3_019", "CORE_CS3_027", "CORE_CS3_029", "CORE_DED_009", "CORE_DMF_058",
            "CORE_DMF_194", "CORE_DMF_224", "CORE_DMF_231", "CORE_DMF_238", "CORE_DMF_240", "CORE_DMF_521", "CORE_DMF_709", "CORE_DMF_733",
            "CORE_DMF_734", "CORE_DRG_095", "CORE_FIX_SW_084", "CORE_GIFT_02", "CORE_GIFT_03", "CORE_GIFT_05", "CORE_GIFT_06", "CORE_GIFT_07",
            "CORE_GIFT_08", "CORE_GIFT_09", "CORE_GIFT_10", "CORE_GIFT_11", "CORE_GIFT_12", "CORE_MAW_001", "CORE_MAW_002", "CORE_MAW_004",
            "CORE_MAW_005", "CORE_MAW_008", "CORE_MAW_010", "CORE_MAW_011", "CORE_MAW_013", "CORE_MAW_015", "CORE_MAW_016", "CORE_MAW_017",
            "CORE_MAW_018", "CORE_MAW_019", "CORE_MAW_022", "CORE_MAW_024", "CORE_MAW_025", "CORE_MAW_026", "CORE_MAW_027", "CORE_MAW_029",
            "CORE_MAW_030", "CORE_MAW_032", "CORE_MAW_034", "CORE_MAW_101", "CORE_REV_012", "CORE_REV_014", "CORE_REV_015", "CORE_REV_016",
            "CORE_REV_020", "CORE_REV_021", "CORE_REV_239", "CORE_REV_240", "CORE_REV_247", "CORE_REV_248", "CORE_REV_249", "CORE_REV_250",
            "CORE_REV_253", "CORE_REV_290", "CORE_REV_310", "CORE_REV_311", "CORE_REV_314", "CORE_REV_316", "CORE_REV_318", "CORE_REV_332",
            "CORE_REV_333", "CORE_REV_334", "CORE_REV_351", "CORE_REV_356", "CORE_REV_360", "CORE_REV_361", "CORE_REV_362", "CORE_REV_363",
            "CORE_REV_364", "CORE_REV_365", "CORE_REV_369", "CORE_REV_372", "CORE_REV_373", "CORE_REV_374", "CORE_REV_375", "CORE_REV_378",
            "CORE_REV_504", "CORE_REV_505", "CORE_REV_506", "CORE_REV_508", "CORE_REV_509", "CORE_REV_513", "CORE_REV_514", "CORE_REV_515",
            "CORE_REV_516", "CORE_REV_602", "CORE_REV_750", "CORE_REV_825", "CORE_REV_826", "CORE_REV_827", "CORE_REV_828", "CORE_REV_834",
            "CORE_REV_839", "CORE_REV_840", "CORE_REV_841", "CORE_REV_842", "CORE_REV_900", "CORE_REV_901", "CORE_REV_916", "CORE_REV_917",
            "CORE_REV_921", "CORE_REV_923", "CORE_REV_924", "CORE_REV_931", "CORE_REV_934", "CORE_REV_936", "CORE_REV_939", "CORE_REV_940",
            "CORE_REV_943", "CORE_REV_945", "CORE_REV_947", "CORE_REV_948", "CORE_REV_950", "CORE_REV_951", "CORE_REV_955", "CORE_REV_960",
            "CORE_REV_961", "CORE_REV_983", "CORE_RLK_012", "CORE_RLK_035", "CORE_RLK_051", "CORE_RLK_122", "CORE_RLK_504", "CORE_RLK_740",
            "CORE_RLK_741", "CORE_SCH_160", "CORE_SCH_706", "CORE_SW_080", "CORE_SW_085", "CORE_SW_114", "CORE_SW_431", "CORE_SW_448",
            "CORE_TOY_100", "CORE_TOY_102", "CORE_TSC_217", "CORE_TSC_827", "CORE_WON_065", "CORE_YOD_006", "CORE_YOP_032", "CS3_002",
            "CS3_003", "CS3_005", "CS3_008", "CS3_009", "CS3_015", "CS3_016", "CS3_019", "CS3_027",
            "CS3_028", "CS3_029", "CS3_031", "CS3_032", "CS3_033", "CS3_036", "DAL_742", "DED_001",
            "DED_002", "DED_003", "DED_004", "DED_005", "DED_006", "DED_007", "DED_008", "DED_009",
            "DED_500", "DED_501", "DED_502", "DED_503", "DED_504", "DED_505", "DED_506", "DED_507",
            "DED_508", "DED_509", "DED_510", "DED_511", "DED_512", "DED_513", "DED_514", "DED_515",
            "DED_516", "DED_517", "DED_518", "DED_519", "DED_522", "DED_523", "DED_524", "DED_525",
            "DED_527", "DEEP_004", "DEEP_005", "DEEP_008", "DEEP_010", "DEEP_011", "DEEP_014", "DEEP_016",
            "DEEP_020", "DEEP_021", "DEEP_023", "DEEP_025", "DEEP_031", "DEEP_032", "DEEP_035", "DEEP_036",
            "DEEP_037", "DMF_002", "DMF_004", "DMF_053", "DMF_055", "DMF_058", "DMF_065", "DMF_069",
            "DMF_075", "DMF_079", "DMF_081", "DMF_084", "DMF_085", "DMF_086", "DMF_087", "DMF_088",
            "DMF_089", "DMF_100", "DMF_102", "DMF_104", "DMF_106", "DMF_107", "DMF_109", "DMF_111",
            "DMF_113", "DMF_115", "DMF_116", "DMF_120", "DMF_121", "DMF_123", "DMF_125", "DMF_187",
            "DMF_194", "DMF_202", "DMF_217", "DMF_219", "DMF_221", "DMF_222", "DMF_223", "DMF_224",
            "DMF_225", "DMF_226", "DMF_229", "DMF_230", "DMF_231", "DMF_235", "DMF_236", "DMF_237",
            "DMF_238", "DMF_240", "DMF_241", "DMF_249", "DMF_512", "DMF_513", "DMF_514", "DMF_515",
            "DMF_516", "DMF_518", "DMF_520", "DMF_521", "DMF_523", "DMF_524", "DMF_525", "DMF_528",
            "DMF_529", "DMF_533", "DMF_534", "DMF_700", "DMF_705", "DMF_706", "DMF_707", "DMF_708",
            "DMF_709", "DMF_733", "DMF_734", "DRG_006", "DRG_007", "DRG_022", "DRG_025", "DRG_033",
            "DRG_034", "DRG_035", "DRG_036", "DRG_049", "DRG_055", "DRG_056", "DRG_057", "DRG_058",
            "DRG_059", "DRG_060", "DRG_062", "DRG_063", "DRG_064", "DRG_071", "DRG_072", "DRG_074",
            "DRG_075", "DRG_076", "DRG_077", "DRG_078", "DRG_088", "DRG_089", "DRG_091", "DRG_092",
            "DRG_095", "DRG_096", "DRG_104", "DRG_109", "DRG_201", "DRG_204", "DRG_207", "DRG_209",
            "DRG_223", "DRG_224", "DRG_231", "DRG_232", "DRG_233", "DRG_235", "DRG_254", "DRG_257",
            "DRG_304", "DRG_307", "DRG_311", "DRG_314", "DRG_315", "DRG_318", "DRG_320", "DRG_322",
            "DRG_402", "ETC_026", "ETC_028", "ETC_029", "ETC_034", "ETC_035", "ETC_068", "ETC_069",
            "ETC_070", "ETC_071", "ETC_073", "ETC_074", "ETC_076", "ETC_077", "ETC_078", "ETC_079",
            "ETC_082", "ETC_084", "ETC_087", "ETC_089", "ETC_098", "ETC_101", "ETC_102", "ETC_103",
            "ETC_104", "ETC_106", "ETC_110", "ETC_121", "ETC_200", "ETC_201", "ETC_208", "ETC_305",
            "ETC_312", "ETC_314", "ETC_317", "ETC_320", "ETC_321", "ETC_324", "ETC_330", "ETC_335",
            "ETC_336", "ETC_337", "ETC_349", "ETC_350", "ETC_355", "ETC_356", "ETC_358", "ETC_359",
            "ETC_362", "ETC_367", "ETC_370", "ETC_371", "ETC_372", "ETC_375", "ETC_384", "ETC_388",
            "ETC_395", "ETC_398", "ETC_399", "ETC_405", "ETC_408", "ETC_411", "ETC_413", "ETC_417",
            "ETC_419", "ETC_420", "ETC_422", "ETC_423", "ETC_425", "ETC_427", "ETC_449", "ETC_506",
            "ETC_518", "ETC_520", "ETC_521", "ETC_522", "ETC_526", "ETC_528", "ETC_532", "ETC_533",
            "ETC_534", "ETC_535", "ETC_536", "ETC_540", "ETC_742", "ETC_813", "ETC_832", "ETC_833",
            "ETC_836", "ETC_838", "ETC_840", "EX1_196", "GDB_113", "GDB_117", "GDB_119", "GDB_122",
            "GDB_123", "GDB_125", "GDB_126", "GDB_132", "GDB_135", "GDB_137", "GDB_138", "GDB_139",
            "GDB_141", "GDB_227", "GDB_228", "GDB_229", "GDB_230", "GDB_231", "GDB_232", "GDB_233",
            "GDB_235", "GDB_301", "GDB_302", "GDB_303", "GDB_305", "GDB_321", "GDB_331", "GDB_333",
            "GDB_343", "GDB_435", "GDB_440", "GDB_443", "GDB_444", "GDB_445", "GDB_450", "GDB_451",
            "GDB_455", "GDB_456", "GDB_460", "GDB_461", "GDB_464", "GDB_467", "GDB_468", "GDB_471",
            "GDB_473", "GDB_477", "GDB_478", "GDB_479", "GDB_720", "GDB_721", "GDB_722", "GDB_723",
            "GDB_726", "GDB_840", "GDB_844", "GDB_846", "GDB_851", "GDB_852", "GDB_857", "GDB_861",
            "GDB_862", "GDB_863", "GDB_874", "GDB_878", "GDB_881", "GDB_882", "GDB_901", "GIFT_02",
            "GIFT_03", "GIFT_05", "GIFT_06", "GIFT_07", "GIFT_08", "GIFT_09", "GIFT_10", "GIFT_11",
            "GIFT_12", "GVG_016", "GVG_077", "GVG_092", "JAM_001", "JAM_003", "JAM_004", "JAM_008",
            "JAM_009", "JAM_011", "JAM_014", "JAM_016", "JAM_019", "JAM_022", "JAM_023", "JAM_026",
            "JAM_029", "JAM_030", "JAM_031", "JAM_032", "JAM_035", "JAM_036", "LEG_CS3_015", "LEG_CS3_028",
            "LEG_CS3_031", "LEG_CS3_032", "LEG_CS3_033", "LEG_CS3_036", "LEG_RLK_034", "LEG_RLK_039", "LEG_RLK_071", "LEG_RLK_077",
            "LEG_RLK_079", "LEG_RLK_082", "LEG_RLK_085", "LEG_RLK_101", "LEG_RLK_115", "LEG_RLK_224", "LEG_RLK_226", "LEG_RLK_710",
            "LEG_RLK_715", "LEG_RLK_744", "LEG_RLK_752", "LEG_RLK_753", "LOE_073", "LOE_118", "MAW_001", "MAW_002",
            "MAW_004", "MAW_005", "MAW_008", "MAW_010", "MAW_011", "MAW_013", "MAW_015", "MAW_016",
            "MAW_017", "MAW_018", "MAW_019", "MAW_022", "MAW_024", "MAW_025", "MAW_026", "MAW_027",
            "MAW_029", "MAW_030", "MAW_032", "MAW_034", "MAW_101", "MIS_026", "MIS_101", "MIS_104",
            "MIS_105", "MIS_107", "MIS_301", "MIS_302", "MIS_303", "MIS_308", "MIS_700", "MIS_701",
            "MIS_703", "MIS_707", "MIS_708", "MIS_709", "MIS_710", "MIS_711", "MIS_712", "MIS_714",
            "MIS_911", "MIS_919", "NX2_002", "NX2_003", "NX2_004", "NX2_006", "NX2_007", "NX2_008",
            "NX2_013", "NX2_014", "NX2_016", "NX2_017", "NX2_019", "NX2_020", "NX2_023", "NX2_025",
            "NX2_026", "NX2_027", "NX2_029", "NX2_032", "NX2_034", "NX2_035", "NX2_036", "ONY_001",
            "ONY_002", "ONY_004", "ONY_006", "ONY_008", "ONY_009", "ONY_012", "ONY_013", "ONY_016",
            "ONY_017", "ONY_020", "ONY_023", "ONY_026", "ONY_027", "ONY_028", "ONY_029", "ONY_030",
            "ONY_031", "ONY_033", "ONY_034", "ONY_036", "PRO_001", "REV_012", "REV_014", "REV_015",
            "REV_016", "REV_020", "REV_021", "REV_239", "REV_240", "REV_247", "REV_248", "REV_249",
            "REV_250", "REV_253", "REV_290", "REV_310", "REV_311", "REV_314", "REV_316", "REV_318",
            "REV_332", "REV_333", "REV_334", "REV_351", "REV_356", "REV_360", "REV_361", "REV_362",
            "REV_363", "REV_364", "REV_365", "REV_369", "REV_372", "REV_373", "REV_374", "REV_375",
            "REV_378", "REV_504", "REV_505", "REV_506", "REV_508", "REV_509", "REV_513", "REV_514",
            "REV_515", "REV_516", "REV_602", "REV_750", "REV_825", "REV_826", "REV_827", "REV_828",
            "REV_834", "REV_839", "REV_840", "REV_841", "REV_842", "REV_900", "REV_901", "REV_916",
            "REV_917", "REV_921", "REV_923", "REV_924", "REV_931", "REV_934", "REV_936", "REV_939",
            "REV_940", "REV_943", "REV_945", "REV_947", "REV_948", "REV_950", "REV_951", "REV_955",
            "REV_960", "REV_961", "REV_983", "RLK_012", "RLK_015", "RLK_018", "RLK_034", "RLK_035",
            "RLK_038", "RLK_039", "RLK_051", "RLK_056", "RLK_057", "RLK_066", "RLK_070", "RLK_071",
            "RLK_077", "RLK_079", "RLK_082", "RLK_085", "RLK_101", "RLK_110", "RLK_113", "RLK_115",
            "RLK_117", "RLK_120", "RLK_122", "RLK_123", "RLK_206", "RLK_208", "RLK_210", "RLK_211",
            "RLK_212", "RLK_213", "RLK_215", "RLK_216", "RLK_217", "RLK_220", "RLK_224", "RLK_225",
            "RLK_226", "RLK_504", "RLK_516", "RLK_529", "RLK_531", "RLK_533", "RLK_536", "RLK_537",
            "RLK_538", "RLK_540", "RLK_541", "RLK_542", "RLK_543", "RLK_544", "RLK_548", "RLK_552",
            "RLK_553", "RLK_554", "RLK_592", "RLK_593", "RLK_600", "RLK_603", "RLK_605", "RLK_607",
            "RLK_608", "RLK_609", "RLK_650", "RLK_651", "RLK_652", "RLK_653", "RLK_654", "RLK_655",
            "RLK_656", "RLK_658", "RLK_659", "RLK_677", "RLK_710", "RLK_711", "RLK_713", "RLK_715",
            "RLK_730", "RLK_731", "RLK_740", "RLK_741", "RLK_744", "RLK_752", "RLK_753", "RLK_803",
            "RLK_812", "RLK_813", "RLK_815", "RLK_816", "RLK_817", "RLK_819", "RLK_820", "RLK_822",
            "RLK_823", "RLK_824", "RLK_826", "RLK_827", "RLK_828", "RLK_829", "RLK_830", "RLK_831",
            "RLK_832", "RLK_833", "RLK_834", "RLK_843", "RLK_845", "RLK_867", "RLK_900", "RLK_909",
            "RLK_911", "RLK_913", "RLK_914", "RLK_924", "RLK_950", "RLK_956", "RLK_957", "RLK_970",
            "SCH_126", "SCH_135", "SCH_136", "SCH_139", "SCH_142", "SCH_146", "SCH_147", "SCH_149",
            "SCH_160", "SCH_162", "SCH_235", "SCH_247", "SCH_250", "SCH_252", "SCH_253", "SCH_271",
            "SCH_273", "SCH_276", "SCH_279", "SCH_283", "SCH_302", "SCH_307", "SCH_311", "SCH_317",
            "SCH_337", "SCH_340", "SCH_343", "SCH_348", "SCH_352", "SCH_353", "SCH_354", "SCH_355",
            "SCH_356", "SCH_357", "SCH_400", "SCH_422", "SCH_425", "SCH_426", "SCH_428", "SCH_507",
            "SCH_509", "SCH_513", "SCH_514", "SCH_517", "SCH_519", "SCH_521", "SCH_522", "SCH_524",
            "SCH_530", "SCH_533", "SCH_537", "SCH_538", "SCH_539", "SCH_600", "SCH_604", "SCH_606",
            "SCH_607", "SCH_610", "SCH_612", "SCH_613", "SCH_615", "SCH_616", "SCH_617", "SCH_618",
            "SCH_621", "SCH_622", "SCH_700", "SCH_701", "SCH_702", "SCH_703", "SCH_704", "SCH_706",
            "SCH_707", "SCH_708", "SCH_709", "SCH_710", "SCH_714", "SC_001", "SC_008", "SC_009",
            "SC_010", "SC_012", "SC_015", "SC_021", "SC_023", "SC_750", "SC_751", "SC_753",
            "SC_755", "SC_756", "SC_759", "SC_760", "SC_761", "SC_762", "SC_763", "SC_764",
            "SC_783", "SW_001", "SW_003", "SW_012", "SW_021", "SW_023", "SW_024", "SW_025",
            "SW_026", "SW_027", "SW_029", "SW_032", "SW_034", "SW_035", "SW_036", "SW_037",
            "SW_041", "SW_042", "SW_043", "SW_044", "SW_045", "SW_048", "SW_049", "SW_050",
            "SW_056", "SW_057", "SW_060", "SW_064", "SW_065", "SW_069", "SW_070", "SW_073",
            "SW_074", "SW_075", "SW_076", "SW_077", "SW_078", "SW_080", "SW_081", "SW_084",
            "SW_085", "SW_087", "SW_089", "SW_092", "SW_095", "SW_097", "SW_109", "SW_110",
            "SW_111", "SW_112", "SW_113", "SW_114", "SW_115", "SW_305", "SW_306", "SW_307",
            "SW_310", "SW_311", "SW_316", "SW_317", "SW_319", "SW_320", "SW_323", "SW_400",
            "SW_405", "SW_411", "SW_413", "SW_417", "SW_418", "SW_419", "SW_422", "SW_431",
            "SW_432", "SW_434", "SW_436", "SW_440", "SW_443", "SW_444", "SW_445", "SW_446",
            "SW_448", "SW_451", "SW_454", "SW_455", "SW_457", "SW_458", "SW_459", "SW_460",
            "SW_462", "SW_463", "TID_000", "TID_001", "TID_002", "TID_004", "TID_005", "TID_074",
            "TID_077", "TID_078", "TID_080", "TID_085", "TID_098", "TID_704", "TID_706", "TID_707",
            "TID_708", "TID_709", "TID_710", "TID_713", "TID_715", "TID_717", "TID_718", "TID_719",
            "TID_920", "TID_949", "TOY_037", "TOY_046", "TOY_054", "TOY_100", "TOY_102", "TOY_350",
            "TOY_352", "TOY_353", "TOY_354", "TOY_355", "TOY_357", "TOY_358", "TOY_359", "TOY_370",
            "TOY_371", "TOY_372", "TOY_374", "TOY_376", "TOY_377", "TOY_378", "TOY_382", "TOY_383",
            "TOY_384", "TOY_386", "TOY_387", "TOY_390", "TOY_391", "TOY_504", "TOY_505", "TOY_506",
            "TOY_507", "TOY_508", "TOY_510", "TOY_511", "TOY_515", "TOY_518", "TOY_519", "TOY_522",
            "TOY_526", "TOY_529", "TOY_531", "TOY_602", "TOY_603", "TOY_607", "TOY_640", "TOY_641",
            "TOY_643", "TOY_651", "TOY_703", "TOY_716", "TOY_804", "TOY_805", "TOY_806", "TOY_810",
            "TOY_814", "TOY_820", "TOY_821", "TOY_822", "TOY_824", "TOY_826", "TOY_827", "TOY_850",
            "TOY_851", "TOY_878", "TOY_881", "TOY_884", "TOY_886", "TOY_891", "TOY_893", "TOY_894",
            "TOY_896", "TOY_897", "TOY_907", "TOY_913", "TOY_914", "TOY_916", "TOY_960", "TSC_017",
            "TSC_020", "TSC_034", "TSC_039", "TSC_052", "TSC_054", "TSC_055", "TSC_056", "TSC_057",
            "TSC_058", "TSC_060", "TSC_061", "TSC_064", "TSC_067", "TSC_069", "TSC_071", "TSC_072",
            "TSC_073", "TSC_074", "TSC_079", "TSC_085", "TSC_087", "TSC_209", "TSC_211", "TSC_212",
            "TSC_213", "TSC_215", "TSC_217", "TSC_218", "TSC_608", "TSC_609", "TSC_610", "TSC_614",
            "TSC_620", "TSC_630", "TSC_631", "TSC_632", "TSC_633", "TSC_635", "TSC_638", "TSC_640",
            "TSC_641", "TSC_643", "TSC_644", "TSC_645", "TSC_646", "TSC_648", "TSC_649", "TSC_651",
            "TSC_652", "TSC_653", "TSC_657", "TSC_658", "TSC_659", "TSC_702", "TSC_772", "TSC_775",
            "TSC_776", "TSC_823", "TSC_826", "TSC_827", "TSC_828", "TSC_829", "TSC_908", "TSC_912",
            "TSC_913", "TSC_917", "TSC_919", "TSC_922", "TSC_923", "TSC_926", "TSC_927", "TSC_928",
            "TSC_929", "TSC_932", "TSC_933", "TSC_934", "TSC_936", "TSC_939", "TSC_941", "TSC_943",
            "TSC_944", "TSC_945", "TSC_946", "TSC_947", "TSC_948", "TSC_957", "TTN_077", "TTN_078",
            "TTN_081", "TTN_085", "TTN_095", "TTN_441", "TTN_460", "TTN_463", "TTN_465", "TTN_468",
            "TTN_471", "TTN_475", "TTN_476", "TTN_479", "TTN_480", "TTN_481", "TTN_483", "TTN_484",
            "TTN_486", "TTN_487", "TTN_504", "TTN_711", "TTN_713", "TTN_714", "TTN_715", "TTN_716",
            "TTN_719", "TTN_723", "TTN_725", "TTN_728", "TTN_731", "TTN_734", "TTN_735", "TTN_752",
            "TTN_803", "TTN_812", "TTN_831", "TTN_833", "TTN_841", "TTN_852", "TTN_853", "TTN_856",
            "TTN_859", "TTN_860", "TTN_861", "TTN_900", "TTN_907", "TTN_908", "TTN_921", "TTN_922",
            "TTN_925", "TTN_926", "TTN_940", "TTN_954", "ULD_137", "ULD_139", "ULD_156", "ULD_157",
            "ULD_160", "ULD_161", "ULD_162", "ULD_163", "ULD_167", "ULD_170", "ULD_182", "ULD_189",
            "ULD_197", "ULD_198", "ULD_214", "ULD_238", "ULD_276", "ULD_289", "ULD_324", "ULD_413",
            "ULD_702", "ULD_703", "ULD_706", "ULD_708", "ULD_712", "ULD_715", "ULD_717", "ULD_719",
            "VAC_301", "VAC_304", "VAC_305", "VAC_308", "VAC_323", "VAC_324", "VAC_328", "VAC_329",
            "VAC_332", "VAC_334", "VAC_335", "VAC_339", "VAC_402", "VAC_404", "VAC_408", "VAC_409",
            "VAC_410", "VAC_412", "VAC_414", "VAC_416", "VAC_417", "VAC_419", "VAC_421", "VAC_423",
            "VAC_425", "VAC_428", "VAC_429", "VAC_435", "VAC_438", "VAC_441", "VAC_445", "VAC_446",
            "VAC_457", "VAC_461", "VAC_463", "VAC_509", "VAC_513", "VAC_514", "VAC_517", "VAC_518",
            "VAC_520", "VAC_521", "VAC_522", "VAC_526", "VAC_528", "VAC_531", "VAC_532", "VAC_533",
            "VAC_700", "VAC_701", "VAC_917", "VAC_921", "VAC_924", "VAC_925", "VAC_927", "VAC_928",
            "VAC_929", "VAC_930", "VAC_931", "VAC_933", "VAC_937", "VAC_938", "VAC_939", "VAC_940",
            "VAC_942", "VAC_943", "VAC_944", "VAC_946", "VAC_947", "VAC_948", "VAC_950", "VAC_951",
            "VAC_952", "VAC_953", "VAC_954", "VAC_960", "VAN_PRO_001", "WC_003", "WC_005", "WC_006",
            "WC_007", "WC_013", "WC_014", "WC_015", "WC_016", "WC_017", "WC_020", "WC_021",
            "WC_022", "WC_023", "WC_024", "WC_025", "WC_027", "WC_028", "WC_029", "WC_030",
            "WC_033", "WC_034", "WC_035", "WC_036", "WC_041", "WC_803", "WC_805", "WC_806",
            "WON_013", "WON_014", "WON_028", "WON_051", "WON_065", "WON_066", "WON_079", "WON_104",
            "WON_115", "WON_116", "WON_138", "WON_139", "WON_140", "WON_146", "WON_317", "WON_345",
            "WON_357", "WORK_002", "WORK_003", "WORK_004", "WORK_008", "WORK_011", "WORK_012", "WORK_015",
            "WORK_016", "WORK_018", "WORK_019", "WORK_020", "WORK_021", "WORK_023", "WORK_028", "WORK_032",
            "WORK_040", "WORK_041", "WW_006", "WW_024", "WW_025", "WW_027", "WW_041", "WW_042",
            "WW_043", "WW_044", "WW_051", "WW_052", "WW_090", "WW_092", "WW_326", "WW_331",
            "WW_332", "WW_335", "WW_342", "WW_344", "WW_345", "WW_346", "WW_347", "WW_354",
            "WW_357", "WW_367", "WW_368", "WW_372", "WW_373", "WW_387", "WW_392", "WW_393",
            "WW_394", "WW_395", "WW_397", "WW_398", "WW_402", "WW_404", "WW_405", "WW_407",
            "WW_409", "WW_415", "WW_416", "WW_424", "WW_428", "WW_431", "WW_433", "WW_440",
            "WW_441", "WW_600", "WW_806", "WW_809", "WW_810", "WW_811", "WW_812", "WW_813",
            "WW_814", "WW_815", "WW_819", "WW_821", "WW_822", "WW_825", "WW_901", "WW_906",
            "YOD_001", "YOD_004", "YOD_005", "YOD_006", "YOD_007", "YOD_009", "YOD_012", "YOD_013",
            "YOD_014", "YOD_015", "YOD_017", "YOD_022", "YOD_023", "YOD_024", "YOD_025", "YOD_028",
            "YOD_029", "YOD_030", "YOD_032", "YOD_033", "YOD_035", "YOD_036", "YOD_038", "YOD_040",
            "YOD_041", "YOD_042", "YOG_301", "YOG_402", "YOG_411", "YOG_500", "YOG_501", "YOG_506",
            "YOG_507", "YOG_508", "YOG_509", "YOG_510", "YOG_511", "YOG_512", "YOG_513", "YOG_515",
            "YOG_517", "YOG_518", "YOG_519", "YOG_520", "YOG_521", "YOG_523", "YOG_524", "YOG_526",
            "YOG_527", "YOG_528", "YOG_529", "YOP_004", "YOP_005", "YOP_006", "YOP_008", "YOP_009",
            "YOP_012", "YOP_013", "YOP_014", "YOP_016", "YOP_017", "YOP_019", "YOP_023", "YOP_028",
            "YOP_029", "YOP_032", "YOP_035",
            // M1 END
        });

        /// <summary>The rows wave 4 added for its cards' tokens, Choose One options and enchantments, ordinal (as <see cref="Wave2Support"/>).</summary>
        public static IReadOnlyList<string> Wave4Support { get; } = Array.AsReadOnly(new string[]
        {
            // SUPPORT BEGIN
            "AV_109e", "AV_114e", "AV_119e", "AV_125e", "AV_127e", "AV_129e", "AV_136e", "AV_136t",
            "AV_139e", "AV_145e", "AV_147e", "AV_200p2", "AV_203p", "AV_203pe", "AV_203t", "AV_207p",
            "AV_207p2", "AV_211t", "AV_219t", "AV_223e", "AV_226e", "AV_256e", "AV_257t", "AV_262e2",
            "AV_267e2", "AV_269e", "AV_269t", "AV_282t", "AV_282t2", "AV_282t3", "AV_282t4", "AV_282t5",
            "AV_284e", "AV_284e2", "AV_284e3", "AV_292e", "AV_292e2", "AV_294e", "AV_295a", "AV_295b",
            "AV_296e", "AV_316hp", "AV_316t", "AV_316t4", "AV_317e", "AV_323t", "AV_324e2", "AV_324e3",
            "AV_326e", "AV_329e", "AV_334e2", "AV_336e", "AV_338e", "AV_338e2", "AV_342t", "AV_343e",
            "AV_344e", "AV_401e", "AV_403e2", "AV_601e", "AV_657t", "AV_664e2", "AV_710e", "BAR_033e",
            "BAR_034t", "BAR_034t2", "BAR_034t3", "BAR_034t4", "BAR_034t5", "BAR_037e", "BAR_041e", "BAR_041e2",
            "BAR_044t", "BAR_044t2", "BAR_060t", "BAR_062e", "BAR_063e", "BAR_072t", "BAR_074e", "BAR_075e",
            "BAR_076t", "BAR_077t", "BAR_305t", "BAR_305t2", "BAR_308e", "BAR_314t", "BAR_314t2", "BAR_315e1",
            "BAR_315e2", "BAR_315e3", "BAR_315e4", "BAR_318e", "BAR_319t", "BAR_319t2", "BAR_321e", "BAR_322e",
            "BAR_327t", "BAR_333e", "BAR_536e", "BAR_536t", "BAR_536t2", "BAR_536t2e", "BAR_536te", "BAR_539e",
            "BAR_545e", "BAR_546e", "BAR_546e2", "BAR_549e", "BAR_550t", "BAR_552o", "BAR_720e", "BAR_721t",
            "BAR_721t2", "BAR_743e", "BAR_744e", "BAR_751t", "BAR_841e", "BAR_842e", "BAR_842e2", "BAR_842e3",
            "BAR_842t", "BAR_842t2", "BAR_847e", "BAR_854e", "BAR_879t", "BAR_880e", "BAR_880t", "BAR_880t2",
            "BAR_888t", "BAR_890e", "BAR_891e", "BAR_891e2", "BAR_891e3", "BAR_891t", "BAR_891t2", "BAR_902e",
            "BAR_914t", "BAR_914t2", "BAR_914t3", "BAR_915e", "BAR_918e", "BAR_919t", "BE_EVENT_103e", "BG31_BOBt",
            "BG31_BOBt2", "BG31_BOBt3", "BG31_BOBt4", "BT_002e", "BT_008t", "BT_009t", "BT_010e", "BT_011e",
            "BT_011t", "BT_019t", "BT_020e", "BT_024t", "BT_025e", "BT_026e", "BT_028t", "BT_036t",
            "BT_109t", "BT_109te", "BT_113e", "BT_123t", "BT_126e", "BT_126e2", "BT_127e", "BT_132e",
            "BT_135t", "BT_136t", "BT_136ta", "BT_136tb", "BT_136tt", "BT_136tt2", "BT_136tt3", "BT_140e",
            "BT_155t", "BT_159t", "BT_163t", "BT_175e", "BT_175t", "BT_196e", "BT_197t", "BT_203e",
            "BT_210t", "BT_256e", "BT_302e", "BT_304t", "BT_305e", "BT_306e", "BT_309t", "BT_352t",
            "BT_407t", "BT_429p", "BT_429p2", "BT_496e", "BT_601e", "BT_702e", "BT_703t", "BT_707t",
            "BT_711e", "BT_713t", "BT_721t", "BT_724e", "BT_726t", "BT_728t", "BT_735t", "BT_752e",
            "BT_753e", "BT_761t", "BT_850e", "BT_850t", "BT_922t", "CS3_002t", "CS3_008e", "CS3_027e",
            "CS3_029e", "CS3_029e2", "DED_001a", "DED_001at", "DED_001b", "DED_001bt", "DED_001c", "DED_002e",
            "DED_004e", "DED_006e2", "DED_009e", "DED_500e", "DED_502e", "DED_502e2", "DED_510e", "DED_510e2",
            "DED_514e", "DED_517t", "DED_522t", "DED_523e", "DED_527e", "DEEP_011e", "DEEP_020e", "DEEP_036e",
            "DMF_004t1e", "DMF_004t5e", "DMF_053e", "DMF_055e", "DMF_058e", "DMF_058o", "DMF_065e", "DMF_065t",
            "DMF_069e", "DMF_075a", "DMF_075a2", "DMF_086e", "DMF_100t", "DMF_102e", "DMF_104t", "DMF_111e",
            "DMF_113e", "DMF_116e", "DMF_120e2", "DMF_121e2", "DMF_187e", "DMF_217e", "DMF_219e", "DMF_222e",
            "DMF_223t", "DMF_224e", "DMF_229e", "DMF_229e2", "DMF_230e", "DMF_235e", "DMF_236t", "DMF_237e",
            "DMF_238t", "DMF_240e", "DMF_249e", "DMF_512e", "DMF_514t", "DMF_514t2", "DMF_520e", "DMF_521t",
            "DMF_523t", "DMF_524e", "DMF_533t", "DMF_534e", "DMF_534e2", "DMF_705e", "DMF_706t", "DMF_708e",
            "DMF_709e", "DMF_734e", "ETC_029t", "ETC_035e", "ETC_068e", "ETC_070t", "ETC_073e", "ETC_076t",
            "ETC_078e2", "ETC_078t", "ETC_078t2", "ETC_079e", "ETC_089e", "ETC_089e2", "ETC_098t", "ETC_102e",
            "ETC_104e", "ETC_106e", "ETC_110e", "ETC_200e", "ETC_201e", "ETC_201t", "ETC_201t2", "ETC_305e",
            "ETC_312e", "ETC_314t", "ETC_314t2", "ETC_317e", "ETC_320t", "ETC_330e1", "ETC_335e", "ETC_336e",
            "ETC_337e", "ETC_350e", "ETC_367e", "ETC_371e1", "ETC_371e2", "ETC_375a", "ETC_375b", "ETC_387bt",
            "ETC_395e", "ETC_395e2", "ETC_399e", "ETC_408e", "ETC_413e", "ETC_413e2", "ETC_417e", "ETC_419e",
            "ETC_420e", "ETC_423t", "ETC_425t", "ETC_427e", "ETC_427e2", "ETC_427t", "ETC_506e", "ETC_506t",
            "ETC_506te", "ETC_521t", "ETC_522t", "ETC_526t", "ETC_742e", "ETC_813e", "ETC_813e2", "ETC_838e2",
            "ETC_840e", "EX1_196e", "GDB_113e", "GDB_113t", "GDB_122e", "GDB_122e2", "GDB_135e", "GDB_137e1",
            "GDB_138e", "GDB_138e2", "GDB_139t", "GDB_229e", "GDB_230e", "GDB_231e", "GDB_232e", "GDB_232e2",
            "GDB_331t1", "GDB_331t2", "GDB_331t3", "GDB_333e", "GDB_430", "GDB_440e", "GDB_444e", "GDB_450e",
            "GDB_455e", "GDB_460e2", "GDB_464e", "GDB_464e2", "GDB_471t", "GDB_471t2", "GDB_471t3", "GDB_471t4",
            "GDB_471t5", "GDB_471t6", "GDB_471t7", "GDB_471t8", "GDB_720e", "GDB_720e1", "GDB_722e", "GDB_726e",
            "GDB_840t", "GDB_846hp", "GDB_851a", "GDB_851b", "GDB_851e", "GDB_861e", "GDB_861e2", "GDB_863e",
            "GDB_874e", "GDB_878e", "GDB_882e", "GDB_882t", "JAM_009e", "JAM_011e", "JAM_019e", "JAM_026a",
            "JAM_026b", "JAM_026e", "JAM_031e", "JAM_032e", "MAW_001e", "MAW_001e2", "MAW_002e", "MAW_005t",
            "MAW_010t", "MAW_011e", "MAW_015e", "MAW_017e", "MAW_019e", "MAW_019e2", "MAW_024e2", "MAW_024e3",
            "MAW_025a", "MAW_025b", "MAW_025e", "MAW_026e", "MAW_029e2", "MAW_030e2", "MAW_030e3", "MAW_030e4",
            "MAW_034e", "MAW_034e2", "MIS_026e", "MIS_101e", "MIS_301t", "MIS_700e", "MIS_703e", "MIS_712e",
            "MIS_919e", "NX2_006t", "NX2_007t", "NX2_013t", "NX2_013t2", "NX2_013t3", "NX2_016e", "NX2_016t",
            "NX2_029e", "NX2_032t", "NX2_034t", "NX2_034t1", "NX2_034t2", "NX2_036t", "ONY_002e", "ONY_012e",
            "ONY_012t", "ONY_013e", "ONY_016t", "ONY_016t2", "ONY_020e", "ONY_023e", "ONY_027e", "ONY_028t",
            "ONY_034t", "REV_012t", "REV_015t", "REV_240e", "REV_247e", "REV_248e", "REV_248t", "REV_250e1",
            "REV_290e", "REV_310e", "REV_311t", "REV_311t2", "REV_314e", "REV_314t", "REV_316t", "REV_318e",
            "REV_318e2", "REV_332e", "REV_334e", "REV_334t", "REV_350t", "REV_351e", "REV_360t", "REV_360t1",
            "REV_360t1e", "REV_360t2", "REV_360t2e", "REV_360t4", "REV_360te", "REV_362e", "REV_372t", "REV_373e",
            "REV_373t", "REV_374e", "REV_375t", "REV_378e", "REV_378e2", "REV_504e", "REV_506e", "REV_506e2",
            "REV_508e", "REV_515e", "REV_750t2", "REV_827t", "REV_828e", "REV_828t", "REV_839e", "REV_841e",
            "REV_841e2", "REV_842e", "REV_921e", "REV_921t", "REV_934e", "REV_936t", "REV_939e", "REV_939e2",
            "REV_940t", "REV_943t", "REV_950e", "REV_951e", "REV_951t", "REV_955e", "REV_955e2", "REV_960e",
            "REV_983e", "RLK_018t", "RLK_039t", "RLK_051e", "RLK_057t", "RLK_070t", "RLK_077t", "RLK_085e",
            "RLK_085t", "RLK_110e", "RLK_211t", "RLK_216e", "RLK_217e", "RLK_217e2", "RLK_225e", "RLK_226t",
            "RLK_506t", "RLK_537e", "RLK_538e", "RLK_543e", "RLK_544t", "RLK_553t", "RLK_554t", "RLK_592e",
            "RLK_593e", "RLK_600e", "RLK_600t", "RLK_605e", "RLK_650t", "RLK_650t2", "RLK_653e", "RLK_654a",
            "RLK_654b", "RLK_654t", "RLK_655e", "RLK_655e2", "RLK_656e", "RLK_658e", "RLK_659e", "RLK_710e",
            "RLK_711e", "RLK_715e", "RLK_730e", "RLK_731e", "RLK_753e", "RLK_816t3", "RLK_819t", "RLK_822e2",
            "RLK_822t", "RLK_823e", "RLK_824e", "RLK_826e", "RLK_827e", "RLK_828e", "RLK_833t", "RLK_834e",
            "RLK_867e", "RLK_907t", "RLK_909e", "RLK_909t", "RLK_924e", "RLK_956t", "RLK_957e", "RLK_970e",
            "RLK_970t", "SCH_126t", "SCH_135e", "SCH_136e", "SCH_136e2", "SCH_147t", "SCH_162e", "SCH_162t",
            "SCH_250e", "SCH_253t", "SCH_271t", "SCH_302e", "SCH_307t", "SCH_337t", "SCH_340t", "SCH_343e",
            "SCH_352e", "SCH_352e2", "SCH_354e2a", "SCH_354e2b", "SCH_354ea", "SCH_354eb", "SCH_357e", "SCH_357t",
            "SCH_400e2", "SCH_425e", "SCH_426t", "SCH_507e", "SCH_519e", "SCH_524e", "SCH_538e", "SCH_600t1",
            "SCH_600t2", "SCH_600t3", "SCH_600t3e", "SCH_607a", "SCH_607b", "SCH_607e", "SCH_612a", "SCH_612b",
            "SCH_612t", "SCH_617e", "SCH_617t", "SCH_618e", "SCH_622e", "SCH_702e", "SCH_703t", "SCH_704e",
            "SCH_707t", "SCH_708t", "SCH_709t", "SCH_710t", "SCH_714e", "SC_012e", "SC_019t", "SC_021e",
            "SC_021e2", "SC_751e", "SC_751t", "SC_755e", "SC_755e2", "SC_756t", "SC_759e", "SC_763e",
            "SC_783e", "SW_001e2", "SW_003e", "SW_024e", "SW_025e", "SW_032e", "SW_034e", "SW_036e",
            "SW_036e2", "SW_041e2", "SW_043e", "SW_048e", "SW_060t", "SW_064e", "SW_069e", "SW_075t",
            "SW_076t", "SW_077e", "SW_078e", "SW_078e2", "SW_085t", "SW_087e", "SW_087e2", "SW_087t",
            "SW_097t", "SW_112e", "SW_307e", "SW_311t", "SW_316e", "SW_316t", "SW_320e", "SW_323e",
            "SW_411e", "SW_418e", "SW_418e2", "SW_422a", "SW_422b", "SW_422e", "SW_422t", "SW_431e",
            "SW_432e", "SW_432t", "SW_436e", "SW_443e", "SW_443t", "SW_446e", "SW_451e", "SW_455t",
            "SW_457e", "SW_458e", "SW_458t", "SW_459e", "SW_462e", "SW_463t", "TID_000e", "TID_002e",
            "TID_004e", "TID_005t", "TID_078e", "TID_078e2", "TID_080e2", "TID_706e", "TID_707e", "TID_708t",
            "TID_709e", "TID_709t", "TID_709t2", "TID_709t3", "TID_710e", "TID_715e", "TID_717e", "TID_717e2",
            "TID_718e", "TID_718e2", "TID_719e", "TOY_037e", "TOY_046e", "TOY_102e", "TOY_353e", "TOY_354e",
            "TOY_355e2", "TOY_358t", "TOY_371e", "TOY_376e", "TOY_376e1", "TOY_382t", "TOY_383e2", "TOY_384e",
            "TOY_386e", "TOY_390e", "TOY_391e", "TOY_504t", "TOY_507e", "TOY_515e3", "TOY_518e", "TOY_522t",
            "TOY_529e1", "TOY_641e", "TOY_716e", "TOY_804t", "TOY_805e", "TOY_805e2", "TOY_806e", "TOY_810e",
            "TOY_814t", "TOY_814t2", "TOY_814t3", "TOY_814t4", "TOY_814t5", "TOY_814t6", "TOY_814t7", "TOY_814t8",
            "TOY_822e", "TOY_826e", "TOY_850e", "TOY_878e", "TOY_881e", "TOY_894e", "TOY_896e", "TOY_913t1",
            "TOY_913t2", "TOY_913t3", "TOY_914t", "TSC_039t", "TSC_039te", "TSC_052t", "TSC_055e", "TSC_056e",
            "TSC_057t", "TSC_061e", "TSC_071e", "TSC_071e2", "TSC_213e", "TSC_215e", "TSC_217e", "TSC_614e",
            "TSC_632e", "TSC_635e", "TSC_638e", "TSC_638t", "TSC_638t2", "TSC_638t3", "TSC_638t4", "TSC_641ta",
            "TSC_641tae", "TSC_641tb", "TSC_641tc", "TSC_641td", "TSC_641tde", "TSC_644t", "TSC_646t", "TSC_648t",
            "TSC_649e2", "TSC_651e", "TSC_657e", "TSC_702e", "TSC_772t", "TSC_775t", "TSC_776t", "TSC_823e",
            "TSC_827e", "TSC_912t", "TSC_912t2", "TSC_912t3", "TSC_913t", "TSC_917t", "TSC_919t", "TSC_922e",
            "TSC_923e", "TSC_927e", "TSC_927t", "TSC_928e", "TSC_929t", "TSC_932t", "TSC_934t", "TSC_934t2",
            "TSC_934t3", "TSC_936e", "TSC_941t", "TSC_943e", "TSC_944e", "TSC_945t", "TSC_946e", "TSC_946e2",
            "TSC_947e", "TSC_947t", "TSC_957e", "TTN_077e", "TTN_078e", "TTN_081t", "TTN_095e", "TTN_441e2",
            "TTN_465t", "TTN_468e", "TTN_471e", "TTN_479e", "TTN_480t", "TTN_480t1", "TTN_480t2", "TTN_480t3",
            "TTN_480t4", "TTN_480t5", "TTN_480t6", "TTN_480t7", "TTN_483e", "TTN_486e", "TTN_487t", "TTN_504e",
            "TTN_716e", "TTN_719t", "TTN_719t1", "TTN_719t2", "TTN_719t3", "TTN_719t4", "TTN_719t5", "TTN_719t6",
            "TTN_719t7", "TTN_723e", "TTN_728e1", "TTN_734e", "TTN_734e2", "TTN_752e", "TTN_752e1", "TTN_803e",
            "TTN_812t", "TTN_833e", "TTN_841e1", "TTN_852e", "TTN_852e2", "TTN_853e", "TTN_900e2", "TTN_900t",
            "TTN_903t4", "TTN_908e2", "TTN_921e", "TTN_926a", "TTN_926b", "TTN_940a", "TTN_940b", "TTN_950t2",
            "TTN_954e", "VAC_305t", "VAC_323t", "VAC_323t2", "VAC_332e", "VAC_339t", "VAC_404t1", "VAC_404t2",
            "VAC_408e", "VAC_409e", "VAC_410t", "VAC_412t", "VAC_421t", "VAC_423e4", "VAC_428e", "VAC_445t",
            "VAC_446e", "VAC_509t", "VAC_514t", "VAC_518e", "VAC_520t", "VAC_520t2", "VAC_526e", "VAC_533t",
            "VAC_701e", "VAC_917e", "VAC_917t", "VAC_926t", "VAC_927e", "VAC_930e", "VAC_931e", "VAC_931e1",
            "VAC_933t", "VAC_938e", "VAC_940t", "VAC_942e", "VAC_943t", "VAC_944e", "VAC_947e1", "VAC_947e2",
            "VAC_951t", "VAC_951t2", "VAC_952e", "VAC_954e1", "VAN_PRO_001c", "WC_003t", "WC_006e", "WC_007e",
            "WC_013e", "WC_016e", "WC_016e2", "WC_023e", "WC_024e", "WC_025e", "WC_030e", "WC_033e",
            "WC_034t", "WC_034t2", "WC_034t3", "WC_034t4", "WC_034t5", "WC_034t6", "WC_034t7", "WC_034t8",
            "WC_035e", "WC_035e2", "WC_036t1", "WON_013t", "WON_013t2", "WON_013t3", "WON_013t4", "WON_014s",
            "WON_014s2", "WON_051e", "WON_065e", "WON_079t", "WON_079t2", "WON_138e", "WON_140e", "WON_146e",
            "WORK_002e", "WORK_004e", "WORK_011e", "WORK_015e", "WORK_018t", "WORK_021e", "WORK_041e", "WW_024t",
            "WW_027e", "WW_044t", "WW_051t", "WW_052t", "WW_052t2", "WW_090t", "WW_331t", "WW_335e",
            "WW_342e", "WW_345t1", "WW_345t2", "WW_345t3", "WW_345t4", "WW_345t5", "WW_345t6", "WW_345t7",
            "WW_345t8", "WW_347e", "WW_357e", "WW_367e", "WW_368t", "WW_372t", "WW_392e", "WW_393t",
            "WW_395t", "WW_407e", "WW_409e", "WW_409e1", "WW_409e2", "WW_409e3", "WW_600e", "WW_806t",
            "WW_810t1", "WW_810t1e1", "WW_810t2", "WW_810t2e1", "WW_810t3", "WW_810t3e1", "WW_810t4", "WW_810t4e1",
            "WW_810t5", "WW_810t5e1", "WW_810t6", "WW_810t6e1", "WW_810t7", "WW_810t7e1", "WW_810t8", "WW_810t8e1",
            "WW_811e", "WW_812e", "WW_815e", "WW_821t1", "WW_821t2", "YOD_001b", "YOD_001c", "YOD_001t",
            "YOD_001ts", "YOD_005e", "YOD_005ts", "YOD_009h", "YOD_012ts", "YOD_015e", "YOD_029t", "YOD_033e",
            "YOD_038t", "YOD_041t", "YOG_506t", "YOG_509e", "YOG_510e", "YOG_510e2", "YOG_511e", "YOG_513e",
            "YOG_521e", "YOG_529a", "YOG_529b", "YOG_529e", "YOP_005t", "YOP_008e", "YOP_012e", "YOP_013e",
            "YOP_014e", "YOP_019t",
            // SUPPORT END
        });

        /// <summary>
        /// The wave-4 cards whose rows the file already had (unscripted stubs until their wave), ordinal, as <see cref="Wave3PriorRows"/>:
        /// rows, identity keys and continuation keys stay what they were; one the frozen legacy lists hold is behind the wave gate.
        /// </summary>
        public static IReadOnlyList<string> Wave4PriorRows { get; } = Array.AsReadOnly(new string[]
        {
            // PRIOR BEGIN
            "AT_067", "CS3_033", "DAL_742", "DRG_006", "DRG_007", "DRG_022", "DRG_025", "DRG_033",
            "DRG_034", "DRG_035", "DRG_036", "DRG_049", "DRG_055", "DRG_056", "DRG_057", "DRG_058",
            "DRG_059", "DRG_060", "DRG_062", "DRG_063", "DRG_064", "DRG_071", "DRG_072", "DRG_074",
            "DRG_075", "DRG_076", "DRG_077", "DRG_078", "DRG_088", "DRG_089", "DRG_091", "DRG_092",
            "DRG_095", "DRG_096", "DRG_104", "DRG_109", "DRG_201", "DRG_204", "DRG_207", "DRG_209",
            "DRG_223", "DRG_224", "DRG_231", "DRG_232", "DRG_233", "DRG_235", "DRG_254", "DRG_257",
            "DRG_304", "DRG_307", "DRG_311", "DRG_314", "DRG_315", "DRG_318", "DRG_320", "DRG_322",
            "DRG_402", "GVG_016", "GVG_077", "GVG_092", "LEG_CS3_033", "LOE_073", "LOE_118", "PRO_001",
            "ULD_137", "ULD_139", "ULD_156", "ULD_157", "ULD_160", "ULD_161", "ULD_162", "ULD_163",
            "ULD_167", "ULD_170", "ULD_182", "ULD_189", "ULD_197", "ULD_198", "ULD_214", "ULD_238",
            "ULD_276", "ULD_289", "ULD_324", "ULD_413", "ULD_702", "ULD_703", "ULD_706", "ULD_708",
            "ULD_712", "ULD_715", "ULD_717", "ULD_719",
            // PRIOR END
        });

        /// <summary>
        /// Wave 5 (2026-12-01, in batches), ordinal: the hard cards, each batch building one family of new mechanics (batch H1: Infuse,
        /// Overheal, Manathirst, Counter and "Cast When Drawn" by an effect) and the cards that need it, in Wave5H1CardsGen and the
        /// later batches' files. Same ids as overrides `waves` entry 5. Collectible cards only.
        /// </summary>
        public static IReadOnlyList<string> Wave5 { get; } = Array.AsReadOnly(new string[]
        {
            // W5 BEGIN
            "AT_088", "AV_121", "AV_122", "AV_123", "AV_124", "AV_131", "AV_132", "AV_143",
            "AV_209", "AV_212", "AV_215", "AV_224", "AV_244", "AV_259", "AV_293", "AV_313",
            "AV_315", "AV_340", "AV_402", "AV_565", "BAR_020", "BAR_021", "BAR_022", "BAR_024",
            "BAR_025", "BAR_031", "BAR_070", "BAR_071", "BAR_073", "BAR_078", "BAR_320", "BAR_334",
            "BAR_538", "BAR_840", "BAR_843", "BAR_896", "CORE_CS3_014", "CORE_MAW_003", "CORE_MAW_006", "CORE_MAW_009",
            "CORE_MAW_012", "CORE_MAW_031", "CORE_MAW_033", "CORE_REV_013", "CORE_REV_017", "CORE_REV_019", "CORE_REV_244", "CORE_REV_252",
            "CORE_REV_336", "CORE_REV_350", "CORE_REV_352", "CORE_REV_353", "CORE_REV_601", "CORE_REV_835", "CORE_REV_843", "CORE_REV_906",
            "CORE_REV_920", "CORE_REV_933", "CORE_REV_935", "CORE_REV_937", "CORE_REV_938", "CORE_REV_956", "CORE_REV_957", "CORE_REV_958",
            "CS3_014", "DEEP_007", "DEEP_009", "DEEP_018", "DEEP_024", "DEEP_027", "DEEP_029", "DEEP_033",
            "DMF_054", "DMF_061", "DMF_064", "DMF_068", "DMF_073", "DMF_078", "DMF_080", "DMF_082",
            "DMF_083", "DMF_090", "DMF_101", "DMF_105", "DMF_117", "DMF_118", "DMF_124", "DMF_163",
            "DMF_174", "DMF_184", "DMF_186", "DMF_188", "DMF_244", "DMF_247", "DMF_248", "DMF_517",
            "DMF_526", "DMF_701", "DMF_703", "DMF_730", "DRG_008", "DRG_019", "DRG_021", "DRG_027",
            "DRG_030", "DRG_050", "DRG_051", "DRG_099", "DRG_202", "DRG_203", "DRG_217", "DRG_218",
            "DRG_242", "DRG_246", "DRG_247", "DRG_248", "DRG_249", "DRG_250", "DRG_251", "DRG_255",
            "DRG_258", "DRG_300", "DRG_303", "DRG_317", "DRG_323", "DRG_324", "DRG_600", "DRG_610",
            "DRG_620", "DRG_650", "DRG_660", "ETC_075", "ETC_083", "ETC_088", "ETC_099", "ETC_205",
            "ETC_206", "ETC_209", "ETC_318", "ETC_325", "ETC_332", "ETC_334", "ETC_338", "ETC_339",
            "ETC_363", "ETC_364", "ETC_365", "ETC_369", "ETC_376", "ETC_394", "ETC_541", "ETC_542",
            "ETC_543", "ETC_831", "GDB_100", "GDB_101", "GDB_102", "GDB_103", "GDB_104", "GDB_105",
            "GDB_106", "GDB_107", "GDB_108", "GDB_109", "GDB_110", "GDB_111", "GDB_112", "GDB_116",
            "GDB_120", "GDB_124", "GDB_127", "GDB_130", "GDB_134", "GDB_143", "GDB_226", "GDB_310",
            "GDB_311", "GDB_322", "GDB_330", "GDB_340", "GDB_434", "GDB_441", "GDB_442", "GDB_454",
            "GDB_463", "GDB_465", "GDB_466", "GDB_474", "GDB_476", "GDB_728", "GDB_843", "GDB_845",
            "GDB_855", "GDB_856", "GDB_860", "GDB_870", "GDB_876", "GVG_065", "GVG_066", "GVG_088",
            "JAM_017", "JAM_024", "JAM_025", "MAW_003", "MAW_006", "MAW_009", "MAW_012", "MAW_031",
            "MAW_033", "MIS_006", "MIS_025", "MIS_300", "MIS_307", "MIS_918", "NX2_005", "NX2_010",
            "NX2_011", "NX2_015", "NX2_018", "NX2_021", "NX2_051", "ONY_003", "ONY_010", "ONY_014",
            "ONY_032", "REV_013", "REV_017", "REV_019", "REV_244", "REV_252", "REV_336", "REV_350",
            "REV_352", "REV_353", "REV_601", "REV_835", "REV_843", "REV_906", "REV_920", "REV_933",
            "REV_935", "REV_937", "REV_938", "REV_956", "REV_957", "REV_958", "RLK_209", "RLK_219",
            "RLK_221", "RLK_222", "RLK_518", "RLK_601", "RLK_804", "RLK_917", "RLK_923", "RLK_951",
            "RLK_955", "RLK_960", "SCH_120", "SCH_141", "SCH_157", "SCH_182", "SCH_224", "SCH_230",
            "SCH_231", "SCH_232", "SCH_234", "SCH_236", "SCH_238", "SCH_239", "SCH_241", "SCH_242",
            "SCH_243", "SCH_248", "SCH_313", "SCH_523", "SCH_532", "SCH_614", "SC_400", "SC_401",
            "SC_403", "SC_404", "SC_405", "SC_406", "SC_407", "SC_408", "SC_409", "SC_410",
            "SC_411", "SC_412", "SC_413", "SC_414", "SW_028", "SW_031", "SW_039", "SW_052",
            "SW_091", "SW_313", "SW_428", "SW_433", "SW_447", "SW_450", "TID_003", "TID_099",
            "TID_700", "TID_703", "TID_714", "TOY_307", "TOY_312", "TOY_340", "TOY_341", "TOY_351",
            "TOY_375", "TOY_380", "TOY_513", "TOY_521", "TOY_601", "TOY_604", "TOY_652", "TOY_801",
            "TOY_811", "TOY_813", "TOY_828", "TOY_906", "TOY_915", "TSC_032", "TSC_070", "TSC_083",
            "TSC_086", "TSC_210", "TSC_637", "TSC_642", "TSC_654", "TSC_753", "TSC_909", "TSC_911",
            "TSC_915", "TSC_916", "TSC_925", "TSC_940", "TSC_942", "TTN_039", "TTN_042", "TTN_075",
            "TTN_076", "TTN_092", "TTN_302", "TTN_415", "TTN_429", "TTN_430", "TTN_457", "TTN_458",
            "TTN_477", "TTN_490", "TTN_721", "TTN_724", "TTN_729", "TTN_730", "TTN_737", "TTN_745",
            "TTN_753", "TTN_800", "TTN_801", "TTN_845", "TTN_855t", "TTN_858", "TTN_862", "TTN_865",
            "TTN_903", "TTN_951", "TTN_960", "VAC_336", "VAC_340", "VAC_413", "VAC_424", "VAC_437",
            "VAC_443", "VAC_450", "VAC_501", "VAC_503", "VAC_507", "VAC_519", "VAC_957", "WC_008",
            "WC_026", "WON_064", "WON_143", "WORK_013", "WORK_063", "WW_001", "WW_002", "WW_003",
            "WW_009", "WW_322", "WW_324", "WW_325", "WW_334", "WW_348", "WW_349", "WW_352",
            "WW_356", "WW_358", "WW_360", "WW_363", "WW_365", "WW_375", "WW_377", "WW_378",
            "WW_379", "WW_380", "WW_381", "WW_384", "WW_403", "WW_411", "WW_412", "WW_413",
            "WW_417", "WW_418", "WW_419", "WW_420", "WW_426", "WW_432", "WW_434", "WW_436",
            "WW_437", "WW_442", "WW_808", "WW_823", "WW_900", "YOG_502", "YOG_516", "YOG_525",
            "YOP_003", "YOP_007", "YOP_010", "YOP_011", "YOP_015", "YOP_018", "YOP_020", "YOP_025",
            // W5 END
        });

        /// <summary>The rows wave 5 added for its cards' tokens, infused forms and enchantments, ordinal (as <see cref="Wave4Support"/>).</summary>
        public static IReadOnlyList<string> Wave5Support { get; } = Array.AsReadOnly(new string[]
        {
            // W5SUPPORT BEGIN
            "AV_121e", "AV_123e", "AV_131e", "AV_212e", "AV_244e", "AV_259e", "AV_259e2", "AV_293e",
            "AV_293t", "AV_313e", "AV_315e2", "BAR_073e", "BAR_320e", "BAR_538t", "BAR_896e", "DEEP_024t",
            "DEEP_027a", "DEEP_027b", "DEEP_027t", "DEEP_999t1", "DEEP_999t1e", "DEEP_999t2", "DEEP_999t3", "DEEP_999t4",
            "DEEP_999t4e", "DEEP_999t5", "DEEP_999t5e", "DMF_054e", "DMF_054t", "DMF_061a", "DMF_061b", "DMF_061t",
            "DMF_064t", "DMF_073t", "DMF_078e", "DMF_078t", "DMF_080t", "DMF_082e", "DMF_082t", "DMF_083t",
            "DMF_090e", "DMF_090e2", "DMF_090t", "DMF_101t", "DMF_105t", "DMF_117t", "DMF_117t2", "DMF_118t",
            "DMF_124t", "DMF_163t", "DMF_174t", "DMF_184t", "DMF_186a", "DMF_188e2", "DMF_244t", "DMF_247t",
            "DMF_248t", "DMF_517a", "DMF_526a", "DMF_526e", "DMF_701t", "DMF_703t", "DMF_703t2", "DMF_730e",
            "DMF_730t", "ETC_075e", "ETC_083e", "ETC_206e", "ETC_206e2", "ETC_332e", "ETC_338e", "ETC_363e",
            "ETC_364e", "ETC_365t", "ETC_365t2", "ETC_369t", "ETC_376e", "ETC_831e", "ETC_831e1", "GDB_100a",
            "GDB_100b", "GDB_100c", "GDB_100e", "GDB_100e1", "GDB_100e3", "GDB_100t2", "GDB_100t4", "GDB_100t5",
            "GDB_100t6", "GDB_100t7", "GDB_100t8", "GDB_100t9", "GDB_101e", "GDB_103e", "GDB_103e2", "GDB_104e",
            "GDB_105e", "GDB_106e", "GDB_107e", "GDB_108e", "GDB_109e", "GDB_110e", "GDB_110e2", "GDB_111e",
            "GDB_112e", "GDB_124t", "GDB_124t2", "GDB_127e2b", "GDB_127eb", "GDB_130e", "GDB_143e", "GDB_441e",
            "GDB_466e", "GDB_843e2", "GDB_855e", "GDB_860e", "GDB_870e2", "JAM_017e", "JAM_024e", "MAW_003t",
            "MAW_009e", "MAW_009t", "MAW_012t", "MAW_033t", "MIS_006e1", "MIS_006t", "MIS_025t", "MIS_025t1",
            "MIS_300t", "MIS_307t", "MIS_307t1", "MIS_918t", "NX2_005e", "NX2_005e2", "NX2_005t", "NX2_010e",
            "NX2_011t", "ONY_010e", "ONY_014e", "REV_013t", "REV_017e", "REV_017t", "REV_019t", "REV_244t",
            "REV_252t", "REV_336t3", "REV_336t4", "REV_350e", "REV_350t2", "REV_352t", "REV_353t", "REV_353t2",
            "REV_353t3", "REV_353t4", "REV_353t4e", "REV_353t5", "REV_601t", "REV_835e", "REV_835t", "REV_843e",
            "REV_843t", "REV_906t", "REV_920t", "REV_933e", "REV_933e2", "REV_933t", "REV_935t", "REV_937t",
            "REV_938t", "REV_956t", "REV_957t", "REV_958e", "REV_958t", "RLK_222t1", "RLK_222t2", "RLK_518e",
            "RLK_601e", "RLK_917t", "RLK_923e1", "RLK_923e3", "RLK_955e", "RLK_960e", "RLK_960t", "SCH_182e",
            "SCH_224e3", "SCH_224t", "SCH_231e", "SCH_232e", "SCH_238e", "SCH_523t", "SC_400e", "SC_400p",
            "SC_403a", "SC_403ae", "SC_403b", "SC_403be", "SC_403c", "SC_403ce", "SC_403d", "SC_403de",
            "SC_403f", "SC_403fe", "SC_403t", "SC_405e", "SC_405te", "SC_406e", "SC_407e", "SC_409e",
            "SC_412e1", "SC_412e2", "SC_412t", "SC_413t", "SC_414t", "SC_999t", "SW_028t", "SW_028t2",
            "SW_028t5", "SW_028t6", "SW_031t", "SW_031t2", "SW_031t7", "SW_031t7e", "SW_031t8", "SW_039t",
            "SW_039t2e", "SW_039t3", "SW_039t3_t", "SW_039t3_te", "SW_039te", "SW_052t", "SW_052t2", "SW_052t3",
            "SW_052t4", "SW_052t4e", "SW_052t5", "SW_052t6", "SW_052t6e", "SW_052t7", "SW_091t", "SW_091t3",
            "SW_091t4", "SW_091t5", "SW_313e1", "SW_313t", "SW_313t2", "SW_313t4", "SW_313t4e", "SW_313t4ee",
            "SW_428t", "SW_428t2", "SW_428t4", "SW_428t4e", "SW_433t", "SW_433t2", "SW_433t3", "SW_433t3a",
            "SW_447e", "SW_450t", "SW_450t2", "SW_450t4", "SW_450t4e", "TID_003e2", "TID_700e", "TOY_307t",
            "TOY_312t", "TOY_340t", "TOY_340t1", "TOY_341t", "TOY_351e1", "TOY_351t", "TOY_375t", "TOY_380t",
            "TOY_380t2", "TOY_513e", "TOY_513t", "TOY_521e", "TOY_521t1", "TOY_601t", "TOY_601t2", "TOY_604t",
            "TOY_652e", "TOY_652e2", "TOY_652t", "TOY_801a", "TOY_801b", "TOY_801e", "TOY_801t", "TOY_811t",
            "TOY_813e3", "TOY_813t", "TOY_828e4", "TOY_828t", "TOY_915e", "TOY_915t", "TSC_032e3", "TSC_032t",
            "TSC_032t2", "TSC_083e", "TSC_086e", "TSC_753e", "TSC_925t", "TSC_940e2", "TSC_942e", "TTN_039t",
            "TTN_042t", "TTN_075t", "TTN_075t2", "TTN_075t2e2", "TTN_075t3", "TTN_076e", "TTN_076t", "TTN_092e",
            "TTN_092e2", "TTN_092e2t", "TTN_092e3", "TTN_092t", "TTN_092t1", "TTN_092t2", "TTN_092t3", "TTN_302t",
            "TTN_415e", "TTN_415t", "TTN_415t2", "TTN_415t3", "TTN_429t", "TTN_429t2", "TTN_429t3", "TTN_430t",
            "TTN_457t", "TTN_458t", "TTN_477t1", "TTN_490t", "TTN_721t", "TTN_721t1", "TTN_721t2", "TTN_724e",
            "TTN_724t", "TTN_730e2", "TTN_730t", "TTN_737t", "TTN_737t1", "TTN_737t3", "TTN_753t", "TTN_800t",
            "TTN_800t2", "TTN_800t3", "TTN_801t", "TTN_801t1", "TTN_801t2", "TTN_845e", "TTN_855", "TTN_855e1",
            "TTN_858t1", "TTN_858t2", "TTN_858t3", "TTN_862t1", "TTN_862t2", "TTN_862t3", "TTN_865e", "TTN_865t",
            "TTN_903t", "TTN_903t2", "TTN_903t3", "TTN_951t", "TTN_960t", "TTN_960t2", "TTN_960t3", "TTN_960t4",
            "TTN_960t4e", "TTN_960t4e2", "TTN_960t6", "VAC_340e", "VAC_413e3", "VAC_413t", "VAC_443e", "VAC_503e",
            "VAC_507e", "VAC_519t3", "VAC_957e", "WC_026t", "WON_064ts", "WORK_013e", "WORK_063e", "WW_001t11",
            "WW_001t11e", "WW_001t12", "WW_001t13", "WW_001t14", "WW_001t14e", "WW_001t16", "WW_001t17", "WW_001t18",
            "WW_001t2", "WW_001t23", "WW_001t23e", "WW_001t24", "WW_001t25", "WW_001t25e", "WW_001t25e2", "WW_001t26",
            "WW_001t26e", "WW_001t27", "WW_001t3", "WW_001t4", "WW_001t5", "WW_001t7", "WW_001t8", "WW_001t8e",
            "WW_001t9", "WW_003e", "WW_324e", "WW_356e", "WW_358e", "WW_365e", "WW_375e", "WW_379e",
            "WW_403e", "WW_403e1", "WW_403e2", "WW_419e", "WW_437t", "WW_808e", "YOG_502t", "YOG_516t",
            "YOG_516t2", "YOG_516t3", "YOG_525e", "YOG_525e1", "YOG_525t", "YOP_003t", "YOP_007e", "YOP_011t",
            "YOP_015e", "YOP_015t", "YOP_018e", "YOP_025t",
            // W5SUPPORT END
        });

        /// <summary>
        /// The wave-5 cards whose rows the file already had (unscripted stubs until their wave), ordinal, as <see cref="Wave4PriorRows"/>.
        /// </summary>
        public static IReadOnlyList<string> Wave5PriorRows { get; } = Array.AsReadOnly(new string[]
        {
            // W5PRIOR BEGIN
            "AT_088", "DRG_008", "DRG_019", "DRG_021", "DRG_027", "DRG_030", "DRG_050", "DRG_051",
            "DRG_099", "DRG_202", "DRG_203", "DRG_217", "DRG_218", "DRG_242", "DRG_246", "DRG_247",
            "DRG_248", "DRG_249", "DRG_250", "DRG_251", "DRG_255", "DRG_258", "DRG_300", "DRG_303",
            "DRG_317", "DRG_323", "DRG_324", "DRG_600", "DRG_610", "DRG_620", "DRG_650", "DRG_660",
            "GVG_065", "GVG_066", "GVG_088",
            // W5PRIOR END
        });

        /// <summary>
        /// Wave 6 (2026-12-01, in batches), ordinal: cards earlier waves left out (a missing mechanic, wording the batch could not settle, a
        /// token row the data lacked), each batch building the mechanics its cards need once (Wave6L*CardsGen, Actions/*Rules). Same ids as
        /// overrides `waves` entry 6. Collectible cards only.
        /// </summary>
        public static IReadOnlyList<string> Wave6 { get; } = Array.AsReadOnly(new string[]
        {
            // W6 BEGIN
            "AT_034", "AV_113", "AV_115", "AV_202", "AV_204", "AV_205", "AV_206", "AV_258",
            "AV_283", "AV_405", "BAR_323", "CORE_DRG_037", "CORE_DRG_090", "CORE_GIFT_04", "CORE_MAW_000", "CORE_MAW_014",
            "CORE_MAW_021", "CORE_MAW_023", "CORE_REV_000", "CORE_REV_002", "CORE_REV_006", "CORE_REV_011", "CORE_REV_018", "CORE_REV_022",
            "CORE_REV_238", "CORE_REV_242", "CORE_REV_245", "CORE_REV_246", "CORE_REV_337", "CORE_REV_370", "CORE_REV_371", "CORE_REV_377",
            "CORE_REV_507", "CORE_REV_829", "CORE_REV_942", "CORE_REV_959", "CORE_RLK_919", "CORE_TOY_101", "CS3_001", "DEEP_001",
            "DEEP_002", "DEEP_012", "DEEP_015", "DEEP_017", "DEEP_019", "DMF_074", "DMF_108", "DMF_254",
            "DRG_028", "DRG_031", "DRG_037", "DRG_068", "DRG_082", "DRG_086", "DRG_090", "DRG_205",
            "DRG_208", "DRG_252", "DRG_253", "DRG_270", "DRG_302", "DRG_306", "DRG_308", "DRG_319",
            "DRG_321", "DRG_401", "ETC_080", "ETC_085", "ETC_107", "ETC_108", "ETC_109", "ETC_113",
            "ETC_329", "ETC_382", "ETC_385", "ETC_400", "ETC_409", "ETC_424", "ETC_428", "GDB_118",
            "GDB_121", "GDB_128", "GDB_129", "GDB_131", "GDB_133", "GDB_136", "GDB_144", "GDB_234",
            "GDB_237", "GDB_304", "GDB_341", "GDB_439", "GDB_448", "GDB_462", "GDB_469", "GDB_470",
            "GDB_472", "GDB_475", "GDB_841", "GDB_842", "GDB_873", "GIFT_04", "GVG_074", "GVG_087",
            "JAM_000", "JAM_010", "JAM_012", "JAM_015", "JAM_018", "JAM_033", "LEG_CS3_001", "LEG_TTN_908",
            "MAW_000", "MAW_014", "MAW_021", "MAW_023", "MIS_027", "MIS_102", "MIS_305", "MIS_706",
            "MIS_902", "MIS_914", "NX2_001", "NX2_033", "NX2_044", "REV_000", "REV_002", "REV_006",
            "REV_011", "REV_018", "REV_022", "REV_238", "REV_242", "REV_245", "REV_246", "REV_337",
            "REV_370", "REV_371", "REV_377", "REV_507", "REV_829", "REV_925", "REV_942", "REV_959",
            "RLK_214", "RLK_218", "RLK_527", "RLK_534", "RLK_545", "RLK_546", "RLK_568", "RLK_569",
            "RLK_570", "RLK_571", "RLK_572", "RLK_591", "RLK_604", "RLK_912", "RLK_919", "RLK_927",
            "RLK_952", "SCH_140", "SCH_159", "SCH_259", "SCH_305", "SCH_351", "SCH_603", "SC_000",
            "SC_002", "SC_003", "SC_004", "SC_011", "SC_018", "SC_019", "SC_020", "SC_022",
            "SC_752", "SC_754", "SC_757", "SC_758", "SC_765", "SW_322", "TID_744", "TOY_101",
            "TOY_385", "TOY_388", "TOY_501", "TOY_509", "TOY_512", "TOY_520", "TOY_527", "TOY_528",
            "TOY_530", "TOY_645", "TOY_647", "TOY_800", "TOY_802", "TOY_803", "TOY_807", "TOY_809",
            "TOY_823", "TOY_825", "TOY_866", "TOY_880", "TOY_882", "TOY_943", "TSC_006", "TSC_023",
            "TSC_924", "TSC_955", "TSC_956", "TSC_959", "TTN_071", "TTN_079", "TTN_083", "TTN_087",
            "TTN_088", "TTN_090", "TTN_317", "TTN_401", "TTN_462", "TTN_469", "TTN_470", "TTN_478",
            "TTN_482", "TTN_485", "TTN_503", "TTN_712", "TTN_717", "TTN_722", "TTN_726", "TTN_727",
            "TTN_732", "TTN_733", "TTN_741", "TTN_742", "TTN_744", "TTN_811", "TTN_830", "TTN_840",
            "TTN_842", "TTN_844", "TTN_857", "TTN_906", "TTN_923", "TTN_927", "TTN_930", "TTN_950",
            "TTN_955", "ULD_140", "ULD_155", "ULD_180", "ULD_229", "ULD_500", "VAC_321", "VAC_333",
            "VAC_337", "VAC_338", "VAC_341", "VAC_406", "VAC_407", "VAC_415", "VAC_418", "VAC_426",
            "VAC_427", "VAC_431", "VAC_439", "VAC_440", "VAC_442", "VAC_444", "VAC_447", "VAC_449",
            "VAC_506", "VAC_508", "VAC_511", "VAC_524", "VAC_525", "VAC_527", "VAC_529", "VAC_558",
            "VAC_702", "VAC_907", "VAC_916", "VAC_919", "VAC_920", "VAC_926", "VAC_932", "VAC_935",
            "VAC_936", "VAC_941", "VAC_945", "VAC_949", "VAC_955", "VAC_956", "VAC_959", "VAC_961",
            "WON_015", "WON_026", "WON_039", "WON_040", "WON_041", "WON_053", "WON_077", "WON_078",
            "WON_090", "WON_091", "WON_092h", "WON_103", "WON_318", "WORK_001", "WORK_006", "WORK_007",
            "WORK_014", "WORK_017", "WORK_022", "WORK_024", "WORK_025", "WORK_026", "WORK_030", "WORK_031",
            "WORK_042", "WORK_043", "WORK_050", "WORK_070", "WW_053", "WW_091", "WW_327", "WW_333",
            "WW_337", "WW_341", "WW_364", "WW_383", "WW_399", "WW_400", "WW_401", "WW_408",
            "WW_421", "WW_422", "WW_425", "WW_429", "WW_430", "WW_816", "WW_824", "WW_827",
            "YOD_027", "YOG_300", "YOG_401", "YOG_410", "YOG_503", "YOG_505", "YOG_522", "YOP_024",
            // W6 END
        });

        /// <summary>The rows wave 6 added for its cards' tokens, options and enchantments, ordinal (as <see cref="Wave4Support"/>).</summary>
        public static IReadOnlyList<string> Wave6Support { get; } = Array.AsReadOnly(new string[]
        {
            // W6SUPPORT BEGIN
            "AV_113p", "AV_113t1", "AV_113t2", "AV_113t2e", "AV_113t3", "AV_113t3t2", "AV_113t7", "AV_113t8",
            "AV_113t9", "AV_113t9e", "AV_115e5", "AV_146", "AV_202p", "AV_202t2", "AV_204e", "AV_204p",
            "AV_204t2", "AV_205a", "AV_205p", "AV_205pb", "AV_206p", "AV_206pe", "AV_258p", "AV_258p2",
            "AV_258pt", "AV_258pt3", "AV_258pt4", "AV_258pt7", "AV_258t", "AV_258t2", "AV_258t3", "AV_258t4",
            "AV_258t6", "BAR_323e", "CS2_058", "CS2_058e", "CS3_001e", "CS3_001e2", "DEEP_001e", "DEEP_002t",
            "DEEP_002t2", "DEEP_002t3", "DEEP_002te", "DEEP_012e", "DEEP_015e", "DEEP_017e", "DEEP_019e", "DMF_074a",
            "DMF_074b", "DMF_108e", "DMF_254t3", "DMF_254t4", "DMF_254t5", "DMF_254t5t", "DMF_254t7", "ETC_085e",
            "ETC_085e2", "ETC_085t", "ETC_085t2", "ETC_085t3", "ETC_085t4", "ETC_085t6", "ETC_085t7", "ETC_085t8",
            "ETC_107e", "ETC_107e2", "ETC_108e", "ETC_109e", "ETC_113e", "ETC_113t", "ETC_409e", "ETC_424e",
            "ETC_428e", "ETC_t8t", "GDB_118t", "GDB_118t2", "GDB_121e", "GDB_129e", "GDB_136e", "GDB_144e",
            "GDB_234t", "GDB_237t", "GDB_304e", "GDB_439e", "GDB_470e", "GDB_842e2", "GDB_842e3", "GDB_873e",
            "JAM_000t", "JAM_000t2", "JAM_000t3", "JAM_000t4", "JAM_012t", "JAM_012t2", "JAM_012t3", "JAM_012t4",
            "JAM_015e", "JAM_015t", "JAM_015t2", "JAM_015t3", "JAM_015t4", "JAM_018t", "JAM_018t2", "JAM_018t3",
            "JAM_018t3e", "JAM_018t4", "JAM_018t5", "JAM_033t", "JAM_033t2", "JAM_033t3", "JAM_033t4", "MAW_014e2",
            "MAW_021e", "MAW_021e2", "MAW_023e", "MAW_023e2", "MIS_305e", "MIS_305e2", "MIS_902e", "NX2_001e",
            "REV_000e", "REV_011e", "REV_018e", "REV_246e2", "REV_337e", "REV_337e2", "REV_371e", "REV_507e",
            "REV_829e", "REV_942e", "REV_942e2", "RLK_214t", "RLK_218e", "RLK_218e3", "RLK_527e2", "RLK_546e",
            "RLK_570e3", "RLK_570e4", "RLK_570t1", "RLK_570t1t1", "RLK_570t1t2", "RLK_570t1t3", "RLK_570t1t4", "RLK_570t2",
            "RLK_570t2t1", "RLK_570t2t2", "RLK_570t3", "RLK_570t3t", "RLK_570t4", "RLK_570t4t1", "RLK_570t4t2", "RLK_570t4t3",
            "RLK_570t5", "RLK_570tt1", "RLK_570tt2", "RLK_570tt3", "RLK_570tt4", "RLK_570tt5", "RLK_591e", "RLK_591e1",
            "RLK_591e2", "RLK_604t", "RLK_919e", "RLK_927e", "SCH_159e", "SCH_159e2", "SCH_259t", "SCH_305d",
            "SCH_305e", "SCH_305e2", "SCH_305e3", "SCH_351a", "SCH_351b", "SCH_351e", "SCH_351e2", "SC_000te",
            "SC_000te2", "SC_002e", "SC_002e2", "SC_003t", "SC_003te", "SC_004hp", "SC_006", "SC_011e",
            "SC_671t1", "SC_754e", "SC_754p", "SC_757e", "SW_322e", "SW_322e2", "SW_322e3", "SW_322t",
            "SW_322t2", "SW_322t4", "TID_744e", "TOY_388e2", "TOY_388e3", "TOY_501e", "TOY_501t", "TOY_512e",
            "TOY_512e1", "TOY_520e", "TOY_527e", "TOY_527e1", "TOY_645t", "TOY_645t1", "TOY_647e2", "TOY_647e3",
            "TOY_800e1", "TOY_803e", "TOY_803e2", "TOY_825e", "TOY_825e2", "TOY_825e3", "TOY_825t", "TOY_825t2",
            "TOY_866e", "TSC_006e", "TSC_006e2", "TSC_955t", "TTN_079e", "TTN_079e1", "TTN_083t", "TTN_087e",
            "TTN_317e", "TTN_401e", "TTN_470e", "TTN_470t", "TTN_485e1", "TTN_503e", "TTN_717t", "TTN_717t1",
            "TTN_717t2", "TTN_717t3", "TTN_726e", "TTN_727t", "TTN_732e", "TTN_741e", "TTN_742e", "TTN_744e1",
            "TTN_811e", "TTN_811e1", "TTN_830e", "TTN_830e2", "TTN_833t", "TTN_840e1", "TTN_842t1", "TTN_844e",
            "TTN_923e", "TTN_930t", "TTN_950t", "TTN_950t3", "TTN_955A", "TTN_955B", "TTN_955Be", "VAC_321t",
            "VAC_338e", "VAC_338t", "VAC_338t2", "VAC_406e", "VAC_426e", "VAC_426e2", "VAC_427e", "VAC_449e1",
            "VAC_449t", "VAC_449t1", "VAC_449t10", "VAC_449t11", "VAC_449t12", "VAC_449t13", "VAC_449t14", "VAC_449t15",
            "VAC_449t16", "VAC_449t17", "VAC_449t18", "VAC_449t19", "VAC_449t2", "VAC_449t20", "VAC_449t3", "VAC_449t4",
            "VAC_449t5", "VAC_449t6", "VAC_449t7", "VAC_449t8", "VAC_449t9", "VAC_511e", "VAC_511e2", "VAC_511t",
            "VAC_524e", "VAC_524e2", "VAC_525e", "VAC_525t1", "VAC_525t2", "VAC_558t", "VAC_702t", "VAC_702t2",
            "VAC_702t3", "VAC_702t4", "VAC_907t1", "VAC_907t2", "VAC_907t3", "VAC_916t2", "VAC_916t3", "VAC_919e",
            "VAC_919e2", "VAC_920e", "VAC_926e", "VAC_932e", "VAC_935e", "VAC_935t", "VAC_935t2", "VAC_941e",
            "VAC_945e", "VAC_945t", "VAC_955t", "VAC_959t01", "VAC_959t01e", "VAC_959t01e2", "VAC_959t01t", "VAC_959t05",
            "VAC_959t05t", "VAC_959t06", "VAC_959t06e", "VAC_959t06t", "VAC_959t07", "VAC_959t07t", "VAC_959t08", "VAC_959t08t",
            "VAC_959t09", "VAC_959t09t", "VAC_959t10", "VAC_959t10t", "WON_015e", "WON_026e", "WON_026e2", "WON_039e",
            "WON_039e2", "WON_040e", "WON_041t", "WON_041t2", "WON_041t2e", "WON_041t3", "WON_041t4", "WON_053t",
            "WON_053t2", "WON_053t2e", "WON_053t3", "WON_053t3e", "WON_053t4", "WON_053t5", "WON_053t5e", "WON_053t6",
            "WON_053t6e", "WON_053t7", "WON_053t7e", "WON_077e", "WON_077e2", "WON_090e", "WON_092he", "WON_092p",
            "WON_103e", "WORK_001e", "WORK_001e2", "WORK_017e", "WORK_017e2", "WORK_017t", "WORK_017te", "WORK_022e",
            "WORK_024t", "WORK_024te", "WORK_025a", "WORK_025ae", "WORK_025b", "WORK_025be", "WORK_026e", "WORK_026e2",
            "WORK_026e3", "WORK_030t", "WORK_042e", "WORK_050e", "WORK_050t", "WORK_070e", "WW_327e", "WW_327e2",
            "WW_337e", "WW_337t", "WW_341e", "WW_364t", "WW_364te", "WW_383e", "WW_422e", "WW_422e2",
            "WW_425e", "WW_430e", "WW_816e", "WW_816t", "WW_824e", "WW_824t", "YOD_027e", "YOG_300e",
            "YOG_503e1", "YOG_505e", "YOG_522e", "YOP_024t",
            // W6SUPPORT END
        });

        /// <summary>The wave-6 cards whose rows the file already had (unscripted stubs until their wave), ordinal.</summary>
        public static IReadOnlyList<string> Wave6PriorRows { get; } = Array.AsReadOnly(new string[]
        {
            // W6PRIOR BEGIN
            "AT_034", "DRG_028", "DRG_031", "DRG_037", "DRG_068", "DRG_082", "DRG_086", "DRG_090",
            "DRG_205", "DRG_208", "DRG_252", "DRG_253", "DRG_270", "DRG_302", "DRG_306", "DRG_308",
            "DRG_319", "DRG_321", "DRG_401", "GVG_074", "GVG_087", "REV_925", "ULD_140", "ULD_155",
            "ULD_180", "ULD_229", "ULD_500",
            // W6PRIOR END
        });

        /// <summary>
        /// Wave 7 (2026-12-02), ordinal: the cards wave 6 left out whose data a web lookup then found in full (Zayle's decks, Harth
        /// Stonebrew's hands, Cho'gall's anomalies, the Champions of Azeroth, Dungar's Adventurers, Fel Fissure's Sigil). Same ids as
        /// overrides `waves` entry 7. Collectible cards only.
        /// </summary>
        public static IReadOnlyList<string> Wave7 { get; } = Array.AsReadOnly(new string[]
        {
            // W7 BEGIN
            "CORE_GIFT_01", "DAL_800", "DEEP_013", "GIFT_01", "SW_079", "WON_113", "YOG_530",
            // W7 END
        });

        /// <summary>The rows wave 7 added for its cards' tokens, options, anomalies and enchantments, ordinal (as <see cref="Wave4Support"/>).</summary>
        public static IReadOnlyList<string> Wave7Support { get; } = Array.AsReadOnly(new string[]
        {
            // W7SUPPORT BEGIN
            "DEEP_013t", "SW_079e4", "SW_079e5", "SW_079e6", "SW_079t", "SW_079t2", "SW_079t3", "TOY_400t3",
            "TOY_400t3e", "TOY_400t3t", "TOY_400t4", "TOY_400t5", "TOY_400t6", "TOY_400t6p", "TOY_400t6p2", "TOY_400t7",
            "TOY_400t8", "TOY_401t", "TOY_401t2", "TTN_002t1", "TTN_002t11", "TTN_002t14", "TTN_002t15", "TTN_002t15e",
            "TTN_002t20", "TTN_002t20e", "TTN_002t21", "TTN_002t21e", "TTN_002t22", "TTN_002t24", "TTN_002t30", "TTN_002t30e",
            "TTN_002t32", "TTN_002t35", "TTN_002t36", "TTN_002t41", "TTN_002t41e", "TTN_002t41e1", "TTN_002t43", "TTN_002t43e",
            "TTN_002t43e1", "TTN_002t44", "TTN_002t44e", "TTN_002t45", "TTN_002t45e1", "TTN_002t5", "TTN_002t50", "TTN_002t9",
            "TTN_002t9e", "WON_113a", "WON_113b",
            // W7SUPPORT END
        });

        /// <summary>The wave-7 cards whose rows the file already had (unscripted stubs until their wave), ordinal.</summary>
        public static IReadOnlyList<string> Wave7PriorRows { get; } = Array.AsReadOnly(new string[]
        {
            // W7PRIOR BEGIN
            "DAL_800",
            // W7PRIOR END
        });

        /// <summary>
        /// Wave 8 (2026-12-02), ordinal: the last cards waves 6 and 7 left out (mechanics too large for one batch, behaviour the wiki
        /// did not specify, deck-construction cards, rows the data lacked), added in batches. Same ids as overrides `waves` entry 8.
        /// Collectible cards only.
        /// </summary>
        public static IReadOnlyList<string> Wave8 { get; } = Array.AsReadOnly(new string[]
        {
            // W8 BEGIN
            "BAR_079", "DEEP_022", "ETC_316", "GDB_140", "GDB_145", "MIS_916", "SC_013", "TOY_829",
            "TOY_830", "TOY_879", "TTN_330", "TTN_718", "TTN_920", "TTN_924", "TTN_932", "VAC_432",
            "VAC_523", "VAC_922", "WW_359",
            // W8 END
        });

        /// <summary>The rows wave 8 added for its cards' tokens, options and enchantments, ordinal (as <see cref="Wave4Support"/>).</summary>
        public static IReadOnlyList<string> Wave8Support { get; } = Array.AsReadOnly(new string[]
        {
            // W8SUPPORT BEGIN
            "BAR_079_m1", "BAR_079_m2", "BAR_079_m3", "BAR_079t10", "BAR_079t10b", "BAR_079t10be", "BAR_079t10ce", "BAR_079t10e",
            "BAR_079t11", "BAR_079t12", "BAR_079t12b", "BAR_079t12c", "BAR_079t13", "BAR_079t13b", "BAR_079t13c", "BAR_079t14",
            "BAR_079t14b", "BAR_079t14c", "BAR_079t15", "BAR_079t15b", "BAR_079t15c", "BAR_079t4", "BAR_079t5", "BAR_079t6",
            "BAR_079t7", "BAR_079t8", "BAR_079t9", "GDB_140e", "GDB_145e", "GDB_145e2", "MIS_916a", "MIS_916b",
            "MIS_916c", "MIS_916e", "TOY_829hp", "TOY_829hp3", "TOY_829t", "TOY_830e", "TOY_879t", "TTN_920e1",
            "TTN_920e2", "TTN_920t10", "TTN_920t5", "TTN_920t6", "TTN_920t6e1", "TTN_920t7", "TTN_920t7e", "TTN_920t8",
            "TTN_920t9", "TTN_924e", "VAC_523t", "WW_359t", "bar_079t10c",
            // W8SUPPORT END
        });

        /// <summary>The wave-8 cards whose rows the file already had (unscripted stubs until their wave), ordinal.</summary>
        public static IReadOnlyList<string> Wave8PriorRows { get; } = Array.AsReadOnly(new string[]
        {
            // W8PRIOR BEGIN
            // W8PRIOR END
        });

        /// <summary>
        /// Wave 9 (2026-12-02), ordinal: the cards waves 6 to 8 left out whose behaviour the owner then supplied (the owner's notes and
        /// rulings are the spec). Same ids as overrides `waves` entry 9. Collectible cards only.
        /// </summary>
        public static IReadOnlyList<string> Wave9 { get; } = Array.AsReadOnly(new string[]
        {
            // W9 BEGIN
            "BOT_914", "DEEP_000", "ETC_207", "ETC_210", "ETC_386", "ETC_387", "GDB_142", "GDB_447",
            "JAM_037", "TOY_330", "TOY_373", "TOY_524", "TOY_812", "TTN_450", "TTN_454", "TTN_455",
            "TTN_459", "TTN_736", "TTN_751", "TTN_850", "WON_027", "WORK_027", "WW_010", "WW_026",
            "WW_0700",
            // W9 END
        });

        /// <summary>The rows wave 9 added for its cards' tokens, parts, options and enchantments, ordinal (as <see cref="Wave4Support"/>).</summary>
        public static IReadOnlyList<string> Wave9Support { get; } = Array.AsReadOnly(new string[]
        {
            // W9SUPPORT BEGIN
            "ETC_207t", "ETC_207t2", "ETC_386t", "ETC_387b", "ETC_387c", "ETC_387ct", "ETC_387t", "GDB_136t",
            "JAM_037t", "TOY_330t10", "TOY_330t11", "TOY_330t12", "TOY_330t5", "TOY_330t6", "TOY_330t7", "TOY_330t8",
            "TOY_330t9", "TOY_330t92", "TOY_330t93", "TOY_330t94", "TOY_330t94e", "TOY_330t95", "TOY_330t95e1", "TOY_330t96",
            "TOY_330t97", "TOY_330t98", "TOY_330t99", "TOY_373t", "TTN_060t", "TTN_060t1", "TTN_060t10", "TTN_060t10t",
            "TTN_060t10t1", "TTN_060t12", "TTN_060t12t", "TTN_060t12t1", "TTN_060t13", "TTN_060t13t", "TTN_060t13t1", "TTN_060t2",
            "TTN_060t3", "TTN_060t4", "TTN_060t5", "TTN_060t6", "TTN_060t7", "TTN_060t7t", "TTN_060t7t1", "TTN_060t8",
            "TTN_060t8t", "TTN_060t8t1", "TTN_060t9", "TTN_450e", "TTN_450t", "TTN_450t2", "TTN_450t3", "TTN_850e1",
            "TU5_CS2_127", "WORK_027t1", "WORK_027t2", "WORK_027t3", "WW_010hexfrog", "WW_010t", "WW_0700p", "WW_0700p1",
            "WW_0700p2", "WW_0700p3", "WW_0700p4", "WW_0700p4e1", "WW_0700p5", "WW_0700p6", "WW_0700p7",
            // W9SUPPORT END
        });

        /// <summary>The wave-9 cards whose rows the file already had (unscripted stubs until their wave), ordinal.</summary>
        public static IReadOnlyList<string> Wave9PriorRows { get; } = Array.AsReadOnly(new string[]
        {
            // W9PRIOR BEGIN
            "BOT_914",
            // W9PRIOR END
        });

        /// <summary>
        /// Overlay rows wave 9 added for no card of its own: Treasure Hunter Eudora, a card of a Whizbang the Wonderful recipe (the owner's
        /// ruling: kept in the recipe), unscripted in wave 9 and scripted by wave 10 (a wave-10 prior row, <see cref="Wave10PriorRows"/>).
        /// </summary>
        public static IReadOnlyList<string> Wave9UnscriptedRows { get; } = Array.AsReadOnly(new[] { "VAC_464" });

        /// <summary>
        /// Wave 10 (2026-12-02), ordinal: the last cards, whose behaviour the owner supplied (his notes of 2026-12-02 are the spec). Same ids
        /// as overrides `waves` entry 10. Collectible cards only.
        /// </summary>
        public static IReadOnlyList<string> Wave10 { get; } = Array.AsReadOnly(new string[]
        {
            // W10 BEGIN
            "GDB_854", "ONY_005", "SCH_199", "TOY_700", "VAC_420", "VAC_464", "VAC_923", "WON_144",
            // W10 END
        });

        /// <summary>The rows wave 10 added for its cards' tokens, forms, treasures and enchantments, ordinal (as <see cref="Wave4Support"/>).</summary>
        public static IReadOnlyList<string> Wave10Support { get; } = Array.AsReadOnly(new string[]
        {
            // W10SUPPORT BEGIN
            "ONY_005ta1", "ONY_005ta10", "ONY_005ta11", "ONY_005ta12", "ONY_005ta13", "ONY_005ta2", "ONY_005ta2e", "ONY_005ta3",
            "ONY_005ta4", "ONY_005ta5", "ONY_005ta5t", "ONY_005ta6", "ONY_005ta7", "ONY_005ta7e", "ONY_005ta8", "ONY_005ta9",
            "ONY_005ta9t", "ONY_005tb1", "ONY_005tb12", "ONY_005tb13", "ONY_005tb14", "ONY_005tb1e", "ONY_005tb2", "ONY_005tb2e",
            "ONY_005tb4", "ONY_005tb5", "ONY_005tb5t", "ONY_005tb7", "ONY_005tb7e", "ONY_005tb8", "ONY_005tb8e", "ONY_005tb9",
            "ONY_005tb9e", "ONY_005tc1", "ONY_005tc2", "ONY_005tc3", "ONY_005tc5", "ONY_005tc6", "ONY_005tc6e", "ONY_005tc7",
            "SCH_199t", "SCH_199t10", "SCH_199t11", "SCH_199t12", "SCH_199t12e", "SCH_199t13", "SCH_199t14", "SCH_199t15",
            "SCH_199t16", "SCH_199t17", "SCH_199t17e", "SCH_199t18", "SCH_199t19", "SCH_199t2", "SCH_199t20", "SCH_199t21",
            "SCH_199t22", "SCH_199t23", "SCH_199t24", "SCH_199t25", "SCH_199t26", "SCH_199t26t", "SCH_199t27", "SCH_199t28",
            "SCH_199t29", "SCH_199t29e", "SCH_199t3", "SCH_199t30", "SCH_199t31", "SCH_199t32", "SCH_199t33", "SCH_199t34",
            "SCH_199t35", "SCH_199t36", "SCH_199t37", "SCH_199t38", "SCH_199t3e", "SCH_199t4", "SCH_199t5", "SCH_199t6",
            "SCH_199t7", "SCH_199t7e", "SCH_199t8", "SCH_199t9", "TOY_700t", "TOY_700t1", "TOY_700t10", "TOY_700t11",
            "TOY_700t12", "TOY_700t12e", "TOY_700t13", "TOY_700t13e", "TOY_700t14", "TOY_700t2", "TOY_700t3", "TOY_700t4",
            "TOY_700t6", "TOY_700t7", "TOY_700t8", "TOY_700t9", "TOY_700t9t2", "VAC_464t", "VAC_464t10", "VAC_464t11",
            "VAC_464t12", "VAC_464t14", "VAC_464t15", "VAC_464t16", "VAC_464t17", "VAC_464t18", "VAC_464t19", "VAC_464t2",
            "VAC_464t20", "VAC_464t21", "VAC_464t22", "VAC_464t23", "VAC_464t24", "VAC_464t25", "VAC_464t26", "VAC_464t27",
            "VAC_464t27t", "VAC_464t28", "VAC_464t29", "VAC_464t3", "VAC_464t30", "VAC_464t31", "VAC_464t4", "VAC_464t5",
            "VAC_464t6", "VAC_464t7", "VAC_464t8", "VAC_464t9", "VAC_923e2", "VAC_923t",
            // W10SUPPORT END
        });

        /// <summary>The wave-10 cards whose rows the file already had (unscripted until their wave), ordinal.</summary>
        public static IReadOnlyList<string> Wave10PriorRows { get; } = Array.AsReadOnly(new string[]
        {
            // W10PRIOR BEGIN
            "VAC_464",
            // W10PRIOR END
        });

        /// <summary>
        /// Wave 11 (2026-12-18), ordinal: the Duels heroes, hero powers, signature, passive and active treasures the offline Duels mode
        /// offers (docs/design/duels.md). Same ids as overrides `waves` entry 11. None is collectible: they are run content, never in a
        /// collection or a random pool. Reprint rows among them play as their original (Reprints.ApplyAdded).
        /// </summary>
        public static IReadOnlyList<string> Wave11Duels { get; } = Array.AsReadOnly(new string[]
        {
            // W11 BEGIN
            "PVPDR_042", "PVPDR_AV_Passive23", "PVPDR_AV_Passive27", "PVPDR_AV_Passive30", "PVPDR_AV_Passive37", "PVPDR_BAR_Passive28",
            "PVPDR_Brann_HP1", "PVPDR_Brann_HP2", "PVPDR_Brann_T1", "PVPDR_Brann_T2", "PVPDR_Brann_T3", "PVPDR_Brann_T5", "PVPDR_Brann_T6",
            "PVPDR_DMF_Magep1", "PVPDR_DMF_Paladinp1", "PVPDR_DMF_Paladint1", "PVPDR_DMF_Paladint2", "PVPDR_DMF_Warriorp1",
            "PVPDR_DMF_Warriort1", "PVPDR_DMF_Warriort2", "PVPDR_Darius_P1", "PVPDR_Darius_P2", "PVPDR_Darius_P3", "PVPDR_Darius_T1",
            "PVPDR_Darius_T2", "PVPDR_Darius_T3", "PVPDR_Darius_T4", "PVPDR_Darius_T5", "PVPDR_Darius_T6", "PVPDR_Elise_HP1",
            "PVPDR_Elise_HP2", "PVPDR_Elise_T1", "PVPDR_Elise_T2", "PVPDR_Elise_T3", "PVPDR_Finley_HP1", "PVPDR_Finley_HP2",
            "PVPDR_Finley_T1", "PVPDR_Finley_T2", "PVPDR_Finley_T5", "PVPDR_Hero_Brann", "PVPDR_Hero_Darius", "PVPDR_Hero_Elise",
            "PVPDR_Hero_Finley", "PVPDR_Hero_Illucia", "PVPDR_Hero_Mozaki", "PVPDR_Hero_Rattlegore", "PVPDR_Hero_Reno",
            "PVPDR_Hero_Turalyon", "PVPDR_Reno_HP1", "PVPDR_Reno_HP2", "PVPDR_Reno_T1", "PVPDR_Reno_T2", "PVPDR_Reno_T3",
            "PVPDR_SCH_Active01", "PVPDR_SCH_Active02", "PVPDR_SCH_Active07", "PVPDR_SCH_Active08", "PVPDR_SCH_Active10",
            "PVPDR_SCH_Active11", "PVPDR_SCH_Active19", "PVPDR_SCH_Active20", "PVPDR_SCH_Active21", "PVPDR_SCH_Active23",
            "PVPDR_SCH_Active27", "PVPDR_SCH_Active28", "PVPDR_SCH_Active29", "PVPDR_SCH_Active30", "PVPDR_SCH_Active31",
            "PVPDR_SCH_Active35", "PVPDR_SCH_Active38", "PVPDR_SCH_Active39", "PVPDR_SCH_Active42", "PVPDR_SCH_Active43",
            "PVPDR_SCH_Active45", "PVPDR_SCH_Active46", "PVPDR_SCH_Active47", "PVPDR_SCH_Active48", "PVPDR_SCH_Active49",
            "PVPDR_SCH_Active50", "PVPDR_SCH_Active51", "PVPDR_SCH_Active52", "PVPDR_SCH_Active54",
            "PVPDR_SCH_Active55", "PVPDR_SCH_Active56", "PVPDR_SCH_Active57", "PVPDR_SCH_Active61", "PVPDR_SCH_Magep3", "PVPDR_SCH_Maget3",
            "PVPDR_SCH_Passive08", "PVPDR_SCH_Passive11", "PVPDR_SCH_Passive14", "PVPDR_SCH_Passive17", "PVPDR_SCH_Passive23",
            "PVPDR_SCH_Passive32", "PVPDR_SCH_Passive36", "PVPDR_SCH_Passive39", "PVPDR_SCH_Priestp1", "PVPDR_SCH_Priestt1",
            "PVPDR_SCH_Warriorp1", "PVPDR_SCH_Warriort2", "PVPDR_SW_Passive21", "PVPDR_SW_Passive_09", "PVPDR_YOP_Active01",
            "PVPDR_YOP_MageP1", "PVPDR_YOP_MageT3", "PVPDR_YOP_PaladinP1", "PVPDR_YOP_PriestP1",
            "PVPDR_YOP_PriestT1", "PVPDR_YOP_PriestT2", "PVPDR_YOP_WarPalT1", "PVPDR_YOP_WarriorT1",
            // W11 END
        });

        /// <summary>The rows wave 11 added for its cards' tokens and enchantments, ordinal (as <see cref="Wave4Support"/>).</summary>
        public static IReadOnlyList<string> Wave11Support { get; } = Array.AsReadOnly(new string[]
        {
            // W11SUPPORT BEGIN
            "PVPDR_042e", "PVPDR_AV_Passive23e1", "PVPDR_AV_Passive27e1", "PVPDR_AV_Passive27e2", "PVPDR_AV_Passive30e1",
            "PVPDR_BAR_Passive28e1", "PVPDR_BAR_Passive28e2", "PVPDR_DMF_Paladint1e", "PVPDR_DMF_Paladint1e2", "PVPDR_DMF_Paladint2e",
            "PVPDR_Darius_P2e", "PVPDR_SCH_Passive11e1", "PVPDR_SCH_Passive11e2", "PVPDR_SCH_Passive14e1", "PVPDR_SCH_Passive17e",
            "PVPDR_SCH_Passive23e", "PVPDR_SCH_Passive32e", "PVPDR_SCH_Passive32e2", "PVPDR_SCH_Passive36e", "PVPDR_SCH_Passive39e",
            "PVPDR_SCH_Passive39e2", "PVPDR_SCH_Warriorp1e", "PVPDR_SCH_Warriort2e1", "PVPDR_SW_Passive21e", "PVPDR_SW_Passive21e2",
            "PVPDR_SW_Passive_09e1", "PVPDR_YOP_MageP1m1", "PVPDR_YOP_PaladinP1e1", "PVPDR_YOP_PriestP1m1", "PVPDR_YOP_PriestP1m1e",
            "PVPDR_YOP_PriestT2e1",
            // W11SUPPORT END
        });

        /// <summary>Every wave card, wave by wave.</summary>
        public static IReadOnlyList<string> Ids { get; } = Array.AsReadOnly(Wave1.Concat(Wave2).Concat(Wave3).Concat(Wave4).Concat(Wave5).Concat(Wave6).Concat(Wave7).Concat(Wave8).Concat(Wave9).Concat(Wave10).ToArray());

        // The Duels cards (wave 11) are wave cards too, though not collectible (Ids lists the collectible ones).
        private static readonly HashSet<string> CardIds = new HashSet<string>(Ids.Concat(Wave11Duels), StringComparer.Ordinal);

        // Wave of each listed id; 0 marks an id listed twice (Validate refuses it).
        private static readonly Dictionary<string, int> Waves = Wave1.Select(id => (id, wave: 1)).Concat(Wave2.Select(id => (id, wave: 2)))
            .Concat(Wave2Support.Select(id => (id, wave: 2))).Concat(Wave3.Select(id => (id, wave: 3)))
            .Concat(Wave3Support.Select(id => (id, wave: 3))).Concat(Wave4.Select(id => (id, wave: 4)))
            .Concat(Wave4Support.Select(id => (id, wave: 4))).Concat(Wave5.Select(id => (id, wave: 5)))
            .Concat(Wave5Support.Select(id => (id, wave: 5))).Concat(Wave6.Select(id => (id, wave: 6)))
            .Concat(Wave6Support.Select(id => (id, wave: 6))).Concat(Wave7.Select(id => (id, wave: 7)))
            .Concat(Wave7Support.Select(id => (id, wave: 7))).Concat(Wave8.Select(id => (id, wave: 8)))
            .Concat(Wave8Support.Select(id => (id, wave: 8))).Concat(Wave9.Select(id => (id, wave: 9)))
            .Concat(Wave9Support.Select(id => (id, wave: 9))).Concat(Wave10.Select(id => (id, wave: 10)))
            .Concat(Wave10Support.Select(id => (id, wave: 10)))
            .Concat(Wave11Duels.Select(id => (id, wave: 11))).Concat(Wave11Support.Select(id => (id, wave: 11))).GroupBy(p => p.id, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Count() == 1 ? g.Single().wave : 0, StringComparer.Ordinal);

        /// <summary>True for a card some wave added, of any wave (a support row is not a card of the wave).</summary>
        public static bool Contains(string id) => id != null && CardIds.Contains(id);

        /// <summary>The wave that added a card or support row, or 0 for a row from before every wave.</summary>
        public static int WaveOf(string id) => id != null && Waves.TryGetValue(id, out int wave) ? wave : 0;

        /// <summary>
        /// Rows the card file had before a wave that the wave makes playable as a reprint. Their rows stay byte for byte as they were,
        /// so they carry no originalId: the original is here.
        /// </summary>
        internal static readonly IReadOnlyDictionary<string, string> PriorRowReprints = new ReadOnlyDictionary<string, string>(
            new Dictionary<string, string>(StringComparer.Ordinal) { ["CORE_CS2_231"] = "CS2_231" });

        /// <summary>
        /// Wave-3 prior rows that play as the current Core card of their name (the same text), through its behaviour
        /// (Reprints.ApplyAdded) but with no reprint link: the prior row has the older dbf, and a link to the Core card would make
        /// the Core card the root of both and move its identity key (CardIdentity joins the two by name as before).
        /// </summary>
        internal static readonly IReadOnlyDictionary<string, string> PriorRowCopies = new ReadOnlyDictionary<string, string>(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["DRG_024"] = "CORE_DRG_024", ["DRG_107"] = "CORE_DRG_107", ["DRG_256"] = "CORE_DRG_256", ["LOE_023"] = "CORE_WON_096",
                ["TRL_345"] = "CORE_TRL_345", ["ULD_133"] = "CORE_ULD_133", ["ULD_165"] = "CORE_ULD_165", ["ULD_178"] = "CORE_ULD_178",
                ["ULD_191"] = "CORE_ULD_191", ["ULD_271"] = "CORE_ULD_271", ["ULD_280"] = "CORE_ULD_280",
                ["DRG_403"] = "CORE_DRG_403", ["EX1_154"] = "CORE_EX1_154", ["EX1_160"] = "CORE_EX1_160",
            });

        /// <summary>
        /// Every row the card file had before a wave that the wave makes playable, ordinal: the prior-row reprints, in wave 2
        /// VAN_EX1_572 (a loaded overlay row with no definition until its batch gave it one) and in wave 3 its
        /// <see cref="Wave3PriorRows"/>. Their rows, identity keys and (having had no definition) continuation keys stay what they were.
        /// </summary>
        public static IReadOnlyList<string> PriorRows { get; } = Array.AsReadOnly(new[] { "CORE_CS2_231", "VAN_EX1_572" }
            .Concat(Wave3PriorRows).Concat(Wave4PriorRows).Concat(Wave5PriorRows).Concat(Wave6PriorRows).Concat(Wave7PriorRows).Concat(Wave8PriorRows).Concat(Wave9PriorRows).Concat(Wave10PriorRows).OrderBy(id => id, StringComparer.Ordinal).ToArray());

        private static readonly HashSet<string> PriorRowIds = new HashSet<string>(PriorRows, StringComparer.Ordinal);

        /// <summary>
        /// True for a card or support row whose row a wave added (not a row that was already loaded, unplayed): such a row is new to
        /// every table keyed by card, so it never takes a key an earlier card had (CardIdentity, the snapshot continuation keys).
        /// </summary>
        public static bool IsNewRow(string id) => WaveOf(id) != 0 && !PriorRowIds.Contains(id);

        /// <summary>
        /// At card load, after every module: each wave card, of every wave, is a collectible card the engine plays, listed once; each
        /// support row is a card that is not collectible.
        /// </summary>
        internal static void Validate(Dictionary<string, Card> cards)
        {
            if (Waves.ContainsValue(0)) throw new InvalidDataException("Added card listed twice: " + Waves.First(p => p.Value == 0).Key);
            foreach (string id in PriorRows.Concat(PriorRowReprints.Keys))
                if (!CardIds.Contains(id) || !PriorRowIds.Contains(id))
                    throw new InvalidDataException("Prior row that is no wave card, or a prior-row reprint not in PriorRows: " + id);
            foreach (string id in Ids)
                if (!cards.TryGetValue(id, out Card card) || !card.Collectible || !card.Implemented)
                    throw new InvalidDataException("Added card missing, not collectible or not implemented: " + id);
            foreach (string id in Wave11Duels)
                if (!cards.TryGetValue(id, out Card card) || card.Collectible || !card.Implemented)
                    throw new InvalidDataException("Duels card missing, collectible or not implemented: " + id);
            foreach (string id in Wave2Support.Concat(Wave3Support).Concat(Wave4Support).Concat(Wave5Support).Concat(Wave6Support).Concat(Wave7Support).Concat(Wave8Support).Concat(Wave9Support).Concat(Wave10Support).Concat(Wave11Support))
                if (!cards.TryGetValue(id, out Card card) || card.Collectible)
                    throw new InvalidDataException("Added support row missing or collectible: " + id);
            foreach (string id in WaveGate.Ids)
                if (!PriorRowIds.Contains(id))
                    throw new InvalidDataException("A frozen list holds a wave card whose row the wave added: " + id);
        }
    }

    /// <summary>
    /// The wave gate (wave 3 on). The frozen legacy lists (LegacyGenerationV1) hold some cards as unscripted stubs, and random
    /// generation and the Dungeon Run filter what they read from those lists (and from the whole card list) by Implemented, so a
    /// wave that scripts such a card would change what they draw. Those filters ask <see cref="Implemented"/> instead: a card
    /// a wave added that a frozen list holds reads as the stub it was (not implemented), every other card as its own
    /// Implemented. The card itself plays its script wherever it is played; it is only never drawn where it was not before.
    /// Deck and play rules (Cards.IsFormatLegal, the wave lists' own checks) keep reading Card.Implemented.
    /// </summary>
    public static class WaveGate
    {
        private static readonly Lazy<HashSet<string>> Gated = new Lazy<HashSet<string>>(() =>
        {
            var frozen = new HashSet<string>(LegacyGenerationV1.Names.SelectMany(LegacyGenerationV1.Ids), StringComparer.Ordinal);
            return new HashSet<string>(AddedCards.Ids.Where(frozen.Contains), StringComparer.Ordinal);
        });

        /// <summary>The wave cards the frozen legacy lists hold, ordinal.</summary>
        public static IReadOnlyList<string> Ids => Gated.Value.OrderBy(id => id, StringComparer.Ordinal).ToArray();

        /// <summary>True for a wave card that a frozen legacy list holds.</summary>
        public static bool Holds(string id) => id != null && Gated.Value.Contains(id);

        /// <summary>Card.Implemented as the frozen lists and the run's generation read it: false for a card the gate holds.</summary>
        public static bool Implemented(Card card) => card != null && card.Implemented && !Holds(card.Id);
    }
}
