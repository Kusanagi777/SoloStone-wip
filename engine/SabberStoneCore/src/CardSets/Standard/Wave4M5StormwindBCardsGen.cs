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

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M5: United in Stormwind, SW_114 to SW_463 (see <see cref="Wave4M5CardsGen"/>).</summary>
    public static class Wave4M5StormwindBCardsGen
    {
        /// <summary>A Mount spell: the enchantment row (the buff and the Deathrattle that summons the Mount's minion).</summary>
        private static CardDef Mount(IEffect[] effects, string token) => new CardDef(new Power
        {
            Enchant = new Enchant(effects),
            DeathrattleTask = new SummonTask(token, SummonSide.DEATHRATTLE)
        });

        private static CardDef MountSpell(string enchantment) => new CardDef(MinionTarget, new Power { PowerTask = new AddEnchantmentTask(enchantment, EntityType.TARGET) });

        private static IEffect[] Stats(int attack, int health, params IEffect[] more) =>
            new IEffect[] { Effects.Attack_N(attack), Effects.Health_N(health) }.Concat(more).ToArray();

        private static void TriggerDeathrattleOf(Game game, IPlayable card)
        {
            game.TaskQueue.StartEvent();
            card.ActivateTask(PowerActivation.DEATHRATTLE, fromDeath: false);
            game.ProcessTasks();
            game.TaskQueue.EndEvent();
            game.DeathProcessingAndAuraUpdate();
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // SW_114 SPELL 1 (Shaman, Tradeable): unlock your Overloaded Mana Crystals (this turn's and next turn's) to deal that much damage
            cards.Add("SW_114", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int amount = controller.OverloadLocked + controller.OverloadOwed;
                    controller.OverloadLocked = 0;
                    controller.OverloadOwed = 0;
                    if (amount > 0 && target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, amount, true);
                })
            }));
            // SW_115 MINION 1/2/? (Shaman, Legendary): after you play a Battlecry minion, repeat the first Battlecry played this turn
            cards.Add("SW_115", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.IsBattleCryCard,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var query = game.HistoryFacts.Query;
                        var first = query.Plays(query.ThisTurn).FirstOrDefault(f => f.ControllerId == controller.Id && f.CardType == CardType.MINION
                            && f.DefinitionKnown && f.Definition.ReadDefinition()[GameTag.BATTLECRY] == 1);
                        if (first != null) RepeatBattlecry(game, controller, source, first.Definition.ReadDefinition());
                    })
                }
            }) { Configure = card => card.ConsumesHistory = true });
            // SW_305 MINION 3/4/? (Paladin): Divine Shield; Battlecry: gain Rush if this has at least 4 Attack
            cards.Add("SW_305", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (source is Minion m && m.AttackDamage >= 4) m.IsRush = true; })
            }));
            // SW_306 MINION 2/2/? (Neutral, Beast, Taunt): when you draw this, a copy of it to your hand
            cards.Add("SW_306", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!controller.HandZone.IsFull) Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, source.Card));
                    })
                }
            }));
            // SW_307 MINION 2/3/? (Neutral, Tradeable): gain +1/+1 for each other friendly minion (SW_307e)
            cards.Add("SW_307", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int others = controller.BoardZone.Count(m => m.Id != source.Id);
                    if (others > 0) Enchant(game, "SW_307e", source, source, others);
                })
            }));
            cards.Add("SW_307e", ScriptStats);
            // SW_310 WEAPON 4/4/? (Rogue): a copy of a random friendly Deathrattle minion that died this game to your hand
            cards.Add("SW_310", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var dead = game.HistoryFacts.Query.Deaths().Where(f => f.ControllerId == controller.Id && f.DefinitionKnown && f.Definition.ReadDefinition().Deathrattle).ToList();
                    var pick = PickOne(game, dead);
                    if (pick == null || controller.HandZone.IsFull) return;
                    Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, pick.Definition.ReadDefinition()));
                })
            }) { Configure = card => card.ConsumesHistory = true });
            // SW_311 SPELL 2 (Rogue): 2 damage to the enemy hero; shuffle 3 Bleeds into your deck (SW_311t casts when drawn: 2 damage to the enemy hero)
            cards.Add("SW_311", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Generic.DamageCharFunc((IPlayable)source, controller.Opponent.Hero, 2, true);
                    new AddCardTo("SW_311t", EntityType.DECK, 3).Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            var bleed = Cust((game, controller, source, target) => Generic.DamageCharFunc((IPlayable)source, controller.Opponent.Hero, 2, true));
            cards.Add("SW_311t", new CardDef(new Power { TopdeckTask = bleed, PowerTask = bleed }));
            // SW_316 SPELL 2 (Paladin): a minion gets +1/+1 and Divine Shield; when it dies, summon a Warhorse (SW_316t)
            cards.Add("SW_316", MountSpell("SW_316e"));
            cards.Add("SW_316e", Mount(Stats(1, 1, new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1)), "SW_316t"));
            cards.Add("SW_316t", new CardDef());
            // SW_317 MINION 1/3/? (Paladin, Lifesteal): Battlecry: damage equal to this minion's Attack to an enemy minion
            cards.Add("SW_317", new CardDef(OptionalMinionTarget.Concat(new[] { new KeyValuePair<PlayReq, int>(PlayReq.REQ_ENEMY_TARGET, 0) }).ToDictionary(k => k.Key, k => k.Value), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (source is Minion me && target is ICharacter victim) Generic.DamageCharFunc(me, victim, me.AttackDamage, false);
                })
            }));
            // SW_319 MINION 2/1/? (Neutral): at the start of your turn, draw a card
            cards.Add("SW_319", new CardDef(new Power { Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = new DrawTask() } }));
            // SW_320 SPELL 6 (Hunter): summon seven 1/1 Rats; any that can't fit go to your hand with +4/+4 (SW_320e)
            cards.Add("SW_320", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 7; i++)
                    {
                        if (!controller.BoardZone.IsFull) { Summon(game, controller, source, "SW_455t", SummonSide.SPELL); continue; }
                        if (controller.HandZone.IsFull) continue;
                        var rat = Entity.FromCard(controller, Cards.FromId("SW_455t"));
                        Generic.AddHandPhase.Invoke(controller, rat);
                        Enchant(game, "SW_320e", source, rat);
                    }
                })
            }));
            cards.Add("SW_320e", PlusPlus(4));
            // SW_323 MINION 5/5/? (Hunter, Beast, Legendary): Rush; Deathrattle: go Dormant (a new Rat King, Dormant); revive after 5 friendly minions die
            // (SW_323e, the Dormant listener, counts the deaths)
            cards.Add("SW_323", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var rat = Summon(game, controller, source, "SW_323", SummonSide.DEATHRATTLE);
                    if (rat != null) DormantRules.Make(rat, null, "SW_323e", source);
                })
            }) { Configure = card => card.Dormant = new DormantDefinition(0, "SW_323e", whileDormantId: "SW_323e") });
            cards.Add("SW_323e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || !(e.Target is Minion sleeper) || !sleeper.IsDormant) return;
                        e[GameTag.TAG_SCRIPT_DATA_NUM_2]++;
                        if (e[GameTag.TAG_SCRIPT_DATA_NUM_2] >= 5) DormantRules.Awaken(sleeper);
                    })
                }
            }));
            // SW_400 MINION 3/3/? (Neutral): Battlecry: with a Quest, Discover a spell
            cards.Add("SW_400", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.SecretZone.HasLegacyQuest || me.Controller.SecretZone.ModernQuests.Count > 0),
                    new DiscoverTask(CardType.SPELL, CardClass.INVALID))
            }));
            // SW_405 SPELL 4 (Rogue): draw a Deathrattle card that costs (4) or less; trigger its Deathrattle
            cards.Add("SW_405", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p.Card.Deathrattle && p.Cost <= 4);
                    if (drawn != null) TriggerDeathrattleOf(game, drawn);
                })
            }));
            // SW_411 MINION 3/4/? (Rogue): gain +1/+1 for each other SI:7 card you've played this game (SW_411e)
            cards.Add("SW_411", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int played = controller.PlayHistory.Count(e => e.SourceId != source.Id && IsSi7(e.SourceCard));
                    if (played > 0) Enchant(game, "SW_411e", source, source, played);
                })
            }));
            cards.Add("SW_411e", ScriptStats);
            // SW_413 MINION 2/3/? (Rogue): Rush, Stealth; after this attacks a minion, gain Stealth
            cards.Add("SW_413", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    Condition = SelfCondition.IsEventTargetIs(CardType.MINION),
                    SingleTask = Cust((game, controller, source, target) => { if (source is Minion m && m.Zone == controller.BoardZone) m.HasStealth = true; })
                }
            }));
            // SW_417 MINION 4/7/? (Rogue): costs (1) less for each SI:7 card you've played this game; Combo: destroy an enemy minion
            cards.Add("SW_417", new CardDef(Req(PlayReq.REQ_TARGET_FOR_COMBO, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.PlayHistory.Count(e => IsSi7(e.SourceCard))),
                ComboTask = new DestroyTask(EntityType.TARGET)
            }));
            // SW_418 MINION 2/2/? (Rogue): Stealth; Battlecry: the next card you draw costs (1) less (SW_418e2 on you, SW_418e on the card)
            cards.Add("SW_418", new CardDef(new Power { PowerTask = new AddEnchantmentTask("SW_418e2", EntityType.CONTROLLER) }));
            cards.Add("SW_418e", CostsLess(1));
            cards.Add("SW_418e2", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target != null) Enchant(game, "SW_418e", source, target);
                        (source as Enchantment)?.Remove();
                    })
                }
            }));
            // SW_419 MINION 2/3/? (Druid): after you play a minion that costs (2) or less, summon a copy of it
            cards.Add("SW_419", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p.Card.Cost <= 2),
                    SingleTask = new SummonCopyTask(EntityType.TARGET)
                }
            }));
            // SW_422 SPELL 1 (Druid, Choose One, Nature): SW_422a summons a 2/2 Treant (SW_422t), SW_422b gives your minions +1 Attack (SW_422e)
            var fertilizer = Cust((game, controller, source, target) =>
            {
                foreach (var minion in controller.BoardZone.ToArray()) Enchant(game, "SW_422e", source, minion);
            });
            cards.Add("SW_422", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "SW_422t", SummonSide.SPELL);
                    foreach (var minion in controller.BoardZone.ToArray()) Enchant(game, "SW_422e", source, minion);
                })
            }));
            cards.Add("SW_422a", new CardDef(new Power { PowerTask = new SummonTask("SW_422t", SummonSide.SPELL) }));
            cards.Add("SW_422b", new CardDef(new Power { PowerTask = fertilizer }));
            cards.Add("SW_422e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));
            cards.Add("SW_422t", new CardDef());
            // SW_431 MINION 4/4/? (Druid, Beast, Rush): whenever this attacks, your hero gets +3 Attack this turn (SW_431e)
            cards.Add("SW_431", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK) { TriggerSource = TriggerSource.SELF, SingleTask = new AddEnchantmentTask("SW_431e", EntityType.HERO) }
            }));
            cards.Add("SW_431e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true } }));
            // SW_432 SPELL 4 (Druid): a minion gets +4/+2 and Rush; when it dies, summon a Kodo (SW_432t)
            cards.Add("SW_432", MountSpell("SW_432e"));
            cards.Add("SW_432e", Mount(Stats(4, 2, Effects.Rush), "SW_432t"));
            cards.Add("SW_432t", new CardDef());
            // SW_434 MINION 3/3/? (Rogue, Beast): Battlecry: your opponent gets a Coin; Deathrattle: you get two
            cards.Add("SW_434", new CardDef(new Power
            {
                PowerTask = new AddCardTo("GAME_005", EntityType.OP_HAND),
                DeathrattleTask = new AddCardTo("GAME_005", EntityType.HAND, 2)
            }));
            // SW_436 MINION 1/2/? (Druid, Beast): after your hero gains Attack, +2 Attack (SW_436e); HeroAttackRules raises the gain
            cards.Add("SW_436", new CardDef());
            cards.Add("SW_436e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // SW_440 SPELL 1 (Priest, Shadow): Discover a Deathrattle minion; if you have the Mana to play it, trigger its Deathrattle
            cards.Add("SW_440", new CardDef(new Power
            {
                PowerTask = new DiscoverTask(DiscoverType.DEATHRATTLE, Cust((game, controller, source, target) =>
                {
                    if (target != null && target.Zone == controller.HandZone && target.Cost <= controller.RemainingMana) TriggerDeathrattleOf(game, target);
                }))
            }));
            // SW_443 SPELL 7 (Priest): a minion gets +4/+7 and Taunt; when it dies, summon an Elekk (SW_443t)
            cards.Add("SW_443", MountSpell("SW_443e"));
            cards.Add("SW_443e", Mount(Stats(4, 7, Effects.TauntEff), "SW_443t"));
            cards.Add("SW_443t", new CardDef());
            // SW_444 MINION 2/2/? (Priest): Battlecry: if any hero took damage this turn, draw a Shadow spell
            cards.Add("SW_444", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.Hero.DamageTakenThisTurn > 0 || controller.Opponent.Hero.DamageTakenThisTurn > 0) DrawWhere(game, controller, IsShadow);
                })
            }));
            // SW_445 MINION 3/3/? (Priest): after you cast a Shadow spell, 2 damage to each hero
            cards.Add("SW_445", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsShadow),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        Generic.DamageCharFunc((IPlayable)source, controller.Hero, 2, false);
                        Generic.DamageCharFunc((IPlayable)source, controller.Opponent.Hero, 2, false);
                    })
                }
            }));
            // SW_446 MINION 1/2/? (Priest): both heroes take one extra damage from all sources (EncounterRules.HeroDamageTaken reads it)
            cards.Add("SW_446", new CardDef());
            cards.Add("SW_446e", new CardDef());
            // SW_448 MINION 5/5/? (Priest, Legendary): Start of Game: if the spells in your deck are all Shadow, enter Shadowform (Mind Spike, EX1_625t)
            cards.Add("SW_448", new CardDef { Configure = card =>
            {
                if (StartOfGameRules.HasEffect(card)) return;
                StartOfGameRules.Declare(card,
                    s => new ReplaceHeroPower(Cards.FromId("EX1_625t")).Process(s.Game, s.Controller, s, null, new TaskStack { Playables = new List<IPlayable>() }),
                    c => c.DeckZone.Where(p => p is Spell).All(IsShadow));
            } });
            // SW_451 MINION 1/1/? (Demon Hunter, Murloc, Taunt): Battlecry: if you've cast a Fel spell this turn, gain +2/+2 (SW_451e)
            cards.Add("SW_451", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var query = game.HistoryFacts.Query;
                    if (query.Casts(query.ThisTurn).Any(f => f.ControllerId == controller.Id && f.DefinitionKnown
                        && SabberStoneCore.CardSets.Client.Sets.FelfireBlaze.IsFelCard(f.Definition.ReadDefinition())))
                        Enchant(game, "SW_451e", source, source);
                })
            }) { Configure = card => card.ConsumesHistory = true });
            cards.Add("SW_451e", PlusPlus(2));
            // SW_454 WEAPON 3 (Demon Hunter): Attack equal to the number of cards you've drawn this turn
            cards.Add("SW_454", new CardDef(new Power { Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => p.Controller.NumCardsDrawnThisTurn) }));
            // SW_455 MINION 2/4/? (Hunter): Deathrattle: five 1/1 Rats
            cards.Add("SW_455", new CardDef(new Power { DeathrattleTask = new SummonTask("SW_455t", 5, SummonSide.DEATHRATTLE) }));
            cards.Add("SW_455t", new CardDef());
            // SW_457 WEAPON 1 (Hunter): after three friendly Beasts die, draw a Beast and give it +1/+1 (SW_457e); lose 1 Durability
            cards.Add("SW_457", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    Condition = SelfCondition.IsRace(Race.BEAST),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Weapon weapon)) return;
                        int dead = weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] + 1;
                        if (dead < 3) { weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] = dead; return; }
                        weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] = 0;
                        var drawn = DrawWhere(game, controller, p => p is Minion m && m.IsRace(Race.BEAST));
                        if (drawn != null) Enchant(game, "SW_457e", weapon, drawn);
                        LoseDurability(game, controller, weapon);
                    })
                }
            }));
            cards.Add("SW_457e", PlusPlus(1));
            // SW_458 SPELL 3 (Hunter): a minion gets +2/+2 and Immune while attacking; when it dies, summon a Ram (SW_458t)
            cards.Add("SW_458", MountSpell("SW_458e"));
            cards.Add("SW_458e", Mount(Stats(2, 2, new Effect(GameTag.IMMUNE_WHILE_ATTACKING, EffectOperator.SET, 1)), "SW_458t"));
            cards.Add("SW_458t", new CardDef());
            // SW_459 MINION 1/3/? (Hunter, Demon): after this minion attacks, your Beasts get +1/+1 (SW_459e)
            cards.Add("SW_459", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var beast in controller.BoardZone.Where(m => m.IsRace(Race.BEAST)).ToArray()) Enchant(game, "SW_459e", source, beast);
                    })
                }
            }));
            cards.Add("SW_459e", PlusPlus(1));
            // SW_460 SPELL 3? (Hunter): choose an enemy minion; your minions attack it, then the ones that die return to your hand
            cards.Add("SW_460", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim)) return;
                    var fallen = new List<Card>();
                    foreach (var attacker in controller.BoardZone.ToArray())
                    {
                        if (victim.ToBeDestroyed || victim.Health <= 0 || victim.Zone != controller.Opponent.BoardZone) break;
                        if (attacker.ToBeDestroyed || attacker.Health <= 0 || attacker.Zone != controller.BoardZone) continue;
                        game.TaskQueue.StartEvent();
                        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, attacker, victim, new TaskStack { Playables = new List<IPlayable>() });
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                        if (attacker.Zone?.Type != Zone.PLAY) fallen.Add(attacker.Card);
                    }
                    foreach (var card in fallen)
                        if (!controller.HandZone.IsFull) Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, card));
                })
            }));
            // SW_462 SPELL 0 (Mage, Fire): your next Fire spell this turn costs (2) less (SW_462e on you: a HAND aura that ends with the turn)
            cards.Add("SW_462", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => TurnEffect(game, source, controller, "SW_462e"))
            }));
            cards.Add("SW_462e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
                {
                    Condition = new SelfCondition(IsFire),
                    RemoveTrigger = (TriggerType.PLAY_CARD, new SelfCondition(IsFire))
                }
            }));
            // SW_463 MINION 4/5/? (Hunter, Beast, Tradeable): Deathrattle: two 1/1 Spiders with Poisonous and Rush (SW_463t)
            cards.Add("SW_463", new CardDef(new Power { DeathrattleTask = new SummonTask("SW_463t", 2, SummonSide.DEATHRATTLE) }));
            cards.Add("SW_463t", new CardDef());
        }
    }
}
