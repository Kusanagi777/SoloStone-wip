using System.Text.RegularExpressions;

// Source check for the "a card and its reprint are one card" rule (#225), like UntouchableBoardSourceCheck. Every rule path under
// engine/SabberStoneCore/src that asks "the same card?" uses Card.Identity / Card.IsSameCardAs / CardIdentity.Comparer. This check
// fails on a raw card comparison: `Card.Id`/`Card.AssetId` compared with a non-literal, GroupBy on a card id or dbf, Select(card).Distinct(),
// Select(card id).Distinct(), and Contains(card id). A site that must stay exact (an enchantment id, an entity pairing, a lookup of one
// printing, a catalog of ids) is on Allow with a one-line reason. An entry that matches nothing fails too, so the list cannot rot.
internal static class ReprintIdentitySourceCheck
{
    internal sealed record Finding(string File, int Line, string Snippet);

    // (file under engine/SabberStoneCore/src, a fragment of the line, why the exact printing is right).
    private static readonly (string File, string Fragment, string Reason)[] Allow =
    {
        ("Tasks/SpecificTask.cs", "p.Card.AssetId != original", "transform guard: is this entity still the card it started as"),
        ("Tasks/SpecificTask.cs", "minions[j].Card.AssetId != id", "lookup of the minion that carries one given dbf"),
        ("Auras/AdjacentAura.cs", "enchantments[i].Card.AssetId == cardId", "aura to enchantment link by enchantment dbf"),
        ("Auras/Aura.cs", "enchantments[i].Card.AssetId == cardId", "aura to enchantment link by enchantment dbf"),
        ("Conditions/SelfCondition.cs", "me.Card.Id == cardId", "IsCardId names one printing by literal id"),
        ("Model/HistoryFacts.Extensions.cs", "scope.Card.Id!=card.Id", "transfer bookkeeping on the very entity being moved"),
        ("Model/Rewind/TimeResetRules.cs", "power.Card.AssetId == TemporalLoopDbfId", "the scenario reset applies to the registered Temporal Loop hero power"),
        ("Model/DarkGifts.cs", "e.Card.Id != except", "enchantment id filter"),
        ("Model/Rewind/RewindRules.cs", "source.Card.Id != t.SourceCardId", "rewind validation of the recorded source printing"),
        ("Model/Entities/Entity.cs", "Card.Id == option.Id", "choose-one option lookup by exact option card"),
        ("Actions/DecisionSpell.cs", "source.Card.AssetId != completion.DefinitionDbfId", "witness of the exact definition a decision was recorded with"),
        ("Actions/DormantRules.cs", "actor.Card.Id == whileDormantId", "matches the exact registered WhileDormant enchantment"),
        ("Actions/CostRules.cs", "e.Card.Id == original.Card.Id", "enchantment ordinal match when copying"),
        ("Actions/AutonomousTurnRules.cs", "Card.Id == ability", "lookup of a hero power by id"),
        ("Actions/CombatRules.cs", "FyrakkTheBlazing.DbfId", "literal dbf of a card with no reprint"),
        ("Actions/ShatterRules.cs", "Card.Id == definition.ParentId", "combine-half family by exact ids"),
        ("Actions/ShatterRules.cs", "family.FirstHalfId", "combine-half family by exact ids"),
        ("Actions/ShatterRules.cs", "card.Card.Id == target.Id", "ChangeEntity no-op: the transform target is one exact card"),
        ("Actions/CardStateBoundary.cs", "card.Card.Id == target.Id", "ChangeEntity no-op: the transform target is one exact card"),
        ("Actions/QuestRules.cs", "e.Card.Id == card.Id", "enchantment id"),
        ("Actions/QuestRules.cs", "e.Card.Id == enchantmentId", "enchantment id"),
        ("Actions/QuestRules.cs", "TemporaryPlayQuests.Contains(quest.Card.AssetId)", "catalog of quest dbfs, a lookup by id"),
        ("Actions/QuestRules.cs", "CorpseSpendQuests.Contains(quest.Card.AssetId)", "catalog of quest dbfs, a lookup by id"),
        ("Actions/QuestRules.cs", "c.Card.Id == pair.", "quest component pair by literal ids"),
        ("Actions/DeckbuildingRules.cs", "p.Card.Id == Beatrix", "literal id of one card with no reprint"),
        ("Actions/DeckbuildingRules.cs", "p.Card.Id == offer.Card.Id", "pairs one offered entity with its Underbelly slot; the offer is a slot's own card"),
        ("Actions/RepeatRules.cs", "entity.Card.AssetId == owner[PowerTargetDefinition]", "witness of the exact definition a repeat recorded"),
        ("Actions/RepeatRules.cs", "entity.Card.AssetId != spell[TargetDefinition]", "witness of the exact definition a repeat recorded"),
        ("Actions/StartOfGameRules.cs", "NeverOpening.Contains(e.Card.AssetId)", "catalog of dbfs, a lookup by id"),
        ("Actions/AssembleRules.cs", "result.Card.Id != definition.Id", "payload summon: the exact generated definition"),
        ("Actions/ImbueRules.cs", "power.Card.Id == id", "hero power id lookup"),
        ("Actions/CthunRules.cs", "Catalog.Contains(e.Card.Id)", "catalog of C'Thun ability tokens"),
        ("Actions/BasicHeroPowerRules.cs", "p.Card.Id == id", "hero power lookup by id"),
        ("Actions/DiscoverRealRules.cs", "original.Card.AssetId == offer[WatchedDefinition]", "witness tag: pairs a retained entity with its offer"),
        ("Actions/DiscoverRealRules.cs", "p.Card.Id == offer.Card.Id", "pairs an offer with the exact retained entity it came from; offers are distinct by identity"),
        ("Actions/ColossalRules.cs", "RefillDeclarations.Contains(body.Card.Id)", "catalog of ids, a lookup by id"),
        ("Actions/ColossalRules.cs", "ColossalAppendageIds?.Contains(appendage.Card.Id)", "appendage tokens of one exact body"),
        ("Actions/HandProgressRules.cs", "e.Card.Id == enchantmentId", "enchantment id"),
        ("CardSets/Client/Sets/CORE/DeathKnight/HarbingerOfWinter.cs", "LegacyFrostSpells.Contains(p.Card.AssetId)", "legacy school list: a reprint carries its SPELL_SCHOOL tag"),
        ("CardSets/Client/Sets/CORE/PriestPaladin/VeteranWarmedic.cs", "LegacyHolySpells.Contains(p.Card.AssetId)", "legacy school list: a reprint carries its SPELL_SCHOOL tag"),
        ("CardSets/Client/Sets/THE_LOST_CITY/VolcanicThrasher.cs", "LegacyFireSpells.Contains(p.Card.AssetId)", "legacy school list: a reprint carries its SPELL_SCHOOL tag"),
        ("CardSets/Client/Sets/THE_LOST_CITY/MechanizedMagma.cs", "LegacyFireSpells.Contains(p.Card.AssetId)", "legacy school list: a reprint carries its SPELL_SCHOOL tag"),
        ("CardSets/Client/Sets/EMERALD_DREAM/GroveShaper.cs", "LegacyNatureSpells.Contains(me.Card.AssetId)", "legacy school list: a reprint carries its SPELL_SCHOOL tag"),
        ("CardSets/Client/Sets/EMERALD_DREAM/Overheat.cs", "LegacyNatureSpells.Contains(p.Card.AssetId)", "legacy school list: a reprint carries its SPELL_SCHOOL tag"),
        ("CardSets/Client/Sets/EMERALD_DREAM/ScorchingWinds.cs", "LegacyFireSpells.Contains(p.Card.AssetId)", "legacy school list: a reprint carries its SPELL_SCHOOL tag"),
        ("CardSets/Client/Sets/EMERALD_DREAM/FelfireBlaze.cs", "LegacyFelSpells.Contains(p.Card.AssetId)", "legacy school list: a reprint carries its SPELL_SCHOOL tag"),
        ("CardSets/Client/Sets/EMERALD_DREAM/LivingFlame.cs", "LegacyFireSpells.Contains(me.Card.AssetId)", "legacy school list: a reprint carries its SPELL_SCHOOL tag"),
        ("CardSets/Client/Sets/THE_LOST_CITY/OddMap.cs", ".Select(p => p.Card).Distinct()", "the other offers of one discover, already different cards"),
        ("CardSets/Client/Sets/THE_LOST_CITY/OddMap.cs", ".Select(e => e.Card).Distinct()", "the stored offers of one discover, already different cards"),
        ("CardSets/Client/Sets/TIME_TRAVEL/FacelessEnigma.cs", "selected.Card.AssetId == stack.Number1", "which of the two stored offers was chosen: pairs an entity with its offer"),
        ("CardSets/Client/Sets/TIME_TRAVEL/LadyAzshara.cs", "location.Card.Id==keep", "named locations of one card family"),
        ("CardSets/Client/Sets/TIME_TRAVEL/LadyAzshara.cs", "location.Card.Id==destroy", "named locations of one card family"),
        ("CardSets/Client/Sets/TIME_TRAVEL/DejaVu.cs", "p.Card.Id == offer.Card.Id", "pairs an offer with the stored copy it came from; offers are distinct by identity"),
        ("CardSets/Client/Sets/TIME_TRAVEL/DejaVu.cs", "p.Card.Id == selected?.Card.Id", "pairs the chosen offer with the stored copy it came from"),
        ("CardSets/Client/Sets/TIME_TRAVEL/RoyalInformant.cs", "p.Card.Id == offer.Card.Id", "pairs an offer with the stored copy it came from"),
        ("CardSets/Client/Sets/TIME_TRAVEL/TalanjiOfTheGraves.cs", "Boons.Contains(e.Card.Id)", "enchantment ids"),
        ("CardSets/Client/Sets/TIME_TRAVEL/TalanjiOfTheGraves.cs", "e.Card.Id==Boons[i]", "enchantment ids"),
        ("CardSets/Client/Sets/EMERALD_DREAM/Shaladrassil.cs", "Ysera.Contains(m.Card.Id)", "a hand-written family that lists every Ysera printing"),
        ("CardSets/Client/Sets/CATACLYSM/GennCursedKing.cs", "power.Card.Id == BasicHeroPowerRules.PowerId", "hero power id"),
        ("Actions/AssembleRules.cs", "c.DbfId == sourceDbfId", "pool declaration lookup by the declaring card's dbf"),
        ("Actions/CompositeLocationRules.cs", "card.Cost).Distinct()", "distinct costs, not cards"),
        ("Actions/DiscoverRealRules.cs", "watch[WatchedDefinition] == played.Card.AssetId", "witness tag of the exact definition a watch recorded"),
        ("Actions/DiscoverRealRules.cs", "d.DbfId == (recipeDbfId ?? source.Card.AssetId)", "pool declaration lookup by the declaring card's dbf"),
        ("Actions/ShatterRules.cs", "Shatter?.ParentId == card.Card.Id", "combine-half family by exact ids"),
        ("Actions/SwapRules.cs", "selected.Contains(card)", "entities, not cards"),
        ("Actions/SwapRules.cs", "ownAuras.Contains(card)", "entities, not cards"),
        ("CardSets/Client/Sets/CATACLYSM/CataclysmHighlightConditions.cs", "card.Id != source.Id", "entity ids"),
        ("CardSets/Client/Sets/CATACLYSM/SylvanassTriumph.cs", "p.DbfId == DbfId", "history of this very card (literal self)"),
        ("CardSets/Client/Sets/EMERALD_DREAM/Ysondre.cs", "f.DbfId == DbfId", "history of this very card (literal self)"),
        ("CardSets/Client/Sets/ESCAPEFROM_VIOLET_HOLD/IridaSinseeker.cs", "card.Id != survivor.Id", "entity ids of deck entities"),
        ("CardSets/Client/Sets/ESCAPEFROM_VIOLET_HOLD/VoidSoul.cs", "c.DbfId == DbfId", "history of this very card (literal self)"),
        ("CardSets/Client/Sets/TIME_TRAVEL/RangerGeneralSylvanas.cs", "f.DbfId == first", "two named partner cards with no reprint"),
        ("Effects/DiscoverEntitiesWithDarkGiftThenContinueTask.cs", "p.Card.Identity).Distinct()", "already identity keys"),
        ("Effects/EffectContext.cs", "card.DbfId == (recipeDbfId ?? Source.Card.AssetId)", "pool declaration lookup by the declaring card's dbf"),
        ("Kettle/PowerHistory.cs", "Entity.Id == card.Id", "entity ids"),
        ("Loader/ClassicMatchCatalog.cs", "cards.Select(c => c.AssetId).Distinct()", "each installed Classic printing must have its own dbf"),
        ("Loader/AssembleCatalog.cs", "entry.DbfId == card.AssetId", "catalog lookup of one exact printing"),
        ("Loader/ClientOverlay.cs", "c.AssetId == definition.DbfId", "overlay load integrity check"),
        ("Loader/TargetingPredicates.cs", "ent[m] == span[i].Card.AssetId", "targeting table lookup by dbf"),
        ("Model/DarkGifts.cs", "g.SpellId == spell.Card.Id", "gift registry lookup by gift spell id"),
        ("Model/Entities/Minion.cs", "card.AssetId == enchantment.Card.AssetId", "aura to enchantment link"),
        ("Model/OfflinePoolAdmission.cs", "id != source.CardId", "pool registry integrity"),
        ("Model/OfflinePoolPolicy.cs", "id != dependency.DbfId", "pool registry integrity"),
        ("Model/OfflinePoolPolicy.cs", "pair.Value == dependency.DbfId", "pool registry integrity"),
        ("Model/OfflinePoolPolicy.cs", "card.AssetId != member.DbfId", "pool registry integrity"),
        ("Model/OfflinePoolPolicy.cs", "card.AssetId != dependency.DbfId", "pool registry integrity"),
        ("Model/Zones/HandZone.cs", "e.Id == card.Id", "entity ids"),
        ("Tasks/SimpleTasks/DiscoverTask.cs", "cardsToDiscover[0].Distinct().ToArray()", "the frozen legacy-pool branch keeps its exact draws"),
        ("Tasks/SpecificTask.cs", "id == m.Card.Id", "legacy entourage token ids"),
        ("Tasks/SpecificTask.cs", "nextId == currentPower.Card.Id", "hero power id, Dr. Boom"),

        // SoloStone fork: the Dungeon Run and the engine rules it added. Dungeon Run matches keep the frozen legacy (pre-reprint) Wild
        // card lists and must play exactly as before #225, so these sites stay exact. Every literal id below names a card with no other
        // printing (its Card.Identity is its own dbf); the one exception, Counterspell in DungeonRunEncounters.F01.cs, runs only in a
        // Dungeon Run match. An empty fragment covers a whole file: the files under CardSets/DungeonRun are Dungeon Run content only.
        ("Actions/CombatRules.cs", "== ShellfighterId", "TRL_535 Snapjaw Shellfighter, one card with no reprint"),
        ("Model/OfflineCardPools.cs", ".GroupBy(m => m.DbfId).Select(g => g.First())", "a rewind point's members joined with Past: one member per catalog row, like the Wild scope's Standard+Past union"),
        ("Actions/DiscoverRealRules.cs", "== CardSets.DungeonRun.DungeonRunContent.DinoTrackingEffect", "enchantment id (ULDA_Brann_HPe Dino Tracking)"),
        ("Actions/EncounterRules.F02.cs", "== SecretsTwiceMinion", "DAL_573 Commander Rhyssa, one card with no reprint"),
        ("Actions/EncounterRules.F05.cs", "blockerIds.Contains(m.Card.Id)", "Dungeon Run cart tokens by exact id"),
        ("Actions/EncounterRules.F05.cs", "asset == prison.Card.AssetId", "the prison entity's own printing: is a minion held at all"),
        ("Actions/EncounterRules.F05.cs", "released.Card.AssetId != inside.AssetId", "transform guard: the released entity is the exact held card"),
        ("Actions/EncounterRules.F12.cs", "== WhispererPower", "Dungeon Run boss hero power id (GILA_BOSS_50p)"),
        ("Actions/EncounterRules.F12.cs", "!= UnstableEvolutionCopy", "LOOT_504t token by exact id, no reprint"),
        ("Actions/EncounterRules.F15.cs", "== UnderbellyRat", "Dungeon Run boss token id (DALA_BOSS_30t)"),
        ("Actions/EncounterRules.F17.cs", "== VoidedCard", "enchantment id (DALA_BOSS_48e)"),
        ("Actions/EncounterRules.F17.cs", "== TunnelTrogg", "LOE_018 Tunnel Trogg, no reprint; OverloadFor runs only for Dungeon Run boss powers"),
        ("Actions/EncounterRules.F17.cs", "== TheWireCard ||", "Dungeon Run boss tokens by exact id (DALA_BOSS_58t, DALA_BOSS_58t2)"),
        ("Actions/EncounterRules.F17.cs", "next.Card.Id != wire.Card.Id", "The Wire and The Other Wire are two different exact tokens"),
        ("Actions/EncounterRules.F18.cs", "e.Card.Id == quest.Enchantment", "Bolan's quest enchantment by exact id (the run plan's quest)"),
        ("Actions/EncounterRules.F18.cs", "heist.Quests[i].Enchantment == e.Card.Id", "Bolan's quest enchantment by exact id (the run plan's quest)"),
        ("Actions/EncounterRules.F18.cs", "quest.KillAll.Contains(m.Card.Id)", "the quest's own summons (marked QuestOf) by the exact id it summoned"),
        ("Actions/EncounterRules.F21.cs", "boss?.Hero?.HeroPower is HeroPower p && p.Card.Id == Riddle", "Jythiros's boss hero power by exact id (ULDA_BOSS_58p), no reprint"),
        ("Actions/EncounterRules.F21.cs", "if (power is HeroPower p && p.Card.Id == Riddle", "Jythiros's boss hero power by exact id (ULDA_BOSS_58p), no reprint"),
        ("Actions/EncounterRules.F24.cs", "enc.RelayLossSources.Contains(source.Card.Id)", "the run plan's relay loss sources: Tekahn's Soul Pyre by exact id (ULDA_BOSS_67p3)"),
        ("Actions/EncounterRules.F24.cs", "p.Card.Id == DungeonRunEncounters.SurpriseMurlocs", "Vesh's boss token by exact id (Surprise! Murlocs!), no reprint"),
        ("Actions/EncounterRules.F24.cs", "p.Card.Id == CorruptedBlood && p.Id >= first", "Corrupted Blood TRL_541t: the copies Hakkar's exact token made this turn"),
        ("Actions/EncounterRules.F24.cs", "creator?.Card.Id == CorruptedBlood", "Corrupted Blood TRL_541t: the copies Hakkar's exact token made this turn"),
        ("Actions/EncounterRules.F24.cs", "id != player.Hero?.Card.Id", "the Tombs finale's relay heroes: fight-only explorer hero cards by exact id from the run plan"),
        ("Actions/EncounterRules.F24.cs", "e.Power.Id == chosen.Card.Id", "the Tombs finale's relay powers: the offered power card is the run plan's exact power"),
        ("Actions/EncounterRules.Tavern.cs", "card?.Card.Id == HouseSpecialId", "Bazaar Bob's tavern card by exact id (ULDA_607 House Special), no reprint"),
        ("Actions/EncounterRules.Tavern.cs", "Tavern?.LegendaryPool ?? new List<string>()).Distinct()", "the tavern's Legendary pool: a catalog of ids from the run plan"),
        ("Actions/EncounterRules.Tavern.cs", "Tavern?.HostPool ?? new List<string>()).Distinct()", "Bob's minion pool: a catalog of ids from the run plan"),
        ("Actions/EncounterRules.cs", "form.Power.Id != oldPower.Card.Id", "boss form change: is the form's hero power the exact power in place"),
        ("Actions/HealingRules.cs", "== Covenant", "TRLA_147 Rumble Run card, no reprint"),
        ("Actions/ShrineRules.cs", "== FasterRevivalEnchantment", "enchantment id (TRLA_805e)"),
        ("Actions/ShrineRules.cs", "shrine.Card.Id != shrineId", "transform guard: the shrine became the exact shrine card"),
        ("Model/Entities/HeroPower.cs", "PassiveIds.Contains(Card.Id)", "catalog of passive hero power ids (no hero power in it has a reprint link)"),
        ("CardSets/DungeonRun/DungeonRunActives.cs", "", "Dungeon Run: treasure combine (Quel'Delar) by its exact piece ids"),
        ("CardSets/DungeonRun/DungeonRunContent.cs", "", "Dungeon Run: treasure Secret pick on the frozen legacy lists"),
        ("CardSets/DungeonRun/DungeonRunDeferrals.cs", "", "Dungeon Run: treasure Secret ULDA_045t by exact id"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F01.cs", "", "Dungeon Run bosses: LOOT_504t, the boss-put Counterspell, Secret checks on the frozen lists"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F02.cs", "", "Dungeon Run bosses: Secret and hand checks on the frozen lists"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F03.cs", "", "Dungeon Run bosses: discover pool and the ULD_209t choice on the frozen lists"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F04.cs", "", "Dungeon Run bosses: discover of dead minions on the frozen lists"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F06.cs", "", "Dungeon Run bosses: enchantment id ULDA_708e2"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F09.cs", "", "Dungeon Run bosses: boss tokens and potion ingredient tokens by exact id"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F14.cs", "", "Dungeon Run bosses: Secret check on the frozen lists, enchantment id DALA_BOSS_07e"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F15.cs", "", "Dungeon Run bosses: an entity set and enchantment id DALA_BOSS_24e"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F16.cs", "", "Dungeon Run bosses: Build-A-Beast part dbf and KARA_13_22 by exact id"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F17.cs", "", "Dungeon Run bosses: boss cards, tokens and enchantments by exact id"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F19.cs", "", "Dungeon Run bosses: BOT_031 and the Lackeys by exact id"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F20.cs", "", "Dungeon Run bosses: ULD_705 by exact id"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F21.cs", "", "Dungeon Run bosses: boss power, enchantments, the reborn copy of the exact dead card"),
        ("CardSets/DungeonRun/DungeonRunEncounters.F24.cs", "", "Dungeon Run bosses: ULDA_031 by exact id"),
        ("CardSets/DungeonRun/DungeonRunEncounters.cs", "", "Dungeon Run encounter rules: player enchantment ids"),
        ("CardSets/DungeonRun/DungeonRunHeistActives.cs", "", "Dungeon Run treasures: entity ids, not cards"),
        ("CardSets/DungeonRun/DungeonRunHeistPassives.cs", "", "Dungeon Run passives: catalog of enchantment dbfs"),
        ("CardSets/DungeonRun/DungeonRunMonsterHunt.cs", "", "Dungeon Run: GILA_601 cannon and its enchantments by exact id"),
        ("CardSets/DungeonRun/DungeonRunMonsterHuntShawToki.cs", "", "Dungeon Run: an entity set, not cards"),
        ("CardSets/DungeonRun/DungeonRunSetup.cs", "", "Dungeon Run setup: treasure shell enchantment ids"),
        ("CardSets/DungeonRun/DungeonRunShrines.S2.cs", "", "Dungeon Run shrines: TRLA_128 by exact id"),
        ("CardSets/DungeonRun/DungeonRunShrines.S3.cs", "", "Dungeon Run shrines: TRLA_179 by exact id"),
        ("CardSets/DungeonRun/DungeonRunShrines.T2.cs", "", "Dungeon Run shrines: TRLA_175 by exact id"),
        ("CardSets/DungeonRun/DungeonRunShrines.cs", "", "Dungeon Run shrines: upgrade enchantment ids"),
        ("CardSets/DungeonRun/DungeonRunTombsActives.cs", "", "Dungeon Run treasures: Twinspell copy dbf lookup, Secret check on the frozen lists"),
        ("CardSets/DungeonRun/DungeonRunTombsPassives.cs", "", "Dungeon Run passives: catalog of enchantment dbfs"),
        // Cards wave 3, chunk 4.
        ("Actions/CostRules.cs", "FlooredCostAuras.Contains(source.Card.Id)", "the one printing whose text floors at (1): CORE_UNG_034, not UNG_034"),
        ("Actions/HealingRules.cs", "m.Card.Id == SpellLifesteal", "literal id of one card with no reprint (WON_336)"),
        ("CardSets/Standard/Wave3Chunk4CardsGen.cs", "e.Card.Id == MalorneSlumber", "enchantment id"),
        // Cards wave 4.
        ("CardSets/Standard/Wave4M2CardsGen.cs", "m.Card.Id == cardId", "the minion just summoned for the opponent, by the exact id summoned"),
        ("CardSets/Standard/Wave4M5CardsGen.cs", "e.Card.Id == enchantmentId", "enchantment id"),
        ("CardSets/Standard/Wave4M6AlteracACardsGen.cs", "m.Card.Id == pick.Card.Id", "transform result: the entity that became the exact picked card"),
        ("CardSets/Standard/Wave4M6AlteracBCardsGen.cs", "m.Card.Id == card.Id", "transform result: the entity that became the exact played card"),
        ("CardSets/Standard/Wave4M8RevACardsGen.cs", "Wildseeds.Contains(m.Card.Id)", "the three Wildseed tokens by exact id (no reprint)"),
        ("CardSets/Standard/Wave4M9CardsGen.cs", "h.Card.Id == c.Id", "the hand entity of the exact card definition being targeted with"),
        ("CardSets/Standard/Wave4M17ACardsGen.cs", "keep.Contains(card)", "entities, not cards"),
        ("Actions/CorruptRules.cs", "form == card.Card.Id", "endless Corrupt: the Corrupted row is the card's own exact row"),
        ("Actions/ForgeRules.cs", "form == card.Card.Id", "endless Forge: the Forged row is the card's own exact row"),
        ("Actions/ForgeRules.cs", "m.Card.Id == MeltedMaker", "Melted Maker (TTN_729), one printing, no reprint in the data"),
        ("Actions/ExcavateRules.cs", "m.Card.Id == SlagmawId", "Slagmaw (WW_375), one printing, no reprint in the data"),
        ("Actions/ExcavateRules.cs", "e.Card.Id == PileEnchantmentId", "enchantment id (WW_324e)"),
        ("Actions/HonorableKillRules.cs", "Readers.Contains(victim.Card.Id)", "the declared reader Korrak (AV_143), one printing, no reprint in the data"),
        ("Actions/InvokeRules.cs", "target.Id == card.Card.Id", "Galakrond upgrade: the entity is already the exact row of the level"),
        ("Actions/QuestlineRules.cs", "AttackGainStages.Contains(quest.Card.AssetId)", "Questline stage rows by dbf (stages have no reprints)"),
        ("CardSets/Standard/Wave5H5ExcavateCardsGen.cs", "card.AssetId != chosen.Card.AssetId", "the offered Treasure rows by exact dbf (the chosen option, not a reprint)"),
        ("Actions/Wave6Rules.cs", "family.Where(id => id != power.Card.Id)", "Bru'kan's Invocation Hero Power rows by exact id"),
        ("CardSets/Standard/Wave6L1DCardsGen.cs", "Treasures.Where(id => id != chosen.Card.Id)", "Marin's offered Treasure rows by exact id (the chosen option)"),
        ("CardSets/Standard/Wave6L1ECardsGen.cs", "a.real == chosen.Card.Id", "Griftah's Amulet rows by exact id"),
        ("CardSets/Standard/Wave6L1ECardsGen.cs", "p.Card.Id == Slice", "The Ryecleaver's Slice token by exact id (no reprint)"),
        ("CardSets/Standard/Wave6L2BCardsGen.cs", "p.Card.AssetId == data[0]", "the E.T.C. band card chosen, by the exact sideboard printing"),
        ("CardSets/Standard/Wave6L2BCardsGen.cs", "id != chosen.Card.Id", "Symphony of Sins' Movement rows by exact id (the chosen option)"),
        ("CardSets/Standard/Wave6L3ACardsGen.cs", "offers.Select(o => o.AssetId)).Distinct()", "Pocket Dimension's seen offers: the pool holds one printing per identity"),
        ("CardSets/Standard/Wave6L3ACardsGen.cs", "other.Card.Id != otherId", "Xor'toth's two Star tokens by exact id (no reprint)"),
        ("CardSets/Standard/Wave6L3CCardsGen.cs", "Epochs.Where(id => id != chosen.Card.Id)", "Chromie's epoch rows by exact id (the chosen option)"),
        ("CardSets/Standard/Wave6L3CardsGen.cs", "target.Id == card.Id", "entity ids (the played card is not the holder), not card ids"),
        ("CardSets/Standard/Wave6L3CardsGen.cs", "a.Card.Id == recId", "enchantment id"),
        ("CardSets/Standard/Wave6L4CardsGen.cs", "e.Card.Id == rowId", "enchantment id"),
        ("CardSets/Standard/Wave6L5ACardsGen.cs", "chosen.Card.AssetId != data[0]", "a guess: the offered real card by its exact dbf (decoys are other cards)"),
        ("CardSets/Standard/Wave6L5ACardsGen.cs", "EventSource?.Card.AssetId != e[GameTag.TAG_SCRIPT_DATA_NUM_1]", "the one Secret the enchantment was made for, by its exact dbf"),
        ("CardSets/Standard/Wave6L5ACardsGen.cs", "chosen.Card.AssetId != data[2]", "Murloc Holmes' clue: the offered real card by its exact dbf"),
        ("CardSets/Standard/Wave6L5ACardsGen.cs", "chosen.Card.AssetId != data[1]", "Murloc Holmes' clue: the offered real card by its exact dbf"),
        ("CardSets/Standard/Wave6L5BCardsGen.cs", "controller[tag] == chosen.Card.AssetId", "Souleater's Scythe: the Bound Soul offered from the stored exact dbf"),
        ("CardSets/Standard/Wave6L6ACardsGen.cs", "Invocations.Where(i => i != chosen.Card.Id)", "Bru'kan's Invocation option rows by exact id (the chosen option)"),
        ("CardSets/Standard/Wave6L6BCardsGen.cs", "chosen.Card.AssetId == data[0]", "Envoy of Lazul's guess: the offered real card by its exact dbf"),
        ("Actions/Wave7Rules.cs", "e.Card.Id == Zayle", "literal id of one card with no reprint"),
        ("Actions/Wave7Rules.cs", "owner.Hero.Card.Id != hero.Id", "the class's standard hero card by its exact id (a hero row has no reprint)"),
        ("CardSets/Standard/Wave7CardsGen.cs", "f.Path == chosen.Card.Id", "Dungar's flightpath option rows by exact id (the chosen option)"),
        ("Actions/GeneratedDefinitionRules.cs", "!ComposedWave8.Contains(source.Card.Id)", "the composed template rows (Mixologist's Special, the three Golems) by exact id; they have no reprint"),
        ("Actions/Wave8Rules.cs", "e.Card.Id == Celestial", "Celestial Aura's own enchantment row GDB_140e by exact id (an enchantment has no reprint)"),
        ("Actions/Wave8Rules.cs", "e.Card.Id == PortalBuff", "Kil'jaeden's portal buff row GDB_145e2 by exact id (an enchantment has no reprint)"),
        ("Actions/Wave9Rules.cs", "e.Card.Id == Unending", "Helya's player enchantment row TTN_850e1 by exact id (an enchantment has no reprint)"),
        ("Actions/Wave9Rules.cs", "s.Card.Id == Lens", "the Galaxy's Lens token GDB_136t by exact id (a token Location has no reprint)"),
        ("CardSets/Standard/Wave9CardsGen.cs", "Wave9Rules.Plagues.Contains(p.Card.Id)", "the three Plague tokens by exact id (tokens have no reprint)"),
        ("CardSets/Standard/Wave9Whizbang.cs", "e.Card.Id == WhizbangId", "Whizbang the Wonderful BOT_914 in a starting deck by exact id (it has no reprint; Zayle's rule likewise)"),
        ("CardSets/Standard/Wave9Whizbang.cs", "owner.Hero.Card.Id != hero.Id", "the class's standard hero card by its exact id (a hero row has no reprint)"),
        ("CardSets/Standard/Wave9CardsGen.cs", "e.Card.Id == Wave9Rules.Unending", "Helya's player enchantment row TTN_850e1 by exact id (an enchantment has no reprint)"),
        ("Actions/LocationRules.cs", "source.Card.Id == Wave10Rules.SancLocation", "Sanc'Azel's Location form VAC_923t by exact id (a token Location has no reprint)"),
        ("Actions/Wave10Rules.cs", "m.Card.Id == Eyestalk", "Eyestalk of C'Thun WON_144 by exact id (it has no reprint)"),
        ("Actions/Wave10Rules.cs", "p.Card.Id == Eyestalk", "Eyestalk of C'Thun WON_144 by exact id (it has no reprint)"),
        ("Actions/Wave10Rules.cs", "held.Card.Id == TransferBase", "Transfer Student's printed row SCH_199 by exact id (its forms are separate rows; no reprint)"),
        ("Actions/Wave10Rules.cs", "TransferForms[i] == student.Card.Id", "Transfer Student's form rows SCH_199t* by exact id (tokens have no reprint)"),
        ("CardSets/Standard/Wave10CardsGen.cs", "c.Id != chosen.Card.Id", "Eudora's treasure rows VAC_464t* by exact id (tokens have no reprint)"),
        ("CardSets/Standard/Wave10Whizbang.cs", "e.Card.Id == WhizbangId", "Splendiferous Whizbang TOY_700 in a starting deck by exact id (it has no reprint; Whizbang the Wonderful's rule likewise)"),
        ("CardSets/Standard/Wave10Whizbang.cs", "owner.Hero.Card.Id != hero.Id", "the class's standard hero card by its exact id (a hero row has no reprint)"),
        ("Model/Entities/Playable.cs", "Card.AssetId == Actions.Wave10Rules.UluuDbf", "Uluu, the Everdrifter GDB_854 by its dbf (it has no reprint)"),
        ("Actions/BossRules.cs", "NoDraws.Contains(controller.Hero.Card.AssetId)", "catalog of boss hero dbfs, a lookup by id"),
        ("Actions/PermanentStealthRules.cs", "PlayerEnchantments.Contains(e.Card.AssetId)", "catalog of player enchantment dbfs"),
        ("CardSets/IcecrownCardsGen.cs", "m.Card.Id == id", "the four exact Horseman summon tokens"),
        ("CardSets/LootapaloozaCardsGen.cs", "m.Card.Id == id", "the four exact basic Totem summon tokens"),
        ("CardSets/Client/Adventures/DungeonRun/DungeonRunActiveTreasures.cs", "p.Card.Id == Hilt", "literal id of a run token with no reprint"),
        ("CardSets/Client/Adventures/DungeonRun/DungeonRunFinals.cs", "p.Card.Id == Darkspawn", "literal id of a boss token with no reprint"),
        ("CardSets/Client/Adventures/DungeonRun/DungeonRunFinals.cs", "m.Card.Id == MasterChest", "literal id of a boss token with no reprint"),
        ("Actions/DeathContextRules.cs", "DeathNeighbourObservers.Contains(power.Card.AssetId)", "registry of hero powers that opt in to keeping death positions"),
        ("CardSets/Client/Adventures/MonsterHunt/MonsterHuntHagatha.cs", "shaw.Opponent.Hero.Card.Id != Boss", "exact Final Challenge boss for the opening choice"),
        ("CardSets/Client/Adventures/MonsterHunt/MonsterHuntHagatha.cs", "hero.Card.Id == Boss", "exact Final Challenge boss for the wounded line"),
        ("CardSets/Client/Adventures/MonsterHunt/MonsterHuntHagatha.cs", "Opponent.Hero.Card.Id == Boss", "exact Final Challenge boss for the hunter's wounded line"),
        ("Model/Rewind/TimeResetRules.cs", "game.Player2.Hero.Card.Id == InfiniteToki", "exact Infinite Toki mission hero in seat two"),
        ("Model/Rewind/TimeResetRules.cs", "game.Player1.Hero.Card.Id == InfiniteToki", "exact Infinite Toki mission hero in seat one"),
        ("Model/Rewind/TimeResetRules.cs", "e.Card.Id == TimelineCounter", "exact Infinite Toki counter enchantment"),
    };

    internal static void Run()
    {
        SelfTest();
        string src = EngineSrc();
        var files = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).ToArray();
        if (files.Length == 0) throw new Exception("ReprintIdentitySourceCheck: no .cs file under " + src);
        var found = new List<Finding>();
        var used = new HashSet<int>();
        foreach (var f in files)
        {
            string rel = Path.GetRelativePath(src, f).Replace('\\', '/');
            foreach (var x in Scan(File.ReadAllText(f), rel))
            {
                int hit = Array.FindIndex(Allow, a => a.File == rel && x.Snippet.Contains(a.Fragment, StringComparison.Ordinal));
                if (hit >= 0) used.Add(hit); else found.Add(x);
            }
        }
        var stale = Enumerable.Range(0, Allow.Length).Where(i => !used.Contains(i)).Select(i => $"  {Allow[i].File}: {Allow[i].Fragment}").ToArray();
        var errors = new List<string>();
        if (found.Count != 0)
            errors.Add("ReprintIdentitySourceCheck: " + found.Count + " raw card comparison(s). Use Card.IsSameCardAs, Card.Identity or CardIdentity.Comparer, "
                + "or add the site to Allow with a reason.\n" + string.Join("\n", found.Select(x => $"  {x.File}:{x.Line}: {x.Snippet}")));
        if (stale.Length != 0) errors.Add("ReprintIdentitySourceCheck: Allow entries that match no line (remove them):\n" + string.Join("\n", stale));
        if (errors.Count != 0) throw new Exception(string.Join("\n", errors));
        Console.WriteLine($"PASS reprint identity source check: {files.Length} files, 0 raw card comparisons, {Allow.Length} allowlisted exact-printing sites");
    }

