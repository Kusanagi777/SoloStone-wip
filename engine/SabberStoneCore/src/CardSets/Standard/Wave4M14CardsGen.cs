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
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M14: Titans (TTN_ and YOG_ cards; Wave4M14ACardsGen: minions, Wave4M14BCardsGen: spells, weapons and Locations;
    /// this file holds their shared pieces). The Titan minions (three once-each abilities) and the Plague cards are not in this batch.
    /// Spell schools and spells cast come from the cast history; Magnetic minions carry their effect in their own enchantment row.
    /// </summary>
    public static class Wave4M14CardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M14ACardsGen.AddAll(cards);
            Wave4M14BCardsGen.AddAll(cards);
        }

        /// <summary>The spell schools the controller has cast this game.</summary>
        internal static HashSet<int> SchoolsCast(Controller controller) =>
            controller.Game.HistoryFacts.Query.Casts().Where(f => f.ControllerId == controller.Id && f.SpellSchool != 0).Select(f => f.SpellSchool).ToHashSet();

        /// <summary>The spells the controller has cast this game.</summary>
        internal static int SpellsCast(Controller controller) =>
            controller.Game.HistoryFacts.Query.Casts().Count(f => f.ControllerId == controller.Id && f.CasterKind == HistoryCastKind.Player && f.Outcome == HistoryCastOutcome.Completed);

        /// <summary>The enchantment of a Magnetic minion: the source's stats (script data) and the extra effects.</summary>
        internal static CardDef Mag(params IEffect[] extra) => new CardDef(new Power
        {
            Enchant = new Enchant(new IEffect[] { Effects.Attack_N(0), Effects.Health_N(0) }.Concat(extra).ToArray()) { UseScriptTag = true }
        });

        /// <summary>A Location that targets a friendly minion.</summary>
        internal static CardDef FriendlyMinionLocation(Action<Game, Controller, IEntity, IPlayable> body) =>
            new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.Minion,
                    TargetCondition = (c, t) => t.Controller == c,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        body(game, controller, source, target);
                    })
                }
            }) { Configure = card => card.Implemented = true };

        /// <summary>A Sparkbot token (TTN_719t..t7: Divine Shield, Taunt, Rush, Windfury, Poisonous, Elusive, Reborn, Lifesteal), its Magnetic row is e of the same index.</summary>
        internal static string SparkbotId(int index) => "TTN_719t" + (index == 0 ? "" : index.ToString());

        internal static void GetSparkbot(Game game, Controller controller)
        {
            int index = game.Random.Next(8);
            game.OnRandomHappened(true);
            AddCardToHand(controller, Cards.FromId(SparkbotId(index)));
        }
    }
}
