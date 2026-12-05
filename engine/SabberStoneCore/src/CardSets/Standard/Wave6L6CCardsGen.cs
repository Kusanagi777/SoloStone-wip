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
using static SabberStoneCore.Actions.QuestlineRules;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L6, part C: Darkmoon Faire, Scholomance, Stormwind, Barrens and Sunken City cards that earlier waves left out.</summary>
    public static class Wave6L6CCardsGen
    {
        private static Action<Game, Controller, IEntity, IPlayable, int[]> SilasTurn, GuidancePick, SphereChoice, StelinaPick, NetsSecond, YoinkApplied, JandicePick;
        private const GameTag PassageSlot = (GameTag)35980;      // 35980..35989: the entity ids of the hand that was set aside
        private const GameTag CThunPieces = (GameTag)35972;      // bits of the C'Thun pieces cast (controller)
        private const GameTag CThunBroken = (GameTag)35973;      // 1 while the controller's C'Thun was broken at the start of the game

        private static readonly string[] Pieces = { "DMF_254t3", "DMF_254t4", "DMF_254t5", "DMF_254t7" };

        // ---- the hand that is set aside and given back ----
        private static void SetAsideHand(Controller c, Enchantment actor)
        {
            int i = 0;
            foreach (var card in c.HandZone.ToList())
            {
                c.HandZone.Remove(card);
                c.SetasideZone.Add(card);
                if (i < 10) actor[(GameTag)((int)PassageSlot + i)] = card.Id;
                i++;
            }
        }

        private static void GiveBackHand(Game game, Controller c, Enchantment actor)
        {
            for (int i = 0; i < 10; i++)
            {
                int id = actor[(GameTag)((int)PassageSlot + i)];
                if (id == 0 || !game.IdEntityDic.TryGetValue(id, out var e) || !(e is IPlayable card) || card.Zone != c.SetasideZone) continue;
                c.SetasideZone.Remove(card);
                if (!Generic.AddHandPhase.Invoke(c, card)) c.GraveyardZone.Add(card);
            }
        }

        private static void Rotate(Game game, Controller c, bool thisWay)
        {
            // This Way: your minions move left, the opponent's right: your left-most goes to the enemy's left end, their right-most to your right end
            Minion Edge(Controller who, bool left) => (left ? who.BoardZone.ToList() : Enumerable.Reverse(who.BoardZone.ToList()).ToList()).FirstOrDefault(m => !m.IsDormant);
            var mine = Edge(c, thisWay);
            var theirs = Edge(c.Opponent, !thisWay);
            if (mine != null) Move(game, mine, c.Opponent, thisWay ? 0 : -1);
            if (theirs != null) Move(game, theirs, c, thisWay ? -1 : 0);
        }

        private static void Move(Game game, Minion minion, Controller to, int position)
        {
            if (to.BoardZone.IsFull) { minion.Destroy(); return; }
            using var dormantControl = DormantRules.PreserveControl(minion);
            using var historyControl = game.Facts.ControlTransfer(minion, minion);
            Minion removed = (Minion)minion.Zone.Remove(minion);
            game.AuraUpdate();
            removed.Controller = to;
            removed[GameTag.CONTROLLER] = to.PlayerId;
            to.BoardZone.Add(removed, position, applyEntrySetters: false, preserveAge: true);
            if (removed.HasCharge) removed.IsExhausted = false;
            else if (removed.IsRush) { removed.IsExhausted = false; removed.AttackableByRush = true; }
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // ---- DMF_074 Silas Darkmoon ----
            // DMF_074 MINION 7 4/4 (Neutral, Legendary): Battlecry: choose a direction to rotate all minions (the outermost minions switch control)
            SilasTurn = Follow("DMF_074", (game, controller, source, chosen, data) =>
            {
                if (chosen != null) Rotate(game, controller, chosen.Card.Id == "DMF_074a");
            });
            cards.Add("DMF_074", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
                        new[] { Cards.FromId("DMF_074a"), Cards.FromId("DMF_074b") }, FollowUp(SilasTurn)))
            }));
            cards.Add("DMF_074a", new CardDef());
            cards.Add("DMF_074b", new CardDef());

            // ---- DMF_108 Deck of Lunacy ----
            // DMF_108 SPELL 2 (Mage, Legendary): transform the spells in your deck into ones that cost (3) more (10 at most); they keep their original Cost
            cards.Add("DMF_108", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var spell in controller.DeckZone.Where(p => p is Spell).ToList())
                    {
                        int original = spell.Cost, wanted = Math.Min(10, original + 3);
                        var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c.Collectible && c.Cost == wanted);
                        var pick = PickOne(game, pool);
                        if (pick == null) continue;
                        int at = controller.DeckZone.ToList().IndexOf(spell);
                        controller.DeckZone.Remove(spell);
                        controller.SetasideZone.Add(spell);
                        var fresh = Entity.FromCard(controller, pick, new EntityData { [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id }, controller.SetasideZone);
                        controller.SetasideZone.Remove(fresh);
                        controller.DeckZone.Add(fresh, Math.Max(0, at));
                        if (fresh is Playable pl) CostRules.AddModifier(pl, EffectOperator.SET, original);
                    }
                })
            }));
            cards.Add("DMF_108e", new CardDef());

            // ---- YOP_024 Guidance ----
            // YOP_024 SPELL 1 (Druid/Shaman, Overload (1)): look at two spells (of your class); add one to your hand, or take both with Overload (1) (Spirit Path)
            GuidancePick = Follow("YOP_024", (game, controller, source, chosen, data) =>
            {
                if (chosen == null) return;
                if (chosen.Card.Id == "YOP_024t")
                {
                    foreach (var a in data) AddCardToHand(controller, Cards.FromAssetId(a));
                    controller.OverloadOwed += 1;
                }
                else AddCardToHand(controller, chosen.Card);
            });
            Action<Card> noOverload = card => { card.HasOverload = false; card.Overload = 0; };
            cards.Add("YOP_024", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var offers = Offer(game, PoolOf(source, CardType.SPELL, controller.HeroClass, c => true), 2);
                    if (offers.Length == 0) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
                        offers.Concat(new[] { Cards.FromId("YOP_024t") }).ToArray(), FollowUp(GuidancePick, AssetIds(offers)));
                })
            }) { Configure = noOverload });
            cards.Add("YOP_024t", new CardDef());

            // ---- SCH_259 Sphere of Sapience ----
            // SCH_259 WEAPON 1 (4 Durability): at the start of your turn, look at your top card; you can put it on the bottom and lose 1 Durability (A New Fate, SCH_259t)
            SphereChoice = Follow("SCH_259", (game, controller, source, chosen, data) =>
            {
                if (chosen == null || chosen.Card.Id != "SCH_259t") return;
                if (game.IdEntityDic.TryGetValue(data[0], out var top) && top is IPlayable card && card.Zone == controller.HandZone)
                {
                    controller.HandZone.Remove(card);
                    controller.DeckZone.Add(card, 0);
                }
                LoseDurability(game, controller, source);
                Generic.Draw(controller);
            });
            // (the engine draws before the player can answer, so the drawn card is the one "looked at": A New Fate puts it on the bottom and draws the next)
            cards.Add("SCH_259", new CardDef(new Power()) { Configure = card =>
            {
                card.Implemented = true;
                card.AfterTurnStartDraw = weapon =>
                {
                    var controller = weapon.Controller;
                    var drawn = controller.HandZone.LastOrDefault();
                    if (drawn == null || controller.DeckZone.IsEmpty) return;
                    var fate = Entity.FromCard(controller, Cards.FromId("SCH_259t"), new EntityData { [GameTag.CREATOR] = weapon.Id }, controller.SetasideZone);
                    ChooseAmong(controller, weapon, new List<int> { drawn.Id, fate.Id }, SphereChoice, new[] { drawn.Id });
                };
            } });
            cards.Add("SCH_259t", new CardDef());

            // ---- SCH_603 Star Student Stelina ----
            // SCH_603 MINION 4 4/3 (Demon Hunter, Outcast): look at 3 cards in your opponent's hand; shuffle one of them into their deck
            StelinaPick = Follow("SCH_603", (game, controller, source, chosen, data) =>
            {
                if (chosen != null && chosen.Zone == chosen.Controller.HandZone) ShuffleIntoDeckOf(chosen.Controller, source, chosen);
            });
            cards.Add("SCH_603", new CardDef(new Power
            {
                PowerTask = Outcast(Cust((game, controller, source, target) =>
                    ChooseAmong(controller, source, RandomIds(game, controller.Opponent.HandZone), StelinaPick)))
            }));

            // ---- SCH_305 Secret Passage ----
            // SCH_305 SPELL 2 (Rogue): replace your hand with 4 cards from your deck (not drawn); at the end of your turn they are shuffled into your deck and your old hand returns
            cards.Add("SCH_305", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var before = controller.AppliedEnchantments?.Count ?? 0;
                    Enchant(game, "SCH_305e3", source, controller);
                    var actor = controller.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "SCH_305e3");
                    if (actor == null) return;
                    SetAsideHand(controller, actor);
                    for (int i = 0; i < 4 && !controller.DeckZone.IsEmpty; i++)
                    {
                        var pick = PickOne(game, controller.DeckZone.ToList());
                        controller.DeckZone.Remove(pick);
                        Generic.AddHandPhase.Invoke(controller, pick);
                    }
                })
            }));
            cards.Add("SCH_305d", new CardDef());
            cards.Add("SCH_305e", new CardDef());
            cards.Add("SCH_305e2", new CardDef());
            cards.Add("SCH_305e3", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        foreach (var card in controller.HandZone.ToList())
                        {
                            controller.HandZone.Remove(card);
                            controller.DeckZone.Add(card);
                        }
                        controller.DeckZone.Shuffle();
                        GiveBackHand(game, controller, e);
                        e.Remove();
                    })
                }
            }));

            // ---- SCH_159 Mindrender Illucia ----
            // SCH_159 MINION 3 1/3 (Priest, Legendary): Battlecry: replace your hand with a copy of your opponent's until the end of your turn
            cards.Add("SCH_159", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, "SCH_159e2", source, controller);
                    var actor = controller.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "SCH_159e2");
                    if (actor == null) return;
                    var theirs = controller.Opponent.HandZone.Select(p => p.Card).ToList();
                    SetAsideHand(controller, actor);
                    foreach (var card in theirs) AddCardToHand(controller, card);
                })
            }));
            cards.Add("SCH_159e", new CardDef());
            cards.Add("SCH_159e2", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e)) return;
                        foreach (var card in controller.HandZone.ToList()) { controller.HandZone.Remove(card); controller.SetasideZone.Add(card); }
                        GiveBackHand(game, controller, e);
                        e.Remove();
                    })
                }
            }));

            // ---- SCH_140 Flesh Giant ----
            // SCH_140 MINION 10 8/8 (Naga? Death Knight/Priest): costs (1) less for each time your hero's Health changed during your turns
            cards.Add("SCH_140", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => FleshChanges(p.Controller))
            }) { Configure = UsesHistory });

            // ---- BAR_323 Yoink! ----
            // BAR_323 SPELL 1 (Rogue): Discover a Hero Power and set its Cost to (0); it swaps back after 2 uses (BAR_323e marks it, Wave6Rules.AfterHeroPowerUsed)
            YoinkApplied = Follow("BAR_323", (game, controller, source, chosen, data) =>
            {
                if (!(chosen is HeroPower power)) return;
                power[Wave6Rules.YoinkOriginal] = data[0];
                power[Wave6Rules.YoinkUses] = 2;
                Enchant(game, "BAR_323e", source, power);
            });
            cards.Add("BAR_323", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = Cards.HeroCards().Where(p => !p.ExcludeFromLegacyRandomPools && p != controller.Hero.Card && p.Class != controller.HeroClass).Select(p => Cards.FromAssetId(p[GameTag.HERO_POWER])).Where(c => c != null);
                    var offers = Offer(game, pool);
                    if (offers.Length == 0) return;
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.HEROPOWER, offers,
                        FollowUp(YoinkApplied, new[] { controller.Hero.HeroPower.Card.AssetId }));
                    if (controller.Choice != null) game.Facts.MarkDiscover(controller);
                })
            }));
            cards.Add("BAR_323e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) }));

            // ---- TSC_023 Barbed Nets ----
            // TSC_023 SPELL 1 (Hunter): deal 2 damage to an enemy. If you played a Naga while holding this, choose a second target
            NetsSecond = Follow("TSC_023", (game, controller, source, chosen, data) =>
            {
                if (chosen is ICharacter hit && hit.Controller == controller.Opponent) Generic.DamageCharFunc((IPlayable)source, hit, 2, true);
            });
            cards.Add("TSC_023", new CardDef(Req(PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is ICharacter first)) return;
                    bool second = HeldNaga(game, controller, source);
                    Generic.DamageCharFunc((IPlayable)source, first, 2, true);
                    if (second)
                    {
                        var rest = LivingEnemies(controller).Where(e => e.Id != first.Id).Select(e => e.Id).ToList();
                        ChooseAmong(controller, source, rest, NetsSecond);
                    }
                })
            }) { Configure = card => { card.Implemented = true; card.ConsumesHistory = true; } });

            // ---- TSC_006 Multi-Strike ----
            // TSC_006 SPELL 2 (Death Knight): give your hero +2 Attack this turn; it may attack an additional enemy minion (TSC_006e2 allows a second attack at minions only)
            cards.Add("TSC_006", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, "TSC_006e", source, controller.Hero);
                    Enchant(game, "TSC_006e2", source, controller.Hero);
                })
            }));
            cards.Add("TSC_006e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } }));
            cards.Add("TSC_006e2", new CardDef(new Power { Enchant = new Enchant() { IsOneTurnEffect = true }, Trigger = new Trigger(TriggerType.TURN_END) { EitherTurn = true, SingleTask = RemoveEnchantmentTask.Task } }));

            // ---- SW_322 Defend the Dwarven District ----
            Func<Spell, int> noop = q => 0;
            cards.Add("SW_322", Stage(q => Enchant(q.Game, "SW_322e3", q, q.Controller), "SW_322t", null));
            cards.Add("SW_322t", Stage(q => Enchant(q.Game, "SW_322e", q, q.Controller), "SW_322t2", null));
            cards.Add("SW_322t2", Stage(q => { }, null, "SW_322t4"));
            // SW_322e3 Crackshot: your Hero Power can target minions (Wave6Rules.ShotCanTarget). SW_322e: your Hero Power costs (0)
            cards.Add("SW_322e3", new CardDef(new Power { Enchant = new Enchant() }));
            cards.Add("SW_322e", new CardDef(new Power { Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0)) { Restless = true } }));
            // SW_322t4 MINION 5 7/? (Hunter, Legendary): Battlecry: for the rest of the game, spells you cast refresh your Hero Power (SW_322e2)
            cards.Add("SW_322t4", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "SW_322e2", source, controller)) }));
            cards.Add("SW_322e2", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    OwnerCondition = new SelfCondition(me => me is Enchantment e && e.Target is Controller),
                    SingleTask = Cust((game, controller, source, target) => { foreach (var power in controller.HeroPowers) power.IsExhausted = false; })
                }
            }));

            // ---- SCH_351 Jandice Barov ----
            // SCH_351 MINION 5 2/2 (Priest/Rogue, Legendary): Battlecry: summon two random 5-Cost minions; secretly pick one that dies when it takes damage (SCH_351e)
            JandicePick = Follow("SCH_351", (game, controller, source, chosen, data) =>
            {
                if (chosen is Minion m && m.Zone == m.Controller.BoardZone) Enchant(game, "SCH_351e", source, m);
            });
            cards.Add("SCH_351", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var ids = new List<int>();
                    for (int i = 0; i < 2; i++)
                    {
                        var m = SummonRandomCost(game, controller, source, c => c.Cost == 5, SummonSide.RIGHT);
                        if (m != null) ids.Add(m.Id);
                    }
                    ChooseAmong(controller, source, ids, JandicePick);
                })
            }));
            cards.Add("SCH_351a", new CardDef());
            cards.Add("SCH_351b", new CardDef());
            cards.Add("SCH_351e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.ALL,
                    Condition = new SelfCondition(me => me.AppliedEnchantments?.Any(e => e.Card.Id == "SCH_351e") == true),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target is Minion m && !m.ToBeDestroyed) m.Destroy();
                    })
                }
            }));
            cards.Add("SCH_351e2", new CardDef());

            // ---- DMF_254 C'Thun, the Shattered ----
            // DMF_254 MINION 10 6/6 (Neutral, Legendary): Start of Game: break into pieces (four spells shuffled into your deck). Battlecry: deal 30 damage randomly split among all enemies
            cards.Add("DMF_254", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => SplitDamage(game, controller, source, 30, false))
            }) { Configure = card =>
            {
                card.Implemented = true; card.ConsumesHistory = false;
                StartOfGameRules.Declare(card, source =>
                {
                    var owner = source.Controller;
                    owner.DeckZone.Remove(source);
                    owner.SetasideZone.Add(source);
                    owner[CThunBroken] = 1;
                    foreach (var id in Pieces) owner.DeckZone.AddGenerated(Cards.FromId(id), source, shuffle: true);
                }, priority: 0, neverOpening: true);
            } });
            cards.Add("DMF_254t3", Piece(0, game => { }, (game, c, s) => SplitDamage(game, c, s, 7, true), false));
            cards.Add("DMF_254t4", Piece(1, game => { }, (game, c, s) => { foreach (var m in game.Player1.BoardZone.Concat(game.Player2.BoardZone).ToList()) Generic.DamageCharFunc((IPlayable)s, m, 3, true); }, false));
            cards.Add("DMF_254t5", Piece(2, game => { }, (game, c, s) => Summon(game, c, s, "DMF_254t5t", SummonSide.SPELL), false));
            cards.Add("DMF_254t7", Piece(3, game => { }, (game, c, s) => { if (s != null) { } }, true));
            cards.Add("DMF_254t5t", new CardDef());
        }

        /// <summary>A piece of C'Thun: its effect, then it counts for its caster; all four pieces cast (each once) shuffle C'Thun, the Shattered back into the deck.</summary>
        private static CardDef Piece(int bit, Action<Game> unused, Action<Game, Controller, IEntity> effect, bool targetsMinion)
        {
            var power = new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (targetsMinion) { if (target is Minion m && !m.ToBeDestroyed) m.Destroy(); }
                    else effect(game, controller, source);
                    int mask = controller[CThunPieces] | (1 << bit);
                    if (mask == 15)
                    {
                        mask = 0;
                        var shattered = controller.SetasideZone.FirstOrDefault(p => p.Card.Id == "DMF_254");
                        if (shattered != null && controller[CThunBroken] == 1) { controller.SetasideZone.Remove(shattered); controller.DeckZone.Add(shattered); controller.DeckZone.Shuffle(); }
                        else controller.DeckZone.AddGenerated(Cards.FromId("DMF_254"), source, shuffle: true);
                    }
                    controller[CThunPieces] = mask;
                })
            };
            return targetsMinion ? new CardDef(MinionTarget, power) : new CardDef(power);
        }

        /// <summary>The times the controller's hero Health changed during its owner's turns (Health damage, healing, payment; not Armor).</summary>
        internal static int FleshChanges(Controller c) =>
            c.Game.HistoryFacts.Query.Damage().Count(f => f.VictimType == CardType.HERO && f.VictimControllerId == c.Id && f.ActiveControllerId == c.Id && f.HealthDamage > 0)
            + c.Game.HistoryFacts.Query.Events<HeroHealthChangedFact>().Count(f => f.HeroId == c.Hero.Id && f.ActiveControllerId == c.Id
                && f.Reason != HistoryHealthChangeReason.Damage && f.NewHealth != f.OldHealth);

        private static bool HeldNaga(Game game, Controller controller, IEntity source) => source is IPlayable p && NagaWhileHolding(p);

        private static CardDef Stage(Action<Spell> reward, string next, string final)
        {
            var def = new CardDef(new Power()) { Configure = card =>
            {
                card.Implemented = true;
                Declare(reward, next, final)(card);
                QuestRules.RegisterDamageListener(card.AssetId, (listener, fact) =>
                {
                    var g = listener.Game;
                    if (fact.SourceControllerId != listener.Controller.Id || fact.Amount <= 0) return null;
                    var src = Cards.FromAssetId(fact.SourceDbfId);
                    if (src == null || src.Type != CardType.SPELL) return null;
                    int cast = g.Resolution.Current.SourceId;
                    if (cast != 0 && listener[Memory1] == cast) return null;
                    listener[Memory1] = cast;
                    return new CustomTask((gg, c, s, t, stack) => QuestRules.Advance((Spell)s));
                });
            } };
            return def;
        }
    }
}
