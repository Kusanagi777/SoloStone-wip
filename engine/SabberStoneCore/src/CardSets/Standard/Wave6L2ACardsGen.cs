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
using static SabberStoneCore.CardSets.Standard.Wave4M6CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M12CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M14CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M15CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M16CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L1CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave6L2CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L2, part A: the TITANS (TTN_, YOG_) cards waves 4 and 5 left out.</summary>
    public static class Wave6L2ACardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Minions(cards);
            MoreMinions(cards);
            Spells(cards);
        }

        private static int Schools(Controller c) => SchoolsCast(c).Count;

        private static void Minions(Dictionary<string, CardDef> cards)
        {
            // TTN_071 MINION 6 4/6 (Mage, Legendary): Spell Damage +@ (1 plus each spell school you've cast this game)
            var sif = Cust((game, controller, source, target) =>
            {
                if (source is Minion me && !me.IsSilenced) me.SpellPower = 1 + Schools(controller);
            });
            cards.Add("TTN_071", new CardDef(new Power
            {
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.AFTER_CAST) { TriggerSource = TriggerSource.FRIENDLY, SingleTask = sif },
                    new Trigger(TriggerType.AFTER_SUMMON) { TriggerSource = TriggerSource.SELF, SingleTask = sif },
                    new Trigger(TriggerType.TURN_START) { SingleTask = sif },
                    new Trigger(TriggerType.TURN_END) { SingleTask = sif })
            }) { Configure = card => { UsesHistory(card); card.Tags[GameTag.SPELLPOWER] = 1; } });

            // TTN_478 MINION 4 3/?(Mage, Mech): Battlecry: deal @ damage to all enemy minions (1 plus each spell school you've cast)
            cards.Add("TTN_478", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int amount = 1 + Schools(controller);
                    foreach (var m in controller.Opponent.BoardZone.ToArray()) if (!Dead(m)) Dmg(source, m, amount, false);
                })
            }) { Configure = UsesHistory });

            // TTN_083 MINION 8 8/8 (Neutral): Battlecry: shuffle four 8/8 Frost Tyrants (TTN_083t) into your deck, Summoned When Drawn
            cards.Add("TTN_083", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 4; i++) controller.DeckZone.AddGenerated(Cards.FromId("TTN_083t"), source, shuffle: true);
                })
            }));
            cards.Add("TTN_083t", new CardDef(new Power
            {
                TopdeckTask = Cust((game, controller, source, target) =>
                {
                    var body = (Minion)source;
                    if (body.Zone == controller.HandZone) return;
                    controller.SetasideZone.Remove(body);
                    if (controller.BoardZone.IsFull) { controller.GraveyardZone.Add(body); return; }
                    Generic.SummonBlock(game, body, controller.BoardZone.SlotCount, source);
                })
            }) { Configure = card => card.Tags[(GameTag)3128] = 1 });

            // TTN_087 MINION 2 3/1 (Hunter, Rush, Magnetic to Mechs and Beasts): the row's tag 2859 names the extra race (MagneticTask)
            cards.Add("TTN_087", new CardDef(new Power { PowerTask = new MagneticTask("TTN_087e") }));
            cards.Add("TTN_087e", Mag(Effects.Rush));

            // TTN_401 MINION 1 1/1 (Priest, Mech): has +1/+1 for each other Astral Automaton you've summoned this game
            cards.Add("TTN_401", new CardDef(new Power
            {
                Aura = new MultiAura(
                    new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => EarlierAutomatons(p)),
                    new AdaptiveEffect(GameTag.HEALTH, EffectOperator.ADD, p => EarlierAutomatons(p)))
            }) { Configure = UsesHistory });
            cards.Add("TTN_401e", new CardDef());

            // TTN_462 MINION 9 4/? (Warlock): costs (1) less for each damage you've taken on your turns this game
            cards.Add("TTN_462", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => OwnTurnHeroDamage(p.Controller).Sum(f => f.Amount))
            }) { Configure = UsesHistory });

            // TTN_469 MINION 2 2/2 (Warrior): Battlecry: if your Armor changed this turn, draw 2 cards
            cards.Add("TTN_469", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool gained = game.HistoryFacts.Query.ArmorGains().Any(f => f.Turn == game.Turn && f.ControllerId == controller.Id);
                    bool lost = game.HistoryFacts.Query.Damage().Any(f => f.Turn == game.Turn && f.VictimType == CardType.HERO
                        && f.VictimControllerId == controller.Id && f.ArmorDamage > 0);
                    if (!gained && !lost) return;
                    Generic.Draw(controller); Generic.Draw(controller);
                })
            }) { Configure = UsesHistory });

            // TTN_482 MINION 3 4/?(Priest): Deathrattle: shuffle a copy of this into your deck with permanent +3/+3 (WW_342e, script stats)
            cards.Add("TTN_482", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion me)) return;
                    var copy = controller.DeckZone.AddGenerated(me.Card, source, shuffle: true);
                    if (copy == null) return;
                    int atk = Math.Max(0, me.AttackDamage - me.Card.ATK), hp = Math.Max(0, me.BaseHealth - me.Card.Health);
                    Enchant(game, "WW_342e", source, copy, atk + 3, hp + 3);
                })
            }));

            // TTN_712 MINION 3 3/?(Neutral, Beast): Battlecry: if there is a card in your deck that didn't start there, draw it
            cards.Add("TTN_712", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var added = controller.DeckZone.Where(p => !game.HistoryFacts.Query.StartedInDeck(p.Id, controller.Id)).ToList();
                    var pick = PickOne(game, added);
                    if (pick != null) Generic.Draw(controller, controller.DeckZone.ToList().IndexOf(pick));
                })
            }));

            // TTN_717 MINION 4 4/?(Neutral, Legendary): Battlecry: replace your Hero Power with Algalon's Vision (TTN_717t)
            cards.Add("TTN_717", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    new ReplaceHeroPower(Cards.FromId("TTN_717t")).Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() }))
            }));
            // TTN_717t HEROPOWER 1: look at the top card of your opponent's deck; you may put it on the bottom (a choice between the two rows)
            var algalon = Follow("w6/l2/algalon", (game, controller, source, chosen, data) =>
            {
                if (chosen == null || chosen.Card.Id != "TTN_717t3") return;
                var top = controller.Opponent.DeckZone.LastOrDefault();
                if (top != null) ToBottom(controller.Opponent, top);
            });
            cards.Add("TTN_717t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.Opponent.DeckZone.Count == 0) return;
                    var offers = new[] { Cards.FromId("TTN_717t2"), Cards.FromId("TTN_717t3") };
                    Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers, FollowUp(algalon));
                })
            }));
            cards.Add("TTN_717t1", new CardDef()); cards.Add("TTN_717t2", new CardDef()); cards.Add("TTN_717t3", new CardDef());

            // TTN_733 MINION 3 2/?(Neutral, Beast): Rush; after this attacks and kills a minion, restore this to full Health
            cards.Add("TTN_733", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (game.CurrentEventData?.EventTarget is Minion victim && victim.IsDead && source is Minion me && !Dead(me)) me.Damage = 0;
                    })
                }
            }));

            // TTN_742 MINION 2 3/?(Neutral): Battlecry: choose a friendly minion; add a Temporary copy of it to your hand (destroyed at the end of your turn)
            cards.Add("TTN_742", new CardDef(OptionalFriendlyMinion, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m) || m.Controller != controller) return;
                    var copy = AddCardToHand(controller, m.Card);
                    MakeTemporary(copy);
                })
            }));
            cards.Add("TTN_742e", new CardDef());

            // TTN_741 MINION 5 3/?(Neutral, Rare): each turn this is in your hand, transform into a random card in your opponent's deck
            cards.Add("TTN_741", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, controller.Opponent.DeckZone.ToList());
                        if (pick != null) HandProgressRules.TransformHeld((IPlayable)source, pick.Card);
                    })
                }
            }));
            cards.Add("TTN_741e", new CardDef());

            // TTN_811 MINION 8 8/8 (Warrior, Legendary): Battlecry: for the rest of the game, after your hero gains Armor, they gain that much Attack this turn
            cards.Add("TTN_811", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.AppliedEnchantments?.Any(e => e.Card.Id == "TTN_811e") == true) return;
                    Enchant(game, "TTN_811e", source, controller);
                })
            }));
            cards.Add("TTN_811e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.ARMOR)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var gain = game.HistoryFacts.Query.ArmorGains().LastOrDefault(f => f.ControllerId == controller.Id);
                        if (gain != null && gain.Amount > 0) Enchant(game, "TTN_811e1", source, controller.Hero, gain.Amount);
                    })
                }
            }));
            cards.Add("TTN_811e1", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true, IsOneTurnEffect = true } }));

            // TTN_840 MINION 2 5/4 (Demon Hunter, Elemental): Rush. Starts Dormant; awakens after you draw 4 cards
            cards.Add("TTN_840", new CardDef { Configure = card => card.Dormant = new DormantDefinition(null, "TTN_840e1",
                awakenCondition: new SelfCondition(me => CardsDrawnSince(me) >= 4)) });
            cards.Add("TTN_840e1", new CardDef { Configure = card => card.Power = new Power() });

            // TTN_842 MINION 5 4/?(Demon Hunter, Legendary): Battlecry: for the rest of the game, cast a copy of the first spell you draw each turn at enemies
            cards.Add("TTN_842", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.AppliedEnchantments?.Any(e => e.Card.Id == "TTN_842t1") == true) return;
                    Enchant(game, "TTN_842t1", source, controller);
                })
            }));
            cards.Add("TTN_842t1", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || !(target is Spell spell) || spell.Controller != controller) return;
                        if (e.ScriptTag1 == game.Turn) return;
                        // only the first spell drawn each turn
                        e[GameTag.TAG_SCRIPT_DATA_NUM_1] = game.Turn;
                        Recast(game, controller, spell.Card, 0, null, preferEnemies: true);
                    })
                }
            }));

            // TTN_844 MINION 3 1/5 (Demon Hunter): has +1 Attack for each card you've drawn this turn
            cards.Add("TTN_844", new CardDef(new Power
            {
                Aura = new AdaptiveEffect(GameTag.ATK, EffectOperator.ADD, p => p.Controller.NumCardsDrawnThisTurn)
            }));
            cards.Add("TTN_844e", new CardDef());

            // TTN_857 MINION 6 4/5 (Paladin, Legendary): Battlecry: resurrect a 2, 3, and 4-Attack minion from your class
            cards.Add("TTN_857", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (int attack in new[] { 2, 3, 4 })
                        Resurrect(game, controller, source, c => c.ATK == attack && c.Class == controller.HeroClass);
                })
            }));

            // TTN_906 MINION 1 1/3 (Paladin, Mech): Deathrattle: return any Mechs Magnetized to this to your hand (the creators of its Magnetic rows)
            cards.Add("TTN_906", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion me)) return;
                    foreach (var e in (me.AppliedEnchantments ?? new List<Enchantment>()).ToArray())
                    {
                        var creator = e.Creator;
                        if (creator?.Card != null && creator.Card.Modular && creator.Card.IsRace(Race.MECHANICAL) && creator.Id != me.Id)
                            AddCardToHand(controller, creator.Card);
                    }
                })
            }));

            // TTN_923 MINION 3 3/?(Rogue, Mech): Stealth. Magnetic, gives Stealth for 1 turn (TTN_923e: the stats stay, the Stealth goes at the end of your turn)
            cards.Add("TTN_923", new CardDef(new Power { PowerTask = new MagneticTask("TTN_923e") }));
            cards.Add("TTN_923e", new CardDef(new Power
            {
                Enchant = new Enchant(new IEffect[] { Effects.Attack_N(0), Effects.Health_N(0), Effects.StealthEff }) { UseScriptTag = true },
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    RemoveAfterTriggered = true,
                    SingleTask = Cust((game, controller, source, target) => { if (source is Enchantment e && e.Target is Minion host) host.HasStealth = false; })
                }
            }));
        }

        private static int EarlierAutomatons(IPlayable p) => p.Game.HistoryFacts.Query.Summons().Count(f => f.ControllerId == p.Controller.Id
            && f.EntityId != p.Id && Cards.FromAssetId(f.DbfId)?.IsSameCardAs(Cards.FromId("TTN_401")) == true);

        internal static Dictionary<PlayReq, int> OptionalFriendlyMinion => Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET);

        /// <summary>The cards the owner drew since the minion was summoned (Crystalline Statue: after you draw 4 cards, this awakens).</summary>
        private static int CardsDrawnSince(IEntity me) => me.Game.HistoryFacts.Query.HandEntries().Count(f => f.EntryKind != HistoryHandEntryKind.Generated
            && f.EntryKind != HistoryHandEntryKind.Other && f.ControllerId == me.Controller.Id && f.Sequence > SummonedAt(me));

        private static long SummonedAt(IEntity me) => me.Game.HistoryFacts.Query.Summons().Where(f => f.EntityId == me.Id).Select(f => f.Sequence).DefaultIfEmpty(0).Max();

        private static void MoreMinions(Dictionary<string, CardDef> cards)
        {
            // TTN_727 MINION 7 6/6 (Shaman, Dragon): Rush. Whenever this attacks, summon two 3/1 Whelps (TTN_727t) to attack the target first
            cards.Add("TTN_727", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(game.CurrentEventData?.EventTarget is ICharacter victim)) return;
                        for (int i = 0; i < 2; i++)
                        {
                            var whelp = Summon(game, controller, source, "TTN_727t");
                            if (whelp != null && !Dead(victim) && !Dead(whelp)) AttackWith(game, controller, whelp, victim);
                        }
                    })
                }
            }));
            cards.Add("TTN_727t", new CardDef());

            // TTN_732 MINION 2 2/3(Neutral, Mech): whenever you Magnetize a minion, give it +1/+1 (TTN_732e)
            cards.Add("TTN_732", new CardDef(new Power()) { Configure = card =>
            {
                card.Implemented = true;
                card.AfterMagnetized = (minion, host) => Enchant(minion.Game, "TTN_732e", minion, host);
            } });
            cards.Add("TTN_732e", PlusPlus(1));

            // TTN_927 MINION 3 3/?(Druid): Battlecry: transform a friendly Treant into a 5/5 Ancient with Taunt (EDR_209t5)
            cards.Add("TTN_927", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_FRIENDLY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m && m.Controller == controller && IsTreant(m)) Generic.TransformBlock(controller, Cards.FromId("EDR_209t5"), m);
                })
            }) { Configure = card => card.SourceTargetingPredicate = (me, t) => t is Minion m && IsTreant(m) });

            // TTN_924 is left out (global cost floor); TTN_330, TTN_920 likewise (see the report)
        }

        private static bool IsTreant(Minion m) => m.Card.Name == "Treant" || m.Card.Name.EndsWith("Treant");

        private static void Spells(Dictionary<string, CardDef> cards)
        {
            // TTN_079 SPELL 2 (Hunter, Rare): give a minion +2 Attack (TTN_079e1) and "Excess damage dealt by attacks hits the enemy hero" (TTN_079e)
            cards.Add("TTN_079", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Enchant(game, "TTN_079e1", source, m);
                    Enchant(game, "TTN_079e", source, m);
                })
            }));
            cards.Add("TTN_079e1", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            cards.Add("TTN_079e", new CardDef(new Power { Enchant = new Enchant(new Effect(DeathContextRules.ExcessCombat, EffectOperator.SET, 1)) }));

            // TTN_088 WEAPON 6 6/2 (Hunter, Epic): costs (1) less for each friendly Secret that has triggered this game
            cards.Add("TTN_088", new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller.GraveyardZone.Count(x => x.Card.IsSecret && x[GameTag.REVEALED] == 1))
            }));

            // TTN_090 LOCATION 7 (Neutral, Legendary): choose a character; cast 4 random spells (targeting it if possible)
            cards.Add("TTN_090", new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.Character,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 2;
                        var wanted = target as ICharacter;
                        for (int i = 0; i < 4 && game.State != State.COMPLETE; i++) CastRandomAt(game, controller, source, wanted);
                    })
                }
            }) { Configure = card => card.Implemented = true });

            // TTN_317 SPELL 1 (Shaman, Rare): discover a Nature spell; if you play it this turn, discover another
            // (TTN_317e sits on the controller with the turn and the entity id of the chosen spell: an enchantment on a hand card does not hear its cast)
            var reflex = Follow("w6/l2/reflexes", (game, controller, source, chosen, data) =>
            {
                if (chosen != null && data[0] == 1 && chosen.Zone == controller.HandZone) Enchant(game, "TTN_317e", source, controller, game.Turn, chosen.Id);
            });
            cards.Add("TTN_317", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DiscoverToHand(game, controller, source,
                    Offer(game, PoolOf(source, CardType.SPELL, CardClass.INVALID, IsNatureCard)), reflex, new[] { 1 }))
            }));
            cards.Add("TTN_317e", new CardDef(new Power
            {
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.CAST_SPELL)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        SingleTask = Cust((game, controller, source, target) =>
                        {
                            if (!(source is Enchantment e) || !(game.CurrentEventData?.EventSource is Spell spell) || spell.Id != e.ScriptTag2 || e.ScriptTag1 != game.Turn) return;
                            e.Remove();
                            DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, CardClass.INVALID, IsNatureCard)), reflex, new[] { 0 });
                        })
                    },
                    new Trigger(TriggerType.TURN_END) { SingleTask = Cust((game, controller, source, target) => { if (source is Enchantment e) e.Remove(); }) })
            }));

            // TTN_470 SPELL 7 (Warrior, Epic): summon five 1/1 Val'kyr Champions with Rush; when one dies, give the others +1/+1
            cards.Add("TTN_470", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 5; i++) if (Summon(game, controller, source, "TTN_470t", SummonSide.SPELL) == null) break;
                })
            }));
            cards.Add("TTN_470t", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.BoardZone.Where(x => x.Card.Id == "TTN_470t" && !Dead(x) && x != source).ToArray())
                        Enchant(game, "TTN_470e", source, m);
                })
            }));
            cards.Add("TTN_470e", PlusPlus(1));

            // TTN_485 SPELL 3 (Priest, Epic): transform minions in your hand into ones that cost (3) more; they keep their original Cost (TTN_485e1)
            cards.Add("TTN_485", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.HandZone.OfType<Minion>().ToArray())
                    {
                        int cost = m.Cost;
                        var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost + 3);
                        if (pool.Length == 0) continue;
                        var result = HandProgressRules.TransformHeld(m, PickOne(game, pool));
                        if (result != null) Enchant(game, "TTN_485e1", source, result);
                    }
                })
            }));
            cards.Add("TTN_485e1", CostsLess(3));

            // TTN_503 MINION 4 4/4 (Druid): Battlecry: your next Choose One card has both effects combined (TTN_503e)
            cards.Add("TTN_503", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.AppliedEnchantments?.Any(e => e.Card.Id == "TTN_503e") != true) Enchant(game, "TTN_503e", source, controller);
                })
            }));
            cards.Add("TTN_503e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.CHOOSE_BOTH, EffectOperator.ADD, 1)),
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventSource is IPlayable p && p.Card.ChooseOne),
                    SingleTask = RemoveEnchantmentTask.Task
                }
            }));

            // TTN_722 SPELL 3 (Shaman, Common): give your hero +3 Attack this turn; summon a 3/3 Elemental with Rush (TTN_833t Waveling); Overload (1)
            cards.Add("TTN_722", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, "TTN_811e1", source, controller.Hero, 3);
                    Summon(game, controller, source, "TTN_833t", SummonSide.SPELL);
                })
            }));

            cards.Add("TTN_833t", new CardDef());

            // TTN_726 SPELL 1 (Rogue, Epic): minions take double damage this turn (TTN_726e on your hero's controller); deal $1 damage
            cards.Add("TTN_726", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Enchant(game, "TTN_726e", source, controller);
                    if (target is ICharacter c) Generic.DamageCharFunc((IPlayable)source, c, 1, true);
                })
            }));
            cards.Add("TTN_726e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_END) { TriggerSource = TriggerSource.ALL, SingleTask = RemoveEnchantmentTask.Task }
            }));

            // TTN_744 SPELL 2 (Death Knight, Rare): both players draw 2 cards; your opponent can not play them next turn (TTN_744e1)
            cards.Add("TTN_744", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++) Generic.Draw(controller);
                    for (int i = 0; i < 2; i++)
                    {
                        var drawn = Generic.Draw(controller.Opponent);
                        if (drawn != null && drawn.Zone == controller.Opponent.HandZone)
                            PlayLockRules.LockHand(drawn, (IPlayable)source, "TTN_744e1", game.CurrentPlayer == drawn.Controller ? 2 : 1);
                    }
                })
            }));
            cards.Add("TTN_744e1", new CardDef(new Power { Enchant = new Enchant(), Trigger = PlayLockRules.Expiry() }));

            // TTN_830 SPELL 2 (Shaman, Epic): draw a card; next turn, your Nature spells cost (1) less (TTN_830e waits, TTN_830e2 discounts)
            cards.Add("TTN_830", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Generic.Draw(controller);
                    Enchant(game, "TTN_830e", source, controller, game.Turn);
                })
            }));
            cards.Add("TTN_830e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Enchantment e) || e.ScriptTag1 >= game.Turn) return;
                        Enchant(game, "TTN_830e2", source, controller);
                        e.Remove();
                    })
                }
            }));
            cards.Add("TTN_830e2", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Restless = true, Condition = new SelfCondition(p => p is Spell && IsNatureCard(p.Card)) },
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
            }));

            // YOG_300 MINION 1 1/1 (Priest, Naga): Battlecry: your next healing effect deals damage instead (YOG_300e)
            cards.Add("YOG_300", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.AppliedEnchantments?.Any(e => e.Card.Id == "YOG_300e") != true) Enchantment.GetInstance(controller, (IPlayable)source, controller, Cards.FromId("YOG_300e"));
                })
            }));
            cards.Add("YOG_300e", new CardDef { Configure = card => { card.Implemented = true; card.Power = new Power(); } });

            // YOG_401 SPELL 3 (Demon Hunter, Common, Fel Sigil): at the start of your next turn, draw 3 additional cards
            cards.Add("YOG_401", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    RemoveAfterTriggered = true,
                    SingleTask = Cust((game, controller, source, target) => { for (int i = 0; i < 3; i++) Generic.Draw(controller); })
                }
            }));

            // YOG_410 SPELL 1 (Rogue, Rare): discover a Mech from another class
            cards.Add("YOG_410", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID,
                        c => c.IsRace(Race.MECHANICAL) && c.Class != CardClass.NEUTRAL && c.Class != controller.HeroClass))))
            }));

            // YOG_503 SPELL 1 (Warlock, Rare): enemy minions cost Health instead of Mana next turn (YOG_503e1 on the opponent)
            cards.Add("YOG_503", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Enchant(game, "YOG_503e1", controller.Opponent.Hero, controller.Opponent))
            }));
            cards.Add("YOG_503e1", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Aura = new Aura(AuraType.HAND, new Effect(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1)) { Restless = true, Condition = new SelfCondition(p => p is Minion) },
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
            }));

            // YOG_505 SPELL 2 (Hunter, Rare): give +1 Attack to all minions in your hand, deck, and battlefield (YOG_505e)
            cards.Add("YOG_505", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var p in controller.HandZone.Concat(controller.DeckZone).Concat(controller.BoardZone.Cast<IPlayable>()).Where(x => x is Minion).ToArray())
                        Enchant(game, "YOG_505e", source, p);
                })
            }));
            cards.Add("YOG_505e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) }));

            // TTN_930 SPELL 3 (Druid, Rare): draw 1 card, gain 5 Armor; Blossoms in 3 turns into Frost Lotus Blossom (draw 2, gain 10 Armor)
            cards.Add("TTN_930", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { Generic.Draw(controller); Run(new ArmorTask(5), game, controller, source); })
            }) { Configure = Blossom("TTN_930t", 3) });
            cards.Add("TTN_930t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { Generic.Draw(controller); Generic.Draw(controller); Run(new ArmorTask(10), game, controller, source); })
            }));
            // TTN_950 SPELL 1 (Druid, Common): summon two 1/1 Saplings; Blossoms in 2 turns into Forest Blossoms (two 2/2 Treants)
            cards.Add("TTN_950", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { Summon(game, controller, source, "TTN_950t", SummonSide.SPELL); Summon(game, controller, source, "TTN_950t", SummonSide.SPELL); })
            }) { Configure = Blossom("TTN_950t3", 2) });
            cards.Add("TTN_950t", new CardDef());
            cards.Add("TTN_950t3", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { Summon(game, controller, source, "TTN_950t2", SummonSide.SPELL); Summon(game, controller, source, "TTN_950t2", SummonSide.SPELL); })
            }));

            // TTN_955 SPELL 2 (Druid, Common): Choose One - get 2 random Nature spells (A); or reduce the Cost of spells in your hand by (1) (B)
            cards.Add("TTN_955", new CardDef());
            cards.Add("TTN_955A", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.SPELL, CardClass.INVALID, IsNatureCard);
                    for (int i = 0; i < 2; i++) AddRandomToHand(game, controller, source, pool);
                })
            }));
            cards.Add("TTN_955B", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var s in controller.HandZone.OfType<Spell>().ToArray()) Enchant(game, "TTN_955Be", source, s);
                })
            }));
            cards.Add("TTN_955Be", CostsLess(1));

            // YOG_522 SPELL 2 (Shaman, Rare): the next spell you cast this turn also targets adjacent minions (YOG_522e)
            cards.Add("YOG_522", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => Enchant(game, "YOG_522e", source, controller, 0, 0))
            }));
            cards.Add("YOG_522e", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.CAST_SPELL)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        SingleTask = Cust((game, controller, source, target) =>
                        {
                            // the neighbours of the minion the spell is cast at, noted before the spell resolves
                            if (!(source is Enchantment e) || !(game.CurrentEventData?.EventSource is Spell spell)
                                || !(spell.CardTarget > 0 && game.IdEntityDic.TryGetValue(spell.CardTarget, out var hit) && hit is Minion m)) return;
                            var board = m.Controller.BoardZone;
                            int pos = m.ZonePosition;
                            e[GameTag.TAG_SCRIPT_DATA_NUM_1] = (pos > 0 ? board[pos - 1].Id : 0);
                            e[GameTag.TAG_SCRIPT_DATA_NUM_2] = (pos + 1 < board.Count ? board[pos + 1].Id : 0);
                        })
                    },
                    new Trigger(TriggerType.AFTER_CAST)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        SingleTask = Cust((game, controller, source, target) =>
                        {
                            if (!(source is Enchantment e) || !(game.CurrentEventData?.EventSource is Spell spell) || spell.Controller != controller) return;
                            e.Remove();
                            foreach (int id in new[] { e[GameTag.TAG_SCRIPT_DATA_NUM_1], e[GameTag.TAG_SCRIPT_DATA_NUM_2] })
                                if (id != 0 && game.IdEntityDic.TryGetValue(id, out var n) && n is Minion nm && !Dead(nm) && nm.Zone == nm.Controller.BoardZone)
                                    Recast(game, controller, spell.Card, 0, nm);
                        })
                    },
                    new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task })
            }));

            // YOG_530 Cho'gall, TTN_924 Razorscale, TTN_330 Kologarn, TTN_718 Starlight Whelp, TTN_751 Ignis, TTN_920 Mimiron and the Plague
            // cards are left out (see the report)
        }
    }
}
