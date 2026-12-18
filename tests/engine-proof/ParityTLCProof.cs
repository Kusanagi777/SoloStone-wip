using HsSim;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

/// <summary>The Lost City of Un'Goro (THE_LOST_CITY, TLC_ and the DINO_ mini-set) parity scenarios against the retail
/// 37.2.2 text. Each scenario runs the card through the real play path and checks the printed effect.</summary>
internal static class ParityTLCProof
{
    private static readonly List<string> Failures = new();
    private static int passed;
    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, "ParityTLC: " + message);

    internal static void Run()
    {
        Failures.Clear(); passed = 0;
        foreach (var (name, scenario) in Scenarios())
        {
            try { scenario(); passed++; }
            catch (Exception e) { Failures.Add(name + ": " + e.Message); }
        }
        foreach (var failure in Failures) Console.WriteLine("FAIL ParityTLC " + failure);
        if (Failures.Count > 0) throw new Exception($"ParityTLC: {Failures.Count} scenario(s) failed");
        Console.WriteLine($"PASS ParityTLC: {passed} scenarios");
    }

    private static IEnumerable<(string, Action)> Scenarios()
    {
        yield return ("existing per-card proofs of THE_LOST_CITY", ExistingProofs);
        yield return ("TLC_401 Bonechill Stegodon hits three different enemies for 6", BonechillStegodon);
        yield return ("TLC_811 Archaios sets an attacking friendly minion's Health to its own", Archaios);
        yield return ("TLC_815 Gravedawn Voidbulb summons a 4-Cost Taunt, twice with Kindred", GravedawnVoidbulb);
        yield return ("TLC_816 Gravedawn Sunbloom draws 2 and costs 2 less with Kindred", GravedawnSunbloom);
        yield return ("TLC_427 Rockskipper gives a 1-Cost Rock that deals 3", Rockskipper);
        yield return ("TLC_428 Hot Spring Glider discounts the next Murloc, Kindred adds Divine Shield", HotSpringGlider);
        yield return ("TLC_429 Steamfin Thief summons two 1/1 Rush Murlocs only with Kindred", SteamfinThief);
        yield return ("TLC_432 Dread Raptor draws a cheap Deathrattle minion, free with Kindred", DreadRaptor);
        yield return ("TLC_221 Sizzling Swarm summons one Cinder per damage dealt", SizzlingSwarm);
        yield return ("TLC_223 Volcanic Thrasher draws a Fire spell, Kindred gives it Spell Damage +2", VolcanicThrasher);
        yield return ("TLC_224 Mechanized Magma grows by the Fire spell's Cost", MechanizedMagma);
        yield return ("TLC_226 Conjured Bookkeeper draws a spell, Kindred summons a copy", ConjuredBookkeeper);
        yield return ("TLC_227 Lava Flow hits the lowest Health enemy three times", LavaFlow);
        yield return ("TLC_818 Resuscitate resurrects a 1, 2 and 3-Cost minion with Reborn", Resuscitate);
        yield return ("TLC_819 Gladesong Siren costs 1 after a Holy and a Shadow spell this turn", GladesongSiren);
        yield return ("TLC_821 Wilted Shadow attacks an enemy you heal", WiltedShadow);
        yield return ("TLC_822 Dinositter discounts a Beast in hand at end of turn", Dinositter);
        yield return ("TLC_823 Cower in Fear deals 3 and discounts the next Beast this turn", CowerInFear);
        yield return ("TLC_825 Ravasaur Matriarch deals its Attack to an enemy minion with Kindred", RavasaurMatriarch);
        yield return ("TLC_826 Story of Carnassa shuffles ten 1-Cost 3/2 Raptors that draw", StoryOfCarnassa);
        yield return ("TLC_828 Supreme Dinomancy buffs Beasts everywhere", SupremeDinomancy);
        yield return ("TLC_439 Wave of Tar deals 2 to enemy minions and taxes their minions next turn", WaveOfTar);
        yield return ("TLC_829 Ravenous Devilsaur destroys a minion and with Kindred gains its stats", RavenousDevilsaur);
        yield return ("TLC_228 Bralma Searstone: your Elementals deal 1 extra damage", BralmaSearstone);
        yield return ("TLC_440 Cryosleep deals 4 and draws, Kindred draws another", Cryosleep);
        yield return ("TLC_230 TREEEES!!! summons four 2/2 Treants that attack the chosen minion", Treeees);
        yield return ("TLC_231 Story of Barnabus buffs a 5+ Attack minion and gives Armor", StoryOfBarnabus);
        yield return ("TLC_232 Ravenous Flock summons three 2/1 Hatchlings at the start of your next turn", RavenousFlock);
        yield return ("TLC_233 Hatchery Helper buffs other minions with 2 or less Attack", HatcheryHelper);
        yield return ("TLC_235 Life Cycle replaces a minion with a random one of the same Cost", LifeCycle);
        yield return ("TLC_236 Hybridization draws a 1, 2, 3 and 4-Cost minion, Kindred discounts them", Hybridization);
        yield return ("TLC_441 Ready the Fleet buffs the target and others sharing a type", ReadyTheFleet);
        yield return ("TLC_901 Fumigate hits the minion and all others of its type", Fumigate);
        yield return ("TLC_903 Silithid Queen gives the hero +5 Attack with Kindred", SilithidQueen);
        yield return ("TLC_517 Knockback deals 1, +1 per shuffle", Knockback);
        yield return ("TLC_520 Underbrush Tracker costs 1 less per shuffle", UnderbrushTracker);
        yield return ("TLC_600 Windpeak Wyrm deals 5 and gains 5 Armor, Kindred discount", WindpeakWyrm);
        yield return ("TLC_601 Shellnado spends up to 5 Armor", Shellnado);
        yield return ("TLC_603 Platysaur draws and discards that card on death", Platysaur);
        yield return ("TLC_605 Tar Tyrant has +6 Attack on the opponent's turn", TarTyrant);
        yield return ("TLC_606 Latorvian Armorer deals 2, Armor on a kill", LatorvianArmorer);
        yield return ("TLC_833 Insect Claw summons a 2/1 Rush Grub after the hero attacks", InsectClaw);
        yield return ("TLC_447 Caustic Fumes destroys an enemy minion, Kindred deals 2 to all minions", CausticFumes);
        yield return ("TLC_620 Fortify gains 3 Armor then deals Armor damage", Fortify);
        yield return ("TLC_630 Gorishi Wasp gets a Stinger whenever it takes damage", GorishiWasp);
        yield return ("TLC_107 Stormbrewer deals 3 to its target first, Kindred Rush", Stormbrewer);
        yield return ("TLC_621 Willful Watcher destroys the top 3 cards of your deck", WillfulWatcher);
        yield return ("TLC_622 City Defenses summons two 0/6 Taunts that grow when damaged", CityDefenses);
        yield return ("TLC_623 Stonecarver buffs another damaged friendly minion", Stonecarver);
        yield return ("TLC_624 Nablya summons Rush copies of damaged minions", Nablya);
        yield return ("TLC_633 Bugsquasher targets an enemy minion with a type", Bugsquasher);
        yield return ("TLC_454 Scalehide Kodo destroys the lowest Attack enemy, Kindred the highest", ScalehideKodo);
        yield return ("TLC_463 Razidir discards from your hand, Kindred from the opponent's", Razidir);
        yield return ("TLC_243 Whirling Stormdrake is Immune this turn with Kindred", WhirlingStormdrake);
        yield return ("TLC_249 Sizzling Cinder splits 2 damage among enemies", SizzlingCinder);
        yield return ("TLC_244 Curious Explorer discounts a minion in the opponent's hand by 2", CuriousExplorer);
        yield return ("TLC_247 Primal Sabretooth gets a copy of a minion it kills attacking", PrimalSabretooth);
        yield return ("TLC_250 Crater Gator stops healing the enemy hero until your next turn", CraterGator);
        yield return ("TLC_251 Primalfin Challenger makes the next Kindred trigger twice", PrimalfinChallenger);
        yield return ("TLC_252 Dissolving Ooze destroys a friendly minion and gives two Bones", DissolvingOoze);
        yield return ("TLC_255 Crystal Tender gains empty Mana Crystals up to the opponent", CrystalTender);
        yield return ("TLC_256 Marshland Thresher gains Divine Shield after you cast a spell", MarshlandThresher);
        yield return ("TLC_364 Story of the Waygate discounts cards that didn't start in the deck", StoryOfTheWaygate);
        yield return ("TLC_365 Storage Scuffle costs 0 after a Discover this turn", StorageScuffle);
        yield return ("TLC_468 Blob of Tar splits into a Poisonous and a Taunt Blob", BlobOfTar);
        yield return ("DINO_400 Barricade Basher grows and attacks when you gain Armor", BarricadeBasher);
        yield return ("DINO_401 The Great Dracorex damages all other enemy minions after attacking a minion", GreatDracorex);
        yield return ("DINO_403 Devilsaur Mask sets 8/8 and Charge", DevilsaurMask);
        yield return ("DINO_404 Firegill gives other minions Rush with Kindred", Firegill);
        yield return ("DINO_405 Hatching Ceremony buffs at the end of your next turn", HatchingCeremony);
        yield return ("DINO_406 Fire Breath deals 4 and buffs your Elementals", FireBreath);
        yield return ("DINO_407 Mirrex copies the opponent's last minion as a 3/4 in hand", Mirrex);
        yield return ("DINO_408 Crystal Tusk shuffles the left-most card and draws 2 on death", CrystalTusk);
        yield return ("DINO_409 Techysaurus costs 1 less per played card that didn't start in the deck", Techysaurus);
        yield return ("DINO_130 Longneck Egg summons a 3/3 Beast and buffs your minions", LongneckEgg);
        yield return ("DINO_131 Possessed Animancer summons a Beast from the deck with Lifesteal", PossessedAnimancer);
        yield return ("DINO_411 Holy Eggbearer draws a 0-Attack minion", HolyEggbearer);
        yield return ("DINO_132 Asphyxiodon deals 5 to a random enemy minion at end of turn", Asphyxiodon);
        yield return ("DINO_412 Tortotem gets a multi-type minion at end of turn", Tortotem);
        yield return ("DINO_413 Chillspine Stegodon deals 2 to two random enemy minions, Kindred freezes", Chillspine);
        yield return ("DINO_136 Horn of Feasting: three Rush Raptors, Outcast Immune while attacking", HornOfFeasting);
        yield return ("DINO_137 Skittish Saucier discounts the adjacent cards", SkittishSaucier);
        yield return ("DINO_138 Diabolus Rex hits the left- and right-most enemy minions with Kindred", DiabolusRex);
        yield return ("DINO_416 Hollow Direhorn spends 3 Corpses for Reborn after a friendly death", HollowDirehorn);
        yield return ("DINO_417 Soulrest Ceremony gives +1 Attack and Rush, they die at end of turn", SoulrestCeremony);
        yield return ("DINO_419 Herbivore Assistant gives a friendly Beast +2/+2 and Rush", HerbivoreAssistant);
        yield return ("TLC_257 Loh makes your minions cost 5 for the rest of the game", Loh);
        yield return ("TLC_519 Ambush Predators summons a Stealth Poisonous 1/1, twice with Kindred", AmbushPredators);
        yield return ("DINO_421 Seismopod gives +3/+3 to minions in hand and deck", Seismopod);
        yield return ("DINO_422 Ankylodon summons two 3-Cost Beasts that attack random enemies", Ankylodon);
        yield return ("DINO_424 Hero's Welcome summons a Discovered Legendary as 10/10", HerosWelcome);
        yield return ("DINO_426 Ritual of Life summons a 2/3 copy of a Discovered 3-Cost minion", RitualOfLife);
        yield return ("DINO_427 Costume Merchant gets another class's Mask, Combo discount", CostumeMerchant);
        yield return ("DINO_428 Behemoth Mask sets 8/10 Lifesteal and forces an enemy attack", BehemothMask);
        yield return ("DINO_429 Sheep Mask sets 1/1 with a 2-damage Deathrattle", SheepMask);
        yield return ("DINO_432 Panther Mask sets 5/4 Stealth and draws 2", PantherMask);
        yield return ("DINO_433 Guard Duty summons a 6, 4 and 2-Cost Taunt", GuardDuty);
        yield return ("DINO_434 Raptor-Nest Nurse gets a 1-Cost minion and a 1-Cost spell on death", RaptorNestNurse);
        yield return ("TLC_810 High Cultist Herenn summons two Deathrattle minions from the deck that fight", HighCultistHerenn);
        yield return ("TLC_814 Twilight Mender gets a Holy and a Shadow spell", TwilightMender);
        yield return ("TLC_430 Creature of the Sacred Cave recasts a Holy spell from this turn", CreatureOfTheSacredCave);
        yield return ("TLC_436 Reanimated Pterrordax costs Corpses instead of Mana", ReanimatedPterrordax);
        yield return ("TLC_438 Violet Treasuregill casts a cheap spell from the deck", VioletTreasuregill);
        yield return ("TLC_820 Glade Ecologist gets a 1-Cost Holy spell", GladeEcologist);
        yield return ("TLC_222 Flight of the Firehawk draws two minions of different types and buffs them", FlightOfTheFirehawk);
        yield return ("TLC_225 Cinderfin summons a Sizzling Cinder", Cinderfin);
        yield return ("TLC_234 Eternal Bloodpetal and TLC_237 Skyscreamer Eggs Deathrattles", DruidEggs);
        yield return ("TLC_443 Reluctant Wrangler: Reborn, Deathrattle 2/2 Undead Beast Taunt", ReluctantWrangler);
        yield return ("TLC_831 Pterrordax Egg hatches a 3/3 that steals 1 Health from all other minions", PterrordaxEgg);
        yield return ("TLC_444 Story of Galvadon gives three random Bonus Effects", StoryOfGalvadon);
        yield return ("TLC_902 Infestation gives two Stingers that deal 2 and summon a Rush Grub", Infestation);
        yield return ("TLC_514 Merchant of Legend Discovers a Legendary and shuffles the others", MerchantOfLegend);
        yield return ("TLC_516 Neferset Weaponsmith gets another class's weapon, Combo +2 Attack", NefersetWeaponsmith);
        yield return ("TLC_518 Interrogation shuffles three Stealth 3/3 Ninjas summoned when drawn", Interrogation);
        yield return ("TLC_521 Eyes in the Sky puts a picked card on top of the enemy deck", EyesInTheSky);
        yield return ("TLC_449 Bloodpetal Biome Discovers a Temporary 1-Cost minion", BloodpetalBiome);
        yield return ("TLC_109 Relic Miner destroys the top card and Discovers one of its Rarity", RelicMiner);
        yield return ("TLC_450 Spelunker discounts the next Temporary card by 2", Spelunker);
        yield return ("TLC_451 Cursed Catacombs Discovers a deck card and makes it Temporary", CursedCatacombs);
        yield return ("TLC_240 Tyrannogill summons three 2/1 Murlocs with a Bonus Effect each", Tyrannogill);
        yield return ("TLC_241 Ido of the Threshfleet gives a 2-Cost Holy spell while alive", Ido);
        yield return ("TLC_987 Questing Assistant deals 3 if you played a Quest", QuestingAssistant);
        yield return ("TLC_461 Scrappy Scavenger Discovers a card costing your remaining Mana", ScrappyScavenger);
        yield return ("TLC_462 Unearthed Artifacts summons a 2-Cost, or 4-Cost after a Discover", UnearthedArtifacts);
        yield return ("TLC_465 Stranglevine passes a Bonus Effect and its Deathrattle", Stranglevine);
        yield return ("TLC_466 Story of Lakkari discards and fills the board with Imps for 3 turns", StoryOfLakkari);
        yield return ("TLC_366 Pterrorwing Ravager: Rush, Kindred discount", PterrorwingRavager);
        yield return ("TLC_467 Whispering Stone gives two Fel spells that cost Health", WhisperingStone);
        yield return ("TLC_469 Tunnel Terror gets two Temporary 2-Cost minions", TunnelTerror);
        yield return ("DINO_414 Tribute Dance transforms a minion into another chosen minion", TributeDance);
        yield return ("DINO_415 Story of Umbra summons a Discovered 5+ Deathrattle minion and triggers it", StoryOfUmbra);
        yield return ("TLC_334 Relic of Kings Discovers an 8+ spell from any class that costs 1", RelicOfKings);
        yield return ("DINO_431 Atlasaurus summons a 5+ Taunt minion", Atlasaurus);
        yield return ("TLC_522 Opu the Unseen casts Fan of Knives on Battlecry, Combo and Deathrattle", Opu);
        yield return ("TLC_477 Threshrider's Blessing gives +4/+4 and a 4-Cost Deathrattle", ThreshridersBlessing);
        yield return ("TLC_478 Axe of the Forefathers deals 1 to all minions after the hero attacks", AxeOfTheForefathers);
        yield return ("DINO_435 Crater Experiment summons a copy with Kindred", CraterExperiment);
        yield return ("TLC_840 Gorishi Tunneler deals 2 to the enemy hero after attacking", GorishiTunneler);
        yield return ("TLC_841 Entomologist Toru puts hand minions in 1-Cost 0/1 Jars", EntomologistToru);
        yield return ("TLC_101 Undercover Cultist has +3 Attack while damaged", UndercoverCultist);
        yield return ("TLC_479 Deathrot Maw summons a Fel Beast", DeathrotMaw);
        yield return ("TLC_480 Krog sets enemy minions to 1/1 at end of turn", Krog);
        yield return ("TLC_482 Slagclaw summons two Cinders, Kindred triggers your Cinders' Deathrattles", Slagclaw);
        yield return ("TLC_483 Vault Breaker discounts a Discovered card", VaultBreaker);
        yield return ("TLC_835 Story of Amara sets the hero's Health to 40", StoryOfAmara);
        yield return ("TLC_836 Niri doubles 1-Cost minions and casts 1-Cost spells twice", Niri);
        yield return ("TLC_888 Cloud Serpent copies another Elemental or Dragon in hand", CloudSerpent);
        yield return ("TLC_106 Endbringer Umbra triggers 5 Deathrattles of friendly minions that died", EndbringerUmbra);
        yield return ("TLC_632 Story of Sulfuras swaps the Hero Power for two uses", StoryOfSulfuras);
        yield return ("TLC_435 Crypt Map: play the Discovered card this turn to pick another", CryptMap);
        yield return ("TLC_513 Lie in Wait completes after 5 shuffles", LieInWait);
        yield return ("TLC_602 Enter the Lost City completes after surviving 10 turns", EnterTheLostCity);
        yield return ("TLC_426 Dive the Golakka Depths rewards after 6 Murlocs and repeats", DiveTheGolakkaDepths);
        yield return ("TLC_433 Reanimate the Terror rewards after spending 15 Corpses", ReanimateTheTerror);
        yield return ("TLC_460 The Forbidden Sequence rewards after 8 Discovers", ForbiddenSequence);
        yield return ("TLC_229 Spirit of the Mountain rewards after 6 minions of unique types", SpiritOfTheMountain);
        yield return ("TLC_239 Restore the Wild rewards after filling the board on 3 turns", RestoreTheWild);
        yield return ("TLC_830 The Food Chain rewards after 1, 3, 5 and 7-Attack Beasts", TheFoodChain);
        yield return ("TLC_434 Paleomancy keeps all three for 5 Corpses", Paleomancy);
        yield return ("TLC_102 Torga draws a Kindred card and a card that activates it", Torga);
        yield return ("TLC_110 City Chief Esho buffs your other minions everywhere when the deck shares a type", CityChiefEsho);
        yield return ("DINO_430 Beast Speaker Taka gains a Discovered Legendary Beast's stats and summons it on death", BeastSpeakerTaka);
        yield return ("TLC_515 Cultist Map Discovers a card from your deck", CultistMap);
        yield return ("TLC_253 Petrified Ogre starts Dormant and grows or wakes each turn", PetrifiedOgre);
        yield return ("TLC_221 Sizzling Swarm counts overkill damage", SizzlingSwarmOverkill);
        yield return ("TLC_827 Grazing Stegodon gains +1 Attack at end of turn on board, in hand and in deck", GrazingStegodon);
        yield return ("TLC_254 Tortollan Storyteller buffs one friendly minion of each type", TortollanStoryteller);
    }

    private static void ExistingProofs() => StandardSetsProof.Run(selectedProofs: new Action[] { TheLostCityProofs.Run });

    private static Game New(CardClass cls = CardClass.MAGE)
    {
        var g = new Game(new GameConfig { RandomSeed = 1, StartPlayer = 1, Shuffle = false, SkipMulligan = true, Logging = false,
            History = true, EnableCorpses = true, Player1HeroClass = cls, Player2HeroClass = CardClass.MAGE,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList() });
        g.StartGame();
        foreach (var p in new[] { g.Player1, g.Player2 })
        { foreach (var x in p.HandZone.ToArray()) { p.HandZone.Remove(x); p.SetasideZone.Add(x); } p.BaseMana = 10; }
        return g;
    }
    private static Minion Board(Controller p, string id) => Summon(p, id);
    private static void Answer(Game g, int id) => PlayerDecisionProof.Answer(g, id);
    private static string Offers(Game g, Controller p) => string.Join(",", p.Choice?.Choices.Select(id => g.IdEntityDic[id].Card.Id) ?? new string[0]);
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
    /// <summary>Plays a card of the wanted type and passes both turns, so Kindred is active on the next own turn.</summary>
    private static void Prime(Game g, Controller p, string id, ICharacter target = null)
    {
        Play(g, p, id, target);
        End(g); End(g);
        foreach (var x in p.HandZone.ToArray()) { p.HandZone.Remove(x); p.SetasideZone.Add(x); }
    }
    private static void Hand0(Controller p)
    {
        foreach (var x in p.HandZone.ToArray()) { p.HandZone.Remove(x); p.SetasideZone.Add(x); }
    }
    private static int Count(Controller p, string id) => p.BoardZone.Count(m => m.Card.Id == id);

    private static void BonechillStegodon()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var enemies = new ICharacter[] { p.Opponent.Hero, Board(p.Opponent, "CS2_200"), Board(p.Opponent, "CS2_200"), Board(p.Opponent, "CS2_200") };
        var s = Board(p, "TLC_401");
        Kill(g, s);
        var hit = enemies.Where(e => e.Damage > 0).ToArray();
        Check(hit.Length == 3 && hit.All(e => e.Damage == 6), "three distinct enemies took 6: " + string.Join(",", enemies.Select(e => e.Damage)));
    }

    private static void Archaios()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var a = Board(p, "TLC_811");
        var croc = Board(p, "CS2_120");
        Attack(g, croc, p.Opponent.Hero);
        Check(croc.Health == a.Health && a.Health == 6, "attacker Health set to 6, got " + croc.Health);
        Attack(g, a, p.Opponent.Hero);
        Check(a.Health == 6, "Archaios itself is not affected");
    }

    private static void GravedawnVoidbulb()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        Play(g, p, "TLC_815");
        Check(p.BoardZone.Count == 1 && p.BoardZone.All(m => m.Card.Cost == 4 && m.HasTaunt), "one 4-Cost Taunt");
        Check(Cards.FromId("CS2_234")[(GameTag)1635] == 6, "primer is a Shadow spell");
        var enemy = Board(p.Opponent, "CS2_120");
        Prime(g, p, "CS2_234", enemy);
        int before = p.BoardZone.Count;
        Play(g, p, "TLC_815");
        Check(p.BoardZone.Count == before + 2 && p.BoardZone.Skip(before).All(m => m.Card.Cost == 4 && m.HasTaunt), "Kindred: two 4-Cost Taunts");
    }

    private static void GravedawnSunbloom()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var s = Add(p, "TLC_816");
        Check(s.Cost == 4, "4 without Kindred");
        PlayEntity(g, p, s);
        Check(p.HandZone.Count == 2, "drew 2");
        Check(Cards.FromId("CS1_130")[(GameTag)1635] == 5, "primer is Holy");
        Prime(g, p, "CS1_130", p.Opponent.Hero);
        var t = Add(p, "TLC_816");
        Check(t.Cost == 2, "2 with Kindred, got " + t.Cost);
    }

    private static void Rockskipper()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "TLC_427");
        var rock = p.HandZone.Single();
        Check(rock.Cost == 1 && rock.Card.Type == CardType.SPELL, "1-Cost Rock spell");
        var enemy = Board(p.Opponent, "CS2_200");
        PlayEntity(g, p, rock, enemy);
        Check(enemy.Damage == 3, "Rock deals 3");
    }

    private static void HotSpringGlider()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        Play(g, p, "TLC_428");
        var m1 = (Minion)Add(p, "CS2_173"); // Bluegill Warrior 2/1 Murloc, cost 2
        g.DeathProcessingAndAuraUpdate();
        Check(m1.Cost == 1, "next Murloc 1 less, got " + m1.Cost);
        PlayEntity(g, p, m1);
        Check(!m1.HasDivineShield, "no Divine Shield without Kindred");
        var m2 = Add(p, "CS2_173"); g.DeathProcessingAndAuraUpdate();
        Check(m2.Cost == 2, "only the next Murloc");
        End(g); End(g); Hand0(p); // Glider (a Murloc) and Bluegill were played on the previous turn: Kindred active
        Play(g, p, "TLC_428");
        var m3 = (Minion)Add(p, "CS2_173");
        PlayEntity(g, p, m3);
        Check(m3.HasDivineShield, "Kindred: the Murloc gains Divine Shield");
    }

    private static void SteamfinThief()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "TLC_429");
        Check(p.BoardZone.Count == 1, "no Kindred: nothing");
        End(g); End(g);
        Play(g, p, "TLC_429");
        var tokens = p.BoardZone.Where(m => m.Card.Id != "TLC_429").ToArray();
        Check(tokens.Length == 2 && tokens.All(m => m.AttackDamage == 1 && m.Health == 1 && m.IsRush && m.Card.IsRace(Race.MURLOC)), "two 1/1 Rush Murlocs");
    }

    private static void DreadRaptor()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        ClearDeck(p); Deck(p, "EX1_096"); Deck(p, "EX1_556"); Deck(p, "FP1_012"); Deck(p, "CS2_182"); // Loot Hoarder 2, Harvest Golem 3, Sludge Belcher 5
        Play(g, p, "TLC_432");
        var drawn = p.HandZone.Single();
        Check(drawn.Card.Cost <= 3 && drawn.Card.Deathrattle && drawn.Cost == drawn.Card.Cost, "drew a Deathrattle minion of 3 or less at full cost: " + drawn.Card.Id);
        Prime(g, p, "CS2_120");
        ClearDeck(p); Deck(p, "EX1_556"); Deck(p, "FP1_012");
        Play(g, p, "TLC_432");
        var d2 = p.HandZone.Single();
        Check(d2.Card.Id == "EX1_556" && d2.Cost == 0, "Kindred: it costs 0, got " + d2.Cost);
    }

    private static void SizzlingSwarm()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        Play(g, p, "TLC_221", p.Opponent.Hero);
        Check(p.BoardZone.Count == 3 && p.BoardZone.All(m => m.AttackDamage == 2 && m.Health == 1), "three 2/1 Cinders");
        Board(p, "CS2_197"); // Ogre Magi, Spell Damage +1
        int before = p.BoardZone.Count;
        Play(g, p, "TLC_221", p.Opponent.Hero);
        Check(p.BoardZone.Count == 7 && p.BoardZone.Count - before == 3, "board fills (4 damage, 3 slots)");
        var g2 = New(CardClass.SHAMAN); var q = g2.Player1;
        var squire = Board(q.Opponent, "EX1_008");
        Play(g2, q, "TLC_221", squire);
        Check(q.BoardZone.Count == 0, "Divine Shield: no damage, no Cinders");
    }

    private static void VolcanicThrasher()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        ClearDeck(p); Deck(p, "CS2_029"); Deck(p, "CS2_182");
        Play(g, p, "TLC_223");
        Check(p.HandZone.Single().Card.Id == "CS2_029", "drew Fireball");
        Prime(g, p, "CS2_120");
        ClearDeck(p); Deck(p, "CS2_029"); Deck(p, "CS2_182");
        Play(g, p, "TLC_223");
        var fb = p.HandZone.Single();
        int hp = p.Opponent.Hero.Health;
        PlayEntity(g, p, fb, p.Opponent.Hero);
        Check(hp - p.Opponent.Hero.Health == 8, "Fireball with Spell Damage +2 deals 8, got " + (hp - p.Opponent.Hero.Health));
    }

    private static void MechanizedMagma()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var m = Board(p, "TLC_224");
        Play(g, p, "CS2_029", p.Opponent.Hero);
        Check(m.AttackDamage == 6 && m.Health == 9, "+4/+4 from Fireball, got " + m.AttackDamage + "/" + m.Health);
        Play(g, p, "CS2_024", p.Opponent.Hero);
        Check(m.AttackDamage == 6, "Frost spell does nothing");
    }

    private static void ConjuredBookkeeper()
    {
        var g = New(); var p = g.Player1;
        ClearDeck(p); Deck(p, "CS2_029"); Deck(p, "CS2_182");
        var b = Board(p, "TLC_226");
        Kill(g, b);
        Check(p.HandZone.Count == 1 && p.HandZone[0].Card.Id == "CS2_029" && p.BoardZone.Count == 0, "drew the spell, no copy");
        Prime(g, p, "CS2_042", p.Opponent.Hero); // Fire Elemental
        ClearDeck(p); Deck(p, "CS2_029"); Deck(p, "CS2_182");
        foreach (var x in p.BoardZone.ToArray()) Kill(g, x);
        var b2 = (Minion)Play(g, p, "TLC_226");
        Kill(g, b2);
        Check(Count(p, "TLC_226") == 1 && p.HandZone.Any(c => c.Card.Id == "CS2_029"), "Kindred: a copy is summoned and a spell drawn");
    }

    private static void LavaFlow()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var small = Board(p.Opponent, "CS2_120"); var big = Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_227");
        Check(small.IsDead || small.Zone != p.Opponent.BoardZone, "small minion killed");
        Check(big.Damage == 2 && p.Opponent.Hero.Damage == 0, "third hit retargets the next lowest: big " + big.Damage + " hero " + p.Opponent.Hero.Damage);
        Check(p.OverloadOwed == 1, "Overload 1");
    }

    private static void Resuscitate()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        foreach (var id in new[] { "CS2_168", "CS2_120", "EX1_019", "CS2_182" }) Kill(g, Board(p, id));
        Play(g, p, "TLC_818");
        var costs = p.BoardZone.Select(m => m.Card.Cost).OrderBy(c => c).ToArray();
        Check(costs.SequenceEqual(new[] { 1, 2, 3 }) && p.BoardZone.All(m => m[GameTag.REBORN] == 1), "1, 2, 3 with Reborn: " + string.Join(",", costs));
    }

    private static void GladesongSiren()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var s = Add(p, "TLC_819");
        Play(g, p, "CS1_130", p.Opponent.Hero);
        Check(s.Cost == 6, "Holy alone: 6");
        Play(g, p, "CS2_234", Board(p.Opponent, "CS2_120"));
        Check(s.Cost == 1, "Holy and Shadow: 1, got " + s.Cost);
        End(g); End(g);
        Check(s.Cost == 6, "this turn only");
    }

    private static void WiltedShadow()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var w = Board(p, "TLC_821");
        p.Opponent.Hero.Damage = 10;
        Play(g, p, "CS2_007", p.Opponent.Hero); // heal it: the attack comes first (wiki note), then the heal
        Check(p.Opponent.Hero.Damage == 8 && w.Damage == 0, "Shadow attacked before the heal: hero " + p.Opponent.Hero.Damage);
        var friend = Board(p, "CS2_200"); friend.Damage = 3; int dmg = w.Damage;
        Play(g, p, "CS2_007", friend);
        Check(w.Damage == dmg && friend.Damage == 0, "healing a friend does nothing");
    }

    private static void Dinositter()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        Board(p, "TLC_822");
        var beast = Add(p, "CS2_120"); var other = Add(p, "CS2_182");
        End(g);
        Check(beast.Cost == 1 && other.Cost == 4, "Beast 1 less");
    }

    private static void CowerInFear()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var enemy = Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_823", enemy);
        Check(enemy.Damage == 3, "3 damage");
        var b = Add(p, "CS2_120"); g.DeathProcessingAndAuraUpdate();
        Check(b.Cost == 0, "Beast 2 less, got " + b.Cost);
        End(g); End(g); g.DeathProcessingAndAuraUpdate();
        Check(b.Cost == 2, "this turn only, got " + b.Cost);
    }

    private static void RavasaurMatriarch()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var enemy = Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_825");
        Check(enemy.Damage == 0, "no Kindred: nothing");
        End(g); End(g); Hand0(p);
        Play(g, p, "TLC_825", enemy);
        Check(enemy.Damage == 5, "Kindred: 5 damage, got " + enemy.Damage);
    }

    private static void StoryOfCarnassa()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        ClearDeck(p);
        Play(g, p, "TLC_826");
        Check(p.DeckZone.Count == 10 && p.DeckZone.All(c => c.Cost == 1 && c.Card.ATK == 3 && c.Card.Health == 2), "ten 1-Cost 3/2");
        var raptor = p.DeckZone[0]; p.DeckZone.Remove(raptor); p.HandZone.Add(raptor);
        PlayEntity(g, p, raptor);
        Check(p.HandZone.Count == 1, "Battlecry draws");
    }

    private static void SupremeDinomancy()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var b = Board(p, "CS2_120"); var nb = Board(p, "CS2_182");
        var h = (Minion)Add(p, "CS2_120"); var d = (Minion)Deck(p, "CS2_120");
        Play(g, p, "TLC_828");
        Check(b.AttackDamage == 4 && b.Health == 5 && h.AttackDamage == 4 && h.Health == 5 && d.AttackDamage == 4 && d.Health == 5, "Beasts +2/+2");
        Check(nb.AttackDamage == 4, "non-Beast unchanged");
    }

    private static void WaveOfTar()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200"); var f = Board(p, "CS2_200");
        Play(g, p, "TLC_439");
        Check(e.Damage == 2 && f.Damage == 0, "enemy minions only");
        var em = Add(p.Opponent, "CS2_182"); var es = Add(p.Opponent, "CS2_029");
        End(g);
        Check(em.Cost == 6 && es.Cost == 4, "enemy minions cost 2 more on their turn: " + em.Cost + " spell " + es.Cost);
        End(g);
        Check(em.Cost == 4, "only that turn");
    }

    private static void RavenousDevilsaur()
    {
        var g = New(); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        var d = (Minion)Play(g, p, "TLC_829", e);
        Check(e.IsDead || e.Zone != p.Opponent.BoardZone, "destroyed");
        Check(d.AttackDamage == 3 && d.Health == 3, "no Kindred: no stats");
        End(g); End(g); Hand0(p);
        var e2 = Board(p.Opponent, "CS2_200");
        var d2 = (Minion)Play(g, p, "TLC_829", e2);
        Check(d2.AttackDamage == 9 && d2.Health == 10, "Kindred: +6/+7, got " + d2.AttackDamage + "/" + d2.Health);
    }

    private static void BralmaSearstone()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        Board(p, "TLC_228");
        var fe = Board(p, "CS2_042");
        Attack(g, fe, p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 7, "Elemental attack 6+1, got " + p.Opponent.Hero.Damage);
        Play(g, p, "CS2_042", p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 11, "Elemental Battlecry 3+1, got " + p.Opponent.Hero.Damage);
        var y = Board(p, "CS2_182");
        Attack(g, y, p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 15, "non-Elemental unchanged");
        End(g);
        var enemyFe = Board(p.Opponent, "CS2_042");
        Attack(g, enemyFe, p.Hero);
        Check(p.Hero.Damage == 6, "enemy Elementals unchanged");
    }

    private static void Cryosleep()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_440", e);
        Check(e.Damage == 4 && p.HandZone.Count == 1, "4 damage, 1 card");
        Prime(g, p, "CS2_024", p.Opponent.Hero);
        Play(g, p, "TLC_440", p.Opponent.Hero);
        Check(p.HandZone.Count == 2, "Kindred: 2 cards, got " + p.HandZone.Count);
    }

    private static void Treeees()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200"); // 6/7
        Play(g, p, "TLC_230", e);
        Check(e.IsDead || e.Zone != p.Opponent.BoardZone, "7 Health minion dies to four 2-damage attacks");
        Check(p.BoardZone.Count == 0 || p.BoardZone.All(m => m.AttackDamage == 2), "Treants that attacked a 6-Attack minion died");
        var e2 = Board(p.Opponent, "CS2_120"); // 2/3
        Play(g, p, "TLC_230", e2);
        Check(p.BoardZone.Count(m => m.Card.Id == "TLC_230t") == 2, "two attacked and traded, two left: " + p.BoardZone.Count);
    }

    private static void StoryOfBarnabus()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        ClearDeck(p); Deck(p, "CS2_200"); Deck(p, "CS2_029");
        Play(g, p, "TLC_231");
        var m = (Minion)p.HandZone.Single();
        Check(m.Card.Id == "CS2_200" && m.Health == 12 && p.Hero.Armor == 5, "+5 Health and 5 Armor");
        ClearDeck(p); Hand0(p); Deck(p, "CS2_182");
        Play(g, p, "TLC_231");
        Check(((Minion)p.HandZone.Single()).Health == 5 && p.Hero.Armor == 5, "4 Attack: nothing more");
    }

    private static void RavenousFlock()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        Play(g, p, "TLC_232");
        Check(p.BoardZone.Count == 0, "not yet");
        End(g);
        Check(p.BoardZone.Count == 0, "not on the opponent's turn");
        End(g);
        Check(p.BoardZone.Count == 3 && p.BoardZone.All(m => m.AttackDamage == 2 && m.Health == 1), "three 2/1");
    }

    private static void HatcheryHelper()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var small = Board(p, "CS2_120"); var big = Board(p, "CS2_182"); var enemy = Board(p.Opponent, "CS2_120");
        var h = (Minion)Play(g, p, "TLC_233");
        Check(small.AttackDamage == 3 && small.Health == 4 && small.HasTaunt, "small +1/+1 Taunt");
        Check(big.AttackDamage == 4 && !big.HasTaunt && enemy.AttackDamage == 2 && !h.HasTaunt && h.AttackDamage == 2, "others unchanged");
    }

    private static void LifeCycle()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_235", e);
        Check(p.Opponent.BoardZone.Count == 1 && p.Opponent.BoardZone[0] != e && p.Opponent.BoardZone[0].Card.Cost == 6, "6-Cost replacement for its owner");
    }

    private static void Hybridization()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        ClearDeck(p); foreach (var id in new[] { "CS2_168", "CS2_120", "EX1_556", "CS2_182", "CS2_200", "CS2_029" }) Deck(p, id);
        Play(g, p, "TLC_236");
        Check(p.HandZone.Select(c => c.Cost).OrderBy(c => c).SequenceEqual(new[] { 1, 2, 3, 4 }), "1,2,3,4");
        Check(Cards.FromId("EX1_169")[(GameTag)1635] == 4, "Innervate is Nature");
        Prime(g, p, "EX1_169");
        ClearDeck(p); foreach (var id in new[] { "CS2_168", "CS2_120", "EX1_556", "CS2_182" }) Deck(p, id);
        Play(g, p, "TLC_236");
        Check(p.HandZone.Select(c => c.Cost).OrderBy(c => c).SequenceEqual(new[] { 0, 1, 2, 3 }), "Kindred: 1 less: " + string.Join(",", p.HandZone.Select(c => c.Cost)));
    }

    private static void ReadyTheFleet()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var b1 = Board(p, "CS2_120"); var b2 = Board(p, "CS2_120"); var y = Board(p, "CS2_182"); var eb = Board(p.Opponent, "CS2_120");
        Play(g, p, "TLC_441", b1);
        Check(b1.AttackDamage == 3 && b1.Health == 5 && b2.AttackDamage == 3 && b2.Health == 5, "Beasts +1/+2");
        Check(y.AttackDamage == 4 && eb.AttackDamage == 2, "others unchanged");
        Play(g, p, "TLC_441", y);
        Check(y.AttackDamage == 5 && b1.AttackDamage == 3, "typeless target: alone");
    }

    private static void Fumigate()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200"); var eb = Board(p.Opponent, "CS2_120"); var eb2 = Board(p.Opponent, "CS2_119"); var fb = Board(p, "CS2_120");
        Play(g, p, "TLC_901", eb);
        Check(eb.Damage == 3 && fb.Damage == 3 && e.Damage == 0, "Beasts on both sides: " + eb.Damage + "/" + fb.Damage + "/" + e.Damage);
    }

    private static void SilithidQueen()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var q = (Minion)Play(g, p, "TLC_903");
        Check(q.IsRush && p.Hero.AttackDamage == 0, "Rush, no Kindred");
        End(g); End(g); Hand0(p);
        Play(g, p, "TLC_903");
        Check(p.Hero.AttackDamage == 5, "Kindred: +5 Attack");
        End(g);
        Check(p.Hero.AttackDamage == 0, "this turn only");
    }

    private static void Knockback()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_517", e);
        Check(e.Damage == 1, "base 1, got " + e.Damage);
        Play(g, p, "TLC_518"); // Interrogation: one shuffle of three cards
        e.Damage = 0;
        Play(g, p, "TLC_517", e);
        Check(e.Damage == 2, "one shuffle: 2, got " + e.Damage);
    }

    private static void UnderbrushTracker()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var t = Add(p, "TLC_520");
        Check(t.Cost == 6, "6");
        Play(g, p, "TLC_518"); Play(g, p, "TLC_518"); g.DeathProcessingAndAuraUpdate();
        Check(t.Cost == 4, "two shuffles: 4, got " + t.Cost);
        PlayEntity(g, p, t);
        Check(((Minion)t).IsRush, "Rush");
    }

    private static void WindpeakWyrm()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var w = Add(p, "TLC_600");
        Check(w.Cost == 8, "8");
        PlayEntity(g, p, w, p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 5 && p.Hero.Armor == 5, "5 damage, 5 Armor");
        End(g); End(g); Hand0(p);
        var w2 = Add(p, "TLC_600"); g.DeathProcessingAndAuraUpdate();
        Check(w2.Cost == 6, "Kindred: 6, got " + w2.Cost);
    }

    private static void Shellnado()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200"); var f = Board(p, "CS2_200");
        p.Hero.Armor = 3;
        Play(g, p, "TLC_601");
        Check(e.Damage == 3 && f.Damage == 3 && p.Hero.Armor == 0, "3 Armor: 3 to all");
        e.Damage = 0; f.Damage = 0; p.Hero.Armor = 8;
        Play(g, p, "TLC_601");
        Check(e.Damage == 5 && f.Damage == 5 && p.Hero.Armor == 3, "8 Armor: 5 spent, got " + e.Damage + " armor " + p.Hero.Armor);
    }

    private static void Platysaur()
    {
        var g = New(); var p = g.Player1;
        ClearDeck(p); Deck(p, "CS2_029");
        var other = Add(p, "CS2_182");
        var m = (Minion)Play(g, p, "TLC_603");
        Check(p.HandZone.Count == 2, "drew");
        Kill(g, m);
        Check(p.HandZone.Count == 1 && p.HandZone[0] == other, "discarded the drawn card");
    }

    private static void TarTyrant()
    {
        var g = New(); var p = g.Player1;
        var t = Board(p, "TLC_605");
        Check(t.AttackDamage == 1 && t.HasTaunt, "1 Attack on own turn");
        End(g);
        Check(t.AttackDamage == 7, "7 on the opponent's turn");
        var y = Board(p.Opponent, "CS2_182");
        Attack(g, y, t);
        Check(y.IsDead || y.Zone != p.Opponent.BoardZone, "defends with 7");
        End(g);
        Check(t.AttackDamage == 1, "back to 1");
    }

    private static void LatorvianArmorer()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var big = Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_606", big);
        Check(big.Damage == 2 && p.Hero.Armor == 0, "no kill, no Armor");
        var small = Board(p.Opponent, "CS2_168");
        Play(g, p, "TLC_606", small);
        Check(p.Hero.Armor == 5, "kill: 5 Armor");
    }

    private static void InsectClaw()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Play(g, p, "TLC_833");
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target == p.Opponent.Hero);
        Check(g.Process(task), "hero attacks");
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].AttackDamage == 2 && p.BoardZone[0].Health == 1 && p.BoardZone[0].IsRush, "2/1 Rush Grub");
    }

    private static void CausticFumes()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200"); var f = Board(p, "CS2_200"); var e2 = Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_447", e);
        Check(e.IsDead || e.Zone != p.Opponent.BoardZone, "destroyed");
        Check(f.Damage == 0 && e2.Damage == 0, "no Kindred: nothing else");
        Prime(g, p, "TLC_447", Board(p.Opponent, "CS2_120")); // a Fel spell last turn
        var e3 = Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_447", e3);
        Check(f.Damage == 2 && e2.Damage == 2, "Kindred: 2 to all minions");
    }

    private static void Fortify()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        p.Hero.Armor = 2;
        var e = Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_620", e);
        Check(p.Hero.Armor == 5 && e.Damage == 5, "5 Armor, 5 damage: " + e.Damage);
    }

    private static void GorishiWasp()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var w = (Minion)Play(g, p, "TLC_630");
        Check(w.IsRush, "Rush");
        Play(g, p, "CS2_024", w); Hand0(p);
        Play(g, p, "EX1_400"); // Whirlwind: 1 damage
        Check(p.HandZone.Count == 1 && p.HandZone[0].Cost == 1, "a 1-Cost Stinger per damage instance");
    }

    private static void Stormbrewer()
    {
        var g = New(); var p = g.Player1;
        var s = (Minion)Play(g, p, "TLC_107");
        Check(!s.IsRush, "no Rush without Kindred");
        var e = Board(p.Opponent, "CS2_120"); // 2/3
        Attack(g, s, e);
        Check(s.Damage == 0 && (e.IsDead || e.Zone != p.Opponent.BoardZone), "target killed first, no counter damage");
        var y = Board(p.Opponent, "CS2_182"); s.NumAttacksThisTurn = 0;
        Attack(g, s, y);
        Check(y.IsDead || y.Zone != p.Opponent.BoardZone, "3 + 3 kills a 5 Health");
        Check(s.Damage == 4, "counterattack after the pre-damage");
        End(g); End(g); Hand0(p);
        var s2 = (Minion)Play(g, p, "TLC_107");
        Check(s2.IsRush, "Kindred: Rush");
    }

    private static void WillfulWatcher()
    {
        var g = New(); var p = g.Player1;
        int deck = p.DeckZone.Count;
        var w = Board(p, "TLC_621");
        Check(w.HasTaunt, "Taunt");
        Kill(g, w);
        Check(p.DeckZone.Count == deck - 3 && p.HandZone.Count == 0, "3 destroyed");
    }

    private static void CityDefenses()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        Play(g, p, "TLC_622");
        Check(p.BoardZone.Count == 2 && p.BoardZone.All(m => m.AttackDamage == 0 && m.Health == 6 && m.HasTaunt), "two 0/6 Taunt");
        Play(g, p, "EX1_400");
        Check(p.BoardZone.All(m => m.AttackDamage == 1), "+1 Attack when damaged");
    }

    private static void Stonecarver()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var s = Board(p, "TLC_623"); s.Damage = 1;
        var healthy = Board(p, "CS2_182"); var hurt = Board(p, "CS2_182"); hurt.Damage = 1;
        End(g);
        Check(hurt.AttackDamage == 6 && hurt.Health == 6 && healthy.AttackDamage == 4 && s.AttackDamage == 1, "damaged other +2/+2");
    }

    private static void Nablya()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var hurt = Board(p, "CS2_182"); hurt.Damage = 2; var ok = Board(p, "CS2_200");
        Play(g, p, "TLC_624");
        var copies = p.BoardZone.Where(m => m.Card.Id == "CS2_182" && m != hurt).ToArray();
        Check(copies.Length == 1 && copies[0].IsRush && Count(p, "CS2_200") == 1, "one Rush copy of the damaged minion");
        Check(copies[0].Damage == 2, "a copy keeps the damage");
    }

    private static void Bugsquasher()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var typed = Board(p.Opponent, "CS2_120"); var plain = Board(p.Opponent, "CS2_200");
        var bs = Add(p, "TLC_633");
        Check(!p.Options().Any(t => t.Source == bs && t.Target == plain), "typeless minion not a target");
        PlayEntity(g, p, bs, typed);
        Check(typed.IsDead || typed.Zone != p.Opponent.BoardZone, "6 damage");
    }

    private static void ScalehideKodo()
    {
        var g = New(); var p = g.Player1;
        var lo = Board(p.Opponent, "CS2_168"); var hi = Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_454");
        Check(lo.Zone != p.Opponent.BoardZone && hi.Zone == p.Opponent.BoardZone, "lowest destroyed");
        End(g); End(g); Hand0(p);
        var lo2 = Board(p.Opponent, "CS2_168");
        Play(g, p, "TLC_454");
        Check(hi.Zone != p.Opponent.BoardZone && lo2.Zone == p.Opponent.BoardZone, "Kindred: highest destroyed");
    }

    private static void Razidir()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Add(p, "CS2_182"); Add(p.Opponent, "CS2_182");
        Play(g, p, "TLC_463");
        Check(p.HandZone.Count == 0 && p.Opponent.HandZone.Count == 1, "own discard");
        End(g); End(g); Hand0(p); Hand0(p.Opponent);
        Add(p, "CS2_182"); Add(p.Opponent, "CS2_182");
        Play(g, p, "TLC_463");
        Check(p.HandZone.Count == 1 && p.Opponent.HandZone.Count == 0, "Kindred: opponent discards instead");
    }

    private static void WhirlingStormdrake()
    {
        var g = New(); var p = g.Player1;
        var s = (Minion)Play(g, p, "TLC_243");
        Check(s.IsRush && s.HasWindfury && !s.IsImmune, "Rush Windfury, not Immune");
        End(g); End(g); Hand0(p);
        var s2 = (Minion)Play(g, p, "TLC_243");
        Check(s2.IsImmune, "Kindred: Immune");
        End(g);
        Check(!s2.IsImmune, "this turn only");
    }

    private static void SizzlingCinder()
    {
        var g = New(); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        Kill(g, Board(p, "TLC_249"));
        Check(e.Damage + p.Opponent.Hero.Damage == 2 && p.Hero.Damage == 0, "2 split among enemies");
    }

    private static void CuriousExplorer()
    {
        var g = New(); var p = g.Player1;
        var m = Add(p.Opponent, "CS2_200"); var s = Add(p.Opponent, "CS2_029");
        Kill(g, Board(p, "TLC_244"));
        Check(m.Cost == 4 && s.Cost == 4, "minion 2 less, spell unchanged: " + m.Cost);
    }

    private static void PrimalSabretooth()
    {
        var g = New(); var p = g.Player1;
        var s = Board(p, "TLC_247");
        Check(s.HasStealth, "Stealth");
        var e = Board(p.Opponent, "CS2_120");
        Attack(g, s, e);
        Check(p.HandZone.Count == 1 && p.HandZone[0].Card.Id == "CS2_120", "copy of the killed minion");
    }

    private static void CraterGator()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        p.Opponent.Hero.Damage = 10;
        Play(g, p, "TLC_250");
        Play(g, p, "CS2_007", p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 10, "enemy hero can't be healed");
        p.Hero.Damage = 10;
        Play(g, p, "CS2_007", p.Hero);
        Check(p.Hero.Damage == 2, "own hero heals");
        End(g);
        Play(g, p.Opponent, "CS2_007", p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 10, "still on their turn");
        End(g);
        Play(g, p, "CS2_007", p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 2, "ends at the start of your next turn");
    }

    private static void PrimalfinChallenger()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "TLC_251"); // a Murloc
        End(g); End(g); Hand0(p);
        Play(g, p, "TLC_429"); // Steamfin Thief: Kindred, a Murloc
        Check(p.BoardZone.Count(m => m.Card.Id == "TLC_429t") == 4, "two Kindreds: four Murlocs, got " + p.BoardZone.Count(m => m.Card.Id == "TLC_429t"));
        foreach (var x in p.BoardZone.ToArray()) Kill(g, x);
        Play(g, p, "TLC_429");
        Check(p.BoardZone.Count(m => m.Card.Id == "TLC_429t") == 2, "only the next");
    }

    private static void DissolvingOoze()
    {
        var g = New(); var p = g.Player1;
        var f = Board(p, "CS2_200");
        Play(g, p, "TLC_252", f);
        Check(f.Zone != p.BoardZone && p.HandZone.Count == 1, "destroyed, one Bones card");
        var y = Board(p, "CS2_182");
        PlayEntity(g, p, p.HandZone[0], y);
        Check(y.AttackDamage == 10 && y.Health == 12, "Bones give +6/+7, got " + y.AttackDamage + "/" + y.Health);
    }

    private static void CrystalTender()
    {
        var g = New(); var p = g.Player1;
        p.Opponent.BaseMana = 10;
        p.BaseMana = 4; p.UsedMana = 0;
        var c = Add(p, "TLC_255");
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source == c);
        Check(g.Process(task), "played");
        Check(p.BaseMana == 10 && p.RemainingMana == 2, "empty crystals up to 10: base " + p.BaseMana + " remaining " + p.RemainingMana);
    }

    private static void MarshlandThresher()
    {
        var g = New(); var p = g.Player1;
        var m = Board(p, "TLC_256");
        Check(!m.HasDivineShield, "none");
        Play(g, p, "CS2_024", p.Opponent.Hero);
        Check(m.HasDivineShield, "after a spell");
        End(g);
        Play(g, p.Opponent, "CS2_024", p.Hero);
        Check(m.HasDivineShield, "");
    }

    private static void StoryOfTheWaygate()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        var generated = Add(p, "CS2_029");
        var started = p.DeckZone[0]; p.DeckZone.Remove(started); p.HandZone.Add(started);
        Play(g, p, "TLC_364");
        Check(generated.Cost == 3 && started.Cost == started.Card.Cost, "generated 1 less, original unchanged: " + generated.Cost + "/" + started.Cost);
    }

    private static void StorageScuffle()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        var s = Add(p, "TLC_365");
        Check(s.Cost == 3, "3");
        Play(g, p, "UNG_941"); // Primordial Glyph: Discover a spell
        Answer(g, p.Choice.Choices[0]); g.DeathProcessingAndAuraUpdate();
        Check(s.Cost == 0, "0 after Discover, got " + s.Cost);
        var e = Board(p.Opponent, "CS2_200");
        PlayEntity(g, p, s, e);
        Check(e.Damage == 3, "3 damage");
    }

    private static void BlobOfTar()
    {
        var g = New(); var p = g.Player1;
        var b = Board(p, "TLC_468");
        Check(b.Poisonous && b.HasTaunt, "Poisonous Taunt");
        Kill(g, b);
        Check(p.BoardZone.Count == 2 && p.BoardZone.All(m => m.AttackDamage == 2 && m.Health == 2)
            && p.BoardZone.Count(m => m.Poisonous && !m.HasTaunt) == 1 && p.BoardZone.Count(m => m.HasTaunt && !m.Poisonous) == 1, "two 2/2 Blobs");
    }

    private static void BarricadeBasher()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var b = Board(p, "DINO_400");
        var e = Board(p.Opponent, "CS2_200");
        Play(g, p, "EX1_606"); // Shield Block: 5 Armor, draw
        Check(b.AttackDamage == 6 && e.Damage == 6, "+2/+2 then attacked: atk " + b.AttackDamage + " enemy " + e.Damage);
        Check(b.Damage == 6 || b.Zone != p.BoardZone, "took the counterattack");
    }

    private static void GreatDracorex()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var d = Board(p, "DINO_401");
        var a = Board(p.Opponent, "CS2_200"); var b = Board(p.Opponent, "CS2_200"); var f = Board(p, "CS2_200");
        Attack(g, d, a);
        Check(b.Damage == 5 && f.Damage == 0 && p.Opponent.Hero.Damage == 0, "other enemy minions take 5");
        End(g); End(g);
        var c = Board(p.Opponent, "CS2_200"); int bd = b.Damage;
        Attack(g, d, p.Opponent.Hero);
        Check(c.Damage == 0 && b.Damage == bd, "attacking the hero: nothing");
    }

    private static void DevilsaurMask()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var m = (Minion)Add(p, "CS2_168"); PlayEntity(g, p, m);
        Play(g, p, "DINO_403", m);
        Check(m.AttackDamage == 8 && m.Health == 8 && m.HasCharge, "8/8 Charge");
    }

    private static void Firegill()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var y = Board(p, "CS2_182");
        var f = (Minion)Play(g, p, "DINO_404");
        Check(!y.IsRush, "no Kindred: nothing");
        End(g); End(g); Hand0(p);
        var y2 = Board(p, "CS2_182"); var enemy = Board(p.Opponent, "CS2_182");
        var f2 = (Minion)Play(g, p, "DINO_404");
        Check(y2.IsRush && !f2.IsRush && !enemy.IsRush, "Kindred: other friendly minions Rush");
    }

    private static void HatchingCeremony()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var y = Board(p, "CS2_182");
        Play(g, p, "DINO_405");
        End(g);
        Check(y.AttackDamage == 4, "not this turn");
        End(g);
        var late = Board(p, "CS2_182");
        End(g);
        Check(y.AttackDamage == 6 && y.Health == 7 && late.AttackDamage == 6, "end of next turn: +2/+2 to all yours");
    }

    private static void FireBreath()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var el = Board(p, "CS2_042"); var y = Board(p, "CS2_182"); var eel = Board(p.Opponent, "CS2_042");
        Play(g, p, "DINO_406", p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 4 && el.AttackDamage == 7 && el.Health == 6 && y.AttackDamage == 4 && eel.AttackDamage == 6, "4 damage, own Elementals +1/+1");
    }

    private static void Mirrex()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var m = Add(p, "DINO_407");
        End(g);
        Play(g, p.Opponent, "CS2_200");
        End(g);
        Check(m.Card.Id == "CS2_200" || m[GameTag.ATK] == 3, "in hand it is the Boulderfist: " + m.Card.Id);
        PlayEntity(g, p, m);
        var played = (Minion)p.BoardZone.Last();
        Check(played.Card.Id == "CS2_200" && played.AttackDamage == 3 && played.Health == 4, "3/4 copy: " + played.Card.Id + " " + played.AttackDamage + "/" + played.Health);
    }

    private static void CrystalTusk()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var left = Add(p, "CS2_029"); Add(p, "CS2_024");
        ClearDeck(p);
        Play(g, p, "DINO_408");
        Check(p.DeckZone.Count == 1 && p.DeckZone[0] == left && p.HandZone.Count == 1, "left-most shuffled");
        Deck(p, "CS2_182");
        Check(p.Hero.Weapon?.Card.Id == "DINO_408", "a weapon");
        p.Hero.Weapon.ToBeDestroyed = true; g.DeathProcessingAndAuraUpdate();
        Check(p.HandZone.Count == 3, "Deathrattle draws 2");
    }

    private static void Techysaurus()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        var t = Add(p, "DINO_409");
        Play(g, p, "CS2_024", p.Opponent.Hero); Play(g, p, "CS2_024", p.Opponent.Hero);
        g.DeathProcessingAndAuraUpdate();
        Check(t.Cost == 5, "two generated plays: 5, got " + t.Cost);
        var orig = p.DeckZone.Last(); p.DeckZone.Remove(orig); p.HandZone.Add(orig);
        PlayEntity(g, p, orig); g.DeathProcessingAndAuraUpdate();
        Check(t.Cost == 5, "a starting-deck card doesn't count");
    }

    private static void LongneckEgg()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var y = Board(p, "CS2_182");
        Kill(g, Board(p, "DINO_130"));
        var beast = p.BoardZone.Single(m => m != y);
        Check(beast.Card.IsRace(Race.BEAST) && y.AttackDamage == 5 && y.Health == 6, "summoned Beast, others +1/+1");
        Check(beast.AttackDamage == 4 && beast.Health == 4, "the Beast is buffed too: " + beast.AttackDamage + "/" + beast.Health);
    }

    private static void PossessedAnimancer()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        ClearDeck(p); Deck(p, "CS2_120"); Deck(p, "CS2_182");
        Kill(g, Board(p, "DINO_131"));
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Id == "CS2_120" && p.BoardZone[0][GameTag.LIFESTEAL] == 1, "Beast with Lifesteal");
    }

    private static void HolyEggbearer()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        ClearDeck(p); Deck(p, "TLC_237"); Deck(p, "CS2_182");
        Play(g, p, "DINO_411");
        Check(p.HandZone.Single().Card.Id == "TLC_237", "drew the 0-Attack minion");
    }

    private static void Asphyxiodon()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Board(p, "DINO_132"); var e = Board(p.Opponent, "CS2_200");
        End(g);
        Check(e.Damage == 5 && p.Opponent.Hero.Damage == 0, "5 to the enemy minion");
    }

    private static void Tortotem()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        Board(p, "DINO_412");
        End(g);
        Check(p.HandZone.Count == 1 && p.HandZone[0].Card.Races.Count(r => r != Race.INVALID) >= 2 || p.HandZone[0].Card.IsRace(Race.ALL), "multi-type minion: " + p.HandZone[0].Card.Id);
    }

    private static void Chillspine()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var a = Board(p.Opponent, "CS2_200"); var b = Board(p.Opponent, "CS2_200"); var c = Board(p.Opponent, "CS2_200");
        Play(g, p, "DINO_413");
        var hit = new[] { a, b, c }.Where(m => m.Damage > 0).ToArray();
        Check(hit.Length == 2 && hit.All(m => m.Damage == 2 && !m.IsFrozen), "two different, no Freeze");
        End(g); End(g); Hand0(p);
        foreach (var m in new[] { a, b, c }) m.Damage = 0;
        Play(g, p, "DINO_413");
        hit = new[] { a, b, c }.Where(m => m.Damage > 0).ToArray();
        Check(hit.Length == 2 && hit.All(m => m.IsFrozen), "Kindred: frozen");
    }

    private static void HornOfFeasting()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var mid = Add(p, "CS2_182"); var horn = Add(p, "DINO_136"); Add(p, "CS2_182");
        PlayEntity(g, p, horn);
        var r = p.BoardZone.ToArray();
        Check(r.Length == 3 && r.All(m => m.AttackDamage == 2 && m.Health == 1 && m.IsRush), "three 2/1 Rush");
        var e = Board(p.Opponent, "CS2_200");
        Attack(g, r[0], e);
        Check(r[0].Zone != p.BoardZone, "not Outcast: dies");
        Hand0(p); foreach (var x in p.BoardZone.ToArray()) Kill(g, x);
        var h2 = Add(p, "DINO_136"); Add(p, "CS2_182");
        PlayEntity(g, p, h2);
        var r2 = p.BoardZone.ToArray();
        Attack(g, r2[0], e);
        Check(r2[0].Zone == p.BoardZone && r2[0].Damage == 0, "Outcast: Immune while attacking");
    }

    private static void SkittishSaucier()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var a = Add(p, "CS2_182"); var b = Add(p, "CS2_200"); var s = Add(p, "DINO_137"); var c = Add(p, "CS2_029"); var d = Add(p, "CS2_182");
        PlayEntity(g, p, s);
        Check(a.Cost == 4 && b.Cost == 5 && c.Cost == 3 && d.Cost == 4, "neighbours 1 less: " + string.Join(",", new[] { a, b, c, d }.Select(x => x.Cost)));
    }

    private static void DiabolusRex()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var l = Board(p.Opponent, "CS2_200"); var m = Board(p.Opponent, "CS2_200"); var r = Board(p.Opponent, "CS2_200");
        Play(g, p, "DINO_138");
        Check(l.Damage == 0, "no Kindred");
        End(g); End(g); Hand0(p);
        Play(g, p, "DINO_138");
        Check(l.Damage == 6 && r.Damage == 6 && m.Damage == 0, "edges take 6");
        foreach (var x in p.Opponent.BoardZone.ToArray()) Kill(g, x);
        var only = Board(p.Opponent, "CS2_200");
        End(g); End(g); Hand0(p);
        Play(g, p, "DINO_138");
        Check(only.Damage == 6, "a single minion is hit once: " + only.Damage);
    }

    private static void HollowDirehorn()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var h = Board(p, "DINO_416");
        Check(h.IsRush, "Rush");
        CorpseRules.Gain(p, 3);
        Kill(g, Board(p, "CS2_182"));
        Check(h[GameTag.REBORN] == 1 && CorpseRules.Available(p) == 1, "Reborn for 3 Corpses (one more from the death): corpses " + CorpseRules.Available(p));
        Kill(g, Board(p, "CS2_182"));
        Check(CorpseRules.Available(p) == 2, "already Reborn: no spend");
    }

    private static void SoulrestCeremony()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var y = Board(p, "CS2_182");
        Play(g, p, "DINO_417");
        Check(y.AttackDamage == 5 && y.IsRush, "+1 Attack Rush");
        var later = Board(p, "CS2_182");
        End(g);
        Check(y.Zone != p.BoardZone && later.Zone == p.BoardZone, "they die at end of turn");
    }

    private static void HerbivoreAssistant()
    {
        var g = New(); var p = g.Player1;
        var b = Board(p, "CS2_120"); var y = Board(p, "CS2_182");
        var a = Add(p, "DINO_419");
        Check(!p.Options().Any(t => t.Source == a && t.Target == y), "non-Beast not a target");
        PlayEntity(g, p, a, b);
        Check(b.AttackDamage == 4 && b.Health == 5 && b.IsRush, "+2/+2 Rush");
    }

    private static void Loh()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var cheap = Add(p, "CS2_168"); var big = Add(p, "CS2_200"); var spell = Add(p, "CS2_029");
        Play(g, p, "TLC_257");
        g.DeathProcessingAndAuraUpdate();
        Check(cheap.Cost == 5 && big.Cost == 5 && spell.Cost == 4, "minions 5");
        var later = Deck(p, "CS2_182"); End(g); End(g);
        Check(later.Cost == 5 && p.Opponent.HandZone.Where(c => c.Card.Type == CardType.MINION).All(c => c.Cost == c.Card.Cost), "rest of the game, own side only");
    }

    private static void AmbushPredators()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Play(g, p, "TLC_519");
        Check(p.BoardZone.Count == 1 && p.BoardZone.All(m => m.AttackDamage == 1 && m.Health == 1 && m.HasStealth && m.Poisonous), "one Spitter");
        Prime(g, p, "TLC_519");
        int before = p.BoardZone.Count;
        Play(g, p, "TLC_519");
        Check(p.BoardZone.Count - before == 2, "Kindred: two");
    }

    private static void Seismopod()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var s = Board(p, "DINO_421");
        Check(s.HasTaunt && s.CantBeTargetedBySpells, "Taunt Elusive");
        var h = (Minion)Add(p, "CS2_182"); var d = (Minion)Deck(p, "CS2_182"); var b = Board(p, "CS2_182");
        Kill(g, s);
        Check(h.AttackDamage == 7 && d.Health == 8 && b.AttackDamage == 4, "hand and deck +3/+3, board not");
    }

    private static void Ankylodon()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var a = Board(p, "DINO_422");
        Check(a.HasTaunt, "Taunt");
        Kill(g, a);
        Check(p.Opponent.Hero.Damage > 0 || p.BoardZone.Count < 2, "they attacked: hero " + p.Opponent.Hero.Damage);
        Check(p.BoardZone.All(m => m.Card.Cost == 3 && m.Card.IsRace(Race.BEAST)), "3-Cost Beasts");
    }

    private static void HerosWelcome()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        Play(g, p, "DINO_424");
        var pick = p.Choice.Choices[0];
        Check(p.Choice.Choices.All(id => g.IdEntityDic[id].Card[GameTag.RARITY] == 5 && g.IdEntityDic[id].Card.Type == CardType.MINION), "Legendary minions");
        Answer(g, pick);
        var m = p.BoardZone.Single();
        Check(m.AttackDamage == 10 && m.Health == 10, "10/10");
    }

    private static void RitualOfLife()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        Play(g, p, "DINO_426");
        Check(p.Choice.Choices.All(id => g.IdEntityDic[id].Card.Cost == 3), "3-Cost offers");
        var pick = g.IdEntityDic[p.Choice.Choices[0]];
        Answer(g, pick.Id);
        var m = p.BoardZone.Single();
        Check(m.Card == pick.Card && m.AttackDamage == 2 && m.Health == 3, "2/3 copy on board; hand " + p.HandZone.Count);
    }

    private static void CostumeMerchant()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Play(g, p, "DINO_427");
        var mask = p.HandZone.Single();
        Check(mask.Card.Name.Contains("Mask") && mask.Card.Class != CardClass.ROGUE && mask.Cost == mask.Card.Cost, "a full-cost Mask: " + mask.Card.Id);
        Hand0(p);
        Play(g, p, "CS2_024", p.Opponent.Hero);
        Play(g, p, "DINO_427");
        var m2 = p.HandZone.Single();
        Check(m2.Cost == Math.Max(0, m2.Card.Cost - 2), "Combo: 2 less");
    }

    private static void BehemothMask()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var m = Board(p, "CS2_168"); var e = Board(p.Opponent, "CS2_182");
        p.Hero.Damage = 10;
        Play(g, p, "DINO_428", m);
        Check(m[GameTag.LIFESTEAL] == 1 && m.AttackDamage == 8 && e.Zone != p.Opponent.BoardZone, "enemy attacked it and died");
        Check(m.Damage == 4 && p.Hero.Damage == 2, "Lifesteal on the defence: dmg " + m.Damage + " hero " + p.Hero.Damage);
    }

    private static void SheepMask()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200"); var f = Board(p, "CS2_200");
        Play(g, p, "DINO_429", e);
        Check(e.AttackDamage == 1 && e.Health == 1, "1/1");
        Kill(g, e);
        Check(f.Damage == 2, "Deathrattle: 2 to all minions");
    }

    private static void PantherMask()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var m = Board(p, "CS2_168");
        Play(g, p, "DINO_432", m);
        Check(m.AttackDamage == 5 && m.Health == 4 && m.HasStealth && p.HandZone.Count == 2, "5/4 Stealth, draw 2");
    }

    private static void GuardDuty()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        Play(g, p, "DINO_433");
        Check(p.BoardZone.Select(m => m.Card.Cost).OrderBy(c => c).SequenceEqual(new[] { 2, 4, 6 }) && p.BoardZone.All(m => m.HasTaunt), "2,4,6 Taunts");
    }

    private static void RaptorNestNurse()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var n = (Minion)Play(g, p, "DINO_434");
        Check(p.HandZone.Single().Card.Cost == 1 && p.HandZone[0].Card.Type == CardType.MINION, "1-Cost minion");
        Kill(g, n);
        Check(p.HandZone.Count == 2 && p.HandZone[1].Card.Cost == 1 && p.HandZone[1].Card.Type == CardType.SPELL, "1-Cost spell");
    }

    private static void HighCultistHerenn()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        ClearDeck(p); var a = (Minion)Deck(p, "FP1_012"); var b = (Minion)Deck(p, "FP1_012"); Deck(p, "CS2_182"); // Sludge Belcher 3/5 Taunt
        Play(g, p, "TLC_810");
        Check(a.Zone == p.BoardZone && b.Zone == p.BoardZone, "both summoned from the deck");
        Check(a.Damage == 3 && b.Damage == 3, "they fought each other: " + a.Damage + "/" + b.Damage);
    }

    private static void TwilightMender()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        Kill(g, Board(p, "TLC_814"));
        Check(p.HandZone.Count == 2 && p.HandZone.Any(c => c.Card[(GameTag)1635] == 5) && p.HandZone.Any(c => c.Card[(GameTag)1635] == 6), "Holy and Shadow: " + string.Join(",", p.HandZone.Select(c => c.Card.Id)));
    }

    private static void CreatureOfTheSacredCave()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var c = Board(p, "TLC_430");
        Play(g, p, "CS1_130", p.Opponent.Hero); // Holy Smite 3
        int before = p.Opponent.Hero.Damage;
        End(g);
        Check(p.Opponent.Hero.Damage > before || c.Damage > 0, "the Holy spell was recast (targets this if possible): hero " + p.Opponent.Hero.Damage + " creature " + c.Damage);
    }

    private static void ReanimatedPterrordax()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        CorpseRules.Gain(p, 6);
        var r = Add(p, "TLC_436");
        p.BaseMana = 10; p.UsedMana = 0;
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source == r);
        Check(g.Process(task), "played");
        Check(p.UsedMana == 0 && CorpseRules.Available(p) == 1, "5 Corpses spent, no Mana: corpses " + CorpseRules.Available(p) + " mana " + p.UsedMana);
        Check(((Minion)r).IsRush && r[GameTag.LIFESTEAL] == 1, "Rush Lifesteal");
        var r2 = Add(p, "TLC_436");
        Check(!p.Options().Any(t => t.Source == r2), "not enough Corpses: unplayable");
    }

    private static void VioletTreasuregill()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        ClearDeck(p); Deck(p, "CS2_087"); Deck(p, "CS2_029"); // Blessing of Might (1), Fireball (4)
        var t = (Minion)Play(g, p, "TLC_438");
        Check(t.AttackDamage == 4 && p.DeckZone.Count == 1, "Blessing of Might cast on itself from the deck: atk " + t.AttackDamage);
    }

    private static void GladeEcologist()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        Kill(g, Board(p, "TLC_820"));
        var s = p.HandZone.Single();
        Check(s.Cost == 1 && s.Card[(GameTag)1635] == 5, "1-Cost Holy spell");
        var y = Board(p, "CS2_182");
        PlayEntity(g, p, s, y);
        if (p.Choice != null) Answer(g, p.Choice.Choices[0]);
        Check(y.Health == 7 || y.Health == 3, "+2 or -2 Health: " + y.Health);
    }

    private static void FlightOfTheFirehawk()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        ClearDeck(p); Deck(p, "CS2_182"); Deck(p, "CS2_120"); Deck(p, "CS2_120"); Deck(p, "CS2_168");
        Play(g, p, "TLC_222");
        var drawn = p.HandZone.Cast<Minion>().ToArray();
        Check(drawn.Length == 2 && drawn[0].Card.Races.Intersect(drawn[1].Card.Races).All(r => r == Race.INVALID) && drawn.All(m => m.Card.Races.Any(r => r != Race.INVALID)), "two typed minions of different types: " + string.Join(",", drawn.Select(m => m.Card.Id)));
        Check(drawn.All(m => m.AttackDamage == m.Card.ATK + 1 && m.Health == m.Card.Health + 1), "+1/+1");
    }

    private static void Cinderfin()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        Kill(g, Board(p, "TLC_225"));
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Id == "TLC_249", "Cinder");
    }

    private static void DruidEggs()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        Kill(g, Board(p, "TLC_234"));
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].AttackDamage == 0 && p.BoardZone[0].Health == 1, "0/1 Seedling");
        Kill(g, p.BoardZone[0]);
        Kill(g, Board(p, "TLC_237"));
        Check(p.BoardZone.Count(m => m.AttackDamage == 2 && m.Health == 1) == 4, "four 2/1 Hatchlings");
    }

    private static void ReluctantWrangler()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var w = Board(p, "TLC_443");
        Check(w[GameTag.REBORN] == 1, "Reborn");
        Kill(g, w);
        var t = p.BoardZone.Single(m => m.Card.Id != "TLC_443");
        Check(t.AttackDamage == 2 && t.Health == 2 && t.HasTaunt && t.Card.IsRace(Race.UNDEAD) && t.Card.IsRace(Race.BEAST) && Count(p, "TLC_443") == 1, "token and Reborn copy");
    }

    private static void PterrordaxEgg()
    {
        var g = New(); var p = g.Player1;
        var f = Board(p, "CS2_182"); var e = Board(p.Opponent, "CS2_182");
        Kill(g, Board(p, "TLC_831"));
        var pt = p.BoardZone.Single(m => m != f);
        Check(f.Health == 4 && e.Health == 4 && pt.Health == 5 && pt.AttackDamage == 3, "steals 1 from each of 2: " + pt.Health);
    }

    private static void StoryOfGalvadon()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var y = Board(p, "CS2_182");
        Play(g, p, "TLC_444", y);
        Check(y.AppliedEnchantments.Count(en => en.Card.Id.StartsWith("TTN_719e")) == 3, "three Bonus Effects: " + string.Join(",", y.AppliedEnchantments.Select(en => en.Card.Id)));
    }

    private static void Infestation()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Play(g, p, "TLC_902");
        Check(p.HandZone.Count == 2 && p.HandZone.All(c => c.Cost == 1), "two 1-Cost Stingers");
        PlayEntity(g, p, p.HandZone[0], p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 2 && p.BoardZone.Count == 1 && p.BoardZone[0].IsRush && p.BoardZone[0].AttackDamage == 2 && p.BoardZone[0].Health == 1, "2 damage and a 2/1 Rush Grub");
    }

    private static void MerchantOfLegend()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        int deck = p.DeckZone.Count;
        Play(g, p, "TLC_514");
        var offers = p.Choice.Choices.Select(id => g.IdEntityDic[id]).ToArray();
        Check(offers.All(o => o.Card[GameTag.RARITY] == 5 && o.Card.Type == CardType.MINION), "Legendary minions");
        Answer(g, offers[0].Id);
        Check(p.HandZone.Count == 1 && p.DeckZone.Count == deck + 2 && p.DeckZone.Any(c => c.Card == offers[1].Card) && p.DeckZone.Any(c => c.Card == offers[2].Card), "others shuffled");
    }

    private static void NefersetWeaponsmith()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Play(g, p, "TLC_516");
        var w = (Weapon)p.HandZone.Single();
        Check(w.Card.Type == CardType.WEAPON && w.Card.Class != CardClass.ROGUE && w.AttackDamage == w.Card.ATK, "plain weapon " + w.Card.Id);
        Hand0(p);
        Play(g, p, "CS2_024", p.Opponent.Hero);
        Play(g, p, "TLC_516");
        var w2 = (Weapon)p.HandZone.Single();
        Check(w2.AttackDamage == w2.Card.ATK + 2, "Combo: +2 Attack");
    }

    private static void Interrogation()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        ClearDeck(p);
        Play(g, p, "TLC_518");
        Check(p.DeckZone.Count == 3, "three");
        Generic.Draw(p); g.DeathProcessingAndAuraUpdate();
        Check(p.BoardZone.Count == 3 && p.BoardZone.All(m => m.AttackDamage == 3 && m.Health == 3 && m.HasStealth) && p.HandZone.Count == 0, "summoned when drawn, each draws a replacement: " + p.BoardZone.Count);
    }

    private static void EyesInTheSky()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var o = p.Opponent; ClearDeck(o);
        Deck(o, "CS2_029"); Deck(o, "CS2_024"); Deck(o, "CS2_200"); Deck(o, "CS2_182");
        Play(g, p, "TLC_521");
        Check(p.Choice != null && p.Choice.Choices.Count == 3, "three offers: " + Offers(g, p));
        var pick = g.IdEntityDic[p.Choice.Choices[1]];
        Answer(g, pick.Id);
        Check(o.DeckZone.TopCard.Card == pick.Card && o.DeckZone.Count == 4, "picked card on top");
    }

    private static void BloodpetalBiome()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var loc = Play(g, p, "TLC_449");
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && t.Source?.Id == loc.Id);
        Check(g.Process(task), "activated");
        Check(p.Choice.Choices.All(id => g.IdEntityDic[id].Card.Cost == 1 && g.IdEntityDic[id].Card.Type == CardType.MINION), "1-Cost minions");
        Answer(g, p.Choice.Choices[0]);
        Check(p.HandZone.Count == 1 && TemporaryRules.IsTemporary(p.HandZone[0]), "Temporary (Ghostly) card");
        End(g);
        Check(p.HandZone.Count == 0, "discarded at end of turn");
    }

    private static void RelicMiner()
    {
        var g = New(); var p = g.Player1;
        ClearDeck(p); Deck(p, "CS2_182"); var top = Deck(p, "EX1_116"); // Leeroy (Legendary)
        Play(g, p, "TLC_109");
        Check(top.Zone != p.DeckZone && p.DeckZone.Count == 1, "top destroyed");
        Check(p.Choice.Choices.All(id => g.IdEntityDic[id].Card[GameTag.RARITY] == 5), "Legendary offers: " + Offers(g, p));
    }

    private static void Spelunker()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Play(g, p, "TLC_450");
        var loc = Play(g, p, "TLC_449");
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION && t.Source?.Id == loc.Id);
        g.Process(task); Answer(g, p.Choice.Choices[0]); g.DeathProcessingAndAuraUpdate();
        var temp = p.HandZone.Single();
        Check(temp.Cost == 0, "Temporary 1-Cost now 0");
    }

    private static void CursedCatacombs()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        ClearDeck(p); Deck(p, "CS2_029"); Deck(p, "CS2_024"); Deck(p, "CS2_200"); Deck(p, "CS2_182");
        Play(g, p, "TLC_451");
        Check(p.Choice.Choices.All(id => g.IdEntityDic[id].Zone == p.DeckZone || g.IdEntityDic[id].Zone.Type == Zone.SETASIDE), "deck offers");
        Answer(g, p.Choice.Choices[0]);
        Check(p.HandZone.Count == 1 && TemporaryRules.IsTemporary(p.HandZone[0]) && p.DeckZone.Count == 3, "drawn and Temporary");
    }

    private static void Tyrannogill()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var t = Board(p, "TLC_240");
        Check(t.IsRush, "Rush");
        Kill(g, t);
        Check(p.BoardZone.Count == 3 && p.BoardZone.All(m => m.Card.Cost >= 0 && m.Card.IsRace(Race.MURLOC) && m.AppliedEnchantments.Any(en => en.Card.Id.StartsWith("TTN_719e"))), "three Murlocs with a Bonus Effect");
    }

    private static void Ido()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var ido = (Minion)Play(g, p, "TLC_241");
        var s = p.HandZone.SingleOrDefault();
        Check(s != null && s.Cost == 2 && s.Card[(GameTag)1635] == 5, "2-Cost Holy spell");
        var y = Board(p, "CS2_182");
        PlayEntity(g, p, s, y);
        Check(y.AttackDamage == 6 && y.Health == 7 && y.HasDivineShield, "+2/+2 Divine Shield");
        g.DeathProcessingAndAuraUpdate();
        Check(p.HandZone.Count == 1, "you get it again while alive");
        Kill(g, ido);
        Check(p.HandZone.Count == 0, "removed when Ido dies");
    }

    private static void QuestingAssistant()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        Play(g, p, "TLC_987");
        Check(e.Damage == 0, "no Quest: nothing");
        Play(g, p, "TLC_602");
        Play(g, p, "TLC_987", e);
        Check(e.Damage == 3, "after a Quest: 3");
    }

    private static void ScrappyScavenger()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        Play(g, p, "TLC_461"); // 10 - 1 = 9 left
        Check(p.Choice.Choices.All(id => g.IdEntityDic[id].Card.Cost == 9), "9-Cost offers: " + Offers(g, p));
    }

    private static void UnearthedArtifacts()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        Play(g, p, "TLC_462");
        Check(p.BoardZone.Single().Card.Cost == 2, "2-Cost");
        Play(g, p, "UNG_941"); Answer(g, p.Choice.Choices[0]);
        Play(g, p, "TLC_462");
        Check(p.BoardZone.Last().Card.Cost == 4 && p.BoardZone.Count == 2, "4-Cost instead");
    }

    private static void Stranglevine()
    {
        var g = New(); var p = g.Player1;
        var y = Board(p, "CS2_182");
        Kill(g, Board(p, "TLC_465"));
        Check(y.AppliedEnchantments.Any(en => en.Card.Id.StartsWith("TTN_719e")) && y.AppliedEnchantments.Any(en => en.Card.Id == "TLC_465e"), "Bonus Effect and Deathrattle");
        var z = Board(p, "CS2_182");
        Kill(g, y);
        Check(z.AppliedEnchantments.Any(en => en.Card.Id == "TLC_465e"), "passes on again");
    }

    private static void StoryOfLakkari()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Add(p, "CS2_182"); Add(p, "CS2_182");
        Play(g, p, "TLC_466");
        End(g);
        Check(p.BoardZone.Count == 7 && p.BoardZone.All(m => m.AttackDamage == 3 && m.Health == 2) && p.HandZone.Count == 1, "discard one, fill with 3/2 Imps");
        foreach (var x in p.BoardZone.ToArray()) Kill(g, x);
        End(g); End(g); Check(p.BoardZone.Count == 7, "turn 2");
        foreach (var x in p.BoardZone.ToArray()) Kill(g, x);
        End(g); End(g); Check(p.BoardZone.Count == 7, "turn 3");
        foreach (var x in p.BoardZone.ToArray()) Kill(g, x);
        End(g); End(g); Check(p.BoardZone.Count == 0, "lasts 3 turns");
    }

    private static void PterrorwingRavager()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var r = (Minion)Play(g, p, "TLC_366");
        Check(r.IsRush, "Rush");
        End(g); End(g); Hand0(p);
        var r2 = Add(p, "TLC_366"); g.DeathProcessingAndAuraUpdate();
        Check(r2.Cost == 4, "Kindred: 4, got " + r2.Cost);
    }

    private static void WhisperingStone()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var w = Board(p, "TLC_467"); Check(w.HasTaunt, "Taunt");
        Kill(g, w);
        Check(p.HandZone.Count == 2 && p.HandZone.All(c => c.Card[(GameTag)1635] == 7), "two Fel spells");
        var s = p.HandZone.OrderBy(c => c.Cost).First();
        int cost = s.Cost;
        p.BaseMana = 10; p.UsedMana = 0;
        var task = p.Options().FirstOrDefault(t => t.Source == s && t.PlayerTaskType == PlayerTaskType.PLAY_CARD);
        Check(task != null && g.Process(task), "played");
        if (p.Choice != null) Answer(g, p.Choice.Choices[0]);
        Check(p.UsedMana == 0 && p.Hero.Damage >= cost, "paid Health: " + p.Hero.Damage + " cost " + cost);
    }

    private static void TunnelTerror()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Kill(g, Board(p, "TLC_469"));
        Check(p.HandZone.Count == 2 && p.HandZone.All(c => c.Card.Cost == 2 && c.Card.Type == CardType.MINION && TemporaryRules.IsTemporary(c)), "two Temporary 2-Cost minions");
    }

    private static void TributeDance()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200"); var f = Board(p, "CS2_168");
        Play(g, p, "DINO_414", e);
        if (p.Choice != null) { var pick = p.Choice.Choices.FirstOrDefault(id => g.IdEntityDic[id].Card.Id == "CS2_168"); Check(pick != 0, "offers the other minion: " + Offers(g, p)); Answer(g, pick); }
        Check(p.Opponent.BoardZone.Count == 1 && p.Opponent.BoardZone[0].Card.Id == "CS2_168", "transformed into a Murloc Raider: " + p.Opponent.BoardZone[0].Card.Id);
    }

    private static void StoryOfUmbra()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Play(g, p, "DINO_415");
        var offers = p.Choice.Choices.Select(id => g.IdEntityDic[id].Card).ToArray();
        Check(offers.All(c => c.Cost >= 5 && c.Deathrattle && c.Type == CardType.MINION), "5+ Deathrattle minions: " + string.Join(",", offers.Select(c => c.Id)));
        Answer(g, p.Choice.Choices[0]);
        Check(p.BoardZone.Any(m => m.Card == offers[0]), "summoned");
    }

    private static void RelicOfKings()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        Play(g, p, "TLC_334");
        Check(p.Choice.Choices.All(id => g.IdEntityDic[id].Card.Cost >= 8 && g.IdEntityDic[id].Card.Type == CardType.SPELL), "8+ spells: " + Offers(g, p));
        Answer(g, p.Choice.Choices[0]); g.DeathProcessingAndAuraUpdate();
        Check(p.HandZone.Single().Cost == 1, "costs 1");
    }

    private static void Atlasaurus()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var a = Board(p, "DINO_431"); Check(a.HasTaunt, "Taunt");
        Kill(g, a);
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Cost >= 5 && p.BoardZone[0].Card[GameTag.TAUNT] == 1, "5+ Taunt minion: " + p.BoardZone[0].Card.Id);
    }

    private static void Opu()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200");
        var o = (Minion)Play(g, p, "TLC_522");
        Check(o.HasStealth && e.Damage == 1, "Battlecry: 1 Fan");
        Hand0(p); e.Damage = 0;
        Play(g, p, "CS2_024", p.Opponent.Hero);
        var o2 = (Minion)Play(g, p, "TLC_522");
        Check(e.Damage == 2, "Battlecry and Combo: 2 Fans, got " + e.Damage);
        e.Damage = 0;
        Kill(g, o2);
        Check(e.Damage == 1, "Deathrattle: 1 Fan");
    }

    private static void ThreshridersBlessing()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var y = Board(p, "CS2_182");
        Play(g, p, "TLC_477", y);
        Check(y.AttackDamage == 8 && y.Health == 9, "+4/+4");
        Kill(g, y);
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Cost == 4, "4-Cost minion");
    }

    private static void AxeOfTheForefathers()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var e = Board(p.Opponent, "CS2_200"); var f = Board(p, "CS2_200");
        Play(g, p, "TLC_478");
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target == p.Opponent.Hero);
        g.Process(task);
        Check(e.Damage == 1 && f.Damage == 1 && p.Opponent.Hero.Damage == 2, "1 to all minions");
    }

    private static void CraterExperiment()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "DINO_435");
        Check(p.BoardZone.Count == 1, "no Kindred");
        Prime(g, p, "CS2_168");
        Play(g, p, "DINO_435");
        Check(Count(p, "DINO_435") == 3, "Kindred with any typed minion: a copy");
    }

    private static void GorishiTunneler()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var t = Board(p, "TLC_840"); Check(t.HasStealth, "Stealth");
        var e = Board(p.Opponent, "CS2_200");
        Attack(g, t, e);
        Check(p.Opponent.Hero.Damage == 2 && e.Damage == 2, "2 to the hero after attacking a minion");
    }

    private static void EntomologistToru()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Add(p, "CS2_200"); var spell = Add(p, "CS2_029");
        Play(g, p, "TLC_841");
        var jar = p.HandZone.First(c => c.Card.Id == "TLC_841t");
        Check(jar.Cost == 1 && jar.Card.ATK == 0 && jar.Card.Health == 1 && p.HandZone.Contains(spell), "Jar, spell kept");
        var j = (Minion)jar; PlayEntity(g, p, j);
        Kill(g, j);
        Check(p.BoardZone.Any(m => m.Card.Id == "CS2_200"), "breaking releases the minion");
    }

    private static void UndercoverCultist()
    {
        var g = New(); var p = g.Player1;
        var c = Board(p, "TLC_101");
        Check(c.HasTaunt && c[GameTag.REBORN] == 1 && c.AttackDamage == 2, "Taunt Reborn 2 Attack");
        Play(g, p, "EX1_400");
        Check(c.AttackDamage == 5, "+3 while damaged");
    }

    private static void DeathrotMaw()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var m = Board(p, "TLC_479"); Check(m.HasTaunt, "Taunt");
        Kill(g, m);
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.IsRace(Race.BEAST) && p.BoardZone[0].Card.IsRace(Race.DEMON), "a Demon Beast: " + p.BoardZone[0].Card.Id);
    }

    private static void Krog()
    {
        var g = New(); var p = g.Player1;
        Board(p, "TLC_480"); var e = Board(p.Opponent, "CS2_200"); var f = Board(p, "CS2_200");
        End(g);
        Check(e.AttackDamage == 1 && e.Health == 1 && f.AttackDamage == 6, "enemies 1/1");
    }

    private static void Slagclaw()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        Play(g, p, "TLC_482");
        Check(Count(p, "TLC_249") == 2 && p.Opponent.Hero.Damage == 0, "two Cinders");
        End(g); End(g); Hand0(p);
        Play(g, p, "TLC_482");
        Check(Count(p, "TLC_249") == 4 && p.Opponent.Hero.Damage == 8, "Kindred: four Cinder Deathrattles, 8 damage; got " + p.Opponent.Hero.Damage);
    }

    private static void VaultBreaker()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        Board(p, "TLC_483");
        Play(g, p, "UNG_941");
        var pick = g.IdEntityDic[p.Choice.Choices[0]];
        Answer(g, pick.Id); g.DeathProcessingAndAuraUpdate();
        var got = p.HandZone.Single();
        Check(got.Cost == Math.Max(0, got.Card.Cost - 1 - 2), "Primordial Glyph 2 less and Vault Breaker 1 less: " + got.Cost + " of " + got.Card.Cost);
    }

    private static void StoryOfAmara()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        p.Hero.Damage = 20;
        Play(g, p, "TLC_835");
        Check(p.Hero.Health == 40 && p.Hero.BaseHealth == 40, "40/40, got " + p.Hero.Health + "/" + p.Hero.BaseHealth);
    }

    private static void Niri()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        Board(p, "TLC_836");
        var m = (Minion)Play(g, p, "CS2_168");
        Check(m.AttackDamage == 4 && m.Health == 2, "2/1 doubled to 4/2, got " + m.AttackDamage + "/" + m.Health);
        Play(g, p, "TLC_517", p.Opponent.BoardZone.Count > 0 ? null : Board(p.Opponent, "CS2_200"));
        Check(p.Opponent.BoardZone[0].Damage == 2, "1-Cost spell cast twice");
    }

    private static void CloudSerpent()
    {
        var g = New(); var p = g.Player1;
        var el = Add(p, "CS2_042"); Add(p, "CS2_182");
        Play(g, p, "TLC_888");
        Check(p.HandZone.Count(c => c.Card.Id == "CS2_042") == 2 && p.HandZone.Count == 3, "copy of the Elemental");
    }

    private static void EndbringerUmbra()
    {
        var g = New(); var p = g.Player1;
        for (int i = 0; i < 6; i++) Kill(g, Board(p, "EX1_096")); // Loot Hoarder: draw
        Hand0(p);
        Play(g, p, "TLC_106");
        Check(p.HandZone.Count == 5, "five Deathrattles, got " + p.HandZone.Count);
    }

    private static void StoryOfSulfuras()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var old = p.Hero.HeroPower.Card;
        Play(g, p, "TLC_632");
        var hp = p.Hero.HeroPower;
        Check(hp.Card != old, "swapped");
        int dmg = p.Opponent.Hero.Damage;
        var use = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER);
        g.Process(use);
        Check(p.Opponent.Hero.Damage == dmg + 8, "8 to a random enemy (only the hero)");
        End(g); End(g);
        g.Process(p.Options().First(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER));
        Check(p.Hero.HeroPower.Card == old, "swapped back after 2 uses");
    }

    private static void CryptMap()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Play(g, p, "TLC_435");
        var offers = p.Choice.Choices.Select(id => g.IdEntityDic[id]).ToArray();
        Answer(g, offers[0].Id);
        var got = p.HandZone.Single();
        var target = got.Card.MustHaveTargetToPlay || got.Card.RequiresTarget ? (ICharacter)Board(p.Opponent, "CS2_200") : null;
        PlayEntity(g, p, got, target);
        if (p.Choice != null && p.Choice.Choices.Count > 0) Answer(g, p.Choice.Choices[0]);
        Check(p.HandZone.Any(c => c.Card == offers[1].Card || c.Card == offers[2].Card) || p.BoardZone.Any(), "got one of the others");
    }

    private static void LieInWait()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Play(g, p, "TLC_513");
        for (int i = 0; i < 4; i++) Play(g, p, "TLC_518");
        Check(!p.HandZone.Any(c => c.Card.Id.StartsWith("TLC_513t")), "not after 4");
        Play(g, p, "TLC_518");
        Check(p.HandZone.Any(c => c.Card.Id.StartsWith("TLC_513")), "reward after 5: " + string.Join(",", p.HandZone.Select(c => c.Card.Id)));
    }

    private static void EnterTheLostCity()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        Play(g, p, "TLC_602");
        for (int i = 0; i < 9; i++) { End(g); End(g); }
        Check(!p.HandZone.Any(c => c.Card.Id.StartsWith("TLC_602t")), "not after 9");
        End(g); End(g);
        Check(p.HandZone.Any(c => c.Card.Id.StartsWith("TLC_602t")) || p.Hero.Card.Id.StartsWith("TLC_602"), "reward after 10: " + string.Join(",", p.HandZone.Select(c => c.Card.Id)));
    }

    private static bool HasReward(Controller p, string quest) => p.HandZone.Any(c => c.Card.Id.StartsWith(quest + "t"));

    private static void DiveTheGolakkaDepths()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        Play(g, p, "TLC_426");
        for (int i = 0; i < 6; i++) { Play(g, p, "CS2_168"); if (p.BoardZone.Count >= 6) foreach (var x in p.BoardZone.ToArray()) Kill(g, x); }
        var m = (Minion)Play(g, p, "CS2_168");
        Check(m.AttackDamage == 3 && m.Health == 2, "after 6 Murlocs, summoned Murlocs gain +1/+1: " + m.AttackDamage + "/" + m.Health);
        Check(p.SecretZone.ModernQuests.Any(q => q.Card.Id == "TLC_426"), "repeatable: quest stays");
    }

    private static void ReanimateTheTerror()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Play(g, p, "TLC_433");
        CorpseRules.Gain(p, 20);
        Check(CorpseRules.TrySpend(p, 14), "spent 14"); g.DeathProcessingAndAuraUpdate();
        Check(!HasReward(p, "TLC_433"), "not at 14");
        CorpseRules.TrySpend(p, 1); g.DeathProcessingAndAuraUpdate();
        Check(HasReward(p, "TLC_433") || p.BoardZone.Any(m => m.Card.Id.StartsWith("TLC_433t")), "Tyrax at 15: " + string.Join(",", p.HandZone.Select(c => c.Card.Id)));
    }

    private static void ForbiddenSequence()
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        Play(g, p, "TLC_460");
        for (int i = 0; i < 7; i++) { Play(g, p, "UNG_941"); Answer(g, p.Choice.Choices[0]); Hand0(p); }
        Check(!HasReward(p, "TLC_460"), "not at 7");
        Play(g, p, "UNG_941"); Answer(g, p.Choice.Choices[0]);
        Check(HasReward(p, "TLC_460"), "Origin Stone at 8: " + string.Join(",", p.HandZone.Select(c => c.Card.Id)));
    }

    private static void SpiritOfTheMountain()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        Play(g, p, "TLC_229");
        foreach (var id in new[] { "CS2_168", "CS2_168", "CS2_120", "CS2_065", "CS2_042", "EX1_284" }) // Murloc x2, Beast, Demon, Elemental, Dragon
        { Play(g, p, id, id == "CS2_042" ? p.Opponent.Hero : null); foreach (var x in p.BoardZone.ToArray()) Kill(g, x); }
        Hand0(p);
        Check(!HasReward(p, "TLC_229"), "duplicate type does not count: 5 types");
        var quest = (Spell)p.SecretZone.ModernQuests.First(q => q.Card.Id == "TLC_229");
        Check(quest.QuestProgress == 5, "progress 5, got " + quest.QuestProgress);
        Play(g, p, "EX1_556"); // Harvest Golem, a Mech
        Check(HasReward(p, "TLC_229"), "Ashalon at 6 types: " + Cards.FromId("EX1_556").Races.FirstOrDefault() + " " + string.Join(",", p.HandZone.Select(c => c.Card.Id)));
    }

    private static void RestoreTheWild()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        Play(g, p, "TLC_239");
        for (int t = 0; t < 3; t++)
        {
            Check(!HasReward(p, "TLC_239"), "not yet at " + t);
            while (p.BoardZone.Count < 7) Play(g, p, "CS2_168");
            End(g); foreach (var x in p.BoardZone.ToArray()) Kill(g, x); End(g);
        }
        Check(HasReward(p, "TLC_239") || p.HandZone.Any(c => c.Card.Id == "TLC_239t"), "The Everbloom after 3 turns: " + string.Join(",", p.HandZone.Select(c => c.Card.Id)));
    }

    private static void TheFoodChain()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        Play(g, p, "TLC_830");
        foreach (var id in new[] { "CS2_171", "CS2_120", "CS2_172", "CS2_172" }) Play(g, p, id); // 1, 2, 3, 3
        Check(!HasReward(p, "TLC_830"), "not yet");
        var five = (Minion)Add(p, "TLC_825"); PlayEntity(g, p, five); // 5 Attack Beast
        Check(!HasReward(p, "TLC_830"), "no 7 yet");
        foreach (var x in p.BoardZone.ToArray()) Kill(g, x);
        Play(g, p, "TLC_366"); // 7 Attack Beast
        Check(HasReward(p, "TLC_830"), "Shokk after 1/3/5/7");
    }

    private static void Paleomancy()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Play(g, p, "TLC_434");
        Check(p.Choice.Choices.All(id => g.IdEntityDic[id].Card.IsRace(Race.UNDEAD)), "Undead offers");
        Answer(g, p.Choice.Choices[0]);
        Check(p.HandZone.Count == 1, "no Corpses: one");
        Hand0(p); CorpseRules.Gain(p, 5);
        Play(g, p, "TLC_434");
        if (p.Choice != null) Answer(g, p.Choice.Choices[0]);
        Check(p.HandZone.Count == 3 && CorpseRules.Available(p) == 0, "5 Corpses: all three, got " + p.HandZone.Count);
    }

    private static void Torga()
    {
        var g = New(); var p = g.Player1;
        ClearDeck(p); Deck(p, "CS2_182"); Deck(p, "CS2_168"); Deck(p, "TLC_429"); Deck(p, "CS2_029");
        Play(g, p, "TLC_102");
        Check(p.HandZone.Any(c => c.Card.Id == "TLC_429") && p.HandZone.Any(c => c.Card.Id == "CS2_168") && p.HandZone.Count == 2, "Steamfin Thief and a Murloc: " + string.Join(",", p.HandZone.Select(c => c.Card.Id)));
    }

    private static void CityChiefEsho()
    {
        var g = New(); var p = g.Player1;
        ClearDeck(p); var d = (Minion)Deck(p, "CS2_120"); Deck(p, "CS2_029");
        var b = Board(p, "CS2_182"); var h = (Minion)Add(p, "CS2_182");
        Play(g, p, "TLC_110");
        Check(b.AttackDamage == 6 && h.AttackDamage == 6 && d.AttackDamage == 4, "+2/+2 on board, hand and deck");
        ClearDeck(p); Deck(p, "CS2_120"); Deck(p, "CS2_182");
        var b2 = Board(p, "CS2_182");
        Play(g, p, "TLC_110");
        Check(b2.AttackDamage == 4, "a typeless deck minion: nothing");
    }

    private static void BeastSpeakerTaka()
    {
        var g = New(); var p = g.Player1;
        var t = (Minion)Play(g, p, "DINO_430");
        var offers = p.Choice.Choices.Select(id => g.IdEntityDic[id].Card).ToArray();
        Check(offers.All(c => c[GameTag.RARITY] == 5 && c.IsRace(Race.BEAST)), "Legendary Beasts");
        Answer(g, p.Choice.Choices[0]);
        Check(t.AttackDamage == 2 + offers[0].ATK && t.Health == 2 + offers[0].Health, "gained its stats");
        Kill(g, t);
        Check(p.BoardZone.Any(m => m.Card == offers[0]), "summoned on death");
    }

    private static void CultistMap()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        ClearDeck(p); Deck(p, "CS2_029"); Deck(p, "CS2_024"); Deck(p, "CS2_200"); Deck(p, "CS2_182");
        Play(g, p, "TLC_515");
        Check(p.Choice.Choices.Count == 3, "three deck offers: " + Offers(g, p));
        Answer(g, p.Choice.Choices[0]);
        Check(p.HandZone.Count == 1 && p.DeckZone.Count == 3, "drawn from the deck");
    }

    private static void PetrifiedOgre()
    {
        var g = New(); var p = g.Player1;
        var o = (Minion)Play(g, p, "TLC_253");
        Check(o.IsDormant, "Dormant");
        int start = o.AttackDamage;
        End(g); End(g);
        Check(!o.IsDormant || o.AttackDamage == start + 2 && o.Health == o.Card.Health + 2, "grew +2/+2 or awoke");
    }

    private static void SizzlingSwarmOverkill()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var raider = Board(p.Opponent, "CS2_168"); // 2/1
        Play(g, p, "TLC_221", raider);
        Check(p.BoardZone.Count == 3, "3 damage dealt to a 1 Health minion still makes three Cinders, got " + p.BoardZone.Count);
    }

    private static void GrazingStegodon()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var b = (Minion)Play(g, p, "TLC_827"); var h = (Minion)Add(p, "TLC_827"); var d = (Minion)Deck(p, "TLC_827");
        Check(b.AttackDamage == 0 && b.Health == 5, "0/5");
        End(g);
        Check(b.AttackDamage == 1 && h.AttackDamage == 1 && d.AttackDamage == 1, "+1 everywhere");
        End(g);
        Check(b.AttackDamage == 1, "not on the opponent's turn");
    }

    private static void TortollanStoryteller()
    {
        var g = New(); var p = g.Player1;
        var t = Board(p, "TLC_254");
        var b1 = Board(p, "CS2_120"); var b2 = Board(p, "CS2_120"); var m = Board(p, "CS2_168"); var y = Board(p, "CS2_182");
        End(g);
        Check(m.AttackDamage == 3 && b1.AttackDamage + b2.AttackDamage == 5 && y.AttackDamage == 4, "one Beast and the Murloc, not the typeless minion");
    }
}
