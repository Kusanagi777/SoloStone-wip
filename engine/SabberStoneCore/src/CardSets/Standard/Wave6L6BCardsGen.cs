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
using static SabberStoneCore.CardSets.Standard.Wave4M8CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L5CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L6, part B: Descent of Dragons, Goblins vs Gnomes and Uldum cards that earlier waves left out.</summary>
    public static class Wave6L6BCardsGen
    {
        private static Action<Game, Controller, IEntity, IPlayable, int[]> EggPick, EnvoyGuess, ConstrictorPick;

        private static readonly string[] MalygosSpells = { "DRG_270t1", "DRG_270t11", "DRG_270t2", "DRG_270t4", "DRG_270t5", "DRG_270t6", "DRG_270t7", "DRG_270t8", "DRG_270t9" };
        private static readonly string[] FinleyPowers = { "AT_132_DRUID", "AT_132_HUNTER", "AT_132_MAGE", "AT_132_PALADIN", "AT_132_PRIEST", "AT_132_ROGUE",
            "AT_132_SHAMAN", "AT_132_WARLOCK", "AT_132_WARRIOR", "HERO_10bp2", "HERO_11bp2" };

        private static bool HoldsDragon(Controller c) => c.HandZone.Any(p => p is Minion && p.Card.IsRace(Race.DRAGON));

        private static void Swap(Game game, Controller me)
        {
            var mine = me.Hero.HeroPower.Card;
            var theirs = me.Opponent.Hero.HeroPower.Card;
            var stack = new TaskStack { Playables = new List<IPlayable>() };
            new ReplaceHeroPower(theirs).Process(game, me, me.Hero, null, stack);
            new ReplaceHeroPower(mine).Process(game, me.Opponent, me.Opponent.Hero, null, stack);
        }

        private static IPlayable Curse(Controller owner, IEntity giver, int count)
        {
            var curse = Entity.FromCard(owner, Cards.FromId("TSC_955t"), new EntityData
            {
                [GameTag.TAG_SCRIPT_DATA_NUM_1] = count, [GameTag.TAG_SCRIPT_DATA_NUM_2] = 2, [GameTag.CREATOR] = giver.Id, [GameTag.DISPLAYED_CREATOR] = giver.Id
            });
            Generic.AddHandPhase.Invoke(owner, curse);
            return curse;
        }

        /// <summary>Gives the controller's opponent an Abyssal Curse: each one deals 1 more than the last one generated for that player (a counter on the player).</summary>
        internal static void GiveCurse(Game game, Controller giver, IEntity source)
        {
            var owner = giver.Opponent;
            owner[CurseCounter] = owner[CurseCounter] + 1;
            Curse(owner, source, owner[CurseCounter]);
        }

        internal const GameTag CurseCounter = (GameTag)35970;

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // LEG_TTN_908 Crusader Aura: as TTN_908 (wave 4)
            cards.Add("LEG_TTN_908", cards["TTN_908"]);

            // ---- DRG_028 Dragon's Hoard ----
            // DRG_028 SPELL 1 (Rogue, Rare): Discover a Legendary minion from another class
            cards.Add("DRG_028", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Rarity == Rarity.LEGENDARY && CardSets.DungeonRun.UldumRules.IsOtherClass(controller, c));
                    DiscoverToHand(game, controller, source, Offer(game, pool));
                })
            }));

            // ---- DRG_031 Necrium Apothecary ----
            // DRG_031 MINION 4 2/5 (Rogue, Combo): draw a Deathrattle minion from your deck and gain its Deathrattle (DRG_031e)
            cards.Add("DRG_031", new CardDef(new Power
            {
                ComboTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion m && m.Card.Deathrattle);
                    if (drawn != null && drawn.Zone == controller.HandZone && drawn.Card.Power?.DeathrattleTask != null && source is IPlayable me)
                        PayloadRules.GainDeathrattles(me, drawn, "DRG_031e");
                })
            }));
            cards.Add("DRG_031e", new CardDef());

            // ---- DRG_068 Living Dragonbreath ----
            // DRG_068 MINION 3 3/4 (Elemental): your minions can't be Frozen; when summoned, it unfreezes your frozen minions (Wave6Rules.CannotBeFrozen)
            cards.Add("DRG_068", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { foreach (var m in controller.BoardZone.ToList()) m.IsFrozen = false; })
            }) { Configure = card => { card.Implemented = true; card.PreventsFreezing = true; } });
            cards.Add("DRG_068e", new CardDef());

            // ---- DRG_082 Kobold Stickyfinger ----
            // DRG_082 MINION 5 4/4 (Rogue, Pirate): Battlecry: steal your opponent's weapon (a copy that keeps its Attack and Durability is equipped)
            cards.Add("DRG_082", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var weapon = controller.Opponent.Hero.Weapon;
                    if (weapon == null) return;
                    int attack = weapon.AttackDamage, damage = weapon.Damage;
                    var stolen = (Weapon)Entity.FromCard(controller, weapon.Card);
                    controller.Opponent.Hero.ClearWeapon();
                    controller.Opponent.SetasideZone.Add(weapon);
                    controller.Hero.AddWeapon(stolen);
                    stolen[GameTag.ATK] = attack;
                    stolen.Damage = damage;
                })
            }));

            // ---- DRG_086 Chromatic Egg ----
            // DRG_086 MINION 5 0/3 (Rogue): Battlecry: secretly Discover a Dragon to hatch into. Deathrattle: hatch (summon it)
            EggPick = Follow("DRG_086", (game, controller, source, chosen, data) =>
            {
                if (chosen != null && source is IPlayable egg) egg[GameTag.TAG_SCRIPT_DATA_NUM_1] = chosen.Card.AssetId;
            });
            cards.Add("DRG_086", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var offers = Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.DRAGON)));
                    if (offers.Length > 0) Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers, FollowUp(EggPick));
                    if (offers.Length > 0) if (controller.Choice != null) game.Facts.MarkDiscover(controller);
                }),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var hatch = Cards.FromAssetId(source[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    if (hatch != null) Summon(game, controller, source, hatch.Id, SummonSide.DEATHRATTLE);
                })
            }));
            cards.Add("DRG_086e", new CardDef());

            // ---- DRG_205 Nether Breath ----
            // DRG_205 SPELL 2 (Warlock, Legacy): deal 2 damage; if you're holding a Dragon, deal 4 damage with Lifesteal instead
            cards.Add("DRG_205", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter victim)) return;
                    if (HoldsDragon(controller)) source[GameTag.LIFESTEAL] = 1;
                    Generic.DamageCharFunc((IPlayable)source, victim, HoldsDragon(controller) ? 4 : 2, true);
                })
            }));

            // ---- DRG_208 Valdris Felgorge ----
            // DRG_208 MINION 7 4/4 (Warlock, Legendary): Battlecry: increase your maximum hand size to 12; draw 4 cards
            cards.Add("DRG_208", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    controller[GameTag.MAXHANDSIZE] = 12;
                    for (int i = 0; i < 4; i++) Generic.Draw(controller);
                })
            }));

            // ---- DRG_252 Phase Stalker ----
            // DRG_252 MINION 2 2/2 (Hunter, Beast): after you use your Hero Power, cast a Secret from your deck
            cards.Add("DRG_252", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.INSPIRE)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = ComplexTask.PutSecretFromDeck
                }
            }));

            // ---- DRG_253 Dwarven Sharpshooter, GVG_087 Steamwheedle Sniper ----
            // Your Hero Power (Steady Shot / Ballista Shot) can target minions (Wave6Rules.ShotTargets)
            cards.Add("DRG_253", new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.HeroPowerTargetsMinions = true; } });
            cards.Add("GVG_087", new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.HeroPowerTargetsMinions = true; } });

            // ---- DRG_270 Malygos, Aspect of Magic ----
            // DRG_270 MINION 5 2/8 (Mage, Dragon, Legendary): Battlecry: if you're holding a Dragon, Discover an upgraded Mage spell
            cards.Add("DRG_270", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (HoldsDragon(controller)) DiscoverToHand(game, controller, source, Offer(game, MalygosSpells.Select(Cards.FromId)));
                })
            }));
            cards.Add("DRG_270t1", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => { for (int i = 0; i < 4; i++) Generic.Draw(controller); }) }));
            cards.Add("DRG_270t11", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => SplitDamage(game, controller, source, 6, true)) }));
            cards.Add("DRG_270t2", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++) AddRandomToHand(game, controller, source, PoolOf(source, CardType.SPELL, CardClass.MAGE, c => true));
                })
            }));
            cards.Add("DRG_270t4", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => { foreach (var m in controller.Opponent.BoardZone.ToList()) Generic.DamageCharFunc((IPlayable)source, m, 2, true); }) }));
            cards.Add("DRG_270t5", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => { foreach (var m in controller.Opponent.BoardZone.ToList()) m.IsFrozen = true; }) }));
            cards.Add("DRG_270t6", new CardDef(MinionTarget, new Power { PowerTask = new TransformTask("DRG_270t6t", EntityType.TARGET) }));
            cards.Add("DRG_270t6t", new CardDef());
            cards.Add("DRG_270t7", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => { foreach (var m in controller.Opponent.BoardZone.ToList()) Generic.DamageCharFunc((IPlayable)source, m, 8, true); }) }));
            cards.Add("DRG_270t8", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter victim)) return;
                    Generic.DamageCharFunc((IPlayable)source, victim, 3, true);
                    victim.IsFrozen = true;
                })
            }));
            cards.Add("DRG_270t9", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, 8, true); })
            }));

            // ---- DRG_302 Grave Rune ----
            // DRG_302 SPELL 4 (Priest, Legacy): give a minion "Deathrattle: summon 2 copies of this" (new copies, not strict ones)
            cards.Add("DRG_302", new CardDef(MinionTarget, new Power { PowerTask = new AddEnchantmentTask("DRG_302e", EntityType.TARGET) }));
            cards.Add("DRG_302e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var card = source is Enchantment e ? e.Target?.Card : source.Card;
                    if (card == null) return;
                    for (int i = 0; i < 2; i++) Summon(game, controller, source, card.Id, SummonSide.DEATHRATTLE);
                })
            }));

            // ---- DRG_306 Envoy of Lazul ----
            // DRG_306 MINION 2 2/2 (Priest): Battlecry: look at 3 cards; guess which one is in your opponent's hand to get a copy of it
            EnvoyGuess = Follow("DRG_306", (game, controller, source, chosen, data) =>
            {
                if (chosen != null && data != null && data.Length > 0 && chosen.Card.AssetId == data[0]) AddCardToHand(controller, chosen.Card);
            });
            cards.Add("DRG_306", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var foe = controller.Opponent;
                    var real = PickOne(game, foe.HandZone.ToList());
                    if (real == null) return;
                    var others = foe.DeckZone.Where(p => !p.Card.IsSameCardAs(real.Card)).Select(p => p.Card).GroupBy(c => c.Identity).Select(g => g.First()).ToList();
                    var picked = new List<Card>();
                    while (picked.Count < 2 && others.Count > 0)
                    {
                        var pick = PickOne(game, others);
                        picked.Add(pick);
                        others.Remove(pick);
                    }
                    if (picked.Count < 2)
                        foreach (var id in game.HistoryFacts.Query.InitialDeckEntities(foe.Id).ToList())
                        {
                            if (!game.IdEntityDic.TryGetValue(id, out var e) || e.Card.IsSameCardAs(real.Card) || picked.Any(c => c.IsSameCardAs(e.Card))) continue;
                            picked.Add(e.Card);
                            if (picked.Count == 2) break;
                        }
                    var offers = picked.Concat(new[] { real.Card }).OrderBy(c => game.Random.Next()).ToArray();
                    game.OnRandomHappened(true);
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers, FollowUp(EnvoyGuess, new[] { real.Card.AssetId }));
                })
            }) { Configure = card => card.ConsumesHistory = true });

            // ---- DRG_308 Mindflayer Kaahrj ----
            // DRG_308 MINION 3 3/3 (Priest, Legendary): Battlecry: choose an enemy minion. Deathrattle: summon a new copy of it
            cards.Add("DRG_308", new CardDef(OptionalEnemyMinion, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m && m.Controller != controller) source[GameTag.TAG_SCRIPT_DATA_NUM_1] = m.Card.AssetId;
                }),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var card = Cards.FromAssetId(source[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    if (card != null) Summon(game, controller, source, card.Id, SummonSide.DEATHRATTLE);
                })
            }));
            cards.Add("DRG_308e", new CardDef());

            // ---- DRG_319 Goru the Mightree ----
            // DRG_319 MINION 7 5/5 (Druid, Taunt, Legendary): Battlecry: for the rest of the game your Treants have +1/+1 (DRG_319e4's aura)
            cards.Add("DRG_319", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "DRG_319e4", source, controller)) }));
            cards.Add("DRG_319e4", new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.AttackHealth_N(1)) { Restless = true, Condition = new SelfCondition(me => me is Minion && me.Card.Name == "Treant") }
            }));
            cards.Add("DRG_319e5", new CardDef());

            // ---- DRG_321 Rolling Fireball ----
            // DRG_321 SPELL 5 (Mage): deal 8 damage to a minion; excess damage continues to the left or right (a random side if both exist, chosen at cast)
            cards.Add("DRG_321", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion first)) return;
                    var board = first.Controller.BoardZone.ToList();
                    int at = board.IndexOf(first);
                    bool hasLeft = at > 0, hasRight = at < board.Count - 1;
                    var chain = new List<Minion> { first };
                    if (hasLeft || hasRight)
                    {
                        bool right;
                        if (hasLeft && hasRight) { game.OnRandomHappened(true); right = game.Random.Next(2) == 1; } else right = hasRight;
                        if (right) chain.AddRange(board.Skip(at + 1)); else chain.AddRange(board.Take(at).Reverse());
                    }
                    int remaining = SpellDamageRules.Amount((IPlayable)source, 8);
                    foreach (var m in chain)
                    {
                        if (remaining <= 0 || Dead(m) || m.Zone != m.Controller.BoardZone) break;
                        int health = m.Health;
                        bool shield = m.HasDivineShield;
                        m.TakeDamage((IPlayable)source, remaining);
                        if (remaining > health) remaining -= health; else break;
                        if (shield && remaining <= 0) break;
                    }
                })
            }));

            // ---- DRG_401 Grizzled Wizard ----
            // DRG_401 MINION 2 3/2: Battlecry: swap Hero Powers with your opponent until your next turn (both are ready after each swap)
            cards.Add("DRG_401", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Swap(game, controller);
                    Enchant(game, "DRG_401e", source, controller);
                })
            }));
            cards.Add("DRG_401d", new CardDef());
            cards.Add("DRG_401e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        Swap(game, controller);
                        e.Remove();
                    })
                }
            }));

            // ---- GVG_074 Kezan Mystic ----
            // GVG_074 MINION 4 4/3: Battlecry: take control of a random enemy Secret (not one you hold already; if none or your Secrets are full, destroy one)
            cards.Add("GVG_074", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var foe = controller.Opponent;
                    var all = foe.SecretZone.ToList();
                    if (all.Count == 0) return;
                    var fresh = all.Where(s => !controller.SecretZone.HasSameCard(s.Card)).ToList();
                    var pick = PickOne(game, fresh.Count > 0 ? fresh : all);
                    bool steal = fresh.Count > 0 && !controller.SecretZone.IsFull;
                    var card = pick.Card;
                    new MoveToGraveYard(EntityType.TARGET).Process(game, controller, source, pick, new TaskStack { Playables = new List<IPlayable> { pick } });
                    if (steal) PutSecret(game, controller, card);
                })
            }));

            // ---- ULD_229 Mischief Maker ----
            // ULD_229 MINION 3 3/3: Battlecry: swap the top card of your deck with your opponent's
            cards.Add("ULD_229", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var mine = controller.DeckZone.LastOrDefault();
                    var theirs = controller.Opponent.DeckZone.LastOrDefault();
                    if (mine == null || theirs == null) return;
                    var a = mine.Card; var b = theirs.Card;
                    controller.DeckZone.Remove(mine);
                    controller.Opponent.DeckZone.Remove(theirs);
                    controller.SetasideZone.Add(mine);
                    controller.Opponent.SetasideZone.Add(theirs);
                    Wave6L1CardsGen.AddOnTop(controller, source, b);
                    Wave6L1CardsGen.AddOnTop(controller.Opponent, source, a);
                })
            }));

            // ---- ULD_180 Sunstruck Henchman ----
            // ULD_180 MINION 4 6/5 (Rogue): at the start of your turn, 50% chance to fall asleep (summoning sickness: it cannot attack this turn)
            cards.Add("ULD_180", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        game.OnRandomHappened(true);
                        if (game.Random.Next(2) == 0 && source is Minion m) { m.IsExhausted = true; m[GameTag.EXHAUSTED] = 1; }
                    })
                }
            }));

            // ---- ULD_500 Sir Finley of the Sands ----
            // ULD_500 MINION 2 2/3 (Murloc): Battlecry: if your deck has no duplicates, Discover an upgraded Hero Power (11 of them)
            cards.Add("ULD_500", new CardDef(new[] { "AT_132_DRUID", "AT_132_HUNTER", "AT_132_MAGE", "AT_132_PALADIN", "AT_132_PRIEST", "AT_132_SHAMAN", "AT_132_ROGUE", "AT_132_WARLOCK", "AT_132_WARRIOR" }, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.DeckZone.GroupBy(p => p.Card.Identity).Any(g => g.Count() > 1)) return;
                    var offers = Offer(game, FinleyPowers.Select(Cards.FromId));
                    if (offers.Length > 0) Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.HEROPOWER, offers, null);
                    if (offers.Length > 0) if (controller.Choice != null) game.Facts.MarkDiscover(controller);
                })
            }));

            // ---- ULD_140 Supreme Archaeology, ULD_155 Unseal the Vault ----
            // ULD_140 SPELL 1 (Warlock, Quest): draw 20 cards. Reward: Tome of Origination (ULD_140p): draw a card, it costs (0) (ULD_140e)
            cards.Add("ULD_140", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = CardSets.DungeonRun.UldumRules.QuestProgress("ULD_140p")
                }
            }));
            cards.Add("ULD_140p", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = Generic.Draw(controller);
                    if (drawn != null && drawn.Zone == controller.HandZone) Enchant(game, "ULD_140e", source, drawn);
                })
            }));
            cards.Add("ULD_140e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) }));
            // ULD_155 SPELL 1 (Hunter, Quest): summon 20 minions. Reward: Pharaoh's Warmask (ULD_155p): give your minions +2 Attack (ULD_155e)
            cards.Add("ULD_155", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.SUMMON)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = CardSets.DungeonRun.UldumRules.QuestProgress("ULD_155p")
                }
            }));
            cards.Add("ULD_155p", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => EnchantAll(game, "ULD_155e", source, controller.BoardZone.Where(m => !Dead(m)).ToArray()))
            }));
            cards.Add("ULD_155e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));

            // ---- YOD_027 Chaos Gazer ----
            // YOD_027 MINION 3 4/3 (Warlock, Demon): Battlecry: curse a playable card in your opponent's hand; they have 1 turn to play it (YOD_027e discards it at their turn end)
            cards.Add("YOD_027", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var foe = controller.Opponent;
                    int next = Math.Min(foe[GameTag.MAXRESOURCES] > 0 ? foe[GameTag.MAXRESOURCES] : 10, foe.BaseMana + 1) - foe.OverloadOwed;
                    var pick = PickOne(game, foe.HandZone.Where(p => p.Cost <= next).ToList());
                    if (pick == null) return;
                    // the enchantment belongs to the cursed card's owner: it hears their turn end
                    var actor = Enchantment.GetInstance(foe, (IPlayable)source, pick, Cards.FromId("YOD_027e"));
                    actor.Power.Trigger?.Activate(actor);
                })
            }));
            cards.Add("YOD_027e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        if (e.Target is IPlayable card && card.Zone == controller.HandZone) DestroyCard(game, card);
                        e.Remove();
                    })
                }
            }));

            // ---- TID_744 Coilfang Constrictor ----
            // TID_744 MINION 4 5/4 (Beast): Battlecry: look at 3 cards in your opponent's hand and choose one; it can't be played next turn (TID_744e)
            ConstrictorPick = Follow("TID_744", (game, controller, source, chosen, data) =>
            {
                if (chosen == null || chosen.Zone != chosen.Controller.HandZone) return;
                PlayLockRules.LockHand(chosen, (IPlayable)source, "TID_744e", game.CurrentPlayer == chosen.Controller ? 2 : 1);
            });
            cards.Add("TID_744", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    ChooseAmong(controller, source, RandomIds(game, controller.Opponent.HandZone), ConstrictorPick))
            }));
            cards.Add("TID_744e", new CardDef(new Power { Trigger = PlayLockRules.Expiry() }));

            // ---- the Abyssal Curse family ----
            // TSC_955t SPELL 2 (Warlock): at the start of your turn take N damage (script data 1); it lasts 2 turns (script data 2) in your hand; playing it just uses it up
            cards.Add("TSC_955t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { }),
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is IPlayable curse) || curse.Zone != controller.HandZone) return;
                        int damage = Math.Max(1, curse[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                        int before = controller.Hero.Health;
                        controller.Hero.TakeDamage(curse, damage);
                        int dealt = Math.Max(0, before - controller.Hero.Health);
                        // Za'qul: the Curses its controller gave heal them for the damage they deal
                        var giver = game.IdEntityDic.TryGetValue(curse[GameTag.CREATOR], out var made) ? made.Controller : controller.Opponent;
                        if (dealt > 0 && giver.BoardZone.Any(m => m.Card.Id == "TSC_959" && !m.IsSilenced && !m.IsDormant)) giver.Hero.TakeHeal(curse, dealt);
                        int left = curse[GameTag.TAG_SCRIPT_DATA_NUM_2] - 1;
                        curse[GameTag.TAG_SCRIPT_DATA_NUM_2] = Math.Max(0, left);
                        if (left <= 0) DestroyCard(game, curse);
                    })
                }
            }) { Configure = card => { card.Implemented = true; } });
            // TSC_955 MINION 3 3/4 (Warlock, Undead): Battlecry: give your opponent an Abyssal Curse
            cards.Add("TSC_955", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => GiveCurse(game, controller, source)) }));
            // TSC_924 SPELL 6 (Warlock): deal 4 damage to all minions; give your opponent an Abyssal Curse
            cards.Add("TSC_924", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToList()) Generic.DamageCharFunc((IPlayable)source, m, 4, true);
                    GiveCurse(game, controller, source);
                })
            }));
            // TSC_956 SPELL 3 (Warlock): deal 4 damage to a minion; give your opponent an Abyssal Curse
            cards.Add("TSC_956", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter victim) Generic.DamageCharFunc((IPlayable)source, victim, 4, true);
                    GiveCurse(game, controller, source);
                })
            }));
            // TSC_959 MINION 5 6/6 (Warlock, Legendary): your Abyssal Curses heal you for the damage they deal. Battlecry: give your opponent an Abyssal Curse
            cards.Add("TSC_959", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => GiveCurse(game, controller, source)) }));
        }
    }
}
