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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M2 (CardSets.Client.AddedCards.Wave4): Ashes of Outland, Demon Hunter Initiate and Scholomance Academy
    /// cards whose effect wording the engine had no card for (Wave4M2OutlandCardsGen, Wave4M2ScholomanceCardsGen; this file holds
    /// their shared pieces). Each card is written from the engine's existing card or task named in its comment, in the way batch M1
    /// wrote its cards. Comments: id, type, cost/attack/health, the template.
    /// </summary>
    public static class Wave4M2CardsGen
    {
        internal static Dictionary<PlayReq, int> Req(params PlayReq[] reqs)
        {
            var result = new Dictionary<PlayReq, int>();
            foreach (var req in reqs) result[req] = 0;
            return result;
        }

        internal static Dictionary<PlayReq, int> MinionTarget => Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET);
        internal static Dictionary<PlayReq, int> EnemyMinionTarget => Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET);
        internal static Dictionary<PlayReq, int> FriendlyMinionTarget => Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET);
        internal static Dictionary<PlayReq, int> OptionalTarget => Req(PlayReq.REQ_TARGET_IF_AVAILABLE);
        internal static Dictionary<PlayReq, int> OptionalMinionTarget => Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET);

        /// <summary>The tag of the Libram spells (LIBRAM, 1546).</summary>
        internal const GameTag Libram = (GameTag)1546;

        /// <summary>The Soul Fragment token (SCH_307t): its rows reach the deck through the shuffle tasks below.</summary>
        internal const string SoulFragment = "SCH_307t";

        internal static readonly SelfCondition IsLibram = new SelfCondition(me => me is Spell && me.Card[Libram] == 1);
        internal static readonly SelfCondition HasSpellCastLastTurn = new SelfCondition(me => me.Controller.SpellCastLastTurn);

        /// <summary>Summons a card of the controller's board right of the source (SPELL for a spell source), returns the minion.</summary>
        internal static Minion Summon(Game game, Controller controller, IEntity source, string cardId, SummonSide side = SummonSide.RIGHT)
        {
            var local = new TaskStack { Playables = new List<IPlayable>() };
            new SummonTask(cardId, source is Minion || source is Enchantment ? side : SummonSide.SPELL, true).Process(game, controller, source, null, local);
            var minion = local.Playables.LastOrDefault() as Minion;
            return minion != null && minion.Zone == controller.BoardZone ? minion : null;
        }

        /// <summary>The card as a minion summoned for the opponent.</summary>
        internal static Minion SummonFor(Game game, Controller controller, IEntity source, string cardId)
        {
            var local = new TaskStack { Playables = new List<IPlayable>() };
            new SummonOpTask(cardId, 1).Process(game, controller, source, null, local);
            return controller.Opponent.BoardZone.LastOrDefault(m => m.Card.Id == cardId) as Minion;
        }

        /// <summary>A random card of the match's pool of the type and class, one entity on the stack (the pool a RandomCardTask draws from).</summary>
        internal static ISimpleTask RandomCardWhere(CardType type, CardClass cardClass, Func<Card, bool> where) => new CustomTask((game, controller, source, target, stack) =>
        {
            var pool = RandomCardTask.GetCardList(source, type, cardClass).Where(where).ToArray();
            if (pool.Length == 0) { stack.Playables = new List<IPlayable>(); return; }
            stack.Playables = new List<IPlayable> { Entity.FromCard(controller, pool.Choose(game.Random)) };
            game.OnRandomHappened(true);
        });

        /// <summary>Destroys a Soul Fragment of the deck: the stack's Flag says whether one was there (FlagTask then runs the effect).</summary>
        internal static readonly ISimpleTask DestroyFragment = new CustomTask((game, controller, source, target, stack) =>
        {
            var fragment = controller.DeckZone.FirstOrDefault(p => p.Card.IsSameCardAs(Cards.FromId(SoulFragment)));
            stack.Flag = fragment != null;
            if (fragment != null) Generic.RemoveFromZone(controller, fragment);
        });

        internal static ISimpleTask ShuffleFragments(int amount) => new AddCardTo(SoulFragment, EntityType.DECK, amount);

        /// <summary>A summoned minion attacks a random enemy character (Nagrand Slam, Troublemaker, Forsaken Lilian).</summary>
        internal static void AttackRandomEnemy(Game game, Controller controller, Minion attacker, TaskStack stack)
        {
            if (attacker == null) return;
            var enemies = controller.Opponent.BoardZone.Cast<ICharacter>().Concat(new ICharacter[] { controller.Opponent.Hero })
                .Where(e => !e.ToBeDestroyed && !(e is Minion m && m.Untouchable)).ToList();
            if (enemies.Count == 0) return;
            game.OnRandomHappened(true);
            var victim = enemies[game.Random.Next(enemies.Count)];
            game.TaskQueue.StartEvent();
            new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, attacker, victim, stack ?? new TaskStack { Playables = new List<IPlayable>() });
            game.ProcessTasks();
            game.TaskQueue.EndEvent();
            game.DeathProcessingAndAuraUpdate();
        }

        /// <summary>A random card of the controller's class (or any class when it has none), as a hand-bound entity on the stack.</summary>
        internal static ISimpleTask RandomClassCardWhere(CardType type, Func<Card, bool> where) => new CustomTask((game, controller, source, target, stack) =>
        {
            var pool = RandomCardTask.GetCardList(source, type, controller.HeroClass).Where(where).ToArray();
            if (pool.Length == 0) { stack.Playables = new List<IPlayable>(); return; }
            stack.Playables = new List<IPlayable> { Entity.FromCard(controller, pool.Choose(game.Random)) };
            game.OnRandomHappened(true);
        });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M2OutlandCardsGen.AddAll(cards);
            Wave4M2ScholomanceCardsGen.AddAll(cards);
        }
    }
}

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>BT_429 Metamorphosis: the Hero Power is swapped for Demonic Blast (BT_429p, two uses, then BT_429p2 for the last) and back.</summary>
    internal static class Metamorphosis
    {
        private static bool IsBlastId(string id) => id == "BT_429p" || id == "BT_429p2" || id == "TOY_400t6p" || id == "TOY_400t6p2"; // wave 7: Ci'Cigi's Metamorphosis (TOY_400t6)
        private static bool IsBlast(IEntity power) => IsBlastId(power.Card.Id);

        /// <summary>The card of the Hero Power the Blast replaced (its asset id is kept in the Blast's script data).</summary>
        internal static string Original(IEntity power) => Cards.FromAssetId(power[GameTag.TAG_SCRIPT_DATA_NUM_1])?.Id;

        /// <summary>Replaces the controller's Hero Power with the card; a Blast remembers the original it replaced.</summary>
        internal static void Swap(Game game, Controller controller, string newId, string originalId)
        {
            var current = controller.Hero.HeroPower;
            string original = originalId ?? (IsBlast(current) ? Original(current) : current.Card.Id);
            if (newId == null) newId = original;
            // A Blast no Metamorphosis put in place (a copied or generated Demonic Blast) knows no original: it stays.
            if (newId == null) return;
            new ReplaceHeroPower(Cards.FromId(newId)).Process(game, controller, controller.Hero, null, new TaskStack { Playables = new List<IPlayable>() });
            if (IsBlastId(newId) && original != null)
                controller.Hero.HeroPower[GameTag.TAG_SCRIPT_DATA_NUM_1] = Cards.FromId(original).AssetId;
        }
    }
}
