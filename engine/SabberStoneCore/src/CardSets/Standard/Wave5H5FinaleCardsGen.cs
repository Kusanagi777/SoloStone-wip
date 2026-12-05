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
using static SabberStoneCore.CardSets.Standard.Wave4M17CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave5H1CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 5, batch H5: the Finale cards (Actions/FinaleRules: <see cref="FinaleRules.Active"/> is true when the card was played
    /// with exactly all of the player's remaining Mana). A Finale that picks a target (Concert Promo-Drake) takes an optional target: the
    /// engine cannot know the paid Cost when the targets are offered, so the target is always offered and used only with the Finale.
    /// Comments: id, type, cost, the effect.
    /// </summary>
    public static class Wave5H5FinaleCardsGen
    {
        private static bool Finale(IEntity source) => FinaleRules.Active(source);

        private static Action<Game, Controller, IEntity, IPlayable, int[]> GhostWriterFollow, DynamicsFollow1, DynamicsFollow2;

        // The Riffs: the Finale plays the last Riff the player played (never looping: the replayed Riff has no Finale).
        private static void Riff(Game game, Controller controller, IEntity source)
        {
            int last = controller[FinaleRules.LastRiff];
            if (controller[FinaleRules.Riffing] == 0)
            {
                controller[FinaleRules.LastRiff] = source.Card.AssetId;
                if (last != 0 && Finale(source))
                {
                    controller[FinaleRules.Riffing] = 1;
                    try { Recast(game, controller, Cards.FromAssetId(last), 0); }
                    finally { controller[FinaleRules.Riffing] = 0; }
                }
            }
        }

        private static void DiscoverDemon(Game game, Controller controller, IEntity source, Action<Game, Controller, IEntity, IPlayable, int[]> after, int[] data) =>
            DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.MINION, CardClass.INVALID, c => c.IsRace(Race.DEMON))), after, data);

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            GhostWriterFollow = Follow("ETC_088", (g, c, s, chosen, d) =>
                DiscoverToHand(g, c, s, Offer(g, PoolOf(s, CardType.SPELL, c.HeroClass, x => true))));
            DynamicsFollow2 = Follow("ETC_083b", (g, c, s, chosen, d) =>
            {
                if (!Finale(s)) return;
                if (chosen != null) Enchant(g, "ETC_083e", s, chosen);
                if (d.Length > 0 && g.IdEntityDic.TryGetValue(d[0], out var first) && first is IPlayable f && f.Zone == c.HandZone) Enchant(g, "ETC_083e", s, f);
            });
            DynamicsFollow1 = Follow("ETC_083a", (g, c, s, chosen, d) => DiscoverDemon(g, c, s, DynamicsFollow2, new[] { chosen.Id }));

            // ETC_075 SPELL 3 (Rogue): draw 2 cards. Finale: give your weapon +2 Attack (ETC_075e)
            cards.Add("ETC_075", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Generic.Draw(controller); Generic.Draw(controller);
                    if (Finale(source) && controller.Hero.Weapon != null) Enchant(game, "ETC_075e", source, controller.Hero.Weapon);
                })
            }));
            cards.Add("ETC_075e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) }));
            // ETC_083 SPELL 2 (Warlock): Discover 2 Demons. Finale: give them +1/+2 (ETC_083e)
            cards.Add("ETC_083", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DiscoverDemon(game, controller, source, DynamicsFollow1, null))
            }));
            cards.Add("ETC_083e", Stats(1, 2));
            // ETC_088 MINION 5 (Neutral, Naga): Battlecry: discover a spell. Finale: discover another
            cards.Add("ETC_088", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var offers = Offer(game, PoolOf(source, CardType.SPELL, controller.HeroClass, c => true));
                    DiscoverToHand(game, controller, source, offers, Finale(source) ? GhostWriterFollow : null);
                })
            }));
            // ETC_099 MINION 8 (Neutral, Dragon, Tradeable): Finale: destroy an enemy minion (optional target, used only with the Finale)
            cards.Add("ETC_099", new CardDef(Req(PlayReq.REQ_TARGET_IF_AVAILABLE, PlayReq.REQ_MINION_TARGET, PlayReq.REQ_ENEMY_TARGET), new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (Finale(source) && target is Minion m && !Dead(m)) m.Destroy();
                })
            }));
            // ETC_205 SPELL 4 (Mage, Epic): draw 3 spells. Finale: discover a copy of one of them
            cards.Add("ETC_205", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = new List<Card>();
                    for (int i = 0; i < 3; i++)
                    {
                        var card = DrawWhere(game, controller, p => p is Spell);
                        if (card != null) drawn.Add(card.Card);
                    }
                    if (Finale(source) && drawn.Count > 0)
                        DiscoverToHand(game, controller, source, drawn.GroupBy(c => c.Identity).Select(g => g.First()).ToArray());
                })
            }));
            // ETC_206 SPELL 2 (Mage, Legendary): discover a spell; reduce its Cost by (1) (ETC_206e2). Finale: return this to your hand at the end of the turn (ETC_206e)
            var etc206 = Follow("ETC_206", (g, c, s, chosen, d) => Enchant(g, "ETC_206e2", s, chosen));
            cards.Add("ETC_206", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (Finale(source)) Enchant(game, "ETC_206e", source, controller);
                    DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, controller.HeroClass, c => true)), etc206);
                })
            }));
            cards.Add("ETC_206e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    RemoveAfterTriggered = true,
                    SingleTask = Cust((game, controller, source, target) => AddCardToHand(controller, Cards.FromId("ETC_206")))
                }
            }));
            cards.Add("ETC_206e2", CostsLess(1));
            // ETC_209 MINION 3 (Death Knight, Naga): Battlecry: deal 2 damage. Finale: to all enemies
            cards.Add("ETC_209", new CardDef(OptionalTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (Finale(source))
                        foreach (var e in LivingEnemies(controller)) Dmg(source, e, 2, false);
                    else if (target is ICharacter victim) Dmg(source, victim, 2, false);
                })
            }));
            // ETC_318 SPELL 3 (Paladin): summon two 1-Cost minions from your deck. Finale: summon another
            cards.Add("ETC_318", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    Do(new RecruitTask(Finale(source) ? 3 : 2, SelfCondition.IsMinion, SelfCondition.IsCost(1)), game, controller, source))
            }));
            // ETC_325 MINION 2 (Neutral): Rush. Finale: gain Lifesteal
            cards.Add("ETC_325", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (Finale(source) && source is Minion m) m.HasLifeSteal = true; })
            }));
            // ETC_338 SPELL 2 (Priest): choose a minion; add a copy of it to your hand. Finale: give both +1/+2 (ETC_338e)
            cards.Add("ETC_338", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    var copy = controller.HandZone.IsFull ? null : Generic.Copy(controller, source, m, Zone.HAND);
                    if (!Finale(source)) return;
                    Enchant(game, "ETC_338e", source, m);
                    if (copy != null && copy.Zone == controller.HandZone) Enchant(game, "ETC_338e", source, copy);
                })
            }));
            cards.Add("ETC_338e", Stats(1, 2));
            // ETC_363 SPELL 1 (Warrior): give your hero +2 Attack this turn (ETC_363e). Gain 2 Armor. Finale: play your last Riff
            cards.Add("ETC_363", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    TurnEffect(game, source, controller.Hero, "ETC_363e");
                    Do(new ArmorTask(2), game, controller, source);
                    Riff(game, controller, source);
                })
            }));
            cards.Add("ETC_363e", new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } }));
            // ETC_364 SPELL 3 (Warrior, Rare): draw a minion; give it +3/+3 (ETC_364e). Finale: play your last Riff
            cards.Add("ETC_364", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var drawn = DrawWhere(game, controller, p => p is Minion);
                    if (drawn != null) Enchant(game, "ETC_364e", source, drawn);
                    Riff(game, controller, source);
                })
            }));
            cards.Add("ETC_364e", PlusPlus(3));
            // ETC_365 SPELL 5 (Warrior, Epic): summon a 3/4 Rocker with Taunt (ETC_365t) and a 4/3 with Rush (ETC_365t2). Finale: play your last Riff
            cards.Add("ETC_365", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    Summon(game, controller, source, "ETC_365t", SummonSide.SPELL);
                    Summon(game, controller, source, "ETC_365t2", SummonSide.SPELL);
                    Riff(game, controller, source);
                })
            }));
            cards.Add("ETC_365t", new CardDef());
            cards.Add("ETC_365t2", new CardDef());
            // ETC_369 SPELL 3 (Shaman): restore 8 Health. Finale: summon a 3/3 Elemental with Taunt (ETC_369t)
            cards.Add("ETC_369", new CardDef(AnyTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is ICharacter c) Heal(source, c, 8);
                    if (Finale(source)) Summon(game, controller, source, "ETC_369t", SummonSide.SPELL);
                })
            }));
            cards.Add("ETC_369t", new CardDef());
            // ETC_376 MINION 5 (Druid, Rare): Battlecry: draw two cards that cost (6) or more. Finale: they cost (1) less (ETC_376e)
            cards.Add("ETC_376", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var drawn = DrawWhere(game, controller, p => p.Cost >= 6);
                        if (drawn != null && Finale(source)) Enchant(game, "ETC_376e", source, drawn);
                    }
                })
            }));
            cards.Add("ETC_376e", CostsLess(1));
            // ETC_394 SPELL 1 (Demon Hunter): deal 2 damage to a minion. Finale: discover a Fel spell
            cards.Add("ETC_394", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (target is Minion m) Dmg(source, m, 2);
                    if (Finale(source))
                        DiscoverToHand(game, controller, source, Offer(game, PoolOf(source, CardType.SPELL, CardClass.INVALID,
                            c => SabberStoneCore.CardSets.Client.Sets.FelfireBlaze.IsFelCard(c))));
                })
            }));
            // ETC_541 MINION 7 (Neutral, Pirate, Legendary): Battlecry: replace your deck with a copy of your opponent's. Finale: draw a card
            cards.Add("ETC_541", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var copies = controller.Opponent.DeckZone.Select(p => p.Card).ToList();
                    foreach (var card in controller.DeckZone.ToList()) { controller.DeckZone.Remove(card); controller.SetasideZone.Add(card); }
                    foreach (var card in copies) controller.DeckZone.AddGenerated(card, source, -1, true, false, null);
                    if (Finale(source)) Generic.Draw(controller);
                })
            }));
            // ETC_542 MINION 3 (Neutral, Taunt): Finale: force all enemy minions to attack this
            cards.Add("ETC_542", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!Finale(source) || !(source is Minion me)) return;
                    foreach (var enemy in controller.Opponent.BoardZone.ToArray())
                    {
                        if (Dead(me) || me.Zone != controller.BoardZone) break;
                        if (Dead(enemy) || enemy.Zone != controller.Opponent.BoardZone || enemy.IsDormant) continue;
                        game.TaskQueue.StartEvent();
                        new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(game, controller.Opponent, enemy, me, new TaskStack { Playables = new List<IPlayable>() });
                        game.ProcessTasks();
                        game.TaskQueue.EndEvent();
                        game.DeathProcessingAndAuraUpdate();
                    }
                })
            }));
            // ETC_543 MINION 4 (Neutral, Divine Shield): Finale: give adjacent minions Divine Shield
            cards.Add("ETC_543", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (Finale(source) && source is Minion m)
                        foreach (var n in Neighbours(m).ToArray()) n.HasDivineShield = true;
                })
            }));
            // ETC_831 MINION 1 (Hunter, Draenei): Finale: the next Beast you summon gets +1/+1 (ETC_831e on you, ETC_831e1 on the Beast)
            cards.Add("ETC_831", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (Finale(source)) Enchant(game, "ETC_831e", source, controller); })
            }));
            cards.Add("ETC_831e", new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.SUMMON)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    Condition = new SelfCondition(me => me.Game.CurrentEventData?.EventSource is Minion m && m.IsRace(Race.BEAST)),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (EventSource(game) is Minion beast) Enchant(game, "ETC_831e1", source, beast);
                    })
                }
            }));
            cards.Add("ETC_831e1", PlusPlus(1));
            // JAM_017 SPELL 0 (Warrior/Demon Hunter, Rare): give a minion Rush. Finale: and +1/+1 (JAM_017e)
            cards.Add("JAM_017", new CardDef(MinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion m)) return;
                    GrantRush(m);
                    if (Finale(source)) Enchant(game, "JAM_017e", source, m);
                })
            }));
            cards.Add("JAM_017e", PlusPlus(1));
            // JAM_024 MINION 4 (Priest, Elemental): Finale and Overheal: give another random friendly minion +2/+2 (JAM_024e)
            Action<Game, Controller, IEntity, IPlayable> ambience = (game, controller, source, target) =>
            {
                var pick = PickOne(game, controller.BoardZone.Where(m => m != source && !Dead(m)).ToList());
                if (pick != null) Enchant(game, "JAM_024e", source, pick);
            };
            cards.Add("JAM_024", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => { if (Finale(source)) ambience(game, controller, source, target); }),
                Trigger = OverhealTrigger(ambience)
            }));
            cards.Add("JAM_024e", PlusPlus(2));
            // DEEP_029 MINION 3 (Druid/Hunter, Rare): Finale: deal 1 damage to a random enemy for each of your Mana Crystals
            cards.Add("DEEP_029", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!Finale(source)) return;
                    int n = controller.BaseMana;
                    for (int i = 0; i < n && game.State != State.COMPLETE; i++) DamageRandomEnemy(game, controller, source, 1, false);
                })
            }));
        }
    }
}
