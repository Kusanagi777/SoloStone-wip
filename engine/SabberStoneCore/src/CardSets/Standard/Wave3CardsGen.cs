using System.Collections.Generic;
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
    /// Cards wave 3 (CardSets.Client.AddedCards.Wave3): the definitions of the rows the wave added. The wave's other cards are rows
    /// the file already had, defined where their set is (their stubs filled in DragonsCardsGen, UldumCardsGen, TrollCardsGen,
    /// GvgCardsGen; AddedCards.Wave3PriorRows), or reprint rows that take their original's behaviour (reprintOf,
    /// Reprints.ApplyAdded). A Classic-format VAN_ copy takes its original's legacy definition (<see cref="Wave2ClassicACardsGen.Legacy"/>);
    /// a Choose One copy has its own option rows (AddedCards.Wave3Support). Comments: id, type, cost/attack/health, the template.
    /// </summary>
    public static class Wave3CardsGen
    {
        public static void AddAll(Dictionary<string, CardDef> cards)
        {
            // CORE_ICC_314 MINION 8/8/8: ICC_314's end-of-turn trigger over ICC_314's own frozen entourage (the Lich King's cards),
            // VAN_EX1_572's one-card branch written out: RandomEntourageTask reads the playing card's id, which has no entry
            cards.Add("CORE_ICC_314", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = ComplexTask.Create(LichKingCard("ICC_314"), new AddStackTo(EntityType.HAND))
                }
            }));
            // CORE_ICC_854 MINION 4/2/2: ICC_854's Deathrattle over ICC_854's own frozen entourage, as CORE_ICC_314
            cards.Add("CORE_ICC_854", new CardDef(new Power
            {
                DeathrattleTask = ComplexTask.Create(LichKingCard("ICC_854"), new AddStackTo(EntityType.HAND))
            }));
            // CORE_LOOT_204 SPELL 2: legacy LOOT_204 (a card of its own: its row's name is not LOOT_204's, so no reprint link)
            cards.Add("CORE_LOOT_204", Legacy(cards, "LOOT_204"));
            // VAN_EX1_112 MINION 6/6/6: legacy EX1_112 (HofCardsGen; its inventions are a fixed list, not the entourage)
            cards.Add("VAN_EX1_112", Legacy(cards, "EX1_112"));
            // VAN_EX1_166 MINION 4/2/4: legacy EX1_166, Choose One between its own options VAN_EX1_166a and VAN_EX1_166b
            cards.Add("VAN_EX1_166", Legacy(cards, "EX1_166"));
            // VAN_EX1_166a SPELL 4: legacy EX1_166a
            cards.Add("VAN_EX1_166a", Legacy(cards, "EX1_166a"));
            // VAN_EX1_166b SPELL 4: legacy EX1_166b
            cards.Add("VAN_EX1_166b", Legacy(cards, "EX1_166b"));
            // VAN_EX1_178 MINION 7/5/5: legacy EX1_178, Choose One between its own options VAN_EX1_178a and VAN_EX1_178b
            cards.Add("VAN_EX1_178", Legacy(cards, "EX1_178"));
            // VAN_EX1_178a SPELL 7: legacy EX1_178a
            cards.Add("VAN_EX1_178a", Legacy(cards, "EX1_178a"));
            // VAN_EX1_178b SPELL 7: legacy EX1_178b
            cards.Add("VAN_EX1_178b", Legacy(cards, "EX1_178b"));
        }

        // A random card of the original's frozen entourage, as a new card of the controller on the stack.
        private static ISimpleTask LichKingCard(string originalId) => new CustomTask((game, controller, source, target, stack) =>
        {
            string[] cards = LegacyGenerationV1.Entourage(Cards.FromId(originalId));
            stack.Playables = new List<IPlayable> { Entity.FromCard(controller, Cards.FromId(cards.Choose(game.Random))) };
            game.OnRandomHappened(true);
        });
    }
}
