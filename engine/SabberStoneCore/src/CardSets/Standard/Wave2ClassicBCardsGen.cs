using System.Collections.Generic;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;
using static SabberStoneCore.CardSets.Standard.Wave2ClassicACardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 2, batch B2 (CardSets.Client.AddedCards.Wave2): the second half of the Classic-format VAN_ copies, as in
    /// <see cref="Wave2ClassicACardsGen"/>. A copy takes its original's legacy definition (CoreCardsGen, Expert1CardsGen, HofCardsGen)
    /// through <see cref="Wave2ClassicACardsGen.Legacy"/>, read while the loader builds its definitions, before any module
    /// (RebalancedCore2026) re-registers the original; its numbers are the copy's own row. A copy whose effect differs from the legacy
    /// definition (a target side, an aura on both boards, a permanent keyword, another number) or whose row names a token or
    /// enchantment row of its own gets a definition of its own, written from that template with only that changed, and its own rows
    /// (AddedCards.Wave2Support).
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2ClassicBCardsGen
    {
        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // VAN_CS2_029 SPELL 4: legacy CS2_029 (wave 1 left it out: its row has no spell school, as the Classic card had none)
            cards.Add("VAN_CS2_029", Legacy(cards, "CS2_029"));
            // VAN_EX1_284 MINION 5/4/4: legacy EX1_284
            cards.Add("VAN_EX1_284", Legacy(cards, "EX1_284"));
            // VAN_EX1_289 SPELL 3: legacy EX1_289
            cards.Add("VAN_EX1_289", Legacy(cards, "EX1_289"));
            // VAN_EX1_294 SPELL 3: legacy EX1_294
            cards.Add("VAN_EX1_294", Legacy(cards, "EX1_294"));
            // VAN_EX1_304 MINION 3/3/3: legacy EX1_304
            cards.Add("VAN_EX1_304", Legacy(cards, "EX1_304"));
            // VAN_EX1_308 SPELL 0: legacy EX1_308
            cards.Add("VAN_EX1_308", Legacy(cards, "EX1_308"));
            // VAN_EX1_309 SPELL 6: legacy EX1_309
            cards.Add("VAN_EX1_309", Legacy(cards, "EX1_309"));
            // VAN_EX1_310 MINION 5/5/7: legacy EX1_310 (HofCardsGen)
            cards.Add("VAN_EX1_310", Legacy(cards, "EX1_310"));
            // VAN_EX1_312 SPELL 8: legacy EX1_312
            cards.Add("VAN_EX1_312", Legacy(cards, "EX1_312"));
            // VAN_EX1_319 MINION 1/3/2: legacy EX1_319
            cards.Add("VAN_EX1_319", Legacy(cards, "EX1_319"));
            // VAN_EX1_323 MINION 9/3/15: legacy EX1_323 (RebalancedCore2026's Lord Jaraxxus is EX1_323's own)
            cards.Add("VAN_EX1_323", Legacy(cards, "EX1_323"));
            // VAN_EX1_334 SPELL 4: legacy EX1_334
            cards.Add("VAN_EX1_334", Legacy(cards, "EX1_334"));
            // VAN_EX1_335 MINION 4/0/5: legacy EX1_335
            cards.Add("VAN_EX1_335", Legacy(cards, "EX1_335"));
            // VAN_EX1_339 SPELL 3: legacy EX1_339
            cards.Add("VAN_EX1_339", Legacy(cards, "EX1_339"));
            // VAN_EX1_354 SPELL 8: legacy EX1_354
            cards.Add("VAN_EX1_354", Legacy(cards, "EX1_354"));
            // VAN_EX1_362 MINION 2/2/2: legacy EX1_362
            cards.Add("VAN_EX1_362", Legacy(cards, "EX1_362"));
            // VAN_EX1_365 SPELL 5: legacy EX1_365
            cards.Add("VAN_EX1_365", Legacy(cards, "EX1_365"));
            // VAN_EX1_383 MINION 8/6/6: legacy EX1_383
            cards.Add("VAN_EX1_383", Legacy(cards, "EX1_383"));
            // VAN_EX1_384 SPELL 6: legacy EX1_384
            cards.Add("VAN_EX1_384", Legacy(cards, "EX1_384"));
            // VAN_EX1_390 MINION 3/2/3: legacy EX1_390
            cards.Add("VAN_EX1_390", Legacy(cards, "EX1_390"));
            // VAN_EX1_391 SPELL 2: legacy EX1_391
            cards.Add("VAN_EX1_391", Legacy(cards, "EX1_391"));
            // VAN_EX1_393 MINION 2/2/3: legacy EX1_393
            cards.Add("VAN_EX1_393", Legacy(cards, "EX1_393"));
            // VAN_EX1_399 MINION 5/2/7: legacy EX1_399
            cards.Add("VAN_EX1_399", Legacy(cards, "EX1_399"));
            // VAN_EX1_412 MINION 3/3/3: legacy EX1_412
            cards.Add("VAN_EX1_412", Legacy(cards, "EX1_412"));
            // VAN_EX1_414 MINION 8/4/9: legacy EX1_414
            cards.Add("VAN_EX1_414", Legacy(cards, "EX1_414"));
            // VAN_EX1_507 MINION 3/3/3: EX1_507 with its own enchantment, on both boards (BOARD_EXCEPT_SOURCE and OP_BOARD, as GVG_021's
            // MultiAura and CATA_898's OP_BOARD aura)
            cards.Add("VAN_EX1_507", new CardDef(new Power
            {
                Aura = new MultiAura(
                    new Aura(AuraType.BOARD_EXCEPT_SOURCE, "VAN_EX1_507e") { Condition = SelfCondition.IsRace(Race.MURLOC) },
                    new Aura(AuraType.OP_BOARD, "VAN_EX1_507e") { Condition = SelfCondition.IsRace(Race.MURLOC) })
            }));
            // VAN_EX1_507e ENCHANTMENT: EX1_507e (HofCardsGen)
            cards.Add("VAN_EX1_507e", new CardDef(new Power
            {
                Enchant = Enchants.Enchants.GetAutoEnchantFromText("VAN_EX1_507e")
            }));
            // VAN_EX1_508 MINION 1/1/1: EX1_508 on both boards (BOARD_EXCEPT_SOURCE and OP_BOARD, as VAN_EX1_507)
            cards.Add("VAN_EX1_508", new CardDef(new Power
            {
                Aura = new MultiAura(
                    new Aura(AuraType.BOARD_EXCEPT_SOURCE, "EX1_508o") { Condition = SelfCondition.IsRace(Race.MURLOC) },
                    new Aura(AuraType.OP_BOARD, "EX1_508o") { Condition = SelfCondition.IsRace(Race.MURLOC) })
            }));
            // VAN_EX1_509 MINION 1/1/2: EX1_509 with ALL_MINIONS in place of FRIENDLY (either side, as DALA_BOSS_11p)
            cards.Add("VAN_EX1_509", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.SUMMON)
                {
                    TriggerSource = TriggerSource.ALL_MINIONS,
                    Condition = SelfCondition.IsRace(Race.MURLOC),
                    SingleTask = new AddEnchantmentTask("EX1_509e", EntityType.SOURCE)
                }
            }));
            // VAN_EX1_522 MINION 2/1/1: EX1_522 (empty); Poisonous from Client/Sets/Wave2Cards
            cards.Add("VAN_EX1_522", new CardDef());
            // VAN_EX1_534 MINION 6/6/5: legacy EX1_534
            cards.Add("VAN_EX1_534", Legacy(cards, "EX1_534"));
            // VAN_EX1_536 WEAPON 3/3/2: EX1_536 with ALL in place of FRIENDLY (a Secret of either side)
            cards.Add("VAN_EX1_536", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.SECRET_REVEALED)
                {
                    TriggerSource = TriggerSource.ALL,
                    SingleTask = new AddEnchantmentTask("EX1_536e", EntityType.WEAPON)
                }
            }));
            // VAN_EX1_549 SPELL 1: EX1_549 without REQ_FRIENDLY_TARGET (a Beast of either side)
            cards.Add("VAN_EX1_549", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, 20 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("EX1_549o", EntityType.TARGET)
            }));
            // VAN_EX1_559 MINION 7/5/7: EX1_559 adding VAN_CS2_029, the row its tag 1452 names
            cards.Add("VAN_EX1_559", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.CAST_SPELL)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new AddCardTo("VAN_CS2_029", EntityType.HAND)
                }
            }));
            // VAN_EX1_571 SPELL 6: EX1_571 summoning its own token VAN_EX1_tk9b (the row its tag 1452 names)
            cards.Add("VAN_EX1_571", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_NUM_MINION_SLOTS, 1 } }, new Power
            {
                PowerTask = new SummonTask("VAN_EX1_tk9b", 3)
            }));
            // VAN_EX1_tk9b MINION 1/2/2: CHARGE; TURN_END destroy SOURCE (TowerofGhouls.ConfigureGhoul) on either turn (EitherTurn, as
            // EverburningPhoenix.ConfigureReturn)
            cards.Add("VAN_EX1_tk9b", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    SingleTask = new DestroyTask(EntityType.SOURCE)
                }
            }));
            // VAN_EX1_572 MINION 9/4/12: EX1_572 (a row the file already had: AddedCards.PriorRows), its RandomEntourageTask written out
            // as that task's one-card branch over EX1_572's own entourage: the task reads the frozen entourage of the playing card's id
            // (LegacyGenerationV1, never extended), which has no entry for this id
            cards.Add("VAN_EX1_572", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.Create(
                        new CustomTask((game, controller, source, target, stack) =>
                        {
                            string[] dreams = LegacyGenerationV1.Entourage(Cards.FromId("EX1_572"));
                            stack.Playables = new List<IPlayable> { Entity.FromCard(controller, Cards.FromId(dreams.Choose(game.Random))) };
                            game.OnRandomHappened(true);
                        }),
                        new AddStackTo(EntityType.HAND))
                }
            }));
            // VAN_EX1_573 MINION 9/5/8: Choose One between its own options VAN_EX1_573a and VAN_EX1_573b (EX1_573 is empty too)
            cards.Add("VAN_EX1_573", new CardDef());
            // VAN_EX1_573a SPELL 9: legacy EX1_573a
            cards.Add("VAN_EX1_573a", Legacy(cards, "EX1_573a"));
            // VAN_EX1_573b SPELL 9: legacy EX1_573b
            cards.Add("VAN_EX1_573b", Legacy(cards, "EX1_573b"));
            // VAN_EX1_603 MINION 2/2/2: legacy EX1_603
            cards.Add("VAN_EX1_603", Legacy(cards, "EX1_603"));
            // VAN_EX1_606 SPELL 3: legacy EX1_606
            cards.Add("VAN_EX1_606", Legacy(cards, "EX1_606"));
            // VAN_EX1_608 MINION 2/3/2: legacy EX1_608
            cards.Add("VAN_EX1_608", Legacy(cards, "EX1_608"));
            // VAN_EX1_609 SPELL 2: legacy EX1_609
            cards.Add("VAN_EX1_609", Legacy(cards, "EX1_609"));
            // VAN_EX1_613 MINION 3/2/2: legacy EX1_613
            cards.Add("VAN_EX1_613", Legacy(cards, "EX1_613"));
            // VAN_EX1_614 MINION 6/7/5: EX1_614 summoning its own token VAN_TU4e_002t (the row its tag 1452 names)
            cards.Add("VAN_EX1_614", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new SummonTask("VAN_TU4e_002t", SummonSide.RIGHT)
                }
            }));
            // VAN_TU4e_002t MINION 1/2/1: no minion type
            cards.Add("VAN_TU4e_002t", new CardDef());
            // VAN_EX1_620 MINION 20/8/8: legacy EX1_620 (HofCardsGen)
            cards.Add("VAN_EX1_620", Legacy(cards, "EX1_620"));
            // VAN_EX1_622 SPELL 3: legacy EX1_622
            cards.Add("VAN_EX1_622", Legacy(cards, "EX1_622"));
            // VAN_EX1_623 MINION 6/6/6: legacy EX1_623
            cards.Add("VAN_EX1_623", Legacy(cards, "EX1_623"));
            // VAN_EX1_625 SPELL 3: legacy EX1_625; its hand glow is EX1_625's (Client/Sets/Wave2Cards)
            cards.Add("VAN_EX1_625", Legacy(cards, "EX1_625"));
            // VAN_NEW1_003 SPELL 0: legacy NEW1_003
            cards.Add("VAN_NEW1_003", Legacy(cards, "NEW1_003"));
            // VAN_NEW1_008 MINION 7/5/5: NEW1_008 (no power, its play requirement) with its own options VAN_NEW1_008a and VAN_NEW1_008b
            cards.Add("VAN_NEW1_008", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } }));
            // VAN_NEW1_008a SPELL 7: legacy NEW1_008a
            cards.Add("VAN_NEW1_008a", Legacy(cards, "NEW1_008a"));
            // VAN_NEW1_008b SPELL 7: NEW1_008b with HealTask(5) in place of HealTask(7)
            cards.Add("VAN_NEW1_008b", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = new HealTask(5, EntityType.TARGET)
            }));
            // VAN_NEW1_014 MINION 4/4/4: NEW1_014's play requirements with ComplexTask.Stealth in place of NEW1_014e (permanent)
            cards.Add("VAN_NEW1_014", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_NONSELF_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Stealth(EntityType.TARGET)
            }));
            // VAN_NEW1_020 MINION 2/3/2: legacy NEW1_020
            cards.Add("VAN_NEW1_020", Legacy(cards, "NEW1_020"));
            // VAN_NEW1_021 MINION 2/0/7: legacy NEW1_021
            cards.Add("VAN_NEW1_021", Legacy(cards, "NEW1_021"));
            // VAN_tt_004 MINION 3/2/3: legacy tt_004
            cards.Add("VAN_tt_004", Legacy(cards, "tt_004"));
        }
    }
}
