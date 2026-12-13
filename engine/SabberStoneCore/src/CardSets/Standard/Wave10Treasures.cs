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
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 10: the treasures of Kazakusan (ONY_005ta*, tb*, tc*) and of Treasure Hunter Eudora (VAC_464t*), the same 29 cards in two
    /// sets of rows. Each plays its row's text; the Dungeon Run versions (LOOTA_, GILA_, ULDA_, DALA_ treasures in CardSets/DungeonRun)
    /// were the templates only (their texts differ in places: the Dungeon Run Crusty gains double, its Spyglass has Echo). The enchantments
    /// are Kazakusan's own rows; Eudora's treasures, which have no enchantment rows, use them too.
    /// </summary>
    public static class Wave10Treasures
    {
        /// <summary>The treasures by name: Kazakusan's row and Eudora's row (the owner's 29 names; Eudora's pool is the 28 without Quel'Delar).</summary>
        internal static readonly IReadOnlyList<(string Name, string Kazakusan, string Eudora)> Rows = Array.AsReadOnly(new[]
        {
            ("Blade of Quel'Delar", "ONY_005tc5", "VAC_464t29"), ("Hilt of Quel'Delar", "ONY_005tc6", "VAC_464t30"),
            ("Spyglass", "ONY_005ta10", "VAC_464t10"), ("The Exorcisor", "ONY_005ta3", "VAC_464t4"),
            ("Mutating Injection", "ONY_005ta2", "VAC_464t3"), ("Necrotic Poison", "ONY_005ta1", "VAC_464t2"),
            ("Beastly Beauty", "ONY_005ta9", "VAC_464t27"), ("Canopic Jars", "ONY_005tb7", "VAC_464t18"),
            ("Clockwork Assistant", "ONY_005ta11", "VAC_464t11"), ("Crusty the Crustacean", "ONY_005ta7", "VAC_464t8"),
            ("Grimmer Patron", "ONY_005ta12", "VAC_464t26"), ("Hyperblaster", "ONY_005tb1", "VAC_464t14"),
            ("Looming Presence", "ONY_005ta8", "VAC_464t9"), ("Puzzle Box", "ONY_005ta13", "VAC_464t12"),
            ("Vampiric Fangs", "ONY_005tb14", "VAC_464t28"), ("Wax Rager", "ONY_005tb13", "VAC_464t22"),
            ("Ancient Reflections", "ONY_005tb8", "VAC_464t19"), ("Dr. Boom's Boombox", "ONY_005tb12", "VAC_464t21"),
            ("Banana Split", "ONY_005tb9", "VAC_464t20"), ("Bubba", "ONY_005ta5", "VAC_464t6"),
            ("Gnomish Army Knife", "ONY_005tb2", "VAC_464t15"), ("Pure Cold", "ONY_005ta4", "VAC_464t5"),
            ("Staff of Scales", "ONY_005tb5", "VAC_464t17"), ("Wand of Disintegration", "ONY_005tb4", "VAC_464t16"),
            ("Quel'Delar", "ONY_005tc7", "VAC_464t31"), ("Annoy-o Horn", "ONY_005tc3", "VAC_464t25"),
            ("Holy Book", "ONY_005ta6", "VAC_464t7"), ("Embers of Ragnaros", "ONY_005tc1", "VAC_464t23"),
            ("Book of the Dead", "ONY_005tc2", "VAC_464t24"),
        });

        /// <summary>The treasures' tokens and enchantments (Kazakusan's rows; Eudora's Beastly Beauty has its own Beautiful Beast).</summary>
        internal const string Bloodhound = "ONY_005ta5t", Snake = "ONY_005tb5t";

        /// <summary>The owner's Annoy-o Horn: each minion is one of Annoying Fan, Annoy-o-Tron, Annoy-o-Module, Psych-o-Tron, Annoy-o-Troupe.</summary>
        internal static readonly IReadOnlyList<string> Annoying = Array.AsReadOnly(new[] { "ETC_109", "GVG_085", "BOT_911", "OG_145", "ETC_321" });

        private static Dictionary<PlayReq, int> TargetMinion => Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET);

        /// <summary>The definition of the treasure <paramref name="name"/> for its row <paramref name="id"/> (<paramref name="beast"/>: the row's
        /// Beautiful Beast).</summary>
        private static CardDef Treasure(string name, string id, string beast)
        {
            switch (name)
            {
                case "Blade of Quel'Delar":
                    return new CardDef();                                           // WEAPON 1 2/?: no text
                case "Hilt of Quel'Delar":
                    return new CardDef(TargetMinion, new Power { PowerTask = new AddEnchantmentTask("ONY_005tc6e", EntityType.TARGET) });
                case "Spyglass":
                    // Put a copy of a random card in your opponent's hand into yours. It costs (3) less (GILA_503e "Insightful").
                    return new CardDef(new Power
                    {
                        PowerTask = Cust((game, controller, source, target) =>
                        {
                            var hand = controller.Opponent.HandZone.ToList();
                            if (hand.Count == 0 || controller.HandZone.IsFull) return;
                            var copy = Generic.Copy(controller, source, PickOne(game, hand), Zone.HAND);
                            if (copy?.Zone == controller.HandZone) Enchant(game, "GILA_503e", source, copy);
                        })
                    });
                case "The Exorcisor":
                    return new CardDef(new Power
                    {
                        Trigger = new Trigger(TriggerType.ATTACK)
                        {
                            TriggerSource = TriggerSource.HERO,
                            SingleTask = ComplexTask.Create(new ConditionTask(EntityType.EVENT_TARGET, SelfCondition.IsMinion),
                                new FlagTask(true, new SilenceTask(EntityType.EVENT_TARGET)))
                        }
                    });
                case "Mutating Injection":
                    return new CardDef(TargetMinion, new Power { PowerTask = new AddEnchantmentTask("ONY_005ta2e", EntityType.TARGET) });
                case "Necrotic Poison":
                    return new CardDef(TargetMinion, new Power { PowerTask = new DestroyTask(EntityType.TARGET) });
                case "Beastly Beauty":
                    return new CardDef(new Power
                    {
                        Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                        {
                            TriggerSource = TriggerSource.SELF,
                            SingleTask = Cust((game, controller, source, target) =>
                            {
                                if (!(source is Minion beauty) || beauty.Zone?.Type != Zone.PLAY || beauty.IsDead || beauty.ToBeDestroyed || beauty.Health <= 0) return;
                                if (!(game.CurrentEventData?.EventTarget is Minion)) return;
                                Generic.TransformBlock(controller, Cards.FromId(beast), beauty);
                            })
                        }
                    });
                case "Canopic Jars":
                    return new CardDef(new Power { PowerTask = new AddEnchantmentTask("ONY_005tb7e", EntityType.MINIONS) });
                case "Clockwork Assistant":
                    return new CardDef(new Power
                    {
                        Aura = new MultiAura(
                            new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => p.Controller.NumSpellsPlayedThisGame),
                            new AdaptiveEffect(GameTag.HEALTH, EffectOperator.ADD, p => p.Controller.NumSpellsPlayedThisGame))
                    });
                case "Crusty the Crustacean":
                    // Battlecry: Destroy a minion. Gain its Attack and Health (ONY_005ta7e "Om Nom Nom", +Attack/+Health)
                    return new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET), new Power
                    {
                        PowerTask = Cust((game, controller, source, target) =>
                        {
                            if (!(target is Minion victim) || !(source is Minion crusty)) return;
                            int attack = Math.Max(0, victim.AttackDamage), health = Math.Max(0, victim.Health);
                            victim.Destroy();
                            if (attack > 0 || health > 0) Enchant(game, "ONY_005ta7e", crusty, crusty, attack, health);
                        })
                    });
                case "Grimmer Patron":
                    return new CardDef(new Power
                    {
                        Trigger = new Trigger(TriggerType.TURN_END)
                        {
                            SingleTask = new CustomTask((game, controller, source, target, stack) =>
                            {
                                if (source is Minion patron && patron.Zone?.Type == Zone.PLAY && !patron.ToBeDestroyed && !controller.BoardZone.IsFull)
                                    new SummonCopyTask(EntityType.SOURCE).Process(game, controller, source, null, stack);
                            })
                        }
                    });
                case "Hyperblaster":
                    // Poisonous (row tag). Your hero is Immune while attacking (ONY_005tb1e)
                    return new CardDef(new Power
                    {
                        Trigger = new Trigger(TriggerType.ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = new AddEnchantmentTask("ONY_005tb1e", EntityType.HERO) }
                    });
                case "Looming Presence":
                    return new CardDef(new Power { PowerTask = ComplexTask.Create(new DrawTask(2), new ArmorTask(4)) });
                case "Puzzle Box":
                    return new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => PuzzleBox(game, controller, source)) });
                case "Vampiric Fangs":
                    return new CardDef(TargetMinion, new Power
                    {
                        PowerTask = Cust((game, controller, source, target) =>
                        {
                            if (!(target is Minion victim)) return;
                            int health = Math.Max(0, victim.Health);
                            victim.Destroy();
                            if (health > 0) new HealTask(health, EntityType.HERO).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                        })
                    });
                case "Wax Rager":
                    return new CardDef(new Power { DeathrattleTask = new SummonTask(id, SummonSide.DEATHRATTLE) });
                case "Ancient Reflections":
                    return new CardDef(TargetMinion, new Power
                    {
                        PowerTask = Cust((game, controller, source, target) =>
                        {
                            if (!(target is Minion chosen)) return;
                            for (int i = 0; i < 7 && !controller.BoardZone.IsFull; i++)
                            {
                                var stack = new TaskStack { Playables = new List<IPlayable>() };
                                if (new SummonCopyTask(EntityType.TARGET, addToStack: true).Process(game, controller, source, chosen, stack) != TaskState.COMPLETE
                                    || stack.Playables.Count == 0) break;
                                new AddEnchantmentTask("ONY_005tb8e", EntityType.STACK).Process(game, controller, source, null, stack);
                            }
                        })
                    });
                case "Dr. Boom's Boombox":
                    return new CardDef(new Power { PowerTask = new SummonTask("GVG_110t", 7) });
                case "Banana Split":
                    return new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET), new Power
                    {
                        PowerTask = ComplexTask.Create(new AddEnchantmentTask("ONY_005tb9e", EntityType.TARGET),
                            new SummonCopyTask(EntityType.TARGET), new SummonCopyTask(EntityType.TARGET))
                    });
                case "Bubba":
                    return new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
                    {
                        PowerTask = Cust((game, controller, source, target) => Bubba(game, controller, source, target))
                    });
                case "Gnomish Army Knife":
                    // Rush, Windfury, Divine Shield, Lifesteal, Poisonous, Taunt (ONY_005tb2e "Tooled Up!") and Stealth (a state, as DALA_702)
                    return new CardDef(TargetMinion, new Power
                    {
                        PowerTask = ComplexTask.Create(new AddEnchantmentTask("ONY_005tb2e", EntityType.TARGET), new SetGameTagTask(GameTag.STEALTH, 1, EntityType.TARGET))
                    });
                case "Pure Cold":
                    return new CardDef(new Power { PowerTask = ComplexTask.Create(new DamageTask(8, EntityType.OP_HERO, true), ComplexTask.Freeze(EntityType.OP_HERO)) });
                case "Staff of Scales":
                    return new CardDef(Req(PlayReq.REQ_NUM_MINION_SLOTS), new Power { PowerTask = new SummonTask(Snake, 3) });
                case "Wand of Disintegration":
                    return new CardDef(new Power { PowerTask = ComplexTask.Create(new SilenceTask(EntityType.OP_MINIONS), new DestroyTask(EntityType.OP_MINIONS)) });
                case "Quel'Delar":
                    return new CardDef(new Power
                    {
                        Trigger = new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = new DamageTask(4, EntityType.ENEMIES) }
                    });
                case "Annoy-o Horn":
                    return new CardDef(new Power
                    {
                        PowerTask = Cust((game, controller, source, target) =>
                        {
                            for (int i = 0; i < 7 && !controller.BoardZone.IsFull; i++)
                                if (Summon(game, controller, source, PickOne(game, Annoying), SummonSide.SPELL) == null) break;
                        })
                    });
                case "Holy Book":
                    // Silence and destroy a minion. Summon a 10/10 copy of it (the copy of the Silenced minion; GILA_804e "Holy Essence")
                    return new CardDef(TargetMinion, new Power
                    {
                        PowerTask = Cust((game, controller, source, target) =>
                        {
                            if (!(target is Minion minion) || minion.Zone?.Type != Zone.PLAY) return;
                            var card = minion.Card;
                            minion.Silence();
                            minion.Destroy();
                            if (controller.BoardZone.IsFull) return;
                            var copy = (Minion)Entity.FromCard(controller, card, new EntityData { [GameTag.DISPLAYED_CREATOR] = source.Id });
                            Generic.SummonBlock(game, copy, -1, source);
                            if (copy.Zone?.Type != Zone.PLAY) return;
                            copy.Silence();
                            Enchant(game, "GILA_804e", source, copy);
                        })
                    });
                case "Embers of Ragnaros":
                    return new CardDef(new Power { PowerTask = new EnqueueTask(3, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 8, true)) });
                case "Book of the Dead":
                    return new CardDef(new Power
                    {
                        PowerTask = new DamageTask(7, EntityType.ENEMIES, true),
                        Aura = new AdaptiveCostEffect(p => p.Game.HistoryFacts.Query.Deaths().Count())
                    }) { Configure = card => card.ConsumesHistory = true };
                default:
                    throw new ArgumentException("No treasure " + name);
            }
        }

        /// <summary>Puzzle Box: every minion becomes a random minion that costs (3) more (as GILA_910: CostTransformRules).</summary>
        private static void PuzzleBox(Game game, Controller controller, IEntity source)
        {
            var minions = controller.BoardZone.GetAll().Concat(controller.Opponent.BoardZone.GetAll()).ToArray();
            var pools = new Dictionary<int, IReadOnlyList<Card>>();
            foreach (var minion in minions)
            {
                if (minion.Zone?.Type != Zone.PLAY || minion.ToBeDestroyed) continue;
                var side = minion.Controller;
                if (!pools.TryGetValue(side.Id, out var pool))
                    using (game.GenerateFor(side))
                        pools[side.Id] = pool = RandomCardTask.GetCardList(source, CardType.MINION)
                            .Where(card => Client.WaveGate.Implemented(card) && card.Type == CardType.MINION).ToList();
                int cost = CostTransformRules.ResolveCost(minion.Card.Cost, 3, n => pool.Any(card => card.Cost == n));
                if (cost < 0) continue;
                var options = pool.Where(card => card.Cost == cost).ToList();
                Generic.ChangeEntityBlock(controller, minion, options[game.Random.Next(options.Count)], true);
            }
            game.OnRandomHappened(true);
        }

        /// <summary>Bubba: six 1/1 Bloodhounds with Rush (ONY_005ta5t), each attacking the chosen enemy minion while it stands (as GILA_410).</summary>
        private static void Bubba(Game game, Controller controller, IEntity source, IPlayable target)
        {
            var hounds = new List<Minion>();
            for (int i = 0; i < 6 && !controller.BoardZone.IsFull; i++)
            {
                var hound = (Minion)Entity.FromCard(controller, Cards.FromId(Bloodhound));
                Generic.SummonBlock.Invoke(game, hound, -1, (IPlayable)source);
                if (hound.Zone?.Type == Zone.PLAY) hounds.Add(hound);
            }
            game.DeathProcessingAndAuraUpdate();
            if (!(target is Minion victim) || victim.Controller == controller) return;
            foreach (var hound in hounds)
            {
                if (victim.Zone?.Type != Zone.PLAY || victim.IsDead || victim.ToBeDestroyed || victim.Health <= 0) break;
                if (hound.Zone?.Type != Zone.PLAY || hound.IsDead || hound.ToBeDestroyed) continue;
                var temp = game.CurrentEventData;
                Generic.AttackBlock.Invoke(controller, hound, victim, true, false);
                controller.NumOptionsPlayedThisTurn--;
                game.CurrentEventData = temp;
                game.DeathProcessingAndAuraUpdate();
            }
        }

        /// <summary>The treasures of one set of rows (Kazakusan's or Eudora's), their tokens and the enchantments they use.</summary>
        internal static void Add(Dictionary<string, CardDef> cards, bool kazakusan)
        {
            string beast = kazakusan ? "ONY_005ta9t" : "VAC_464t27t";
            foreach (var row in Rows)
            {
                string id = kazakusan ? row.Kazakusan : row.Eudora;
                var def = Treasure(row.Name, id, beast);
                if (row.Name == "Quel'Delar")
                {
                    // Quel'Delar is assembled in the hand from its Blade and its Hilt (the owner's notes; QuestRules' hand pairs)
                    string blade = kazakusan ? "ONY_005tc5" : "VAC_464t29", hilt = kazakusan ? "ONY_005tc6" : "VAC_464t30";
                    var previous = def.Configure;
                    def.Configure = card => { previous?.Invoke(card); QuestRules.RegisterHandPair(blade, hilt, id); };
                }
                cards.Add(id, def);
            }
            cards.Add(beast, new CardDef());
        }

        /// <summary>Kazakusan's tokens and enchantments, which both sets of treasures use (added once).</summary>
        internal static void AddHelpers(Dictionary<string, CardDef> cards)
        {
            cards.Add(Bloodhound, new CardDef());
            cards.Add(Snake, new CardDef());
            cards.Add("ONY_005tc6e", PlusPlus(3));
            cards.Add("ONY_005ta2e", new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(4).Append(Effects.TauntEff).ToArray()) }));
            cards.Add("ONY_005ta7e", new CardDef(new Power { Enchant = Enchants.Enchants.AddAttackHealthScriptTag }));
            cards.Add("ONY_005tb1e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Immune),
                Trigger = new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = RemoveEnchantmentTask.Task }
            }));
            cards.Add("ONY_005tb2e", new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(GameTag.RUSH, EffectOperator.SET, 1), new Effect(GameTag.WINDFURY, EffectOperator.SET, 1),
                    new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1), new Effect(GameTag.LIFESTEAL, EffectOperator.SET, 1),
                    new Effect(GameTag.POISONOUS, EffectOperator.SET, 1), new Effect(GameTag.TAUNT, EffectOperator.SET, 1))
            }));
            cards.Add("ONY_005tb7e", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                    Wave4M13CardsGen.SummonRandomCost(game, controller, source, card => card.Rarity == Rarity.LEGENDARY, SummonSide.DEATHRATTLE))
            }));
            cards.Add("ONY_005tb8e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1)) }));
            cards.Add("ONY_005tb9e", PlusPlus(2));
        }

        /// <summary>Kazakusan's enchantment and token rows the treasures use (support rows of the wave that adds them).</summary>
        internal static readonly IReadOnlyList<string> Helpers = Array.AsReadOnly(new[]
        {
            "ONY_005ta2e", "ONY_005ta5t", "ONY_005ta7e", "ONY_005tb1e", "ONY_005tb2e", "ONY_005tb5t", "ONY_005tb7e", "ONY_005tb8e", "ONY_005tb9e", "ONY_005tc6e"
        });
    }
}
