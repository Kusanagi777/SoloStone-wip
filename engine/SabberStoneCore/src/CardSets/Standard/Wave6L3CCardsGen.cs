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
using static SabberStoneCore.CardSets.Standard.Wave4M7PathCardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M17CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L3CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L3, part C: the Caverns of Time (WON_) cards.</summary>
    public static class Wave6L3CCardsGen
    {
        private static Action<Game, Controller, IEntity, IPlayable, int[]> ChromieFollow, TelegramFollow, ViscidusFollow;
        private static readonly string[] Epochs = { "WON_041t", "WON_041t2", "WON_041t3", "WON_041t4" };
        private static readonly string[] Futures = { "WON_053t", "WON_053t2", "WON_053t3", "WON_053t4", "WON_053t5", "WON_053t6", "WON_053t7" };

        private static CardDef Loc(Action<Game, Controller, IEntity, IPlayable> body, LocationTargetKind kind = LocationTargetKind.None,
            Func<Controller, IPlayable, bool> when = null) =>
            new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = kind,
                    TargetCondition = when,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        body(game, controller, source, target);
                    })
                }
            }) { Configure = card => card.Implemented = true };

        /// <summary>A Casts When Drawn spell of Chromie: the same effect when drawn and when cast.</summary>
        private static CardDef Epoch(Action<Game, Controller, IEntity, IPlayable> body)
        {
            var task = Cust(body);
            return new CardDef(new Power { PowerTask = task, TopdeckTask = task });
        }

        /// <summary>The Secrets of the match's pool for effects that cast (not the hand pool, which holds no Secret).</summary>
        private static Card[] SecretPool(Game game, IEntity source, Func<Card, bool> where)
        {
            var pool = Cards.RandomPool(game, PoolDestination.Other, source);
            return pool.WithoutSource(pool.All.Where(c => c.Type == CardType.SPELL && c.IsSecret && where(c) && !c.IsUngeneratedQuest
                && !game.BlocksGenerated(c) && SabberStoneCore.CardSets.Client.WaveGate.Implemented(c) && !c.HideStat).ToArray(), source).ToArray();
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            ChromieFollow = Follow("WON_041", (g, c, s, chosen, d) =>
            {
                if (chosen == null) return;
                foreach (var id in Epochs.Where(id => id != chosen.Card.Id))
                    if (c.DeckZone.AddGenerated(Cards.FromId(id), s, shuffle: true) == null) break;
                Replay(g, c, s, chosen.Card);
            });
            TelegramFollow = Follow("WON_078", (g, c, s, chosen, d) =>
            {
                if (chosen == null || chosen.Zone != c.Opponent.HandZone) return;
                var opponent = c.Opponent;
                opponent.HandZone.Remove(chosen);
                opponent.SetasideZone.Add(chosen);
                opponent.DeckZone.AddGenerated(chosen.Card, s, shuffle: true);
                ComplexTask.SummonJadeGolem(SummonSide.SPELL).Process(g, c, s, null, new TaskStack { Playables = new List<IPlayable>() });
            });
            ViscidusFollow = Follow("WON_103", (g, c, s, chosen, d) =>
            {
                if (chosen != null && chosen.Zone == c.HandZone) Generic.DiscardBlock.Invoke(c, chosen);
                Generic.Draw(c); Generic.Draw(c);
            });

            // WON_015 LOCATION 1 (Druid, Epic): your next Choose One card this turn has both effects combined (WON_015e)
            cards.Add("WON_015", Loc((game, controller, source, target) =>
            {
                if (controller.AppliedEnchantments?.Any(e => e.Card.Id == "WON_015e") == true) return;
                Enchant(game, "WON_015e", source, controller);
                controller.AppliedEnchantments.Last(e => e.Card.Id == "WON_015e").ExpireAtEndOfTurn();
            }));
            cards.Add("WON_015e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.CHOOSE_BOTH, EffectOperator.ADD, 1)),
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventSource is IPlayable p && p.Card.ChooseOne),
                    SingleTask = RemoveEnchantmentTask.Task
                }
            }));

            // The Imposters: each turn in your hand they transform into a random minion of their Cost that gains a keyword
            Shifter(cards, "WON_026", "WON_026e", "WON_026e2", held => PoolOf(held, CardType.MINION, CardClass.INVALID, c => c.Cost == 3),
                new Power { Enchant = new Enchant(new Effect(GameTag.POISONOUS, EffectOperator.SET, 1)) });
            Shifter(cards, "WON_039", "WON_039e", "WON_039e2", held => PoolOf(held, CardType.MINION, CardClass.INVALID, c => c.Cost == 2),
                new Power { Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)) });
            Shifter(cards, "WON_077", "WON_077e", "WON_077e2", held => PoolOf(held, CardType.MINION, CardClass.INVALID, c => c.Cost == 4),
                new Power { Enchant = new Enchant(Effects.StealthEff) });

            // WON_040 SPELL 6 (Mage, Epic): cast 5 random Secrets from the past; at the start of your turn, destroy them (WON_040e)
            cards.Add("WON_040", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var before = controller.SecretZone.Select(s => s.Id).ToHashSet();
                    for (int i = 0; i < 5; i++)
                    {
                        // Not the same card as an active Secret (a reprint counts: Core and Legacy copies share the identity; an id test let
                        // CORE_AV_226 through after AV_226, and the Secret zone then refused it).
                        var pool = PastPool(source, CardType.SPELL, c => c.IsSecret && !controller.SecretZone.HasSameCard(c));
                        if (pool.Length == 0 || controller.SecretZone.Count >= 5) break;
                        Replay(game, controller, source, PickOne(game, pool));
                    }
                    foreach (var secret in controller.SecretZone.Where(s => !before.Contains(s.Id)).ToArray())
                        Enchant(game, "WON_040e", source, controller, secret.Id);
                })
            }));
            cards.Add("WON_040e", new CardDef(new Power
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

            // WON_041 MINION 6 4/? (Mage, Legendary): Battlecry: visit a Historical Epoch (cast one of four); shuffle the others into your deck
            cards.Add("WON_041", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
                        Epochs.Select(Cards.FromId).ToArray(), FollowUp(ChromieFollow)))
            }));
            cards.Add("WON_041t", Epoch((game, controller, source, target) =>
            {
                var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Rarity == Rarity.LEGENDARY);
                for (int i = 0; i < 2; i++) AddRandomToHand(game, controller, source, pool);
            }));
            cards.Add("WON_041t2", Epoch((game, controller, source, target) =>
            {
                foreach (var m in controller.BoardZone.ToArray()) Enchant(game, "WON_041t2e", source, m);
            }));
            cards.Add("WON_041t2e", PlusPlus(2));
            cards.Add("WON_041t3", Epoch((game, controller, source, target) =>
            {
                var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, c => true);
                for (int i = 0; i < 2; i++) AddRandomToHand(game, controller, source, pool);
            }));
            cards.Add("WON_041t4", Epoch((game, controller, source, target) =>
            {
                foreach (var e in LivingEnemies(controller)) Dmg(source, e, 2, true);
            }));

            // WON_053 MINION 3 3/3 (Paladin, Draenei, Legendary): Battlecry: Discover a Location from the future
            cards.Add("WON_053", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, Futures.Select(Cards.FromId))))
            }));
            // WON_053t Outskirts of Lordaeron: choose a minion; destroy all minions with less Attack than it
            cards.Add("WON_053t", Loc((game, controller, source, target) =>
            {
                if (!(target is Minion chosen)) return;
                int attack = chosen.AttackDamage;
                foreach (var m in game.Minions.Where(m => m.AttackDamage < attack && !m.ToBeDestroyed).ToArray()) m.Destroy();
            }, LocationTargetKind.Minion));
            // WON_053t2 Wind Rider Roost: summon a random 3-Cost minion and give it Charge (WON_053t2e)
            cards.Add("WON_053t2", Loc((game, controller, source, target) =>
            {
                var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == 3);
                if (pool.Length == 0) return;
                var m = Summon(game, controller, source, PickOne(game, pool).Id, SummonSide.RIGHT);
                if (m != null) Enchant(game, "WON_053t2e", source, m);
            }));
            cards.Add("WON_053t2e", new CardDef(new Power { Enchant = new Enchant(Effects.Charge) }));
            // WON_053t3 Xenedar: your next Battlecry this turn triggers twice (WON_053t3e)
            cards.Add("WON_053t3", Loc((game, controller, source, target) =>
            {
                var effect = TurnEffect(game, source, controller, "WON_053t3e");
            }));
            cards.Add("WON_053t3e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.EXTRA_BATTLECRIES_ADDITIONAL, EffectOperator.ADD, 1)),
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p is Minion m ? m.HasBattleCry : (p is Weapon || p is Hero) && p.Card[GameTag.BATTLECRY] == 1),
                    SingleTask = RemoveEnchantmentTask.Task
                }
            }));
            // WON_053t4 The Nighthold: cast three random Paladin Secrets
            cards.Add("WON_053t4", Loc((game, controller, source, target) =>
            {
                for (int i = 0; i < 3; i++)
                {
                    var have = controller.SecretZone.Select(s => s.Card.Id).ToHashSet();
                    var pool = SecretPool(game, source, c => c.Class == CardClass.PALADIN && !have.Contains(c.Id));
                    if (pool.Length == 0 || controller.SecretZone.Count >= 5) break;
                    Replay(game, controller, source, PickOne(game, pool));
                }
            }));
            // WON_053t5 Valdrakken: get two random Dragons with +2/+2 (WON_053t5e)
            cards.Add("WON_053t5", Loc((game, controller, source, target) =>
            {
                var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.DRAGON));
                for (int i = 0; i < 2; i++)
                {
                    var got = AddRandomToHand(game, controller, source, pool);
                    if (got != null) Enchant(game, "WON_053t5e", source, got);
                }
            }));
            cards.Add("WON_053t5e", PlusPlus(2));
            // WON_053t6 Ruins of Korune: draw 2 cards; swap their Costs
            cards.Add("WON_053t6", Loc((game, controller, source, target) =>
            {
                var first = Generic.Draw(controller);
                var second = Generic.Draw(controller);
                if (first == null || second == null || first.Zone != controller.HandZone || second.Zone != controller.HandZone) return;
                int a = first.Cost, b = second.Cost;
                CostRules.AddModifier((Playable)first, EffectOperator.SET, b);
                CostRules.AddModifier((Playable)second, EffectOperator.SET, a);
            }));
            cards.Add("WON_053t6e", new CardDef(new Power { Enchant = new Enchant() }));
            // WON_053t7 Temple of Earth: choose a friendly minion; summon a copy of it with +3 Health and Taunt that can't attack (WON_053t7e)
            cards.Add("WON_053t7", Loc((game, controller, source, target) =>
            {
                if (!(target is Minion chosen)) return;
                var local = new TaskStack { Playables = new List<IPlayable>() };
                new SummonCopyTask(EntityType.TARGET, false, true, SummonSide.RIGHT).Process(game, controller, source, chosen, local);
                if (local.Playables.LastOrDefault() is Minion copy) Enchant(game, "WON_053t7e", source, copy);
            }, LocationTargetKind.Minion, (c, t) => t != null && t.Controller == c));
            cards.Add("WON_053t7e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Health_N(3), Effects.TauntEff, new Effect(GameTag.CANT_ATTACK, EffectOperator.SET, 1))
            }));

            // WON_078 SPELL 4 (Rogue, Rare): look at 3 cards in your opponent's hand and shuffle one of them into their deck; summon a Jade Golem
            cards.Add("WON_078", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var picks = new List<IPlayable>(controller.Opponent.HandZone);
                    var ids = new List<int>();
                    while (picks.Count > 0 && ids.Count < 3)
                    {
                        var pick = PickOne(game, picks);
                        ids.Add(pick.Id);
                        picks.Remove(pick);
                    }
                    if (ids.Count == 0)
                    {
                        ComplexTask.SummonJadeGolem(SummonSide.SPELL).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                        return;
                    }
                    Generic.CreateChoice(controller, source, ChoiceType.GENERAL, ChoiceAction.STACK, ids);
                    controller.Choice.AfterChooseTask = FollowUp(TelegramFollow);
                })
            }));

            // WON_090 MINION 2 2/3 (Shaman, Elemental): Battlecry: draw an Overload card; you can't be Overloaded this turn (WON_090e)
            cards.Add("WON_090", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    DrawWhere(game, controller, p => p.Card.HasOverload);
                    TurnEffect(game, source, controller.Hero, "WON_090e");
                })
            }));
            cards.Add("WON_090e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { IsOneTurnEffect = true } }));

            // WON_091 SPELL 4 (Shaman, Epic): summon all five basic Totems; Overload (1)
            cards.Add("WON_091", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var id in new[] { "NEW1_009", "CS2_050", "CS2_051", "CS2_052", "CS2_058" })
                        if (Summon(game, controller, source, id, SummonSide.SPELL) == null) break;
                })
            }));

            // WON_103 LOCATION 3 (Warlock, Rare): look at 3 cards in your hand and choose one to discard; draw two cards
            cards.Add("WON_103", Loc((game, controller, source, target) =>
            {
                var picks = new List<IPlayable>(controller.HandZone);
                var ids = new List<int>();
                while (picks.Count > 0 && ids.Count < 3)
                {
                    var pick = PickOne(game, picks);
                    ids.Add(pick.Id);
                    picks.Remove(pick);
                }
                if (ids.Count == 0) { Generic.Draw(controller); Generic.Draw(controller); return; }
                Generic.CreateChoice(controller, source, ChoiceType.GENERAL, ChoiceAction.STACK, ids);
                controller.Choice.AfterChooseTask = FollowUp(ViscidusFollow);
            }));
            cards.Add("WON_103e", new CardDef());

            // WON_092h HERO 7 (Shaman, Legendary): Battlecry: draw a Charge, a Divine Shield, a Taunt and a Windfury minion
            cards.Add("WON_092h", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    DrawWhere(game, controller, p => p is Minion && p.Card[GameTag.CHARGE] == 1);
                    DrawWhere(game, controller, p => p is Minion && p.Card[GameTag.DIVINE_SHIELD] == 1);
                    DrawWhere(game, controller, p => p is Minion && p.Card[GameTag.TAUNT] == 1);
                    DrawWhere(game, controller, p => p is Minion && p.Card[GameTag.WINDFURY] == 1);
                })
            }));
            // WON_092p HEROPOWER 2: SWAT, INSECTS!: give your hero Divine Shield; they gain +3 Attack and Windfury this turn (WON_092he)
            cards.Add("WON_092p", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    controller.Hero.HasDivineShield = true;
                    Enchant(game, "WON_092he", source, controller.Hero);
                })
            }));
            cards.Add("WON_092he", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3), Effects.Windfury) { IsOneTurnEffect = true } }));

            // CS2_058 MINION 1 0/2 (Totem): at the end of your turn, give another friendly minion +1 Attack (CS2_058e); the Totem of WON_091
            cards.Add("CS2_058", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, controller.BoardZone.Where(m => m.Id != source.Id && !m.ToBeDestroyed).ToList());
                        if (pick != null) Enchant(game, "CS2_058e", source, pick);
                    })
                }
            }));
            cards.Add("CS2_058e", Attack(1));

            // WON_318 WEAPON 2 (Rogue, Epic): your Hero Power gives this +1 Attack instead of replacing it (WeaponTask)
            cards.Add("WON_318", new CardDef(new Power()) { Configure = card => { card.Implemented = true; card.HeroPowerBuffsWeapon = true; } });
        }
    }
}
