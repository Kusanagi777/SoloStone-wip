using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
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
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M6: Fractured in Alterac Valley and Onyxia's Lair (Wave4M6AlteracACardsGen, Wave4M6AlteracBCardsGen,
    /// Wave4M6HeroesCardsGen, Wave4M6OnyxiaCardsGen; this file holds their shared pieces). Written as batches M1 to M5 wrote theirs.
    /// Honorable Kill (the hero powers of the Alterac heroes) is read where the hero power deals its damage: the target dies with
    /// exactly the damage dealt (Health before the hit equals the damage), see <see cref="HonorableKill"/>.
    /// </summary>
    public static class Wave4M6CardsGen
    {
        internal const string Felwing = "BT_922t";
        internal const string DreadImp = "AV_316t";
        internal const string FelRift = "AV_316t4";
        internal const string StormpikeDefender = "AV_342t";

        /// <summary>Spell school numbers of the data (Arcane 1, Fire 2, Frost 3, Nature 4, Holy 5, Shadow 6, Fel 7).</summary>
        internal static bool IsSchool(Card c, int school) => c[GameTag.SPELL_SCHOOL] == school;

        /// <summary>Damage to the target by the source that reports an Honorable Kill: the target dies with exactly the damage dealt.</summary>
        internal static bool HonorableKill(IPlayable source, ICharacter victim, int amount, bool spell = false)
        {
            int before = victim.Health;
            int dealt = Generic.DamageCharFunc(source, victim, amount, spell);
            return dealt > 0 && before == dealt && victim is Minion && victim.IsDead;
        }

        /// <summary>Moves a minion of the deck to the board, to the right of the source.</summary>
        internal static Minion SummonFromDeck(Game game, Controller controller, IEntity source, IPlayable minion, SummonSide side = SummonSide.RIGHT)
        {
            if (minion == null || minion.Zone != controller.DeckZone || controller.BoardZone.IsFull) return null;
            var stack = new TaskStack { Playables = new List<IPlayable> { minion } };
            new RemoveFromDeck(EntityType.STACK).Process(game, controller, source, null, stack);
            new SummonTask(side, removeFromStack: true).Process(game, controller, source, null, stack);
            return minion as Minion;
        }

        /// <summary>A summon whose card is looked up when it runs (for a token another module registers after the card definitions are built).</summary>
        internal static ISimpleTask SummonLater(string cardId, int amount, SummonSide side) => Cust((game, controller, source, target) =>
            new SummonTask(cardId, amount, side).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() }));

        /// <summary>Cards of the deck that are minions.</summary>
        internal static List<IPlayable> DeckMinions(Controller c) => c.DeckZone.Where(p => p is Minion).ToList();

        /// <summary>A hand card with a lower cost for the row; the enchantment is kept on the card.</summary>
        internal static void AddCopyToHand(Game game, Controller controller, Card card)
        {
            if (controller.HandZone.IsFull) return;
            Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, card));
        }

        /// <summary>The Spells cast by the controller this game (the history), as cards.</summary>
        internal static List<Card> CastSpells(Game game, Controller controller) =>
            game.HistoryFacts.Query.Casts().Where(f => f.ControllerId == controller.Id && f.DefinitionKnown)
                .GroupBy(f => f.CastId).Where(g => g.All(f => f.Outcome != HistoryCastOutcome.Countered))
                .Select(g => g.First().Definition.ReadDefinition()).ToList();

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M6AlteracACardsGen.AddAll(cards);
            Wave4M6AlteracBCardsGen.AddAll(cards);
            Wave4M6AlteracCCardsGen.AddAll(cards);
            Wave4M6HeroesCardsGen.AddAll(cards);
            Wave4M6OnyxiaCardsGen.AddAll(cards);
        }
    }
}
