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
    /// <summary>Cards wave 4, batch M4: Forged in the Barrens, part 2 (BAR_549 to BAR_919; see <see cref="Wave4M4CardsGen"/>).</summary>
    public static class Wave4M4ClassCardsGen
    {
        private static CardDef Rank(Dictionary<PlayReq, int> reqs, ISimpleTask task) => new CardDef(reqs, new Power { PowerTask = task });

        // The Secret of a Cannonmaster Smythe soldier waits in the setaside zone; its entity id is kept in the soldier's script data
        private static readonly ISimpleTask SoldierReturns = new CustomTask((game, controller, source, target, stack) =>
        {
            int id = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
            if (id == 0 || !game.IdEntityDic.TryGetValue(id, out var secret) || !(secret is Spell spell) || spell.Zone != controller.SetasideZone) return;
            if (controller.SecretZone.IsFull) return;
            controller.SetasideZone.Remove(spell);
            spell.Power?.Trigger?.Activate(spell);
            controller.SecretZone.Add(spell);
            if (controller == game.CurrentPlayer) spell.IsExhausted = true;
        });

        private static ISimpleTask GiveHandMinions(string enchantmentId) => ComplexTask.Create(
            new IncludeTask(EntityType.HAND), new FilterStackTask(SelfCondition.IsMinion), new AddEnchantmentTask(enchantmentId, EntityType.STACK));

        private static ISimpleTask ConvictionRank(int n) => ComplexTask.Create(
            new IncludeTask(EntityType.MINIONS), new RandomTask(n, EntityType.STACK), new AddEnchantmentTask("BAR_880e", EntityType.STACK));

        private static ISimpleTask HeroAttack(string enchantmentId) => new AddEnchantmentTask(enchantmentId, EntityType.HERO);

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // BAR_549 SPELL 2 (Druid, Nature): a minion gets +2/+2 (BAR_549e); a copy of it goes to your hand if it has Taunt
            cards.Add("BAR_549", new CardDef(MinionTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (!(target is Minion minion)) return;
                    Enchant(game, "BAR_549e", source, minion);
                    if (minion.HasTaunt && !controller.HandZone.IsFull) Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, minion.Card));
                })
            }));
            cards.Add("BAR_549e", PlusPlus(2));
            // BAR_550 SPELL 1 (Paladin): Secret, after your opponent plays three cards in a turn, a 3/4 Steed with Taunt
            cards.Add("BAR_550", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    Condition = new SelfCondition(p => p.Game.HistoryFacts.Query.Plays(p.Game.HistoryFacts.Query.ThisTurn).Count(f => f.ControllerId == p.Controller.Id) == 3),
                    SingleTask = ComplexTask.Secret(new SummonTask("BAR_550t", SummonSide.SPELL))
                }
            }) { Configure = card => card.ConsumesHistory = true });
            cards.Add("BAR_550t", new CardDef());
            // BAR_551 MINION 5/3/5 (Hunter, Legendary): draw a 1, 2 and 3-Cost spell
            cards.Add("BAR_551", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    for (int cost = 1; cost <= 3; cost++)
                    {
                        int wanted = cost;
                        DrawWhere(game, controller, p => p is Spell && p.Cost == wanted);
                    }
                })
            }));
            // BAR_552 MINION 4/3/4 (Rogue, Legendary): Combo: the next two cards you play this turn cost (2) less (BAR_552o, a HAND aura
            // of the player that ends with the second card or the turn)
            cards.Add("BAR_552", new CardDef(new Power { ComboTask = new AddEnchantmentTask("BAR_552o", EntityType.CONTROLLER) }));
            cards.Add("BAR_552o", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) { RemoveTrigger = (TriggerType.TURN_END, null) },
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (!(source is Enchantment e)) return;
                        e[GameTag.TAG_SCRIPT_DATA_NUM_1]++;
                        if (e[GameTag.TAG_SCRIPT_DATA_NUM_1] >= 2) e.Remove();
                    })
                }
            }));
            // BAR_705 SPELL 0 (Demon Hunter, Fel Sigil): at the start of your next turn, Silence all enemy minions
            cards.Add("BAR_705", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START) { RemoveAfterTriggered = true, SingleTask = new SilenceTask(EntityType.OP_MINIONS) }
            }));
            // BAR_720 MINION 3/2/4 (Druid, Legendary): after you cast a Nature spell, another random friendly minion gets +2/+2 (BAR_720e)
            cards.Add("BAR_720", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsNature),
                    SingleTask = ComplexTask.Create(
                        new IncludeTask(EntityType.MINIONS_NOSOURCE), new RandomTask(1, EntityType.STACK), new AddEnchantmentTask("BAR_720e", EntityType.STACK))
                }
            }));
            cards.Add("BAR_720e", PlusPlus(2));
            // BAR_721 MINION 3/3/3 (Neutral, Legendary): shuffle Olgra into your deck (BAR_721t casts when drawn: a 3/7 Mankrik that attacks the enemy hero)
            cards.Add("BAR_721", new CardDef(new Power { PowerTask = new AddCardTo("BAR_721t", EntityType.DECK) }));
            ISimpleTask olgra = new CustomTask((game, controller, source, target, stack) =>
            {
                var mankrik = Summon(game, controller, source, "BAR_721t2", SummonSide.SPELL);
                if (mankrik == null || mankrik.ToBeDestroyed) return;
                game.TaskQueue.StartEvent();
                new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller, mankrik, controller.Opponent.Hero, new TaskStack { Playables = new List<IPlayable>() });
                game.ProcessTasks();
                game.TaskQueue.EndEvent();
                game.DeathProcessingAndAuraUpdate();
            });
            cards.Add("BAR_721t", new CardDef(new Power { TopdeckTask = olgra, PowerTask = olgra }));
            cards.Add("BAR_721t2", new CardDef());
            // BAR_735 MINION 4/4/4 (Priest, Legendary): with Health restored this turn, that much damage to all enemy minions
            cards.Add("BAR_735", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    int amount = HealingRules.RestoredAmountThisTurn(controller);
                    if (amount <= 0) return;
                    foreach (var minion in controller.Opponent.BoardZone.ToArray()) Generic.DamageCharFunc((IPlayable)source, minion, amount, false);
                })
            }));
            // BAR_743 MINION 2/2/2 (Neutral, Beast): Taunt; Battlecry: with a Nature spell in your hand, +2 Health (BAR_743e)
            cards.Add("BAR_743", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(new SelfCondition(me => me.Controller.HandZone.Any(IsNature)), new AddEnchantmentTask("BAR_743e", EntityType.SOURCE))
            }));
            cards.Add("BAR_743e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) }));
            // BAR_744 MINION 3/4/3 (Neutral, Naga): after you cast a Holy spell, a random friendly minion gets +2 Health (BAR_744e)
            cards.Add("BAR_744", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsHoly),
                    SingleTask = ComplexTask.Create(new IncludeTask(EntityType.MINIONS), new RandomTask(1, EntityType.STACK), new AddEnchantmentTask("BAR_744e", EntityType.STACK))
                }
            }));
            cards.Add("BAR_744e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) }));
            // BAR_748 MINION 3/4/3 (Mage, Legendary): Freeze all enemy minions; the ones already Frozen take 4 damage instead
            cards.Add("BAR_748", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var fresh = new List<IPlayable>();
                    foreach (var minion in controller.Opponent.BoardZone.ToArray())
                    {
                        if (minion.IsFrozen) Generic.DamageCharFunc((IPlayable)source, minion, 4, false);
                        else fresh.Add(minion);
                    }
                    ComplexTask.Freeze(EntityType.STACK).Process(game, controller, source, target, new TaskStack { Playables = fresh });
                })
            }));
            // BAR_751 MINION 1/1/1 (Shaman, Murloc): Deathrattle: a 1/1 Tinyfin
            cards.Add("BAR_751", new CardDef(new Power { DeathrattleTask = new SummonTask("BAR_751t") }));
            cards.Add("BAR_751t", new CardDef());
            // BAR_841 SPELL 2 (Warrior): a random Taunt minion of your hand gets +1/+1 (BAR_841e) and a copy of it goes to your hand
            cards.Add("BAR_841", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(new SelfCondition(p => p is Minion m && m.HasTaunt)),
                    new RandomTask(1, EntityType.STACK),
                    new AddEnchantmentTask("BAR_841e", EntityType.STACK),
                    new CopyTask(EntityType.STACK, Zone.HAND))
            }));
            cards.Add("BAR_841e", PlusPlus(1));
            // BAR_842 SPELL 2 (Warrior): Rank 1, the minions of your hand get +1/+1 (BAR_842e); Rank 2 +2/+2 (BAR_842e2), Rank 3 +3/+3 (BAR_842e3)
            cards.Add("BAR_842", Rank(null, GiveHandMinions("BAR_842e")));
            cards.Add("BAR_842t", Rank(null, GiveHandMinions("BAR_842e2")));
            cards.Add("BAR_842t2", Rank(null, GiveHandMinions("BAR_842e3")));
            cards.Add("BAR_842e", PlusPlus(1));
            cards.Add("BAR_842e2", PlusPlus(2));
            cards.Add("BAR_842e3", PlusPlus(3));
            // BAR_845 SPELL 4 (Warrior): 2 damage to all minions; 2 Armor for each destroyed
            cards.Add("BAR_845", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var all = controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray();
                    foreach (var minion in all) Generic.DamageCharFunc((IPlayable)source, minion, 2, true);
                    int destroyed = all.Count(m => m.Health <= 0 || m.ToBeDestroyed);
                    if (destroyed > 0) new ArmorTask(2 * destroyed).Process(game, controller, source, target, stack);
                })
            }));
            // BAR_846 MINION 5/4/5 (Warrior): Taunt; with an attack of your hero this turn, a copy of this
            cards.Add("BAR_846", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.HasMyHeroAttackedThisTurn, new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT))
            }) { Configure = card => card.ConsumesHistory = true });
            // BAR_847 MINION 3/2/3 (Warrior, Legendary): Rush; after a friendly minion attacks and survives, +1/+1 (BAR_847e)
            cards.Add("BAR_847", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    Condition = new SelfCondition(p => p is Minion m && m.Health > 0 && !m.ToBeDestroyed),
                    SingleTask = new AddEnchantmentTask("BAR_847e", EntityType.TARGET)
                }
            }));
            cards.Add("BAR_847e", PlusPlus(1));
            // BAR_848 MINION 5/5/5 (Shaman, Elemental): Battlecry: after an Elemental last turn, an enemy minion becomes a 0/1 Frog with Taunt
            cards.Add("BAR_848", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.ElementalPlayedLastTurn, new TransformTask("hexfrog", EntityType.TARGET))
            }) { Configure = TargetsWhen(c => c.NumElementalsPlayedLastTurn > 0) });
            // BAR_854 MINION 1/1/1 (Neutral, Elemental): the next Elemental you play costs (2) less (BAR_854e, a HAND aura that ends with it)
            cards.Add("BAR_854", new CardDef(new Power { PowerTask = new AddEnchantmentTask("BAR_854e", EntityType.CONTROLLER) }));
            cards.Add("BAR_854e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
                {
                    Condition = new SelfCondition(p => p is Minion m && m.IsRace(Race.ELEMENTAL)),
                    RemoveTrigger = (TriggerType.PLAY_CARD, new SelfCondition(p => p is Minion m && m.IsRace(Race.ELEMENTAL)))
                }
            }));
            // BAR_860 MINION 4/2/5 (Shaman, Murloc, Legendary): after you play a Murloc, 1 damage to all enemies
            cards.Add("BAR_860", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = SelfCondition.IsRace(Race.MURLOC),
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (target != null && target.Id == source.Id) return;
                        new DamageTask(1, EntityType.ENEMIES).Process(game, controller, source, target, stack);
                    })
                }
            }));
            // BAR_871 MINION 2/1/3 (Paladin): at the start of your turn, two 1/1 Silver Hand Recruits
            cards.Add("BAR_871", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = new SummonTask("CS2_101t", 2, SummonSide.RIGHT) }
            }));
            // BAR_873 MINION 1/1/1 (Paladin): draw a Holy spell
            cards.Add("BAR_873", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) => DrawWhere(game, controller, IsHoly))
            }));
            // BAR_875 WEAPON 2/1/2 (Paladin): after your hero attacks, a Secret of your deck is put into play (Mad Scientist's task)
            cards.Add("BAR_875", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = ComplexTask.PutSecretFromDeck }
            }));
            // BAR_876 MINION 3/3/4 (Paladin): with a Secret, draw a minion
            cards.Add("BAR_876", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsControllingSecret, ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion))
            }));
            // BAR_879 MINION 5/4/4 (Paladin, Legendary): your Secrets become 3/3 Soldiers (BAR_879t) that become the Secret again when they die
            cards.Add("BAR_879", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    foreach (var secret in controller.SecretZone.Where(s => s is Spell && s.Card.IsSecret).ToArray())
                    {
                        if (controller.BoardZone.IsFull) return;
                        controller.SecretZone.Remove(secret);
                        controller.SetasideZone.Add(secret);
                        var soldier = Summon(game, controller, source, "BAR_879t");
                        if (soldier != null) soldier[GameTag.TAG_SCRIPT_DATA_NUM_1] = secret.Id;
                        else { controller.SetasideZone.Remove(secret); secret.Power?.Trigger?.Activate(secret); controller.SecretZone.Add((Spell)secret); }
                    }
                })
            }));
            cards.Add("BAR_879t", new CardDef(new Power { DeathrattleTask = SoldierReturns }));
            // BAR_880 SPELL 1 (Paladin, Holy): Rank 1, a random friendly minion +3 Attack (BAR_880e); Rank 2 two minions, Rank 3 three
            cards.Add("BAR_880", Rank(null, ConvictionRank(1)));
            cards.Add("BAR_880t", Rank(null, ConvictionRank(2)));
            cards.Add("BAR_880t2", Rank(null, ConvictionRank(3)));
            cards.Add("BAR_880e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) }));
            // BAR_888 MINION 3/3/3 (Mage): after you cast a Frost spell, a 1/1 Elemental that Freezes
            cards.Add("BAR_888", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(IsFrostSpell),
                    SingleTask = new SummonTask("BAR_888t", SummonSide.RIGHT)
                }
            }));
            cards.Add("BAR_888t", new CardDef());
            // BAR_890 MINION 4/3/3 (Neutral): after a friendly Secret is revealed, +2/+2 (BAR_890e)
            cards.Add("BAR_890", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.SECRET_REVEALED) { TriggerSource = TriggerSource.FRIENDLY, SingleTask = new AddEnchantmentTask("BAR_890e", EntityType.SOURCE) }
            }));
            cards.Add("BAR_890e", PlusPlus(2));
            // BAR_891 SPELL 1 (Demon Hunter): Rank 1, +2 Attack to your hero this turn (BAR_891e); Rank 2 +3 (BAR_891e2), Rank 3 +4 (BAR_891e3)
            cards.Add("BAR_891", Rank(null, HeroAttack("BAR_891e")));
            cards.Add("BAR_891t", Rank(null, HeroAttack("BAR_891e2")));
            cards.Add("BAR_891t2", Rank(null, HeroAttack("BAR_891e3")));
            cards.Add("BAR_891e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } }));
            cards.Add("BAR_891e2", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true } }));
            cards.Add("BAR_891e3", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4)) { IsOneTurnEffect = true } }));
            // BAR_902 MINION 4/4/3 (Paladin, Legendary): Rush, Divine Shield; whenever this attacks, the Holy spells of your hand cost (1) less (BAR_902e)
            cards.Add("BAR_902", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = ComplexTask.Create(
                        new IncludeTask(EntityType.HAND), new FilterStackTask(new SelfCondition(IsHoly)), new AddEnchantmentTask("BAR_902e", EntityType.STACK))
                }
            }));
            cards.Add("BAR_902e", CostsLess(1));
            // BAR_911 SPELL 4 (Warlock, Shadow): 5 damage to all minions; a card of your deck is destroyed for each one killed
            cards.Add("BAR_911", new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    var all = controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray();
                    foreach (var minion in all) Generic.DamageCharFunc((IPlayable)source, minion, 5, true);
                    int killed = all.Count(m => m.Health <= 0 || m.ToBeDestroyed);
                    for (int i = 0; i < killed; i++)
                        ComplexTask.Create(new IncludeTask(EntityType.DECK), new RandomTask(1, EntityType.STACK), new RemoveFromDeck(EntityType.STACK, false))
                            .Process(game, controller, source, target, new TaskStack { Playables = new List<IPlayable>() });
                })
            }));
            // BAR_912 MINION 3/1/3 (Warlock): at the start of your turn, summon a 1-Cost minion from your deck
            cards.Add("BAR_912", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = new RecruitTask(1, new SelfCondition(p => p.Card.Cost == 1)) }
            }));
            // BAR_913 SPELL 1 (Warlock, Shadow): destroy the top 3 cards of each deck
            cards.Add("BAR_913", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    ComplexTask.Repeat(new RemoveFromDeck(EntityType.TOPCARDFROMDECK, false), 3),
                    ComplexTask.Repeat(new RemoveFromDeck(EntityType.OP_TOPDECK, false), 3))
            }));
            // BAR_914 SPELL 2 (Warlock, Fel): Rank 1, a 3/2 Imp (BAR_914t3); Rank 2 two, Rank 3 three
            cards.Add("BAR_914", Rank(SlotReq, new SummonTask("BAR_914t3", 1, SummonSide.SPELL)));
            cards.Add("BAR_914t", Rank(SlotReq, new SummonTask("BAR_914t3", 2, SummonSide.SPELL)));
            cards.Add("BAR_914t2", Rank(SlotReq, new SummonTask("BAR_914t3", 3, SummonSide.SPELL)));
            cards.Add("BAR_914t3", new CardDef());
            // BAR_915 MINION 3/3/3 (Warlock): Battlecry and Deathrattle: another random friendly minion gets +1/+1 (BAR_915e)
            ISimpleTask outfit = ComplexTask.Create(
                new IncludeTask(EntityType.MINIONS_NOSOURCE), new RandomTask(1, EntityType.STACK), new AddEnchantmentTask("BAR_915e", EntityType.STACK));
            cards.Add("BAR_915", new CardDef(new Power { PowerTask = outfit, DeathrattleTask = outfit }));
            cards.Add("BAR_915e", PlusPlus(1));
            // BAR_916 MINION 3/3/3 (Warlock, Draenei): Lifesteal; with 10 or fewer cards in your deck, 6 damage to a minion
            cards.Add("BAR_916", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    if (target is Minion minion && controller.DeckZone.Count <= 10) Generic.DamageCharFunc((IPlayable)source, minion, 6, false);
                })
            }) { Configure = TargetsWhen(c => c.DeckZone.Count <= 10) });
            // BAR_917 MINION 6/6/6 (Warlock): Taunt; costs (1) while your deck has 10 or fewer cards
            cards.Add("BAR_917", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.DeckZone.Count <= 10 ? Math.Max(0, p.Card.Cost - 1) : 0)
            }));
            // BAR_918 MINION 1/3/3 (Warlock, Naga, Legendary): whenever you cast a Shadow spell that costs (1) or more, a copy of it to your hand that costs (0) (BAR_918e)
            cards.Add("BAR_918", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => IsShadow(p) && p.Cost >= 1),
                    SingleTask = new CustomTask((game, controller, source, target, stack) =>
                    {
                        if (target == null || controller.HandZone.IsFull) return;
                        var copy = Entity.FromCard(controller, target.Card);
                        Generic.AddHandPhase.Invoke(controller, copy);
                        Enchant(game, "BAR_918e", source, copy);
                    })
                }
            }));
            cards.Add("BAR_918e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) }));
            // BAR_919 MINION 5/5/5 (Warlock, Legendary): with an empty deck, a portal that fills your board with 3/2 Imps at the end of each turn of yours
            cards.Add("BAR_919", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(SelfCondition.IsDeckEmpty, new SummonTask("BAR_919t", SummonSide.RIGHT))
            }));
            cards.Add("BAR_919t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = ComplexTask.Repeat(new SummonTask("BAR_914t3", SummonSide.RIGHT), 7) }
            }));
        }
    }
}
