using System.Collections.Generic;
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
    /// Cards wave 2, batch B9 (CardSets.Client.AddedCards.Wave2), part 3: Perils in Paradise with its mini-set. Each card is written
    /// from a template the engine already plays, with only the card's own numbers, targets and enchantment rows changed; a card whose
    /// script is exactly another card's takes that card's definition through <see cref="Wave2ClassicACardsGen.Legacy"/>. Discover and
    /// random summons use LOE_047's scripted Discover and the legacy RandomMinionTask, which need no offline pool declaration and apply
    /// the run generation filter. Imployee of the Month borrows DAL_568e, Lightforged Blessing's Lifesteal row: the export has none for
    /// it. The enchantments are rows of the wave (AddedCards.Wave2Support).
    /// Comments: id, type, cost/attack/health, and the template.
    /// </summary>
    public static class Wave2PerilsCardsGen
    {
        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // VAC_327 MINION 3/3/3: ICC_056 with VAC_327e, as a Battlecry (a minion if there is one)
            cards.Add("VAC_327", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("VAC_327e", EntityType.TARGET),
                    ComplexTask.Freeze(EntityType.TARGET))
            }));
            // VAC_327e ENCHANTMENT: ICC_056e's shape with +3/+3
            cards.Add("VAC_327e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(3))
            }));
            // VAC_330 WEAPON 3/3/2: LOE_012's Deathrattle (a Coin) on a weapon, as JAIL_720 (LotusBookie)
            cards.Add("VAC_330", new CardDef(new Power
            {
                DeathrattleTask = new AddCardTo("GAME_005", EntityType.HAND)
            }));
            // VAC_430 MINION 2/4/1: LOE_047's scripted Discover with Pirates (CAP_105's pick, without its summons)
            cards.Add("VAC_430", new CardDef(new Power
            {
                PowerTask = DungeonRun.DungeonRunEncounters.DiscoverScripted(card => card.Type == CardType.MINION && card.IsRace(Race.PIRATE))
            }));
            // VAC_436 MINION 2/1/4: JAIL_880 (BlackMarketOverseer)'s friendly play trigger on Deathrattle minions, with ULD_265's Reborn
            cards.Add("VAC_436", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p is Minion minion && minion.HasDeathrattle),
                    SingleTask = new SetGameTagTask(GameTag.REBORN, 1, EntityType.TARGET)
                }
            }));
            // VAC_460 SPELL 2: EX1_124's Combo layout with 2 both times, the Combo adding LOE_012's Coin
            cards.Add("VAC_460", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = new DamageTask(2, EntityType.TARGET, true),
                ComboTask = ComplexTask.Create(
                    new DamageTask(2, EntityType.TARGET, true),
                    new AddCardTo("GAME_005", EntityType.HAND))
            }));
            // VAC_512 MINION 1/2/3: legacy AT_026 (its damage also to your hero)
            cards.Add("VAC_512", Legacy(cards, "AT_026"));
            // VAC_915 SPELL 6: AT_064's damage with 4, then LOE_061's BuffRandomMinion on your minions with VAC_915e
            cards.Add("VAC_915", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(4, EntityType.TARGET, true),
                    ComplexTask.BuffRandomMinion(EntityType.MINIONS, "VAC_915e"))
            }));
            // VAC_915e ENCHANTMENT: LOE_061e's shape with +4/+4
            cards.Add("VAC_915e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(4))
            }));
            // VAC_934 MINION 7/4/20: AT_105 with 10; Taunt from the row
            cards.Add("VAC_934", new CardDef(new Power
            {
                PowerTask = new DamageTask(10, EntityType.SOURCE)
            }));
            // VAC_958 MINION 1/1/2: legacy TRL_306 (shuffled back with its enchantments); every minion type from the row
            cards.Add("VAC_958", Legacy(cards, "TRL_306"));
            // WORK_005 SPELL 4: CS2_074 with WORK_005e
            cards.Add("WORK_005", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_WEAPON_EQUIPPED, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("WORK_005e", EntityType.WEAPON)
            }));
            // WORK_005e ENCHANTMENT: NEW1_024o's shape with +2 Attack and +2 Durability
            cards.Add("WORK_005e", new CardDef(new Power
            {
                Enchant = new Enchant(
                    Effects.Attack_N(2),
                    new Effect(GameTag.DURABILITY, EffectOperator.ADD, 2))
            }));
            // WORK_009 MINION 2/3/2: DAL_568 with DAL_568e (borrowed), as a Battlecry (a friendly minion if there is one)
            cards.Add("WORK_009", new CardDef(new Dictionary<PlayReq, int>() { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("DAL_568e", EntityType.TARGET)
            }));
            // WORK_010 MINION 6/2/2: GVG_096 with 8 (DMF_732's RandomMinionTask(COST, 8)); Taunt from the row
            cards.Add("WORK_010", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(
                    new RandomMinionTask(GameTag.COST, 8),
                    new SummonTask(SummonSide.DEATHRATTLE))
            }));
        }
    }
}
