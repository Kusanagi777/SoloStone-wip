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
using static SabberStoneCore.CardSets.Standard.Wave4M14CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L4CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L4, part B: Showdown in the Badlands (DEEP_ and WW_) cards that wave 4's batch M13 left out.</summary>
    public static class Wave6L4BCardsGen
    {
        private static Action<Game, Controller, IEntity, IPlayable, int[]> FossilFollow, SnakeFollow, NestFollow, VelarokFollow;

        private static CardDef Loc(Action<Game, Controller, IEntity, IPlayable> body, LocationTargetKind kind = LocationTargetKind.None, Func<Controller, IPlayable, bool> when = null) =>
            new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = kind,
                    TargetCondition = when,
                    RequiresFreeSlot = kind == LocationTargetKind.Minion,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        body(game, controller, source, target);
                    })
                }
            }) { Configure = card => card.Implemented = true };

        private static Card[] AnyTypePool(IEntity source, CardClass cardClass, Func<Card, bool> where) =>
            new[] { CardType.MINION, CardType.SPELL, CardType.WEAPON, CardType.LOCATION }.SelectMany(t => PoolOf(source, t, cardClass, where)).ToArray();

        /// <summary>The next Discover of a chain of Costs (Snake Eyes): the chosen card goes to the hand, then the rest of the Costs are offered.</summary>
        private static void NextRoll(Game game, Controller controller, IEntity source, int[] costs)
        {
            while (costs.Length > 0)
            {
                int cost = costs[0];
                var rest = costs.Skip(1).ToArray();
                var offers = Offer(game, AnyTypePool(source, CardClass.DEMONHUNTER, c => c.Cost == cost));
                if (offers.Length > 0) { DiscoverToHand(game, controller, source, offers, SnakeFollow, rest); return; }
                costs = rest;
            }
        }

        private static int Half(Game game, int value, bool high)
        {
            if (value <= 1) return high ? value : 0;
            return value % 2 == 0 ? value / 2 : (high ? value / 2 + 1 : value / 2);
        }

        /// <summary>Two halves of a number: odd numbers split into two different numbers, at random which half is the larger; 1 splits into 0 and 1 (Health 1 and 1).</summary>
        private static (int, int) Split(Game game, int value, bool isHealth)
        {
            if (value <= 1) return isHealth ? (1, 1) : (0, 1);
            if (value % 2 == 0) return (value / 2, value / 2);
            bool first = game.Random.Next(2) == 0;
            game.OnRandomHappened(true);
            return first ? (value / 2 + 1, value / 2) : (value / 2, value / 2 + 1);
        }

        private static bool EnteredThisTurn(IPlayable p) => p.Game.HistoryFacts.Query.HandEntries().Any(f => f.EntityId == p.Id && f.Turn == p.Game.Turn);

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // DEEP_001 SPELL 3 (Hunter, Rare): Discover a Beast and an Undead; swap their stats (DEEP_001e sets them)
            FossilFollow = Follow("DEEP_001", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                if (data == null || data.Length == 0 || data[0] == 0)
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.UNDEAD));
                    DiscoverToHand(game, controller, source, Offer(game, pool), FossilFollow, new[] { chosen.Id });
                    return;
                }
                if (!game.IdEntityDic.TryGetValue(data[0], out var other) || !(other is Minion first) || !(chosen is Minion second)) return;
                int a1 = first.AttackDamage, h1 = first.Health, a2 = second.AttackDamage, h2 = second.Health;
                Enchant(game, "DEEP_001e", source, first, a2, h2);
                Enchant(game, "DEEP_001e", source, second, a1, h1);
            });
            cards.Add("DEEP_001", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.BEAST))), FossilFollow, new[] { 0 }))
            }));
            cards.Add("DEEP_001e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0), Effects.SetMaxHealth(0)) { UseScriptTag = true } }));

            // DEEP_002 SPELL 3 (Mage, Rare): summon a random Elemental Companion: Hiffar (your spells cost 1 less), Luekk (Spell Damage +2), Me'sho (Elusive)
            cards.Add("DEEP_002", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Summon(game, controller, source, PickOne(game, new[] { "DEEP_002t", "DEEP_002t2", "DEEP_002t3" }), SummonSide.SPELL))
            }));
            cards.Add("DEEP_002t", new CardDef(new Power { Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Restless = true, Condition = SelfCondition.IsSpell } }));
            cards.Add("DEEP_002t2", new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.Tags[GameTag.SPELLPOWER] = 2; card.SpellPower = 2; } });
            cards.Add("DEEP_002t3", new CardDef());
            cards.Add("DEEP_002te", new CardDef());

            // DEEP_012 MINION 1 1/? (Demon Hunter, Elemental, Rush, Rare): Battlecry: take your weapon and gain its stats. Deathrattle: give it back
            cards.Add("DEEP_012", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var weapon = controller.Hero.Weapon;
                    if (weapon == null || !(source is Minion me)) return;
                    int attack = weapon.AttackDamage, durability = weapon.Durability;
                    weapon[GameTag.KEEP_ENCHANTMENTS] = 1;
                    controller.Hero.ClearWeapon();
                    weapon[GameTag.KEEP_ENCHANTMENTS] = 0;
                    controller.SetasideZone.Add(weapon);
                    me[GameTag.TAG_SCRIPT_DATA_NUM_1] = weapon.Id;
                    Enchant(game, "DEEP_012e", source, me, attack, durability);
                }),
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int id = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
                    if (id == 0) return;
                    source[GameTag.TAG_SCRIPT_DATA_NUM_1] = 0;
                    if (!game.IdEntityDic.TryGetValue(id, out var found) || !(found is Weapon weapon) || weapon.Zone != controller.SetasideZone) return;
                    controller.SetasideZone.Remove(weapon);
                    controller.Hero.AddWeapon(weapon);
                })
            }));
            cards.Add("DEEP_012e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true } }));

            // DEEP_015 MINION 3 3/? (Death Knight, Mech, Magnetic to Mechs or Undead, Reborn, Rare): the row's tag 2859 names the extra race
            cards.Add("DEEP_015", new CardDef(new Power { PowerTask = new MagneticTask("DEEP_015e") }));
            cards.Add("DEEP_015e", Mag(new Effect(GameTag.REBORN, EffectOperator.SET, 1)));

            // DEEP_017 SPELL 2 (Death Knight, Common): summon two 1/1 Silver Hand Recruits with "Deathrattle: summon a 1/1 Frail Ghoul" (DEEP_017e)
            cards.Add("DEEP_017", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var recruit = Summon(game, controller, source, "CS2_101t", SummonSide.SPELL);
                        if (recruit != null) Enchant(game, "DEEP_017e", source, recruit);
                    }
                })
            }));
            cards.Add("DEEP_017e", new CardDef(new Power { DeathrattleTask = Cust((game, controller, source, target) => Summon(game, controller, source, "HERO_11bpt", SummonSide.DEATHRATTLE)) }));

            // DEEP_019 LOCATION 4 (Warrior, Common): choose a damaged minion; summon a copy of it that goes Dormant for 1 turn (DEEP_019e)
            cards.Add("DEEP_019", Loc((game, controller, source, target) =>
            {
                var stack = new TaskStack { Playables = new List<IPlayable>() };
                new SummonCopyTask(EntityType.TARGET, addToStack: true, side: SummonSide.RIGHT).Process(game, controller, source, target, stack);
                if (stack.Playables.LastOrDefault() is Minion copy) DormantRules.Make(copy, 1, "DEEP_019e", source);
            }, LocationTargetKind.Minion, (c, t) => t is Minion m && m.Damage > 0));
            cards.Add("DEEP_019e", DormantRow());

            // WW_053 SPELL 4 (Priest, Common): get a copy of each card your opponent played last turn
            cards.Add("WW_053", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var played = game.HistoryFacts.Query.Plays().Where(f => f.ControllerId == controller.Opponent.Id && f.Turn == game.Turn - 1 && f.DefinitionKnown)
                        .Select(f => Cards.FromAssetId(f.DbfId)).Where(c => c != null).ToList();
                    foreach (var card in played) AddCardToHand(controller, card);
                })
            }) { Configure = UsesHistory });

            // WW_091 MINION 4 2/? (Warlock, Legendary): your Fel spells cost (2) less and have Lifesteal (HealingRules.FelSpellsHaveLifesteal). Battlecry: get two Barrels of Sludge
            cards.Add("WW_091", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) { Restless = true, Condition = new SelfCondition(me => IsFel(me)) },
                PowerTask = Cust((game, controller, source, target) => { GiveBarrel(controller, source); GiveBarrel(controller, source); })
            }));

            // WW_327 MINION 2 2/2 (Shaman, Murloc, Common): Battlecry: draw a spell; if you cast it this turn, gain +1/+2 and Taunt (WW_327e on you, WW_327e2 on the minion)
            cards.Add("WW_327", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Spell);
                    if (drawn == null) return;
                    var e = TurnEffect(game, source, controller, "WW_327e", drawn.Id, source.Id);
                })
            }));
            cards.Add("WW_327e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || target == null || target.Id != e[GameTag.TAG_SCRIPT_DATA_NUM_1]) return;
                        if (game.IdEntityDic.TryGetValue(e[GameTag.TAG_SCRIPT_DATA_NUM_2], out var cutter) && cutter is Minion m && m.Zone == controller.BoardZone && !m.ToBeDestroyed)
                            Enchant(game, "WW_327e2", source, m);
                        e.Remove();
                    })
                }
            }));
            cards.Add("WW_327e2", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2), Effects.TauntEff) }));

            // WW_333 MINION 2 2/3 (Neutral, Murloc, Epic): whenever your hand has less than 3 cards in it, get a random Murloc (until it has 3)
            cards.Add("WW_333", new CardDef(new Power()) { Configure = card =>
            {
                card.Implemented = true;
                card.OnHandBelowThree = Cust((game, controller, source, target) =>
                {
                    if (source is Minion m && (m.IsSilenced || m.ToBeDestroyed || m.Zone != controller.BoardZone)) return;
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.MURLOC));
                    while (controller.HandZone.Count < 3 && AddRandomToHand(game, controller, source, pool) != null) { }
                });
            } });

            // WW_337 MINION 3 3/? (Paladin, Naga, Legendary): Battlecry: if your deck started with no duplicates, get a permanent Mirage
            cards.Add("WW_337", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (StartedNoDuplicates(controller)) AddCardToHand(controller, Cards.FromId("WW_337t")); })
            }) { Configure = UsesHistory });
            // WW_337t SPELL (Mirage): at the start of your turn, transform into a copy of a minion in your deck (it stays in the hand)
            Shifter(cards, "WW_337t", "WW_337e", null, held => held.Controller.DeckZone.OfType<Minion>().Select(m => m.Card).ToArray());

            // WW_341 SPELL 3 (Paladin, Rare, Aura): your left-most minion has +2 Attack and Lifesteal; lasts 3 turns
            cards.Add("WW_341", new CardDef { Configure = card => AuraSpellRules.Declare(card, 3, AuraSpellClock.OwnerEnd,
                aura: new Aura(AuraType.BOARD, "WW_341e") { Restless = true, Condition = new SelfCondition(me => me is Minion m && m.ZonePosition == 0) }) });
            cards.Add("WW_341e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Lifesteal) }));

            // WW_364 MINION 3 3/? (Rogue, Legendary): while in your hand, play a card from another class to reveal Velarok's true form (WW_364t)
            cards.Add("WW_364", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is IPlayable held) || held.Zone != controller.HandZone || target == null || target.Id == held.Id) return;
                        var cls = target.Card.Class;
                        if (cls == CardClass.NEUTRAL || cls == CardClass.INVALID || cls == held.Card.Class) return;
                        HandProgressRules.UpgradeTo(held, Cards.FromId("WW_364t"));
                    })
                }
            }));
            VelarokFollow = Follow("WW_364", (game, controller, source, chosen, data) => { if (chosen != null) Enchant(game, "WW_364te", source, chosen); });
            cards.Add("WW_364t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pool = AnyTypePool(source, CardClass.INVALID, c => c.Class != CardClass.NEUTRAL && c.Class != CardClass.ROGUE && c.Class != CardClass.INVALID);
                        DiscoverToHand(game, controller, source, Offer(game, pool), VelarokFollow);
                    })
                }
            }));
            cards.Add("WW_364te", CostsLess(3));

            // WW_383 MINION 2 2/? (Neutral, Undead, Common): Battlecry: the next time you draw a spell, get a copy of it (WW_383e on you)
            cards.Add("WW_383", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "WW_383e", source, controller)) }));
            cards.Add("WW_383e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || !(target is Spell)) return;
                        AddCardToHand(controller, target.Card);
                        e.Remove();
                    })
                }
            }));

            // WW_399 MINION 3 4/? (Neutral, Common): Deathrattle: both players draw; destroy the card that costs less (a tie destroys none)
            cards.Add("WW_399", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var mine = Generic.Draw(controller);
                    var theirs = Generic.Draw(controller.Opponent);
                    if (mine == null || theirs == null || mine.Cost == theirs.Cost) return;
                    DestroyCard(game, mine.Cost < theirs.Cost ? mine : theirs);
                })
            }));

            // WW_400 MINION 3 2/? (Demon Hunter, Undead, Legendary): Battlecry: roll two dice, then Discover two cards of those Costs (doubles: three)
            SnakeFollow = Follow("WW_400", (game, controller, source, chosen, data) => { if (data != null && data.Length > 0) NextRoll(game, controller, source, data); });
            cards.Add("WW_400", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int a = game.Random.Next(1, 7), b = game.Random.Next(1, 7);
                    game.OnRandomHappened(true); game.OnRandomHappened(true);
                    NextRoll(game, controller, source, a == b ? new[] { a, a, a } : new[] { a, b });
                })
            }));
            for (int i = 1; i <= 6; i++) cards.Add($"WW_400t{i}", new CardDef());

            // WW_401 MINION 5 4/? (Demon Hunter, Legendary): Battlecry: if your deck started with no duplicates, fire six 2 damage shots at random minions in the enemy's hand
            cards.Add("WW_401", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!StartedNoDuplicates(controller)) return;
                    for (int i = 0; i < 6; i++)
                    {
                        var targets = controller.Opponent.HandZone.OfType<Minion>().ToList();
                        var pick = PickOne(game, targets);
                        if (pick == null) return;
                        pick.Damage += 2;
                        if (pick.Health <= 0)
                        {
                            Generic.RemoveFromZone(controller.Opponent, pick);
                            controller.Opponent.SetasideZone.Add(pick);
                        }
                    }
                })
            }) { Configure = UsesHistory });

            // WW_408 MINION 2 3/? (Demon Hunter, Mech, Epic): Battlecry: draw an Outcast card and slide it to the left side of your hand
            cards.Add("WW_408", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => IsOutcast(p));
                    if (drawn == null || drawn.Zone != controller.HandZone || drawn.ZonePosition == 0) return;
                    controller.HandZone.Remove(drawn);
                    controller.HandZone.Add(drawn, 0);
                })
            }));

            // WW_421 MINION 6 6/? (Neutral, Legendary): Battlecry: resurrect your Ogre-Gang minions (one of each) and give them Windfury
            cards.Add("WW_421", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var dead = DiedThisGame(game, controller).Where(c => c.Name.StartsWith("Ogre-Gang")).GroupBy(c => c.Id).Select(g => g.First()).ToList();
                    foreach (var minion in ResurrectAll(game, controller, source, dead)) minion[GameTag.WINDFURY] = 1;
                })
            }));

            // WW_422 SPELL 3 (Mage, Epic, Secret): when the enemy plays a card on the turn that it entered their hand, get a copy that costs (0)
            cards.Add("WW_422", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_CARD)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    Condition = new SelfCondition(p => p != null && EnteredThisTurn(p)),
                    SingleTask = ComplexTask.Secret(Cust((game, controller, source, target) =>
                    {
                        var played = EventSource(game) ?? target;
                        if (played == null) return;
                        var copy = AddCardToHand(controller, played.Card);
                        if (copy is Playable playable) CostRules.AddModifier(playable, EffectOperator.SET, 0);
                    }))
                }
            }) { Configure = UsesHistory });
            // WW_422e / WW_422e2 (Fractured): the halves of Mes'Adune's Elemental (the Cost and the stats are set from the script data)
            cards.Add("WW_422e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } }));
            cards.Add("WW_422e2", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0), Effects.SetMaxHealth(0)) { UseScriptTag = true } }));

            // WW_425 SPELL 2 (Mage, Rare): draw a different Arcane spell; if you play it this turn, it casts twice (WW_425e)
            cards.Add("WW_425", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Spell && p.Card[GameTag.SPELL_SCHOOL] == 1 && p.Card.Id != "WW_425");
                    if (drawn == null || drawn.Zone != controller.HandZone) return;
                    RepeatRules.Mark(drawn, (IPlayable)source, "WW_425e");
                    drawn.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "WW_425e")?.ExpireAtEndOfTurn();
                })
            }));
            cards.Add("WW_425e", new CardDef { Configure = card => { card.Implemented = true; card.Power = new Power(); } });

            // WW_429 MINION 5 6/? (Mage, Elemental, Legendary): Battlecry: draw an Elemental; split it into two halves (Cost, Attack and Health, WW_422e / WW_422e2)
            cards.Add("WW_429", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion && p.Card.IsRace(Race.ELEMENTAL)) as Minion;
                    if (drawn == null || drawn.Zone != controller.HandZone) return;
                    var other = AddCardToHand(controller, drawn.Card) as Minion;
                    if (other == null) return;
                    var (c1, c2) = Split(game, drawn.Cost, false);
                    var (a1, a2) = Split(game, drawn.AttackDamage, false);
                    var (h1, h2) = Split(game, drawn.Health, true);
                    Enchant(game, "WW_422e", source, drawn, c1); Enchant(game, "WW_422e2", source, drawn, a1, h1);
                    Enchant(game, "WW_422e", source, other, c2); Enchant(game, "WW_422e2", source, other, a2, h2);
                })
            }));

            // WW_430 MINION 4 2/? (Mage, Legendary): cards that didn't start in your deck cost (4) less (but not less than 1)
            cards.Add("WW_430", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, new Effect(GameTag.COST, EffectOperator.SUB, 4)) { Restless = true,
                    Condition = new SelfCondition(me => me.Game.HistoryFacts.Query.KnownOrigin(me.Id, me.Controller.Id) == false) }
            }) { Configure = UsesHistory });
            cards.Add("WW_430e", new CardDef());

            // WW_816 SPELL 3 (Druid, Common): draw two Dragons; give them +1/+1 (WW_816e)
            cards.Add("WW_816", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var drawn = DrawWhere(game, controller, p => IsDragon(p));
                        if (drawn != null && drawn.Zone == controller.HandZone) Enchant(game, "WW_816e", source, drawn);
                    }
                })
            }));
            cards.Add("WW_816e", PlusPlus(1));
            cards.Add("WW_816t", new CardDef());

            // WW_824 MINION 8 8/? (Druid, Dragon, Legendary): Battlecry: if your deck started with no duplicates, summon the Purified Dragon Nest
            cards.Add("WW_824", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (StartedNoDuplicates(controller)) Summon(game, controller, source, "WW_824t", SummonSide.RIGHT); })
            }) { Configure = UsesHistory });
            NestFollow = Follow("WW_824", (game, controller, source, chosen, data) => { if (chosen != null) Enchant(game, "WW_824e", source, chosen); });
            cards.Add("WW_824t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Minion nest) || nest.Zone != controller.BoardZone) return;
                        var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.DRAGON) && c.Id != "WW_824");
                        DiscoverToHand(game, controller, source, Offer(game, pool), NestFollow);
                    })
                }
            }));
            cards.Add("WW_824e", CostsLess(4));

            // WW_827 MINION 2 2/? (Neutral, Common): at the end of your turn, get a 1/2 Whelp with Taunt (WW_816t, Happy Whelp)
            cards.Add("WW_827", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("WW_816t")))
                }
            }));
        }
    }
}
