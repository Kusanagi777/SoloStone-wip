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
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M17CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H5: the Quickdraw cards (Actions/QuickdrawRules: <see cref="QuickdrawRules.Active"/> is true when the card was
    /// played from the hand in the turn it entered it). A Quickdraw that damages "the target" of a minion (Sunspot Dragon) takes an optional
    /// target that is used only with the Quickdraw. Comments: id, type, cost, the effect.
    /// </summary>
    public static class Wave5H5QuickdrawCardsGen
    {
        private static bool Quick(IEntity source) => QuickdrawRules.Active(source);

        private static Action<Game, Controller, IEntity, IPlayable, int[]> FarmHandFollow, BankerFollow, MisfireFollow;

        private static readonly int[] MisfireDamage = { 3, 2, 1 };

        private static IEnumerable<Minion> LivingMinions(Game game) => game.Minions.Where(m => !Dead(m) && !m.Untouchable);

        private static void MisfireChoose(Game game, Controller controller, IEntity source, int step)
        {
            var ids = LivingMinions(game).Select(m => m.Id).ToList();
            if (ids.Count == 0 || step >= MisfireDamage.Length) return;
            // A choice opened inside the follow-up of the one before is chained behind it (as CreateChoiceCards does).
            var choice = new Choice(controller)
            {
                ChoiceType = ChoiceType.GENERAL,
                ChoiceAction = ChoiceAction.STACK,
                Choices = ids,
                SourceId = source.Id,
                AfterChooseTask = FollowUp(MisfireFollow, new[] { step }, false)
            };
            if (controller.Choice == null) controller.Choice = choice;
            else
            {
                var last = controller.Choice;
                while (last.NextChoice != null) last = last.NextChoice;
                last.NextChoice = choice;
            }
        }

        /// <summary>The Quickdraw cards of the match (the Wild pool of generated cards: minions, spells, weapons).</summary>
        private static Card[] QuickdrawPool(IEntity source, Func<Card, bool> where) =>
            new[] { CardType.MINION, CardType.SPELL, CardType.WEAPON }.SelectMany(type => FamilyPool(source, type, c => c[(GameTag)2905] == 1 && where(c))).ToArray();

        private static void FlintGive(Game game, Controller controller, IEntity source)
        {
            var card = AddRandomToHand(game, controller, source, QuickdrawPool(source, c => true));
            if (card == null) return;
            var marker = controller.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "WW_379e");
            card[FlintMark] = marker?.Id ?? 0;
        }

        private const GameTag FlintMark = (GameTag)31487;

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            FarmHandFollow = Follow("WW_358", (g, c, s, chosen, d) => { if (Quick(s)) Enchant(g, "WW_358e", s, chosen); });
            BankerFollow = Follow("WW_384", (g, c, s, chosen, d) => DrawChosen(c, chosen));
            MisfireFollow = Follow("WW_348", (g, c, s, chosen, d) =>
            {
                int step = d[0];
                if (chosen is Minion m) Dmg(s, m, MisfireDamage[step]);
                MisfireChoose(g, c, s, step + 1);
            });

            // WW_325 SPELL 3 (Shaman): Lifesteal. Deal 4 damage to a minion. Quickdraw: costs (1)
            cards.Add("WW_325", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is Minion m) Dmg(source, m, 4); }),
                Aura = new AdaptiveCostEffect(p => p.Zone is Model.Zones.HandZone && p[QuickdrawRules.Entered] == p.Game.Turn && p.Card.Cost > 1 ? p.Card.Cost - 1 : 0)
            }));
            // WW_348 SPELL 2 (Warrior, Epic): deal 3, 2 and 1 damage to random minions. Quickdraw: choose the targets
            cards.Add("WW_348", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (Quick(source)) { MisfireChoose(game, controller, source, 0); return; }
                    foreach (int damage in MisfireDamage)
                    {
                        var pick = PickOne(game, LivingMinions(game).ToList());
                        if (pick != null) Dmg(source, pick, damage);
                    }
                })
            }));
            // WW_358 MINION 3/4/3 (Death Knight, Naga): Battlecry: discover an Undead. Quickdraw: it costs (2) less (WW_358e)
            cards.Add("WW_358", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.UNDEAD))), FarmHandFollow))
            }));
            cards.Add("WW_358e", CostsLess(2));
            // WW_360 MINION 4/2/3 (Neutral, Rare): Taunt. Battlecry and Quickdraw: summon a copy of this
            cards.Add("WW_360", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, source.Card.Id, SummonSide.RIGHT);
                    if (Quick(source)) Summon(game, controller, source, source.Card.Id, SummonSide.RIGHT);
                })
            }));
            // WW_363 MINION 3/4/? (Rogue, Rare): Quickdraw or Combo: get a Coin
            cards.Add("WW_363", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (Quick(source) || controller.IsComboActive) AddCardToHand(controller, Cards.FromId("GAME_005"));
                })
            }));
            // WW_365 SPELL 2 (Paladin, Rare, Tradeable): set a minion's Attack and Health to 1 (WW_365e). Quickdraw: then deal 1 damage to it
            cards.Add("WW_365", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Enchant(game, "WW_365e", source, m);
                    if (Quick(source)) Dmg(source, m, 1);
                })
            }));
            cards.Add("WW_365e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1)) }));
            // WW_377 SPELL 2 (Mage, Rare): deal 2 damage to an enemy minion and its neighbors. Quickdraw: to all enemies instead
            cards.Add("WW_377", new CardDef(EnemyMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (Quick(source))
                    {
                        foreach (var e in LivingEnemies(controller)) Dmg(source, e, 2);
                        return;
                    }
                    if (!(target is Minion m)) return;
                    foreach (var x in Neighbours(m).Concat(new[] { m }).ToArray()) Dmg(source, x, 2);
                })
            }));
            // WW_379 MINION 2/2/2 (Neutral, Legendary): Battlecry: get a random Quickdraw card. If you play it this turn, repeat this (WW_379e)
            cards.Add("WW_379", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    TurnEffect(game, source, controller, "WW_379e");
                    FlintGive(game, controller, source);
                })
            }));
            cards.Add("WW_379e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (EventSource(game) is IPlayable played && played[FlintMark] == source.Id) FlintGive(game, controller, source);
                    })
                }
            }));
            // WW_384 MINION 3/2/? (Priest, Epic): Battlecry: discover a spell from your deck. Quickdraw: your opponent's deck instead
            cards.Add("WW_384", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (Quick(source)) DiscoverFromEnemyDeck(game, controller, source);
                    else Do(DiscoverFromDeck(p => p is Spell, (g, c, s, chosen) => DrawChosen(c, chosen)), game, controller, source);
                })
            }));
            // WW_403 SPELL 2 (Demon Hunter): deal 3 damage. Quickdraw: your opponent's next card costs (1) more (WW_403e1)
            cards.Add("WW_403", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Dmg(source, c, 3);
                    if (Quick(source)) Enchant(game, "WW_403e1", controller.Opponent.Hero, controller.Opponent);
                })
            }));
            cards.Add("WW_403e", Plain());
            cards.Add("WW_403e1", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.AddCost(1)) { Restless = true, Condition = new SelfCondition(me => true) },
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) => { if (source is Enchantment e) e.Remove(); })
                }
            }));
            cards.Add("WW_403e2", Plain());
            // WW_411 SPELL 1 (Rogue): discover a Quickdraw card from another class
            cards.Add("WW_411", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, QuickdrawPool(source,
                        c => c.Class != controller.HeroClass && c.Class != CardClass.NEUTRAL))))
            }));
            // WW_434 MINION 6/6/6 (Neutral, Dragon, Tradeable): Lifesteal. Quickdraw: deal 6 damage (the optional target)
            cards.Add("WW_434", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (Quick(source) && target is ICharacter c) Dmg(source, c, 6, false);
                })
            }));
            // WW_436 SPELL 3 (Warlock, Epic): discard your lowest Cost spell. Summon two 3/3 Tram Cars with Rush (WW_437t). Quickdraw: don't discard
            cards.Add("WW_436", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!Quick(source))
                    {
                        var spells = controller.HandZone.Where(p => p is Spell).ToList();
                        if (spells.Count > 0)
                        {
                            int low = spells.Min(p => p.Cost);
                            var pick = PickOne(game, spells.Where(p => p.Cost == low).ToList());
                            Generic.DiscardBlock.Invoke(controller, pick);
                        }
                    }
                    Summon(game, controller, source, "WW_437t", SummonSide.SPELL);
                    Summon(game, controller, source, "WW_437t", SummonSide.SPELL);
                })
            }));
            // WW_808 MINION 3/2/3 (Hunter, Beast): Rush, Poisonous. Quickdraw: gain Immune this turn (WW_808e)
            cards.Add("WW_808", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (Quick(source)) TurnEffect(game, source, source, "WW_808e"); })
            }));
            cards.Add("WW_808e", new CardDef(new Power { Enchant = new Enchant(Effects.Immune) { IsOneTurnEffect = true } }));
            // WW_823 SPELL 2 (Druid): restore 7 Health. Quickdraw: refresh 2 Mana Crystals
            cards.Add("WW_823", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Heal(source, c, 7);
                    if (Quick(source)) controller.UsedMana = Math.Max(0, controller.UsedMana - 2);
                })
            }));
            // WW_900 MINION 2/1/? (Neutral, Mech): Battlecry: deal 2 damage to a random enemy minion. Quickdraw: and one of its neighbors
            cards.Add("WW_900", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, controller.Opponent.BoardZone.Where(m => !Dead(m) && !m.Untouchable).ToList());
                    if (pick == null) return;
                    var neighbour = Quick(source) ? PickOne(game, Neighbours(pick).Where(m => !Dead(m) && !m.Untouchable).ToList()) : null;
                    Dmg(source, pick, 2, false);
                    if (neighbour != null) Dmg(source, neighbour, 2, false);
                })
            }));
        }

        // Discover a spell from the opponent's deck: the card of the choice is copied to the hand (the opponent keeps theirs).
        private static void DiscoverFromEnemyDeck(Game game, Controller controller, IEntity source)
        {
            var remaining = controller.Opponent.DeckZone.Where(p => p is Spell).ToList();
            var picks = new List<int>();
            while (remaining.Count > 0 && picks.Count < 3)
            {
                var pick = remaining.Choose(game.Random);
                picks.Add(pick.Id);
                remaining.RemoveAll(p => p.Card.IsSameCardAs(pick.Card));
            }
            if (picks.Count == 0) return;
            game.OnRandomHappened(true);
            Generic.CreateChoice(controller, source, ChoiceType.GENERAL, ChoiceAction.STACK, picks);
            controller.Choice.AfterChooseTask = FollowUp(Follow("WW_384e", (g, c, s, chosen, d) => { if (chosen != null) AddCardToHand(c, chosen.Card); }));
        }
    }
}
