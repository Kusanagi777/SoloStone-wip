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
using static SabberStoneCore.CardSets.Standard.Wave4M17CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L4CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L4, part A: Whizbang's Workshop (MIS_ and TOY_) cards that wave 4's batch M15 left out.</summary>
    public static class Wave6L4ACardsGen
    {
        private static readonly string[] Junk = { "GAME_005", "WW_001t", "EX1_014t", "CS2_082" };
        private static Action<Game, Controller, IEntity, IPlayable, int[]> DelayedFollow, ReturnFollow;

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // MIS_027 SPELL 3 (Warlock, Rare): deal 2 damage to a minion; repeat to the left or right (one side, at random when both exist), 1 more each time
            cards.Add("MIS_027", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion start)) return;
                    var board = start.Controller.BoardZone.ToList();
                    int at = board.IndexOf(start);
                    if (at < 0) return;
                    var sides = new List<int>();
                    if (at > 0 && !board[at - 1].Untouchable) sides.Add(-1);
                    if (at < board.Count - 1 && !board[at + 1].Untouchable) sides.Add(1);
                    int step = sides.Count == 0 ? 0 : sides.Count == 1 ? sides[0] : RandomSide(game);
                    int amount = 2;
                    Dmg(source, start, amount);
                    for (int i = at + step; step != 0 && i >= 0 && i < board.Count && !board[i].Untouchable; i += step) Dmg(source, board[i], ++amount);
                })
            }));

            // MIS_102 SPELL 3 (Demon Hunter, Common): Discover a friendly Deathrattle card you've played this game; trigger its Deathrattle
            ReturnFollow = Follow("MIS_102", (game, controller, source, chosen, data) =>
            {
                var card = chosen?.Card;
                if (card?.Power?.DeathrattleTask == null) return;
                // the Deathrattle of a card that is not on the board runs with a stand-in of the card at the right end of the board
                IEntity runner = source;
                if (card.Type == CardType.MINION)
                {
                    var stand = (Minion)Entity.FromCard(controller, card, null, controller.SetasideZone);
                    stand.LastBoardPosition = controller.BoardZone.Count;
                    runner = stand;
                }
                try { card.Power.DeathrattleTask.Process(game, controller, runner, null, new TaskStack { Playables = new List<IPlayable>() }); }
                catch (NotImplementedException) { }
            });
            cards.Add("MIS_102", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = controller.PlayHistory.ToList().Select(e => e.SourceCard).Where(c => c != null && c[GameTag.DEATHRATTLE] == 1 && c.Power?.DeathrattleTask != null)
                        .GroupBy(c => c.Id).Select(g => g.First()).ToArray();
                    var offers = Offer(game, pool);
                    if (offers.Length == 0) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers, FollowUp(ReturnFollow));
                    if (controller.Choice != null) game.Facts.MarkDiscover(controller);
                })
            }) { Configure = UsesHistory });

            // MIS_305 SPELL 4 (Priest, Rare): Discover and summon a minion that costs (8) or more; it goes Dormant for 2 turns
            DelayedFollow = Follow("MIS_305", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                var minion = Summon(game, controller, source, chosen.Card.Id, SummonSide.RIGHT);
                if (minion != null) DormantRules.Make(minion, 2, "MIS_305e2", source);
            });
            cards.Add("MIS_305", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var offers = Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost >= 8));
                    if (offers.Length == 0) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers, FollowUp(DelayedFollow));
                    if (controller.Choice != null) game.Facts.MarkDiscover(controller);
                })
            }));
            cards.Add("MIS_305e", new CardDef());
            cards.Add("MIS_305e2", DormantRow());

            // MIS_706 MINION 3 3/? (Rogue, Beast, Rare): Battlecry and Deathrattle: add a random piece of junk to your hand (a Coin, Rock, Banana, or Knife)
            var junk = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId(PickOne(game, Junk))));
            cards.Add("MIS_706", new CardDef(new Power { PowerTask = junk, DeathrattleTask = junk }));

            // MIS_902 SPELL 2 (Warrior, Common): lose up to 5 Armor; your next Mech costs that much less (MIS_902e)
            cards.Add("MIS_902", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int lost = Math.Min(5, controller.Hero.Armor);
                    if (lost <= 0) return;
                    controller.Hero.Armor -= lost;
                    NextCostsMuchLess(game, controller, source, "MIS_902e", lost, CardType.MINION, Race.MECHANICAL, false);
                })
            }));
            cards.Add("MIS_902e", RuleRow(false));

            // MIS_914 MINION 5 4/? (Hunter, Beast, Legendary): Battlecry: recast every friendly Secret that triggered this game
            cards.Add("MIS_914", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var secret in controller.GraveyardZone.Where(e => e.Card.IsSecret && e[GameTag.REVEALED] == 1).Select(e => e.Card).ToList())
                        Replay(game, controller, source, secret);
                })
            }));

            // TOY_385 MINION 5 4/5 (Priest, Dragon, Legendary): Battlecry: once per game, if you've played 8 other Dragons, take an extra turn
            cards.Add("TOY_385", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller[OnceZarimi] != 0) return;
                    int dragons = game.HistoryFacts.Query.Plays().Count(f => f.ControllerId == controller.Id && f.EntityId != source.Id && f.CardType == CardType.MINION
                        && Cards.FromAssetId(f.DbfId)?.IsRace(Race.DRAGON) == true);
                    if (dragons < 8) return;
                    controller[OnceZarimi] = 1;
                    new ExtraTurnEffectTask().Process(game, controller, source, null, new TaskStack());
                })
            }) { Configure = UsesHistory });

            // TOY_388 MINION 4 4/? (Priest, Epic): Battlecry: draw a minion; transform it into a random Legendary one (keeping its original stats and Cost)
            cards.Add("TOY_388", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion) as Minion;
                    if (drawn == null || drawn.Zone != controller.HandZone) return;
                    var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Rarity == Rarity.LEGENDARY));
                    if (pick == null) return;
                    int attack = drawn.AttackDamage, health = drawn.BaseHealth, cost = drawn.Cost;
                    var changed = Generic.ChangeEntityBlock(controller, drawn, pick, true);
                    if (changed == null) return;
                    Enchant(game, "TOY_388e2", source, changed, attack, health);
                    Enchant(game, "TOY_388e3", source, changed, cost);
                })
            }));
            cards.Add("TOY_388e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0), Effects.SetMaxHealth(0)) { UseScriptTag = true } }));
            cards.Add("TOY_388e3", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } }));

            // TOY_501 MINION 6 5/5 (Shaman, Legendary, Miniaturize): Battlecry: your next Battlecry triggers 3 times, but can't damage the enemy hero (TOY_501e)
            Func<CardDef> shudder = () => new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Enchant(game, "TOY_501e", source, controller, source.Id))
            });
            cards.Add("TOY_501", shudder());
            cards.Add("TOY_501t", shudder());
            MiniaturizeRules.Declare("TOY_501", "TOY_501t");
            cards.Add("TOY_501e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.EXTRA_BATTLECRIES_ADDITIONAL, EffectOperator.ADD, 2)),
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || target == null || target.Id == e[GameTag.TAG_SCRIPT_DATA_NUM_1]) return;
                        bool battlecry = target is Minion m ? m.HasBattleCry : (target is Weapon || target is Hero) && target.Card[GameTag.BATTLECRY] == 1;
                        if (battlecry) e.Remove();
                    })
                }
            }));

            // TOY_509 MINION 6 5/? (Neutral, Mech, Rare, Tradeable): Battlecry: deal 1 damage to all enemy minions (1 more per Trade)
            CountTrades("TOY_509");
            cards.Add("TOY_509", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = TradeLevel(source);
                    foreach (var m in controller.Opponent.BoardZone.ToArray()) Dmg(source, m, n, false);
                })
            }));

            // TOY_512 LOCATION 3 (Rogue, Rare): the next minion you summon this turn has its stats set to 4/4 (TOY_512e1 on you, TOY_512e on the minion)
            cards.Add("TOY_512", LocationNoTarget((game, controller, source, target) => TurnEffect(game, source, controller, "TOY_512e1")));
            cards.Add("TOY_512e1", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.SUMMON)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || !(EventSource(game) is Minion summoned)) return;
                        Enchant(game, "TOY_512e", e, summoned);
                        e.Remove();
                    })
                }
            }));
            cards.Add("TOY_512e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(4)) }));

            // TOY_520 MINION 3 2/? (Neutral, Demon, Rare): Battlecry: cast 2 random Secrets; at the start of your turn, destroy them (TOY_520e)
            cards.Add("TOY_520", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var before = controller.SecretZone.Select(s => s.Id).ToHashSet();
                    for (int i = 0; i < 2; i++)
                    {
                        var have = controller.SecretZone.Select(s => s.Card.Id).ToHashSet();
                        var pool = SecretsOf(game, source, c => !have.Contains(c.Id));
                        if (pool.Length == 0 || controller.SecretZone.Count >= 5) break;
                        Replay(game, controller, source, PickOne(game, pool));
                    }
                    foreach (var secret in controller.SecretZone.Where(s => !before.Contains(s.Id)).ToArray())
                        Enchant(game, "TOY_520e", source, controller, secret.Id);
                })
            }));
            cards.Add("TOY_520e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        if (game.IdEntityDic.TryGetValue(e[GameTag.TAG_SCRIPT_DATA_NUM_1], out var found) && found is Spell secret && secret.Zone == controller.SecretZone)
                        {
                            secret.ActivatedTrigger?.Remove();
                            controller.GraveyardZone.Add(controller.SecretZone.Remove(secret));
                        }
                        e.Remove();
                    })
                }
            }));

            // TOY_527 SPELL 3 (Warlock, Epic): give a friendly minion "Deathrattle: Summon two copies of this minion that are Dormant for 2 turns" (TOY_527e)
            cards.Add("TOY_527", new CardDef(FriendlyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is Minion m) Enchant(game, "TOY_527e", source, m); })
            }));
            cards.Add("TOY_527e", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion dead)) return;
                    for (int i = 0; i < 2; i++)
                    {
                        var known = controller.BoardZone.Select(m => m.Id).ToHashSet();
                        new SummonCopyTask(EntityType.SOURCE, false, false, SummonSide.DEATHRATTLE).Process(game, controller, dead, null, new TaskStack { Playables = new List<IPlayable>() });
                        foreach (var copy in controller.BoardZone.Where(m => !known.Contains(m.Id)).ToArray()) DormantRules.Make(copy, 2, "TOY_527e1", dead);
                    }
                })
            }));
            cards.Add("TOY_527e1", DormantRow());

            // TOY_528 MINION 3 2/? (Neutral, Mech): your Hero Power triggers twice (RepeatRules.DoublesHeroPower)
            cards.Add("TOY_528", new CardDef(new Power()) { Configure = card => card.Implemented = true });

            // TOY_530 MINION 25 8/? (Neutral, Mech, Epic): costs (1) less for each card you've drawn this game
            cards.Add("TOY_530", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.HandEntries().Count(f => f.ControllerId == p.Controller.Id
                    && (f.EntryKind == HistoryHandEntryKind.Draw || f.EntryKind == HistoryHandEntryKind.TurnStartDraw)))
            }) { Configure = UsesHistory });

            // TOY_645 SPELL 2 (Demon Hunter, Rare): Spellstone: draw 1 card; attack with your hero 2 times to upgrade (TOY_645t draws 2, TOY_645t1 draws 3)
            cards.Add("TOY_645", new CardDef(new Power { PowerTask = new DrawTask(1), Trigger = HeroAttackStone("TOY_645t", 2) }));
            cards.Add("TOY_645t", new CardDef(new Power { PowerTask = new DrawTask(2), Trigger = HeroAttackStone("TOY_645t1", 2) }));
            cards.Add("TOY_645t1", new CardDef(new Power { PowerTask = new DrawTask(3) }));

            // TOY_647 MINION 8 12/? (Demon Hunter, Demon, Legendary): Dormant for 2 turns; while Dormant, deal 3 damage to all enemies at the end of your turn
            cards.Add("TOY_647", new CardDef { Configure = card => card.Dormant = new DormantDefinition(2, "TOY_647e2", whileDormantId: "TOY_647e3") });
            cards.Add("TOY_647e2", DormantRow());
            cards.Add("TOY_647e3", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || !(e.Target is Minion sleeper) || !sleeper.IsDormant) return;
                        foreach (var enemy in LivingEnemies(controller)) Dmg(sleeper, enemy, 3, false);
                    })
                }
            }));

            // TOY_800 SPELL 4 (Druid, Rare): deal 2 damage; your next card this turn costs that much less (TOY_800e1)
            cards.Add("TOY_800", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int amount = SpellDamageRules.Amount((IPlayable)source, 2);
                    if (target is ICharacter victim) Dmg(source, victim, 2);
                    NextCostsMuchLess(game, controller, source, "TOY_800e1", amount, null, null, true);
                })
            }));
            cards.Add("TOY_800e1", RuleRow(true));

            // TOY_802 MINION 2 2/? (Druid, Rare, Tradeable): Battlecry: refresh 1 Mana Crystal (1 more per Trade)
            CountTrades("TOY_802");
            cards.Add("TOY_802", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => controller.UsedMana = Math.Max(0, controller.UsedMana - TradeLevel(source)))
            }));

            // TOY_803 MINION 1 1/1 (Druid, Epic): Deathrattle: your Jade Displays have +1/+1 this game; shuffle 2 of them into your deck
            cards.Add("TOY_803", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) controller.DeckZone.AddGenerated(Cards.FromId("TOY_803"), source, shuffle: true);
                    var displays = controller.HandZone.Cast<IPlayable>().Concat(controller.DeckZone).Concat(controller.BoardZone).Where(p => p.Card.Id == "TOY_803" && p != source).ToArray();
                    foreach (var display in displays) Enchant(game, "TOY_803e2", source, display);
                })
            }));
            cards.Add("TOY_803e", new CardDef());
            cards.Add("TOY_803e2", PlusPlus(1));

            // TOY_807 MINION 7 6/? (Druid, Legendary): Spell Damage +1; your spells get double bonus from Spell Damage (SpellDamageRules)
            cards.Add("TOY_807", new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.Tags[GameTag.SPELLPOWER] = 1; card.SpellPower = 1; } });

            // TOY_809 MINION 3 3/3 (Paladin, Epic): Battlecry: increase the duration of Auras in your hand, deck, and battlefield by 1
            cards.Add("TOY_809", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var auras = controller.HandZone.Cast<IPlayable>().Concat(controller.DeckZone).Concat(controller.SecretZone).OfType<Spell>().Where(s => s.Card[(GameTag)3429] == 1).ToArray();
                    foreach (var aura in auras)
                    {
                        try { AuraSpellRules.Extend(aura, 1); } catch (ArgumentException) { }
                    }
                })
            }));

            // TOY_823 MINION 3 3/? (Death Knight, Naga, Epic): Battlecry: if your deck started with a Blood, Frost, or Unholy card, gain Lifesteal, Reborn, or Rush respectively
            cards.Add("TOY_823", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion me)) return;
                    var start = StartCards(controller);
                    if (start.Any(c => c[GameTag.COST_BLOOD] > 0)) me[GameTag.LIFESTEAL] = 1;
                    if (start.Any(c => c[GameTag.COST_FROST] > 0)) me[GameTag.REBORN] = 1;
                    if (start.Any(c => c[GameTag.COST_UNHOLY] > 0)) GrantRush(me);
                })
            }));

            // TOY_825 SPELL 1 (Death Knight, Rare): Spellstone: give Undead in your hand +1/+1; gain 5 Corpses to upgrade (+2/+2, then +3/+3)
            Func<int, string, Power> soulbind = (n, row) => new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.HandZone.OfType<Minion>().Where(x => x.Card.IsRace(Race.UNDEAD)).ToArray()) Enchant(game, row, source, m);
                })
            };
            cards.Add("TOY_825", new CardDef(soulbind(1, "TOY_825e")));
            cards.Add("TOY_825t", new CardDef(soulbind(2, "TOY_825e2")));
            cards.Add("TOY_825t2", new CardDef(soulbind(3, "TOY_825e3")));
            cards.Add("TOY_825e", PlusPlus(1));
            cards.Add("TOY_825e2", PlusPlus(2));
            cards.Add("TOY_825e3", PlusPlus(3));
            CorpseStones(new Dictionary<string, string> { ["TOY_825"] = "TOY_825t", ["TOY_825t"] = "TOY_825t2" });

            // TOY_866 MINION 1 3/? (Neutral, Beast, Epic): starts Dormant; after 7 minions die, awaken
            cards.Add("TOY_866", new CardDef { Configure = card => card.Dormant = new DormantDefinition(null, "TOY_866e",
                awakenCondition: new SelfCondition(me => DeathsSinceSummoned(me) >= 7)) });
            cards.Add("TOY_866e", DormantRow());

            // TOY_880 MINION 6 3/? (Paladin, Rare, Tradeable): Battlecry: summon 1 copy of this minion (1 more per Trade)
            CountTrades("TOY_880");
            cards.Add("TOY_880", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion me)) return;
                    for (int i = 0; i < TradeLevel(source); i++)
                    {
                        var copy = Summon(game, controller, source, me.Card.Id, SummonSide.RIGHT);
                        if (copy == null) break;
                    }
                })
            }));

            // TOY_882 MINION 3 2/? (Paladin, Draenei? , Rare): Battlecry: draw a Divine Shield minion and an Aura
            cards.Add("TOY_882", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    DrawWhere(game, controller, p => p is Minion && p.Card[GameTag.DIVINE_SHIELD] == 1);
                    DrawWhere(game, controller, p => p is Spell && p.Card[(GameTag)3429] == 1);
                })
            }));

            // TOY_943 MINION 3 2/? (Neutral, Common): after you play the left- or right-most card in your hand, deal 1 damage to a random enemy
            cards.Add("TOY_943", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (controller.PlayHistory.Count == 0) return;
                        var entry = controller.PlayHistory[controller.PlayHistory.Count - 1];
                        if (entry.HandPosition < 0 || entry.SourceId != target?.Id) return;
                        if (entry.HandPosition == 0 || entry.HandPosition == entry.HandCount - 1) DamageRandomEnemy(game, controller, source, 1);
                    })
                }
            }));
        }

        private static int RandomSide(Game game)
        {
            int side = game.Random.Next(2) == 0 ? -1 : 1;
            game.OnRandomHappened(true);
            return side;
        }

        private const GameTag OnceZarimi = (GameTag)35220;

        private static int DeathsSinceSummoned(IPlayable me)
        {
            var q = me.Game.HistoryFacts.Query;
            long since = q.Summons().LastOrDefault(f => f.EntityId == me.Id)?.Sequence ?? 0;
            return q.Deaths().Count(f => f.Sequence > since);
        }
    }
}
