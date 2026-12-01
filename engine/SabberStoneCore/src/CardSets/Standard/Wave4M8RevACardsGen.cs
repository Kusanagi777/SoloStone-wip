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
using static SabberStoneCore.CardSets.Standard.Wave4M8CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 4, batch M8: the REV_ cards of Murder at Castle Nathria, first half (REV_012 to REV_378).</summary>
    public static class Wave4M8RevACardsGen
    {
        private static CardDef Location(Action<Game, Controller, IEntity, IPlayable> body, Func<Controller, IPlayable, bool> targetCondition = null) =>
            new CardDef(new Power
            {
                LocationActivation = new LocationActivation
                {
                    Target = LocationTargetKind.Minion,
                    TargetCondition = targetCondition,
                    Task = Cust((game, controller, source, target) =>
                    {
                        source[GameTag.LOCATION_ACTION_COOLDOWN] = 1;
                        body(game, controller, source, target);
                    })
                }
            }) { Configure = card => card.Implemented = true };

        private static Dictionary<PlayReq, int> FriendlyRace(Race race) => new Dictionary<PlayReq, int>
        {
            { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, (int)race }
        };

        private static Card LastShadowSpell(Game game, Controller controller) =>
            CastSpells(game, controller).LastOrDefault(c => c[GameTag.SPELL_SCHOOL] == 6);

        private static CardDef Wildseed(int turns, string conditionId, ISimpleTask onAwaken = null) =>
            new CardDef { Configure = card => card.Dormant = new DormantDefinition(turns, conditionId, onAwaken: onAwaken) };

        private static void SummonRandomWildseed(Game game, Controller controller, IEntity source) =>
            SummonWildseed(game, controller, source, PickOne(game, Wildseeds));

        /// <summary>The enchantment on the opponent, owned by the opponent (an enchantment belongs to its creator's controller), so its aura and trigger are theirs.</summary>
        private static ISimpleTask OnOpponent(string id) => Cust((game, controller, source, target) => Enchant(game, id, controller.Opponent.Hero, controller.Opponent));

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // REV_012 MINION 3/?/6 (Rogue): Taunt. Deathrattle: summon a 2/4 Muckmare with Taunt (REV_012t)
            cards.Add("REV_012", new CardDef(new Power { DeathrattleTask = new SummonTask("REV_012t", SummonSide.DEATHRATTLE) }));
            cards.Add("REV_012t", new CardDef());
            // REV_014 MINION 3/?/7 (Rogue, Beast): Taunt. Your non-Red Herring minions have Stealth
            cards.Add("REV_014", new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.StealthEff) { Condition = new SelfCondition(me => me.Card.Id != "REV_014" && me.Card.Id != "CORE_REV_014") }
            }));
            // REV_015 MINION 4/?/6 (Rogue): Rush. Deathrattle: summon a 2/2 copy of another minion in your deck (REV_015t)
            cards.Add("REV_015", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, DeckMinions(controller));
                    if (pick != null) SummonWith(game, controller, source, pick.Card, "REV_015t", SummonSide.DEATHRATTLE);
                })
            }));
            cards.Add("REV_015t", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(2)) }));
            // REV_016 MINION 1/?/2 (Rogue): at the end of your turn, if you dealt 3 or more damage to the enemy hero this turn, draw a card
            cards.Add("REV_016", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    Condition = new SelfCondition(me => me.Game.HistoryFacts.Query.Damage().Where(f => f.VictimType == CardType.HERO
                        && f.VictimControllerId == me.Controller.Opponent.Id && f.Turn == me.Game.Turn && f.ActiveControllerId == me.Controller.Id).Sum(f => f.Amount) >= 3),
                    SingleTask = new DrawTask()
                }
            }));
            // REV_020 MINION 2/?/3 (Rogue): Battlecry: summon a random minion from your deck that you can afford to play
            cards.Add("REV_020", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pick = PickOne(game, DeckMinions(controller).Where(p => p.Card.Cost <= controller.RemainingMana).ToList());
                    if (pick != null) SummonFromDeck(game, controller, source, pick);
                })
            }));
            // REV_021 MINION 4/?/8 (Rogue... Neutral, Legendary): every third minion you play each turn costs (0)
            cards.Add("REV_021", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.SetCost(0)) { Restless = true, Condition = new SelfCondition(me => me is Minion && me.Controller.NumMinionsPlayedThisTurn % 3 == 2) }
            }));
            // REV_240 SPELL 6 (Warlock): shuffle 1-Cost copies of the cards in your hand into your deck, then discard your hand (REV_240e)
            cards.Add("REV_240", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var card in controller.HandZone.ToList())
                    {
                        var copy = controller.DeckZone.AddGenerated(card.Card, source, shuffle: true);
                        if (copy != null) Enchant(game, "REV_240e", source, copy);
                    }
                    foreach (var card in controller.HandZone.ToList()) Generic.DiscardBlock.Invoke(controller, card);
                })
            }));
            cards.Add("REV_240e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) }));
            // REV_247 MINION 2/?/3 (Priest... Neutral): Battlecry: summon a copy of this minion at the end of your turn (REV_247e)
            cards.Add("REV_247", new CardDef(new Power { PowerTask = new AddEnchantmentTask("REV_247e", EntityType.SOURCE) }));
            cards.Add("REV_247e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if ((source as Enchantment)?.Target is Minion me && Alive(me)) Summon(game, controller, me, me.Card.Id);
                        RemoveEnchantmentTask.Task.Process(game, controller, source, null, new TaskStack());
                    })
                }
            }));
            // REV_248 SPELL 4 (Priest): give a minion +2 Health (REV_248e); summon an Ascended Kyrian (REV_248t) with its stats and Taunt
            cards.Add("REV_248", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Enchant(game, "REV_248e", source, m);
                    var kyrian = Summon(game, controller, source, "REV_248t", SummonSide.SPELL);
                    if (kyrian != null) Enchant(game, "RLK_537e", source, kyrian, m.AttackDamage - kyrian.AttackDamage, m.Health - kyrian.Health);
                })
            }));
            cards.Add("REV_248e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) }));
            cards.Add("REV_248t", new CardDef());
            // REV_249 SPELL 1 (Priest): deal damage to a minion equal to its Attack
            cards.Add("REV_249", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is Minion m) Dmg(source, m, m.AttackDamage); })
            }));
            // REV_250 MINION 1/?/3 (Priest, Legendary): after you cast a spell on a friendly minion, set its Attack and Health to the higher of the two (REV_250e1)
            cards.Add("REV_250", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(game.CurrentEventData?.EventTarget is Minion m) || m.Controller != controller || !Alive(m)) return;
                        int high = Math.Max(m.AttackDamage, m.Health);
                        Enchant(game, "REV_250e1", source, m, high, high);
                    })
                }
            }));
            cards.Add("REV_250e1", new CardDef(new Power { Enchant = SabberStoneCore.Enchants.Enchants.SetAttackHealthScriptTag }));
            // REV_253 SPELL 3 (Priest): Discover a copy of a card from your opponent's hand and deck
            cards.Add("REV_253", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, controller.Opponent.HandZone.Concat(controller.Opponent.DeckZone).Select(p => p.Card))))
            }));
            // REV_290 LOCATION 3 (Priest): give a minion +2/+1 (REV_290e) and draw a card
            cards.Add("REV_290", Location((game, controller, source, target) =>
            {
                if (target is Minion m) Enchant(game, "REV_290e", source, m);
                Generic.Draw(controller);
            }));
            cards.Add("REV_290e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) }));
            // REV_310 MINION 6/?/5 (Druid): Battlecry: draw a Deathrattle minion and gain its Deathrattle (REV_310e)
            cards.Add("REV_310", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion && p.Card.Deathrattle);
                    if (drawn != null && source is Minion me) Generic.AddEnchantmentBlock(game, Cards.FromId("REV_310e"), me, me, drawn.Id, 0, drawn.Id);
                })
            }));
            cards.Add("REV_310e", new CardDef(new Power { DeathrattleTask = ActivateCapturedDeathrattleTask.Task }));
            // REV_311 SPELL 8 (Druid): Choose One: Discover a minion from your deck to summon (REV_311t2); or a spell to cast (REV_311t)
            cards.Add("REV_311", new CardDef());
            cards.Add("REV_311t2", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Minion, (g, c, s, chosen) => SummonFromDeck(g, c, s, chosen, SummonSide.SPELL))
            }));
            cards.Add("REV_311t", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p is Spell, (g, c, s, chosen) =>
                {
                    var card = chosen.Card;
                    if (chosen.Zone == c.DeckZone) c.DeckZone.Remove(chosen);
                    Recast(g, c, card, 0);
                })
            }));
            // REV_314 MINION 5/?/5 (Druid, Dragon, Legendary): Battlecry: for the rest of the game, after you cast a Nature spell, summon a 3/3 Whelp with Rush (REV_314e, REV_314t)
            cards.Add("REV_314", new CardDef(new Power { PowerTask = new AddEnchantmentTask("REV_314e", EntityType.CONTROLLER) }));
            cards.Add("REV_314e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventSource is Spell s && IsNatureCard(s.Card)),
                    SingleTask = Cust((game, controller, source, target) => Summon(game, controller, source, "REV_314t", SummonSide.SPELL))
                }
            }));
            cards.Add("REV_314t", new CardDef());
            // REV_316 MINION 5/?/? (Rogue... Warrior, Legendary): Rush. After this attacks, equip it (REV_316t: after your hero attacks, return it to the battlefield)
            cards.Add("REV_316", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Minion me) || me.Zone != controller.BoardZone) return;
                        me.Zone.Remove(me);
                        controller.SetasideZone.Add(me);
                        new WeaponTask("REV_316t").Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                        // the weapon remembers which card it came from (the Core copy returns itself)
                        if (controller.Hero.Weapon != null) controller.Hero.Weapon[GameTag.TAG_SCRIPT_DATA_NUM_1] = me.Card.AssetId;
                    })
                }
            }));
            cards.Add("REV_316t", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(source is Weapon weapon)) return;
                        weapon.Destroy();
                        game.DeathProcessingAndAuraUpdate();
                        Summon(game, controller, source, Cards.FromAssetId(weapon[GameTag.TAG_SCRIPT_DATA_NUM_1])?.Id ?? "REV_316", SummonSide.SPELL);
                    })
                }
            }));
            // REV_318 MINION 3/?/4 (Druid): Battlecry: draw a Nature spell; playing it gains an empty Mana Crystal (REV_318e on you holds the drawn card's id)
            cards.Add("REV_318", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Spell && IsNatureCard(p.Card));
                    if (drawn != null) Enchant(game, "REV_318e", source, controller, drawn.Id);
                })
            }));
            cards.Add("REV_318e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.CAST_SPELL)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target == null || target.Id != ((source as Enchantment)?.ScriptTag1 ?? 0)) return;
                        Generic.ChangeManaCrystal.Invoke(controller, 1, false);
                        RemoveEnchantmentTask.Task.Process(game, controller, source, null, new TaskStack());
                    })
                }
            }));
            cards.Add("REV_318e2", new CardDef());
            // REV_332 MINION 1/?/3 (Warrior): whenever a friendly minion takes damage, give a random minion in your hand +1/+1 (REV_332e)
            cards.Add("REV_332", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var pick = PickOne(game, controller.HandZone.Where(p => p is Minion).ToList());
                        if (pick != null) Enchant(game, "REV_332e", source, pick);
                    })
                }
            }));
            cards.Add("REV_332e", PlusPlus(1));
            // REV_333 LOCATION 3 (Druid): trigger a friendly minion's Deathrattle
            cards.Add("REV_333", Location((game, controller, source, target) =>
            {
                if (target is Minion m && m.HasDeathrattle) TriggerDeathrattleOf(game, m);
            }, (c, p) => p.Controller.Id == c.Id));
            // REV_334 SPELL 4 (Warrior): summon three 1/3 Jailers with Taunt (REV_334t); with 20 or less Health, give them +1/+1 (REV_334e)
            cards.Add("REV_334", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool strong = controller.Hero.Health <= 20;
                    for (int i = 0; i < 3 && !controller.BoardZone.IsFull; i++)
                    {
                        var jailer = Summon(game, controller, source, "REV_334t", SummonSide.SPELL);
                        if (jailer != null && strong) Enchant(game, "REV_334e", source, jailer);
                    }
                })
            }));
            cards.Add("REV_334e", PlusPlus(1));
            cards.Add("REV_334t", new CardDef());
            // REV_350t MINION 2/1 (Thirsty Bat): token of REV_356
            cards.Add("REV_350t", new CardDef());
            // REV_351 MINION 2/?/3 (Hunter... Neutral): Battlecry: give a friendly Beast +2 Attack (REV_351e)
            cards.Add("REV_351", new CardDef(FriendlyRace(Race.BEAST), new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (target is Minion m) Enchant(game, "REV_351e", source, m); })
            }));
            cards.Add("REV_351e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // REV_356 MINION 1/?/1 (Hunter): Deathrattle: summon a 2/1 Thirsty Bat (REV_350t)
            cards.Add("REV_356", new CardDef(new Power { DeathrattleTask = new SummonTask("REV_350t", SummonSide.DEATHRATTLE) }));
            // REV_360 MINION 2/?/2 (Hunter): Battlecry: summon a random Dormant Wildseed
            cards.Add("REV_360", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => SummonRandomWildseed(game, controller, source)) }));
            cards.Add("REV_360t", Wildseed(1, "REV_360te"));
            cards.Add("REV_360te", new CardDef(new Power()) { Configure = card => card.Implemented = true });
            cards.Add("REV_360t1", Wildseed(2, "REV_360t1e"));
            cards.Add("REV_360t1e", new CardDef(new Power()) { Configure = card => card.Implemented = true });
            cards.Add("REV_360t2", Wildseed(3, "REV_360t2e", new WeaponTask("REV_360t4")));
            cards.Add("REV_360t2e", new CardDef(new Power()) { Configure = card => card.Implemented = true });
            cards.Add("REV_360t4", new CardDef());
            // REV_361 SPELL 3 (Hunter): summon two different Dormant Wildseeds; make your Wildseeds awaken 1 turn sooner
            cards.Add("REV_361", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = Wildseeds.ToList();
                    for (int i = 0; i < 2; i++)
                    {
                        var id = PickOne(game, pool);
                        pool.Remove(id);
                        SummonWildseed(game, controller, source, id);
                    }
                    foreach (var m in controller.BoardZone.Where(m => Wildseeds.Contains(m.Card.Id) && m.IsDormant).ToList()) DormantRules.Accelerate(m, 1);
                })
            }));
            // REV_362 LOCATION 2 (Hunter): give a friendly minion +2 Attack (REV_362e); if it's a Beast, give it Rush
            cards.Add("REV_362", Location((game, controller, source, target) =>
            {
                if (!(target is Minion m)) return;
                Enchant(game, "REV_362e", source, m);
                if (m.Card.IsRace(Race.BEAST)) m[GameTag.RUSH] = 1;
            }, (c, p) => p.Controller.Id == c.Id));
            cards.Add("REV_362e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // REV_363 MINION 4/?/5 (Hunter, Legendary): Battlecry: summon one of each Dormant Wildseed
            cards.Add("REV_363", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { foreach (var id in Wildseeds) SummonWildseed(game, controller, source, id); })
            }));
            // REV_364 SPELL 3 (Hunter): deal 3 damage; summon a random Dormant Wildseed
            cards.Add("REV_364", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Dmg(source, target as ICharacter, 3);
                    SummonRandomWildseed(game, controller, source);
                })
            }));
            // REV_365 SPELL 10 (Druid): cast 8 random Druid spells (targets chosen randomly)
            cards.Add("REV_365", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 8; i++) CastRandom(game, controller, source, c => c.Class == CardClass.DRUID);
                })
            }));
            // REV_369 SPELL 8 (Hunter): deal 6 damage to three random enemy minions; excess damage hits the enemy hero
            cards.Add("REV_369", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = controller.Opponent.BoardZone.Where(Alive).ToList();
                    int excess = 0;
                    for (int i = 0; i < 3 && pool.Count > 0; i++)
                    {
                        var m = PickOne(game, pool);
                        pool.Remove(m);
                        int spare = m.HasDivineShield ? 0 : Math.Max(0, 6 - m.Health);
                        Dmg(source, m, 6);
                        excess += spare;
                    }
                    if (excess > 0) Dmg(source, controller.Opponent.Hero, excess);
                })
            }));
            // REV_372 SPELL 5 (Warlock): summon a 3/5 Shadow with Taunt (REV_372t); if a minion died this turn, summon another
            cards.Add("REV_372", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    bool died = game.HistoryFacts.Query.Deaths().Any(f => f.Turn == game.Turn);
                    Summon(game, controller, source, "REV_372t", SummonSide.SPELL);
                    if (died) Summon(game, controller, source, "REV_372t", SummonSide.SPELL);
                })
            }));
            cards.Add("REV_372t", new CardDef());
            // REV_373 MINION 3/?/5 (Warlock, Legendary): Battlecry: summon two 2/1 Shades (REV_373t); each gains a Deathrattle to cast your last Shadow spell (REV_373e)
            cards.Add("REV_373", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var last = LastShadowSpell(game, controller);
                    for (int i = 0; i < 2 && !controller.BoardZone.IsFull; i++)
                    {
                        var shade = Summon(game, controller, source, "REV_373t");
                        if (shade != null && last != null) Enchant(game, "REV_373e", source, shade, last.AssetId);
                    }
                })
            }));
            cards.Add("REV_373e", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int asset = (source as Enchantment)?.ScriptTag1 ?? 0;
                    var card = asset == 0 ? null : Cards.FromAssetId(asset);
                    if (card != null) Recast(game, controller, card, 0, null, true);
                })
            }));
            cards.Add("REV_373t", new CardDef());
            // REV_374 MINION 3/?/3 (Warlock, Beast): Deathrattle: reduce the Cost of the highest Cost Shadow spell in your hand by (3) (REV_374e)
            cards.Add("REV_374", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    var shadows = controller.HandZone.Where(IsShadow).ToList();
                    if (shadows.Count == 0) return;
                    int max = shadows.Max(p => p.Cost);
                    var pick = PickOne(game, shadows.Where(p => p.Cost == max).ToList());
                    if (pick != null) Enchant(game, "REV_374e", source, pick);
                })
            }));
            cards.Add("REV_374e", CostsLess(3));
            // REV_375 MINION 8/?/8 (Rogue... Neutral): Rush. Deathrattle: summon an 8/8 Gravewing with Rush (REV_375t)
            cards.Add("REV_375", new CardDef(new Power { DeathrattleTask = new SummonTask("REV_375t", SummonSide.DEATHRATTLE) }));
            cards.Add("REV_375t", new CardDef());
            // REV_378 MINION 3/?/3 (Rogue... Neutral): Battlecry: your opponent's minions cost (1) more next turn (REV_378e on them; ends with their turn)
            cards.Add("REV_378", new CardDef(new Power { PowerTask = OnOpponent("REV_378e") }));
            cards.Add("REV_378e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.AddCost(1)) { Restless = true, Condition = new SelfCondition(me => me is Minion) },
                Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
            }));
            cards.Add("REV_378e2", new CardDef());
        }
    }
}
