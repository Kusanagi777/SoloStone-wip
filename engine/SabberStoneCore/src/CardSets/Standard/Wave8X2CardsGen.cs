using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M16CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 8, batch X2 (CardSets.Client.AddedCards.Wave8): more cards whose mechanic earlier waves found too large for a batch.
    /// Grunty's targets are picked one Murloc at a time (as the rockets of Goliath, Sneed's Masterpiece, DED_525); the engine rules
    /// (Celestial Aura, Repackage, Pro Gamer, Kil'jaeden's portal) are in <see cref="Wave8Rules"/>.
    /// </summary>
    public static class Wave8X2CardsGen
    {
        private static Action<Game, Controller, IEntity, IPlayable, int[]> GruntyFollow, RoshamboFollow;

        /// <summary>The living enemy minions effects can see.</summary>
        private static List<Minion> EnemyMinions(Controller controller) =>
            controller.Opponent.BoardZone.Interactable.Where(m => !m.IsDead).ToList();

        /// <summary>
        /// SC_013 Grunty: the Murlocs it summoned (ids, left to right) are shot at enemy minions one after the other: the player picks
        /// an enemy minion for each, and the Murloc attacks it (a forced attack, as Mass Hysteria's). One enemy minion is picked
        /// without asking; no enemy minion ends it.
        /// </summary>
        private static void Shoot(Game game, Controller controller, IEntity source, int[] murlocs, Choice parent)
        {
            for (int i = 0; i < murlocs.Length; i++)
            {
                if (!game.IdEntityDic.TryGetValue(murlocs[i], out var entity) || !(entity is Minion murloc)
                    || murloc.Zone != controller.BoardZone || !CombatRules.CanFight(murloc)) continue;
                var targets = EnemyMinions(controller);
                if (targets.Count == 0) return;
                if (targets.Count == 1)
                {
                    EncounterRules.ForcedAttack(murloc, targets[0]);
                    game.DeathProcessingAndAuraUpdate();
                    continue;
                }
                var after = FollowUp(GruntyFollow, murlocs.Skip(i).ToArray(), false);
                var ids = targets.Select(m => m.Id).ToList();
                if (parent == null)
                {
                    if (!Generic.CreateChoice.Invoke(controller, source, ChoiceType.GENERAL, ChoiceAction.STACK, ids)) return;
                    controller.Choice.AfterChooseTask = after;
                }
                else
                    parent.NextChoice = new Choice(controller)
                    {
                        ChoiceType = ChoiceType.GENERAL, ChoiceAction = ChoiceAction.STACK, Choices = ids, SourceId = source.Id, AfterChooseTask = after
                    };
                return;
            }
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            GruntyFollow = Follow("SC_013", (game, controller, source, chosen, data) =>
            {
                if (data.Length == 0) return;
                if (chosen is Minion hit && hit.Zone == controller.Opponent.BoardZone && game.IdEntityDic.TryGetValue(data[0], out var shooter)
                    && shooter is Minion murloc && murloc.Zone == controller.BoardZone)
                {
                    EncounterRules.ForcedAttack(murloc, hit);
                    game.DeathProcessingAndAuraUpdate();
                }
                Shoot(game, controller, source, data.Skip(1).ToArray(), controller.Choice);
            });
            RoshamboFollow = Follow("MIS_916", (game, controller, source, chosen, data) =>
            {
                if (chosen == null || data.Length == 0) return;
                // The challenger is the chooser's opponent: data[0] is the challenger's pick (1 Rock, 2 Paper, 3 Scissors).
                Wave8Rules.RoshamboResult(controller.Opponent, data[0] - 1, Array.IndexOf(Wave8Rules.Roshambo, chosen.Card.Id));
            });

            // GDB_140 SPELL 6 (Paladin, Aura): while you have exactly 1 minion in play, its Attack and Health are 10; lasts 3 turns
            // (a timed Aura of AuraSpellRules; the 10/10 is Wave8Rules.CelestialRefresh, run at every aura update; GDB_140e marks it)
            cards.Add("GDB_140", new CardDef { Configure = card => AuraSpellRules.Declare(card, 3, AuraSpellClock.OwnerEnd) });
            cards.Add("GDB_140e", new CardDef(new Power { Enchant = new Enchant() }));

            // SC_013 MINION 8 3/4 (Neutral, Murloc, Legendary): Battlecry: summon four random Murlocs, then shoot them at enemy minions
            // (you pick the targets): hearthstone.wiki.gg, the player chooses the enemy minions the Murlocs are forced to attack, the
            // attacks left to right
            cards.Add("SC_013", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.MURLOC));
                    var summoned = new List<Minion>();
                    for (int i = 0; i < 4 && !controller.BoardZone.IsFull; i++)
                    {
                        var card = PickOne(game, pool);
                        if (card == null) break;
                        var murloc = Wave4M2CardsGen.Summon(game, controller, source, card.Id);
                        if (murloc != null) summoned.Add(murloc);
                    }
                    game.DeathProcessingAndAuraUpdate();
                    Shoot(game, controller, source, summoned.Where(m => m.Zone == controller.BoardZone).OrderBy(m => m.ZonePosition)
                        .Select(m => m.Id).ToArray(), null);
                })
            }));

            // TOY_879 SPELL 7 (Priest): stuff all minions into a 2-Cost Box (TOY_879t), then shuffle it into the opponent's deck
            cards.Add("TOY_879", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Wave8Rules.Repackage(game, controller, source)) }));
            cards.Add("TOY_879t", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Wave8Rules.Unbox(game, controller, source)) }));

            // MIS_916 MINION 2 2/2 (Neutral): Battlecry: challenge your opponent to a game of Rock-Paper-Scissors; the winner draws 2 cards
            // (your choice now, kept on the Pro Gamer as MIS_916e; the opponent's at the start of their turn, if the Pro Gamer is still
            // in play; a tie does nothing)
            cards.Add("MIS_916", new CardDef(new Power
            {
                PowerTask = new DecisionBattlecryTask("wave8/MIS_916/v1",
                    new DiscoverThenContinueTask(Wave8Rules.Roshambo[0], Wave8Rules.Roshambo[1], Wave8Rules.Roshambo[2]),
                    new CustomTask((g, c, s, t, stack) => Wave8Rules.ProGamerPick(g, c, s, stack.Playables.LastOrDefault())))
            }));
            foreach (string id in Wave8Rules.Roshambo)
                cards.Add(id, new CardDef(new Power()) { Configure = card => card.Implemented = true });
            cards.Add(Wave8Rules.RoshamboMark, new CardDef(new Power
            {
                Enchant = new Enchant() { RemoveWhenPlayed = false },
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    EitherTurn = true,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment mark) || game.CurrentPlayer == controller || !(mark.Target is Minion gamer)
                            || gamer.Zone != controller.BoardZone) return;
                        int mine = mark[GameTag.TAG_SCRIPT_DATA_NUM_1];
                        mark.Remove();
                        Generic.CreateChoiceCards.Invoke(controller.Opponent, gamer, null, ChoiceType.GENERAL, ChoiceAction.STACK,
                            Wave8Rules.Roshambo.Select(Cards.FromId).ToArray(), FollowUp(RoshamboFollow, new[] { mine }));
                    })
                }
            }));

            // GDB_145 MINION 7 7/7 (Neutral, Demon, Legendary): Battlecry: replace your deck with an endless portal of Demons; each turn
            // they gain an additional +2/+2 (Wave8Rules.OpenPortal: 30 random Demons, refilled after each phase; GDB_145e on the player
            // grows them at the end of the player's turns; GDB_145e2 carries the gains)
            cards.Add("GDB_145", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Wave8Rules.OpenPortal(game, controller, source)) }));
            cards.Add("GDB_145e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = Cust((game, controller, source, target) => Wave8Rules.GrowPortal(controller)) }
            }));
            cards.Add(Wave8Rules.PortalBuff, new CardDef(new Power { Enchant = Enchants.Enchants.AddAttackHealthScriptTag }));

            // DEEP_022 SPELL 1 (Rogue): get a random Golden Pirate and Elemental from other classes (Golden: PREMIUM 1)
            cards.Add("DEEP_022", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var race in new[] { Race.PIRATE, Race.ELEMENTAL })
                    {
                        var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(race) && OtherClassCard(controller, c));
                        if (pool.Length == 0 || controller.HandZone.IsFull) continue;
                        var golden = Entity.FromCard(controller, PickOne(game, pool), new EntityData
                        {
                            [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id, [GameTag.PREMIUM] = 1
                        });
                        Generic.AddHandPhase.Invoke(controller, golden);
                    }
                })
            }));
        }
    }
}