    private static string EngineSrc([System.Runtime.CompilerServices.CallerFilePath] string here = "")
    {
        foreach (string start in new[] { Path.GetDirectoryName(here), Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            for (var dir = string.IsNullOrEmpty(start) ? null : new DirectoryInfo(start); dir != null; dir = dir.Parent)
            {
                string candidate = Path.Combine(dir.FullName, "engine", "SabberStoneCore", "src");
                if (Directory.Exists(candidate)) return candidate;
            }
        throw new Exception("ReprintIdentitySourceCheck: cannot find engine/SabberStoneCore/src from " + here);
    }

    // A comparison with a number or a string literal names one card (or an enchantment) on purpose and is not a same-card test.
    private static readonly Regex Compare = new(@"\bCard\??\.(?:Id|AssetId)\s*(?:==|!=)\s*(?![\s""\d@-])", RegexOptions.Compiled);
    private static readonly Regex Group = new(@"GroupBy\([^;]*?\bCard\??\.(?:Id|AssetId)\b|GroupBy\(\s*\w+\s*=>\s*\w+\.DbfId\b", RegexOptions.Compiled);
    private static readonly Regex Distinct = new(@"Select\([^;]*?(?:\.Card|Card\??\.(?:Id|AssetId))\)\s*\.Distinct\(\)", RegexOptions.Compiled);
    // Wider shapes: a card id or dbf on the right of a comparison, a history DbfId compared with a variable, ids of two card-named values,
    // Distinct() and Contains(card) on Card values.
    private static readonly Regex CompareRight = new(@"(?<![\w""])(?!\d)[\w.?\[\]]+\s*(?:==|!=)\s*[\w.?\[\]]*\bCard\??\.(?:Id|AssetId)\b", RegexOptions.Compiled);
    private static readonly Regex DbfCompare = new(@"\.DbfId\s*(?:==|!=)\s*(?![\s""\d@-])|(?<![\d""])\b[\w.?]+\s*(?:==|!=)\s*[\w.?]*\.DbfId\b", RegexOptions.Compiled);
    private static readonly Regex CardNamed = new(@"\b\w*[cC]ard\w*\??\.(?:Id|AssetId)\s*(?:==|!=)\s*\w+\??\.(?:Id|AssetId)\b|\b\w+\??\.(?:Id|AssetId)\s*(?:==|!=)\s*\w*[cC]ard\w*\??\.(?:Id|AssetId)\b", RegexOptions.Compiled);
    private static readonly Regex DistinctCards = new(@"\b(?:Cards|DeckCards|cards|candidates|pool|offers)\b[^;]*?\.Distinct\(\)|Card\[\][^;]*?\.Distinct\(\)", RegexOptions.Compiled);
    private static readonly Regex ContainsCard = new(@"\.Contains\((?:card|pick|candidate|chosen|offer)\)", RegexOptions.Compiled);
    private static readonly Regex Contains = new(@"\.Contains\([^;()]*?\bCard\??\.(?:Id|AssetId)\)", RegexOptions.Compiled);

    internal static List<Finding> Scan(string source, string file)
    {
        var findings = new List<Finding>();
        var lines = source.Replace("\r\n", "\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            int comment = line.IndexOf("//", StringComparison.Ordinal);
            string code = comment >= 0 && !line.Substring(0, comment).Contains('"') ? line.Substring(0, comment) : line;
            if (Compare.IsMatch(code) || Group.IsMatch(code) || Distinct.IsMatch(code) || Contains.IsMatch(code)
                || CompareRight.IsMatch(code) || DbfCompare.IsMatch(code) || CardNamed.IsMatch(code) || DistinctCards.IsMatch(code) || ContainsCard.IsMatch(code))
                findings.Add(new Finding(file, i + 1, line.Trim()));
        }
        return findings;
    }

    private static void SelfTest()
    {
        void Expect(string sample, int flagged, string what)
        {
            int n = Scan(sample, "sample.cs").Count;
            if (n != flagged) throw new Exception($"ReprintIdentitySourceCheck self-test '{what}': expected {flagged} finding(s), got {n}");
        }
        Expect("if (a.Card.Id == b.Card.Id) { }", 1, "id compared with an id");
        Expect("if (a.Card.AssetId != b.Card.AssetId) { }", 1, "dbf compared with a dbf");
        Expect("if (a.Card.Id == other.Id) { }", 1, "id compared with a variable");
        Expect("if (a.Card.Id == \"EX1_289\") { }", 0, "literal id");
        Expect("if (a.Card.AssetId == 621) { }", 0, "literal dbf");
        Expect("if (a.Card.IsSameCardAs(b.Card)) { }", 0, "the helper");
        Expect("var g = zone.GroupBy(p => p.Card.Id);", 1, "GroupBy on the card id");
        Expect("var g = zone.GroupBy(p => p.Card.Identity);", 0, "GroupBy on the identity");
        Expect("var g = facts.GroupBy(f => f.DbfId);", 1, "GroupBy on a history dbf");
        Expect("var d = zone.Select(p => p.Card).Distinct().ToArray();", 1, "Distinct on cards");
        Expect("var d = zone.Select(p => p.Card.Id).Distinct().ToArray();", 1, "Distinct on card ids");
        Expect("var d = zone.Select(p => p.Card).Distinct(CardIdentity.Comparer).ToArray();", 0, "Distinct with the comparer");
        Expect("var d = zone.Select(p => p.Cost).Distinct().ToArray();", 0, "Distinct on costs");
        Expect("if (ids.Contains(p.Card.AssetId)) { }", 1, "Contains of a dbf");
        Expect("if (ids.Contains(p.Card.Identity)) { }", 0, "Contains of an identity");
        Expect("if (x) { } // a.Card.Id == b.Card.Id", 0, "comment");
        Expect("f.Count(f => f.DbfId == p.Card.AssetId)", 1, "history dbf against a card dbf (right side)");
        Expect("if (dbf == p.Card.AssetId) { }", 1, "variable against a card dbf");
        Expect("if (f.DbfId == other) { }", 1, "history dbf against a variable");
        Expect("if (f.DbfId == 125983) { }", 0, "history dbf against a literal");
        Expect("if (card.Id == other.Id) { }", 1, "ids of a card-named value");
        Expect("var d = cards.Distinct().ToArray();", 1, "Distinct on cards");
        Expect("if (list.Contains(card)) { }", 1, "Contains of a card");
        Expect("if (e.Id == \"X\") { }", 0, "literal id on a plain value");
    }
}
