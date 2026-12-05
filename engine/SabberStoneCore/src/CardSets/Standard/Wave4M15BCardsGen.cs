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
using static SabberStoneCore.CardSets.Standard.Wave4M8CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M6CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M15, part B: the spells and Locations of Whizbang's Workshop (MIS_ and TOY_).</summary>
    public static class Wave4M15BCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            SpotFollow = Follow("spot-the-difference", (g, c, s, chosen, d) => SpotTheDifference(g, c, s, d[0]));
            Spells1(cards);
            Spells2(cards);
            Spells3(cards);
            Locations(cards);
        }

        private static void Summons(Game game, Controller controller, IEntity source, int count, Func<Card, bool> where)
        {
            for (int i = 0; i < count; i++) SummonRandomCost(game, controller, source, where, SummonSide.SPELL);
        }

        private static void Spells1(Dictionary<string, CardDef> cards)
        {
            // MIS_104 SPELL 1 (Hunter, Rare): add 5 random Beasts to your hand; they are Temporary
            cards.Add("MIS_104", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.BEAST));
                    for (int i = 0; i < 5; i++) MakeTemporary(AddRandomToHand(game, controller, source, pool));
                })
            }));
            // MIS_105 SPELL 2 (Hunter): Secret: after your opponent plays a minion, spell or weapon, draw a card of the other 2 types
            cards.Add("MIS_105", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Secret(Cust((game, controller, source, target) =>
                    {
                        if (target == null) return;
                        var type = target.Card.Type;
                        if (type != CardType.MINION && type != CardType.SPELL && type != CardType.WEAPON) return;
                        DrawWhere(game, controller, p => p.Card.Type != type && (p.Card.Type == CardType.MINION || p.Card.Type == CardType.SPELL || p.Card.Type == CardType.WEAPON));
                    }))
                }
            }));
            // MIS_107 SPELL 2 (Mage, Rare): deal $3 damage split among all enemy minions; if your deck has no minions, deal $3 more
            cards.Add("MIS_107", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int amount = SpellDamageRules.Amount((IPlayable)source, 3 + (DeckHasNoMinions(controller) ? 3 : 0));
                    for (int i = 0; i < amount; i++)
                    {
                        var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                        if (pick == null) break;
                        Generic.DamageCharFunc((IPlayable)source, pick, 1, false);
                    }
                })
            }));
            // MIS_301 SPELL 3 (Druid, Rare): summon a 2/2 Treant (MIS_301t); draw a card for each Treant you control
            cards.Add("MIS_301", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "MIS_301t", SummonSide.SPELL);
                    int treants = controller.BoardZone.Count(m => m.Card.Name == "Treant");
                    for (int i = 0; i < treants; i++) Generic.Draw(controller);
                })
            }));
            cards.Add("MIS_301t", new CardDef());
            // MIS_302 SPELL 3 (Mage): freeze a minion; summon a Frozen copy of it
            cards.Add("MIS_302", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    m.IsFrozen = true;
                    var copy = Summon(game, controller, source, m.Card.Id, SummonSide.SPELL);
                    if (copy != null) copy.IsFrozen = true;
                })
            }));
            // MIS_700 SPELL 1 (Paladin): discover a Paladin weapon from the past; give it +1/+1 (MIS_700e)
            var mis700 = Follow("MIS_700", (g, c, s, chosen, d) => Enchant(g, "MIS_700e", s, chosen));
            cards.Add("MIS_700", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.WEAPON, CardClass.PALADIN, c => !Cards.IsFormatLegal(c, FormatType.FT_STANDARD));
                    DiscoverToHand(game, controller, source, Offer(game, pool), mis700);
                })
            }));
            cards.Add("MIS_700e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1)) }));
            // MIS_701 SPELL 5 (Shaman): transform ALL minions into random Legendary ones from the past
            cards.Add("MIS_701", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Rarity == Rarity.LEGENDARY && !Cards.IsFormatLegal(c, FormatType.FT_STANDARD));
                    foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray())
                    {
                        if (Dead(m) || m.Untouchable) continue;
                        var pick = PickOne(game, pool);
                        if (pick != null) Generic.TransformBlock(m.Controller, pick, m);
                    }
                })
            }));
            // MIS_707 SPELL 1 (Warlock): draw 2 cards; deal $3 damage to your hero; shuffle 2 copies of this into your deck
            cards.Add("MIS_707", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Generic.Draw(controller);
                    Generic.Draw(controller);
                    Generic.DamageCharFunc((IPlayable)source, controller.Hero, 3, true);
                    for (int i = 0; i < 2; i++) Generic.ShuffleIntoDeck(controller, source, Entity.FromCard(controller, source.Card));
                })
            }));
            // MIS_708 SPELL 1 (Rogue, Rare): add 5 random cards from other classes to your hand; they are Temporary
            cards.Add("MIS_708", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Func<Card, bool> other = c => c.Class != controller.HeroClass && c.Class != CardClass.NEUTRAL && c.Class != CardClass.INVALID;
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, other).Concat(PoolOf(source, CardType.SPELL, CardClass.INVALID, other))
                        .Concat(PoolOf(source, CardType.WEAPON, CardClass.INVALID, other)).ToArray();
                    for (int i = 0; i < 5; i++) MakeTemporary(AddRandomToHand(game, controller, source, pool));
                })
            }));
            // MIS_709 SPELL 4 (Paladin): Lifesteal; deal $4 damage to a minion; costs (1) if you've cast a Holy spell this turn
            cards.Add("MIS_709", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m) Generic.DamageCharFunc((IPlayable)source, m, 4, true);
                }),
                // "costs (1)": a set-cost effect, so other cost changes do not move it
                Aura = new Aura(AuraType.HAND, Effects.SetCost(1))
                {
                    Restless = true,
                    Condition = new SelfCondition(me => me is Spell && me.Card.Id == "MIS_709"
                        && me.Controller.CardsPlayedThisTurn.Any(c => c.Type == CardType.SPELL && IsHolyCard9(c)))
                }
            }));
            // MIS_714 SPELL 3 (Priest): summon a copy of an enemy minion; it attacks the original
            cards.Add("MIS_714", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion original)) return;
                    var copy = Summon(game, controller, source, original.Card.Id, SummonSide.SPELL);
                    if (copy != null && !Dead(original)) AttackWith(game, controller, copy, original);
                })
            }));
            // TOY_037 SPELL 2 (Mage): discover a Secret; set its Cost to (1) (TOY_037e)
            var toy037 = Follow("TOY_037", (g, c, s, chosen, d) => Enchant(g, "TOY_037e", s, chosen));
            cards.Add("TOY_037", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, CardClass.MAGE, c => c.IsSecret)), toy037))
            }));
            cards.Add("TOY_037e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) }));
            // TOY_046 SPELL 3 (Shaman): discover a 4-Cost minion; set its Attack and Health to 7 (TOY_046e)
            var toy046 = Follow("TOY_046", (g, c, s, chosen, d) => Enchant(g, "TOY_046e", s, chosen));
            cards.Add("TOY_046", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 4)), toy046))
            }));
            cards.Add("TOY_046e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(7)) }));
            // TOY_352 SPELL 1 (Hunter): draw a minion; if it's a Beast, draw a spell
            cards.Add("TOY_352", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion);
                    if (drawn != null && drawn.Card.IsRace(Race.BEAST)) DrawWhere(game, controller, p => p is Spell);
                })
            }));
            // TOY_353 SPELL 2 (Hunter, Rare): get all 3 Animal Companions; they cost (1) less (TOY_353e)
            cards.Add("TOY_353", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var id in new[] { "NEW1_032", "NEW1_033", "NEW1_034" })
                    {
                        var got = AddCardToHand(controller, Cards.FromId(id));
                        if (got != null) Enchant(game, "TOY_353e", source, got);
                    }
                })
            }));
            cards.Add("TOY_353e", CostsLess(1));
            // TOY_354 SPELL 4 (Hunter, Epic): summon six 1/1 Hounds (TOY_358t); any that can't fit give the others +1/+1 each (TOY_354e)
            cards.Add("TOY_354", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var summoned = new List<Minion>();
                    for (int i = 0; i < 6; i++)
                    {
                        if (controller.BoardZone.IsFull) break;
                        var hound = Summon(game, controller, source, "TOY_358t", SummonSide.SPELL);
                        if (hound != null) summoned.Add(hound);
                    }
                    int lost = 6 - summoned.Count;
                    if (lost > 0) foreach (var h in summoned) Enchant(game, "TOY_354e", source, h, lost, lost);
                })
            }));
            cards.Add("TOY_354e", ScriptStats);
            // TOY_371 SPELL 5 (Mage, Rare): draw 3 cards; if your deck has no minions, they cost (3) less (TOY_371e)
            cards.Add("TOY_371", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool none = DeckHasNoMinions(controller);
                    for (int i = 0; i < 3; i++)
                    {
                        var drawn = Generic.Draw(controller);
                        if (none && drawn != null && drawn.Zone == controller.HandZone) Enchant(game, "TOY_371e", source, drawn);
                    }
                })
            }));
            cards.Add("TOY_371e", CostsLess(3));
            // TOY_372 SPELL 7 (Mage, Epic): cast 5 random spells; if your deck has no minions, the spells cast cost (5) or more
            cards.Add("TOY_372", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool none = DeckHasNoMinions(controller);
                    for (int i = 0; i < 5 && game.State != State.COMPLETE; i++) CastRandom(game, controller, source, c => !none || c.Cost >= 5);
                })
            }));
            // TOY_374 SPELL 4 (Mage): discover a 3-Cost minion to summon; if your deck has no minions, repeat this
            cards.Add("TOY_374", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => SpotTheDifference(game, controller, source, DeckHasNoMinions(controller) ? 2 : 1))
            }));
            // TOY_377 SPELL 4 (Mage, Rare): deal $3 damage to a character; if it dies, summon a 3/6 Water Elemental (CS2_033)
            cards.Add("TOY_377", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter c)) return;
                    Generic.DamageCharFunc((IPlayable)source, c, 3, true);
                    if (c.Health <= 0 || c.IsDead) Summon(game, controller, source, "CS2_033", SummonSide.SPELL);
                })
            }));
            // TOY_378 SPELL 10 (Mage, Legendary): recast a random spell of each Cost you've cast this game (targets enemies if possible)
            cards.Add("TOY_378", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var group in CastSpells(game, controller).Where(c => c.Type == CardType.SPELL && !c.IsSameCardAs(source.Card)).GroupBy(c => c.Cost).OrderBy(g => g.Key).ToList())
                    {
                        if (game.State == State.COMPLETE) break;
                        var pick = PickOne(game, group.ToList());
                        if (pick != null) Recast(game, controller, pick, 0, null, true);
                    }
                })
            }) { Configure = UsesHistory });
            // TOY_384 SPELL 2 (Priest): silence all friendly minions, then give them +1/+2 (TOY_384e)
            cards.Add("TOY_384", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var minions = controller.BoardZone.ToArray();
                    foreach (var m in minions) if (!Dead(m)) m.Silence();
                    foreach (var m in minions) if (!Dead(m)) Enchant(game, "TOY_384e", source, m);
                })
            }));
            cards.Add("TOY_384e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) }));
            // TOY_387 SPELL 2 (Priest, Rare): draw your lowest and highest Cost Dragon
            cards.Add("TOY_387", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var dragons = controller.DeckZone.Where(IsDragon).ToList();
                    if (dragons.Count == 0) return;
                    int low = dragons.Min(p => p.Card.Cost), high = dragons.Max(p => p.Card.Cost);
                    var first = PickOne(game, dragons.Where(p => p.Card.Cost == low).ToList());
                    Generic.Draw(controller, first);
                    var rest = controller.DeckZone.Where(IsDragon).ToList();
                    if (rest.Count == 0) return;
                    high = rest.Max(p => p.Card.Cost);
                    Generic.Draw(controller, PickOne(game, rest.Where(p => p.Card.Cost == high).ToList()));
                })
            }));
            // TOY_506 SPELL 6 (Shaman, Epic): summon a random 3-Cost Beast, Dragon, Elemental and Murloc
            cards.Add("TOY_506", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var race in new[] { Race.BEAST, Race.DRAGON, Race.ELEMENTAL, Race.MURLOC })
                        SummonRandomCost(game, controller, source, c => c.Cost == 3 && c.IsRace(race), SummonSide.SPELL);
                })
            }));
            // TOY_508 SPELL 1 (Shaman): deal $2 damage; summon two 0/1 Frogs with Taunt (hexfrog)
            cards.Add("TOY_508", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Generic.DamageCharFunc((IPlayable)source, c, 2, true);
                    Summon(game, controller, source, "hexfrog", SummonSide.SPELL);
                    Summon(game, controller, source, "hexfrog", SummonSide.SPELL);
                })
            }));
            // TOY_510 SPELL 1 (Rogue, Rare): draw a minion; if it's a Pirate, get a Coin
            cards.Add("TOY_510", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion);
                    if (drawn != null && drawn.Card.IsRace(Race.PIRATE)) AddCardToHand(controller, Cards.FromId("GAME_005"));
                })
            }));
        }

        private static void SpotTheDifference(Game game, Controller controller, IEntity source, int rounds)
        {
            if (rounds <= 0) return;
            var offers = Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 3));
            if (offers.Length == 0) return;
            Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
                FollowUp(SpotFollow, new[] { rounds - 1 }, false));
        }

        private static Action<Game, Controller, IEntity, IPlayable, int[]> SpotFollow;

        private static void Spells2(Dictionary<string, CardDef> cards)
        {
            // TOY_519 SPELL 8 (Rogue, Epic): summon two random 4-Cost minions; costs (1) less for each card you've drawn this turn
            cards.Add("TOY_519", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Summons(game, controller, source, 2, c => c.Cost == 4)),
                Aura = new AdaptiveCostEffect(p => p.Controller.NumCardsDrawnThisTurn)
            }));
            // TOY_602 SPELL 6 (Warrior, Epic): summon the highest Cost minion from your hand, then deal $5 damage to it
            cards.Add("TOY_602", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var minions = controller.HandZone.Where(p => p is Minion).ToList();
                    if (minions.Count == 0) return;
                    int top = minions.Max(p => p.Cost);
                    var pick = PickOne(game, minions.Where(p => p.Cost == top).ToList());
                    var m = SummonFromHand(game, controller, source, pick, SummonSide.SPELL);
                    if (m != null) Generic.DamageCharFunc((IPlayable)source, m, 5, true);
                })
            }));
            // TOY_603 SPELL 3 (Warrior, Epic): choose a friendly Mech; summon a copy of it that attacks a random enemy, then dies
            cards.Add("TOY_603", new CardDef(FriendlyRaceTarget(Race.MECHANICAL), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    var copy = Summon(game, controller, source, m.Card.Id, SummonSide.SPELL);
                    if (copy == null) return;
                    AttackRandomEnemy(game, controller, copy, null);
                    if (!Dead(copy)) copy.Destroy();
                })
            }));
            // TOY_640 SPELL 4 (Demon Hunter, Rare): deal $5 damage to a minion; excess damage hits both neighbors; Outcast: gain Lifesteal
            cards.Add("TOY_640", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    if (OutcastRules.PlayedFromEdge((IPlayable)source)) source[GameTag.LIFESTEAL] = 1;
                    int amount = SpellDamageRules.Amount((IPlayable)source, 5);
                    int excess = Math.Max(0, amount - m.Health);
                    var board = m.Controller.BoardZone;
                    int pos = m.ZonePosition;
                    var neighbors = new List<Minion>();
                    if (pos - 1 >= 0 && pos - 1 < board.Count) neighbors.Add(board[pos - 1]);
                    if (pos + 1 < board.Count) neighbors.Add(board[pos + 1]);
                    Generic.DamageCharFunc((IPlayable)source, m, amount, false);
                    if (excess > 0) foreach (var n in neighbors) Generic.DamageCharFunc((IPlayable)source, n, excess, false);
                })
            }));
            // TOY_643 SPELL 2 (Demon Hunter): get 2 random Demons; Outcast: discover them instead
            cards.Add("TOY_643", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.DEMON));
                    if (OutcastRules.PlayedFromEdge((IPlayable)source)) DiscoverToHand(game, controller, source, Offer(game, pool, 2));
                    else for (int i = 0; i < 2; i++) AddRandomToHand(game, controller, source, pool);
                })
            }));
            // TOY_716 SPELL 4 (Paladin, Epic): summon a 1/2 Mech with Divine Shield and Taunt (Annoy-o-Tron); give your minions +1/+2 (TOY_716e)
            cards.Add("TOY_716", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "GVG_085", SummonSide.SPELL);
                    EnchantAll(game, "TOY_716e", source, controller.BoardZone.Cast<IPlayable>());
                })
            }));
            cards.Add("TOY_716e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) }));
            // TOY_804 SPELL 5 (Druid): summon two 2/5 Beetles with Taunt (TOY_804t); costs (3) less if you have Spell Damage
            cards.Add("TOY_804", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "TOY_804t", SummonSide.SPELL);
                    Summon(game, controller, source, "TOY_804t", SummonSide.SPELL);
                }),
                Aura = new AdaptiveCostEffect(p => p.Controller.CurrentSpellPower > 0 ? 3 : 0)
            }));
            cards.Add("TOY_804t", new CardDef());
            // TOY_805 SPELL 3 (Druid, Epic): reduce the Cost and Attack of minions in your deck by (1) (TOY_805e, TOY_805e2)
            cards.Add("TOY_805", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.DeckZone.Where(p => p is Minion).ToArray())
                    {
                        Enchant(game, "TOY_805e", source, m);
                        Enchant(game, "TOY_805e2", source, m);
                    }
                })
            }));
            cards.Add("TOY_805e", CostsLess(1));
            cards.Add("TOY_805e2", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(-1)) }));
            // TOY_851 SPELL 2 (Druid): discover a card from your deck; if you have Spell Damage, copy it
            cards.Add("TOY_851", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => true, (game, controller, source, chosen) =>
                {
                    var card = chosen.Card;
                    DrawChosen(controller, chosen);
                    if (controller.CurrentSpellPower > 0) AddCardToHand(controller, card);
                })
            }));
            // TOY_881 SPELL 1 (Paladin): give a minion with Divine Shield +2/+3 (TOY_881e)
            cards.Add("TOY_881", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m) Enchant(game, "TOY_881e", source, m);
                })
            }) { Configure = card => card.SourceTargetingPredicate = (_, target) => target is Minion m && m.HasDivineShield });
            cards.Add("TOY_881e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3)) }));
            // TOY_884 SPELL 8 (Warlock, Rare): summon copies of two Demons in your deck
            cards.Add("TOY_884", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var demons = controller.DeckZone.Where(p => p is Minion m && m.Card.IsRace(Race.DEMON)).ToList();
                    for (int i = 0; i < 2 && demons.Count > 0 && !controller.BoardZone.IsFull; i++)
                    {
                        var pick = PickOne(game, demons);
                        demons.Remove(pick);
                        Summon(game, controller, source, pick.Card.Id, SummonSide.SPELL);
                    }
                })
            }));
            // TOY_886 SPELL 2 (Warlock, Rare): resurrect your last Demon that died
            cards.Add("TOY_886", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var last = DiedThisGame(game, controller).LastOrDefault(c => c.Type == CardType.MINION && c.IsRace(Race.DEMON));
                    if (last != null) Summon(game, controller, source, last.Id, SummonSide.SPELL);
                })
            }) { Configure = UsesHistory });
            // TOY_907 SPELL 2 (Warrior): gain 6 Armor; costs (0) if you don't have any Armor
            cards.Add("TOY_907", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => controller.Hero.Armor += 6),
                Aura = new AdaptiveCostEffect(p => p.Controller.Hero.Armor == 0 ? p.Card.Cost : 0)
            }));
        }


        private static void Spells3(Dictionary<string, CardDef> cards)
        {
            // TOY_826 SPELL 2 (Death Knight, Rare): give all minions "Deathrattle: deal 1 damage to all minions" (TOY_826e)
            cards.Add("TOY_826", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    EnchantAll(game, "TOY_826e", source, controller.BoardZone.Concat(controller.Opponent.BoardZone).Cast<IPlayable>().ToArray()))
            }));
            cards.Add("TOY_826e", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray()) if (!Dead(m)) Generic.DamageCharFunc((IPlayable)source, m, 1, false);
                })
            }));
            // TOY_529 SPELL 8 (Warlock, Legendary): destroy your deck; in 5 turns, destroy the enemy hero (TOY_529e1 counts your turns down in its script data)
            cards.Add("TOY_529", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.DeckZone.ToArray()) DestroyCard(game, p);
                    Enchant(game, "TOY_529e1", source, controller, 5);
                })
            }));
            cards.Add("TOY_529e1", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (--source[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0) return;
                        if (source is Enchantment e) e.Remove();
                        controller.Opponent.Hero.Destroy();
                    })
                }
            }));
            // TOY_822 SPELL 2 (Death Knight, Epic): choose a friendly minion; discover a spell that costs (4) or less for it to cast when it dies (TOY_822e)
            cards.Add("TOY_822", new CardDef(FriendlyMinionTarget, new Power
            {
                // A decision recipe (snapshot-safe while the Discover is pending); the target comes back with the recipe.
                PowerTask = new DecisionSpellTask("wave4/TOY_822/v1",
                    new DiscoverThenContinueTask((g, c, s, stack) => Offer(g, PoolOf(s, CardType.SPELL, CardClass.INVALID, card => card.Cost <= 4)),
                        DiscoverRealRules.PrepareDiscover),
                    new CustomTask((g, c, s, t, stack) =>
                    {
                        var chosen = stack.Playables?.LastOrDefault();
                        if (chosen == null) return;
                        int asset = chosen.Card.AssetId;
                        Generic.RemoveFromZone(c, chosen);
                        if (t is Minion m && !Dead(m)) Enchant(g, "TOY_822e", s, m, asset);
                    }))
            }));
            cards.Add("TOY_822e", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var card = Cards.FromAssetId(source[GameTag.TAG_SCRIPT_DATA_NUM_1]);
                    if (card != null && card.Type == CardType.SPELL) Recast(game, controller, card, 0);
                })
            }));
            // TOY_376 MINION 3/? (Mage, Epic, Elemental): Battlecry: draw a Frost spell; at the start of your turns, reduce its Cost by (1) (TOY_376e1 -> TOY_376e)
            cards.Add("TOY_376", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => IsFrostSpell(p));
                    if (drawn != null) Enchant(game, "TOY_376e1", source, drawn);
                })
            }));
            cards.Add("TOY_376e", CostsLess(1));
            cards.Add("TOY_376e1", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (source is Enchantment e && e.Target is IPlayable p && p.Zone == controller.HandZone) Enchant(game, "TOY_376e", source, p);
                    })
                }
            }));
        }

        private static void Locations(Dictionary<string, CardDef> cards)
        {
            // TOY_359 LOCATION 2 (Hunter, Rare): deal 1 damage to a random enemy; repeat for each friendly Beast
            cards.Add("TOY_359", LocationNoTarget((game, controller, source, target) =>
            {
                int times = 1 + controller.BoardZone.Count(m => !Dead(m) && m.Card.IsRace(Race.BEAST));
                for (int i = 0; i < times; i++) DamageRandomEnemy(game, controller, source, 1);
            }));
            // TOY_507 LOCATION 3 (Shaman, Rare): draw a Battlecry minion; it costs (1) less (TOY_507e)
            cards.Add("TOY_507", LocationNoTarget((game, controller, source, target) =>
            {
                var drawn = DrawWhere(game, controller, p => p is Minion && p.Card[GameTag.BATTLECRY] == 1);
                if (drawn != null) Enchant(game, "TOY_507e", source, drawn);
            }));
            cards.Add("TOY_507e", CostsLess(1));
            // TOY_850 LOCATION 2 (Druid): gain Spell Damage +1 this turn only (TOY_850e)
            cards.Add("TOY_850", LocationNoTarget((game, controller, source, target) => Enchant(game, "TOY_850e", source, controller)));
            cards.Add("TOY_850e", new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)),
                Trigger = TriggerBuilder.Type(TriggerType.TURN_END).SetTask(RemoveEnchantmentTask.Task)
            }));
            // MIS_919 LOCATION 4 (Priest): choose an enemy minion; get a 1/1 copy of it that costs (1) (MIS_919e)
            cards.Add("MIS_919", new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.Minion,
                    TargetCondition = (c, t) => t.Controller != c,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        if (!(target is Minion m)) return;
                        var copy = AddCardToHand(controller, m.Card);
                        if (copy != null) Enchant(game, "MIS_919e", source, copy);
                    })
                }
            }) { Configure = card => card.Implemented = true });
            cards.Add("MIS_919e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1).Concat(new[] { Effects.SetCost(1) }).ToArray()) }));
        }
    }
}
