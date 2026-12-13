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
using static SabberStoneCore.CardSets.Standard.Wave4M9CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M13CardsGen;
using SabberStoneCore.Model.Costs;
using static SabberStoneCore.CardSets.Standard.Wave6L5CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>Cards wave 6, batch L5, part C: the hidden Core cards whose originals wave 4 left out (and cards that have no original in the engine).</summary>
    public static class Wave6L5CCardsGen
    {
        private static Action<Game, Controller, IEntity, IPlayable, int[]> HuntressStep;

        private static void Destroy(Controller owner, IPlayable card)
        {
            if (card.Zone == owner.BoardZone) card.Destroy();
            else if (card.Zone == owner.HandZone || card.Zone == owner.DeckZone)
            {
                card.Zone.Remove(card);
                owner.GraveyardZone.Add(card);
            }
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // CORE_DRG_037 MINION 6 4/9 (Rogue, Legendary): Battlecry: destroy a minion and all copies of it (wherever they are: boards, hands and decks of both players)
            cards.Add("CORE_DRG_037", new CardDef(OptionalMinionTarget, new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    if (!(target is Minion victim)) return;
                    var card = victim.Card;
                    var copies = new List<(Controller, IPlayable)>();
                    foreach (var owner in new[] { controller, controller.Opponent })
                        foreach (var p in owner.BoardZone.Cast<IPlayable>().Concat(owner.HandZone).Concat(owner.DeckZone))
                            if (p.Card.IsSameCardAs(card) && p != source) copies.Add((owner, p));
                    foreach (var (owner, p) in copies) Destroy(owner, p);
                })
            }));

            // CORE_DRG_090 MINION 8 8/8 (Priest, Dragon, Legendary): Battlecry: play all cards your opponent played last turn
            cards.Add("CORE_DRG_090", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    var played = game.HistoryFacts.Query.Plays().Where(f => f.ControllerId == controller.Opponent.Id && f.Turn == game.Turn - 1
                        && f.DefinitionKnown).OrderBy(f => f.Sequence).Select(FactCard).Where(Wave6L1CardsGen.Playable).ToArray();
                    foreach (var card in played) Wave6L1CardsGen.Replay(game, controller, source, card);
                })
            }) { Configure = UsesHistory });

            // CORE_GIFT_04 SPELL 1 (Death Knight, Rare): Discover a Temporary Dark Transformation, Howling Blast or Death Strike
            cards.Add("CORE_GIFT_04", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    DiscoverToHand(game, controller, source, new[] { "RLK_057", "RLK_015", "RLK_024" }.Select(Cards.FromId).ToArray(), ArthasGift))
            }));

            // CORE_TOY_101 MINION 5 3/5 (Neutral): Battlecry: deal 3 damage to three different enemies (you pick the targets, one choice after the other)
            HuntressStep = Follow("CORE_TOY_101", (game, controller, source, chosen, data) =>
            {
                if (!(chosen is ICharacter hit) || hit.Controller != controller.Opponent) return;
                Generic.DamageCharFunc((IPlayable)source, hit, 3, false);
                var picked = (data ?? new int[0]).Concat(new[] { chosen.Id }).ToArray();
                if (picked.Length >= 3) return;
                var rest = LivingEnemies(controller).Where(e => !picked.Contains(e.Id)).Select(e => e.Id).ToList();
                ChooseAmong(controller, source, rest, HuntressStep, picked);
            });
            cards.Add("CORE_TOY_101", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                    ChooseAmong(controller, source, LivingEnemies(controller).Select(e => e.Id).ToList(), HuntressStep, new int[0]))
            }));

            // CS3_001 MINION 5 5/5 (Mage, Legendary): Spell Damage +2. Deathrattle: the next minion you draw inherits these powers (CS3_001e on it, CS3_001e2 on you)
            cards.Add("CS3_001", new CardDef(new Power { DeathrattleTask = new AddEnchantmentTask("CS3_001e2", EntityType.CONTROLLER) })
            { Configure = card => { card.Tags[GameTag.SPELLPOWER] = 2; card.SpellPower = 2; } });
            cards.Add("CS3_001e", new CardDef(new Power
            {
                Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 2)),
                DeathrattleTask = new AddEnchantmentTask("CS3_001e2", EntityType.CONTROLLER)
            }));
            cards.Add("CS3_001e2", new CardDef(new Power
            {
                Enchant = new Enchant(),
                Trigger = new Trigger(TriggerType.DRAW)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(me => me is Minion),
                    SingleTask = Cust((game, controller, source, target) =>
                    {
                        if (!(target is Minion drawn) || !(source is Enchantment e)) return;
                        e.Remove();
                        Enchant(game, "CS3_001e", source, drawn);
                    })
                }
            }));
        }

        private static readonly Action<Game, Controller, IEntity, IPlayable, int[]> ArthasGift = Follow("CORE_GIFT_04", (g, c, s, chosen, d) => TemporaryRules.Make(chosen));
    }
}
