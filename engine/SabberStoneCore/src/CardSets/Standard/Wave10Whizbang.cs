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
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>A Splendiferous Whizbang deck: the hero's class, the deck's name, its "Deck" card and its cards (a card listed once per copy).</summary>
    internal sealed class SplendidDeck
    {
        internal readonly CardClass Class; internal readonly string Name; internal readonly string Marker; internal readonly string[] Ids;
        internal SplendidDeck(CardClass cls, string name, string marker, string[] ids) { Class = cls; Name = name; Marker = marker; Ids = ids; }
    }

    /// <summary>
    /// Cards wave 10: TOY_700 Splendiferous Whizbang (the owner's rules and decks, 2026-12-02; $S/w9/whizbang.md): a player whose starting deck
    /// holds him starts with one of the 11 Experimental Decks at random instead (he is not in it), with the standard hero of the deck's
    /// class (the Questing Deck's 40 Health comes from its Prince Renathal); a golden Whizbang makes the hero and the deck golden. The deck's "Deck" card is put in the
    /// set-aside zone, revealed (no gameplay effect). Not in a Solo Adventure. Generated, he is a plain 4/5. Card versions: the wiki's Core
    /// marks use the Core rows, its Legacy marks and every unmarked card the original row. The Rogue deck's 8 Treasures are 8 different random
    /// Kazakusan treasures, not Mutating Injection, Pure Cold or Clockwork Assistant (the owner's answer).
    /// </summary>
    public static class Wave10Whizbang
    {
        internal const string WhizbangId = "TOY_700";

        internal static readonly SplendidDeck[] Decks =
        {
            // DEATHKNIGHT: Rainbow Deck (30 cards)
            new SplendidDeck(CardClass.DEATHKNIGHT, "Rainbow Deck", "TOY_700t2", new[]
            {
                "DEEP_003", "DEEP_003", "GVG_015", "SW_040", "SW_040", "UNG_941", "UNG_941", "FIR_939", "FIR_939", "CS3_028",
                "CS3_028", "CORE_CS2_013", "CORE_CS2_013", "CORE_CS2_093", "CORE_CS2_093", "CORE_CS2_062", "TOY_504", "TTN_478", "TTN_478", "DED_524",
                "DED_524", "TSC_648", "TSC_648", "VAC_305", "VAC_305", "TTN_071", "VAC_301", "VAC_301", "VAC_700", "VAC_700",
            }),
            // DEMONHUNTER: Deck of Wishes (30 cards)
            new SplendidDeck(CardClass.DEMONHUNTER, "Deck of Wishes", "TOY_700t9", new[]
            {
                "TOY_700t9t2", "TOY_700t9t2", "TOY_700t9t2", "CORE_YOP_001", "CORE_YOP_001", "TOY_644", "TOY_644", "CORE_BT_035", "CORE_BT_035", "TOY_028",
                "TOY_028", "CORE_BT_921", "CORE_BT_921", "TOY_913", "CORE_BT_801", "CORE_BT_801", "TOY_642", "CORE_BT_416", "CORE_BT_416", "TOY_641",
                "TOY_641", "TOY_640", "TOY_640", "CORE_BT_235", "CORE_BT_235", "TOY_652", "TOY_652", "CS3_020", "CS3_020", "TOY_647",
            }),
            // DRUID: Deck of Discovery (30 cards)
            new SplendidDeck(CardClass.DRUID, "Deck of Discovery", "TOY_700t7", new[]
            {
                "TOY_700t", "TOY_700t", "TOY_700t", "TOY_700t", "TOY_700t", "TOY_700t", "TOY_700t", "TOY_700t", "TOY_700t", "TOY_700t",
                "TOY_700t", "TOY_700t", "TOY_700t", "TOY_700t", "TOY_700t", "TLC_460", "WON_014", "WON_014", "CS2_013", "CS2_013",
                "BT_130", "BT_130", "EX1_164", "EX1_164", "DEEP_028", "REV_365", "TTN_903", "CFM_308", "ICC_085", "DMF_004",
            }),
            // HUNTER: Deck of Legends (30 cards)
            new SplendidDeck(CardClass.HUNTER, "Deck of Legends", "TOY_700t11", new[]
            {
                "VAC_933", "VAC_933", "BT_197", "BT_197", "BT_028", "BT_028", "ETC_206", "ETC_206", "TIME_609t1", "TIME_609t1",
                "TIME_609", "TIME_609", "TIME_609t2", "TIME_609t2", "WW_364", "WW_364", "TLC_100", "TLC_100", "BRM_028", "BRM_028",
                "ETC_836", "ETC_836", "RLK_919", "RLK_919", "BT_214", "BT_214", "CORE_EX1_543", "CORE_EX1_543", "EDR_471", "EDR_471",
            }),
            // MAGE: Wonderful Deck (30 cards)
            new SplendidDeck(CardClass.MAGE, "Wonderful Deck", "TOY_700t6", new[]
            {
                "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13",
                "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13",
                "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13", "TOY_700t13",
            }),
            // PALADIN: Deck of Heroes (30 cards)
            new SplendidDeck(CardClass.PALADIN, "Deck of Heroes", "TOY_700t10", new[]
            {
                "ULD_191", "ICC_038", "TSC_908", "BOT_236", "CORE_EX1_619", "TRL_307", "BT_292", "LOOT_088", "ULD_500", "ULD_003",
                "EX1_382", "LOE_077", "DRG_229", "CORE_CS2_093", "WW_815", "CORE_CS2_097", "WW_010", "ULD_139", "WW_401", "AV_342",
                "BRM_001", "DEEP_020", "LOE_011", "ULD_238", "ULD_156", "WW_392", "OG_229", "CORE_EX1_383", "DRG_089", "YOD_009",
            }),
            // PRIEST: Nonuplet Deck (30 cards)
            new SplendidDeck(CardClass.PRIEST, "Nonuplet Deck", "TOY_700t1", new[]
            {
                "TTN_401", "TTN_401", "TTN_401", "TTN_401", "TTN_401", "TTN_401", "TTN_401", "TTN_401", "TTN_401", "CS3_014",
                "CS3_014", "ETC_449", "ETC_449", "CORE_CS1_130", "CORE_CS1_130", "CORE_EX1_193", "TTN_742", "TTN_742", "CORE_EX1_622", "CS2_234",
                "CS2_234", "CS3_028", "CS3_028", "CORE_CS1_112", "CORE_CS1_112", "ETC_335", "WW_394", "CORE_LOOT_516", "CORE_GVG_008", "CORE_GVG_008",
            }),
            // ROGUE: Deck of Treasures (22 cards)
            new SplendidDeck(CardClass.ROGUE, "Deck of Treasures", "TOY_700t3", new[]
            {
                "CORE_EX1_144", "CORE_EX1_144", "ETC_076", "ETC_076", "TOY_510", "TOY_510", "TSC_963", "TSC_963", "CFM_637", "CORE_KAR_069",
                "CORE_KAR_069", "TTN_925", "TTN_925", "DEEP_014", "DEEP_014", "CORE_DAL_416", "CORE_DAL_416", "TOY_522", "TOY_522", "TOY_521",
                "TOY_521", "TSC_934",
            }),
            // SHAMAN: Questing Deck (40 cards)
            new SplendidDeck(CardClass.SHAMAN, "Questing Deck", "TOY_700t8", new[]
            {
                "SCH_427", "SCH_427", "CFM_313", "CFM_313", "MIS_307", "MIS_307", "SW_114", "SW_114", "TOY_700t14", "DAL_433",
                "DAL_433", "BAR_751", "BAR_751", "AT_053", "AT_053", "UNG_937", "UNG_937", "BAR_040", "BAR_040", "CFM_310",
                "CFM_310", "SW_035", "SW_035", "TID_004", "TID_004", "TLC_428", "TLC_428", "BAR_041", "REV_018", "BT_100",
                "BT_100", "TTN_722", "TTN_722", "TSC_960", "TSC_960", "ULD_173", "TID_005", "TID_005", "DRG_223", "DRG_223",
            }),
            // WARLOCK: Shrunken Deck (20 cards)
            new SplendidDeck(CardClass.WARLOCK, "Shrunken Deck", "TOY_700t4", new[]
            {
                "WW_092", "WW_092", "TOY_006", "TOY_006", "TOY_000", "TOY_000", "BAR_916", "WW_441", "WW_441", "WW_042",
                "WW_042", "BAR_919", "ETC_071", "BAR_917", "BAR_917", "DEEP_031", "DEEP_031", "DAL_554", "DAL_736", "JAM_030",
            }),
            // WARRIOR: Deck of Villains (30 cards)
            new SplendidDeck(CardClass.WARRIOR, "Deck of Villains", "TOY_700t12", new[]
            {
                "DRG_301", "DRG_301", "ULD_160", "ULD_160", "DAL_010", "DAL_400", "DAL_400", "DAL_413", "DAL_413", "ULD_276",
                "ULD_276", "DAL_415", "DAL_415", "DRG_020", "DRG_020", "ULD_162", "ULD_162", "ULD_708", "ULD_708", "DAL_729",
                "ULD_170", "ULD_170", "YOD_035", "ULD_168", "DAL_009", "DAL_009", "DAL_417", "DAL_422", "BOT_238", "DAL_431",
            }),
        };

        /// <summary>The Rogue deck's treasures: Kazakusan's pool less Mutating Injection, Pure Cold and Clockwork Assistant (26).</summary>
        internal static string[] RogueTreasurePool() => Wave10Treasures.Rows.Select(r => r.Kazakusan)
            .Where(id => id != "ONY_005ta2" && id != "ONY_005ta4" && id != "ONY_005ta11").ToArray();

        /// <summary>Runs after Whizbang the Wonderful's replacement, before the starting decks are recorded and before anything is dealt.</summary>
        internal static void PrepareStartingDecks(Game game)
        {
            if (game.SoloAdventure) return;
            foreach (var owner in new[] { game.Player1, game.Player2 })
            {
                var source = owner.DeckZone.FirstOrDefault(e => e.Card.Id == WhizbangId);
                if (source == null) continue;
                var deck = PickOne(game, Decks);
                bool golden = source[GameTag.PREMIUM] == 1;
                var ids = deck.Ids.ToList();
                if (deck.Class == CardClass.ROGUE)
                {
                    var pool = RogueTreasurePool().ToList();
                    for (int i = 0; i < 8; i++)
                    {
                        var pick = PickOne(game, pool);
                        pool.Remove(pick);
                        ids.Add(pick);
                    }
                }
                var old = owner.DeckZone.ToArray();
                foreach (string id in ids)
                {
                    var data = new EntityData { [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id };
                    if (golden) data[GameTag.PREMIUM] = 1;
                    Entity.FromCard(owner, Cards.FromId(id), data, owner.DeckZone);
                }
                foreach (var entity in old)
                {
                    owner.DeckZone.Remove(entity);
                    owner.SetasideZone.Add(entity);
                }
                var hero = Cards.HeroCard(deck.Class);
                if (owner.Hero.Card.Id != hero.Id) owner.AddHeroAndPower(hero);
                owner.BaseClass = owner.HeroClass;
                if (golden) owner.Hero[GameTag.PREMIUM] = 1;
                Entity.FromCard(owner, Cards.FromId(deck.Marker), new EntityData
                {
                    [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id, [GameTag.REVEALED] = 1
                }, owner.SetasideZone);
                if (deck.Marker == "TOY_700t12") Generic.AddEnchantmentBlock(game, Cards.FromId("TOY_700t12e"), source, owner);
            }
        }

        /// <summary>Morphing Card: a random playable Mage or Neutral card (its Cost less 1 within the player's Mana), which costs (1) less
        /// (TOY_700t13e: it morphs again at the start of its owner's next turn in the hand).</summary>
        private static void Morph(Game game, IPlayable card)
        {
            var controller = card.Controller;
            if (card.Zone != controller.HandZone) return;
            int mana = Math.Max(0, controller.RemainingMana);
            var pool = PoolOf(card, CardType.INVALID, CardClass.MAGE, c => Math.Max(0, c.Cost - 1) <= mana)
                .Concat(PoolOf(card, CardType.INVALID, CardClass.NEUTRAL, c => Math.Max(0, c.Cost - 1) <= mana)).ToList();
            var pick = PickOne(game, pool);
            if (pick == null) return;
            var changed = Generic.ChangeEntity(controller, card, pick, removeEnchantments: true);
            Wave4M3CardsGen.Enchant(game, "TOY_700t13e", changed, changed);
        }

        /// <summary>Moment of Discovery: one affordable Druid spell, one affordable Druid minion and one affordable Neutral minion.</summary>
        private static Card[] Moment(Game game, Controller controller, IEntity source)
        {
            int mana = Math.Max(0, controller.RemainingMana);
            var offers = new List<Card>();
            foreach (var (type, cls) in new[] { (CardType.SPELL, CardClass.DRUID), (CardType.MINION, CardClass.DRUID), (CardType.MINION, CardClass.NEUTRAL) })
            {
                var pick = PickOne(game, PoolOf(source, type, cls, c => c.Cost <= mana && c.Class == cls && !offers.Contains(c)).ToList());
                if (pick != null) offers.Add(pick);
            }
            if (offers.Count > 0) game.OnRandomHappened(true);
            return offers.ToArray();
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            // TOY_700 MINION 4 4/5 (Neutral, Legendary): you start the game with one of Whizbang's Experimental Decks (PrepareStartingDecks)
            cards.Add(WhizbangId, new CardDef());
            // the eleven "Deck" cards: shown, no gameplay effect
            foreach (var deck in Decks)
                cards.Add(deck.Marker, new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_CANNOT_PLAY_THIS, 0 } }, new Power())
                    { Configure = card => { card.Implemented = true; card.ExcludeFromLegacyRandomPools = true; } });
            // TOY_700t12e (the Deck of Villains): your Lackeys cost (0) this game
            cards.Add("TOY_700t12e", new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.SetCost(0)) { Condition = new SelfCondition(p => p.Card[GameTag.MARK_OF_EVIL] == 1) }
            }));
            // TOY_700t SPELL (Druid): Discover a Druid spell, a Druid minion, or a Neutral minion you can afford to play
            cards.Add("TOY_700t", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) => DiscoverToHand(game, controller, source, Moment(game, controller, source)))
            }));
            // TOY_700t13 SPELL (Mage, unplayable): each turn this is in your hand, transform it into a random playable Mage or Neutral card.
            // It costs (1) less (TOY_700t13e, as Shifting Scroll's LOOT_104e)
            cards.Add("TOY_700t13", new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_CANNOT_PLAY_THIS, 0 } }, new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    TriggerActivation = TriggerActivation.HAND,
                    SingleTask = Cust((game, controller, source, target) => Morph(game, (IPlayable)source))
                }
            }));
            cards.Add("TOY_700t13e", new CardDef(new Power
            {
                Enchant = new Enchant(Effects.ReduceCost(1)) { RemoveWhenPlayed = true },
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = Cust((game, controller, source, target) => { if (source is Enchantment e && e.Target is IPlayable held) Morph(game, held); })
                }
            }));
            // TOY_700t14 SPELL 1 (Shaman): Begin 3 Shaman Quests (Unite the Murlocs, Corrupt the Waters, Command the Elements, ignoring the
            // one-Quest rule: Wave10Rules.BeginQuest). Draw a Murloc and an Overload card. It starts in the hand (Start of Game: drawn)
            cards.Add("TOY_700t14", new CardDef(new Power
            {
                PowerTask = Cust((game, controller, source, target) =>
                {
                    foreach (string id in new[] { "UNG_942", "ULD_291", "SW_031" }) Wave10Rules.BeginQuest(controller, source, id);
                    DrawWhere(game, controller, p => p.Card.IsRace(Race.MURLOC));
                    DrawWhere(game, controller, p => p.Card.HasOverload);
                })
            }) { Configure = card => { card.Implemented = true; DungeonRun.DungeonRunContent.DeclareSogDraw(card); } });
            // TOY_700t9t2 SPELL (Neutral): Wish for the perfect card (as Zephrys the Great's wish)
            cards.Add("TOY_700t9t2", new CardDef(new Power { PowerTask = DungeonRun.DungeonRunContent.WishTask() }));
        }
    }
}
