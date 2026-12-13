using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Costs;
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
using static SabberStoneCore.CardSets.Standard.Wave4M7PathCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M7: March of the Lich King, part 2 (Druid, Hunter, Paladin, Neutral, the rest of the Priest, Shaman and Warrior cards).</summary>
    public static class Wave4M7LichKingBCardsGen
    {
        private static int DamagedFriendly(Controller c) =>
            c.BoardZone.Count(m => m.Damage > 0) + (c.Hero.Damage > 0 ? 1 : 0);

        private static bool IsArcane(IPlayable p) => p is Spell && p.Card[GameTag.SPELL_SCHOOL] == 1;

        private static CardDef Plus(int atk, int hp) => new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(atk), Effects.Health_N(hp)) });

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // RLK_533 SPELL 3 (Warlock): draw 3 cards; choose one to discard
            var rlk533 = Follow("RLK_533", (g, c, s, chosen, d) =>
            {
                if (chosen != null && chosen.Zone == c.HandZone) Generic.DiscardBlock.Invoke(c, chosen);
            });
            cards.Add("RLK_533", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = new List<IPlayable>();
                    for (int i = 0; i < 3; i++)
                    {
                        var d = Generic.Draw(controller);
                        if (d != null && d.Zone == controller.HandZone) drawn.Add(d);
                    }
                    if (drawn.Count == 0) return;
                    if (drawn.Count == 1) { Generic.DiscardBlock.Invoke(controller, drawn[0]); return; }
                    Generic.CreateChoice.Invoke(controller, source, ChoiceType.GENERAL, ChoiceAction.STACK, drawn.Select(p => p.Id).ToList());
                    controller.Choice.AfterChooseTask = FollowUp(rlk533);
                })
            }));
            // RLK_541 MINION 3/?/5 (Mage, Elemental, Legendary): your Arcane spells cast twice (RepeatRules.ArcaneSpells)
            cards.Add("RLK_541", new CardDef(new Power()) { Configure = card => { card.Implemented = true; RepeatRules.Declare(card, RepeatRules.ArcaneSpells); } });
            // RLK_677 MINION 3/?/5 (Neutral): whenever your opponent targets another minion with a spell, redirect it to this
            cards.Add("RLK_677", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TARGET)
                {
                    SingleTask = Cust((game, controller, source, spell) =>
                    {
                        if (spell == null || !(spell is Spell) || spell.Controller.Id == controller.Id || !(source is Minion me) || Dead(me)) return;
                        if (!game.IdEntityDic.TryGetValue(spell.CardTarget, out var current) || !(current is Minion) || current.Id == me.Id) return;
                        spell.CardTarget = me.Id;
                    })
                }
            }));
            // RLK_803 MINION 5/?/5 (Mage, Legendary): Battlecry: recast each spell you've cast this game that didn't start in your deck (once per game)
            cards.Add("RLK_803", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.PlayHistory.Any(e => e.SourceController == controller.PlayerId && e.SourceCard.Id == "RLK_803" && e.SourceId != source.Id)) return;
                    var casts = game.HistoryFacts.Query.Casts().Where(f => f.ControllerId == controller.Id && f.DefinitionKnown && f.CasterKind == HistoryCastKind.Player
                        && f.Outcome == HistoryCastOutcome.Completed && f.OriginKnown && !f.StartedInDeck).ToList();
                    foreach (var cast in casts) Recast(game, controller, cast.Definition.ReadDefinition(), 0, null, true);
                })
            }));
            // RLK_816 MINION 6/?/6 (Priest, Legendary): Battlecry: permanently add a Vision of Darkness (RLK_816t3) to your hand
            cards.Add("RLK_816", new CardDef(new Power { PowerTask = new AddCardTo("RLK_816t3", EntityType.HAND) }));
            // RLK_816t3 SPELL 3 (Priest, Legendary): Discover a Shadow spell; this stays in your hand (a copy returns to it)
            cards.Add("RLK_816t3", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    CopyToHand(controller, source.Card);
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c[GameTag.SPELL_SCHOOL] == 6)));
                })
            }));
            // RLK_593 MINION 7/?/7 (Neutral, Legendary): Battlecry: double the stats of all minions in your deck (RLK_593e)
            cards.Add("RLK_593", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.DeckZone.Where(x => x is Minion).Cast<Minion>().ToList())
                        Enchant(game, "RLK_593e", source, p, p.AttackDamage, p.Health);
                })
            }));
            cards.Add("RLK_593e", ScriptStats);
            // RLK_600 SPELL 4 (Warrior): equip a 4/2 Flamberge (RLK_600t); give a random minion in your hand +4/+2 (RLK_600e)
            cards.Add("RLK_600", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    new WeaponTask("RLK_600t").Process(game, controller, source, null, new TaskStack());
                    var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                    if (pick != null) Enchant(game, "RLK_600e", source, pick);
                })
            }));
            cards.Add("RLK_600e", Plus(4, 2));
            cards.Add("RLK_600t", new CardDef());
            // RLK_603 SPELL 4 (Warrior): draw 2 cards; costs (1) less for each damaged friendly character
            cards.Add("RLK_603", new CardDef(new Power
            {
                PowerTask = new DrawTask(2),
                Aura = new AdaptiveCostEffect(p => DamagedFriendly(p.Controller))
            }));
            // RLK_605 SPELL 2 (Warrior): give a minion +1/+1 (RLK_605e); repeat for each damaged friendly character
            cards.Add("RLK_605", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = 1 + DamagedFriendly(controller);
                    for (int i = 0; i < n && target != null && !Dead(target as ICharacter); i++) Enchant(game, "RLK_605e", source, target);
                })
            }));
            cards.Add("RLK_605e", Plus(1, 1));
            // RLK_607 MINION 4/?/5 (Warrior): at the end of your turn, your opponent discards a spell
            cards.Add("RLK_607", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, controller.Opponent.HandZone.Where(p => p is Spell).ToList());
                        if (pick != null) Generic.DiscardBlock.Invoke(controller.Opponent, pick);
                    })
                }
            }));
            // RLK_608 MINION 3/?/3 (Warrior, Taunt, Legendary): Battlecry: cast a copy of the last spell your opponent played
            cards.Add("RLK_608", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var last = game.HistoryFacts.Query.Casts().LastOrDefault(f => f.ControllerId == controller.Opponent.Id && f.DefinitionKnown
                        && f.CasterKind == HistoryCastKind.Player && f.Outcome == HistoryCastOutcome.Completed);
                    if (last != null) Recast(game, controller, last.Definition.ReadDefinition(), 0, null, true);
                })
            }));
            // RLK_609 MINION 1/?/3 (Warrior): after you cast a Fire spell, deal 1 damage to all minions
            cards.Add("RLK_609", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsFire),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var m in game.Minions.ToList()) Dmg(source, m, 1);
                    })
                }
            }));
            // RLK_650 MINION 1/?/1 (Druid, Undead): Deathrattle: summon a 1/1 Disarmed Zombie (RLK_650t) with "Deathrattle: Summon a 1/1 Zombie" (RLK_650t2)
            cards.Add("RLK_650", new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_650t", SummonSide.DEATHRATTLE) }));
            cards.Add("RLK_650t", new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_650t2", SummonSide.DEATHRATTLE) }));
            cards.Add("RLK_650t2", new CardDef());
            // RLK_651 MINION 4/?/8 (Druid, Undead): Taunt. Costs (1) less for each Armor you have
            cards.Add("RLK_651", new CardDef(new Power { Aura = new AdaptiveCostEffect(p => p.Controller.Hero.Armor) }));
            // RLK_652 SPELL 6 (Druid): resurrect all friendly minions that cost (2) or less
            cards.Add("RLK_652", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    ResurrectAll(game, controller, source, DiedThisGame(game, controller).Where(c => c.Cost <= 2)))
            }));
            // RLK_653 MINION 5/?/5 (Neutral, Undead): Deathrattle: give a random friendly minion "Deathrattle: Summon an Infectious Ghoul" (RLK_653e)
            cards.Add("RLK_653", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.BoardZone.Where(m => !Dead(m) && m.Id != source.Id).ToList());
                    if (pick != null) Enchant(game, "RLK_653e", source, pick);
                })
            }));
            cards.Add("RLK_653e", new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_653", SummonSide.DEATHRATTLE) }));
            // RLK_654 SPELL 5 (Druid): Choose One - RLK_654a gains 12 Armor; RLK_654b summons two 3/3 Beetles with Taunt (RLK_654t)
            cards.Add("RLK_654", new CardDef());
            cards.Add("RLK_654a", new CardDef(new Power { PowerTask = new ArmorTask(12) }));
            cards.Add("RLK_654b", new CardDef(new Power { PowerTask = new SummonTask("RLK_654t", 2, SummonSide.SPELL) }));
            cards.Add("RLK_654t", new CardDef());
            // RLK_655 SPELL 1 (Druid): choose a minion; each friendly Undead steals 1 Attack and Health from it (RLK_655e, RLK_655e2)
            cards.Add("RLK_655", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var undead in controller.BoardZone.Where(m => IsUndead(m.Card) && !Dead(m)).ToList())
                    {
                        if (target == null || Dead(target as ICharacter)) break;
                        Enchant(game, "RLK_655e", source, target);
                        Enchant(game, "RLK_655e2", source, undead);
                    }
                })
            }));
            cards.Add("RLK_655e", Plus(-1, -1));
            cards.Add("RLK_655e2", Plus(1, 1));
            // RLK_656 SPELL 2 (Druid): gain 4 Armor; at the start of your next turn gain 4 more (RLK_656e on your hero)
            cards.Add("RLK_656", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    new ArmorTask(4).Process(game, controller, source, null, new TaskStack());
                    Enchant(game, "RLK_656e", source, controller.Hero);
                })
            }));
            cards.Add("RLK_656e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        new ArmorTask(4).Process(game, controller, source, null, new TaskStack());
                        (source as Enchantment)?.Remove();
                    })
                }
            }));
            // RLK_658 MINION 5/?/5 (Druid, Undead, Legendary): Battlecry: destroy a friendly Undead; your minions gain its Attack (RLK_658e)
            cards.Add("RLK_658", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.UNDEAD } }, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    int atk = m.AttackDamage;
                    m.Destroy();
                    foreach (var mine in controller.BoardZone.Where(x => x.Id != m.Id && !Dead(x)).ToList()) Enchant(game, "RLK_658e", source, mine, atk);
                })
            }));
            cards.Add("RLK_658e", ScriptAttack);
            // RLK_659 MINION 7/?/8 (Druid, Legendary): Battlecry: gain 5 Armor; your next 3 minions this turn cost Armor instead of Mana (RLK_659e)
            cards.Add("RLK_659", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    new ArmorTask(5).Process(game, controller, source, null, new TaskStack());
                    var turn = TurnEffect(game, source, controller.Hero, "RLK_659e");
                    for (int i = 0; i < 3; i++) CostRules.AddNextCardRule(controller, CostPaymentKind.Armor, CardType.MINION, enchantmentId: turn?.Id ?? 0);
                })
            }));
            cards.Add("RLK_659e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { IsOneTurnEffect = true } }));
            // RLK_741 MINION 5/?/8 (Death Knight): Battlecry: destroy all other minions; gain 1 Corpse for each enemy destroyed
            cards.Add("RLK_741", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var others = game.Minions.Where(m => m.Id != source.Id && !Dead(m)).ToList();
                    int enemies = others.Count(m => m.Controller.Id != controller.Id);
                    foreach (var m in others) m.Destroy();
                    CorpseRules.Gain(controller, enemies);
                })
            }));
            // RLK_812 SPELL 1 (Priest): resurrect a friendly minion that costs (3) or less
            cards.Add("RLK_812", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Resurrect(game, controller, source, c => c.Cost <= 3))
            }));
            // RLK_813 MINION 2/?/4 (Priest, Taunt): Deathrattle: resurrect a friendly Undead that died this game
            cards.Add("RLK_813", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) => Resurrect(game, controller, source, IsUndead))
            }));
            // RLK_815 SPELL 5 (Priest): 2 damage to all enemies; 2 more if a friendly Undead died after your last turn
            cards.Add("RLK_815", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = UndeadDiedSinceLastTurn(game, controller) ? 4 : 2;
                    foreach (var e in LivingEnemies(controller).ToList()) Dmg(source, e, n);
                })
            }));
            // RLK_817 SPELL 2 (Hunter): Discover a spell from your deck; if it's Arcane, give it Spell Damage +1 (RLK_826e)
            cards.Add("RLK_817", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Spell, (game, controller, source, chosen) =>
                {
                    var drawn = Generic.Draw(controller, chosen);
                    if (drawn != null && IsArcane(drawn)) Enchant(game, "RLK_826e", source, drawn);
                })
            }));
            // RLK_819 SPELL 4 (Hunter): summon a 4/4 Lynx with Rush (RLK_819t), improved by Spell Damage
            cards.Add("RLK_819", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = 1 + controller.CurrentSpellPower;
                    for (int i = 0; i < n && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "RLK_819t", SummonSide.SPELL);
                })
            }));
            cards.Add("RLK_819t", new CardDef());
            // RLK_820 MINION 3/?/3 (Hunter, Legendary): Battlecry: give all Arcane spells in your hand and deck Spell Damage +1 (RLK_826e)
            cards.Add("RLK_820", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.Concat(controller.DeckZone).Where(IsArcane).ToList()) Enchant(game, "RLK_826e", source, p);
                })
            }));
            // RLK_826 MINION 2/?/3 (Hunter): Battlecry: give all Arcane spells in your hand Spell Damage +1 (RLK_826e)
            cards.Add("RLK_826", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.Where(IsArcane).ToList()) Enchant(game, "RLK_826e", source, p);
                })
            }));
            cards.Add("RLK_826e", new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)) }));
            // RLK_822 MINION 4/?/3 (Priest, Undead): Deathrattle: Haunt a card in your hand; when you play it, summon a 4/3 Soldier (RLK_822t); RLK_822e2 on you holds the card's id
            cards.Add("RLK_822", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.HandZone.ToList());
                    if (pick != null) Enchant(game, "RLK_822e2", source, controller, pick.Id);
                })
            }));
            cards.Add("RLK_822e2", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || target == null || target.Id != e[GameTag.TAG_SCRIPT_DATA_NUM_1]) return;
                        e.Remove();
                        Summon(game, controller, e, "RLK_822t", SummonSide.SPELL);
                    })
                }
            }));
            cards.Add("RLK_822t", new CardDef());
            // RLK_823 SPELL 1 (Priest): after you play an Undead this turn, give it Reborn (RLK_823e on you)
            cards.Add("RLK_823", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => TurnEffect(game, source, controller, "RLK_823e"))
            }));
            cards.Add("RLK_823e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => IsUndead(me.Card)),
                    SingleTask = new SetGameTagTask(GameTag.REBORN, 1, EntityType.EVENT_SOURCE)
                }
            }));
            // RLK_824 MINION 1/?/2 (Neutral, Undead): after you summon an Undead, give it +1 Attack (RLK_824e)
            cards.Add("RLK_824", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    Condition = new SelfCondition(me => IsUndead(me.Card)),
                    SingleTask = new AddEnchantmentTask("RLK_824e", EntityType.TARGET)
                }
            }));
            cards.Add("RLK_824e", Attack(1));
            // RLK_827 MINION 3/?/3 (Hunter): whenever your hero attacks a minion, set its Health to 1 (RLK_827e)
            cards.Add("RLK_827", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (game.CurrentEventData?.EventTarget is Minion hit && !Dead(hit)) Enchant(game, "RLK_827e", source, hit);
                    })
                }
            }));
            cards.Add("RLK_827e", new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(1)) }));
            // RLK_828 WEAPON 4/?/? (Hunter, Legendary): after your hero attacks, give your minions +1/+1 wherever they are (RLK_828e)
            cards.Add("RLK_828", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var m in controller.HandZone.Concat(controller.BoardZone).Concat(controller.DeckZone).Where(p => p is Minion).ToList())
                            Enchant(game, "RLK_828e", source, m);
                    })
                }
            }));
            cards.Add("RLK_828e", Plus(1, 1));
            // RLK_829 SPELL 4 (Priest): draw 2 cards; costs (1) if a friendly Undead died after your last turn
            cards.Add("RLK_829", new CardDef(new Power
            {
                PowerTask = new DrawTask(2),
                Aura = new AdaptiveCostEffect(p => UndeadDiedSinceLastTurn(p.Game, p.Controller) ? Math.Max(0, p.Card.Cost - 1) : 0)
            }) { Configure = card => card.ConsumesHistory = true });
            // RLK_830 MINION 4/?/9 (Neutral, Undead): Taunt. Deathrattle: draw another Undead and summon a copy of it
            cards.Add("RLK_830", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion && IsUndead(p.Card));
                    if (drawn != null) Summon(game, controller, source, drawn.Card.Id);
                })
            }));
            // RLK_831 MINION 4/?/4 (Neutral, Undead): Deathrattle: transform a random minion in your opponent's hand into a Plaguespreader
            cards.Add("RLK_831", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.Opponent.HandZone.Where(p => p is Minion).ToList());
                    if (pick != null) new ChangeEntityTask("RLK_831", EntityType.STACK).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable> { pick } });
                })
            }));
            // RLK_832 MINION 3/?/4 (Priest, Legendary): Battlecry: resurrect all friendly Undead that died after your last turn
            cards.Add("RLK_832", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    ResurrectAll(game, controller, source, DiedSinceLastTurn(game, controller).Where(IsUndead)))
            }));
            // RLK_833 MINION 1/?/? (Neutral, Undead): Deathrattle: summon a 3/3 Undead Chicken (RLK_833t)
            cards.Add("RLK_833", new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_833t", SummonSide.DEATHRATTLE) }));
            cards.Add("RLK_833t", new CardDef());
            // RLK_834 MINION 2/?/3 (Neutral, Undead): Battlecry: Discover a spell; if a friendly Undead died after your last turn, it costs (2) less (RLK_834e)
            var rlk834 = Follow("RLK_834", (g, c, s, chosen, d) => { if (d[0] == 1) Enchant(g, "RLK_834e", s, chosen); });
            cards.Add("RLK_834", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool cheaper = UndeadDiedSinceLastTurn(game, controller);
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, CardClass.INVALID, c => true)),
                        rlk834, new[] { cheaper ? 1 : 0 });
                })
            }));
            cards.Add("RLK_834e", CostsLess(2));
            // RLK_845 MINION 3/?/2 (Priest, Undead): Deathrattle: add a copy of a card in your opponent's deck to your hand
            cards.Add("RLK_845", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.Opponent.DeckZone.ToList());
                    if (pick != null) CopyToHand(controller, pick.Card);
                })
            }));
            // RLK_867 MINION 2/?/2 (Neutral, Undead): Battlecry: give a friendly minion "Deathrattle: Summon a 2/2 Zombie with Rush" (RLK_867e, RLK_018t)
            cards.Add("RLK_867", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = new AddEnchantmentTask("RLK_867e", EntityType.TARGET)
            }));
            cards.Add("RLK_867e", new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_018t", SummonSide.DEATHRATTLE) }));
            // RLK_900 MINION 5/?/3 (Neutral, Undead): Reborn. Battlecry: die
            cards.Add("RLK_900", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => (source as Minion)?.Destroy()) }));
            // RLK_914 MINION 3/?/2 (Neutral, Undead): Deathrattle: add a random Shadow spell to your hand
            cards.Add("RLK_914", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                    AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c[GameTag.SPELL_SCHOOL] == 6)))
            }));
            // RLK_924 MINION 3/?/2 (Paladin, Legendary): after you summon a minion with less Attack than this, give it Divine Shield and Rush (RLK_924e)
            cards.Add("RLK_924", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target is Minion m && source is Minion me && m.AttackDamage < me.AttackDamage) Enchant(game, "RLK_924e", source, m);
                    })
                }
            }));
            cards.Add("RLK_924e", new CardDef(new Power { Enchant = new Enchant(Effects.Rush, new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1)) }));
            // RLK_950 MINION 4/?/5 (Neutral): Battlecry: choose an enemy minion; swap it with a random minion in their deck
            cards.Add("RLK_950", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } }, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim)) return;
                    var owner = victim.Controller;
                    var pick = PickOne(game, owner.DeckZone.Where(p => p is Minion).ToList());
                    if (pick == null) return;
                    new MoveToDeck(EntityType.TARGET).Process(game, owner, source, victim, new TaskStack());
                    if (victim.Zone != owner.DeckZone) return;
                    SummonFromDeck(game, owner, source, pick);
                })
            }));
            // RLK_956 MINION 2/?/2 (Druid, Undead): Battlecry: if a friendly Undead died after your last turn, summon a 2/2 Nerubian (RLK_956t)
            cards.Add("RLK_956", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(UndeadDied, new SummonTask("RLK_956t", SummonSide.RIGHT))
            }));
            cards.Add("RLK_956t", new CardDef());
            // RLK_957 MINION 2/?/1 (Neutral, Undead): Deathrattle: give a random friendly Undead +2/+1 (RLK_957e)
            cards.Add("RLK_957", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.BoardZone.Where(m => IsUndead(m.Card) && !Dead(m) && m.Id != source.Id).ToList());
                    if (pick != null) Enchant(game, "RLK_957e", source, pick);
                })
            }));
            cards.Add("RLK_957e", Plus(2, 1));
            // RLK_970 MINION 2/?/3 (Neutral): whenever you play a minion, give it +1/+1 and "Deathrattle: Summon a 1/1 Hawkstrider" (RLK_970e, RLK_970t)
            cards.Add("RLK_970", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target is Minion m && m.Id != source.Id && !Dead(m)) Enchant(game, "RLK_970e", source, m);
                    })
                }
            }));
            cards.Add("RLK_970e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1)),
                DeathrattleTask = new SummonTask("RLK_970t", SummonSide.DEATHRATTLE)
            }));
            cards.Add("RLK_970t", new CardDef());
        }
    }
}
