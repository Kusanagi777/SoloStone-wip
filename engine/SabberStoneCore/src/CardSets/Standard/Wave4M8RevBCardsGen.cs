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
    /// <summary>Cards wave 4, batch M8: the REV_ cards of Murder at Castle Nathria, second half (REV_504 to REV_983).</summary>
    public static class Wave4M8RevBCardsGen
    {
        /// <summary>The Controller tag counting the Relics this player has played (each improves the future Relics by 1).</summary>
        private const GameTag RelicsPlayed = (GameTag)35801;

        private static int Improve(Controller c) => c[RelicsPlayed];

        private static void Improved(Controller c) => c[RelicsPlayed] = c[RelicsPlayed] + 1;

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

        private static readonly SelfCondition IsSecretPlayed = new SelfCondition(me => me.Game.CurrentEventData?.EventSource is Spell s && s.IsSecret);

        private static Card[] PoolOfClass(IEntity source, CardClass cardClass) =>
            PoolOf(source, CardType.MINION, cardClass, c => true).Concat(PoolOf(source, CardType.SPELL, cardClass, c => true))
                .Concat(PoolOf(source, CardType.WEAPON, cardClass, c => true)).ToArray();

        /// <summary>Transforms the minion into a random minion of the cost.</summary>
        private static void TransformCost(Game game, Controller controller, IEntity source, Minion m, int cost)
        {
            if (cost < 0) return;
            var pick = PickOne(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Cost == cost));
            if (pick != null) Generic.TransformBlock.Invoke(controller, pick, m);
        }

        private static void RelicPlayed(Controller c) => Improved(c);

        private static CardDef Relic(Action<Game, Controller, IEntity, int> body) => new CardDef(new Power
        {
            PowerTask = Cust((game, controller, source, target) =>
            {
                int level = Improve(controller);
                Improved(controller);
                body(game, controller, source, level);
            })
        });

        private static readonly string[] BasicTotems = { "CS2_050", "NEW1_009", "CS2_051", "CS2_052" };

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // REV_504 SPELL 3 (Priest... Paladin): until your next turn, your hero can only take 1 damage at a time (REV_504e: EncounterRules.HeroDamageCap on the hero, as LOE_119)
            cards.Add("REV_504", new CardDef(new Power { PowerTask = new AddEnchantmentTask("REV_504e", EntityType.HERO) }));
            cards.Add("REV_504e", new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(EncounterRules.HeroDamageCap, EffectOperator.SET, 1)),
                Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = RemoveEnchantmentTask.Task }
            }));
            // REV_505 SPELL 4 (Mage): summon two 2/2 Volatile Skeletons (REV_845); gain 4 Armor
            cards.Add("REV_505", new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(new SummonTask("REV_845", 2, SummonSide.SPELL), new ArmorTask(4))
            }));
            // REV_506 SPELL 2 (Warlock... Demon Hunter): brand an enemy minion; whenever it takes damage, deal 1 damage to its owner's hero (REV_506e)
            cards.Add("REV_506", new CardDef(EnemyMinionTarget, new Power { PowerTask = new AddEnchantmentTask("REV_506e", EntityType.TARGET) }));
            cards.Add("REV_506e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
                {
                    TriggerSource = TriggerSource.ENCHANTMENT_TARGET,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        var owner = (source as Enchantment)?.Target?.Controller;
                        if (owner != null) Dmg(source, owner.Hero, 1, false);
                    })
                }
            }));
            cards.Add("REV_506e2", new CardDef());
            // REV_508 SPELL 5 (Demon Hunter, Relic): draw two cards and reduce their Cost by (1); improve your future Relics (REV_508e)
            cards.Add("REV_508", Relic((game, controller, source, level) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    var drawn = Generic.Draw(controller);
                    if (drawn != null && drawn.Zone == controller.HandZone)
                        for (int k = 0; k < 1 + level; k++) Enchant(game, "REV_508e", source, drawn);
                }
            }));
            cards.Add("REV_508e", new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) }));
            // REV_509 WEAPON 3/?/? (Demon Hunter): after your hero attacks, draw until you have 3 cards
            cards.Add("REV_509", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        for (int i = 0; i < 10 && controller.HandZone.Count < 3; i++) Generic.Draw(controller);
                    })
                }
            }));
            // REV_513 MINION 4/?/4 (Mage): at the end of your turn, if you control a Secret, deal 2 damage to all enemies
            cards.Add("REV_513", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    Condition = new SelfCondition(me => me.Controller.SecretZone.Count > 0),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        foreach (var e in LivingEnemies(controller)) Dmg(source, e, 2, false);
                    })
                }
            }));
            // REV_514 MINION 6/?/8 (Mage, Legendary): Battlecry: resurrect your Volatile Skeletons; any that can't fit on the battlefield instantly explode
            cards.Add("REV_514", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int dead = DiedThisGame(game, controller).Count(c => c.Id == "REV_845");
                    for (int i = 0; i < dead; i++)
                    {
                        if (!controller.BoardZone.IsFull) { Summon(game, controller, source, "REV_845"); continue; }
                        TriggerDeathrattleOf(game, Entity.FromCard(controller, Cards.FromId("REV_845")));
                    }
                })
            }));
            // REV_515 MINION 3/?/4 (Mage, Legendary): after a friendly Secret is revealed, cast a different Mage Secret and gain +2/+2 (REV_515e)
            cards.Add("REV_515", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.SECRET_REVEALED)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        string revealed = game.CurrentEventData?.EventSource?.Card.Id;
                        var pool = PoolOf(source, CardType.SPELL, CardClass.MAGE, c => c.IsSecret && c.Id != revealed && !controller.SecretZone.HasSameCard(c));
                        var pick = PickOne(game, pool);
                        if (pick != null && PutSecret(game, controller, pick)) Enchant(game, "REV_515e", source, source);
                    })
                }
            }));
            cards.Add("REV_515e", PlusPlus(2));
            // REV_516 SPELL 3 (Mage): Secret: after an enemy minion attacks your hero, summon a copy of it to attack the enemy hero
            cards.Add("REV_516", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventSource is Minion a && me.Game.CurrentEventData.EventTarget is Hero h && h.Controller != a.Controller),
                    SingleTask = ComplexTask.Secret(Cust((game, controller, source, target) =>
                    {
                        var attacker = game.CurrentEventData?.EventSource as Minion;
                        if (attacker == null) return;
                        var copy = Summon(game, controller, source, attacker.Card.Id, SummonSide.SPELL);
                        if (copy != null) AttackWith(game, controller, copy, controller.Opponent.Hero);
                    }))
                }
            }));
            // REV_602 LOCATION 3 (Mage): Freeze a minion; summon a 2/2 Volatile Skeleton (REV_845)
            cards.Add("REV_602", Location((game, controller, source, target) =>
            {
                if (target is Minion m) m.IsFrozen = true;
                Summon(game, controller, source, "REV_845", SummonSide.SPELL);
            }));
            // REV_750 LOCATION 3 (Rogue... Priest): summon a Ghost (REV_750t2) with +1/+1 for each other card you played this turn
            cards.Add("REV_750", Location((game, controller, source, target) =>
            {
                var ghost = Summon(game, controller, source, "REV_750t2", SummonSide.SPELL);
                int n = Math.Max(0, controller.NumCardsPlayedThisTurn - (source[GameTag.NUM_TURNS_IN_PLAY] == 0 ? 1 : 0));
                if (ghost != null && n > 0) Enchant(game, "RLK_537e", source, ghost, n, n);
            }));
            cards.Add("REV_750t2", new CardDef());
            // REV_825 SPELL 2 (Rogue): Secret: when your opponent spends all their Mana, draw two cards
            cards.Add("REV_825", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.LAST_MANA_SPENT)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Secret(new DrawTask(2))
                }
            }));
            // REV_826 MINION 3/?/3 (Rogue): Battlecry: cast a Secret from your deck. Combo: cast 2 instead
            cards.Add("REV_826", new CardDef(new Power
            {
                PowerTask = ComplexTask.PutSecretFromDeck,
                ComboTask = ComplexTask.Create(ComplexTask.PutSecretFromDeck, ComplexTask.PutSecretFromDeck)
            }));
            // REV_827 SPELL 2 (Rogue): Secret: after your opponent casts a spell, summon a 3/4 Spider with Stealth (REV_827t)
            cards.Add("REV_827", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Secret(new SummonTask("REV_827t", SummonSide.SPELL))
                }
            }));
            cards.Add("REV_827t", new CardDef());
            // REV_828 SPELL 2 (Rogue): Secret: after your opponent plays a minion, stuff it in a 0/4 Sack (REV_828t); when it dies, the minion returns to their hand
            cards.Add("REV_828", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = ComplexTask.Create(
                        new ConditionTask(EntityType.EVENT_SOURCE, SelfCondition.IsNotDead, SelfCondition.IsNotUntouchable),
                        new FlagTask(true, ComplexTask.Secret(Cust((game, controller, source, target) =>
                        {
                            if (!(target is Minion victim)) return;
                            int asset = victim.Card.AssetId;
                            new MoveToSetaside(EntityType.TARGET).Process(game, controller, source, victim, new TaskStack());
                            var sack = Summon(game, controller, source, "REV_828t", SummonSide.SPELL);
                            if (sack != null) sack[GameTag.TAG_SCRIPT_DATA_NUM_1] = asset;
                        }))))
                }
            }));
            cards.Add("REV_828t", new CardDef(new Power
            {
                DeathrattleTask = Cust((game, controller, source, target) =>
                {
                    int asset = source[GameTag.TAG_SCRIPT_DATA_NUM_1];
                    var card = asset == 0 ? null : Cards.FromAssetId(asset);
                    if (card != null) AddCopyToHand(game, controller.Opponent, card);
                })
            }));
            cards.Add("REV_828e", new CardDef());
            // REV_834 SPELL 1 (Demon Hunter, Relic): deal $2 damage to a random enemy minion, twice; improve your future Relics
            cards.Add("REV_834", Relic((game, controller, source, level) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    var pick = PickOne(game, controller.Opponent.BoardZone.Where(Alive).ToList());
                    if (pick != null) Dmg(source, pick, 1 + level);
                }
            }));
            // REV_839 MINION 0/?/? (Shaman): at the end of your turn, gain +1 Health (REV_839e)
            cards.Add("REV_839", new CardDef(new Power { Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new AddEnchantmentTask("REV_839e", EntityType.SOURCE) } }));
            cards.Add("REV_839e", new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(1)) }));
            // REV_840 SPELL 6 (Mage): deal 2 damage to all minions; summon a 2/2 Volatile Skeleton for each killed
            cards.Add("REV_840", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var all = controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(Alive).ToList();
                    foreach (var m in all) Dmg(source, m, 2);
                    int killed = all.Count(m => m.Health <= 0 || m.IsDead || m.ToBeDestroyed);
                    game.DeathProcessingAndAuraUpdate();
                    for (int i = 0; i < killed && !controller.BoardZone.IsFull; i++) Summon(game, controller, source, "REV_845", SummonSide.SPELL);
                })
            }));
            // REV_841 MINION 2/?/3 (Rogue... Neutral): Battlecry: the next Secret you play costs (0) (REV_841e)
            cards.Add("REV_841", new CardDef(new Power { PowerTask = new AddEnchantmentTask("REV_841e", EntityType.CONTROLLER) }));
            cards.Add("REV_841e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.SetCost(0)) { Restless = true, Condition = new SelfCondition(me => me is Spell s && s.IsSecret) },
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = IsSecretPlayed,
                    SingleTask = RemoveEnchantmentTask.Task
                }
            }));
            cards.Add("REV_841e2", new CardDef());
            // REV_239 SPELL 3 (Warlock, Shadow): when you play or discard this, destroy a random enemy minion
            var suffocate = Cust((game, controller, source, target) =>
            {
                var pick = PickOne(game, controller.Opponent.BoardZone.Where(Alive).ToList());
                if (pick != null) pick.Destroy();
            });
            cards.Add("REV_239", new CardDef(new Power
            {
                PowerTask = suffocate,
                Trigger = new Trigger(TriggerType.DISCARD) { TriggerActivation = TriggerActivation.HAND, TriggerSource = TriggerSource.SELF, SingleTask = suffocate }
            }));
            // REV_842 SPELL 1 (Paladin): give a Silver Hand Recruit +3/+3 and Taunt (REV_842e)
            cards.Add("REV_842", new CardDef(MinionTarget, new Power { PowerTask = new AddEnchantmentTask("REV_842e", EntityType.TARGET) })
                { Configure = card => card.SourceTargetingPredicate = (source, target) => target.Card.Id == "CS2_101t" });
            cards.Add("REV_842e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(3), Effects.TauntEff) }));
            // REV_900 MINION 2/?/4 (Neutral): Taunt. Battlecry: if you control a Secret, summon a copy of this
            cards.Add("REV_900", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (controller.SecretZone.Count > 0 && source is Minion me) Summon(game, controller, me, me.Card.Id);
                })
            }));
            // REV_901 MINION 4/?/4 (Neutral, Naga): Battlecry: if you control a location, Discover a copy of a card in your deck
            var rev901 = DiscoverFromDeck(p => true, (g, c, s, chosen) => AddCopyToHand(g, c, chosen.Card));
            cards.Add("REV_901", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!controller.BoardZone.HasLocations) return;
                    rev901.Process(game, controller, source, null, new TaskStack());
                })
            }));
            // REV_916 MINION 0/?/? (Neutral): after another minion dies, become a copy of it
            cards.Add("REV_916", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.DEATH)
                {
                    TriggerSource = TriggerSource.ALL_MINIONS_EXCEPT_SELF,
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target?.Card != null && source is Minion me && me.Zone == controller.BoardZone)
                            Generic.TransformBlock.Invoke(controller, target.Card, me);
                    })
                }
            }));
            // REV_917 WEAPON 1/?/? (Shaman): after your hero attacks, summon a random basic Totem
            cards.Add("REV_917", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = ComplexTask.SummonRandomBasicTotem }
            }));
            // REV_921 MINION 5/?/4 (Shaman, Legendary): Battlecry: for the rest of the game, your Totems have +2 Attack (REV_921e)
            cards.Add("REV_921", new CardDef(new Power { PowerTask = new AddEnchantmentTask("REV_921e", EntityType.CONTROLLER) }));
            cards.Add("REV_921e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.Attack_N(2)) { Condition = new SelfCondition(me => me.Card.IsRace(Race.TOTEM)) }
            }));
            cards.Add("REV_921t", new CardDef());
            // REV_923 LOCATION 1 (Shaman): transform a friendly minion into one that costs (1) more
            cards.Add("REV_923", Location((game, controller, source, target) =>
            {
                if (target is Minion m) TransformCost(game, controller, source, m, m.Card.Cost + 1);
            }, (c, p) => p.Controller.Id == c.Id));
            // REV_924 SPELL 3 (Shaman): transform enemy minions into ones that cost (1) less and friendly minions into ones that cost (1) more
            cards.Add("REV_924", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (var m in controller.Opponent.BoardZone.ToList()) TransformCost(game, controller.Opponent, source, m, m.Card.Cost - 1);
                    foreach (var m in controller.BoardZone.ToList()) TransformCost(game, controller, source, m, m.Card.Cost + 1);
                })
            }));
            // REV_931 SPELL 2 (Warrior): reveal a card from each player's deck, three times; draw any of yours that cost more
            cards.Add("REV_931", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var mine = PickOne(game, controller.DeckZone.ToList());
                        var theirs = PickOne(game, controller.Opponent.DeckZone.ToList());
                        if (mine == null) return;
                        if (theirs != null && mine.Card.Cost > theirs.Card.Cost) Generic.Draw(controller, mine);
                    }
                })
            }));
            // REV_934 MINION 3/?/? (Warrior, Legendary): Battlecry: gain +1/+1 for each damaged minion (REV_934e), then attack all enemies
            cards.Add("REV_934", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(source is Minion me)) return;
                    int damaged = controller.BoardZone.Concat(controller.Opponent.BoardZone).Count(m => m.Damage > 0 && m.Id != me.Id);
                    for (int i = 0; i < damaged; i++) Enchant(game, "REV_934e", source, me);
                    foreach (var enemy in LivingEnemies(controller).OrderBy(e => e is Hero ? 1 : 0).ToList())
                    {
                        if (!Alive(me) || !Alive(enemy)) continue;
                        AttackWith(game, controller, me, enemy);
                    }
                })
            }));
            cards.Add("REV_934e", PlusPlus(1));
            // REV_936 MINION 1/?/? (Shaman): Battlecry: summon a 3/5 Elemental with Taunt (REV_936t)
            cards.Add("REV_936", new CardDef(new Power { PowerTask = new SummonTask("REV_936t", SummonSide.RIGHT) }));
            cards.Add("REV_936t", new CardDef());
            // REV_939 SPELL 2 (Rogue): deal 3 damage to a minion; if it dies, your next card this turn costs (2) less (REV_939e2)
            cards.Add("REV_939", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    Dmg(source, m, 3);
                    if (m.Health <= 0 || m.IsDead || m.ToBeDestroyed) TurnEffect(game, source, controller, "REV_939e2");
                })
            }));
            cards.Add("REV_939e", new CardDef());
            cards.Add("REV_939e2", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) { Restless = true, Condition = new SelfCondition(me => true) },
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD) { TriggerSource = TriggerSource.FRIENDLY, SingleTask = RemoveEnchantmentTask.Task }
            }));
            // REV_940 MINION 3/?/? (Rogue, Legendary): Battlecry: equip an X/3 Dagger (REV_940t), X = 1 + each other card played this turn (up to 10)
            cards.Add("REV_940", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    new WeaponTask("REV_940t").Process(game, controller, source, null, new TaskStack { Playables = new List<IPlayable>() });
                    if (controller.Hero.Weapon != null) controller.Hero.Weapon[GameTag.ATK] = Math.Min(10, 1 + OtherCardsPlayed(controller));
                })
            }));
            cards.Add("REV_940t", new CardDef());
            // REV_943 SPELL 3 (Demon Hunter, Relic): summon two 2/2 Spirits (REV_943t); improve your future Relics
            cards.Add("REV_943", Relic((game, controller, source, level) =>
            {
                for (int i = 0; i < 2 && !controller.BoardZone.IsFull; i++)
                {
                    var spirit = Summon(game, controller, source, "REV_943t", SummonSide.SPELL);
                    if (spirit != null && level > 0) Enchant(game, "RLK_537e", source, spirit, level, level);
                }
            }));
            cards.Add("REV_943t", new CardDef());
            // REV_945 MINION 2/?/2 (Neutral): Battlecry: Discover a Secret from another class
            cards.Add("REV_945", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, SecretsOutsideClass(source, controller.HeroClass))))
            }));
            // REV_947 MINION 2/?/3 (Paladin): Taunt. Battlecry: Discover a Paladin card
            cards.Add("REV_947", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, Offer(game, PoolOfClass(source, CardClass.PALADIN))))
            }));
            // REV_948 SPELL 3 (Paladin): Discover a Class card from your deck and draw all copies of it
            cards.Add("REV_948", new CardDef(new Power
            {
                PowerTask = DiscoverFromDeck(p => p.Card.Class != CardClass.NEUTRAL, (g, c, s, chosen) =>
                {
                    var card = chosen.Card;
                    foreach (var copy in c.DeckZone.Where(p => p.Card.IsSameCardAs(card)).ToList()) Generic.Draw(c, copy);
                })
            }));
            // REV_950 SPELL 7 (Paladin): shoot 5 rays at random minions; they give friendly minions +2/+2 (REV_950e) and deal 2 damage to enemy minions
            cards.Add("REV_950", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 5; i++)
                    {
                        var pick = PickOne(game, controller.BoardZone.Concat(controller.Opponent.BoardZone).Where(Alive).ToList());
                        if (pick == null) break;
                        if (pick.Controller == controller) Enchant(game, "REV_950e", source, pick);
                        else Dmg(source, pick, 2);
                        game.DeathProcessingAndAuraUpdate();
                    }
                })
            }));
            cards.Add("REV_950e", PlusPlus(2));
            // REV_951 MINION 7/?/7 (Paladin, Legendary): Battlecry: if your deck has no Neutral cards, add 3 Legendary Invitations (REV_951t) to your hand
            cards.Add("REV_951", new CardDef(new Power
            {
                PowerTask = ComplexTask.Conditional(NoNeutralInDeck, new AddCardTo("REV_951t", EntityType.HAND, 3))
            }));
            var rev951 = Follow("REV_951t", (g, c, s, chosen, d) => Enchant(g, "REV_951e", s, chosen));
            cards.Add("REV_951t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var pool = PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.Rarity == Rarity.LEGENDARY && c.Class != controller.HeroClass && c.Class != CardClass.NEUTRAL);
                    DiscoverToHand(game, controller, source, Offer(game, pool), rev951);
                })
            }));
            cards.Add("REV_951e", new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) }));
            // REV_955 MINION 3/?/3 (Paladin, Legendary): Deathrattle: give the next Silver Hand Recruit you summon +3/+3 and this Deathrattle (REV_955e on you, REV_955e2 on it)
            cards.Add("REV_955", new CardDef(new Power { DeathrattleTask = new AddEnchantmentTask("REV_955e", EntityType.CONTROLLER) }));
            cards.Add("REV_955e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.SUMMON)
                {
                    TriggerSource = TriggerSource.MINIONS,
                    Condition = new SelfCondition(me => me.Card.Id == "CS2_101t"),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (target == null) return;
                        Enchant(game, "REV_955e2", source, target);
                        RemoveEnchantmentTask.Task.Process(game, controller, source, null, new TaskStack());
                    })
                }
            }));
            cards.Add("REV_955e2", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.AttackHealth_N(3)),
                DeathrattleTask = new AddEnchantmentTask("REV_955e", EntityType.CONTROLLER)
            }));
            // REV_960 MINION 2/?/3 (Neutral, Elemental): Battlecry: whenever your opponent draws a card next turn, they take 2 damage (REV_960e on them, ends with their turn)
            cards.Add("REV_960", new CardDef(new Power { PowerTask = Cust((game, controller, source, target) => Enchant(game, "REV_960e", controller.Opponent.Hero, controller.Opponent)) }));
            cards.Add("REV_960e", new CardDef(new Power
            {
                Trigger = new MultiTrigger(
                    new Trigger(TriggerType.DRAW)
                    {
                        TriggerSource = TriggerSource.FRIENDLY,
                        SingleTask = Cust((game, controller, source, target) => Dmg(source, controller.Hero, 2, false))
                    },
                    new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task })
            }));
            // REV_961 MINION 3/?/5 (Paladin): Battlecry: for each Paladin card in your hand, randomly gain Divine Shield, Lifesteal, Rush or Taunt
            cards.Add("REV_961", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    int n = controller.HandZone.Count(p => p.Card.Class == CardClass.PALADIN);
                    var tags = new[] { GameTag.DIVINE_SHIELD, GameTag.LIFESTEAL, GameTag.RUSH, GameTag.TAUNT };
                    for (int i = 0; i < n; i++)
                    {
                        game.OnRandomHappened(true);
                        source[tags[game.Random.Next(tags.Length)]] = 1;
                    }
                })
            }));
            // REV_983 LOCATION 2 (Paladin): set a minion's Attack and Health to 3 (REV_983e)
            cards.Add("REV_983", Location((game, controller, source, target) => { if (target is Minion m) Enchant(game, "REV_983e", source, m); }));
            cards.Add("REV_983e", new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(3)) }));
        }
    }
}
