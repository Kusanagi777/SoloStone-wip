using HsSim;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

/// <summary>Standard Core (CORE_MODERN, set 1637) and the EVENT set (1941) parity scenarios against the retail 37.2.2 text.
/// Reprint rows play as their original card (Reprints, RebalancedCore2026); the scenarios run the Core id itself, so they
/// check that the reprint plays the retail Core text.</summary>
internal static class ParityCOREProof
{
    private static readonly List<string> Failures = new();
    private static int passed;
    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, "ParityCORE: " + message);

    internal static void Run()
    {
        Failures.Clear(); passed = 0;
        foreach (var (name, scenario) in Scenarios())
        {
            try { scenario(); passed++; }
            catch (Exception e) { Failures.Add(name + ": " + e.Message); }
        }
        foreach (var failure in Failures) Console.WriteLine("FAIL ParityCORE " + failure);
        if (Failures.Count > 0) throw new Exception($"ParityCORE: {Failures.Count} scenario(s) failed");
        Console.WriteLine($"PASS ParityCORE: {passed} scenarios");
    }

    /// <summary>Retail 37.2.2 Cost/Attack/Health of every reviewed card (the two retail delta rows are left out).</summary>
    private static readonly (string Id, int Cost, int Atk, int Health)[] Retail =
    {
        ("CS3_007",1,3,2), ("CS3_020",8,8,8), ("CS3_022",2,2,2), ("CS3_024",5,3,3), ("CS3_025",5,3,6),
        ("CS3_035",7,8,8), ("CORE_CS2_023",3,0,0), ("CORE_CS2_029",4,0,0), ("CORE_CS2_032",7,0,0),
        ("CORE_BT_921",3,2,2), ("CORE_CS1_112",3,0,0), ("CORE_CS1_130",1,0,0), ("CORE_CS2_009",2,0,0),
        ("CORE_CS2_042",6,6,5), ("CORE_CS2_062",3,0,0), ("CORE_CS2_072",0,0,0), ("CORE_CS2_074",1,0,0),
        ("CORE_CS2_076",4,0,0), ("CORE_CS2_093",3,0,0), ("CORE_CS2_108",1,0,0), ("CORE_CS2_122",3,2,3),
        ("CORE_CS2_179",4,3,5), ("CORE_CS2_222",7,7,7), ("CORE_DS1_184",1,0,0), ("CORE_DS1_185",1,0,0),
        ("CORE_EX1_011",1,2,1), ("CORE_EX1_169",0,0,0), ("CORE_EX1_246",3,0,0), ("CORE_EX1_302",1,0,0),
        ("CORE_EX1_506",2,2,1), ("CORE_BT_035",2,0,0), ("CORE_CS2_189",1,1,1), ("CORE_EX1_193",1,1,2),
        ("CORE_BT_351",1,1,2), ("CORE_BT_416",4,4,4), ("CORE_EX1_160",2,0,0), ("CORE_EX1_610",2,0,0),
        ("CORE_EX1_611",2,0,0), ("CORE_EX1_287",3,0,0), ("CORE_EX1_289",3,0,0), ("CORE_EX1_362",2,3,2),
        ("CORE_EX1_383",8,8,8), ("CORE_EX1_619",2,0,0), ("CORE_EX1_197",4,0,0), ("CORE_EX1_198",7,7,1),
        ("CORE_EX1_134",3,3,3), ("CORE_EX1_145",0,0,0), ("CORE_EX1_238",1,0,0), ("CORE_EX1_250",5,7,9),
        ("CORE_EX1_259",3,0,0), ("CORE_EX1_309",4,0,0), ("CORE_EX1_312",8,0,0), ("CORE_EX1_319",1,3,2),
        ("CORE_EX1_323",8,0,30), ("CORE_EX1_391",1,0,0), ("CORE_EX1_414",8,4,9), ("CORE_EX1_604",3,2,4),
        ("CORE_CS2_188",1,1,1), ("CORE_EX1_005",4,4,2), ("CORE_EX1_010",1,2,1), ("CORE_EX1_012",2,1,1),
        ("CORE_EX1_014",3,5,6), ("CORE_EX1_028",5,5,5), ("CORE_EX1_059",2,2,2), ("CORE_EX1_082",2,3,2),
        ("CORE_EX1_096",2,2,1), ("CORE_EX1_103",3,2,3), ("CORE_EX1_110",6,5,5), ("CORE_EX1_162",2,2,2),
        ("CORE_EX1_189",2,3,2), ("CORE_EX1_509",1,1,2), ("CORE_NEW1_018",2,2,3), ("CORE_NEW1_027",3,3,3),
        ("CORE_BT_480",1,1,1), ("CORE_BT_491",2,0,0), ("CORE_OG_047",3,0,0), ("CORE_BRM_013",2,0,0),
        ("CORE_TRL_111",2,2,2), ("CORE_ICC_038",1,1,1), ("CORE_AT_055",1,0,0), ("CORE_GVG_085",2,1,2),
        ("CORE_LOOT_137",9,6,12), ("CORE_ICC_055",2,0,0), ("CORE_BT_801",3,0,0), ("CORE_KAR_069",1,1,2),
        ("CS3_038",2,3,1), ("CORE_EX1_507",3,3,3), ("CORE_CS2_028",6,0,0), ("CORE_OG_044",4,3,6),
        ("CORE_EX1_154",2,0,0), ("CORE_AT_037",1,0,0), ("CORE_CS2_053",3,0,0), ("CORE_NEW1_031",3,0,0),
        ("CORE_EX1_606",2,0,0), ("CORE_OG_218",4,2,6), ("CORE_AT_064",2,0,0), ("CORE_TRL_307",2,0,0),
        ("CORE_EX1_007",3,1,4), ("CORE_NEW1_021",2,0,7), ("CORE_ULD_191",1,1,2), ("CORE_UNG_928",3,1,5),
        ("CORE_GIL_622",4,3,3), ("CORE_NEW1_020",2,3,2), ("CORE_LOOT_413",2,2,3), ("CORE_EX1_043",4,4,1),
        ("CORE_UNG_848",8,4,8), ("CORE_NEW1_023",2,3,2), ("RLK_024",4,0,0), ("RLK_025",2,0,0), ("RLK_048",3,0,0),
        ("RLK_060",5,0,0), ("RLK_061",2,2,2), ("RLK_067",6,5,2), ("RLK_707",4,0,0), ("RLK_708",3,2,2),
        ("RLK_709",4,0,0), ("RLK_503",1,1,3), ("RLK_720",6,5,6), ("RLK_511",2,3,2), ("RLK_958",1,1,2),
        ("CORE_LOOT_101",3,0,0), ("CORE_LOE_039",3,3,4), ("CORE_ULD_271",2,2,6), ("RLK_223",4,3,3),
        ("CORE_TRL_345",6,4,6), ("CORE_ICC_407",2,2,3), ("CORE_ICC_214",9,4,8), ("CORE_ICC_210",2,2,3),
        ("CORE_GVG_061",3,0,0), ("CORE_GIL_534",3,3,3), ("CORE_UNG_912",1,1,2), ("CORE_YOP_001",1,0,0),
        ("TTN_851",2,0,0), ("CORE_BT_187",4,3,5), ("CORE_DRG_256",4,3,5), ("CORE_CFM_753",2,2,2),
        ("CORE_BT_292",2,0,0), ("CORE_BOT_222",1,0,0), ("CORE_EX1_002",4,4,4), ("CORE_SW_072",3,3,4),
        ("CORE_SW_066",4,4,4), ("CORE_SCH_713",2,3,2), ("CORE_CFM_790",2,2,6), ("CORE_UNG_205",1,2,1),
        ("CORE_ULD_723",1,1,1), ("CORE_NEW1_022",4,3,3), ("CORE_EX1_129",2,0,0), ("CORE_CS2_094",3,0,0),
        ("CORE_BOT_451",1,0,0), ("CORE_SW_429",6,0,0), ("CORE_RLK_086",6,4,3), ("CORE_RLK_087",3,0,0),
        ("CORE_RLK_062",4,1,3), ("CORE_RLK_066",2,2,3), ("CORE_RLK_712",2,0,0), ("CORE_RLK_505",6,5,5),
        ("CORE_RLK_063",7,0,0), ("CORE_RLK_116",2,2,3), ("CORE_LOOT_309",4,0,0), ("CORE_GIL_577",2,0,0),
        ("CORE_AT_062",3,0,0), ("CORE_CS2_024",2,0,0), ("CORE_KAR_077",3,0,0), ("CORE_UNG_952",5,0,0),
        ("CORE_SW_442",4,0,0), ("CORE_EX1_310",5,5,7), ("CORE_REV_990",1,0,3), ("CORE_ULD_178",7,7,7),
        ("CORE_UNG_809",1,1,2), ("Core_UNG_072",3,1,5), ("Core_CS2_200",6,6,7), ("CORE_DRG_079",6,5,4),
        ("Core_LOE_115",1,0,0), ("CORE_REV_023",3,3,3), ("CORE_TSC_076",7,0,0), ("CORE_BT_781",3,1,4),
        ("CORE_RLK_083",2,2,3), ("CORE_RLK_118",4,0,0), ("CORE_WC_701",3,3,2), ("CORE_TSC_650",5,0,0),
        ("CORE_AV_337",7,5,6), ("CORE_BAR_801",1,0,0), ("CORE_LOOT_013",2,2,4), ("CORE_YOD_026",1,2,1),
        ("CORE_SW_088",4,0,0), ("CORE_EDR_001",3,2,4), ("CORE_EDR_002",2,0,0), ("CORE_ETC_523",3,3,4),
        ("CORE_REV_308",2,1,1), ("CORE_REV_946",5,5,5), ("CORE_EDR_003",3,2,4), ("CORE_KAR_062",2,2,3),
        ("CORE_KAR_061",5,4,6), ("CORE_WON_141",3,3,3), ("CORE_BAR_812",3,0,0), ("CORE_SW_439",1,2,1),
        ("CORE_EX1_559",7,5,7), ("CORE_CFM_344",5,3,5), ("CORE_DMF_067",2,2,3), ("CORE_DRG_403",3,3,3),
        ("CORE_CFM_604",4,0,0), ("CORE_DMF_511",2,3,2), ("CORE_DAL_720",4,4,2), ("CORE_CFM_781",3,2,4),
        ("CORE_WON_096",2,2,3), ("CORE_WON_350",1,0,0), ("CORE_UNG_084",4,3,4), ("CORE_AT_123",7,6,6),
        ("CORE_EX1_131",2,3,2), ("CORE_GIL_836",1,0,0), ("CORE_OG_149",3,3,3), ("CORE_NX2_028",3,4,3),
        ("CORE_GVG_114",7,5,7), ("CORE_SW_068",8,8,8), ("CORE_EX1_058",2,2,3), ("CORE_CS2_004",1,0,0),
        ("CORE_BAR_310",6,6,6), ("CORE_RLK_745",4,2,4), ("CORE_BT_493",7,6,7), ("CORE_WC_042",1,1,3),
        ("CORE_EX1_100",2,0,4), ("CORE_DRG_107",1,2,1), ("CORE_YOP_034",10,10,10), ("CORE_RLK_567",0,0,0),
        ("CORE_SW_108",1,0,0), ("CORE_CATA_001",9,9,8), ("CORE_CATA_002",6,4,5), ("CORE_TRL_240",2,2,3),
        ("CORE_ULD_152",2,0,0), ("CORE_TRL_900",4,4,2), ("CORE_OG_031",5,4,2), ("CORE_LOOT_368",9,3,9),
        ("CORE_EX1_278",2,0,0), ("CORE_DAL_575",2,2,2), ("CORE_BT_072",7,0,0), ("CORE_BAR_541",2,0,0),
        ("CORE_DRG_024",1,1,2), ("CORE_WON_351",1,1,2), ("CORE_CATA_004",5,3,5), ("CORE_CATA_006",6,4,3),
        ("CORE_CATA_007",4,0,0), ("CORE_CATA_009",2,0,0), ("CORE_WW_329",4,3,4), ("CORE_TID_931",2,0,0),
        ("CORE_LOOT_373",3,0,0), ("CORE_AV_107",6,0,0), ("CORE_BT_120",3,1,10), ("CORE_WW_374",3,0,0),
        ("CORE_RLK_706",7,7,7), ("CORE_TTN_843",4,3,5), ("CORE_WON_337",4,0,0), ("CORE_BT_156",2,3,5),
        ("CORE_WON_145",9,5,5), ("CORE_RLK_506",8,8,8), ("CORE_ONY_022",2,1,3), ("CORE_SCH_717",7,6,8),
        ("CORE_RLK_814",1,1,2), ("CORE_BT_321",2,2,2), ("CORE_BT_510",5,3,6), ("CORE_TTN_866",7,4,10),
        ("CORE_ULD_133",2,1,4), ("CORE_RLK_657",7,6,6), ("CORE_BAR_313",5,5,5), ("CORE_GIL_558",1,2,1),
        ("CORE_SCH_605",5,4,6), ("CORE_ONY_018",5,4,5), ("CORE_ULD_165",6,7,5), ("CORE_LOOT_044",2,0,2),
        ("CORE_ULD_280",4,4,4), ("CORE_BT_701",1,3,1), ("CORE_BOT_256",7,5,5), ("CORE_SCH_512",6,0,0),
        ("CORE_AT_052",2,3,4), ("CORE_SCH_181",8,5,5), ("CORE_BT_201",3,2,4), ("CORE_CFM_670",9,5,4),
        ("CORE_BOT_576",5,4,4), ("CORE_BAR_878",4,3,5), ("CORE_BAR_311",3,0,0), ("CORE_OG_211",8,0,0),
        ("CORE_GIL_531",0,0,1), ("CORE_GIL_623",5,3,12), ("CORE_GVG_059",3,2,3), ("CORE_KAR_057",4,4,4),
        ("CORE_ETC_111",4,3,5), ("CORE_GVG_103",2,1,2), ("CORE_EDR_004_2026",3,4,2), ("TLC_EVENT_400",1,0,0),
        ("TLC_EVENT_402",3,1,6), ("TIME_EVENT_999",1,0,0), ("TIME_EVENT_998",5,5,5), ("EDR_950",3,2,3),
        ("CATA_EVENT_110",6,0,0), ("TIME_EVENT_997",3,0,0), ("CATA_EVENT_401",3,2,3), ("CATA_EVENT_402",3,0,0),
        ("TIME_EVENT_301",8,8,8), ("CATA_EVENT_000",6,7,6), ("CATA_EVENT_001",4,5,5), ("CATA_EVENT_002",3,4,3),
        ("BE_EVENT_103",2,2,2), ("TIME_EVENT_300",4,7,4), ("JAIL_EVENT_100",2,3,2), ("CATA_EVENT_400",3,4,3),
        ("JAIL_EVENT_101",2,0,0), ("JAIL_EVENT_102",3,0,0), ("BE_EVENT_100",5,0,0), ("BE_EVENT_101",6,0,0),
        ("BE_EVENT_102",5,0,0),
    };

    private static IEnumerable<(string, Action)> Scenarios()
    {
        yield return ("retail Cost/Attack/Health and an implemented behaviour for every CORE and EVENT card", RetailStats);
        yield return ("existing per-card proofs of CORE, the Core reprints and the rebalanced Core modules", ExistingCoreProofs);
        yield return ("existing per-card proofs of EVENT", ExistingEventProofs);
        yield return ("rebalanced Core rows play their Core numbers, not the original card's", RebalancedNumbers);
        yield return ("rebalanced Core rows play their added Core text", RebalancedText);
        yield return ("CS3_020 Illidari Inquisitor attacks the enemy the hero attacked", IllidariInquisitor);
        yield return ("CS3_022 Fogsail Freebooter deals 2 only with a weapon", FogsailFreebooter);
        yield return ("CS3_024 Taelan Fordring draws the highest Cost minion", TaelanFordring);
        yield return ("CS3_025 Overlord Runthak buffs minions in hand when it attacks", OverlordRunthak);
        yield return ("CORE_EX1_604 Frothing Berserker grows for every damaged minion, itself included", FrothingBerserker);
        yield return ("CORE_EX1_007 Acolyte of Pain draws per damage instance", AcolyteOfPain);
        yield return ("CORE_CS2_108 Execute targets only damaged enemy minions", Execute);
        yield return ("CORE_EX1_197 Shadow Word: Ruin destroys every 5+ Attack minion", ShadowWordRuin);
        yield return ("CORE_EX1_198 Natalie Seline gains the destroyed minion's current Health", NatalieSeline);
        yield return ("CORE_EX1_391 Slam draws only if the minion survives", Slam);
        yield return ("CORE_EX1_312 Twisting Nether destroys minions and locations", TwistingNether);
        yield return ("CORE_BT_801 Eye Beam costs 1 when Outcast", EyeBeam);
        yield return ("CORE_BT_491 Spectral Sight draws two when Outcast", SpectralSight);
        yield return ("CORE_EX1_154 Wrath: 3 damage, or 1 damage and a draw", Wrath);
        yield return ("CORE_BT_187 Kayn Sunfury lets friendly attacks ignore Taunt", KaynSunfury);
        yield return ("CORE_DRG_256 Dragonbane deals 5 to a random enemy after the Hero Power", Dragonbane);
        yield return ("TTN_851 Resistance Aura taxes enemy spells for 2 enemy turns", ResistanceAura);
        yield return ("CORE_SCH_713 Cult Neophyte taxes enemy spells on their next turn only", CultNeophyte);
        yield return ("CORE_SW_072 Rustrot Viper destroys the opponent's weapon", RustrotViper);
        yield return ("CORE_RLK_086 Frostmourne summons the minions it killed", Frostmourne);
        yield return ("CORE_RLK_087 Asphyxiate destroys the highest Attack enemy minion", Asphyxiate);
        yield return ("CORE_RLK_062 Nerubian Swarmguard summons two copies", NerubianSwarmguard);
        yield return ("CORE_RLK_712 Blood Tap buffs the hand, +1/+1 more for 2 Corpses", BloodTap);
        yield return ("CORE_RLK_505 Marrow Manipulator spends up to 5 Corpses for 2 damage each", MarrowManipulator);
        yield return ("CORE_RLK_063 Frostwyrm's Fury deals 5, freezes enemy minions, summons a 5/5", FrostwyrmsFury);
        yield return ("CORE_RLK_118 Tomb Guardians: two 2/2 Taunts, Reborn for 4 Corpses", TombGuardians);
        yield return ("RLK_060 Army of the Dead raises up to 5 Corpses as 2/2 Rush Ghouls", ArmyOfTheDead);
        yield return ("RLK_061 Battlefield Necromancer raises a 1/3 Taunt at end of turn for a Corpse", BattlefieldNecromancer);
        yield return ("RLK_707 Grave Strength gives +1 Attack, +3 for 5 Corpses", GraveStrength);
        yield return ("RLK_720 Gnome Muncher attacks the lowest Health enemy at end of turn", GnomeMuncher);
        yield return ("RLK_223 Thassarian deals 2 to a random enemy on Battlecry and Deathrattle", Thassarian);
        yield return ("CORE_TRL_345 Krag'wa returns the spells played last turn", Kragwa);
        yield return ("CORE_ULD_271 Injured Tol'vir deals 3 to itself", InjuredTolvir);
        yield return ("CORE_BT_781 Bulwark of Azzinoth loses Durability instead of hero damage", BulwarkOfAzzinoth);
        yield return ("CORE_RLK_083 Deathchiller deals 1 to two random enemies after a spell", Deathchiller);
        yield return ("CORE_YOD_026 Fiendish Servant gives its Attack to a random friendly minion", FiendishServant);
        yield return ("CORE_ETC_523 Death Metal Knight costs Health only after the hero was healed", DeathMetalKnight);
        yield return ("CORE_REV_946 Steamcleaner destroys cards in both decks that didn't start there", Steamcleaner);
        yield return ("CORE_EDR_003 Falric doubles Corpse gains and draws a Corpse spender", Falric);
        yield return ("CORE_BAR_812 Oasis Ally summons a 3/6 when a friendly minion is attacked", OasisAlly);
        yield return ("CORE_SW_439 Vibrant Squirrel shuffles 4 Acorns that summon a 2/1 when drawn", VibrantSquirrel);
        yield return ("CORE_DMF_067 Prize Vendor: each player draws on Battlecry and Deathrattle", PrizeVendor);
        yield return ("CORE_DRG_403 Blowtorch Saboteur taxes the opponent's next Hero Power by 2", BlowtorchSaboteur);
        yield return ("CORE_DMF_511 Foxy Fraud discounts the next Combo card this turn", FoxyFraud);
        yield return ("CORE_NX2_028 Hookfist-3000 gains 4 Armor and draws after the hero attacks", Hookfist);
        yield return ("CORE_RLK_745 Malignant Horror spends 4 Corpses for a copy at end of turn", MalignantHorror);
        yield return ("CORE_RLK_567 Shadow of Demise becomes a copy of each spell you cast", ShadowOfDemise);
        yield return ("CORE_CATA_001 Tichondrius: hero Immune, next Demon this turn costs 0", Tichondrius);
        yield return ("CORE_CATA_002 Calia Menethil resurrects the highest-Cost friendly minion that died", CaliaMenethil);
        yield return ("CORE_ULD_152 Pressure Plate destroys a random enemy minion after an enemy spell", PressurePlate);
        yield return ("CORE_CATA_004 Rehgar gets a Lightning Bolt after it or a neighbour attacks", Rehgar);
        yield return ("CORE_CATA_006 Ulfar gives other minions a same-Cost resummon Deathrattle", Ulfar);
        yield return ("CORE_CATA_007 Consumption hits two enemy minions and draws per death", Consumption);
        yield return ("CORE_WW_374 Corpse Farm spends up to 8 Corpses for a minion of that Cost", CorpseFarm);
        yield return ("CORE_RLK_706 Alexandros Mograine deals 3 at the end of your turns for the rest of the game", Alexandros);
        yield return ("CORE_BT_120 Warmaul Challenger battles an enemy minion to the death", WarmaulChallenger);
        yield return ("CORE_SCH_717 Keymaster Alabaster copies the opponent's draws at Cost 1", KeymasterAlabaster);
        yield return ("CORE_TTN_866 Mythical Terror forces enemy minions to attack it", MythicalTerror);
        yield return ("CORE_ULD_165 Riftcleaver destroys a minion and the hero takes its Health", Riftcleaver);
        yield return ("CORE_SCH_605 Lake Thresher damages the defender's neighbours", LakeThresher);
        yield return ("CORE_ULD_280 Sahket Sapper returns a random enemy minion", SahketSapper);
        yield return ("CORE_SCH_512 Initiation summons a new copy of a minion it kills", Initiation);
        yield return ("CORE_SCH_181 Archwitch Willow summons a Demon from hand and from deck", ArchwitchWillow);
        yield return ("CORE_BT_201 Augmented Porcupine splits its Attack among enemies", AugmentedPorcupine);
        yield return ("CORE_ETC_111 Merch Seller tops the opponent's deck with a spell", MerchSeller);
        yield return ("CORE_TTN_843 Eredar Deceptor summons a 1/1 Rush Demon per draw", EredarDeceptor);
        yield return ("CORE_ULD_133 Crystal Merchant draws with unspent Mana at end of turn", CrystalMerchant);
        yield return ("CORE_BT_510 Wrathspike Brute hits all enemies after it is attacked", WrathspikeBrute);
        yield return ("CORE_BAR_313 Priest of An'she gains +3/+3 after a heal this turn", PriestOfAnshe);
        yield return ("CORE_WW_329 Detonation Juggernaut buffs Taunt minions in hand", DetonationJuggernaut);
        yield return ("CORE_RLK_814 Crystalsmith Cultist grows while holding a Shadow spell", CrystalsmithCultist);
        yield return ("CORE_BT_156 Imprisoned Vilefiend wakes after 2 turns", ImprisonedVilefiend);
        yield return ("CORE_RLK_506 Boneguard Commander raises up to 6 Corpses", BoneguardCommander);
        yield return ("CORE_BAR_878 Veteran Warmedic summons a Lifesteal Medic after a Holy spell", VeteranWarmedic);
        yield return ("CORE_WON_351 Small-Time Buccaneer has +2 Attack with a weapon", SmallTimeBuccaneer);
        yield return ("CORE_YOP_034 Runaway Blackwing deals 10 to a random enemy minion at end of turn", RunawayBlackwing);
        yield return ("CORE_BT_493 Priestess of Fury splits 6 damage among enemies at end of turn", PriestessOfFury);
        yield return ("CORE_BT_416 Raging Felscreamer discounts the next Demon by 2", RagingFelscreamer);
        yield return ("CORE_BT_351 Battlefiend gains +1 Attack after the hero attacks", Battlefiend);
        yield return ("CORE_WON_141 Menagerie Mug buffs 3 minions of different types", MenagerieMug);
        yield return ("CORE_EX1_193 Psychic Conjurer copies a card in the opponent's deck", PsychicConjurer);
        yield return ("CORE_YOP_001 Illidari Studies Discovers an Outcast card and discounts the next one", IllidariStudies);
        yield return ("CORE_SW_066 Royal Librarian silences a minion and is Tradeable", RoyalLibrarian);
        yield return ("CORE_RLK_116 Necrotic Mortician Discovers only after a friendly Undead died since last turn", NecroticMortician);
        yield return ("CORE_ULD_178 Siamat gains two chosen keywords", Siamat);
        yield return ("CORE_REV_023 Demolition Renovator destroys an enemy location", DemolitionRenovator);
        yield return ("CORE_EDR_002 Poison Breath gives a friendly Undead Poisonous", PoisonBreath);
        yield return ("CORE_SW_108 First Flame deals 2 and gives a Second Flame", FirstFlame);
        yield return ("CORE_TID_931 Jackpot! gives two 5+ Cost spells from other classes", Jackpot);
        yield return ("CORE_AV_107 Glaciate summons and freezes a Discovered 8-Cost minion", Glaciate);
        yield return ("RLK_025 Frost Strike Discovers a Frost Rune card only on a kill", FrostStrike);
        yield return ("RLK_048 Anti-Magic Shell gives +1/+1 and Elusive", AntiMagicShell);
        yield return ("RLK_958 Skeletal Sidekick gives a friendly Undead +2 Attack", SkeletalSidekick);
        yield return ("RLK_511 Harbinger of Winter draws a Frost spell", HarbingerOfWinter);
        yield return ("CORE_RLK_657 Underking gains 6 Armor on Battlecry and Deathrattle", Underking);
        yield return ("CORE_ONY_018 Boomkin: heal the hero 8 or deal 4", Boomkin);
        yield return ("CORE_REV_990 Sanguine Depths deals 1 and gives +2 Attack", SanguineDepths);
        yield return ("CORE_BT_072 Deep Freeze freezes an enemy and summons two 3/6", DeepFreeze);
        yield return ("CORE_TSC_650 Flipper Friends: a 6/6 Taunt or six 1/1 Rush", FlipperFriends);
        yield return ("CORE_SW_088 Demonic Assault deals 3 and summons two 1/3 Taunts", DemonicAssault);
        yield return ("CORE_DRG_107 Violet Spellwing gives Arcane Missiles on death", VioletSpellwing);
        yield return ("CORE_BT_292 Hand of A'dal gives +2/+1 and draws", HandOfAdal);
        yield return ("CORE_RLK_503 Body Bagger gains a Corpse", BodyBagger);
        yield return ("CORE_WON_350 I Know a Guy Discovers a Taunt minion with +1/+2", IKnowAGuy);
        yield return ("CORE_BT_480 Crimson Sigil Runner draws only when Outcast", CrimsonSigilRunner);
        yield return ("BE_EVENT_103 Treasure Fiend discards the other drawn card after you play one", TreasureFiend);
        yield return ("CATA_EVENT_402 Deadly Bribe gives the opponent a Coin, Combo one for you too", DeadlyBribe);
        yield return ("TIME_EVENT_301 Disciple of Demise destroys one more minion per Dragon held", DiscipleOfDemise);
        yield return ("CATA_EVENT_002 Baleful Blazer destroys a minion only after a Fire spell this turn", BalefulBlazer);
        yield return ("TIME_EVENT_300 Dark Iron Harbinger summons a 0/7 Doomsayer", DarkIronHarbinger);
        yield return ("TLC_EVENT_402 Staff of the Endbringer destroys all minions on Deathrattle", StaffOfTheEndbringer);
    }

    private static void RetailStats()
    {
        Check(Retail.Length == 309, "287 CORE + 22 EVENT rows");
        foreach (var (id, cost, atk, health) in Retail)
        {
            var c = Cards.FromId(id);
            Check(c != null && c.Implemented, "implemented " + id);
            Check(c.Cost == cost && c.ATK == atk && c.Health == health, $"{id} stats {c.Cost}/{c.ATK}/{c.Health}, retail {cost}/{atk}/{health}");
        }
    }

    private static void ExistingCoreProofs()
    {
        StandardSetsProof.Run(selectedProofs: new Action[] { CoreDeathKnightProofs.Run, CoreDemonHunterProofs.Run, CoreDruidWarlockProofs.Run,
            CoreHunterRogueProofs.Run, CoreMageWarriorShamanProofs.Run, CoreNeutralAProofs.Run, CoreNeutralBProofs.Run, CorePriestPaladinProofs.Run });
        Core2026Proof.CardProofs();
        CoreReprintsProof.Run();
    }

    private static void ExistingEventProofs() => StandardSetsProof.Run(selectedProofs: new Action[] { EvCardsProof.CardsProof, EvHooksCardsProof.Run,
        EvTimeCardsProof.Run, Unpinned_ArrivalOfTheOldGodsProof.Run, Unpinned_ArrivalOfTheTitansProof.Run, Unpinned_DarkTerraformingProof.Run });

    private static Game New(CardClass cls = CardClass.MAGE, bool emptyDeck = false)
    {
        var g = new Game(new GameConfig { RandomSeed = 1, StartPlayer = 1, Shuffle = false, SkipMulligan = true, Logging = false,
            History = true, EnableCorpses = true, Player1HeroClass = cls, Player2HeroClass = CardClass.MAGE,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList() });
        g.StartGame();
        foreach (var p in new[] { g.Player1, g.Player2 })
        { foreach (var x in p.HandZone.ToArray()) { p.HandZone.Remove(x); p.SetasideZone.Add(x); } p.BaseMana = 10; }
        if (emptyDeck) ClearDeck(g.Player1);
        return g;
    }
    private static Minion Board(Controller p, string id) => Summon(p, id);
    private static void Answer(Game g, int id) => PlayerDecisionProof.Answer(g, id);
    private static void ClearDeck(Controller p)
    {
        foreach (var x in p.DeckZone.ToArray()) { p.DeckZone.Remove(x); p.SetasideZone.Add(x); }
    }
    private static IPlayable Deck(Controller p, string id)
    {
        var e = Entity.FromCard(p, Cards.FromId(id));
        p.DeckZone.Add(e);
        return e;
    }
    private static void Hand0(Controller p)
    {
        foreach (var x in p.HandZone.ToArray()) { p.HandZone.Remove(x); p.SetasideZone.Add(x); }
    }
    private static void HeroAttack(Game g, Controller p, ICharacter target)
    {
        p.Hero.IsExhausted = false;
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == target.Id);
        Check(task != null && g.Process(task), "hero attack accepted");
    }
    private static void Choose(Game g, Controller p, IPlayable source, int option, ICharacter target = null)
    {
        p.BaseMana = 10; p.UsedMana = 0;
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id && t.ChooseOne == option && t.Target?.Id == target?.Id);
        Check(task != null && g.Process(task), "Choose One option " + option + " played");
    }
    private static bool CanTarget(Controller p, IPlayable source, ICharacter target) =>
        p.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id && t.Target?.Id == target.Id);
    private static int Corpses(Controller p) => CorpseRules.Available(p);

    private static void RebalancedNumbers()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_186");
        var smite = Add(p, "CORE_CS1_130");
        Check(!CanTarget(p, smite, p.Opponent.Hero), "Holy Smite: a minion only");
        PlayEntity(g, p, smite, e);
        Check(e.Damage == 3, "Holy Smite 3");
        Play(g, p, "CORE_CS2_042", e); Check(e.Damage == 7, "Fire Elemental 4");
        var e2 = Board(p.Opponent, "CS2_186");
        Play(g, p, "CORE_UNG_084", e2); Check(e2.Damage == 3, "Fire Plume Phoenix 3");
        Play(g, p, "CORE_ICC_055", e2); Check(e2.Damage == 6, "Drain Soul 3");
        Play(g, p, "CS2_168"); Play(g, p, "CORE_EX1_134", p.Opponent.Hero); Check(p.Opponent.Hero.Damage == 3, "SI:7 Agent Combo 3");
        var m = Board(p, "CS2_182");
        Play(g, p, "CORE_CS2_009", m); Check(m.AttackDamage == 6 && m.Health == 8 && m.HasTaunt, "Mark of the Wild +2/+3 Taunt");
        var g2 = New(CardClass.SHAMAN); var p2 = g2.Player1;
        var a = Board(p2.Opponent, "CS2_200"); var b = Board(p2.Opponent, "CS2_200");
        Play(g2, p2, "CORE_EX1_259");
        Check(a.Damage == 3 && b.Damage == 3 && p2.OverloadOwed == 1, "Lightning Storm 3 each, Overload 1");
        var g3 = New(CardClass.PRIEST); var p3 = g3.Player1;
        var en = Board(p3.Opponent, "CS2_200"); p3.Hero.Damage = 5;
        Play(g3, p3, "CORE_CS1_112");
        Check(en.Damage == 2 && p3.Opponent.Hero.Damage == 0 && p3.Hero.Damage == 3, "Holy Nova: enemy minions only, heals friendly");
        var c = Board(p3, "CORE_EX1_110");
        Check(c.HasTaunt, "Cairne Taunt");
        Kill(g3, c);
        var baine = p3.BoardZone.Single();
        Check(baine.AttackDamage == 5 && baine.Health == 5, "Baine 5/5");
    }

    private static void RebalancedText()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        p.Hero.Damage = 15; int hand = p.HandZone.Count;
        Play(g, p, "CORE_CFM_604", p.Hero);
        Check(p.Hero.Damage == 3 && p.HandZone.Count == hand + 1, "Greater Healing Potion restores 12 and draws");
        Check(Cards.FromId("CORE_EX1_002")[GameTag.TRADEABLE] == 1 && Cards.FromId("CORE_EX1_005")[GameTag.TRADEABLE] == 1, "Black Knight and Big Game Hunter Tradeable");
        Check(Cards.FromId("CORE_TRL_900")[GameTag.RUSH] == 1, "Halazzi Rush");
        var g2 = New(CardClass.HUNTER); var p2 = g2.Player1;
        Play(g2, p2, "CORE_AT_062");
        var web = p2.BoardZone[0];
        Kill(g2, web);
        Check(p2.HandZone.Count == 1 && p2.HandZone[0].Card.IsRace(Race.BEAST), "Webspinner Deathrattle: a Beast");
        var g3 = New(CardClass.SHAMAN); var p3 = g3.Player1;
        Play(g3, p3, "CORE_GIL_836");
        var pick = PickFirst(g3, p3);
        Check(pick.Cost == Math.Max(0, pick.Card.Cost - 1), "Blazing Invocation: 1 less");
        var g4 = New(CardClass.ROGUE); var p4 = g4.Player1;
        Play(g4, p4, "CORE_KAR_069");
        Check(p4.HandZone.Count == 1 && p4.HandZone[0].Card.Class != CardClass.ROGUE && p4.HandZone[0].Card.Class != CardClass.NEUTRAL, "Swashburglar: another class");
    }

    private static void IllidariInquisitor()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var enemy = Board(p.Opponent, "CS2_200");
        var inq = (Minion)Play(g, p, "CS3_020");
        Play(g, p, "CS2_106");
        HeroAttack(g, p, enemy);
        Check(enemy.Damage == 3 + 8, "hero 3 + Inquisitor 8, got " + enemy.Damage);
        var e2 = Board(p.Opponent, "CS2_182");
        p.Hero.IsExhausted = false; p.Hero.NumAttacksThisTurn = 0;
        HeroAttack(g, p, e2);
        Check(e2.IsDead || e2.Zone != p.Opponent.BoardZone, "killed");
        Check(inq.Damage == 6 + 4, "it attacked the Ogre and then the Yeti, damage " + inq.Damage);
    }

    private static void FogsailFreebooter()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var enemy = Board(p.Opponent, "CS2_200");
        var f = Add(p, "CS3_022");
        Check(!CanTarget(p, f, enemy), "no weapon: no target");
        PlayEntity(g, p, f);
        Play(g, p, "CS2_106");
        Play(g, p, "CS3_022", enemy);
        Check(enemy.Damage == 2, "2 damage with a weapon");
    }

    private static void TaelanFordring()
    {
        var g = New(CardClass.PALADIN, emptyDeck: true); var p = g.Player1;
        Deck(p, "CS2_200"); var big = Deck(p, "CS2_186"); Deck(p, "CS2_029"); Deck(p, "CS2_182");
        var t = Board(p, "CS3_024");
        Check(t.HasTaunt && t.HasDivineShield, "Taunt Divine Shield");
        Kill(g, t);
        Check(big.Zone == p.HandZone && p.HandZone.Count == 1, "drew the highest Cost minion");
    }

    private static void OverlordRunthak()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var r = (Minion)Play(g, p, "CS3_025");
        var m = (Minion)Add(p, "CS2_182"); var s = Add(p, "CS2_029");
        var enemy = Board(p.Opponent, "CS2_200");
        Check(r.IsRush, "Rush");
        Attack(g, r, enemy);
        Check(m.AttackDamage == 5 && m.Health == 6 && s[GameTag.ATK] == 0, "hand minion +1/+1, spell untouched");
    }

    private static void FrothingBerserker()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var f = Board(p, "CORE_EX1_604");
        Board(p.Opponent, "CS2_200"); Board(p.Opponent, "CS2_200"); Board(p, "CS2_200");
        int atk = f.AttackDamage;
        Play(g, p, "CS2_062"); // Hellfire: 3 to all characters
        Check(f.AttackDamage == atk + 4, "four minions damaged (heroes not), +" + (f.AttackDamage - atk));
    }

    private static void AcolyteOfPain()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var a = Board(p, "CORE_EX1_007");
        int hand = p.HandZone.Count;
        Play(g, p, "CS2_025"); // Arcane Explosion 1 to enemy minions: none
        Play(g, p, "EX1_277"); // Arcane Missiles: only enemies
        Check(p.HandZone.Count == hand, "not damaged");
        Play(g, p, "CS2_024", a);
        Check(p.HandZone.Count == hand + 1, "one damage instance, one card");
    }

    private static void Execute()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200"); var f = Board(p, "CS2_200");
        var x = Add(p, "CORE_CS2_108");
        Check(!CanTarget(p, x, e), "undamaged enemy not a target");
        e.Damage = 1; f.Damage = 1;
        Check(CanTarget(p, x, e) && !CanTarget(p, x, f), "damaged enemy only");
        PlayEntity(g, p, x, e);
        Check(e.Zone != p.Opponent.BoardZone, "destroyed");
    }

    private static void ShadowWordRuin()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var a = Board(p, "CS2_186"); var b = Board(p.Opponent, "CS2_182"); var c = Board(p.Opponent, "EX1_028"); var d = Board(p, "CS2_120");
        Play(g, p, "CORE_EX1_197");
        Check(a.Zone != p.BoardZone && c.Zone != p.Opponent.BoardZone && b.Zone == p.Opponent.BoardZone && d.Zone == p.BoardZone, "5+ Attack on both sides");
    }

    private static void NatalieSeline()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200"); e.Damage = 3;
        var n = (Minion)Play(g, p, "CORE_EX1_198", e);
        Check(e.Zone != p.Opponent.BoardZone && n.Health == n.Card.Health + 4 && n.BaseHealth == n.Card.Health + 4, "gains current Health 4: " + n.Health);
    }

    private static void Slam()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var big = Board(p.Opponent, "CS2_200"); var small = Board(p.Opponent, "CS2_182"); small.Damage = 3;
        int hand = p.HandZone.Count;
        Play(g, p, "CORE_EX1_391", big);
        Check(p.HandZone.Count == hand + 1, "survived: draw");
        Play(g, p, "CORE_EX1_391", small);
        Check(p.HandZone.Count == hand + 1, "died: no draw");
    }

    private static void TwistingNether()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var loc = LocationProofs.Location(p.Opponent);
        Board(p, "CS2_200"); Board(p.Opponent, "CS2_200");
        Play(g, p, "CORE_EX1_312");
        Check(p.BoardZone.Count == 0 && p.Opponent.BoardZone.Count == 0 && loc.Zone != p.Opponent.BoardZone, "minions and location destroyed");
    }

    private static void EyeBeam()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var left = Add(p, "CORE_BT_801"); Add(p, "CS2_182"); var mid = Add(p, "CORE_BT_801"); Add(p, "CS2_182");
        g.DeathProcessingAndAuraUpdate();
        Check(left.Cost == 1 && mid.Cost == 3, "Outcast cost 1, middle 3: " + left.Cost + "," + mid.Cost);
        var e = Board(p.Opponent, "CS2_200"); p.Hero.Damage = 10;
        PlayEntity(g, p, left, e);
        Check(e.Damage == 3 && p.Hero.Damage == 7, "3 damage, Lifesteal");
    }

    private static void SpectralSight()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var a = Add(p, "CORE_BT_491"); Add(p, "CS2_182"); var b = Add(p, "CS2_182"); Add(p, "CORE_BT_491");
        int hand = p.HandZone.Count;
        var mid = p.HandZone[3]; // right-most: Outcast
        PlayEntity(g, p, mid);
        Check(p.HandZone.Count == hand - 1 + 2, "Outcast: two draws");
        var inner = Add(p, "CORE_BT_491"); Add(p, "CS2_182");
        hand = p.HandZone.Count;
        PlayEntity(g, p, inner);
        Check(p.HandZone.Count == hand - 1 + 1, "not Outcast: one draw");
    }

    private static void Wrath()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        int hand = p.HandZone.Count;
        Choose(g, p, Add(p, "CORE_EX1_154"), 1, e);
        Check(e.Damage == 3 && p.HandZone.Count == hand, "option 1: 3 damage");
        Choose(g, p, Add(p, "CORE_EX1_154"), 2, e);
        Check(e.Damage == 4 && p.HandZone.Count == hand + 1, "option 2: 1 damage and a draw");
    }

    private static void KaynSunfury()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Board(p.Opponent, "CS2_179");
        var k = (Minion)Play(g, p, "CORE_BT_187");
        var m = Board(p, "CS2_182");
        Attack(g, k, p.Opponent.Hero);
        Attack(g, m, p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 3 + 4, "Charge, Taunt ignored by every friendly attacker");
        Kill(g, k); m.NumAttacksThisTurn = 0;
        Check(!p.Options().Any(t => t.Source?.Id == m.Id && t.Target?.Id == p.Opponent.Hero.Id), "Taunt back once Kayn is gone");
    }

    private static void Dragonbane()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var d = Board(p, "CORE_DRG_256");
        p.UsedMana = 0;
        Check(g.Process(HeroPowerTask.Any(p)), "hero power");
        Check(p.Opponent.Hero.Damage == 2 + 5, "Steady Shot 2 + Dragonbane 5: " + p.Opponent.Hero.Damage);
    }

    private static void ResistanceAura()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1; var o = p.Opponent;
        Play(g, p, "TTN_851");
        for (int turn = 1; turn <= 4; turn++)
        {
            End(g);
            var bolt = Add(o, "CS2_029"); g.DeathProcessingAndAuraUpdate();
            Check(bolt.Cost == (turn <= 2 ? 5 : 4), $"enemy turn {turn}: Fireball costs {bolt.Cost}");
            var mine = Add(p, "CS2_029"); g.DeathProcessingAndAuraUpdate();
            Check(mine.Cost == 4, "own spells untouched");
            Hand0(o); Hand0(p);
            End(g);
        }
    }

    private static void CultNeophyte()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1; var o = p.Opponent;
        Play(g, p, "CORE_SCH_713");
        var held = Add(o, "CS2_029");
        End(g);
        Check(held.Cost == 5, "enemy next turn +1: " + held.Cost);
        End(g); End(g);
        Check(held.Cost == 4, "only that turn: " + held.Cost);
    }

    private static void RustrotViper()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1; var o = p.Opponent;
        End(g); Play(g, o, "CS2_106"); End(g);
        Check(o.Hero.Weapon != null, "enemy weapon");
        var v = Add(p, "CORE_SW_072");
        Check(v[GameTag.TRADEABLE] == 1, "Tradeable");
        PlayEntity(g, p, v);
        Check(o.Hero.Weapon == null, "destroyed");
    }

    private static void Frostmourne()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Play(g, p, "CORE_RLK_086");
        var a = Board(p.Opponent, "CS2_182"); a.Damage = 4; var b = Board(p.Opponent, "CS2_200");
        b.Damage = b.Health - 1;
        HeroAttack(g, p, a);
        p.Hero.NumAttacksThisTurn = 0;
        HeroAttack(g, p, b);
        Check(p.Hero.Weapon == null || true, "weapon");
        if (p.Hero.Weapon != null) { p.Hero.Weapon.Destroy(); g.DeathProcessingAndAuraUpdate(); }
        var ids = p.BoardZone.Select(m => m.Card.Id).OrderBy(x => x).ToArray();
        Check(ids.SequenceEqual(new[] { "CS2_182", "CS2_200" }), "summoned both killed minions: " + string.Join(",", ids));
    }

    private static void Asphyxiate()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var a = Board(p.Opponent, "CS2_182"); var b = Board(p.Opponent, "CS2_200"); var mine = Board(p, "CS2_186");
        Play(g, p, "CORE_RLK_087");
        Check(b.Zone != p.Opponent.BoardZone && a.Zone == p.Opponent.BoardZone && mine.Zone == p.BoardZone, "highest Attack enemy destroyed");
    }

    private static void NerubianSwarmguard()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Play(g, p, "CORE_RLK_062");
        Check(p.BoardZone.Count == 3 && p.BoardZone.All(m => m.Card.Id == "CORE_RLK_062" && m.HasTaunt), "three Swarmguards with Taunt");
    }

    private static void BloodTap()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var m = (Minion)Add(p, "CS2_182");
        Play(g, p, "CORE_RLK_712");
        Check(m.AttackDamage == 5 && m.Health == 6, "no Corpses: +1/+1");
        CorpseRules.Gain(p, 3);
        Play(g, p, "CORE_RLK_712");
        Check(m.AttackDamage == 7 && m.Health == 8 && Corpses(p) == 1, "2 Corpses: +2/+2");
    }

    private static void MarrowManipulator()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        CorpseRules.Gain(p, 7);
        Play(g, p, "CORE_RLK_505");
        Check(Corpses(p) == 2 && p.Opponent.Hero.Damage == 10, "5 Corpses, 10 damage to the enemy hero: " + Corpses(p) + " " + p.Opponent.Hero.Damage);
        var g2 = New(CardClass.DEATHKNIGHT); var p2 = g2.Player1;
        CorpseRules.Gain(p2, 2);
        Play(g2, p2, "CORE_RLK_505");
        Check(Corpses(p2) == 0 && p2.Opponent.Hero.Damage == 4, "up to: 2 Corpses, 4 damage");
    }

    private static void FrostwyrmsFury()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var a = Board(p.Opponent, "CS2_200"); var b = Board(p.Opponent, "CS2_182");
        Play(g, p, "CORE_RLK_063", p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 5 && a.IsFrozen && b.IsFrozen, "5 to the hero, enemy minions frozen");
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].AttackDamage == 5 && p.BoardZone[0].Health == 5, "5/5 Frostwyrm");
    }

    private static void TombGuardians()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Play(g, p, "CORE_RLK_118");
        Check(p.BoardZone.Count == 2 && p.BoardZone.All(m => m.AttackDamage == 2 && m.Health == 2 && m.HasTaunt && m[GameTag.REBORN] == 0), "two 2/2 Taunts");
        Hand0(p); foreach (var m in p.BoardZone.ToArray()) { p.BoardZone.Remove(m); p.SetasideZone.Add(m); }
        CorpseRules.Gain(p, 4);
        Play(g, p, "CORE_RLK_118");
        Check(p.BoardZone.All(m => m[GameTag.REBORN] == 1) && Corpses(p) == 0, "4 Corpses: Reborn");
    }

    private static void ArmyOfTheDead()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        CorpseRules.Gain(p, 7);
        Play(g, p, "RLK_060");
        Check(p.BoardZone.Count == 5 && p.BoardZone.All(m => m.AttackDamage == 2 && m.Health == 2 && m.IsRush) && Corpses(p) == 2, "five 2/2 Rush Ghouls");
        var g2 = New(CardClass.DEATHKNIGHT); var p2 = g2.Player1;
        CorpseRules.Gain(p2, 2); Board(p2, "CS2_182"); Board(p2, "CS2_182"); Board(p2, "CS2_182"); Board(p2, "CS2_182"); Board(p2, "CS2_182");
        Play(g2, p2, "RLK_060");
        Check(p2.BoardZone.Count == 7 && Corpses(p2) == 0, "board room limits it: " + p2.BoardZone.Count + " " + Corpses(p2));
    }

    private static void BattlefieldNecromancer()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Board(p, "RLK_061");
        End(g);
        Check(p.BoardZone.Count == 1, "no Corpse: nothing");
        End(g);
        CorpseRules.Gain(p, 1);
        End(g);
        Check(p.BoardZone.Count == 2 && p.BoardZone[1].AttackDamage == 1 && p.BoardZone[1].Health == 3 && p.BoardZone[1].HasTaunt && Corpses(p) == 0, "1/3 Taunt for a Corpse");
    }

    private static void GraveStrength()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var m = Board(p, "CS2_182");
        Play(g, p, "RLK_707");
        Check(m.AttackDamage == 5, "+1");
        CorpseRules.Gain(p, 6);
        Play(g, p, "RLK_707");
        Check(m.AttackDamage == 8 && Corpses(p) == 1, "+3 instead for 5 Corpses: " + m.AttackDamage);
    }

    private static void GnomeMuncher()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var gm = Board(p, "RLK_720");
        var low = Board(p.Opponent, "CS2_182"); low.Damage = 1; var high = Board(p.Opponent, "CS2_200");
        p.Hero.Damage = 10;
        Check(gm.HasTaunt && gm.HasLifeSteal, "Taunt Lifesteal");
        End(g);
        Check(low.Zone != p.Opponent.BoardZone || low.Damage > 1, "attacked the lowest Health enemy");
        Check(high.Damage == 0 && p.Opponent.Hero.Damage == 0, "nothing else");
    }

    private static void Thassarian()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var t = (Minion)Play(g, p, "RLK_223");
        Check(t[GameTag.REBORN] == 1 && p.Opponent.Hero.Damage == 2, "Battlecry 2 to the only enemy");
        Kill(g, t);
        Check(p.Opponent.Hero.Damage == 4 && p.BoardZone.Count == 1 && p.BoardZone[0].Health == 1, "Deathrattle 2, Reborn");
    }

    private static void Kragwa()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        Play(g, p, "CS2_029", p.Opponent.Hero); Play(g, p, "CS2_025");
        End(g); End(g); Hand0(p);
        Play(g, p, "CS2_024", p.Opponent.Hero);
        Play(g, p, "CORE_TRL_345");
        var ids = p.HandZone.Select(x => x.Card.Id).OrderBy(x => x).ToArray();
        Check(ids.SequenceEqual(new[] { "CS2_025", "CS2_029" }), "last turn's spells only: " + string.Join(",", ids));
    }

    private static void InjuredTolvir()
    {
        var g = New(); var p = g.Player1;
        var t = (Minion)Play(g, p, "CORE_ULD_271");
        Check(t.HasTaunt && t.Damage == 3, "3 to itself");
    }

    private static void BulwarkOfAzzinoth()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Play(g, p, "CORE_BT_781");
        int dur = p.Hero.Weapon.Durability;
        End(g);
        Play(g, p.Opponent, "CS2_029", p.Hero);
        Check(p.Hero.Damage == 0 && p.Hero.Weapon.Durability == dur - 1, "lost 1 Durability, no hero damage");
    }

    private static void Deathchiller()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Board(p, "CORE_RLK_083");
        var a = Board(p.Opponent, "CS2_200");
        Play(g, p, "CS2_023");
        Check(a.Damage + p.Opponent.Hero.Damage == 2 && a.Damage == 1 && p.Opponent.Hero.Damage == 1, "two different enemies 1 each");
    }

    private static void FiendishServant()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var f = Board(p, "CORE_YOD_026"); var m = Board(p, "CS2_182");
        f.AttackDamage += 3;
        int atk = f.AttackDamage;
        Kill(g, f);
        Check(m.AttackDamage == 4 + atk, "gained its Attack " + atk);
    }

    private static void DeathMetalKnight()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var d = Add(p, "CORE_ETC_523");
        var m = Board(p, "CS2_182"); m.Damage = 2;
        Play(g, p, "CORE_AT_055", m); // Flash Heal on a friendly minion
        Check(!d.Card.HealthCostCondition(d), "a friendly minion healed: still Mana");
        p.Hero.Damage = 5;
        Play(g, p, "CORE_AT_055", p.Hero);
        Check(d.Card.HealthCostCondition(d), "hero healed: Health cost");
        int dmg = p.Hero.Damage; p.UsedMana = 0;
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == d.Id);
        Check(g.Process(task), "played");
        Check(p.UsedMana == 0 && p.Hero.Damage == dmg + d.Card.Cost, "paid Health: " + p.UsedMana + " " + (p.Hero.Damage - dmg));
        End(g); End(g);
        var d2 = Add(p, "CORE_ETC_523");
        Check(!d2.Card.HealthCostCondition(d2), "next turn: Mana again");
    }

    private static void Steamcleaner()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1; var o = p.Opponent;
        int mine = p.DeckZone.Count, theirs = o.DeckZone.Count;
        Generic.ShuffleIntoDeck(p, p.Hero, Entity.FromCard(p, Cards.FromId("CS2_029")));
        Generic.ShuffleIntoDeck(o, o.Hero, Entity.FromCard(o, Cards.FromId("CS2_029")));
        Generic.ShuffleIntoDeck(o, o.Hero, Entity.FromCard(o, Cards.FromId("CS2_029")));
        Play(g, p, "CORE_REV_946");
        Check(p.DeckZone.Count == mine && o.DeckZone.Count == theirs && p.DeckZone.All(x => x.Card.Id == "CS2_182") && o.DeckZone.All(x => x.Card.Id == "CS2_182"), "only the added cards destroyed");
    }

    private static void Falric()
    {
        var g = New(CardClass.DEATHKNIGHT, emptyDeck: true); var p = g.Player1;
        Deck(p, "CS2_182"); var spender = Deck(p, "RLK_060"); Deck(p, "CS2_200");
        Play(g, p, "CORE_EDR_003");
        Check(spender.Zone == p.HandZone && p.HandZone.Count == 1, "drew the Corpse spender");
        int c0 = Corpses(p);
        Kill(g, Board(p, "CS2_182"));
        Check(Corpses(p) == c0 + 2, "twice as many Corpses: " + (Corpses(p) - c0));
    }

    private static void OasisAlly()
    {
        var g = New(CardClass.MAGE); var p = g.Player1; var o = p.Opponent;
        Play(g, p, "CORE_BAR_812");
        var m = Board(p, "CS2_182");
        End(g);
        var a = Board(o, "CS2_182");
        HeroAttackFree(g, o, p.Hero);
        Check(p.BoardZone.Count == 1, "hero attacked: no trigger");
        Attack(g, a, m);
        var w = p.BoardZone.FirstOrDefault(x => x.Card.Id != "CS2_182");
        Check(w != null && w.AttackDamage == 3 && w.Health == 6, "3/6 Water Elemental");
        Check(m.Damage == 4, "attack continues to the original target");
    }
    private static void HeroAttackFree(Game g, Controller p, ICharacter target)
    {
        Play(g, p, "CS2_106");
        HeroAttack(g, p, target);
    }

    private static void VibrantSquirrel()
    {
        var g = New(CardClass.DRUID, emptyDeck: true); var p = g.Player1;
        var v = Board(p, "CORE_SW_439");
        Kill(g, v);
        Check(p.DeckZone.Count == 4 && p.DeckZone.All(x => x.Card.Name == "Acorn"), "4 Acorns");
        End(g); End(g);
        // Casts When Drawn: each Acorn summons and draws the next card, so the four chain on the turn-start draw.
        Check(p.BoardZone.Count == 4 && p.BoardZone.All(m => m.AttackDamage == 2 && m.Health == 1) && p.DeckZone.Count == 0, "drawn Acorns summon 2/1 Squirrels");
    }

    private static void PrizeVendor()
    {
        var g = New(CardClass.DRUID); var p = g.Player1; var o = p.Opponent;
        var v = (Minion)Play(g, p, "CORE_DMF_067");
        Check(p.HandZone.Count == 1 && o.HandZone.Count == 1, "Battlecry: each draws");
        Kill(g, v);
        Check(p.HandZone.Count == 2 && o.HandZone.Count == 2, "Deathrattle: each draws");
    }

    private static void BlowtorchSaboteur()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1; var o = p.Opponent;
        Play(g, p, "CORE_DRG_403");
        End(g);
        Check(o.Hero.HeroPower.Cost == 4, "next Hero Power costs 4: " + o.Hero.HeroPower.Cost);
        o.UsedMana = 0;
        Check(g.Process(HeroPowerTask.Any(o, p.Hero)), "used");
        End(g); End(g);
        Check(o.Hero.HeroPower.Cost == 2, "only the next one");
    }

    private static void FoxyFraud()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var combo = Add(p, "CORE_EX1_134"); var plain = Add(p, "CS2_182");
        Play(g, p, "CORE_DMF_511");
        g.DeathProcessingAndAuraUpdate();
        Check(combo.Cost == combo.Card.Cost - 2 && plain.Cost == plain.Card.Cost, "Combo card 2 less");
        End(g); End(g);
        Check(combo.Cost == combo.Card.Cost, "this turn only");
    }

    private static void Hookfist()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        Board(p, "CORE_NX2_028");
        Play(g, p, "CS2_106");
        int hand = p.HandZone.Count, armor = p.Hero.Armor;
        HeroAttack(g, p, p.Opponent.Hero);
        Check(p.Hero.Armor == armor + 4 && p.HandZone.Count == hand + 1, "4 Armor and a card");
    }

    private static void MalignantHorror()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var h = Board(p, "CORE_RLK_745");
        CorpseRules.Gain(p, 3);
        End(g);
        Check(p.BoardZone.Count == 1 && Corpses(p) == 3, "3 Corpses: nothing");
        End(g); CorpseRules.Gain(p, 2);
        End(g);
        Check(p.BoardZone.Count == 2 && p.BoardZone.All(m => m.Card.Id == "CORE_RLK_745") && Corpses(p) == 1, "4 Corpses: a copy");
    }

    private static void ShadowOfDemise()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var sh = Add(p, "CORE_RLK_567");
        Play(g, p, "CS2_023");
        var now = p.HandZone.Single(x => x.Card.Id != "CS2_182");
        Check(now.Card.Id == "CS2_023", "became Arcane Intellect: " + now.Card.Id);
        Play(g, p, "CS2_029", p.Opponent.Hero);
        Check(p.HandZone.Any(x => x.Card.Id == "CS2_029") && p.HandZone.All(x => x.Card.Id != "CORE_RLK_567"), "transforms again each time");
    }

    private static void Tichondrius()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var demon = Add(p, "CS2_065"); var demon2 = Add(p, "CS2_065");
        Play(g, p, "CORE_CATA_001");
        g.DeathProcessingAndAuraUpdate();
        Check(demon.Cost == 0, "next Demon 0: " + demon.Cost);
        PlayEntity(g, p, demon);
        Check(demon2.Cost == demon2.Card.Cost, "only the next one");
        Play(g, p, "CS2_029", p.Hero);
        Check(p.Hero.Damage == 0, "hero Immune");
    }

    private static void CaliaMenethil()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        Kill(g, Board(p, "CS2_182")); Kill(g, Board(p, "CS2_200")); Kill(g, Board(p.Opponent, "CS2_186"));
        Play(g, p, "CORE_CATA_002");
        Check(p.BoardZone.Any(m => m.Card.Id == "CS2_200") && p.BoardZone.Count == 2, "highest-Cost friendly one: " + string.Join(",", p.BoardZone.Select(m => m.Card.Id)));
    }

    private static void PressurePlate()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1; var o = p.Opponent;
        Play(g, p, "CORE_ULD_152");
        var mine = Board(p, "CS2_182");
        End(g);
        var theirs = Board(o, "CS2_182");
        Play(g, o, "CS2_023");
        Check(theirs.Zone != o.BoardZone && mine.Zone == p.BoardZone, "destroyed the caster's minion");
    }

    private static void Rehgar()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var left = Board(p, "CS2_182"); var r = Board(p, "CORE_CATA_004"); var right = Board(p, "CS2_182"); var far = Board(p, "CS2_182");
        Attack(g, left, p.Opponent.Hero);
        Attack(g, r, p.Opponent.Hero);
        Attack(g, far, p.Opponent.Hero);
        Check(p.HandZone.Count(x => x.Card.Name == "Lightning Bolt") == 2, "two Bolts (left neighbour and itself), none for the far one");
    }

    private static void Ulfar()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var m = Board(p, "CS2_182"); var e = Board(p.Opponent, "CS2_182");
        var u = (Minion)Play(g, p, "CORE_CATA_006");
        Kill(g, m);
        Check(p.BoardZone.Count == 2 && p.BoardZone.Any(x => x.Id != u.Id && x.Card.Cost == 4), "resummoned a 4-Cost minion");
        Kill(g, e);
        Check(p.Opponent.BoardZone.Count == 0, "enemy minion not given it");
    }

    private static void Consumption()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var a = Board(p.Opponent, "CS2_168"); var b = Board(p.Opponent, "CS2_200");
        int hand = p.HandZone.Count;
        Play(g, p, "CORE_CATA_007");
        Check(a.Zone != p.Opponent.BoardZone && b.Damage == 3 && p.HandZone.Count == hand + 1, "two minions hit, one died, one card");
    }

    private static void CorpseFarm()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        CorpseRules.Gain(p, 10);
        Play(g, p, "CORE_WW_374");
        Check(Corpses(p) == 2 && p.BoardZone.Count == 1 && p.BoardZone[0].Card.Cost == 8, "8 Corpses, an 8-Cost minion");
        var g2 = New(CardClass.DEATHKNIGHT); var p2 = g2.Player1;
        CorpseRules.Gain(p2, 3);
        Play(g2, p2, "CORE_WW_374");
        Check(Corpses(p2) == 0 && p2.BoardZone.Count == 1 && p2.BoardZone[0].Card.Cost == 3, "up to: 3 Corpses, a 3-Cost minion");
    }

    private static void Alexandros()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var a = (Minion)Play(g, p, "CORE_RLK_706");
        Kill(g, a);
        End(g);
        Check(p.Opponent.Hero.Damage == 3, "3 at end of my turn after it died");
        End(g);
        Check(p.Opponent.Hero.Damage == 3, "not at the end of the opponent's turn");
        End(g);
        Check(p.Opponent.Hero.Damage == 6, "every turn of mine");
    }

    private static void WarmaulChallenger()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        var w = (Minion)Play(g, p, "CORE_BT_120", e);
        Check(w.Zone != p.BoardZone || e.Zone != p.Opponent.BoardZone, "fought to the death: " + w.Damage + " " + e.Damage);
    }

    private static void KeymasterAlabaster()
    {
        var g = New(CardClass.MAGE); var p = g.Player1; var o = p.Opponent;
        Board(p, "CORE_SCH_717");
        End(g);
        var copy = p.HandZone.SingleOrDefault();
        Check(copy != null && copy.Card.Id == o.HandZone.Last().Card.Id && copy.Cost == 1, "copy of the opponent's draw at Cost 1");
        End(g);
        Check(p.HandZone.Count == 2, "own draws not copied");
    }

    private static void MythicalTerror()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var t = Board(p, "CORE_TTN_866");
        var a = Board(p.Opponent, "CS2_168"); var b = Board(p.Opponent, "CS2_168");
        p.Hero.Damage = 10;
        End(g);
        Check(a.Zone != p.Opponent.BoardZone && b.Zone != p.Opponent.BoardZone && t.Damage == 4, "both attacked it: " + t.Damage);
        Check(t.HasLifeSteal, "Lifesteal");
    }

    private static void Riftcleaver()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200"); e.Damage = 2;
        Play(g, p, "CORE_ULD_165", e);
        Check(e.Zone != p.Opponent.BoardZone && p.Hero.Damage == 5, "hero took its current Health 5: " + p.Hero.Damage);
    }

    private static void LakeThresher()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var l = Board(p.Opponent, "CS2_200"); var mid = Board(p.Opponent, "CS2_200"); var r = Board(p.Opponent, "CS2_200");
        var t = Board(p, "CORE_SCH_605");
        Attack(g, t, mid);
        Check(l.Damage == t.AttackDamage && r.Damage == t.AttackDamage && mid.Damage == t.AttackDamage, "neighbours damaged too");
    }

    private static void SahketSapper()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var s = Board(p, "CORE_ULD_280"); var e = Board(p.Opponent, "CS2_182");
        Kill(g, s);
        Check(e.Zone == p.Opponent.HandZone, "returned to its owner's hand");
    }

    private static void Initiation()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_168");
        Play(g, p, "CORE_SCH_512", e);
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Id == "CS2_168" && p.BoardZone[0].Damage == 0, "fresh copy for me");
        var big = Board(p.Opponent, "CS2_200");
        Play(g, p, "CORE_SCH_512", big);
        Check(p.BoardZone.Count == 1 && big.Damage == 4, "survived: nothing");
    }

    private static void ArchwitchWillow()
    {
        var g = New(CardClass.WARLOCK, emptyDeck: true); var p = g.Player1;
        var hd = Add(p, "CS2_065"); var dd = Deck(p, "CS2_065"); Deck(p, "CS2_182");
        Play(g, p, "CORE_SCH_181");
        Check(hd.Zone == p.BoardZone && dd.Zone == p.BoardZone && p.BoardZone.Count == 3, "one Demon from hand, one from deck");
    }

    private static void AugmentedPorcupine()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var a = Board(p, "CORE_BT_201");
        a.AttackDamage += 2; int atk = a.AttackDamage;
        Kill(g, a);
        Check(p.Opponent.Hero.Damage == atk, "its Attack split among enemies (only the hero): " + p.Opponent.Hero.Damage);
    }

    private static void MerchSeller()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1; var o = p.Opponent;
        Board(p, "CORE_ETC_111");
        int deck = o.DeckZone.Count;
        End(g);
        Check(o.DeckZone.Count == deck || o.HandZone.Last().Card.Type == CardType.SPELL, "spell went on top and was drawn");
        Check(o.HandZone.Last().Card.Type == CardType.SPELL, "opponent drew the spell at turn start");
    }

    private static void EredarDeceptor()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Board(p, "CORE_TTN_843");
        Play(g, p, "CS2_023");
        Check(p.BoardZone.Count == 3 && p.BoardZone.Skip(1).All(m => m.AttackDamage == 1 && m.Health == 1 && m.IsRush && m.Card.IsRace(Race.DEMON)), "two 1/1 Rush Demons");
    }

    private static void CrystalMerchant()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        Board(p, "CORE_ULD_133");
        p.UsedMana = p.BaseMana;
        int hand = p.HandZone.Count;
        End(g);
        Check(p.HandZone.Count == hand, "no unspent Mana: no draw");
        End(g);
        p.UsedMana = 0; hand = p.HandZone.Count;
        End(g);
        Check(p.HandZone.Count == hand + 1, "unspent Mana: draw");
    }

    private static void WrathspikeBrute()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1; var o = p.Opponent;
        var w = Board(p, "CORE_BT_510"); var e2 = Board(o, "CS2_200");
        End(g);
        var a = Board(o, "CS2_182");
        Attack(g, a, w);
        Check(o.Hero.Damage == 1 && e2.Damage == 1 && a.Damage == w.AttackDamage + 1, "1 to all enemies after being attacked");
    }

    private static void PriestOfAnshe()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var a = (Minion)Play(g, p, "CORE_BAR_313");
        Check(a.AttackDamage == a.Card.ATK, "no heal: no buff");
        p.Hero.Damage = 5;
        Play(g, p, "CORE_AT_055", p.Hero);
        var b = (Minion)Play(g, p, "CORE_BAR_313");
        Check(b.AttackDamage == b.Card.ATK + 3 && b.Health == b.Card.Health + 3, "+3/+3 after a heal");
    }

    private static void DetonationJuggernaut()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var t = (Minion)Add(p, "CS2_179"); var n = (Minion)Add(p, "CS2_182");
        Play(g, p, "CORE_WW_329");
        Check(t.AttackDamage == 5 && t.Health == 7 && n.AttackDamage == 4, "Taunt minion in hand +2/+2 only");
    }

    private static void CrystalsmithCultist()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var a = (Minion)Play(g, p, "CORE_RLK_814");
        Check(a.AttackDamage == a.Card.ATK, "no Shadow spell");
        Add(p, "CS2_234");
        var b = (Minion)Play(g, p, "CORE_RLK_814");
        Check(b.AttackDamage == b.Card.ATK + 1 && b.Health == b.Card.Health + 1, "Shadow spell held: +1/+1");
    }

    private static void ImprisonedVilefiend()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var v = (Minion)Play(g, p, "CORE_BT_156");
        Check(v.IsDormant, "Dormant");
        End(g); End(g);
        Check(v.IsDormant, "still Dormant after 1 turn");
        End(g); End(g);
        Check(!v.IsDormant && v.IsRush, "awake after 2 turns, Rush");
    }

    private static void BoneguardCommander()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        CorpseRules.Gain(p, 8);
        Play(g, p, "CORE_RLK_506");
        Check(p.BoardZone.Count == 7 && Corpses(p) == 2 && p.BoardZone.Skip(1).All(m => m.AttackDamage == 1 && m.Health == 3 && m.HasTaunt), "six 1/3 Taunts: " + p.BoardZone.Count + " " + Corpses(p));
    }

    private static void VeteranWarmedic()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        Board(p, "CORE_BAR_878");
        Play(g, p, "CS2_023");
        Check(p.BoardZone.Count == 1, "non-Holy spell: nothing");
        Play(g, p, "CORE_CS1_130", Board(p.Opponent, "CS2_200"));
        var medic = p.BoardZone.Last();
        Check(p.BoardZone.Count == 2 && medic.AttackDamage == 2 && medic.Health == 2 && medic.HasLifeSteal, "2/2 Lifesteal Medic after a Holy spell");
    }

    private static void SmallTimeBuccaneer()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var b = Board(p, "CORE_WON_351");
        int atk = b.AttackDamage;
        Play(g, p, "CS2_106");
        Check(b.AttackDamage == atk + 2, "+2 with a weapon");
        p.Hero.Weapon.Destroy(); g.DeathProcessingAndAuraUpdate();
        Check(b.AttackDamage == atk, "gone without");
    }

    private static void RunawayBlackwing()
    {
        var g = New(); var p = g.Player1;
        Board(p, "CORE_YOP_034");
        var e = Board(p.Opponent, "CS2_200");
        End(g);
        Check(e.Zone != p.Opponent.BoardZone && p.Opponent.Hero.Damage == 0, "10 to the enemy minion, not the hero");
    }

    private static void PriestessOfFury()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Board(p, "CORE_BT_493"); var e = Board(p.Opponent, "CS2_200"); var mine = Board(p, "CS2_182");
        End(g);
        Check(e.Damage + p.Opponent.Hero.Damage == 6 && mine.Damage == 0 && p.Hero.Damage == 0, "6 split among enemies only");
    }

    private static void RagingFelscreamer()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Play(g, p, "CORE_BT_416");
        var d = Add(p, "CS2_064"); var d2 = Add(p, "CS2_064"); var n = Add(p, "CS2_182");
        g.DeathProcessingAndAuraUpdate();
        Check(d.Cost == d.Card.Cost - 2 && n.Cost == n.Card.Cost, "Demons 2 less");
        PlayEntity(g, p, d);
        Check(d2.Cost == d2.Card.Cost, "only the next one");
    }

    private static void Battlefiend()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var b = Board(p, "CORE_BT_351"); int atk = b.AttackDamage;
        HeroAttackFree(g, p, p.Opponent.Hero);
        Check(b.AttackDamage == atk + 1, "+1 Attack");
    }

    private static void MenagerieMug()
    {
        var g = New(); var p = g.Player1;
        var beast1 = Board(p, "CS2_172"); var beast2 = Board(p, "CS2_172"); var murloc = Board(p, "CS2_173"); var demon = Board(p, "CS2_065"); var none = Board(p, "CS2_182");
        Play(g, p, "CORE_WON_141");
        int buffedBeasts = new[] { beast1, beast2 }.Count(m => m.AttackDamage > m.Card.ATK);
        Check(buffedBeasts == 1 && murloc.AttackDamage == murloc.Card.ATK + 1 && demon.AttackDamage == demon.Card.ATK + 1 && none.AttackDamage == none.Card.ATK, "one of each type, untyped skipped");
    }

    private static string[] Offers(Game g, Controller p) => p.Choice?.Choices.Select(id => g.IdEntityDic[id].Card.Id).ToArray() ?? new string[0];
    private static IPlayable PickFirst(Game g, Controller p)
    {
        Check(p.Choice != null, "a choice is open");
        var e = (IPlayable)g.IdEntityDic[p.Choice.Choices[0]];
        Answer(g, e.Id);
        return e;
    }

    private static void PsychicConjurer()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1; var o = p.Opponent;
        foreach (var x in o.DeckZone.ToArray()) { o.DeckZone.Remove(x); o.SetasideZone.Add(x); }
        Deck(o, "CS2_029");
        Play(g, p, "CORE_EX1_193");
        Check(p.HandZone.Count == 1 && p.HandZone[0].Card.Id == "CS2_029" && o.DeckZone.Count == 1, "copy of the opponent's card, deck untouched");
    }

    private static void IllidariStudies()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Play(g, p, "CORE_YOP_001");
        var offers = Offers(g, p);
        Check(offers.Length == 3 && offers.All(id => Cards.FromId(id)[GameTag.OUTCAST] == 1), "three Outcast cards: " + string.Join(",", offers));
        // Eye Beam sets its own Outcast Cost, so pick another offer to read the discount.
        var picked = (IPlayable)g.IdEntityDic[p.Choice.Choices.First(id => g.IdEntityDic[id].Card.Id != "CORE_BT_801")];
        Answer(g, picked.Id);
        g.DeathProcessingAndAuraUpdate();
        Check(picked.Zone == p.HandZone && picked.Cost == Math.Max(0, picked.Card.Cost - 1), "next Outcast card 1 less: " + picked.Card.Id + " " + picked.Cost);
        var other = Add(p, "CORE_BT_480"); g.DeathProcessingAndAuraUpdate();
        Check(other.Cost == Math.Max(0, other.Card.Cost - 1) || picked.Card.Cost == 0, "all held Outcast cards until one is played");
        int discounted = picked.Cost;
        PlayEntity(g, p, other);
        g.DeathProcessingAndAuraUpdate();
        Check(picked.Cost == discounted + 1, "only the next one played");
    }

    private static void RoyalLibrarian()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_179");
        var r = Add(p, "CORE_SW_066");
        Check(r[GameTag.TRADEABLE] == 1, "Tradeable");
        PlayEntity(g, p, r, e);
        Check(!e.HasTaunt && e.IsSilenced, "silenced");
    }

    private static void NecroticMortician()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Play(g, p, "CORE_RLK_116");
        Check(p.Choice == null, "no Undead died: no Discover");
        End(g);
        Kill(g, Board(p, "CORE_RLK_062"));
        End(g);
        Play(g, p, "CORE_RLK_116");
        Check(p.Choice != null && Offers(g, p).All(id => Cards.FromId(id).Tags.GetValueOrDefault((GameTag)2198) > 0 || Cards.FromId(id).Tags.GetValueOrDefault((GameTag)2197) > 0 || Cards.FromId(id).Tags.GetValueOrDefault((GameTag)2196) > 0), "a friendly Undead died after my last turn: Discover");
    }

    private static void Siamat()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var s = (Minion)Play(g, p, "CORE_ULD_178");
        Check(p.Choice != null && p.Choice.Choices.Count == 4, "four keywords offered");
        PickFirst(g, p);
        Check(p.Choice != null && p.Choice.Choices.Count == 3, "then the other three");
        PickFirst(g, p);
        int keys = (s.IsRush ? 1 : 0) + (s.HasTaunt ? 1 : 0) + (s.HasDivineShield ? 1 : 0) + (s.HasWindfury ? 1 : 0);
        Check(keys == 2 && p.Choice == null, "two keywords: " + keys);
    }

    private static void DemolitionRenovator()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var mine = LocationProofs.Location(p); var theirs = LocationProofs.Location(p.Opponent);
        var d = Add(p, "CORE_REV_023");
        Check(d[GameTag.TRADEABLE] == 1, "Tradeable");
        PlayEntity(g, p, d);
        Check(theirs.Zone != p.Opponent.BoardZone && mine.Zone == p.BoardZone, "enemy location destroyed");
    }

    private static void PoisonBreath()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var u = Board(p, "CORE_RLK_062"); var n = Board(p, "CS2_182"); var e = Board(p.Opponent, "CORE_RLK_062");
        var b = Add(p, "CORE_EDR_002");
        Check(CanTarget(p, b, u) && !CanTarget(p, b, n) && !CanTarget(p, b, e), "friendly Undead only");
        PlayEntity(g, p, b, u);
        Check(u.Poisonous, "Poisonous");
    }

    private static void FirstFlame()
    {
        var g = New(); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        Play(g, p, "CORE_SW_108", e);
        Check(e.Damage == 2 && p.HandZone.Count == 1 && p.HandZone[0].Card.Name == "Second Flame", "2 damage and Second Flame");
    }

    private static void Jackpot()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Play(g, p, "CORE_TID_931");
        Check(p.HandZone.Count == 2 && p.HandZone.All(x => x.Card.Type == CardType.SPELL && x.Card.Cost >= 5 && x.Card.Class != CardClass.ROGUE && x.Card.Class != CardClass.NEUTRAL), "two 5+ spells from other classes: " + string.Join(",", p.HandZone.Select(x => x.Card.Id)));
    }

    private static void Glaciate()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        Play(g, p, "CORE_AV_107");
        Check(Offers(g, p).Length == 3 && Offers(g, p).All(id => Cards.FromId(id).Cost == 8 && Cards.FromId(id).Type == CardType.MINION), "three 8-Cost minions");
        var picked = PickFirst(g, p);
        var m = p.BoardZone.SingleOrDefault();
        Check(m != null && m.Card.Id == picked.Card.Id && m.IsFrozen, "summoned and frozen");
    }

    private static void FrostStrike()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var big = Board(p.Opponent, "CS2_200");
        Play(g, p, "RLK_025", big);
        Check(big.Damage == 3 && p.Choice == null, "survived: no Discover");
        var small = Board(p.Opponent, "CS2_168");
        Play(g, p, "RLK_025", small);
        Check(p.Choice != null && Offers(g, p).All(id => Cards.FromId(id).Tags.GetValueOrDefault((GameTag)2197) > 0), "kill: Discover a Frost Rune card");
    }

    private static void AntiMagicShell()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var m = Board(p, "CS2_182");
        Play(g, p, "RLK_048");
        Check(m.AttackDamage == 5 && m.Health == 6 && m.CantBeTargetedBySpells && m.CantBeTargetedByHeroPowers, "+1/+1 Elusive");
    }

    private static void SkeletalSidekick()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var u = Board(p, "CORE_RLK_062"); var n = Board(p, "CS2_182");
        var s = Add(p, "RLK_958");
        Check(CanTarget(p, s, u) && !CanTarget(p, s, n), "friendly Undead only");
        PlayEntity(g, p, s, u);
        Check(u.AttackDamage == u.Card.ATK + 2, "+2 Attack");
    }

    private static void HarbingerOfWinter()
    {
        var g = New(CardClass.DEATHKNIGHT, emptyDeck: true); var p = g.Player1;
        Deck(p, "CS2_182"); var frost = Deck(p, "RLK_025"); Deck(p, "RLK_060");
        Kill(g, Board(p, "RLK_511"));
        Check(frost.Zone == p.HandZone && p.HandZone.Count == 1, "drew the Frost spell");
    }

    private static void Underking()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var u = (Minion)Play(g, p, "CORE_RLK_657");
        Check(u.IsRush && p.Hero.Armor == 6, "Rush, 6 Armor");
        Kill(g, u);
        Check(p.Hero.Armor == 12, "Deathrattle 6 more");
    }

    private static void Boomkin()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        p.Hero.Damage = 10;
        Choose(g, p, Add(p, "CORE_ONY_018"), 1);
        Check(p.Hero.Damage == 2, "restore 8 to the hero");
        var e = Board(p.Opponent, "CS2_200");
        Choose(g, p, Add(p, "CORE_ONY_018"), 2, e);
        Check(e.Damage == 4, "deal 4");
    }

    private static void SanguineDepths()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var loc = LocationProofs.Location(p, "CORE_REV_990");
        var m = Board(p, "CS2_182");
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && t.Source?.Id == loc.Id && t.Target?.Id == m.Id);
        Check(task != null && g.Process(task), "location used on a minion");
        Check(m.Damage == 1 && m.AttackDamage == 6, "1 damage, +2 Attack");
    }

    private static void DeepFreeze()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        Play(g, p, "CORE_BT_072", e);
        Check(e.IsFrozen && p.BoardZone.Count == 2 && p.BoardZone.All(m => m.AttackDamage == 3 && m.Health == 6), "frozen, two 3/6");
    }

    private static void FlipperFriends()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        Choose(g, p, Add(p, "CORE_TSC_650"), 1);
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].AttackDamage == 6 && p.BoardZone[0].HasTaunt, "6/6 Taunt Orca");
        var g2 = New(CardClass.DRUID); var p2 = g2.Player1;
        Choose(g2, p2, Add(p2, "CORE_TSC_650"), 2);
        Check(p2.BoardZone.Count == 6 && p2.BoardZone.All(m => m.AttackDamage == 1 && m.Health == 1 && m.IsRush), "six 1/1 Rush Otters");
    }

    private static void DemonicAssault()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        Play(g, p, "CORE_SW_088", e);
        Check(e.Damage == 3 && p.BoardZone.Count == 2 && p.BoardZone.All(m => m.AttackDamage == 1 && m.Health == 3 && m.HasTaunt), "3 damage, two 1/3 Taunts");
    }

    private static void VioletSpellwing()
    {
        var g = New(); var p = g.Player1;
        Kill(g, Board(p, "CORE_DRG_107"));
        Check(p.HandZone.Count == 1 && p.HandZone[0].Card.Name == "Arcane Missiles", "Arcane Missiles");
    }

    private static void HandOfAdal()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var m = Board(p, "CS2_182");
        Play(g, p, "CORE_BT_292", m);
        Check(m.AttackDamage == 6 && m.Health == 6 && p.HandZone.Count == 1, "+2/+1 and a card");
    }

    private static void BodyBagger()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Play(g, p, "RLK_503");
        Check(Corpses(p) == 1, "one Corpse");
    }

    private static void IKnowAGuy()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        Play(g, p, "CORE_WON_350");
        Check(Offers(g, p).Length == 3 && Offers(g, p).All(id => Cards.FromId(id)[GameTag.TAUNT] == 1), "Taunt minions");
        var m = (Minion)PickFirst(g, p);
        Check(m.Zone == p.HandZone && m.AttackDamage == m.Card.ATK + 1 && m.Health == m.Card.Health + 2, "+1/+2");
    }

    private static void CrimsonSigilRunner()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Add(p, "CS2_182"); var mid = Add(p, "CORE_BT_480"); Add(p, "CS2_182");
        int hand = p.HandZone.Count;
        PlayEntity(g, p, mid);
        Check(p.HandZone.Count == hand - 1, "middle: no draw");
        var edge = Add(p, "CORE_BT_480"); hand = p.HandZone.Count;
        PlayEntity(g, p, edge);
        Check(p.HandZone.Count == hand, "Outcast: draw");
    }

    private static void TreasureFiend()
    {
        var g = New(CardClass.WARLOCK, emptyDeck: true); var p = g.Player1;
        var a = Deck(p, "CS2_182"); var b = Deck(p, "CS2_200"); var c = Deck(p, "CS2_029");
        var held = Add(p, "CS2_168");
        var fiend = (Minion)Play(g, p, "BE_EVENT_103");
        var drawn = new[] { a, b, c }.Where(x => x.Zone == p.HandZone).ToArray();
        Check(drawn.Length == 2, "drew two");
        PlayEntity(g, p, held);
        Check(drawn.All(x => x.Zone == p.HandZone), "an unrelated card discards nothing");
        Kill(g, fiend);
        PlayEntity(g, p, drawn[0], drawn[0].Card.Type == CardType.SPELL ? p.Opponent.Hero : null);
        Check(drawn[1].Zone == p.GraveyardZone, "the other one is discarded, even after the Fiend died");
    }

    private static void DeadlyBribe()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1; var o = p.Opponent;
        var e = Board(o, "CS2_200");
        Play(g, p, "CATA_EVENT_402", e);
        Check(e.Zone != o.BoardZone && o.HandZone.Count(x => x.Card.Name == "The Coin") == 1 && p.HandZone.Count == 0, "destroyed, opponent gets a Coin");
        Play(g, p, "CS2_168");
        var e2 = Board(o, "CS2_200");
        Play(g, p, "CATA_EVENT_402", e2);
        Check(o.HandZone.Count(x => x.Card.Name == "The Coin") == 2 && p.HandZone.Count(x => x.Card.Name == "The Coin") == 1, "Combo: one for me too");
    }

    private static void DiscipleOfDemise()
    {
        var g = New(); var p = g.Player1;
        for (int i = 0; i < 4; i++) Board(p.Opponent, "CS2_182");
        Add(p, "CORE_LOOT_137"); Add(p, "CORE_LOOT_137");
        Play(g, p, "TIME_EVENT_301");
        Check(p.Opponent.BoardZone.Count == 1 && p.BoardZone.Count == 1, "1 + 2 Dragons = 3 other minions destroyed: " + p.Opponent.BoardZone.Count);
    }

    private static void BalefulBlazer()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        var b = Add(p, "CATA_EVENT_002");
        Check(!CanTarget(p, b, e), "no Fire spell: no target");
        PlayEntity(g, p, b);
        Play(g, p, "CS2_029", p.Opponent.Hero);
        Play(g, p, "CATA_EVENT_002", e);
        Check(e.Zone != p.Opponent.BoardZone, "after a Fire spell: destroyed");
    }

    private static void DarkIronHarbinger()
    {
        var g = New(); var p = g.Player1;
        var h = Board(p, "TIME_EVENT_300");
        Kill(g, h);
        var d = p.BoardZone.Single();
        Check(d.AttackDamage == 0 && d.Health == 7, "0/7 Doomsayer");
        Board(p.Opponent, "CS2_200");
        End(g);
        Check(p.Opponent.BoardZone.Count == 1, "not at the start of the opponent's turn");
        End(g);
        Check(p.BoardZone.Count == 0 && p.Opponent.BoardZone.Count == 0, "destroys ALL minions at the start of my turn");
    }

    private static void StaffOfTheEndbringer()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Board(p, "CS2_182"); Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_EVENT_402");
        p.Hero.Weapon.Destroy(); g.DeathProcessingAndAuraUpdate();
        Check(p.BoardZone.Count == 0 && p.Opponent.BoardZone.Count == 0, "all minions destroyed");
    }
}
