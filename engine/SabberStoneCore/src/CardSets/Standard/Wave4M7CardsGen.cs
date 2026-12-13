using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.src.Loader;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M7: March of the Lich King and Path of Arthas (Wave4M7PathCardsGen, Wave4M7LichKingACardsGen,
    /// Wave4M7LichKingBCardsGen; this file holds their shared pieces). Corpses (CorpseRules) spend automatically, as retail does:
    /// "Spend N Corpses to ..." does nothing when fewer are available. "A friendly Undead died after your last turn" reads the
    /// history facts of the deaths of the controller since the end of the controller's previous turn.
    /// </summary>
    public static class Wave4M7CardsGen
    {
        internal static bool Dead(ICharacter c) => c == null || c.Health <= 0 || c.ToBeDestroyed || c.IsDead;

        internal static void Dmg(IEntity source, ICharacter target, int amount, bool spell = true)
        {
            if (target != null && !Dead(target)) Generic.DamageCharFunc((IPlayable)source, target, amount, spell);
        }

        internal static bool IsUndead(Card c) => c.IsRace(Race.UNDEAD);

        /// <summary>The cards of the friendly minions that died since the end of the controller's previous turn.</summary>
        internal static List<Card> DiedSinceLastTurn(Game game, Controller controller) =>
            game.HistoryFacts.Query.Deaths().Where(f => f.ControllerId == controller.Id && f.DefinitionKnown && f.Turn >= game.Turn - 1)
                .Select(f => f.Definition.ReadDefinition()).ToList();

        internal static bool UndeadDiedSinceLastTurn(Game game, Controller controller) => DiedSinceLastTurn(game, controller).Any(IsUndead);

        /// <summary>All the friendly minions that died this game, as cards (oldest first).</summary>
        internal static List<Card> DiedThisGame(Game game, Controller controller) =>
            game.HistoryFacts.Query.Deaths().Where(f => f.ControllerId == controller.Id && f.DefinitionKnown)
                .Select(f => f.Definition.ReadDefinition()).ToList();

        internal static readonly SelfCondition UndeadDied = new SelfCondition(me => UndeadDiedSinceLastTurn(me.Game, me.Controller));

        internal static Action<Card> TargetsIfUndeadDied => TargetsWhen(c => UndeadDiedSinceLastTurn(c.Game, c));

        /// <summary>The Deathrattle of the card runs as it would when the minion dies (Shallow Grave, Shudderwock's way).</summary>
        internal static void TriggerDeathrattleOf(Game game, IPlayable card)
        {
            game.TaskQueue.StartEvent();
            card.ActivateTask(PowerActivation.DEATHRATTLE, fromDeath: false);
            game.ProcessTasks();
            game.TaskQueue.EndEvent();
            game.DeathProcessingAndAuraUpdate();
        }

        /// <summary>The attacker attacks the target (a real attack, as the effects "attack" of retail).</summary>
        internal static void AttackWith(Game game, Controller controller, Minion attacker, ICharacter target)
        {
            game.TaskQueue.StartEvent();
            new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, attacker, (IPlayable)target, new TaskStack());
            game.ProcessTasks();
            game.TaskQueue.EndEvent();
            game.DeathProcessingAndAuraUpdate();
        }

        /// <summary>Summons a living copy of each card (dead friendly minions) up to the free board space; returns the minions.</summary>
        internal static List<Minion> ResurrectAll(Game game, Controller controller, IEntity source, IEnumerable<Card> cards)
        {
            var result = new List<Minion>();
            foreach (var card in cards)
            {
                if (controller.BoardZone.IsFull) break;
                var m = Summon(game, controller, source, card.Id);
                if (m != null) result.Add(m);
            }
            return result;
        }

        internal static void Resurrect(Game game, Controller controller, IEntity source, Func<Card, bool> filter, int count = 1)
        {
            var pool = DiedThisGame(game, controller).Where(filter).ToList();
            for (int i = 0; i < count && pool.Count > 0 && !controller.BoardZone.IsFull; i++)
            {
                var pick = PickOne(game, pool);
                Summon(game, controller, source, pick.Id);
                pool.Remove(pick);
            }
        }

        /// <summary>Spells cast by the controller since the card entered the hand (Rimescale Siren, Felscale Evoker).</summary>
        internal static int SpellsCastWhileHolding(IPlayable card)
        {
            var q = card.Game.HistoryFacts.Query;
            var entered = q.HandEntries().LastOrDefault(f => f.EntityId == card.Id);
            long since = entered?.Sequence ?? 0;
            return q.Casts().Count(f => f.ControllerId == card.Controller.Id && f.Sequence > since && f.EntityId != card.Id
                && f.CasterKind == HistoryCastKind.Player && f.Outcome == HistoryCastOutcome.Completed);
        }

        /// <summary>A hand card enchanted by the row, reduced for the row of the count (a cost-less-by-number enchantment).</summary>
        internal static void CopyToHand(Controller controller, Card card)
        {
            if (!controller.HandZone.IsFull) Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, card));
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M7PathCardsGen.AddAll(cards);
            Wave4M7LichKingACardsGen.AddAll(cards);
            Wave4M7LichKingBCardsGen.AddAll(cards);
        }
    }
}
