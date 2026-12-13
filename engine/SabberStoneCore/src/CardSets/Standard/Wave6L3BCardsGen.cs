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
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M17CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L3CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L3, part B: the StarCraft cards (SC_) of The Great Dark Beyond.</summary>
    public static class Wave6L3BCardsGen
    {
        private static bool IsTemplar(IPlayable p) => p is Minion && (p.Card.Id == "SC_752" || p.Card.Id == "SC_765");

        /// <summary>"Play another Templar to merge into an Archon": the Templar just played and the one already on the board become one Archon.</summary>
        private static void MergeTemplars(Game game, Controller controller, IEntity source)
        {
            if (!(source is Minion self) || self.Zone != controller.BoardZone) return;
            var other = controller.BoardZone.FirstOrDefault(m => m.Id != self.Id && IsTemplar(m) && !m.ToBeDestroyed);
            if (other == null) return;
            Generic.RemoveFromZone(controller, other);
            controller.SetasideZone.Add(other);
            Generic.ChangeEntityBlock(controller, self, Cards.FromId("SC_671t1"), true);
        }

        private static CardDef Templar(Dictionary<PlayReq, int> reqs, Action<Game, Controller, IEntity, IPlayable> effect) => new CardDef(reqs, new Power
        {
            PowerTask = Cust((game, controller, source, target) =>
            {
                effect(game, controller, source, target);
                MergeTemplars(game, controller, source);
            })
        });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // SC_000 LOCATION 1 (Zerg): Get a 1/1 Zergling. Deathrattle: your Zerg minions have Rush this turn (SC_000te)
            cards.Add("SC_000", new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.None,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        AddCardToHand(controller, Cards.FromId("SC_010"));
                    })
                },
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    TurnEffect(game, source, controller, "SC_000te");
                })
            }) { Configure = card => card.Implemented = true });
            cards.Add("SC_000te", new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.Rush) { Restless = true, Condition = new SelfCondition(me => IsZerg(me)) },
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
            }));
            cards.Add("SC_000te2", new CardDef());

            // SC_002 MINION 3 4/? (Death Knight, Zerg): Deathrattle: your Zerg minions have +1 Attack for the rest of the game (SC_002e)
            cards.Add("SC_002", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) => Enchant(game, "SC_002e", source, controller))
            }));
            cards.Add("SC_002e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.Attack_N(1)) { Restless = true, Condition = new SelfCondition(me => IsZerg(me)) }
            }));
            cards.Add("SC_002e2", new CardDef());

            // SC_003 MINION 3 2/5 (Zerg): at the end of your turn, get a Larva (SC_003t)
            cards.Add("SC_003", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("SC_003t")))
                }
            }));
            // SC_003t MINION 1 1/1 (Zerg): each turn this is in your hand, transform it into a random Zerg minion (SC_003te)
            Shifter(cards, "SC_003t", "SC_003te", null, held => FamilyPool(held, CardType.MINION, IsZergCard));

            // SC_004 HERO 7 (Zerg, Legendary): Battlecry: summon two 2/5 Hive Queens; deal 3 damage to all enemies
            cards.Add("SC_004", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "SC_003", SummonSide.SPELL);
                    Summon(game, controller, source, "SC_003", SummonSide.SPELL);
                    foreach (var e in LivingEnemies(controller)) Dmg(source, e, 3, false);
                })
            }));
            // SC_004hp HEROPOWER 2: Ravage: deal 3 damage randomly split among all enemies, 1 more for each Zerg minion you control
            cards.Add("SC_004hp", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int points = 3 + controller.BoardZone.Count(m => IsZerg(m));
                    for (int i = 0; i < points; i++) DamageRandomEnemy(game, controller, source, 1, false);
                })
            }));

            // SC_011 SPELL 2 (Zerg): your Zerg minions have +1 Attack and Rush; lasts 3 turns (SC_011e)
            cards.Add("SC_011", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, "SC_011e", source, controller, 3);
                })
            }));
            cards.Add("SC_011e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.Attack_N(1), Effects.Rush) { Restless = true, Condition = new SelfCondition(me => IsZerg(me)) },
                Trigger = LastsTurns()
            }));

            // SC_018 MINION 4 5/? (Death Knight, Zerg): Battlecry: summon a minion from your opponent's hand; your other Zerg minions gain Reborn and attack it
            cards.Add("SC_018", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var opponent = controller.Opponent;
                    var pick = PickOne(game, opponent.HandZone.Where(p => p is Minion).ToList());
                    if (pick == null) return;
                    var summoned = SummonFor(game, controller, source, pick.Card.Id);
                    if (summoned == null) return;
                    opponent.HandZone.Remove(pick);
                    opponent.SetasideZone.Add(pick);
                    foreach (var zerg in controller.BoardZone.Where(m => m.Id != source.Id && IsZerg(m)).ToArray())
                    {
                        zerg[GameTag.REBORN] = 1;
                        if (summoned.ToBeDestroyed || summoned.Zone?.Type != Zone.PLAY || game.State == State.COMPLETE) continue;
                        game.TaskQueue.StartEvent();
                        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, zerg, summoned, new TaskStack { Playables = new List<IPlayable>() });
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                    }
                })
            }));

            // SC_019 LOCATION 3 (Warlock, Zerg): deal 1 damage to all enemies. Deathrattle: summon an 8/8 Ultralisk with Rush
            cards.Add("SC_019", new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.None,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        foreach (var e in LivingEnemies(controller)) Dmg(source, e, 1, false);
                    })
                },
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var m = Summon(game, controller, source, "SC_006", SummonSide.DEATHRATTLE);
                    if (m != null) GrantRush(m);
                })
            }) { Configure = card => card.Implemented = true });

            // SC_006 MINION 8 8/8 (Zerg): Rush (the Ultralisk of SC_019); SC_671t1 MINION 8 8/8 (Protoss): the Archon the Templars merge into
            cards.Add("SC_006", new CardDef());
            cards.Add("SC_671t1", new CardDef());

            // SC_020 SPELL 1 (Warlock, Zerg): remove 1 Durability from a friendly Location to restore 8 Health to your hero
            cards.Add("SC_020", new CardDef(new Power
            {
                BattlecryLocationTarget = LocationTargetKind.FriendlyLocation,
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var chosen = target ?? (source is IPlayable sp && sp.CardTarget != 0 && game.IdEntityDic.TryGetValue(sp.CardTarget, out var found) ? found as IPlayable : null);
                    if (!(chosen is BoardObject location) || location.Controller != controller) return;
                    location[GameTag.DAMAGE]++;
                    if (location.Durability <= 0) location.Destroy();
                    Heal(source, controller.Hero, 8);
                })
            }));

            // SC_022 MINION 4 5/? (Demon Hunter, Zerg): also damages minions next to whomever this attacks (and the enemy hero if a neighbour is missing)
            cards.Add("SC_022", new CardDef(new Power()) { Configure = card =>
            {
                card.Implemented = true;
                card.Tags[CombatRules.Cleave] = 1;
                card.CleavesToHero = true;
            } });

            // SC_752 MINION 6 5/6 (Rogue, Protoss): Stealth. Battlecry: destroy an enemy minion. Play another Templar to merge into an Archon
            cards.Add("SC_752", Templar(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), (game, controller, source, target) =>
            {
                if (target is Minion m && m.Controller != controller && !m.ToBeDestroyed) m.Destroy();
            }));
            // SC_765 MINION 6 3/6 (Rogue, Protoss): Battlecry: deal 2 damage to all enemies. Play another Templar to merge into an Archon
            cards.Add("SC_765", Templar(null, (game, controller, source, target) =>
            {
                foreach (var e in LivingEnemies(controller)) Dmg(source, e, 2, false);
            }));

            // SC_754 HERO 7 (Protoss, Legendary): Battlecry: summon two 3/4 Zealots with Charge; your Protoss minions cost (2) less this game (SC_754e)
            cards.Add("SC_754", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) Summon(game, controller, source, "SC_751t", SummonSide.SPELL);
                    Enchant(game, "SC_754e", source, controller);
                })
            }));
            cards.Add("SC_754e", CostsLessThisGame(p => p is Minion && IsProtoss(p), 2));
            // SC_754p HEROPOWER 2: Twin Blades: give a friendly minion and your hero +1 Attack this turn and Divine Shield
            cards.Add("SC_754p", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m)
                    {
                        Enchant(game, "TTN_811e1", source, m, 1, 0);
                        m.HasDivineShield = true;
                    }
                    Enchant(game, "TTN_811e1", source, controller.Hero, 1, 0);
                    controller.Hero.HasDivineShield = true;
                })
            }));

            // SC_757 SPELL 1 (Priest, Protoss): summon a copy of a friendly Protoss minion; it takes double damage (SC_757e, Wave6Rules.Outgoing)
            cards.Add("SC_757", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m) || m.Controller != controller) return;
                    var local = new TaskStack { Playables = new List<IPlayable>() };
                    new SummonCopyTask(EntityType.TARGET, false, true, SummonSide.SPELL).Process(game, controller, source, m, local);
                    if (local.Playables.LastOrDefault() is Minion copy) Enchant(game, "SC_757e", source, copy);
                })
            }) { Configure = card => card.SourceTargetingPredicate = (_, t) => IsProtoss(t) });
            cards.Add("SC_757e", new CardDef(new Power { Enchant = new Enchant() }));

            // SC_758 MINION 12 9/? (Mage, Mech, Protoss): Battlecry: deal 1 damage to all enemies, twice (1 more for each Protoss spell you cast this game)
            cards.Add("SC_758", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int amount = 1 + controller.PlayHistory.Count(e => e.SourceCard != null && e.SourceCard.Type == CardType.SPELL && IsProtossCard(e.SourceCard));
                    for (int i = 0; i < 2; i++)
                        foreach (var e in LivingEnemies(controller)) Dmg(source, e, amount, false);
                })
            }));
        }
    }
}
