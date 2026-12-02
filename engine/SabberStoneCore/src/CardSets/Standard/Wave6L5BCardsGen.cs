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
using static SabberStoneCore.CardSets.Standard.Wave4M17CardsGen;
using SabberStoneCore.Model.Costs;
using static SabberStoneCore.CardSets.Standard.Wave6L5CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L5, part B: the March of the Lich King (NX2_ and RLK_) cards that wave 4 left out.</summary>
    public static class Wave6L5BCardsGen
    {
        // ---------------------------------------------------------------------------------------------------- Concoctions
        // Kinds: 0 Slimy (summon a random 3-Cost minion), 1 Dreadful (destroy a random enemy minion), 2 Bubbling (3 damage to the target),
        // 3 Hazy (a card of another class that costs 3 less), 4 Gleaming (draw 2).
        internal const GameTag ConcoctionTag = (GameTag)2500;
        private static readonly string[] BaseConcoctions = { "RLK_570t1", "RLK_570t2", "RLK_570t3", "RLK_570t4", "RLK_570t5" };
        // The mixed Concoction of two kinds (the first <= the second).
        private static readonly Dictionary<(int, int), string> MixedConcoctions = new Dictionary<(int, int), string>
        {
            [(0, 0)] = "RLK_570t1t4", [(0, 1)] = "RLK_570t1t2", [(0, 2)] = "RLK_570t1t3", [(0, 3)] = "RLK_570t1t1", [(0, 4)] = "RLK_570tt1",
            [(1, 1)] = "RLK_570t2t2", [(1, 2)] = "RLK_570t2t1", [(1, 3)] = "RLK_570t4t1", [(1, 4)] = "RLK_570tt4",
            [(2, 2)] = "RLK_570t3t", [(2, 3)] = "RLK_570t4t2", [(2, 4)] = "RLK_570tt2",
            [(3, 3)] = "RLK_570t4t3", [(3, 4)] = "RLK_570tt3", [(4, 4)] = "RLK_570tt5",
        };

        private static void ConcoctionEffect(Game game, Controller controller, IEntity source, IPlayable target, int kind)
        {
            switch (kind)
            {
                case 0:
                    var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 3));
                    if (pick != null) Summon(game, controller, source, pick.Id, SummonSide.SPELL);
                    break;
                case 1:
                    var victim = PickOne(game, controller.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable).ToList());
                    victim?.Destroy();
                    break;
                case 2:
                    if (target is ICharacter hit) Generic.DamageCharFunc((IPlayable)source, hit, 3, true);
                    break;
                case 3:
                    var other = PoolOf(source, CardType.INVALID, CardClass.INVALID, c => c.Class != CardClass.NEUTRAL && c.Class != controller.HeroClass
                        && c.Type != CardType.HERO && c.Type != CardType.HERO_POWER);
                    var added = AddRandomToHand(game, controller, source, other);
                    if (added != null) Enchant(game, "RLK_570e3", source, added);
                    break;
                default:
                    Generic.Draw(controller); Generic.Draw(controller);
                    break;
            }
        }

        private static CardDef Concoction(int[] kinds, int addMixedWith = -2)
        {
            var reqs = kinds.Contains(2) ? Req(PlayReq.REQ_TARGET_TO_PLAY) : null;
            var power = new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (int kind in kinds) ConcoctionEffect(game, controller, source, target, kind);
                    if (addMixedWith == -2) return;
                    // "Add another Concoction to your hand to mix together!": a Mixed Concoction of this kind and a random other one
                    int second = game.Random.Next(BaseConcoctions.Length);
                    game.OnRandomHappened(true);
                    var mixed = MixedConcoctions[(Math.Min(addMixedWith, second), Math.Max(addMixedWith, second))];
                    if (!controller.HandZone.IsFull) Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, Cards.FromId(mixed)));
                })
            };
            return reqs == null ? new CardDef(power) : new CardDef(reqs, power);
        }

        private static void AddRandomConcoction(Game game, Controller controller, IEntity source)
        {
            if (controller.HandZone.IsFull) return;
            int kind = game.Random.Next(BaseConcoctions.Length);
            game.OnRandomHappened(true);
            Generic.AddHandPhase.Invoke(controller, Entity.FromCard(controller, Cards.FromId(BaseConcoctions[kind])));
        }

        private static Action<Game, Controller, IEntity, IPlayable, int[]> BeltFirst, BeltSecond, VastFirst, VastSecond, ScytheFollow;
        private const GameTag Soul1 = (GameTag)35962, Soul2 = (GameTag)35963, Soul3 = (GameTag)35964;
        private static readonly GameTag[] SoulTags = { Soul1, Soul2, Soul3 };

        // ---------------------------------------------------------------------------------------------------- Anachronos
        private static void SendThroughTime(Game game, Controller controller, IEntity source, string enchantmentId)
        {
            var sent = new List<(Minion minion, int position)>();
            foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray())
                if (m != source && !m.IsDormant && !m.ToBeDestroyed) sent.Add((m, m.ZonePosition));
            foreach (var (m, position) in sent)
            {
                Generic.RemoveFromZone.Invoke(m.Controller, m);
                m.Controller.SetasideZone.Add(m);
                Enchant(game, enchantmentId, source, controller, m.Id, position);
            }
        }

        /// <summary>At the start of the sender's next turn, every minion sent comes back to its slot (left to right, so the slots are as they were).</summary>
        private static Trigger ReturnFromTime() => new Trigger(TriggerType.TURN_START)
        {
            SingleTask = Cust((game, controller, source, target) =>
            {
                var all = controller.AppliedEnchantments?.Where(x => x.Card.Id == "RLK_919e").ToList();
                if (all == null || !all.Contains(source as Enchantment)) return;
                var due = all.Select(x => (x, id: x[GameTag.TAG_SCRIPT_DATA_NUM_1], position: Math.Max(0, x[GameTag.TAG_SCRIPT_DATA_NUM_2]))).ToList();
                foreach (var entry in due) entry.x.Remove();
                foreach (var entry in due.OrderBy(d => d.position))
                {
                    if (!(ById(game, entry.id) is Minion m) || m.Zone == null || m.Zone.Type != Zone.SETASIDE) continue;
                    var owner = m.Controller;
                    if (owner.BoardZone.IsFull) continue;
                    Generic.RemoveFromZone.Invoke(owner, m);
                    Generic.SummonBlock.Invoke(game, m, Math.Min(entry.position, owner.BoardZone.Count), source);
                }
            })
        };

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // NX2_001 SPELL 4 (Mage): add 2 random Mage spells from the past to your hand; they cost (2) less (NX2_001e)
            cards.Add("NX2_001", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var added = AddRandomToHand(game, controller, source, PastPool(source, CardType.SPELL, c => c.Class == CardClass.MAGE));
                        if (added != null) Enchant(game, "NX2_001e", source, added);
                    }
                })
            }));
            cards.Add("NX2_001e", CostsLess(2));

            // NX2_033 MINION 10 11/11 (Neutral, Naga, Legendary): Taunt. Your odd-Cost cards cost (2) less; each of your turns swaps odd and even
            cards.Add("NX2_033", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) { Restless = true, Condition = new SelfCondition(me =>
                {
                    var game = me.Game;
                    int turns = (game.Turn + (me.Controller == game.FirstPlayer ? 1 : 0)) / 2;
                    int parity = me.Card.Cost % 2;
                    return turns % 2 == 1 ? parity == 1 : parity == 0;
                }) }
            }));

            // NX2_044 MINION 2 2/3 (Warlock, Naga, Rare): Battlecry: Discover a 1-Cost card; the opponent guesses
            cards.Add("NX2_044", new CardDef(new Power { PowerTask = Wave6L5ACardsGen.SuspiciousDiscover(3) }));

            // RLK_214 WEAPON 4 (Demon Hunter, Legendary): Start of Game: consume 3 different minions of your deck; leave behind Bound Souls (RLK_214t)
            cards.Add("RLK_214", new CardDef(new Power()) { Configure = card => { card.Implemented = true; StartOfGameRules.Declare(card, source =>
            {
                var owner = source.Controller;
                var kinds = owner.DeckZone.Where(p => p is Minion && p != source).GroupBy(p => p.Card.Identity).ToList();
                int consumed = 0;
                while (consumed < 3 && kinds.Count > 0)
                {
                    var group = kinds[source.Game.Random.Next(kinds.Count)];
                    source.Game.OnRandomHappened(true);
                    kinds.Remove(group);
                    var minion = group.First();
                    owner.DeckZone.Remove(minion);
                    owner.SetasideZone.Add(minion);
                    owner[SoulTags[consumed]] = minion.Card.AssetId;
                    consumed++;
                }
                for (int i = 0; i < consumed; i++) owner.DeckZone.AddGenerated(Cards.FromId("RLK_214t"), source, shuffle: true);
            }, priority: 100); } });
            ScytheFollow = Follow("RLK_214t", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                foreach (var tag in SoulTags)
                    if (controller[tag] == chosen.Card.AssetId) { controller[tag] = 0; break; }
            });
            cards.Add("RLK_214t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, SoulTags.Select(t => controller[t]).Where(a => a != 0).Select(Cards.FromAssetId).ToArray(), ScytheFollow))
            }));

            // RLK_218 MINION 3 2/? (Mage... Neutral): Spell Damage +2. Battlecry: your spells can't target heroes this turn (RLK_218e3 on you)
            cards.Add("RLK_218", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => TurnEffect(game, source, controller, "RLK_218e3"))
            }) { Configure = card => { card.Implemented = true; card.Tags[GameTag.SPELLPOWER] = 2; card.SpellPower = 2; } });
            cards.Add("RLK_218e3", new CardDef(new Power { Enchant = new Enchant(), Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task } }));

            // RLK_527 MINION 3 3/4 (Paladin, Dragon): Battlecry: until the end of your next turn, Dragons you summon gain Taunt and Divine Shield
            cards.Add("RLK_527", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Enchant(game, "RLK_527e2", source, controller, game.Turn + 2))
            }));
            cards.Add("RLK_527e2", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    Condition = new SelfCondition(me => me.Card.IsRace(Race.DRAGON)),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || !(target is Minion dragon)) return;
                        // The expiry turn (0: none, an enchantment made without the Battlecry's turn)
                        int until = e[GameTag.TAG_SCRIPT_DATA_NUM_1];
                        if (until != 0 && game.Turn > until) { e.Remove(); return; }
                        if (dragon.Controller != controller) return;
                        dragon[GameTag.TAUNT] = 1;
                        dragon[GameTag.DIVINE_SHIELD] = 1;
                    })
                }
            }));

            // RLK_534 SPELL 4 (Warlock, Rare): when you play or discard this, deal 5 damage randomly split among all enemies
            cards.Add("RLK_534", new CardDef(new Power
            {
                PowerTask = new EnqueueTask(5, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1), true),
                Trigger = new Trigger(TriggerType.DISCARD)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new EnqueueTask(5, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1), true)
                }
            }));

            // RLK_545 MINION 3 3/4 (Mage, Epic): Battlecry: transform the spells of your hand into ones that cost (3) more; they keep their Cost
            cards.Add("RLK_545", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var spell in controller.HandZone.Where(p => p is Spell).ToArray())
                    {
                        int cost = spell.Cost;
                        var pick = PickOne(game, PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c.Cost == cost + 3));
                        if (pick == null) continue;
                        var changed = Generic.ChangeEntityBlock.Invoke(controller, spell, pick, true);
                        if (changed is Playable changedCard) CostRules.AddModifier(changedCard, EffectOperator.SET, cost);
                    }
                })
            }));

            // RLK_546 SPELL 2 (Mage, Rare): Discover two spells that cost (3) or less. Swap their Costs
            VastSecond = Follow("RLK_546b", (game, controller, source, chosen, data) =>
            {
                var first = ById(game, data[0]) as Playable;
                if (first == null || !(chosen is Playable second) || first.Zone != controller.HandZone || second.Zone != controller.HandZone) return;
                int a = first.Cost, b = second.Cost;
                CostRules.AddModifier(first, EffectOperator.SET, b);
                CostRules.AddModifier(second, EffectOperator.SET, a);
            });
            VastFirst = Follow("RLK_546", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, controller.HeroClass, c => c.Cost <= 3)), VastSecond, new[] { chosen.Id });
            });
            cards.Add("RLK_546", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, controller.HeroClass, c => c.Cost <= 3)), VastFirst))
            }));
            cards.Add("RLK_546e", new CardDef());

            // The Concoction family: RLK_568 Concoctor, RLK_569 Potion Belt, RLK_570 Ghoulish Alchemist, RLK_571 Vile Apothecary, RLK_572 Potionmaster Putricide
            cards.Add("RLK_570t1", Concoction(new[] { 0 }, 0));
            cards.Add("RLK_570t2", Concoction(new[] { 1 }, 1));
            cards.Add("RLK_570t3", Concoction(new[] { 2 }, 2));
            cards.Add("RLK_570t4", Concoction(new[] { 3 }, 3));
            cards.Add("RLK_570t5", Concoction(new[] { 4 }, 4));
            foreach (var pair in MixedConcoctions)
                cards.Add(pair.Value, Concoction(pair.Key.Item1 == pair.Key.Item2 ? new[] { pair.Key.Item1, pair.Key.Item1 } : new[] { pair.Key.Item1, pair.Key.Item2 }));
            cards.Add("RLK_570e3", CostsLess(3));
            cards.Add("RLK_568", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => AddRandomConcoction(game, controller, source)) }));
            BeltSecond = Follow("RLK_569b", (game, controller, source, chosen, data) => { });
            BeltFirst = Follow("RLK_569", (game, controller, source, chosen, data) =>
                DiscoverToHand(game, controller, source, Offer(game, BaseConcoctions.Select(Cards.FromId)), BeltSecond));
            cards.Add("RLK_569", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, BaseConcoctions.Select(Cards.FromId)), BeltFirst))
            }));
            cards.Add("RLK_570", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, "RLK_570e4", source, controller);
                    var rule = controller.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "RLK_570e4");
                    CostRules.AddNextCardRule(controller, null, CardType.SPELL, null, null, 0, null, rule?.Id ?? 0);
                })
            }));
            cards.Add("RLK_570e4", new CardDef(new Power { Enchant = new Enchant(), Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = Cust((game, controller, source, target) => { }) } }));
            cards.Add("RLK_571", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = Cust((game, controller, source, target) => AddRandomConcoction(game, controller, source)) }
            }));
            cards.Add("RLK_572", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.ALL_MINIONS,
                    SingleTask = Cust((game, controller, source, target) => AddRandomConcoction(game, controller, source))
                }
            }));

            // RLK_591 MINION 6 6/6 (Neutral, Naga, Legendary): Deathrattle: for the rest of the game your first card each turn costs (0). You die in 3 turns
            cards.Add("RLK_591", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, "RLK_591e", source, controller, 3);
                    Enchant(game, "RLK_591e1", source, controller);
                })
            }));
            cards.Add("RLK_591e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        int left = e[GameTag.TAG_SCRIPT_DATA_NUM_1] - 1;
                        if (left > 0) { e[GameTag.TAG_SCRIPT_DATA_NUM_1] = left; return; }
                        e.Remove();
                        controller.Hero.Destroy();
                    })
                }
            }));
            cards.Add("RLK_591e1", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Aura = new Aura(AuraType.HAND, Effects.SetCost(0)) { Restless = true, Condition = new SelfCondition(me => me.Controller.CardsPlayedThisTurn.Count == 0) }
            }));
            cards.Add("RLK_591e2", new CardDef());

            // RLK_604 MINION 4 4/4 (Warrior, Beast Elemental, Legendary): Rush. Deathrattle: go Dormant (a Phoenix Egg). Cast a Fire spell to revive
            cards.Add("RLK_604", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) => Summon(game, controller, source, "RLK_604t", SummonSide.DEATHRATTLE))
            }));
            cards.Add("RLK_604t", new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.Dormant = new DormantDefinition(null, "RLK_218e",
                onAwaken: Cust((game, controller, source, target) =>
                {
                    if (source is Minion egg && egg.Zone == controller.BoardZone) Generic.ChangeEntityBlock.Invoke(controller, egg, Cards.FromId("RLK_604"), true);
                }),
                awakenCondition: new SelfCondition(me =>
                {
                    var q = me.Game.HistoryFacts.Query;
                    long since = q.Summons().LastOrDefault(f => f.EntityId == me.Id)?.Sequence ?? 0;
                    return q.Casts().Any(f => f.Sequence > since && f.ControllerId == me.Controller.Id && f.DefinitionKnown && IsFireCard(Cards.FromAssetId(f.DbfId)));
                })); } });
            cards.Add("RLK_218e", Wave6L4CardsGen.DormantRow());

            // RLK_912 MINION 1 1/3 (Shaman, Naga, Epic): Deathrattles given to this minion trigger twice
            cards.Add("RLK_912", new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.DoublesGivenDeathrattles = true; } });

            // RLK_919 / CORE_RLK_919 MINION 7 8/8 (Paladin, Dragon, Legendary): Battlecry: send all other minions 2 turns into the future (RLK_919e on you, one per minion)
            cards.Add("RLK_919", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => SendThroughTime(game, controller, source, "RLK_919e")) }));
            cards.Add("RLK_919e", new CardDef(new Power { Enchant = new Enchant(), Trigger = ReturnFromTime() }));

            // RLK_927 MINION 6 5/6 (Paladin, Epic): Battlecry: your next Paladin minion this turn costs Health instead of Mana (RLK_927e)
            cards.Add("RLK_927", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var turn = TurnEffect(game, source, controller, "RLK_927e");
                    CostRules.AddNextCardRule(controller, CostPaymentKind.Health, CardType.MINION, expiryTurn: game.Turn, enchantmentId: turn?.Id ?? 0);
                })
            }));
            cards.Add("RLK_927e", new CardDef(new Power { Enchant = new Enchant(), Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task } }));

            // RLK_952 MINION 3 3/4 (Mage... Neutral, Epic): enemy minions take double damage during your turn
            cards.Add("RLK_952", new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.DoublesEnemyMinionDamageOnOwnTurn = true; } });
        }
    }
}
