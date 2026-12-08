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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M6 (see <see cref="Wave4M6CardsGen"/>).</summary>
    public static class Wave4M6HeroesCardsGen
    {
        private static ISimpleTask Flip(string heroPowerId) => Cust((game, controller, source, target) =>
            new ReplaceHeroPower(Cards.FromId(heroPowerId)).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() }));

        private static CardDef Power2(Dictionary<PlayReq, int> reqs, ISimpleTask task) => new CardDef(reqs, new Power { PowerTask = task });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // AV_200 HERO 7 (Mage, Legendary): Battlecry: recast a spell from each spell school you've cast this game
            cards.Add("AV_200", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var cast = CastSpells(game, controller).Where(c => c[GameTag.SPELL_SCHOOL] != 0).GroupBy(c => c[GameTag.SPELL_SCHOOL]).ToList();
                    foreach (var school in cast)
                        Recast(game, controller, PickOne(game, school.ToList()), 0, null, true);
                })
            }) { Configure = card => card.ConsumesHistory = true });
            // AV_200p2 HEROPOWER 2 (Mage): deal 2 damage (script data 1); Honorable Kill: gain +2 damage
            cards.Add("AV_200p2", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, Math.Max(2, source[GameTag.TAG_SCRIPT_DATA_NUM_1]), true);
                }),
                // Honorable Kill (Actions/HonorableKillRules): the damage grows by 2 for the rest of the game
                HonorableKillTask = Cust((game, controller, source, victim) => source[GameTag.TAG_SCRIPT_DATA_NUM_1] = Math.Max(2, source[GameTag.TAG_SCRIPT_DATA_NUM_1]) + 2)
            }));
            // AV_203 HERO 8 (Rogue, Legendary): Battlecry: return all minions to their owner's hands; summon two 4/2 Shadows with Stealth (AV_203t)
            cards.Add("AV_203", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ReturnHandTask(EntityType.ALLMINIONS),
                    new SummonTask("AV_203t", 2, SummonSide.DEFAULT))
            }));
            cards.Add("AV_203t", new CardDef());
            // AV_203p HEROPOWER 2 (Rogue): the next card you play this turn costs (2) less (AV_203pe's hand aura)
            cards.Add("AV_203p", new CardDef(new Power { PowerTask = new AddEnchantmentTask("AV_203pe", EntityType.CONTROLLER) }));
            cards.Add("AV_203pe", Wave4M6AlteracBCardsGen.NextCardCostsLess(2, me => me is IPlayable, true));
            // AV_207 HERO 8 (Priest, Legendary): Battlecry: trigger the Deathrattle of every friendly minion that died this game
            cards.Add("AV_207", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var dead = game.HistoryFacts.Query.Deaths().Where(f => f.ControllerId == controller.Id && f.DefinitionKnown && f.Definition.ReadDefinition().Deathrattle).ToList();
                    foreach (var fact in dead)
                    {
                        var ghost = (Minion)Entity.FromCard(controller, fact.Definition.ReadDefinition());
                        game.TaskQueue.StartEvent();
                        ghost.ActivateTask(PowerActivation.DEATHRATTLE, fromDeath: false);
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                    }
                })
            }) { Configure = card => card.ConsumesHistory = true });
            // AV_207p HEROPOWER 2 (Priest): restore 5 Health; flips each turn into AV_207p2 (deal 5 damage), which flips back
            cards.Add("AV_207p", new CardDef(AnyTarget, new Power
            {
                PowerTask = new HealTask(5, EntityType.TARGET),
                Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = Flip("AV_207p2") }
            }));
            cards.Add("AV_207p2", new CardDef(AnyTarget, new Power
            {
                PowerTask = new DamageTask(5, EntityType.TARGET, true),
                Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = Flip("AV_207p") }
            }));
            // AV_316 HERO 6 (Warlock, Legendary): Battlecry: 3 damage to all minions; shuffle 3 Rifts into your deck; draw 3 cards
            cards.Add("AV_316", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DamageTask(3, EntityType.ALLMINIONS),
                    new AddCardTo(FelRift, EntityType.DECK, 3),
                    new DrawTask(3))
            }));
            // AV_316hp HEROPOWER 2 (Warlock): shuffle a Rift into your deck; draw a card
            cards.Add("AV_316hp", new CardDef(new Power { PowerTask = ComplexTask.Create(new AddCardTo(FelRift, EntityType.DECK), new DrawTask()) }));
            // AV_316t4 SPELL 3: Fel Rift, casts when drawn: summon a 3/3 Dread Imp
            var imp = new SummonTask(DreadImp, SummonSide.SPELL);
            cards.Add("AV_316t4", new CardDef(new Power { TopdeckTask = imp, PowerTask = imp }));
        }
    }
}
