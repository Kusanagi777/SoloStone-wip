using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>A Whizbang deck recipe: the class, the recipe's name and its cards (a card listed once per copy).</summary>
    internal sealed class WhizbangRecipe
    {
        internal readonly CardClass Class; internal readonly string Name; internal readonly string[] Ids;
        internal WhizbangRecipe(CardClass cls, string name, string[] ids) { Class = cls; Name = name; Ids = ids; }
    }

    /// <summary>
    /// Cards wave 9: BOT_914 Whizbang the Wonderful (the owner's rules and recipes, 2026-12-02): a player whose starting deck holds him
    /// starts with a random recipe of the deck's class instead (he is not in it), with the class's standard hero; a golden Whizbang makes
    /// the hero and the deck golden. Not in a Solo Adventure (Dungeon Run). Card versions: a Core recipe uses the Core rows; the others the
    /// card's original row. A recipe's Zilliax Deluxe 3000 gets two random different Modules (the owner's ruling; art TOY_330).
    /// </summary>
    public static class Wave9Whizbang
    {
        internal const string WhizbangId = "BOT_914";

        internal static readonly WhizbangRecipe[] Wonderful =
        {
            // Death Knight: Core Death Knight (30 cards)
            new WhizbangRecipe(CardClass.DEATHKNIGHT, "Core Death Knight", new[]
            {
                "RLK_503", "RLK_503", "CORE_ULD_723", "CORE_ULD_723", "RLK_958", "RLK_958", "RLK_061", "RLK_061", "CORE_RLK_116", "CORE_RLK_116",
                "CORE_RLK_121", "CORE_RLK_121", "RLK_048", "RLK_048", "RLK_708", "RLK_708", "CORE_EDR_003", "RLK_707", "RLK_707", "CORE_RLK_745",
                "CORE_RLK_745", "CORE_RLK_118", "CORE_RLK_118", "RLK_060", "RLK_060", "CS3_024", "RLK_720", "RLK_720", "RLK_744", "RLK_744",
            }),
            // Death Knight: Leech and Breach (30 cards)
            new WhizbangRecipe(CardClass.DEATHKNIGHT, "Leech and Breach", new[]
            {
                "EDR_813", "EDR_813", "EDR_811", "EDR_811", "EDR_812", "EDR_812", "EDR_814", "EDR_814", "RLK_087", "RLK_087",
                "RLK_708", "RLK_708", "RLK_024", "RLK_024", "EDR_856", "EDR_979", "EDR_979", "RLK_035", "RLK_035", "EDR_817",
                "EDR_817", "GDB_113", "GDB_113", "EDR_810", "EDR_810", "TOY_829", "GDB_145", "GDB_477", "EDR_819", "GDB_142",
            }),
            // Death Knight: Exterminate and Reanimate (30 cards)
            new WhizbangRecipe(CardClass.DEATHKNIGHT, "Exterminate and Reanimate", new[]
            {
                "GDB_475", "GDB_475", "TLC_433", "TLC_245", "TLC_245", "VAC_436", "VAC_436", "GDB_106", "GDB_106", "TLC_987",
                "TLC_987", "RLK_708", "GDB_112", "GDB_112", "GDB_100", "GDB_100", "TLC_468", "TLC_468", "RLK_035", "RLK_035",
                "MIS_101", "TLC_436", "EDR_817", "EDR_817", "GDB_113", "GDB_113", "TOY_829", "TLC_106", "GDB_120", "TLC_810",
            }),
            // Demon Hunter: Core Demon Hunter (30 cards)
            new WhizbangRecipe(CardClass.DEMONHUNTER, "Core Demon Hunter", new[]
            {
                "CORE_BT_351", "CORE_BT_351", "CORE_BT_480", "CORE_BT_480", "CORE_YOP_001", "CORE_YOP_001", "CORE_BT_035", "CORE_BT_035", "CORE_BT_514", "CORE_BT_491",
                "CORE_BT_491", "CORE_TSC_217", "CORE_TSC_217", "CORE_BT_921", "CORE_BT_921", "CORE_BT_801", "CORE_BT_801", "CORE_WC_701", "CS3_017", "CS3_017",
                "CORE_GIL_534", "CORE_GIL_534", "CORE_BT_187", "CORE_BT_416", "CORE_BT_416", "CORE_DMF_231", "CORE_BT_493", "CORE_BT_493", "CS3_020", "CS3_020",
            }),
            // Demon Hunter: Bad Omen (30 cards)
            new WhizbangRecipe(CardClass.DEMONHUNTER, "Bad Omen", new[]
            {
                "YOP_001", "YOP_001", "EDR_840", "EDR_840", "BT_514", "BT_514", "EDR_882", "EDR_882", "BT_491", "BT_491",
                "GDB_902", "GDB_902", "MIS_102", "MIS_102", "EDR_820", "EDR_820", "TOY_641", "TOY_641", "TOY_640", "EX1_110",
                "VAC_926", "VAC_926", "WORK_015", "WORK_015", "EDR_892", "EDR_892", "CS3_020", "CS3_020", "TOY_647", "EDR_421",
            }),
            // Demon Hunter: Here's the Stinger (30 cards)
            new WhizbangRecipe(CardClass.DEMONHUNTER, "Here's the Stinger", new[]
            {
                "YOP_001", "YOP_001", "VAC_404", "VAC_404", "TLC_631", "BT_035", "BT_035", "EDR_840", "EDR_840", "TLC_902",
                "TLC_902", "GDB_435", "GDB_435", "TLC_840", "TLC_840", "VAC_414", "VAC_414", "TLC_833", "TLC_833", "MIS_102",
                "MIS_102", "EDR_820", "EDR_820", "TOY_642", "TOY_642", "VAC_501", "TLC_630", "TLC_630", "EDR_891", "EDR_891",
            }),
            // Druid: Core Druid (30 cards)
            new WhizbangRecipe(CardClass.DRUID, "Core Druid", new[]
            {
                "CORE_EX1_169", "CORE_EX1_169", "CORE_AT_037", "CORE_AT_037", "Core_LOE_115", "Core_LOE_115", "CORE_GIL_663", "CORE_GIL_663", "CORE_CS2_009", "CORE_CS2_009",
                "CORE_EX1_160", "CORE_EX1_160", "CORE_EX1_154", "CORE_EX1_154", "CORE_OG_047", "CORE_OG_047", "CORE_CS2_012", "CORE_CS2_012", "CORE_OG_044", "CORE_LOOT_309",
                "CORE_LOOT_309", "CORE_SW_431", "CORE_SW_431", "CORE_BAR_535", "CORE_BAR_535", "CORE_TSC_650", "CORE_TSC_650", "CORE_DMF_734", "CORE_SW_429", "CORE_SW_429",
            }),
            // Druid: Imbu-id (30 cards)
            new WhizbangRecipe(CardClass.DRUID, "Imbu-id", new[]
            {
                "EX1_169", "EX1_169", "AT_037", "AT_037", "EDR_273", "EDR_273", "EDR_270", "EDR_270", "CS2_009", "CS2_009",
                "EDR_843", "EDR_843", "VAC_508", "VAC_508", "EX1_154", "EX1_154", "EDR_847", "EDR_847", "EDR_848", "EDR_848",
                "EDR_860", "EDR_860", "EDR_271", "EDR_271", "EDR_845", "EDR_060", "EDR_060", "EDR_888", "EDR_846", "EDR_209",
            }),
            // Druid: Bloom and Doom (30 cards)
            new WhizbangRecipe(CardClass.DRUID, "Bloom and Doom", new[]
            {
                "EX1_169", "EX1_169", "TLC_235", "TLC_235", "AT_037", "AT_037", "TLC_239", "SW_439", "SW_439", "TLC_245",
                "TLC_245", "GVG_085", "GVG_085", "TLC_232", "TLC_232", "TLC_233", "TLC_233", "TLC_237", "TLC_237", "WORK_050",
                "WORK_050", "FIR_907", "TLC_468", "TLC_468", "TSC_650", "TSC_650", "TLC_236", "TLC_236", "TLC_230", "TLC_230",
            }),
            // Hunter: Core Hunter (30 cards)
            new WhizbangRecipe(CardClass.HUNTER, "Core Hunter", new[]
            {
                "CORE_DS1_185", "CORE_DS1_185", "CORE_UNG_912", "CORE_UNG_912", "CORE_DS1_184", "CORE_DS1_184", "CORE_BAR_801", "CORE_BAR_801", "CORE_EX1_162", "CORE_EX1_162",
                "CORE_EX1_610", "CORE_EX1_611", "CORE_AV_226", "CORE_LOOT_413", "CORE_LOOT_413", "CORE_BRM_013", "CORE_BRM_013", "CORE_GIL_577", "CORE_NEW1_031", "CORE_NEW1_031",
                "CORE_AT_062", "CORE_EX1_617", "CORE_EX1_617", "CORE_EX1_014", "CORE_TRL_339", "CORE_TRL_339", "CORE_GIL_622", "CORE_GIL_622", "CORE_AV_337", "CORE_ULD_177",
            }),
            // Hunter: Solid Goldrinn (30 cards)
            new WhizbangRecipe(CardClass.HUNTER, "Solid Goldrinn", new[]
            {
                "TOY_006", "TOY_006", "BAR_801", "BAR_801", "EDR_852", "EDR_852", "EDR_226", "EDR_226", "VAC_409", "VAC_409",
                "EDR_416", "EDR_416", "EDR_262", "EDR_262", "EDR_800", "EDR_800", "EDR_263", "EDR_263", "EDR_481", "EDR_481",
                "EDR_860", "EDR_860", "EDR_227", "EDR_227", "EDR_014", "EDR_014", "VAC_415", "EDR_888", "EDR_480", "TOY_357",
            }),
            // Hunter: Delicious Dinos (30 cards)
            new WhizbangRecipe(CardClass.HUNTER, "Delicious Dinos", new[]
            {
                "VAC_412", "UNG_912", "UNG_912", "TLC_824", "TLC_824", "TLC_603", "TLC_603", "TLC_830", "TLC_245", "TLC_823",
                "TLC_823", "GDB_844", "GDB_844", "TOY_350", "TOY_350", "TLC_826", "TLC_827", "TLC_827", "TOY_355", "TLC_836",
                "CORE_EDR_004", "CORE_EDR_004", "TLC_825", "TLC_825", "TLC_828", "TLC_828", "TLC_366", "TLC_366", "TLC_829", "FIR_953",
            }),
            // Mage: Core Mage (30 cards)
            new WhizbangRecipe(CardClass.MAGE, "Core Mage", new[]
            {
                "CORE_LOOT_231", "CORE_LOOT_231", "CORE_UNG_018", "CORE_UNG_018", "CORE_DRG_107", "CORE_DRG_107", "CORE_EX1_012", "CORE_CS2_024", "CORE_CS2_024", "CORE_CS2_142",
                "CORE_CS2_142", "CORE_UNG_941", "CORE_UNG_941", "CORE_CS2_023", "CORE_CS2_023", "CORE_EDR_001", "CORE_EDR_001", "CORE_EX1_287", "CORE_LOOT_101", "CORE_EX1_289",
                "CORE_BAR_812", "CORE_CS2_029", "CORE_CS2_029", "CORE_CS2_028", "CORE_CS2_028", "CORE_EX1_559", "CORE_KAR_076", "CORE_KAR_076", "CORE_CS2_032", "CORE_DAL_609",
            }),
            // Mage: Make a Wisp! (30 cards)
            new WhizbangRecipe(CardClass.MAGE, "Make a Wisp!", new[]
            {
                "VAC_520", "VAC_520", "EDR_469", "EDR_469", "EDR_852", "EDR_852", "EDR_804", "EDR_804", "EDR_871", "EDR_871",
                "EDR_874", "EDR_874", "EDR_517", "VAC_953", "VAC_953", "EDR_941", "EDR_941", "EDR_800", "EDR_800", "EDR_940",
                "EDR_940", "EDR_860", "EDR_860", "TOY_375", "TOY_375", "EDR_519", "EDR_519", "TOY_373", "EDR_430", "EDR_888",
            }),
            // Mage: Discover Artifacts (30 cards)
            new WhizbangRecipe(CardClass.MAGE, "Discover Artifacts", new[]
            {
                "TOY_330", "TLC_461", "TLC_461", "EDR_872", "EDR_872", "TLC_460", "EDR_105", "EDR_105", "TOY_037", "TOY_037",
                "UNG_941", "UNG_941", "TLC_987", "TLC_987", "TLC_364", "TLC_462", "TLC_462", "TLC_365", "TLC_365", "VAC_522",
                "VAC_522", "TOY_376", "TOY_376", "VAC_959", "TOY_375", "TOY_373", "DAL_609", "VAC_509", "VAC_509", "TOY_378",
            }),
            // Paladin: Core Paladin (30 cards)
            new WhizbangRecipe(CardClass.PALADIN, "Core Paladin", new[]
            {
                "CORE_ICC_038", "CORE_ICC_038", "CORE_EX1_362", "CORE_EX1_362", "CORE_EX1_619", "CORE_EX1_619", "CORE_TRL_307", "CORE_BT_292", "CORE_BT_292", "CORE_LOOT_413",
                "CORE_LOOT_413", "CORE_DMF_067", "CORE_DMF_067", "CORE_DMF_194", "CORE_DMF_194", "CORE_DRG_229", "CORE_DRG_229", "CORE_CS2_093", "CORE_CS2_093", "CORE_CS2_094",
                "CORE_GVG_061", "CORE_GVG_061", "CORE_KAR_077", "CORE_KAR_077", "TTN_908", "TTN_908", "CORE_CFM_344", "CORE_KAR_061", "CORE_RLK_919", "CORE_EX1_383",
            }),
            // Paladin: Emerald Portal Party (30 cards)
            new WhizbangRecipe(CardClass.PALADIN, "Emerald Portal Party", new[]
            {
                "EDR_251", "EDR_251", "EDR_264", "EDR_264", "EDR_470", "EDR_470", "EDR_852", "EDR_852", "EX1_619", "EX1_619",
                "EDR_252", "DMF_194", "DMF_194", "CS2_093", "CS2_093", "EDR_451", "EDR_451", "EDR_256", "EDR_256", "EDR_800",
                "EDR_800", "EDR_860", "EDR_860", "EDR_253", "EDR_253", "RLK_919", "EDR_255", "EDR_255", "EDR_888", "EDR_259",
            }),
            // Paladin: 'Loc N Load (30 cards)
            new WhizbangRecipe(CardClass.PALADIN, "'Loc N Load", new[]
            {
                "TLC_426", "EDR_999", "EDR_999", "ULD_723", "ULD_723", "TLC_442", "TLC_442", "VAC_461", "VAC_461", "BT_292",
                "BT_292", "EX1_506", "TLC_427", "TLC_427", "TLC_438", "TLC_438", "TLC_428", "TLC_428", "EX1_507", "EX1_507",
                "TOY_517", "TOY_517", "BT_018", "BT_018", "TLC_429", "TLC_429", "CFM_344", "TLC_240", "TLC_240", "SC_013",
            }),
            // Priest: Core Priest (30 cards)
            new WhizbangRecipe(CardClass.PRIEST, "Core Priest", new[]
            {
                "CORE_ULD_191", "CORE_ULD_191", "CORE_CS1_130", "CORE_CS1_130", "CORE_CS2_004", "CORE_CS2_004", "CORE_EX1_193", "CORE_EX1_193", "CORE_WON_065", "CORE_WON_065",
                "CORE_EX1_059", "CORE_ULD_271", "CORE_ULD_271", "CORE_ICC_210", "CORE_ICC_210", "CS3_028", "CS3_028", "CORE_CS1_112", "CORE_CS1_112", "CORE_DAL_729",
                "CORE_EX1_197", "CORE_SW_442", "CORE_AV_328", "CORE_AV_328", "CORE_GVG_008", "CORE_BAR_310", "CORE_BAR_310", "CORE_EX1_198", "CORE_ICC_214", "CORE_ICC_214",
            }),
            // Priest: To The Moon (30 cards)
            new WhizbangRecipe(CardClass.PRIEST, "To The Moon", new[]
            {
                "CS2_004", "CS2_004", "EDR_852", "EDR_852", "EDR_449", "EDR_449", "CS3_028", "CS3_028", "EDR_463", "EDR_463",
                "EDR_970", "EDR_970", "EDR_472", "EDR_472", "EDR_460", "EDR_460", "EDR_800", "EDR_800", "EDR_856", "EDR_860",
                "EDR_461", "EDR_461", "AV_328", "AV_328", "GVG_008", "EDR_476", "EDR_476", "TOY_879", "EDR_464", "EDR_888",
            }),
            // Priest: Equilibrium of the Sol (30 cards)
            new WhizbangRecipe(CardClass.PRIEST, "Equilibrium of the Sol", new[]
            {
                "TLC_820", "TLC_820", "CS1_130", "VAC_404", "VAC_404", "CS2_004", "CS2_004", "TLC_817", "VAC_461", "VAC_461",
                "GDB_439", "GDB_439", "WORK_017", "WORK_017", "CS3_028", "CS3_028", "TLC_888", "GDB_442", "TLC_814", "TLC_814",
                "TLC_816", "TLC_815", "TLC_815", "AV_328", "AV_328", "TLC_819", "TLC_819", "GVG_008", "TLC_818", "EDR_846",
            }),
            // Rogue: Core Rogue (30 cards)
            new WhizbangRecipe(CardClass.ROGUE, "Core Rogue", new[]
            {
                "CORE_CS2_072", "CORE_CS2_072", "CORE_EX1_145", "CORE_EX1_145", "CORE_EX1_144", "CORE_EX1_144", "CORE_CS2_074", "CORE_CS2_074", "CORE_KAR_069", "CORE_KAR_069",
                "CORE_EX1_012", "CORE_EX1_131", "CORE_EX1_131", "CORE_EX1_124", "CORE_EX1_124", "CORE_EX1_129", "CORE_EX1_129", "CORE_DMF_511", "CORE_DMF_511", "CORE_OG_330",
                "CORE_OG_330", "CORE_GIL_534", "CORE_GIL_534", "CORE_CFM_781", "CORE_EX1_134", "CORE_EX1_134", "CORE_CS2_076", "CORE_DAL_416", "CORE_DAL_416", "CORE_GIL_598",
            }),
            // Rogue: Tricks with Treats (30 cards)
            new WhizbangRecipe(CardClass.ROGUE, "Tricks with Treats", new[]
            {
                "EX1_145", "EX1_145", "EX1_144", "EX1_144", "EDR_522", "EDR_522", "EDR_528", "EDR_528", "VAC_335", "VAC_335",
                "VAC_460", "VAC_460", "TOY_514", "TOY_514", "VAC_332", "VAC_332", "CFM_781", "EDR_521", "EDR_521", "VAC_333",
                "VAC_333", "MIS_903", "MIS_903", "EDR_524", "EDR_524", "VAC_464", "GIL_598", "VAC_700", "VAC_700", "EDR_527",
            }),
            // Rogue: Tortollan Power (30 cards)
            new WhizbangRecipe(CardClass.ROGUE, "Tortollan Power", new[]
            {
                "EX1_145", "EX1_145", "EX1_144", "EX1_144", "TLC_517", "TLC_517", "TLC_513", "TLC_514", "TLC_514", "TLC_515",
                "TLC_515", "TLC_518", "TLC_518", "GDB_435", "GDB_435", "TOY_516", "TOY_516", "VAC_334", "WORK_006", "WORK_006",
                "MIS_903", "MIS_903", "EDR_260", "EDR_260", "TOY_521", "TOY_521", "TLC_520", "TLC_520", "VAC_321", "VAC_702",
            }),
            // Shaman: Core Shaman (30 cards)
            new WhizbangRecipe(CardClass.SHAMAN, "Core Shaman", new[]
            {
                "CORE_GIL_836", "CORE_GIL_836", "CORE_UNG_809", "CORE_UNG_809", "CORE_UNG_205", "CORE_UNG_205", "CORE_EX1_238", "CORE_EX1_238", "CORE_BOT_451", "CORE_BOT_451",
                "CORE_WC_042", "CORE_WC_042", "CORE_EX1_565", "CORE_EX1_565", "CORE_BOT_533", "CORE_BOT_533", "CORE_EX1_248", "CORE_EX1_246", "CORE_EX1_259", "CORE_UNG_928",
                "CORE_UNG_928", "CORE_UNG_084", "CORE_UNG_084", "CORE_EX1_250", "CORE_EX1_250", "CORE_CS2_042", "CORE_CS2_042", "CORE_ULD_178", "CORE_NEW1_010", "CORE_EX1_298",
            }),
            // Shaman: Merithra's Army (30 cards)
            new WhizbangRecipe(CardClass.SHAMAN, "Merithra's Army", new[]
            {
                "MIS_307", "MIS_307", "EDR_529", "EDR_529", "EDR_231", "EDR_231", "EDR_852", "EDR_852", "EDR_234", "EDR_234",
                "VAC_323", "VAC_323", "EDR_780", "EDR_780", "TOY_507", "TOY_507", "VAC_955", "EDR_518", "EDR_518", "EDR_800",
                "EDR_800", "EDR_860", "EDR_860", "EDR_477", "EDR_477", "EDR_238", "TOY_501", "GDB_320", "GDB_320", "EDR_888",
            }),
            // Shaman: Spirit of Cooperation (30 cards)
            new WhizbangRecipe(CardClass.SHAMAN, "Spirit of Cooperation", new[]
            {
                "TOY_330", "TLC_464", "TLC_464", "MIS_307", "MIS_307", "ULD_723", "ULD_723", "TLC_229", "GVG_085", "GVG_085",
                "TLC_225", "TLC_225", "WORK_011", "WORK_011", "BOT_533", "BOT_533", "TLC_888", "TLC_888", "VAC_955", "TOY_520",
                "TOY_520", "TLC_223", "TLC_223", "EDR_856", "TLC_102", "TLC_482", "TLC_482", "TOY_501", "TLC_221", "TLC_221",
            }),
            // Warlock: Core Warlock (30 cards)
            new WhizbangRecipe(CardClass.WARLOCK, "Core Warlock", new[]
            {
                "CORE_SCH_158", "CORE_SCH_158", "CORE_EX1_319", "CORE_EX1_319", "CORE_EX1_302", "CORE_EX1_302", "CORE_BOT_222", "CORE_BOT_222", "CORE_EX1_012", "CORE_WON_096",
                "CORE_WON_096", "CORE_ICC_055", "CORE_ICC_055", "CORE_LOOT_013", "CORE_LOOT_013", "CORE_CS2_062", "CORE_CS2_062", "CORE_SW_085", "CORE_SW_085", "CORE_SW_088",
                "CORE_SW_088", "CORE_EX1_309", "CORE_EX1_309", "CORE_ICC_075", "CORE_ICC_075", "CORE_EX1_310", "CORE_EX1_310", "CORE_BT_304", "CORE_BT_304", "CORE_EX1_323",
            }),
            // Warlock: Wretched Gifts (30 cards)
            new WhizbangRecipe(CardClass.WARLOCK, "Wretched Gifts", new[]
            {
                "TOY_330", "EDR_971", "EDR_971", "EDR_488", "EDR_488", "EDR_105", "EDR_105", "ICC_055", "ICC_055", "VAC_951",
                "VAC_951", "MIS_027", "MIS_027", "EDR_001", "EDR_001", "SW_085", "SW_085", "EDR_856", "EDR_654", "EDR_654",
                "EDR_102", "EDR_102", "EDR_490", "EDR_490", "EDR_487", "GDB_126", "EDR_489", "TOY_883", "TOY_883", "GDB_142",
            }),
            // Warrior: Core Warrior (30 cards)
            new WhizbangRecipe(CardClass.WARRIOR, "Core Warrior", new[]
            {
                "CORE_CS2_108", "CORE_CS2_108", "CORE_REV_990", "CORE_REV_990", "CORE_EX1_410", "CORE_EX1_410", "CORE_EX1_391", "CORE_EX1_391", "CORE_AT_064", "CORE_AT_064",
                "CORE_CS2_106", "CORE_CS2_106", "CORE_EX1_606", "CORE_EX1_606", "CORE_EX1_007", "CORE_EX1_007", "CORE_EX1_604", "CORE_EX1_604", "CORE_OG_149", "CORE_OG_149",
                "CORE_OG_218", "CORE_OG_218", "CORE_EX1_407", "CORE_EX1_407", "CS3_024", "CORE_EX1_110", "CORE_TOY_100", "CORE_ULD_178", "CORE_EX1_414", "CORE_EX1_298",
            }),
            // Warrior: Ysondre's Clutch (30 cards)
            new WhizbangRecipe(CardClass.WARRIOR, "Ysondre's Clutch", new[]
            {
                "TOY_330", "EDR_456", "EDR_456", "EDR_531", "EDR_531", "EDR_457", "EDR_457", "EDR_454", "EDR_454", "VAC_461",
                "VAC_461", "VAC_528", "VAC_528", "EX1_014", "EDR_455", "EDR_455", "EDR_459", "EDR_459", "EDR_468", "EDR_468",
                "EDR_856", "KAR_061", "EDR_572", "EDR_572", "TOY_602", "TOY_602", "EDR_465", "VAC_527", "VAC_527", "EDR_471",
            }),
            // Warrior: Quest City (30 cards)
            new WhizbangRecipe(CardClass.WARRIOR, "Quest City", new[]
            {
                "TOY_330", "TLC_602", "TOY_605", "EX1_606", "EX1_606", "VAC_508", "TLC_478", "TLC_478", "TLC_620", "TLC_620",
                "VAC_949", "VAC_949", "TLC_622", "TLC_622", "EDR_856", "TLC_601", "TLC_601", "EX1_407", "EX1_407", "TOY_602",
                "TOY_602", "VAC_340", "TLC_624", "TOY_606", "VAC_948", "VAC_948", "EDR_846", "VAC_907", "VAC_907", "EDR_471",
            }),
        };

        /// <summary>A Zilliax Deluxe 3000 of two random different Modules (the collectible art).</summary>
        private static Card RandomZilliax(Game game)
        {
            var modules = GeneratedDefinitionRules.ZilliaxModules.ToList();
            var first = Wave4M4CardsGen.PickOne(game, modules);
            modules.Remove(first);
            var second = Wave4M4CardsGen.PickOne(game, modules);
            return GeneratedDefinitionRules.Zilliax(Cards.FromId("TOY_330"), Cards.FromId(first), Cards.FromId(second));
        }

        /// <summary>Runs with Zayle's deck replacement, before the starting decks are recorded and before anything is dealt.</summary>
        internal static void PrepareStartingDecks(Game game)
        {
            if (game.SoloAdventure) return;
            foreach (var owner in new[] { game.Player1, game.Player2 })
            {
                var source = owner.DeckZone.FirstOrDefault(e => e.Card.Id == WhizbangId);
                if (source == null) continue;
                var recipes = Wonderful.Where(r => r.Class == owner.HeroClass).ToArray();
                if (recipes.Length == 0) continue;
                var recipe = Wave4M4CardsGen.PickOne(game, recipes);
                bool golden = source[GameTag.PREMIUM] == 1;
                var old = owner.DeckZone.ToArray();
                foreach (string id in recipe.Ids)
                {
                    var card = id == DeckbuildingRules.Zilliax ? RandomZilliax(game) : Cards.FromId(id);
                    var data = new EntityData { [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id };
                    if (golden) data[GameTag.PREMIUM] = 1;
                    Entity.FromCard(owner, card, data, owner.DeckZone);
                }
                foreach (var entity in old)
                {
                    owner.DeckZone.Remove(entity);
                    owner.SetasideZone.Add(entity);
                }
                var hero = Cards.HeroCard(recipe.Class);
                if (owner.Hero.Card.Id != hero.Id) owner.AddHeroAndPower(hero);
                owner.BaseClass = owner.HeroClass;
                if (golden) owner.Hero[GameTag.PREMIUM] = 1;
            }
        }
    }
}
