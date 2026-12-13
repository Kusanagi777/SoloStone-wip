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
    /// Cards wave 4, batch M3 (CardSets.Client.AddedCards.Wave4): Madness at the Darkmoon Faire (and its mini-set), Legacy cards, the
    /// Classic-format copy and a few gift and event cards (Wave4M3DarkmoonCardsGen, Wave4M3LegacyCardsGen; this file holds their shared
    /// pieces). Written as batches M1 and M2 wrote theirs: each card from the engine's existing card or task named in its comment.
    /// </summary>
    public static class Wave4M3CardsGen
    {
        /// <summary>The friendly Secrets that triggered this game (Sayge): a triggered Secret is revealed and retired to its owner's
        /// graveyard (SecretTriggerTask, LifecycleRules); a destroyed or stolen one is not revealed. No counter tag, so games without
        /// Sayge keep their state.</summary>
        public static int SecretsTriggered(Controller controller) =>
            controller.GraveyardZone.Count(e => e.Card.IsSecret && e[GameTag.REVEALED] == 1);

        internal static readonly Race[] MinionTypes =
        {
            Race.BEAST, Race.DEMON, Race.DRAGON, Race.DRAENEI, Race.ELEMENTAL, Race.MECHANICAL, Race.MURLOC, Race.NAGA, Race.PIRATE,
            Race.QUILBOAR, Race.TOTEM, Race.UNDEAD
        };

        /// <summary>The enchantment of the row on the target, created by the source (the number goes to its script data).</summary>
        internal static void Enchant(Game game, string enchantmentId, IEntity creator, IEntity target, int num1 = -1, int num2 = -1)
            => Generic.AddEnchantmentBlock(game, Cards.FromId(enchantmentId), (IPlayable)creator, target, num1, num2);

        /// <summary>Summons a copy of the card with the stats set by the enchantment row, right of the source (SPELL side for a spell).</summary>
        internal static Minion SummonWith(Game game, Controller controller, IEntity source, Card card, string enchantmentId, SummonSide side = SummonSide.RIGHT)
        {
            var minion = Wave4M2CardsGen.Summon(game, controller, source, card.Id, side);
            if (minion != null && enchantmentId != null) Enchant(game, enchantmentId, source, minion);
            return minion;
        }

        /// <summary>Discover among up to three different cards of the deck; the chosen one goes through <paramref name="after"/>.</summary>
        /// <remarks>Call it while the definitions are built (a script that runs keeps the task it was given); the follow-up is registered for the snapshot.</remarks>
        internal static ISimpleTask DiscoverFromDeck(Func<IPlayable, bool> filter, Action<Game, Controller, IEntity, IPlayable> after)
        {
            var follow = ChoiceFollows.Register(ChoiceFollows.NextDeckKey(), (g, c, s, chosen, data) => after(g, c, s, chosen));
            return new CustomTask((g, c, s, t, stack) =>
            {
                var remaining = c.DeckZone.Where(p => filter(p)).ToList();
                var picks = new List<int>();
                while (remaining.Count > 0 && picks.Count < 3)
                {
                    var pick = remaining.Choose(g.Random);
                    picks.Add(pick.Id);
                    remaining.RemoveAll(p => p.Card.IsSameCardAs(pick.Card));
                }
                if (picks.Count == 0) return;
                Generic.CreateChoice(c, s, ChoiceType.GENERAL, ChoiceAction.STACK, picks);
                c.Choice.AfterChooseTask = Wave4M4CardsGen.FollowUp(follow);
            });
        }

        /// <summary>Casts a random spell of the filter as the caster, its targets chosen at random (Yogg-Saron's way).</summary>
        internal static void CastRandom(Game game, Controller caster, IEntity source, Func<Card, bool> filter, bool preferEnemies = false)
        {
            var pool = Cards.RandomPool(game, PoolDestination.Other, source);
            var cards = pool.WithoutSource(pool.All.Where(card => card.Type == CardType.SPELL && filter(card) && !card.IsUngeneratedQuest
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
                if (preferEnemies && legal.Any(t => t.Controller != caster)) legal = legal.Where(t => t.Controller != caster).ToList();
                chosen = legal.Count == 0 ? null : legal[rnd.Next(legal.Count)];
                if (chosen != null) spell.CardTarget = chosen.Id;
            }
            else
            {
                var legal = spell.ValidPlayTargets.ToList();
                if (preferEnemies && legal.Any(t => t.Controller != caster)) legal = legal.Where(t => t.Controller != caster).ToList();
                chosen = legal.Count == 0 ? null : legal[rnd.Next(legal.Count)];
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

        internal static readonly SelfCondition NoNeutralInDeck = new SelfCondition(me => !me.Controller.DeckZone.Any(p => p.Card.Class == CardClass.NEUTRAL));

        internal static bool IsOutcast(IEntity e) => e?.Card?[GameTag.OUTCAST] == 1;

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M3DarkmoonCardsGen.AddAll(cards);
            Wave4M3LegacyCardsGen.AddAll(cards);
        }
    }
}
