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
using static SabberStoneCore.CardSets.Standard.Wave4M6CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M16CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 6, batch L2 (CardSets.Client.AddedCards.Wave6): the TITANS and Festival of Legends cards waves 4 and 5 left out
    /// (Wave6L2ACardsGen: Titans, Wave6L2BCardsGen: Festival of Legends). Shared pieces: a random spell cast at a wanted target
    /// (Prison of Yogg-Saron), enchantments that last while their source minion is alive (the Fans), the Remixed cards that change
    /// form each turn in the hand, the Blossom upgrade.
    /// </summary>
    public static class Wave6L2CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave6L2ACardsGen.AddAll(cards);
            Wave6L2BCardsGen.AddAll(cards);
        }

        /// <summary>Casts a random spell as the caster, its target the wanted one when that is legal (Prison of Yogg-Saron), else random.</summary>
        internal static void CastRandomAt(Game game, Controller caster, IEntity source, ICharacter wanted)
        {
            var pool = Cards.RandomPool(game, PoolDestination.Other, source);
            var cards = pool.WithoutSource(pool.All.Where(card => card.Type == CardType.SPELL && !card.IsUngeneratedQuest
                && !game.BlocksGenerated(card) && SabberStoneCore.CardSets.Client.WaveGate.Implemented(card) && !card.HideStat).ToArray(), source);
            if (cards.Count == 0) return;
            var rnd = game.Random;
            var randCard = cards[rnd.Next(cards.Count)];
            game.OnRandomHappened(true);
            var spell = (Spell)Entity.FromCard(caster, randCard);
            int option = 0;
            ICharacter chosen;
            if (spell.ChooseOne)
            {
                option = rnd.Next(1, spell.ChooseOnePlayables.Length + 1);
                var profile = Generic.SpellTargetingProfile(spell, option);
                var legal = profile.ValidPlayTargets.Where(profile.IsValidPlayTarget).ToList();
                chosen = wanted != null && legal.Contains(wanted) ? wanted : legal.Count == 0 ? null : legal[rnd.Next(legal.Count)];
                if (chosen != null) spell.CardTarget = chosen.Id;
            }
            else
            {
                var legal = spell.ValidPlayTargets.ToList();
                chosen = wanted != null && legal.Contains(wanted) ? wanted : legal.Count == 0 ? null : legal[rnd.Next(legal.Count)];
                option = spell.IsSecret && caster.SecretZone.IsFull ? 0 : rnd.Next(1, 3);
            }
            Choice savedChoice = caster.Choice;
            caster.Choice = null;
            game.TaskQueue.StartEvent();
            Generic.CastSpell.Invoke(caster, game, spell, chosen, option);
            game.DeathProcessingAndAuraUpdate();
            game.TaskQueue.EndEvent();
            while (caster.Choice != null)
            {
                game.TaskQueue.StartEvent();
                Generic.ChoicePick.Invoke(caster, game, caster.Choice.Choices.Choose(game.Random));
                game.ProcessTasks();
                game.TaskQueue.EndEvent();
                game.DeathProcessingAndAuraUpdate();
            }
            caster.Choice = savedChoice;
        }

        /// <summary>
        /// An enchantment that lasts while its source minion is alive (the Fans): it goes when the creator leaves the board, checked on every
        /// death and zone change and at each turn boundary.
        /// </summary>
        internal static CardDef WhileAlive(Enchant enchant)
        {
            var gone = Cust((game, controller, source, target) =>
            {
                if (!(source is Enchantment e)) return;
                if (e.Target?.AppliedEnchantments?.Contains(e) != true) return;
                if (!(e.Creator is Minion m) || m.Zone?.Type != Zone.PLAY || m.IsDead || m.ToBeDestroyed || m.Health <= 0)
                    RemoveEnchantmentTask.Task.Process(game, controller, e, null);
            });
            return new CardDef(new Power
            {
                Enchant = enchant,
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.DEATH) { TriggerSource = TriggerSource.ALL, FastExecution = true, SingleTask = gone },
                    new Trigger(TriggerType.ZONE) { TriggerSource = TriggerSource.ALL, SingleTask = gone },
                    new Trigger(TriggerType.TURN_START) { SingleTask = gone },
                    new Trigger(TriggerType.TURN_END) { SingleTask = gone })
            });
        }

        /// <summary>A card that becomes another after N of its owner's turn ends in the hand (Blossom).</summary>
        internal static Action<Card> Blossom(string blossomId, int turns) => card =>
        {
            card.Implemented = true;
            card.HandProgress = new HandProgressDefinition(blossomId, turns, HandProgressMode.OwnerTurnEnds);
        };
    }
}
