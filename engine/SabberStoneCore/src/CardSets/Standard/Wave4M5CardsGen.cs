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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M5 (CardSets.Client.AddedCards.Wave4): United in Stormwind (Wave4M5DedCardsGen, Wave4M5StormwindACardsGen,
    /// Wave4M5StormwindBCardsGen; this file holds their shared pieces). Tradeable is a card tag the engine already plays (TradeCardTask);
    /// "After you Trade this" and Auctioneer Jaxon's Discover go through Actions/TradeRules. Comments: id, type, cost/attack/health, the template.
    /// </summary>
    public static class Wave4M5CardsGen
    {
        internal static ISimpleTask Cust(Action<Game, Controller, IEntity, IPlayable> body) =>
            new CustomTask((game, controller, source, target, stack) => body(game, controller, source, target));

        internal static bool IsFireCard(Card c) => SabberStoneCore.CardSets.Client.Sets.ScorchingWinds.IsFireCard(c);
        internal static bool IsFire(IPlayable p) => SabberStoneCore.CardSets.Client.Sets.ScorchingWinds.IsFireSpell(p);
        internal static bool IsFel(IPlayable p) => p is Spell && SabberStoneCore.CardSets.Client.Sets.FelfireBlaze.IsFelCard(p.Card);
        internal static bool IsSi7(Card c) => c[(GameTag)1678] == 1;

        /// <summary>The weapon loses 1 Durability (Celestial Ink Set and the other crafting weapons).</summary>
        internal static void LoseDurability(Game game, Controller controller, IEntity source) =>
            new DamageWeaponTask(false, 1).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });

        /// <summary>The enchantment row on the target (a controller for an effect with a trigger) that ends with the turn.</summary>
        internal static Enchantment TurnEffect(Game game, IEntity source, IEntity target, string enchantmentId, int num1 = -1, int num2 = -1)
        {
            Enchant(game, enchantmentId, source, target, num1, num2);
            var effect = target.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == enchantmentId);
            effect?.ExpireAtEndOfTurn();
            return effect;
        }

        /// <summary>The living characters of the enemy side (minions and hero).</summary>
        internal static List<ICharacter> LivingEnemies(Controller controller) =>
            EnemyCharacters(controller).Where(e => !e.ToBeDestroyed && e.Health > 0 && !(e is Minion m && m.Untouchable)).ToList();

        /// <summary>Damage to a random living enemy (one random pick, told to the match).</summary>
        internal static void DamageRandomEnemy(Game game, Controller controller, IEntity source, int amount, bool spell = false)
        {
            var pick = PickOne(game, LivingEnemies(controller));
            if (pick != null) Generic.DamageCharFunc((IPlayable)source, pick, amount, spell);
        }

        /// <summary>The enchantment row that sets/adds the stats of its script data (num1 Attack, num2 Health).</summary>
        internal static CardDef ScriptStats => new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true } });

        /// <summary>A hand card with a lower Cost by the enchantment row (a cost enchantment of the hand).</summary>
        internal static void ReduceHandCost(Game game, IEntity source, IPlayable card, string enchantmentId, int amount = 1)
        {
            if (card != null) Enchant(game, enchantmentId, source, card, amount);
        }

        /// <summary>
        /// Casts a new copy of the spell card as the controller (Lynessa's way, with Yogg-Saron's target choice): the target is given, or chosen
        /// at random among the legal ones (enemies first with <paramref name="preferEnemies"/>); a Choose One spell takes the given option or a random one.
        /// </summary>
        internal static void Recast(Game game, Controller caster, Card card, int subOption, ICharacter target = null, bool preferEnemies = false)
        {
            var spell = (Spell)Entity.FromCard(caster, card);
            int option = subOption;
            ICharacter chosen = target;
            if (spell.ChooseOne)
            {
                if (option <= 0) { option = 1 + game.Random.Next(spell.ChooseOnePlayables.Length); game.OnRandomHappened(true); }
                if (chosen == null)
                {
                    var profile = Generic.SpellTargetingProfile(spell, option);
                    var legal = profile.ValidPlayTargets.Where(profile.IsValidPlayTarget).ToList();
                    if (preferEnemies && legal.Any(t => t.Controller != caster)) legal = legal.Where(t => t.Controller != caster).ToList();
                    chosen = PickOne(game, legal);
                }
            }
            else if (chosen == null)
            {
                var legal = spell.ValidPlayTargets.ToList();
                if (preferEnemies && legal.Any(t => t.Controller != caster)) legal = legal.Where(t => t.Controller != caster).ToList();
                chosen = PickOne(game, legal);
                if (chosen == null && card.MustHaveTargetToPlay) return;
            }
            if (chosen != null) spell.CardTarget = chosen.Id;
            Choice saved = caster.Choice;
            caster.Choice = null;
            game.TaskQueue.StartEvent();
            using (var cast = game.Facts.Cast(spell, HistoryCastKind.Repeat))
            {
                cast.AllowBodyClaim = true;
                Generic.CastSpell.Invoke(caster, game, spell, chosen, option);
                cast.Complete();
            }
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
            caster.Choice = saved;
        }

        /// <summary>Repeats the Battlecry of the card for the source (Shudderwock's way: a random legal target).</summary>
        internal static void RepeatBattlecry(Game game, Controller c, IEntity source, Card card)
        {
            if (card == null) return;
            var entity = (Playable)Entity.FromCard(c, card);
            ICharacter randTarget = entity.GetRandomValidTarget();
            if (card.MustHaveTargetToPlay && randTarget == null) return;
            game.TaskQueue.StartEvent();
            entity.ActivateTask(PowerActivation.POWER, randTarget, 0, (IPlayable)source);
            game.ProcessTasks();
            game.TaskQueue.EndEvent();
            game.DeathProcessingAndAuraUpdate();
            while (c.Choice != null)
            {
                game.TaskQueue.StartEvent();
                Generic.ChoicePick.Invoke(c, game, c.Choice.Choices.Choose(game.Random));
                game.ProcessTasks();
                game.TaskQueue.EndEvent();
                game.DeathProcessingAndAuraUpdate();
            }
        }

        /// <summary>The friendly characters that can take a damage amount at random (for effects that "fight").</summary>
        internal static void Fight(Game game, IPlayable source, Minion a, Minion b)
        {
            int da = a.AttackDamage, db = b.AttackDamage;
            Generic.DamageCharFunc(a, b, da, false);
            Generic.DamageCharFunc(b, a, db, false);
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M5DedCardsGen.AddAll(cards);
            Wave4M5StormwindACardsGen.AddAll(cards);
            Wave4M5StormwindBCardsGen.AddAll(cards);
        }
    }
}
